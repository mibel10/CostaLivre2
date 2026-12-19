using System;
using CostaLivre;
using UnityEngine;

internal static class PressaoDesktop
{
    internal static void Testar(Action<bool> verificar)
    {
        foreach (var plataforma in new[] { RuntimePlatform.WindowsPlayer, RuntimePlatform.LinuxPlayer,
            RuntimePlatform.XboxOne, RuntimePlatform.WSAPlayerX64 })
        {
            Application.platform = plataforma;
            foreach (int pedido in new[] { -1, 0, 23, 30, 45, 60, 90, 120, 144, 240, 360, 361 })
            foreach (int divisor in new[] { 0, 1, 2, 3, 4, 5 })
            foreach (double hz in new[] { 0d, 23, 24, 50, 59.94, 60, 75, 90, 119.88, 120, 144, 240, 360,
                361, double.NaN, double.PositiveInfinity })
            {
                int alvo = divisor is >= 1 and <= 4 && hz is >= 24 and <= 360
                    ? Convert.ToInt32(hz / divisor)
                    : pedido is >= 24 and <= 360 ? pedido : 60;
                CostaPressaoDeQuadro.InvalidarRefresh();
                Application.targetFrameRate = pedido;
                QualitySettings.vSyncCount = divisor;
                Screen.Hz = hz;
                int leituras = Screen.Leituras;
                for (int i = 0; i < 4; i++)
                {
                    verificar(CostaPressaoDeQuadro.AlvoAtual() == alvo);
                    verificar(CostaPressaoDeQuadro.Atualizar(0, 1f / alvo, .02f) == 0f);
                    verificar(CostaPressaoDeQuadro.Atualizar(0, 1.4f / alvo, .02f) > 0f);
                }
                verificar(Screen.Leituras - leituras == (divisor > 0 ? 1 : 0));
            }

            CostaPressaoDeQuadro.InvalidarRefresh();
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 1;
            Time.realtimeSinceStartup = 100f;
            Screen.Hz = 120;
            verificar(CostaPressaoDeQuadro.AlvoAtual() == 120);
            Screen.Hz = 50;
            Time.realtimeSinceStartup += 1;
            verificar(CostaPressaoDeQuadro.AlvoAtual() == 120); // mesmo quadro
            ++Time.frameCount;
            verificar(CostaPressaoDeQuadro.AlvoAtual() == 50);
            QualitySettings.vSyncCount = 2;
            verificar(CostaPressaoDeQuadro.AlvoAtual() == 25); // menu muda o divisor já
            Screen.Hz = 60;
            CostaPressaoDeQuadro.InvalidarRefresh(); // retorno do foco/janela
            verificar(CostaPressaoDeQuadro.AlvoAtual() == 30);
        }

        QualitySettings.vSyncCount = 1;
        CostaPressaoDeQuadro.InvalidarRefresh();
        Screen.Hz = 60;
        int inicial = Screen.Leituras;
        CostaPressaoDeQuadro.AlvoAtual();
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int quadro = 0; quadro < 6000; ++quadro)
        {
            ++Time.frameCount;
            Time.realtimeSinceStartup += 1f / 60;
            for (int i = 0; i < 6; i++)
                CostaPressaoDeQuadro.Atualizar(0, 1f / 60, 1f / 60);
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        int leiturasNativas = Screen.Leituras - inicial;
        verificar(leiturasNativas is >= 130 and <= 135 && bytes == 0);
        QualitySettings.vSyncCount = 0;
        Application.platform = RuntimePlatform.WindowsPlayer;
        Console.WriteLine($"PC/Xbox simulados: 36.000 consultas; {leiturasNativas} leituras da tela em 100s; {bytes} B .NET.");
    }
}
