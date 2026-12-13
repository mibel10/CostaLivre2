using System;

namespace CostaLivre
{
    // Resposta espacial: a cadência do toque não altera o curso do analógico.
    internal static class CostaControlesHud
    {
        internal static (float X, float Y) Analogo(float x, float y, float raio, bool dirigindo)
        {
            if (!(raio > .01f) || float.IsInfinity(raio))
                return default;
            float distancia = (float)Math.Sqrt(x * x + y * y);
            if (!(distancia > raio * .12f) || float.IsInfinity(distancia))
                return default;

            float t = (Math.Min(1f, distancia / raio) - .12f) / .88f;
            if (!dirigindo)
            {
                // Mais curso andando devagar; preserve a zona externa da corrida.
                float forca = t * (.78f + .22f * t);
                return (x / distancia * forca, y / distancia * forca);
            }

            // Um pequeno desvio do polegar não vira o carro ao acelerar/recuar.
            // A compensação é angular: permanece igual fora do círculo visível.
            float lateral = Math.Max(0f, Math.Abs(x) - .09f * Math.Abs(y)) / distancia;
            float longitudinal = Math.Max(0f, Math.Abs(y) - .06f * Math.Abs(x)) / distancia;
            float ganho = t / (float)Math.Sqrt(lateral * lateral + longitudinal * longitudinal);
            return (Math.Sign(x) * ganho * lateral, Math.Sign(y) * ganho * longitudinal);
        }

        // Antes, a 20 px do jogador o destino já virava um anel de chegada
        // e perdia a direção. A chegada é em metros, não em pixels da tela.
        internal static float SepararDestino(float px, float metrosXZ, float raioLivre)
        {
            if (!(px > 0f) || !(metrosXZ > 2.5f) || float.IsInfinity(px))
                return 0f;
            return Math.Max(px, raioLivre);
        }

        // Só substitui um pulso por outro mais fraco se o primeiro já decaiu.
        internal static bool ManterPico(float anterior, float novo, float idade, float duracao) =>
            anterior > novo && idade >= 0f && idade < Math.Min(.07f, duracao * .3f);
    }
}
