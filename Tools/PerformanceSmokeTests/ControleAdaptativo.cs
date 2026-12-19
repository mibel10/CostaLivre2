using System;
using CostaLivre;

internal static class ControleAdaptativo
{
    internal static void Testar(Action<bool> verificar)
    {
        var anel = new float[128];
        var controle = new CostaAdaptiveBudget();

        // Usa o mesmo intervalo mínimo e a mesma ordem do controlador em jogo.
        (int primeira, int mudancas, int leituras) Rodar(int fps, bool atualizado, bool memoria)
        {
            controle.Reset();
            int cursor = 0, novos = 0, primeira = 0, mudancas = 0, leituras = 0;
            float proxima = 0f;
            for (int i = 1; i <= 30 * fps; ++i)
            {
                float agora = (float)i / fps;
                anel[cursor] = 1000f / fps;
                cursor = (cursor + 1) & 127;
                novos++;
                bool pronto = atualizado ? CostaAdaptiveBudget.JanelaPronta(anel, cursor, novos, agora, proxima)
                    : agora >= proxima && novos >= 12;
                if (!pronto) continue;
                ++leituras;
                double custo = CostaAdaptiveBudget.CustoDaJanela(anel, cursor, novos, 60, out double fracao);
                novos = 0;
                proxima = agora + .55f;
                if (!controle.Sample(agora, 60, custo, 0, 0, memoria, fracao)) continue;
                if (mudancas++ == 0) primeira = i;
            }
            return (primeira, mudancas, leituras);
        }

        foreach (int fps in new[] { 1, 2, 3, 4, 5 })
        foreach (bool memoria in new[] { false, true })
        {
            var antes = Rodar(fps, false, memoria);
            var depois = Rodar(fps, true, memoria);
            verificar(antes.mudancas == 0 && depois.mudancas > 0 && depois.mudancas <= 9);
            verificar(depois.primeira >= 12 + 2 * 2 && depois.primeira <= 12 + 4 * fps);
            verificar(!memoria || controle.CpuTier > 0);
            if (fps == 5 && !memoria)
                Console.WriteLine($"Controle adaptativo a 5 FPS simulados: {antes.mudancas} → {depois.mudancas} respostas em 30 s; primeira no quadro {depois.primeira}.");
        }
        foreach (int fps in new[] { 7, 10, 15, 20, 24, 30, 45, 60, 90, 120, 144, 240 })
            verificar(Rodar(fps, false, false) == Rodar(fps, true, false));

        // Uma pausa ou um pico isolado não antecipa a amostragem.
        Array.Fill(anel, 16f);
        anel[^1] = 1400f;
        verificar(!CostaAdaptiveBudget.JanelaPronta(anel, 1, 5, 100f, 99f));
        anel[0] = 230f;
        verificar(!CostaAdaptiveBudget.JanelaPronta(anel, 1, 5, 100f, 0f));
        verificar(!CostaAdaptiveBudget.JanelaPronta(anel, 1, 5, 100f, 99.7f));
        verificar(CostaAdaptiveBudget.JanelaPronta(anel, 1, 5, 100f, 99f));
        verificar(!CostaAdaptiveBudget.JanelaPronta(anel, 1, 1, 100f, 99f));
        verificar(!CostaAdaptiveBudget.JanelaPronta(anel, 1, 12, 100f, 100.1f));
        verificar(CostaAdaptiveBudget.JanelaPronta(anel, 1, 12, 100f, 100f));

        // Dois quadros de 1,1 s por janela: a pressão deve acumular mesmo
        // que as janelas fiquem mais distantes que o limite de uma pausa.
        controle.Reset();
        verificar(!controle.Sample(2.2, 60, 1100, 0, 0, false, jogandoSemPausa: true));
        verificar(!controle.Sample(4.4, 60, 1100, 0, 0, false, jogandoSemPausa: true));
        verificar(controle.Sample(6.6, 60, 1100, 0, 0, false, jogandoSemPausa: true) && controle.GpuTier == 1);
        controle.Reset();
        verificar(!controle.Sample(2.2, 60, 1100, 0, 0, false, jogandoSemPausa: true));
        verificar(!controle.Sample(4.4, 60, 1100, 0, 0, false, jogandoSemPausa: true));
        controle.InterromperJanela();
        verificar(!controle.Sample(10.6, 60, 1100, 0, 0, false, jogandoSemPausa: true) && controle.GpuTier == 0);

        controle.Reset();
        verificar(!controle.Sample(.55, 60, 35, 8, 24, false, .8));
        verificar(controle.Bottleneck == CostaAdaptiveBudget.Pressure.Gpu);
        verificar(!controle.Sample(1.1, 60, 35, 0, 24, false, .8));
        verificar(controle.Bottleneck == CostaAdaptiveBudget.Pressure.Unknown && controle.GpuTier == 0);
        verificar(controle.Sample(1.65, 60, 35, 8, 0, false, .8));
        verificar(controle.Bottleneck == CostaAdaptiveBudget.Pressure.Unknown && controle.GpuTier == 1);

        long inicio = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1000; i++) Rodar(5, true, false);
        verificar(GC.GetAllocatedBytesForCurrentThread() == inicio);
    }
}
