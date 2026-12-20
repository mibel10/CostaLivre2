using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public enum CameraType { Game, SceneView, Reflection, Preview }
    public struct Rect
    {
        public float x, y, width, height;
    }
    public sealed class Camera
    {
        public CameraType cameraType;
        public object targetTexture;
        public bool stereoEnabled;
        public Rect rect = new() { width = 1, height = 1 };
        public Rendering.Universal.UniversalAdditionalCameraData Dados;
        public static bool operator !(Camera camera) => camera == null;
        public bool TryGetComponent(out Rendering.Universal.UniversalAdditionalCameraData dados) =>
            (dados = Dados) != null;
    }
}

namespace UnityEngine.Rendering
{
    public struct ScriptableRenderContext { }
    public static class RenderPipelineManager
    {
        public static event Action<ScriptableRenderContext, Camera> beginCameraRendering, endCameraRendering;
        public static void Iniciar(Camera camera) => beginCameraRendering?.Invoke(default, camera);
        public static void Terminar(Camera camera) => endCameraRendering?.Invoke(default, camera);
    }
}

namespace UnityEngine.Rendering.Universal
{
    public sealed class UniversalRenderPipelineAsset
    {
        public DadosRenderer[] rendererDataList;
    }
    public sealed class DadosRenderer
    {
        public readonly List<object> rendererFeatures = new();
    }
    public sealed class ScreenSpaceAmbientOcclusion
    {
        public string name;
        public bool isActive;
        public void SetActive(bool valor) => isActive = valor;
    }
    public enum CameraRenderType { Base, Overlay }
    public sealed class UniversalAdditionalCameraData
    {
        public CameraRenderType renderType;
    }
}
