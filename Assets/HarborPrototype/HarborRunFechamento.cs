using UnityEngine;
using static CostaLivre.CostaText;
using PaginaDiario = CostaLivre.CostaInterfaceNativa.PaginaDiario;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private string capituloDaRetomada;
        private CostaCheckpoint marcoDaRetomada;
        private int etapaNaConfirmacao;
        private bool falhouRetomada;
        private bool SemRiscoParaRevisitar => IsSinglePlayer && worldReady && secondPlayer == null &&
            !CenaLocalIsolada && suspendedCampaign == null && !photoActive && cinematics?.Active != true &&
            !deathScreen.BlocksGameplay && !FalhaDaCampanhaAtiva && prisao?.Ativa != true &&
            !harborJob && !jobs.InProgress && !FreteAtivo && sideJobs?.Active != true &&
            !UsandoPlanoSolo && !EstouNaLancha && !Mergulhando && CurrentSeat < 0 && CurrentLift < 0 &&
            grounded && !vehicleMotion.Active && !Sliding && !ParkourActive && rollClock <= 0 &&
            !encounter.Active && wantedLevel == 0 && !pursuit && Application.isFocused;

        private void AbrirConfirmacaoDaRetomada(CostaCampaign.Node no)
        {
            falhouRetomada = false;
            capituloDaRetomada = no.id;
            marcoDaRetomada = jobs.Account.checkpoint;
            etapaNaConfirmacao = CostaCampaignExecution.EtapaDoMarco(no, marcoDaRetomada?.execution);
            diario.Abrir(PaginaDiario.Retomada);
        }

        private void DesenharConfirmacaoDaRetomada(CostaCampaign.Node no)
        {
            if (menu.GaragemBotao(new Rect(18, 55, 164, 35), L("Cancel", "Cancelar"), 0xCA0710))
            {
                VoltarPaginaDoDiario();
                return;
            }

            bool mesmoMarco = capituloDaRetomada == no.id && marcoDaRetomada != null &&
                ReferenceEquals(marcoDaRetomada, jobs.Account.checkpoint);
            bool valido = mesmoMarco && etapaNaConfirmacao >= 0 && marcoDaRetomada.Valid(no.id);
            menu.GaragemCartao(new Rect(18, 102, 576, 220), painelPrincipal: true);
            menu.GaragemTexto(new Rect(30, 113, 550, 36), L("Return to your saved checkpoint", "Voltar ao checkpoint salvo"), destaque: true);
            GUI.Label(new Rect(30, 154, 550, 48), no.Title, campaignProse);
            string marco = L("Checkpoint unavailable. Return to the journal.", "Checkpoint indisponível. Volte ao diário.");
            if (valido)
            {
                int total = no.stages?.Length ?? 0;
                marco = total == 0 ? L("Saved position", "Posição salva")
                    : L($"{etapaNaConfirmacao}/{total} stages saved", $"{etapaNaConfirmacao}/{total} etapas salvas");
            }
            GUI.Label(new Rect(30, 205, 550, 38), marco, campaignProse);
            GUI.Label(new Rect(30, 243, 550, 70), L("Unsaved stage progress will be lost. This will not erase the save file.",
                "O progresso depois desse checkpoint será descartado. O arquivo do save não será apagado."), campaignProse);

            bool ocupada = jobs.Ledger.GravacaoOcupada;
            bool seguro = SemRiscoParaRevisitar && (car == null || Mathf.Abs(car.Speed) <= .8f);
            string aviso = ocupada ? L("Wait for the current save.", "Aguarde a gravação atual.")
                : !seguro ? L("Stop in a safe place before reloading.", "Pare em um local seguro antes de recarregar.")
                : valido && falhouRetomada ? L("Could not reload the checkpoint. Your progress was kept.",
                    "Não foi possível voltar ao checkpoint. Seu progresso foi mantido.") : null;
            if (aviso != null) GUI.Label(new Rect(18, 328, 576, 50), aviso, campaignProse);
            bool antes = GUI.enabled;
            GUI.enabled = antes && valido && !ocupada && seguro;
            bool confirmar = menu.GaragemBotao(new Rect(18, 383, 576, 43),
                L("Confirm checkpoint reload", "Confirmar retorno ao checkpoint"), 0xCA0711, destaque: true, centralizar: true);
            GUI.enabled = antes;
            if (!confirmar) return;
            falhouRetomada = !RestoreCheckpoint();
            if (!falhouRetomada) CloseOverlay();
        }

        private void DesenharDesfechoRegistrado(CostaCampaign.Node final, CostaCampaign.Progress progresso)
        {
            if (final == null || menu.GaragemBotao(new Rect(18, 55, 164, 35),
                L("Back to journal", "Voltar ao diário"), 0xCA0720))
            {
                VoltarPaginaDoDiario();
                return;
            }
            menu.GaragemCartao(new Rect(18, 102, 576, 240), painelPrincipal: true);
            menu.GaragemTexto(new Rect(30, 112, 550, 43), L("YOUR ENDING · ", "SEU FINAL · ") + final.Title, destaque: true);
            GUI.Label(new Rect(30, 158, 550, 64), CostaCampaign.Dialogue(final, progresso), campaignProse);
            GUI.Label(new Rect(30, 225, 550, 64), CostaCampaignConsequences.ConsequenciaFinal(progresso), campaignProse);
            GUI.Label(new Rect(30, 294, 550, 46), CostaCampaignConsequences.Equipe(progresso), campaignProse);
            Rect areaDaDica = new(18, 350, 576, 42);
            if (!IsSinglePlayer)
            {
                GUI.Label(areaDaDica, L("Revisit this ending in solo play.", "Reveja este final no modo solo."), campaignProse);
                return;
            }
            bool seguro = SemRiscoParaRevisitar && car == null && groundVelocity.sqrMagnitude < .64f;
            string dica = seguro ? L("Watch without changing decisions or rewards.", "Assista de novo sem mudar decisões nem recompensas.")
                : car != null ? L("Leave the vehicle to watch.", "Saia do veículo para assistir.")
                : L("Stop in a safe place to watch.", "Pare em um local seguro para assistir.");
            GUI.Label(areaDaDica, dica, campaignProse);
            bool antes = GUI.enabled;
            GUI.enabled = antes && seguro;
            bool repetir = menu.GaragemBotao(new Rect(18, 399, 576, 30),
                L("Revisit ending", "Rever final"), 0xCA0721, destaque: true, centralizar: true);
            GUI.enabled = antes;
            if (!repetir) return;
            var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/" + final.id);
            string fala = CostaCampaign.Dialogue(final, progresso);
            CloseOverlay();
            if (cena?.lines is not { Length: > 0 })
            {
                transitions.Begin(final.Title, 4.5f, .15f, fala);
                if (cenaPendente?.id == final.id)
                    cenaPendente = null;
                return;
            }
            if (EncenaContato(cena, final.speaker, final.Title, fala,
                CostaCampaignConsequences.ConsequenciaFinal(progresso)) && cenaPendente?.id == final.id)
                cenaPendente = null;
        }
    }
}
