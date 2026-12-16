using System;
using System.Diagnostics;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // A conexão e o carregamento de capítulos ocorrem fora da janela medida.
        // A etapa de busca espera uma ação do jogador. Não adiantamos o relógio
        // de rede nem geramos snapshots: o alvo aqui é só o tick de campanha.
        private static void MedirCustoDaHistoria()
        {
            using var l = new Laboratorio(2);
            AbrirHistoria(l, "cl2_09");
            var host = l.Host;
            var a = l.Par(0);
            var b = l.Par(1);
            var primeira = host.GetCampaignAuthority(a);
            var segunda = host.GetCampaignAuthority(b);
            Verificar(primeira != segunda && primeira != null && segunda != null, "autoridades independentes");
            const int passos = 8192;
            const float dt = 1f / 64f;
            for (int i = 0; i < 1024; i++) host.TickCampaignAuthorityHost(dt);
            var tempos = new double[9];
            var alocacoes = new long[tempos.Length];
            for (int lote = 0; lote < tempos.Length; lote++)
            {
                var inicioA = primeira.Execution.Data.Copy();
                var inicioB = segunda.Execution.Data.Copy();
                long antes = GC.GetAllocatedBytesForCurrentThread();
                long t = Stopwatch.GetTimestamp();
                for (int i = 0; i < passos; i++) host.TickCampaignAuthorityHost(dt);
                tempos[lote] = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                alocacoes[lote] = GC.GetAllocatedBytesForCurrentThread() - antes;
                Conferir(inicioA, host.GetCampaignAuthority(a).Execution.Data);
                Conferir(inicioB, host.GetCampaignAuthority(b).Execution.Data);
            }
            Array.Sort(tempos);
            Array.Sort(alocacoes);
            Console.WriteLine($"Campanha: mediana de {tempos.Length} lotes de {passos} ticks × 2 execuções: " +
                $"{alocacoes[alocacoes.Length / 2]} bytes; {tempos[tempos.Length / 2]:F3} ms.");

            // Tolerar alocações pontuais da bancada, mas não um novo delegado por tick.
            Verificar(alocacoes[alocacoes.Length / 2] < passos, "alocação recorrente na campanha do host");

            static void Conferir(CostaCampaignExecution.State antes, CostaCampaignExecution.State depois)
            {
                Verificar(antes.runId == depois.runId && antes.stage == depois.stage && antes.revision == depois.revision &&
                    depois.outcome == CostaCampaignExecution.Outcome.Active && !depois.savePending &&
                    Math.Abs(depois.elapsed - antes.elapsed - passos * dt) < .001f, "a missão deve receber cada tick");
            }
        }
    }
}
