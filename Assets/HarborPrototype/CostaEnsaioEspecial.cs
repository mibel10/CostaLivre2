using System;

namespace CostaLivre
{
    // Ensaio local no mesmo compasso do palco; não grava placares nem prêmios online.
    internal sealed class CostaEnsaioEspecial
    {
        internal double Tempo { get; private set; }
        internal int Pontos { get; private set; }
        private int ultimaNota;
        internal int Pulso { get; private set; }
        internal bool Finalizou { get; private set; }

        internal void Reiniciar() { Tempo = 0d; Pulso = Pontos = 0; ultimaNota = -1; Finalizou = false; }

        internal void Avancar(double segundos, double intervalo, int total)
        {
            if (Finalizou || !double.IsFinite(segundos) || segundos <= 0d ||
                !double.IsFinite(intervalo) || intervalo <= 0d || total <= 0) return;
            double fim = total * intervalo;
            Tempo = Math.Min(fim, Tempo + segundos);
            Finalizou = Tempo >= fim;
            Pulso = Finalizou ? total : Math.Min(total - 1, (int)(Tempo / intervalo));
        }

        internal bool Tocar(int nota, int esperada)
        {
            if (Finalizou || nota is < 0 or > 2 || nota != esperada || ultimaNota == Pulso) return false;
            ultimaNota = Pulso;
            Pontos++;
            return true;
        }
    }
}
