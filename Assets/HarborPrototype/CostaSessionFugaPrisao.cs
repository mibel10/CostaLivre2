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

        internal const int FugaSoloCela = 1, FugaSoloPatio = 2, FugaSoloSaida = 3;
        internal const int IniciarFugaSolo = 0, SinalSoloUsar = 1, SinalSoloPular = 2, CancelarFugaSolo = 3;
        private const int AvisoFugaSoloGanha = 1064, AvisoFugaSoloCela = 1065, AvisoFugaSoloPatio = 1066;

        [Serializable]
        internal sealed class VistaFugaSolo
        {
            public int rodada, etapa, segundos, passo, sinal, entrada;
        }

        internal sealed class FugaSoloEmCurso
        {
            internal int Rodada, Etapa, Passo, Entrada;
            internal float PenaOriginal, Prazo;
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
        internal bool SalaTemFugaSolo { get; private set; }
        internal VistaFugaSolo FugaSolo { get; private set; }

        private int NovaRodadaFuga() =>
            proximaRodadaFuga = proximaRodadaFuga == int.MaxValue ? 1 : proximaRodadaFuga + 1;

        internal void AcaoFugaSolo(int acao)
        {
            if (!Online || !SalaTemFugaSolo || UsesChaosRounds || (uint)acao > CancelarFugaSolo) return;
            Send(new Frame { type = "fuga_solo", index = acao, amount = FugaSolo?.rodada ?? 0, option = FugaSolo?.entrada ?? 0 });
        }

        // Três símbolos virtuais, sempre com os dois comandos. Sem janela de precisão afetada pelo ping.
        private static int SinalFugaSolo(FugaSoloEmCurso f) =>
            (f.Passo == f.Rodada % 3) == ((f.Rodada & 1) == 0) ? SinalSoloUsar : SinalSoloPular;

        private bool ReceberFugaSolo(Peer peer, Frame msg, float now)
        {
            if (msg.type != "fuga_solo") return false;
            if (HostUsesChaosRounds || !AptoFuga(peer) || (uint)msg.index > CancelarFugaSolo) return true;
            AvancarFugaSolo(peer, now);
            var f = peer.FugaSolo;
            if (msg.index == CancelarFugaSolo)
            {
                if (f is { Etapa: FugaSoloCela } && f.Rodada == msg.amount) FecharFugaSolo(peer, now, avisar: true);
                return true;
            }
            // Cada entrada do painel tem seu próprio número. Não descarte o primeiro toque
            // correto que chega logo após o painel aparecer, nem reaproveite uma entrada antiga.
            bool sinalVigente = f is { Etapa: FugaSoloCela } && f.Rodada == msg.amount &&
                f.Entrada == msg.option && msg.index is SinalSoloUsar or SinalSoloPular;
            if ((now < peer.ProximaAcaoFugaPrisao && !sinalVigente) || now < peer.DoorUntil) return true;
            peer.ProximaAcaoFugaPrisao = now + .20f;
            if (msg.index == IniciarFugaSolo)
            {
                if (f != null || msg.amount != 0 || now >= peer.HeldUntil || !Near(peer.Pose.pos, Holding, 1.4f) ||
                    fugaEmCurso is { } coop && (coop.Preso == peer || coop.Parceiro == peer)) return true;
                peer.FugaSolo = new FugaSoloEmCurso { Rodada = NovaRodadaFuga(), Etapa = FugaSoloCela,
                    PenaOriginal = peer.HeldUntil, Prazo = now + 24f };
                peer.HeldUntil = peer.FugaSolo.Prazo;
                return true;
            }
            if (f == null || f.Rodada != msg.amount || f.Entrada != msg.option) return true;
            if (f.Etapa == FugaSoloCela && Near(peer.Pose.pos, Holding, 1.4f))
            {
                f.Entrada++;
                f.Passo = msg.index == SinalFugaSolo(f) ? f.Passo + 1 : 0;
                if (f.Passo < 3) return true;
                peer.HeldUntil = now;
                peer.Pose.held = 0;
                peer.ArrestAfter = Mathf.Max(peer.ArrestAfter, now + 6f);
                f.Etapa = FugaSoloPatio;
                f.Prazo = now + 36f;
                SetNotice(peer, AvisoFugaSoloCela);
            }
            else if (f.Etapa == FugaSoloPatio && msg.index == SinalSoloUsar &&
                Near(peer.Pose.pos, TerminalParceiroFuga, 2.1f))
            {
                f.Entrada++;
                f.Etapa = FugaSoloSaida;
                f.Prazo = now + 22f;
                SetNotice(peer, AvisoFugaSoloPatio);
            }
            return true;
        }

        private void AvancarFugaSolo(Peer peer, float now)
        {
            var f = peer.FugaSolo;
            if (f == null) return;
            bool naCela = f.Etapa == FugaSoloCela;
            if (HostUsesChaosRounds || now >= f.Prazo || !AptoFuga(peer) ||
                (naCela ? peer.HeldUntil != f.Prazo || !Near(peer.Pose.pos, Holding, 1.4f) : now < peer.HeldUntil))
            {
                FecharFugaSolo(peer, now, avisar: true);
                return;
            }
            if (f.Etapa == FugaSoloSaida && Near(peer.Pose.pos, EncontroFugaCoop, 3.4f))
            {
                peer.FugaSolo = null;
                SetNotice(peer, AvisoFugaSoloGanha);
            }
        }

        private static void FecharFugaSolo(Peer peer, float now, bool avisar = false)
        {
            var f = peer.FugaSolo;
            if (f == null) return;
            peer.FugaSolo = null;
            if (f.Etapa == FugaSoloCela && peer.HeldUntil == f.Prazo)
            {
                peer.HeldUntil = f.PenaOriginal;
                if (now >= f.PenaOriginal) peer.ArrestAfter = Mathf.Max(peer.ArrestAfter, now + 6f);
            }
            if (avisar) SetNotice(peer, AvisoFugaDispensada);
        }

        private static VistaFugaSolo VistaSoloPrisao(Peer peer, float now)
        {
            if (peer.FugaSolo is not { } f) return null;
            var vista = peer.VistaSolo ??= new VistaFugaSolo();
            vista.rodada = f.Rodada;
            vista.etapa = f.Etapa;
            vista.segundos = Mathf.Clamp(Mathf.CeilToInt(f.Prazo - now), 0, 36);
            vista.passo = f.Passo;
            vista.sinal = f.Etapa == FugaSoloCela ? SinalFugaSolo(f) : 0;
            vista.entrada = f.Entrada;
            return vista;
        }

        private static bool SoloRecebivel(VistaFugaSolo f) => f == null || f.rodada > 0 && f.segundos is >= 0 and <= 36 &&
            f.entrada >= 0 && (f.etapa == FugaSoloCela
                ? f.passo is >= 0 and < 3 && (f.sinal is SinalSoloUsar or SinalSoloPular)
                : (f.etapa is FugaSoloPatio or FugaSoloSaida) && f.passo == 3 && f.sinal == 0);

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

        private static bool PodeCancelarFuga(FugaEmCurso f, Peer peer) =>
            (f.Etapa is FugaCoopConvite or FugaCoopReles && f.Preso == peer) ||
            (f.Etapa == FugaCoopReles && f.Parceiro == peer);

        private bool ReceberFugaPrisao(Peer peer, Frame msg, float now)
        {
            if (msg.type != "fuga_prisao") return false;
            // A dupla pode desistir antes da abertura. O pedido pertence
            // à rodada atual e não espera o cooldown de aceitar/confirmar.
            bool cancelaAgora = msg.index == CancelarFugaCoop && fugaEmCurso is { } ativa &&
                ativa.Rodada == msg.amount && PodeCancelarFuga(ativa, peer);
            if (HostUsesChaosRounds || peer.FugaSolo != null || !AptoFuga(peer) || (now < peer.ProximaAcaoFugaPrisao && !cancelaAgora) ||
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
                fugaEmCurso = new FugaEmCurso { Preso = peer, Rodada = NovaRodadaFuga(), Etapa = FugaCoopConvite,
                    PenaOriginal = peer.HeldUntil, Prazo = now + 44f };
                // A extensão é somente por opção do preso. Cancelar/abandonar repõe a pena original.
                peer.HeldUntil = fugaEmCurso.Prazo;
                return true;
            }
            if (f == null || f.Rodada != msg.amount) return true;
            if (msg.index == CancelarFugaCoop)
            {
                if (PodeCancelarFuga(f, peer))
                    FecharFugaPrisao(sucesso: false, avisar: true);
                return true;
            }
            if (msg.index == AjudarFugaCoop)
            {
                if (f.Etapa != FugaCoopConvite || now < peer.HeldUntil || now < peer.DoorUntil ||
                    !MesmoGrupoFuga(f.Preso, peer) || peer.Bag.Count > 0 || peer.Pose.wantedLevel > 0 ||
                    !Near(peer.Pose.pos, TerminalParceiroFuga, 2.1f)) return true;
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
            // Ocorrência do jogo, com as mesmas regras de alerta, busca e
            // perda de procura usadas no resto da sala. Não empilha estrelas.
            if (f.Preso.Pose.wantedLevel == 0) RaiseHeat(f.Preso, now, combat: false);
            if (f.Parceiro.Pose.wantedLevel == 0) RaiseHeat(f.Parceiro, now, combat: false);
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
                (aPe ? f.Preso.HeldUntil != f.Prazo || !Near(f.Preso.Pose.pos, Holding, 1.4f)
                    : now < f.Preso.HeldUntil) ||
                f.Parceiro != null && (!AptoFuga(f.Parceiro, aPe) || now < f.Parceiro.HeldUntil ||
                    !MesmoGrupoFuga(f.Preso, f.Parceiro)) ||
                f.Etapa == FugaCoopReles && (f.Parceiro.Bag.Count > 0 || f.Parceiro.Pose.wantedLevel > 0 ||
                    !Near(f.Parceiro.Pose.pos, TerminalParceiroFuga, 3.2f)))
            {
                FecharFugaPrisao(sucesso: false, avisar: true);
                return;
            }
            if (f.Etapa != FugaCoopSaida) return;
            // A saída autoritativa exige que a dupla fique junta e livre de
            // procura durante toda a janela. Reaparecer na busca zera só a janela.
            if (AindaProcuradosNaFuga(f) || !Near(f.Preso.Pose.pos, EncontroFugaCoop, 3.4f) ||
                !Near(f.Parceiro.Pose.pos, EncontroFugaCoop, 3.4f))
            {
                f.JuntosDesde = -1f;
                return;
            }
            if (f.JuntosDesde < 0f) f.JuntosDesde = now;
            if (now - f.JuntosDesde >= .65f) FecharFugaPrisao(sucesso: true, avisar: true);
        }

        private static bool AindaProcuradosNaFuga(FugaEmCurso fuga) =>
            fuga.Preso.Pose.wantedLevel > 0 || fuga.Parceiro.Pose.wantedLevel > 0;

        private void FecharFugaPrisao(bool sucesso, bool avisar)
        {
            var f = fugaEmCurso;
            if (f == null) return;
            fugaEmCurso = null;
            if (f.Etapa != FugaCoopSaida && f.Preso.HeldUntil == f.Prazo)
            {
                f.Preso.HeldUntil = f.PenaOriginal;
                // Se o convite durou mais que a pena, a proteção inicial pode ter acabado
                // ainda na cela. Conservar a mesma janela mínima de saída da dupla.
                if (avisar && Time.realtimeSinceStartup >= f.PenaOriginal)
                    f.Preso.ArrestAfter = Mathf.Max(f.Preso.ArrestAfter, Time.realtimeSinceStartup + 6f);
            }
            if (!avisar) return;
            SetNotice(f.Preso, sucesso ? AvisoFugaConcluida : AvisoFugaDispensada);
            if (f.Parceiro != null) SetNotice(f.Parceiro, sucesso ? AvisoFugaConcluida : AvisoFugaDispensada);
        }

        private VistaFugaCoop VistaFugaPrisao(Peer peer, float now)
        {
            var f = fugaEmCurso;
            if (f == null || peer.FugaSolo != null || !AptoFuga(peer, f.Etapa == FugaCoopReles)) return null;
            bool preso = peer == f.Preso;
            if (!preso && peer != f.Parceiro &&
                (f.Etapa != FugaCoopConvite || now < peer.HeldUntil || !MesmoGrupoFuga(f.Preso, peer))) return null;
            var vista = peer.VistaDaPrisao ??= new VistaFugaCoop();
            vista.rodada = f.Rodada;
            vista.etapa = f.Etapa;
            vista.preso = preso;
            vista.segundos = Mathf.Clamp(Mathf.CeilToInt(f.Prazo - now), 0, 44);
            // Neste estágio a flag existente é o bloqueio do encontro;
            // clientes anteriores só a consultavam em FugaCoopReles.
            vista.confirmou = f.Etapa == FugaCoopSaida ? AindaProcuradosNaFuga(f) :
                f.Etapa == FugaCoopReles && (preso ? f.PresoConfirmou : f.ParceiroConfirmou);
            return vista;
        }

        private static bool FugaRecebivel(VistaFugaCoop f) => f == null ||
            f.rodada > 0 && f.etapa is >= FugaCoopConvite and <= FugaCoopSaida && f.segundos is >= 0 and <= 44;

        private static string AvisoDaFuga(int code) => code switch
        {
            AvisoFugaDispensada => L("Jailbreak attempt ended. No extra detention.", "Tentativa de fuga encerrada, sem detenção extra."),
            AvisoFugaConcluida => L("Jailbreak complete. Both players reached the meeting point.", "Fuga concluída. A dupla chegou ao ponto de encontro."),
            AvisoFugaLiberada => L("Lock released. Lose the patrol, then meet outside.", "Trava liberada. Despistem a patrulha e encontrem-se fora."),
            AvisoFugaSoloGanha => L("Solo jailbreak complete.", "Fuga solo concluída."),
            AvisoFugaSoloCela => L("Cell open. Head to the yard relay.", "Cela liberada. Vá até o relé do pátio."),
            AvisoFugaSoloPatio => L("Relay active. Reach the exit on foot.", "Relé ativo. Vá a pé até a saída."),
            _ => L("Another team is using the detention relay.", "Outra dupla já está usando o relé da prisão.")
        };
    }

    public sealed partial class HarborRun
    {
        private Vector3? DestinoFugaDaSala
        {
            get
            {
                if (session?.Online != true || session.UsesChaosRounds) return null;
                if (session.FugaSolo is { } solo)
                    return solo.etapa == CostaSession.FugaSoloPatio ? CostaSession.TerminalParceiroFuga :
                        solo.etapa == CostaSession.FugaSoloSaida ? CostaSession.EncontroFugaCoop : (Vector3?)null;
                if (session.FugaPrisao is not { } f) return null;
                return f.etapa == CostaSession.FugaCoopSaida ? CostaSession.EncontroFugaCoop :
                    f.preso ? (Vector3?)null : CostaSession.TerminalParceiroFuga;
            }
        }

        private string ObjetivoFugaDaSala()
        {
            if (session?.Online != true || session.UsesChaosRounds) return "";
            if (session.FugaSolo is { } solo) return solo.etapa switch
            {
                CostaSession.FugaSoloCela => L($"Solo jailbreak · Panel {solo.passo}/3 ({solo.segundos}s)", $"Fuga solo · Painel {solo.passo}/3 ({solo.segundos}s)"),
                CostaSession.FugaSoloPatio => L($"Solo jailbreak · Yard relay ({solo.segundos}s)", $"Fuga solo · Relé do pátio ({solo.segundos}s)"),
                _ => L($"Solo jailbreak · Reach the exit ({solo.segundos}s)", $"Fuga solo · Vá à saída ({solo.segundos}s)")
            };
            if (session.FugaPrisao is not { } f) return "";
            return f.etapa switch
            {
                CostaSession.FugaCoopConvite => f.preso ?
                    L($"Jailbreak · Waiting for a partner ({f.segundos}s)", $"Fuga · Aguardando parceiro ({f.segundos}s)") :
                    L($"Jailbreak · Reach the yard relay ({f.segundos}s)", $"Fuga · Vá ao relé do pátio ({f.segundos}s)"),
                CostaSession.FugaCoopReles => f.confirmou ?
                    L($"Jailbreak · Other player’s turn ({f.segundos}s)", $"Fuga · Falta o outro jogador ({f.segundos}s)") :
                    L($"Jailbreak · Sync your relay ({f.segundos}s)", $"Fuga · Sincronize seu relé ({f.segundos}s)"),
                _ => f.confirmou
                    ? session.Local.wantedLevel > 0
                        ? L($"Jailbreak · Lose the patrol ({f.segundos}s)", $"Fuga · Despiste a patrulha ({f.segundos}s)")
                        : L($"Jailbreak · Partner still wanted ({f.segundos}s)", $"Fuga · Parceiro ainda procurado ({f.segundos}s)")
                    : L($"Jailbreak · Meet outside ({f.segundos}s)", $"Fuga · Encontrem-se fora ({f.segundos}s)")
            };
        }

        private int ComandoFugaDaSala()
        {
            if (session?.Online != true || session.UsesChaosRounds || session.Local?.police != false)
                return -1;
            var f = session.FugaPrisao;
            if (f == null) return session.PodePedirFugaPrisao ? CostaSession.PedirFugaCoop : -1;
            bool pertoDoRele = PertoReleFuga();
            if (f.etapa == CostaSession.FugaCoopConvite)
                return f.preso ? CostaSession.CancelarFugaCoop :
                    pertoDoRele && session.Local.wantedLevel == 0 && session.Bag.Count == 0 ? CostaSession.AjudarFugaCoop : -1;
            if (f.etapa == CostaSession.FugaCoopReles && !f.confirmou && (f.preso || pertoDoRele))
                return CostaSession.ConfirmarFugaCoop;
            return -1;
        }

        private bool PertoReleFuga() => car == null && CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha && !Mergulhando &&
            (player.transform.position - CostaSession.TerminalParceiroFuga).sqrMagnitude <= 2.1f * 2.1f;

        private string DicaFugaDaSala(string usar)
        {
            string pular = NomeDoAtalho(1, "Jump", "Pular");
            if (session.FugaSolo is { } solo)
            {
                if (solo.etapa == CostaSession.FugaSoloCela)
                {
                    string sinal = solo.sinal == CostaSession.SinalSoloUsar ? usar : pular;
                    string cancelar = NomeDoAtalho(2, "Roll", "Rolar");
                    return L($"{sinal} Match signal · {cancelar} Cancel", $"{sinal} Confirmar sinal · {cancelar} Cancelar");
                }
                return solo.etapa == CostaSession.FugaSoloPatio && PertoReleFuga()
                    ? L($"{usar} Activate relay", $"{usar} Ativar relé") : "";
            }
            if (session.FugaPrisao is { etapa: CostaSession.FugaCoopReles } reles)
            {
                string cancelar = NomeDoAtalho(2, "Roll", "Rolar");
                string sair = L($"{cancelar} Cancel attempt", $"{cancelar} Cancelar tentativa");
                return reles.confirmou || ComandoFugaDaSala() != CostaSession.ConfirmarFugaCoop ? sair :
                    L($"{usar} Sync relay · ", $"{usar} Sincronizar relé · ") + sair;
            }
            if (session.FugaPrisao is { etapa: CostaSession.FugaCoopConvite, preso: false } &&
                PertoReleFuga() && (session.Local.wantedLevel > 0 || session.Bag.Count > 0))
                return L("Lose the wanted level and leave the loot before joining.",
                    "Fique sem nível de procurado e deixe o saque antes de ajudar.");
            return ComandoFugaDaSala() switch
            {
                CostaSession.PedirFugaCoop => session.SalaTemFugaSolo
                    ? L($"{pular} Escape solo · {usar} Call help", $"{pular} Fugir solo · {usar} Chamar ajuda")
                    : L($"{usar} Request jailbreak help", $"{usar} Pedir ajuda pra fugir"),
                CostaSession.AjudarFugaCoop => L($"{usar} Help and face a pursuit", $"{usar} Ajudar e encarar uma perseguição"),
                CostaSession.ConfirmarFugaCoop => L($"{usar} Sync relay", $"{usar} Sincronizar relé"),
                CostaSession.CancelarFugaCoop => L($"{usar} Cancel and serve time", $"{usar} Cancelar e cumprir a pena"),
                _ => ""
            };
        }

        private bool InteragirFugaDaSala()
        {
            if (session.FugaSolo is { } solo)
            {
                if (solo.etapa == CostaSession.FugaSoloCela)
                {
                    if (Pressed(roll, CostaTouch.Control.Roll)) session.AcaoFugaSolo(CostaSession.CancelarFugaSolo);
                    else if (Pressed(interact, CostaTouch.Control.Use)) session.AcaoFugaSolo(CostaSession.SinalSoloUsar);
                    else if (Pressed(jump, CostaTouch.Control.Jump)) session.AcaoFugaSolo(CostaSession.SinalSoloPular);
                    return true;
                }
                if (solo.etapa == CostaSession.FugaSoloPatio && PertoReleFuga() && Pressed(interact, CostaTouch.Control.Use))
                {
                    session.AcaoFugaSolo(CostaSession.SinalSoloUsar);
                    return true;
                }
                return false;
            }
            if (session.SalaTemFugaSolo && session.PodePedirFugaPrisao && session.FugaPrisao == null &&
                Pressed(jump, CostaTouch.Control.Jump))
            {
                session.AcaoFugaSolo(CostaSession.IniciarFugaSolo);
                return true;
            }
            if (session.FugaPrisao is { etapa: CostaSession.FugaCoopReles } &&
                Pressed(roll, CostaTouch.Control.Roll))
            {
                session.AcaoFugaPrisao(CostaSession.CancelarFugaCoop);
                return true;
            }
            int acao = ComandoFugaDaSala();
            if (acao < 0 || !Pressed(interact, CostaTouch.Control.Use)) return false;
            session.AcaoFugaPrisao(acao);
            return true;
        }
    }
}
