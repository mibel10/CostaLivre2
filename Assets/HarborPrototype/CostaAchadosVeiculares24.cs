namespace CostaLivre
{
    /// <summary>
    /// The prize is an existing garage model, not a separate or exclusive
    /// vehicle. Mapping is stable because discovery bit indices are saved.
    /// Never derive claimed status from ownership (players can buy it first).
    /// </summary>
    internal static class CostaAchadosVeiculares24
    {
        internal const int RecompensaEmDinheiro = 2500;
        private static readonly int[] Veiculos = { 16, 21, 27 };

        internal static bool TryGet(int indiceSegredo, out int indiceVeiculo)
        {
            if ((uint)indiceSegredo < (uint)Veiculos.Length)
            {
                indiceVeiculo = Veiculos[indiceSegredo];
                return true;
            }
            indiceVeiculo = -1;
            return false;
        }

        // Discovery is tracked independently of ownership. For an owned
        // vehicle, this means its special discovery was visited, not that
        // the vehicle was obtained from the discovery.
        internal static bool DescobertaAssociada(int descobertas, int veiculo)
        {
            for (int i = 0; i < Veiculos.Length; ++i)
                if (Veiculos[i] == veiculo)
                    return (descobertas & (1 << i)) != 0;
            return false;
        }
    }
}
