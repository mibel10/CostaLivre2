// Fronteiras Unity para comparar as duas revisões reais fora do Player.
using System;
using System.Collections.Generic;
using System.Linq;
using Vec = System.Numerics.Vector3;
using Quat = System.Numerics.Quaternion;

namespace CostaLivre
{
    internal static class CostaWorldDamage { internal enum Surface { Concrete, Metal, Wood, Glass, Earth } }
    internal static class CostaAcousticScene
    {
        internal enum Floor { Concrete, Grass, Earth, Sand, Asphalt, Wood, Water, Metal, Carpet }
    }
    internal sealed class CostaNpcReactions : UnityEngine.Component { }
}

namespace UnityEngine.Rendering { internal enum ShadowCastingMode { Off } }

namespace UnityEngine
{
    internal class Object
    {
        internal string name;
        internal bool destruido;
        internal static int remocoes;
        internal static void Destroy(Object item)
        {
            if (item == null || item.destruido) return;
            item.destruido = true;
            remocoes++;
        }
    }

    internal class Component : Object { internal GameObject gameObject; }
    internal sealed class GameObject : Object
    {
        internal static long leiturasAtivo, leiturasTransform, ativacoes;
        internal bool ligado = true;
        internal bool activeSelf { get { leiturasAtivo++; return ligado; } }
        internal readonly Transform pose = new();
        internal Transform transform { get { leiturasTransform++; return pose; } }
        private Component[] componentes = Array.Empty<Component>();
        internal GameObject(string nome = "") { name = nome; pose.gameObject = this; }
        internal T AddComponent<T>() where T : Component, new()
        {
            var item = new T { gameObject = this };
            Array.Resize(ref componentes, componentes.Length + 1);
            componentes[^1] = item;
            if (item is ParticleSystem) AddComponent<ParticleSystemRenderer>();
            return item;
        }
        internal T GetComponent<T>() where T : Component
        {
            foreach (var item in componentes)
                if (item is T achado) return achado;
            return null;
        }
        internal void SetActive(bool ativo) { ligado = ativo; ativacoes++; }
    }
    internal sealed class Transform : Component
    {
        internal Vector3 position, localScale;
        internal Quaternion rotation;
        internal Transform pai;
        internal readonly List<Transform> filhos = new();
        internal void SetParent(Transform o, bool _) { pai = o; o.filhos.Add(this); }
        internal void SetPositionAndRotation(Vector3 p, Quaternion q) => (position, rotation) = (p, q);
        internal bool IsChildOf(Transform dono)
        {
            for (Transform p = this; p != null; p = p.pai)
                if (p == dono) return true;
            return false;
        }
    }
    internal sealed class Collider : Component
    {
        internal Object attachedRigidbody;
        internal Transform transform => gameObject.transform;
        internal T GetComponentInParent<T>() where T : Component
        {
            for (Transform p = transform; p != null; p = p.pai)
                if (p.gameObject.GetComponent<T>() is T elemento) return elemento;
            return null;
        }
    }
    internal readonly record struct RaycastHit(Collider collider, Vector3 point, Vector3 normal, float distance);
    internal enum QueryTriggerInteraction { Ignore }
    internal static class Physics
    {
        internal const int DefaultRaycastLayers = 1;
        internal static RaycastHit[] contatos = Array.Empty<RaycastHit>();
        internal static bool validar;
        internal static Vector3 origemEsperada;
        internal static long consultas;
        internal static int RaycastNonAlloc(Vector3 origem, Vector3 direcao, RaycastHit[] destino,
            float distancia, int camadas, QueryTriggerInteraction gatilhos)
        {
            if (validar && (origem != origemEsperada + Vector3.up * .08f || direcao != Vector3.down ||
                distancia != 2.05f || camadas != DefaultRaycastLayers || gatilhos != QueryTriggerInteraction.Ignore))
                throw new Exception("O raio para achar o piso mudou.");
            consultas++;
            int n = Math.Min(destino.Length, contatos.Length);
            Array.Copy(contatos, destino, n);
            return n;
        }
    }
    internal static class Time { internal static float time; }
    internal static class Random
    {
        internal static uint estado = 1;
        internal static float Range(float a, float b)
        {
            estado = unchecked(estado * 1664525u + 1013904223u);
            return a + (b - a) * ((estado >> 8) / 16777216f);
        }
    }
    internal static class Application { internal static bool isMobilePlatform; }
    internal static class Resources
    {
        internal static bool semShader;
        internal static T Load<T>(string nome) where T : Shader, new() => semShader ? null : new T { name = nome };
    }
    internal class Shader : Object
    {
        internal static int PropertyToID(string nome) => nome.GetHashCode();
    }
    internal sealed class MaterialPropertyBlock
    {
        internal float forma;
        internal void SetFloat(int id, float valor) => forma = valor;
    }
    internal sealed class Material(Shader shader) : Object { internal readonly Shader programa = shader; }
    internal sealed class Mesh : Object
    {
        internal Vector3[] vertices;
        internal Vector2[] uv;
        internal Color32[] colors32;
        internal int[] triangles;
        internal void UploadMeshData(bool _) { }
    }
    internal sealed class MeshFilter : Component { internal Mesh sharedMesh; }
    internal class MeshRenderer : Component
    {
        internal Material sharedMaterial;
        internal Rendering.ShadowCastingMode shadowCastingMode;
        internal bool receiveShadows;
    }
    internal sealed class ParticleSystemRenderer : MeshRenderer
    {
        internal ParticleSystemRenderMode renderMode;
        internal float lengthScale, velocityScale, forma;
        internal void SetPropertyBlock(MaterialPropertyBlock bloco) => forma = bloco.forma;
    }
    internal enum ParticleSystemRenderMode { Stretch }
    internal enum ParticleSystemSimulationSpace { World }
    internal enum ParticleSystemCollisionType { World }
    internal enum ParticleSystemCollisionQuality { Low, Medium }

