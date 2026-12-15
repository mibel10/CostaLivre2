using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.IO;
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
        private readonly byte[] initialFrame;
        private int closed;
        private int dropWarnTick;

        internal bool Closed => Volatile.Read(ref closed) != 0;

        // O Tick só amostra outra pose quando a anterior já saiu da fila
        // de datagramas. Não trocar a pose anterior a um comando pela seguinte.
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

            byte[] frame = AllocateFrame(length);
            Buffer.BlockCopy(shared, 0, frame, 4, sharedLength - 1);
            frame[sharedLength + 3] = (byte)',';
            Encoding.UTF8.GetBytes(personal, 1, personal.Length - 1, frame, sharedLength + 4);
            // One queue marker represents the newest state waiting to be sent.
            if (Interlocked.Exchange(ref latestState, frame) == null)
            {
                outgoing.Enqueue(null);
                if (!datagram)
                    pending.Release();
            }
            return 0;
        }

        internal async Task Reject(string text)
        {
            if (datagram)
            {
                Dispose();
                return;
            }
            try
            {
                await WriteFrame(Encode(text, Encoding.UTF8.GetByteCount(text))).ConfigureAwait(false);
            }
            catch (Exception exception) when (NetworkException(exception))
            {
            }
            finally
            {
                Dispose();
            }
        }

        internal bool TakeOutgoing(out byte[] frame)
        {
            while (outgoing.TryDequeue(out frame))
            {
                if (frame == null)
                    frame = Interlocked.Exchange(ref latestState, null);
                else
                {
                    Interlocked.Decrement(ref outCount);
                    if (datagram && frame == Volatile.Read(ref poseNaFila))
                        Volatile.Write(ref poseNaFila, null);
                }
                if (frame != null)
                    return true;
            }
            return false;
        }

        internal bool ReceiveDatagram(byte[] frame, int size)
        {
            if (Closed || frame == null || size <= 4 || size > Limit + 4 || size > frame.Length)
                return false;
            int length = (frame[0] << 24) | (frame[1] << 16) | (frame[2] << 8) | frame[3];
            if (length != size - 4)
                return false;
            if (Interlocked.Increment(ref inCount) > 96)
            {
                Interlocked.Decrement(ref inCount);
                return false;
            }
            incoming.Enqueue((Encoding.UTF8.GetString(frame, 4, length), length));
            return true;
        }

        private async Task WriteFrame(byte[] frame)
        {
            // Reject também envia: nunca sobrepor dois envios no mesmo socket.
            await writing.WaitAsync(cancel.Token).ConfigureAwait(false);
            try
            {
                if (websocket == null)
                    await stream.WriteAsync(frame, 0, frame.Length, cancel.Token).ConfigureAwait(false);
                else
                    await websocket.SendAsync(new ArraySegment<byte>(frame), WebSocketMessageType.Binary, true, cancel.Token).ConfigureAwait(false);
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
            frame[0] = (byte)(length >> 24);
            frame[1] = (byte)(length >> 16);
            frame[2] = (byte)(length >> 8);
            frame[3] = (byte)length;
            return frame;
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
                    int length = (header[0] << 24) | (header[1] << 16) | (header[2] << 8) | header[3];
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
            int length = (frame[0] << 24) | (frame[1] << 16) | (frame[2] << 8) | frame[3];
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
                    if (TakeOutgoing(out byte[] frame))
                        await WriteFrame(frame).ConfigureAwait(false);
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
                cancel.Cancel();
                client?.Close();
                websocket?.Dispose();
            }
        }
    }
}
