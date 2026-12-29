using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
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
        private const string MagicEncerrada="CL2ROOM-END";
        private const long MpsMaxAgeMs = 22000;
        private const long RelayMaxAgeMs = 12000;
        private const long LanMaxAgeMs = 5500;
        private const int MaxLanRooms = 128;
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(CostaInternetRoom.DiscoveryTimeout) };
        private static UdpClient sharedBroadcaster;

        // Filtro de descoberta, não autorização de entrada. Uma sala trancada
        // pode ter vaga real e continua acessível mediante a senha.
        internal static bool ExibirSala(RoomEntry sala,bool lan,int modo,bool soVagas,bool soAbertas=false) =>
            sala!=null&&sala.IsLan==lan&&(modo==0||sala.ModeId==modo)&&
            (!(soVagas||soAbertas)||sala.DadosValidos&&!sala.Incompativel&&!sala.Lotada)&&
            (!soAbertas||!sala.Locked);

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
            internal string InstanciaLan;
            internal long PulsoDoHostMps;
            private long lastSeen;
            internal long LastSeenMs
            {
                get => Interlocked.Read(ref lastSeen);
                set => Interlocked.Exchange(ref lastSeen, value);
            }
            // Zero significa anúncio antigo: a entrada manual continua disponível.
            internal int Protocol;
            internal int ModeId;
            internal bool DadosValidos => MaxPlayers is >= 2 and <= CostaSession.MaxPlayers &&
                Players > 0 && Players <= MaxPlayers && ModeId is >= 0 and <= 3;
            internal bool Lotada => DadosValidos && Players >= MaxPlayers;
            internal bool Incompativel => Protocol != 0 && Protocol != CostaSession.Protocol;
            internal bool ValidaEm(long agora)
            {
                long visto = LastSeenMs;
                return agora >= visto &&
                    agora - visto <= (IsLan ? LanMaxAgeMs : RelayEndpoint == CostaMpsRooms.Service
                        ? MpsMaxAgeMs : RelayMaxAgeMs) &&
                    (RelayEndpoint != CostaMpsRooms.Service ||
                        CostaMpsRooms.PulsoDoAnfitriaoValido(PulsoDoHostMps, agora));
            }

            internal bool Elegivel => DadosValidos && !Locked && Protocol == CostaSession.Protocol && !Lotada;
            internal int Ordem => !DadosValidos ? 5 : Incompativel ? 4 : Lotada ? 3 : Locked ? 2 : Elegivel ? 0 : 1;

            internal RoomEntry ComOcupacaoDe(RoomEntry relay)
            {
                // MPS conta membros MPS. O relay também vê convidados que vieram por código.
                // Não modificar o anúncio original: a outra fonte pode expirar em seguida.
                var combinado = (RoomEntry)MemberwiseClone();
                combinado.Locked |= relay.Locked;
                if (relay.MaxPlayers is >= 2 and <= CostaSession.MaxPlayers && relay.Players > 0)
                {
                    combinado.MaxPlayers = Math.Min(MaxPlayers, relay.MaxPlayers);
                    combinado.Players = Math.Max(Players, relay.Players);
                }
                if (Protocol == 0 || relay.Incompativel) combinado.Protocol = relay.Protocol;
                if (ModeId == 0) combinado.ModeId = relay.ModeId;
                if (ModeId != 0 && relay.ModeId != 0 && ModeId != relay.ModeId)
                    combinado.Protocol = -1;
                combinado.HostName = relay.HostName;
                return combinado;
            }
        }

        [Serializable]
        private sealed class LanBeacon
        {
            public string magic;
            public string instancia;
            public int protocol;
            public int mode;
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
            public int protocol;
            public int mode;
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
        // Só uma saída do mesmo anúncio cria esta memória curta para
        // ignorar datagramas atrasados. Outra instância pode entrar na hora.
        private readonly Dictionary<(string Chave,string Instancia),long> encerradasLan=new();
        private readonly List<(string Chave,string Instancia)> expiradasLan=new();
        private readonly List<RoomEntry> internetRooms = new();
        private readonly List<RoomEntry> mpsRooms = new();
        private readonly List<RoomEntry> mergedRooms = new();
        private readonly Dictionary<(string, Uri), int> posicoes = new();
        private readonly HashSet<string> codigosDaConsultaCompleta = new(StringComparer.Ordinal);
        // Uma consulta que comprovou a ausência de uma sala refuta aquele
        // pulso MPS, não todos os futuros anúncios do mesmo código.
        private readonly Dictionary<(string,Uri),long> pulsosRefutados=new();
        private readonly List<(string,Uri)> pulsosParaRemover=new();
        private long consultaCompletaDoRelayEm = -1;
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
        private volatile bool listening;
        private volatile bool refreshingMps;
        private volatile bool refreshingInternet;
        private float nextInternetPoll, proximaTentativaLan;
        private float nextMpsPoll;
        private string lastInternetStatus = "";

        internal bool RefreshingInternet => refreshingInternet;
        internal bool ConsultaEmAndamento => refreshingInternet || refreshingMps;
        internal bool ProcurandoLan => listening;
        internal string InternetStatus
        {
            get { lock (gate) return lastInternetStatus; }
        }

        private static string NormalizarInstanciaLan(string valor)=>
            Guid.TryParseExact(valor,"N",out Guid id)&&id!=Guid.Empty?id.ToString("N"):null;

        internal static string MensagemDeEncerramentoLan(int porta,int protocolo,string instancia)
        {
            string id=NormalizarInstanciaLan(instancia);
            if(porta is <1 or >65535||protocolo<=0||id==null)return null;
            return JsonUtility.ToJson(new LanBeacon{magic=MagicEncerrada,port=porta,protocol=protocolo,instancia=id});
        }
        internal static void BroadcastClosedLan(int porta,int protocolo,string instancia)
        {
            try
            {
                string json=MensagemDeEncerramentoLan(porta,protocolo,instancia);
                if(json==null)return;
                sharedBroadcaster??=new UdpClient(AddressFamily.InterNetwork){EnableBroadcast=true};
                byte[] bytes=Encoding.UTF8.GetBytes(json);
                sharedBroadcaster.Send(bytes,bytes.Length,new IPEndPoint(IPAddress.Broadcast,DiscoveryPort));
            }
            catch(Exception ex) when(ex is SocketException or ObjectDisposedException or InvalidOperationException or
                PlatformNotSupportedException or UnauthorizedAccessException or ArgumentException){ }
        }

        internal static void BroadcastHost(string roomName, string hostName, int tcpPort, int players, int maxPlayers, int protocol, bool locked = false, int mode = 0,string instancia=null)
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
                    magic=Magic,
                    instancia=NormalizarInstanciaLan(instancia),
                    protocol=protocol,
                    mode = mode,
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

        internal void EnsureListening()=>EnsureListening(Time.unscaledTime);
        internal void EnsureListening(float agora)
        {
            if(disposed||listening||agora<proximaTentativaLan)return;
            proximaTentativaLan=agora+4f;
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
                    consultaCompletaDoRelayEm = -1;
                    pulsosRefutados.Clear();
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
            vagas is >= 2 and <= CostaSession.MaxPlayers && pessoas > 0 && pessoas <= vagas ? pessoas : -1;

        internal static string DiagnosticoDeVersao(int protocolo, bool pt) =>
            protocolo < 0 ? (pt ? "Anúncios da sala conflitantes. Atualize." : "Conflicting room listings. Refresh.") :
            pt ? $"Versão diferente: sala {protocolo} / você {CostaSession.Protocol}" :
                $"Version differs: room {protocolo} / you {CostaSession.Protocol}";

        private static int CompareRooms(RoomEntry a, RoomEntry b)
        {
            int ordem = a.Ordem.CompareTo(b.Ordem);
            if (ordem != 0) return ordem;
            int lanCmp = b.IsLan.CompareTo(a.IsLan);
            if (lanCmp != 0) return lanCmp;
            // Prioriza companhia, sem escolher uma sala já lotada. Desempate estável
            // evita que a lista troque de posição entre o toque e a confirmação.
            int pessoas = b.Players.CompareTo(a.Players);
            return pessoas != 0 ? pessoas : string.CompareOrdinal(a.Key, b.Key);
        }

        private static bool TryLegacyKey(string code, string relay, out (string, Uri) key)
        {
            if (!string.IsNullOrEmpty(code) && CostaInternetRoom.TryEndpoint(relay, out Uri endpoint))
            {
                key = (code.ToUpperInvariant(), endpoint);
                return true;
            }
            key = default;
            return false;
        }

        // A busca rápida usa somente a própria LAN ou o relay configurado.
        // Convites, salas antigas sem protocolo e servidores personalizados ainda
        // podem ser escolhidos explicitamente. O anfitrião sempre decide a admissão.
        internal static RoomEntry EscolherPartida(List<RoomEntry> opcoes, int modo, string servidor, long agora)
        {
            CostaInternetRoom.TryEndpoint(servidor, out var esperado);
            RoomEntry melhor = null;
            foreach (var sala in opcoes)
            {
                if (!sala.Elegivel || !sala.ValidaEm(agora) || modo != 0 && sala.ModeId != modo)
                    continue;
                if (!sala.IsLan && (esperado == null ||
                    !CostaInternetRoom.TryEndpoint(sala.LegacyRelay ?? sala.RelayEndpoint, out var destino) ||
                    !esperado.Equals(destino)))
                    continue;
                if (melhor == null || CompareRooms(sala, melhor) < 0) melhor = sala;
            }
            return melhor;
        }

        internal enum FalhaDaRevalidacao { Nenhuma, Ausente, Expirada, Dados, Rota, Versao, Lotada, Modo, Senha }

        internal static RoomEntry Revalidar(List<RoomEntry> opcoes, RoomEntry alvo, long agora) =>
            Revalidar(opcoes, alvo, agora, out _);

        internal static RoomEntry Revalidar(List<RoomEntry> opcoes, RoomEntry alvo, long agora,
            out FalhaDaRevalidacao falha)
        {
            falha = FalhaDaRevalidacao.Ausente;
            if (alvo == null) return null;
            foreach (var sala in opcoes)
            {
                if (sala.Key != alvo.Key) continue;
                if (sala.Address != alvo.Address || sala.Port != alvo.Port ||
                    sala.RelayEndpoint != alvo.RelayEndpoint || sala.LegacyCode != alvo.LegacyCode ||
                    sala.LegacyRelay!=alvo.LegacyRelay||sala.IsLan&&sala.InstanciaLan!=alvo.InstanciaLan)
                    falha = FalhaDaRevalidacao.Rota;
                else if (!sala.ValidaEm(agora)) falha = FalhaDaRevalidacao.Expirada;
                // O sentinel negativo representa metadados inválidos ou
                // contraditórios entre anúncios, não uma build diferente.
                else if (!sala.DadosValidos||sala.Protocol<0) falha=FalhaDaRevalidacao.Dados;
                else if (sala.Protocol != alvo.Protocol || sala.Incompativel) falha = FalhaDaRevalidacao.Versao;
                else if (sala.Lotada) falha = FalhaDaRevalidacao.Lotada;
                else if (sala.ModeId != alvo.ModeId) falha = FalhaDaRevalidacao.Modo;
                else if (sala.Locked != alvo.Locked) falha = FalhaDaRevalidacao.Senha;
                else
                {
                    falha = FalhaDaRevalidacao.Nenhuma;
                    return sala;
                }
            }
            return null;
        }

        internal static void Mesclar(List<RoomEntry> resultado, List<RoomEntry> mps, List<RoomEntry> peloRelay,
            Dictionary<(string, Uri), int> indices, Uri relayConsultado = null,
            HashSet<string> codigosConfirmados = null,
            Dictionary<(string,Uri),long> refutados=null)
        {
            indices.Clear();
            // O MPS só anuncia salas públicas deste transporte. Se /rooms foi
            // consultado com sucesso e está completo, ausência no mesmo relay
            // significa que ela não está disponível para a lista pública (fechada,
            // lotada ou migrando). Não extrapole o resultado a outro servidor.
            if (relayConsultado != null && codigosConfirmados != null)
            {
                codigosConfirmados.Clear();
                foreach (RoomEntry sala in peloRelay)
                    if (TryLegacyKey(sala.Address, sala.RelayEndpoint, out var chave) &&
                        relayConsultado.Equals(chave.Item2))
                        codigosConfirmados.Add(chave.Item1);
            }
            foreach (RoomEntry sala in mps)
            {
                if (!TryLegacyKey(sala.LegacyCode, sala.LegacyRelay, out var chave)) continue;
                bool consultada=relayConsultado!=null&&codigosConfirmados!=null&&relayConsultado.Equals(chave.Item2);
                if(consultada&&!codigosConfirmados.Contains(chave.Item1))
                {
                    if(refutados!=null)
                    {
                        if(refutados.TryGetValue(chave,out long previa))
                            refutados[chave]=Math.Max(previa,sala.PulsoDoHostMps);
                        else if(refutados.Count<MaxInternetRooms*2)
                            refutados.Add(chave,sala.PulsoDoHostMps);
                    }
                    continue;
                }
                if(refutados!=null&&refutados.TryGetValue(chave,out long pulsoRefutado))
                {
                    if(!consultada&&sala.PulsoDoHostMps<=pulsoRefutado)continue;
                    refutados.Remove(chave);
                }
                if (!indices.TryGetValue(chave, out int indice))
                {
                    indices.Add(chave, resultado.Count);
                    resultado.Add(sala);
                }
                else
                {
                    var anterior = resultado[indice];
                    // No mesmo transporte, o anúncio do anfitrião que pulsou por último
                    // substitui uma sessão MPS antiga. Preserve ordem estável em empates.
                    if (sala.PulsoDoHostMps != anterior.PulsoDoHostMps)
                        resultado[indice] = sala.PulsoDoHostMps > anterior.PulsoDoHostMps ? sala : anterior;
                    else
                        resultado[indice] = string.CompareOrdinal(sala.Key, anterior.Key) < 0
                            ? sala.ComOcupacaoDe(anterior) : anterior.ComOcupacaoDe(sala);
                }
            }
            foreach (RoomEntry sala in peloRelay)
            {
                if (!TryLegacyKey(sala.Address, sala.RelayEndpoint, out var chave)) continue;
                if (indices.TryGetValue(chave, out int indice))
                {
                    var anterior = resultado[indice];
                    if (anterior.RelayEndpoint == CostaMpsRooms.Service)
                        resultado[indice] = anterior.ComOcupacaoDe(sala);
                    else if (sala.LastSeenMs > anterior.LastSeenMs)
                        resultado[indice] = sala;
                }
                else
                {
                    indices.Add(chave, resultado.Count);
                    resultado.Add(sala);
                }
            }
            resultado.Sort(RoomOrder);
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
                    mergedRooms.Clear();
                    mergedRooms.AddRange(lanRooms.Values);
                    Mesclar(mergedRooms, mpsRooms, internetRooms, posicoes,
                        consultaCompletaDoRelayEm >= 0 ? selectedRelay : null,codigosDaConsultaCompleta,pulsosRefutados);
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
            if (consultaCompletaDoRelayEm >= 0 && (now < consultaCompletaDoRelayEm ||
                now - consultaCompletaDoRelayEm > RelayMaxAgeMs))
            {
                consultaCompletaDoRelayEm = -1;
                roomsDirty = true;
            }
            for (int i = internetRooms.Count - 1; i >= 0; i--)
                if (!internetRooms[i].ValidaEm(now))
                {
                    internetRooms.RemoveAt(i);
                    roomsDirty = true;
                }
            for (int i = mpsRooms.Count - 1; i >= 0; i--)
                if (!mpsRooms[i].ValidaEm(now))
                {
                    mpsRooms.RemoveAt(i);
                    roomsDirty = true;
                }
            pulsosParaRemover.Clear();
            foreach(var prova in pulsosRefutados)
                if(!CostaMpsRooms.PulsoDoAnfitriaoValido(prova.Value,now))
                    pulsosParaRemover.Add(prova.Key);
            foreach(var chave in pulsosParaRemover)pulsosRefutados.Remove(chave);
            PrunarEncerradasLan(now);
            expiredLanKeys.Clear();
            foreach (var room in lanRooms)
                if (!room.Value.ValidaEm(now))
                    expiredLanKeys.Add(room.Key);
            foreach (string key in expiredLanKeys)
            {
                lanRooms.Remove(key);
                roomsDirty = true;
            }
        }

        private void PrunarEncerradasLan(long agora)
        {
            expiradasLan.Clear();
            foreach(var sala in encerradasLan)
                if(agora>=sala.Value||agora<sala.Value-LanMaxAgeMs)expiradasLan.Add(sala.Key);
            foreach(var chave in expiradasLan)encerradasLan.Remove(chave);
        }

        private void LembrarEncerramentoLan(string chave,string instancia,long agora)
        {
            if(instancia==null)return;
            PrunarEncerradasLan(agora);
            // A memória é curta e limitada, inclusive se a saída chegar
            // antes do primeiro anúncio do mesmo host.
            if(encerradasLan.Count<MaxLanRooms)
                encerradasLan.TryAdd((chave,instancia),agora+LanMaxAgeMs);
        }

        private async Task ReceiveLanLoop(CancellationToken token)
        {
            var socket = listener;
            if (socket == null)
                return;
            int falhasDeSocket = 0;
            try
            {
                while (!token.IsCancellationRequested)
                {
                    UdpReceiveResult result;
                    try
                    {
                        result = await socket.ReceiveAsync().ConfigureAwait(false);
                        falhasDeSocket = 0;
                    }
                    catch (ObjectDisposedException) { break; }
                    catch (InvalidOperationException) { break; }
                    catch (SocketException)
                    {
                        if (token.IsCancellationRequested || ++falhasDeSocket >= 3) break;
                        await Task.Delay(250).ConfigureAwait(false);
                        continue;
                    }

                    // Um pacote malformado não bloqueia o restante da fila UDP
                    // nem conta como falha do socket.
                    try
                    {
                        if (result.Buffer == null || result.Buffer.Length == 0 || result.Buffer.Length > 512)
                            continue;
                        string text = Encoding.UTF8.GetString(result.Buffer);
                        LanBeacon beacon = JsonUtility.FromJson<LanBeacon>(text);
                        // Uma versão diferente deve aparecer com diagnóstico, não
                        // sumir da lista. A busca e a admissão continuam bloqueadas.
                        if(beacon==null||beacon.magic!=Magic&&beacon.magic!=MagicEncerrada||beacon.protocol<=0||
                            beacon.port is <1 or >65535)continue;
                        string instancia=NormalizarInstanciaLan(beacon.instancia);
                        string ip = result.RemoteEndPoint.Address.ToString();
                        string key = $"lan:{ip}:{beacon.port}";
                        lock (gate)
                        {
                            if (disposed || token.IsCancellationRequested)
                                return;
                            long agora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                            bool nova=!lanRooms.TryGetValue(key,out RoomEntry existing);
                            if(beacon.magic==MagicEncerrada)
                            {
                                if(!nova&&instancia!=null&&existing.InstanciaLan==instancia&&existing.Protocol==beacon.protocol)
                                {
                                    lanRooms.Remove(key);
                                    roomsDirty=true;
                                }
                                // Mesmo que o primeiro anúncio ainda esteja na rede,
                                // a saída desta instância não pode ser revertida.
                                if(nova||existing.InstanciaLan==instancia&&existing.Protocol==beacon.protocol)
                                    LembrarEncerramentoLan(key,instancia,agora);
                                continue;
                            }
                            if(instancia!=null&&encerradasLan.TryGetValue((key,instancia),out long ate)&&
                                agora<ate&&agora>=ate-LanMaxAgeMs)continue;
                            if (nova && lanRooms.Count >= MaxLanRooms)
                            {
                                PruneStaleRooms(agora);
                                if (lanRooms.Count >= MaxLanRooms) continue;
                            }
                            bool changed=nova||existing.InstanciaLan!=instancia||existing.Protocol!=beacon.protocol||existing.ModeId!=beacon.mode
                                || existing.Name != (string.IsNullOrWhiteSpace(beacon.name) ? "Santa Luz" : beacon.name)
                                || existing.HostName != (string.IsNullOrWhiteSpace(beacon.host) ? null : beacon.host)
                                || existing.Players != Ocupacao(beacon.players, beacon.maxPlayers)
                                || existing.MaxPlayers != beacon.maxPlayers || existing.Locked != beacon.locked;
                            if (!changed)
                            {
                                existing.LastSeenMs = agora;
                                continue;
                            }
                            // Um reinício na mesma porta aposenta o ID anterior.
                            // O pulso antigo pode chegar depois sem apagar o novo.
                            if(!nova&&instancia!=null&&existing.InstanciaLan!=instancia)
                                LembrarEncerramentoLan(key,existing.InstanciaLan,agora);
                            roomsDirty = true;
                            lanRooms[key] = new RoomEntry
                            {
                                Key = key,
                                Name = string.IsNullOrWhiteSpace(beacon.name) ? "Santa Luz" : beacon.name,
                                HostName = string.IsNullOrWhiteSpace(beacon.host) ? null : beacon.host,
                                Players = Ocupacao(beacon.players, beacon.maxPlayers),
                                MaxPlayers = beacon.maxPlayers,
                                IsLan=true,
                                InstanciaLan=instancia,
                                Protocol=beacon.protocol,
                                ModeId = beacon.mode,
                                Locked = beacon.locked,
                                Address = ip,
                                Port = beacon.port,
                                RelayEndpoint = null,
                                LastSeenMs = agora
                            };
                        }
                    }
                    catch (ArgumentException) { }
                }
            }
            finally
            {
                lock (gate)
                {
                    if (ReferenceEquals(listener, socket))
                    {
                        listener = null;
                        // Não há mais interface observada para confirmar esses
                        // endereços. A próxima escuta volta a descobrir salas vivas.
                        if (lanRooms.Count != 0)
                        {
                            lanRooms.Clear();
                            roomsDirty = true;
                        }
                        listening = false;
                    }
                }
                socket.Dispose();
            }
        }

        private async Task FetchInternetRoomsAsync(Uri wsUri, CancellationTokenSource request)
        {
            try
            {
                request.CancelAfter(TimeSpan.FromSeconds(CostaInternetRoom.DiscoveryTimeout));
                using var response = await Http.GetAsync(CostaInternetRoom.HttpEndpoint(wsUri, "/rooms"),
                    HttpCompletionOption.ResponseHeadersRead, request.Token).ConfigureAwait(false);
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
                // Resposta truncada ou formato inesperado não é prova de ausência.
                bool completa = parsed?.rooms != null && parsed.rooms.Length <= MaxInternetRooms;
                long consultadoEm = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                if (parsed?.rooms != null)
                {
                    var seenCodes = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var dto in parsed.rooms)
                    {
                        if (fresh.Count >= MaxInternetRooms)
                            break;
                        string code = dto?.code?.Trim().ToUpperInvariant();
                        if (!CostaInternetRoom.ValidCode(code, 10, CostaInternetRoom.UpperHex))
                        {
                            completa = false;
                            continue;
                        }
                        if (!seenCodes.Add(code)) continue;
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
                            Protocol = dto.protocol,
                            ModeId = dto.mode,
                            Locked = dto.locked || markedLocked,
                            Address = code,
                            Port = 0,
                            RelayEndpoint = wsUri.AbsoluteUri,
                            LastSeenMs = consultadoEm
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
                    consultaCompletaDoRelayEm = completa ? consultadoEm : -1;
                    lastInternetStatus = "";
                }
            }
            catch
            {
                lock (gate)
                {
                    if (disposed || !ReferenceEquals(internetCancel, request))
                        return;
                    // Falha de transporte não contradiz a última consulta
                    // completa. O relógio de validade continua expirando os
                    // anúncios; não restaure fantasmas só porque o GET falhou.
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
                    long agora = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                    foreach (ISessionInfo session in result.Sessions)
                    {
                    // O campo LockedProperty protege a entrada no jogo. Já uma
                    // trava ou senha do próprio MPS exige outro fluxo de admissão.
                    if (session == null || session.IsLocked || session.HasPassword ||
                        string.IsNullOrWhiteSpace(session.Id) || session.Properties == null
                        || !session.Properties.TryGetValue(CostaMpsRooms.RelayProperty, out SessionProperty relay)
                        || !session.Properties.TryGetValue(CostaMpsRooms.CodeProperty, out SessionProperty code)
                        || !CostaInternetRoom.TryEndpoint(relay?.Value, out _)
                        || !CostaInternetRoom.ValidCode(code?.Value, 10, CostaInternetRoom.UpperHex)
                        // Uma resposta MPS nova não prova que o processo do anfitrião está vivo.
                        // Salas antigas continuam acessíveis por convite direto, ou pelo próprio relay.
                        || !session.Properties.TryGetValue(CostaMpsRooms.HostPulseProperty, out var pulso)
                        || !CostaMpsRooms.TentarLerPulso(pulso?.Value, agora, out long visto))
                        continue;

                    bool locked = session.Properties.TryGetValue(CostaMpsRooms.LockedProperty, out SessionProperty lockProperty)
                        && lockProperty?.Value == "1";
                    session.Properties.TryGetValue(CostaMpsRooms.ProtocolProperty, out var protocolo);
                    session.Properties.TryGetValue(CostaMpsRooms.ModeProperty, out var modo);
                    fresh.Add(new RoomEntry
                    {
                        Key = "mps:" + session.Id,
                        Protocol = protocolo == null ? 0 : int.TryParse(protocolo.Value, NumberStyles.None,
                            CultureInfo.InvariantCulture, out int valor) && valor > 0 ? valor : -1,
                        ModeId = int.TryParse(modo?.Value, NumberStyles.None, CultureInfo.InvariantCulture, out int id) ? id : 0,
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
                        PulsoDoHostMps = visto,
                        LastSeenMs = agora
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

        internal void MarcarSalaEncerrada(string codeOrAddress, string relayEndpoint)
        {
            if (string.IsNullOrWhiteSpace(codeOrAddress)) return;
            string code = codeOrAddress.Trim().ToUpperInvariant();
            CostaInternetRoom.TryEndpoint(relayEndpoint, out Uri endpoint);
            lock (gate)
            {
                if (disposed) return;
                bool changed = false;
                for (int i = internetRooms.Count - 1; i >= 0; i--)
                {
                    var sala = internetRooms[i];
                    if (string.Equals(sala.Address, code, StringComparison.OrdinalIgnoreCase) &&
                        (endpoint == null || (CostaInternetRoom.TryEndpoint(sala.RelayEndpoint, out Uri r) && endpoint.Equals(r))))
                    {
                        internetRooms.RemoveAt(i);
                        changed = true;
                    }
                }
                for (int i = mpsRooms.Count - 1; i >= 0; i--)
                {
                    var sala = mpsRooms[i];
                    bool match = string.Equals(sala.Address, codeOrAddress, StringComparison.OrdinalIgnoreCase) ||
                                 string.Equals(sala.LegacyCode, code, StringComparison.OrdinalIgnoreCase);
                    if (match && (endpoint == null || (TryLegacyKey(sala.LegacyCode, sala.LegacyRelay, out var chave) && endpoint.Equals(chave.Item2))))
                    {
                        if (TryLegacyKey(sala.LegacyCode, sala.LegacyRelay, out var chaveMps))
                            pulsosRefutados[chaveMps] = sala.PulsoDoHostMps;
                        mpsRooms.RemoveAt(i);
                        changed = true;
                    }
                }
                if (changed) roomsDirty = true;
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
