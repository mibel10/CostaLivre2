using System;
using CostaLivre;
using static CostaLivre.CostaAmostraDesempenho;

internal static class Trajeto
{
    internal static void Testar(Action<bool> verificar)
    {
        // O início absoluto longo denuncia perda de precisão de um relógio float.
        const double origem = 86400.5;
        var relogio = new Relogio();
        foreach (int alvo in new[] { 30, 40, 45, 60, 90, 120, 144, 240 })
        {
            relogio.Iniciar(origem);
            int n = 30 * alvo;
            var trecho = new Intervalo[Segundos];
            var total = new Intervalo();
            for (int i = 0; i < n; ++i)
            {
                verificar(!relogio.Terminou);
                verificar(relogio.Avancar(origem + (i + 1d) / alvo, out int t, out float ms));
                verificar(t == i / alvo && Math.Abs(ms - 1000d / alvo) < .00001);
                trecho[t].Somar(ms, alvo);
                total.Somar(ms, alvo);
            }
            verificar(relogio.Terminou && relogio.TempoMs == 30000d);
            verificar(!relogio.Avancar(origem + 31, out _, out _) && total.amostras == n);
            verificar(total.dobroDoOrcamento == 0 && total.acima50ms == 0 && total.acima100ms == 0);
            foreach (var m in trecho)
                verificar(m.amostras == alvo && Math.Abs(m.tempoMs - 1000) < .001);
        }

        relogio.Iniciar(origem);
        foreach (double invalido in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity, origem - 1, origem })
            verificar(!relogio.Avancar(invalido, out _, out _) && relogio.TempoMs == 0);
        verificar(relogio.Avancar(origem + 2.5, out int primeiro, out float pico) && primeiro == 0 && pico == 2500);
        verificar(relogio.Avancar(origem + 3, out int depois, out float seguinte) && depois == 2 && seguinte == 500);
        foreach (int inicioDaTrava in new[] { 7, 28 })
        {
            relogio.Iniciar(origem);
            for (int i = 1; i <= inicioDaTrava * 60; i++)
                verificar(relogio.Avancar(origem + i / 60d, out _, out _));
            double fim = inicioDaTrava + 2d;
            verificar(relogio.Avancar(origem + fim, out int trechoDaTrava, out float atraso)
                && trechoDaTrava == inicioDaTrava && atraso == 2000f && relogio.TempoMs == fim * 1000d);
            if (inicioDaTrava == 28)
                verificar(relogio.Terminou && !relogio.Avancar(origem + fim + 1d, out _, out _));
            else
                verificar(relogio.Avancar(origem + fim + 1d / 60, out int retomou, out _)
                    && retomou == inicioDaTrava + 2);
        }
        var picos = new Intervalo();
        foreach (float ms in new[] { 16f, 33f, 2000f / 60f, 50f, 99f, 100f, pico })
            picos.Somar(ms, 60);
        verificar(picos.amostras == 7 && picos.picoMs == pico && picos.dobroDoOrcamento == 5);
        verificar(picos.acima50ms == 4 && picos.acima100ms == 2);
        long inicio = GC.GetAllocatedBytesForCurrentThread();
        relogio.Iniciar(origem);
        var fluxo = new Intervalo();
        for (int i = 1; i <= 30000; ++i)
            if (relogio.Avancar(origem + i * .001d, out _, out float ms)) fluxo.Somar(ms, 60);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
        verificar(fluxo.amostras == 30000 && relogio.Terminou && bytes == 0);
        Console.WriteLine($"Medição: 8 cadências, picos e relógio inválido. Acumulador: {bytes} B em 30.000 passos.");
    }
}
