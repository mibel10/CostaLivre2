using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static CostaLivre.CostaOpticaPerfil;

namespace CostaLivre
{
    // Uma cópia opaca e um depth, compartilhados pelos quatro efeitos. Sem
    // RendererFeature global, alteração de asset, câmera extra ou buffer fixo.
    internal sealed class CostaOpticaTela
    {
        private static readonly int Perfil = Shader.PropertyToID("_CostaOpticaTela");
        private static readonly int Vista = Shader.PropertyToID("_CostaOpticaVista");
        private Camera camera;
        private Efeitos atual;
        internal bool AguaAtiva => (atual & Efeitos.Agua) != 0;
        internal bool MiragemAtiva => (atual & Efeitos.Calor) != 0;

        internal void Atualizar(Camera principal, bool jogo, int preset, int pressao,
            float umidade, bool comVidro, bool calor, bool pedirSsr = false)
        {
            // Estes reflexos nunca eram escolhidos fora do desktop. Rejeite
            // antes de consultar RAM/VRAM, câmera e vizinhança a cada quadro.
            // Liberar restaura as entradas compartilhadas se o perfil mudou.
            if (!jogo || !AceitaPerfil(preset, pressao) || Application.isMobilePlatform ||
                CostaHudLayout.Atual != CostaHudLayout.Plataforma.Padrao || principal == null ||
                !AceitaMemoria(SystemInfo.systemMemorySize) ||
                !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset) ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !AceitaVideo(SystemInfo.graphicsShaderLevel, SystemInfo.graphicsMemorySize) ||
                principal.orthographic || principal.stereoEnabled || principal.targetTexture != null ||
                !(principal.rect == new Rect(0, 0, 1, 1)))
            {
                Liberar();
                return;
            }

            Vector3 olho = principal.transform.position;
            Efeitos perfil = Escolher(preset, pressao, CostaProxima(olho.x, olho.y, olho.z),
                pedirSsr && AceitaSsr(preset, pressao, umidade) && CostaSsrPisoFeature.Disponivel &&
                PocaProxima(olho.x, olho.y, olho.z),
                comVidro, calor);
            if (perfil == Efeitos.Nenhum)
            {
                Liberar();
                return;
            }
            if (camera != principal)
            {
                Liberar();
                camera = principal;
                CostaEntradasDaCamera.Definir(camera, CostaEntradasDaCamera.Fonte.Reflexos, true, true);
                RenderPipelineManager.beginCameraRendering += IniciarCamera;
                RenderPipelineManager.endCameraRendering += EncerrarCamera;
            }
            atual = perfil;
            if ((atual & Efeitos.Pocas) != 0)
                CostaSsrPisoFeature.CameraDoPiso = camera;
            else if (CostaSsrPisoFeature.CameraDoPiso == camera)
                CostaSsrPisoFeature.CameraDoPiso = null;
        }

        private void IniciarCamera(ScriptableRenderContext contexto, Camera exibida)
        {
            Shader.SetGlobalFloat(CostaSsrPisoFeature.Pronto,0f);
            // Espelhos, probes, mini-mapa e prévias jamais amostram o buffer
            // opaco da câmera principal (nem o do quadro anterior).
            if (exibida != camera || exibida.cameraType != CameraType.Game)
            {
                Shader.SetGlobalVector(Perfil, Vector4.zero);
                return;
            }
            var p = exibida.transform.position;
            Shader.SetGlobalVector(Vista, new Vector4(p.x, p.y, p.z, 1));
            Shader.SetGlobalVector(Perfil, new Vector4(
                (atual & Efeitos.Pocas) != 0 ? 1 : 0, (atual & Efeitos.Vidros) != 0 ? 1 : 0,
                MiragemAtiva ? 1 : 0, AguaAtiva ? 1 : 0));
        }

        private void EncerrarCamera(ScriptableRenderContext contexto, Camera exibida)
        {
            if (exibida != camera) return;
            Shader.SetGlobalVector(Perfil, Vector4.zero);
            Shader.SetGlobalFloat(CostaSsrPisoFeature.Pronto,0f);
        }

        internal void Liberar()
        {
            if (ReferenceEquals(camera, null)) return;
            RenderPipelineManager.beginCameraRendering -= IniciarCamera;
            RenderPipelineManager.endCameraRendering -= EncerrarCamera;
            CostaEntradasDaCamera.Definir(camera, CostaEntradasDaCamera.Fonte.Reflexos, false, false);
            Shader.SetGlobalVector(Perfil, Vector4.zero);
            Shader.SetGlobalFloat(CostaSsrPisoFeature.Pronto,0f);
            if (CostaSsrPisoFeature.CameraDoPiso == camera) CostaSsrPisoFeature.CameraDoPiso = null;
            atual = Efeitos.Nenhum;
            camera = null;
        }
    }
}
