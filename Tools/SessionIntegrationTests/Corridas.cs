using System;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarChegada(int modo)
        {
            using var l = new Laboratorio(3, rodada: true);
            var h = l.Host;
            var primeiro = l.salas[1];
            int id = l.Id(1), desistencia = l.Id(2);
            h.hostChaos.modoCorrida = modo;
            primeiro.Request("chaos_vote", (int)CostaChaosRule.InfiniteNitro);
            l.Esperar(() => h.hostChaos.votes[1] == 1, "voto do piloto");
            l.Esperar(() => l.salas.All(s => s.Chaos is { phase: CostaChaosPhase.Playing, scores.Length: 3 }),
                "largada", 220, .2f);
            primeiro.SendChaosDrive(new Vector2(.25f,1f), false, false);
            l.Esperar(() => l.Par(1).ChaosDrive.y == 1f, "comando de direção no anfitrião");
            l.Cair(2);
            l.Voltar(2);
            Verificar(!l.Par(2).ChaosCompeting && l.Par(2).ChaosCar < 0, "abandono antes da chegada precisa virar espectador");

            void Percorrer(int i, float delta)
            {
                var piloto = l.Par(i);
                Verificar(piloto.ChaosCar >= 0, "participante sem carro");
                var carro = h.sceneVehicles[piloto.ChaosCar];
                for (int volta = 0; volta < CostaModosDeCorrida.Voltas(modo); volta++)
                foreach (Vector3 alvo in CostaChaosCourse.Checkpoints)
                {
                    // Injeção de posição do objeto da cena: a contagem de portões,
                    // voltas e tempos fica inteiramente a cargo do Tick do anfitrião.
                    carro.Root.position = alvo;
                    l.Passo(delta);
                }
            }
            Percorrer(1,.15f);
            int tempo = l.Par(1).ChaosScore.tempoMs;
            Verificar(tempo > 0 && l.Par(1).ChaosScore.place == 1, "primeiro a terminar");
            l.Esperar(() => primeiro.Chaos.scores.Any(r => r.id == id && r.tempoMs == tempo), "volta homologada");
            l.Cair(1);
            l.Voltar(1);
            Verificar(!l.Par(1).ChaosCompeting && l.Par(1).ChaosCar < 0, "não repetir a volta na retomada");
            int recebido = 0;
            primeiro.ResultadoDaCorrida = resultado =>
                recebido = resultado.scores.SingleOrDefault(s => s.id == id)?.tempoMs ?? 0;
            Percorrer(0,.32f);
            l.Esperar(() => l.salas.All(s => s.Chaos.phase == CostaChaosPhase.Results), "placar distribuído");
            foreach (var s in l.salas)
            {
                var placar = s.Chaos.scores;
                Verificar(placar.Length == 2 && placar.All(p => p.id != desistencia), "sumiu a chegada na reconexão ou pontuou desistente");
                Verificar(placar.Single(p => p.id == id) is { place: 1 } vencedor &&
                    vencedor.tempoMs == tempo && s.Chaos.winner == vencedor.name, "tempo ou vencedor divergente");
                Verificar(placar.Single(p => p.id == l.Id(0)).place == 2, "segundo lugar divergente");
            }
            Verificar(recebido == tempo, "callback do recorde pessoal");
            l.Cair(1);
            l.Voltar(1);
            l.Esperar(() => primeiro.Chaos is { phase: CostaChaosPhase.Results } fim &&
                fim.scores.Count(s => s.id == id && s.tempoMs == tempo) == 1, "não duplicar ao voltar no pódio");
            l.Esperar(() => l.salas.All(s => s.Chaos is { round: 2, phase: CostaChaosPhase.Voting, scores.Length: 0 }),
                "limpar resultados na próxima rodada", 160, .1f);
        }
    }
}
