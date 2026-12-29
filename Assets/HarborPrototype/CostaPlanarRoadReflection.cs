using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    // Reflexão planar inteligente para ruas molhadas (Y = 0).
    // Roda somente quando o asfalto está molhado em High/Ultra (PC/Xbox desktop),
    // com fallback automático para SSR e reflexos analíticos nos demais modos.
    internal sealed class CostaPlanarRoadReflection : System.IDisposable
    {
        private static readonly int RoadTexId = Shader.PropertyToID("_CostaPlanarRoadTex");
        private static readonly int RoadWeightId = Shader.PropertyToID("_CostaPlanarRoadWeight");

        private Camera reflectionCamera;
        private RenderTexture reflectionTexture;
        private readonly UniversalRenderPipeline.SingleCameraRequest request = new();
        private int currentWidth;
        private int currentHeight;
        private float nextCaptureAt;
        private bool blockedByError;
        private bool activePublished;

        internal void Tick(Camera viewer, float wetness, int preset, bool blocked)
        {
            bool urpAtivo = GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset;
            bool allowed = urpAtivo && !blocked && !blockedByError && preset >= 3 && wetness >= 0.08f &&
                !Application.isMobilePlatform &&
                CostaHudLayout.Atual != CostaHudLayout.Plataforma.Android &&
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                viewer != null && viewer.enabled && viewer.pixelWidth > 0 && viewer.pixelHeight > 0 &&
                viewer.transform.position.y > 0.15f;

            if (!allowed)
            {
                if (activePublished)
                {
                    Shader.SetGlobalFloat(RoadWeightId, 0f);
                    activePublished = false;
                }
                if (reflectionTexture != null && (blocked || preset < 3 || wetness < 0.02f))
                    ReleaseTexture();
                return;
            }

            float weight = Mathf.SmoothStep(0.08f, 0.55f, wetness);
            float now = Time.unscaledTime;
            float interval = preset >= HarborGraphics.MaxPreset ? 1f / 60f : 1f / 30f;
            if (reflectionTexture != null && activePublished && now < nextCaptureAt)
            {
                Shader.SetGlobalFloat(RoadWeightId, weight);
                return;
            }
            nextCaptureAt = now + interval;

            int targetW = preset >= HarborGraphics.MaxPreset ? 512 : 384;
            int targetH = preset >= HarborGraphics.MaxPreset ? 288 : 216;
            if (reflectionTexture == null || currentWidth != targetW || currentHeight != targetH || !reflectionTexture.IsCreated())
            {
                ReleaseTexture();
                reflectionTexture = new RenderTexture(targetW, targetH, 16, RenderTextureFormat.DefaultHDR)
                {
                    name = "Costa planar wet road reflection",
                    useMipMap = false,
                    wrapMode = TextureWrapMode.Clamp,
                    filterMode = FilterMode.Bilinear
                };
                if (!reflectionTexture.Create())
                {
                    ReleaseTexture();
                    blockedByError = true;
                    Shader.SetGlobalFloat(RoadWeightId, 0f);
                    activePublished = false;
                    return;
                }
                currentWidth = targetW;
                currentHeight = targetH;
            }

            EnsureCamera(viewer);
            try
            {
                RenderPlanar(viewer);
                Shader.SetGlobalTexture(RoadTexId, reflectionTexture);
                Shader.SetGlobalFloat(RoadWeightId, weight);
                activePublished = true;
            }
            catch (System.Exception erro)
            {
                blockedByError = true;
                ReleaseTexture();
                Shader.SetGlobalFloat(RoadWeightId, 0f);
                activePublished = false;
                Debug.LogWarning("Costa: reflexo planar da rua desativado (" + erro.GetType().Name + ").");
            }
        }

        private void EnsureCamera(Camera viewer)
        {
            if (reflectionCamera != null) return;
            var obj = new GameObject("Costa planar road camera") { hideFlags = HideFlags.HideAndDontSave };
            reflectionCamera = obj.AddComponent<Camera>();
            reflectionCamera.enabled = false;
            var data = reflectionCamera.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.antialiasing = AntialiasingMode.None;
        }

        private void RenderPlanar(Camera viewer)
        {
            Vector3 planePos = Vector3.zero;
            Vector3 planeNormal = Vector3.up;
            Matrix4x4 reflection = CostaMirrors.ReflectionMatrix(planePos, planeNormal);
            Matrix4x4 view = viewer.worldToCameraMatrix * reflection;
            Transform camT = viewer.transform;
            reflectionCamera.transform.SetPositionAndRotation(
                reflection.MultiplyPoint(camT.position),
                Quaternion.LookRotation(reflection.MultiplyVector(camT.forward),
                    reflection.MultiplyVector(camT.up)));
            reflectionCamera.worldToCameraMatrix = view;
            reflectionCamera.fieldOfView = viewer.fieldOfView;
            reflectionCamera.aspect = viewer.aspect;
            reflectionCamera.nearClipPlane = viewer.nearClipPlane;
            reflectionCamera.farClipPlane = Mathf.Min(viewer.farClipPlane, 160f);
            reflectionCamera.cullingMask = viewer.cullingMask;
            reflectionCamera.clearFlags = viewer.clearFlags;
            reflectionCamera.backgroundColor = viewer.backgroundColor;
            reflectionCamera.allowHDR = true;
            reflectionCamera.allowMSAA = false;
            reflectionCamera.useOcclusionCulling = false;
            reflectionCamera.ResetProjectionMatrix();
            Vector3 clipPoint = view.MultiplyPoint(planePos + planeNormal * 0.04f);
            Vector3 clipNormal = view.MultiplyVector(planeNormal).normalized;
            reflectionCamera.projectionMatrix = reflectionCamera.CalculateObliqueMatrix(
                new Vector4(clipNormal.x, clipNormal.y, clipNormal.z, -Vector3.Dot(clipPoint, clipNormal)));

            bool previous = GL.invertCulling;
            try
            {
                request.destination = reflectionTexture;
                if (!RenderPipeline.SupportsRenderRequest(reflectionCamera, request))
                    throw new System.InvalidOperationException("URP recusou a captura planar");
                GL.invertCulling = !previous;
                RenderPipeline.SubmitRenderRequest(reflectionCamera, request);
            }
            finally
            {
                request.destination = null;
                reflectionCamera.targetTexture = null;
                GL.invertCulling = previous;
            }
        }

        private void ReleaseTexture()
        {
            if (reflectionTexture == null) return;
            reflectionTexture.Release();
            Object.Destroy(reflectionTexture);
            reflectionTexture = null;
            currentWidth = currentHeight = 0;
        }

        public void Dispose()
        {
            Shader.SetGlobalFloat(RoadWeightId, 0f);
            Shader.SetGlobalTexture(RoadTexId, null);
            activePublished = false;
            ReleaseTexture();
            if (reflectionCamera != null)
            {
                Object.Destroy(reflectionCamera.gameObject);
                reflectionCamera = null;
            }
        }
    }
}
