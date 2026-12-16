using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void ComecarTombo(Vehicle carro, float sentido)
        {
            if (carro.sentidoTombo == 0f && !carro.wrecked) carro.sentidoTombo = sentido;
        }

        private void MarcarImpactoAcrobatico(int indice, Vector3 normal, float velocidade)
        {
            if (EmCirculacao(indice)) return;
            Vehicle carro = hostCars[indice];
            if (sceneVehicles[indice].IsBike)
            {
                if (velocidade >= 15f) carro.impactoEjecao = Mathf.Max(carro.impactoEjecao, velocidade);
                return;
            }
            float lateral = Vector3.Dot(normal, Quaternion.Euler(0f, carro.yaw, 0f) * Vector3.right);
            if (velocidade >= 16f && Mathf.Abs(lateral) > .54f) ComecarTombo(carro, Mathf.Sign(lateral));
        }

        private void AtualizarAcrobaciasDoCarro(int indice, Vehicle carro, float dt, float agora)
        {
            CostaVehicle modelo = sceneVehicles[indice];
            float y = carro.voo.Passo(carro.pos, dt, out float impacto);
            float deslocamento = y - carro.pos.y;
            if (Mathf.Abs(deslocamento) > .001f)
            {
                Vector3 vertical = Mathf.Sign(deslocamento) * Vector3.up;
                float livre = modelo.SimulatedTravel(carro.pos, Quaternion.Euler(0f, carro.yaw, 0f),
                    vertical, Mathf.Abs(deslocamento));
                carro.pos.y += Mathf.Sign(deslocamento) * livre;
                if (livre + .005f < Mathf.Abs(deslocamento)) carro.voo = default;
                bool mudou = modelo.SetAuthoritativePose(carro.pos, carro.yaw);
                if (carro.driver == identity)
                    mudou |= modelo.FollowChaosHeight(carro.pos.y, snap: true);
                if (mudou) Physics.SyncTransforms();
                foreach (Peer ocupante in peers)
                    if (ocupante.Ready && ocupante.Pose.vehicle == indice) ocupante.Pose.pos = carro.pos;
            }
            carro.arfagem = -Mathf.Clamp(carro.voo.Velocidade * 2.4f, -18f, 23f);
            if (impacto > 5f) DamageCar(carro, impacto * 2f);
            if (impacto > 8f && !modelo.IsBike && Mathf.Abs(carro.speed) > 14f) ComecarTombo(carro, 1f);
            if (carro.sentidoTombo != 0f)
            {
                carro.capotamento = Mathf.MoveTowards(carro.capotamento, carro.sentidoTombo * 180f, dt * 210f);
                if (Mathf.Abs(carro.capotamento) >= 120f)
                    carro.speed = Mathf.MoveTowards(carro.speed, 0f, 25f * dt);
                if (Mathf.Abs(carro.capotamento) >= 179f)
                {
                    carro.tempoCapotado += dt;
                    if (carro.tempoCapotado >= 3f) modelo.AvaliarIncendioPorImpacto(28f);
                }
            }
            bool empinar = modelo.IsBike && carro.driver != 0 && carro.pediuGrau && carro.speed > 3f && !carro.wrecked;
            carro.grau = Mathf.MoveTowards(carro.grau, empinar ? 30f : 0f, dt * 110f);
            float ej = carro.impactoEjecao;
            carro.impactoEjecao = 0f;
            carro.fuelBurning = modelo.FuelBurning;
            if (ej <= 0f) return;

            Quaternion orientacao = Quaternion.Euler(0f, carro.yaw, 0f);
            Vector3 rumo = orientacao * Vector3.forward;
            int ladoUsado = 0;
            foreach (Peer ocupante in peers)
            {
                if (!ocupante.Ready || ocupante.Pose.vehicle != indice) continue;
                // A garupa e o piloto não podem iniciar a mesma parábola.
                // Escolha a segunda saída livre de fato, sem atravessar paredes.
                int lado = ocupante.Pose.seatIndex == 0 ? -1 : 1;
                if (!modelo.TryBestExit(carro.pos, orientacao, lado, out int escolhido, out Vector3 saida))
                    continue;
                if (escolhido == ladoUsado)
                {
                    if (modelo.TryExit(carro.pos, orientacao, -ladoUsado, out Vector3 oposta))
                        saida = oposta;
                    else
                    {
                        // Um corredor estreito pode ter só um ponto de saída.
                        // Sem outro destino livre, mantenha o segundo ocupante no banco.
                        Vector3 destino = saida - rumo * .86f;
                        if (!SaidaDeEjecaoLivre(saida, destino))
                        {
                            destino = saida + rumo * .86f;
                            if (!SaidaDeEjecaoLivre(saida, destino)) continue;
                        }
                        saida = destino;
                    }
                }
                ladoUsado = escolhido;
                ReleaseVehicle(ocupante);
                CancelarRecarga(ocupante);
                ResetMotion(ocupante);
                ocupante.Pose.pos = saida;
                ocupante.Pose.revision++;
                int dano = CostaVehicle.DanoDaEjecao(ej);
                bool fatal = dano >= ocupante.Pose.health;
                ApplyFallDamage(ocupante, dano, agora);
                if (fatal) continue;
                ocupante.Pose.ejetado = true;
                ocupante.Pose.standing = false;
                ocupante.fimDaEjecao = agora + .9f;
                ocupante.impulsoDaEjecao = rumo * Mathf.Min(10f, ej * .46f) + Vector3.up * 5.4f;
            }
            carro.pediuGrau = false;
            carro.speed = 0f;
        }

        private static bool SaidaDeEjecaoLivre(Vector3 origem, Vector3 destino) =>
            Supported(destino) && CostaParkour.Fits(destino) && CostaParkour.Sweep(origem, destino);

        private void AvancarEjecao(Peer peer, float dt, float agora)
        {
            Avatar avatar = peer.Pose;
            Vector3 antes = avatar.pos;
            peer.impulsoDaEjecao.y -= 15f * dt;
            Vector3 alvo = antes + peer.impulsoDaEjecao * dt;
            if (peer.impulsoDaEjecao.y <= 0f && Physics.Raycast(antes + Vector3.up * .2f, Vector3.down,
                out RaycastHit piso, Mathf.Abs(peer.impulsoDaEjecao.y * dt) + .2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && piso.normal.y > .6f)
            {
                avatar.pos.y = piso.point.y;
                peer.fimDaEjecao = agora;
            }
            else if (CostaParkour.Sweep(antes, alvo)) avatar.pos = alvo;
            else peer.fimDaEjecao = agora;

            avatar.jumpPose = Mathf.Clamp01(1f - (peer.fimDaEjecao - agora) / .9f);
            if (agora < peer.fimDaEjecao) return;
            ResetMotion(peer);
            peer.LastPose = agora;
            avatar.standing = Supported(avatar.pos);
            avatar.revision++;
        }
    }
}
