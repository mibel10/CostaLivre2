using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    // Derivar a feature nativa também mantém os seus recursos e keywords
    // reconhecidas pelo coletor de variantes da URP 17.3.
    public sealed class CostaOclusaoPrincipal : ScreenSpaceAmbientOcclusion
    {
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData dados)
        {
            Camera camera = dados.cameraData.camera;
            // Aventura solo e tela dividida desenham na tela. Minimap,
            // espelho ou captura não precisam de uma segunda etapa de AO.
            if (camera != null && camera.cameraType == CameraType.Game && camera.targetTexture == null)
                base.AddRenderPasses(renderer, ref dados);
        }
    }
}
