using System.Runtime.CompilerServices;
using UnityEngine;

namespace Banco
{
    internal static class Contagem
    {
        internal static int Mesh, Vertices, Indices, Bounds;
        internal static void Zerar() => Mesh = Vertices = Indices = Bounds = 0;
    }
    internal sealed class Raiz { }
    internal sealed class Tinta { }
    internal sealed class Malha(int v, Bounds caixa, params uint[] valores)
    {
        internal int count = v;
        internal Bounds local = caixa;
        internal Bounds bounds { [MethodImpl(MethodImplOptions.NoInlining)] get { Contagem.Bounds++; return local; } }
        internal int vertexCount { [MethodImpl(MethodImplOptions.NoInlining)] get { Contagem.Vertices++; return count; } }
        [MethodImpl(MethodImplOptions.NoInlining)] internal uint GetIndexCount(int i) { Contagem.Indices++; return valores[i]; }
    }
    internal readonly struct Fonte(Malha m, int sub, UnityEngine.Matrix4x4 pose)
    {
        private readonly Malha original = m;
        internal Malha mesh { [MethodImpl(MethodImplOptions.NoInlining)] get { Contagem.Mesh++; return original; } }
        internal readonly int subMeshIndex = sub;
        internal readonly UnityEngine.Matrix4x4 transform = pose;
        internal static bool Mesma(Fonte a, Fonte b) => ReferenceEquals(a.original, b.original) && a.subMeshIndex == b.subMeshIndex && MatrizIgual(a.transform, b.transform);
        private static bool MatrizIgual(Matrix4x4 a, Matrix4x4 b)
        {
            for (int i = 0; i < 16; i++)
                if (BitConverter.SingleToInt32Bits(a[i]) != BitConverter.SingleToInt32Bits(b[i])) return false;
            return true;
        }
    }
    internal static class HarborBlockout { internal enum Marca { Poca } }
    internal sealed class Arte
    {
        // Impressões são GameObjects, não os quads de modulosUrbanos.
        // Contar separadamente, sem adulterar o grupo de fontes do ensaio.
        internal int Pocas { get; private set; }
        internal void ImprimirRua(HarborBlockout.Marca marca, Vector3 p, float l, float f, float giro)
        {
            if (marca != HarborBlockout.Marca.Poca || l <= 0 || f <= 0 || !float.IsFinite(p.x + p.y + p.z + giro))
                throw new InvalidOperationException("Marca da rodovia inválida");
            Pocas++;
        }
        private readonly Dictionary<(int, int, int), Malha> modelos = new();
        private readonly Dictionary<(Color, string), Tinta> cores = new();
        private readonly Malha cubo = new(24, new Bounds(Vector3.zero, Vector3.one), 36);
        private readonly List<(Vector3 pos, Fonte fonte, Tinta tinta, bool fino)> modulos = new(), cubos = new();
        internal void PinturaDoPorto(float x, float z, float largura, float fundo, Color cor, float giro = 0) =>
            Revestir(x, z, largura, fundo, giro, 0, cor, "TintaViaria");
        internal void FaixaDePedestres(float x, float z, float largura, float fundo, Color cor, int ordem)
        {
            var tinta = CostaLivre.CostaOrlaPorto.Carimbo(largura, fundo, ordem);
            Revestir(x, z, tinta.L, tinta.P, tinta.Giro, tinta.Fase, cor, "TintaViaria");
        }
        internal void PisoDaRodovia(float x, float z, float largura, float fundo, Color cor, bool passeio) =>
            Revestir(x, z, largura, fundo, 0, Mathf.Repeat(z - fundo * .5f, passeio ? 1.6f : 8f), cor, passeio ? "ExposedPaving" : "Acostamento");
        internal void Box(string _, Vector3 a, Vector3 b, Color c, bool d) { } // marco sólido, fora só dos lotes visuais
        internal void Sign(string _, Vector3 a, float b, Color c, float d) { } // letra fora do grupo de rua
        internal void BatchDecoration(Vector3 p, Vector3 tamanho, Color cor, bool fine = false) =>
            cubos.Add((p, new Fonte(cubo, 0, Pose(p, tamanho, 0f)), Material(cor, "Padrão"), fine));
        private void Revestir(float x, float z, float largura, float fundo, float giro, float fase, Color cor, string material)
        {
            var chave = (Math.Max(1, Mathf.RoundToInt(largura * 100)), Math.Max(1, Mathf.RoundToInt(fundo * 100)), Mathf.RoundToInt(fase * 100));
            if (!modelos.TryGetValue(chave, out var forma)) modelos.Add(chave, forma = new Malha(4, new Bounds(Vector3.zero, new Vector3(1, 0, 1)), 6));
            var p = new Vector3(x, .016f, z);
            modulos.Add((p, new Fonte(forma, 0, Pose(p, new Vector3(largura, 1, fundo), giro)), Material(cor, material), false));
        }
        private Tinta Material(Color c, string nome)
        {
            if (!cores.TryGetValue((c, nome), out var t)) cores.Add((c, nome), t = new Tinta());
            return t;
        }
        internal static UnityEngine.Matrix4x4 Pose(Vector3 p, Vector3 s, float giro)
        {
            float r = giro * (MathF.PI / 180), c = MathF.Cos(r), d = MathF.Sin(r);
            return new UnityEngine.Matrix4x4(new UnityEngine.Vector4(c * s.x, 0, -d * s.x, 0), new UnityEngine.Vector4(0, s.y, 0, 0),
              new UnityEngine.Vector4(d * s.z, 0, c * s.z, 0), new UnityEngine.Vector4(p.x, p.y, p.z, 1));
        }
        internal List<Dados> Agrupar(Raiz r)
        {
            var porCelula = cubos.Concat(modulos).GroupBy(d => (
              X: (int)MathF.Floor(d.pos.x / 24), Z: (int)MathF.Floor(d.pos.z / 24), d.tinta, d.fino));
            List<Dados> resultado = new();
            foreach (var par in porCelula)
            {
                var centro = new Vector3((par.Key.X + .5f) * 24, 0, (par.Key.Z + .5f) * 24);
                foreach (var fatia in par.Chunk(96))
                {
                    var fontes = fatia.Select(d => new Fonte(d.fonte.mesh, d.fonte.subMeshIndex, UnityEngine.Matrix4x4.Translate(-centro) * d.fonte.transform)).ToArray();
                    resultado.Add(new Dados(r, centro, par.Key.tinta, true, 2, 1, fontes, par.Key.fino ? .064f : 0f));
                }
            }
            return resultado;
        }
    }
}
