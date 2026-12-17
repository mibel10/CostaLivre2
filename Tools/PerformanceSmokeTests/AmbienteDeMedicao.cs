using System;

// Somente no projeto .NET. O relógio, a tela e os contadores não consultam hardware.
namespace UnityEngine
{
    internal enum RuntimePlatform { Android, WindowsPlayer }
    internal static class Time
    {
        internal static int frameCount;
        internal static float realtimeSinceStartup;
        internal static double unscaledTimeAsDouble;
    }
    internal static class Application
    {
        internal static int targetFrameRate;
        internal static bool isEditor => false;
        internal static string version => "teste";
        internal static string unityVersion => "teste";
        internal static string buildGUID => "teste";
        internal static string persistentDataPath => throw new NotSupportedException("Teste sem exportação.");
        internal static RuntimePlatform platform;
        internal static bool isMobilePlatform => platform == RuntimePlatform.Android;
    }
    internal static class QualitySettings { internal static int vSyncCount; }
    internal static class Screen
    {
        internal static double Hz;
        internal static int width => 1280;
        internal static int height => 720;
        internal static int Leituras;
        internal readonly struct Resolucao
        {
            internal Resolucao refreshRateRatio => this;
            internal double value => Hz;
        }
        internal static Resolucao currentResolution { get { Leituras++; return default; } }
    }
    internal static class Mathf
    {
        internal static int RoundToInt(float n) => (int)MathF.Round(n);
        internal static float Clamp(float x, float a, float b) => Math.Clamp(x, a, b);
        internal static float MoveTowards(float atual, float alvo, float passo) =>
            Math.Abs(alvo - atual) <= passo ? alvo : atual + MathF.Sign(alvo - atual) * passo;
    }
    internal static class SystemInfo
    {
        internal static string graphicsDeviceName => "simulado";
        internal static string graphicsDeviceType => "simulado";
        internal static string processorType => "simulado";
        internal static int systemMemorySize => 4096;
    }
    internal sealed class Transform { internal Vector3 position => default; }
    internal readonly struct Vector3
    {
        public static Vector3 operator -(Vector3 a, Vector3 b) => default;
        internal float magnitude => 0;
    }
    internal static class JsonUtility
    {
        internal static string ToJson(object valor, bool identado) => throw new NotSupportedException();
    }
}

namespace UnityEngine.Profiling
{
    internal static class Profiler { internal static long GetTotalAllocatedMemoryLong() => 0; }
}

namespace Unity.Profiling
{
    internal enum ProfilerCategory { Render, Memory }
    internal readonly struct ProfilerRecorder
    {
        private readonly bool aberto;
        internal static bool MemoriaDisponivel, FalharAbertura;
        internal static int Aberturas, Encerramentos, Leituras;
        internal static long BytesDoProcesso;

        internal ProfilerRecorder(ProfilerCategory categoria, string nome, int capacidade)
        {
            if (categoria != ProfilerCategory.Memory || nome != "System Used Memory" || capacidade != 0)
                throw new ArgumentException("Esperado contador instantâneo do sistema, sem histórico.");
            if (FalharAbertura) throw new InvalidOperationException("Simula backend sem contador.");
            aberto = MemoriaDisponivel;
            Aberturas++;
        }

        internal static ProfilerRecorder StartNew(ProfilerCategory categoria, string nome, int capacidade) => default;
        internal bool Valid => aberto;
        internal int Count => 0;
        internal bool WrappedAround => false;
        internal long LastValue => 0;
        internal long CurrentValue { get { Leituras++; return BytesDoProcesso; } }
        internal void Dispose() { if (aberto) Encerramentos++; }
    }
}

namespace CostaLivre
{
    internal sealed class HarborGraphics
    {
        internal int PracticalTarget => CostaPressaoDeQuadro.AlvoAndroid(UnityEngine.Application.targetFrameRate);
        internal bool FsrEnabled => false;
        internal bool FsrAplicado => false;
        internal bool ScaleLocked => false;
        internal bool WorldLocked => false;
        internal int Preset => 1;
        internal int ShadowQuality => 1;
        internal int TextureQuality => 1;
        internal bool AdaptiveResolution => true;
        internal int ResolutionPercent => 100;
        internal int Distance => 120;
        internal int DesfoqueDoPerfilPara(int fps) => 0;
        internal bool Extreme => false;
        internal int JanelaMedida { get; set; }
        internal int ActualPercent => 100;
        internal bool MemoriaPressionada => false;
        internal int WorldTier => 0;
        internal int PressaoGrafica => 0;
        internal double CpuMs { get; set; }
        internal double GpuMs { get; set; }
    }

    internal sealed class CostaVehicle { internal int VisualStyle => 0; internal float Speed => 0; }
    internal sealed class CostaInteriors { internal int LoadedFloors => 0; }
    internal static class CostaNpcReactions { internal static (int Count, int _) Active => default; }
}
