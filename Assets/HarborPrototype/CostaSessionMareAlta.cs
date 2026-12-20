using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaMareAltaFonte mareAltaHost;
        private int proximaMareAlta;
        private float mareAltaVagaAte, mareAltaAusenciaAte, mareAltaEncerrarAte;
        internal CostaMareAltaVista MareAltaNaSala { get; private set; }
        internal bool MareAltaPodeEntrar { get; private set; }

        internal void EntrarNaMareAlta() => Send(new Frame { type = "mare_alta_entrar" });
        internal void AgirNaMareAlta(CostaMareAltaVista vista, CostaMareAltaAcao acao) =>
            Send(new Frame { type = "mare_alta_acao", index = vista.id, amount = (int)acao, option = vista.revisao });

        private bool MareAltaEntradaLivre => mareAltaHost == null ||
            mareAltaHost.Campanha.Fase == CostaMareAltaFase.Convite;
        private bool NaMareAlta(Peer peer) => mareAltaHost?.Jogador(peer?.ResumeKey) >= 0;
        private bool PresenteNaMareAlta(Peer peer, float agora) => peer != null && PodeCompetir(peer, agora) &&
            !peer.Pose.police && !peer.Pose.ejetado && peer.MareAlta && agora - peer.LastPacket < 4f;
        private bool MareAltaPe(Peer peer, float agora) => PresenteNaMareAlta(peer, agora) && DuplaEmPe(peer, agora) &&
            peer.Pose.rollPose < 0f && peer.Pose.jumpPose < 0f && agora - peer.LastPose <= 1.25f;

        private bool ComandoMareAlta(Peer peer, Frame msg, float agora)
        {
            if (msg.type is not ("mare_alta_entrar" or "mare_alta_acao")) return false;
            if (HostUsesChaosRounds || !PresenteNaMareAlta(peer, agora) || agora < peer.ProximaMareAlta)
                return true;
            peer.ProximaMareAlta = agora + .20f;
            if (msg.type == "mare_alta_entrar")
            {
                if (!MareAltaEntradaLivre || !MareAltaPe(peer, agora) ||
                    !CostaMareAltaMundo.Perto(peer.Pose.pos, CostaMareAltaCenario.Entrada, CostaMareAltaMissoes.Entrada.Raio, .85f) ||
                    string.IsNullOrEmpty(peer.ResumeKey) || peer.Pose.wantedLevel != 0 ||
                    peer.Account == null || peer.Bag.Count != 0 || peer.SideJob?.Active == true ||
                    LevandoCarga(peer) || TemGolpeAtivo(peer.ResumeKey) || JogadorDaDupla(peer) >= 0)
                    return true;
                mareAltaHost ??= new CostaMareAltaFonte(new CostaMareAlta(++proximaMareAlta, false));
                if (mareAltaHost.Inscrever(peer.ResumeKey)) mareAltaVagaAte = agora + 120f;
                return true;
            }

            int slot = mareAltaHost?.Jogador(peer.ResumeKey) ?? -1;
            if (slot < 0 || !CostaMareAltaFonte.AcaoValida(msg.amount)) return true;
            CostaMareAlta campanha = mareAltaHost.Campanha;
            if (msg.index != campanha.Id || msg.option != campanha.Revisao) return true;
            var acao = (CostaMareAltaAcao)msg.amount;
            Peer parceiros = AcharParceiroMareAlta(1 - slot, agora);
            // Na janela entre desconectar e publicar o próximo quadro, nenhuma
            // confirmação parcial chega ao motor com o parceiro fora.
            if (acao != CostaMareAltaAcao.Sair && parceiros == null) return true;
            if (acao == CostaMareAltaAcao.Retomar && !MareAltaPe(peer, agora) &&
                !(slot == 0 && barcoHost.piloto == peer.Pose.id)) return true;
            if (acao == CostaMareAltaAcao.Continuar && !MareAltaPe(peer, agora)) return true;
            if (acao == CostaMareAltaAcao.Sair)
            {
                if (!MareAltaPe(peer, agora) || campanha.Fase != CostaMareAltaFase.Concluida &&
                    !CostaMareAltaMundo.Perto(peer.Pose.pos, CostaMareAltaCenario.Entrada,
                        CostaMareAltaMissoes.Entrada.Raio, .85f)) return true;
            }
            campanha.Agir(slot, campanha.Revisao, acao, ObservarMareAlta(peer, campanha.Etapa, agora));
            return true;
        }

        private Peer AcharParceiroMareAlta(int slot, float agora)
        {
            string chave = mareAltaHost?.Chave(slot);
            if (chave == null) return null;
            foreach (Peer peer in peers)
                if (peer.ResumeKey == chave && PresenteNaMareAlta(peer, agora)) return peer;
            return null;
        }

        private CostaMareAltaAmostra ObservarMareAlta(Peer peer, CostaMareAltaEtapa etapa, float agora)
        {
            if (!PresenteNaMareAlta(peer, agora)) return default;
            var avatar = peer.Pose;
            bool pe = MareAltaPe(peer, agora);
            bool carro = avatar.seatIndex == 0 && (uint)avatar.vehicle < (uint)hostCars.Length &&
                hostCars[avatar.vehicle].driver == avatar.id && !sceneVehicles[avatar.vehicle].IsBike &&
                !sceneVehicles[avatar.vehicle].Wrecked;
            bool lancha = barcoHost.piloto == avatar.id;
            return CostaMareAltaMundo.Amostrar(etapa, avatar.pos, presente: true, pe, carro,
                carro ? hostCars[avatar.vehicle].pos : default, carro ? hostCars[avatar.vehicle].speed : 0f,
                lancha, lancha ? barcoHost.pos : default, lancha ? barcoHost.velocidade : 0f);
        }

        private void AtualizarMareAltaDaSala(float agora, float elapsed)
        {
            if (mareAltaHost == null) return;
            var campanha = mareAltaHost.Campanha;
            Peer piloto = AcharParceiroMareAlta(0, agora), navegador = AcharParceiroMareAlta(1, agora);
            if (campanha.Fase == CostaMareAltaFase.Concluida)
            {
                if (mareAltaEncerrarAte == 0f) mareAltaEncerrarAte = agora + 120f;
                if (agora >= mareAltaEncerrarAte) LimparMareAltaHost();
                return;
            }
            if (campanha.Fase == CostaMareAltaFase.Convite)
            {
                if (agora >= mareAltaVagaAte) LimparMareAltaHost();
                return;
            }
            if (piloto != null && navegador != null)
                mareAltaAusenciaAte = 0f;
            else if (mareAltaAusenciaAte == 0f)
                mareAltaAusenciaAte = agora + ResumeLifetime;
            if (mareAltaAusenciaAte > 0f && agora >= mareAltaAusenciaAte)
            {
                LimparMareAltaHost();
                return;
            }

            campanha.Avancar(elapsed, ObservarMareAlta(piloto, campanha.Etapa, agora),
                ObservarMareAlta(navegador, campanha.Etapa, agora));

            // Uma campanha encerrada ou abandonada abre lugar para a próxima dupla.
            if (campanha.Fase == CostaMareAltaFase.Encerrada) LimparMareAltaHost();
        }

        private CostaMareAltaVista VistaMareAlta(Peer peer) => mareAltaHost == null || !peer.MareAlta ? null :
            CostaMareAltaVista.Ler(mareAltaHost.Campanha, mareAltaHost.Jogador(peer.ResumeKey), peer.Snapshot.mareAlta);

        private void LimparMareAltaHost()
        {
            mareAltaHost = null;
            mareAltaVagaAte = mareAltaAusenciaAte = mareAltaEncerrarAte = 0f;
        }
    }
}
