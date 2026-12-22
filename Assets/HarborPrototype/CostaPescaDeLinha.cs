using System;

namespace CostaLivre
{
    internal struct CostaPescaDeLinha
    {
        internal enum Resultado { EmCurso, Pescado, Escapou, Rompeu }
        internal const double AvisoTensao = .72;
        private const double Rompimento = .98;
        private double recuperado;
        private double tensao;
        internal double Recolhido => recuperado;
        internal double Tensao => tensao;

        internal void Fisgar()
        {
            tensao = .28;
            recuperado = .19;
        }

        internal Resultado Avancar(double dt, bool puxando)
        {
            if (dt <= 0 || double.IsNaN(dt) || double.IsInfinity(dt))
                return Resultado.EmCurso;
            if (puxando)
            {
                double tempoParaPeixe = (1 - recuperado) / .58;
                double tempoParaRomper = (Rompimento - tensao) / .59;
                if (tempoParaRomper <= tempoParaPeixe && tempoParaRomper <= dt)
                    return Resultado.Rompeu;
                if (tempoParaPeixe <= dt)
                    return Resultado.Pescado;
                tensao += .59 * dt;
                recuperado += .58 * dt;
            }
            else
            {
                if (recuperado / .18 <= dt) return Resultado.Escapou;
                recuperado -= .18 * dt;
                tensao = Math.Max(.16, tensao - .85 * dt);
            }
            return Resultado.EmCurso;
        }
    }
}
