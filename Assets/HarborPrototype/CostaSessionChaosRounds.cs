using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal enum CostaChaosPhase { Voting, Waiting, Countdown, Playing, Results }
    internal enum CostaChaosChallenge { Race, Arena, Flag }

    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class ChaosScore
        {
            public int id, progress, place;
            public int volta, tempoMs;
            public int team;
            public string name;
            public bool eliminated;
            internal ChaosScore Copiar() => (ChaosScore)MemberwiseClone();
        }

        private readonly List<ChaosScore> chaosScores = new(MaxPlayers);
        // Somente pilotos que já cruzaram a linha antes de sair da sessão.
        // O resultado pertence à rodada; não retém o Peer nem reserva o veículo.
        private readonly List<ChaosScore> chegadasSemConexao = new(MaxPlayers);
        private const float EsperaPorRival = 20f;
        private float chaosPhaseUntil, corridaComecou;
        private int chaosFinishCount;
        private float nextFlagPickup;
        private bool HostUsesChaosRounds => hostChaos?.mode == CostaChaosMode.Rounds;
        internal bool UsesChaosRounds => Chaos?.mode == CostaChaosMode.Rounds;
        internal bool NeedsChaosCourse => HostUsesChaosRounds || UsesChaosRounds;
        private bool ChaosArena => hostChaos != null && hostChaos.challenge == CostaChaosChallenge.Arena;
        private bool ChaosFlag => hostChaos.challenge == CostaChaosChallenge.Flag;
        private bool NeedsRival => hostChaos != null && hostChaos.challenge != CostaChaosChallenge.Race;

        internal static string ChaosChallengeName(CostaChaosChallenge challenge, int modoCorrida = 0) => challenge switch
        {
            CostaChaosChallenge.Arena => L("Car arena", "Arena de carros"),
            CostaChaosChallenge.Flag => L("Capture the flag", "Pega-bandeira"),
            _ => modoCorrida switch
            {
                CostaModosDeCorrida.Circuito => L("Two-lap circuit", "Circuito de duas voltas"),
                CostaModosDeCorrida.Tempo => L("Time trial", "Contrarrelógio"),
                _ => L("Checkpoint sprint", "Sprint de checkpoints")
            }
        };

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
            if (hostCars[peer.ChaosCar].driver != peer.Pose.id)
            {
                LeaveChaosRound(peer, now);
                return;
            }
            peer.ChaosDrive = new Vector2(Mathf.Clamp(request.direction.x, -1, 1), Mathf.Clamp(request.direction.y, -1, 1));
            peer.ChaosPedals = (int)request.option;
            peer.ChaosDriveAt = now;
        }

        private void TickChaosRound(float now, float delta)
        {
            int entrants = 0;
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing)
                {
                    if (!peer.ChaosEntered)
                        PlaceChaosSpectator(peer, now);
                    entrants++;
                }
            switch (hostChaos.phase)
            {
                case CostaChaosPhase.Waiting:
                    if (entrants >= (NeedsRival ? 2 : 1))
                        BeginChaosCountdown(now);
                    else if (entrants == 0)
                        chaosPhaseUntil = 0;
                    else if (chaosPhaseUntil <= 0)
                        chaosPhaseUntil = now + EsperaPorRival;
                    else if (now >= chaosPhaseUntil)
                    {
                        // Arena e bandeira não podem terminar sem oposição.
                        // Preserve a votação e use a próxima prova compatível com um piloto.
                        hostChaos.challenge = CostaChaosChallenge.Race;
                        hostChaos.modoCorrida = CostaModosDeCorrida.Proximo(hostChaos.modoCorrida);
                        BeginChaosCountdown(now);
                    }
                    break;
                case CostaChaosPhase.Countdown:
                    foreach (Peer peer in peers)
                        if (peer.ChaosEntered && peer.ChaosCar < 0)
                            SeatChaosDriver(peer, now);
                    if (now >= chaosPhaseUntil)
                    {
                        if (NeedsRival && (CountChaosCars() < 2 ||
                            ChaosFlag && (CountChaosTeam(0) == 0 || CountChaosTeam(1) == 0)))
                        {
                            hostChaos.phase = CostaChaosPhase.Waiting;
                            chaosPhaseUntil = now + EsperaPorRival;
                            foreach (Peer peer in peers)
                                if (peer.ChaosCar >= 0)
                                {
                                    LeaveChaosRound(peer, now);
                                    PlaceChaosSpectator(peer, now);
                                }
                        }
                        else
                        {
                            hostChaos.phase = CostaChaosPhase.Playing;
                            corridaComecou = now;
                            chaosPhaseUntil = now + (ChaosArena ? 90f :
                                hostChaos.modoCorrida == CostaModosDeCorrida.Circuito && !ChaosFlag ? 160f : 110f);
                        }
                    }
                    break;
                case CostaChaosPhase.Playing:
                    int racing = 0;
                    foreach (Peer peer in peers)
                    {
                        if (peer.ChaosCar < 0 || peer.ChaosScore.place > 0)
                            continue;
                        Vehicle carro = hostCars[peer.ChaosCar];
                        if (carro.wrecked || carro.driver != peer.Pose.id || peer.Pose.vehicle != peer.ChaosCar ||
                            peer.Pose.seatIndex != 0 || !peer.Ready || !peer.Pose.playing)
                        {
                            peer.ChaosScore.eliminated = true;
                            ReleaseChaosCar(peer);
                            if (peer.Ready && peer.Pose.playing) PlaceChaosSpectator(peer, now);
                            continue;
                        }
                        TickChaosRacer(peer, now, delta);
                        if (peer.ChaosCar >= 0 && peer.ChaosScore.place == 0) racing++;
                    }
                    if (ChaosArena)
                        CheckChaosArenaResult(now);
                    else if (ChaosFlag)
                        TickChaosFlag(now);
                    else if (now >= chaosPhaseUntil || racing == 0)
                        FinishChaosRound(now);
                    break;
                case CostaChaosPhase.Results:
                    if (now >= chaosPhaseUntil)
                        RestartChaosVote(now);
                    break;
            }
            hostChaos.phaseSeconds = hostChaos.phase is CostaChaosPhase.Waiting or CostaChaosPhase.Countdown or CostaChaosPhase.Playing or CostaChaosPhase.Results
                ? Mathf.CeilToInt(Mathf.Max(0, chaosPhaseUntil - now)) : 0;
            hostChaos.remaining = CountChaosCars();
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
                if (car.driver != 0 || index >= CostaVehicle.NetworkGarageSize)
                    continue;
                peer.ChaosCar = index;
                peer.ChaosCompeting = true;
                peer.ChaosScore.id = peer.Pose.id;
                peer.ChaosScore.name = peer.Pose.name;
                peer.ChaosScore.progress = peer.ChaosScore.place = peer.ChaosScore.volta = peer.ChaosScore.tempoMs = 0;
                peer.ChaosScore.eliminated = false;
                // Índices da frota (17 carros) não são vagas de largada (16).
                // Uma saída durante a contagem libera apenas a vaga desse piloto.
                peer.ChaosScore.team = ChaosFlag && CountChaosTeam(0, peer) > CountChaosTeam(1, peer) ? 1 : 0;
                slot = peer.ChaosGridSlot = FreeChaosGridSlot(peer);
                Vector3 spawn = ChaosFlag ? CostaChaosCourse.FlagGrid(peer.ChaosScore.team, slot)
                    : ChaosArena ? CostaChaosCourse.RingGrid(slot) : CostaChaosCourse.Grid(slot);
                float heading = ChaosFlag ? (peer.ChaosScore.team == 0 ? 90f : 270f)
                    : ChaosArena ? Quaternion.LookRotation(CostaChaosCourse.Origin - spawn).eulerAngles.y : 0;
                peer.InicioContrarrelogio = -1f;
                peer.LargadaContrarrelogio = spawn;
                ResetChaosCar(index, spawn, heading);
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
            peer.ChaosPush = Vector3.zero;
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
            car.sujeira = car.brilhoDiscoFreio = car.pulsoBackfire = 0f;
            car.intensidadeFaroisIgnicao = 1f;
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
            if (NeedsRival)
                ApplyChaosContact(peer, actor, now, delta);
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
                (NeedsRival ? CostaChaosCourse.InRing(state.pos, 4.25f) : CostaChaosCourse.InLiftZone(state.pos)))
            {
                state.chaosVerticalSpeed = 4.5f;
                state.chaosNextHop = now + 2f;
            }
            if (actor.SetAuthoritativePose(state.pos, state.yaw))
                Physics.SyncTransforms();
            peer.Pose.pos = state.pos;
            peer.Pose.yaw = state.yaw;
            peer.Pose.moving = state.speed != 0;

            if (ChaosArena)
            {
                if (!CostaChaosCourse.InRing(state.pos))
                {
                    peer.ChaosScore.eliminated = true;
                    ReleaseChaosCar(peer);
                    PlaceChaosSpectator(peer, now);
                }
                return;
            }
            if (ChaosFlag)
                return;
            if (hostChaos.modoCorrida == CostaModosDeCorrida.Tempo && peer.InicioContrarrelogio < 0f &&
                ((state.pos - peer.LargadaContrarrelogio).sqrMagnitude >= .25f || now >= corridaComecou + 6f))
                peer.InicioContrarrelogio = Mathf.Min(now, corridaComecou + 6f);
            if (!CostaChaosCourse.PassesCheckpoint(before, state.pos, peer.ChaosScore.progress))
                return;
            if (!CostaModosDeCorrida.PassarPortao(hostChaos.modoCorrida, CostaChaosCourse.Checkpoints.Length,
                ref peer.ChaosScore.progress, ref peer.ChaosScore.volta))
                return;
            float partida = peer.InicioContrarrelogio < 0f ? corridaComecou : peer.InicioContrarrelogio;
            peer.ChaosScore.tempoMs = Mathf.Clamp(Mathf.RoundToInt((now - partida) * 1000f), 1, 165000);
            peer.ChaosScore.place = ++chaosFinishCount;
            StopChaosCar(index);
            if (chaosFinishCount == 1)
            {
                hostChaos.winner = peer.Pose.name;
                if (hostChaos.modoCorrida != CostaModosDeCorrida.Tempo)
                    chaosPhaseUntil = Mathf.Min(chaosPhaseUntil, now + 14f);
            }
        }

        private void ApplyChaosContact(Peer driver, CostaVehicle actor, float now, float delta)
        {
            // Um raspão a alta velocidade não equivale a um choque frontal.
            float impacto = actor.ImpactNormalSpeed;
            if (actor.DriveObstacle != null && impacto > 2.2f)
            {
                foreach (Peer other in peers)
                {
                    if (other == driver || other.ChaosCar < 0 ||
                        !sceneVehicles[other.ChaosCar].OwnsCollider(actor.DriveObstacle))
                        continue;
                    float strength = Mathf.Clamp(impacto * .72f, 2.2f, 13f);
                    other.ChaosPush = Vector3.ClampMagnitude(other.ChaosPush + actor.ImpactDirection * strength, 15f);
                    if (ChaosFlag && hostChaos.flagOwner == other.Pose.id && impacto >= 4f &&
                        driver.ChaosScore.team != other.ChaosScore.team)
                        DropChaosFlag(hostCars[other.ChaosCar].pos, now);
                    break;
                }
            }
            if (driver.ChaosPush.sqrMagnitude <= .01f || delta <= 0)
                return;
            Vector3 from = actor.Root.position;
            Vector3 direction = driver.ChaosPush.normalized;
            float distance = driver.ChaosPush.magnitude * delta;
            float safe = actor.SimulatedTravel(from, actor.Root.rotation, direction, distance);
            actor.Root.position = from + direction * safe;
            driver.ChaosPush = Vector3.MoveTowards(driver.ChaosPush, Vector3.zero, 14f * delta);
        }

        private int CountChaosCars()
        {
            int count = 0;
            foreach (Peer peer in peers)
                if (peer.ChaosCar >= 0)
                    count++;
            return count;
        }

        private void CheckChaosArenaResult(float now)
        {
            int remaining = CountChaosCars();
            if (remaining <= 1)
            {
                Peer winner = peers.Find(peer => peer.ChaosCar >= 0);
                if (winner != null)
                {
                    winner.ChaosScore.place = 1;
                    hostChaos.winner = winner.Pose.name;
                }
                FinishChaosRound(now);
            }
            else if (now >= chaosPhaseUntil)
                FinishChaosRound(now);
        }

        private int CountChaosTeam(int team, Peer excluded = null)
        {
            int count = 0;
            foreach (Peer peer in peers)
                if (peer != excluded && peer.ChaosCar >= 0 && peer.ChaosScore.team == team)
                    count++;
            return count;
        }

        private int FreeChaosGridSlot(Peer assigned)
        {
            int occupied = 0;
            foreach (Peer peer in peers)
                if (peer != assigned && peer.ChaosCar >= 0 && (!ChaosFlag || peer.ChaosScore.team == assigned.ChaosScore.team))
                    occupied |= 1 << peer.ChaosGridSlot;
            int slot = 0;
            while ((occupied & (1 << slot)) != 0)
                slot++;
            return slot;
        }

        private void TickChaosFlag(float now)
        {
            Peer carrier = hostChaos.flagOwner == 0 ? null :
                peers.Find(peer => peer.ChaosCar >= 0 && peer.Pose.id == hostChaos.flagOwner);
            if (carrier == null && hostChaos.flagOwner != 0)
            {
                DropChaosFlag(hostChaos.flagPoint, now);
                nextFlagPickup = Mathf.Max(nextFlagPickup, now + .38f);
            }
            if (carrier != null)
            {
                Vector3 position = hostCars[carrier.ChaosCar].pos;
                hostChaos.flagPoint = position;
                int team = carrier.ChaosScore.team;
                if (position.y < 1.6f && (position - CostaChaosCourse.FlagBase(team)).sqrMagnitude <=
                    CostaChaosCourse.BaseRadius * CostaChaosCourse.BaseRadius)
                {
                    carrier.ChaosScore.progress++;
                    DropChaosFlag(CostaChaosCourse.Origin, now);
                    nextFlagPickup = now + 1.25f;
                    if (++hostChaos.teamScores[team] >= 3)
                    {
                        hostChaos.winnerTeam = team;
                        FinishChaosRound(now);
                        return;
                    }
                }
            }
            else if (now >= nextFlagPickup)
            {
                Peer closest = null;
                float distance = 2.7f * 2.7f;
                foreach (Peer peer in peers)
                {
                    if (peer.ChaosCar < 0)
                        continue;
                    Vector3 position = hostCars[peer.ChaosCar].pos;
                    float reach = (position - hostChaos.flagPoint).sqrMagnitude;
                    if (reach < distance && position.y < 1.6f)
                    {
                        closest = peer;
                        distance = reach;
                    }
                }
                if (closest != null)
                {
                    hostChaos.flagOwner = closest.Pose.id;
                    hostChaos.flagPoint = hostCars[closest.ChaosCar].pos;
                }
            }

            bool blue = CountChaosTeam(0) > 0;
            bool orange = CountChaosTeam(1) > 0;
            if (blue && orange && now < chaosPhaseUntil)
                return;
            int blueScore = hostChaos.teamScores[0];
            int orangeScore = hostChaos.teamScores[1];
            hostChaos.winnerTeam = blue != orange ? blue ? 0 : 1
                : blueScore == orangeScore ? -1 : blueScore > orangeScore ? 0 : 1;
            FinishChaosRound(now);
        }

        private void DropChaosFlag(Vector3 position, float now)
        {
            position.y = 0;
            hostChaos.flagOwner = 0;
            hostChaos.flagPoint = position;
            nextFlagPickup = now + .38f;
        }

        private void StopChaosCar(int index)
        {
            Vehicle car = hostCars[index];
            car.speed = 0;
            car.chaosBraking = true;
            car.nitroActive = false;
            sceneVehicles[index].StopForBoarding();
        }

        private void FinishChaosRound(float now)
        {
            if (!NeedsRival && hostChaos.modoCorrida == CostaModosDeCorrida.Tempo)
            {
                hostChaos.winner = null;
                ReunirPlacar();
                foreach (ChaosScore alvo in chaosScores)
                {
                    if (alvo.tempoMs <= 0)
                        continue;
                    int lugar = 1;
                    foreach (ChaosScore rival in chaosScores)
                    {
                        if (rival.tempoMs > 0 &&
                            CostaModosDeCorrida.MaisRapido(rival.tempoMs, rival.id, alvo.tempoMs, alvo.id))
                            lugar++;
                    }
                    alvo.place = lugar;
                    if (lugar == 1)
                        hostChaos.winner = alvo.name;
                }
            }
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
            hostChaos.challenge = hostChaos.challenge switch
            {
                CostaChaosChallenge.Race => CostaChaosChallenge.Arena,
                CostaChaosChallenge.Arena => CostaChaosChallenge.Flag,
                _ => CostaChaosChallenge.Race
            };
            if (hostChaos.challenge == CostaChaosChallenge.Race)
                hostChaos.modoCorrida = CostaModosDeCorrida.Proximo(hostChaos.modoCorrida);
            hostChaos.teamScores[0] = hostChaos.teamScores[1] = 0;
            hostChaos.winnerTeam = -1;
            DropChaosFlag(CostaChaosCourse.Origin, now);
            chaosFinishCount = 0;
            chegadasSemConexao.Clear();
            chaosVoteUntil = 0;
            foreach (Peer peer in peers)
            {
                peer.ChaosVote = CostaChaosRule.None;
                LeaveChaosRound(peer, now);
            }
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing)
                    PlaceChaosSpectator(peer, now);
        }

        private void LeaveChaosRound(Peer peer, float now)
        {
            if (hostChaos is { challenge: CostaChaosChallenge.Race, phase: CostaChaosPhase.Playing or CostaChaosPhase.Results } &&
                peer.ChaosCompeting && peer.ChaosScore is { place: > 0, tempoMs: > 0 })
                chegadasSemConexao.Add(peer.ChaosScore.Copiar());
            if (hostChaos != null && peer.ChaosCar >= 0 && hostChaos.flagOwner == peer.Pose.id)
                DropChaosFlag(hostCars[peer.ChaosCar].pos, now);
            peer.ChaosEntered = false;
            peer.ChaosCompeting = false;
            peer.ChaosDrive = Vector2.zero;
            peer.ChaosDriveAt = float.NegativeInfinity;
            peer.ChaosPedals = 0;
            peer.ChaosPush = Vector3.zero;
            peer.ChaosGridSlot = 0;
            peer.ChaosScore.progress = peer.ChaosScore.place = peer.ChaosScore.volta = peer.ChaosScore.tempoMs = 0;
            peer.ChaosScore.eliminated = false;
            peer.ChaosScore.team = 0;
            ReleaseChaosCar(peer);
        }

        private void ReleaseChaosCar(Peer peer)
        {
            if (peer.ChaosCar < 0)
                return;
            int index = peer.ChaosCar;
            if (peer.Pose.vehicle == index) ReleaseVehicle(peer);
            // Uma referência antiga não autoriza rebocar o carro de outro piloto.
            if (hostCars[index].driver == 0 || hostCars[index].driver == peer.Pose.id)
                ResetChaosCar(index, sceneVehicles[index].Home, initialHomes[index]);
            peer.ChaosCar = -1;
        }

        private void ReunirPlacar()
        {
            chaosScores.Clear();
            foreach (Peer peer in peers)
                if (peer.ChaosCompeting)
                    chaosScores.Add(peer.ChaosScore);
            chaosScores.AddRange(chegadasSemConexao);
        }

        private void PublishChaosScore()
        {
            ReunirPlacar();
            Copy(chaosScores, ref hostChaos.scores);
        }
    }
}
