using System;
using System.Collections.Generic;
using UnityEngine;
using Rot = System.Numerics.Quaternion;
using Vec = System.Numerics.Vector3;

namespace UnityEngine {
    internal record struct Vector2(float x,float y);
    internal record struct Vector3(float x,float y,float z) {
        public static Vector3 right => new(1,0,0);
        public static Vector3 left => new(-1,0,0);
        public static Vector3 up => new(0,1,0);
        public static Vector3 forward => new(0,0,1);
        public static Vector3 back => new(0,0,-1);
        public static Vector3 operator +(Vector3 a,Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float b) => new(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator /(Vector3 a,float b) => new(a.x/b,a.y/b,a.z/b);
    }
    internal readonly record struct Quaternion(Rot Q) {
        public static Quaternion identity => new(Rot.Identity);
        public static Quaternion Euler(float x,float y,float z) =>
            new(Rot.CreateFromYawPitchRoll(y*Mathf.Deg2Rad,x*Mathf.Deg2Rad,z*Mathf.Deg2Rad));
        public static Vector3 operator *(Quaternion q,Vector3 p) {
            var v = Vec.Transform(new Vec(p.x,p.y,p.z),q.Q);
            return new(v.X,v.Y,v.Z);
        }
    }
    internal record struct Color(float r,float g,float b,float a=1) {
        public static Color white => new(1,1,1);
        public static Color Lerp(Color c, Color d,float t) =>
            new(c.r+(d.r-c.r)*t,c.g+(d.g-c.g)*t,c.b+(d.b-c.b)*t,c.a+(d.a-c.a)*t);
    }
    internal record struct Rect(float x,float y,float width,float height) {
        public float xMin => x; public float xMax => x+width;
        public float yMin => y; public float yMax => y+height;
        public Vector2 center => new(x+width*.5f,y+height*.5f);
        public static Rect MinMaxRect(float x,float y,float maxX,float maxY) => new(x,y,maxX-x,maxY-y);
        public bool Contains(Vector2 v) => v.x>=x && v.x<xMax && v.y>=y && v.y<yMax;
    }
    internal readonly record struct Bounds(Vector3 center, Vector3 size);
    internal static class Mathf {
        internal const float PI = MathF.PI, Deg2Rad=MathF.PI/180f, Rad2Deg=180f/MathF.PI;
        internal static int Max(int a,int b) => Math.Max(a,b);
        internal static float Max(float a,float b) => MathF.Max(a,b);
        internal static float Min(float a,float b) => MathF.Min(a,b);
        internal static int CeilToInt(float x) => (int)MathF.Ceiling(x);
        internal static float Sin(float x) => MathF.Sin(x);
        internal static float Cos(float x) => MathF.Cos(x);
        internal static float Abs(float x) => MathF.Abs(x);
        internal static float Sqrt(float x) => MathF.Sqrt(x);
        internal static float Atan2(float a,float b) => MathF.Atan2(a,b);
    }
    internal class Transform {
        public Vector3 localPosition = default;
        public Vector3 position { get => localPosition; set => localPosition=value; }
        public Quaternion rotation = Quaternion.identity;
        internal void SetParent(Transform parent,bool worldPositionStays) {}
    }
    internal class GameObject {
        public readonly string Name;
        public readonly Transform transform = new();
        public GameObject(string name) => Name=name;
        public T AddComponent<T>() where T : BoxCollider,new() => new T { Owner=this };
    }
    internal class BoxCollider {
        public GameObject Owner;
        public Vector3 size;
    }
    internal class Mesh {
        public string name;
        public List<Vector3> V; public List<int> I; public List<Vector2> UV;
        internal void SetVertices(List<Vector3> v)=>V=v;
        internal void SetUVs(int slot,List<Vector2> v)=>UV=v;
        internal void SetTriangles(List<int> i,int slot)=>I=i;
        internal void RecalculateNormals(){}
        internal void RecalculateBounds(){}
    }
    internal class Material {}
    internal static class Matrix4x4 {public static Vector3 Translate(Vector3 p)=>p;}
}

namespace CostaLivre {
    internal sealed class CostaWorldBuildSlice {
        private readonly bool esgotar;
        internal CostaWorldBuildSlice(bool esgotar) { this.esgotar=esgotar; }
        public int Quadros;
        public bool Exhausted => esgotar;
        public void BeginFrame() => Quadros++;
    }
    internal static class CostaAcousticScene { internal enum Floor { Stone, Wood, Grass, Concrete, Metal } }
    internal static class CostaHudLayout { internal enum Plataforma{ Windows,Xbox } internal static Plataforma Atual=Plataforma.Windows; }
    internal static class HarborGraphics {internal static bool PerfilLeveDoLauncher=false;}
    internal sealed partial class HarborBlockout {
        internal enum Finish { Standard,Metal,Tecido,Glass }
        internal readonly record struct Bloco(GameObject Obj,Vector3 Size,bool Solid,bool Bake);
        internal readonly record struct Navegacao(Vector3 P,Quaternion Q,Vector3 Size,int Area);
        internal readonly List<Bloco> Blocos = new();
        internal readonly List<Navegacao> Nav = new();
        internal int Decoracoes,Sinais,Abrigos;
        internal readonly List<BoxCollider> volumesFixos = new();
        internal readonly List<Mesh> models = new();
        internal readonly List<(Vector3,Mesh,Vector3,Material)> modulosUrbanos = new();
        internal readonly Transform root = new();
        internal Material SolidMaterial(Color c,Finish f) => new();
        internal GameObject Box(string name,Vector3 position,Vector3 size,Color color,bool solid=false,
            string surface=null,Vector2 tiling=default,bool bake=true,Finish finish=Finish.Standard,bool macico=false) {
            var o = new GameObject(name);o.transform.position=position;
            Blocos.Add(new(o,size,solid,bake));
            if (solid && bake) volumesFixos.Add(new() { Owner=o,size=size });
            return o;
        }
        internal void AddNavigationBox(Vector3 p,Quaternion q,Vector3 s,int area=0)=>Nav.Add(new(p,q,s,area));
        internal void BatchDecoration(Vector3 p,Vector3 s,Color c,Finish f=Finish.Standard,bool fine=false) {
            if (!float.IsFinite(p.x+p.y+p.z+s.x+s.y+s.z) || Math.Min(Math.Min(s.x,s.y),s.z)<=0)
                throw new Exception("Decoração com tamanho/posição inválido");
            Decoracoes++;
        }
        internal void BancoDaPraca(Vector3 p,Color c)=>Decoracoes++;
        internal void Cisterna(Vector3 p,float e,Color c)=>Decoracoes++;
        internal void MarcarAbrigo(Vector3 p,float l,float d)=>Abrigos++;
        internal void MarkFootFloor(GameObject parte,CostaAcousticScene.Floor piso){}
        internal void NeonTrim(Vector3 p,Vector3 s,Color c)=>Decoracoes++;
        internal void PisoLiso(float x,float z,float l,float d,Color c,float g=0) {
            if(!float.IsFinite(x+z+l+d) || l<=0 || d<=0) throw new Exception("Piso sem área");
            Decoracoes++;
        }
        internal void Restinga(Vector3 p,int v)=>Decoracoes++;
        internal void Sign(string s,Vector3 p,float e,Color c,float yaw=0,bool raised=false)=>Sinais++;
        internal void TravessaLitoral(Vector3 a,Vector3 b,float l,float d,Color c)=>Decoracoes++;
    }
    internal sealed partial class CostaCity {
        internal const int RegiaoCalado=0;
        internal const float HighwayX=-30,HighwayStart=168,RecuoCruzamento=11.5f;
        internal record struct District(float Center,Color Accent) {
            internal Rect Area => new(-104,Center-65,154,130);
        }
        internal static readonly District[] Districts = {new(265,new(1,1,1)),new(495,new(1,1,1)),new(721,new(1,1,1))};
        private static readonly Color Brass=new(.75f,.61f,.27f), Zinco=new(.6f,.6f,.6f), LinenSign=new(.9f,.85f,.8f),
            Turquoise=new(.1f,.66f,.7f), Musgo=new(.15f,.3f,.12f), Terracotta=new(.67f,.27f,.13f), Glass=new(.18f,.25f,.36f),
            NeonPink=new(.9f,.4f,.55f), NeonGold=new(.98f,.74f,.28f);
        private readonly HarborBlockout art=new();
        private readonly bool RuaLeve;
        internal readonly List<Rect> Footprints = new();
        internal CostaCity(bool leve) => RuaLeve=leve;
        internal void Tree(Vector3 p){}
        internal void Lamp(Vector3 p,Vector3 rumo){}
        internal void Palm(Vector3 p,bool litoral=false,float giroDaCopa=0,float porteDaCopa=1){}
        internal IEnumerable<float> Gerar(CostaWorldBuildSlice s, int regiao) => regiao switch {
            0=>MontarRemakeSantaLuz(s),1=>MontarRemakeCalado(s),2=>MontarRemakeVertice(s),
            3=>MontarRemakeVice(s),4=>MontarRemakeLigacoes(s),_=>throw new ArgumentOutOfRangeException()
        };
        internal HarborBlockout Arte=>art;
    }
}
