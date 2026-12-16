// Dublês apenas para contar criações, liberações e verificar os parâmetros do renderer.
using UnityEngine;
using Object = UnityEngine.Object;

namespace UnityEngine
{
    internal enum PrimitiveType { Cube }
    internal enum ReflectionProbeUsage { BlendProbes, Off, BlendProbesAndSkybox }
    internal enum ShadowCastingMode { Off, On }
    internal static class Application { internal static bool isPlaying => true; }
    internal record struct Color(float r, float g, float b, float a);
    internal readonly record struct Vector3(float x, float y, float z);
    internal readonly record struct Vector2(float x, float y)
    {
        internal static Vector2 one => new(1,1);
        public static Vector2 operator *(Vector2 v, float n) => new(v.x * n, v.y * n);
    }

    internal class Object
    {
        internal bool destruido;
        internal static void Destroy(Object obj)
        {
            if (obj.destruido) throw new System.Exception("destruição dupla");
            obj.destruido = true;
            if (obj is Material) ++Material.liberados;
        }
        // Unity compara o wrapper a null após a destruição nativa, não antes.
        public static bool operator ==(Object x, Object y) =>
            ReferenceEquals(x, y) || (x is null && y.destruido) || (y is null && x.destruido);
        public static bool operator !=(Object x, Object y) => !(x == y);
        public override int GetHashCode() => base.GetHashCode();
        public override bool Equals(object o) => ReferenceEquals(this, o);
    }

    internal sealed class Shader { internal bool isSupported => true; }
    internal sealed class Material : Object
    {
        internal static int criados, liberados;
        internal Color color;
        internal Shader shader;
        internal float brilho, metal;
        internal Material(Shader s) { shader = s; ++criados; }
        internal void SetFloat(string nome, float v)
        {
            if (nome == "_Smoothness") brilho = v;
            else if (nome == "_Metallic") metal = v;
            else throw new System.Exception(nome);
        }
        internal void SetTextureScale(string n, Vector2 v) => throw new System.Exception(n);
        internal void SetTexture(string n, object t) => throw new System.Exception(n);
        internal object GetTexture(string n) => throw new System.Exception(n);
        internal void EnableKeyword(string n) => throw new System.Exception(n);
    }

