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
            Time.realtimeSinceStartup += dt;
            anterior = CostaPressaoDeQuadro.Calcular(anterior, dt, dt, 60);
            atual = CostaPressaoDeQuadro.Atualizar(atual, dt, dt);
            verificar(CostaPressaoDeQuadro.AlvoAndroid(60) == 45);
            verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) == 0f);
        }
        int leituras = Screen.Leituras;
        verificar(anterior == 1f && atual == 0f && leituras >= 35 && leituras <= 45);
        // A troca do limite dentro do quadro não relê a tela nem usa o pedido antigo.
        verificar(CostaPressaoDeQuadro.AlvoAndroid(30) == 30);
        verificar(CostaPressaoDeQuadro.AlvoAndroid(90) == 90 && Screen.Leituras == leituras);
        verificar(CostaPressaoDeQuadro.AlvoAndroid(60) == 45 && Screen.Leituras == leituras);

        foreach (var (hz, pedido, real) in new[] {
            (60d,45,30), (120d,90,60), (144d,60,48), (70d,30,23), (60.01d,60,60),
            (59.94d,60,60), (90d,-1,30), (double.NaN,60,60), (0d,45,45) })
        {
            ++Time.frameCount;
            Time.realtimeSinceStartup += .3f;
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
        int leiturasLaco = Screen.Leituras - inicio;
        verificar(atual == 0 && bytes == 0 && leiturasLaco <= 1);

        // A tela só muda no quadro seguinte; o limite pode mudar já neste.
        // O corte em 60,05 Hz precisa da taxa exata, não da taxa arredondada.
        inicio = Screen.Leituras;
        Time.frameCount = int.MaxValue;
        foreach (double hz in new[] { 60d, 60.049d, 60.051d, 60.051d, 90d, 120d, 59.94d,
            0d, double.NaN, double.NaN, double.NegativeInfinity, 144d })
        {
            Time.frameCount = unchecked(Time.frameCount + 1);
            Time.realtimeSinceStartup += .3f;
            Screen.Hz = hz;
            verificar(CostaPressaoDeQuadro.AlvoAndroid(60) == CostaCadenciaMobile.Efetiva(60, hz));
            Screen.Hz = 240;
            foreach (int pedido in new[] { 60, 30, 0, -1, 45, 90, 120, 60 })
                verificar(CostaPressaoDeQuadro.AlvoAndroid(pedido) == CostaCadenciaMobile.Efetiva(pedido, hz));
        }
        verificar(Screen.Leituras - inicio == 12);

        CostaPressaoDeQuadro.InvalidarRefresh();
        Application.platform = RuntimePlatform.WindowsPlayer;
        Screen.Hz = 90;
        Application.targetFrameRate = -1;
        verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) > 0);
        QualitySettings.vSyncCount = 2;
        Time.realtimeSinceStartup += 1f;
        verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) == 0);
        Screen.Hz = 120;
        Time.realtimeSinceStartup += 1f;
        ++Time.frameCount;
        verificar(CostaPressaoDeQuadro.Atualizar(0, dt, dt) > 0);
        Console.WriteLine($"Cadência Android simulada: 90 Hz / limite 60, pressão {anterior} → {atual}; 150.000 consultas, {leiturasLaco} leituras de tela no laço, {bytes} B .NET.");
    }
}
