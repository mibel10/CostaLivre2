using UnityEngine;
using Estado = CostaLivre.CostaJogosDeBairro.Estado;
using Jogo = CostaLivre.CostaJogosDeBairro.Jogo;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private sealed class MesaBairro
        {
            internal CostaJogosDeBairro Partida;
            internal readonly Peer[] Jogadores = new Peer[2];
            internal int Lado(Peer peer) => Jogadores[0] == peer ? 0 : 1;
        }

        private readonly MesaBairro[] mesasDoBairro = new MesaBairro[3];
        private int idDaMesa;
        internal CostaJogosDeBairro.Vista JogoDoBairro { get; private set; }

        internal void EnviarJogada(CostaJogosDeBairro.Vista vista, int valor, int extra) =>
            Send(new Frame { type = "bairro_jogar", index = vista.id, amount = valor, option = extra });

        private bool ComandoJogosBairro(Peer peer, Frame pedido, float agora)
        {
            MesaBairro mesa = peer.MesaDoBairro;
            if (pedido.type == "bairro_entrar")
            {
                if (mesa != null || pedido.index is < 0 or >= 3 || !CanEnterFootball(peer, agora) ||
                    HostUsesChaosRounds || !CostaSede.Perto(peer.Pose.pos, CostaSede.Boteco) ||
                    barcoHost.ABordo(peer.Pose.id) || peer.Pose.mergulhando || peer.Pose.parkourRace > 0)
                    return true;
                mesa = mesasDoBairro[pedido.index] ??= new MesaBairro
                {
                    Partida = new CostaJogosDeBairro(++idDaMesa, (Jogo)pedido.index, agora)
                };
                if (mesa.Partida.Fase != Estado.Espera || agora >= mesa.Partida.Ate || mesa.Jogadores[1] != null)
                    return true;
                int lado = mesa.Jogadores[0] == null ? 0 : 1;
                mesa.Jogadores[lado] = peer;
                peer.MesaDoBairro = mesa;
                ResetMotion(peer);
                peer.Pose.moving = peer.Pose.running = peer.Pose.aiming = false;
                if (lado == 1)
                    mesa.Partida.Iniciar(agora);
                return true;
            }
            if (pedido.type == "bairro_sair")
            {
                SairDaMesa(peer, agora);
                return true;
            }
            if (pedido.type is "bairro_jogar" or "bairro_revanche")
            {
                if (mesa == null || mesa.Partida.Id != pedido.index || agora >= mesa.Partida.Ate ||
                    !PodeCompetir(peer, agora) || !CostaSede.Perto(peer.Pose.pos, CostaSede.Boteco))
                    return true;
                int lado = mesa.Lado(peer);
                if (pedido.type == "bairro_jogar" && pedido.option is >= int.MinValue and <= int.MaxValue)
                    mesa.Partida.Jogar(lado, pedido.amount, (int)pedido.option, agora);
                else if (pedido.type == "bairro_revanche" && mesa.Jogadores[0] != null && mesa.Jogadores[1] != null &&
                    mesa.Partida.Votar(lado))
                {
                    mesa.Partida = new CostaJogosDeBairro(++idDaMesa, mesa.Partida.Tipo, agora);
                    (mesa.Jogadores[0], mesa.Jogadores[1]) = (mesa.Jogadores[1], mesa.Jogadores[0]);
                    mesa.Partida.Iniciar(agora);
                }
                return true;
            }
            return mesa != null && pedido.type is not ("chat" or "outfit");
        }

        private void SairDaMesa(Peer peer, float agora)
        {
            MesaBairro mesa = peer.MesaDoBairro;
            if (mesa == null)
                return;
            int lado = mesa.Lado(peer);
            mesa.Jogadores[lado] = null;
            peer.MesaDoBairro = null;
            peer.Pose.revision++;
            if (mesa.Partida.Fase == Estado.Jogando)
                mesa.Partida.Encerrar(agora, 1 - lado);
            if (mesa.Jogadores[0] == null && mesa.Jogadores[1] == null)
                mesasDoBairro[(int)mesa.Partida.Tipo] = null;
        }

        private void AtualizarMesas(float agora, float delta)
        {
            foreach (MesaBairro mesa in mesasDoBairro)
            {
                if (mesa == null)
                    continue;
                if (mesa.Partida.Fase != Estado.Jogando && agora >= mesa.Partida.Ate)
                {
                    for (int i = 0; i < 2; i++)
                        if (mesa.Jogadores[i] is Peer sentado)
                            SairDaMesa(sentado, agora);
                    continue;
                }
                for (int i = 0; i < 2; i++)
                    if (mesa.Jogadores[i] is Peer sentado && (!PodeCompetir(sentado, agora) ||
                        !CostaSede.Perto(sentado.Pose.pos, CostaSede.Boteco)))
                        SairDaMesa(sentado, agora);
                mesa.Partida.Tick(agora, delta);
            }
        }

        private CostaJogosDeBairro.Vista VistaDaMesa(Peer peer, float agora)
        {
            MesaBairro mesa = peer.MesaDoBairro;
            if (mesa == null)
                return null;
            int lado = mesa.Lado(peer);
            return mesa.Partida.Para(lado, agora, mesa.Jogadores[1 - lado]?.Pose.name);
        }
    }
}
