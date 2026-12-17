using System;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private enum EntradaDaSala { Livre, Cheia, IdentidadeAtiva }

        private int CountPlayers()
        {
            int total = 0;
            foreach (Peer peer in peers)
                if (peer.Ready) total++;
            return total;
        }

        private bool CabeConexaoPendente()
        {
            int prontos = CountPlayers();
            return prontos < MaxPlayers && !LimiteDeAutenticacao(prontos);
        }

        private bool LimiteDeAutenticacao(int prontos) => peers.Count - prontos >= MaxPendingPeers;

        private EntradaDaSala ConferirEntrada(string chave)
        {
            int prontos = 0;
            foreach (Peer outro in peers)
            {
                if (!outro.Ready) continue;
                if (outro.ResumeKey == chave) return EntradaDaSala.IdentidadeAtiva;
                prontos++;
            }
            return prontos < MaxPlayers ? EntradaDaSala.Livre : EntradaDaSala.Cheia;
        }

        private static int IndiceNaSala(RosterEntry[] lista, int id)
        {
            for (int i = 0; i < lista.Length; i++)
                if (lista[i].id == id) return i;
            return -1;
        }

        // Recebe as listas já validadas e sem índices repetidos. O roster é
        // completo, mas o recorte espacial pode incluir o carro sem seu piloto.
        private static bool OcupacaoDaSalaCoerente(Frame frame)
        {
            Span<int> carroPorPiloto = stackalloc int[MaxPlayers];
            carroPorPiloto.Clear();
            for (int i = 0; i < frame.vehicles.Length; i++)
            {
                int condutor = frame.vehicles[i].driver;
                if (condutor == 0) continue;
                int indice = IndiceNaSala(frame.roster, condutor);
                if (indice < 0 || carroPorPiloto[indice] != 0) return false;
                carroPorPiloto[indice] = frame.vehicleIds[i] + 1;
            }
            foreach (Avatar pessoa in frame.players)
            {
                if (pessoa.id == -1 && pessoa.vehicle < 0) continue; // Patrulha a pé.
                int indice = IndiceNaSala(frame.roster, pessoa.id);
                if (indice < 0) return false;
                int dirigindo = pessoa.vehicle >= 0 && pessoa.seatIndex == 0 ? pessoa.vehicle + 1 : 0;
                if (carroPorPiloto[indice] != dirigindo) return false;
            }
            return true;
        }
    }
}
