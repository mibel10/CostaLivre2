using System;
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaJobs
    {
        internal static bool Near(Vector3 a, Vector3 b, float r) =>
            new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude <= r * r;
    }

    internal static class CostaFashion { internal enum Source { Parkour } }
    internal sealed partial class CostaLedger
    {
        internal bool GrantFashion(Account conta, CostaFashion.Source origem, int cidade) =>
            throw new NotSupportedException();
    }

    internal sealed partial class CostaSession
    {
        private sealed class PlayerSnapshot { internal ParkourRaceView parkourRace; }
        private object Football => null;
        private Avatar[] Players => throw new NotSupportedException();
        private Avatar Local => throw new NotSupportedException();

        internal static void TestarCircuitoMisto(Action<bool> verificar)
        {
            const int indice = 5;
            using var fioA = new CostaWire();
            using var fioB = new CostaWire();
            var sala = new CostaSession();
            var curso = CostaParkourCourses.All[indice];
            var a = new Peer { Wire = fioA };
            var b = new Peer { Wire = fioB };
            sala.peers.Add(a);
            sala.peers.Add(b);
            for (int i = 0; i < 2; ++i)
            {
                Peer p = sala.peers[i];
                p.Pose.pos = curso.Start + Vector3.right * (i * 4 - 2);
                p.Pose.vehicle = i;
                sala.hostCars[i].driver = p.Pose.id = i + 1;
                p.Pose.name = "Piloto " + (i + 1);
                verificar(sala.HandleParkourRace(p, new Frame { type = "parkour_join", index = indice }, 0));
            }
            sala.TickParkourRaces(0);
            var corrida = sala.parkourRaces[indice];
            verificar(corrida.Phase == ParkourRacePhase.Countdown);
            float agora = corrida.StartAt;
            sala.TickParkourRaces(agora);
            verificar(corrida.Phase == ParkourRacePhase.Running && a.Pose.parkourRace == indice + 1);
            var piloto = corrida.Racers[0];
            void Andar(Vector3 destino, float dt, float velocidade = 0, bool apoiado = false)
            {
                Vector3 anterior = a.Pose.pos;
                a.Pose.pos = destino;
                sala.hostCars[0].speed = velocidade;
                sala.hostCars[0].pos = destino;
                sala.AdvanceParkourRace(a, anterior, agora, agora + dt, apoiado);
                agora += dt;
                sala.TickParkourRaces(agora);
            }

            // A 40 m/s, uma lacuna de 300 ms pode atravessar os 9,6 m do portão.
            Andar(new(67, 0, 81), .4f, 23);
            verificar(piloto.Gate == 0);
            Andar(new(67, 0, 69), .3f, 40);
            verificar(piloto.Gate == 1);
            Andar(new(67, 0, 54), .375f, 40);
            verificar(piloto.Gate == CostaParkourCourses.PortaoTroca);

            // Apenas amostras válidas e no sentido da prova contam. Estas
            // posições isolam a verificação dos portões, não a física do carro.
            int PortoesNoTrecho(Vector3 partiu, Vector3 chegou, float dt)
            {
                ParkourRacer rival = corrida.Racers[1];
                rival.Gate = 0;
                b.Pose.pos = chegou;
                sala.AdvanceParkourRace(b, partiu, agora, agora + dt, false);
                return rival.Gate;
            }
            verificar(PortoesNoTrecho(new(67, 0, 81), new(67, 0, 54), .6f) == 2);
            verificar(PortoesNoTrecho(new(67, 0, 69), new(67, 0, 81), .3f) == 0);
            verificar(PortoesNoTrecho(new(72, 0, 81), new(72, 0, 69), .3f) == 0);
            verificar(PortoesNoTrecho(new(67, 2, 81), new(67, 2, 69), .3f) == 0);
            verificar(PortoesNoTrecho(new(67, 0, 81), new(67, 0, 69), .8f) == 0);
            verificar(PortoesNoTrecho(new(67, 0, 81), new(67, 0, 69), 0) == 0);
            verificar(PortoesNoTrecho(new(67, 0, 101), new(67, 0, 69), .6f) == 0);
            verificar(PortoesNoTrecho(new(67, 0, 81), curso.Checkpoint(0), .22f) == 1);
            verificar(PortoesNoTrecho(new(67, 0, 65), new(67, 0, 54), .3f) == 0);
            b.Pose.seatIndex = 1;
            verificar(PortoesNoTrecho(new(67, 0, 81), new(67, 0, 54), .6f) == 0);
            sala.WithdrawParkourRace(b);
            fioB.Dispose();

            var area = curso.Checkpoint(CostaParkourCourses.PortaoTroca);
            Andar(area, .5f, 4);
            verificar(piloto.Gate == 2);
            Andar(area, .2f, 0);
            verificar(piloto.Gate == 3 && !piloto.SaiuNaTroca);
            a.Pose.vehicle = -1;
            sala.hostCars[0].driver = 0;
            Andar(area - Vector3.right * 2f, .5f, apoiado: true);
            verificar(piloto.SaiuNaTroca && !piloto.Withdrawn);
            Andar(curso.Checkpoint(3), 1.7f);
            verificar(piloto.Gate == 3); // Não vale passar no ar.
            for (int i = 3; i < curso.Count; i++)
            {
                Andar(curso.Checkpoint(i), 1f, apoiado: true);
                verificar(piloto.Gate == i + 1);
            }
            verificar(corrida.Phase == ParkourRacePhase.Results && piloto.Finish > 0 && a.Pose.parkourRace == 0);
            var pacote = new PlayerSnapshot();
            sala.WriteParkourRace(a, pacote, agora);
            sala.ReadParkourRace(pacote.parkourRace);
            verificar(sala.RooftopRace is { place: 1, resultados.Length: 2 } && sala.RooftopRace.resultados[1].abandonou);
            sala.TickParkourRaces(agora + 25);
            verificar(sala.parkourRaces[indice] == null);
        }
    }
}
