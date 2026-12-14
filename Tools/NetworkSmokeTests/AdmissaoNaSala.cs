using System;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal static void TestarAdmissao(Action<bool> verificar)
        {
            var sala = new CostaSession();
            for (int i = 0; i < MaxPlayers - 1; ++i)
                sala.peers.Add(new Peer { ResumeKey = "p" + i });
            for (int i = 0; i < MaxPendingPeers; ++i)
            {
                verificar(sala.CabeConexaoPendente());
                sala.peers.Add(new Peer { Ready = false });
            }
            verificar(!sala.CabeConexaoPendente());
            verificar(sala.ConferirEntrada("p7") == EntradaDaSala.IdentidadeAtiva);
            for (int i = MaxPlayers - 1; i < sala.peers.Count; ++i)
            {
                Peer p = sala.peers[i];
                p.ResumeKey = "novo" + i;
                var resposta = sala.ConferirEntrada(p.ResumeKey);
                verificar(resposta == (i == MaxPlayers - 1 ? EntradaDaSala.Livre : EntradaDaSala.Cheia));
                p.Ready = resposta == EntradaDaSala.Livre;
            }
            verificar(!sala.CabeConexaoPendente() && sala.CountPlayers() == MaxPlayers);
            sala.peers.RemoveAt(0);
            verificar(sala.CabeConexaoPendente() && sala.ConferirEntrada("p0") == EntradaDaSala.Livre);
            var quadro = new Frame
            {
                roster = new[] { new RosterEntry { id = 21 }, new RosterEntry { id = 33 } },
                vehicleIds = new[] { 16, 3 },
                vehicles = new[] { new Vehicle { driver = 21 }, new Vehicle() },
                players = new[] { new Avatar { id = 21, vehicle = 16 }, new Avatar { id = 33, vehicle = 16, seatIndex = 1 },
                    new Avatar { id = -1 } }
            };
            verificar(OcupacaoDaSalaCoerente(quadro));
            quadro.vehicles[1].driver = 21;
            verificar(!OcupacaoDaSalaCoerente(quadro)); // mesmo motorista em dois carros
            quadro.vehicles[1].driver = 42;
            verificar(!OcupacaoDaSalaCoerente(quadro)); // condutor ausente da sala
            quadro.vehicles[1].driver = 0;
            quadro.players[0].vehicle = 3;
            verificar(!OcupacaoDaSalaCoerente(quadro));
            quadro.players[0].vehicle = -1;
            verificar(!OcupacaoDaSalaCoerente(quadro));
            quadro.players = new[] { quadro.players[1] };
            verificar(OcupacaoDaSalaCoerente(quadro)); // o motorista saiu da fatia, não da sala
            quadro.players[0].seatIndex = 0;
            verificar(!OcupacaoDaSalaCoerente(quadro));
            quadro.players[0].vehicle = -1;
            quadro.players[0].id = 19;
            verificar(!OcupacaoDaSalaCoerente(quadro));
        }
    }
}
