using Banco;
using UnityEngine;
using UnityEngine.AI;
using System.Runtime.CompilerServices;
using N = System.Numerics;

static bool Mesmo(float a, float b) => BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);
static bool MesmoVetor(Vector3 a, Vector3 b) => Mesmo(a.x, b.x) && Mesmo(a.y, b.y) && Mesmo(a.z, b.z);
static void Exigir(bool condicao, string alvo)
{
    if (!condicao) throw new InvalidOperationException(alvo);
}
static NavMeshBuildSource Marcador(int i) => new()
{
    shape = NavMeshBuildSourceShape.Box,
    size = new Vector3(4, 1, 4),
    transform = Matrix4x4.Translate(new Vector3(i, 0, 0)),
    area = 1
};
static (List<NavMeshBuildSource> fontes, float[] pulsos, int[] nativas, long bytes)
    Medir(List<Caixa> caixas, int prefixo, bool depois)
{
    Fisica.Zerar();
    var fatia = new CostaWorldBuildSlice();
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    var fontes = new List<NavMeshBuildSource>();
    for (int i = 0; i < prefixo; i++) fontes.Add(Marcador(i));
    var pulsos = new List<float>();
    if (depois)
    {
        var ensaio = new Depois(caixas, fontes);
        foreach (float etapa in ensaio.PrepararColisoes(fatia)) pulsos.Add(etapa);
        Exigir(ensaio.Encerrada && ReferenceEquals(ensaio.Fontes, fontes), "lista anterior B");
    }
    else
    {
        var ensaio = new Antes(caixas, fontes);
        foreach (float etapa in ensaio.PrepararColisoes(fatia)) pulsos.Add(etapa);
        Exigir(ensaio.Encerrada && ReferenceEquals(ensaio.Fontes, fontes), "lista anterior A");
    }
    long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
    return (fontes, pulsos.ToArray(), Fisica.Resultado(fatia), bytes);
}

int fontesConferidas = 0, pulsosConferidos = 0, ganhos = 0;
Medir(new List<Caixa> { new Caixa(1, true) }, 64, false);
Medir(new List<Caixa> { new Caixa(1, true) }, 64, true);
foreach (int tamanho in new[] { 0, 1, 33, 95, 256, 1023, 2049, 5260, 8373, 16384 })
    foreach (int rejeitados in new[] { 0, 21, 100 })
    {
        int prefixo = tamanho % 4 == 0 ? 64 : 17;
        var caixas = new List<Caixa>(tamanho);
        for (int i = 0; i < tamanho; i++)
        {
            bool valida = (31 * i + 11) % 100 >= rejeitados;
            caixas.Add(!valida && i % 5 == 0 ? null : new Caixa(i, valida));
        }
        var a = Medir(caixas, prefixo, false);
        var b = Medir(caixas, prefixo, true);
        Exigir(a.fontes.Count == b.fontes.Count && a.pulsos.SequenceEqual(b.pulsos) &&
            a.nativas.SequenceEqual(b.nativas), "tamanho, cadência ou leituras mudaram");
        Exigir(b.bytes <= a.bytes && b.fontes.Capacity <= a.fontes.Capacity, "a reserva aumentou");
        for (int i = 0; i < a.fontes.Count; i++)
        {
            var antes = a.fontes[i];
            var depois = b.fontes[i];
            Exigir(antes.area == depois.area && antes.shape == depois.shape && MesmoVetor(antes.size, depois.size), "forma");
            var ta = antes.transform; var tb = depois.transform;
            for (int j = 0; j < 16; j++) Exigir(Mesmo(ta[j], tb[j]), "ordem ou matriz");
            fontesConferidas++;
        }
        pulsosConferidos += a.pulsos.Length;
        if (b.bytes < a.bytes) ganhos++;
        if (tamanho >= 5260 && rejeitados != 100)
            Console.WriteLine($"{tamanho} caixas/{rejeitados}% descartadas na entrada: capacidade {a.fontes.Capacity} → " +
                $"{b.fontes.Capacity} fontes; {a.bytes:N0} → {b.bytes:N0} B.");
    }
Exigir(ganhos > 0, "não houve reserva evitada");
Console.WriteLine($"{fontesConferidas:N0} fontes e {pulsosConferidos:N0} avanços de preparação equivalentes. " +
    $"Layout das fontes: {Unsafe.SizeOf<NavMeshBuildSource>()} B; {ganhos} casos com alocação menor.");

namespace Banco
{
    internal sealed class CostaWorldBuildSlice
    {
        internal int Avancos;
        internal bool Exhausted => true;
        internal void BeginFrame() => Avancos++;
    }

    internal static class Fisica
    {
        internal static int Sincronizacoes, Consultas;
        internal static void SyncTransforms() => Sincronizacoes++;
        internal static void Zerar() => Sincronizacoes = Consultas = 0;
        internal static int[] Resultado(CostaWorldBuildSlice fatia) => new[] { Sincronizacoes, Consultas, fatia.Avancos };
    }

    internal sealed class Caixa(int id, bool valida)
    {
        internal bool enabled { get { Fisica.Consultas++; return valida || id % 5 != 1; } }
        internal bool isTrigger { get { Fisica.Consultas++; return !valida && id % 5 == 2; } }
        internal Objeto gameObject { get { Fisica.Consultas++; return new Objeto(valida || id % 5 != 3); } }
        internal Pose transform { get { Fisica.Consultas++; return new Pose(id); } }
        internal Vector3 center { get { Fisica.Consultas++; return new Vector3(.27f, -.13f, .42f); } }
        internal Vector3 size { get { Fisica.Consultas++; return new Vector3(valida ? 1.66f : 0f, 2f, 6.36f); } }
    }

    internal readonly struct Objeto(bool ativo)
    {
        internal bool activeInHierarchy { get { Fisica.Consultas++; return ativo; } }
    }

    internal readonly struct Pose(int id)
    {
        internal Vector3 lossyScale
        {
            get { Fisica.Consultas++; return new Vector3(id % 2 == 0 ? 1f : -2f, .5f, 1.75f); }
        }
        internal Quaternion rotation
        {
            get { Fisica.Consultas++; float t = id * .021f; return new Quaternion(0, MathF.Sin(t), 0, MathF.Cos(t)); }
        }
        internal Vector3 TransformPoint(Vector3 v)
        {
            Fisica.Consultas++;
            return new Vector3(-79f + v.x * .4f, v.y + id * .023f, 168f + v.z + id % 618);
        }
    }

    internal static class Matrizes
    {
        internal static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s)
        {
            var m = N.Matrix4x4.CreateScale(s.x, s.y, s.z) *
                N.Matrix4x4.CreateFromQuaternion(new N.Quaternion(q.x, q.y, q.z, q.w)) *
                N.Matrix4x4.CreateTranslation(p.x, p.y, p.z);
            return new Matrix4x4(new(m.M11, m.M12, m.M13, m.M14), new(m.M21, m.M22, m.M23, m.M24),
                new(m.M31, m.M32, m.M33, m.M34), new(m.M41, m.M42, m.M43, m.M44));
        }
    }
}
