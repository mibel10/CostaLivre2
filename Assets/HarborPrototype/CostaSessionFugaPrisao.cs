using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal const int FugaCoopLivre = 0, FugaCoopConvite = 1, FugaCoopReles = 2, FugaCoopSaida = 3;
        internal const int PedirFugaCoop = 0, AjudarFugaCoop = 1, ConfirmarFugaCoop = 2, CancelarFugaCoop = 3;
        private const int AvisoFugaDispensada = 1060, AvisoFugaConcluida = 1061, AvisoFugaLiberada = 1062,
            AvisoFugaOcupada = 1063;
        internal static readonly Vector3 TerminalParceiroFuga = CostaCity.Station + new Vector3(3.7f, 0, 17f);
        internal static readonly Vector3 EncontroFugaCoop = CostaCity.Station + new Vector3(0, 0, 29f);

        [Serializable]
        internal sealed class VistaFugaCoop
        {
            public int rodada, etapa, segundos;
            public bool preso, confirmou;
        }

        private sealed class FugaEmCurso
        {
            internal Peer Preso, Parceiro;
            internal int Rodada, Etapa;
            internal float PenaOriginal, Prazo, JuntosDesde = -1f;
            internal bool PresoConfirmou, ParceiroConfirmou;
        }

        private FugaEmCurso fugaEmCurso;
        private int proximaRodadaFuga;
        internal VistaFugaCoop FugaPrisao { get; private set; }
        internal bool SalaTemFugaPrisao { get; private set; }
        internal bool PodePedirFugaPrisao => Online && SalaTemFugaPrisao && !UsesChaosRounds && Local is { held: > 0, police: false, playing: true, health: > 0 };

        internal void AcaoFugaPrisao(int acao)
        {
            if (!Online || !SalaTemFugaPrisao || UsesChaosRounds || (uint)acao > CancelarFugaCoop) return;
            Send(new Frame { type = "fuga_prisao", index = acao, amount = FugaPrisao?.rodada ?? 0 });
        }

        private static bool AptoFuga(Peer peer, bool precisaEstarAPe = true) =>
            peer is { Ready: true, Wire: { Closed: false }, Pose: { playing: true, police: false, health: > 0,
                seat: < 0, lift: < 0, ejetado: false } } && peer.Football == null && (!precisaEstarAPe || peer.Pose.vehicle < 0);

        private static bool MesmoGrupoFuga(Peer preso, Peer ajudante) =>
            preso != ajudante && (preso.Pose.squad <= 0 || preso.Pose.squad == ajudante.Pose.squad);

        private bool ReceberFugaPrisao(Peer peer, Frame msg, float now)
        {
            if (msg.type != "fuga_prisao") return false;
            if (HostUsesChaosRounds || !AptoFuga(peer) || now < peer.ProximaAcaoFugaPrisao ||
                (uint)msg.index > CancelarFugaCoop) return true;
            peer.ProximaAcaoFugaPrisao = now + .28f;
            AvancarFugaPrisao(now);
            var f = fugaEmCurso;
            if (msg.index == PedirFugaCoop)
            {
                if (msg.amount != 0 || now >= peer.HeldUntil || !Near(peer.Pose.pos, Holding, 1.4f)) return true;
                if (f != null)
                {
                    if (f.Preso != peer) SetNotice(peer, AvisoFugaOcupada);
                    return true;
                }
                proximaRodadaFuga = proximaRodadaFuga == int.MaxValue ? 1 : proximaRodadaFuga + 1;
                fugaEmCurso = new FugaEmCurso { Preso = peer, Rodada = proximaRodadaFuga, Etapa = FugaCoopConvite,
                    PenaOriginal = peer.HeldUntil, Prazo = now + 44f };
                // A extensão é somente por opção do preso. Cancelar/abandonar repõe a pena original.
                peer.HeldUntil = fugaEmCurso.Prazo;
                return true;
            }
            if (f == null || f.Rodada != msg.amount) return true;
            if (msg.index == CancelarFugaCoop)
            {
                if (f.Etapa == FugaCoopConvite && f.Preso == peer)
                    FecharFugaPrisao(sucesso: false, avisar: true);
                return true;
            }
            if (msg.index == AjudarFugaCoop)
            {
                if (f.Etapa != FugaCoopConvite || now < peer.HeldUntil || now < peer.DoorUntil ||
                    !MesmoGrupoFuga(f.Preso, peer) || !Near(peer.Pose.pos, TerminalParceiroFuga, 2.1f)) return true;
                f.Parceiro = peer;
                f.Etapa = FugaCoopReles;
                f.Prazo = now + 12f;
                f.Preso.HeldUntil = f.Prazo;
                return true;
            }
            if (f.Etapa != FugaCoopReles) return true;
            if (peer == f.Preso && now < peer.HeldUntil && Near(peer.Pose.pos, Holding, 1.4f))
                f.PresoConfirmou = true;
            else if (peer == f.Parceiro && now >= peer.HeldUntil && now >= peer.DoorUntil &&
                Near(peer.Pose.pos, TerminalParceiroFuga, 2.1f))
                f.ParceiroConfirmou = true;
            if (!f.PresoConfirmou || !f.ParceiroConfirmou) return true;
            // A porta já fica aberta para a sala. O host retira só o bloqueio
            // individual; não teleporta, não mexe no inventário e não paga.
            f.Preso.HeldUntil = now;
            f.Preso.Pose.held = 0;
            f.Preso.ArrestAfter = Mathf.Max(f.Preso.ArrestAfter, now + 6f);
            f.Etapa = FugaCoopSaida;
            f.Prazo = now + 40f;
            SetNotice(f.Preso, AvisoFugaLiberada);
            SetNotice(f.Parceiro, AvisoFugaLiberada);
            return true;
        }

        private void AvancarFugaPrisao(float now)
        {
            var f = fugaEmCurso;
            if (f == null) return;
            bool aPe = f.Etapa != FugaCoopSaida;
            if (HostUsesChaosRounds || now >= f.Prazo || !AptoFuga(f.Preso, aPe) ||
                f.Etapa == FugaCoopSaida && now < f.Preso.HeldUntil ||
                f.Parceiro != null && (!AptoFuga(f.Parceiro, aPe) || now < f.Parceiro.HeldUntil ||
                    !MesmoGrupoFuga(f.Preso, f.Parceiro)) ||
                f.Etapa == FugaCoopReles && !Near(f.Parceiro.Pose.pos, TerminalParceiroFuga, 3.2f))
            {
                FecharFugaPrisao(sucesso: false, avisar: true);
                return;
            }
            if (f.Etapa != FugaCoopSaida) return;
            if (!Near(f.Preso.Pose.pos, EncontroFugaCoop, 3.4f) ||
                !Near(f.Parceiro.Pose.pos, EncontroFugaCoop, 3.4f))
            {
                f.JuntosDesde = -1f;
                return;
            }
            if (f.JuntosDesde < 0f) f.JuntosDesde = now;
            if (now - f.JuntosDesde >= .65f) FecharFugaPrisao(sucesso: true, avisar: true);
        }

        private void FecharFugaPrisao(bool sucesso, bool avisar)
        {
            var f = fugaEmCurso;
            if (f == null) return;
            fugaEmCurso = null;
            if (f.Etapa != FugaCoopSaida) f.Preso.HeldUntil = f.PenaOriginal;
            if (!avisar) return;
            SetNotice(f.Preso, sucesso ? AvisoFugaConcluida : AvisoFugaDispensada);
            if (f.Parceiro != null) SetNotice(f.Parceiro, sucesso ? AvisoFugaConcluida : AvisoFugaDispensada);
        }

        private VistaFugaCoop VistaFugaPrisao(Peer peer, float now)
        {
            var f = fugaEmCurso;
            if (f == null || !AptoFuga(peer, f.Etapa == FugaCoopReles)) return null;
            bool preso = peer == f.Preso;
            if (!preso && peer != f.Parceiro &&
                (f.Etapa != FugaCoopConvite || now < peer.HeldUntil || !MesmoGrupoFuga(f.Preso, peer))) return null;
            var vista = peer.VistaDaPrisao ??= new VistaFugaCoop();
            vista.rodada = f.Rodada;
            vista.etapa = f.Etapa;
            vista.preso = preso;
            vista.segundos = Mathf.Clamp(Mathf.CeilToInt(f.Prazo - now), 0, 44);
            vista.confirmou = f.Etapa == FugaCoopReles && (preso ? f.PresoConfirmou : f.ParceiroConfirmou);
            return vista;
        }

        private static bool FugaRecebivel(VistaFugaCoop f) => f == null ||
            f.rodada > 0 && f.etapa is >= FugaCoopConvite and <= FugaCoopSaida && f.segundos is >= 0 and <= 44;

        private static string AvisoDaFuga(int code) => code switch
        {
            AvisoFugaDispensada => L("Jailbreak attempt ended. No extra detention.", "Tentativa de fuga encerrada, sem detenção extra."),
            AvisoFugaConcluida => L("Jailbreak complete. Both players reached the meeting point.", "Fuga concluída. A dupla chegou ao ponto de encontro."),
            AvisoFugaLiberada => L("Lock released. Meet outside the yard.", "Trava liberada. Encontrem-se fora do pátio."),
            _ => L("Another team is using the detention relay.", "Outra dupla já está usando o relé da prisão.")
        };
    }

    public sealed partial class HarborRun
    {
        private Vector3? DestinoFugaDaSala
        {
            get
            {
                if (session?.Online != true || session.UsesChaosRounds || session.FugaPrisao is not { } f)
                    return null;
                return f.etapa == CostaSession.FugaCoopSaida ? CostaSession.EncontroFugaCoop :
                    f.preso ? (Vector3?)null : CostaSession.TerminalParceiroFuga;
            }
        }

        private string ObjetivoFugaDaSala()
        {
            if (session?.Online != true || session.UsesChaosRounds || session.FugaPrisao is not { } f) return "";
            return f.etapa switch
            {
                CostaSession.FugaCoopConvite => f.preso ?
                    L($"Jailbreak · Waiting for a partner ({f.segundos}s)", $"Fuga · Aguardando parceiro ({f.segundos}s)") :
                    L($"Jailbreak · Reach the yard relay ({f.segundos}s)", $"Fuga · Vá ao relé do pátio ({f.segundos}s)"),
                CostaSession.FugaCoopReles => f.confirmou ?
                    L($"Jailbreak · Other player’s turn ({f.segundos}s)", $"Fuga · Falta o outro jogador ({f.segundos}s)") :
                    L($"Jailbreak · Sync your relay ({f.segundos}s)", $"Fuga · Sincronize seu relé ({f.segundos}s)"),
                _ => L($"Jailbreak · Meet outside ({f.segundos}s)", $"Fuga · Encontrem-se fora ({f.segundos}s)")
            };
        }

        private int ComandoFugaDaSala()
        {
            if (session?.Online != true || session.UsesChaosRounds || session.Local?.police != false)
                return -1;
            var f = session.FugaPrisao;
            if (f == null) return session.PodePedirFugaPrisao ? CostaSession.PedirFugaCoop : -1;
            bool pertoDoRele = car == null && CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha && !Mergulhando &&
                (player.transform.position - CostaSession.TerminalParceiroFuga).sqrMagnitude <= 2.1f * 2.1f;
            if (f.etapa == CostaSession.FugaCoopConvite)
                return f.preso ? CostaSession.CancelarFugaCoop : pertoDoRele ? CostaSession.AjudarFugaCoop : -1;
            if (f.etapa == CostaSession.FugaCoopReles && !f.confirmou && (f.preso || pertoDoRele))
                return CostaSession.ConfirmarFugaCoop;
            return -1;
        }

        private string DicaFugaDaSala(string usar) => ComandoFugaDaSala() switch
        {
            CostaSession.PedirFugaCoop => L($"{usar} Request jailbreak help", $"{usar} Pedir ajuda pra fugir"),
            CostaSession.AjudarFugaCoop => L($"{usar} Help with the jailbreak", $"{usar} Ajudar na fuga"),
            CostaSession.ConfirmarFugaCoop => L($"{usar} Sync relay", $"{usar} Sincronizar relé"),
            CostaSession.CancelarFugaCoop => L($"{usar} Cancel and serve time", $"{usar} Cancelar e cumprir a pena"),
            _ => ""
        };

        private bool InteragirFugaDaSala()
        {
            int acao = ComandoFugaDaSala();
            if (acao < 0 || !Pressed(interact, CostaTouch.Control.Use)) return false;
            session.AcaoFugaPrisao(acao);
            return true;
        }
    }
}
