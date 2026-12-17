using UnityEngine;

namespace CostaLivre
{
    // Adapta a carga da cidade ao orçamento escolhido, não ao FPS nominal de PC.
    internal static class CostaPressaoDeQuadro
    {
        private static float validadeDoRefresh;
        private static float refreshMedido;

        // Trânsito, pedestres, render e benchmark compartilham a mesma cadência.
        // O modo da tela pode mudar em execução; leia no máximo uma vez por quadro.
        private static int quadroAndroid = -1, pedidoAndroid, alvoAndroid;
        private static double hzAndroid;

        internal static int AlvoAndroid(int pedido)
        {
            int quadro = Time.frameCount;
            if (quadro != quadroAndroid || alvoAndroid == 0)
            {
                double hz = Screen.currentResolution.refreshRateRatio.value;
                quadroAndroid = quadro;
                // O SO pode trocar de modo em qualquer quadro, mas o divisor
                // só depende da frequência exata e do limite solicitado.
                if (hz != hzAndroid)
                {
                    hzAndroid = hz;
                    alvoAndroid = 0;
                }
            }
            if (alvoAndroid != 0 && pedido == pedidoAndroid)
                return alvoAndroid;
            pedidoAndroid = pedido;
            alvoAndroid = CostaCadenciaMobile.Efetiva(pedido, hzAndroid);
            return alvoAndroid;
        }

        internal static float Atualizar(float pressao, float frameSeconds, float dt)
        {
            int fps = Application.targetFrameRate;
            if (Application.platform == RuntimePlatform.Android)
                return Calcular(pressao, frameSeconds, dt, AlvoAndroid(fps));
            if (!Application.isMobilePlatform && QualitySettings.vSyncCount > 0)
            {
                float agora = Time.realtimeSinceStartup;
                if (agora >= validadeDoRefresh)
                {
                    refreshMedido = (float)Screen.currentResolution.refreshRateRatio.value;
                    validadeDoRefresh = agora + .75f;
                }
                if (refreshMedido >= 24f && refreshMedido <= 360f)
                    fps = Mathf.RoundToInt(refreshMedido / QualitySettings.vSyncCount);
            }
            return Calcular(pressao, frameSeconds, dt, fps >= 24 && fps <= 360 ? fps : 60);
        }

        internal static float Calcular(float pressao, float frameSeconds, float dt, int fps)
        {
            float orcamento = 1f / fps;
            bool sobrecarga = frameSeconds > orcamento * (pressao > .5f ? 1.15f : 1.30f);
            return Mathf.MoveTowards(pressao, sobrecarga ? 1f : 0f,
                Mathf.Clamp(dt, 0f, .1f) * (sobrecarga ? .4f : .24f));
        }
    }
}
