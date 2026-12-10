using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace CostaLivre
{
    /// <summary>
    /// Discovers active Costa Livre 2 matches on LAN (UDP broadcast) and Internet (Relay /rooms endpoint).
    /// </summary>
    internal sealed class CostaRoomBrowser : IDisposable
    {
        internal const int DiscoveryPort = 47777;
        private const int MaxRoomsBodyBytes = 1024 * 1024;
        private const int MaxInternetRooms = 256;
        private const string Magic = "CL2ROOM";
        private const long MpsMaxAgeMs = 30000;
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(CostaInternetRoom.DiscoveryTimeout) };
        private static UdpClient sharedBroadcaster;

        internal sealed class RoomEntry
        {
            internal string Key;
            internal string Name;
            internal string HostName;
            internal int Players;
            internal int MaxPlayers;
            internal bool IsLan;
            internal bool Locked;
            internal string Address;       // IPv4 for LAN, room code for Internet
            internal int Port;
            internal string RelayEndpoint; // HTTPS/WSS server URL for Internet rooms
            internal string LegacyCode;
            internal string LegacyRelay;
            internal long LastSeenMs;
        }

        [Serializable]
        private sealed class LanBeacon
        {
            public string magic;
            public int protocol;
            public string name;
            public string host;
            public int port;
            public int players;
            public int maxPlayers;
            public bool locked;
        }

        [Serializable]
        private sealed class RelayRoomDto
        {
            public string code;
            public string name;
            public string host;
            public int players;
            public int maxPlayers;
            public bool locked;
        }

        [Serializable]
        private sealed class RelayRoomList
        {
            public RelayRoomDto[] rooms;
        }

        private readonly object gate = new();
        private readonly Dictionary<string, RoomEntry> lanRooms = new(StringComparer.Ordinal);
        private readonly List<RoomEntry> internetRooms = new();
        private readonly List<RoomEntry> mpsRooms = new();
        private readonly List<RoomEntry> mergedRooms = new();
        private readonly HashSet<(string, string, int)> mpsLegacyKeys = new();
        private readonly List<string> expiredLanKeys = new();
        private bool roomsDirty = true;
        private bool disposed;
        private long nextExpiryCheck;
        private CancellationTokenSource internetCancel;
        private Uri selectedRelay;
        private string lastRelayText;
        private Uri parsedRelayText;
        private int roomListVersion;
        private UdpClient listener;
        private CancellationTokenSource cancel;
        private CancellationTokenSource mpsCancel;
        private bool listening;
        private bool refreshingMps;
        private volatile bool refreshingInternet;
        private float nextInternetPoll, proximaTentativaLan;
        private float nextMpsPoll;
        private string lastInternetStatus = "";

        internal bool RefreshingInternet => refreshingInternet;
        internal bool ProcurandoLan => listening;
        internal string InternetStatus
        {
            get { lock (gate) return lastInternetStatus; }
        }

        internal static void BroadcastHost(string roomName, string hostName, int tcpPort, int players, int maxPlayers, int protocol, bool locked = false)
        {
            if (tcpPort <= 0 || tcpPort > 65535)
                return;
            try
            {
                if (sharedBroadcaster == null)
                {
                    sharedBroadcaster = new UdpClient(AddressFamily.InterNetwork) { EnableBroadcast = true };
                }
                string json = JsonUtility.ToJson(new LanBeacon
                {
                    magic = Magic,
                    protocol = protocol,
                    name = string.IsNullOrWhiteSpace(roomName) ? "Santa Luz" : roomName.Trim(),
                    host = string.IsNullOrWhiteSpace(hostName) ? "Jogador" : hostName.Trim(),
                    port = tcpPort,
                    players = Mathf.Max(1, players),
                    maxPlayers = Mathf.Max(2, maxPlayers),
                    locked = locked
                });
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                sharedBroadcaster.Send(bytes, bytes.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException or InvalidOperationException)
            {
            }
        }

        internal void EnsureListening()
        {
            if (listening || Time.unscaledTime < proximaTentativaLan)
                return;
            proximaTentativaLan = Time.unscaledTime + 4f;
            try
            {
                cancel?.Dispose();
                cancel = new CancellationTokenSource();
                listener = new UdpClient();
                listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                listener.ExclusiveAddressUse = false;
                listener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                listening = true;
                _ = ReceiveLanLoop(cancel.Token);
            }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException or
                PlatformNotSupportedException or UnauthorizedAccessException)
            {
                listener?.Dispose();
                listener = null;
                cancel?.Dispose();
                cancel = null;
                listening = false;
            }
        }

        internal void Poll(string relayUrl, bool force = false)
        {
            if (disposed)
                return;
            EnsureListening();
            float now = Time.unscaledTime;
            if ((force || now >= nextMpsPoll) && !refreshingMps)
            {
                nextMpsPoll = now + 5f;
                _ = FetchMpsRoomsAsync();
            }

            if (!string.Equals(relayUrl, lastRelayText, StringComparison.Ordinal))
            {
                lastRelayText = relayUrl;
                CostaInternetRoom.TryEndpoint(relayUrl, out parsedRelayText);
            }
            Uri endpoint = parsedRelayText;
            CancellationTokenSource nextRequest = null;
            lock (gate)
            {
                bool endpointChanged = !Equals(selectedRelay, endpoint);
                if (endpointChanged)
                {
                    selectedRelay = endpoint;
                    CancellationTokenSource previousRequest = internetCancel;
                    internetCancel = null;
                    previousRequest?.Cancel();
                    refreshingInternet = false;
                    internetRooms.Clear();
                    lastInternetStatus = "";
                    roomsDirty = true;
                }
                if (endpoint != null && !refreshingInternet
                    && (endpointChanged || force || now >= nextInternetPoll))
                {
                    nextInternetPoll = now + 4f;
                    internetCancel = nextRequest = new CancellationTokenSource();
                    refreshingInternet = true;
                }
            }
            if (nextRequest != null)
                _ = FetchInternetRoomsAsync(endpoint, nextRequest);
        }

        private static readonly Comparison<RoomEntry> RoomOrder = CompareRooms;

        private static int Ocupacao(int pessoas, int vagas) =>
            vagas > 0 && pessoas >= 0 && pessoas <= vagas ? pessoas : -1;

        private static int CompareRooms(RoomEntry a, RoomEntry b)
        {
            int lanCmp = b.IsLan.CompareTo(a.IsLan);
            return lanCmp != 0 ? lanCmp : b.Players.CompareTo(a.Players);
        }

        private static bool TryLegacyKey(string code, string relay, out (string, string, int) key)
        {
            if (!string.IsNullOrEmpty(code) && CostaInternetRoom.TryEndpoint(relay, out Uri endpoint))
            {
                key = (code.ToUpperInvariant(), endpoint.Host.ToLowerInvariant(), endpoint.Port);
                return true;
            }
            key = default;
            return false;
        }

        internal void GetRooms(List<RoomEntry> output, ref int outputVersion)
        {
            lock (gate)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (now >= nextExpiryCheck || now < nextExpiryCheck - 1000)
                {
                    nextExpiryCheck = now + 1000;
                    PruneStaleRooms(now);
                }
                if (roomsDirty)
                {
                    mpsLegacyKeys.Clear();
                    foreach (RoomEntry room in mpsRooms)
                        if (TryLegacyKey(room.LegacyCode, room.LegacyRelay, out var key))
                            mpsLegacyKeys.Add(key);

                    mergedRooms.Clear();
                    mergedRooms.AddRange(lanRooms.Values);
                    foreach (RoomEntry room in internetRooms)
                        if (!TryLegacyKey(room.Address, room.RelayEndpoint, out var key) || !mpsLegacyKeys.Contains(key))
                            mergedRooms.Add(room);
                    mergedRooms.AddRange(mpsRooms);
                    mergedRooms.Sort(RoomOrder);
                    roomsDirty = false;
                    roomListVersion++;
                }
                if (outputVersion != roomListVersion)
                {
                    output.Clear();
                    output.AddRange(mergedRooms);
                    outputVersion = roomListVersion;
                }
            }
        }

        private void PruneStaleRooms(long now)
        {
            for (int i = mpsRooms.Count - 1; i >= 0; i--)
                if (now < mpsRooms[i].LastSeenMs || now - mpsRooms[i].LastSeenMs > MpsMaxAgeMs)
                {
                    mpsRooms.RemoveAt(i);
                    roomsDirty = true;
                }
            expiredLanKeys.Clear();
            foreach (var room in lanRooms)
                if (now < room.Value.LastSeenMs || now - room.Value.LastSeenMs > 5500)
                    expiredLanKeys.Add(room.Key);
            foreach (string key in expiredLanKeys)
            {
                lanRooms.Remove(key);
                roomsDirty = true;
            }
        }

        private async Task ReceiveLanLoop(CancellationToken token)
        {
            var socket = listener;
            if (socket == null)
                return;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    UdpReceiveResult result = await socket.ReceiveAsync().ConfigureAwait(false);
                    if (result.Buffer == null || result.Buffer.Length == 0 || result.Buffer.Length > 512)
                        continue;
                    string text = Encoding.UTF8.GetString(result.Buffer);
                    LanBeacon beacon = JsonUtility.FromJson<LanBeacon>(text);
                    if (beacon == null || beacon.magic != Magic || beacon.protocol != CostaSession.Protocol ||
                        beacon.port is < 1 or > 65535)
                        continue;
                    string ip = result.RemoteEndPoint.Address.ToString();
                    string key = $"lan:{ip}:{beacon.port}";
                    lock (gate)
                    {
                        if (disposed || token.IsCancellationRequested)
                            return;
                        bool changed = !lanRooms.TryGetValue(key, out RoomEntry existing)
                            || existing.Name != (string.IsNullOrWhiteSpace(beacon.name) ? "Santa Luz" : beacon.name)
                            || existing.HostName != (string.IsNullOrWhiteSpace(beacon.host) ? null : beacon.host)
                            || existing.Players != Ocupacao(beacon.players, beacon.maxPlayers)
                            || existing.MaxPlayers != beacon.maxPlayers || existing.Locked != beacon.locked;
                        if (!changed)
                        {
                            existing.LastSeenMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            continue;
                        }
                        roomsDirty = true;
                        lanRooms[key] = new RoomEntry
                        {
                            Key = key,
                            Name = string.IsNullOrWhiteSpace(beacon.name) ? "Santa Luz" : beacon.name,
                            HostName = string.IsNullOrWhiteSpace(beacon.host) ? null : beacon.host,
                            Players = Ocupacao(beacon.players, beacon.maxPlayers),
                            MaxPlayers = beacon.maxPlayers,
                            IsLan = true,
                            Locked = beacon.locked,
                            Address = ip,
                            Port = beacon.port,
                            RelayEndpoint = null,
                            LastSeenMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                        };
                    }
                }
                catch (Exception ex) when (ex is SocketException or ObjectDisposedException or ArgumentException)
                {
                    if (token.IsCancellationRequested)
                        break;
                    await Task.Delay(250).ConfigureAwait(false);
                }
            }
        }

        private async Task FetchInternetRoomsAsync(Uri wsUri, CancellationTokenSource request)
        {
            try
            {
                using var response = await Http.GetAsync(CostaInternetRoom.HttpEndpoint(wsUri, "/rooms"), request.Token).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                string json;
                using (var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var body = new MemoryStream())
                {
                    byte[] chunk = new byte[8192];
                    int total = 0;
                    int read;
                    while ((read = await stream.ReadAsync(chunk, 0, chunk.Length, request.Token).ConfigureAwait(false)) > 0)
                    {
                        total += read;
                        if (total > MaxRoomsBodyBytes)
                            throw new InvalidDataException("Corpo de /rooms excede o limite.");
                        body.Write(chunk, 0, read);
                    }
                    json = Encoding.UTF8.GetString(body.ToArray());
                }
                RelayRoomList parsed = JsonUtility.FromJson<RelayRoomList>(json);
                var fresh = new List<RoomEntry>();
                if (parsed?.rooms != null)
                {
                    var seenCodes = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var dto in parsed.rooms)
                    {
                        if (fresh.Count >= MaxInternetRooms)
                            break;
                        string code = dto?.code?.Trim().ToUpperInvariant();
                        if (!CostaInternetRoom.ValidCode(code, 10, CostaInternetRoom.UpperHex)
                            || !seenCodes.Add(code))
                            continue;
                        string name = dto.name;
                        string prefix = CostaInternetRoom.LockedListingPrefix;
                        bool markedLocked = name?.StartsWith(prefix, StringComparison.Ordinal) == true;
                        if (markedLocked)
                            name = name.Substring(prefix.Length);
                        fresh.Add(new RoomEntry
                        {
                            Key = "net:" + code,
                            Name = string.IsNullOrWhiteSpace(name) ? "Santa Luz" : name,
                            HostName = string.IsNullOrWhiteSpace(dto.host) ? null : dto.host,
                            Players = Ocupacao(dto.players, dto.maxPlayers),
                            MaxPlayers = dto.maxPlayers,
                            IsLan = false,
                            Locked = dto.locked || markedLocked,
                            Address = code,
                            Port = 0,
                            RelayEndpoint = wsUri.AbsoluteUri,
                            LastSeenMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                        });
                    }
                }
                lock (gate)
                {
                    if (disposed || !ReferenceEquals(internetCancel, request))
                        return;
                    roomsDirty = true;
                    internetRooms.Clear();
                    internetRooms.AddRange(fresh);
                    lastInternetStatus = "";
                }
            }
            catch
            {
                lock (gate)
                {
                    if (disposed || !ReferenceEquals(internetCancel, request))
                        return;
                    roomsDirty = true;
                    internetRooms.Clear();
                    lastInternetStatus = "offline";
                }
            }
            finally
            {
                lock (gate)
                {
                    if (ReferenceEquals(internetCancel, request))
                    {
                        internetCancel = null;
                        refreshingInternet = false;
                    }
                    request.Dispose();
                }
            }
        }

        private async Task FetchMpsRoomsAsync()
        {
            refreshingMps = true;
            try { mpsCancel?.Cancel(); } catch { }
            mpsCancel?.Dispose();
            mpsCancel = new CancellationTokenSource();
            try
            {
                var result = await CostaMpsRooms.Query(mpsCancel.Token);
                var fresh = new List<RoomEntry>();
                if (result?.Sessions != null)
                {
                    foreach (ISessionInfo session in result.Sessions)
                    {
                    if (session == null || session.Properties == null
                        || !session.Properties.TryGetValue(CostaMpsRooms.RelayProperty, out SessionProperty relay)
                        || !session.Properties.TryGetValue(CostaMpsRooms.CodeProperty, out SessionProperty code)
                        || !CostaInternetRoom.TryEndpoint(relay?.Value, out _)
                        || !CostaInternetRoom.ValidCode(code?.Value, 10, CostaInternetRoom.UpperHex))
                        continue;

                    bool locked = session.Properties.TryGetValue(CostaMpsRooms.LockedProperty, out SessionProperty lockProperty)
                        && lockProperty?.Value == "1";
                    fresh.Add(new RoomEntry
                    {
                        Key = "mps:" + session.Id,
                        Name = string.IsNullOrWhiteSpace(session.Name) ? "Santa Luz" : session.Name,
                        Players = session.AvailableSlots >= 0 && session.AvailableSlots <= session.MaxPlayers
                            ? Ocupacao(session.MaxPlayers - session.AvailableSlots, session.MaxPlayers) : -1,
                        MaxPlayers = session.MaxPlayers,
                        IsLan = false,
                        Locked = locked,
                        Address = session.Id,
                        Port = 0,
                        RelayEndpoint = CostaMpsRooms.Service,
                        LegacyCode = code?.Value ?? "",
                        LegacyRelay = relay?.Value ?? "",
                        LastSeenMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
                    });
                    }
                }
                lock (gate)
                {
                    if (disposed)
                        return;
                    mpsRooms.Clear();
                    mpsRooms.AddRange(fresh);
                    roomsDirty = true;
                }
            }
            catch
            {
                // Keep the last successful list while the MPS service is unavailable.
            }
            finally
            {
                refreshingMps = false;
            }
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (disposed)
                    return;
                disposed = true;
                CancellationTokenSource current = internetCancel;
                internetCancel = null;
                refreshingInternet = false;
                current?.Cancel();
            }
            listening = false;
            try { cancel?.Cancel(); } catch { }
            cancel?.Dispose();
            cancel = null;
            listener?.Dispose();
            listener = null;
            mpsCancel?.Cancel();
            mpsCancel?.Dispose();
            mpsCancel = null;
        }
    }
}
