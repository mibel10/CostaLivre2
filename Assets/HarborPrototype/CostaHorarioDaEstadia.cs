using System;

namespace CostaLivre
{
    internal static class CostaHorarioDaEstadia
    {
        internal static bool ProximaVirada(double relogio, double origem, double dia, double ciclo,
            out double destino, out int hora)
        {
            destino = relogio;
            hora = 0;
            if (!double.IsFinite(relogio) || !double.IsFinite(origem) || !double.IsFinite(ciclo) ||
                !double.IsFinite(dia) || relogio < 0 || origem < 0 || origem >= ciclo ||
                dia <= 0 || dia >= ciclo || ciclo > 86400)
                return false;
            double fase = (relogio + origem) % ciclo;
            if (fase < dia)
            {
                destino += dia - fase;
                hora = 18;
            }
            else
            {
                destino += ciclo - fase;
                hora = 6;
            }
            return destino > relogio && double.IsFinite(destino);
        }
    }
}
