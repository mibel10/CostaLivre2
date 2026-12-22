using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using kcp2k;

namespace CostaLivre
{
    internal sealed partial class CostaNorayRoom : IDisposable
    {
        internal const string Service = "noray";
        private const string PublicHost = "foxssake.studio";
        private const int ControlPort = 8890;
        private const int RegistrationPort = 8809;
        private const int Mtu = 1200;
        private static readonly byte[] Handshake = Encoding.ASCII.GetBytes("$rwx");

        private readonly TcpClient control = new(AddressFamily.InterNetwork);
        private readonly UdpClient udp = new(new IPEndPoint(IPAddress.Any, 0));
        private readonly ConcurrentQueue<CostaWire> guests = new();
        private readonly ConcurrentQueue<int> announced = new();
        private readonly Dictionary<int, Peer> peers = new();
        private readonly List<int> expired = new();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly byte[] payload = new byte[CostaWire.Limit + 4];
        private IPAddress address;
        private NetworkStream stream;
        private int ended;
        private int disposed;
        internal bool Ended => Volatile.Read(ref ended) != 0;
        internal string Code { get; private set; } = "";

        private sealed class Peer
        {
            internal Kcp Channel;
            internal Func<byte[], int, int, int> Enviar;
            internal CostaWire Wire;
            internal long LastPacket;
            internal long PrazoRecusa;
            internal long NextHandshake;
        }

        internal static bool TryCode(string invite, out string id)
        {
            id = "";
            if (invite == null || !invite.StartsWith("CL2N-", StringComparison.OrdinalIgnoreCase))
                return false;
            string candidate = invite.Substring(5);
            if (!ValidId(candidate))
                return false;
            id = candidate;
            return true;
        }

        private static bool ValidId(string value)
        {
            if (value.Length is < 1 or > 128)
                return false;
            foreach (char c in value)
                if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-' or '_'))
                    return false;
            return true;
        }

        internal async Task<CostaWire> Connect(bool host, string target, int localPort, CancellationToken token)
        {
            using (token.Register(Dispose))
            {
                await control.ConnectAsync(PublicHost, ControlPort).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                address = ((IPEndPoint)control.Client.RemoteEndPoint).Address;
                stream = control.GetStream();
                await SendCommand("register-host", token).ConfigureAwait(false);
                var reader = new StreamReader(stream, Encoding.ASCII, false, 256, leaveOpen: true);
                string id = "", privateId = "";
                while (id.Length == 0 || privateId.Length == 0)
                {
                    string line = await ReadCommand(reader).ConfigureAwait(false);
                    if (line.StartsWith("set-oid ", StringComparison.Ordinal))
                        id = line.Substring(8);
                    if (line.StartsWith("set-pid ", StringComparison.Ordinal))
                        privateId = line.Substring(8);
                }
                if (!ValidId(id) || !ValidId(privateId))
                    throw new IOException("Invalid Noray registration.");

                await RegisterUdp(privateId, token).ConfigureAwait(false);
                if (host)
                {
                    CostaWire local = await CostaWire.ConnectTcp(IPAddress.Loopback, localPort, token).ConfigureAwait(false);
                    Code = "CL2N-" + id;
                    // Transfer ownership of the reader to the room loop.
                    Observe(ReadPorts(reader), "ReadPorts(host)");
                    Observe(Run(), "Run(host)");
                    return local;
                }

                await SendCommand("connect-relay " + target, token).ConfigureAwait(false);
                int port;
                while ((port = RelayPort(await ReadCommand(reader).ConfigureAwait(false))) == 0)
                    token.ThrowIfCancellationRequested();
                reader.Dispose();
                Peer peer = AddPeer(port);
                Observe(Run(), "Run(client)");
                return peer.Wire;
            }
        }

        private async Task RegisterUdp(string privateId, CancellationToken token)
        {
            byte[] registration = Encoding.ASCII.GetBytes(privateId);
            var registry = new IPEndPoint(address, RegistrationPort);
            while (true)
            {
                token.ThrowIfCancellationRequested();
                udp.Send(registration, registration.Length, registry);
                await Task.Delay(160, token).ConfigureAwait(false);
                while (udp.Available > 0)
                {
                    IPEndPoint origin = null;
                    byte[] response = udp.Receive(ref origin);
                    if (registry.Equals(origin) && response.Length == 2 && response[0] == 'O' && response[1] == 'K')
                        return;
                }
            }
        }

        private Task SendCommand(string command, CancellationToken token)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(command + "\n");
            return stream.WriteAsync(bytes, 0, bytes.Length, token);
        }

