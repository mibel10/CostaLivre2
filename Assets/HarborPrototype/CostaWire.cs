using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CostaLivre
{
    internal sealed class CostaWire : IDisposable
    {
        internal const int Limit = 32768;
        private readonly bool datagram;
        private readonly TcpClient client;
        private readonly NetworkStream stream;
        private readonly ClientWebSocket websocket;
        private readonly ConcurrentQueue<(string texto, int payload)> incoming = new();
        private readonly ConcurrentQueue<byte[]> outgoing = new();
        private readonly SemaphoreSlim pending = new(0);
        private readonly SemaphoreSlim writing = new(1, 1);
        private readonly CancellationTokenSource cancel = new();
        private int inCount;
        private int outCount;
        private byte[] latestState;
        // Só a conexão dona reutiliza este buffer. Nunca guardar o estado
        // pendente nem o que o transporte ainda está lendo na reserva.
        // A segunda vaga só é usada se houve sobreposição ou substituição:
        // no máximo 2 x (Limit + 4) por conexão, sem pré-alocação.
        private byte[] reservaEstado, reservaSobreposta;
        private readonly byte[] initialFrame;
        private int closed;
        private int dropWarnTick;

        internal bool Closed => Volatile.Read(ref closed) != 0;
        // Só quadros completos já enfileirados, nunca bytes parciais do socket.
        internal bool TemEntradaCompleta=>!incoming.IsEmpty;

        // O Tick só amostra outra pose quando a anterior já saiu da fila
        // de datagramas. Não trocar a pose anterior a um comando pela seguinte.
        // Recusa de admissão KCP precisa chegar ao usuário antes de
        // fechar. Uma única mensagem final, sem manter um Peer autenticável.
        private byte[] recusaDatagrama;
        private int recusaDespachada;
        internal bool RecusandoDatagrama=>Volatile.Read(ref recusaDatagrama)!=null;
        internal bool RecusaDatagramaEnviada=>Volatile.Read(ref recusaDespachada)!=0;

        // Negociado no hello; somente snapshots host -> convidado KCP.
        // Nenhuma alteração no framing de TCP, WebSocket ou hello antigo.
        private static int codecConhecido;
        private int compactarEstado, aceitarEstadoCompacto;
        private MemoryStream reservaCompacta;
        private byte[] leituraCompacta;
        internal bool PermitirRecepcaoCompacta()
        {
            if(!datagram||!CodecDisponivel())return false;
            Volatile.Write(ref aceitarEstadoCompacto,1);return true;
        }
        internal void PermitirEnvioCompacto(bool anunciado)
        {
            if(datagram&&anunciado&&CodecDisponivel())Volatile.Write(ref compactarEstado,1);
        }
        // Teste pequeno uma vez por processo: não negociar se a plataforma
        // não oferece o codec (por exemplo, biblioteca nativa ausente).
        private static bool CodecDisponivel()
        {
            int conhecido=Volatile.Read(ref codecConhecido);
            if(conhecido!=0)return conhecido>0;
            bool ok=false;
            try
            {
                using var ms=new MemoryStream();
                using(var c=new DeflateStream(ms,CompressionLevel.Fastest,leaveOpen:true))c.WriteByte(0x5a);
                ms.Position=0;
                using var leitor=new DeflateStream(ms,CompressionMode.Decompress);
                ok=leitor.ReadByte()==0x5a&&leitor.ReadByte()==-1;
            }
            catch(Exception e) when(e is IOException or InvalidDataException or NotSupportedException or
                DllNotFoundException or EntryPointNotFoundException or TypeInitializationException)
            {ok=false;}
            Interlocked.CompareExchange(ref codecConhecido,ok?1:-1,0);
            return Volatile.Read(ref codecConhecido)>0;
        }

        private byte[] poseNaFila;
        internal bool PodeEnviarPose => !datagram || Volatile.Read(ref poseNaFila) == null;

        internal CostaWire() => datagram = true;

        internal CostaWire(TcpClient client)
        {
            this.client = client;
            client.NoDelay = true;
            stream = client.GetStream();
            _ = ReadLoop();
            _ = WriteLoop();
        }

        internal CostaPosseDaSala Posse { get; }

        internal CostaWire(ClientWebSocket websocket, byte[] initialFrame = null, CostaPosseDaSala posse = null)
        {
            this.websocket = websocket;
            this.initialFrame = initialFrame;
            Posse = posse;
            _ = ReadLoop();
            _ = WriteLoop();
        }

        internal static async Task<CostaWire> ConnectTcp(IPAddress address, int port, CancellationToken token)
        {
            var client = new TcpClient(AddressFamily.InterNetwork);
            try
            {
                using (token.Register(client.Close))
                    await client.ConnectAsync(address, port).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                return new CostaWire(client);
            }
            catch
            {
                client.Dispose();
                throw;
            }
        }

        internal bool Receive(out string frame) => Receive(out frame, out _);

        internal bool Receive(out string frame, out int bytes)
        {
            if (!incoming.TryDequeue(out var recebido))
            {
                frame = null;
                bytes = 0;
                return false;
            }
            Interlocked.Decrement(ref inCount);
            frame = recebido.texto;
            bytes = recebido.payload + 4; // framing da sessão, sem overhead de TCP/KCP.
            return true;
        }

        internal void Send(string text, bool critical = true) => Enfileirar(text, critical, false);
        internal void EnviarPose(string text) => Enfileirar(text, !datagram, true);

        private void Enfileirar(string text, bool critical, bool pose)
        {
            if (Closed || pose && !PodeEnviarPose)
                return;

            int length = Encoding.UTF8.GetByteCount(text);
            if (length > Limit)
            {
                if (critical) Dispose();
                else WarnDrop("length");
                return;
            }

            if (Interlocked.Increment(ref outCount) > 96)
            {
                Interlocked.Decrement(ref outCount);
                if (critical) Dispose();
                else WarnDrop("queue");
                return;
            }

            byte[] pacote = Encode(text, length);
            if (pose && datagram)
                Volatile.Write(ref poseNaFila, pacote);
            outgoing.Enqueue(pacote);
            if (!datagram)
                pending.Release();
        }

        internal void SendState(byte[] shared, string personal, bool critical = true) =>
            SendState(shared, shared.Length, personal, critical);

        internal void SendState(byte[] shared, int sharedLength, string personal, bool critical = true)
        {
            if (EnviarOuMedirExcesso(shared, sharedLength, personal) <= 0) return;
            if (critical) Dispose();
            else WarnDrop("state-length");
        }

        // O host pode reduzir a fatia antes de desconectar por tamanho. Um
        // quadro rejeitado não substitui o último válido nem ocupa a fila.
        internal int EnviarOuMedirExcesso(byte[] shared, int sharedLength, string personal)
        {
            if (Closed || sharedLength < 2 || sharedLength > shared.Length)
                return 0;
            int length = sharedLength - 1 + Encoding.UTF8.GetByteCount(personal);
            if (length > Limit)
                return length - Limit;

            byte[] frame = Interlocked.Exchange(ref reservaEstado, null) ??
                Interlocked.Exchange(ref reservaSobreposta, null);
            if (frame == null || frame.Length < length + 4)
                frame = new byte[((length + 1023) & ~1023) + 4];
            GravarCabecalho(frame, length);
            Buffer.BlockCopy(shared, 0, frame, 4, sharedLength - 1);
            frame[sharedLength + 3] = (byte)',';
            int escritos = Encoding.UTF8.GetBytes(personal, 1, personal.Length - 1, frame, sharedLength + 4);
            // O primeiro caractere do JSON é '{'. Não expor bytes antigos
            // nem se o chamador entregar outro prefixo de vários bytes.
            if (escritos < length - sharedLength)
                Array.Clear(frame, sharedLength + 4 + escritos, length - sharedLength - escritos);
            // Um só marcador de fila representa sempre o estado mais recente.
            var anterior = Interlocked.Exchange(ref latestState, frame);
            if (anterior != null)
                DevolverEstado(anterior);
            else
            {
                outgoing.Enqueue(null);
                if (!datagram)
                    pending.Release();
            }
            return 0;
        }

        internal async Task Reject(string text)
        {
            if(datagram)
            {
                int n=Encoding.UTF8.GetByteCount(text);
                if(!Closed&&n>0&&n<=Limit)
                    Interlocked.CompareExchange(ref recusaDatagrama,Encode(text,n),null);
                else Dispose();
                return;
            }
            try
            {
                await WriteFrame(new ArraySegment<byte>(Encode(text, Encoding.UTF8.GetByteCount(text)))).ConfigureAwait(false);
            }
            catch (Exception exception) when (NetworkException(exception))
            {
            }
            finally
            {
                Dispose();
            }
        }

        private void DevolverEstado(byte[] frame)
        {
            if (Closed) return;
            if (Interlocked.CompareExchange(ref reservaEstado, frame, null) != null)
                Interlocked.Exchange(ref reservaSobreposta, frame);
            if (Closed) LimparReservas(); // Dispose simultâneo à devolução.
        }

        private void LimparReservas()
        {
            Interlocked.Exchange(ref reservaEstado, null);
            Interlocked.Exchange(ref reservaSobreposta, null);
        }

        private bool Retirar(out ArraySegment<byte> pacote, out bool estado)
        {
            while (outgoing.TryDequeue(out var frame))
            {
                estado = frame == null;
                if (estado)
                {
                    frame = Interlocked.Exchange(ref latestState, null);
                    if (frame == null) continue;
                    pacote = new ArraySegment<byte>(frame, 0, LerTamanho(frame) + 4);
                }
                else
                {
                    Interlocked.Decrement(ref outCount);
                    if (datagram && frame == Volatile.Read(ref poseNaFila))
                        Volatile.Write(ref poseNaFila, null);
                    pacote = new ArraySegment<byte>(frame);
                }
                return true;
            }
            pacote = default;
            estado = false;
            return false;
        }

        // Consumidor que retém o pacote: entregar propriedade da matriz exata.
        internal bool TakeOutgoing(out byte[] frame)
        {
            if (!Retirar(out var pacote, out bool estado))
            {
                frame = null;
                return false;
            }
            frame = pacote.Array;
            if (estado && pacote.Count < frame.Length)
            {
                frame = pacote.ToArray();
                DevolverEstado(pacote.Array);
            }
            return true;
        }

        // O KCP copia os fragmentos antes do retorno de Send. O transporte
        // assíncrono em WriteLoop só pode devolver o buffer após o await.
        internal bool EnviarDatagrama(Func<byte[], int, int, int> enviar)
        {
            if(!datagram||Closed)return false;
            var recusa=Volatile.Read(ref recusaDatagrama);
            if(recusa!=null)
            {
                if(Interlocked.Exchange(ref recusaDespachada,1)!=0)return false;
                if(enviar(recusa,0,recusa.Length)>=0)return true;
                Dispose();return false;
            }
            if (!Retirar(out var pacote, out bool estado)) return false;
            try
            {
                if(estado&&pacote.Count>=4096&&Volatile.Read(ref compactarEstado)!=0&&
                    TentarCompactarEstado(pacote,out var compacto))
                {
                    if(enviar(compacto.Array,compacto.Offset,compacto.Count)>=0)return true;
                }
                else if(enviar(pacote.Array,pacote.Offset,pacote.Count)>=0)return true;
                Dispose();
                return false;
            }
            finally
            {
                if (estado) DevolverEstado(pacote.Array);
            }
        }

        private bool TentarCompactarEstado(ArraySegment<byte> pacote,out ArraySegment<byte> compacto)
        {
            compacto=default;
            try
            {
                reservaCompacta??=new MemoryStream(8192);
                reservaCompacta.SetLength(4);
                reservaCompacta.Position=4;
                using(var codec=new DeflateStream(reservaCompacta,CompressionLevel.Fastest,leaveOpen:true))
                    codec.Write(pacote.Array,pacote.Offset+4,pacote.Count-4);
                if(reservaCompacta.Length>=pacote.Count-512||reservaCompacta.Length>Limit+4)return false;
                byte[] dados=reservaCompacta.GetBuffer();
                GravarCabecalho(dados,-(pacote.Count-4)); // comprimento original negativo, só KCP
                compacto=new ArraySegment<byte>(dados,0,(int)reservaCompacta.Length);
                return true;
            }
            catch(Exception e) when(e is IOException or InvalidDataException or NotSupportedException or
                DllNotFoundException or EntryPointNotFoundException or TypeInitializationException)
            {
                // O codec é opcional. Já temos os bytes originais íntegros.
                Volatile.Write(ref compactarEstado,0);
                return false;
            }
        }

        private string LerEstadoCompacto(byte[] frame,int size,int length)
        {
            if(Volatile.Read(ref aceitarEstadoCompacto)==0||length>=0||length < -Limit)return null;
            int esperado=-length;
            leituraCompacta??=new byte[Limit];
            try
            {
                using var origem=new MemoryStream(frame,4,size-4,writable:false);
                using var codec=new DeflateStream(origem,CompressionMode.Decompress);
                int lido=0;
                while(lido<esperado)
                {
                    int n=codec.Read(leituraCompacta,lido,esperado-lido);
                    if(n<=0)return null;
                    lido+=n;
                }
                // Nunca expandir além de 32 KiB, nem interpretar quadro truncado.
                if(codec.ReadByte()!=-1)return null;
                return Encoding.UTF8.GetString(leituraCompacta,0,esperado);
            }
            catch(Exception e) when(e is IOException or InvalidDataException or NotSupportedException or ArgumentException)
            {return null;}
        }

        internal bool ReceiveDatagram(byte[] frame, int size)
        {
            if(Closed||frame==null||size<=4||size>Limit+4||size>frame.Length)return false;
            int length=LerTamanho(frame);
            if(length>=0&&length!=size-4)return false;
            if(Interlocked.Increment(ref inCount)>96)
            {
                Interlocked.Decrement(ref inCount);
                return false;
            }
            string texto=length<0?LerEstadoCompacto(frame,size,length):Encoding.UTF8.GetString(frame,4,length);
            if(texto==null)
            {
                Interlocked.Decrement(ref inCount);
                return false;
            }
            incoming.Enqueue((texto,size-4)); // bytes do envelope efetivamente recebido
            return true;
        }

        private async Task WriteFrame(ArraySegment<byte> frame)
        {
            // Reject também envia: nunca sobrepor dois envios no mesmo socket.
            await writing.WaitAsync(cancel.Token).ConfigureAwait(false);
            try
            {
                if (websocket == null)
                    await stream.WriteAsync(frame.Array, frame.Offset, frame.Count, cancel.Token).ConfigureAwait(false);
                else
                    await websocket.SendAsync(frame, WebSocketMessageType.Binary, true, cancel.Token).ConfigureAwait(false);
            }
            finally
            {
                writing.Release();
            }
        }

        internal static bool NetworkException(Exception error) => error is IOException || error is SocketException
            || error is WebSocketException || error is OperationCanceledException || error is ObjectDisposedException
            || error is InvalidDataException;

        private static byte[] Encode(string text, int length)
        {
            byte[] frame = AllocateFrame(length);
            Encoding.UTF8.GetBytes(text, 0, text.Length, frame, 4);
            return frame;
        }

        private static byte[] AllocateFrame(int length)
        {
            byte[] frame = new byte[length + 4];
            GravarCabecalho(frame, length);
            return frame;
        }

        private static int LerTamanho(byte[] frame) =>
            (frame[0] << 24) | (frame[1] << 16) | (frame[2] << 8) | frame[3];

        private static void GravarCabecalho(byte[] frame, int length)
        {
            frame[0] = (byte)(length >> 24);
            frame[1] = (byte)(length >> 16);
            frame[2] = (byte)(length >> 8);
            frame[3] = (byte)length;
        }

        private async Task ReadLoop()
        {
            try
            {
                byte[] websocketFrame = websocket == null ? null : new byte[Limit + 4];
                byte[] header = websocket == null ? new byte[4] : null;
                byte[] payload = Array.Empty<byte>();
                byte[] replayFrame = initialFrame;
                while (!Closed)
                {
                    if (websocket != null)
                    {
                        if (replayFrame != null)
                        {
                            byte[] frame = replayFrame;
                            replayFrame = null;
                            if (!EnqueueWebSocketFrame(frame, frame.Length))
                                break;
                        }
                        if (!await ReadWebSocketFrame(websocketFrame).ConfigureAwait(false))
                            break;
                        continue;
                    }

                    await ReadExact(header, header.Length).ConfigureAwait(false);
                    int length = LerTamanho(header);
                    if (length <= 0 || length > Limit || Interlocked.Increment(ref inCount) > 96)
                        break;

                    if (payload.Length < length)
                        payload = new byte[Math.Max(length, Math.Min(Limit, payload.Length * 2))];
                    await ReadExact(payload, length).ConfigureAwait(false);
                    incoming.Enqueue((Encoding.UTF8.GetString(payload, 0, length), length));
                }
            }
            catch (Exception exception) when (NetworkException(exception))
            {
            }
            finally
            {
                Dispose();
            }
        }

        private async Task<bool> ReadWebSocketFrame(byte[] frame)
        {
            int total = 0;
            while (true)
            {
                var chunk = new ArraySegment<byte>(frame, total, frame.Length - total);
                var result = await websocket.ReceiveAsync(chunk, cancel.Token).ConfigureAwait(false);
                if (result.MessageType != WebSocketMessageType.Binary || result.Count == 0)
                    throw new EndOfStreamException();
                total += result.Count;
                if (total > Limit + 4)
                    throw new InvalidDataException("WebSocket frame exceeds the wire limit.");
                if (result.EndOfMessage)
                    break;
                if (total == frame.Length)
                    throw new InvalidDataException("WebSocket message exceeds the wire limit.");
            }

            return EnqueueWebSocketFrame(frame, total);
        }

        private bool EnqueueWebSocketFrame(byte[] frame, int total)
        {
            if (total < 5)
                throw new InvalidDataException("Incomplete WebSocket wire frame.");
            int length = LerTamanho(frame);
            if (length <= 0 || length > Limit || length != total - 4)
                throw new InvalidDataException("WebSocket wire framing mismatch.");
            if (Interlocked.Increment(ref inCount) > 96)
            {
                Interlocked.Decrement(ref inCount);
                return false;
            }
            incoming.Enqueue((Encoding.UTF8.GetString(frame, 4, length), length));
            return true;
        }

        private async Task ReadExact(byte[] buffer, int length)
        {
            int offset = 0;
            while (offset < length)
            {
                int size = await stream.ReadAsync(buffer, offset, length - offset, cancel.Token).ConfigureAwait(false);
                if (size == 0)
                    throw new EndOfStreamException();
                offset += size;
            }
        }

        private async Task WriteLoop()
        {
            try
            {
                while (!Closed)
                {
                    await pending.WaitAsync(cancel.Token).ConfigureAwait(false);
                    if (!Retirar(out var pacote, out bool estado)) continue;
                    try
                    {
                        await WriteFrame(pacote).ConfigureAwait(false);
                    }
                    finally
                    {
                        if (estado) DevolverEstado(pacote.Array);
                    }
                }
            }
            catch (Exception exception) when (NetworkException(exception))
            {
            }
            finally
            {
                Dispose();
            }
        }

        private void WarnDrop(string reason)
        {
            int tick = Environment.TickCount;
            int prev = Volatile.Read(ref dropWarnTick);
            if (tick - prev < 5000)
                return;
            if (Interlocked.CompareExchange(ref dropWarnTick, tick, prev) == prev)
                UnityEngine.Debug.LogWarning($"[CostaWire] Dropped non-critical message ({reason}).");
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref closed, 1) == 0)
            {
                LimparReservas();
                Interlocked.Exchange(ref recusaDatagrama,null);
                cancel.Cancel();
                client?.Close();
                websocket?.Dispose();
            }
        }
    }
}