    internal sealed class ParticleSystem : Component
    {
        internal static bool capturar;
        internal static long emitidas;
        internal static readonly List<(string, EmitParams)> emissoes = new();
        internal readonly Main main = new();
        internal readonly Ativo emission = new(), shape = new();
        internal readonly Cor colorOverLifetime = new();
        internal readonly Tamanho sizeOverLifetime = new();
        internal readonly Colisao collision = new();
        internal T GetComponent<T>() where T : Component => gameObject.GetComponent<T>();
        internal void Play() { }
        internal void Emit(EmitParams p, int quantidade)
        {
            if (capturar)
                for (int i = 0; i < quantidade; i++) emissoes.Add((gameObject.name, p));
            emitidas += quantidade;
        }

        internal sealed class Main
        {
            internal bool playOnAwake, useUnscaledTime;
            internal ParticleSystemSimulationSpace simulationSpace;
            internal float startSpeed, startLifetime, gravityModifier;
            internal int maxParticles;
        }
        internal class Ativo { internal bool enabled; }
        internal sealed class Cor : Ativo { internal MinMaxGradient color; }
        internal sealed class Tamanho : Ativo { internal MinMaxCurve size; }
        internal sealed class Colisao : Ativo
        {
            internal ParticleSystemCollisionType type;
            internal ParticleSystemCollisionQuality quality;
            internal bool enableDynamicColliders;
            internal int maxCollisionShapes;
            internal float radiusScale, bounce, dampen, lifetimeLoss;
        }
        internal record struct EmitParams(Vector3 position, Vector3 velocity, Color32 startColor,
            float startSize, float startLifetime, float rotation);
        internal readonly record struct MinMaxGradient(Gradient Gradiente);
        internal readonly record struct MinMaxCurve(float Escala, AnimationCurve Curva);
    }

    internal sealed class Gradient { internal void SetKeys(GradientColorKey[] cores, GradientAlphaKey[] alfa) { } }
    internal readonly record struct GradientColorKey(Color Cor, float Tempo);
    internal readonly record struct GradientAlphaKey(float Alfa, float Tempo);
    internal sealed record AnimationCurve(float De, float A, float Ate, float B)
    {
        internal static AnimationCurve Linear(float de, float a, float ate, float b) => new(de, a, ate, b);
    }
    internal readonly record struct Color(float r,float g,float b,float a)
    {
        internal static Color white => new(1,1,1,1);
    }
    internal readonly record struct Color32(byte r,byte g,byte b,byte a)
    {
        internal static long conversoes;
        public static implicit operator Color32(Color c)
        {
            conversoes++;
            static byte Componente(float a) => (byte)MathF.Round(Math.Clamp(a,0f,1f) * 255f);
            return new(Componente(c.r), Componente(c.g), Componente(c.b), Componente(c.a));
        }
    }
    internal readonly record struct Vector2(float x,float y);
    internal readonly record struct Vector3(float x,float y,float z)
    {
        internal static Vector3 up => new(0,1,0);
        internal static Vector3 down => new(0,-1,0);
        internal float sqrMagnitude => x*x + y*y + z*z;
        internal Vec Valor => new(x, y, z);
        internal Vector3 normalized => MathF.Sqrt(sqrMagnitude) is var m && m > .00001f ? this * (1f/m) : default;
        public static Vector3 operator +(Vector3 p, Vector3 q) => new(p.x+q.x, p.y+q.y, p.z+q.z);
        public static Vector3 operator -(Vector3 p, Vector3 q) => new(p.x-q.x, p.y-q.y, p.z-q.z);
        public static Vector3 operator *(Vector3 p, float s) => new(p.x*s, p.y*s, p.z*s);
    }
    internal readonly record struct Quaternion(Quat valor)
    {
        internal static Quaternion Euler(float x, float y, float z) =>
            new(Quat.CreateFromYawPitchRoll(y*MathF.PI/180f, x*MathF.PI/180f, z*MathF.PI/180f));
        internal static Quaternion FromToRotation(Vector3 p, Vector3 q) =>
            new(Quat.Normalize(new Quat(Vec.Cross(p.Valor,q.Valor), Vec.Dot(p.Valor,q.Valor) + 1f)));
        public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.valor * b.valor);
    }
    internal static class Mathf { internal static float Lerp(float a, float b, float t) => a + (b-a)*Math.Clamp(t,0f,1f); }
}
