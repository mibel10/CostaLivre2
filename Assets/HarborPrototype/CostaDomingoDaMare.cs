namespace CostaLivre
{
    internal static class CostaDomingoDaMare
    {
        // O calendário do jogo começa na sexta.
        internal static bool Horario(int dia, float hora) => dia >= 0 && dia % 7 == 2 && hora is >= 10f and < 18f;
    }
}
