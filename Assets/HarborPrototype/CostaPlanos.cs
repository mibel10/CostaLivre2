using System;

namespace CostaLivre
{
    internal static class CostaPlanos
    {
        // Preserve pelo menos 10% de cada plano fora das duas dissoluções.
        // O plano seguinte também pode ser mais curto do que a transição.
        internal static double Sobreposicao(double anterior, double proximo, double pedido)
        {
            if (!double.IsFinite(anterior) || !double.IsFinite(proximo) || !double.IsFinite(pedido) ||
                !(anterior > 0d && proximo > 0d)) return 0d;
            return Math.Clamp(pedido, 0d, Math.Min(anterior, proximo) * .45d);
        }

        internal static bool Terminou(double relogio, double fim) =>
            !double.IsFinite(relogio) || !double.IsFinite(fim) || relogio < 0d || relogio >= fim;

        internal static bool FalaValida(float inicio, float duracao, float expressao) =>
            inicio is >= 0f and <= 86400f && duracao is > 0f and <= 86400f && float.IsFinite(expressao);

        internal static float Entrada(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t*t*(3f-2f*t);
        }

        // A câmera já pode estar voltando ao jogador durante a última fala.
        // Preserve a faixa de leitura até o fim da legenda, sem estender a cena.
        internal static float FaixaInferior(float tempo, double inicioSaida, double fim, float fimLegenda)
        {
            if (Terminou(tempo, fim)) return 0f;
            double inicio = Math.Max(inicioSaida, fimLegenda);
            if (tempo <= inicio) return 1f;
            return 1f - Entrada((float)((tempo - inicio) / (fim - inicio)));
        }

        internal static float Atencao(float segundos, float duracao)
        {
            if (!float.IsFinite(segundos) || !float.IsFinite(duracao) || duracao <= 0f) return 0f;
            float ate = Math.Min(.28f, duracao * .35f);
            return Entrada(segundos / ate) * Entrada((duracao - segundos) / ate);
        }

        internal static float Enfase(float fase, float expressao)
        {
            // Um aceno de confirmação, com retorno menor que o impulso.
            float impulso = Entrada((fase - .13f) * 4.6f) - Entrada((fase - .34f) * 4.6f);
            float retorno = Entrada((fase - .45f) * 5.4f) - Entrada((fase - .67f) * 4.6f);
            return Math.Clamp(expressao, -1f, 1f) * (impulso - retorno * .32f);
        }
    }
}
