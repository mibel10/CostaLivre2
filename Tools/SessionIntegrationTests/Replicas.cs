using System;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarCurvasDasReplicas()
        {
            static Avatar Andando(float x, float rumo = 0f) =>
                new() { id = 7, revision = 1, moving = true, running = true, yaw = rumo, pos = new Vector3(x, 0, 0) };

            var trilha = new CostaTrilhaRemota();
            var a = Andando(0f, 359f);
            var b = Andando(.7f, 1f);
            Verificar(!trilha.Receber(null, a, 0d) && trilha.Receber(a, b, .1d), "primeiro corte e passo contínuo");
            var meio = trilha.Apresentar(.17d, .12f);
            Verificar(Mathf.Abs(meio.Pos.x - .35f) < .001f && Mathf.Abs(Mathf.DeltaAngle(meio.Rumo, 0f)) < .01f,
                "mesmo relógio para rotação pelo norte e translação");
            var travado = trilha.Apresentar(.18d, .24f);
            Verificar(travado.Pos.x >= meio.Pos.x && travado.Hora >= meio.Hora, "jitter reverteu a passada");
            var limite = trilha.Apresentar(.31d, .12f);
            Verificar(limite.Pos.x > b.pos.x && limite.Pos.x <= b.pos.x + .401f && b.pos.x == .7f,
                "projeção curta sem escrever na pose recebida");
            var parado = Andando(1.5f);
            parado.moving = parado.running = false;
            trilha.Receber(b, parado, .32);
            Verificar(trilha.Apresentar(.36, .12f).Correndo, "corrida foi cortada antes da pose parada");
            var repouso = trilha.Apresentar(.8, .12f);
            Verificar(!repouso.Andando && repouso.Pos.x == 1.5f && repouso.Rumo == 0,
                "sobrou velocidade ao parar");
            var novo = Andando(6f);
            novo.revision++;
            Verificar(!trilha.Receber(parado, novo, .9) && trilha.Apresentar(.9, .24f).Pos.x == 6f,
                "revisão confirmada deve cortar");
            var emLote = Andando(6.1f);
            emLote.revision = novo.revision;
            Verificar(trilha.Receber(novo, emLote, .9) && trilha.Apresentar(.9, .24f).Pos.x == 6.1f,
                "dois estados drenados em um Update");
            Verificar(!trilha.Receber(emLote, novo, 1.8), "retomada longa cruza o mapa");
            novo.vehicle = 0;
            Verificar(!trilha.Receber(emLote, novo, 1.9), "troca de ocupação exige corte");
            trilha.Limpar();
            a = Andando(1);
            b = Andando(1.5f);
            a.jumpPose = .5f; b.jumpPose = .85f;
            a.pos.y = 1f;
            trilha.Receber(null, a, 2);
            trilha.Receber(a, b, 2.1);
            var voo = trilha.Apresentar(2.17, .12f);
            Verificar(voo.Salto < CostaTravessia.Contato && voo.Pos.y is > .49f and < .51f &&
                trilha.Apresentar(2.5, .12f).Pos == b.pos, "contato antecipado ou extrapolação do pouso");
            a = Andando(0); b = Andando(.3f);
            a.sliding = b.sliding = true;
            a.slideProgress = .2f; b.slideProgress = .6f;
            trilha.Receber(null, a, 3);
            trilha.Receber(a, b, 3.1);
            var deslize = trilha.Apresentar(3.17, .12f);
            Verificar(Mathf.Abs(deslize.Deslize - .4f) < .001f && Mathf.Abs(deslize.Pos.x - .15f) < .001f,
                "fase do deslize separada da posição");

            // O novo snapshot já pode estar solto enquanto o corpo ainda está
            // na janela interpolada. Nunca puxar o cabo para a origem do mundo.
            a = Andando(1f); b = Andando(2f);
            a.parkour = b.parkour = CostaParkour.Move.Grapple;
            a.parkourPoint = new Vector3(14f, 1f, 7f);
            b.parkourPoint = new Vector3(16f, 1f, 7f);
            a.parkourProgress = .1f; b.parkourProgress = .3f;
            trilha.Receber(null, a, 4);
            trilha.Receber(a, b, 4.1);
            var cabo = trilha.Apresentar(4.17, .12f);
            Verificar(Mathf.Abs(cabo.PontoTravessia.x - 15f) < .001f &&
                Mathf.Abs(cabo.FaseTravessia - .2f) < .001f, "cabo e personagem em tempos diferentes");
            trilha.Receber(b, Andando(3f), 4.2);
            Verificar(trilha.Apresentar(4.27, .12f).PontoTravessia == b.parkourPoint &&
                trilha.Apresentar(4.36, .12f).Travessia == CostaParkour.Move.None,
                "soltura do gancho precisa respeitar o relógio de exibição");

            trilha.Limpar();
            var correndoA = Andando(20f);
            var correndoB = Andando(21f);
            correndoA.running = correndoB.running = true;
            trilha.Receber(null, correndoA, 41d);
            trilha.Receber(correndoA, correndoB, 41.1d);
            var aindaAndando = trilha.Apresentar(41.41d, .12f);
            var semPacote = trilha.Apresentar(41.44d, .12f);
            Verificar(aindaAndando.Andando && aindaAndando.Correndo && !semPacote.Andando && !semPacote.Correndo
                && semPacote.Pos == aindaAndando.Pos, "perda de pacote para a passada sem reposicionar o pedestre");
            var voltou = Andando(22f);
            Verificar(trilha.Receber(correndoB, voltou, 41.48d) &&
                trilha.Apresentar(41.61d, .12f).Andando, "nova pose confirmada retoma a passada");
            Verificar(!CostaContinuidadeVisual.CortarMorador(.085d, .1764f, 4f, 4f) &&
                CostaContinuidadeVisual.CortarMorador(.085d, 576f, 4f, 4f) &&
                CostaContinuidadeVisual.CortarMorador(.61d, .16f, 0f, 2f),
                "réplica do morador separa passos confirmados de reposições");

            var curva = new CostaCurvaDaFrota();
            curva.Receber(new(0, 1, 0, 0, 0, 359, 5, .2f));
            Verificar(curva.Apresentar(0, .24f, out _, out bool corte) && corte, "primeiro carro sem corte");
            for (int i = 1; i <= 4; ++i) curva.Receber(new(i * .04, 1, i * .2f, 0, 0, 1, 5, -.2f));
            // Aos 5 m/s o teto por velocidade é 142,78 ms. A amostra em 160 ms
            // cai no primeiro trecho, antes de 40 ms, em aproximadamente 8,6 cm.
            Verificar(curva.Apresentar(.16, .24f, out var v, out corte) && !corte && Mathf.Abs(v.X - .08611f) < .001f,
                "rajada perdeu trecho de curva dentro do atraso");
            curva.Receber(new(.26, 2, 1, 0, 0, 1, 5, 0));
            Verificar(curva.Apresentar(.26, .12f, out v, out corte) && corte && v.X == 1 && v.Condutor == 2,
                "interpolou o carro a partir do piloto antigo");
            curva.Apresentar(.27, .12f, out _, out corte);
            Verificar(!corte, "repetiu o corte entre dois pacotes");
            curva.Receber(new(.36, 2, 7, 0, 0, 1, 0, 0));
            Verificar(curva.Apresentar(.36, .12f, out v, out corte) && corte && v.X == 7,
                "reposicionamento parcial ainda recebia Lerp");
            curva.Receber(new(.46, 2, 7.1f, 0, 0, 1, 1, 0));
            curva.Receber(new(.46, 2, 7.4f, 0, 0, 1, 1, 0));
            Verificar(curva.Apresentar(.7, .12f, out v, out corte) && !corte && v.X == 7.4f, "lote não reteve o último carro");

            foreach (int hz in new[] { 10, 15, 30, 45, 60, 90, 120 })
            {
                trilha.Limpar();
                Avatar anterior = null;
                int pacote = -1;
                float x = 0;
                for (int i = 0; i <= 4 * hz; ++i)
                {
                    double agora = 65536d + (double)i / hz;
                    int indice = i * 10 / hz;
                    if (indice != pacote)
                    {
                        pacote = indice;
                        var atual = Andando(pacote * .5f);
                        trilha.Receber(anterior, atual, 65536d + pacote / 10d);
                        anterior = atual;
                    }
                    var ponto = trilha.Apresentar(agora, i % 7 == 0 ? .24f : .12f);
                    Verificar(ponto.Pos.x >= x && ponto.Pos.x <= anterior.pos.x + .001f, "retrocesso por atraso variável");
                    x = ponto.Pos.x;
                }
            }
            // Rodar os caminhos de amostragem já quentes. Não contabiliza o
            // transporte, desserialização, GameObjects nem renderização do jogo.
            var inicio = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 1; i <= 10000; ++i)
            {
                double instante = 70000d + i * .083d;
                var anterior = i % 2 == 0 ? a : b;
                var atual = i % 2 == 0 ? b : a;
                trilha.Receber(anterior, atual, instante);
                trilha.Apresentar(instante, .12f);
                curva.Receber(new(instante, 3, i * .1f, 0, 0, 0, 1, 0));
                curva.Apresentar(instante, .12f, out _, out _);
            }
            long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
            Console.WriteLine($"  10000 amostras de pedestre + veículo em .NET: {bytes} B gerenciados no laço.");
            Verificar(bytes == 0, "alocação recorrente na amostragem de réplicas");
        }

        private static void TestarReplicaNaSala(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede);
            var cliente = l.salas[1];
            var carro = l.Host.hostCars[0];
            l.Posicionar(0, carro.pos + Vector3.left * 2f);
            l.Posicionar(1, carro.pos + Vector3.right * 2f);
            l.Esperar(() => cliente.CarRelevant(0) && cliente.Players.Any(p => p.id == l.Id(0) &&
                p.revision == l.Par(0).Pose.revision), "réplica relevante");
            Verificar(!l.Host.PoseRemotaDoCarro(0, out _, out _), "anfitrião amostrando sua própria correção");
            Verificar(cliente.PoseRemotaDoCarro(0, out _, out bool corte) && corte, "primeiro snapshot da garagem");
            var trilha = new CostaTrilhaRemota();
            Avatar anterior = cliente.Players.Single(p => p.id == l.Id(0));
            trilha.Receber(null, anterior, l.Agora);
            l.Host.Request("enter", 0);
            l.Esperar(() => cliente.Cars[0].driver == l.Id(0) && cliente.Players.Any(p =>
                p.id == l.Id(0) && p.vehicle == 0 && p.seatIndex == 0), "piloto no cliente");
            var motorista = cliente.Players.Single(p => p.id == l.Id(0));
            Verificar(!trilha.Receber(anterior, motorista, l.Agora), "animou caminhada ao embarcar");
            Verificar(cliente.PoseRemotaDoCarro(0, out var embarque, out corte) && corte && embarque.Condutor == motorista.id,
                "troca de condutor não cortou a trilha do veículo");
            l.Esperar(() => cliente.Players.Single(p => p.id == l.Id(0)).doorTime == 0, "porta concluída");
            l.Host.ExitVehicle(1);
            l.Esperar(() => cliente.Cars[0].driver == 0 && cliente.Players.Any(p =>
                p.id == l.Id(0) && p.vehicle < 0), "saída no cliente");
            Verificar(cliente.PoseRemotaDoCarro(0, out var livre, out corte) && corte && livre.Condutor == 0,
                "saída tardia reativou condutor");
            var saida = cliente.Players.Single(p => p.id == l.Id(0));
            Verificar(!trilha.Receber(motorista, saida, l.Agora) &&
                trilha.Apresentar(l.Agora, cliente.AtrasoVisualRemoto).Pos == saida.pos, "saída remota incorreta");
        }
    }
}
