using System.Collections.Generic;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        // O saldo pertence ao ledger, não à tela, ao veículo nem à conexão. A fila é
        // local à instância (solo/servidor), só na thread de simulação. Um recibo por
        // conta e origem (trabalho ou evento); não persiste após fechar o anfitrião.
        // Apply só confirma após gravar e reverte o saldo em caso de falha.
        internal sealed class PagamentoServico
        {
            internal readonly Account Conta;
            internal readonly int Valor;
            internal readonly bool Evento;
            internal bool Pago, Falhou;
            internal DiagnosticoOperacao UltimaTentativa;
            // Um conflito após retry não desfaz a incerteza da primeira publicação.
            internal bool JaHouvePublicacaoIncerta;
            internal float ProximaTentativa;
            internal PagamentoServico(Account conta, int valor, bool evento)
            {
                Conta = conta;
                Valor = valor;
                Evento = evento;
            }
        }

        private readonly List<PagamentoServico> pagamentosServico = new();
        internal bool TemPagamentoServico(Account conta, bool evento = false) =>
            PagamentoServicoPendente(conta, evento) != null;

        // Usado na interface quando a atividade já desvinculou sua apresentação.
        internal PagamentoServico PagamentoServicoPendente(Account conta, bool evento = false)
        {
            for (int i = 0; i < pagamentosServico.Count; i++)
            {
                var recibo = pagamentosServico[i];
                if (recibo.Evento == evento && ReferenceEquals(recibo.Conta, conta))
                    return recibo;
            }
            return null;
        }

        internal PagamentoServico RegistrarServico(Account conta, int valor, float agora, bool evento = false)
        {
            if (conta == null || valor <= 0 || valor > Limit || TemPagamentoServico(conta, evento))
                return null;
            var recibo = new PagamentoServico(conta, valor, evento);
            if (BankWritePending)
            {
                recibo.UltimaTentativa = new(EstadoOperacao.BancoOcupado);
                pagamentosServico.Add(recibo);
            }
            else if (!TentarPagarServico(recibo, agora))
                pagamentosServico.Add(recibo);
            return recibo;
        }

        private bool TentarPagarServico(PagamentoServico recibo, float agora)
        {
            if (recibo.Pago) return true;
            bool pago = AplicarComDiagnostico(recibo.Conta, Operation.Reward, recibo.Valor, out var diagnostico);
            recibo.UltimaTentativa = diagnostico;
            if (pago)
            {
                recibo.Pago = true;
                return true;
            }
            recibo.JaHouvePublicacaoIncerta |= diagnostico.Escrita == CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada;
            recibo.Falhou = true;
            recibo.ProximaTentativa = agora + 2f;
            return false;
        }

        internal void ProcessarServicos(float agora, bool encerrar = false)
        {
            // Não bloquear o banco nem gravar em rajada quando várias contas aguardarem.
            if (pagamentosServico.Count == 0 || BankWritePending) return;
            for (int i = pagamentosServico.Count - 1; i >= 0; i--)
            {
                var recibo = pagamentosServico[i];
                if (!encerrar && agora < recibo.ProximaTentativa) continue;
                if (TentarPagarServico(recibo, agora))
                    pagamentosServico.RemoveAt(i);
                if (!encerrar) break;
            }
        }
    }
}
