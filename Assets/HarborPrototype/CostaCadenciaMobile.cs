using System;

namespace CostaLivre
{
    internal static class CostaCadenciaMobile
    {
        // No Android a Unity sincroniza a apresentação em divisores da tela.
        // Usar a taxa efetiva como meta do ajuste adaptativo, sem alterar o pedido salvo.
        internal static int Efetiva(int pedido, double hz)
        {
            if (pedido <= 0)
                pedido = 30;
            if (double.IsNaN(hz) || double.IsInfinity(hz) || hz < 1 || hz > 1000)
                return pedido;
            // Alguns painéis reportam 60,01 em vez de 60. Não baixar a meta
            // para 30 por arredondamento do modo nominal. Não muda o cap salvo.
            double multiplo = Math.Max(1d, Math.Round(hz / pedido));
            double divisor = Math.Abs(hz - multiplo * pedido) <= .05d
                ? multiplo : Math.Max(1d, Math.Ceiling(hz / pedido));
            return Math.Max(1, (int)Math.Round(hz / divisor, MidpointRounding.AwayFromZero));
        }
    }
}
