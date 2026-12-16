// Dublês locais ao executável .NET. Não simulam bake, PhysX ou Unity Player:
// permitem injetar retornos das consultas feitas pelo controlador de produção.
using System;

namespace UnityEngine
{
    public readonly record struct Vector3(float x, float y, float z)
    {
        public static Vector3 up => new(0, 1, 0);
        public float sqrMagnitude => x*x + y*y + z*z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x*k, a.y*k, a.z*k);
        public static Vector3 operator /(Vector3 a, float k) => new(a.x/k, a.y/k, a.z/k);
    }
    public readonly record struct Quaternion(float Angulo)
    {
        public static Quaternion Euler(float x, float y, float z) => new(y*MathF.PI/180);
        public static Vector3 operator *(Quaternion q, Vector3 p)
        {
            (float s,float c) = MathF.SinCos(q.Angulo);
            return new(p.x*c+p.z*s, p.y, p.z*c-p.x*s);
        }
    }
    public static class Mathf
    {
        public static float Min(float a, float b) => Math.Min(a,b);
        public static float Max(float a, float b) => Math.Max(a,b);
        public static float Abs(float a) => Math.Abs(a);
        public static float Clamp(float v, float a, float b) => Math.Clamp(v,a,b);
        public static float Clamp01(float v) => Clamp(v,0,1);
    }
    public struct Plane {}
    public record struct Bounds(Vector3 centro, Vector3 tamanho);
    public class Transform
    {
        public Vector3 position;
        public bool IsChildOf(Transform t) => this == t;
    }
    public class Camera { public Transform transform = new(); public float farClipPlane; }
    public class Collider
    {
        public Transform transform = new();
        public int GetInstanceID() => GetHashCode();
        public object attachedRigidbody;
        public string name;
        public T GetComponentInParent<T>() => default;
    }
    public static class GeometryUtility
    {
        public static void CalculateFrustumPlanes(Camera c, Plane[] p) => throw new NotSupportedException();
        public static bool TestPlanesAABB(Plane[] p, Bounds b) => throw new NotSupportedException();
    }
    public enum QueryTriggerInteraction { Ignore }
    public readonly record struct RaycastHit(Collider contato)
    {
        public Collider collider { get { Physics.Leituras++; return contato; } }
    }
    public static class Physics
    {
        public const int DefaultRaycastLayers = 1;
        public static int Varreduras, Sobreposicoes, Leituras, Linhas;
        public static Collider Contato;
        public static bool Lotado, Obstruido, SoFrente;
        public static bool Raycast(Vector3 a, Vector3 b, float d, int m, QueryTriggerInteraction i) =>
            throw new NotSupportedException();
        public static bool Linecast(Vector3 a, Vector3 b, out RaycastHit hit, int m, QueryTriggerInteraction i)
        {
            Linhas++;
            hit = new RaycastHit(Contato);
            return Contato != null;
        }
        public static int OverlapCapsuleNonAlloc(Vector3 a, Vector3 b, float r, Collider[] c, int m,
            QueryTriggerInteraction i)
        {
            Sobreposicoes++;
            if (Contato != null) c[0] = Contato;
            return Lotado ? c.Length : Contato == null ? 0 : 1;
        }
        public static int CapsuleCastNonAlloc(Vector3 a, Vector3 b, float r, Vector3 rumo, RaycastHit[] h,
            float d, int m, QueryTriggerInteraction i)
        {
            Varreduras++;
            if (Obstruido) return h.Length;
            if (Contato != null) { h[0] = new RaycastHit(Contato); return 1; }
            if (!SoFrente || rumo.x < .95f) return 0;
            h[0] = new RaycastHit(new Collider());
            return 1;
        }
    }
}
namespace UnityEngine.AI
{
    public enum NavMeshPathStatus { PathComplete, PathPartial }
    public record struct NavMeshHit(Vector3 position);
    public class NavMeshPath
    {
        public NavMeshPathStatus status;
        public int GetCornersNonAlloc(Vector3[] v)
        {
            int n = Math.Min(v.Length, NavMesh.Cantos.Length);
            Array.Copy(NavMesh.Cantos, v, n);
            return n;
        }
    }
    public static class NavMesh
    {
        public const int AllAreas = -1;
        public static bool Parcial, Parede;
        public static int Planos, Amostras, Raios;
        public static Vector3 Correcao;
        public static Vector3[] Cantos;
        public static bool CalculatePath(Vector3 a, Vector3 b, int m, NavMeshPath p)
        {
            Planos++;
            p.status = Parcial ? NavMeshPathStatus.PathPartial : NavMeshPathStatus.PathComplete;
            return true;
        }
        public static bool SamplePosition(Vector3 a, out NavMeshHit h, float r, int m)
        {
            Amostras++;
            h = new NavMeshHit(a + Correcao);
            return true;
        }
        public static bool Raycast(Vector3 a, Vector3 b, out NavMeshHit h, int m)
        {
            Raios++;
            h = default;
            return Parede;
        }
    }
}
namespace CostaLivre
{
    internal class CostaNpcReactions {}
    internal class CostaTraffic
    {
        internal bool Parado;
        internal bool ShouldWaitForTraffic(UnityEngine.Vector3 a, UnityEngine.Vector3 b, float r) => Parado;
    }
}
