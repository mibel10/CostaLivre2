using System;
using System.Linq;
using UnityEngine;
using static CostaLivre.CostaDupla;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarBalsaDaSala()
        {
            using var l = new Laboratorio(3);
            var h = l.Host;
            var a = l.salas[0];
            var b = l.salas[1];
            var testemunha = l.salas[2];
            Vector3 centro = CostaDuplaMapa.Central;
            l.Posicionar(0, centro);
            l.Posicionar(1, centro + Vector3.right);
            a.EntrarNaDupla(Tipo.Balsa);
            l.Esperar(() => b.DuplaNaSala is { fase: Fase.Convite, inscritos: 1 }, "primeiro inscrito");
            b.EntrarNaDupla(Tipo.Balsa);
            l.Esperar(() => a.DuplaNaSala is { fase: Fase.Estrada, papel: 0 } &&
                b.DuplaNaSala is { fase: Fase.Estrada, papel: 1 } && testemunha.DuplaNaSala?.jogador == -1,
                "papéis replicados");

            for (int trecho = 0; trecho < Trechos; trecho++)
            {
                l.Posicionar(1, CostaDuplaMapa.RadioA);
                b.AgirNaDupla(b.DuplaNaSala, Acao.RotaA);
                l.Esperar(() => a.DuplaNaSala?.rota == 0, "desvio recebido");
                var ponto = CostaDuplaMapa.Desvio(trecho, 0);
                ConfirmarCarroDeApoio(ponto);
                l.Esperar(() => b.DuplaNaSala?.trecho == trecho + 1, "marco do carro confirmado");
                SoltarCarroDeApoio(ponto);
            }
            ConfirmarCarroDeApoio(CostaDuplaMapa.Estacionar);
            l.Esperar(() => a.DuplaNaSala?.fase == Fase.Cais, "estacionamento confirmado");
            SoltarCarroDeApoio(CostaDuplaMapa.Estacionar);

            l.Posicionar(0, CostaDuplaMapa.Comando);
            l.Posicionar(1, CostaDuplaMapa.Passageiro(0, 0));
            b.AgirNaDupla(b.DuplaNaSala, Acao.Usar);
            l.Esperar(() => a.DuplaNaSala.seguindo, "escolta iniciada");
            a.AgirNaDupla(a.DuplaNaSala, Acao.Usar);
            l.Esperar(() => a.DuplaNaSala.operadorAcionou || a.DuplaNaSala.plataforma == 0, "plataforma iniciada");
            l.Cair(1);
            l.Esperar(() => a.DuplaNaSala.parceiroAusente, "suspensão visível ao anfitrião");
            float percurso = a.DuplaNaSala.embarque;
            l.Voltar(1);
            Verificar(b.DuplaNaSala is { seguindo: true, fase: Fase.Cais } &&
                b.DuplaNaSala.embarque >= percurso, "mesmo passageiro e checkpoint na reconexão");

            int saldoA = a.Cash, saldoB = b.Cash;
            Verificar(!PodeAcionarPlataforma(0f, .999f, false) &&
                PodeAcionarPlataforma(0f, 1f, false) && PodeAcionarPlataforma(1f, 0f, false) &&
                !PodeAcionarPlataforma(1f, 0f, true), "a ação só aparece quando o host pode mover a plataforma");
            for (int i = 0; i < Passageiros; i++)
            {
                if (i > 0)
                {
                    l.Posicionar(1, CostaDuplaMapa.Passageiro(i, 0));
                    b.AgirNaDupla(b.DuplaNaSala, Acao.Usar);
                    l.Esperar(() => a.DuplaNaSala.seguindo, "nova escolta");
                    a.AgirNaDupla(a.DuplaNaSala, Acao.Usar);
                }
                l.Esperar(() => a.DuplaNaSala is { plataforma: 0f, operadorAcionou: false },
                    "plataforma baixou", 160, .12f);
                while (b.DuplaNaSala.embarque < 1f)
                {
                    float ponto = b.DuplaNaSala.embarque;
                    l.Posicionar(1, CostaDuplaMapa.Passageiro(i, Math.Min(1, ponto + .08f)));
                    l.Esperar(() => b.DuplaNaSala.embarque > ponto + .025f || b.DuplaNaSala.embarque == 1f,
                        "caminhada observada pelo anfitrião", 100, .25f);
                }
                l.Esperar(() => a.DuplaNaSala is { embarque: 1f, plataforma: 0f, operadorAcionou: false },
                    "passageiro na plataforma");
                if (i == Passageiros - 1)
                {
                    // Os pontos do último embarque já estão próximos da despedida.
                    // Provocar a falha de gravação antes que a partida alcance o pagamento.
                    l.Posicionar(1, CostaDuplaMapa.Plataforma + Vector3.right * 2f);
                    l.gravacoesRestantes = 0;
                }
                a.AgirNaDupla(a.DuplaNaSala, Acao.Usar);
                l.Esperar(() => b.DuplaNaSala.passageiros == i + 1, "passageiro a bordo", 160, .12f);
            }

            l.Posicionar(0, CostaDuplaMapa.Despedida);
            l.Posicionar(1, CostaDuplaMapa.Despedida + Vector3.right);
            l.Esperar(() => l.errosDeDisco > 0, "gravação da balsa falhou");
            Verificar(l.Par(0).Credits == saldoA && l.Par(1).Credits == saldoB, "escrita desfeita para ambos");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => b.DuplaNaSala?.fase == Fase.Concluida, "paga depois da gravação");
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => b.Cash == saldoB + CostaLedger.PremioBalsa && a.Cash == saldoA + CostaLedger.PremioBalsa,
                "saldos recuperados");
            var gravado = new CostaLedger(l.caminho);
            foreach (var conta in new[] { gravado.Get(l.Par(0).ResumeKey), gravado.Get(l.Par(1).ResumeKey) })
                Verificar(conta.ultimaBalsaConcluida && conta.history.Count(e => e.amount == CostaLedger.PremioBalsa) == 1,
                    "um recibo por participante após reler o save");

            void ConfirmarCarroDeApoio(Vector3 ponto)
            {
                var piloto = l.Par(0).Pose;
                h.hostCars[0].driver = piloto.id;
                h.hostCars[0].pos = ponto;
                h.hostCars[0].speed = 0;
                piloto.vehicle = piloto.seatIndex = 0;
                piloto.pos = ponto;
                piloto.revision++;
            }

            void SoltarCarroDeApoio(Vector3 ponto)
            {
                h.hostCars[0].driver = 0;
                l.Par(0).Pose.vehicle = l.Par(0).Pose.seatIndex = -1;
                l.Posicionar(0, ponto + Vector3.right * 2);
            }
        }
    }
}
