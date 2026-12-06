using UnityEngine;

namespace CostaLivre
{
    // Adapta a carga da cidade ao orçamento escolhido, não ao FPS nominal de PC.
    internal static class CostaPressaoDeQuadro
    {
        private static float validadeDoRefresh;
        private static float refreshMedido;

        internal static float Atualizar(float pressao, float frameSeconds, float dt)
        {
            int fps = Application.targetFrameRate;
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
            return Calcular(pressao, frameSeconds, dt, fps);
        }

        internal static float Calcular(float pressao, float frameSeconds, float dt, int fps)
        {
            float orcamento = 1f / (fps >= 24 && fps <= 360 ? fps : 60);
            bool sobrecarga = frameSeconds > orcamento * (pressao > .5f ? 1.15f : 1.30f);
            return Mathf.MoveTowards(pressao, sobrecarga ? 1f : 0f,
                Mathf.Clamp(dt, 0f, .1f) * (sobrecarga ? .4f : .24f));
        }
    }
}
