using System;

namespace CostaLivre
{
    internal static class CostaJatosDaPraca
    {
        internal const int Total = 4;
        internal const float FonteX = -56f, FonteZ = 39f;
        internal const float AguaY = .503f, RaioDosJatos = 1.68f;
        internal const float Duracao = 7.5f;

        internal static (float x, float z) Jato(int i) => i switch
        {
            0 => (FonteX, FonteZ + RaioDosJatos), 1 => (FonteX + RaioDosJatos, FonteZ),
            2 => (FonteX, FonteZ - RaioDosJatos), _ => (FonteX - RaioDosJatos, FonteZ)
        };

        internal static bool PertoDoBotao(float x, float y, float z) =>
            DistanciaQuadrada(x, y, z, FonteZ + 4.08f) <= .96f * .96f;

        internal static bool NaPraca(float x, float y, float z) =>
            DistanciaQuadrada(x, y, z, FonteZ) <= 9f * 9f;

        private static float DistanciaQuadrada(float x, float y, float z, float centroZ)
        {
            float dx = x - FonteX, dz = z - centroZ, dy = y - .047f;
            return dx * dx + dy * dy + dz * dz;
        }

        internal static bool Correndo(float t) => float.IsFinite(t) && t >= 0f && t < Duracao;

        internal static float Envelope(float t) => Correndo(t)
            ? Suave(t / .9f) * Suave((Duracao - t) / 1.1f) : 0f;
        internal static float Altura(float t, int i) => AlturaComEnvelope(t, i, Envelope(t), false);

        internal static float AlturaComEnvelope(float t, int i, float env, bool espelho)
        {
            if (env == 0f) return 0f;
            // O espetáculo alternativo sincroniza os lados opostos.
            int fase = espelho ? i % 2 * 2 : i;
            float onda = .5f + .5f * MathF.Sin(t * 2.7f - fase * MathF.PI * .5f);
            return env * (.14f + .63f * onda);
        }

        private static float Suave(float x)
        {
            x = Math.Clamp(x, 0f, 1f);
            return x*x*(3f - 2f*x);
        }
    }
}
