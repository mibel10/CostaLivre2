// Simula resultados de consultas, não o motor de colisão do Unity.
namespace UnityEngine
{
    internal record struct Vector3(float x, float y, float z)
    {
        internal static Vector3 zero => default;
        internal static Vector3 up => new(0, 1, 0);
        internal static Vector3 horizontal => new(0, 0, 1);
        internal float sqrMagnitude => x * x + y * y + z * z;
        internal float magnitude => MathF.Sqrt(sqrMagnitude);
        internal Vector3 normalized => magnitude == 0 ? zero : this / magnitude;
        internal static Vector3 ProjectOnPlane(Vector3 v, Vector3 _) => new(v.x, 0, v.z);
        internal static Vector3 Cross(Vector3 a, Vector3 b) =>
            new(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 v) => v * -1;
        public static Vector3 operator *(Vector3 v, float a) => new(v.x * a, v.y * a, v.z * a);
        public static Vector3 operator /(Vector3 v, float a) => v * (1 / a);
    }
    internal class Collider { }
    internal sealed class CharacterController : Collider { }
    internal record struct RaycastHit(Collider collider, Vector3 normal);
    internal enum QueryTriggerInteraction { Ignore }
    internal static class Mathf { internal static float Abs(float x) => MathF.Abs(x); }
    internal static class Physics
    {
        internal const int DefaultRaycastLayers = -5;
        internal static Collider[] Origem = Array.Empty<Collider>(), Varredura = Array.Empty<Collider>();
        internal static RaycastHit Face;
        internal static bool AberturaObstruida;
        internal static int Origens, Varreduras, Raios;

        private static void Validar(float raio, int mascara, QueryTriggerInteraction q)
        {
            if (raio != .10f || mascara != DefaultRaycastLayers || q != QueryTriggerInteraction.Ignore)
                throw new InvalidOperationException("Contrato geométrico alterado.");
        }
        internal static int OverlapSphereNonAlloc(Vector3 p, float r, Collider[] destino, int mask, QueryTriggerInteraction q)
        {
            Origens++;
            Validar(r, mask, q);
            int quantos = Math.Min(Origem.Length, destino.Length);
            Array.Copy(Origem, destino, quantos);
            return quantos;
        }
        internal static int SphereCastNonAlloc(Vector3 p, float r, Vector3 d, RaycastHit[] destino,
            float alcance, int mask, QueryTriggerInteraction q)
        {
            Varreduras++;
            Validar(r, mask, q);
            int quantos = Math.Min(Varredura.Length, destino.Length);
            for (int i = 0; i < quantos; i++) destino[i] = new(Varredura[i], Vector3.zero);
            return quantos;
        }
        internal static bool Raycast(Vector3 p, Vector3 d, out RaycastHit hit, float alcance, int mask,
            QueryTriggerInteraction q)
        { hit = Face; return hit.collider != null; }
        internal static bool Raycast(Vector3 p, Vector3 d, float alcance, int mask, QueryTriggerInteraction q)
        { Raios++; return AberturaObstruida; }
    }
}
