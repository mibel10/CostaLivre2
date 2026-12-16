// Fronteiras instrumentadas da bancada .NET, não simulação do PhysX nem do renderizador.
using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class HarborStreetLights
    {
        public bool ligado = true;
        internal void Alimentar(int poste, bool estado) => ligado = estado;
    }
}

namespace UnityEngine
{
    internal class Object
    {
        public bool destruido;
        public static void Destroy(Object o)
        {
            if (o is GameObject go)
            {
                go.transform.destruido = true;
                if (go.colisor != null) go.colisor.destruido = true;
                foreach (var malha in go.filhos)
                    if (malha != null) malha.destruido = true;
            }
            o.destruido = true;
        }

        protected void ExigirObjetoVivo()
        {
            if (destruido) throw new InvalidOperationException("Acesso a objeto Unity destruído");
        }
        public static bool operator ==(Object a, Object b) => ReferenceEquals(a,b) ||
            (a is null && b.destruido) || (b is null && a.destruido);
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => base.GetHashCode();
    }

    internal class MonoBehaviour : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public bool enabled = true;
        public T[] GetComponentsInChildren<T>(bool _) => (T[])(object)gameObject.filhos;
    }

    internal class GameObject : Object
    {
        public int layer;
        private bool ativo = true;
        public bool activeSelf { get { ExigirObjetoVivo(); return ativo; } }
        public int ativacoes;
        private readonly Transform pose = new();
        public Transform transform { get { ExigirObjetoVivo(); return pose; } }
        public Renderer[] filhos = Array.Empty<Renderer>();
        public Collider colisor;
        public Rigidbody corpo;
        public T AddComponent<T>() where T : MonoBehaviour, new()
        {
            var c = new T { gameObject = this };
            if (c is Collider col) colisor = col;
            if (c is Rigidbody rb) corpo = rb;
            return c;
        }
        public T GetComponent<T>() where T : class => typeof(T) == typeof(Renderer)
            ? (filhos.Length == 0 ? null : filhos[0] as T) : corpo as T;
        public bool TryGetComponent(out Collider c) => (c = colisor) != null;
        public void SetActive(bool v) { ExigirObjetoVivo(); ativacoes++; ativo = v; }
    }
    internal class Collider : MonoBehaviour
    {
        public new bool enabled
        {
            get { ExigirObjetoVivo(); return base.enabled; }
            set { ExigirObjetoVivo(); base.enabled = value; }
        }
    }
    internal enum CameraType { Game, SceneView, Reflection }
    internal class Camera : MonoBehaviour
    {
        public static Camera main;
        public static Camera[] outras = Array.Empty<Camera>();
        public CameraType cameraType = CameraType.Game;
        public object targetTexture;
        public static int consultas;
        public static int allCamerasCount => outras.Length + (main != null ? 1 : 0);
        public static int GetAllCameras(Camera[] destino)
        {
            consultas++;
            int i = 0;
            if (main != null) destino[i++] = main;
            foreach (var cam in outras) destino[i++] = cam;
            return i;
        }
        public bool isActiveAndEnabled => enabled;
    }
    internal class Transform : Object
    {
        public Vector3 position, localPosition;
        public Quaternion localRotation;
        public Transform parent;
        public Vector3 TransformPoint(Vector3 p) => position + p;
        public void SetParent(Transform t, bool _) => parent = t;
        public void GetLocalPositionAndRotation(out Vector3 v, out Quaternion q) => (v, q) = (localPosition, localRotation);
        public void SetLocalPositionAndRotation(Vector3 v, Quaternion q) => (localPosition, localRotation) = (v, q);
    }

    internal class Renderer : MonoBehaviour
    {
        public Material sharedMaterial;
        public MaterialPropertyBlock cores = new();
        public bool HasPropertyBlock() => cores.mascara != 0;
        public void GetPropertyBlock(MaterialPropertyBlock destino) => destino.Copiar(cores);
        public void SetPropertyBlock(MaterialPropertyBlock fonte) => cores.Copiar(fonte);
    }
    internal struct Color
    {
        public float r, g, b, a;
        public static Color operator *(Color cor, float v) => new()
            { r = cor.r * v, g = cor.g * v, b = cor.b * v, a = cor.a * v };
    }
    internal class Material(int mascara) : Object
    {
        public static int consultas;
        public Color color = new() { r = 1f, g = 1f, b = 1f, a = 1f };
        public bool HasProperty(int id) { consultas++; return (mascara & id) != 0; }
        public Color GetColor(int id) => Has(id) ? color : throw new Exception("propriedade ausente");
        private bool Has(int id) => (mascara & id) != 0;
    }
    internal static class Shader { public static int PropertyToID(string nome) => nome == "_BaseColor" ? 1 : 2; }
    internal class MaterialPropertyBlock
    {
        public const int Ventania = 4;
        public static int criados;
        public MaterialPropertyBlock() => criados++;
        public int mascara;
        public bool isEmpty => mascara == 0;
        private Color principal, alternativa;
        private float vento;
        public void Copiar(MaterialPropertyBlock b) => (mascara, principal, alternativa, vento) =
            (b?.mascara ?? 0, b?.principal ?? default, b?.alternativa ?? default, b?.vento ?? 0f);
        public void Clear() => Copiar(null);
        public void SetFloat(int id, float valor) { mascara |= id; vento = valor; }
        public float GetFloat(int id) => (mascara & id) != 0 ? vento : 0f;
        public void SetColor(int id, Color c) { mascara |= id; if (id == 1) principal = c; else alternativa = c; }
        public Color GetColor(int id) => id == 1 ? principal : alternativa;
        public bool HasColor(int id) => (mascara & id) != 0;
    }
    internal static class Time
    {
        public static int acessos;
        public static float instante;
        public static float time { get { acessos++; return instante; } }
        public static float unscaledTime => time;
    }
    internal static class Mathf
    {
        public static int limites;
        public const float PI = MathF.PI;
        public static int Clamp(int v,int min,int max) { limites++; return Math.Clamp(v,min,max); }
        public static float Clamp(float v,float min,float max) => Math.Clamp(v,min,max);
        public static float Clamp01(float v) => Math.Clamp(v,0,1);
        public static float Abs(float v) => MathF.Abs(v);
        public static float Sign(float v) => MathF.Sign(v);
        public static float Sin(float v) => MathF.Sin(v);
        public static float Lerp(float a,float b,float t) => a + (b-a)*t;
        public static float SmoothStep(float a,float b,float t) => Lerp(a,b,t*t*(3-2*t));
    }
    internal readonly record struct Vector3(float x,float y,float z)
    {
        public static Vector3 up => new(0,1,0);
        public static Vector3 forward => new(0,0,1);
        public static Vector3 operator +(Vector3 v,Vector3 w) => new(v.x+w.x,v.y+w.y,v.z+w.z);
        public static Vector3 operator -(Vector3 v,Vector3 w) => v + w * -1;
        public static Vector3 operator *(Vector3 v,float s) => new(v.x*s,v.y*s,v.z*s);
        public float sqrMagnitude => x*x+y*y+z*z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => this * (1/magnitude);
        public static Vector3 Cross(Vector3 a,Vector3 b) => new(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
    }
    internal readonly record struct Quaternion(float x, float y, float z)
    {
        public static Quaternion Euler(float x,float y,float z) => new(x,y,z);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator *(Quaternion q,Vector3 v) => q == default ? v : throw new NotSupportedException();
    }
    internal enum ForceMode { VelocityChange }
    internal enum CollisionDetectionMode { ContinuousDynamic, Discrete }
    internal enum QueryTriggerInteraction { Ignore }
    internal class Rigidbody : MonoBehaviour
    {
        public bool isKinematic;
        public CollisionDetectionMode collisionDetectionMode;
        public float mass,linearDamping,angularDamping;
        public int impulsos;
        public void AddForceAtPosition(Vector3 v,Vector3 p,ForceMode m) => impulsos++;
        public void AddTorque(Vector3 t,ForceMode m) => impulsos++;
    }
    internal static class Physics
    {
        public const int DefaultRaycastLayers = 1;
        public static Collider[] contatos;
        public static int consultas;
        public static int OverlapSphereNonAlloc(Vector3 p,float raio,Collider[] hits,int layers,QueryTriggerInteraction q)
        {
            if (p != new Vector3(0,.75f,2) || raio != .8f || q != QueryTriggerInteraction.Ignore || layers != 1)
                throw new Exception("consulta de colisão modificada");
            consultas++;
            contatos.CopyTo(hits,0);
            return contatos.Length;
        }
    }
}
