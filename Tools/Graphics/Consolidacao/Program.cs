global using Matrix4x4 = System.Numerics.Matrix4x4;
using System;
using System.Collections.Generic;
using CostaLivre;
using UnityEngine;

// As sequências, fatias e vetores temporários são do jogo. Mesh, matrizes
// e o coletor são de bancada: não há CombineMeshes nativo ou câmera aqui.
int testes = 0;
void Exigir(bool ok)
{
    if (!ok) throw new Exception($"Divergência na verificação {testes + 1}.");
    testes++;
}

int[] tamanhos = { 1, 2, 7, 23, 24, 25, 47, 48, 49, 95, 96, 97, 192, 193, 511, 512, 513, 1537 };
var plano = new List<(int Grupo, Mesh Forma, Matrix4x4 Local, MeshRenderer Original)>();
var originais = new MeshRenderer[] { null, new(), new() };
var formas = new Mesh[] { new(3), new(2415), new(65535), new(65536) };
for (int i = 0; i < tamanhos[^1]; i++)
for (int g = 0; g < tamanhos.Length * 6; g++)
{
    if (i >= tamanhos[g % tamanhos.Length]) continue;
    var local = Matrix4x4.CreateRotationY(g * .11f) * Matrix4x4.CreateTranslation(i, g, i % 11);
    plano.Add((g, formas[i % formas.Length], local, originais[(g+i) % 3]));
}

var antigo = new Dictionary<int, List<(CombineInstance Fonte, MeshRenderer Original)>>();
var novo = new Dictionary<int, CostaLotesDeCenario.Grupo>();
var pecas = new CostaLotesDeCenario();
foreach (var (g, forma, local, original) in plano)
{
    if (!antigo.TryGetValue(g, out var fila)) antigo.Add(g, fila = new());
    fila.Add((new CombineInstance { mesh = forma, transform = local }, original));
    if (!novo.TryGetValue(g, out var lote)) novo.Add(g, lote = new());
    pecas.Adicionar(lote, forma, local, original);
}

var temporarios = new Dictionary<int, CombineInstance[]>();
var retidos = new Dictionary<CombineInstance[], (int Grupo, int Inicio, Matrix4x4 Celula)>();
foreach (var (g, lote) in novo)
{
    var referencia = antigo[g];
    Exigir(referencia.Count == lote.Quantidade);
    var celula = Matrix4x4.CreateTranslation(-24 * g, 12, 7);
    foreach (bool reter in new[] { false, true })
    {
        int limite = reter ? 96 : 24;
        int cursor = lote.Primeiro;
        for (int inicio = 0; inicio < lote.Quantidade; inicio += limite)
        {
            int n = Math.Min(limite, lote.Quantidade - inicio);
            int proximo = cursor;
            var bloco = pecas.Reunir(ref cursor, n, celula, reter, out long vertices);
            Exigir(bloco.Length == n);
            if (reter) Exigir(retidos.TryAdd(bloco, (g, inicio, celula)));
            else if (temporarios.TryGetValue(n, out var anterior)) Exigir(anterior == bloco);
            else temporarios.Add(n, bloco);
            long total = 0;
            for (int j = 0; j < n; ++j)
            {
                var velho = referencia[inicio + j];
                Exigir(velho.Original == pecas.Original(proximo));
                Exigir(velho.Fonte.mesh == bloco[j].mesh);
                Exigir(celula * velho.Fonte.transform == bloco[j].transform);
                total += velho.Fonte.mesh.vertexCount;
                proximo = pecas.Proxima(proximo);
            }
            Exigir(proximo == cursor && vertices == (reter ? 0 : total));
        }
        Exigir(cursor == -1);
    }
}
// Uma célula registrada permanece legível mesmo após processar todas as demais.
foreach (var (bloco, dados) in retidos)
for (int j=0; j<bloco.Length; ++j)
{
    var fonte = antigo[dados.Grupo][dados.Inicio+j].Fonte;
    Exigir(bloco[j].mesh == fonte.mesh && bloco[j].transform == dados.Celula * fonte.transform);
}
Console.WriteLine($"{testes} verificações; {plano.Count} peças intercaladas; {novo.Count} lotes; " +
    $"{retidos.Count} partes independentes. Sem renderizar.");

// A/B apenas da formação das filas (mesma entrada, sem malhas nativas).
long Medir(bool otimizado)
{
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    if (otimizado)
    {
        var blocos = new CostaLotesDeCenario();
        var grupos = new Dictionary<int, CostaLotesDeCenario.Grupo>();
        foreach (var p in plano)
        {
            if (!grupos.TryGetValue(p.Grupo, out var lote)) grupos.Add(p.Grupo, lote = new());
            blocos.Adicionar(lote, p.Forma, p.Local, p.Original);
        }
        GC.KeepAlive(blocos);
    }
    else
    {
        var grupos = new Dictionary<int, List<(CombineInstance, MeshRenderer)>>();
        foreach (var p in plano)
        {
            if (!grupos.TryGetValue(p.Grupo, out var lista)) grupos.Add(p.Grupo, lista = new());
            lista.Add((new CombineInstance { mesh = p.Forma, transform = p.Local }, p.Original));
        }
        GC.KeepAlive(grupos);
    }
    return GC.GetAllocatedBytesForCurrentThread() - inicio;
}
Medir(false); Medir(true);
long antes = Medir(false), depois = Medir(true);
Exigir(depois < antes);
Console.WriteLine($"Alocação das filas na bancada .NET: {antes} B → {depois} B. Não mede RAM do jogo.");

namespace UnityEngine
{
    internal sealed class Mesh(int vertices) { internal readonly int vertexCount = vertices; }
    internal sealed class MeshRenderer { }
    internal struct CombineInstance
    {
        internal Matrix4x4 transform;
        internal Mesh mesh;
    }
}
