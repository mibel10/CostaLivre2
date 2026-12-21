using System;

namespace CostaLivre
{
    internal static class CostaDanoVeicular
    {
        // Preserva o teto por colisão, mas dá mais peso às batidas fortes.
        // A curvatura evita amassado de carro inteiro após alguns toques leves.
        internal static float Incremento(float intensidade, float fatorBlindagem)
        {
            if (!float.IsFinite(intensidade) || !float.IsFinite(fatorBlindagem) ||
                intensidade <= 3.5f || fatorBlindagem <= 0f) return 0f;
            float t = Math.Clamp((intensidade - 3.5f) / (27f - 3.5f), 0f, 1f);
            return .66f * Math.Min(1f, fatorBlindagem) * t * (.54f + .46f * t);
        }

        internal static int LadoDaAvaria(int existente, int novo, float danoAnterior, float incremento)
        {
            existente = Math.Clamp(existente, -1, 1);
            novo = Math.Clamp(novo, -1, 1);
            if (!(incremento > 0f) || !float.IsFinite(incremento) || !float.IsFinite(danoAnterior))
                return existente;
            // Impactos sem lado (por exemplo, pouso) não apagam um vinco
            // localizado a menos que dominem a avaria já visível.
            float minimo = danoAnterior * (novo == 0 ? .66f : .42f);
            return incremento >= minimo ? novo : existente;
        }

        internal const float AvisoDeIncendioSegundos = 5f;
        internal const int MaxDanoAoEvacuar = 30;

        internal static int DanoAoEvacuar(int vida) =>
            vida <= 1 ? 0 : Math.Min(MaxDanoAoEvacuar, vida - 1);

        internal static int DanoExpostoAoRedor(float distancia2, bool linhaLivre)
        {
            if (!linhaLivre || !(distancia2 >= 0f && distancia2 < 36f)) return 0;
            return (int)Math.Ceiling(24f * (1f - (float)Math.Sqrt(distancia2) / 6f));
        }

        // BoxCast já sobreposto pode devolver ponto zero mesmo com uma normal
        // oposta ao movimento. Ainda bloqueia o carro, mas não prova impacto.
        internal static bool ContatoConfirmado(float distancia, float pontoAoQuadrado) =>
            float.IsFinite(distancia) && float.IsFinite(pontoAoQuadrado) &&
            (distancia > .00001f || distancia >= 0f && pontoAoQuadrado >= .000001f);

        internal static bool Incendeia(float velocidadeNormal, float frente, float tras, int blindagem)
        {
            if (!float.IsFinite(velocidadeNormal) || !float.IsFinite(frente) || !float.IsFinite(tras))
                return false;
            blindagem = Math.Clamp(blindagem, 0, 3);
            float dano = Math.Max(frente, tras);
            return velocidadeNormal >= 36f + blindagem * 5f && dano >= .40f ||
                velocidadeNormal >= 25f + blindagem * 2f && dano >= .90f;
        }
    }
}
