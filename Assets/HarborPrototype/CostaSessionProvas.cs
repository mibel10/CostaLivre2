using UnityEngine;
using Modo = CostaLivre.CostaProvas.Modo;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private const int TemporadaReiniciada = 190, TemporadaReinicioRecusado = 191;

        private CostaProvas.Criador criadorHost = new();
        private bool donoNaPista, convidadoNaPista;
        private CostaTemporada temporadaHost = new();
        internal CostaProvas.Vista ProvaRecebida { get; private set; }
        internal CostaTemporada.Vista TemporadaRecebida { get; private set; }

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

        private bool PerfilNaSala(int id)
        {
            foreach (var p in peers)
                if (p.Ready && p.Pose.id == id) return true;
            return false;
        }

        private bool ComandoDeProva(Peer peer, Frame msg, float agora)
        {
            bool temporada = msg.type.StartsWith("temporada_", System.StringComparison.Ordinal);
            if (!temporada && !msg.type.StartsWith("prova_", System.StringComparison.Ordinal))
                return false;
            if (msg.type == "temporada_nova")
            {
                if (peer.Pose.id == identity)
                {
                    bool reiniciou = msg.index == temporadaHost.Numero && PodeUsarProvas(peer, agora) &&
                        !string.IsNullOrEmpty(peer.ResumeKey) && temporadaHost.Reiniciar();
                    SetNotice(peer, reiniciou ? TemporadaReiniciada : TemporadaReinicioRecusado);
                }
                return true;
            }
            if (!PodeUsarProvas(peer, agora) || string.IsNullOrEmpty(peer.ResumeKey))
                return true;
            int id = peer.Pose.id;
            if (temporada)
            {
                switch (msg.type)
                {
                    case "temporada_inscrever" when peer.Racha?.Ativa != true && msg.index / 4 == temporadaHost.Numero && msg.index >= 4:
                        temporadaHost.Inscrever(peer.ResumeKey, peer.Pose.name, msg.index % 4);
                        if (temporadaHost.Estado(peer.ResumeKey).ativo)
                            criadorHost.Cancelar(id);
                        break;
                    case "temporada_cancelar" when msg.index == temporadaHost.Numero:
                        temporadaHost.Cancelar(peer.ResumeKey);
                        break;
                }
                return true;
            }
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
                case "prova_convidar" when PerfilNaSala(msg.index):
                    criadorHost.Convidar(id, msg.index, agora);
                    break;
                case "prova_iniciar" when peer.Racha?.Ativa != true && msg.index == criadorHost.Dono && !temporadaHost.Estado(peer.ResumeKey).ativo:
                    criadorHost.Iniciar(id, agora);
                    break;
            }
            return true;
        }

        private void EscreverProvas(Peer peer, float agora)
        {
            // O host serializa antes de enfileirar o texto e cada conexão é
            // dona do seu retrato. Nunca compartilhar convite, piloto ou etapa.
            var snapshot = peer.Snapshot;
            criadorHost.PreencherVista(snapshot.provaCriada ??= new CostaProvas.Vista(),
                peer.Pose.id, agora, donoNaPista, convidadoNaPista);
            temporadaHost.PreencherVista(snapshot.temporada ??= new CostaTemporada.Vista(), peer.ResumeKey, agora);
        }

        private void AtualizarProvas(float agora)
        {
            donoNaPista = convidadoNaPista = false;
            if (criadorHost.Dono != 0 && !PerfilNaSala(criadorHost.Dono))
                criadorHost = new CostaProvas.Criador();
            foreach (Peer peer in peers)
            {
                if (!PodeUsarProvas(peer, agora) || string.IsNullOrEmpty(peer.ResumeKey))
                    continue;
                var estado = temporadaHost.Estado(peer.ResumeKey);
                if (estado.ativo)
                {
                    Modo modo = CostaTemporada.ModoDaEtapa(estado.etapa);
                    if (EmModoDeProva(peer, modo) && temporadaHost.Avancar(peer.ResumeKey, PosicaoDeProva(peer, modo), agora))
                        RegistrarNoticia(4, peer.Pose.name);
                }
                else if (criadorHost.Publicado != null && EmModoDeProva(peer, criadorHost.Tipo))
                {
                    int id = peer.Pose.id;
                    donoNaPista |= id == criadorHost.Dono;
                    convidadoNaPista |= id == criadorHost.Convidado;
                    criadorHost.Atualizar(id, PosicaoDeProva(peer, criadorHost.Tipo), agora);
                }
            }
        }
    }
}
