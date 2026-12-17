using System;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        // Pagamento e manutenção em uma gravação. Mantém tanque e tuning;
        // o resultado não duplica desgaste/reparo de outro dono.
        internal bool ConcluirMecanica21(Account conta, int veiculo, out CostaCondicaoVeicular.Estado pronto)
        {
            pronto = default;
            lock (gate)
            {
                const int valor = CostaServicos21.PremioMecanica;
                if (!available || bankWrite != null || conta == null || !ContainsAccount(conta) ||
                    !CostaPostosVeiculares.Civil(veiculo) || (conta.ownedVehicles & (1 << veiculo)) == 0 ||
                    conta.cash > Limit - valor)
                    return false;

                var frota = conta.condicaoVeicular;
                var estado = EstadoDaFrota(conta, veiculo);
                var anterior = (conta.cash, conta.history);
                pronto = estado.Servico(true);
                conta.condicaoVeicular ??= new CostaCondicaoVeicular.Estado[CostaVehicle.GarageSize];
                conta.condicaoVeicular[veiculo] = pronto;
                conta.cash += valor;
                Append(conta, Operation.Reward, valor, Guid.NewGuid().ToString("N"));
                if (Write())
                {
                    condicaoVeicularSuja = false;
                    return true;
                }
                (conta.cash, conta.history) = anterior;
                conta.condicaoVeicular = frota;
                if (frota != null) frota[veiculo] = estado;
                pronto = estado;
                return false;
            }
        }
    }
}
