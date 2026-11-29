using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal enum CostaChaosPhase { Voting, Waiting, Countdown, Playing, Results }

    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class ChaosScore
        {
            public int id, progress, place;
            public string name;
        }

        private readonly List<ChaosScore> chaosScores = new(MaxPlayers);
        private float chaosPhaseUntil;
        private int chaosFinishCount;
        private bool HostUsesChaosRounds => hostChaos?.mode == CostaChaosMode.Rounds;
        internal bool UsesChaosRounds => Chaos?.mode == CostaChaosMode.Rounds;
        internal bool NeedsChaosCourse => HostUsesChaosRounds || UsesChaosRounds;

        internal void SendChaosDrive(Vector2 input, bool brake, bool nitro)
        {
            if (Chaos is not { mode: CostaChaosMode.Rounds, phase: CostaChaosPhase.Playing } round)
                return;
            Send(new Frame
            {
                type = "chaos_drive", index = round.round, direction = new Vector3(input.x, input.y, 0),
                option = (brake ? 1 : 0) | (nitro ? 2 : 0)
            });
        }

        private void ReadChaosDrive(Peer peer, Frame request, float now)
        {
            if (!HostUsesChaosRounds || hostChaos.phase != CostaChaosPhase.Playing ||
                request.index != hostChaos.round || peer.ChaosCar < 0 || peer.ChaosScore.place > 0 ||
                !Finite(request.direction.x) || !Finite(request.direction.y) ||
                Mathf.Abs(request.direction.x) > 1.01f || Mathf.Abs(request.direction.y) > 1.01f ||
                request.option is < 0 or > 3)
                return;
            peer.ChaosDrive = new Vector2(Mathf.Clamp(request.direction.x, -1, 1), Mathf.Clamp(request.direction.y, -1, 1));
            peer.ChaosPedals = (int)request.option;
            peer.ChaosDriveAt = now;
        }

        private void TickChaosRound(float now, float delta)
        {
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing && !peer.ChaosEntered)
                    PlaceChaosSpectator(peer, now);
            switch (hostChaos.phase)
            {
                case CostaChaosPhase.Waiting:
                    if (peers.Exists(peer => peer.ChaosEntered))
                        BeginChaosCountdown(now);
                    break;
                case CostaChaosPhase.Countdown:
                    foreach (Peer peer in peers)
                        if (peer.ChaosEntered && peer.ChaosCar < 0)
                            SeatChaosDriver(peer, now);
                    if (now >= chaosPhaseUntil)
                    {
                        hostChaos.phase = CostaChaosPhase.Playing;
                        chaosPhaseUntil = now + 110f;
                    }
                    break;
                case CostaChaosPhase.Playing:
                    int racing = 0;
                    foreach (Peer peer in peers)
                    {
                        if (peer.ChaosCar < 0 || peer.ChaosScore.place > 0)
                            continue;
                        racing++;
                        TickChaosRacer(peer, now, delta);
                    }
                    if (now >= chaosPhaseUntil || racing == 0)
                        FinishChaosRace(now);
                    break;
                case CostaChaosPhase.Results:
                    if (now >= chaosPhaseUntil)
                        RestartChaosVote(now);
                    break;
            }
            hostChaos.phaseSeconds = hostChaos.phase is CostaChaosPhase.Countdown or CostaChaosPhase.Playing or CostaChaosPhase.Results
                ? Mathf.CeilToInt(Mathf.Max(0, chaosPhaseUntil - now)) : 0;
            PublishChaosScore();
        }

        private void BeginChaosCountdown(float now)
        {
            hostChaos.phase = CostaChaosPhase.Countdown;
            chaosPhaseUntil = now + 3.5f;
            foreach (Peer peer in peers)
                if (peer.ChaosEntered)
                    SeatChaosDriver(peer, now);
        }

        private void PlaceChaosSpectator(Peer peer, float now)
        {
            peer.ChaosEntered = true;
            peer.Pose.pos = CostaChaosCourse.Spectator(peers.IndexOf(peer));
            peer.Pose.yaw = 55f;
            ResetChaosParticipant(peer, now);
        }

        private void SeatChaosDriver(Peer peer, float now)
        {
            int slot = peers.IndexOf(peer);
            for (int offset = 0; offset < hostCars.Length; offset++)
            {
                int index = (slot + hostChaos.round - 1 + offset) % hostCars.Length;
                Vehicle car = hostCars[index];
                if (car.driver != 0)
                    continue;
                slot = index;
                peer.ChaosCar = index;
                peer.ChaosScore.id = peer.Pose.id;
                peer.ChaosScore.name = peer.Pose.name;
                peer.ChaosScore.progress = peer.ChaosScore.place = 0;
                ResetChaosCar(index, CostaChaosCourse.Grid(slot), 0);
                car.driver = peer.Pose.id;
                peer.Pose.pos = car.pos;
                peer.Pose.vehicle = index;
                peer.Pose.seatIndex = 0;
                peer.Pose.yaw = car.yaw;
                ResetChaosParticipant(peer, now);
                return;
            }
        }

        private void ResetChaosParticipant(Peer peer, float now)
        {
            peer.ChaosDrive = Vector2.zero;
            peer.ChaosDriveAt = float.NegativeInfinity;
            peer.ChaosPedals = 0;
            peer.Pose.seat = peer.Pose.lift = -1;
            peer.Pose.moving = peer.Pose.running = peer.Pose.aiming = peer.Pose.crouched = false;
            peer.Pose.jumpPose = peer.Pose.rollPose = -1;
            peer.Pose.standing = peer.Pose.vehicle < 0;
            peer.Pose.revision++;
            peer.LastPose = now;
            ResetMotion(peer);
        }

        private void ResetChaosCar(int index, Vector3 position, float yaw)
        {
            Vehicle car = hostCars[index];
            car.pos = position;
            car.yaw = yaw;
            car.driver = 0;
            car.speed = car.lean = car.frontDamage = car.rearDamage = 0;
            car.nitroCharge = 1;
            car.nitroActive = car.wrecked = car.fuelBurning = false;
            car.tireMask = car.glassMask = 0;
            car.chaosVerticalSpeed = car.chaosNextHop = 0;
            car.chaosBraking = car.chaosRebounded = false;
            doorBusyUntil[index] = 0;
            CostaVehicle actor = sceneVehicles[index];
            actor.Reset();
            actor.Root.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            actor.SetAuthoritativePose(position, yaw);
            Physics.SyncTransforms();
        }

        private void TickChaosRacer(Peer peer, float now, float delta)
        {
            int index = peer.ChaosCar;
            Vehicle state = hostCars[index];
            CostaVehicle actor = sceneVehicles[index];
            bool current = now - peer.ChaosDriveAt <= .35f;
            Vector2 input = current ? peer.ChaosDrive : Vector2.zero;
            state.chaosBraking = !current || (peer.ChaosPedals & 1) != 0;
            bool boost = current && (peer.ChaosPedals & 2) != 0;
            Vector3 before = state.pos;
            actor.Drive(input, state.chaosBraking, boost, HostChaosRule == CostaChaosRule.InfiniteNitro, delta);
            state.pos = actor.Root.position;
            state.yaw = actor.Root.eulerAngles.y;
            state.speed = actor.SignedSpeed;
            state.lean = actor.IsBike ? actor.RiderLean : 0;
            state.nitroActive = actor.NitroActive;
            state.nitroCharge = actor.NitroCharge;
            state.frontDamage = actor.Damage.x;
            state.rearDamage = actor.Damage.y;
            if (HostChaosRule == CostaChaosRule.LowGravity && Mathf.Abs(state.speed) > 6f &&
                state.chaosVerticalSpeed == 0 && state.pos.y < .08f && now >= state.chaosNextHop &&
                CostaChaosCourse.InLiftZone(state.pos))
            {
                state.chaosVerticalSpeed = 4.5f;
                state.chaosNextHop = now + 2f;
            }
            if (actor.SetAuthoritativePose(state.pos, state.yaw))
                Physics.SyncTransforms();
            peer.Pose.pos = state.pos;
            peer.Pose.yaw = state.yaw;
            peer.Pose.moving = state.speed != 0;

            if (!CostaChaosCourse.PassesCheckpoint(before, state.pos, peer.ChaosScore.progress))
                return;
            if (++peer.ChaosScore.progress < CostaChaosCourse.Checkpoints.Length)
                return;
            peer.ChaosScore.place = ++chaosFinishCount;
            StopChaosCar(index);
            if (chaosFinishCount == 1)
            {
                hostChaos.winner = peer.Pose.name;
                chaosPhaseUntil = Mathf.Min(chaosPhaseUntil, now + 14f);
            }
        }

        private void StopChaosCar(int index)
        {
            Vehicle car = hostCars[index];
            car.speed = 0;
            car.chaosBraking = true;
            car.nitroActive = false;
            sceneVehicles[index].StopForBoarding();
        }

        private void FinishChaosRace(float now)
        {
            hostChaos.phase = CostaChaosPhase.Results;
            chaosPhaseUntil = now + 9f;
            foreach (Peer peer in peers)
                if (peer.ChaosCar >= 0)
                    StopChaosCar(peer.ChaosCar);
        }

        private void RestartChaosVote(float now)
        {
            hostChaos.rule = CostaChaosRule.None;
            hostChaos.phase = CostaChaosPhase.Voting;
            hostChaos.winner = null;
            hostChaos.round++;
            chaosFinishCount = 0;
            chaosVoteUntil = 0;
            foreach (Peer peer in peers)
            {
                peer.ChaosVote = CostaChaosRule.None;
                LeaveChaosRound(peer);
            }
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing)
                    PlaceChaosSpectator(peer, now);
        }

        private void LeaveChaosRound(Peer peer)
        {
            peer.ChaosEntered = false;
            if (peer.ChaosCar < 0)
                return;
            int index = peer.ChaosCar;
            ReleaseVehicle(peer);
            ResetChaosCar(index, sceneVehicles[index].Home, initialHomes[index]);
            peer.ChaosCar = -1;
        }

        private void PublishChaosScore()
        {
            chaosScores.Clear();
            foreach (Peer peer in peers)
                if (peer.ChaosCar >= 0)
                    chaosScores.Add(peer.ChaosScore);
            Copy(chaosScores, ref hostChaos.scores);
        }
    }
}
