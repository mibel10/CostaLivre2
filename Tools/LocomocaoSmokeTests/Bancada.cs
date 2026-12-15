// Somente no ensaio .NET. Registra as chamadas ao controlador e injeta
// contatos declarados, sem pretender implementar PhysX ou a câmera real.
namespace UnityEngine
{
    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public enum QueryTriggerInteraction { Ignore }
    public record struct Vector3(float x, float y, float z)
    {
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 down => new(0, -1, 0);
        public static Vector3 right => new(1, 0, 0);
        public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a) => a * -1f;
        public static Vector3 operator *(Vector3 a, float n) => new(a.x * n, a.y * n, a.z * n);
        public static Vector3 operator /(Vector3 a, float n) => a * (1f / n);
    }
    public readonly struct Quaternion
    {
        public static Vector3 operator *(Quaternion _, Vector3 v) => v;
    }
    public readonly record struct RaycastHit(float distance, Vector3 normal);
    public sealed class CharacterController
    {
        public CharacterController transform => this;
        public Vector3 position;
        internal readonly List<Vector3> passos = new();
        internal readonly Queue<CollisionFlags> contatos = new();

        public CollisionFlags Move(Vector3 passo)
        {
            passos.Add(passo);
            position += passo;
            return contatos.Count > 0 ? contatos.Dequeue() : CollisionFlags.None;
        }
    }
    public static class Mathf
    {
        public static float Min(float x, float y) => Math.Min(x, y);
        public static float Max(float x, float y) => Math.Max(x, y);
    }
    public static class Time { public static float unscaledTime; }
    public static class Application { public static bool isMobilePlatform; }
    public static class Physics
    {
        public const int DefaultRaycastLayers = 1;
        public static int sondas;
        public static float piso, inclinacao, parede;

        public static bool Raycast(Vector3 pos, Vector3 rumo, float distancia,
            int mascara, QueryTriggerInteraction modo)
        {
            sondas++;
            return rumo.x > 0f && parede < distancia;
        }
        public static bool Raycast(Vector3 pos, Vector3 rumo, out RaycastHit hit, float distancia,
            int mascara, QueryTriggerInteraction modo)
        {
            sondas++;
            hit = new RaycastHit(pos.y - piso, Vector3.up * inclinacao);
            return rumo.y < 0f && hit.distance >= 0f && hit.distance <= distancia;
        }
        public static bool SphereCast(Vector3 pos, float raio, Vector3 rumo, out RaycastHit hit, float distancia,
            int mascara, QueryTriggerInteraction modo)
        {
            hit = new RaycastHit(parede, -rumo);
            return parede < distancia && raio > 0f;
        }
    }
}

namespace CostaLivre
{
    using UnityEngine;
    public sealed partial class HarborRun
    {
        private float shoulderSide = 1f;

        internal static CollisionFlags TestarPasso(CharacterController corpo, Vector3 passo, float degrau) =>
            AvancarCapsula(corpo, passo, degrau);

        internal static float TestarBraco(float alcance) =>
            AlcanceAPe(default, Vector3.right, alcance, .17f);

        internal float TestarOmbro(float agora, bool fixar = false)
        {
            Time.unscaledTime = agora;
            EnquadrarAPe(default, default, fixar);
            return shoulderSide;
        }
    }
}
