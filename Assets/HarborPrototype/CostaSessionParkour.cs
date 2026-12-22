using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // Estado por valor: os prazos, a altura de saída e a reserva de borda
        // são publicados juntos, só após validar o percurso inteiro e o orçamento.
        private struct TravessiaAPe
        {
            internal float AirborneSince, TakeoffHeight, FallPeak;
            internal CostaParkour.Move ParkourLast;
            internal CostaParkour.Ledge ParkourLedge;
            internal Vector3 ParkourNormal, ParkourAlong, EncaixeDoGancho;
            internal int VeiculoDoGancho;
            internal float ParkourUntil, ParkourReady, ParkourY;
        }

        private bool ValidateParkour(Peer peer, Avatar pose, float now, float elapsed, bool supported,
            ref TravessiaAPe passo, out float speed)
        {
            speed = 0;
            Avatar avatar = peer.Pose;
            if (pose.parkour == CostaParkour.Move.None)
            {
                if ((passo.ParkourLast is CostaParkour.Move.WallRun or CostaParkour.Move.WallClimb ||
                    CostaParkour.Impulso(passo.ParkourLast)) && passo.AirborneSince >= 0)
                {
                    passo.AirborneSince = now - .38f;
                    passo.TakeoffHeight = avatar.pos.y;
                }
                passo.ParkourLast = CostaParkour.Move.None;
                return true;
            }
            if (!Finite(pose.parkourProgress) || pose.parkourProgress is < 0 or > 1 ||
                !ValidPoint(pose.parkourStart) || !FiniteDirection(pose.parkourDirection) ||
                pose.crouched || pose.rollPose >= 0 || pose.aiming && pose.parkour != CostaParkour.Move.Dive)
                return false;

            Vector3 movement = pose.pos - avatar.pos;
            if (CostaParkour.Impulso(pose.parkour))
            {
                if (!ValidarImpulso(peer, pose, movement, now, elapsed, ref passo))
                    return false;
                speed = CostaParkour.Velocidade(pose.parkour);
            }
            else if (pose.parkour == CostaParkour.Move.WallClimb)
            {
                bool nova = passo.ParkourLast != CostaParkour.Move.WallClimb;
                if (nova)
                {
                    if (now < passo.ParkourReady || !NearParkourStart(avatar.pos, pose.parkourStart) ||
                        Supported(pose.parkourStart) || !CostaParkour.TryWallClimb(pose.parkourStart,
                            pose.parkourDirection, out Vector3 normal))
                        return false;
                    passo.ParkourNormal = normal;
                    passo.ParkourY = pose.parkourStart.y;
                    passo.ParkourUntil = now + CostaParkour.WallClimbTime + .12f;
                    passo.ParkourReady = passo.ParkourUntil + .18f;
                }
                if (now > passo.ParkourUntil || pose.pos.y > passo.ParkourY + 3.1f ||
                    Mathf.Abs(movement.y) > CostaParkour.WallClimbSpeed * elapsed + .22f ||
                    new Vector2(movement.x, movement.z).sqrMagnitude > (nova ? .62f : .18f) ||
                    !CostaParkour.TryWallClimb(pose.pos, -passo.ParkourNormal, out Vector3 contato) ||
                    Vector3.Dot(contato, passo.ParkourNormal) < .84f || !CostaParkour.Sweep(avatar.pos, pose.pos))
                    return false;
                speed = 1.5f;
                pose.parkourPoint = passo.ParkourNormal;
            }
            else if (pose.parkour == CostaParkour.Move.Mantle)
            {
                if (passo.ParkourLast != CostaParkour.Move.Mantle)
                {
                    if (now < passo.ParkourReady || !NearParkourStart(avatar.pos, pose.parkourStart) ||
                        pose.parkourAssisted && !Supported(pose.parkourStart) ||
                        !CostaParkour.TryLedge(pose.parkourStart, pose.parkourDirection, pose.parkourAssisted, out var ledge) ||
                        !FiniteDirection(pose.parkourPoint, limit: 4000f) ||
                        (ledge.End - pose.parkourPoint).sqrMagnitude > .21f * .21f ||
                        LedgeOccupied(peer, ledge.End, now))
                        return false;
                    passo.ParkourLedge = ledge;
                    passo.ParkourUntil = now + .65f;
                    passo.ParkourReady = now + .67f;
                }
                if (now > passo.ParkourUntil || !passo.ParkourLedge.NearPath(pose.pos) ||
                    Mathf.Abs(movement.y) > 14f * elapsed + .30f ||
                    LedgeOccupied(peer, passo.ParkourLedge.End, now))
                    return false;
                speed = 9.5f;
                pose.parkourPoint = passo.ParkourLedge.End;
                if (supported)
                    passo.FallPeak = pose.pos.y;
            }
            else if (pose.parkour == CostaParkour.Move.WallRun)
            {
                if (passo.ParkourLast != CostaParkour.Move.WallRun)
                {
                    if (now < passo.ParkourReady || !NearParkourStart(avatar.pos, pose.parkourStart) ||
                        Supported(pose.parkourStart) ||
                        !CostaParkour.TryWall(pose.parkourStart, pose.parkourDirection, out Vector3 normal, out Vector3 along))
                        return false;
                    passo.ParkourNormal = normal;
                    passo.ParkourAlong = along;
                    passo.ParkourY = pose.parkourStart.y;
                    passo.ParkourUntil = now + CostaParkour.WallTime + .12f;
                    passo.ParkourReady = now + CostaParkour.WallTime + .18f;
                }
                Vector3 lateral = movement - Vector3.up * movement.y;
                if (now > passo.ParkourUntil || pose.pos.y > passo.ParkourY + .55f ||
                    movement.y > 1.7f * elapsed + .22f ||
                    Vector3.Dot(lateral, passo.ParkourAlong) < -.17f ||
                    !CostaParkour.TryWall(pose.pos, passo.ParkourAlong, out Vector3 current, out _) ||
                    Vector3.Dot(current, passo.ParkourNormal) < .84f ||
                    !CostaParkour.Sweep(avatar.pos, pose.pos))
                    return false;
                speed = CostaParkour.WallSpeed;
                pose.parkourPoint = passo.ParkourNormal;
            }
            else if (pose.parkour == CostaParkour.Move.WallKick)
            {
                if (passo.ParkourLast is CostaParkour.Move.WallRun or CostaParkour.Move.WallClimb)
                {
                    passo.ParkourUntil = now + .29f;
                    passo.ParkourReady = now + .70f;
                    passo.AirborneSince = now - elapsed;
                    passo.TakeoffHeight = avatar.pos.y;
                }
                else if (passo.ParkourLast != CostaParkour.Move.WallKick)
                    return false;
                if (now > passo.ParkourUntil || !ValidFootHeight(in passo, avatar.pos.y, pose.pos.y, now, elapsed, supported) ||
                    Vector3.Dot(movement, passo.ParkourNormal) < -.16f ||
                    !CostaParkour.Sweep(avatar.pos, pose.pos))
                    return false;
                speed = CostaParkour.WallSpeed;
                pose.parkourPoint = passo.ParkourNormal;
            }
            else
                return false;

            passo.ParkourLast = pose.parkour;
            return true;
        }

        private bool ValidarImpulso(Peer peer, Avatar pose, Vector3 deslocamento, float agora, float dt, ref TravessiaAPe passo)
        {
            var movimento = pose.parkour;
            float velocidade = CostaParkour.Velocidade(movimento);
            bool gancho = movimento == CostaParkour.Move.Grapple;
            bool novo = passo.ParkourLast != movimento;
            Vector3 alvo = passo.ParkourNormal;
            Vector3 direcao = passo.ParkourAlong;
            int veiculo = novo ? pose.ganchoVeiculo : passo.VeiculoDoGancho;
            Vector3 encaixe = novo ? pose.ganchoEncaixe : passo.EncaixeDoGancho;
            if (gancho && veiculo >= 0)
            {
                if (veiculo >= hostCars.Length || EmCirculacao(veiculo) || hostCars[veiculo].wrecked ||
                    !FiniteDirection(encaixe, limit: 4f)) return false;
                var carro = hostCars[veiculo];
                alvo = carro.pos + Quaternion.Euler(0f, carro.yaw, 0f) * encaixe;
            }
            if (novo)
            {
                if (agora < passo.ParkourReady || peer.Stamina < CostaParkour.Custo(movimento) ||
                    !NearParkourStart(peer.Pose.pos, pose.parkourStart))
                    return false;
                if (gancho)
                {
                    Vector3 esperado = veiculo >= 0 ? alvo : pose.parkourPoint;
                    if (!ValidPoint(esperado) || !CostaGrapple.Mirar(pose.parkourStart,
                            (esperado - pose.parkourStart - Vector3.up * CostaGrapple.Altura).normalized,
                            colisor => veiculo >= 0 && sceneVehicles[veiculo].OwnsCollider(colisor) ? veiculo : -1,
                            out Vector3 impacto, out int atingido) || atingido != veiculo ||
                        (impacto - esperado).sqrMagnitude > .36f)
                        return false;
                    alvo = impacto;
                    if (veiculo >= 0)
                        encaixe = Quaternion.Inverse(Quaternion.Euler(0f, hostCars[veiculo].yaw, 0f)) *
                            (impacto - hostCars[veiculo].pos);
                }
                else
                {
                    direcao = CostaParkour.Planar(pose.parkourDirection);
                    if (direcao == Vector3.zero)
                        return false;
                }
            }
            else if (agora > passo.ParkourUntil)
                return false;

            if (gancho)
                direcao = (alvo - peer.Pose.pos - Vector3.up * CostaGrapple.Altura).normalized;
            Vector3 movimentoValidado = gancho ? deslocamento : Vector3.ProjectOnPlane(deslocamento, Vector3.up);
            float teto = velocidade * dt + (novo ? .7f : .16f);
            if (movimentoValidado.magnitude > teto ||
                (movimentoValidado - direcao * Mathf.Max(0f, Vector3.Dot(movimentoValidado, direcao))).magnitude > (novo ? .6f : .22f) ||
                !gancho && Mathf.Abs(deslocamento.y) > 5f * dt + .25f ||
                !CostaParkour.Sweep(peer.Pose.pos, pose.pos))
                return false;

            if (novo)
            {
                passo.ParkourUntil = agora + CostaParkour.Duracao(movimento) + .12f;
                passo.ParkourReady = passo.ParkourUntil + .34f;
                passo.ParkourAlong = direcao;
                passo.ParkourNormal = alvo;
                passo.VeiculoDoGancho = gancho ? veiculo : -1;
                passo.EncaixeDoGancho = encaixe;
            }
            pose.parkourPoint = gancho ? alvo : default;
            return true;
        }

        private bool LedgeOccupied(Peer owner, Vector3 end, float now)
        {
            foreach (Peer other in peers)
            {
                if (other == owner || !other.Ready || !other.Pose.playing || other.Pose.vehicle >= 0)
                    continue;
                if ((other.Pose.pos - end).sqrMagnitude < .71f * .71f ||
                    other.Travessia.ParkourLast == CostaParkour.Move.Mantle && now <= other.Travessia.ParkourUntil &&
                    (other.Travessia.ParkourLedge.End - end).sqrMagnitude < .85f * .85f)
                    return true;
            }
            return false;
        }

        private static bool NearParkourStart(Vector3 from, Vector3 start) =>
            (from - start).sqrMagnitude < .76f * .76f && CostaParkour.Sweep(from, start);

        private static bool FiniteDirection(Vector3 point, float limit = 1.15f) =>
            Finite(point.x) && Finite(point.y) && Finite(point.z) && point.sqrMagnitude < limit * limit;

        private void ApplyFallDamage(Peer peer,int damage,float now,
            FonteDanoSala fonte=FonteDanoSala.Queda,Vector3? origem=null)
        {
            Avatar avatar=peer.Pose;
            if(damage<=0||avatar.health<=0)return;
            int perda=System.Math.Min(avatar.health,damage);
            avatar.health-=damage;
            RegistrarDanoNaSala(peer,perda,damage,origem??avatar.pos,fonte,now);
            if (avatar.health > 0)
                return;
            FailCampaignAuthority(peer);
            FalharGolpesDoMembro(peer, "Participante morto");
            CancelarRecarga(peer);
            avatar.health = CostaEncounter.VidaPadrao;
            avatar.armor = avatar.police ? PoliceArmor : 0;
            avatar.pos = avatar.police ? PoliceSpawn : FindCriminalSpawn();
            ResetMotion(peer);
            avatar.revision++;
            peer.RespawnProtection = now + 3f;
            SetNotice(peer, 11);
        }
    }
}
