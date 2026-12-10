using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal enum CostaChaosMode { Normal, Free, Rounds }
    internal enum CostaChaosRule { None, LowGravity, InfiniteNitro, BouncyCars }

    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class ChaosView
        {
            public CostaChaosMode mode;
            public CostaChaosRule rule;
            public int voteSeconds;
            public int[] votes = new int[3];
            public CostaChaosPhase phase;
            public int round, phaseSeconds;
            public int modoCorrida;
            public CostaChaosChallenge challenge;
            public int remaining;
            public int[] teamScores = new int[2];
            public int flagOwner;
            public int winnerTeam = -1;
            public Vector3 flagPoint = CostaChaosCourse.Origin;
            public string winner;
            public ChaosScore[] scores = Array.Empty<ChaosScore>();
        }

        private const float ChaosVoteDuration = 25f;
        private ChaosView hostChaos;
        private float chaosVoteUntil;
        private CostaChaosMode migrationChaosMode;
        private CostaChaosRule migrationChaosRule;
        private ChaosView receivedChaos;

        internal ChaosView Chaos => Online ? receivedChaos : null;
        internal CostaChaosRule ChaosRule => Chaos?.rule ?? CostaChaosRule.None;
        private CostaChaosRule HostChaosRule => hostChaos?.rule ?? CostaChaosRule.None;
        internal const float LowGravity = 8.5f;

        internal static string ChaosRuleName(CostaChaosRule rule) => rule switch
        {
            CostaChaosRule.LowGravity => L("Low gravity", "Gravidade baixa"),
            CostaChaosRule.InfiniteNitro => L("Infinite nitro", "Nitro infinito"),
            CostaChaosRule.BouncyCars => L("Bouncy cars", "Carros que quicam"),
            _ => L("Vote for the rule", "Vote na regra")
        };

        private void StartChaos(CostaChaosMode mode, CostaChaosRule inherited)
        {
            if (mode != CostaChaosMode.Normal)
                hostChaos = new ChaosView { mode = mode, rule = mode == CostaChaosMode.Free ? inherited : CostaChaosRule.None, round = 1 };
        }

        private void TickChaos(float now, float delta)
        {
            if (hostChaos == null)
                return;
            if (hostChaos.rule == CostaChaosRule.None && CountPlayers() > 0)
                TickChaosVote(now);
            if (HostUsesChaosRounds)
                TickChaosRound(now, delta);
        }

        private void TickChaosVote(float now)
        {
            if (chaosVoteUntil == 0)
                chaosVoteUntil = now + (HostUsesChaosRounds && hostChaos.round > 1 ? 14f : ChaosVoteDuration);
            Array.Clear(hostChaos.votes, 0, hostChaos.votes.Length);
            foreach (Peer peer in peers)
                if (peer.Ready && peer.ChaosVote != CostaChaosRule.None)
                    hostChaos.votes[(int)peer.ChaosVote - 1]++;
            hostChaos.voteSeconds = Mathf.CeilToInt(Mathf.Max(0, chaosVoteUntil - now));
            if (now < chaosVoteUntil)
                return;
            int most = 0;
            for (int i = 1; i < hostChaos.votes.Length; i++)
                if (hostChaos.votes[i] > hostChaos.votes[most])
                    most = i;
            hostChaos.rule = (CostaChaosRule)(most + 1);
            if (HostUsesChaosRounds)
                hostChaos.phase = CostaChaosPhase.Waiting;
        }

        private bool HandleChaos(Peer peer, Frame request, float now)
        {
            if (request.type == "chaos_drive")
            {
                ReadChaosDrive(peer, request, now);
                return true;
            }
            if (request.type == "chaos_vote")
            {
                if (hostChaos != null && hostChaos.rule == CostaChaosRule.None &&
                    chaosVoteUntil > now && request.index is >= 1 and <= 3)
                    peer.ChaosVote = (CostaChaosRule)request.index;
                return true;
            }
            if (request.type != "chaos_hop")
                return false;
            int index = peer.Pose.vehicle;
            if (HostChaosRule == CostaChaosRule.BouncyCars && index >= 0 && peer.Pose.seatIndex == 0 &&
                (!HostUsesChaosRounds || request.index == hostChaos.round &&
                    hostChaos.phase == CostaChaosPhase.Playing && peer.ChaosScore.place == 0) &&
                now >= peer.DoorUntil && now >= peer.HeldUntil)
            {
                Vehicle vehicle = hostCars[index];
                if (vehicle.driver == peer.Pose.id && !vehicle.wrecked &&
                    vehicle.chaosVerticalSpeed == 0 && now >= vehicle.chaosNextHop)
                {
                    vehicle.chaosVerticalSpeed = 6.7f;
                    vehicle.chaosNextHop = now + .75f;
                    vehicle.chaosRebounded = false;
                }
            }
            return true;
        }

        private void TickChaosVehicle(int index, Vehicle vehicle, float delta)
        {
            bool lowGravity = HostUsesChaosRounds && HostChaosRule == CostaChaosRule.LowGravity;
            bool canBounce = HostChaosRule == CostaChaosRule.BouncyCars;
            if ((!lowGravity && !canBounce) || vehicle.chaosVerticalSpeed == 0 || delta <= 0)
                return;
            vehicle.chaosVerticalSpeed -= (lowGravity ? LowGravity : 19f) * delta;
            float rise = Mathf.Max(0, vehicle.pos.y + vehicle.chaosVerticalSpeed * delta) - vehicle.pos.y;
            if (Mathf.Abs(rise) > .0001f)
            {
                float sign = Mathf.Sign(rise);
                float travel = Mathf.Abs(rise);
                Quaternion rotation = Quaternion.Euler(0, vehicle.yaw, 0);
                float available = sceneVehicles[index].SimulatedTravel(vehicle.pos, rotation, Vector3.up * sign, travel);
                vehicle.pos.y += sign * Mathf.Min(travel, available);
                if (available + .005f < travel)
                {
                    if (sign > 0)
                        vehicle.chaosVerticalSpeed = -1f;
                    else
                        LandChaosVehicle(vehicle, canBounce);
                }
            }
            if (vehicle.pos.y <= .001f && vehicle.chaosVerticalSpeed < 0)
            {
                vehicle.pos.y = 0;
                LandChaosVehicle(vehicle, canBounce);
            }
            bool moved = sceneVehicles[index].SetAuthoritativePose(vehicle.pos, vehicle.yaw);
            if (HostUsesChaosRounds || vehicle.driver == identity)
                moved |= sceneVehicles[index].FollowChaosHeight(vehicle.pos.y, snap: true);
            if (moved)
                Physics.SyncTransforms();
        }

        private static void LandChaosVehicle(Vehicle vehicle, bool canBounce)
        {
            bool bounce = canBounce && vehicle.chaosVerticalSpeed < -2.5f && !vehicle.chaosRebounded &&
                !vehicle.chaosBraking && !vehicle.wrecked && vehicle.driver != 0;
            vehicle.chaosRebounded = true;
            vehicle.chaosVerticalSpeed = bounce ? 2.8f : 0;
        }

        private static bool ValidChaosScores(ChaosScore[] scores, int modoCorrida)
        {
            int maxProgress = CostaChaosCourse.Checkpoints.Length;
            for (int i = 0; i < scores.Length; i++)
            {
                ChaosScore score = scores[i];
                if (score == null || score.team is < 0 or > 1 || score.progress < 0 || score.progress > maxProgress ||
                    score.volta < 0 || score.volta > CostaModosDeCorrida.Voltas(modoCorrida) || score.tempoMs is < 0 or > 165000)
                    return false;
            }
            return true;
        }

        private void ReadChaos(ChaosView state)
        {
            receivedChaos = state != null && state.mode is CostaChaosMode.Free or CostaChaosMode.Rounds &&
                (int)state.rule is >= 0 and <= 3 && state.votes?.Length == 3 &&
                state.challenge is CostaChaosChallenge.Race or CostaChaosChallenge.Arena or CostaChaosChallenge.Flag &&
                state.teamScores?.Length == 2 && Finite(state.flagPoint.x) && Finite(state.flagPoint.y) && Finite(state.flagPoint.z) &&
                (int)state.phase is >= 0 and <= 4 && state.scores != null && state.scores.Length > 0 && state.scores.Length <= MaxPlayers &&
                state.modoCorrida is >= CostaModosDeCorrida.Sprint and <= CostaModosDeCorrida.Tempo &&
                ValidChaosScores(state.scores, state.modoCorrida) ? state : null;
        }

        private void ResetChaos()
        {
            foreach (Peer peer in peers)
            {
                if (peer.ChaosCar >= 0)
                {
                    ReleaseVehicle(peer);
                    int index = peer.ChaosCar;
                    if (index >= 0 && index < hostCars.Length)
                        ResetChaosCar(index, sceneVehicles[index].Home, initialHomes[index]);
                    peer.ChaosCar = -1;
                }
                peer.ChaosVote = CostaChaosRule.None;
                peer.ChaosEntered = false;
                peer.ChaosCompeting = false;
                peer.ChaosPedals = 0;
                peer.ChaosTeamSlot = 0;
                peer.ChaosDriveAt = float.NegativeInfinity;
                peer.ChaosDrive = Vector2.zero;
                peer.ChaosPush = Vector3.zero;
                peer.ChaosScore.id = 0;
                peer.ChaosScore.progress = peer.ChaosScore.place = 0;
                peer.ChaosScore.team = 0;
                peer.ChaosScore.name = null;
                peer.ChaosScore.eliminated = false;
            }
            hostChaos = receivedChaos = null;
            chaosVoteUntil = 0;
            chaosPhaseUntil = 0;
            chaosFinishCount = 0;
            nextFlagPickup = 0;
            chaosScores.Clear();
            migrationChaosMode = CostaChaosMode.Normal;
            migrationChaosRule = CostaChaosRule.None;
        }
    }
}
