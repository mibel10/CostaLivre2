using System;

namespace CostaLivre
{
    internal static class CostaEntregaLocal
    {
        internal const float IdaMinima = 33f, IdaMaxima = 65f;

        internal static bool NoBalcao(float x, float y, float z) =>
            Math.Abs(y) <= .85f && x*x + z*z < 4.5f*4.5f;

        internal static bool PodeDevolver(bool carregando, bool pendente, bool recibo,
            float x, float y, float z) => carregando && !pendente && !recibo && NoBalcao(x,y,z);
    }
}
