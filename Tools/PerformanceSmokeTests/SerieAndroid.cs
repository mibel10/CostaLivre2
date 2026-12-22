using System;
using CostaLivre;
using UnityEngine;
using static CostaLivre.CostaAmostraDesempenho;

internal static class SerieAndroid
{
    internal static void Testar(Action<bool> verificar)
    {
        var medidor = new CostaBenchmark();
        var graficos = new HarborGraphics();
        var jogador = new Transform();
        CostaPressaoDeQuadro.InvalidarRefresh();
        Application.platform = RuntimePlatform.Android;
        Application.targetFrameRate = 60;
        Screen.Hz = 120;

        void Passo(double t)
        {
            ++Time.frameCount;
            Time.unscaledTimeAsDouble = t;
            Time.realtimeSinceStartup = (float)t;
            medidor.Passo(true, false, graficos, jogador, 0, 0, 0, null, null, false);
        }

        long Medir(int janelas, bool emSerie)
        {
            long inicio = GC.GetAllocatedBytesForCurrentThread();
            float[] area = emSerie ? new float[Capacidade] : null;
            if (area != null) Array.Fill(area, float.NaN);
            for (int j = 0; j < janelas; ++j)
            {
                // A janela curta nunca deve incluir a cauda da anterior, nem o NaN.
                int fps = (j & 1) == 0 ? 60 : 30;
                int n = Segundos * fps;
                double origem = 86400.5 + j * 40;
                medidor.Armar(area);
                verificar(medidor.Estado == CostaBenchmark.Etapa.NaFila && !medidor.PodeExportar);
                Passo(origem - Aquecimento);
                verificar(medidor.Estado == CostaBenchmark.Etapa.Aquecendo);
                Passo(origem);
                verificar(medidor.Estado == CostaBenchmark.Etapa.Gravando);
                for (int i = 1; i <= n; ++i) Passo(origem + (double)i / fps);
                verificar(medidor.Estado == CostaBenchmark.Etapa.Resultado && medidor.PodeExportar);
                verificar(medidor.ResultadoCurto == $"{(double)fps:0.0} FPS · P99 {1000d / fps:0.0} ms · n={n}");
                if (area != null) verificar(area[n - 1] > 0 && float.IsNaN(area[Capacidade - 1]));
            }
            return GC.GetAllocatedBytesForCurrentThread() - inicio;
        }

        Medir(4, false);
        Medir(4, true);
        long avulsas = Medir(120, false);
        long serie = Medir(120, true);
        verificar(avulsas - serie >= 119L * Capacidade * sizeof(float));

        var parcial = new float[Capacidade];
        medidor.Armar(parcial);
        CostaPressaoDeQuadro.InvalidarRefresh();
        Passo(0);
        Passo(5);
        Passo(6);
        verificar(parcial[0] == 1000);
        // Se a frequência da tela muda durante o percurso a janela é inválida.
        Screen.Hz = 90;
        Passo(7);
        verificar(medidor.Estado == CostaBenchmark.Etapa.Interrompido && medidor.PodeExportar);
        medidor.Armar();
        Passo(10);
        Passo(15);
        Passo(15.5);
        verificar(parcial[0] == 1000 && medidor.Estado == CostaBenchmark.Etapa.Gravando);
        bool rejeitou = false;
        try { medidor.Armar(new float[Capacidade - 1]); }
        catch (ArgumentException) { rejeitou = true; }
        verificar(rejeitou && medidor.Estado == CostaBenchmark.Etapa.Gravando);
        medidor.Cancelar();
        verificar(medidor.Estado == CostaBenchmark.Etapa.Interrompido);
        Console.WriteLine($"CostaBenchmark: 120 janelas simuladas, 30/60 alternados: {avulsas} B avulsas → {serie} B em série (.NET, inclui resultados).");
    }
}
