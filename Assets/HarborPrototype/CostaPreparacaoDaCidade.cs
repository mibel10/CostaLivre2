using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // Cronômetro de progresso, não um tempo total de mapa. Perder o foco/
    // suspender invalida a amostra; uma nova operação começa sem dívida.
    internal struct CostaPrazoDaCidade
    {
        private object atual;
        private double ultimaMudanca;
        private float ultimoProgresso;

        internal void Reiniciar() => this = default;

        internal bool Excedeu(object operacao, float progresso, double agora, double limite)
        {
            if (operacao == null || !double.IsFinite(agora))
            {
                Reiniciar();
                return false;
            }
            if (!ReferenceEquals(atual, operacao) || agora < ultimaMudanca ||
                float.IsFinite(progresso) && progresso > ultimoProgresso + .001f)
            {
                atual = operacao;
                ultimoProgresso = float.IsFinite(progresso) ? progresso : 0f;
                ultimaMudanca = agora;
            }
            return agora - ultimaMudanca >= limite;
        }
    }

    // Avança sempre na thread principal. A própria rotina controla os dois
    // enumeradores: exceções de uma corrotina filha não chegavam ao controlador da cena.
    internal sealed class CostaPreparacaoDaCidade : IDisposable
    {
        private readonly IEnumerator<object> texturas;
        private readonly IEnumerator<float> montagem;
        private bool emTexturas = true, fechado;
        internal Exception Falha { get; private set; }
        internal float Fracao { get; private set; }

        internal CostaPreparacaoDaCidade(IEnumerator<object> texturas, IEnumerator<float> montagem)
        {
            this.texturas = texturas;
            this.montagem = montagem;
        }

        internal bool Avancar(out object espera)
        {
            espera = null;
            if (fechado) return false;
            try
            {
                if (emTexturas && texturas.MoveNext())
                {
                    espera = texturas.Current;
                    return true;
                }
                emTexturas = false;
                if (montagem.MoveNext())
                {
                    // Pesos das etapas emitidas pelo mundo; nunca um ETA.
                    float fracao = montagem.Current;
                    if (float.IsFinite(fracao))
                        Fracao = Math.Max(Fracao, Math.Min(1f, fracao));
                    return true;
                }
            }
            catch (Exception erro)
            {
                Falha = erro;
            }
            Dispose();
            return false;
        }

        public void Dispose()
        {
            if (fechado) return;
            fechado = true;
            try { texturas.Dispose(); } catch (Exception erro) { Falha ??= erro; }
            try { montagem.Dispose(); } catch (Exception erro) { Falha ??= erro; }
        }
    }
}
