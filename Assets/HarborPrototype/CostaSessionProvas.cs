using UnityEngine;
using Modo = CostaLivre.CostaProvas.Modo;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaProvas.Criador criadorHost = new();
        internal CostaProvas.Vista ProvaRecebida { get; private set; }

        private bool EmModoDeProva(Peer peer, Modo modo) => modo switch
        {
            Modo.Lancha => barcoHost.piloto == peer.Pose.id,
            Modo.Carro => peer.Pose.vehicle >= 0 && peer.Pose.seatIndex == 0,
            _ => peer.Pose.vehicle < 0 && !barcoHost.ABordo(peer.Pose.id) && !peer.Pose.mergulhando
        };

        private bool PodeUsarProvas(Peer peer, float agora) => !HostUsesChaosRounds &&
            PodeCompetir(peer, agora) && peer.MesaDoBairro == null && !peer.Pose.mergulhando &&
            peer.Pose.parkourRace == 0 && agora >= peer.DoorUntil;

        private Vector3 PosicaoDeProva(Peer peer, Modo modo) => modo switch
        {
            Modo.Carro => hostCars[peer.Pose.vehicle].pos,
            Modo.Lancha => barcoHost.pos,
            _ => peer.Pose.pos
        };

        private bool ComandoDeProva(Peer peer, Frame msg, float agora)
        {
            if (!msg.type.StartsWith("prova_", System.StringComparison.Ordinal))
                return false;
            if (!PodeUsarProvas(peer, agora))
                return true;
            int id = peer.Pose.id;
            if (criadorHost.Dono != 0 && !peers.Exists(p => p.Ready && p.Pose.id == criadorHost.Dono))
                criadorHost = new CostaProvas.Criador();
            switch (msg.type)
            {
                case "prova_nova" when msg.index is >= 0 and <= 2:
                    criadorHost.Novo(id, (Modo)msg.index);
                    break;
                case "prova_ponto" when EmModoDeProva(peer, criadorHost.Tipo):
                    criadorHost.Editar(id, PosicaoDeProva(peer, criadorHost.Tipo), false);
                    break;
                case "prova_apagar":
                    criadorHost.Editar(id, default, true);
                    break;
                case "prova_publicar":
                    criadorHost.Publicar(id);
                    break;
                case "prova_convidar" when peers.Exists(p => p.Ready && p.Pose.id == msg.index):
                    criadorHost.Convidar(id, msg.index, agora);
                    break;
                case "prova_iniciar" when msg.index == criadorHost.Dono:
                    criadorHost.Iniciar(id, agora);
                    break;
            }
            return true;
        }

        private void AtualizarProvas(float agora)
        {
            if (criadorHost.Publicado == null)
                return;
            foreach (Peer peer in peers)
                if (PodeUsarProvas(peer, agora) && EmModoDeProva(peer, criadorHost.Tipo))
                    criadorHost.Atualizar(peer.Pose.id, PosicaoDeProva(peer, criadorHost.Tipo), agora);
        }
    }
}
