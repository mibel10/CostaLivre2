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
            internal Vector3 ParkourNormal, ParkourAlong;
            internal float ParkourUntil, ParkourReady, ParkourY;
        }

        private bool ValidateParkour(Peer peer, Avatar pose, float now, float elapsed, bool supported,
            ref TravessiaAPe passo, out float speed)
        {
            speed = 0;
            Avatar avatar = peer.Pose;
            if (pose.parkour == CostaParkour.Move.None)
            {
                if (passo.ParkourLast == CostaParkour.Move.WallRun && passo.AirborneSince >= 0)
                {
                    passo.AirborneSince = now - .38f;
                    passo.TakeoffHeight = avatar.pos.y;
                }
                passo.ParkourLast = CostaParkour.Move.None;
                return true;
            }
            if (!ValidPoint(pose.parkourStart) || pose.crouched || pose.rollPose >= 0 || pose.aiming)
                return false;

            Vector3 movement = pose.pos - avatar.pos;
            if (pose.parkour == CostaParkour.Move.Mantle)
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
                if (passo.ParkourLast == CostaParkour.Move.WallRun)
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
            avatar.health = 100;
            avatar.armor = avatar.police ? PoliceArmor : 0;
            avatar.pos = avatar.police ? PoliceSpawn : FindCriminalSpawn();
            ResetMotion(peer);
            avatar.revision++;
            peer.RespawnProtection = now + 3f;
            SetNotice(peer, 11);
        }
    }
}
