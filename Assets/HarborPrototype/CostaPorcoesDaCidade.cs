using System;

namespace CostaLivre
{
    internal static class CostaPorcoesDaCidade
    {
        internal enum Opcao { Completo, Pequeno, SemNecessidade, SemDinheiro }
        internal static Opcao Escolher(int faltaVida, float faltaFolego, int saldo,
            int precoCompleto, int precoPequeno, int vidaPequena, float folegoPequeno)
        {
            if (faltaVida <= 0 && faltaFolego <= .015f) return Opcao.SemNecessidade;
            if (faltaVida <= vidaPequena && faltaFolego <= folegoPequeno && saldo >= precoPequeno)
                return Opcao.Pequeno;
            if (saldo >= precoCompleto) return Opcao.Completo;
            return saldo >= precoPequeno ? Opcao.Pequeno : Opcao.SemDinheiro;
        }
    }
}
