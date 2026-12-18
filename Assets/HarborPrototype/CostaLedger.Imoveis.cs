using System;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        internal bool ComprarImovelDaSala(Account conta, int imovel)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || conta == null || !ContainsAccount(conta) ||
                    (uint)imovel >= (uint)CostaJobs.Prices.Length)
                    return false;
                int bit = 1 << imovel, preco = CostaJobs.Prices[imovel];
                if ((conta.properties & bit) != 0 || conta.cash < preco)
                    return false;

                var anterior = (conta.cash, conta.properties, conta.history);
                conta.cash -= preco;
                conta.properties |= bit;
                Append(conta, Operation.Purchase, -preco, Guid.NewGuid().ToString("N"));
                if (Write())
                    return true;

                (conta.cash, conta.properties, conta.history) = anterior;
                return false;
            }
        }
    }
}
