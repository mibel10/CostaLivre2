namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaSede.Configuracao clubeHost = new();
        internal CostaSede.Configuracao ClubeDaSessao { get; private set; }
        internal bool AdministraClube => Online && Local.id == sessionHostId;
        internal int EstiloCasa { get; private set; }
        internal int EstiloGaragem { get; private set; }

        private bool ComandoSede(Peer peer, Frame pedido, float agora)
        {
            if (pedido.type == "comprar_imovel")
            {
                int imovel = pedido.index;
                var jogador = peer.Pose;
                if (!HostUsesChaosRounds && CanRunParkour(peer, agora) && peer.Account != null &&
                    !jogador.police && jogador.wantedLevel == 0 && !jogador.mergulhando &&
                    !jogador.ejetado && !jogador.sliding && jogador.rollPose < 0f &&
                    jogador.parkour == CostaParkour.Move.None && !barcoHost.ABordo(jogador.id) &&
                    CostaSede.PertoDoImovel(jogador.pos, imovel) && Supported(jogador.pos))
                    ledger.ComprarImovelDaSala(peer.Account, imovel);
                return true;
            }
            if (pedido.type is not ("sede_config" or "decorar_casa" or "decorar_garagem"))
                return false;
            if (HostUsesChaosRounds || !PodeCompetir(peer, agora) || peer.Pose.vehicle >= 0 || peer.Account == null)
                return true;
            if (pedido.type == "sede_config")
            {
                if (peer.Pose.id != identity || !CostaSede.Perto(peer.Pose.pos, CostaSede.Clube))
                    return true;
                switch (pedido.index)
                {
                    case 0: clubeHost.nome = (clubeHost.nome + 1) % 4; break;
                    case 1: clubeHost.cor = (clubeHost.cor + 1) % 4; break;
                    case 2: clubeHost.agenda = (clubeHost.agenda + 1) % 3; break;
                }
            }
            else if ((peer.Account.properties & 1) != 0 && pedido.index is >= 0 and <= 3)
            {
                bool garagem = pedido.type == "decorar_garagem";
                if (CostaSede.Perto(peer.Pose.pos, garagem ? CostaSede.Garagem : CostaSede.Casa))
                    ledger.DecorarImovel(peer.Account, garagem, pedido.index);
            }
            return true;
        }
    }
}
