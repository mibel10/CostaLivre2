using System;

namespace CostaLivre
{
    internal struct CostaSupinoDeRitmo
    {
        internal enum Sinal { Nenhum, Sustentar, SoltarAgora, Repeticao, ForaDoVerde, SoltouCedo, SegurouDemais }
        private const double Periodo = 1.75;
        private const double AteQuando = 1.08;
        private double fase;
        private double volta;
        private int repeticoes;
        internal bool Baixando { get; private set; }
        internal double Cursor => Baixando ? Math.Min(1, volta / AteQuando) : 1 - Math.Abs(2 * fase / Periodo - 1);
        internal double Centro => Baixando ? (ComecoDaSoltura / AteQuando + 1) * .5 : CentroDaSubida;
        internal double Largura => Baixando ? 1 - ComecoDaSoltura / AteQuando : .30;
        private double CentroDaSubida => (repeticoes % 3) switch { 1 => .59, 2 => .68, _ => .49 };
        private double ComecoDaSoltura => (repeticoes % 3) switch { 1 => .62, 2 => .71, _ => .56 };

        internal Sinal Atualizar(double dt, bool apertou, bool segurando)
        {
            if (!double.IsFinite(dt) || dt < 0) return Sinal.Nenhum;
            if (!Baixando)
            {
                fase = (fase + dt) % Periodo;
                if (!apertou) return Sinal.Nenhum;
                if (!segurando || Math.Abs(Cursor - CentroDaSubida) > Largura * .5)
                    return Sinal.ForaDoVerde;
                Baixando = true;
                volta = 0;
                return Sinal.Sustentar;
            }

            double antes = volta;
            volta += dt;
            if (!segurando)
            {
                Baixando = false;
                fase = 0;
                if (volta > AteQuando) return Sinal.SegurouDemais;
                if (volta < ComecoDaSoltura) return Sinal.SoltouCedo;
                repeticoes++;
                return Sinal.Repeticao;
            }
            if (volta > AteQuando)
            {
                Baixando = false;
                fase = 0;
                return Sinal.SegurouDemais;
            }
            return antes < ComecoDaSoltura && volta >= ComecoDaSoltura ? Sinal.SoltarAgora : Sinal.Nenhum;
        }
    }
}
