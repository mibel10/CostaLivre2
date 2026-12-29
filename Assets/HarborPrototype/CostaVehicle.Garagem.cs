namespace CostaLivre
{
    // O contrato da garagem é compartilhado por saves, rede e assaltos.
    internal sealed partial class CostaVehicle
    {
        internal const int ArraiaIndex = 16, LegacyGarageSize = 16,
            VentoIndex = 17, DunaIndex = 18, SambaIndex = 19, FuriaIndex = 20, CorvoIndex = 21, FalcaoIndex = 22,
            LinceIndex = 23, BrasaIndex = 24, VilaIndex = 25, SerraIndex = 26, FlechaIndex = 27,
            ScooterIndex = 28, CrossIndex = 29, SuperbikeIndex = 30, PicapeIndex = 31, ConversivelIndex = 32, MuscleIndex = 33,
            GarageSize = 34;

        // Mantém o protocolo de rede inalterado (0..27); slots 28..33 são veículos locais solo.
        internal const int NetworkGarageSize = 28;
        private const int PreviousNetworkGarageSize = 17, PreviousLocalGarageSize = 20, PreviousGarageSize28 = 28;

        // 0–27 continuam no livro; 28–37 são fluxo online (28 no solo
        // é o carro da prisão). Os três veículos de serviço vêm depois.
        internal const int ModeloServicoCount = 3, PrimeiroServicoOnline = 38,
            PrimeiroServicoSolo = GarageSize + 1, FrotaOnlineSize = PrimeiroServicoOnline + ModeloServicoCount,
            FrotaSoloSize = PrimeiroServicoSolo + ModeloServicoCount;

        internal static bool IndiceDeTransito(int id) => (uint)(id - NetworkGarageSize) <
            PrimeiroServicoOnline - NetworkGarageSize;

        internal static bool Servico21(Style modelo) => modelo is Style.Caminhao or Style.Guincho or Style.Ambulancia;

        internal static int IndiceServico21(Style modelo, bool online)
        {
            int ordem = modelo switch { Style.Caminhao => 0, Style.Guincho => 1, Style.Ambulancia => 2, _ => -1 };
            return ordem < 0 ? -1 : (online ? PrimeiroServicoOnline : PrimeiroServicoSolo) + ordem;
        }

        internal static bool IndiceDeServico21(int indice, bool online) =>
            (uint)(indice - (online ? PrimeiroServicoOnline : PrimeiroServicoSolo)) < ModeloServicoCount;

        internal static Style EstiloServico21(int indice, bool online) =>
            (indice - (online ? PrimeiroServicoOnline : PrimeiroServicoSolo)) switch
            {
                0 => Style.Caminhao, 1 => Style.Guincho, 2 => Style.Ambulancia, _ => Style.Sedan
            };

        internal static bool ValidGarageSize(int count) =>
            count is LegacyGarageSize or PreviousNetworkGarageSize or PreviousLocalGarageSize or PreviousGarageSize28 or GarageSize;

        internal static void ExpandGarage(ref long[] mods)
        {
            if (mods != null && mods.Length != GarageSize && ValidGarageSize(mods.Length))
                System.Array.Resize(ref mods, GarageSize);
        }
    }
}
