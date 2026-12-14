using System;
using System.Linq;
using UnityEngine;
using Etapa = CostaLivre.CostaEntregaOrla.Fase;
using Pedido = CostaLivre.CostaEntregaOrla.Acao;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarCarona(RedeKcp rede = null)
        {
            using var l = new Laboratorio(4, rede: rede);
            var h = l.Host;
            var carro = h.hostCars[0];
            for (int i = 0; i < 4; i++)
                l.Posicionar(i, carro.pos + new Vector3(i % 2 == 0 ? -2 : 2, 0, i < 2 ? -.8f : .8f));

            void Banco(int i, int banco)
            {
                l.Esperar(() => l.salas.Where(s => s.Online).All(s => s.Players.Any(p => p.id == l.Id(i) &&
                    p.vehicle == 0 && p.seatIndex == banco && p.doorTime == 0)), "banco recebido em todas as instâncias");
                foreach (var s in l.salas.Where(s => s.Online))
                {
                    var ocupantes = s.Players.Where(p => p.vehicle == 0).ToArray();
                    Verificar(ocupantes.Length == ocupantes.Select(p => p.seatIndex).Distinct().Count(), "dois ocupantes no mesmo banco");
                    Verificar(s.Cars[0].driver == ocupantes.Single(p => p.seatIndex == 0).id, "piloto divergente");
                }
            }

            l.salas[1].Request("enter", 0);
            Banco(1,0);
            void Pedir(int i, int banco)
            {
                var alvo = l.salas[i].SquadRoster.Single(r => r.id == l.Id(1));
                Verificar(l.salas[i].PodePedirCarona(alvo), "botão de carona deveria estar liberado");
                l.salas[i].PedirCarona(alvo);
                Banco(i,banco);
            }

            Pedir(2,1);
            Pedir(3,2);
            Pedir(0,3);
            l.Cair(2);
            Verificar(!h.SeatOccupied(0,1) && carro.driver == l.Id(1), "soltar banco na desconexão");
            l.Voltar(2);
            Banco(2,1);
            l.Cair(1);
            Verificar(carro.driver == 0 && !h.SeatOccupied(0,0), "soltar direção na queda");
            l.Voltar(1);
            Banco(1,0);

            l.Cair(2);
            l.salas[0].Request("seat");
            Banco(0,1);
            l.Voltar(2);
            Verificar(l.salas[2].Local.vehicle == -1 && !h.SeatOccupied(0,3), "não puxar de volta para banco ocupado");
            Pedir(2,3);
            l.salas[2].ExitVehicle(1);
            l.Esperar(() => l.salas.All(s => s.Players.Any(p => p.id == l.Id(2) &&
                p.vehicle == -1 && p.doorTime == 0)), "saída da carona");
            Verificar(carro.driver == l.Id(1), "passageiro não remove o piloto ao sair");
        }

        private static void TestarEntrega(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede);
            var h = l.Host;
            var a = l.salas[0];
            var b = l.salas[1];
            l.Posicionar(0, CostaEntregaOrla.Coleta);
            l.Posicionar(1, CostaEntregaOrla.Coleta + Vector3.right);
            int saldoA = a.Cash, saldoB = b.Cash;
            a.UsarEntregaOrla(Pedido.Aceitar);
            l.Esperar(() => b.EntregaNaOrla?.inscritos == 1, "primeiro aceite");
            b.UsarEntregaOrla(Pedido.Aceitar);
            l.Esperar(() => a.EntregaNaOrla?.fase == Etapa.Coleta, "coleta habilitada");
            b.UsarEntregaOrla(Pedido.Recolher);
            l.Esperar(() => a.EntregaNaOrla.portador == l.Id(1), "carga atribuída");
            l.Posicionar(0, CostaEntregaOrla.PontosEscolta[0]);
            l.Posicionar(1, CostaEntregaOrla.PontosSeguros[1]);
            l.Esperar(() => a.EntregaNaOrla is { pontoSeguro: 1, pontosEscolta: 1 }, "checkpoint de transporte");
            l.Cair(1);
            l.Esperar(() => a.EntregaNaOrla.portador == 0, "carga no checkpoint após queda");
            l.Voltar(1);
            Verificar(b.EntregaNaOrla is { participante: true, pontoSeguro: 1, pontosEscolta: 1 }, "estado da dupla restaurado");
            b.UsarEntregaOrla(Pedido.Recolher);
            l.Esperar(() => a.EntregaNaOrla.portador == l.Id(1), "retomar carga");
            l.Posicionar(1, CostaEntregaOrla.PontosSeguros[6]);
            l.Posicionar(0, CostaEntregaOrla.PontosEscolta[1]);
            l.Esperar(() => b.EntregaNaOrla.pontosEscolta == 2, "escolta completa");
            l.Posicionar(1, CostaEntregaOrla.Destino);
            l.Posicionar(0, CostaEntregaOrla.Destino + Vector3.right);

            l.gravacoesRestantes = 0;
            b.UsarEntregaOrla(Pedido.Entregar);
            l.Esperar(() => l.errosDeDisco > 0, "falha de escrita induzida");
            Verificar(l.Par(0).Credits == saldoA && l.Par(1).Credits == saldoB, "pagamento parcial antes da gravação");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => l.Agora >= h.entregaOrlaHost.ProximaTentativa, "prazo da próxima tentativa");
            b.UsarEntregaOrla(Pedido.Entregar);
            b.UsarEntregaOrla(Pedido.Entregar);
            l.Esperar(() => l.salas.All(s => s.EntregaNaOrla is { fase: Etapa.Concluida, bonusEscolta: true }),
                "entrega concluída");
            l.Cair(1);
            l.Voltar(1);
            b.UsarEntregaOrla(Pedido.Entregar);
            int esperado = (PremioEntregaOrla + PremioEscoltaOrla) / 2;
            l.Esperar(() => a.Cash == saldoA + esperado && b.Cash == saldoB + esperado, "cota de cada membro");
            var relido = new CostaLedger(l.caminho);
            foreach (var p in h.peers)
            {
                var conta = relido.Get(p.ResumeKey);
                Verificar(conta.cash == p.Credits && conta.history.Length == 1 && conta.history[0].amount == esperado,
                    "um único crédito da entrega após reabrir o journal");
            }
        }
    }
}
