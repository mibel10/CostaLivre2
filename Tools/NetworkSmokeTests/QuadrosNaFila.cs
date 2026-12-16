using System;
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CostaLivre
{
    internal static class QuadrosNaFila
    {
        internal static void Testar(Action<bool> verificar)
        {
            using var origem = new CostaWire();
            const string mundo = "{\"sala\":\"Praça do Píer\"}";
            const string pessoal = "{\"id\":\"João 🚗\"}";
            string Juntar(string parte) => mundo[..^1] + "," + parte[1..];
            byte[] dados = Encoding.UTF8.GetBytes(mundo);
            byte[] curto = Encoding.UTF8.GetBytes(Juntar(pessoal));
            string noLimite = pessoal[..^2] + new string('x', CostaWire.Limit - curto.Length) + "\"}";
            byte[] longo = Encoding.UTF8.GetBytes(Juntar(noLimite));
            verificar(longo.Length == CostaWire.Limit);
            bool Igual(byte[] pacote, int inicio, int tamanho, byte[] alvo)
            {
                return tamanho == alvo.Length + 4 &&
                    BinaryPrimitives.ReadInt32BigEndian(pacote.AsSpan(inicio)) == alvo.Length &&
                    pacote.AsSpan(inicio + 4, tamanho - 4).SequenceEqual(alvo);
            }

            // A reserva do próximo envio não pode ser o quadro em voo, mesmo
            // se o produtor do host substituir o estado pendente muitas vezes.
            origem.SendState(dados, noLimite);
            verificar(origem.EnviarDatagrama((bytes, inicio, tamanho) =>
            {
                verificar(Igual(bytes, inicio, tamanho, longo));
                Task.Run(() =>
                {
                    origem.Send("antes");
                    for (int i = 0; i < 64; ++i) origem.SendState(dados, (i & 1) == 0 ? noLimite : pessoal);
                    origem.Send("depois");
                }).GetAwaiter().GetResult();
                verificar(Igual(bytes, inicio, tamanho, longo));
                return 0;
            }));
            verificar(origem.EnviarOuMedirExcesso(dados, dados.Length, noLimite + "x") == 1 && !origem.Closed);
            foreach (byte[] alvo in new[] { Encoding.UTF8.GetBytes("antes"), curto, Encoding.UTF8.GetBytes("depois") })
                verificar(origem.EnviarDatagrama((b, i, n) => Igual(b, i, n, alvo) ? 0 : -1));
            verificar(!origem.EnviarDatagrama((_, _, _) => throw new InvalidOperationException("Estado duplicado")));

            // Mesmo o consumidor antigo que retém a matriz recebe o tamanho
            // exato e uma cópia intacta, independente da reutilização futura.
            origem.SendState(dados, pessoal);
            verificar(origem.TakeOutgoing(out var retido) && Igual(retido, 0, retido.Length, curto));
            origem.SendState(dados, noLimite);
            verificar(origem.TakeOutgoing(out var cheio) && Igual(cheio, 0, cheio.Length, longo));

            // Não inclui produção do JSON nem segmentação do KCP. Medir só
            // montagem UTF-8, coalescência, fila e conferência byte por byte.
            Func<byte[], int, int, int> consumir = (b, i, n) => Igual(b, i, n, curto) ? 0 : -1;
            void Rodar(int vezes)
            {
                for (int i = 0; i < vezes; ++i)
                {
                    origem.SendState(dados, noLimite);
                    origem.SendState(dados, pessoal);
                    if (!origem.EnviarDatagrama(consumir)) throw new InvalidOperationException("Quadro incorreto");
                }
            }
            Rodar(128);
            long antes = GC.GetAllocatedBytesForCurrentThread();
            Rodar(2048);
            long alocados = GC.GetAllocatedBytesForCurrentThread() - antes;
            verificar(alocados <= 1024);
            verificar(Igual(retido, 0, retido.Length, curto) && Igual(cheio, 0, cheio.Length, longo));
            Console.WriteLine($"CostaWire: 4096 estados em pares, 2048 envios conferidos, {alocados} B alocados após aquecimento.");

            // Uma conexão pode ser encerrada no meio da cópia síncrona.
            // Nem um segundo destinatário nem o fechamento alteram esses bytes.
            using var outra = new CostaWire();
            const string outro = "{\"id\":\"Lia\"}";
            byte[] diferente = Encoding.UTF8.GetBytes(Juntar(outro));
            origem.SendState(dados, noLimite);
            verificar(origem.EnviarDatagrama((b, i, n) =>
            {
                Task.Run(() =>
                {
                    origem.Dispose();
                    origem.SendState(dados, pessoal);
                    outra.SendState(dados, outro);
                }).GetAwaiter().GetResult();
                return outra.EnviarDatagrama((b2, i2, n2) =>
                    !ReferenceEquals(b, b2) && Igual(b2, i2, n2, diferente) && Igual(b, i, n, longo)
                        ? 0 : -1) ? 0 : -1;
            }));
            verificar(origem.Closed && !origem.TakeOutgoing(out _) && !outra.Closed);

            using var falha = new CostaWire();
            falha.SendState(dados, pessoal);
            verificar(!falha.EnviarDatagrama((_, _, _) => -1) && falha.Closed);
        }

        internal static async Task TestarTcpFracionado(Action<bool> verificar)
        {
            using var prazo = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            using var escuta = new TcpListener(IPAddress.Loopback, 0);
            escuta.Start();
            using var cliente = new TcpClient { SendBufferSize = 4096 };
            await cliente.ConnectAsync(IPAddress.Loopback, ((IPEndPoint)escuta.LocalEndpoint).Port, prazo.Token);
            using var servidor = await escuta.AcceptTcpClientAsync(prazo.Token);
            using var origem = new CostaWire(cliente);
            var rede = servidor.GetStream();
            byte[] mundo = Encoding.UTF8.GetBytes("{\"bairro\":3}");
            const string curto = "{\"nome\":\"Chico\"}";
            string longo = "{\"nome\":\"" + new string('a', 32000) + "\"}";
            byte[] cabecalho = new byte[4];
            origem.SendState(mundo, longo);
            foreach (string esperado in new[] { "{\"bairro\":3," + longo[1..], "{\"bairro\":3," + curto[1..], "fim" })
            {
                await rede.ReadExactlyAsync(cabecalho, prazo.Token);
                int n = BinaryPrimitives.ReadInt32BigEndian(cabecalho);
                verificar(n == Encoding.UTF8.GetByteCount(esperado));
                if (n > 30000)
                {
                    origem.SendState(mundo, curto);
                    origem.Send("fim");
                }
                byte[] corpo = new byte[n];
                for (int i = 0; i < n; i += 37)
                    await rede.ReadExactlyAsync(corpo.AsMemory(i, Math.Min(37, n - i)), prazo.Token);
                verificar(Encoding.UTF8.GetString(corpo) == esperado);
            }

            origem.SendState(mundo, longo);
            await rede.ReadExactlyAsync(cabecalho, prazo.Token);
            servidor.Close();
            while (!origem.Closed) await Task.Delay(5, prazo.Token);
            verificar(origem.Closed);
        }
    }
}
