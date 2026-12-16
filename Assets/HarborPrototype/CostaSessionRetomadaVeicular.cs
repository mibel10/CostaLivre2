using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // A vaga nunca fica bloqueada durante a queda. Só o anfitrião conserva esta
        // intenção junto da identidade já autenticada; não há novo campo no protocolo.
        private void DesembarcarNaQueda(Peer peer, float agora)
        {
            Avatar pose = peer.Pose;
            if (pose == null || pose.vehicle < 0)
                return;

            int indice = pose.vehicle;
            Vehicle carro = hostCars[indice];
            int banco = pose.seatIndex;
            int lado = (banco & 1) == 0 ? -1 : 1;
            bool guardarBanco = !HostUsesChaosRounds && pose.playing && !carro.wrecked &&
                (banco == 0) == (carro.driver == pose.id);

            ReleaseVehicle(peer);
            ResetMotion(peer);
            pose.moving = pose.running = pose.aiming = pose.crouched = pose.boosting = pose.braking = false;
            pose.standing = true;
            pose.bikeLean = 0;
            pose.yaw = carro.yaw;
            // O centro do carro não é uma posição válida para o personagem a pé.
            pose.pos = SaidaNaQueda(indice, lado, out Vector3 saida) ? saida : RetornoAPe(pose);
            if (guardarBanco)
                peer.BancoAoCair = (indice + 1, banco, carro.GeracaoDeUso, agora + 18f, pose.pos);
        }

        private bool SaidaNaQueda(int indice, int lado, out Vector3 saida)
        {
            Vehicle carro = hostCars[indice];
            CostaVehicle modelo = sceneVehicles[indice];
            Quaternion rotacao = Quaternion.Euler(0, carro.yaw, 0);
            return modelo.TryExit(carro.pos, rotacao, lado, out saida) && ValidPoint(saida) ||
                modelo.TryExit(carro.pos, rotacao, -lado, out saida) && ValidPoint(saida);
        }

        private Vector3 RetornoAPe(Avatar pose) =>
            pose.police ? PoliceSpawn + Vector3.right * (pose.id % 4) : FindCriminalSpawn();

        private bool ConsumirRetomadaVeicular(Peer peer, float agora)
        {
            var vaga = peer.BancoAoCair;
            peer.BancoAoCair = default;
            int indice = vaga.CarroMaisUm - 1;
            Avatar pose = peer.Pose;
            if ((uint)indice >= (uint)hostCars.Length || HostUsesChaosRounds || !pose.playing ||
                pose.vehicle >= 0 || pose.seat >= 0 || pose.lift >= 0 || agora < peer.HeldUntil ||
                !Near(pose.pos, vaga.Saida, .45f))
                return false;

            Vehicle carro = hostCars[indice];
            CostaVehicle modelo = sceneVehicles[indice];
            // A rua pode ter mudado entre as duas conexões. Nunca embarque à
            // distância, através de uma parede ou tomando a vaga de quem chegou.
            if (!CostaParkour.Fits(pose.pos) || !Supported(pose.pos))
            {
                bool perto = Near(carro.pos, pose.pos, 4f);
                pose.pos = perto && SaidaNaQueda(indice, (vaga.Banco & 1) == 0 ? -1 : 1, out Vector3 saida)
                    ? saida : RetornoAPe(pose);
                pose.revision++;
                peer.LastPose = agora;
                return true;
            }
            if (agora >= vaga.Ate || carro.GeracaoDeUso != vaga.Geracao || carro.wrecked || carro.fuelBurning ||
                !CostaQuadrosDaSessao.BancoValido(vaga.Banco, modelo.SeatCount) || SeatOccupied(indice, vaga.Banco) ||
                vaga.Banco == 0 && carro.driver != 0 || Mathf.Abs(carro.speed) >= 3f ||
                Mathf.Abs(carro.chaosVerticalSpeed) >= .01f || carro.pos.y >= .15f || !Near(carro.pos, pose.pos, 4f))
                return false;

            // Só a animação da porta permite tentar de novo. A vaga continua
            // livre para os demais e o prazo original não muda.
            if (agora < doorBusyUntil[indice])
            {
                if (doorBusyUntil[indice] < vaga.Ate)
                    peer.BancoAoCair = vaga;
                return false;
            }
            if (!modelo.TryBoard(pose.pos, carro.pos, Quaternion.Euler(0, carro.yaw, 0), out _, out _))
                return false;

            if (vaga.Banco == 0)
            {
                carro.driver = pose.id;
                carro.speed = 0;
            }
            pose.vehicle = indice;
            pose.seatIndex = vaga.Banco;
            pose.pos = carro.pos;
            pose.yaw = carro.yaw;
            pose.standing = false;
            pose.revision++;
            peer.LastPose = agora;
            return true;
        }

        private void ReleaseVehicle(Peer peer)
        {
            if (peer.Pose == null || peer.Pose.vehicle < 0)
                return;

            Vehicle car = hostCars[peer.Pose.vehicle];
            if (car.driver == peer.Pose.id)
                car.driver = 0;
            peer.Pose.vehicle = -1;
            peer.Pose.seatIndex = 0;
        }

        private bool SeatOccupied(int vehicleIndex, int seatIndex)
        {
            if (seatIndex == 1 && hostCars != null && (uint)vehicleIndex < hostCars.Length &&
                hostCars[vehicleIndex]?.corrida?.historia == true) return true;
            foreach (Peer p in peers)
                if (p.Ready && p.Pose.vehicle == vehicleIndex &&
                    (p.Pose.seatIndex == seatIndex || seatIndex == 1 && p.Pose.seatIndex == 0 &&
                        p.SideJob?.Current.job == CostaSideJobs.JobType.Taxi))
                    return true;
            return false;
        }

        private int FindFreePassengerSeat(int vehicleIndex, int seatCount)
        {
            for (int s = 1; s < seatCount; s++)
                if (!SeatOccupied(vehicleIndex, s))
                    return s;
            return -1;
        }
    }
}
