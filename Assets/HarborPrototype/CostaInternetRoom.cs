using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CostaLivre
{
    internal sealed class CostaInternetRoom : IDisposable
    {
        internal const float HostConnectTimeout = 85f;
        internal const int DiscoveryTimeout = 75;
        private static readonly HttpClient Health = new() { Timeout = TimeSpan.FromSeconds(8) };
        private readonly Uri relay;
        private readonly ClientWebSocket control = new();
        private readonly CancellationTokenSource close = new();
        private readonly Queue<CostaWire> incoming = new();
        private readonly object gate = new();
        private bool disposed;
        private int ended;
        private byte[] ocultarAnuncio;
        private byte[] anuncioPendente;
        private bool enviandoAnuncio;
        private bool saidaVoluntaria;
        private Task encerramentoEmCurso;

        internal enum JoinFailureKind { Transient, Migrating, Full, Closed, Invalid }

        internal sealed class JoinException : Exception
        {
            internal readonly JoinFailureKind Kind;
            internal JoinException(JoinFailureKind kind, string message, Exception inner = null)
                : base(message, inner) => Kind = kind;
        }

        internal static JoinFailureKind ClassifyJoinError(Exception error)
        {
            if (error == null) return JoinFailureKind.Transient;
            Exception baseError = error.GetBaseException();
            if (baseError is JoinException join) return join.Kind;
            if (baseError is TimeoutException or TaskCanceledException or OperationCanceledException)
                return JoinFailureKind.Transient;
            string msg = baseError.Message ?? "";
            if (msg.Contains("404", StringComparison.Ordinal) ||
                msg.Contains("Not Found", StringComparison.OrdinalIgnoreCase))
                return JoinFailureKind.Closed;
            if (msg.Contains("409", StringComparison.Ordinal) ||
                msg.Contains("Conflict", StringComparison.OrdinalIgnoreCase))
            {
                if (msg.Contains("full", StringComparison.OrdinalIgnoreCase))
                    return JoinFailureKind.Full;
                return JoinFailureKind.Migrating;
            }
            if (msg.Contains("502", StringComparison.Ordinal) ||
                msg.Contains("503", StringComparison.Ordinal) ||
                msg.Contains("504", StringComparison.Ordinal) ||
                msg.Contains("429", StringComparison.Ordinal) ||
                baseError is HttpRequestException or SocketException or IOException or WebSocketException)
                return JoinFailureKind.Transient;
            return JoinFailureKind.Invalid;
        }

        private readonly SemaphoreSlim guestSlots = new(CostaSession.MaxPlayers - 1);
        private readonly SemaphoreSlim controlSend = new(1, 1);

        [Serializable]
        private sealed class RoomMeta
        {
            public string name;
            public string host;
            public bool @public;
            public bool locked;
            public int players;
            public int maxPlayers;
            public int protocol;
            public int mode;
        }

        internal string Code { get; private set; } = "";
        internal bool Ended => Volatile.Read(ref ended) != 0;
        internal const string LockedListingPrefix = "\u2063🔒 ";

        internal CostaInternetRoom(Uri relay) => this.relay = relay;

        internal static bool TryEndpoint(string address, out Uri endpoint)
        {
            endpoint = null;
            if (string.IsNullOrWhiteSpace(address) || !Uri.TryCreate(address.Trim(), UriKind.Absolute, out Uri url) ||
                (url.Scheme != "https" && url.Scheme != "wss" && !(url.Scheme == "ws" && url.IsLoopback)) ||
                string.IsNullOrEmpty(url.Host) || url.AbsolutePath != "/" || url.Query != "" ||
                url.Fragment != "" || url.UserInfo != "")
                return false;
            endpoint = url.Scheme == "https" ? new UriBuilder(url) { Scheme = "wss" }.Uri : url;
            return true;
        }

        internal static bool TryInvite(string value, string defaultEndpoint, out string endpoint, out string code)
        {
            endpoint = null;
            code = (value ?? "").Trim();
            string candidate = defaultEndpoint;
            if (Uri.TryCreate(code, UriKind.Absolute, out var link))
            {
                if (link.Query.Length != 0 || link.Fragment.Length != 0 || link.UserInfo.Length != 0
                    || !link.AbsolutePath.StartsWith("/join/", StringComparison.Ordinal))
                    return false;
                candidate = link.GetLeftPart(UriPartial.Authority);
                code = link.AbsolutePath.Substring(6);
            }
            code = code.ToUpperInvariant();
            if (!ValidCode(code, 10, UpperHex) || !TryEndpoint(candidate, out _))
                return false;
            endpoint = candidate;
            return true;
        }

        internal static bool ValidCode(string value, int size, string alphabet)
        {
            if (value == null || value.Length != size)
                return false;
            foreach (char character in value)
                if (alphabet.IndexOf(character) < 0)
                    return false;
            return true;
        }

        internal const string UpperHex = "0123456789ABCDEF";
        private const string LowerHex = "0123456789abcdef";

        internal static Uri HttpEndpoint(Uri relay, string path) =>
            new UriBuilder(relay) { Scheme = relay.Scheme == "ws" ? "http" : "https", Path = path }.Uri;

        internal Task<CostaWire> Host(int port, string name, string host, bool listed, bool locked, CancellationToken token, int protocol = 0, int mode = 0)
        {
            ocultarAnuncio = listed ? Listing(name, host, false, 1, CostaSession.MaxPlayers, locked, protocol, mode) : null;
            return OpenHost(new Uri(relay, "host"), port, Listing(name, host, listed, 1, CostaSession.MaxPlayers, locked, protocol, mode),
                true, token);
        }

        internal void PrepararSaidaVoluntaria() => saidaVoluntaria = true;

        internal Task<CostaWire> Claim(int port, string code, CostaPosseDaSala posse, CancellationToken token)
        {
            string migrationToken = posse?.Tomar(relay, code);
            // Só um ingresso legado, sem prova, aceita o formato antigo.
            if (posse != null && migrationToken == null)
                return Task.FromException<CostaWire>(
                    new InvalidOperationException("A autorização de migração não corresponde à sala."));
            var target = new Uri(relay, !string.IsNullOrEmpty(migrationToken)
                ? "claim/" + code + "/" + migrationToken
                : "claim/" + code);
            // Após uma tentativa de assumir a sala a sessão só volta como participante.
            return OpenHost(target, port, null, false, token);
        }

        private async Task WaitForRelay(CancellationToken token)
        {
            Uri health = HttpEndpoint(relay, "/health");
            int delayMs = 1000;
            while (true)
            {
                try
                {
                    using var response = await Health.GetAsync(health, token).ConfigureAwait(false);
                    if (response.IsSuccessStatusCode &&
                        await IsRelayHealth(response.Content, token).ConfigureAwait(false))
                        return;
                }
                catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
                {
                    token.ThrowIfCancellationRequested();
                }
                await Task.Delay(delayMs, token).ConfigureAwait(false);
                if (delayMs < 2000) delayMs = Math.Min(2000, delayMs + 500);
            }
        }

        private static async Task<bool> IsRelayHealth(HttpContent content, CancellationToken token)
        {
            // Lê no máximo 65 bytes: corpo maior que o cap de 64 é rejeitado sem alocar o corpo inteiro.
            byte[] buffer = new byte[65];
            int offset = 0;
            using Stream stream = await content.ReadAsStreamAsync().ConfigureAwait(false);
            while (offset < buffer.Length)
            {
                int read = await stream.ReadAsync(buffer, offset, buffer.Length - offset, token).ConfigureAwait(false);
                if (read == 0)
                    break;
                offset += read;
            }
            if (offset > 64)
                return false;
            return Encoding.ASCII.GetString(buffer, 0, offset).Trim() == "Costa Livre 2 relay";
        }

        private async Task<CostaWire> OpenHost(Uri target, int port, byte[] metadata, bool waitForRelay, CancellationToken token)
        {
            if (waitForRelay)
                await WaitForRelay(token).ConfigureAwait(false);
            await control.ConnectAsync(target, token).ConfigureAwait(false);
            var buffer = new byte[64];
            string message = await ReadControl(buffer, token).ConfigureAwait(false);
            if (!message.StartsWith("room ", StringComparison.Ordinal) || !ValidCode(message.Substring(5), 10, UpperHex))
                throw new WebSocketException("Invalid relay room response.");

            if (metadata != null)
                await control.SendAsync(new ArraySegment<byte>(metadata), WebSocketMessageType.Text, true, token)
                    .ConfigureAwait(false);
            Code = message.Substring(5);
            _ = AcceptGuests(buffer);
            return await CostaWire.ConnectTcp(IPAddress.Loopback, port, token).ConfigureAwait(false);
        }

        internal static async Task<CostaWire> Join(Uri relay, string code, CancellationToken token)
        {
            ClientWebSocket socket = await Connect(new Uri(relay, "join/" + code), token).ConfigureAwait(false);
            try
            {
                // Relay novo envia primeiro "mig <token>"; relay antigo envia direto o binário do anfitrião.
                // O buffer cobre um frame de wire (replay binário); texto acima de 64 bytes é rejeitado.
                byte[] buffer = new byte[CostaWire.Limit + 4];
                int offset = 0;
                WebSocketMessageType messageType = WebSocketMessageType.Binary;
                while (true)
                {
                    var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer, offset, buffer.Length - offset), token).ConfigureAwait(false);
                    messageType = result.MessageType;
                    if (messageType == WebSocketMessageType.Close)
                        throw new WebSocketException("Invalid relay join response.");
                    offset += result.Count;
                    if (messageType == WebSocketMessageType.Text && offset > 64)
                        throw new WebSocketException("Invalid relay join response.");
                    if (result.EndOfMessage)
                        break;
                    if (offset >= buffer.Length)
                        throw new WebSocketException("Invalid relay join response.");
                }

                if (messageType == WebSocketMessageType.Binary)
                {
                    byte[] initialFrame = new byte[offset];
                    Buffer.BlockCopy(buffer, 0, initialFrame, 0, offset);
                    return new CostaWire(socket, initialFrame);
                }

                string message = Encoding.ASCII.GetString(buffer, 0, offset);
                if (!message.StartsWith("mig ", StringComparison.Ordinal) ||
                    !ValidCode(message.Substring(4), 32, LowerHex))
                    throw new WebSocketException("Invalid relay join response.");
                return new CostaWire(socket, posse: new CostaPosseDaSala(relay, code, message.Substring(4)));
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        private static async Task<ClientWebSocket> Connect(Uri uri, CancellationToken token)
        {
            var socket = new ClientWebSocket();
            try
            {
                await socket.ConnectAsync(uri, token).ConfigureAwait(false);
                return socket;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        private async Task<string> ReadControl(byte[] buffer, CancellationToken token)
        {
            int offset = 0;
            while (offset < buffer.Length)
            {
                var chunk = new ArraySegment<byte>(buffer, offset, buffer.Length - offset);
                var result = await control.ReceiveAsync(chunk, token).ConfigureAwait(false);
                if (result.MessageType != WebSocketMessageType.Text)
                    break;
                offset += result.Count;
                if (result.EndOfMessage)
                    return Encoding.ASCII.GetString(buffer, 0, offset);
            }
            throw new WebSocketException("Invalid relay control message.");
        }

        private async Task AcceptGuests(byte[] buffer)
        {
            try
            {
                while (!close.IsCancellationRequested)
                {
                    string message = await ReadControl(buffer, close.Token).ConfigureAwait(false);
                    if (!message.StartsWith("peer ", StringComparison.Ordinal) || !ValidCode(message.Substring(5), 32, LowerHex))
                        throw new WebSocketException("Invalid relay guest response.");

                    if (guestSlots.Wait(0))
                        _ = ConnectGuest(message.Substring(5));
                }
            }
            catch (Exception exception) when (CostaWire.NetworkException(exception))
            {
            }
            finally
            {
                Volatile.Write(ref ended, 1);
            }
        }

        private async Task ConnectGuest(string ticket)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(close.Token);
                timeout.CancelAfter(TimeSpan.FromSeconds(5));
                var wire = new CostaWire(await Connect(new Uri(relay, "peer/" + ticket), timeout.Token).ConfigureAwait(false));
                lock (gate)
                {
                    if (disposed || incoming.Count >= CostaSession.MaxPlayers)
                        wire.Dispose();
                    else
                        incoming.Enqueue(wire);
                }
            }
            catch (Exception exception) when (CostaWire.NetworkException(exception))
            {
                // A guest can close before the host opens its side.
            }
            finally
            {
                guestSlots.Release();
            }
        }

        internal bool TryAccept(out CostaWire wire)
        {
            lock (gate)
                return incoming.TryDequeue(out wire);
        }

        internal void UpdateListing(string roomName, string hostName, bool isPublic, int players, int maxPlayers, bool locked, int protocol = 0, int mode = 0)
        {
            bool iniciarEnvio = false;
            lock (gate)
            {
                if (Code.Length == 0 || disposed || Ended || control.State != WebSocketState.Open) return;
                byte[] payload = Listing(roomName, hostName, isPublic, players, maxPlayers, locked, protocol, mode);
                // Guardar só a atualização mais recente. Se o envio anterior
                // estiver ocupado, a nova visibilidade não pode ser descartada.
                anuncioPendente = payload;
                ocultarAnuncio = isPublic
                    ? Listing(roomName, hostName, false, players, maxPlayers, locked, protocol, mode) : payload;
                if (!enviandoAnuncio)
                {
                    enviandoAnuncio = true;
                    iniciarEnvio = true;
                }
            }
            if (iniciarEnvio) _ = SendControlAsync();
        }

        private static byte[] Listing(string roomName, string hostName, bool isPublic, int players, int maxPlayers, bool locked, int protocol, int mode)
        {
            string name = roomName?.Trim().TrimStart('\u2063').TrimStart();
            if (string.IsNullOrEmpty(name))
                name = "Santa Luz";
            string json = UnityEngine.JsonUtility.ToJson(new RoomMeta
            {
                // Older relay deployments return the name but omit the locked field.
                name = locked ? LockedListingPrefix + name : name,
                host = string.IsNullOrWhiteSpace(hostName) ? "Jogador" : hostName.Trim(),
                @public = isPublic,
                locked = locked,
                players = Math.Max(1, players),
                maxPlayers = Math.Max(2, maxPlayers),
                protocol = protocol,
                mode = mode
            });
            return Encoding.UTF8.GetBytes("meta " + json);
        }

        private async Task SendControlAsync()
        {
            bool entrou = false;
            try
            {
                await controlSend.WaitAsync(close.Token).ConfigureAwait(false);
                entrou = true;
                while (true)
                {
                    byte[] payload;
                    lock (gate)
                    {
                        if (disposed || Ended || control.State != WebSocketState.Open || anuncioPendente == null)
                        {
                            anuncioPendente = null;
                            enviandoAnuncio = false;
                            return;
                        }
                        payload = anuncioPendente;
                        anuncioPendente = null;
                    }
                    await control.SendAsync(new ArraySegment<byte>(payload), WebSocketMessageType.Text, true, close.Token)
                        .ConfigureAwait(false);
                }
            }
            catch (Exception exception) when (CostaWire.NetworkException(exception) ||
                exception is ObjectDisposedException or InvalidOperationException)
            {
                lock (gate)
                {
                    anuncioPendente = null;
                    enviandoAnuncio = false;
                }
            }
            finally
            {
                if (entrou) controlSend.Release();
            }
        }

        private async Task EncerrarControleAsync(byte[] ocultar)
        {
            using var prazo = new CancellationTokenSource(TimeSpan.FromMilliseconds(800));
            try
            {
                await controlSend.WaitAsync(prazo.Token).ConfigureAwait(false);
                try
                {
                    if (control.State != WebSocketState.Open) return;
                    if (ocultar != null)
                        await control.SendAsync(new ArraySegment<byte>(ocultar), WebSocketMessageType.Text, true, prazo.Token).ConfigureAwait(false);
                    if (control.State == WebSocketState.Open)
                    {
                        byte[] closeCmd = Encoding.ASCII.GetBytes("close");
                        await control.SendAsync(new ArraySegment<byte>(closeCmd), WebSocketMessageType.Text, true, prazo.Token).ConfigureAwait(false);
                    }
                    if (control.State == WebSocketState.Open)
                        await control.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "room closed", prazo.Token).ConfigureAwait(false);
                }
                finally { controlSend.Release(); }
            }
            catch (Exception ex) when (CostaWire.NetworkException(ex) || ex is ObjectDisposedException or InvalidOperationException) { }
            finally
            {
                close.Cancel();
                control.Dispose();
            }
        }

        internal void FlushShutdown(int timeoutMs = 800)
        {
            Task pendente;
            lock (gate) pendente = encerramentoEmCurso;
            if (pendente == null || pendente.IsCompleted || timeoutMs <= 0) return;
            try { pendente.Wait(timeoutMs); }
            catch (Exception) { }
        }

        public void Dispose()
        {
            Task encerrar = null;
            lock (gate)
            {
                if (disposed)
                    return;
                disposed = true;
                anuncioPendente = null;
                while (incoming.TryDequeue(out var wire))
                    wire.Dispose();
                if (saidaVoluntaria && Code.Length != 0 && control.State == WebSocketState.Open)
                    encerrar = encerramentoEmCurso = EncerrarControleAsync(ocultarAnuncio);
            }
            if (encerrar == null)
            {
                close.Cancel();
                control.Dispose();
            }
        }
    }
}
