using Banco;
using UnityEngine;
using System.Diagnostics;

string folder = "Assets/HarborPrototype/Resources/Harbor";
var materiais = new Tinta[2] { new(), new() };
var raiz = new Raiz();
var dados = new List<Dados>();
int lotesRodovia = 0;
foreach (bool leve in new[] { true, false })
{
    var cidade = new Banco.CostaCity(leve);
    foreach (float _ in cidade.MontarPistas(new())) { }
    if (cidade.art.Pocas != 4) throw new Exception("Faltou uma das quatro depressões no final da rodovia");
    var lotes = cidade.art.Agrupar(raiz);
    int n = lotes.Sum(d => d.Fontes.Length);
    lotesRodovia += lotes.Count;
    Console.WriteLine($"Rodovia {(leve ? "leve" : "detalhada")}: {n} fontes em {lotes.Count} lotes do gerador real, com dublês de primitivas.");
    dados.AddRange(lotes);
}
int geom = 0;
foreach (string caminho in Directory.GetFiles(folder, "AtelieCidade*.bytes").Order())
{
    using var r = new BinaryReader(File.OpenRead(caminho));
    if (r.ReadUInt32() != 0x324D4C43) throw new Exception("CLM2 inválido");
    int total = r.ReadUInt16();
    for (int i = 0; i < total; i++)
    {
        r.ReadString();
        int lote = r.ReadByte();
        var formas = new Malha[lote];
        for (int j = 0; j < lote; j++)
        {
            r.ReadString(); r.BaseStream.Position += 18;
            int v = r.ReadUInt16(), t = r.ReadUInt16();
            var min = new UnityEngine.Vector3(float.PositiveInfinity, float.PositiveInfinity, float.PositiveInfinity);
            var max = -min;
            for (int k = 0; k < v; k++)
            {
                var x = new UnityEngine.Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) * .001f;
                r.BaseStream.Position += 10;
                min = UnityEngine.Vector3.Min(min, x); max = UnityEngine.Vector3.Max(max, x);
            }
            r.BaseStream.Position += t * 2;
            formas[j] = new Malha(v, new Bounds((min + max) * .5f, max - min), (uint)t);
            geom++;
        }
        // Quadra de teste: repetições consecutivas e intercaladas usando a
        // mesma geometria assinada que é usada pelo jogo, com poses diversas.
        var p = new UnityEngine.Vector3(-79f + i * .33f, 0f, i * 1.15f);
        int n = lote % 8 + 1;
        Fonte[] fontes = new Fonte[n * lote];
        for (int k = 0; k < fontes.Length; k++)
        {
            int f = i % 2 == 0 ? k / n : k % lote;
            fontes[k] = new Fonte(formas[f], 0, Arte.Pose(new UnityEngine.Vector3(13f * k / (fontes.Length + .5f), k * .23f, -7f), UnityEngine.Vector3.one, k * 5f));
        }
        dados.Add(new Dados(raiz, p, materiais[i % 2], false, 2, 1, fontes, .04f));
    }
    if (r.BaseStream.Position != r.BaseStream.Length) throw new Exception("leitura CLM2");
}
var fontesGrupo = new List<Dados>();
foreach (int tamanho in new[] { 0, 1, 3, 24, 96, 97, 272, 516 })
{
    var malha = new Malha(8192, new Bounds(new UnityEngine.Vector3(-9, 2, 7), new UnityEngine.Vector3(3, 4, 5)), 173, 10, uint.MaxValue);
    Fonte[] entradas = Enumerable.Range(0, tamanho).Select(i => new Fonte(
       malha, i / 7 % 3, Arte.Pose(new UnityEngine.Vector3(-i * .02f, 2f, 8f), new UnityEngine.Vector3(-1f, (i + 1) * .03f, .97f), i * 15f))).ToArray();
    fontesGrupo.Add(new Dados(raiz, UnityEngine.Vector3.one, materiais[0], true, 1, 3, entradas, 0f));
}
var antes = new Antes(); var depois = new Depois();
(int[] chamadas, int partes) Processar(bool b, IEnumerable<Dados> seq)
{
    antes.Limpar(); depois.Limpar(); Contagem.Zerar();
    foreach (Dados d in seq)
    {
        if (b) depois.Registrar(d.Raiz, d.Centro, d.Material, d.Sombra, d.Reflexo, d.Luz, d.Fontes, d.Limiar);
        else antes.Registrar(d.Raiz, d.Centro, d.Material, d.Sombra, d.Reflexo, d.Luz, d.Fontes, d.Limiar);
    }
    return (new[] { Contagem.Mesh, Contagem.Vertices, Contagem.Indices, Contagem.Bounds }, b ? depois.Quantidade : antes.Quantidade);
}
int comparar = 0;
void Verificar(IEnumerable<Dados> sequencia, string nome)
{
    var a = Processar(false, sequencia);
    var b = Processar(true, sequencia);
    if (a.partes != b.partes) throw new Exception("número de partes");
    // Processar limpa a outra versão; registrar novamente antes de comparar.
    foreach (Dados d in sequencia) antes.Registrar(d.Raiz, d.Centro, d.Material, d.Sombra, d.Reflexo, d.Luz, d.Fontes, d.Limiar);
    int oi = 0;
    foreach (Dados d in sequencia)
        for (int off = 0; off < d.Fontes.Length; off += 96)
        {
            Resultado x = antes.Obter(oi), y = depois.Obter(oi++);
            if (BitConverter.SingleToInt32Bits(x.Raio) != BitConverter.SingleToInt32Bits(y.Raio) || x.Est != y.Est || x.Longo != y.Longo ||
               x.Raiz != y.Raiz || x.Tinta != y.Tinta || x.Centro != y.Centro || x.Sombras != y.Sombras || x.Reflexo != y.Reflexo ||
               x.Luz != y.Luz || x.Limiar != y.Limiar || x.Fontes.Length != Math.Min(96, d.Fontes.Length - off) || y.Fontes.Length != x.Fontes.Length)
                throw new Exception("metadados:" + oi);
            if (d.Fontes.Length <= 96 && (!ReferenceEquals(d.Fontes, x.Fontes) || !ReferenceEquals(d.Fontes, y.Fontes))) throw new Exception("cópia desnecessária");
            for (int j = 0; j < x.Fontes.Length; j++)
            {
                if (!Fonte.Mesma(d.Fontes[off + j], x.Fontes[j]) || !Fonte.Mesma(x.Fontes[j], y.Fontes[j])) throw new Exception("mudou ordem, referência ou pose");
                comparar++;
            }
        }
    if (oi != a.partes || a.chamadas[0] != 3 * b.chamadas[0]) throw new Exception("percurso ou fetch");
    for (int j = 1; j < a.chamadas.Length; j++)
        if (a.chamadas[j] < b.chamadas[j]) throw new Exception("custo extra");
    if (nome == "rodovia" && a.chamadas[1] <= b.chamadas[1])
        throw new Exception("A rodovia não exercitou reaproveitamento de metadados.");
    Console.WriteLine($"{nome}: {a.partes} partes; [mesh,vertices,indices,limites] {string.Join(",", a.chamadas)} -> {string.Join(",", b.chamadas)}.");
}
Verificar(dados.Take(lotesRodovia).ToArray(), "rodovia");
Verificar(dados, "rodovia + módulos");
Verificar(fontesGrupo, "vazio, maior de 16 bits, múltiplas submalhas e partição");
var todasUnicas = new Dados(raiz, UnityEngine.Vector3.zero, materiais[1], false, 1, 2, Enumerable.Range(0, 1921)
    .Select(i => new Fonte(new Malha(i + 9, new Bounds(UnityEngine.Vector3.one, UnityEngine.Vector3.one * (1f + i % 31)), (uint)((i + 1) * 3)),
        0, Arte.Pose(UnityEngine.Vector3.one, UnityEngine.Vector3.one * (.2f + (i % 13)), i))).ToArray(), 0f);
