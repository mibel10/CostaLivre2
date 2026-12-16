using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace CostaLivre
{
    internal sealed partial class CostaNorayRoom
    {
        // Exercita o mesmo Run do jogo sem registrar uma sala na internet.
        private static IPEndPoint Local(UdpClient cliente) =>
            new(IPAddress.Loopback, ((IPEndPoint)cliente.Client.LocalEndPoint).Port);

        private static void Conferir(bool ok, string motivo)
        {
            if (!ok) throw new InvalidOperationException(motivo);
        }

        private static List<byte[]> Pacotes(params string[] mensagens)
        {
            var lista = new List<byte[]>();
            var canal = CriarCanal((dados, n) => lista.Add(dados.AsSpan(0, n).ToArray()));
            canal.cwnd = 32;
            using var origem = new CostaWire();
            uint agora = 0;
            foreach (string texto in mensagens)
            {
                origem.Send(texto);
                Conferir(origem.EnviarDatagrama(canal.Send), "envio do quadro KCP");
                canal.Update(agora);
                agora += 20;
            }
            return lista;
        }

        internal static void TestarRecepcao()
        {
            using var sala = new CostaNorayRoom { address = IPAddress.Loopback };
            using var a = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            using var b = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            using var fora = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            var destino = Local(sala.udp);
            var parA = sala.AddPeer(Local(a).Port);
            var parB = sala.AddPeer(Local(b).Port);
            string cheio = new('A', Mtu - 24 - 4);
            string longo = new('B', Mtu * 2);
            var primeiro = Pacotes(cheio, "a");
            var segundo = Pacotes("ç", longo);
            Conferir(primeiro.Count == 2 && primeiro[0].Length == Mtu && segundo.Count == 4, "fragmentos KCP");

            // Os dois canais começam em sequência zero. Um segmento incompleto
            // não pode aproveitar a cauda do anterior nem avançar o outro canal.
            void Emitir(UdpClient cliente, byte[] dados) => cliente.Send(dados, dados.Length, destino);
            Emitir(fora, segundo[0]);
            Emitir(a, primeiro[0]);
            b.Send(primeiro[0], Mtu - 1, destino);
            Emitir(b, Handshake);
            var excessivo = new byte[sala.payload.Length + 17];
            primeiro[0].CopyTo(excessivo, 0);
            b.Send(excessivo, Mtu + 1, destino);
            Emitir(b, excessivo);
            Emitir(b, segundo[0]);
            Emitir(b, segundo[2]);
            Emitir(a, primeiro[1]);
            Emitir(b, segundo[1]);
            Emitir(b, segundo[3]);
            Emitir(b, segundo[3]);

            // A primeira iteração consome o lote antes de Task.Delay. Fechar
            // durante a espera e ler só depois do retorno da continuação.
            var execucao = sala.Run();
            sala.Dispose();
            Conferir(execucao.Wait(3000) && sala.Ended && parA.Wire.Closed && parB.Wire.Closed, "fim do transporte UDP");
            Array.Fill(sala.payload, (byte)0xcc);

            void Verificar(Peer par, params string[] esperadas)
            {
                foreach (var texto in esperadas)
                    Conferir(par.Wire.Receive(out var lido, out int n) && lido == texto &&
                        n == Encoding.UTF8.GetByteCount(texto) + 4, "quadro isolado após reuso do buffer");
                Conferir(!par.Wire.Receive(out _), "quadro extra após fechamento");
            }
            Verificar(parA, cheio, "a");
            Verificar(parB, "ç", longo);
        }

        internal static void MedirRecepcao()
        {
            using var sala = new CostaNorayRoom();
            using var emissor = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            var origem = Local(emissor);
            var destino = Local(sala.udp);
            var receptor = sala.udp.Client;
            receptor.ReceiveTimeout = 3000;
            var dados = new byte[Mtu];
            new Random(719).NextBytes(dados);
            int[] tamanhos = { Mtu, 4, 80, 28 };
            long Amostra(bool reusar, int repeticoes)
            {
                long total = 0;
                EndPoint ponto = new IPEndPoint(IPAddress.Any, 0);
                for (int i = 0; i < repeticoes; i++)
                {
                    int n = tamanhos[i % tamanhos.Length];
                    emissor.Send(dados, n, destino);
                    IPEndPoint de = null;
                    long inicio = GC.GetAllocatedBytesForCurrentThread();
                    byte[] recebido = reusar ? sala.payload : sala.udp.Receive(ref de);
                    int lidos = reusar ? sala.ReceberUdp(receptor, ref ponto) : recebido.Length;
                    total += GC.GetAllocatedBytesForCurrentThread() - inicio;
                    Conferir(lidos == n && origem.Equals(reusar ? ponto : de) &&
                        recebido.AsSpan(0, n).SequenceEqual(dados.AsSpan(0, n)), "conteúdo e remetente UDP");
                }
                return total;
            }
            Amostra(false, 128);
            Amostra(true, 128);
            const int lote = 4096;
            long antes = Amostra(false, lote);
            long depois = Amostra(true, lote);
            Console.WriteLine($"  Recepção UDP isolada: {lote} datagramas; alocação da thread {antes} → {depois} B.");
            Conferir(depois < antes, "a cópia do datagrama deveria deixar de alocar");
        }
    }
}
