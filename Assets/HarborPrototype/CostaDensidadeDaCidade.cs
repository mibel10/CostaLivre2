using System;

namespace CostaLivre
{
    internal static class CostaDensidadeDaCidade
    {
        internal const int PerfisOriginais = 64, PerfisExtras = 48;
        internal static int PedestresOriginais(bool mobile, bool xbox) => mobile ? 24 : xbox ? 36 : 52;
        internal static int CarrosOriginais(bool mobile, bool xbox) => mobile ? 18 : xbox ? 26 : 38;
        internal static int Pedestres(bool mobile, bool xbox) => mobile ? 34 : xbox ? 52 : 76;
        internal static int Carros(bool mobile, bool xbox) => mobile ? 26 : xbox ? 38 : 54;

        // O extra some da meta sob carga/memória. O dono atual de um corpo
        // visível não é expulso: o pool recicla apenas fora das duas câmeras.
        internal static int Folego(int antigo, int teto, bool permitido,
            float pressao, bool dupla, bool chuvaForte)
        {
            if (!permitido || teto <= antigo || !float.IsFinite(pressao) || pressao >= .48f) return antigo;
            float fator = Math.Clamp(1f - Math.Max(0f, pressao - .10f) / .38f, 0f, 1f);
            if (dupla) fator *= .45f;
            if (chuvaForte) fator *= .66f;
            return antigo + (int)Math.Floor((teto - antigo) * fator);
        }
    }
}