        private static async Task<string> ReadCommand(StreamReader reader)
        {
            // Leitura limitada: antes do '\n' só até o buffer; tolera '\r' final e barra >256.
            char[] buffer = new char[258];
            char[] single = new char[1];
            int length = 0;
            while (true)
            {
                if (await reader.ReadAsync(single, 0, 1).ConfigureAwait(false) == 0)
                    throw new IOException("Noray could not complete the connection.");
                if (single[0] == '\n')
                    break;
                if (length >= buffer.Length)
                    throw new IOException("Noray could not complete the connection.");
                buffer[length++] = single[0];
            }
            if (length > 0 && buffer[length - 1] == '\r')
                length--;
            string line = new string(buffer, 0, length);
            if (line.Length > 256 || line.StartsWith("error ", StringComparison.Ordinal))
                throw new IOException("Noray could not complete the connection.");
            return line;
        }

        private static int RelayPort(string line) => line.StartsWith("connect-relay ", StringComparison.Ordinal)
            && int.TryParse(line.Substring(14), out int port) && port is > 0 and <= 65535 ? port : 0;

        private async Task ReadPorts(StreamReader reader)
        {
            using (reader)
            {
                try
                {
                    while (!Ended)
                    {
                        int port = RelayPort(await ReadCommand(reader).ConfigureAwait(false));
                        if (port != 0 && announced.Count < CostaSession.MaxPlayers)
                            announced.Enqueue(port);
                    }
                }
                catch (Exception error) when (CostaWire.NetworkException(error))
                {
                    Dispose();
                }
                catch (Exception error)
                {
                    UnityEngine.Debug.LogWarning($"[CostaNorayRoom] ReadPorts failed: {error}");
                    Dispose();
                }
            }
        }

        internal static Kcp CriarCanal(Action<byte[], int> enviar)
        {
            var channel = new Kcp(0x434C324E, enviar);
            channel.SetMtu(Mtu);
            channel.SetNoDelay(1, 20, 2, false);
            // Kcp clamps rcv_wnd to at least WND_RCV (128); keep send window modest for relay backpressure.
            channel.SetWindowSize(64, (uint)Kcp.WND_RCV);
            return channel;
        }

        // O KCP não troca snapshots que já fragmentou. Sob perda, deixar os
        // seguintes no CostaWire (que mantém o mais novo) até o canal escoar.
        // Até duas janelas, com piso para comandos e o teto anterior de 64.
        internal static int LimiteDaFila(Kcp channel) => (int)Math.Min(64u, Math.Max(8u, 2u * channel.cwnd));

        // Sem nova admissão após a recusa: só aguarda o ACK confiável ou
        // prazo curto. Um cliente silencioso não retém o transporte.
        internal static bool EncerrarRecusa(CostaWire wire,Kcp canal,long agora,ref long prazo)
        {
            if(!wire.RecusandoDatagrama)return false;
            if(prazo==0)prazo=agora+6000;
            return wire.RecusaDatagramaEnviada&&canal.WaitSnd==0||agora>=prazo;
        }

        internal enum AcaoDoAnuncio { Ignorar,Aceitar,RecusarLotada }
        // Até 15 transportes úteis e dois temporários para entregar
        // a recusa. Não cria uma vaga extra nem envia o par à sessão.
        internal static AcaoDoAnuncio ClassificarAnuncio(int ativos,int total)
        {
            int max=CostaSession.MaxPlayers-1;
            if(ativos<0||total<ativos||total>=max+2)return AcaoDoAnuncio.Ignorar;
            return ativos<max?AcaoDoAnuncio.Aceitar:AcaoDoAnuncio.RecusarLotada;
        }

        private Peer AddPeer(int port)
        {
            var endpoint = new IPEndPoint(address, port);
            var channel = CriarCanal((bytes, length) => udp.Send(bytes, length, endpoint));
            var peer = new Peer { Channel = channel, Enviar = channel.Send, Wire = new CostaWire(), LastPacket = clock.ElapsedMilliseconds };
            peers.Add(port, peer);
            return peer;
        }

        // Só Run escreve em payload. Input copia cada segmento antes de voltar,
        // e ReceiveDatagram materializa a string antes da próxima leitura.
        // Nunca comparar ou entregar o restante do pacote anterior.
        private int ReceberUdp(Socket receptor, ref EndPoint remetente)
        {
            try
            {
                return receptor.ReceiveFrom(payload, ref remetente);
            }
            catch (SocketException erro) when (erro.SocketErrorCode == SocketError.MessageSize)
            {
                // Windows rejeita o datagrama maior que o buffer. Em sistemas
                // que truncam, o tamanho retornado supera a MTU e também é ignorado.
                return 0;
            }
        }

