using System;
using CostaLivre;

internal static class AderenciaDoCais
{
    internal static void Testar(Action<bool> verificar)
    {
        // A faixa costeira vai além da chuva do evento no eixo X.
        // A 130 m do centro, o carro não deve sentir o temporal.
        Check("piso seco fora da frente", 1f, CostaClimaVisual.Aderencia(0f, .88f, 188f, 56f));
        Check("ponta da frente ainda sem alagamento", .8025014f, CostaClimaVisual.Aderencia(0f, .7f, 67f, 121f));
        Check("alagamento válido no núcleo do cais", .5000000f, CostaClimaVisual.Aderencia(0f, 1f, 58f, 56f));

        // Ruas na faixa da chuva, mas fora da faixa de alagamento.
        Check("só chuva na rua a oeste", .64f, CostaClimaVisual.Aderencia(0f, 1f, 21f, 56f));
        Check("entrada gradual da faixa litorânea", .57f, CostaClimaVisual.Aderencia(0f, 1f, 31f, 56f));
        Check("saída norte da faixa litorânea", .64f, CostaClimaVisual.Aderencia(1f, 1f, 58f, 150.01f));
        Check("chuva atenuada ainda forte o bastante para alagar", .7352307f, CostaClimaVisual.Aderencia(0f, .82f, 59f, 121f));

        // A água acumulada pelo relógio/roteiro não seca fora do temporal.
        foreach (float x in new[] { 0f, 22f, 31f, 58f, 188f, 189f, 300f })
        foreach (float z in new[] { -25.01f, -25f, 56f, 150f, 150.01f })
        foreach (float temporal in new[] { float.NaN, float.PositiveInfinity, -1f, 0f, .3f, .81f })
            Check("umidade de fundo domina chuva local menor",
                CostaClimaVisual.Aderencia(.81f, 0f, x, z), CostaClimaVisual.Aderencia(.81f, temporal, x, z));

        // Recorrer à mesma regra nos dois lados da borda, inclusive com pista já molhada.
        // Nenhum degrau é introduzido ao cruzar o limiar local da poça.
        foreach (float umidade in new[] { 0f, .3f, .55f, .68f, .92f, 1f })
        foreach (float temporal in new[] { .54f, .55f, .7f, .88f, 1f })
        {
            float anterior = CostaClimaVisual.Aderencia(umidade, temporal, 58f, 56f);
            for (int i = 1; i <= 560; i++)
            {
                float x = 58f + .25f * i;
                float atual = CostaClimaVisual.Aderencia(umidade, temporal, x, 56f);
                verificar(atual >= anterior && atual - anterior < .003f && atual is >= .49f and <= 1f);
                if (i >= 520)
                    Check("reentra no piso comum fora do temporal",
                        CostaClimaVisual.Aderencia(umidade, 0f, x, 56f), atual);
                anterior = atual;
            }
        }

        void Check(string cenario, float esperado, float obtido)
        {
            if (Math.Abs(esperado - obtido) >= .00001f)
                throw new InvalidOperationException($"Aderência do cais · {cenario}: {obtido:G9}, esperada {esperado:G9}");
            verificar(float.IsFinite(obtido));
        }
    }
}
