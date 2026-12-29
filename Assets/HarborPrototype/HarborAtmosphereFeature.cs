using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    public sealed class HarborAtmosphereFeature : ScriptableRendererFeature
    {
        [SerializeField] private Shader atmosphereShader;
        [SerializeField] private bool highQuality;
        internal static bool Enabled = true;
        internal static bool Reduced;
        internal static bool? Refined;
        internal static bool MeterPaused;
        private static int cutCamera, cutFrame = -1, motionCamera, motionFrame = -1;
        private static float motionStrength;

        private static readonly int GodRayWeightId = Shader.PropertyToID("_CostaGodRayWeight");
        private static readonly int ConeDensityId = Shader.PropertyToID("_CostaConeDensity");
        private static readonly int CinemaAoId = Shader.PropertyToID("_CostaCinemaAo");
        private static CostaVolumetriaAtmosferica volumetria;

        // Ideia 8 (PC/Xbox): publica pesos volumétricos de raios solares e cones noturnos.
        internal static void AtualizarVolumetria(float horaDoDia, float chuva, float neblina, bool altaQualidade)
        {
            bool permitir = altaQualidade && Enabled && !Reduced;
            volumetria.Atualizar(horaDoDia, chuva, neblina, permitir);
            Shader.SetGlobalFloat(GodRayWeightId, volumetria.IntensidadeRaiosSol);
            Shader.SetGlobalFloat(ConeDensityId, volumetria.DensidadeConesNoturnos);
        }

        // Micro-AO de contato reaproveitando o loop de profundidade existente (zero taps extras).
        internal static void AtualizarOclusaoCinematografica(float peso)
        {
            float efetivo = Enabled && !Reduced ? Mathf.Clamp01(peso) : 0f;
            Shader.SetGlobalFloat(CinemaAoId, efetivo);
        }

        internal static void ResetCameraHistory(Camera camera)
        {
            if (camera == null) return;
            cutCamera = camera.GetInstanceID();
            cutFrame = Time.frameCount;
        }

        internal static void SetObjectBlur(Camera camera, float strength)
        {
            if (camera == null) return;
            motionCamera = camera.GetInstanceID();
            motionFrame = Time.frameCount;
            motionStrength = Mathf.Clamp01(strength);
        }

        private static float BlurFor(Camera camera) => motionCamera == camera.GetInstanceID() &&
            motionFrame == Time.frameCount ? motionStrength : 0f;
        private Material material;
        private AtmospherePass pass, secondaryPass;
        private Camera secondaryOwner;
        internal static Camera SplitScreenCamera { get; set; }

        internal static bool Supported => SystemInfo.graphicsShaderLevel >= 35 &&
            SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Render) &&
            SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Sample) &&
            SystemInfo.IsFormatSupported(GraphicsFormat.R16G16B16A16_SFloat, GraphicsFormatUsage.Linear) &&
            GraphicsSettings.GetRenderPipelineSettings<RenderGraphSettings>()?.enableRenderCompatibilityMode != true;

        public override void Create()
        {
            Dispose(true);
            if (atmosphereShader == null || !atmosphereShader.isSupported || !Supported)
                return;

            material = CoreUtils.CreateEngineMaterial(atmosphereShader);
            pass = new AtmospherePass(material, highQuality);
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (secondaryOwner != SplitScreenCamera)
            {
                secondaryPass?.Dispose();
                secondaryPass = null;
                secondaryOwner = SplitScreenCamera;
            }
            if (!Enabled)
                return;
            Camera camera = renderingData.cameraData.camera;
            if (pass != null && material != null && camera != null && camera.cameraType == CameraType.Game && !camera.stereoEnabled &&
                renderingData.cameraData.renderType == CameraRenderType.Base)
            {
                bool secondary = camera == secondaryOwner;
                if (!secondary && (!camera.CompareTag("MainCamera") || !renderingData.cameraData.postProcessEnabled))
                    return;
                // Cada viewport mede sua própria exposição, inclusive quando os dois são renderizados no mesmo quadro.
                var currentPass = secondary ? (secondaryPass ??= new AtmospherePass(material, highQuality)) : pass;
                currentPass.ConfigureInput(BlurFor(camera) > 0f
                    ? ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Motion
                    : Shader.GetGlobalVector(AtmospherePass.Mist).x > 0
                        ? ScriptableRenderPassInput.Depth : ScriptableRenderPassInput.None);
                renderer.EnqueuePass(currentPass);
            }
        }

        protected override void Dispose(bool disposing)
        {
            pass?.Dispose();
            pass = null;
            secondaryPass?.Dispose();
            secondaryPass = null;
            secondaryOwner = null;
            CoreUtils.Destroy(material);
            material = null;
            Shader.SetGlobalFloat(CinemaAoId, 0f);
        }

        private sealed class AtmospherePass : ScriptableRenderPass
        {
            private static readonly Vector4 Fullscreen = new Vector4(1, 1, 0, 0);
            private static readonly int History = Shader.PropertyToID("_CostaExposureHistory");
            private static readonly int Meter = Shader.PropertyToID("_CostaExposure");
            private static readonly int Scattering = Shader.PropertyToID("_CostaScattering");
            private static readonly int Motion = Shader.PropertyToID("_CostaMotionVectors");
            private static readonly int Strength = Shader.PropertyToID("_CostaObjectBlur");
            private static readonly int MeterParams = Shader.PropertyToID("_CostaMeterParams");
            internal static readonly int Mist = Shader.PropertyToID("_CostaMist");
            private readonly Material material;
            private readonly bool highQuality;
            private readonly RTHandle[] history = new RTHandle[2];
            private CostaClimaVisual.HistoricoDoFotometro fotometro;
            private int lastFrame = -2;
            private int lastCamera;
            private bool lastWorld;

            private sealed class PassData
            {
                internal TextureHandle Source, Extra, Meter, Vectors;
                internal float Blur;
                internal Material Material;
                internal int ShaderPass, ExtraId;
                internal Vector4 Parameters;
            }

            internal AtmospherePass(Material material, bool highQuality)
            {
                this.material = material;
                this.highQuality = highQuality;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
                for (int i = 0; i < history.Length; i++)
                    history[i] = RTHandles.Alloc(1, 1, colorFormat: GraphicsFormat.R16G16B16A16_SFloat,
                        filterMode: FilterMode.Point, name: "Costa exposure history " + i);
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                bool world = Shader.GetGlobalVector(Mist).x > 0;
                if (resources.isActiveTargetBackBuffer || world && !resources.cameraDepthTexture.IsValid())
                    return;

                var camera = frameData.Get<UniversalCameraData>().camera;
                TextureHandle color = resources.activeColorTexture;
                if (camera == null || !color.IsValid() || material == null)
                    return;
                var desc = graph.GetTextureDesc(color);
                // O blit lê Texture2D, não Texture2DMS. Quando a URP não oferece
                // uma textura resolvida para amostragem, não substitua a cor da câmera.
                if (desc.bindTextureMS || desc.width < 1 || desc.height < 1)
                    return;
                desc.msaaSamples = MSAASamples.None;
                desc.bindTextureMS = false;
                desc.depthBufferBits = DepthBits.None;
                desc.clearBuffer = false;
                desc.name = "Costa exposed atmosphere";
                TextureHandle output = graph.CreateTexture(desc);

                int cameraId = camera.GetInstanceID();
                bool cut = cutCamera == cameraId && cutFrame == Time.frameCount;
                bool pausado = MeterPaused;
                bool continuing = CostaClimaVisual.PodeAdaptar(cameraId, lastCamera, world, lastWorld,
                    Time.frameCount, lastFrame, Time.unscaledDeltaTime, cut, pausado);
                lastFrame = Time.frameCount;
                lastWorld = world;
                lastCamera = cameraId;

                RTHandle anterior = history[fotometro.Leitura];
                bool criada = continuing && anterior.rt != null && anterior.rt.IsCreated();
                TextureHandle current;
                if (fotometro.Gravar(continuing, pausado, criada, out bool lerAnterior))
                {
                    RTHandle novo = history[fotometro.Leitura];
                    var destino = novo.rt;
                    if (destino != null && (destino.IsCreated() || destino.Create()))
                    {
                        current = graph.ImportTexture(novo);
                        var previous = lerAnterior ? graph.ImportTexture(anterior) : graph.defaultResources.blackTexture;
                        Draw(graph, "Costa scene luminance", 0, color, current, previous, History,
                            parameters: new Vector4(Mathf.Min(Time.unscaledDeltaTime, 0.1f), lerAnterior ? 1 : 0,
                                pausado ? 1 : 0, 0));
                    }
                    else
                    {
                        // EV zero já existe no grafo. Preserve cor e névoa
                        // em vez de importar uma superfície cuja criação falhou.
                        current = graph.defaultResources.blackTexture;
                        lastFrame = -2;
                    }
                }
                else
                    current = graph.ImportTexture(anterior);

                TextureHandle scattering = TextureHandle.nullHandle;
                Vector4 composite = default;
                if (world)
                {
                    bool economico = Reduced;
                    bool refinado = !economico && (Refined ?? highQuality);
                    int divisor = economico ? 5 : refinado ? 3 : 4;
                    desc.name = "Costa low resolution scattering";
                    desc.width = Mathf.Max(1, (desc.width + divisor - 1) / divisor);
                    desc.height = Mathf.Max(1, (desc.height + divisor - 1) / divisor);
                    desc.colorFormat = GraphicsFormat.R16G16B16A16_SFloat;
                    desc.filterMode = FilterMode.Bilinear;
                    scattering = graph.CreateTexture(desc);
                    Draw(graph, "Costa light transport", 1, color, scattering, depth: resources.cameraDepthTexture,
                        shadows: resources.mainShadowsTexture,
                        parameters: new Vector4(refinado ? 1 : 0, economico ? 3 : 6, economico ? 1 : 0, 0));
                    composite = new Vector4(1, 1f / desc.width, 1f / desc.height, economico ? 1f : 0f);
                }

                float blur = BlurFor(camera);
                bool objectBlur = blur > 0f && resources.motionVectorColor.IsValid() && resources.cameraDepthTexture.IsValid();
                Draw(graph, "Costa atmosphere composite", 2, color, output, scattering, Scattering, current,
                    depth: world || objectBlur ? resources.cameraDepthTexture : TextureHandle.nullHandle,
                    parameters: composite, vectors: objectBlur ? resources.motionVectorColor : TextureHandle.nullHandle,
                    blur: objectBlur ? blur : 0f);
                resources.cameraColor = output;
            }

            private void Draw(RenderGraph graph, string name, int shaderPass, TextureHandle source,
                TextureHandle target, TextureHandle extra = default, int extraId = 0, TextureHandle meter = default,
                TextureHandle depth = default, TextureHandle shadows = default, Vector4 parameters = default,
                TextureHandle vectors = default, float blur = 0f)
            {
                using var builder = graph.AddRasterRenderPass<PassData>(name, out var data);
                data.Source = source;
                data.Extra = extra;
                data.ExtraId = extraId;
                data.Meter = meter;
                data.Vectors = vectors;
                data.Blur = blur;
                data.Material = material;
                data.ShaderPass = shaderPass;
                data.Parameters = parameters;
                builder.UseTexture(source);
                if (extra.IsValid())
                    builder.UseTexture(extra);
                if (meter.IsValid())
                    builder.UseTexture(meter);
                if (vectors.IsValid())
                    builder.UseTexture(vectors);
                if (depth.IsValid())
                    builder.UseTexture(depth);
                if (shadows.IsValid())
                    builder.UseTexture(shadows);
                builder.SetRenderAttachment(target, 0, AccessFlags.WriteAll);
                builder.AllowGlobalStateModification(true);
                builder.SetRenderFunc(static (PassData pass, RasterGraphContext context) =>
                {
                    if (pass.Extra.IsValid())
                        context.cmd.SetGlobalTexture(pass.ExtraId, pass.Extra);
                    if (pass.Meter.IsValid())
                        context.cmd.SetGlobalTexture(Meter, pass.Meter);
                    if (pass.ShaderPass == 2)
                    {
                        if (pass.Vectors.IsValid())
                            context.cmd.SetGlobalTexture(Motion, pass.Vectors);
                        context.cmd.SetGlobalFloat(Strength, pass.Blur);
                    }
                    context.cmd.SetGlobalVector(MeterParams, pass.Parameters);
                    Blitter.BlitTexture(context.cmd, pass.Source, Fullscreen, pass.Material, pass.ShaderPass);
                });
            }

            internal void Dispose()
            {
                foreach (RTHandle target in history)
                    target?.Release();
            }
        }
    }
}
