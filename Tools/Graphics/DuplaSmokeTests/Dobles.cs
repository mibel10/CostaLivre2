// Dublês de Unity e do RenderGraph. Não compilam nem executam shaders.
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Experimental.Rendering;

namespace UnityEngine {
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField : Attribute {}
    public enum CameraType { Game, Reflection }
    public enum FilterMode { Point,Bilinear }
    public record struct Vector4(float x,float y,float z,float w){public static Vector4 zero=>default;}
    public record struct Vector3(float x,float y,float z);
    public record struct Rect(float x,float y,float width,float height);
    public class Transform { public Vector3 position; }
    public class Camera {
        static int total;
        readonly int id=++total;
        public CameraType cameraType;
        public int cullingMask = -1;
        public Rect rect=new(0,0,1,1);
        public bool orthographic,stereoEnabled;
        public object targetTexture;
        readonly Transform posicao = new();
        public static int leiturasDoTransform;
        public Transform transform { get { ++leiturasDoTransform; return posicao; } }
        public string tag="Untagged";
        public readonly UnityEngine.Rendering.Universal.UniversalAdditionalCameraData dados=new();
        public int GetInstanceID()=>id;
        public bool CompareTag(string tag)=>tag==this.tag;
        public static implicit operator bool(Camera obj)=>obj!=null;
        public bool TryGetComponent(out UnityEngine.Rendering.Universal.UniversalAdditionalCameraData resultado){resultado=dados;return true;}
    }
    public static class Application { public static bool isMobilePlatform; }
    public static class RenderSettings { public static bool fog; }
    public class Shader {
        public bool isSupported=true;
        public static int PropertyToID(string n)=>n.GetHashCode();
        static readonly Dictionary<int,Vector4> vectors=new();
        public static Vector4 GetGlobalVector(int id)=>vectors.GetValueOrDefault(id);
        public static void SetGlobalVector(int id,Vector4 value)=>vectors[id]=value;
        static readonly Dictionary<int,float> escalares=new();
        public static void SetGlobalFloat(int id,float value)=>escalares[id]=value;
        public static float GetGlobalFloat(int id)=>escalares.GetValueOrDefault(id);
    }
    public class Material {}
    public class RenderTexture {
        public bool Created=true,CanCreate=true;
        public float Data;
        public bool IsCreated()=>Created;
        public bool Create() { Created=CanCreate; return Created; }
    }
    public static class Time { public static int frameCount; public static float unscaledDeltaTime=1/60f; }
    public static class Mathf {
        public static float Clamp01(float f)=>Math.Clamp(f,0f,1f);
        public static float Min(float a,float b)=>Math.Min(a,b);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static int Max(int a,int b)=>Math.Max(a,b);
    }
    public static class SystemInfo {
        public static int leiturasDoHardware;
        static int sm=60, ram=16384, vram=4096;
        public static int graphicsShaderLevel { get { ++leiturasDoHardware; return sm; } set => sm=value; }
        public static int systemMemorySize { get { ++leiturasDoHardware; return ram; } set => ram=value; }
        public static int graphicsMemorySize { get { ++leiturasDoHardware; return vram; } set => vram=value; }
        public static GraphicsDeviceType graphicsDeviceType=GraphicsDeviceType.Direct3D11;
        public static bool IsFormatSupported(GraphicsFormat f,GraphicsFormatUsage u)=>true;
    }
}
namespace UnityEngine.Experimental.Rendering {
    public enum GraphicsFormat { R16G16B16A16_SFloat }
    public enum GraphicsFormatUsage { Render,Sample,Linear }
}
namespace UnityEngine.Rendering {
    public enum DepthBits{None}
    public enum MSAASamples{None}
    public enum AccessFlags{WriteAll}
    public class RTHandle {
        public RenderTexture rt = new();
        public void Release(){ rt.Created=false; RTHandles.Ativos--; }
    }
    public static class RTHandles {
        public static int Ativos;
        public static RTHandle Alloc(int w,int h,GraphicsFormat colorFormat,FilterMode filterMode,string name) {
            Ativos++;
            return new();
        }
    }
    public class ContextContainer {
        private readonly Dictionary<Type,object> dict=new();
        public void Set<T>(T t)=>dict[typeof(T)]=t;
        public T Get<T>()=>(T)dict[typeof(T)];
    }
    public enum GraphicsDeviceType { Null,Direct3D11 }
    public struct ScriptableRenderContext {}
    public static class RenderPipelineManager {
        public static event Action<ScriptableRenderContext,Camera> beginCameraRendering,endCameraRendering;
        public static void Begin(Camera v)=>beginCameraRendering?.Invoke(default,v);
        public static void End(Camera v)=>endCameraRendering?.Invoke(default,v);
    }
    public static class GraphicsSettings {
        public static object currentRenderPipeline=new Universal.UniversalRenderPipelineAsset();
        public static T GetRenderPipelineSettings<T>() where T:class=>null;
    }
    public static class CoreUtils {
        public static Material CreateEngineMaterial(Shader x)=>new();
        public static void Destroy(Material x){}
    }
    public static class Blitter {
        public static void BlitTexture(RasterCommand cmd,TextureHandle source,Vector4 unused,Material m,int pass) {
            Vector4 pars=cmd.Params;
            switch(pass) {
                case 0:
                    float previous=pars.y>.5f?cmd.History.rt.Data:0f;
                    previous=float.IsFinite(previous)?Math.Clamp(previous,-.68f,.64f):0f;
                    float value=pars.y<=.5f?Math.Clamp(cmd.Graph.TargetEv,-.48f,.34f):
                        pars.z>.5f?previous:previous+(cmd.Graph.TargetEv-previous)*(1-MathF.Exp(-pars.x*(cmd.Graph.TargetEv<previous?5.4f:1.25f)));
                    cmd.Target.rt.Data=(float)(Half)value;
                    cmd.Graph.MeterWrites++;
                    break;
                case 1:
                    cmd.Graph.FogWrites++;
                    break;
                case 2:
                    cmd.Graph.CompositeWrites++;
                    cmd.Graph.Ev=cmd.Meter.rt.Data;
                    break;
            }
        }
    }
}
namespace UnityEngine.Rendering.RenderGraphModule {
    using UnityEngine;
    public class RenderGraphSettings { public bool enableRenderCompatibilityMode; }
    public readonly record struct TextureHandle(RenderTexture rt) {
        public static TextureHandle nullHandle=>default;
        public bool IsValid()=>rt!=null;
    }
    public class DefaultResources {
        public TextureHandle blackTexture { get; }=new(new RenderTexture());
    }
    public struct Desc {
        public bool bindTextureMS,clearBuffer;
        public int width,height;
        public string name;
        public MSAASamples msaaSamples;
        public DepthBits depthBufferBits;
        public GraphicsFormat colorFormat;
        public FilterMode filterMode;
    }
    public class RenderGraph {
        public readonly DefaultResources defaultResources=new();
        public int UnsafeImports;
        public float TargetEv,Ev;
        public int MeterWrites,FogWrites,CompositeWrites,PreviousReads;
        public TextureHandle ImportTexture(RTHandle h) {
            if (!h.rt.IsCreated()) UnsafeImports++;
            return new TextureHandle(h.rt);
        }
        public Desc GetTextureDesc(TextureHandle h)=>new(){width=1280,height=720};
        public TextureHandle CreateTexture(Desc d)=>new(new RenderTexture());
        public Builder<T> AddRasterRenderPass<T>(string name,out T data) where T:class {
            data=(T)Activator.CreateInstance(typeof(T),true);
            return new Builder<T>(this,data);
        }
    }
    public class RasterCommand {
        public readonly RenderGraph Graph;
        public TextureHandle Target,History,Meter;
        public Vector4 Params;
        public RasterCommand(RenderGraph graph)=>Graph=graph;
        public void SetGlobalTexture(int id,TextureHandle t) {
            if(id=="_CostaExposureHistory".GetHashCode()){History=t;Graph.PreviousReads++;}
            if(id=="_CostaExposure".GetHashCode())Meter=t;
        }
        public void SetGlobalFloat(int id,float v){}
        public void SetGlobalVector(int id,Vector4 v)=>Params=v;
    }
    public struct RasterGraphContext { public RasterCommand cmd; }
    public class Builder<T> : IDisposable {
        readonly T data;
        readonly RasterCommand cmd;
        Action<T,RasterGraphContext> run;
        public Builder(RenderGraph graph,T data){this.data=data;cmd=new RasterCommand(graph);}
        public void UseTexture(TextureHandle h){}
        public void SetRenderAttachment(TextureHandle t,int i,AccessFlags f)=>cmd.Target=t;
        public void AllowGlobalStateModification(bool v){}
        public void SetRenderFunc(Action<T,RasterGraphContext> f)=>run=f;
        public void Dispose()=>run(data,new(){cmd=cmd});
    }
}
namespace UnityEngine.Rendering.Universal {
    using UnityEngine;
    public enum CameraRenderType{Base,Overlay}
    public enum CameraOverrideOption{UsePipelineSettings,On,Off}
    public class UniversalRenderPipelineAsset {}
    public class UniversalAdditionalCameraData {
        public CameraRenderType renderType;
        public bool renderPostProcessing=true;
        public CameraOverrideOption requiresDepthOption,requiresColorOption;
        public static implicit operator bool(UniversalAdditionalCameraData valor)=>valor!=null;
    }
    public static class CameraExtensions {
        public static UniversalAdditionalCameraData GetUniversalAdditionalCameraData(this Camera c)=>c.dados;
    }
    public enum RenderPassEvent{BeforeRenderingPostProcessing}
    [Flags] public enum ScriptableRenderPassInput{None=0,Depth=1,Motion=2}
    public class UniversalResourceData {
        public TextureHandle activeColorTexture=new(new RenderTexture());
        public TextureHandle cameraDepthTexture=new(new RenderTexture()),cameraColor,mainShadowsTexture,motionVectorColor;
        public bool isActiveTargetBackBuffer;
    }
    public class UniversalCameraData { public Camera camera=new(); }
    public class LegacyCameraData { public Camera camera=new();public bool postProcessEnabled=true; public CameraRenderType renderType; }
    public struct RenderingData { public LegacyCameraData cameraData; }
    public class ScriptableRenderer { public ScriptableRenderPass Pass; public void EnqueuePass(ScriptableRenderPass p)=>Pass=p; }
    public abstract class ScriptableRendererFeature {
        public abstract void Create();
        public abstract void AddRenderPasses(ScriptableRenderer renderer,ref RenderingData data);
        public void Liberar()=>Dispose(true);
        protected abstract void Dispose(bool disposing);
    }
    public abstract class ScriptableRenderPass {
        protected RenderPassEvent renderPassEvent;
        protected bool requiresIntermediateTexture;
        public void ConfigureInput(ScriptableRenderPassInput i){}
        public abstract void RecordRenderGraph(RenderGraph graph,ContextContainer frameData);
    }
}

namespace CostaLivre {
    internal static class CostaHudLayout {
        internal enum Plataforma{Padrao,Xbox}
        internal static Plataforma Atual;
    }
}

namespace CostaLivre {
    internal static class CostaSsrPisoFeature {
        internal const int Pronto=426867;
        internal static UnityEngine.Camera CameraDoPiso;
        internal static bool Disponivel=true;
    }
}
