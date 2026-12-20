using System;
using UnityEngine;
using static CostaLivre.CostaDupla;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaDupla duplaHost;
        private int proximaDupla;
        private readonly string[] chavesDaDupla = new string[2];
        private readonly Vector3?[] pisosDaDupla = new Vector3?[2];
        private readonly CostaLedger.Account[] contasDaDupla = new CostaLedger.Account[2];
        private readonly Vista[] vistasDaDuplaHost = { new Vista(), new Vista() };
        private float tentarPremioDuplaEm;
        internal Vista DuplaNaSala { get; private set; }
        internal bool DuplaDisponivelNaSala => Online && Local?.police == false && Chaos == null;

        internal void EntrarNaDupla(Tipo tipo) => Send(new Frame
            { type = "dupla_entrar", index = (int)tipo });

        internal void AgirNaDupla(Vista vista, Acao acao) => Send(new Frame
            { type = "dupla_acao", index = vista.id, amount = (int)acao, option = vista.revisao });

        private int JogadorDaDupla(Peer peer) => peer?.ResumeKey == null ? -1 : Array.IndexOf(chavesDaDupla, peer.ResumeKey);

        private bool ProntoNaDupla(Peer peer, float agora) => peer != null && peer.Ready && !peer.Wire.Closed &&
            peer.Pose.playing && !peer.Pose.police && peer.Pose.health > 0 && !peer.Pose.ejetado &&
            agora >= peer.HeldUntil && peer.Football == null;

        private bool DuplaEmPe(Peer peer, float agora) => ProntoNaDupla(peer, agora) &&
            AtividadeAPe(peer, agora) && !barcoHost.ABordo(peer.Pose.id) && !peer.Pose.mergulhando && Supported(peer.Pose.pos);

        private void InscreverNaDupla(Peer peer, int pedido, float agora)
        {
            if (pedido is < (int)Tipo.Balsa or > (int)Tipo.Entregas || hostChaos != null ||
                !peer.AtividadesDaSala || peer.ResumeKey == null || peer.Account == null ||
                NaMareAlta(peer) || !DuplaEmPe(peer, agora) || peer.Pose.wantedLevel > 0 || peer.SideJob?.Active == true ||
                peer.Bag.Count > 0 || LevandoCarga(peer) || TemGolpeAtivo(peer.ResumeKey))
                return;

            Tipo tipo = (Tipo)pedido;
            if (!CostaDuplaMapa.Perto(peer.Pose.pos, CostaDuplaMapa.Inicio(tipo))) return;
            duplaHost ??= new CostaDupla(tipo, ++proximaDupla);
            if (duplaHost.Atividade != tipo || JogadorDaDupla(peer) >= 0) return;
            int vaga = chavesDaDupla[0] == null ? 0 : 1;
            if (!duplaHost.Inscrever(vaga)) return;
            chavesDaDupla[vaga] = peer.ResumeKey;
            contasDaDupla[vaga] = peer.Account;
        }

        private bool LevandoCarga(Peer peer) => entregaOrlaHost?.Portador == peer || peer.Carga21?.Ativo == true;

        private void AcaoDaDupla(Peer peer, Frame pedido, float agora)
        {
            int slot = JogadorDaDupla(peer);
            if (slot < 0 || duplaHost == null || pedido.index != duplaHost.Id || pedido.option != duplaHost.Revisao ||
                !DuplaEmPe(peer, agora)) return;

            Vista vista = vistasDaDuplaHost[slot];
            duplaHost.Ler(vista, slot);
            if (!CostaDuplaMapa.AcaoLocal(vista, slot, peer.Pose.pos, out Acao local) ||
                pedido.amount != (int)local) return;
            Peer outro = AcharParceiroDaDupla(1 - slot);
            duplaHost.Agir(slot, vista.revisao, local, apto: true, perto: true,
                outroNaTroca: DuplaEmPe(outro, agora) && CostaDuplaMapa.Perto(outro.Pose.pos, CostaDuplaMapa.Troca, 4.5f));
        }

        private Peer AcharParceiroDaDupla(int slot)
        {
            string chave = chavesDaDupla[slot];
            if (chave == null) return null;
            foreach (Peer peer in peers)
                if (peer.Ready && peer.ResumeKey == chave && !peer.Wire.Closed) return peer;
            return null;
        }

        private Amostra ObservarDuplaNaSala(Peer peer, int slot, float agora)
        {
            if (!ProntoNaDupla(peer, agora)) return default;
            var avatar = peer.Pose;
            bool dirige = avatar.seatIndex == 0 && (uint)avatar.vehicle < (uint)hostCars.Length &&
                hostCars[avatar.vehicle].driver == avatar.id && !sceneVehicles[avatar.vehicle].IsBike &&
                !sceneVehicles[avatar.vehicle].Wrecked;
            Vista vista = vistasDaDuplaHost[slot];
            duplaHost.Ler(vista, slot);
            bool aPe = DuplaEmPe(peer, agora);
            if (aPe) pisosDaDupla[slot] = avatar.pos;
            return CostaDuplaMapa.Observar(vista, avatar.pos, true, aPe, dirige,
                dirige ? Mathf.Abs(hostCars[avatar.vehicle].speed) : 0f);
        }

        private void RetomarPisoDaDupla(Peer peer, float agora)
        {
            int slot = JogadorDaDupla(peer);
            var pose = peer.Pose;
            if (slot < 0 || peer.BancoAoCair.CarroMaisUm != 0 || pose.police || pose.wantedLevel > 0 ||
                agora < peer.HeldUntil || pose.health <= 0 || pose.ejetado ||
                pisosDaDupla[slot] is not Vector3 piso || Supported(pose.pos) && CostaParkour.Fits(pose.pos) ||
                !ValidPoint(piso) || !Supported(piso) || !CostaParkour.Fits(piso))
                return;
            pose.pos = piso;
        }

        private void AtualizarDuplaDaSala(float agora, float elapsed)
        {
            if (duplaHost == null) return;
            var um = ObservarDuplaNaSala(AcharParceiroDaDupla(0), 0, agora);
            var dois = ObservarDuplaNaSala(AcharParceiroDaDupla(1), 1, agora);
            duplaHost.Avancar(elapsed, um, dois, CostaDuplaMapa.Metros(duplaHost.Embarcados));
            if (duplaHost.Etapa == Fase.Pagamento && agora >= tentarPremioDuplaEm)
            {
                bool gravou = duplaHost.Atividade == Tipo.Balsa ? ledger.ConcluirBalsa(contasDaDupla) :
                    ledger.RewardGroup(contasDaDupla, duplaHost.Atividade == Tipo.Revezamento ? 600 : 900);
                if (gravou) duplaHost.MarcarPaga();
                else tentarPremioDuplaEm = agora + 2f;
            }
            if (duplaHost.Encerrada) LimparDuplaDaSala();
        }

        private Vista VistaDaDupla(Peer peer)
        {
            if (duplaHost == null || !peer.AtividadesDaSala) return null;
            int slot = JogadorDaDupla(peer);
            Vista destino = peer.Snapshot.vistaDupla ??= new Vista();
            duplaHost.Ler(destino, slot);
            return destino;
        }

        private static bool VistaDaDuplaValida(Vista vista) => vista != null && vista.id > 0 && vista.revisao > 0 &&
            vista.tipo is >= Tipo.Balsa and <= Tipo.Entregas && vista.fase is >= Fase.Convite and <= Fase.Encerrada &&
            vista.jogador is >= -1 and <= 1 && vista.papel is >= -1 and <= 1 && vista.inscritos is >= 0 and <= 3 && vista.rota is >= -1 and <= 1 &&
            vista.trecho is >= 0 and <= MarcosDaVolta && vista.passageiros is >= 0 and <= Passageiros &&
            vista.caixas is >= 0 and <= 3 && vista.entregas is >= 0 and <= 3 && vista.voltas is >= 0 and <= 1 &&
            vista.segundos is >= 0 and <= (int)LimiteBalsa && vista.embarque is >= 0f and <= 1f && vista.plataforma is >= 0f and <= 1f;

        private void LimparDuplaDaSala()
        {
            duplaHost = null;
            Array.Clear(chavesDaDupla, 0, chavesDaDupla.Length);
            Array.Clear(contasDaDupla, 0, contasDaDupla.Length);
            Array.Clear(pisosDaDupla, 0, pisosDaDupla.Length);
            tentarPremioDuplaEm = 0f;
        }
    }
}
