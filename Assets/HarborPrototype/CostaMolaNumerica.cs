using System;

namespace CostaLivre
{
    internal static class CostaMolaNumerica
    {
        internal static void Avancar(ref float curso, ref float velocidade, float alvo, float passo, float mola, float amortecedor)
        {
            if (!(passo > 0f)) return;
            // Ponto médio implícito: menos dissipação artificial em 15/30 Hz
            // do que Euler para trás. Só a matemática de mola é subdividida.
            passo = Math.Min(passo, .12f);
            int n = Math.Max(1, (int)MathF.Ceiling(passo * 60f - .0001f));
            float dt = passo / n;
            float ganho = 1f / (1f + .5f * amortecedor * dt + .25f * mola * dt * dt);
            for (int i = 0; i < n; i++)
            {
                float media = (velocidade + .5f * dt * mola * (alvo - curso)) * ganho;
                velocidade = 2f * media - velocidade;
                curso += media * dt;
                float contido = Math.Clamp(curso, -.19f, .25f);
                if (curso != contido)
                {
                    curso = contido;
                    velocidade = 0f;
                }
            }
        }
    }
}
