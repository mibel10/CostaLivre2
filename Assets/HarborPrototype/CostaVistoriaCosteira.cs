using System;

namespace CostaLivre
{
    internal static class CostaVistoriaCosteira
    {
        internal static float PosicaoNaVaga(float x, float y, float z, float velocidade, bool emManobra)
        {
            if (emManobra || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z) ||
                !float.IsFinite(velocidade) || Math.Abs(velocidade) > .25f ||
                Math.Abs(x) > 2.1f || Math.Abs(y) > .55f || Math.Abs(z) > 1.55f)
                return float.PositiveInfinity;
            return x * x + z * z;
        }

        internal static bool Ambigua(float melhor, float outra) => outra - melhor <= .25f;

        internal static int Percentual(float parte) =>
            !float.IsFinite(parte) ? 0 : (int)Math.Round(Math.Clamp(parte, 0f, 1f) * 100f);

        internal static int Pneus(int mascara) =>
            (mascara & 1) + ((mascara >> 1) & 1) + ((mascara >> 2) & 1) + ((mascara >> 3) & 1);

        internal static int Prioridade(bool destruido, bool fogo, int pneus, float frente, float tras, int tanque, int desgaste) =>
            destruido ? 5 : fogo ? 4 : pneus > 0 ? 3 : Math.Max(frente, tras) >= .30f ? 2 :
            tanque <= 12 ? 1 : desgaste >= 45 ? 0 : -1;
    }
}
