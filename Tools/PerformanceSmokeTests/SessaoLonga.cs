using System;
using CostaLivre;

internal static class SessaoLonga
{
    internal static void Testar(Action<bool> verificar)
    {
        var controle = new CostaAdaptiveBudget();
        var timing = new CostaTimingDeQuadro();
        var anel = new float[128];
        double instante = 0d;
        int somaQuadros = 0, janelas = 0;
        for (int ciclo = 0; ciclo < 60; ciclo++)
        {
            int fps = ciclo % 2 == 0 ? 60 : 30;
            bool houveContencao = false;
            double inicio = instante;
            timing.Suspender();
            controle.InterromperJanela();
            verificar(!timing.NovaMeta(fps) && !timing.Pronto);
            for (int janela = 0; janela < 120; janela++)
            {
                // 60 s amostrados por ciclo: carga sustentada, pico isolado e recuperação.
                double orcamento = 1000d / fps;
                bool pesada = janela < 12;
                int n = pesada ? Math.Max(12, fps / 4) : fps / 2;
                int cursor = 0;
                float ms = (float)(500d / n);
                for (int q = 0; q < n; q++)
                {
                    timing.Quadro();
                    anel[cursor++] = ms;
                }
                if (janela == 116) anel[0] *= 8f; // Em outra janela, um engasgo isolado.
                somaQuadros += n;
                janelas++;
                instante = inicio + (janela + 1) * .5d;
                verificar(CostaAdaptiveBudget.JanelaPronta(anel, cursor, n, (float)instante, 0f));
                ulong marca = (ulong)somaQuadros;
                bool nova = timing.Pronto && timing.Aceitar(marca, default);
                if (nova)
                {
                    timing.Confirmar(marca);
                    verificar(!timing.Aceitar(marca, default));
                }
                double custo = CostaAdaptiveBudget.CustoDaJanela(anel, cursor, n, fps, out var lentos);
                int gpuAntes = controle.GpuTier, cpuAntes = controle.CpuTier;
                controle.Sample(instante, fps, custo, nova ? orcamento * .3 : 0,
                    nova ? orcamento * (pesada ? 1.6 : .4) : 0, false, lentos);
                if (!pesada)
                    verificar(controle.GpuTier <= gpuAntes && controle.CpuTier <= cpuAntes);
                houveContencao |= controle.GpuTier > 0;
                verificar(controle.GpuTier is >= 0 and <= 8 && controle.CpuTier is >= 0 and <= 4);
            }
            if (!houveContencao || controle.GpuTier != 0 || controle.CpuTier != 0)
                Console.WriteLine($"Ciclo {ciclo}: FPS {fps}, conteve {houveContencao}, GPU {controle.GpuTier}, CPU {controle.CpuTier}, quadro {controle.FrameMs}.");
            verificar(houveContencao && controle.GpuTier == 0 && controle.CpuTier == 0);
        }
        verificar(instante == 3600 && janelas == 7200);
        Console.WriteLine($"Sessão de 1 h simulada: {somaQuadros} quadros, {janelas} janelas, 60 trocas/retomadas com recuperação.");
    }
}
