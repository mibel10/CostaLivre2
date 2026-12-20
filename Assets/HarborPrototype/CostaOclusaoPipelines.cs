using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    // Reutiliza os dois passes URP autorados. A seleção fica restrita à
    // câmera principal do jogo, não às prévias, espelhos ou à câmera do Editor.
    internal sealed class CostaOclusaoPipelines
    {
        private readonly ScreenSpaceAmbientOcclusion suave, forte;
        private readonly bool suaveOriginal, forteOriginal;
        private readonly Camera principal;
        private readonly Stack<(Camera Camera, int Modo)> emRender = new(3);
        private int pedido, aplicada = -1;
        private bool assinou;

        internal CostaOclusaoPipelines(UniversalRenderPipelineAsset pipeline, Camera principal)
        {
            this.principal = principal;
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
            if (Suportada)
            {
                Ativar(0);
                RenderPipelineManager.beginCameraRendering += IniciarCamera;
                RenderPipelineManager.endCameraRendering += TerminarCamera;
                assinou = true;
            }
        }

        internal bool Suportada => principal != null && suave != null && forte != null;

        internal static bool CameraValida(Camera renderizada, Camera principal)
        {
            if (!renderizada || !ReferenceEquals(renderizada, principal) ||
                renderizada.cameraType != CameraType.Game || renderizada.targetTexture != null || renderizada.stereoEnabled)
                return false;
            var viewport = renderizada.rect;
            // URP Forward usa um RT de SSAO compartilhado. Em qualquer viewport
            // parcial, evite bordas amostrando o outro jogador. Fica o contato local.
            return viewport.x == 0 && viewport.y == 0 && viewport.width == 1 && viewport.height == 1 &&
                (!renderizada.TryGetComponent(out UniversalAdditionalCameraData dados) || dados.renderType == CameraRenderType.Base);
        }

        internal void Aplicar(int modo) => pedido = modo;

        private void IniciarCamera(ScriptableRenderContext _, Camera camera)
        {
            if (pedido == 0 && emRender.Count == 0) return;
            emRender.Push((camera, aplicada));
            Ativar(pedido != 0 && CameraValida(camera, principal) ? pedido : 0);
        }

        private void TerminarCamera(ScriptableRenderContext _, Camera camera)
        {
            // A câmera de reflexão pode renderizar dentro da câmera do jogo.
            // Restaurar o estado pai evita tanto AO em prévia quanto vazamento da prévia.
            if (emRender.Count == 0 || !ReferenceEquals(emRender.Peek().Camera, camera)) return;
            Ativar(emRender.Pop().Modo);
        }

        private void Ativar(int modo)
        {
            if (aplicada == modo) return;
            suave.SetActive(modo == 1);
            forte.SetActive(modo == 2);
            aplicada = modo;
        }

        internal void Restaurar()
        {
            if (!assinou) return;
            RenderPipelineManager.beginCameraRendering -= IniciarCamera;
            RenderPipelineManager.endCameraRendering -= TerminarCamera;
            suave.SetActive(suaveOriginal);
            forte.SetActive(forteOriginal);
            emRender.Clear();
            aplicada = -1;
            assinou = false;
        }
    }
}