        private async Task Run()
        {
            try
            {
                Socket receptor = udp.Client;
                EndPoint remetente = new IPEndPoint(IPAddress.Any, 0);
                while (!Ended)
                {
                    long now = clock.ElapsedMilliseconds;
                    while (announced.TryDequeue(out int port))
                    {
                        if(peers.ContainsKey(port))continue;
                        int ativos=0;
                        foreach(var p in peers.Values)
                            if(!p.Wire.Closed&&!p.Wire.RecusandoDatagrama)ativos++;
                        var acao=ClassificarAnuncio(ativos,peers.Count);
                        if(acao==AcaoDoAnuncio.Ignorar)continue;
                        var novo=AddPeer(port);
                        if(acao==AcaoDoAnuncio.Aceitar)guests.Enqueue(novo.Wire);
                        else
                            _=novo.Wire.Reject("{\"type\":\"full\",\"protocol\":"+
                                CostaSession.Protocol.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");

                    }
                    for (int count = 0; count < 128 && udp.Available > 0; count++)
                    {
                        int tamanho = ReceberUdp(receptor, ref remetente);
                        if (tamanho is <= 0 or > Mtu || remetente is not IPEndPoint origin ||
                            !origin.Address.Equals(address) || !peers.TryGetValue(origin.Port, out Peer peer))
                            continue;
                        if (payload.AsSpan(0, tamanho).SequenceEqual(Handshake))
                        {
                            peer.LastPacket = now;
                            continue;
                        }
                        if (tamanho >= 24 && peer.Channel.Input(payload, 0, tamanho) == 0)
                        {
                            peer.LastPacket = now;
                            peer.NextHandshake = long.MaxValue;
                        }
                    }

                    expired.Clear();
                    foreach (var entry in peers)
                    {
                        Peer peer = entry.Value;
                        if (peer.Wire.Closed || peer.Channel.state < 0 || now - peer.LastPacket > 12000 || peer.Channel.WaitSnd > 256 ||
                            EncerrarRecusa(peer.Wire,peer.Channel,now,ref peer.PrazoRecusa))
                        {
                            peer.Wire.Dispose();
                            expired.Add(entry.Key);
                            continue;
                        }
                        if (now >= peer.NextHandshake)
                        {
                            udp.Send(Handshake, Handshake.Length, new IPEndPoint(address, entry.Key));
                            peer.NextHandshake = now + 125;
                        }
                        int limite = LimiteDaFila(peer.Channel);
                        for (int i = 0; i < 8 && peer.Channel.WaitSnd < limite; i++)
                        {
                            try
                            {
                                if (!peer.Wire.EnviarDatagrama(peer.Enviar)) break;
                            }
                            catch (Exception error)
                            {
                                UnityEngine.Debug.LogWarning($"[CostaNorayRoom] Send failed for peer {entry.Key}: {error}");
                                peer.Wire.Dispose();
                                break;
                            }
                        }
                        peer.Channel.Update((uint)now);
                        while (peer.Channel.PeekSize() > 0)
                        {
                            int size = peer.Channel.Receive(payload, payload.Length);
                            if (size <= 0 || !peer.Wire.ReceiveDatagram(payload, size))
                            {
                                peer.Wire.Dispose();
                                break;
                            }
                        }
                    }
                    foreach (int port in expired)
                        peers.Remove(port);
                    if (Code.Length == 0 && peers.Count == 0)
                        return;
                    await Task.Delay(12).ConfigureAwait(false);
                }
            }
            catch (Exception error) when (CostaWire.NetworkException(error))
            {
            }
            catch (Exception error)
            {
                UnityEngine.Debug.LogWarning($"[CostaNorayRoom] Run failed: {error}");
            }
            finally
            {
                foreach (Peer peer in peers.Values)
                    peer.Wire.Dispose();
                DisposeGuests();
                Dispose();
            }
        }

        internal bool TryAccept(out CostaWire wire) => guests.TryDequeue(out wire);
        private static void Observe(Task task, string label)
        {
            if (task == null)
                return;
            task.ContinueWith(t =>
            {
                Exception error = t.Exception?.GetBaseException() ?? t.Exception;
                UnityEngine.Debug.LogWarning($"[CostaNorayRoom] {label}: {error}");
            }, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        }

        private void DisposeGuests()
        {
            while (guests.TryDequeue(out CostaWire wire))
                wire?.Dispose();
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
                return;
            Volatile.Write(ref ended, 1);
            DisposeGuests();
            control.Dispose();
            udp.Dispose();
        }
    }
}
