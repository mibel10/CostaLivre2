using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private const float ParkourJoinTime = 30f, ParkourCountdown = 7f, ParkourTieTime = .12f;
        private const float ParkourSampleLookback = .14f;
        internal enum ParkourRacePhase { Waiting, Countdown, Running, Results }

        [Serializable]
        internal sealed class ParkourRaceView
        {
            public int city, gate, racers, place, rodada, votos;
            public ParkourRacePhase phase;
            public bool withdrawn, sharedPlace, tiedWinner, votou, voltando, aPe;
            public float seconds, finish;
            public string winner;
            public ResultadoProva[] resultados;
        }

        [Serializable]
        internal sealed class ResultadoProva
        {
            public string nome;
            public float tempo;
            public bool abandonou;
        }

        private sealed class ParkourRacer
        {
            internal Peer Peer;
            internal int Gate;
            internal float Finish = -1;
            internal bool Withdrawn;
            internal bool Votou, SaiuNaTroca;
            internal int CarroInicial = -1;

            internal ParkourRacer(Peer peer) => Peer = peer;
        }

        private sealed class ParkourRace
        {
            internal readonly List<ParkourRacer> Racers = new();
            internal readonly float LobbyUntil;
            internal readonly int Rodada;
            internal readonly bool Revanche;
            internal int Votos;
            internal ResultadoProva[] Resultados;
            internal float StartAt, ResultsUntil;
            internal ParkourRacePhase Phase;

            // A mesma identidade de conexão, inclusive após a troca de Peer
            // na retomada. Não capturar um predicado por pose e destinatário.
            internal ParkourRacer CorredorDe(Peer peer)
            {
                foreach (var corredor in Racers)
                    if (corredor.Peer == peer) return corredor;
                return null;
            }

            internal ParkourRace(float now, int rodada, bool revanche = false)
            {
                Rodada = rodada;
                Revanche = revanche;
                LobbyUntil = now + (revanche ? 65f : ParkourJoinTime);
            }
        }

        private readonly ParkourRace[] parkourRaces = new ParkourRace[CostaParkourCourses.All.Length];
        private readonly HashSet<(CostaLedger.Account Account, int City)> parkourRewards = new();
        private int numeroDaRodada;
        internal ParkourRaceView RooftopRace { get; private set; }
        internal bool CanJoinRooftopRace => Online && Chaos?.mode != CostaChaosMode.Rounds && Football == null;

        private bool HandleParkourRace(Peer peer, Frame msg, float now)
        {
            if (msg.type == "parkour_revanche")
            {
                VotarRevanche(peer, msg.index, msg.amount, now);
                return true;
            }
            if (msg.type != "parkour_join")
                return false;
            if (HostUsesChaosRounds || msg.index < 0 || msg.index >= parkourRaces.Length)
                return true;

            CostaParkourCourses.Course course = CostaParkourCourses.All[msg.index];
            if (!ProntoNaLargada(peer, course, now))
                return true;

            for (int i = 0; i < parkourRaces.Length; i++)
            {
                ParkourRace joined = parkourRaces[i];
                ParkourRacer entry = joined?.CorredorDe(peer);
                if (entry == null)
                    continue;
                if (i == msg.index && (joined.Phase is ParkourRacePhase.Waiting or ParkourRacePhase.Countdown))
                    joined.Racers.Remove(entry);
                return true;
            }

            ParkourRace race = parkourRaces[msg.index] ??= new ParkourRace(now, ++numeroDaRodada);
            if (now >= race.LobbyUntil && race.Phase == ParkourRacePhase.Waiting ||
                course.NaOrla && (race.Revanche || race.Racers.Count >= 2))
                return true;
            if ((race.Phase is ParkourRacePhase.Waiting or ParkourRacePhase.Countdown) &&
                (race.Phase != ParkourRacePhase.Countdown || now < race.StartAt))
                race.Racers.Add(new ParkourRacer(peer));
            return true;
        }

        private static bool PodeCompetir(Peer peer, float now) =>
            peer.Ready && peer.Wire != null && !peer.Wire.Closed && peer.Football == null &&
            peer.Pose.playing && peer.Pose.health > 0 && peer.Pose.seat < 0 && peer.Pose.lift < 0 && now >= peer.HeldUntil;

        private static bool CanRunParkour(Peer peer, float now) =>
            PodeCompetir(peer, now) && peer.Pose.vehicle < 0 && now >= peer.DoorUntil;

        private bool ProntoNaLargada(Peer peer, CostaParkourCourses.Course course, float now, bool exigirSolo = true)
        {
            if (!course.AtStartingLine(peer.Pose.pos))
                return false;
            if (course.Mista)
                return PodeCompetir(peer, now) && now >= peer.DoorUntil && DirigeCarroDaProva(peer, peer.Pose.vehicle) &&
                    Mathf.Abs(hostCars[peer.Pose.vehicle].speed) <= 1f;
            return CanRunParkour(peer, now) &&
                (!exigirSolo || peer.Pose.rollPose < 0 && !peer.Pose.sliding && Supported(peer.Pose.pos));
        }

        private bool DirigeCarroDaProva(Peer peer, int carro) =>
            carro >= 0 && carro < hostCars.Length && peer.Pose.vehicle == carro && peer.Pose.seatIndex == 0 &&
            hostCars[carro].driver == peer.Pose.id && !hostCars[carro].wrecked && !sceneVehicles[carro].IsBike;

        private bool ContinuaCircuitoMisto(ParkourRacer corredor, CostaParkourCourses.Course curso, float agora)
        {
            Peer peer = corredor.Peer;
            if (!PodeCompetir(peer, agora))
                return false;
            if (corredor.Gate <= CostaParkourCourses.PortaoTroca)
                return DirigeCarroDaProva(peer, corredor.CarroInicial);
            Vector3 troca = curso.Checkpoint(CostaParkourCourses.PortaoTroca);
            if (peer.Pose.vehicle >= 0)
                return !corredor.SaiuNaTroca && DirigeCarroDaProva(peer, corredor.CarroInicial) &&
                    CostaJobs.Near(peer.Pose.pos, troca, 4f);
            if (!corredor.SaiuNaTroca)
                corredor.SaiuNaTroca = Mathf.Abs(peer.Pose.pos.y - troca.y) <= 1f &&
                    CostaJobs.Near(peer.Pose.pos, troca, 5.5f);
            return corredor.SaiuNaTroca;
        }

        internal void PedirRevancheDaOrla(ParkourRaceView vista) =>
            Send(new Frame { type = "parkour_revanche", index = vista.city, amount = vista.rodada });

        private void VotarRevanche(Peer peer, int indice, int rodada, float agora)
        {
            if (HostUsesChaosRounds || indice < 0 || indice >= parkourRaces.Length ||
                !CostaParkourCourses.All[indice].NaOrla || !PodeCompetir(peer, agora))
                return;
            ParkourRace corrida = parkourRaces[indice];
            if (corrida?.Phase != ParkourRacePhase.Results || corrida.Rodada != rodada || agora >= corrida.ResultsUntil)
                return;
            ParkourRacer corredor = corrida.CorredorDe(peer);
            if (corredor == null || corredor.Votou)
                return;
            corredor.Votou = true;
            corrida.Votos++;
            TentarRevancheDaOrla(indice, corrida, agora);
        }

        private void TentarRevancheDaOrla(int indice, ParkourRace corrida, float agora)
        {
            if (HostUsesChaosRounds || corrida.Votos != 2 || corrida.Racers.Count != 2) return;
            var primeiro = corrida.Racers[0];
            var segundo = corrida.Racers[1];
            if (!primeiro.Votou || !segundo.Votou ||
                !PodeCompetir(primeiro.Peer, agora) || !PodeCompetir(segundo.Peer, agora))
                return;
            var revanche = new ParkourRace(agora, ++numeroDaRodada, revanche: true);
            revanche.Racers.Add(new ParkourRacer(primeiro.Peer));
            revanche.Racers.Add(new ParkourRacer(segundo.Peer));
            parkourRaces[indice] = revanche;
        }

        private bool TodosNaLargada(ParkourRace race, CostaParkourCourses.Course course, float now)
        {
            foreach (var racer in race.Racers)
                if (!ProntoNaLargada(racer.Peer, course, now)) return false;
            return true;
        }

        // O predicado só precisa existir no instante da largada. No laço
        // principal a captura de course e now custava até com a pista vazia.
        private void RetirarAusentes(ParkourRace race, CostaParkourCourses.Course course, float now) =>
            race.Racers.RemoveAll(racer => !ProntoNaLargada(racer.Peer, course, now));

        private void TickParkourRaces(float now)
        {
            if (parkourRewards.Count != 0)
                parkourRewards.RemoveWhere(item => item.Account == null ||
                    ledger.GrantFashion(item.Account, CostaFashion.Source.Parkour, item.City));
            foreach (Peer peer in peers)
                if (peer.Ready)
                    peer.Pose.parkourRace = 0;
            for (int city = 0; city < parkourRaces.Length; city++)
            {
                ParkourRace race = parkourRaces[city];
                if (race == null)
                    continue;
                if (race.Phase == ParkourRacePhase.Waiting && now >= race.LobbyUntil)
                {
                    parkourRaces[city] = null;
                    continue;
                }
                CostaParkourCourses.Course course = CostaParkourCourses.All[city];
                if (race.Phase is ParkourRacePhase.Waiting or ParkourRacePhase.Countdown)
                {
                    for (int r = race.Racers.Count - 1; r >= 0; r--)
                    {
                        ParkourRacer racer = race.Racers[r];
                        if (race.Revanche ? !PodeCompetir(racer.Peer, now) :
                            !ProntoNaLargada(racer.Peer, course, now, exigirSolo: false))
                            race.Racers.RemoveAt(r);
                    }
                    if (race.Revanche && race.Racers.Count < 2)
                    {
                        parkourRaces[city] = null;
                        continue;
                    }
                    if (race.Phase == ParkourRacePhase.Countdown)
                    {
                        bool largadaValida = race.Racers.Count >= 2;
                        if (race.Revanche)
                            largadaValida &= TodosNaLargada(race, course, now);
                        else if (now >= race.StartAt)
                        {
                            RetirarAusentes(race, course, now);
                            largadaValida = race.Racers.Count >= 2;
                        }
                        if (!largadaValida)
                            race.Phase = ParkourRacePhase.Waiting;
                        else if (now >= race.StartAt)
                        {
                            if (course.Mista)
                                foreach (ParkourRacer inscrito in race.Racers)
                                    inscrito.CarroInicial = inscrito.Peer.Pose.vehicle;
                            race.Phase = ParkourRacePhase.Running;
                        }
                    }
                    else if (race.Phase == ParkourRacePhase.Waiting && race.Racers.Count >= 2 &&
                        (!course.NaOrla || TodosNaLargada(race, course, now)))
                    {
                        race.StartAt = now + ParkourCountdown;
                        race.Phase = ParkourRacePhase.Countdown;
                    }
                    if (race.Racers.Count == 0 || race.Phase == ParkourRacePhase.Waiting && now >= race.LobbyUntil)
                        parkourRaces[city] = null;
                }
                if (race.Phase == ParkourRacePhase.Running)
                {
                    foreach (ParkourRacer racer in race.Racers)
                        if (racer.Finish < 0 && !racer.Withdrawn &&
                            (!(course.Mista ? ContinuaCircuitoMisto(racer, course, now) : CanRunParkour(racer.Peer, now)) ||
                            !course.InCourse(racer.Peer.Pose.pos) || now >= race.StartAt + course.Tempo))
                            racer.Withdrawn = true;
                    foreach (ParkourRacer racer in race.Racers)
                        if (!racer.Withdrawn && racer.Finish < 0)
                            racer.Peer.Pose.parkourRace = city + 1;
                    if (race.Racers.TrueForAll(racer => racer.Withdrawn || racer.Finish >= 0))
                    {
                        race.Phase = ParkourRacePhase.Results;
                        race.ResultsUntil = now + (course.NaOrla ? 24f : 10f);
                        if (course.NaOrla)
                            race.Resultados = race.Racers.ConvertAll(item => new ResultadoProva
                            {
                                nome = item.Peer.Pose.name, tempo = item.Finish, abandonou = item.Withdrawn
                            }).ToArray();
                    }
                }
                if (race.Phase == ParkourRacePhase.Results)
                {
                    if (now >= race.ResultsUntil)
                        parkourRaces[city] = null;
                    // Um voto válido pode chegar durante a queda do parceiro. Só
                    // abra a revanche quando ambos estiverem de volta ao jogo.
                    else if (course.NaOrla && race.Votos == 2)
                        TentarRevancheDaOrla(city, race, now);
                }
            }
        }

        private void AdvanceParkourRace(Peer peer, Vector3 previous, float previousAt, float now, bool supported)
        {
            int city = peer.Pose.parkourRace - 1;
            if (city < 0)
                return;

            ParkourRace race = parkourRaces[city];
            CostaParkourCourses.Course course = CostaParkourCourses.All[city];
            if (race?.Phase != ParkourRacePhase.Running || now >= race.StartAt + course.Tempo)
                return;
            ParkourRacer racer = race.CorredorDe(peer);
            if (racer == null || racer.Withdrawn || racer.Finish >= 0)
                return;
            if (!course.InCourse(peer.Pose.pos))
                return;
            if (course.Mista && racer.Gate <= CostaParkourCourses.PortaoTroca)
            {
                if (!DirigeCarroDaProva(peer, racer.CarroInicial))
                    return;
                // Duas poses aceitas pelo host podem acabar em lados opostos do
                // portão, sem uma amostra dentro dele. Nunca interpole a parada,
                // os telhados ou um intervalo maior que a janela de UpdatePose.
                if (previousAt >= race.StartAt && now > previousAt && now - previousAt <= .65f && course.InCourse(previous))
                {
                    float ultimaFracao = -1f;
                    while (racer.Gate < CostaParkourCourses.PortaoTroca)
                    {
                        Vector3 portao = course.Checkpoint(racer.Gate);
                        Vector3 sentido = portao - (racer.Gate == 0 ? course.Start : course.Checkpoint(racer.Gate - 1));
                        float antes = Vector3.Dot(previous - portao, sentido);
                        float depois = Vector3.Dot(peer.Pose.pos - portao, sentido);
                        if (antes > 0f || depois < 0f || depois <= antes)
                            break;
                        float fracao = -antes / (depois - antes);
                        if (fracao <= ultimaFracao || !course.Reached(racer.Gate, Vector3.Lerp(previous, peer.Pose.pos, fracao)))
                            break;
                        ultimaFracao = fracao;
                        racer.Gate++;
                    }
                }
                if (racer.Gate == CostaParkourCourses.PortaoTroca && Mathf.Abs(hostCars[racer.CarroInicial].speed) > 1f)
                    return;
            }
            else if (!supported || course.Mista && !racer.SaiuNaTroca)
                return;
            if (!course.Reached(racer.Gate, peer.Pose.pos))
                return;

            if (++racer.Gate < course.Count)
                return;
            peer.Pose.parkourRace = 0;
            float entryFraction = course.EntryFraction(course.Count - 1, previous, peer.Pose.pos);
            // Estimate the crossing between accepted host samples and bound how far a stale sample can backdate it.
            float sampleStart = Mathf.Max(race.StartAt, Mathf.Max(previousAt, now - ParkourSampleLookback));
            racer.Finish = Mathf.Max(0, Mathf.Lerp(sampleStart, now, entryFraction) - race.StartAt);
            race.Racers.Sort((a, b) => (a.Finish < 0 ? float.PositiveInfinity : a.Finish)
                .CompareTo(b.Finish < 0 ? float.PositiveInfinity : b.Finish));
            if (!course.NaOrla && peer.Account != null &&
                !ledger.GrantFashion(peer.Account, CostaFashion.Source.Parkour, city))
                parkourRewards.Add((peer.Account, city));
        }

        private void RestaurarChegadaDoParkour(Peer novo, Peer reserva, float agora)
        {
            // Só a conexão autenticada que consumiu a própria reserva pode
            // voltar a ver uma chegada já validada. Não retome o percurso.
            foreach (ParkourRace prova in parkourRaces)
            {
                if (prova == null || prova.Phase is not (ParkourRacePhase.Running or ParkourRacePhase.Results) ||
                    prova.Phase == ParkourRacePhase.Results && agora >= prova.ResultsUntil)
                    continue;
                foreach (ParkourRacer corredor in prova.Racers)
                    if (corredor.Peer == reserva && !corredor.Withdrawn && corredor.Finish >= 0f)
                    {
                        corredor.Peer = novo;
                        return;
                    }
            }
        }

        private void WithdrawParkourRace(Peer peer)
        {
            int city = peer.Pose.parkourRace - 1;
            if (city < 0)
                return;
            ParkourRacer racer = parkourRaces[city]?.CorredorDe(peer);
            if (racer != null && racer.Finish < 0)
                racer.Withdrawn = true;
            peer.Pose.parkourRace = 0;
        }

        internal Vector3 LimitRacerMotion(Vector3 feet, Vector3 displacement)
        {
            int race = Local?.parkourRace ?? 0;
            if (race == 0)
                return displacement;
            float travel = 1;
            foreach (Avatar other in Players)
                if (other.id != Local.id && other.vehicle < 0 && other.parkourRace == race)
                    travel = Mathf.Min(travel, RacerTravel(feet, displacement, other.pos));
            return new Vector3(displacement.x * travel, displacement.y, displacement.z * travel);
        }

        private bool RacerBlocked(Peer peer, Vector3 target)
        {
            Avatar avatar = peer.Pose;
            if (avatar.parkourRace == 0)
                return false;
            Vector3 displacement = target - avatar.pos;
            float distance = new Vector2(displacement.x, displacement.z).magnitude;
            foreach (Peer other in peers)
                if (other != peer && other.Ready && other.Pose.vehicle < 0 && other.Pose.parkourRace == avatar.parkourRace &&
                    (1f - RacerTravel(avatar.pos, displacement, other.Pose.pos)) * distance > .025f)
                    return true;
            return false;
        }

        private static float RacerTravel(Vector3 feet, Vector3 displacement, Vector3 otherFeet)
        {
            const float clearance = .62f, standingHeight = 1.55f;
            Vector2 offset = new(feet.x - otherFeet.x, feet.z - otherFeet.z);
            Vector2 step = new(displacement.x, displacement.z);
            float square = step.sqrMagnitude;
            if (square < .000001f)
                return 1;
            float along = Vector2.Dot(offset, step);
            float outside = offset.sqrMagnitude - clearance * clearance;
            if (along >= 0)
                return 1;
            float discriminant = along * along - square * outside;
            if (discriminant <= 0)
                return 1;
            float entry = Mathf.Max(0, (-along - Mathf.Sqrt(discriminant)) / square);
            float exit = Mathf.Min(1, (-along + Mathf.Sqrt(discriminant)) / square);
            float y = feet.y - otherFeet.y;
            if (Mathf.Abs(displacement.y) > .00001f)
            {
                float a = (-standingHeight - y) / displacement.y;
                float b = (standingHeight - y) / displacement.y;
                entry = Mathf.Max(entry, Mathf.Min(a, b));
                exit = Mathf.Min(exit, Mathf.Max(a, b));
            }
            else if (Mathf.Abs(y) >= standingHeight)
                return 1;
            return entry < exit ? entry : 1;
        }

        private void WriteParkourRace(Peer peer, PlayerSnapshot snapshot, float now)
        {
            for (int city = 0; city < parkourRaces.Length; city++)
            {
                ParkourRace race = parkourRaces[city];
                ParkourRacer racer = race?.CorredorDe(peer);
                if (racer == null)
                    continue;
                var curso = CostaParkourCourses.All[city];
                float time = race.Phase switch
                {
                    ParkourRacePhase.Waiting => race.LobbyUntil - now,
                    ParkourRacePhase.Countdown => race.StartAt - now,
                    ParkourRacePhase.Running => race.StartAt + curso.Tempo - now,
                    _ => curso.NaOrla ? race.ResultsUntil - now : 0f
                };
                int place = 0;
                bool shared = false;
                if (racer.Finish >= 0 && (race.Phase == ParkourRacePhase.Results ||
                    now >= race.StartAt + racer.Finish + ParkourTieTime + ParkourSampleLookback))
                {
                    int groupStart = 0;
                    float groupTime = race.Racers[0].Finish;
                    for (int i = 0; i < race.Racers.Count && race.Racers[i].Finish >= 0; i++)
                    {
                        ParkourRacer entrant = race.Racers[i];
                        if (entrant.Finish > groupTime + ParkourTieTime)
                        {
                            groupTime = entrant.Finish;
                            groupStart = i;
                        }
                        if (entrant != racer)
                            continue;
                        place = groupStart + 1;
                        shared = i > groupStart || i + 1 < race.Racers.Count && race.Racers[i + 1].Finish >= 0 &&
                            race.Racers[i + 1].Finish <= groupTime + ParkourTieTime;
                        break;
                    }
                }
                // JsonUtility lê o retrato por completo antes do envio. Cada
                // Peer tem sua própria vista; reescreva inclusive os resultados.
                var vista = snapshot.parkourRace ??= new ParkourRaceView();
                vista.city = city;
                vista.gate = racer.Gate;
                vista.racers = race.Racers.Count;
                vista.phase = race.Phase;
                vista.rodada = race.Rodada;
                vista.votou = racer.Votou;
                vista.voltando = race.Revanche;
                vista.aPe = racer.SaiuNaTroca;
                vista.votos = race.Votos;
                vista.resultados = race.Resultados;
                vista.seconds = Mathf.Max(0, time);
                vista.finish = racer.Finish;
                vista.withdrawn = racer.Withdrawn;
                vista.place = place;
                vista.sharedPlace = shared;
                bool terminou = race.Phase == ParkourRacePhase.Results && race.Racers[0].Finish >= 0;
                vista.winner = terminou ? race.Racers[0].Peer.Pose.name : "";
                vista.tiedWinner = terminou && race.Racers.Count > 1 && race.Racers[1].Finish >= 0 &&
                    race.Racers[1].Finish <= race.Racers[0].Finish + ParkourTieTime;
                return;
            }
            snapshot.parkourRace = null;
        }

        private void ReadParkourRace(ParkourRaceView view) =>
            RooftopRace = view != null && view.city >= 0 && view.city < parkourRaces.Length &&
                view.gate >= 0 && view.gate <= CostaParkourCourses.All[view.city].Count &&
                view.racers >= 1 && view.racers <= MaxPlayers && view.place >= 0 && view.place <= view.racers &&
                (int)view.phase is >= 0 and <= 3 && Finite(view.seconds) && Finite(view.finish) &&
                (view.resultados == null || view.resultados.Length == 0 || view.resultados.Length == 2 &&
                    view.resultados[0] != null && view.resultados[1] != null &&
                    Finite(view.resultados[0].tempo) && Finite(view.resultados[1].tempo)) ? view : null;

        private void ResetParkourRaces()
        {
            Array.Clear(parkourRaces, 0, parkourRaces.Length);
            if (ledger != null)
                parkourRewards.RemoveWhere(item => item.Account == null ||
                    ledger.GrantFashion(item.Account, CostaFashion.Source.Parkour, item.City));
            parkourRewards.Clear();
            numeroDaRodada = 0;
            RooftopRace = null;
        }
    }
}
