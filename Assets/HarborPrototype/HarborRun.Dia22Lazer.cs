using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        // P1, mundo livre, sem atividade que possua câmera, relógio ou save.
        private bool Lazer22Livre => !inMenu && overlay == FieldOverlay.None && Lazer22ContextoValido;

        private bool Lazer22ContextoValido => worldReady && enteredRun && IsSinglePlayer &&
            !MissaoCriada23Ativa && !CorridaCriada23Ativa &&
            session != null && !session.Online && !session.Hosting && !session.Connecting &&
            CampanhaPrincipalPausada && !CenaLocalIsolada && !tutorialDaBalsaAtivo &&
            !deathScreen.BlocksGameplay &&
            secondPlayer == null && !pausedForFocus && !aplicativoSuspenso && CurrentSeat < 0 &&
            CurrentLift < 0 && !EstouNaLancha && !Mergulhando && !ParkourActive &&
            !vehicleMotion.Active && football == null && minigames?.BlocksWorld != true &&
            !TemProfissaoAtiva && !RachaEmCurso && !FreteAtivo && !chamado.Ativo &&
            !harborJob && !jobs.InProgress && state == RunState.FindCargo && !encounter.Active &&
            !CheckpointDaProva.HasValue && !CheckpointDaTemporada.HasValue;

        private readonly CostaBoliche22 boliche22 = new();
        private float escalaAntesDoBoliche22;

        private bool Boliche22Perto(Vector3 pos) => CostaJobs.Near(pos, CostaCity.EntradaBoliche22, 2.5f) &&
            Lazer22Livre && !boliche22.Ativo && car == null && grounded;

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
