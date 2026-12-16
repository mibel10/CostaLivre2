using System.Linq;
using UnityEngine;
using Fase = CostaLivre.CostaSession.ParkourRacePhase;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private const int DueloOrla = 4;

        private static ParkourRace LargarDueloDaOrla(Laboratorio l)
        {
            var curso = CostaParkourCourses.All[DueloOrla];
            l.Posicionar(1, curso.Start + Vector3.left);
            l.Posicionar(2, curso.Start + Vector3.right);
            l.salas[1].Request("parkour_join", DueloOrla);
            l.salas[2].Request("parkour_join", DueloOrla);
            l.Esperar(() => l.salas[1].RooftopRace?.phase == Fase.Running &&
                l.salas[2].RooftopRace?.phase == Fase.Running, "largada dos dois inscritos", 220, .1f);
            return l.Host.parkourRaces[DueloOrla];
        }

        private static float ConcluirDueloDaOrla(Laboratorio l, ParkourRace corrida, int pessoa)
        {
            var curso = CostaParkourCourses.All[DueloOrla];
            var corredor = corrida.Racers.Single(item => item.Peer == l.Par(pessoa));
            for (int n = 0; n < curso.Count; n++)
            {
                Vector3 ponto = curso.Checkpoint(n);
                Physics.PisoDoEnsaio = ponto.y;
                try
                {
                    l.Posicionar(pessoa, ponto);
                    int gate = n + 1;
                    l.Esperar(() => corredor.Gate == gate, $"portão {gate} reconhecido pelo anfitrião");
                }
                finally { Physics.PisoDoEnsaio = 0f; }
            }
            Verificar(corredor.Finish >= 0 && !corredor.Withdrawn && l.Par(pessoa).Pose.parkourRace == 0,
                "chegada oficial, sem corrida ativa para o participante");
            return corredor.Finish;
        }

        private static void TestarLimitesDoResultadoDaOrla(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var corrida = LargarDueloDaOrla(l);
            float tempo = ConcluirDueloDaOrla(l, corrida, 1);
            var desistente = l.Par(2);
            l.Cair(2);
            l.Esperar(() => l.salas[1].RooftopRace is { phase: Fase.Results, resultados.Length: 2 } fim &&
                fim.resultados.Any(item => item.abandonou) && fim.finish == tempo,
                "resultado preservado após abandono do rival");
            l.Voltar(2);
            Verificar(l.salas[2].RooftopRace == null && l.Par(2).Pose.parkourRace == 0 &&
                corrida.Racers.Single(r => r.Peer == desistente) is { Finish: < 0, Withdrawn: true },
                "um abandono ganhou nova chegada ou posição no percurso");

            l.Cair(1);
            l.Esperar(() => l.Agora >= corrida.ResultsUntil && l.Host.parkourRaces[DueloOrla] == null,
                "placar anterior expirado", 160, .2f);
            l.Voltar(1);
            Verificar(l.salas.All(s => s.RooftopRace == null) && l.Par(1).Pose.parkourRace == 0 &&
                l.Host.parkourRaces[DueloOrla] == null, "chegada expirada voltou a abrir a prova");
        }

        private static void TestarRetomadaDoResultadoDaOrla(RedeKcp rede = null)
        {
            using var l = new Laboratorio(3, rede: rede);
            var corrida = LargarDueloDaOrla(l);
            int rodada = corrida.Rodada;
            float tempo = ConcluirDueloDaOrla(l, corrida, 1);
            var segundo = corrida.Racers.Single(r => r.Peer == l.Par(2));
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => l.salas[1].RooftopRace is { phase: Fase.Running } viva && viva.rodada == rodada &&
                viva.place == 1 && viva.finish == tempo, "chegada restaurada sem reentrar na corrida");
            Verificar(l.Par(1).Pose.parkourRace == 0 && corrida.Racers.Count == 2 &&
                segundo.Peer == l.Par(2) && segundo.Finish < 0 && segundo.Gate == 0 && !segundo.Withdrawn &&
                l.Par(2).Pose.parkourRace == DueloOrla + 1 && l.Host.RooftopRace == null,
                "retorno mudou a corrida em andamento, o rival ou o observador");

            float tempoDoSegundo = ConcluirDueloDaOrla(l, corrida, 2);
            l.Esperar(() => l.salas[1].RooftopRace is { phase: Fase.Results, place: 1 } &&
                l.salas[2].RooftopRace is { phase: Fase.Results, place: 2 }, "classificação dos dois corredores");
            l.salas[1].PedirRevancheDaOrla(l.salas[1].RooftopRace);
            l.Esperar(() => l.salas[2].RooftopRace?.votos == 1, "primeiro voto antes da segunda queda");
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => l.salas[1].RooftopRace is { phase: Fase.Results, place: 1 } fim &&
                fim.rodada == rodada && fim.finish == tempo, "placar final restaurado após nova queda");
            Verificar(l.salas[2].RooftopRace.finish == tempoDoSegundo && corrida.Racers.Count == 2 &&
                corrida.Resultados.Count(r => r.tempo == tempo && !r.abandonou) == 1 &&
                l.salas[1].RooftopRace is { votou: true, votos: 1 }, "retomada não preservou chegada e voto únicos");
            l.salas[2].PedirRevancheDaOrla(l.salas[2].RooftopRace);
            l.Esperar(() => l.salas[1].RooftopRace is { voltando: true, finish: -1, racers: 2 } nova &&
                nova.rodada != rodada && l.salas[2].RooftopRace?.rodada == nova.rodada,
                "revanche acordada pelos dois corredores, sem herdar a chegada antiga");
        }
    }
}
