using System;

namespace CostaLivre
{
    internal sealed class CostaCalibracaoRitmica
    {
        internal const double Periodo = .65;
        internal const int Total = 11;
        internal const int Minimo = 6;
        private readonly double[] erros = new double[Total];
        private int mascaras;
        internal double Inicio { get; private set; }
        internal double Fim => Inicio + (Total - 1) * Periodo + .34;
        internal int Capturadas { get; private set; }

        internal void Iniciar(double instante)
        {
            Inicio = instante;
            Capturadas = mascaras = 0;
        }

        internal bool Tocar(double instante)
        {
            double tempo = instante - Inicio;
            if (!double.IsFinite(tempo) || tempo < -.30 || tempo > Fim - Inicio) return false;
            int batida = (int)Math.Round(tempo / Periodo);
            // A primeira batida é só demonstração.
            if (batida is <= 0 or >= Total || (mascaras & (1 << batida)) != 0) return false;
            double erro = tempo - batida * Periodo;
            if (Math.Abs(erro) > .28) return false;
            mascaras |= 1 << batida;
            erros[Capturadas++] = erro;
            return true;
        }

        internal bool Estimar(out int ms)
        {
            ms = 0;
            if (Capturadas < Minimo) return false;
            Array.Sort(erros, 0, Capturadas);
            if (erros[Capturadas - 2] - erros[1] > .17) return false;
            int meio = Capturadas / 2;
            double mediana = Capturadas % 2 != 0 ? erros[meio] : (erros[meio - 1] + erros[meio]) / 2;
            ms = CostaPulsoMusical.Milissegundos((int)Math.Round(mediana * 1000));
            return true;
        }
    }
}
