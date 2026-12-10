using System;

namespace CostaLivre
{
    internal static class CostaOrcamentoExterior
    {
        internal static long Limite(bool plataformaLeve, int pressao, bool pocaMemoria)
        {
            int nivel = Math.Min(4, Math.Max(0, pressao));
            int mib = plataformaLeve ? 84 - 10 * nivel : 224 - 22 * nivel;
            if (pocaMemoria) mib = Math.Max(plataformaLeve ? 26 : 64, mib / 2);
            return mib * 1048576L;
        }
    }
}
