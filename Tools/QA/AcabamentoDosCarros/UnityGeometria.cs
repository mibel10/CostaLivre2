using V = System.Numerics.Vector3;

namespace UnityEngine
{
    public record struct Vector2(float x,float y)
    {
        public static Vector2 operator +(Vector2 a,Vector2 b) => new(a.x+b.x,a.y+b.y);
        public static Vector2 operator /(Vector2 a,float b) => new(a.x/b,a.y/b);
    }
    public record struct Vector3(float x,float y,float z)
    {
        internal Vector3(V a) : this(a.X,a.Y,a.Z) {}
        internal V Dados => new(x,y,z);
        internal static Vector3 zero => default;
        internal float sqrMagnitude => Dados.LengthSquared();
        internal Vector3 normalized => sqrMagnitude > 1e-10f ? new(V.Normalize(Dados)) : default;
        internal void Normalize() { this = normalized; }
        public static Vector3 operator +(Vector3 a,Vector3 b) => new(a.Dados+b.Dados);
        public static Vector3 operator -(Vector3 a) => new(-a.Dados);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.Dados-b.Dados);
        public static Vector3 operator *(Vector3 a,float b) => new(a.Dados*b);
        public static Vector3 operator /(Vector3 a,float b) => new(a.Dados/b);
        internal static Vector3 Cross(Vector3 a,Vector3 b) => new(V.Cross(a.Dados,b.Dados));
        internal static float Dot(Vector3 a,Vector3 b) => V.Dot(a.Dados,b.Dados);
        internal static float Distance(Vector3 a,Vector3 b) => V.Distance(a.Dados,b.Dados);
    }

    public static class Mathf
    {
        internal static float Min(float a,float b) => MathF.Min(a,b);
        internal static float Sqrt(float a) => MathF.Sqrt(a);
    }

    public sealed class Mesh
    {
        internal string name;
        internal List<Vector3> P, N;
        internal List<Vector2> U;
        internal List<int> T;
        internal void SetVertices(List<Vector3> p) => P=p;
        internal void SetNormals(List<Vector3> n) => N=n;
        internal void SetUVs(int canal,List<Vector2> u) => U=u;
        internal void SetTriangles(List<int> t,int canal) => T=t;
        internal void RecalculateTangents() {}
        internal void UploadMeshData(bool descartar) {}
    }

    public static class Object { internal static void Destroy(Mesh m) {} }
}
