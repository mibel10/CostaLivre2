using System;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        private bool condicaoVeicularSuja;

        internal static CostaCondicaoVeicular.Estado EstadoDaFrota(Account conta, int veiculo) =>
            conta?.condicaoVeicular != null && (uint)veiculo < (uint)conta.condicaoVeicular.Length
                ? conta.condicaoVeicular[veiculo] : default;

        private static void SanearCondicaoVeicular(Account conta)
        {
            if (conta.condicaoVeicular == null)
                return;
            if (conta.condicaoVeicular.Length != CostaVehicle.GarageSize)
                Array.Resize(ref conta.condicaoVeicular, CostaVehicle.GarageSize);
            for (int i = 0; i < conta.condicaoVeicular.Length; ++i)
                conta.condicaoVeicular[i] = conta.condicaoVeicular[i].Valido();
        }

        internal void RegistrarCondicaoVeicular(Account conta, int veiculo, CostaCondicaoVeicular.Estado estado)
        {
            if ((uint)veiculo >= CostaVehicle.GarageSize) return;
            lock (gate)
            {
                if (!available || !ContainsAccount(conta)) return;
                conta.condicaoVeicular ??= new CostaCondicaoVeicular.Estado[CostaVehicle.GarageSize];
                conta.condicaoVeicular[veiculo] = estado.Valido();
                condicaoVeicularSuja = true;
            }
        }

        internal bool GravarCondicaoVeicular()
        {
            lock (gate)
            {
                if (!condicaoVeicularSuja) return true;
                if (!available || bankWrite != null || !Write()) return false;
                condicaoVeicularSuja = false;
                return true;
            }
        }

        internal bool ComprarServicoVeicular(Account conta, int veiculoPersistente,
            CostaCondicaoVeicular.Estado atual, bool manutencao, int transacao,
            out CostaCondicaoVeicular.Estado pronto)
        {
            pronto = atual;
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) ||
                    veiculoPersistente < -1 || veiculoPersistente >= CostaVehicle.GarageSize ||
                    transacao < 0 || transacao != 0 && transacao <= conta.serial)
                    return false;
                if (veiculoPersistente >= 0) atual = EstadoDaFrota(conta, veiculoPersistente);
                atual = atual.Valido();
                int custo = atual.Preco(manutencao);
                if (custo <= 0 || conta.cash < custo) return false;
                var dadosAnteriores = conta.condicaoVeicular;
                var anterior = (conta.cash, conta.serial, conta.history);
                var seguinte = atual.Servico(manutencao);
                if (veiculoPersistente >= 0)
                {
                    conta.condicaoVeicular ??= new CostaCondicaoVeicular.Estado[CostaVehicle.GarageSize];
                    conta.condicaoVeicular[veiculoPersistente] = seguinte;
                }
                conta.cash -= custo;
                if (transacao != 0) conta.serial = transacao;
                // Reutiliza tipos de recibo que builds anteriores conhecem:
                // o leitor antigo valida o enum de todo o histórico da conta.
                Append(conta, manutencao ? Operation.Workshop : Operation.Purchase, -custo, Guid.NewGuid().ToString("N"));
                if (Write())
                {
                    condicaoVeicularSuja = false;
                    pronto = seguinte;
                    return true;
                }
                (conta.cash, conta.serial, conta.history) = anterior;
                conta.condicaoVeicular = dadosAnteriores;
                if (dadosAnteriores != null && veiculoPersistente >= 0)
                    dadosAnteriores[veiculoPersistente] = atual;
                return false;
            }
        }
    }
}
