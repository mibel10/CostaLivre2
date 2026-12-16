using System;
using System.Collections.Generic;

namespace CostaLivre
{
    internal sealed partial class CostaLedger
    {
        // Um recebível por conta e origem. O crédito remove o recebível na
        // mesma geração que altera o saldo.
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
        internal bool TemServicoVolatil
        {
            get
            {
                foreach (var recibo in pagamentosServico)
                    if (ValorPendente(recibo) == 0) return true;
                return false;
            }
        }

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

        private void RestaurarPagamentosServico()
        {
            foreach (var conta in book.accounts)
            {
                if (conta.servicoPendente > 0)
                    pagamentosServico.Add(new PagamentoServico(conta, conta.servicoPendente, false));
                if (conta.eventoPendente > 0)
                    pagamentosServico.Add(new PagamentoServico(conta, conta.eventoPendente, true));
            }
        }

        private static ref int ValorPendente(PagamentoServico recibo)
        {
            if (recibo.Evento) return ref recibo.Conta.eventoPendente;
            return ref recibo.Conta.servicoPendente;
        }

        private bool TentarPagarServico(PagamentoServico recibo, float agora)
        {
            if (recibo.Pago) return true;
            lock (gate)
            {
                var conta = recibo.Conta;
                DiagnosticoOperacao diagnostico = new(EstadoOperacao.LivroIndisponivel);
                if (available && ContainsAccount(conta) && !BankWritePending)
                {
                    ref int pendente = ref ValorPendente(recibo);
                    int anterior = pendente;
                    bool temEspaco = conta.cash <= Limit - recibo.Valor;
                    if (anterior == 0 && !temEspaco)
                    {
                        pendente = recibo.Valor;
                        if (Write(out diagnostico))
                            diagnostico = new(EstadoOperacao.LimiteEconomico);
                        else
                            pendente = 0;
                    }
                    else if (temEspaco)
                    {
                        var saldo = conta.cash;
                        var historico = conta.history;
                        pendente = 0;
                        conta.cash += recibo.Valor;
                        Append(conta, Operation.Reward, recibo.Valor, Guid.NewGuid().ToString("N"));
                        if (Write(out diagnostico))
                        {
                            recibo.UltimaTentativa = diagnostico;
                            recibo.Pago = true;
                            return true;
                        }
                        conta.cash = saldo;
                        conta.history = historico;
                        pendente = anterior;
                    }
                    else
                        diagnostico = new(EstadoOperacao.LimiteEconomico);
                }
                recibo.UltimaTentativa = diagnostico;
                recibo.JaHouvePublicacaoIncerta |= diagnostico.Escrita == CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada;
                recibo.Falhou = true;
                recibo.ProximaTentativa = agora + 2f;
                return false;
            }
        }

        internal void ProcessarServicos(float agora)
        {
            if (pagamentosServico.Count == 0 || BankWritePending) return;
            for (int i = 0; i < pagamentosServico.Count; i++)
            {
                var recibo = pagamentosServico[i];
                if (agora < recibo.ProximaTentativa) continue;
                pagamentosServico.RemoveAt(i);
                if (!TentarPagarServico(recibo, agora))
                    pagamentosServico.Add(recibo);
                break;
            }
        }
    }
}
