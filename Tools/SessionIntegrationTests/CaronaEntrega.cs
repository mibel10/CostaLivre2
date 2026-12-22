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

        private static void TestarCaronaDisponibilidade(RedeKcp rede=null)
        {
            using var l=new Laboratorio(5,rede:rede);
            var h=l.Host;var carro=h.hostCars[0];var cliente=l.salas[4];
            for(int i=0;i<4;i++)OcuparBancoNoEnsaio(l,i,i,posicionar:true);
            l.Posicionar(4,carro.pos+Vector3.right*2.2f);
            l.Esperar(()=>cliente.CarRelevant(0)&&cliente.Players.Count(p=>p.vehicle==0)==4,
                "quatro bancos visíveis");
            CostaSession.RosterEntry Motorista()=>cliente.SquadRoster.Single(r=>r.id==l.Id(0));
            Verificar(Motorista().veiculoEmUsoMaisUm==1,"vitrine recebe motorista");
            bool bloqueouLotado=!cliente.PodePedirCarona(Motorista())&&
                cliente.SituacaoDaCarona(Motorista(),out int lotacao,out int capacidade)==EstadoDaCarona.Lotado&&
                lotacao==4&&capacidade==4;
            l.salas[3].ExitVehicle(1);
            l.Esperar(()=>cliente.Players.Count(p=>p.vehicle==0)==3&&l.Agora>h.doorBusyUntil[0],
                "um banco liberado");
            Verificar(cliente.PodePedirCarona(Motorista()),"vitrine torna a carona disponível quando um banco libera");
            carro.yaw=0f;carro.frontDamage=.75f;
            h.AvariarFrota(0,carro.pos+Vector3.forward*2f,27f,l.Agora,false);
            Verificar(carro.fuelBurning&&h.sceneVehicles[0].FuelBurning,"incêndio real no modelo autoritativo");
            l.Esperar(()=>cliente.CarRelevant(0)&&cliente.Cars[0].fuelBurning,"incêndio apresentado ao convidado");
            bool bloqueouFogo=!cliente.PodePedirCarona(Motorista())&&
                cliente.SituacaoDaCarona(Motorista(),out _,out _)==EstadoDaCarona.Incendio;
            // Mesmo pedido atrasado ou manipulado não supera a autoridade.
            cliente.Send(new Frame{type="garagem_carona",index=0,amount=l.Id(0)});
            for(int i=0;i<15;i++)l.Passo();
            Verificar(l.Par(4).Pose.vehicle<0&&cliente.Local.vehicle<0,"host recusa entrada em chamas");
            Verificar(bloqueouLotado&&bloqueouFogo,$"vitrine recusa estado sem vaga e em chamas (lotado={bloqueouLotado},fogo={bloqueouFogo})");
        }

        private static void OcuparBancoNoEnsaio(Laboratorio l, int pessoa, int banco, bool posicionar)
        {
            if (posicionar)
                l.Posicionar(pessoa, l.Host.hostCars[0].pos + (banco == 0 ? Vector3.left : Vector3.right) * 2.2f);
            l.salas[pessoa].Request("enter", 0);
            l.Esperar(() => l.salas[pessoa].Local.vehicle == 0 && l.salas[pessoa].Local.seatIndex == banco &&
                l.salas[pessoa].Local.doorTime == 0, "banco atribuído sem transição pendente");
        }

        private static void TestarRetomadaComPortaOcupada(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var carro = l.Host.hostCars[0];
            for (int i = 0; i < 3; i++)
                OcuparBancoNoEnsaio(l, i, i, posicionar: true);
            for (int vez = 0; vez < 2; vez++)
            {
                l.Cair(2);
                l.Voltar(2, jogar: false);
                Verificar(l.Par(2).BancoAoCair.Banco == 2 && l.Par(2).BancoAoCair.CarroMaisUm == 1 &&
                    !l.Host.SeatOccupied(0, 2), "intenção do banco original ainda livre");
                l.salas[1].ExitVehicle(1);
                l.Esperar(() => l.Par(1).Pose.vehicle < 0 && l.Agora < l.Host.doorBusyUntil[0],
                    "um passageiro desce por outra porta",
                    prepararPose: (i, pose) => { if (i == 2) pose.playing = false; });
                l.Esperar(() => l.Par(2).Pose.playing, "primeira pose de jogo após retorno");
                Verificar(l.Agora < l.Host.doorBusyUntil[0] && !l.Host.SeatOccupied(0, 2),
                    $"a primeira pose chegou durante a animação sem tomar o banco (agora={l.Agora:F2}, porta={l.Host.doorBusyUntil[0]:F2}, ocupado={l.Host.SeatOccupied(0,2)}, vez={vez})");
                l.Esperar(() => l.salas.All(s => s.Players.Any(p => p.id == l.Id(2) && p.vehicle == 0 && p.seatIndex == 2)),
                    "o anfitrião não retomou o mesmo banco quando a outra porta liberou");
                Verificar(carro.driver == l.Id(0) && !l.Host.SeatOccupied(0, 1) &&
                    l.Par(2).BancoAoCair.CarroMaisUm == 0, "o banco vizinho ou o piloto mudaram");
                if (vez == 0)
                    OcuparBancoNoEnsaio(l, 1, 1, posicionar: false);
            }
        }

        private static void TestarConcorrenciaNaPorta()
        {
            for (int caso = 0; caso < 2; caso++)
            {
                using var l = new Laboratorio(4);
                for (int i = 0; i < 4; i++)
                    OcuparBancoNoEnsaio(l, i, i, posicionar: true);
                l.Cair(2);
                l.Voltar(2, jogar: false);
                float prazo = l.Par(2).BancoAoCair.Ate;
                l.salas[3].ExitVehicle(1);
                l.Esperar(() => l.Par(3).Pose.vehicle < 0 && l.Agora < l.Host.doorBusyUntil[0],
                    "outro ocupante está descendo",
                    prepararPose: (i, pose) => { if (i == 2) pose.playing = false; });
                l.Esperar(() => l.Par(2).Pose.playing, "uma primeira pose com a porta em uso");
                Verificar(l.Agora < l.Host.doorBusyUntil[0] && l.Par(2).BancoAoCair.Ate == prazo &&
                    !l.Host.SeatOccupied(0, 2), "a espera não estende a reserva nem bloqueia o banco");

                if (caso == 0)
                {
                    l.salas[1].Request("seat");
                    l.Esperar(() => l.Par(1).Pose.seatIndex == 2 &&
                        l.salas.All(s => s.Players.Any(p => p.id == l.Id(1) && p.vehicle == 0 && p.seatIndex == 2)),
                        "outro ocupante pôde escolher o banco durante a espera");
                }
                else
                {
                    l.salas[2].Request("enter", 0);
                    l.Esperar(() => l.Par(2).BancoAoCair.CarroMaisUm == 0 &&
                        l.Agora < l.Host.doorBusyUntil[0], "pedido manual cancelou a tentativa automática");
                }
                l.Esperar(() => l.Agora > l.Host.doorBusyUntil[0] + .35f, "porta liberada e estados atualizados");
                Verificar(l.Par(2).Pose.vehicle < 0 && l.salas[2].Local.vehicle < 0 &&
                    l.Par(2).BancoAoCair.CarroMaisUm == 0 &&
                    l.Host.SeatOccupied(0, 2) == (caso == 0),
                    "retomada automática reocupou um banco cancelado ou já tomado");
            }
        }

        private static void TestarLimitesDaRetomadaVeicular(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            OcuparBancoNoEnsaio(l, 0, 0, posicionar: true);
            OcuparBancoNoEnsaio(l, 1, 1, posicionar: true);
            l.Posicionar(2, l.Host.hostCars[0].pos + Vector3.right * 2.2f);
            l.Cair(1);
            l.Cair(2);
            l.Voltar(2);
            Verificar(l.salas[2].Local.vehicle < 0 && !l.Host.SeatOccupied(0, 1),
                "um par próximo sem vínculo herdou o banco");
            l.Voltar(1, jogar: false);
            float prazo = l.Par(1).BancoAoCair.Ate;
            Verificar(l.Agora < prazo && l.Par(1).BancoAoCair.Banco == 1, "o par certo voltou com a intenção original");
            l.Esperar(() => l.Agora >= prazo, "fim do prazo original no lobby", 140, .25f,
                prepararPose: (i, pose) => { if (i == 1) pose.playing = false; });
            l.Esperar(() => l.salas[1].Local.playing, "par certo entrou no jogo após o prazo");
            Verificar(l.salas[1].Local.vehicle < 0 && l.Par(1).BancoAoCair.CarroMaisUm == 0 &&
                !l.Host.SeatOccupied(0, 1) && l.Host.hostCars[0].driver == l.Id(0),
                "um banco vencido foi retomado");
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
