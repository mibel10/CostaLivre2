using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal CostaRacha.Vista RachaRecebido { get; private set; }
        internal bool RachaDisponivel { get; private set; }

        private bool PilotoDeRacha(Peer peer, float agora, out Vehicle carro)
        {
            carro = null;
            if (HostUsesChaosRounds || !PodeUsarProvas(peer, agora) || peer.Account == null ||
                peer.Pose.police || peer.Pose.seatIndex != 0 || peer.Pose.ejetado ||
                peer.Pose.doorCar >= 0 || hostCars == null || (uint)peer.Pose.vehicle >= (uint)hostCars.Length)
                return false;
            carro = hostCars[peer.Pose.vehicle];
            return carro != null && carro.driver == peer.Pose.id && !carro.wrecked && !carro.fuelBurning &&
                Mathf.Abs(carro.capotamento) < 60f && Mathf.Abs(carro.arfagem) < 45f &&
                !temporadaHost.Estado(peer.ResumeKey).ativo && !criadorHost.EmProva(peer.Pose.id) &&
                peer.SideJob?.Active != true;
        }

        private bool ComandoDeRacha(Peer peer, Frame msg, float agora)
        {
            if (msg.type == "racha_cancelar")
            {
                peer.Racha?.Cancelar();
                return true;
            }
            if (msg.type != "racha_entrar") return false;
            if (!CostaRacha.Valida(msg.index) || !PilotoDeRacha(peer, agora, out var carro) ||
                peer.Carga21 is { Ativo: true } or { Pendente: true } || peer.Servico21?.Ocupado == true ||
                string.IsNullOrEmpty(peer.ResumeKey) || ledger?.Disponivel != true ||
                agora < peer.ProximoRacha || Mathf.Abs(carro.speed) > 2.8f ||
                CostaRacha.Pistas[msg.index].Modo == CostaRacha.Modalidade.Drift && sceneVehicles[peer.Pose.vehicle].IsBike)
                return true;
            peer.ProximoRacha = agora + .65f;
            (peer.Racha ??= new CostaRacha.Tentativa()).Iniciar(msg.index, peer.Pose.vehicle, carro.pos, agora, WorldHour);
            return true;
        }

        private void AtualizarRachas(float agora)
        {
            foreach (Peer peer in peers)
            {
                if (peer.Racha is not { } tentativa) continue;
                if (tentativa.Ativa)
                {
                    bool validou = PilotoDeRacha(peer, agora, out var carro);
                    tentativa.Avancar(peer.Pose.vehicle, validou, carro?.pos ?? default,
                        carro?.yaw ?? 0f, carro?.speed ?? 0f,
                        carro is null ? 0f : carro.frontDamage + carro.rearDamage, agora, carro?.chaosBraking == true);
                }
                TentarPagarRacha(peer, agora);
            }
            // Uma perda de transporte não pode descartar um resultado confirmado.
            // O peer nunca está nas duas listas: a vaga é retirada antes da retomada.
            foreach (var vaga in disconnected.Values)
                TentarPagarRacha(vaga.State, agora);
        }

        private void TentarPagarRacha(Peer peer, float agora)
        {
            if (!peer.Ready || peer.Racha is not { PagamentoPendente: true } tentativa ||
                agora < peer.ProximoRacha || ledger == null)
                return;
            peer.ProximoRacha = agora + 2.5f;
            if (ledger.GravarRacha(peer.Account, tentativa.Id, tentativa.Resultado))
                tentativa.ConfirmarPagamento();
        }

        private static void EscreverRacha(Peer peer, float agora)
        {
            if (peer.Racha == null || peer.Racha.Id < 0) return;
            var vista = peer.Snapshot.racha ??= new CostaRacha.Vista();
            peer.Racha.Preencher(vista, agora, peer.Account?.recordesRacha?.Ler(peer.Racha.Id) ?? 0);
        }
    }
}
