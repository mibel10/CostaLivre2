namespace CostaLivre
{
    internal static class CostaModosDeCorrida
    {
        internal const int Sprint = 0, Circuito = 1, Tempo = 2;
        internal static int Voltas(int modo) => modo == Circuito ? 2 : 1;
        internal static int Proximo(int modo) => modo is Sprint or Circuito ? modo + 1 : Sprint;

        internal static bool MaisRapido(int tempoA, int idA, int tempoB, int idB) =>
            tempoA < tempoB || tempoA == tempoB && idA < idB;

        internal static bool PassarPortao(int modo, int portoes, ref int portao, ref int volta)
        {
            if (modo is < Sprint or > Tempo || portoes <= 0 || portao < 0 || portao >= portoes ||
                volta < 0 || volta >= Voltas(modo))
                return false;
            portao++;
            if (portao < portoes)
                return false;
            volta++;
            if (volta >= Voltas(modo))
                return true;
            portao = 0;
            return false;
        }
    }
}
