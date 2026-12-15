using System;
using CostaLivre;

internal static class Chuva
{
    internal static void Testar(Action<bool> verificar)
    {
        long antes = GC.GetAllocatedBytesForCurrentThread();
        float[] original = Referencia();
        long antigo = GC.GetAllocatedBytesForCurrentThread() - antes;
        var reconstruido = new float[CostaSinteseChuva.Duracao];
        antes = GC.GetAllocatedBytesForCurrentThread();
        var gerador = new CostaSinteseChuva();
        long atual = GC.GetAllocatedBytesForCurrentThread() - antes;
        int passos = 0;
        antes = GC.GetAllocatedBytesForCurrentThread();
        while (!gerador.Pronta)
        {
            float[] amostras = gerador.Avancar(out int destino);
            verificar(amostras.Length <= 10000 && destino >= 0 && destino + amostras.Length <= reconstruido.Length);
            Array.Copy(amostras, 0, reconstruido, destino, amostras.Length);
            verificar(++passos <= 13);
        }
        long quente = GC.GetAllocatedBytesForCurrentThread() - antes;
        verificar(passos == 13 && gerador.Avancar(out _) == null);
        verificar(original.Length == reconstruido.Length && atual < antigo / 10 && quente == 0);
        for (int i = 0; i < original.Length; ++i)
            verificar(BitConverter.SingleToInt32Bits(original[i]) == BitConverter.SingleToInt32Bits(reconstruido[i]));
        VerificarMiragem(verificar);
        Console.WriteLine($"Chuva: {original.Length} amostras iguais em {passos} blocos; gerador {antigo} B -> {atual} B; blocos {quente} B.");
    }

    private static void VerificarMiragem(Action<bool> verificar)
    {
        verificar(CostaClimaVisual.Miragem(1f, 0f, 0f, 0f) == 1f);
        verificar(CostaClimaVisual.Miragem(.5f, 0f, 0f, 0f) == 0f);
        verificar(CostaClimaVisual.Miragem(float.NaN, 0f, 0f, 0f) == 0f);
        verificar(CostaClimaVisual.Miragem(1f, .2f, 0f, 0f) == 0f);
        verificar(CostaClimaVisual.Miragem(1f, 0f, .9f, 0f) == 0f);
        verificar(CostaClimaVisual.Miragem(1f, 0f, 0f, .3f) == 0f);

        for (int i = 0; i <= 90; ++i)
        {
            float antes = i * .01f, depois = antes + .01f;
            verificar(CostaClimaVisual.Miragem(depois, .02f, .1f, .05f) >=
                CostaClimaVisual.Miragem(antes, .02f, .1f, .05f));
            verificar(CostaClimaVisual.Miragem(.8f, depois, .1f, 0f) <=
                CostaClimaVisual.Miragem(.8f, antes, .1f, 0f));
            verificar(CostaClimaVisual.Miragem(.8f, 0f, depois, .05f) <=
                CostaClimaVisual.Miragem(.8f, 0f, antes, .05f));
            verificar(CostaClimaVisual.Miragem(.8f, .01f, .1f, depois) <=
                CostaClimaVisual.Miragem(.8f, .01f, .1f, antes));
        }
    }

    // Sequência de referência do gerador anterior, sem a camada nativa AudioClip.
    private static float[] Referencia()
    {
        const int taxa = 24000;
        const int duracao = taxa * 5;
        const int transicao = taxa / 12;
        var amostras = new float[duracao + transicao];
        var acaso = new System.Random(321);
        float grave = 0f, medio = 0f, gotas = 0f;
        for (int i = 0; i < amostras.Length; i++)
        {
            float ruido = (float)(acaso.NextDouble() * 2 - 1);
            grave += (ruido - grave) * .024f;
            medio += (ruido - medio) * .29f;
            gotas *= .87f;
            if (acaso.NextDouble() < .014)
                gotas += (float)(acaso.NextDouble() * .23 - .115);
            amostras[i] = grave * .66f + medio * .24f + (ruido - medio) * .095f + gotas;
        }
        var loop = new float[duracao];
        System.Array.Copy(amostras, loop, duracao);
        for (int i = 0; i < transicao; i++)
            loop[i] = amostras[duracao + i] + (amostras[i] - amostras[duracao + i]) * (i / (float)transicao);
        return loop;
    }
}
