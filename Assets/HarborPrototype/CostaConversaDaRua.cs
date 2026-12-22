using System;

namespace CostaLivre
{
    internal static class CostaConversaDaRua
    {
        internal const float Janela = 11f;
        internal static bool AindaPode(float passou, bool mesmaPessoa, bool mesmaConta) =>
            float.IsFinite(passou) && passou >= 0f && passou <= Janela && mesmaPessoa && mesmaConta;

        internal static float Nota(float x, float z, bool abrigo, bool chuva)
        {
            float d = x*x+z*z;
            if (!float.IsFinite(d) || d < 9f*9f || d > 155f*155f) return float.PositiveInfinity;
            return d + (chuva && !abrigo || !chuva && abrigo ? 25000f : 0f);
        }

        internal static int Rumo(float x, float z)
        {
            if (!float.IsFinite(x) || !float.IsFinite(z) || Math.Abs(x)+Math.Abs(z) < .001f)
                return -1;
            return (int)Math.Floor((Math.Atan2(x,z)*4 / Math.PI + 8.5) % 8);
        }
    }
}
