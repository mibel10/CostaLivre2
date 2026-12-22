using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // P1, mundo livre, sem atividade que possua câmera, relógio ou save.
        private bool Lazer22Livre => !inMenu && overlay == FieldOverlay.None && Lazer22ContextoValido;

        private bool Lazer22ContextoValido => worldReady && enteredRun && IsSinglePlayer &&
            !MissaoCriada23Ativa && !CorridaCriada23Ativa && !MareAltaLocalEmAndamento &&
            session != null && !session.Online && !session.Hosting && !session.Connecting &&
            CampanhaPrincipalPausada && !CenaLocalIsolada && !tutorialDaBalsaAtivo &&
            !deathScreen.BlocksGameplay &&
            secondPlayer == null && !pausedForFocus && !aplicativoSuspenso && CurrentSeat < 0 &&
            CurrentLift < 0 && !EstouNaLancha && !Mergulhando && !ParkourActive &&
            !vehicleMotion.Active && football == null && minigames?.BlocksWorld != true &&
            !TemProfissaoAtiva && !RachaEmCurso && !FreteAtivo && !chamado.Ativo &&
            !harborJob && !jobs.InProgress && state == RunState.FindCargo && !encounter.Active &&
            !CheckpointDaProva.HasValue && !CheckpointDaTemporada.HasValue;

        // Desafios que ocupam o personagem, o relógio ou a câmera não podem
        // começar sobre outro desafio. Atividades ambientais (fonte, luzes,
        // panorama) ficam fora: não possuem progresso competitivo.
        [System.Flags]
        private enum LazerAtividade
        {
            Nenhuma = 0, Circuito = 1, Mototaxi = 2, Bandeja = 4, Carrilhao = 8,
            Despacho = 16, Pipas = 32, Regata = 64, Peteca = 128, Boliche = 256,
            Ceu = 512, Copa = 1024, Travessia = 2048, Jet = 4096, Luneta = 8192, Freada = 16384, Canal = 32768
        }

        private LazerAtividade AtividadesDeLazerAtivas =>
            (circuitoDoMorro31.Ativo ? LazerAtividade.Circuito : 0) |
            (mototaxiDaMare.Ativo ? LazerAtividade.Mototaxi : 0) |
            (bandejaDoMorro.Ativa ? LazerAtividade.Bandeja : 0) |
            (carrilhaoDaBrisa.Ativo ? LazerAtividade.Carrilhao : 0) |
            (despachoDeCalado.Ativo ? LazerAtividade.Despacho : 0) |
            (pipasDasVelas.Ativa ? LazerAtividade.Pipas : 0) |
            (mostrandoRegata ? LazerAtividade.Regata : 0) |
            (petecaDosOficios.Ativa ? LazerAtividade.Peteca : 0) |
            (boliche22.Ativo ? LazerAtividade.Boliche : 0) |
            (ceu22.Ativo ? LazerAtividade.Ceu : 0) |
            (copaDaMare != null ? LazerAtividade.Copa : 0) |
            (travessiaGuiada.Ativa ? LazerAtividade.Travessia : 0) |
            (usandoJet ? LazerAtividade.Jet : 0) |
            (lunetaAtiva ? LazerAtividade.Luneta : 0) |
            (TreinoVeicularAtivo ? LazerAtividade.Freada : 0) |
            (treinoDoCanal.Ativo ? LazerAtividade.Canal : 0);

        private bool LazerExclusivoDisponivel(LazerAtividade proprio = LazerAtividade.Nenhuma) =>
            (AtividadesDeLazerAtivas & ~proprio) == LazerAtividade.Nenhuma;

        private CostaControlesHud.ConfirmacaoEncerrarLazer confirmacaoEncerrarLazer;
        private CostaLedger.Account contaDoCancelamentoLazer;
        private System.Action cancelarLazerNoMapa;
        private int quadroConfirmacaoLazer = -1;
        private const LazerAtividade CancelavelNoMapa = LazerAtividade.Circuito | LazerAtividade.Mototaxi |
            LazerAtividade.Bandeja | LazerAtividade.Carrilhao | LazerAtividade.Despacho |
            LazerAtividade.Pipas | LazerAtividade.Peteca | LazerAtividade.Freada;

        private LazerAtividade LazerCancelavelAgora
        {
            get
            {
                if (overlay != FieldOverlay.Map || !worldReady || !enteredRun || !IsSinglePlayer ||
                    !CampanhaPrincipalPausada || secondPlayer != null || inMenu || trocandoSlot ||
                    worldLoading || blockingWorldLoad || worldLoadFailed || pausedForFocus || aplicativoSuspenso ||
                    deathScreen.BlocksGameplay || jobs?.Account == null)
                    return LazerAtividade.Nenhuma;
                var ativo = AtividadesDeLazerAtivas;
                int bits = (int)ativo;
                return bits != 0 && (bits & (bits - 1)) == 0 && (ativo & CancelavelNoMapa) != 0
                    ? ativo : LazerAtividade.Nenhuma;
            }
        }

        private (System.Action acao, bool confirmar) ControleEncerrarLazer()
        {
            var ativo = LazerCancelavelAgora;
            if (ativo == LazerAtividade.Nenhuma)
            {
                LimparConfirmacaoDeLazer();
                return default;
            }
            return (cancelarLazerNoMapa ??= CancelarOuConfirmarLazer,
                ReferenceEquals(contaDoCancelamentoLazer, jobs.Account) &&
                confirmacaoEncerrarLazer.Pendente((int)ativo, CostaSlots.Atual, Time.unscaledTimeAsDouble));
        }

        private void LimparConfirmacaoDeLazer()
        {
            confirmacaoEncerrarLazer.Limpar();
            contaDoCancelamentoLazer = null;
            quadroConfirmacaoLazer = -1;
        }

        private void CancelarOuConfirmarLazer()
        {
            var ativo = LazerCancelavelAgora;
            if (ativo == LazerAtividade.Nenhuma) { LimparConfirmacaoDeLazer(); return; }
            if (!ReferenceEquals(contaDoCancelamentoLazer, jobs.Account)) LimparConfirmacaoDeLazer();
            contaDoCancelamentoLazer = jobs.Account;
            // Um segundo evento IMGUI no mesmo quadro não conta como outro toque.
            if (quadroConfirmacaoLazer == Time.frameCount) return;
            quadroConfirmacaoLazer = Time.frameCount;
            if (!confirmacaoEncerrarLazer.Pressionar((int)ativo, CostaSlots.Atual, Time.unscaledTimeAsDouble))
                return;
            LimparConfirmacaoDeLazer();
            switch (ativo)
            {
                case LazerAtividade.Circuito: circuitoDoMorro31.Cancelar(); cronometroDoMorro31.Cancelar(); break;
                case LazerAtividade.Mototaxi: EncerrarMototaxi(); break;
                case LazerAtividade.Bandeja: EncerrarBandeja(); break;
                case LazerAtividade.Carrilhao: EncerrarCarrilhao(); break;
                case LazerAtividade.Despacho: EncerrarDespacho(); break;
                case LazerAtividade.Pipas: EncerrarPipas(); break;
                case LazerAtividade.Peteca: EncerrarPeteca(); break;
                case LazerAtividade.Freada: EncerrarTreinoDeFreada(); break;
                default: return;
            }
            // Não toca saldo, recompensa, checkpoint ou GPS manual.
            CloseOverlay();
            ShowWorldNotice(L("Activity ended · Unclaimed progress discarded.", "Atividade encerrada · Progresso não recebido descartado."));
        }

        private readonly CostaBoliche22 boliche22 = new();
        private float escalaAntesDoBoliche22;

        private bool Boliche22Perto(Vector3 pos) => CostaJobs.Near(pos, CostaCity.EntradaBoliche22, 2.5f) &&
            Lazer22Livre && LazerExclusivoDisponivel() && !BecoAtivo && !EventoSantaLuzAtivo && car == null && grounded;

        private bool TentarBoliche22()
        {
            if (!Boliche22Perto(player.transform.position)) return false;
            escalaAntesDoBoliche22 = Time.timeScale;
            bool sobras = crouching;
            ClearFootInput();
            boliche22.Iniciar(followCamera, sobras);
            SetCursor(false);
            Time.timeScale = 0f;
            return true;
        }

        private bool AtualizarBoliche22()
        {
            if (!boliche22.Ativo) return false;
            if (!Lazer22Livre)
            {
                EncerrarBoliche22(capturar: false);
                return true;
            }
            boliche22.Atualizar();
            if (!boliche22.Ativo)
            {
                Time.timeScale = escalaAntesDoBoliche22;
                SetCursor(true);
            }
            return true;
        }

        private void EncerrarBoliche22(bool capturar = false)
        {
            if (!boliche22.Ativo) return;
            boliche22.Cancelar();
            Time.timeScale = escalaAntesDoBoliche22;
            if (capturar) SetCursor(true);
        }

        private string DicaBoliche22(Vector3 pos, string usar) => Boliche22Perto(pos)
            ? textoConducao.Acao(usar, crouching ? L("Spare practice", "Treino de sobras")
                : L("Coastal Bowling · Crouch for practice", "Boliche da Costa · Agache para treinar"))
            : "";
    }
}
