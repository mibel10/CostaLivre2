using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaArquipelago.Barco barcoHost = new();
        private float comandoBarcoAte, maneteBarco, lemeBarco;
        internal CostaArquipelago.Barco BarcoDaSessao { get; private set; }

        internal void PilotarBarco(Vector2 entrada) =>
            Send(new Frame { type = "barco_pilotar", index = Mathf.RoundToInt(Mathf.Clamp(entrada.y, -1, 1) * 100f),
                amount = Mathf.RoundToInt(Mathf.Clamp(entrada.x, -1, 1) * 100f) });

        private bool ProcessarBarco(Peer peer, Frame pedido, float agora)
        {
            if (pedido.type is not ("barco_usar" or "barco_pilotar"))
                return barcoHost.ABordo(peer.Pose.id) && pedido.type is not ("chat" or "outfit");

            Avatar avatar = peer.Pose;
            if (HostUsesChaosRounds || !PodeCompetir(peer, agora) || avatar.vehicle >= 0 || avatar.parkourRace > 0 ||
                agora < peer.DoorUntil)
                return true;
            if (pedido.type == "barco_pilotar")
            {
                if (barcoHost.piloto == avatar.id && pedido.index is >= -100 and <= 100 && pedido.amount is >= -100 and <= 100)
                {
                    maneteBarco = pedido.index / 100f;
                    lemeBarco = pedido.amount / 100f;
                    comandoBarcoAte = agora + .32f;
                }
                return true;
            }
            if (barcoHost.ABordo(avatar.id))
            {
                if (CostaArquipelago.Atracado(barcoHost, out Vector3 cais))
                    RetirarDoBarco(peer, cais);
            }
            else if (!avatar.sliding && avatar.rollPose < 0 && Supported(avatar.pos) &&
                CostaArquipelago.Embarcar(barcoHost, avatar.id, avatar.pos))
            {
                ResetMotion(peer);
                avatar.pos = barcoHost.Assento(avatar.id);
                avatar.yaw = barcoHost.rumo;
                avatar.revision++;
            }
            return true;
        }

        private void RetirarDoBarco(Peer peer, Vector3? cais = null)
        {
            if (!barcoHost.ABordo(peer.Pose.id))
                return;
            if (barcoHost.piloto == peer.Pose.id)
                comandoBarcoAte = 0f;
            CostaArquipelago.Liberar(barcoHost, peer.Pose.id);
            if (cais.HasValue)
            {
                ResetMotion(peer);
                peer.Pose.pos = cais.Value;
                peer.Pose.revision++;
            }
        }

        private void AtualizarBarco(float agora, float dt)
        {
            if (barcoHost.piloto == 0)
                return;
            bool comandoValido = agora < comandoBarcoAte;
            CostaArquipelago.Navegar(barcoHost, comandoValido ? maneteBarco : 0f, comandoValido ? lemeBarco : 0f, dt);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || !barcoHost.ABordo(peer.Pose.id))
                    continue;
                if (!PodeCompetir(peer, agora))
                {
                    RetirarDoBarco(peer, CostaArquipelago.CaisMaisProximo(barcoHost.pos));
                    continue;
                }
                Avatar avatar = peer.Pose;
                avatar.pos = barcoHost.Assento(avatar.id);
                avatar.yaw = barcoHost.rumo;
                avatar.moving = avatar.running = avatar.aiming = avatar.sliding = avatar.crouched = false;
                avatar.standing = true;
                avatar.rollPose = avatar.jumpPose = -1;
                avatar.parkour = CostaParkour.Move.None;
            }
        }

        private static bool ValidarBarco(CostaArquipelago.Barco barco) => barco != null &&
            CostaArquipelago.PosicaoValida(barco.pos) && Finite(barco.rumo) && barco.rumo is >= 0f and <= 360f &&
            Finite(barco.velocidade) && barco.velocidade is >= -3.7f and <= 8f &&
            barco.piloto >= 0 && barco.passageiro >= 0 && (barco.passageiro == 0 || barco.piloto > 0 && barco.piloto != barco.passageiro);

        private void ResetTravessia()
        {
            barcoHost = new CostaArquipelago.Barco();
            BarcoDaSessao = null;
            comandoBarcoAte = maneteBarco = lemeBarco = 0f;
        }
    }
}
