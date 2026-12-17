namespace CostaLivre
{
    // O contrato da garagem é compartilhado por saves, rede e assaltos.
    internal sealed partial class CostaVehicle
    {
        internal const int ArraiaIndex = 16, LegacyGarageSize = 16, NetworkGarageSize = 17,
            VentoIndex = 17, DunaIndex = 18, SambaIndex = 19, FuriaIndex = 20, CorvoIndex = 21, FalcaoIndex = 22,
            LinceIndex = 23, BrasaIndex = 24, VilaIndex = 25, SerraIndex = 26, FlechaIndex = 27, GarageSize = 28;

        private const int PreviousLocalGarageSize = 20;

        internal static bool ValidGarageSize(int count) =>
            count is LegacyGarageSize or NetworkGarageSize or PreviousLocalGarageSize or GarageSize;

        internal static void ExpandGarage(ref long[] mods)
        {
            if (mods != null && mods.Length != GarageSize && ValidGarageSize(mods.Length))
                System.Array.Resize(ref mods, GarageSize);
        }
    }
}
