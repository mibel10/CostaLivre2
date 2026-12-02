using System.Collections.Generic;
using UnityEngine;
using Etapa = CostaLivre.CostaNaufragio.Etapa;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private readonly List<string> equipeNaufragio = new(2);
        private Etapa etapaNaufragio;
        internal Etapa NaufragioRecebido { get; private set; }
        internal float ArDoMergulho { get; private set; }

        internal void NadarNaSessao(Vector3 direcao) => Send(new Frame { type = "ilha_nadar", direction = direcao });

        private bool ComandoNaufragio(Peer peer, Frame pedido, float agora)
        {
            Avatar jogador = peer.Pose;
            if (pedido.type is not ("ilha_usar" or "ilha_nadar"))
                return jogador.mergulhando && pedido.type is not ("chat" or "outfit");
            if (HostUsesChaosRounds || !PodeCompetir(peer, agora) || jogador.vehicle >= 0 ||
                barcoHost.ABordo(jogador.id) || jogador.parkourRace > 0 || agora < peer.DoorUntil)
                return true;
            bool membro = equipeNaufragio.Contains(peer.ResumeKey);
            if (pedido.type == "ilha_nadar")
            {
                Vector3 entrada = pedido.direction;
                if (jogador.mergulhando && Finite(entrada.x) && Finite(entrada.y) && Finite(entrada.z) &&
                    entrada.sqrMagnitude <= 1.05f)
                {
                    peer.ComandoMergulho = entrada;
                    peer.NadoAte = agora + .32f;
                }
                return true;
            }
            if (jogador.mergulhando)
            {
                if (membro && etapaNaufragio == Etapa.Busca && CostaNaufragio.Perto(jogador.pos, CostaNaufragio.Caixa, 1.4f))
                    etapaNaufragio = Etapa.Entrega;
                else if (CostaNaufragio.Perto(jogador.pos, CostaNaufragio.Entrada, 2f))
                    SairDoMergulho(peer);
                return true;
            }
            if (CostaNaufragio.Perto(jogador.pos, CostaNaufragio.Morador, 2.5f) && Supported(jogador.pos))
            {
                if (!membro && peer.Account?.naufragioConcluido == false)
                {
                    if (etapaNaufragio == Etapa.Concluida)
                        equipeNaufragio.Clear();
                    else
                        equipeNaufragio.RemoveAll(chave => !peers.Exists(p => p.Ready && p.ResumeKey == chave) &&
                            !disconnected.ContainsKey(chave));
                    if (equipeNaufragio.Count == 0)
                        etapaNaufragio = Etapa.Pedido;
                }
                if (!membro && equipeNaufragio.Count < 2 && etapaNaufragio <= Etapa.Busca &&
                    !string.IsNullOrEmpty(peer.ResumeKey) && peer.Account?.naufragioConcluido == false)
                {
                    equipeNaufragio.Add(peer.ResumeKey);
                    etapaNaufragio = Etapa.Busca;
                }
                else if (membro && etapaNaufragio == Etapa.Entrega && ledger.RegistrarNaufragio(equipeNaufragio))
                {
                    etapaNaufragio = Etapa.Concluida;
                    RegistrarNoticia(1, jogador.name);
                }
            }
            else if (CostaNaufragio.Perto(jogador.pos, CostaNaufragio.Cais, 1.8f) &&
                membro && (etapaNaufragio is Etapa.Busca or Etapa.Entrega) && Supported(jogador.pos))
            {
                ResetMotion(peer);
                jogador.mergulhando = true;
                jogador.pos = CostaNaufragio.Entrada;
                jogador.revision++;
                peer.ArAte = agora + CostaNaufragio.Folego;
                peer.NadoAte = 0f;
            }
            return true;
        }

        private void AtualizarMergulho(float agora, float delta)
        {
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || !peer.Pose.mergulhando)
                    continue;
                if (!PodeCompetir(peer, agora) || agora >= peer.ArAte)
                {
                    SairDoMergulho(peer);
                    continue;
                }
                var avatar = peer.Pose;
                Vector3 comando = agora < peer.NadoAte ? peer.ComandoMergulho : Vector3.zero;
                avatar.pos = CostaNaufragio.Nadar(avatar.pos, comando, delta);
                if (comando.x != 0 || comando.z != 0)
                    avatar.yaw = Mathf.Atan2(comando.x, comando.z) * Mathf.Rad2Deg;
                avatar.moving = comando.sqrMagnitude > .01f;
                avatar.running = avatar.aiming = avatar.standing = false;
            }
        }

        private static void SairDoMergulho(Peer peer, bool voltarAoCais = true)
        {
            if (!peer.Pose.mergulhando)
                return;
            ResetMotion(peer);
            peer.Pose.mergulhando = false;
            if (voltarAoCais)
                peer.Pose.pos = CostaNaufragio.Cais;
            peer.Pose.revision++;
        }

        private void SnapshotNaufragio(Peer peer, PlayerSnapshot snapshot, float agora)
        {
            snapshot.naufragio = peer.Account?.naufragioConcluido == true ? (int)Etapa.Concluida :
                equipeNaufragio.Contains(peer.ResumeKey) ? (int)etapaNaufragio : 0;
            snapshot.arMergulho = peer.Pose.mergulhando ? Mathf.Max(0, peer.ArAte - agora) : 0f;
        }
    }
}
