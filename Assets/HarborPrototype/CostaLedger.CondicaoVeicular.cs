using System;
using System.Threading.Tasks;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        private bool condicaoVeicularSuja;
        private long revisaoDaCondicao;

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
                revisaoDaCondicao++;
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

        internal bool IniciarGravacaoDeRodagem()
        {
            lock (gate)
            {
                if (!condicaoVeicularSuja) return true;
                if (!available || bankWrite != null) return false;
                byte[] bytes;
                try { bytes = Serializar(); }
                catch (Exception erro) when (erro is ArgumentException or InvalidOperationException or NotSupportedException)
                {
                    return false;
                }
                // O snapshot é isolado. Só o I/O roda fora do quadro; um
                // desgaste novo durante a escrita continua marcado para salvar.
                long revisao = revisaoDaCondicao;
                bankWrite = Task.Run(() => GravarBytes(bytes));
                publishBank = sucesso =>
                {
                    if (sucesso && revisaoDaCondicao == revisao)
                        condicaoVeicularSuja = false;
                };
                return true;
            }
        }

        internal bool ComprarServicoVeicular(Account conta, int veiculoPersistente,
            CostaCondicaoVeicular.Estado atual, bool manutencao, int transacao,
            out CostaCondicaoVeicular.Estado pronto, bool permitirParcialSolo = false, bool fromBank = false)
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
                var seguinte = atual.Servico(manutencao);
                int saldo = fromBank ? conta.personal : conta.cash;
                if (permitirParcialSolo && !fromBank && !manutencao && transacao == 0 && veiculoPersistente >= 0 &&
                    atual.CotarAbastecimentoParcial(conta.cash, out int parcial, out var tanqueParcial))
                {
                    custo = parcial;
                    seguinte = tanqueParcial;
                }
                if (custo <= 0 || saldo < custo) return false;
                var dadosAnteriores = conta.condicaoVeicular;
                var anterior = (conta.cash, conta.personal, conta.serial, conta.history);
                if (veiculoPersistente >= 0)
                {
                    conta.condicaoVeicular ??= new CostaCondicaoVeicular.Estado[CostaVehicle.GarageSize];
                    conta.condicaoVeicular[veiculoPersistente] = seguinte;
                }
                if (fromBank) conta.personal -= custo; else conta.cash -= custo;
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
                (conta.cash, conta.personal, conta.serial, conta.history) = anterior;
                conta.condicaoVeicular = dadosAnteriores;
                if (dadosAnteriores != null && veiculoPersistente >= 0)
                    dadosAnteriores[veiculoPersistente] = atual;
                return false;
            }
        }

        internal bool ComprarPacoteOficina(Account conta, int veiculoPersistente,
            CostaCondicaoVeicular.Estado atual, bool incluirAbastecer, bool incluirRevisao,
            int custoReparoLimpo, bool fromBank, int transacao, out CostaCondicaoVeicular.Estado pronto)
        {
            pronto = atual;
            lock (gate)
            {
                if (!available || bankWrite != null || !ContainsAccount(conta) ||
                    veiculoPersistente < -1 || veiculoPersistente >= CostaVehicle.GarageSize ||
                    custoReparoLimpo < 0 || custoReparoLimpo > Limit ||
                    transacao < 0 || transacao != 0 && transacao <= conta.serial)
                    return false;
                if (veiculoPersistente >= 0) atual = EstadoDaFrota(conta, veiculoPersistente);
                atual = atual.Valido();
                var seguinte = atual;
                long custoTotal = custoReparoLimpo;
                if (incluirAbastecer)
                {
                    int precoTanque = seguinte.Preco(manutencao: false);
                    if (precoTanque > 0)
                    {
                        custoTotal += precoTanque;
                        seguinte = seguinte.Servico(manutencao: false);
                    }
                }
                if (incluirRevisao)
                {
                    int precoRevisao = seguinte.Preco(manutencao: true);
                    if (precoRevisao > 0)
                    {
                        custoTotal += precoRevisao;
                        seguinte = seguinte.Servico(manutencao: true);
                    }
                }
                if (custoTotal <= 0 || custoTotal > Limit) return false;
                int saldo = fromBank ? conta.personal : conta.cash;
                if (saldo < custoTotal) return false;

                var dadosAnteriores = conta.condicaoVeicular;
                var anterior = (conta.cash, conta.personal, conta.serial, conta.history);
                if (veiculoPersistente >= 0 && (incluirAbastecer || incluirRevisao))
                {
                    conta.condicaoVeicular ??= new CostaCondicaoVeicular.Estado[CostaVehicle.GarageSize];
                    conta.condicaoVeicular[veiculoPersistente] = seguinte;
                }
                if (fromBank) conta.personal -= (int)custoTotal; else conta.cash -= (int)custoTotal;
                if (transacao != 0) conta.serial = transacao;
                Append(conta, Operation.Workshop, -(int)custoTotal, Guid.NewGuid().ToString("N"));
                if (Write())
                {
                    condicaoVeicularSuja = false;
                    pronto = seguinte;
                    return true;
                }
                (conta.cash, conta.personal, conta.serial, conta.history) = anterior;
                conta.condicaoVeicular = dadosAnteriores;
                if (dadosAnteriores != null && veiculoPersistente >= 0)
                    dadosAnteriores[veiculoPersistente] = atual;
                return false;
            }
        }
    }
}
