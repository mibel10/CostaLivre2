using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed class HarborGraphics
    {
        internal const int MaxPreset = 4;
        internal const int ConsolePerformancePreset = 2;
        internal static int MetaConsole(bool qualidade) => qualidade ? 30 : 60;
        internal const int MinDistance = 75;
        internal const int MaxDistance = 900;
        internal const int ScaleStep = 5;
        internal static int MinActualPercent => Mathf.RoundToInt(UniversalRenderPipeline.minRenderScale * 100);

        private const string PresetKey = "CostaGraphicsPreset";
        private const string ShadowKey = "CostaShadowQuality";
        private const string OclusaoKey = "CostaOclusaoQualidade";
        private const string TextureKey = "CostaTextureQuality";
        private const string ScaleKey = "CostaRenderPercent";
        private const string FsrKey = "CostaFsr1Enabled";
        private const string HdrpUpscalerKey = "CostaHdrpUpscaler";
        private const string AdaptiveKey = "CostaAdaptiveResolution";
        private const string DistanceKey = "CostaViewDistance";
        private const string PerfilCelularKey = "CostaPerfilVisualCelular";
        private const string MotionBlurKey = "CostaMotionBlur";

        private static readonly int[] Distances = { 85, 135, 200, 280, 420 };
        private static readonly int[] Scales = { 50, 70, 85, 95, 100 };
        private static readonly int[] Textures = { 0, 1, 2, 3, 3 };
        private static readonly int[] StreetLights = { 2, 4, 6, 8, 10 };
        private static readonly int[] StreetLightsHdrp = { 6, 12, 18, 24, 32 };
        private static readonly int[] StreetLightsHdrpRt = { 8, 16, 24, 32, 48 };
        private static readonly (int Distance, int Resolution, int Cascades)[] Shadows =
        {
            (0, 512, 1), (26, 512, 1), (48, 1024, 2), (72, 2048, 2), (130, 4096, 4)
        };

#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX) && !UNITY_EDITOR
        private static readonly string[] ArgumentosLauncher = System.Environment.GetCommandLineArgs();
        internal static bool PerfilLeveDoLauncher { get; } =
            System.Array.IndexOf(ArgumentosLauncher, "--cl2-low-profile") >= 0;
        private static readonly int PerfilDaSessao = LerPerfilDoLauncher(ArgumentosLauncher);
#else
        internal static bool PerfilLeveDoLauncher => false;
        private const int PerfilDaSessao = -1;
#endif

        internal static int LerPerfilDoLauncher(string[] args)
        {
            // Ignore unknown values. A launch with conflicting flags leaves the
            // game settings alone rather than choosing by argument order.
            int preset = -1;
            foreach (string arg in args)
            {
                int n = arg switch
                {
                    "--cl2-quality=low" => 1,
                    "--cl2-quality=balanced" => 2,
                    "--cl2-quality=quality" => MaxPreset,
                    _ => -1,
                };
                if (n < 0) continue;
                if (preset >= 0 && preset != n) return -1;
                preset = n;
            }
            return preset;
        }

        private readonly Camera camera;
        private readonly UniversalAdditionalCameraData cameraData;
        private readonly AntialiasingMode originalAA;
        private readonly AntialiasingQuality originalAAQuality;
        private readonly bool originalMsaa;
        private readonly TemporalAA.Settings originalTaa;
        private readonly HarborDaylight daylight;
        private readonly Volume volume;
        private readonly VolumeProfile originalVolume;
        private Volume weatherVolume;
        private VolumeProfile weatherProfile;
        private Bloom weatherBloom;
        private Tonemapping weatherTonemap;
        private ColorAdjustments weatherColor;
        private WhiteBalance balancoDeBranco;
        private ShadowsMidtonesHighlights faixasDeLuz;
        private SplitToning tonsDaCosta;
        private bool ultimoReduzirClaroes;
        private Vignette weatherVignette;
        private float haloDoClima, vinhetaDoClima, pesoDaLente, adaptacaoOcularEv;
        private bool divididoNaLente;
        private MotionBlur motionBlur;
        private readonly bool janelaModerna, gpuDeHardware;
        private readonly int shaderLevel, limiteDoPreset;
        private bool quadroObservado;
        private int ultimoQuadro = -1, corteNoQuadro = -1, contextoAnterior = -1;
        private Vector3 vistaAnterior;
        private Quaternion giroAnterior;
        private float fovAnterior, proximaMedicaoDeFoco, alvoFoto;
        private readonly bool originalMeterPaused;
        private Volume focusVolume;
        private VolumeProfile focusProfile;
        private DepthOfField depthOfField;
        private float? worldHour;
        private HarborWeather.Conditions weather;
        private float ultimoClimaEm = float.NegativeInfinity;
        private RenderPipelineAsset originalPipeline;
        private int originalMipLimit;
        private readonly bool streamingOriginal = QualitySettings.streamingMipmapsActive;
        private readonly float orcamentoMipsOriginal = QualitySettings.streamingMipmapsMemoryBudget;
        private readonly int reducaoMipsOriginal = QualitySettings.streamingMipmapsMaxLevelReduction;
        private readonly int leiturasMipsOriginais = QualitySettings.streamingMipmapsMaxFileIORequests;
        private readonly int ramMiB = SystemInfo.systemMemorySize, vramMiB = SystemInfo.graphicsMemorySize;
        private CostaOrcamentoMips orcamentoMips;
        private AnisotropicFiltering originalAnisotropic;
        private float originalLodBias;
        private bool originalAtmosphereEnabled, originalAtmosphereReduced;
        private bool? originalAtmosphereRefined;
        private static readonly int JanelaEconomica = Shader.PropertyToID("_CostaJanelaEconomica");
        private float janelaOriginal, ultimoPerfilDaJanela = -1f;
        private VolumeFeatureMode featureMode;
        private enum VolumeFeatureMode { Off, Desktop }
        private UniversalRenderPipelineAsset pipeline;
        private CostaHdrpRayTracing hdrpRayTracing;
        private CostaOclusaoPipelines oclusao;
        private double? saveAt;
        private bool canMeasureGpu;
        private int renderPercent;
        private int lockedRenderPercent;
        private float presetLodBias;
        private FrameTiming[] frameTimings;
        private CostaTimingDeQuadro timingDeQuadro;
        private float nextGpuCheck;
        private float avisoDeMemoriaAte;
        private bool pressaoDeMemoria;
        private readonly bool xboxDaSessao = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
        private bool XboxQualidadeDesktop => xboxDaSessao && Preset >= MaxPreset && !Extreme &&
            !MemoriaPressionada && vistaSecundaria == null;
        private CostaMemoriaProcessoXbox memoriaDoXbox;
        private float consultaMemoriaXboxEm = -1f;
#if UNITY_WSA && ENABLE_WINMD_SUPPORT && !UNITY_EDITOR
        private float consultaWinRtXboxEm = -1f;
#endif
        private readonly CostaAdaptiveBudget budget = new();
        private readonly CostaControleTermico controleTermico = new();
        private readonly CostaTemperaturaAndroid temperatura = new();
        private float termoAte;
        private int ultimoTermico = -1;
        private readonly float[] observedFrames = new float[128];
        private readonly float[] sortedFrames = new float[128];
        private int observed;
        private int cursor, quadrosNovos;
        private int lastCollection;
        internal bool Extreme { get; private set; }
        internal bool ScaleLocked { get; private set; }
        internal bool WorldLocked { get; private set; }
        internal bool MemoriaPressionada => pressaoDeMemoria || Time.unscaledTime < avisoDeMemoriaAte;
        internal int WorldTier => WorldLocked || !AdaptiveResolution ? 0 : Mathf.Max(budget.CpuTier, controleTermico.Nivel);
        private int GpuTierAtivo => WorldLocked ? 0 : GpuTierEscala;
        private int GpuTierEscala => !AdaptiveResolution ? 0 : Mathf.Max(budget.GpuTier,
            Application.platform == RuntimePlatform.Android ? CostaControleTermico.NivelGpuAndroid(controleTermico.Nivel)
                : controleTermico.Nivel * 2);
        internal int PressaoGrafica => GpuTierAtivo;
        internal int MobileParticleTier => !Application.isMobilePlatform ? 0 :
            CostaPerfisVisuais.ParticulasMoveis(PerfilCelular, AdaptiveResolution && !WorldLocked
                ? Mathf.Min(4, WorldTier + (GpuTierAtivo + 1) / 2) : 0);
        internal int PracticalTarget => CostaPressaoDeQuadro.AlvoAtual();
        internal float Frame95 { get; private set; }
        internal float Frame99Fps { get; private set; }
        internal float Frame99 { get; private set; }
        internal double ReservedMiB { get; private set; }
        internal bool DiagnosticoDisponivel => MeanFrame > 0f;
        internal bool AdiarPreviaDoSave => pressaoDeMemoria || Time.unscaledTime < avisoDeMemoriaAte ||
            (observed >= 12 && MeanFrame > 1000f / PracticalTarget * 1.20f);
        internal float MeanFrame { get; private set; }
        internal int ManagedCollections { get; private set; }
        internal double AllocatedMiB { get; private set; }
        internal double CpuMs { get; private set; }
        internal int JanelaMedida { get; private set; }
        internal bool FsrAplicado => pipeline != null && ActualPercent < 100 &&
            pipeline.upscalingFilter == UpscalingFilterSelection.FSR;
        internal double GpuMs { get; private set; }
        internal string AdaptiveStatus => controleTermico.Nivel > 0
            ? (AdaptiveResolution ? $"Térmico {ultimoTermico}" : $"Térmico {ultimoTermico} · Fixo") : !AdaptiveResolution
            ? (pressaoDeMemoria ? "Memória" : "Fixo") : budget.Bottleneck switch
        {
            CostaAdaptiveBudget.Pressure.Cpu => "CPU",
            CostaAdaptiveBudget.Pressure.Gpu => "GPU",
            CostaAdaptiveBudget.Pressure.Memory => "Memória",
            CostaAdaptiveBudget.Pressure.Mixed => "CPU + GPU",
            CostaAdaptiveBudget.Pressure.Unknown => "Indefinido",
            _ => "Estável",
        };

        internal int Preset { get; private set; }
        internal int ShadowQuality { get; private set; }
        internal int OclusaoPedida { get; private set; }
        internal bool OclusaoDisponivel => oclusao?.Suportada == true;
        internal int OclusaoAtiva => CostaLuzDetalhe.OclusaoDaRua(OclusaoPedida, OclusaoDisponivel,
            Extreme || PerfilLeveDoLauncher, Mathf.Min(Preset, VisualTier), GpuTierAtivo,
            MemoriaPressionada, CostaOclusaoPipelines.CameraValida(camera, camera) && vistaSecundaria == null &&
            (!xboxDaSessao || XboxQualidadeDesktop));
        internal bool SombrasDePoste => (HdrpAtivo || (pipeline != null && pipeline.supportsAdditionalLightShadows)) &&
            !Extreme && Preset >= 3 && ShadowQuality >= 3 && GpuTierAtivo < 2;
        internal int TextureQuality { get; private set; }
        internal int ResolutionPercent { get; private set; }
        internal int Distance { get; private set; }
        private bool desfoquePersonalizado;
        private int MotionBlurPercent { get; set; }
        // O benchmark registra o perfil solicitado, não desligamentos transitórios por pressão.
        internal int DesfoqueDoPerfil => DesfoqueDoPerfilPara(PracticalTarget);
        internal int DesfoqueDoPerfilPara(int alvoFps) => CostaTvSettings.ConfortoVisual ? 0 : CostaDesfoque.Percentual(alvoFps, Preset, 0,
            Extreme, PerfilLeveDoLauncher, desfoquePersonalizado, MotionBlurPercent);
        private bool MotionBlurLeve => Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
        private bool MotionBlurComVetores => janelaModerna && camera.CompareTag("MainCamera") &&
            featureMode == VolumeFeatureMode.Desktop;
        internal bool MotionBlurSupported => !Extreme && (MotionBlurLeve || MotionBlurComVetores) &&
            cameraData.renderPostProcessing && volume != null &&
            (cameraData.volumeLayerMask.value & (1 << volume.gameObject.layer)) != 0;
        internal bool MotionBlurPorObjeto => MotionBlurComVetores && HarborAtmosphereFeature.Enabled &&
            VisualTier >= 2 && !MemoriaPressionada && PressaoGrafica < 3 &&
            camera.targetTexture == null && !camera.stereoEnabled;
        internal bool FsrEnabled { get; private set; }
        internal bool FsrSupported => pipeline != null && !Extreme && SystemInfo.graphicsShaderLevel >= 45;
        internal bool HdrpAtivo => GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset;
        internal CostaHdrpRayTracing.HdrpUpscalerMode HdrpUpscaler { get; private set; }
        internal bool RayTracingEnabled { get; private set; }
        internal bool PathTracingEnabled { get; private set; }
        internal bool RayTracingSupported => SystemInfo.supportsRayTracing;
        internal bool AdaptiveResolution { get; private set; }
        internal bool AdaptiveSupported => pipeline != null;
        internal bool IsCustom => ShadowQuality != Preset || TextureQuality != Textures[Preset] ||
            ResolutionPercent != Scales[Preset] || Distance != Distances[Preset];
        internal int VisualTier => Extreme ? 0 :
            Distance >= Distances[4] ? 4 : Distance >= Distances[3] ? 3 :
            Distance >= Distances[2] ? 2 : Distance >= Distances[1] ? 1 : 0;
        internal bool UltraWorldDetail => !Extreme && VisualTier == MaxPreset &&
            ShadowQuality == MaxPreset && ResolutionPercent >= Scales[MaxPreset] &&
            TextureQuality >= Textures[MaxPreset];
        internal int StreetLightBudget
        {
            get
            {
                int gpuTier = GpuTierAtivo;
                if (HdrpAtivo)
                {
                    if (RayTracingEnabled && RayTracingSupported)
                        return Mathf.Max(8, StreetLightsHdrpRt[VisualTier] - gpuTier * 4);
                    return Mathf.Max(4, StreetLightsHdrp[VisualTier] - gpuTier * 2);
                }
                int quality = StreetLights[VisualTier];
                // Preserve the two nearest functional egress/road lights. Extra point
                // lights are the first things to go under phone GPU pressure.
                if (Application.isMobilePlatform)
                    return Mathf.Max(2, Mathf.Min(quality, 6) - Mathf.Min(4, gpuTier * 2));
                return Mathf.Max(0, quality - gpuTier);
            }
        }
        internal int ActualPercent => renderPercent;
        internal int EscalaDoDiagnostico => pipeline != null ? Mathf.RoundToInt(pipeline.renderScale * 100f) : 0;

        internal bool PerfilCelular { get; private set; }
        internal int PerfilCinematico => pipeline != null && cameraData.renderPostProcessing &&
            limiteDoPreset >= 3 ? Mathf.Min(limiteDoPreset,
                CostaPerfisVisuais.PerfilDaFoto(!Application.isMobilePlatform &&
                    CostaHudLayout.Atual == CostaHudLayout.Plataforma.Padrao && gpuDeHardware,
                    PerfilLeveDoLauncher || Extreme, MemoriaPressionada, PressaoGrafica,
                    ramMiB, vramMiB, shaderLevel, Screen.width, Screen.height)) : -1;

        internal bool PerfilCinematicoDisponivel => PerfilCinematico >= 0;

        internal System.Action PerfilCinematicoDaFoto(int perfil) =>
            perfil >= 3 && PerfilCinematico == perfil ? PerfilDeCaptura(perfil) : null;

        internal int PerfilRecomendado => Mathf.Min(limiteDoPreset,
            CostaPerfisVisuais.SugerirPerfil(Application.isMobilePlatform, PerfilLeveDoLauncher, gpuDeHardware,
                ramMiB, vramMiB, shaderLevel, Screen.width, Screen.height));

        internal bool RecomendadoEmUso(int recomendado) => !PerfilCelular && Preset == recomendado &&
            !IsCustom && !Extreme && !ScaleLocked && !WorldLocked && (AdaptiveResolution || !AdaptiveSupported);

        internal void UsarPerfilRecomendado()
        {
            int recomendado = PerfilRecomendado;
            if (RecomendadoEmUso(recomendado)) return;
            PerfilCelular = false;
            ScaleLocked = WorldLocked = false;
            AdaptiveResolution = AdaptiveSupported;
            ApplyPreset(recomendado, reaplicar: true);
        }

        internal void AplicarPerfilCelular()
        {
            if (!Application.isMobilePlatform) return;
            PerfilCelular = true;
            ApplyPreset(CostaPerfisVisuais.PresetCelular, consoleQuality: false);
        }

        internal HarborGraphics(Camera camera, Light sun, Volume volume)
        {
            this.camera = camera;
            cameraData = camera.GetUniversalAdditionalCameraData();
            originalAA = cameraData.antialiasing;
            originalAAQuality = cameraData.antialiasingQuality;
            originalMsaa = camera.allowMSAA;
            originalTaa = cameraData.taaSettings;
            shaderLevel = SystemInfo.graphicsShaderLevel;
            limiteDoPreset = Mathf.Clamp(QualitySettings.names.Length - 1, 0, MaxPreset);
            gpuDeHardware = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                !CostaPerfisVisuais.GpuDeSoftware(SystemInfo.graphicsDeviceName);
            janelaModerna = gpuDeHardware && !Application.isMobilePlatform && CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
                !PerfilLeveDoLauncher && (ramMiB <= 0 || ramMiB > 6144) && (vramMiB <= 0 || vramMiB >= 2048) &&
                shaderLevel >= 45 && (SystemInfo.graphicsDeviceType is GraphicsDeviceType.Direct3D11
                    or GraphicsDeviceType.Direct3D12 or GraphicsDeviceType.Vulkan or GraphicsDeviceType.Metal);
#if UNITY_WSA || UNITY_GAMECORE || UNITY_XBOXONE
            janelaModerna = false;
#endif
            originalMeterPaused = HarborAtmosphereFeature.MeterPaused;
            daylight = new HarborDaylight(sun);
            this.volume = volume;
            originalVolume = volume != null ? volume.sharedProfile : null;
            int defaultPreset = PerfilRecomendado;
#if UNITY_WSA
            defaultPreset = ConsolePerformancePreset;
#endif
            if (PlayerPrefs.HasKey("CostaQuality"))
                defaultPreset = PlayerPrefs.GetInt("CostaQuality") == 0 ? 1 : 2;
            if (!gpuDeHardware && !Application.isMobilePlatform)
                defaultPreset = 0;
            if (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox)
                defaultPreset = ConsolePerformancePreset;
            Preset = Mathf.Clamp(PlayerPrefs.GetInt(PresetKey, defaultPreset), 0, limiteDoPreset);
            ShadowQuality = Mathf.Clamp(PlayerPrefs.GetInt(ShadowKey, Preset), 0, MaxPreset);
            OclusaoPedida = Mathf.Clamp(PlayerPrefs.GetInt(OclusaoKey, 1), 0, 2);
            TextureQuality = Mathf.Clamp(PlayerPrefs.GetInt(TextureKey, Textures[Preset]), 0, 3);
            ResolutionPercent = RoundScale(PlayerPrefs.GetInt(ScaleKey, Scales[Preset]));
            Distance = Mathf.Clamp(PlayerPrefs.GetInt(DistanceKey, Distances[Preset]), MinDistance, MaxDistance);
            desfoquePersonalizado = PlayerPrefs.HasKey(MotionBlurKey);
            MotionBlurPercent = Mathf.Clamp(PlayerPrefs.GetInt(MotionBlurKey), 0, 100);
            FsrEnabled = PlayerPrefs.GetInt(FsrKey, 0) != 0;
            HdrpUpscaler = (CostaHdrpRayTracing.HdrpUpscalerMode)Mathf.Clamp(
                PlayerPrefs.GetInt(HdrpUpscalerKey, (int)CostaHdrpRayTracing.HdrpUpscalerMode.STP),
                0, (int)CostaHdrpRayTracing.HdrpUpscalerMode.FSR2);
            RayTracingEnabled = PlayerPrefs.GetInt("CostaRayTracing", 1) != 0;
            PathTracingEnabled = PlayerPrefs.GetInt("CostaPathTracing", 0) != 0;
            ApplyHdrpRayTracing();
            int adaptiveDefault = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox && Preset == MaxPreset ? 0 : 1;
            AdaptiveResolution = PlayerPrefs.GetInt(AdaptiveKey, adaptiveDefault) != 0;
            Extreme = PlayerPrefs.GetInt("CostaExtremePotato",0)!=0;
            ScaleLocked = PlayerPrefs.GetInt("CostaLockScale",0)!=0;
            lockedRenderPercent = Mathf.Clamp(PlayerPrefs.GetInt("CostaLockedRenderPercent", ResolutionPercent), MinActualPercent, 100);
            WorldLocked = PlayerPrefs.GetInt("CostaLockWorld",0)!=0;
            PerfilCelular = Application.isMobilePlatform && Preset == CostaPerfisVisuais.PresetCelular &&
                !Extreme && PlayerPrefs.GetInt(PerfilCelularKey, 0) != 0;
            if (PerfilLeveDoLauncher || PerfilDaSessao >= 0)
                PrepararPerfilTemporario(PerfilLeveDoLauncher ? 0 : PerfilDaSessao, captura: false);
            AmostrarMemoriaDoXbox(Time.unscaledTime);
            SetupPipeline();
            Application.lowMemory += AoReceberAvisoDeMemoria;
        }

        private void PrepararPerfilTemporario(int preset, bool captura)
        {
            preset = Mathf.Clamp(preset, 0, limiteDoPreset);
            Preset = ShadowQuality = preset;
            TextureQuality = Textures[preset];
            ResolutionPercent = lockedRenderPercent = Scales[preset];
            Distance = Distances[preset];
            MotionBlurPercent = 0;
            FsrEnabled = Extreme = ScaleLocked = WorldLocked = false;
            AdaptiveResolution = !captura && preset < MaxPreset;
        }

        // Used only while taking a comparison in single-player Photo Mode.
        // Snapshot the full graphics state; never queue a preference write.
        internal System.Action PerfilDeCaptura(int preset)
        {
            var anterior = (Preset, ShadowQuality, TextureQuality, ResolutionPercent, Distance,
                MotionBlurPercent, FsrEnabled, AdaptiveResolution, Extreme, ScaleLocked, WorldLocked, lockedRenderPercent, PerfilCelular);
            bool aplicado = true;
            void Restaurar()
            {
                if (!aplicado) return;
                aplicado = false;
                (Preset, ShadowQuality, TextureQuality, ResolutionPercent, Distance,
                    MotionBlurPercent, FsrEnabled, AdaptiveResolution, Extreme, ScaleLocked, WorldLocked, lockedRenderPercent, PerfilCelular) = anterior;
                ApplySettings();
            }
            try
            {
                PerfilCelular = false;
                PrepararPerfilTemporario(preset, captura: true);
                ApplySettings();
                return Restaurar;
            }
            catch
            {
                Restaurar();
                throw;
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX
        // The scene size, camera, preset, MSAA, HUD and shadow budget stay identical
        // in the two passes. No preset re-application and no preference writes.
        internal static int EscalaDoPar(int atual, int minimo) =>
            Mathf.Clamp(atual > 0 && atual < 100 ? atual : 70, minimo, 99);

        internal System.Action PrepararParFsr(int escala, bool ligado)
        {
            if (!FsrSupported || escala < MinActualPercent || escala >= 100)
                throw new System.InvalidOperationException("FSR 1.0 indisponível nesta escala.");
            var antes = (FsrEnabled, ScaleLocked, lockedRenderPercent, renderPercent);
            void Restaurar()
            {
                (FsrEnabled, ScaleLocked, lockedRenderPercent, renderPercent) = antes;
                ApplyUpscaling(renderPercent);
            }
            try
            {
                ScaleLocked = true;
                lockedRenderPercent = escala;
                FsrEnabled = ligado;
                ApplyUpscaling(escala);
                return Restaurar;
            }
            catch
            {
                Restaurar();
                throw;
            }
        }

        internal bool ParFsrConfigurado(int escala, bool ligado) =>
            FsrSupported && ScaleLocked && ActualPercent == escala && FsrAplicado == ligado &&
            Mathf.Approximately(pipeline.renderScale, escala * .01f);
#endif

        private void AoReceberAvisoDeMemoria()
        {
            avisoDeMemoriaAte = Time.unscaledTime + 10f;
            AplicarOrcamentoDeTexturas();
        }

        internal static (int Scale, int Distance, int Shadows) PresetDetails(int preset)
        {
            int profile = Mathf.Clamp(preset, 0, Mathf.Min(MaxPreset, QualitySettings.names.Length - 1));
            return (Scales[profile], Distances[profile], Shadows[profile].Distance);
        }

        internal void SetPreset(int preset)
        {
            if (PerfilCelular)
            {
                PerfilCelular = false;
                QueueSave();
            }
            ApplyPreset(preset);
        }

        internal void SetConsoleProfile(bool quality) => ApplyPreset(quality ? MaxPreset : ConsolePerformancePreset, quality);

        internal bool MatchesConsoleProfile(bool quality)
        {
            int preset = Mathf.Min(quality ? MaxPreset : ConsolePerformancePreset, limiteDoPreset);
            return Preset == preset && !IsCustom && !Extreme && !ScaleLocked && !WorldLocked &&
                AdaptiveResolution == !quality;
        }

        private void ApplyPreset(int preset, bool? consoleQuality = null, bool reaplicar = false)
        {
            preset = Mathf.Clamp(preset, 0, limiteDoPreset);
            if (!reaplicar && !consoleQuality.HasValue && preset == Preset && !IsCustom && !Extreme)
                return;
            Extreme=false;
            budget.Reset();
            Preset = preset;
            ShadowQuality = preset;
            TextureQuality = Textures[preset];
            ResolutionPercent = Scales[preset];
            lockedRenderPercent = ResolutionPercent;
            Distance = Distances[preset];
            if (consoleQuality.HasValue)
            {
                AdaptiveResolution = !consoleQuality.Value;
                ScaleLocked = WorldLocked = false;
            }
            ApplySettings();
            QueueSave();
        }

        internal void SetShadows(int quality)
        {
            quality = Mathf.Clamp(quality, 0, Shadows.Length - 1);
            if (quality == ShadowQuality)
                return;
            ShadowQuality = quality;
            ApplyShadows();
            UpdateDaylight(worldHour);
            QueueSave();
        }

        internal void AlterarOclusao()
        {
            if (!OclusaoDisponivel) return;
            OclusaoPedida = (OclusaoPedida + 1) % 3;
            oclusao.Aplicar(OclusaoAtiva);
            QueueSave();
        }

        internal void SetTextures(int quality)
        {
            quality = Mathf.Clamp(quality, 0, 3);
            if (quality == TextureQuality)
                return;
            TextureQuality = quality;
            ApplyTextures();
            QueueSave();
        }

        internal void SetScale(float value)
        {
            int percent = RoundScale(value);
            if (percent == ResolutionPercent)
                return;
            ResolutionPercent = percent;
            if (ScaleLocked)
                lockedRenderPercent = Mathf.Max(percent, MinActualPercent);
            ApplyUpscaling();
            UpdateDaylight(worldHour);
            QueueSave();
        }

        internal void SetDistance(float value)
        {
            int distance = Mathf.RoundToInt(value / 5f) * 5;
            if (distance == Distance)
                return;
            Distance = distance;
            ApplyDynamic();
            QueueSave();
        }

        internal void SetMotionBlur(int percent)
        {
            int amount = Mathf.Clamp(percent, 0, 100);
            if (!CostaDesfoque.Mudou(desfoquePersonalizado, MotionBlurPercent, amount))
                return;
            MotionBlurPercent = amount;
            desfoquePersonalizado = true;
            QueueSave();
        }

        internal void ToggleFsr()
        {
            if (!FsrSupported)
                return;
            FsrEnabled = !FsrEnabled;
            ApplyUpscaling(renderPercent);
            QueueSave();
        }

        internal void CycleHdrpUpscaler()
        {
            if (!HdrpAtivo)
                return;
            HdrpUpscaler = HdrpUpscaler switch
            {
                CostaHdrpRayTracing.HdrpUpscalerMode.Off => CostaHdrpRayTracing.HdrpUpscalerMode.STP,
                CostaHdrpRayTracing.HdrpUpscalerMode.STP => CostaHdrpRayTracing.HdrpUpscalerMode.FSR2,
                _ => CostaHdrpRayTracing.HdrpUpscalerMode.Off,
            };
            ApplyHdrpRayTracing();
            QueueSave();
        }

        internal void ToggleRayTracing()
        {
            if (!RayTracingSupported)
                return;
            RayTracingEnabled = !RayTracingEnabled;
            if (!RayTracingEnabled)
                PathTracingEnabled = false;
            ApplyHdrpRayTracing();
            QueueSave();
        }

        internal void TogglePathTracing()
        {
            if (!RayTracingSupported)
                return;
            PathTracingEnabled = !PathTracingEnabled;
            if (PathTracingEnabled)
                RayTracingEnabled = true;
            ApplyHdrpRayTracing();
            QueueSave();
        }

        private void ApplyHdrpRayTracing()
        {
            bool rtAtivo = RayTracingSupported && RayTracingEnabled;
            bool ptAtivo = rtAtivo && PathTracingEnabled;
            if (HdrpAtivo)
                hdrpRayTracing ??= new CostaHdrpRayTracing();
            daylight?.ConfigurarRayTracing(rtAtivo);
            hdrpRayTracing?.Aplicar(camera, rtAtivo, ptAtivo, Preset >= MaxPreset, HdrpUpscaler);
            var volumes = Object.FindObjectsByType<Volume>(FindObjectsSortMode.None);
            for (int i = 0; i < volumes.Length; i++)
            {
                var v = volumes[i];
                if (v == null || v.sharedProfile == null || hdrpRayTracing?.OwnsVolume(v) == true) continue;
                var profile = v.profile;
                if (!profile.TryGet<UnityEngine.Rendering.HighDefinition.PathTracing>(out var pt))
                    continue;
                pt.enable.overrideState = true;
                pt.enable.value = false;
            }
        }

        internal void ToggleAdaptiveResolution()
        {
            if (!AdaptiveSupported)
                return;
            AdaptiveResolution = !AdaptiveResolution;
            termoAte = 0f;
            budget.Reset();
            ApplyDynamic();
            QueueSave();
        }

        internal void SetExtreme()
        {
            SetPreset(0);
            Extreme=true;
            ScaleLocked=WorldLocked=false;
            AdaptiveResolution=true;
            ShadowQuality=TextureQuality=0;
            ResolutionPercent=40;
            Distance=75;
            ApplySettings();
            QueueSave();
        }

        internal void ToggleScaleLock()
        {
            ScaleLocked = !ScaleLocked;
            if (ScaleLocked)
                lockedRenderPercent = ActualPercent;
            ApplyDynamic();
            QueueSave();
        }
        internal void ToggleWorldLock() { WorldLocked=!WorldLocked; ApplyDynamic(); QueueSave(); }

        // Cabe na mesma amostra do menu, da carga e do jogo, sem depender
        // de 12 frames válidos nem da opção de resolução dinâmica.
        internal void ReverMemoriaDoXbox()
        {
            if (!xboxDaSessao) return;
            float agora = Time.unscaledTime;
            if (agora < consultaMemoriaXboxEm) return;
            if (AmostrarMemoriaDoXbox(agora) || orcamentoMips.Recuperando)
                AplicarOrcamentoDeTexturas();
            AplicarModosDeOclusaoESombra();
        }

        internal bool PodeIniciarUltraNoXbox(ulong bytesDoPacoteComPico) =>
            !xboxDaSessao || memoriaDoXbox.PodeIniciarUltra(bytesDoPacoteComPico);

        private bool AmostrarMemoriaDoXbox(float agora)
        {
            if (!xboxDaSessao) return false;
            consultaMemoriaXboxEm = agora + .5f;
            ulong usados = 0, limite = 0;
#if UNITY_WSA && ENABLE_WINMD_SUPPORT && !UNITY_EDITOR
            if (agora >= consultaWinRtXboxEm)
            {
                try
                {
                    limite = Windows.System.MemoryManager.AppMemoryUsageLimit;
                    usados = Windows.System.MemoryManager.AppMemoryUsage;
                }
                catch (System.Exception erro) when (erro is System.Runtime.InteropServices.COMException or
                    System.TypeLoadException or System.MissingMethodException or System.NotSupportedException or
                    System.InvalidOperationException or System.UnauthorizedAccessException or System.NotImplementedException)
                {
                    // Projeção WinMD ausente ou chamada temporariamente indisponível,
                    // inclusive durante a transição de primeiro/segundo plano.
                    consultaWinRtXboxEm = agora + 5f;
                    usados = limite = 0;
                }
            }
#endif
            long estimativa = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            int limiteAnterior = memoriaDoXbox.LimiteMiB;
            bool mudou = memoriaDoXbox.Amostrar(usados, limite, estimativa > 0 ? (ulong)estimativa : 0UL,
                agora < avisoDeMemoriaAte);
            pressaoDeMemoria = memoriaDoXbox.Pressionada;
            return mudou || memoriaDoXbox.LimiteMiB != limiteAnterior;
        }

        private float proximaTelemetriaOciosa;

        internal void UpdateAdaptiveResolution(bool inGameplay, bool diagnosticoAtivo = false)
        {
            ReverMemoriaDoXbox();
            if (!inGameplay || (!Application.isMobilePlatform && !Application.isFocused))
            {
                if (observed != 0) budget.InterromperJanela();
                timingDeQuadro.Suspender();
                observed=cursor=quadrosNovos=0;
                nextGpuCheck=0;
                proximaTelemetriaOciosa = 0f;
                return; // Mantém a última amostra de jogo para a tela de pausa.
            }
            float now = Time.unscaledTime;
            bool telemetriaContinua = AdaptiveResolution || diagnosticoAtivo;
            bool coletarTelemetria = telemetriaContinua || now >= proximaTelemetriaOciosa;
            bool validarTiming = !Application.isMobilePlatform || Application.platform == RuntimePlatform.Android;
            int alvo = PracticalTarget;
            bool mudouMeta = validarTiming && timingDeQuadro.NovaMeta(alvo);
            if (mudouMeta)
            {
                // A meta pode mudar só por causa da tela, não por falta de
                // potência. Reinicie a medição, mantendo os degraus.
                budget.InterromperJanela();
                observed = cursor = quadrosNovos = 0;
                nextGpuCheck = 0f;
            }
            float ms=Time.unscaledDeltaTime*1000;
            if (!mudouMeta && float.IsFinite(ms) && ms > 0f)
            {
                // Não debitar ao primeiro intervalo do jogo as coletas da tela de carga/menu.
                if (observed == 0) lastCollection = System.GC.CollectionCount(0);
                observedFrames[cursor] = ms;
                cursor = (cursor + 1) & 127;
                observed = Mathf.Min(observed + 1, observedFrames.Length);
                quadrosNovos = Mathf.Min(quadrosNovos + 1, observedFrames.Length);
            }
            // Medições interativas e adaptação não perdem amostras. Em
            // gráficos manuais, apenas renove o retrato que aparece na pausa.
            if (!coletarTelemetria)
                timingDeQuadro.Suspender();
            if (canMeasureGpu && coletarTelemetria)
            {
                FrameTimingManager.CaptureFrameTimings();
                if (validarTiming && !mudouMeta) timingDeQuadro.Quadro();
            }
            bool termicoMudou = false;
            if (Application.platform == RuntimePlatform.Android && Application.isFocused && now >= termoAte)
            {
                termoAte = now + 3f;
                int leitura = temperatura.Ler();
                if (leitura is >= 0 and <= 6)
                    ultimoTermico = leitura;
                // Falha de leitura interrompe a sequência fria, não a proteção.
                termicoMudou = controleTermico.Amostrar(leitura);
            }
            if (!CostaAdaptiveBudget.JanelaPronta(observedFrames, cursor, quadrosNovos, now, nextGpuCheck))
            {
                if (AdaptiveResolution && termicoMudou) ApplyDynamic();
                return;
            }
            double custoRecente = CostaAdaptiveBudget.CustoDaJanela(observedFrames, cursor, quadrosNovos, alvo, out double fracaoLenta);
            quadrosNovos = 0;
            nextGpuCheck=now+.55f;
            if (coletarTelemetria)
            {
                System.Array.Copy(observedFrames, sortedFrames, observed);
                System.Array.Sort(sortedFrames, 0, observed);
                float total = 0f;
                for (int i = 0; i < observed; i++) total += sortedFrames[i];
                MeanFrame = total / observed;
                Frame95 = sortedFrames[Mathf.CeilToInt(observed * .95f) - 1];
                Frame99 = sortedFrames[Mathf.CeilToInt(observed * .99f) - 1];
                Frame99Fps = 1000f / Mathf.Max(.01f, Frame99);
                ReservedMiB = UnityEngine.Profiling.Profiler.GetTotalReservedMemoryLong() / 1048576.0;
            }
            int collections = System.GC.CollectionCount(0);
            if (coletarTelemetria) ManagedCollections = collections - lastCollection;
            lastCollection = collections;
            long allocated=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong();
            AllocatedMiB=allocated/1048576.0;
            uint count = 0;
            bool pronto = !canMeasureGpu || !validarTiming || timingDeQuadro.Pronto;
            if (canMeasureGpu && pronto && coletarTelemetria)
            {
                frameTimings ??= new FrameTiming[CostaTimingDeQuadro.Capacidade];
                count = FrameTimingManager.GetLatestTimings((uint)frameTimings.Length, frameTimings);
            }
            double gpu=0,cpu=0;
            int gpuSamples=0,cpuSamples=0, pares=0;
            double cpuPareado = 0, gpuPareado = 0;
            System.Span<ulong> marcas = stackalloc ulong[CostaTimingDeQuadro.Capacidade];
            int novas = 0;
            ulong maisRecente = 0;
            for(int i=0;i<count;i++)
            {
                ref readonly var timing = ref frameTimings[i];
                if (validarTiming)
                {
                    ulong marca = timing.frameStartTimestamp;
                    if (!timingDeQuadro.Aceitar(marca, marcas.Slice(0, novas))) continue;
                    marcas[novas++] = marca;
                    maisRecente = System.Math.Max(maisRecente, marca);
                }
                double gpuAtual = timing.gpuFrameTime;
                double busy=System.Math.Max(timing.cpuMainThreadFrameTime-timing.cpuMainThreadPresentWaitTime,timing.cpuRenderThreadFrameTime);
                bool gpuValida = double.IsFinite(gpuAtual) && gpuAtual > 0;
                bool cpuValida = double.IsFinite(busy) && busy > 0;
                if (gpuValida) { gpu += gpuAtual; gpuSamples++; }
                if (cpuValida) { cpu += busy; cpuSamples++; }
                if (gpuValida && cpuValida) { gpuPareado += gpuAtual; cpuPareado += busy; pares++; }
            }
            if (validarTiming) timingDeQuadro.Confirmar(maisRecente);
            bool pressaoAnterior = pressaoDeMemoria;
            if (!xboxDaSessao)
                pressaoDeMemoria = CostaAdaptiveBudget.PressaoDeMemoria(pressaoAnterior, AllocatedMiB,
                    ramMiB, now < avisoDeMemoriaAte);
            if (coletarTelemetria)
            {
                CpuMs = cpu / System.Math.Max(1, cpuSamples);
                GpuMs = gpu / System.Math.Max(1, gpuSamples);
                JanelaMedida++;
                if (pronto && !telemetriaContinua)
                    proximaTelemetriaOciosa = now + 4f;
            }
            // Ler os dois sinais antes de recalcular a renderização. ApplyDynamic já
            // atualiza os mips; não aplicar um estado intermediário no mesmo quadro.
            bool cargaMudou = AdaptiveResolution &&
                budget.Sample(now, alvo, custoRecente,
                    pares >= 2 ? cpuPareado / pares : 0, pares >= 2 ? gpuPareado / pares : 0,
                    pressaoDeMemoria, fracaoLenta, jogandoSemPausa: true);
            if (cargaMudou || AdaptiveResolution && termicoMudou) ApplyDynamic();
            else if (pressaoAnterior != pressaoDeMemoria || orcamentoMips.Recuperando) AplicarOrcamentoDeTexturas();
            // O aviso do SO pode expirar sem trocar de tier de GPU.
            AplicarModosDeOclusaoESombra();
        }

        internal float AlcanceDosDetalhes { get; private set; } = 200f;

        private Camera vistaSecundaria;

        internal void VincularVistaSecundaria(Camera vista)
        {
            vistaSecundaria = vista;
            if (vistaSecundaria != null && camera != null)
                vistaSecundaria.farClipPlane = camera.farClipPlane;
            oclusao?.Aplicar(OclusaoAtiva);
            ApplyShadows();
            UpdateDaylight(worldHour);
        }

        private void AplicarModosDeOclusaoESombra()
        {
            oclusao?.Aplicar(OclusaoAtiva);
            if (memoriaDaSombra == MemoriaPressionada) return;
            ApplyShadows();
            UpdateDaylight(worldHour);
        }

        private bool memoriaDaSombra;

        private void ApplyDynamic()
        {
            ApplyUpscaling();
            float perfilDaJanela = Application.isMobilePlatform || Preset <= 1 || PressaoGrafica >= 3 ? 1f : 0f;
            if (ultimoPerfilDaJanela != perfilDaJanela)
            {
                ultimoPerfilDaJanela = perfilDaJanela;
                Shader.SetGlobalFloat(JanelaEconomica, perfilDaJanela);
            }
            float distancia = WorldLocked || !AdaptiveResolution ? Distance :
                Mathf.Max(MinDistance, Distance * (1f - WorldTier * .06f - (GpuTierAtivo / 2) * .045f));
            AlcanceDosDetalhes = distancia;
            bool muitoBaixoPadraoDesktop = !Application.isMobilePlatform &&
                CostaHudLayout.Atual == CostaHudLayout.Plataforma.Padrao &&
                Preset == 0 && Distance == Distances[0] && !WorldLocked;
            float horizonte = CostaPerfisVisuais.HorizonteDaCamera(distancia, muitoBaixoPadraoDesktop);
            if (!Mathf.Approximately(camera.farClipPlane, horizonte))
                camera.farClipPlane = horizonte;
            if (vistaSecundaria != null && !Mathf.Approximately(vistaSecundaria.farClipPlane, horizonte))
                vistaSecundaria.farClipPlane = horizonte;
            bool leve = Application.isMobilePlatform || (xboxDaSessao && !XboxQualidadeDesktop);
            float lodScale = AdaptiveResolution && !WorldLocked
                ? Mathf.Max(leve ? .65f : .78f, 1f - (WorldTier + GpuTierAtivo) * (leve ? .045f : .025f))
                : 1f;
            float lod = presetLodBias * lodScale;
            if (!Mathf.Approximately(QualitySettings.lodBias, lod))
                QualitySettings.lodBias = lod;
            AplicarOrcamentoDeTexturas();
            ApplyShadows();
            oclusao?.Aplicar(OclusaoAtiva);
            UpdateDaylight(worldHour);
            ApplyWeatherVolume(worldHour);
        }

        internal static int AdaptiveScale(int configured, int gpuTier, int minimum, bool mobile, bool extreme) =>
            CostaAdaptiveBudget.Escala(configured, gpuTier, minimum, mobile, extreme);

        internal void SaveIfDue()
        {
            if (saveAt.HasValue && Time.realtimeSinceStartupAsDouble >= saveAt.Value)
                Flush();
        }

        internal void Flush()
        {
            if (!saveAt.HasValue)
                return;
            PlayerPrefs.Save();
            saveAt = null;
        }

        internal void SetWorldHour(float? hour, HarborWeather.Conditions conditions)
        {
            if (hour.HasValue)
                hour = CostaClimaVisual.Hora(hour.Value, worldHour ?? 12f);
            bool movingPalette = daylight.UpdateRegion(camera.transform.position, Time.unscaledDeltaTime, hour.HasValue);
            float agora = Time.unscaledTime;
            // Não arraste o clima anterior para o menu, um save carregado ou um salto de relógio.
            if (hour.HasValue && worldHour.HasValue &&
                Mathf.Abs(Mathf.DeltaAngle(worldHour.Value * 15f, hour.Value * 15f)) < 15f)
            {
                conditions = HarborWeather.Conditions.TransicaoDaLuz(weather, conditions,
                    Mathf.Min(.25f, Mathf.Max(0f, agora - ultimoClimaEm)));
            }
            bool horaIgual = worldHour == hour || (worldHour.HasValue && hour.HasValue &&
                Mathf.Abs(worldHour.Value - hour.Value) < .0025f);
            if (horaIgual && !movingPalette && ultimoReduzirClaroes == CostaTvSettings.ReduzirClaroes &&
                Mathf.Abs(weather.Rain - conditions.Rain) < .015f &&
                Mathf.Abs(weather.Clouds - conditions.Clouds) < .015f && Mathf.Abs(weather.Mist - conditions.Mist) < .015f &&
                Mathf.Abs(weather.Wet - conditions.Wet) < .015f &&
                (weather.Flash == 0f) == (conditions.Flash == 0f) &&
                Mathf.Abs(weather.Flash - conditions.Flash) < .015f)
            {
                if (hour.HasValue)
                {
                    daylight.MoverSol(hour.Value);
                    daylight.AvancarCamadasDoCeu(Time.unscaledDeltaTime);
                }
                return;
            }
            worldHour = hour;
            weather = conditions;
            ultimoClimaEm = agora;
            UpdateDaylight(hour);
            if (hour.HasValue) daylight.AvancarCamadasDoCeu(Time.unscaledDeltaTime);
            ApplyWeatherVolume(hour);
        }

        private void UpdateDaylight(float? hour)
        {
            // Mantém a névoa analítica do ciclo climático quando o passo volumétrico
            // excede o orçamento. Preset alto não deve exigir o efeito para desenhar a cidade.
            bool permitirAtmosfera = !xboxDaSessao || XboxQualidadeDesktop;
            HarborAtmosphereFeature.Enabled = permitirAtmosfera && featureMode == VolumeFeatureMode.Desktop && !Extreme &&
                Distance >= Distances[2] && ResolutionPercent >= 65 && cameraData.renderPostProcessing &&
                PressaoGrafica < 6;
            HarborAtmosphereFeature.Reduced = Preset <= 2 || PressaoGrafica >= 2;
            // O renderer estável do desktop usa a mesma família em todos os
            // presets. Não deixar o flag de um asset impedir a bruma do Alto.
            HarborAtmosphereFeature.Refined = HarborAtmosphereFeature.Enabled &&
                ((janelaModerna && ramMiB >= 8192 && vramMiB >= 2048) || XboxQualidadeDesktop) &&
                Preset >= 3 && !MemoriaPressionada && PressaoGrafica < 2;
            int detalhe = CostaLuzDaRua.DetalheDoCeu(Extreme ? 0 : Preset, PressaoGrafica,
                Application.isMobilePlatform || (xboxDaSessao && !XboxQualidadeDesktop));
            daylight.Apply(hour, weather, HarborAtmosphereFeature.Enabled, camera.farClipPlane, detalhe,
                cortarDetalhe: Extreme || PressaoGrafica > 0);
        }

        private CostaFotografia.Estilo estiloDaFoto;
        internal bool PodeEstiloDaFoto=>volume!=null&&cameraData!=null&&cameraData.renderPostProcessing&&worldHour.HasValue;
        internal bool MudarEstiloDaFoto(CostaFotografia.Estilo estilo)
        {
            if((uint)estilo>3u)estilo=CostaFotografia.Estilo.Natural;
            if(estilo!=CostaFotografia.Estilo.Natural&&!PodeEstiloDaFoto)return false;
            if(estiloDaFoto==estilo)return true;
            estiloDaFoto=estilo;
            if(volume!=null&&cameraData!=null)ApplyWeatherVolume(worldHour);
            return true;
        }

        private void ApplyWeatherVolume(float? hour)
        {
            ultimoReduzirClaroes = CostaTvSettings.ReduzirClaroes;
            if (volume == null)
                return;
            if (!hour.HasValue)
            {
                pesoDaLente = 0f;
                if (weatherVolume != null)
                    weatherVolume.weight = 0f;
                return;
            }
            if (weatherVolume == null)
            {
                var stage = new GameObject("Coastal post-processing") { layer = volume.gameObject.layer };
                stage.transform.SetParent(volume.transform, false);
                weatherVolume = stage.AddComponent<Volume>();
                weatherVolume.isGlobal = true;
                weatherVolume.priority = volume.priority + .5f;
                weatherProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                weatherVolume.sharedProfile = weatherProfile;
                weatherBloom = weatherProfile.Add<Bloom>();
                weatherTonemap = weatherProfile.Add<Tonemapping>();
                weatherColor = weatherProfile.Add<ColorAdjustments>();
                balancoDeBranco = weatherProfile.Add<WhiteBalance>();
                faixasDeLuz = weatherProfile.Add<ShadowsMidtonesHighlights>();
                tonsDaCosta = weatherProfile.Add<SplitToning>();
                weatherVignette = weatherProfile.Add<Vignette>();
            }
            float noite = HarborDaylight.CityNight(hour.Value);
            var cor = new CostaLuzDaRua.Fotografia(HarborDaylight.SolarHeight(hour.Value),
                noite, weather.Clouds, weather.Rain, weather.Mist, weather.Wet,
                Application.isMobilePlatform, Preset, PressaoGrafica, Extreme, ultimoReduzirClaroes);
            // Zerar o peso no perfil extremo reativava o bloom de UltraLighting.
            // Aplicar o override neutro sem alterar o asset compartilhado do menu.
            weatherVolume.weight = 1f;
            // Reserve ACES para o modo SDR de maior qualidade. HDR de saída
            // continua usando a curva Neutral compatível com sua calibração.
            bool hdrDeSaida = cameraData.allowHDROutput && HDROutputSettings.main.active;
            weatherTonemap.mode.Override(CostaFotografia.CurvaFilmica(janelaModerna, Preset, Extreme, hdrDeSaida)
                ? TonemappingMode.ACES : TonemappingMode.Neutral);
            haloDoClima = cor.Halo;
            vinhetaDoClima = cor.Vinheta;
            // Limite no espaço gamma da URP: branco difuso LDR até 1 não
            // participa. Faróis e sinais com emissão HDR atravessam o limiar.
            weatherBloom.threshold.Override(CostaFotografia.LimiarDoHalo(cor.Limiar, noite));
            weatherBloom.scatter.Override(cor.Difusao);
            weatherBloom.clamp.Override(4.6f);
            weatherBloom.highQualityFiltering.Override(cor.FiltragemFina);
            weatherBloom.maxIterations.Override(cor.FiltragemFina ? 4 : 2);
            var estilo=CostaFotografia.CorDoEstilo(estiloDaFoto,cor.Contraste,cor.Saturacao,cor.Temperatura,cor.Matiz);
            float filmeChuva = Mathf.SmoothStep(0.05f, 0.85f, weather.Rain);
            Color sombraFinal = cor.Sombras;
            Color luzFinal = cor.Luzes;
            if (!Extreme && camera != null)
            {
                var paleta = CostaArteUrpTropical.Para(hour.Value, weather.Rain, CostaCity.RegionAt(camera.transform.position));
                estilo = (Mathf.Lerp(estilo.Contraste, paleta.Contraste, 0.65f),
                    Mathf.Lerp(estilo.Saturacao, paleta.Saturacao, 0.65f),
                    Mathf.Lerp(estilo.Temperatura, paleta.Temperatura, 0.65f), estilo.Matiz);
                if (haloDoClima > 0f)
                    haloDoClima = Mathf.Min(0.28f, haloDoClima * (1f + paleta.Bloom * 0.95f));
            }
            // Color grading cinematográfico Neo-Noir Tropical na chuva (dias secos seguem vibrantes).
            if (!Extreme && filmeChuva > 0.001f)
            {
                estilo = (Mathf.Min(30f, estilo.Contraste + filmeChuva * 9.5f),
                    estilo.Saturacao,
                    estilo.Temperatura - filmeChuva * 11f,
                    estilo.Matiz);
                sombraFinal = Color.Lerp(sombraFinal, new Color(0.18f, 0.42f, 0.56f), filmeChuva * 0.68f);
                luzFinal = Color.Lerp(luzFinal, new Color(1.00f, 0.80f, 0.62f), filmeChuva * 0.55f);
                if (haloDoClima > 0f)
                    haloDoClima = Mathf.Min(0.34f, haloDoClima * (1f + filmeChuva * 0.24f));
                vinhetaDoClima = Mathf.Min(0.36f, vinhetaDoClima + filmeChuva * 0.07f);
            }
            bool altaVolumetria = !Application.isMobilePlatform && (!xboxDaSessao || XboxQualidadeDesktop) &&
                !Extreme && Preset >= 2 && PressaoGrafica < 2;
            HarborAtmosphereFeature.AtualizarVolumetria(hour.Value, weather.Rain, weather.Mist, altaVolumetria);
            float pesoAo = Application.isMobilePlatform || Extreme || PressaoGrafica >= 2 || Preset < 2
                ? 0f
                : Preset >= 3 && (!xboxDaSessao || XboxQualidadeDesktop) ? 1f : 0.50f;
            HarborAtmosphereFeature.AtualizarOclusaoCinematografica(pesoAo);
            weatherColor.contrast.Override(estilo.Contraste);
            weatherColor.saturation.Override(estilo.Saturacao);
            weatherColor.colorFilter.Override(Color.white);
            balancoDeBranco.temperature.Override(estilo.Temperatura);
            balancoDeBranco.tint.Override(estilo.Matiz);
            tonsDaCosta.shadows.Override(sombraFinal);
            tonsDaCosta.highlights.Override(luzFinal);
            tonsDaCosta.balance.Override(cor.Balanco);
            faixasDeLuz.shadows.Override(cor.Base);
            faixasDeLuz.midtones.Override(new Vector4(1, 1, 1, 0));
            faixasDeLuz.highlights.Override(cor.Topo);
            faixasDeLuz.shadowsStart.Override(0f);
            faixasDeLuz.shadowsEnd.Override(.29f);
            faixasDeLuz.highlightsStart.Override(.62f);
            faixasDeLuz.highlightsEnd.Override(1f);
            AtualizarLenteDoPlano(contextoAnterior, divididoNaLente, 0f, true);
            if (Extreme) weatherColor.postExposure.Override(0f);
        }

        private void AtualizarLenteDoPlano(int contexto, bool telaDividida, float dt, bool forcar = false)
        {
            if (weatherVolume == null || weatherVolume.weight <= 0f)
                return;
            bool podeUsar = CostaFotografia.LenteDeCenaDisponivel(
                (janelaModerna && !Application.isMobilePlatform && !xboxDaSessao) || XboxQualidadeDesktop,
                Extreme || MemoriaPressionada || !cameraData.renderPostProcessing,
                CostaTvSettings.ReduzirClaroes, telaDividida, Preset, PressaoGrafica, contexto);
            float proximo = CostaFotografia.PesoDaLente(pesoDaLente, podeUsar, contexto == 1, dt);
            if (!forcar && proximo == pesoDaLente)
                return;
            pesoDaLente = proximo;
            var lente = CostaFotografia.Lente(haloDoClima, vinhetaDoClima, pesoDaLente);
            weatherBloom.intensity.Override(lente.Halo);
            weatherVignette.intensity.Override(lente.Vinheta);
            weatherVignette.smoothness.Override(lente.Borda);
        }

        internal void AdaptarExposicao(float exposure, bool cena)
        {
            if (weatherColor == null)
                return;
            float target = Extreme ? 0f : exposure;
            float baseEv = CostaFotografia.Exposicao(weatherColor.postExposure.value,
                target, Time.unscaledDeltaTime, cena);
            if (!Extreme && !cena)
            {
                // Mantém o alvo de Exposicao (inclusive negativo) e soma adaptação ocular suave em interiores/túneis.
                adaptacaoOcularEv = CostaFotografia.AdaptacaoOcularSuave(adaptacaoOcularEv,
                    exposure > 0.05f, Time.unscaledDeltaTime);
                baseEv = Mathf.Clamp(baseEv + adaptacaoOcularEv * 0.25f, -0.24f, 0.26f);
            }
            else
            {
                adaptacaoOcularEv = 0f;
            }
            weatherColor.postExposure.Override(baseEv);
        }

        internal static float AdaptedExposure(float current, float target, float unscaledDelta) =>
            CostaFotografia.Exposicao(current, target, unscaledDelta, false);

        // Deve vir depois de mover a câmera e antes de o renderer ler a sua história.
        // Contexto: 0 gameplay, 1 cena, 2 foto, 3 pausa/menu/carga.
        internal void PrepararQuadro(int contexto, bool telaDividida, bool corteExplicito = false)
        {
            // O corte e o histórico devem usar a mesma amostra do quadro.
            camera.transform.GetPositionAndRotation(out Vector3 posicao, out Quaternion rotacao);
            float fov = camera.fieldOfView;
            int quadro = Time.frameCount;
            float dt = Time.unscaledDeltaTime;
            bool mudouContexto = contextoAnterior != contexto;
            bool corte = mudouContexto || corteExplicito || CostaFotografia.Corte(quadroObservado,
                (posicao - vistaAnterior).sqrMagnitude, Mathf.Abs(Quaternion.Dot(rotacao, giroAnterior)),
                fov - fovAnterior, quadro, ultimoQuadro, dt);
            if (corte)
            {
                corteNoQuadro = quadro;
                // A API 17.3 sempre limpa o histórico de movimento; usar true
                // adicionalmente só enquanto TAA estiver ativo (contador de quadros).
                cameraData.resetHistory = cameraData.antialiasing == AntialiasingMode.TemporalAntiAliasing;
                HarborAtmosphereFeature.ResetCameraHistory(camera);
            }
            contextoAnterior = contexto;
            divididoNaLente = telaDividida;
            AtualizarLenteDoPlano(contexto, telaDividida, dt);
            quadroObservado = true;
            ultimoQuadro = quadro;
            vistaAnterior = posicao;
            giroAnterior = rotacao;
            fovAnterior = fov;
            HarborAtmosphereFeature.MeterPaused = contexto == 2 || contexto == 3;
            AtualizarAntisserrilhado(contexto != 3, telaDividida);
        }

        private void AtualizarAntisserrilhado(bool temporal, bool telaDividida)
        {
            // A pilha da URP consulta o renderer. Só a leia se TAA ainda for candidato;
            // não guarde o resultado entre quadros (foto, tela dividida, troca de perfil).
            bool compativel = cameraData.renderPostProcessing && cameraData.renderType == CameraRenderType.Base;
            var modo = CostaFotografia.Antisserrilhado(janelaModerna && !Extreme && !MemoriaPressionada,
                temporal && (!AdaptiveResolution || ScaleLocked), telaDividida, compativel, Preset, PressaoGrafica, ActualPercent);
            if (modo != CostaFotografia.Borda.Rapida && (camera.stereoEnabled || camera.targetTexture != null))
                modo = CostaFotografia.Borda.Rapida;
            else if (modo == CostaFotografia.Borda.Temporal && (camera.allowDynamicResolution || pipeline == null ||
                pipeline.msaaSampleCount != 1 || FsrAplicado || (cameraData.cameraStack?.Count ?? 0) != 0))
                modo = CostaFotografia.Borda.Morfologica;
            var aa = modo switch
            {
                CostaFotografia.Borda.Temporal => AntialiasingMode.TemporalAntiAliasing,
                CostaFotografia.Borda.Morfologica => AntialiasingMode.SubpixelMorphologicalAntiAliasing,
                _ => AntialiasingMode.FastApproximateAntialiasing,
            };
            if (cameraData.antialiasing == aa)
                return;
            cameraData.antialiasing = aa;
            cameraData.antialiasingQuality = modo == CostaFotografia.Borda.Rapida
                ? AntialiasingQuality.Low : AntialiasingQuality.Medium;
            cameraData.resetHistory = modo == CostaFotografia.Borda.Temporal;
            if (modo == CostaFotografia.Borda.Temporal)
            {
                // Responder mais ao quadro atual em vez de acumular faróis/grades.
                var taa = cameraData.taaSettings;
                taa.baseBlendFactor = .72f;
                taa.jitterScale = .78f;
                taa.contrastAdaptiveSharpening = 0.28f;
                cameraData.taaSettings = taa;
            }
        }

        internal void UpdateFocus(bool closeShot, Vector3 subject, float? aperture = null)
        {
            // Antes do primeiro plano de foco não há volume para desvanecer.
            if (!closeShot && focusVolume == null) return;
            var focoDoPlano = CostaFotografia.FocoDoPlano(closeShot, Application.isMobilePlatform,
                CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox, janelaModerna,
                Extreme || MemoriaPressionada, Preset, PressaoGrafica);
            bool enabled = focoDoPlano != CostaFotografia.Foco.Desligado &&
                cameraData.renderPostProcessing && volume != null &&
                (cameraData.volumeLayerMask.value & (1 << volume.gameObject.layer)) != 0;
            if (focusVolume == null)
            {
                if (!enabled)
                    return;
                GameObject stage = new("Cinematic Focus");
                stage.layer = volume.gameObject.layer;
                stage.transform.SetParent(camera.transform, false);
                focusVolume = stage.AddComponent<Volume>();
                focusVolume.isGlobal = true;
                focusVolume.priority = volume.priority + 1f;
                focusVolume.weight = 0f;
                focusProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                focusVolume.sharedProfile = focusProfile;
                depthOfField = focusProfile.Add<DepthOfField>(true);
            }

            bool corte = corteNoQuadro == Time.frameCount;
            if (corte)
            {
                proximaMedicaoDeFoco = 0f;
                // Reinício direto ao foco novo: nenhuma moldura com foco no plano antigo.
                focusVolume.weight = enabled ? 1f : 0f;
            }
            float step = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .1f);
            if (enabled)
            {
                float abertura = Mathf.Clamp(aperture ?? 11f, 2.8f, 22f);
                float distance;
                if (aperture.HasValue)
                {
                    if (Time.unscaledTime >= proximaMedicaoDeFoco || focusVolume.weight <= 0f || corte)
                    {
                        alvoFoto = Mathf.Min(camera.farClipPlane, 150f);
                        Transform view = camera.transform;
                        if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, alvoFoto,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            alvoFoto = Mathf.Max(.4f, hit.distance);
                        proximaMedicaoDeFoco = Time.unscaledTime + .10f;
                    }
                    distance = alvoFoto;
                }
                else
                {
                    Transform view = camera.transform;
                    distance = Mathf.Clamp(Vector3.Dot(subject - view.position, view.forward), .4f, 18f);
                }
                depthOfField.focusDistance.value = corte || focusVolume.weight <= 0f ? distance :
                    Mathf.Lerp(depthOfField.focusDistance.value, distance, 1f - Mathf.Exp(-8f * step));
                if (focoDoPlano == CostaFotografia.Foco.Fundo)
                {
                    depthOfField.mode.value = DepthOfFieldMode.Gaussian;
                    // Gaussian nativo desfoca só o fundo. Começa após o rosto para evitar
                    // apagar a fala e não requisita o kernel de disco Bokeh no celular.
                    float foco = depthOfField.focusDistance.value;
                    depthOfField.gaussianStart.value = foco + Mathf.Max(1.2f, foco * .28f);
                    depthOfField.gaussianEnd.value = depthOfField.gaussianStart.value + Mathf.Max(7f, foco * 1.4f);
                    depthOfField.gaussianMaxRadius.value = Mathf.Lerp(.82f, .42f, Mathf.InverseLerp(2.8f, 22f, abertura));
                    depthOfField.highQualitySampling.value = false;
                }
                else
                {
                    depthOfField.mode.value = DepthOfFieldMode.Bokeh;
                    depthOfField.aperture.value = abertura;
                    depthOfField.focalLength.value = aperture.HasValue ? 42f : 32f;
                }
            }

            focusVolume.weight = Mathf.MoveTowards(focusVolume.weight, enabled ? 1f : 0f, 5f * step);
            depthOfField.active = focusVolume.weight > 0f;
        }

        internal void UpdateMotionBlur(bool inGameplay)
        {
            // Só o padrão automático e o vetor de objetos dependem da cadência.
            // Mesmo desligado, limpe a força deixada pela câmera no último quadro.
            int pressao = PressaoGrafica;
            int alvo = inGameplay && !desfoquePersonalizado &&
                CostaDesfoque.AutomaticoPossivel(Preset, pressao, Extreme, PerfilLeveDoLauncher)
                ? PracticalTarget : 0;
            int percentual = CostaDesfoque.Percentual(alvo, Preset, pressao, Extreme,
                PerfilLeveDoLauncher, desfoquePersonalizado, MotionBlurPercent);
            bool enabled = inGameplay && percentual > 0 && MotionBlurSupported &&
                weatherVolume != null && weatherVolume.weight > 0f && corteNoQuadro != Time.frameCount;
            // Não confundir o blur barato da câmera com o efeito novo: no
            // desktop subtraímos os vetores da câmera e desfocamos objetos móveis.
            bool objetos = enabled && MotionBlurPorObjeto;
            if (objetos && desfoquePersonalizado)
                alvo = PracticalTarget;
            HarborAtmosphereFeature.SetObjectBlur(camera, objetos
                ? CostaFotografia.DesfoqueObjetos(percentual, alvo, false) : 0f);
            bool cameraApenas = enabled && !objetos && MotionBlurLeve && pressao < 3;
            if (motionBlur == null)
            {
                if (!cameraApenas)
                    return;
                motionBlur = weatherProfile.Add<MotionBlur>(true);
                motionBlur.mode.value = MotionBlurMode.CameraOnly;
            }
            motionBlur.active = cameraApenas;
            motionBlur.intensity.value = cameraApenas ? percentual * .0016f : 0f;
            if (!cameraApenas) return;
            motionBlur.quality.value = MotionBlurQuality.Low;
            motionBlur.clamp.value = .018f;
        }

        internal void Release()
        {
            Application.lowMemory -= AoReceberAvisoDeMemoria;
            temperatura.Dispose();
            HarborAtmosphereFeature.SetObjectBlur(camera, 0f);
            HarborAtmosphereFeature.MeterPaused = originalMeterPaused;
            QualitySettings.streamingMipmapsActive = streamingOriginal;
            QualitySettings.streamingMipmapsMemoryBudget = orcamentoMipsOriginal;
            QualitySettings.streamingMipmapsMaxLevelReduction = reducaoMipsOriginal;
            QualitySettings.streamingMipmapsMaxFileIORequests = leiturasMipsOriginais;
            if (weatherVolume != null)
                Object.Destroy(weatherVolume.gameObject);
            if (weatherProfile != null)
            {
                Object.Destroy(weatherBloom);
                Object.Destroy(weatherTonemap);
                Object.Destroy(weatherColor);
                Object.Destroy(balancoDeBranco);
                Object.Destroy(faixasDeLuz);
                Object.Destroy(tonsDaCosta);
                Object.Destroy(weatherVignette);
                Object.Destroy(motionBlur);
                Object.Destroy(weatherProfile);
            }
            if (focusVolume != null)
                Object.Destroy(focusVolume.gameObject);
            if (depthOfField != null)
                Object.Destroy(depthOfField);
            if (focusProfile != null)
                Object.Destroy(focusProfile);
            Flush();
            if (volume != null)
                volume.sharedProfile = originalVolume;
            if (cameraData != null)
            {
                cameraData.antialiasing = originalAA;
                cameraData.antialiasingQuality = originalAAQuality;
                cameraData.taaSettings = originalTaa;
                cameraData.resetHistory = originalAA == AntialiasingMode.TemporalAntiAliasing;
            }
            if (camera != null)
                camera.allowMSAA = originalMsaa;
            daylight.Release();
            RestorePipeline();
        }

        private void SetupPipeline()
        {
            // SetQualityLevel swapped the renderer/Volume as well as changing visible controls.
            // Keep one tested renderer family per platform for an entire play session.
            originalMipLimit = QualitySettings.globalTextureMipmapLimit;
            originalAnisotropic = QualitySettings.anisotropicFiltering;
            originalLodBias = QualitySettings.lodBias;
            originalAtmosphereEnabled = HarborAtmosphereFeature.Enabled;
            originalAtmosphereReduced = HarborAtmosphereFeature.Reduced;
            originalAtmosphereRefined = HarborAtmosphereFeature.Refined;
            janelaOriginal = Shader.GetGlobalFloat(JanelaEconomica);
            originalPipeline = QualitySettings.renderPipeline;
            bool mobileRenderer = Application.isMobilePlatform;
            int baseLevel = Mathf.Clamp(mobileRenderer ? 1 : 2, 0, QualitySettings.names.Length - 1);
            presetLodBias = QualitySettings.lodBias;
            RenderPipelineAsset stableAsset = QualitySettings.GetRenderPipelineAssetAt(baseLevel)
                ?? originalPipeline ?? GraphicsSettings.defaultRenderPipeline;
            if (stableAsset is UniversalRenderPipelineAsset authored)
            {
                pipeline = Object.Instantiate(authored);
                pipeline.name = authored.name + " (runtime)";
                pipeline.hideFlags = HideFlags.DontSave;
                // Always safe for GPU/API combinations where the high tier previously
                // enabled indirect rendering. An explicit future opt-in can benchmark it.
                pipeline.gpuResidentDrawerMode = GPUResidentDrawerMode.Disabled;
                pipeline.gpuResidentDrawerEnableOcclusionCullingInCameras = false;
#if UNITY_WSA
                pipeline.useSRPBatcher = false;
#endif
            }
            oclusao = new CostaOclusaoPipelines(pipeline, camera);
            featureMode = !mobileRenderer && HarborAtmosphereFeature.Supported
                ? VolumeFeatureMode.Desktop : VolumeFeatureMode.Off;
            ApplySettings();
            if (pipeline != null)
                QualitySettings.renderPipeline = pipeline;
            canMeasureGpu = pipeline != null && FrameTimingManager.IsFeatureEnabled();
        }

        private void RestorePipeline()
        {
            CostaEntradasDaCamera.Liberar(camera);
            oclusao?.Restaurar();
            hdrpRayTracing?.Release();
            hdrpRayTracing = null;
            QualitySettings.lodBias = originalLodBias;
            QualitySettings.globalTextureMipmapLimit = originalMipLimit;
            QualitySettings.anisotropicFiltering = originalAnisotropic;
            HarborAtmosphereFeature.Enabled = originalAtmosphereEnabled;
            HarborAtmosphereFeature.Reduced = originalAtmosphereReduced;
            HarborAtmosphereFeature.Refined = originalAtmosphereRefined;
            Shader.SetGlobalFloat(JanelaEconomica, janelaOriginal);
            if (pipeline == null)
                return;
            if (QualitySettings.renderPipeline == pipeline)
                QualitySettings.renderPipeline = originalPipeline;
            Object.Destroy(pipeline);
            pipeline = null;
        }

        private void ApplySettings()
        {
            ApplyTextures();
            ApplyDynamic();
            if (volume != null)
                volume.sharedProfile = originalVolume;
            ApplyHdrpRayTracing();
            AtualizarAntisserrilhado(false, camera.rect.width < .99f || camera.rect.height < .99f);
        }

        private void ApplyShadows()
        {
            if (pipeline == null)
            {
                if (GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.HighDefinition.HDRenderPipelineAsset)
                {
                    bool hdrpLigada = !Extreme && !PerfilLeveDoLauncher && ShadowQuality > 0;
                    daylight.ConfigurarSombras(hdrpLigada, true, hdrpLigada && ShadowQuality >= 4, SoftShadowQuality.Medium);
                }
                return;
            }
            bool mobile = Application.isMobilePlatform || (xboxDaSessao && !XboxQualidadeDesktop);
            int gpuTier = GpuTierAtivo;
            int reduction = mobile ? (gpuTier + 1) / 2 : gpuTier / 3;
            int nivel = Extreme || PerfilLeveDoLauncher ? 0 : Mathf.Max(0, ShadowQuality - reduction);
            var shadow = Shadows[nivel];
            memoriaDaSombra = MemoriaPressionada;
            bool dupla = vistaSecundaria != null;
            var limite = CostaLuzDetalhe.OrcamentoSombraDaRua(shadow.Distance, shadow.Resolution,
                shadow.Cascades, dupla, memoriaDaSombra, gpuTier);
            var atlas = CostaLuzDaRua.Atlas(limite.Distancia, limite.Lado, limite.Faixas,
                camera.farClipPlane, mobile);

            // O orçamento roda várias vezes. Não reatribuir a topologia
            // do atlas enquanto a configuração da sombra for a mesma.
            if (!Mathf.Approximately(pipeline.shadowDistance, atlas.Alcance)) pipeline.shadowDistance = atlas.Alcance;
            if (pipeline.mainLightShadowmapResolution != atlas.Lado) pipeline.mainLightShadowmapResolution = atlas.Lado;
            if (pipeline.shadowCascadeCount != atlas.Faixas) pipeline.shadowCascadeCount = atlas.Faixas;
            if (!Mathf.Approximately(pipeline.shadowDepthBias, atlas.Profundidade)) pipeline.shadowDepthBias = atlas.Profundidade;
            if (!Mathf.Approximately(pipeline.shadowNormalBias, atlas.Normal)) pipeline.shadowNormalBias = atlas.Normal;
            if (atlas.Faixas == 2 && !Mathf.Approximately(pipeline.cascade2Split, atlas.Divisao.x))
                pipeline.cascade2Split = atlas.Divisao.x;
            if (atlas.Faixas == 4 && pipeline.cascade4Split != atlas.Divisao) pipeline.cascade4Split = atlas.Divisao;
            if (!Mathf.Approximately(pipeline.cascadeBorder, atlas.Borda)) pipeline.cascadeBorder = atlas.Borda;
            bool ligada = atlas.Alcance > 0 && pipeline.supportsMainLightShadows;
            bool suave = ligada && pipeline.supportsSoftShadows && atlas.Lado >= 1024 && gpuTier < 4;
            daylight.ConfigurarSombras(ligada, suave, !mobile && !dupla && suave && atlas.Faixas == 4 && gpuTier < 2,
                !suave || dupla || mobile || gpuTier >= 2 ? SoftShadowQuality.Low : SoftShadowQuality.Medium);
        }

        private void ApplyTextures()
        {
            AplicarOrcamentoDeTexturas();
            if (QualitySettings.globalTextureMipmapLimit != 3 - TextureQuality)
                QualitySettings.globalTextureMipmapLimit = 3 - TextureQuality;
            var filtro = TextureQuality >= 1 ? AnisotropicFiltering.Enable : originalAnisotropic;
            if (QualitySettings.anisotropicFiltering != filtro)
                QualitySettings.anisotropicFiltering = filtro;
        }

        private void AplicarOrcamentoDeTexturas()
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;
            // Mantenha a qualidade e os limites de mip escolhidos. No Xbox, a
            // proteção de memória pode apertar só a residência e a fila de I/O.
            bool adaptavel = AdaptiveResolution && !WorldLocked && Preset < MaxPreset;
            bool habilitar = adaptavel || streamingOriginal;
            var (teto, leituras) = orcamentoMips.Calcular(adaptavel, Application.isMobilePlatform,
                xboxDaSessao ? memoriaDoXbox.LimiteMiB : ramMiB, vramMiB,
                orcamentoMipsOriginal, leiturasMipsOriginais, MemoriaPressionada, Time.unscaledTime,
                protecaoXbox: xboxDaSessao);
            if (QualitySettings.streamingMipmapsMaxFileIORequests != leituras)
                QualitySettings.streamingMipmapsMaxFileIORequests = leituras;
            if (QualitySettings.streamingMipmapsActive != habilitar)
                QualitySettings.streamingMipmapsActive = habilitar;
            if (!Mathf.Approximately(QualitySettings.streamingMipmapsMemoryBudget, teto))
                QualitySettings.streamingMipmapsMemoryBudget = teto;
            int reducao = adaptavel ? 2 : reducaoMipsOriginal;
            if (QualitySettings.streamingMipmapsMaxLevelReduction != reducao)
                QualitySettings.streamingMipmapsMaxLevelReduction = reducao;
        }

        private void ApplyUpscaling() => ApplyUpscaling(ScaleLocked ? lockedRenderPercent :
            AdaptiveResolution ? AdaptiveScale(ResolutionPercent, GpuTierEscala, MinActualPercent, Application.isMobilePlatform, Extreme)
            : Mathf.Max(ResolutionPercent, MinActualPercent));

        private void ApplyUpscaling(int percent)
        {
            renderPercent = percent;
            if (pipeline == null)
                return;
            // Render targets are resized in discrete 5% bands. Avoid redundant URP writes
            // as CPU-only pressure changes, rather than reallocating at fractional steps.
            float scale = ActualPercent / 100f;
            if (!Mathf.Approximately(pipeline.renderScale, scale))
                pipeline.renderScale = scale;
            var filter = SelectUpscaling(FsrEnabled, FsrSupported, ActualPercent);
            if (pipeline.upscalingFilter != filter)
                pipeline.upscalingFilter = filter;
            if (filter == UpscalingFilterSelection.FSR)
            {
                float nitidez = CostaFotografia.NitidezFsr(percent, !janelaModerna);
                if (!pipeline.fsrOverrideSharpness) pipeline.fsrOverrideSharpness = true;
                if (!Mathf.Approximately(pipeline.fsrSharpness, nitidez)) pipeline.fsrSharpness = nitidez;
            }
        }

        internal static UpscalingFilterSelection SelectUpscaling(bool enabled, bool supported, int percent) =>
            enabled && supported && percent < 100 ? UpscalingFilterSelection.FSR : UpscalingFilterSelection.Linear;

        private static int RoundScale(float value) =>
            Mathf.RoundToInt(Mathf.Clamp(value, 0, 100) / ScaleStep) * ScaleStep;

        private void QueueSave()
        {
            if (PerfilLeveDoLauncher || PerfilDaSessao >= 0)
                return;
            if (desfoquePersonalizado) PlayerPrefs.SetInt(MotionBlurKey, MotionBlurPercent);
            PlayerPrefs.SetInt("CostaExtremePotato",Extreme ? 1 : 0);
            PlayerPrefs.SetInt("CostaLockScale",ScaleLocked ? 1 : 0);
            PlayerPrefs.SetInt("CostaLockedRenderPercent", lockedRenderPercent);
            PlayerPrefs.SetInt("CostaLockWorld",WorldLocked ? 1 : 0);
            PlayerPrefs.SetInt(PresetKey, Preset);
            PlayerPrefs.SetInt(PerfilCelularKey, PerfilCelular ? 1 : 0);
            PlayerPrefs.SetInt(ShadowKey, ShadowQuality);
            PlayerPrefs.SetInt(OclusaoKey, OclusaoPedida);
            PlayerPrefs.SetInt(TextureKey, TextureQuality);
            PlayerPrefs.SetInt(ScaleKey, ResolutionPercent);
            PlayerPrefs.SetInt(FsrKey, FsrEnabled ? 1 : 0);
            PlayerPrefs.SetInt(HdrpUpscalerKey, (int)HdrpUpscaler);
            PlayerPrefs.SetInt("CostaRayTracing", RayTracingEnabled ? 1 : 0);
            PlayerPrefs.SetInt("CostaPathTracing", PathTracingEnabled ? 1 : 0);
            PlayerPrefs.SetInt(AdaptiveKey, AdaptiveResolution ? 1 : 0);
            PlayerPrefs.SetInt(DistanceKey, Distance);
            saveAt = Time.realtimeSinceStartupAsDouble + 0.5;
        }
    }
}
