namespace CostaLivre
{
    internal static class CostaVagasVisuais
    {
        internal const int Total = 16;

        internal static int Proxima(int ocupados, int reservas, int anterior)
        {
            if (anterior is >= 1 and <= Total && (ocupados & (1 << (anterior - 1))) == 0) return anterior;
            for (int i = 0; i < Total; i++)
                if (((ocupados | reservas) & (1 << i)) == 0) return i + 1;
            for (int i = 0; i < Total; i++)
                if ((ocupados & (1 << i)) == 0) return i + 1;
            return 0;
        }

        internal static (int Topo, int Calca, int Sapato, int Cabelo, int Cor) Combinacao(int i)
        {
            int topo = i >> 2, cabelo = i & 3;
            return (topo, (topo + cabelo) & 3, (topo + 2 * cabelo) & 3, cabelo, (topo + cabelo) % 3);
        }
    }
}
