using System;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        internal bool GravarRacha(Account conta, int pista, int resultado)
        {
            if (!CostaRacha.Valida(pista) || !CostaRacha.ResultadoValido(CostaRacha.Pistas[pista], resultado))
                return false;
            int valor = CostaRacha.Premio(CostaRacha.Pistas[pista], resultado);
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) || (long)conta.cash + valor > Limit)
                    return false;

                var anterior = (conta.cash, conta.history, conta.recordesRacha, conta.fashionOwned);
                var recordes = conta.recordesRacha ?? new CostaRacha.Recordes();
                int melhor = recordes.Ler(pista);
                if (!CostaRacha.ResultadoValido(CostaRacha.Pistas[pista], melhor) ||
                    (CostaRacha.Pistas[pista].Modo == CostaRacha.Modalidade.Drift ? resultado > melhor : resultado < melhor))
                    conta.recordesRacha = recordes.Com(pista, resultado);
                if (CostaRacha.Pistas[pista].Modo == CostaRacha.Modalidade.Rua)
                    conta.fashionOwned |= CostaFashion.Rewards(CostaFashion.Source.Racing);
                conta.cash += valor;
                Append(conta, Operation.Reward, valor, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;
                (conta.cash, conta.history, conta.recordesRacha, conta.fashionOwned) = anterior;
                return false;
            }
        }
    }
}
