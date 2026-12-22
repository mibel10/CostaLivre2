// Duplos somente da camada Unity e de chamadas de terceiros. Executamos os
// geradores reais para verificar coordenadas e malhas, não PhysX nem render.
namespace UnityEngine
{
    internal readonly record struct Vector2(float x,float y);
    internal record struct Vector3(float x,float y,float z)
    {
        public static Vector3 up => new(0,1,0);
        public static Vector3 zero => new();
        public static Vector3 one => new(1,1,1);
        public static Vector3 forward => new(0,0,1);
        public static Vector3 back => new(0,0,-1);
        public static Vector3 right => new(1,0,0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a, float f) => new(a.x*f,a.y*f,a.z*f);
        public static Vector3 operator /(Vector3 a, float f) => new(a.x/f,a.y/f,a.z/f);
        public static Vector3 Lerp(Vector3 a,Vector3 b,float t) => a+(b-a)*t;
        public float sqrMagnitude => x*x+y*y+z*z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
    }
    internal readonly record struct Rect(float xMin,float yMin,float width,float height)
    {
        public float xMax => xMin+width;
        public float yMax => yMin+height;
        public Vector2 center => new(xMin+width*.5f,yMin+height*.5f);
        public bool Contains(Vector2 v) => v.x>=xMin && v.x<xMax && v.y>=yMin && v.y<yMax;
    }
    internal readonly record struct Color(float r,float g,float b);
    internal static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Abs(float a) => MathF.Abs(a);
        public static float Min(float a,float b) => MathF.Min(a,b);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
    }
    internal sealed class Transform
    {
        public Vector3 localPosition;
        public Vector3 position => localPosition;
        public void SetParent(Transform parent,bool world) { }
    }
    internal sealed class BoxCollider { public Vector3 size; }
    internal sealed class GameObject(string name)
    {
        internal string Nome => name;
        public Transform transform = new();
        public T AddComponent<T>() where T:new() => new();
    }
    internal readonly record struct Quaternion(float Yaw)
    {
        public static Quaternion identity => new();
        public static Quaternion Euler(float x,float y,float z) => new(y);
        public static Quaternion LookRotation(Vector3 d, Vector3 cima)
        {
            if (!float.IsFinite(d.magnitude) || d.magnitude<.0001f) throw new Exception("Eixo degenerado");
            return new();
        }
    }
    internal readonly record struct Matrix4x4(Vector3 P, Vector3 S, float Yaw)
    {
        public static Matrix4x4 TRS(Vector3 p,Quaternion giro,Vector3 s) => new(p,s,giro.Yaw);
    }
    internal sealed class Mesh
    {
        public string name;
        public Vector3[] vertices;
        public Vector2[] uv;
        public int[] triangles;
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
    }
    internal sealed class MeshFilter { public Mesh sharedMesh; }
    internal static class Application { public static bool isMobilePlatform; }
    internal sealed class MeshRenderer
    {
        public Color sharedMaterial;
        public Rendering.ShadowCastingMode shadowCastingMode;
        public bool receiveShadows, enabled;
    }
}
namespace UnityEngine.Rendering { internal enum ShadowCastingMode { Off } }
namespace CostaLivre
{
    using UnityEngine;
    internal static class CostaHudLayout
    {
        internal enum Plataforma { Padrao, Xbox }
        internal static Plataforma Atual;
    }
    internal static class CostaAcousticScene { internal enum Floor { Grass, Stone, Sand, Wood } }
    internal sealed class CostaWorldBuildSlice(bool corrotina)
    {
        public bool Exhausted => corrotina;
        public void BeginFrame() { }
    }
    internal sealed partial class HarborBlockout
    {
        private readonly Transform root = new();
        private bool waterOptica = false;
        internal enum Finish { Standard }
        private Color SolidMaterial(Color cor, Finish finish) => cor;
        internal readonly Mesh cubeMesh = new();
        internal readonly List<Mesh> models = new();
        internal readonly List<(Vector3 centro,Mesh forma,Matrix4x4 mundo,Color cor)> modulosUrbanos = new();
        internal readonly List<(string nome,Vector3 p,Vector3 s)> colisoes = new();
        internal readonly List<(float x,float z,float largura,float fundo)> tinta = new();
        internal readonly List<(string nome,CostaAcousticScene.Floor piso)> pisos = new();
        internal readonly List<(string texto,Vector3 p)> placas = new();
        internal enum Marca { Contato, Poca }
        internal readonly List<(Marca tipo, Vector3 p, float l, float f, float giro)> marcas = new();
        public void ImprimirRua(Marca marca, Vector3 p, float l, float f, float giro=0) => marcas.Add((marca,p,l,f,giro));
        internal int detalhes;
        public GameObject Box(string nome, Vector3 p,Vector3 s,Color cor,bool solid=false,string surface=null,Vector2 tiling=default)
        {
            if (solid) colisoes.Add((nome,p,s));
            return new(nome);
        }
        public void BatchDecoration(Vector3 p,Vector3 s,Color cor,bool fine=false) => detalhes++;
        public void NeonTrim(Vector3 p,Vector3 s,Color cor) => detalhes++;
        public void Restinga(Vector3 p,int s) => detalhes++;
        // Sem Resources no .NET: testar também o perfil de reserva da copa.
        public bool MontarNaRua(string album,string nome,Vector3 p,Color cor,bool inverter,Vector3 escala)
        {
            if (album!="CidadeFlora" || nome!="Amendoeira" || escala.x<=0 || escala.x>1.79f ||
                escala.z!=escala.x || escala.y<=0 || escala.y>.74f)
                throw new Exception("Estrato de amendoeira fora dos limites");
            return false;
        }
        public void Sign(string texto,Vector3 p,float altura,Color cor,float yaw=0) => placas.Add((texto,p));
        public void AddNavigationBox(Vector3 p,Quaternion q,Vector3 s) => colisoes.Add(("guarda",p,s));
        public void MarkFootFloor(GameObject g,CostaAcousticScene.Floor piso) => pisos.Add((g.Nome,piso));
        public void PisoDaRodovia(float x,float z,float l,float f,Color cor,bool passeio) => tinta.Add((x,z,l,f));
        public void PisoLiso(float x,float z,float l,float f,Color cor,float giro=0) => tinta.Add((x,z,l,f));
        public void FaixaDePedestres(float x,float z,float l,float f,Color cor,int ordem) => tinta.Add((x,z,l,f));
        public void PinturaDoPorto(float x,float z,float l,float f,Color cor,float giro=0) => tinta.Add((x,z,l,f));
    }
    internal sealed partial class CostaCity
    {
        private readonly Transform root = new();
        internal readonly HarborBlockout art = new();
        internal bool RuaLeve;
        private const float HighwayX=-30,HighwayStart=168,HighwayEnd=786;
        private sealed record District(float Center,string Name)
        {
            internal Rect Area => new(-104, Center - 65, 154, 130);
            internal Color Accent => new();
        }
        private static readonly District[] Districts =
            { new(265,"Calado City"),new(495,"Vértice City"),new(721,"Costa Rosa") };
        private static readonly Color Argila=new(), LinenSign=new(), Pavement=new(), PedraDaSerra=new(), Brisa=new(),
            Turquoise=new(), Brass=new(), Terracotta=new(), NeonGold=new(), Zinco=new(), Marinho=new(), NeonPink=new(),
            Stone=new(), Musgo=new();
        private void Edge(float a,float b,float z) => art.colisoes.Add(("Muro",new((a+b)/2,1.15f,z),new(b-a,2.3f,.5f)));
        private void Palm(Vector3 p,bool litoral=false) => art.colisoes.Add(("palmeira",p+Vector3.up*2,new(.22f,4,.22f)));
        private void Tree(Vector3 p) => art.colisoes.Add(("árvore",p+Vector3.up*1.6f,new(.26f,3.2f,.26f)));
    }
}
