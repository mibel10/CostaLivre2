using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool BalcaoDaEntregaDisponivel => worldReady && enteredRun && player != null &&
            IsSinglePlayer && secondPlayer == null && CampanhaPrincipalPausada && !trocandoSlot &&
            !inMenu && overlay == FieldOverlay.None && !photoActive && !pausedForFocus && !aplicativoSuspenso &&
            car == null && grounded && !Sliding && rollClock <= 0f && knockbackTimer <= 0f &&
            CurrentSeat < 0 && CurrentLift < 0 && !EstouNaLancha && !Mergulhando && !vehicleMotion.Active &&
            !ParkourActive && !CenaLocalIsolada && !AberturaAtiva && !UsandoPlanoSolo &&
            deathScreen.BlocksGameplay == false && !pursuit && wantedLevel == 0 &&
            !chamado.Ativo && LivreParaTransporte21 && jobs?.Account != null;

        private bool PodePracaEntrega(Vector3 p)
        {
            Vector3 d = p - CostaSideJobs.DeliveryHub;
            return CostaEntregaLocal.NoBalcao(d.x,d.y,d.z) && BalcaoDaEntregaDisponivel &&
                sideJobs != null && !jobs.Ledger.TemPagamentoServico(jobs.Account);
        }

        private bool PodePedirEntregaLocal(Vector3 p) => crouching && PodePracaEntrega(p) && !sideJobs.Active;

        private string DicaBalcaoDaEntrega(Vector3 p, string usar)
        {
            if (!PodePracaEntrega(p)) return "";
            if (sideJobs.PodeDevolverEncomenda(p))
                return textoConducao.Acao(usar, L("Return the parcel · End delivery", "Devolver pacote · Encerrar entrega"));
            if (sideJobs.Active) return "";
            return textoConducao.Acao(usar,crouching ? L("Take local delivery","Pegar entrega local")
                : L("Fast delivery · Crouch for local route","Entrega rápida · Agache para rota local"));
        }

        private bool TentarDevolverEncomenda(Vector3 p)
        {
            if (!PodePracaEntrega(p) || !sideJobs.DevolverEncomenda(p)) return false;
            ShowWorldNotice(L("Parcel returned. Delivery ended without payment.",
                "Pacote devolvido. Entrega encerrada sem pagamento."));
            return true;
        }
    }
}
