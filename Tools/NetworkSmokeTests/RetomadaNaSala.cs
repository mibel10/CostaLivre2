using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal static void TestarRetomada(Action<bool> verificar)
        {
            var teste = new CostaSession();
            var motorista = new Peer { Pose = new Avatar { id = 81, vehicle = 16 } };
            teste.peers.Add(motorista);
            teste.hostCars[16].corrida = new CostaSideJobs.View { historia = true };
            verificar(teste.SeatOccupied(16, 1) && teste.FindFreePassengerSeat(16, 4) == 2);
            teste.hostCars[16].corrida = null;
            motorista.SideJob = new CostaSideJobs();
            motorista.SideJob.Current.job = CostaSideJobs.JobType.Taxi;
            verificar(teste.FindFreePassengerSeat(16, 4) == 2);
            motorista.SideJob = null;
            verificar(teste.FindFreePassengerSeat(16, 4) == 1);
            for (int banco = 0; banco < 4; ++banco)
            for (int cenario = 0; cenario < 17; ++cenario)
            {
                var sala = new CostaSession();
                var condutor = new Peer { Pose = new Avatar { id = 55, vehicle = 16 } };
                var atual = new Peer { Pose = new Avatar { id = 77, vehicle = 16, seatIndex = banco, moving = true, aiming = true } };
                var carro = sala.hostCars[16];
                carro.pos = atual.Pose.pos = new Vector3(63, 0, 73);
                carro.driver = banco == 0 ? atual.Pose.id : condutor.Pose.id;
                if (banco > 0) sala.peers.Add(condutor);
                if (cenario == 11) sala.sceneVehicles[16].ladoBloqueado = 2;
                if (cenario == 12) sala.sceneVehicles[16].ladoBloqueado = banco % 2 == 0 ? -1 : 1;
                if (cenario == 13) sala.hostChaos = new ChaosView { mode = CostaChaosMode.Rounds };
                sala.peers.Add(atual);
                sala.DesembarcarNaQueda(atual, 10);
                verificar(atual.Pose.vehicle == -1 && atual.Pose.standing && !atual.Pose.moving && !atual.Pose.aiming);
                verificar(carro.driver == (banco == 0 ? 0 : condutor.Pose.id));
                verificar(Vector3.Distance(atual.Pose.pos, carro.pos) > 1f);
                verificar(!sala.SeatOccupied(16, banco));
                sala.peers.Remove(atual);
                var volta = new Peer { Pose = atual.Pose, BancoAoCair = atual.BancoAoCair };
                sala.peers.Add(volta);
                float agora = 10.5f;
                switch (cenario)
                {
                    case 1: agora = 28f; break;
                    case 2: carro.GeracaoDeUso++; break;
                    case 3: carro.wrecked = true; break;
                    case 4: carro.speed = 3f; break;
                    case 5: carro.pos += Vector3.right * 15f; break;
                    case 6: sala.doorBusyUntil[16] = 15; break;
                    case 7: carro.fuelBurning = true; break;
                    case 8: carro.chaosVerticalSpeed = .7f; break;
                    case 9: sala.peers.Add(new Peer { Pose = new Avatar { id = 111, seatIndex = banco, vehicle = 16 } });
                        if (banco == 0) carro.driver = 111;
                        break;
                    case 10: sala.sceneVehicles[16].ladoBloqueado = 2; break;
                    case 14: CostaParkour.obstruido = true; break;
                    case 15: volta.Pose.pos += new Vector3(0f, 0f, .55f); break;
                    case 16: sala.doorBusyUntil[16] = 29f; break;
                }
                int anterior = carro.driver;
                bool alterado = sala.ConsumirRetomadaVeicular(volta, agora);
                CostaParkour.obstruido = false;
                bool embarcou = cenario is 0 or 12;
                verificar(alterado == (embarcou || cenario == 14));
                verificar(volta.Pose.vehicle == (embarcou ? 16 : -1));
                verificar(!embarcou || volta.Pose.seatIndex == banco && volta.Pose.revision == 1);
                verificar(carro.driver == (embarcou && banco == 0 ? 77 : anterior));
                verificar(!sala.ConsumirRetomadaVeicular(volta, agora + .1f));
                if (cenario == 6)
                {
                    verificar(volta.BancoAoCair.Ate == 28f && sala.ConsumirRetomadaVeicular(volta, 15f));
                    verificar(volta.Pose.vehicle == 16 && volta.Pose.seatIndex == banco);
                }
                else
                    verificar(volta.BancoAoCair.CarroMaisUm == 0);
            }
        }
    }
}
