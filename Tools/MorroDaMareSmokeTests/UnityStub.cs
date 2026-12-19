using System;
using System.Collections.Generic;
namespace UnityEngine
{
    internal readonly record struct Vector2(float x, float y);
    internal readonly record struct Vector3(float x, float y, float z)
    {
        internal static Vector3 up => new(0, 1, 0);
        internal static Vector3 right => new(1, 0, 0);
        internal static Vector3 forward => new(0, 0, 1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a, float t) => new(a.x*t,a.y*t,a.z*t);
    }
    internal readonly record struct Rect(float x, float y, float width, float height)
    {
        internal static Rect MinMaxRect(float x0, float y0, float x1, float y1) => new(x0,y0,x1-x0,y1-y0);
    }
    internal readonly record struct Color(float r, float g, float b);
    internal readonly record struct Quaternion(float Rx, float Ry)
    {
        internal static Quaternion identity => new(0,0);
        internal static Quaternion Euler(float x, float y, float z) => new(x/Mathf.Rad2Deg,y/Mathf.Rad2Deg);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            // A única multiplicação usada na implantação inclina o plano no eixo X.
            if (q.Ry != 0f) throw new InvalidOperationException("unexpected yaw");
            return new(v.x, MathF.Cos(q.Rx)*v.y-MathF.Sin(q.Rx)*v.z, MathF.Sin(q.Rx)*v.y+MathF.Cos(q.Rx)*v.z);
        }
    }
    internal sealed class Transform { internal Quaternion rotation; }
    internal sealed class GameObject { internal readonly Transform transform = new(); }
    internal static class Mathf
    {
        internal const float PI = MathF.PI, Rad2Deg = 180f/PI;
        internal static float Sqrt(float v) => MathF.Sqrt(v);
        internal static float Atan2(float y,float x) => MathF.Atan2(y,x);
        internal static float Cos(float t) => MathF.Cos(t);
        internal static float Sin(float t) => MathF.Sin(t);
    }
}
namespace CostaLivre
{
    using UnityEngine;
    internal static class CostaAcousticScene { internal enum Floor { Stone } }
    internal static class HarborGraphics { internal static bool PerfilLeveDoLauncher; }
    internal static class CostaHudLayout { internal enum Plataforma { Xbox, PC } internal static Plataforma Atual => Plataforma.PC; }
    internal sealed class CostaWorldBuildSlice { internal bool Exhausted => true; internal void BeginFrame() {} }
    internal sealed class HarborBlockout
    {
        internal enum Finish { Standard, Tecido }
        internal readonly List<Volume> Solidos = new();
        internal readonly List<Volume> Navegacao = new();
        internal int Detalhes;
        internal int CasasComTijolo, PuxadinhosComTijolo;
        internal readonly record struct Volume(string Nome, Vector3 P, Vector3 T, GameObject Obj, int Area);
        internal GameObject Box(string nome,Vector3 p,Vector3 t,Color c,bool solid=false,
            string surface=null,Vector2 tiling=default,bool bake=true,Finish finish=Finish.Standard)
        {
            var o = new GameObject();
            if (surface == "TijoloDaOrla")
            {
                if (nome == "Casa térrea · Morro da Maré") CasasComTijolo++;
                else if (nome == "Puxadinho sobre a laje") PuxadinhosComTijolo++;
                else throw new Exception("Tijolo em volume não previsto: " + nome);
            }
            if (solid)
            {
                Solidos.Add(new(nome,p,t,o,0));
                if (bake) Navegacao.Add(new(nome,p,t,o,0));
            }
            else Detalhes++;
            return o;
        }
        internal void AddNavigationBox(Vector3 p, Quaternion q, Vector3 t, int area = 0)
        {
            var o = new GameObject();
            o.transform.rotation = q;
            Navegacao.Add(new("",p,t,o,area));
        }
        internal void MarkFootFloor(GameObject p,CostaAcousticScene.Floor f) {}
        internal void PisoLiso(float x,float z,float w,float h,Color c,float giro=0) => Detalhes++;
        internal void BatchDecoration(Vector3 p,Vector3 t,Color c,Finish f=Finish.Standard,bool fine=false) => Detalhes++;
        internal void Sign(string s,Vector3 p,float a,Color c,float yaw=0) => Detalhes++;
        internal void Cisterna(Vector3 p,float a,Color c) => Detalhes++;
        internal void BancoDaPraca(Vector3 p,Color c)
        {
            Detalhes++;
            var o = new GameObject();
            var v = new Volume("Plaza bench",p + Vector3.up*.36f,new(3f,.72f,1f),o,1);
            Solidos.Add(v); Navegacao.Add(v);
        }
        internal void Restinga(Vector3 p,int variante) => Detalhes++;
    }
    internal sealed partial class CostaCity
    {
        private static bool RuaLeve => HarborGraphics.PerfilLeveDoLauncher;
        private static readonly Color Terracotta = default, LinenSign = default, Turquoise = default,
            Zinco = default, Musgo = default;
        internal readonly List<Rect> Footprints = new();
        internal readonly HarborBlockout art = new();
        internal IEnumerable<float> Rodar() => MontarRemakeSantaLuz(new CostaWorldBuildSlice());
    }
}
