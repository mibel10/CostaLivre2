using System;
using CostaLivre;
using UnityEngine;

// Exercita o código de produção com modo de tela e relógio controlados.
// Não representa medição de FPS de um aparelho.
internal static class PressaoMobile
{
    internal static void Testar(Action<bool> verificar)
    {
        Application.platform = RuntimePlatform.Android;
        Application.targetFrameRate = 60;
        Screen.Hz = 90;
        float atual = 0, anterior = 0;
        const float dt = 1f / 45;
        for (int i = 0; i < 450; ++i)
        {
            ++Time.frameCount;
            anterior = CostaPressaoDeQuadro.Calcular(anterior, dt, dt, 60);
            atual = CostaPressaoDeQuadro.Atualizar(atual, dt, dt);
            verificar(CostaPressaoDeQuadro.AlvoAndroid(60) == 45);
            verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) == 0f);
        }
        verificar(anterior == 1f && atual == 0f && Screen.Leituras == 450);
        // A troca do limite dentro do quadro não relê a tela nem usa o pedido antigo.
        verificar(CostaPressaoDeQuadro.AlvoAndroid(30) == 30);
        verificar(CostaPressaoDeQuadro.AlvoAndroid(90) == 90 && Screen.Leituras == 450);
        verificar(CostaPressaoDeQuadro.AlvoAndroid(60) == 45 && Screen.Leituras == 450);

        foreach (var (hz, pedido, real) in new[] {
            (60d,45,30), (120d,90,60), (144d,60,48), (70d,30,23), (60.01d,60,60),
            (59.94d,60,60), (90d,-1,30), (double.NaN,60,60), (0d,45,45) })
        {
            ++Time.frameCount;
            Screen.Hz = hz;
            Application.targetFrameRate = pedido;
            verificar(CostaPressaoDeQuadro.AlvoAndroid(pedido) == real);
            verificar(CostaPressaoDeQuadro.Atualizar(0, 1f / real, dt) == 0f);
            verificar(CostaPressaoDeQuadro.Atualizar(0, 1.4f / real, dt) > 0f);
            verificar(CostaPressaoDeQuadro.Atualizar(.75f, 1f / real, dt) < .75f);
        }
        Screen.Hz = 90;
        Application.targetFrameRate = 60;
        int inicio = Screen.Leituras;
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 30000; ++i)
        {
            ++Time.frameCount;
            for (int j = 0; j < 5; ++j)
                atual = CostaPressaoDeQuadro.Atualizar(atual, dt, dt);
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        verificar(atual == 0 && bytes == 0 && Screen.Leituras - inicio == 30000);

        Application.platform = RuntimePlatform.WindowsPlayer;
        Application.targetFrameRate = -1;
        verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) > 0);
        QualitySettings.vSyncCount = 2;
        Time.realtimeSinceStartup = 1;
        verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) == 0);
        Screen.Hz = 120;
        Time.realtimeSinceStartup = 2;
        verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) > 0);
        Console.WriteLine($"Cadência Android simulada: 90 Hz / limite 60, pressão {anterior} → {atual}; 150.000 consultas, 30.000 leituras de tela, {bytes} B .NET.");
    }
}

namespace UnityEngine
{
    internal enum RuntimePlatform { Android, WindowsPlayer }
    internal static class Time
    {
        internal static int frameCount;
        internal static float realtimeSinceStartup;
    }
    internal static class Application
    {
        internal static int targetFrameRate;
        internal static RuntimePlatform platform;
        internal static bool isMobilePlatform => platform == RuntimePlatform.Android;
    }
    internal static class QualitySettings { internal static int vSyncCount; }
    internal static class Screen
    {
        internal static double Hz;
        internal static int Leituras;
        internal readonly struct Resolucao
        {
            internal Resolucao refreshRateRatio => this;
            internal double value => Hz;
        }
        internal static Resolucao currentResolution { get { Leituras++; return default; } }
    }
    internal static class Mathf
    {
        internal static int RoundToInt(float n) => (int)MathF.Round(n);
        internal static float Clamp(float x, float a, float b) => Math.Clamp(x, a, b);
        internal static float MoveTowards(float atual, float alvo, float passo) =>
            Math.Abs(alvo - atual) <= passo ? alvo : atual + MathF.Sign(alvo - atual) * passo;
    }
}
