using System;
using UnityEngine;
using Fase = CostaLivre.CostaEntregaOrla.Fase;
using Acao = CostaLivre.CostaEntregaOrla.Acao;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class EntregaOrlaVista
        {
            public int id, inscritos, portador, pontoSeguro, segundos;
            public Fase fase;
            public bool participante;
            public int pontosEscolta;
            public bool bonusEscolta, temEscolta;
        }

        private sealed class EntregaOrla
        {
            internal int Id, Inscritos, PontoSeguro;
            internal Fase Fase;
            internal float Ate, ProximaTentativa, AusentesAte;
            internal Peer Portador;
            internal string ChaveEscolta;
            internal int PontosEscolta;
            internal bool BonusPago;
            internal readonly string[] Chaves = new string[2];
            internal readonly CostaLedger.Account[] Contas = new CostaLedger.Account[2];

            internal bool Participa(Peer peer) =>
                !string.IsNullOrEmpty(peer.ResumeKey) && Array.IndexOf(Chaves, peer.ResumeKey) >= 0;
        }

        private const int EntregaOrlaPaga = 54, EntregaOrlaPagamentoPendente = 55;
        private const int PremioEntregaOrla = 600, PremioEscoltaOrla = 240;
        private const float EsperaEntregaOrla = 60f, DuracaoEntregaOrla = 240f, IntervaloEntregaOrla = 25f;
        private EntregaOrla entregaOrlaHost;
        private int proximaEntregaOrla;
        internal EntregaOrlaVista EntregaNaOrla { get; private set; }

        internal void UsarEntregaOrla(Acao acao)
        {
            if (EntregaNaOrla is { id: > 0 } entrega)
                Send(new Frame { type = "entrega_orla", index = entrega.id, amount = (int)acao });
        }

        private void AtualizarEntregaOrla(float agora)
        {
            if (entregaOrlaHost == null)
            {
                if (peers.Exists(peer => peer.Ready))
                    entregaOrlaHost = new EntregaOrla { Id = ++proximaEntregaOrla, Ate = float.PositiveInfinity };
                return;
            }
            var entrega = entregaOrlaHost;
            if (entrega.Inscritos > 0 && entrega.Fase != Fase.Concluida)
            {
                bool presente = false;
                foreach (Peer membro in peers)
                    if (membro.Ready && !membro.Wire.Closed && entrega.Participa(membro))
                    {
                        presente = true;
                        break;
                    }
                if (presente) entrega.AusentesAte = 0f;
                else if (entrega.Fase == Fase.Convite || entrega.AusentesAte > 0f && agora >= entrega.AusentesAte)
                {
                    entregaOrlaHost = null;
                    return;
                }
                else if (entrega.AusentesAte == 0f)
                    // A dupla pode voltar por LAN ou pela internet. Reserve a mesma
                    // janela do transporte, mais dois segundos para confirmar a sala.
                    entrega.AusentesAte = agora + JanelaDeRetomada(norayRoom != null || internetRoom != null) + 2f;
            }
            if (agora >= entrega.Ate)
            {
                entregaOrlaHost = null;
                return;
            }
            Peer portador = entrega.Portador;
            if (portador == null)
                return;
            if (!CanCarryCargo(portador, agora) || portador.Football != null || portador.Wire.Closed)
            {
                entrega.Portador = null;
                return;
            }
            AtualizarEscolta(entrega, portador, agora);
            if (!AtividadeAPe(portador, agora) || !Supported(portador.Pose.pos))
                return;
            for (int i = 0; i < CostaEntregaOrla.PontosSeguros.Length; i++)
                if (CostaEntregaOrla.Perto(portador.Pose.pos, CostaEntregaOrla.PontosSeguros[i], 1.25f))
                {
                    entrega.PontoSeguro = i;
                    break;
                }
        }

        private Peer ParceiroDaEntrega(EntregaOrla entrega, Peer portador, float agora)
        {
            foreach (Peer candidato in peers)
                if (candidato != portador && candidato.Ready && !candidato.Wire.Closed &&
                    entrega.Participa(candidato) && AtividadeAPe(candidato, agora) && Supported(candidato.Pose.pos))
                    return candidato;
            return null;
        }

        private void AtualizarEscolta(EntregaOrla entrega, Peer portador, float agora)
        {
            if (entrega.PontosEscolta >= CostaEntregaOrla.PontosEscolta.Length)
                return;
            Peer parceiro = ParceiroDaEntrega(entrega, portador, agora);
            if (parceiro == null || (parceiro.Pose.pos - portador.Pose.pos).sqrMagnitude > 18f * 18f ||
                !CostaEntregaOrla.Perto(parceiro.Pose.pos, CostaEntregaOrla.PontosEscolta[entrega.PontosEscolta], 3f))
                return;
            if (entrega.ChaveEscolta != null && entrega.ChaveEscolta != parceiro.ResumeKey)
                return;
            entrega.ChaveEscolta = parceiro.ResumeKey;
            entrega.PontosEscolta++;
        }

        private void LargarEntregaOrla(Peer peer)
        {
            if (entregaOrlaHost?.Portador == peer)
                entregaOrlaHost.Portador = null;
        }

        private void InteragirEntregaOrla(Peer peer, Frame pedido, float agora)
        {
            var entrega = entregaOrlaHost;
            if (peer.Account == null || string.IsNullOrEmpty(peer.ResumeKey) ||
                entrega == null || entrega.Id != pedido.index || agora >= entrega.Ate ||
                !AtividadeAPe(peer, agora) || !Supported(peer.Pose.pos))
                return;

            Vector3 pos = peer.Pose.pos;
            switch ((Acao)pedido.amount)
            {
                case Acao.Aceitar when entrega.Fase == Fase.Convite && !entrega.Participa(peer) &&
                    CostaEntregaOrla.Perto(pos, CostaEntregaOrla.Coleta):
                    entrega.Chaves[entrega.Inscritos] = peer.ResumeKey;
                    entrega.Contas[entrega.Inscritos++] = peer.Account;
                    entrega.Ate = agora + EsperaEntregaOrla;
                    if (entrega.Inscritos == entrega.Chaves.Length)
                    {
                        entrega.Fase = Fase.Coleta;
                        entrega.Ate = agora + DuracaoEntregaOrla;
                    }
                    break;
                case Acao.Recolher when (entrega.Fase is Fase.Coleta or Fase.Transporte) &&
                    entrega.Portador == null && entrega.Participa(peer) &&
                    CostaEntregaOrla.Perto(pos, CostaEntregaOrla.PontosSeguros[entrega.PontoSeguro]):
                    if (entrega.ChaveEscolta == peer.ResumeKey)
                    {
                        // Trocar de função não reaproveita os pontos checados no papel anterior.
                        entrega.ChaveEscolta = null;
                        entrega.PontosEscolta = 0;
                    }
                    entrega.Portador = peer;
                    entrega.Fase = Fase.Transporte;
                    break;
                case Acao.Entregar when entrega.Fase == Fase.Transporte && entrega.Portador == peer &&
                    agora >= entrega.ProximaTentativa && CostaEntregaOrla.Perto(pos, CostaEntregaOrla.Destino):
                    Peer escolta = ParceiroDaEntrega(entrega, peer, agora);
                    bool bonus = escolta != null && escolta.ResumeKey == entrega.ChaveEscolta &&
                        entrega.PontosEscolta == CostaEntregaOrla.PontosEscolta.Length &&
                        CostaEntregaOrla.Perto(escolta.Pose.pos, CostaEntregaOrla.Destino, 5.5f);
                    int premio = PremioEntregaOrla + (bonus ? PremioEscoltaOrla : 0);
                    if (ledger == null || !ledger.RewardGroup(entrega.Contas, premio))
                    {
                        entrega.ProximaTentativa = agora + 1.5f;
                        SetNotice(peer, EntregaOrlaPagamentoPendente);
                        break;
                    }
                    entrega.BonusPago = bonus;
                    entrega.Fase = Fase.Concluida;
                    entrega.Portador = null;
                    entrega.Ate = agora + IntervaloEntregaOrla;
                    foreach (Peer membro in peers)
                        if (membro.Ready && entrega.Participa(membro))
                            SetNotice(membro, EntregaOrlaPaga);
                    break;
            }
        }

        private EntregaOrlaVista VistaEntregaOrla(Peer peer, float agora)
        {
            var entrega = entregaOrlaHost;
            if (entrega == null)
                return null;
            bool participa = entrega.Participa(peer);
            if (!participa && entrega.Fase != Fase.Convite)
                return null;
            return new EntregaOrlaVista
            {
                id = entrega.Id, fase = entrega.Fase, inscritos = entrega.Inscritos, participante = participa,
                portador = entrega.Portador?.Pose.id ?? 0, pontoSeguro = entrega.PontoSeguro,
                pontosEscolta = entrega.PontosEscolta, bonusEscolta = entrega.BonusPago, temEscolta = true,
                segundos = float.IsPositiveInfinity(entrega.Ate) ? 0 : Mathf.Max(0, Mathf.CeilToInt(entrega.Ate - agora))
            };
        }

        private void LimparEntregaOrla()
        {
            EntregaNaOrla = null;
            entregaOrlaHost = null;
            proximaEntregaOrla = 0;
        }
    }
}