    internal sealed class Transform
    {
        internal Transform parent;
        internal Vector3 localPosition, localScale;
        internal void SetParent(Transform p, bool mundo) { parent = p; }
    }
    internal sealed class Mesh {}
    internal sealed class MeshFilter { internal Mesh sharedMesh = new(); }
    internal sealed class Collider : Object { internal bool enabled = true; }
    internal sealed class Renderer : Object
    {
        internal Material sharedMaterial;
        internal ShadowCastingMode shadowCastingMode;
        internal ReflectionProbeUsage reflectionProbeUsage;
        internal bool receiveShadows = true;
    }
    internal sealed class GameObject
    {
        internal static GameObject ultimo;
        internal static GameObject CreatePrimitive(PrimitiveType forma) => ultimo = new();
        internal readonly Transform transform = new();
        internal readonly MeshFilter filtro = new();
        internal readonly Collider colisor = new();
        internal readonly Renderer render = new();
        internal string name;
        internal T GetComponent<T>() where T : class =>
            (render as T) ?? (filtro as T) ?? (colisor as T) ?? throw new System.Exception(typeof(T).Name);
    }
}

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private readonly Shader shader = new();
        private readonly Transform root = new();
        private Mesh cubeMesh;
        private readonly Mesh asa = new();
        private Material surfaceTemplate => null;
        private Material detailTemplate;
        private Shader ModeloVidroCosteiro() => null;
        private bool ModeloValido(Material m) => false;
        private Material ModeloUltra() => null;
        private Mesh Talha(string n, PrimitiveType f, Vector3 escala) => n == "Wing blade" ? asa : null;

        private static void Exigir(bool certo)
        {
            if (!certo) throw new System.Exception("Material, dono ou acabamento divergente");
        }

        private static Color RGB(int i) => new()
        {
            r = (byte)(i >> 16) / 255f, g = (byte)(i >> 8) / 255f, b = (byte)i / 255f, a = 1f
        };

        private Renderer Trocar(bool reuso, Transform suporte, Color cor)
        {
            Vector3 p = new(0, 1.02f, -1.82f), e = new(1.35f, .08f, .25f);
            if (reuso) Montar(suporte, cor);
            else Part(suporte, PrimitiveType.Cube, "Wing blade", p, e, cor);
            var go = GameObject.ultimo;
            var r = go.render;
            Exigir(go.filtro.sharedMesh == asa && go.transform.parent == suporte &&
                go.transform.localPosition == p && go.transform.localScale == e &&
                go.colisor.destruido && !go.colisor.enabled && r.shadowCastingMode == ShadowCastingMode.On &&
                r.reflectionProbeUsage == ReflectionProbeUsage.BlendProbes && r.receiveShadows);
            return r;
        }

        private void Conferir(Renderer r, Color cor)
        {
            var m = r.sharedMaterial;
            Exigir(m != null && m.shader == shader && m.color.Equals(cor) &&
                m.brilho == .25f && m.metal == 0f && m == palette[(cor, Finish.Standard)]);
        }

        private static (int Materiais, long Bytes) Rodar(bool reuso, int ciclos)
        {
            var mapa = new HarborBlockout();
            var suporte = new Transform();
            // Duas oficinas, uma garagem e um carro na rua. A garagem e o
            // veículo compartilham a cor inicial; a prévia pode ficar oculta.
            var donos = new Renderer[4];
            var cores = new[] { RGB(11), RGB(12), RGB(13), RGB(13) };
            int inicial = Material.criados;
            long bytes = System.GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < donos.Length; i++) donos[i] = mapa.Trocar(reuso, suporte, cores[i]);
            Exigir(donos[2].sharedMaterial == donos[3].sharedMaterial);
            // Uma cor solicitada antes e outra depois da asa ficam na cidade.
            var fixa = mapa.SolidMaterial(cores[0], Finish.Standard);
            var original = mapa.SolidMaterial(RGB(14), Finish.Standard);
            var metal = mapa.SolidMaterial(cores[1], Finish.Metal);
            Exigir(fixa == donos[0].sharedMaterial && metal != donos[1].sharedMaterial);
            for (int i = 0; i < ciclos; ++i)
            {
                int j = i % 4;
                var velha = donos[j];
                Color anterior = cores[j];
                cores[j] = i % 19 == 0 ? RGB(14) : i % 13 == 0 ? cores[(j + 1) % 4] : RGB(256 + i);
                donos[j] = mapa.Trocar(reuso, suporte, cores[j]);
                // A antiga ainda existe durante o frame e não pode mudar de cor.
                mapa.Conferir(velha, anterior);
                for (int k = 0; k < donos.Length; k++) mapa.Conferir(donos[k], cores[k]);
                Exigir(fixa.color.Equals(RGB(11)) && original.color.Equals(RGB(14)) &&
                    metal.color.Equals(RGB(12)) && metal.metal == .93f && metal.brilho == .46f);
                Object.Destroy(velha);
            }
            foreach (var dono in donos) Object.Destroy(dono);
            mapa.Trocar(reuso, suporte, RGB(51475));
            mapa.Encerrar();
            Exigir(Material.criados == Material.liberados);
            return (Material.criados - inicial, System.GC.GetAllocatedBytesForCurrentThread() - bytes);
        }

        private static void Main()
        {
            Rodar(false, 100);
            Rodar(true, 100);
            var a = Rodar(false, 10000);
            var b = Rodar(true, 10000);
            Exigir(a.Materiais > 8000 && b.Materiais <= 8 && b.Bytes < a.Bytes);
            System.Console.WriteLine($"10.000 trocas; materiais {a.Materiais}→{b.Materiais}; " +
                $"bytes gerenciados da bancada {a.Bytes}→{b.Bytes}; sem destruição dupla ou saldo.");
        }
    }
}
