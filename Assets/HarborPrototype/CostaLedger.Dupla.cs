using System;
using System.Collections.Generic;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        internal const int PremioBalsa = 1800;

        internal bool ConcluirBalsa(IReadOnlyList<Account> contas)
        {
            lock (gate)
            {
                if (!available || bankWrite != null || contas.Count is < 1 or > 2) return false;
                int pendentes = 0;
                for (int i = 0; i < contas.Count; i++)
                {
                    Account conta = contas[i];
                    if (conta == null || !ContainsAccount(conta) || i > 0 && ReferenceEquals(conta, contas[0]))
                        return false;
                    if (conta.ultimaBalsaConcluida) continue;
                    if (conta.cash > Limit - PremioBalsa) return false;
                    pendentes |= 1 << i;
                }
                if (pendentes == 0) return true;

                var anteriores = new Entry[contas.Count][];
                string recibo = Guid.NewGuid().ToString("N");
                for (int i = 0; i < contas.Count; i++)
                {
                    if ((pendentes & (1 << i)) == 0) continue;
                    Account conta = contas[i];
                    anteriores[i] = conta.history;
                    conta.cash += PremioBalsa;
                    conta.ultimaBalsaConcluida = true;
                    Append(conta, Operation.Reward, PremioBalsa, recibo);
                }
                if (Write()) return true;
                for (int i = 0; i < contas.Count; i++)
                {
                    if ((pendentes & (1 << i)) == 0) continue;
                    Account conta = contas[i];
                    conta.cash -= PremioBalsa;
                    conta.ultimaBalsaConcluida = false;
                    conta.history = anteriores[i];
                }
                return false;
            }
        }
    }
}
