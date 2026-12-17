using System;

namespace CostaLivre
{
    internal static class CostaDesfoque
    {
        internal static bool AutomaticoPossivel(int preset, int pressao, bool extremo, bool perfilLeve) =>
            preset >= 2 && pressao < 2 && !extremo && !perfilLeve;

        internal static int Percentual(int fps, int preset, int pressao, bool extremo, bool perfilLeve,
            bool personalizado, int preferencia)
        {
            if (personalizado) return Math.Clamp(preferencia, 0, 100);
            return fps is > 0 and <= 33 && AutomaticoPossivel(preset, pressao, extremo, perfilLeve) ? 14 : 0;
        }

        internal static bool Mudou(bool personalizado, int anterior, int novo) =>
            !personalizado || anterior != novo;
    }
}
