using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    // Duas qualidades autoradas no renderer desktop, sem reflexão ou campos
    // internos da URP. Mantém só um passe ativo e volta ao estado do editor.
    internal sealed class CostaOclusaoPipelines
    {
        private readonly ScreenSpaceAmbientOcclusion suave, forte;
        private readonly bool suaveOriginal, forteOriginal;
        private int aplicada = -1;

        internal CostaOclusaoPipelines(UniversalRenderPipelineAsset pipeline)
        {
            if (pipeline == null) return;
            foreach (var dados in pipeline.rendererDataList)
            {
                if (dados == null) continue;
                foreach (var feature in dados.rendererFeatures)
                {
                    if (feature is not ScreenSpaceAmbientOcclusion ao) continue;
                    if (ao.name == "ScreenSpaceAmbientOcclusion") suave = ao;
                    else if (ao.name == "Costa SSAO Forte") forte = ao;
                }
            }
            suaveOriginal = suave != null && suave.isActive;
            forteOriginal = forte != null && forte.isActive;
        }

        internal bool Suportada => suave != null && forte != null;

        internal void Aplicar(int modo)
        {
            if (!Suportada || aplicada == modo) return;
            suave.SetActive(modo == 1);
            forte.SetActive(modo == 2);
            aplicada = modo;
        }

        internal void Restaurar()
        {
            if (aplicada < 0) return;
            if (suave != null) suave.SetActive(suaveOriginal);
            if (forte != null) forte.SetActive(forteOriginal);
            aplicada = -1;
        }
    }
}
