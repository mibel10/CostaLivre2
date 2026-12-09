namespace CostaLivre
{
    internal static class CostaIntencaoDeEspiada
    {
        // Esta regra só permite iniciar a prova física. Não aceita um offset de tiro.
        internal static bool PodeConsultar(long codigo, bool armaCorpoACorpo, bool emVeiculo,
            bool agachado, bool mirando, bool noAr) =>
            codigo is -1 or 1 or 2 && !armaCorpoACorpo && !emVeiculo &&
            agachado && mirando && !noAr;
    }
}
