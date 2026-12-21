using UnityEngine;

namespace CostaLivre
{
    // Adapta a carga da cidade ao orçamento escolhido, não ao FPS nominal de PC.
    internal static class CostaPressaoDeQuadro
    {
        private static double validadeDoRefresh = double.NegativeInfinity;
        private static double refreshMedido;
        private static int quadroDoRefresh;
        private static bool refreshValido;

        // Trânsito, pedestres, render e benchmark compartilham a mesma cadência.
        // Mudanças de modo são observadas em até 250 ms; consultar a tela uma
        // vez por frame era desnecessário. Foco/pausa e limite invalidam na hora.
        private const double ValidadeAndroid = .25;
        private static int quadroAndroid = -1, pedidoAndroid, alvoAndroid;
        private static double hzAndroid, expiraAndroid = double.NegativeInfinity;

        internal static int AlvoAndroid(int pedido)
        {
            int quadro = Time.frameCount;
            if (quadro != quadroAndroid || alvoAndroid == 0)
            {
                quadroAndroid = quadro;
                double agora = Time.realtimeSinceStartupAsDouble;
                if (agora >= expiraAndroid || pedido != pedidoAndroid)
                {
                    double hz = Screen.currentResolution.refreshRateRatio.value;
                    expiraAndroid = agora + ValidadeAndroid;
                    if (hz != hzAndroid)
                    {
                        hzAndroid = hz;
                        alvoAndroid = 0;
                    }
                }
            }
            if (alvoAndroid != 0 && pedido == pedidoAndroid)
                return alvoAndroid;
            pedidoAndroid = pedido;
            alvoAndroid = CostaCadenciaMobile.Efetiva(pedido, hzAndroid);
            return alvoAndroid;
        }

        internal static void InvalidarRefresh()
        {
            refreshValido = false;
            validadeDoRefresh = double.NegativeInfinity;
            expiraAndroid = double.NegativeInfinity;
            alvoAndroid = 0;
        }

        internal static int AlvoAtual()
        {
            int pedido = Application.targetFrameRate;
            if (Application.platform == RuntimePlatform.Android)
                return AlvoAndroid(pedido);
            int vsync = !Application.isMobilePlatform ? QualitySettings.vSyncCount : 0;
            if (vsync > 0)
            {
                int quadro = Time.frameCount;
                if (!refreshValido || quadro != quadroDoRefresh)
                {
                    quadroDoRefresh = quadro;
                    double agora = Time.realtimeSinceStartupAsDouble;
                    if (!refreshValido || agora >= validadeDoRefresh)
                    {
                        refreshMedido = Screen.currentResolution.refreshRateRatio.value;
                        validadeDoRefresh = agora + .75;
                        refreshValido = true;
                    }
                }
            }
            return AlvoNaoAndroid(pedido, vsync, refreshMedido);
        }

        // Com VSync, o divisor é que comanda o monitor no standalone. Sem
        // limite conhecido, 60 é orçamento de trabalho, não FPS medido.
        internal static int AlvoNaoAndroid(int pedido, int vsync, double hz)
        {
            int sincronizado = FrequenciaVSync(vsync, hz);
            return sincronizado > 0 ? sincronizado : pedido is >= 24 and <= 360 ? pedido : 60;
        }

        internal static int FrequenciaVSync(int divisor, double hz) =>
            divisor is >= 1 and <= 4 && hz is >= 24d and <= 360d ?
                Mathf.RoundToInt((float)(hz / divisor)) : 0;

        internal static float Atualizar(float pressao, float frameSeconds, float dt) =>
            Calcular(pressao, frameSeconds, dt, AlvoAtual());

        internal static float Calcular(float pressao, float frameSeconds, float dt, int fps)
        {
            float orcamento = 1f / fps;
            bool sobrecarga = frameSeconds > orcamento * (pressao > .5f ? 1.15f : 1.30f);
            return Mathf.MoveTowards(pressao, sobrecarga ? 1f : 0f,
                Mathf.Clamp(dt, 0f, .1f) * (sobrecarga ? .4f : .24f));
        }
    }
}
