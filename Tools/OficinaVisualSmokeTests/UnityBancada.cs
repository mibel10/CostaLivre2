using UnityEngine.Rendering;
namespace UnityEngine
{
    public class Object { public string name; public bool Destroyed; public static void Destroy(Object o) { if(o != null)o.Destroyed=true; } }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => this is Transform t ? t : gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
    }
    public class GameObject : Object
    {
        static public int Criados;
        public int layer;
        public readonly Transform transform;
        public bool activeSelf=true;
        private readonly List<Component> partes = new();
        public GameObject(string nome) { Criados++; transform=AddComponent<Transform>(); name=nome; }
        public T AddComponent<T>() where T : Component,new() { var t=new T(){gameObject=this}; partes.Add(t); return t; }
        public T GetComponent<T>() where T : Component => partes.OfType<T>().FirstOrDefault();
        public void SetActive(bool x) { activeSelf=x; }
    }
    public class Transform : Component
    {
        public Transform parent;
        public Vector3 localPosition,localScale=Vector3.one;
        public string Nome => gameObject.name;
        public Matrix4x4 worldToLocalMatrix => default;
        public void SetParent(Transform valor,bool _) => parent=valor;
    }
    public class Mesh : Object
    {
        public Vector3[] vertices,normals;
        public Vector2[] uv;
        public int[] triangles;
        public int subMeshCount=1;
        public Bounds bounds
        {
            get { var b=new Bounds(vertices[0],Vector3.zero); foreach(var p in vertices) b.Encapsulate(p);return b; }
        }
        public void SetVertices(List<Vector3> x)=>vertices=x.ToArray();
        public void SetNormals(List<Vector3> x)=>normals=x.ToArray();
        public void SetTriangles(List<int> x,int a)=>triangles=x.ToArray();
        public void SetUVs(int a,List<Vector2> x)=>uv=x.ToArray();
        public void RecalculateNormals() {}
        public void RecalculateTangents() {}
        public void UploadMeshData(bool a) {}
    }
    public struct LOD { public Renderer[] renderers; }
    public class LODGroup : Component
    {
        private LOD[] ativo;
        public void SetLODs(LOD[] x)=>ativo=(LOD[])x.Clone();
        public LOD[] GetLODs()=>(LOD[])ativo.Clone();
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public Matrix4x4 localToWorldMatrix=>default;
        private Material[] mats = Array.Empty<Material>();
        public Material[] sharedMaterials { get=>(Material[])mats.Clone(); set=>mats=(Material[])value.Clone(); }
        public Material sharedMaterial { get=>mats[0]; set=>mats=new[]{value}; }
        public Transform probeAnchor;
        public bool forceRenderingOff,receiveShadows;
        public ReflectionProbeUsage reflectionProbeUsage;
        public MotionVectorGenerationMode motionVectorGenerationMode;
        public LightProbeUsage lightProbeUsage;
        public ShadowCastingMode shadowCastingMode;
        private readonly Dictionary<int,object> props = new();
        public void SetPropertyBlock(MaterialPropertyBlock b) { props.Clear();foreach(var p in b.Props)props.Add(p.Key,p.Value); }
        public void GetPropertyBlock(MaterialPropertyBlock b) { b.Clear();foreach(var p in props)b.Props.Add(p.Key,p.Value); }
    }
    public class MeshRenderer : Renderer {}
    public class Shader : Object { public bool isSupported=true; public static int PropertyToID(string s)=>s.GetHashCode(); }
    public static class Resources
    {
        public static bool SemVinil;
        public static int ConsultasDeVinil;
        public static T Load<T>(string caminho) where T : class, new()
        {
            if (caminho.EndsWith("CostaVinilOficina", StringComparison.Ordinal))
            {
                ConsultasDeVinil++;
                if (SemVinil) return null;
            }
            return new();
        }
    }
    public class Material : Object
    {
        public Material() {}
        public Material(Shader s) {}
    }
    public class MaterialPropertyBlock
    {
        public readonly Dictionary<int,object> Props = new();
        public void SetVector(int k,Vector4 v)=>Props[k]=v;
        public void SetFloat(int k,float v)=>Props[k]=v;
        public void SetColor(int k,Color v)=>Props[k]=v;
        public void Clear()=>Props.Clear();
    }
    public record struct Vector2(float x,float y)
    {
        public static Vector2 zero=>new(0,0);
        public static Vector2 one=>new(1,1);
        public static Vector2 right=>new(1,0);
        public static Vector2 up=>new(0,1);
    }
    public record struct Vector3(float x,float y,float z)
    {
        public static Vector3 zero=>new(0,0,0);
        public static Vector3 one=>new(1,1,1);
        public static Vector3 right=>new(1,0,0);
        public static Vector3 left=>new(-1,0,0);
        public static Vector3 Scale(Vector3 x,Vector3 y)=> new(x.x*y.x,x.y*y.y,x.z*y.z);
        public static Vector3 operator *(Vector3 p, float s)=>new(p.x*s,p.y*s,p.z*s);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator -(Vector3 a)=>a*-1;
        public static Vector3 Cross(Vector3 a,Vector3 b)=>new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public float sqrMagnitude=>Dot(this,this);
        public Vector3 normalized=>this*(sqrMagnitude>0?1f/MathF.Sqrt(sqrMagnitude):0f);
    }
    public record struct Vector4(float x,float y,float z,float w);
    public record struct Color(float r,float g,float b,float a=1f)
    {
        public static Color operator *(Color c,float s)=>new(c.r*s,c.g*s,c.b*s,c.a*s);
    }
    public struct Bounds
    {
        public Vector3 min,max;
        public Vector3 center => (min+max)*.5f;
        public Vector3 extents => (max-min)*.5f;
        public Bounds(Vector3 c,Vector3 s) { min=c-s*.5f;max=c+s*.5f; }
        public void Encapsulate(Vector3 p)
        {
            min=new(MathF.Min(p.x,min.x),MathF.Min(p.y,min.y),MathF.Min(p.z,min.z));
            max=new(MathF.Max(p.x,max.x),MathF.Max(p.y,max.y),MathF.Max(p.z,max.z));
        }
    }
    public struct Matrix4x4
    {
        public static Matrix4x4 Scale(Vector3 s)=>default;
        public static Matrix4x4 operator *(Matrix4x4 a,Matrix4x4 b)=>default;
        public Vector4 GetRow(int a)=>default;
        public Vector3 MultiplyPoint3x4(Vector3 p)=>p;
    }
    public static class Mathf
    {
        public const float PI=MathF.PI;
        public static float Sign(float x)=>MathF.Sign(x);
        public static float Max(float a,float b)=>MathF.Max(a,b);
        public static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b);
        public static float Cos(float a)=>MathF.Cos(a);
        public static float Sin(float a)=>MathF.Sin(a);
    }
}
namespace UnityEngine.Rendering
{
    public enum ReflectionProbeUsage { Off, BlendProbesAndSkybox }
    public enum ShadowCastingMode { Off, On }
    public enum LightProbeUsage { Off }
    public enum MotionVectorGenerationMode { ForceNoMotion, Object }
}
