using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal CostaCargas21.Vista Carga21Recebida { get; private set; }
        internal bool Carga21Disponivel { get; private set; }

        private bool PilotoCarga21(Peer peer, float agora, out Vehicle veiculo)
        {
            veiculo = null;
            if (!PodeUsarProvas(peer, agora) || !peer.Pose.playing || peer.Pose.police ||
                peer.Pose.seatIndex != 0 || peer.Pose.ejetado || peer.Pose.doorCar >= 0 ||
                !CostaCargas21.VeiculoDeCarga(peer.Pose.vehicle, true) || hostCars == null ||
                (uint)peer.Pose.vehicle >= (uint)hostCars.Length || peer.SideJob?.Active == true ||
                peer.Racha?.Ativa == true || temporadaHost.Estado(peer.ResumeKey).ativo ||
                criadorHost.EmProva(peer.Pose.id) || peer.Football != null)
                return false;
            veiculo = hostCars[peer.Pose.vehicle];
            return veiculo != null && veiculo.driver == peer.Pose.id && !veiculo.wrecked && !veiculo.fuelBurning &&
                Mathf.Abs(veiculo.capotamento) < 55f && Mathf.Abs(veiculo.arfagem) < 40f;
        }

        private bool ComandoCarga21(Peer peer, Frame msg, float agora)
        {
            if (msg.type == "c21_sair")
            {
                peer.Carga21?.Cancelar();
                return true;
            }
            if (msg.type is not ("c21_entrar" or "c21_usar")) return false;
            if (!peer.Ready || peer.Account == null || ledger?.Disponivel != true ||
                agora < peer.ProximoComandoCarga21 || !PilotoCarga21(peer, agora, out var carro))
                return true;
            peer.ProximoComandoCarga21 = agora + .30f;
            if (msg.type == "c21_entrar")
            {
                if (CostaCargas21.Valida(msg.index) && peer.Servico21?.Ocupado != true && !ledger.TemPagamentoServico(peer.Account))
                    (peer.Carga21 ??= new CostaCargas21.Contrato()).Iniciar(msg.index, peer.Pose.vehicle, carro.pos, carro.speed, agora, online: true);
            }
            else if (peer.Carga21 is { } contrato && contrato.Id == msg.index && (int)contrato.Estado == msg.amount)
                contrato.Usar(peer.Pose.vehicle, carro.pos, carro.yaw, carro.speed, agora);
            return true;
        }

        internal void InteragirCarga21(int id, int fase) =>
            Send(new Frame { type = "c21_usar", index = id, amount = fase });

        private void AtualizarCargas21(float agora)
        {
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Carga21 is not { } contrato) continue;
                if (contrato.Ativo)
                {
                    bool valida = PilotoCarga21(peer, agora, out var carro);
                    contrato.Amostrar(peer.Pose.vehicle, valida, carro?.pos ?? default, carro?.yaw ?? 0f,
                        carro?.speed ?? 0f, carro == null ? 0f : carro.frontDamage + carro.rearDamage, agora);
                }
                if (!contrato.Pendente || agora < peer.ProximoDepositoCarga21) continue;
                peer.ProximoDepositoCarga21 = agora + 2.5f;
                contrato.Depositar(ledger, peer.Account);
            }
        }

        private static void EscreverCarga21(Peer peer, float agora)
        {
            if (peer.Carga21 is not { Id: >= 0 } contrato) return;
            contrato.Preencher(peer.Snapshot.c21 ??= new CostaCargas21.Vista(), agora);
        }
    }
}
