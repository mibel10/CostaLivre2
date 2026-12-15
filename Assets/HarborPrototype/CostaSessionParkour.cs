using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private bool ValidateParkour(Peer peer, Avatar pose, float now, float elapsed, out float speed)
        {
            speed = 0;
            Avatar avatar = peer.Pose;
            if (pose.parkour == CostaParkour.Move.None)
            {
                if ((peer.ParkourLast is CostaParkour.Move.WallRun or CostaParkour.Move.WallClimb ||
                    CostaParkour.Impulso(peer.ParkourLast)) && peer.AirborneSince >= 0)
                {
                    peer.AirborneSince = now - .38f;
                    peer.TakeoffHeight = avatar.pos.y;
                }
                peer.ParkourLast = CostaParkour.Move.None;
                return true;
            }
            if (!Finite(pose.parkourProgress) || pose.parkourProgress is < 0 or > 1 ||
                !ValidPoint(pose.parkourStart) || !FiniteDirection(pose.parkourDirection) ||
                pose.crouched || pose.rollPose >= 0 || pose.aiming && pose.parkour != CostaParkour.Move.Dive)
                return false;

            Vector3 movement = pose.pos - avatar.pos;
            if (CostaParkour.Impulso(pose.parkour))
            {
                if (!ValidarImpulso(peer, pose, movement, now, elapsed))
                    return false;
                speed = CostaParkour.Velocidade(pose.parkour);
            }
            else if (pose.parkour == CostaParkour.Move.WallClimb)
            {
                bool nova = peer.ParkourLast != CostaParkour.Move.WallClimb;
                if (nova)
                {
                    if (now < peer.ParkourReady || !NearParkourStart(avatar.pos, pose.parkourStart) ||
                        Supported(pose.parkourStart) || !CostaParkour.TryWallClimb(pose.parkourStart,
                            pose.parkourDirection, out Vector3 normal))
                        return false;
                    peer.ParkourNormal = normal;
                    peer.ParkourY = pose.parkourStart.y;
                    peer.ParkourUntil = now + CostaParkour.WallClimbTime + .12f;
                    peer.ParkourReady = peer.ParkourUntil + .18f;
                }
                if (now > peer.ParkourUntil || pose.pos.y > peer.ParkourY + 3.1f ||
                    Mathf.Abs(movement.y) > CostaParkour.WallClimbSpeed * elapsed + .22f ||
                    new Vector2(movement.x, movement.z).sqrMagnitude > (nova ? .62f : .18f) ||
                    !CostaParkour.TryWallClimb(pose.pos, -peer.ParkourNormal, out Vector3 contato) ||
                    Vector3.Dot(contato, peer.ParkourNormal) < .84f || !CostaParkour.Sweep(avatar.pos, pose.pos))
                    return false;
                speed = 1.5f;
                pose.parkourPoint = peer.ParkourNormal;
            }
            else if (pose.parkour == CostaParkour.Move.Mantle)
            {
                if (peer.ParkourLast != CostaParkour.Move.Mantle)
                {
                    if (now < peer.ParkourReady || !NearParkourStart(avatar.pos, pose.parkourStart) ||
                        pose.parkourAssisted && !Supported(pose.parkourStart) ||
                        !CostaParkour.TryLedge(pose.parkourStart, pose.parkourDirection, pose.parkourAssisted, out var ledge) ||
                        !FiniteDirection(pose.parkourPoint, limit: 4000f) ||
                        (ledge.End - pose.parkourPoint).sqrMagnitude > .21f * .21f ||
                        LedgeOccupied(peer, ledge.End, now))
                        return false;
                    peer.ParkourLedge = ledge;
                    peer.ParkourUntil = now + .65f;
                    peer.ParkourReady = now + .67f;
                }
                if (now > peer.ParkourUntil || !peer.ParkourLedge.NearPath(pose.pos) ||
                    Mathf.Abs(movement.y) > 14f * elapsed + .30f ||
                    LedgeOccupied(peer, peer.ParkourLedge.End, now))
                    return false;
                speed = 9.5f;
                pose.parkourPoint = peer.ParkourLedge.End;
                if (Supported(pose.pos))
                    peer.FallPeak = pose.pos.y;
            }
            else if (pose.parkour == CostaParkour.Move.WallRun)
            {
                if (peer.ParkourLast != CostaParkour.Move.WallRun)
                {
                    if (now < peer.ParkourReady || !NearParkourStart(avatar.pos, pose.parkourStart) ||
                        Supported(pose.parkourStart) ||
                        !CostaParkour.TryWall(pose.parkourStart, pose.parkourDirection, out Vector3 normal, out Vector3 along))
                        return false;
                    peer.ParkourNormal = normal;
                    peer.ParkourAlong = along;
                    peer.ParkourY = pose.parkourStart.y;
                    peer.ParkourUntil = now + CostaParkour.WallTime + .12f;
                    peer.ParkourReady = now + CostaParkour.WallTime + .18f;
                }
                Vector3 lateral = movement - Vector3.up * movement.y;
                if (now > peer.ParkourUntil || pose.pos.y > peer.ParkourY + .55f ||
                    movement.y > 1.7f * elapsed + .22f ||
                    Vector3.Dot(lateral, peer.ParkourAlong) < -.17f ||
                    !CostaParkour.TryWall(pose.pos, peer.ParkourAlong, out Vector3 current, out _) ||
                    Vector3.Dot(current, peer.ParkourNormal) < .84f ||
                    !CostaParkour.Sweep(avatar.pos, pose.pos))
                    return false;
                speed = CostaParkour.WallSpeed;
                pose.parkourPoint = peer.ParkourNormal;
            }
            else if (pose.parkour == CostaParkour.Move.WallKick)
            {
                if (peer.ParkourLast is CostaParkour.Move.WallRun or CostaParkour.Move.WallClimb)
                {
                    peer.ParkourUntil = now + .29f;
                    peer.ParkourReady = now + .70f;
                    peer.AirborneSince = now - elapsed;
                    peer.TakeoffHeight = avatar.pos.y;
                }
                else if (peer.ParkourLast != CostaParkour.Move.WallKick)
                    return false;
                if (now > peer.ParkourUntil || !ValidFootHeight(peer, pose.pos, now, elapsed) ||
                    Vector3.Dot(movement, peer.ParkourNormal) < -.16f ||
                    !CostaParkour.Sweep(avatar.pos, pose.pos))
                    return false;
                speed = CostaParkour.WallSpeed;
                pose.parkourPoint = peer.ParkourNormal;
            }
            else
                return false;

            peer.ParkourLast = pose.parkour;
            return true;
        }

        private bool ValidarImpulso(Peer peer, Avatar pose, Vector3 deslocamento, float agora, float dt)
        {
            var movimento = pose.parkour;
            float velocidade = CostaParkour.Velocidade(movimento);
            bool gancho = movimento == CostaParkour.Move.Grapple;
            bool novo = peer.ParkourLast != movimento;
            Vector3 alvo = peer.ParkourNormal;
            Vector3 direcao = peer.ParkourAlong;
            int veiculo = novo ? pose.ganchoVeiculo : peer.VeiculoDoGancho;
            Vector3 encaixe = novo ? pose.ganchoEncaixe : peer.EncaixeDoGancho;
            if (gancho && veiculo >= 0)
            {
                if (veiculo >= hostCars.Length || EmCirculacao(veiculo) || hostCars[veiculo].wrecked ||
                    !FiniteDirection(encaixe, limit: 4f)) return false;
                var carro = hostCars[veiculo];
                alvo = carro.pos + Quaternion.Euler(0f, carro.yaw, 0f) * encaixe;
            }
            if (novo)
            {
                if (agora < peer.ParkourReady || peer.Stamina < CostaParkour.Custo(movimento) ||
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
            else if (agora > peer.ParkourUntil)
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
                peer.ParkourUntil = agora + CostaParkour.Duracao(movimento) + .12f;
                peer.ParkourReady = peer.ParkourUntil + .34f;
                peer.ParkourAlong = direcao;
                peer.ParkourNormal = alvo;
                peer.VeiculoDoGancho = gancho ? veiculo : -1;
                peer.EncaixeDoGancho = encaixe;
                peer.Stamina = Mathf.Max(0, peer.Stamina - CostaParkour.Custo(movimento));
                peer.RecoverAfter = agora + .75f;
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
                    other.ParkourLast == CostaParkour.Move.Mantle && now <= other.ParkourUntil &&
                    (other.ParkourLedge.End - end).sqrMagnitude < .85f * .85f)
                    return true;
            }
            return false;
        }

        private static bool NearParkourStart(Vector3 from, Vector3 start) =>
            (from - start).sqrMagnitude < .76f * .76f && CostaParkour.Sweep(from, start);

        private static bool FiniteDirection(Vector3 point, float limit = 1.15f) =>
            Finite(point.x) && Finite(point.y) && Finite(point.z) && point.sqrMagnitude < limit * limit;

        private void ApplyFallDamage(Peer peer, int damage, float now)
        {
            Avatar avatar = peer.Pose;
            avatar.health -= damage;
            peer.Snapshot.harmAmount = damage;
            peer.Snapshot.harmSource = avatar.pos;
            peer.Snapshot.harmSequence++;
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
