using System;
using System.Collections.Generic;

namespace CostaLivre
{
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
