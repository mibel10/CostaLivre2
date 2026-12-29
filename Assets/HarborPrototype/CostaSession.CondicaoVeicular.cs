using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private const int AvisoAbastecido = 1082, AvisoRevisado = 1083, AvisoServicoRecusado = 1084;
        private float proximaGravacaoDaFrotaOnline;
        internal int CondicaoVeicularDoPiloto { get; private set; }
        internal bool TemCondicaoVeicular => CondicaoVeicularDoPiloto > 0;
        internal CostaCondicaoVeicular.Estado CondicaoDoPiloto =>
            CostaCondicaoVeicular.Decodificar(CondicaoVeicularDoPiloto - 1);

        internal void PedirServicoVeicular(bool manutencao) =>
            PedirServicoOficina(manutencao ? 1 : 0, banco: false);

        // modo: 0 = abastecer, 1 = revisão de desgaste, 2 = reparo limpo (sem trocar cor/placa), 3 = revisão total 1-clique.
        internal void PedirServicoOficina(int modo, bool banco) =>
            Send(new Frame { type = "servico_veicular", index = modo, amount = banco ? 1 : 0, transaction = NextTransaction() });

        private bool UsaCondicaoVeicular(Peer peer, int veiculo) =>
            !HostUsesChaosRounds && peer.Pose.playing && !peer.Pose.police && CostaPostosVeiculares.Civil(veiculo);

        private static int DonoDaCondicao(Peer peer, int veiculo) =>
            peer.Account != null && (uint)veiculo < CostaVehicle.NetworkGarageSize &&
            (peer.Account.ownedVehicles & (1 << veiculo)) != 0 ? veiculo : -1;

        private void AtualizarDonoDaCondicao(Peer peer, int indice, Vehicle carro)
        {
            if (!UsaCondicaoVeicular(peer, indice)) return;
            int persistente = DonoDaCondicao(peer, indice);
            string dono = persistente >= 0 ? peer.Account.key : null;
            if (string.Equals(carro.DonoDaCondicao, dono, System.StringComparison.Ordinal)) return;
            if (dono != null)
                carro.CondicaoVeicular = CostaLedger.EstadoDaFrota(peer.Account, persistente);
            carro.DonoDaCondicao = dono;
        }

        private int NivelParaPiloto(Peer peer)
        {
            int indice = peer.Pose.vehicle;
            if (indice < 0 || indice >= hostCars.Length || peer.Pose.seatIndex != 0 ||
                !UsaCondicaoVeicular(peer, indice) || hostCars[indice]?.driver != peer.Pose.id)
                return 0;
            var carro = hostCars[indice];
            AtualizarDonoDaCondicao(peer, indice, carro);
            return 1 + carro.CondicaoVeicular.Nivel();
        }

        private void RegistrarRodagemDaSala(Peer peer, int indice, Vehicle carro,
            Vector3 deslocamento, float velocidade, bool nitro, float rumo)
        {
            if (!UsaCondicaoVeicular(peer, indice)) return;
            float metros = Mathf.Sqrt(deslocamento.x * deslocamento.x + deslocamento.z * deslocamento.z);
            bool moto = sceneVehicles[indice].IsBike;
            bool derrapagem = !moto && velocidade > 5f && metros > .003f
                && Vector3.Dot(deslocamento, Quaternion.Euler(0f, rumo, 0f) * Vector3.forward) < metros * .87f;
            if (!carro.CondicaoVeicular.Rodar(metros, velocidade, nitro, moto, derrapagem)) return;
            int persistente = DonoDaCondicao(peer, indice);
            if (persistente >= 0)
                ledger?.RegistrarCondicaoVeicular(peer.Account, persistente, carro.CondicaoVeicular);
        }

        private void GravarFrotaDaSala(float agora)
        {
            if (agora < proximaGravacaoDaFrotaOnline) return;
            proximaGravacaoDaFrotaOnline = agora + 18f;
            ledger?.GravarCondicaoVeicular();
        }

        private void ReceberServicoVeicular(Peer peer, Frame pedido, float agora)
        {
            if (peer?.Pose == null || ledger == null || !peer.Pose.playing || peer.Pose.health <= 0 ||
                peer.Pose.seatIndex != 0 || pedido.index is < 0 or > 3 || pedido.amount is not (0 or 1) ||
                pedido.transaction <= 0 || agora < peer.DoorUntil || agora < peer.HeldUntil)
                return;
            int indice = peer.Pose.vehicle;
            if ((uint)indice >= (uint)hostCars.Length || !UsaCondicaoVeicular(peer, indice))
                return;
            var carro = hostCars[indice];
            if (carro == null || carro.driver != peer.Pose.id || carro.wrecked || carro.fuelBurning ||
                Mathf.Abs(carro.capotamento) > 1f || Mathf.Abs(carro.chaosVerticalSpeed) > .05f)
                return;
            bool naOficina = CostaBuildTuning.AtWorkshop(carro.pos) &&
                CostaBuildTuning.AtWorkshop(peer.Pose.pos) && Mathf.Abs(carro.speed) <= .52f;
            bool fromBank = naOficina && pedido.amount == 1;
            int modo = pedido.index;
            AtualizarDonoDaCondicao(peer, indice, carro);

            if (modo is 0 or 1)
            {
                bool manutencao = modo == 1;
                bool autorizado = CostaPostosVeiculares.Cotar(carro.pos, carro.speed, manutencao, carro.CondicaoVeicular, out _)
                    || (naOficina && carro.CondicaoVeicular.Preco(manutencao) > 0);
                if (!autorizado || !ledger.ComprarServicoVeicular(peer.Account, DonoDaCondicao(peer, indice),
                        carro.CondicaoVeicular, manutencao, pedido.transaction, out var estado, fromBank: fromBank))
                {
                    SetNotice(peer, AvisoServicoRecusado);
                    return;
                }
                carro.CondicaoVeicular = estado;
                SetNotice(peer, manutencao ? AvisoRevisado : AvisoAbastecido);
                return;
            }

            if (!naOficina)
            {
                SetNotice(peer, AvisoServicoRecusado);
                return;
            }
            bool bodyDamaged = carro.frontDamage > 0f || carro.rearDamage > 0f;
            bool tiresBroken = carro.tireMask != 0;
            bool glassBroken = carro.glassMask != 0;
            bool hacker = CostaCrewSystem.HasActiveRole(peer.Account.crew, CostaCrewSystem.RoleHacker);
            int custoReparo = CostaBuildExtras.PriceCleanRepair(bodyDamaged, tiresBroken, glassBroken, hacker);
            bool incluirAbastecer = modo == 3;
            bool incluirRevisao = modo == 3;

            if (!ledger.ComprarPacoteOficina(peer.Account, DonoDaCondicao(peer, indice), carro.CondicaoVeicular,
                    incluirAbastecer, incluirRevisao, custoReparo, fromBank, pedido.transaction, out var novoEstado))
            {
                SetNotice(peer, AvisoServicoRecusado);
                return;
            }
            carro.CondicaoVeicular = novoEstado;
            if (custoReparo > 0)
            {
                carro.frontDamage = carro.rearDamage = 0f;
                carro.tireMask = carro.glassMask = 0;
                carro.sujeira = 0f;
                sceneVehicles[indice].ResetCombat();
                sceneVehicles[indice].SetDamage(Vector2.zero);
            }
            SetNotice(peer, modo == 3 ? AvisoRevisado : 36);
        }
    }
}
