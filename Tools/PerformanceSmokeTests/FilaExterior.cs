using System;
using System.Collections.Generic;
using CostaLivre;

internal static class FilaExterior
{
    internal static void Testar(Action<bool> verificar)
    {
        var random = new Random(42);
        int comparacoes = 0;
        Comparison<float> comparar = (a,b) => { comparacoes++; return a.CompareTo(b); };
        const int n = 1536;
        var pendentes = new List<float>(n);
        var referencia = new List<float>(n);
        var dados = new float[n];

        // Bordas de árvore completa, empates, origens repetidas e inversões.
        foreach (int tamanho in new[] { 0, 1, 2, 3, 4, 7, 8, 9, 15, 16, 17, 127, 128, 129, 255, 256, 257, 1023, 1024, 1025, n })
        for (int padrao = 0; padrao < 3; ++padrao)
        {
            pendentes.Clear();
            for (int i = 0; i < tamanho; ++i)
                pendentes.Add(padrao == 0 ? i : padrao == 1 ? -i : random.Next(-12, 12));
            referencia.Clear();
            referencia.AddRange(pendentes);
            referencia.Sort(comparar);
            CostaOrcamentoExterior.Preparar(pendentes, comparar);
            for (int i = 0; i < tamanho; ++i)
                verificar(CostaOrcamentoExterior.Retirar(pendentes, comparar) == referencia[i]);
            verificar(pendentes.Count == 0);
        }

        for (int i = 0; i < n; ++i)
        {
            float x = random.Next(-300, 300), z = random.Next(-300, 300);
            dados[i] = CostaOrcamentoExterior.Prioridade(x, z, 20, 25);
            if (x*x + z*z <= 65*65) dados[i] -= 1_000_000f;
        }
        referencia.Clear();
        referencia.AddRange(dados);
        comparacoes = 0;
        referencia.Sort(comparar);
        int sort = comparacoes;
        long Revisar(int repeticoes)
        {
            long antes = GC.GetAllocatedBytesForCurrentThread();
            for (int rep = 0; rep < repeticoes; ++rep)
            {
                pendentes.Clear();
                pendentes.AddRange(dados);
                CostaOrcamentoExterior.Preparar(pendentes, comparar);
                for (int i = 0; i < 10; ++i)
                    verificar(CostaOrcamentoExterior.Retirar(pendentes, comparar) == referencia[i]);
            }
            return GC.GetAllocatedBytesForCurrentThread() - antes;
        }
        comparacoes = 0;
        Revisar(1);
        int fila = comparacoes;
        long alocacao = Revisar(500);
        verificar(fila < sort && alocacao == 0);
        Console.WriteLine($"Bairro: {n} peças, 10 retiradas; {sort} -> {fila} comparações; 500 revisões {alocacao} B.");
    }
}
