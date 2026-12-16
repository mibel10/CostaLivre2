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

        private static void TestarRevancheComReconexao(RedeKcp rede = null, bool expirar = false)
        {
            using var l = new Laboratorio(3, rede: rede);
            var a = l.salas[1];
            var b = l.salas[2];
            var corrida = LargarDueloDaOrla(l);
            int rodada = corrida.Rodada;
            int saldoA = a.Cash, saldoB = b.Cash;
            ConcluirDueloDaOrla(l, corrida, 1);
            ConcluirDueloDaOrla(l, corrida, 2);
            l.Esperar(() => a.RooftopRace?.phase == Fase.Results && b.RooftopRace?.phase == Fase.Results,
                "resultado dos dois corredores");
            a.PedirRevancheDaOrla(a.RooftopRace);
            l.Esperar(() => b.RooftopRace?.votos == 1, "primeiro voto antes da queda");
            Vector3 posicaoDeA = l.Par(1).Pose.pos, posicaoDeB = l.Par(2).Pose.pos;
            l.Cair(1);

            b.PedirRevancheDaOrla(b.RooftopRace);
            l.Esperar(() => b.RooftopRace?.votos == 2, "segundo voto com o primeiro corredor ausente");
            Verificar(l.Host.parkourRaces[DueloOrla] == corrida && corrida.Phase == Fase.Results,
                "a revanche não pode começar com um corredor ausente");
            l.Voltar(1, jogar: false);
            Verificar(a.RooftopRace is { votou: true, votos: 2, phase: Fase.Results } placar && placar.rodada == rodada,
                "o retorno ao lobby não gasta votos nem inicia revanche");
            var curso = CostaParkourCourses.All[DueloOrla];
            void ANoLobby(int i, Avatar pose) { if (i == 1) pose.playing = false; }
            // O observador tenta a inscrição normal na largada; não integra
            // o consenso que pertence aos dois corredores do resultado.
            var observador = l.Par(0);
            observador.Pose.pos = curso.Start;
            observador.Pose.revision++;
            l.Esperar(() => l.Host.Local.revision == observador.Pose.revision, "observador na largada",
                prepararPose: ANoLobby);
            int ack = l.Host.EquipAcknowledged + 1;
            l.Host.Request("parkour_join", DueloOrla);
            l.Host.Equip(-1, ack);
            l.Esperar(() => l.Host.EquipAcknowledged == ack, "inscrição externa processada",
                prepararPose: ANoLobby);
            Verificar(l.Host.parkourRaces[DueloOrla] == corrida && corrida.Racers.Count == 2 &&
                l.Host.RooftopRace == null && !l.Par(1).Pose.playing && corrida.Votos == 2,
                "lobby ou pedido externo iniciou revanche com participante inapto");

            if (expirar)
            {
                l.Esperar(() => l.Agora >= corrida.ResultsUntil && l.Host.parkourRaces[DueloOrla] == null,
                    "prazo acaba com A no lobby", 160, .2f, ANoLobby);
                l.Esperar(() => a.Local.playing && a.RooftopRace == null && b.RooftopRace == null,
                    "participante só entra depois de expirar o consenso");
                Verificar(l.Host.parkourRaces[DueloOrla] == null && l.Host.numeroDaRodada == rodada &&
                    a.Cash == saldoA && b.Cash == saldoB, "consenso expirado foi usado depois");
                return;
            }

            l.Esperar(() => a.RooftopRace is { voltando: true, phase: Fase.Waiting } nova &&
                nova.rodada == rodada + 1 && b.RooftopRace?.rodada == nova.rodada,
                "os dois votos voltam a valer quando A entra no jogo");
            var revanche = l.Host.parkourRaces[DueloOrla];
            Verificar(revanche.Racers.Count == 2 && revanche.Racers.Any(r => r.Peer == l.Par(1)) &&
                revanche.Racers.Any(r => r.Peer == l.Par(2)) && l.Host.RooftopRace == null &&
                (l.Par(1).Pose.pos - posicaoDeA).sqrMagnitude < .001f &&
                (l.Par(2).Pose.pos - posicaoDeB).sqrMagnitude < .001f &&
                l.Par(1).Pose.parkourRace == 0 && l.Par(2).Pose.parkourRace == 0,
                "consenso colocou terceiro na prova, teleportou ou pulou a largada");
            l.Posicionar(1, curso.Start + Vector3.left);
            l.Posicionar(2, curso.Start + Vector3.right);
            l.Esperar(() => a.RooftopRace?.phase == Fase.Running && b.RooftopRace?.phase == Fase.Running,
                "largada somente após os dois se posicionarem", 220, .1f);
            Verificar(revanche == l.Host.parkourRaces[DueloOrla] && l.Host.numeroDaRodada == rodada + 1 &&
                a.Cash == saldoA && b.Cash == saldoB, "chegada, dinheiro ou nova rodada foram duplicados");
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
