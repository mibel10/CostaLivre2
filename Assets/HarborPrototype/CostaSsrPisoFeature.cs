using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    public sealed class CostaSsrPisoFeature : ScriptableRendererFeature
    {
        private PisoPass piso;
        internal static Camera CameraDoPiso;
        internal static readonly int Pronto = Shader.PropertyToID("_CostaSSRPronto");
        internal static readonly int Grade = Shader.PropertyToID("_CostaSSRMeiaGrade");

        internal static bool Disponivel => CostaPacoteHd.Plataforma &&
            SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
            SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Render) &&
            SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Sample) &&
            SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Linear) &&
            GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>()?.enableRenderCompatibilityMode != true;

        public override void Create() => piso = new PisoPass();

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            var camera = renderingData.cameraData.camera;
            if (piso == null || CameraDoPiso == null || camera != CameraDoPiso ||
                renderingData.cameraData.renderType != CameraRenderType.Base) return;
            renderer.EnqueuePass(piso);
        }

        private sealed class PisoPass : ScriptableRenderPass
        {
            private static readonly int Reflexo = Shader.PropertyToID("_CostaSSRMeia");
            private static readonly ShaderTagId Tag = new("CostaSsrPiso");
            private sealed class Dados
            {
                internal RendererListHandle Solos;
                internal Vector4 GradeDaVista;
            }

            internal PisoPass()
            {
                // Depois do depth/opaque da URP, antes do primeiro decalque
                // transparente que vai consumir a textura desta câmera.
                renderPassEvent = RenderPassEvent.BeforeRenderingTransparents - 1;
                ConfigureInput(ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth);
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var recursos = frameData.Get<UniversalResourceData>();
                var camera = frameData.Get<UniversalCameraData>();
                if (camera.camera != CameraDoPiso || !recursos.cameraDepthTexture.IsValid() ||
                    !recursos.cameraOpaqueTexture.IsValid()) return;
                var origem = camera.cameraTargetDescriptor;
                if (origem.width < 2 || origem.height < 2 || origem.dimension != TextureDimension.Tex2D) return;
                var tex = new TextureDesc((origem.width + 1) / 2, (origem.height + 1) / 2)
                {
                    name = "Costa SSR de asfalto e poças (meia resolução)",
                    colorFormat = GraphicsFormat.R16G16B16A16_SFloat,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    clearBuffer = true,
                    clearColor = Color.clear
                };
                TextureHandle destino = graph.CreateTexture(tex);
                var infos = frameData.Get<UniversalRenderingData>();
                var light = frameData.Get<UniversalLightData>();
                var desenho = RenderingUtils.CreateDrawingSettings(Tag, infos, camera, light, SortingCriteria.CommonTransparent);
                var filtro = new FilteringSettings(RenderQueueRange.transparent);
                using var builder = graph.AddRasterRenderPass<Dados>("Costa SSR do piso", out var dados);
                // Só os dois shaders que declaram este LightMode são redesenhados.
                dados.Solos = graph.CreateRendererList(new RendererListParams(infos.cullResults, desenho, filtro));
                dados.GradeDaVista = new Vector4(1f / tex.width, 1f / tex.height, 0f, 0f);
                builder.UseRendererList(dados.Solos);
                builder.UseTexture(recursos.cameraDepthTexture);
                builder.UseTexture(recursos.cameraOpaqueTexture);
                builder.SetRenderAttachment(destino, 0, AccessFlags.Write);
                builder.SetGlobalTextureAfterPass(destino, Reflexo);
                builder.AllowGlobalStateModification(true);
                // O side-effect deve ocorrer mesmo se a lista estiver vazia: a
                // textura foi zerada, não há histórico a vazar entre quadros.
                builder.AllowPassCulling(false);
                builder.SetRenderFunc(static (Dados info, RasterGraphContext ctx) =>
                {
                    ctx.cmd.SetGlobalVector(Grade, info.GradeDaVista);
                    ctx.cmd.DrawRendererList(info.Solos);
                    ctx.cmd.SetGlobalFloat(Pronto, 1f);
                });
            }
        }
    }
}