Verificar(new[] { todasUnicas }, "pior caso, 1.921 malhas distintas");

// Garantir que regiões retêm os mesmos metadados, que a próxima chamada pode
// ler a malha alterada e que parâmetros inválidos continuam chegando à Unity.
var unica = new Malha(123, new Bounds(UnityEngine.Vector3.zero, UnityEngine.Vector3.one), 6);
var partida = new Dados(raiz, UnityEngine.Vector3.zero, materiais[0], true, 0, 2, new[] { new Fonte(unica, 0, UnityEngine.Matrix4x4.identity) }, 0f);
long antigo = 0;
var temporario = new Depois();
for (int rodada = 0; rodada < 32; rodada++)
{
    temporario.Registrar(partida.Raiz, partida.Centro, partida.Material, partida.Sombra, partida.Reflexo, partida.Luz, partida.Fontes, partida.Limiar);
    var atual = temporario.Obter(rodada);
    if (atual.Est <= antigo || atual.Raio != unica.local.extents.x + unica.local.extents.z) throw new Exception("estado desatualizado");
    antigo = atual.Est;
    unica.count++; unica.local.extents += UnityEngine.Vector3.one;
}
foreach (Fonte fonte in new[] { new Fonte(null, -1, UnityEngine.Matrix4x4.identity), new Fonte(unica, -1, UnityEngine.Matrix4x4.identity), new Fonte(unica, 1, UnityEngine.Matrix4x4.identity) })
{
    Type Capturar(bool b)
    {
        try { Processar(b, new[] { partida with { Fontes = new[] { partida.Fontes[0], fonte } } }); return null; }
        catch (Exception e) { return e.GetType(); }
    }
    if (Capturar(false) is not Type rejeitada || Capturar(true) != rejeitada) throw new Exception("fallback de parâmetro alterado");
}
Console.WriteLine($"{geom} grupos de geometria real e {comparar} fontes comparadas. 32 mutações entre registros e três erros equivalentes.");
var fixture = dados.Concat(fontesGrupo).ToArray();
void Lote(bool b, int n)
{
    for (int i = 0; i < n; i++)
    {
        if (b) { depois.Limpar(); foreach (Dados d in fixture) depois.Registrar(d.Raiz, d.Centro, d.Material, d.Sombra, d.Reflexo, d.Luz, d.Fontes, d.Limiar); }
        else { antes.Limpar(); foreach (Dados d in fixture) antes.Registrar(d.Raiz, d.Centro, d.Material, d.Sombra, d.Reflexo, d.Luz, d.Fontes, d.Limiar); }
    }
}
Lote(false, 8); Lote(true, 8);
var tempos = new List<(long Antes, long Depois, double msA, double msD)>();
(long bytes, double ms) Medir(bool nova)
{
    long s = Stopwatch.GetTimestamp();
    long bytes = GC.GetAllocatedBytesForCurrentThread(); Lote(nova, 25);
    return (GC.GetAllocatedBytesForCurrentThread() - bytes, Stopwatch.GetElapsedTime(s).TotalMilliseconds);
}
for (int i = 0; i < 11; i++)
{
    (long B, double M) a, b;
    if (i % 2 == 0) { a = Medir(false); b = Medir(true); } else { b = Medir(true); a = Medir(false); }
    tempos.Add((a.B, b.B, a.M, b.M));
}
Console.WriteLine($"A/B mediana 25 passagens, .NET com dublês: {tempos.Select(a => a.Antes).Order().ElementAt(5)} B -> {tempos.Select(a => a.Depois).Order().ElementAt(5)} B; {tempos.Select(a => a.msA).Order().ElementAt(5):F3} -> {tempos.Select(a => a.msD).Order().ElementAt(5):F3} ms.");
internal readonly record struct Resultado(UnityEngine.Vector3 Centro, float Raio, Tinta Tinta, bool Sombras, int Reflexo, int Luz,
    Fonte[] Fontes, bool Longo, long Est, Raiz Raiz, float Limiar);
internal readonly record struct Dados(Raiz Raiz, UnityEngine.Vector3 Centro, Tinta Material, bool Sombra, int Reflexo, int Luz, Fonte[] Fontes, float Limiar);
