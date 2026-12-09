using System;

namespace CostaLivre
{
    internal static class CostaMolaNumerica
    {
        internal static void Avancar(ref float curso, ref float velocidade, float alvo, float passo, float mola, float amortecedor)
        {
            if (!(passo > 0f))
                return;
            // Euler implícito: limita energia num frame longo sem subdividir cada roda.
            passo = Math.Min(passo, .12f);
            velocidade = (velocidade + mola * passo * (alvo - curso)) /
                (1f + amortecedor * passo + mola * passo * passo);
            curso += velocidade * passo;
            float contido = Math.Clamp(curso, -.19f, .25f);
            if (curso != contido)
            {
                curso = contido;
                velocidade = 0f;
            }
        }
    }
}
