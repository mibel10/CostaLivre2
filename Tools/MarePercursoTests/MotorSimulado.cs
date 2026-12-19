// Piso plano e bloqueios injetáveis. Sem renderização, navegação, física ou áudio reais.
global using Object = UnityEngine.Object;
using System.Text.Json;
namespace UnityEngine
{
    public class Object { public static void Destroy(Object o) { if (o is GameObject g) g.SetActive(false); } }
    public class ScriptableObject { }
    public sealed class CreateAssetMenuAttribute : Attribute { public string menuName; }
    public sealed class SerializeField : Attribute { }
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public sealed class MinAttribute : Attribute { public MinAttribute(float v) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public sealed class TextAreaAttribute : Attribute { }
    public sealed class ContextMenuAttribute : Attribute { public ContextMenuAttribute(string text) { } }
    // Sem banco de áudio: o pedido termina sem clipe para testar a rota com legendas.
    public class ResourceRequest { public bool isDone => true; public object asset => null; }
    public static class Resources
    {
        public static T Load<T>(string path) where T : class => null;
        public static ResourceRequest LoadAsync<T>(string path) => new();
    }
    public static class Debug
    {
        public static void Log(object text, object context = null) { }
        public static void LogError(object text, object context = null) { }
        public static void LogWarning(object text) { }
    }
    // A estrutura e as gerações do ledger são as do jogo; o serializador é .NET.
    public static class JsonUtility
    {
        static readonly JsonSerializerOptions Config = new() { IncludeFields = true, IgnoreReadOnlyProperties = true };
        public static string ToJson<T>(T obj) => JsonSerializer.Serialize(obj, Config);
        public static T FromJson<T>(string value) => JsonSerializer.Deserialize<T>(value, Config);
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float sqrMagnitude => x*x + y*y;
        public static Vector2 operator -(Vector2 a, Vector2 b) => new(a.x-b.x, a.y-b.y);
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float sqrMagnitude => x*x + y*y + z*z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => magnitude > .00001f ? this/magnitude : zero;
        public static Vector3 right => new(1,0,0);
        public static Vector3 left => new(-1,0,0);
        public static bool operator ==(Vector3 a, Vector3 b) => (a-b).sqrMagnitude<1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a==b);
        public bool Equals(Vector3 v) => x.Equals(v.x) && y.Equals(v.y) && z.Equals(v.z);
        public override bool Equals(object other) => other is Vector3 v && Equals(v);
        public override int GetHashCode() => HashCode.Combine(x,y,z);
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 back => new(0, 0, -1);
        public static Vector3 forward => new(0, 0, 1);
        public static Vector3 zero => default;
        public static Vector3 one => new(1,1,1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator -(Vector3 a) => a * -1;
        public static Vector3 operator *(Vector3 a, float b) => new(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator /(Vector3 a, float b) => a * (1f/b);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new(a.x*b.x,a.y*b.y,a.z*b.z);
        public static float Dot(Vector3 a, Vector3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
        public static float Distance(Vector3 a, Vector3 b) => (a-b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a+(b-a)*Mathf.Clamp01(t);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) =>
            Distance(a,b) <= d ? b : a+(b-a).normalized*d;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v-n*Dot(v,n);
        public override string ToString() => $"({x}, {y}, {z})";
    }
    public readonly record struct Rect(float xMin, float yMin, float width, float height)
    {
        public float xMax => xMin + width;
        public float yMax => yMin + height;
        public Vector2 center => new(xMin+width/2f,yMin+height/2f);
        public bool Contains(Vector2 p) => xMin <= p.x && p.x < xMax && yMin <= p.y && p.y < yMax;
    }
    public partial struct Quaternion
    {
        internal Vector3 EulerAngles;
        public static Quaternion identity => default;
        public static Quaternion Euler(float x,float y,float z) => new(){ EulerAngles = new(x,y,z) };
        // Os adaptadores de portas e frete trabalham apenas com a guinada em piso plano.
        public static Quaternion operator *(Quaternion a, Quaternion b) => Euler(0,a.EulerAngles.y+b.EulerAngles.y,0);
        public static Vector3 operator *(Quaternion q,Vector3 p)
        {
            float t=q.EulerAngles.y*MathF.PI/180;
            return new(p.x*MathF.Cos(t)+p.z*MathF.Sin(t),p.y,p.z*MathF.Cos(t)-p.x*MathF.Sin(t));
        }
        public static Quaternion LookRotation(Vector3 v) => Euler(0,Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg,0);
        public static Quaternion RotateTowards(Quaternion a, Quaternion b, float d) => b;
        public static Quaternion FromToRotation(Vector3 a,Vector3 b) => default;
    }
    public static class Mathf
    {
        public const float PI = MathF.PI, Rad2Deg = 180f/MathF.PI;
        public static int Min(int a,int b) => Math.Min(a,b);
        public static int Max(int a,int b) => Math.Max(a,b);
        public static float Min(float a,float b) => Math.Min(a,b);
        public static float Max(float a,float b) => Math.Max(a,b);
        public static int Clamp(int a,int min,int max) => Math.Clamp(a,min,max);
        public static float Clamp(float a,float min,float max) => Math.Clamp(a,min,max);
        public static float Clamp01(float v) => Math.Clamp(v,0,1);
        public static float Abs(float a) => Math.Abs(a);
        public static float Repeat(float a,float b) => a-MathF.Floor(a/b)*b;
        public static float DeltaAngle(float a,float b) => Repeat(b-a+180f,360f)-180f;
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float Atan2(float a,float b) => MathF.Atan2(a,b);
        public static float Exp(float a) => MathF.Exp(a);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
        public static float InverseLerp(float a,float b,float v) => Clamp01((v-a)/(b-a));
        public static float MoveTowards(float a,float b,float d) => a + Math.Clamp(b-a,-d,d);
        public static float SmoothStep(float a,float b,float t) { t=Clamp01(t); return Lerp(a,b,t*t*(3f-2f*t)); }
    }
    public class GameObject : Object
    {
        public readonly Transform transform;
        public string name;
        public bool activeSelf = true;
        public bool activeInHierarchy => activeSelf && (transform.parent?.gameObject.activeInHierarchy ?? true);
        public GameObject(string name = "") { this.name = name; transform = new Transform{ gameObject = this }; }
        internal int Ativacoes;
        public void SetActive(bool b) { Ativacoes++; activeSelf = b; }
        public T AddComponent<T>() where T : Component,new() => new(){ gameObject = this };
        public T GetComponent<T>() where T : class => null;
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
    }
    public class Transform : Component
    {
        private Vector3 posicao;
        internal int Escritas;
        public Vector3 position { get => posicao; set { Escritas++; posicao = value; } }
        public Vector3 localScale = Vector3.one, forward = Vector3.forward;
        public Quaternion rotation;
        public Vector3 eulerAngles => rotation.EulerAngles;
        public Transform parent;
        public bool IsChildOf(Transform t) => this == t || parent?.IsChildOf(t) == true;
        public Vector3 TransformPoint(Vector3 p) => p+position;
        public void Rotate(Vector3 eixo,float graus) => rotation*=Quaternion.Euler(0,eixo.y*graus,0);
        public void SetParent(Transform p,bool keep) => parent=p;
        public void SetPositionAndRotation(Vector3 p,Quaternion q) { position=p; rotation=q; }
    }
    public class Renderer : Component { public object sharedMaterial; public Rendering.ShadowCastingMode shadowCastingMode; }
    public class Collider : Component
    {
        public bool enabled=true, isTrigger;
        public Bounds bounds;
        public object attachedRigidbody;
        public Vector3 ClosestPoint(Vector3 p) => p;
    }
    public class CapsuleCollider : Collider { public Vector3 center; public float radius=.35f, height=1.8f; }
    public struct Bounds { public bool Contains(Vector3 p) => false; public float SqrDistance(Vector3 p) => float.PositiveInfinity; }
    public readonly record struct Color(float r,float g,float b,float a=1f);
    public readonly record struct RaycastHit(Vector3 point, Vector3 normal, Collider collider)
    {
        public Transform transform => collider.transform;
    }
    public enum QueryTriggerInteraction { Ignore }
    public static partial class Physics
    {
        public const int DefaultRaycastLayers = 1;
        static readonly Collider Chao = new GameObject("piso").AddComponent<Collider>();
        public static bool SemPiso, Bloqueado;
        public static float PisoDoEnsaio;
        public static RaycastHit[] Foto = Array.Empty<RaycastHit>();
        public static void SyncTransforms() { }
        public static bool Raycast(Vector3 a,Vector3 d,float r,int m,QueryTriggerInteraction t) =>
            Raycast(a,d,out _,r,m,t);
        public static bool Raycast(Vector3 a,Vector3 d,out RaycastHit hit,float r,int m,QueryTriggerInteraction t)
        {
            float piso = PisoDoEnsaio;
#if CL2_QA_ESCOLTA_HOSPITAL
            // Rampa e lajes conhecidas. Não reproduz colisões nem a malha da Unity.
            var h = CostaLivre.CostaInteriorPlan.Hospital;
            if (h.Contains(a))
                piso = Math.Abs(a.x - h.StairX) < 1.2f && a.z >= h.StairStart && a.z <= h.StairEnd
                    ? h.Y(0) + CostaLivre.CostaInteriorPlan.Rise * Mathf.InverseLerp(h.StairStart, h.StairEnd, a.z)
                    : a.y >= h.Y(2) ? h.Y(2) : a.y >= h.Y(1) ? h.Y(1) : h.Y(0);
#endif
            hit = new(new(a.x,piso,a.z),Vector3.up,Chao);
            return !SemPiso && a.y >= piso && a.y - piso <= r && d.y < 0;
        }
        public static RaycastHit[] RaycastAll(Vector3 a,Vector3 d,float r,int m,QueryTriggerInteraction t) => Foto;
        public static bool Linecast(Vector3 a,Vector3 b,int m,QueryTriggerInteraction t) => Bloqueado;
        public static bool Linecast(Vector3 a,Vector3 b,out RaycastHit hit,int m,QueryTriggerInteraction t)
        { hit=default; return Bloqueado; }
        public static bool CapsuleCast(Vector3 a,Vector3 b,float r,Vector3 d,float dist,int m,QueryTriggerInteraction t) => Bloqueado;
        public static bool CheckCapsule(Vector3 a,Vector3 b,float r,int m,QueryTriggerInteraction t) => Bloqueado;
        public static int OverlapCapsuleNonAlloc(Vector3 a,Vector3 b,float r,Collider[] c,int m,QueryTriggerInteraction t)
        { if (!Bloqueado) return 0; c[0]=Chao; return 1; }
        public static int SphereCastNonAlloc(Vector3 a,float r,Vector3 d,RaycastHit[] h,float f,int m,QueryTriggerInteraction t) => 0;
    }
    public static class Application
    {
        public static bool isFocused=true,isMobilePlatform;
        public static string persistentDataPath;
    }
    public static class Time { public static float deltaTime, unscaledDeltaTime, unscaledTime, time; }
    public enum AudioClipLoadType { DecompressOnLoad }
    public enum AudioDataLoadState { Failed, Loaded, Unloaded }
    public class AudioClip
    {
        public int samples,channels;
        public float length;
        public AudioClipLoadType loadType;
        public AudioDataLoadState loadState;
        public bool LoadAudioData() => false;
        public bool GetData(float[] data,int frames) => false;
    }
    public enum AudioRolloffMode { Linear }
    public class AudioSource : Component
    {
        public float dopplerLevel,spatialBlend,minDistance,maxDistance,volume;
        public bool playOnAwake,loop,isPlaying;
        public AudioRolloffMode rolloffMode;
        public int timeSamples,priority;
        public float time;
        public void Pause() => isPlaying=false;
        public void UnPause() => isPlaying=clip!=null;
        public AudioClip clip;
        public void Play() => isPlaying=true;
        public void Stop() => isPlaying=false;
    }
    public class Camera : Component
    {
        public float fieldOfView;
        public Vector3 tela=new(.5f,.5f,12f);
        public Vector3 WorldToViewportPoint(Vector3 p) => tela;
    }
    public enum TextAnchor { MiddleCenter }
    public enum FontStyle { Bold }
    public enum TextureFormat { RGB24 }
    public class Texture2D : Object
    {
        public static Texture2D whiteTexture;
        public Texture2D(int w,int h,TextureFormat f,bool mip) { }
        public bool LoadImage(byte[] bytes,bool markNonReadable) => false;
    }
    public static class Screen { public static float height=720; }
    public class GUIStyle
    {
        public GUIStyle button,label;
        public GUIStyle(GUIStyle source) { }
        public int fontSize;
        public bool wordWrap;
        public FontStyle fontStyle;
        public TextAnchor alignment;
    }
    public static class GUI
    {
        public static Color color;
        public static GUIStyle skin;
        public static void Label(Rect r,string t,GUIStyle s=null) { }
        public static void DrawTexture(Rect r,Texture2D t) { }
    }
}
namespace UnityEngine.AI
{
    public class NavMeshAgent : Component
    {
        public float speed,angularSpeed,stoppingDistance,radius;
        public bool updateRotation,isOnNavMesh,hasPath,pathPending;
        public Vector3 velocity;
        public bool SetDestination(Vector3 position) => false;
        public void ResetPath() { }
    }
    public struct NavMeshHit { public Vector3 position; }
    public enum NavMeshPathStatus { PathComplete, PathInvalid }
    public class NavMeshPath
    {
        public NavMeshPathStatus status => NavMeshPathStatus.PathInvalid;
        public int GetCornersNonAlloc(Vector3[] cantos) => 0;
    }
    public static class NavMesh
    {
        public static bool CalculatePath(Vector3 a, Vector3 b, int area, NavMeshPath p) => false;
        public const int AllAreas=1;
        public static bool SamplePosition(Vector3 v,out NavMeshHit p,float d,int m) { p=default; return false; }
        public static bool Raycast(Vector3 a,Vector3 b,out NavMeshHit p,int m) { p=default; return false; }
    }
}

namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off } }
