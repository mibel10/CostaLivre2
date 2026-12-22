namespace CostaLivre
{
    internal static class CostaSintoniaDaOrla
    {
        internal static int Proxima(int atual, int direcao, int total)
        {
            if (total <= 0) return 0;
            int norm = atual >= 0 && atual < total ? atual : 0;
            long resto = ((long)norm + direcao) % total;
            return (int)(resto < 0 ? resto + total : resto);
        }
    }
}
