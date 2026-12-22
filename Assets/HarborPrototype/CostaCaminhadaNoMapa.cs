using System;

namespace CostaLivre
{
    internal static class CostaCaminhadaNoMapa
    {
        internal const int MaximoDeMetros = 30000;

        internal static bool BalizaPerto(float horizontal2,float altura) =>
            float.IsFinite(horizontal2)&&float.IsFinite(altura)&&horizontal2>=9f&&horizontal2<=36f*36f&&Math.Abs(altura)<=2f;

        internal static bool BalizaPisoValido(float horizontal2,float altura) =>
            float.IsFinite(horizontal2)&&float.IsFinite(altura)&&horizontal2>=0f&&horizontal2<=1.44f&&Math.Abs(altura)<=.8f;

        internal static bool PontasValidas(int pontos, int capacidade, double origem2, double destino2,
            double alturaOrigem, double alturaDestino) =>
            pontos >= 2 && pontos < capacidade && origem2 is >= 0 and <= 4 &&
            destino2 is >= 0 and <= 9 && Math.Abs(alturaOrigem) <= 1.2 && Math.Abs(alturaDestino) <= 1.2;

        internal static bool Medir(double distancia, double reta, double velocidade,
            out int metros, out int segundos)
        {
            metros = segundos = 0;
            if (!double.IsFinite(distancia) || distancia <= 0 || distancia > MaximoDeMetros ||
                !double.IsFinite(reta) || reta < 0 || distancia + .015 < reta ||
                !double.IsFinite(velocidade) || velocidade < 1 || velocidade > 8)
                return false;
            metros = Math.Max(1, (int)Math.Round(distancia, MidpointRounding.AwayFromZero));
            segundos = Math.Max(1, (int)Math.Ceiling(distancia / velocidade));
            return true;
        }
    }
}
