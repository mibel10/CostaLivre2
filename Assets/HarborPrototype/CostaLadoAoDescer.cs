using System;

namespace CostaLivre
{
    internal static class CostaLadoAoDescer
    {
        internal static bool Estacionado(float velocidade) =>
            float.IsFinite(velocidade) && Math.Abs(velocidade) <= .30f;

        internal static int Preferencia(float velocidade, float lateral, float longitudinal)
        {
            if (!Estacionado(velocidade) || !float.IsFinite(lateral) || !float.IsFinite(longitudinal) ||
                Math.Abs(lateral) < .72f || Math.Abs(longitudinal) > .20f)
                return 0;
            return lateral > 0 ? 1 : -1;
        }
    }
}
