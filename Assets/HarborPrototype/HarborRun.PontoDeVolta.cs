using System;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;
using Volta = CostaLivre.CostaPontoDeVolta;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Vector3? pontoDeVolta;
        private CostaLedger.Account contaDoPontoDeVolta;
        private int slotDoPontoDeVolta;
        private float verAvisoDeVoltaAte;
        private string avisoDoPontoDeVolta;
        private NavMeshPath caminhoDoPontoDeVolta;
        private Action guardarPontoDeVolta, usarPontoDeVolta;

        private bool DonoDoPontoDeVolta => IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null &&
            !trocandoSlot && contaDoPontoDeVolta != null && ReferenceEquals(contaDoPontoDeVolta,jobs?.Account) &&
            slotDoPontoDeVolta == CostaSlots.Atual;

        private bool ContextoPontoDeVolta => worldReady && enteredRun && IsSinglePlayer && CampanhaPrincipalPausada &&
            secondPlayer == null && overlay == FieldOverlay.Map && !inMenu && !photoActive && !worldLoading &&
            !worldLoadFailed && !trocandoSlot && !aplicativoSuspenso && !pausedForFocus && !CenaLocalIsolada &&
            !pursuit && wantedLevel == 0 && !AberturaAtiva && !UsandoPlanoSolo && !deathScreen.BlocksGameplay &&
            jobs?.Account != null && !jobs.InProgress && !encounter.Active && !harborJob && !linha02.Ativa && !FreteAtivo && !chamado.Ativo &&
            !RachaEmCurso && !TemProfissaoAtiva && CurrentBag.Count == 0 && !EventoSantaLuzAtivo && !BecoAtivo &&
            !CheckpointDaProva.HasValue && !CheckpointDaTemporada.HasValue && !MissaoCriada23Ativa &&
            !CorridaCriada23Ativa && car == null && grounded && !Sliding && rollClock <= 0f && !ParkourActive &&
            CurrentSeat < 0 && CurrentLift < 0 && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando &&
            !sentadoNoLargo && !petecaDosOficios.Ativa && jobs?.Account != null;

        private (Action guardar,Action voltar,string aviso) ControlesPontoDeVolta(bool temObjetivo)
        {
            if (!ContextoPontoDeVolta || temObjetivo) return default;
            return (guardarPontoDeVolta ??= SalvarPontoDaVolta,
                pontoDeVolta.HasValue && DonoDoPontoDeVolta ? usarPontoDeVolta ??= MarcarPontoDaVolta : null,
                Time.unscaledTime < verAvisoDeVoltaAte ? avisoDoPontoDeVolta : null);
        }

        private static bool AmostrarPisoDaVolta(Vector3 p,out Vector3 q)
        {
            q = default;
            if (!float.IsFinite(p.x) || !float.IsFinite(p.y) || !float.IsFinite(p.z) ||
                !NavMesh.SamplePosition(p,out var hit,.80f,NavMesh.AllAreas)) return false;
            Vector3 d = hit.position - p;
            if (!Volta.MesmoPiso(d.x,d.y,d.z)) return false;
            q = hit.position;
            return true;
        }

        private void AvisoDoPonto(string message)
        {
            avisoDoPontoDeVolta = message;
            verAvisoDeVoltaAte = Time.unscaledTime + 4.2f;
        }

        private void SalvarPontoDaVolta()
        {
            if (!ContextoPontoDeVolta) return;
            if (!AmostrarPisoDaVolta(player.transform.position,out Vector3 ponto))
            {
                AvisoDoPonto(L("Stand on a walkable path to save a return point.",
                    "Fique num caminho a pé para guardar o ponto de volta."));
                return;
            }
            cityMap?.LimparGpsDoPontoDeVolta();
            pontoDeVolta = ponto;
            contaDoPontoDeVolta = jobs.Account;
            slotDoPontoDeVolta = CostaSlots.Atual;
            AvisoDoPonto(L("Return point saved for this session.","Ponto de volta guardado nesta sessão."));
        }

        private void MarcarPontoDaVolta()
        {
            if (!ContextoPontoDeVolta || !DonoDoPontoDeVolta || cityMap == null || pontoDeVolta is not Vector3 destino) return;
            bool outroGps = cityMap.Waypoint.HasValue && !cityMap.GpsDoPontoDeVolta;
            if (!Volta.PodeTrazerGps(true, outroGps, RotaVisualDaPartida(null).Obrigatorio.HasValue))
            {
                AvisoDoPonto(L("Clear your current marker first.","Limpe o marcador atual primeiro."));
                return;
            }
            Vector3 d = destino - player.transform.position;
            if (Volta.JaChegou(d.x,d.y,d.z))
            {
                AvisoDoPonto(L("You're already at your return point.","Você já está no ponto de volta."));
                return;
            }
            caminhoDoPontoDeVolta ??= new NavMeshPath();
            if (!AmostrarPisoDaVolta(player.transform.position,out Vector3 origem) ||
                !AmostrarPisoDaVolta(destino,out Vector3 fim) ||
                !NavMesh.CalculatePath(origem,fim,NavMesh.AllAreas,caminhoDoPontoDeVolta) ||
                caminhoDoPontoDeVolta.status != NavMeshPathStatus.PathComplete)
            {
                AvisoDoPonto(L("No walking route from here.","Não há caminho a pé daqui."));
                return;
            }
            cityMap.MarcarPontoDeVolta(fim);
            AvisoDoPonto(L("Walking route to your return point.","Caminho a pé até o seu ponto de volta."));
        }

        private void LimparPontoDeVolta()
        {
            if (pontoDeVolta.HasValue) cityMap?.LimparGpsDoPontoDeVolta();
            pontoDeVolta = null;
            contaDoPontoDeVolta = null;
            avisoDoPontoDeVolta = null;
        }
    }
}
