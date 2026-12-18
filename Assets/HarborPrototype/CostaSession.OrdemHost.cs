using System;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // A ordem de chegar na sala não é uma prioridade de gameplay. Tire um
        // retrato das conexões e dê a cada uma o mesmo orçamento neste quadro.
        // Assim, recusar/remover uma conexão não desloca os índices a processar.
        private readonly Peer[] paresDesteQuadro = new Peer[MaxPlayers + MaxPendingPeers];
        private int primeiroParNoProximoQuadro;

        private (int total, int primeiro) PrepararLeituraDoHost()
        {
            int total = peers.Count;
            if (total == 0)
            {
                primeiroParNoProximoQuadro = 0;
                return (0, 0);
            }

            peers.CopyTo(paresDesteQuadro);
            int primeiro = primeiroParNoProximoQuadro % total;
            primeiroParNoProximoQuadro = IndiceDaVez(primeiro, 1, total);
            return (total, primeiro);
        }

        private static int IndiceDaVez(int primeiro, int vez, int total) =>
            (primeiro + vez) % total;

        private void EncerrarLeituraDoHost(int total) => Array.Clear(paresDesteQuadro, 0, total);
    }
}
