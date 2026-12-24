using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace CostaLivre
{
    internal sealed class CostaHdrpRayTracing
    {
        internal enum HdrpUpscalerMode
        {
            Off = 0,
            STP = 1,
            FSR2 = 2,
            FSR3External = 3
        }

        internal static bool HdrpAtivo => GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset;
        internal static bool RayTracingAtivo { get; private set; }
        internal static bool PathTracingAtivo { get; private set; }

        private GameObject volumeObject;
        private Volume volume;
        private VolumeProfile profile;
        private GlobalIllumination globalIllumination;
        private ScreenSpaceReflection reflections;
        private ScreenSpaceAmbientOcclusion ambientOcclusion;
        private ContactShadows contactShadows;
        private PathTracing pathTracing;
        private Tonemapping tonemapping;
        private Bloom bloom;
        private ChromaticAberration chromaticAberration;

        internal bool OwnsVolume(Volume candidate) => candidate != null && candidate == volume;

        internal void Aplicar(Camera camera, bool rtAtivo, bool ptAtivo, bool ultra, HdrpUpscalerMode upscaler)
        {
            bool hdrp = HdrpAtivo;
            bool rtEfetivo = hdrp && rtAtivo;
            bool ptEfetivo = rtEfetivo && ptAtivo;
            RayTracingAtivo = rtEfetivo;
            PathTracingAtivo = ptEfetivo;

            if (!hdrp)
            {
                if (volume != null)
                    volume.weight = 0f;
                return;
            }

            GarantirVolume();
            volume.weight = 1f;

            bool rtTempoReal = rtEfetivo && !ptEfetivo;

            globalIllumination.enable.Override(rtTempoReal);
            globalIllumination.tracing.Override(RayCastingMode.RayTracing);
            globalIllumination.mode.Override(ultra ? RayTracingMode.Quality : RayTracingMode.Performance);
            globalIllumination.bounceCount.Override(2);
            globalIllumination.denoise = true;
            globalIllumination.halfResolutionDenoiser = !ultra;
            globalIllumination.secondDenoiserPass = true;

            reflections.enabled.Override(rtTempoReal);
            reflections.enabledTransparent.Override(rtTempoReal);
            reflections.tracing.Override(RayCastingMode.RayTracing);
            reflections.mode.Override(RayTracingMode.Quality);
            reflections.bounceCount.Override(2);
            reflections.minSmoothness = 0.28f;
            reflections.smoothnessFadeStart = 0.40f;
            reflections.denoise = true;

            ambientOcclusion.intensity.Override(rtTempoReal ? 0.75f : 0f);
            ambientOcclusion.rayTracing.Override(rtTempoReal);
            ambientOcclusion.radius.Override(1.5f);
            ambientOcclusion.sampleCount = 4;
            ambientOcclusion.denoise = true;

            contactShadows.enable.Override(rtTempoReal);
            contactShadows.length.Override(0.15f);
            contactShadows.sampleCount = 12;

            pathTracing.enable.Override(ptEfetivo);
            pathTracing.maximumSamples.Override(512);
            pathTracing.minimumDepth.Override(2);
            pathTracing.maximumDepth.Override(6);
            pathTracing.maximumIntensity.Override(8f);
            pathTracing.skyImportanceSampling.Override(SkyImportanceSamplingMode.On);
#if UNITY_64 && ENABLE_UNITY_DENOISING_PLUGIN && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)
            bool nvidia = SystemInfo.graphicsDeviceVendor != null &&
                SystemInfo.graphicsDeviceVendor.IndexOf("NVIDIA", System.StringComparison.OrdinalIgnoreCase) >= 0;
            pathTracing.denoising.Override(nvidia ? HDDenoiserType.Optix : HDDenoiserType.OpenImageDenoise);
            pathTracing.useAOVs.Override(true);
            pathTracing.temporal.Override(true);
            pathTracing.separateVolumetrics.Override(true);
#endif

            tonemapping.mode.Override(TonemappingMode.ACES);

            bloom.intensity.Override(0.28f);
            bloom.threshold.Override(1.1f);
            bloom.scatter.Override(0.72f);

            chromaticAberration.intensity.Override(0.06f);

            ConfigurarCamera(camera, ultra, upscaler);
        }

        private void GarantirVolume()
        {
            if (volume != null && profile != null)
                return;

            volumeObject = new GameObject("Costa HDRP RayTracing Volume")
            {
                hideFlags = HideFlags.DontSave
            };
            volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 100f;
            volume.weight = 1f;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "CostaHdrpRayTracingProfile";
            profile.hideFlags = HideFlags.DontSave;
            volume.sharedProfile = profile;

            globalIllumination = profile.Add<GlobalIllumination>(true);
            reflections = profile.Add<ScreenSpaceReflection>(true);
            ambientOcclusion = profile.Add<ScreenSpaceAmbientOcclusion>(true);
            contactShadows = profile.Add<ContactShadows>(true);
            pathTracing = profile.Add<PathTracing>(true);
            tonemapping = profile.Add<Tonemapping>(true);
            bloom = profile.Add<Bloom>(true);
            chromaticAberration = profile.Add<ChromaticAberration>(true);
        }

        private static void ConfigurarCamera(Camera camera, bool ultra, HdrpUpscalerMode upscaler)
        {
            if (camera == null)
                return;

            if (!camera.TryGetComponent(out HDAdditionalCameraData hdCam))
                hdCam = camera.gameObject.AddComponent<HDAdditionalCameraData>();

            hdCam.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            hdCam.taaSharpenStrength = 0.35f;
            hdCam.TAAQuality = ultra
                ? HDAdditionalCameraData.TAAQualityLevel.High
                : HDAdditionalCameraData.TAAQualityLevel.Medium;

            bool dynRes = upscaler != HdrpUpscalerMode.Off;
            camera.allowDynamicResolution = dynRes;
            hdCam.allowDynamicResolution = dynRes;
            hdCam.allowDeepLearningSuperSampling = false;
            hdCam.allowFidelityFX2SuperResolution =
                upscaler == HdrpUpscalerMode.FSR2 || upscaler == HdrpUpscalerMode.FSR3External;
        }

        internal void Release()
        {
            RayTracingAtivo = false;
            PathTracingAtivo = false;

            if (volumeObject != null)
            {
                Object.Destroy(volumeObject);
                volumeObject = null;
            }
            volume = null;
            if (profile != null)
            {
                Object.Destroy(profile);
                profile = null;
            }
            globalIllumination = null;
            reflections = null;
            ambientOcclusion = null;
            contactShadows = null;
            pathTracing = null;
            tonemapping = null;
            bloom = null;
            chromaticAberration = null;
        }
    }
}
