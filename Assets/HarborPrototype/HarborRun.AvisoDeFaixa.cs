using UnityEngine;
using static CostaLivre.CostaText;
using Faixa = CostaLivre.CostaAvisoDeFaixa;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int cantoDoAvisoDaFaixa = -1, slotDoAvisoDaFaixa;
        private float inicioDoAvisoDaFaixa, novaCampainhaDaFaixa;
        private CostaLedger.Account contaDoAvisoDaFaixa;

        private bool ContextoDoAvisoDaFaixa =>
            Lazer22Livre && car == null && !photoActive && !usandoJet && traffic != null &&
            !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && !worldLoadFailed &&
            !pursuit && wantedLevel == 0 && jobs?.Account != null;

        private static int CantoDoSinal(Vector3 p, float raio) => Faixa.Perto(p.x, p.y, p.z,
            CostaOrlaPorto.FaixaPortoX, CostaOrlaPorto.FaixaLesteZ, raio);

        private string DicaAvisoDeFaixa(Vector3 p, string usar)
        {
            int canto = CantoDoSinal(p, 1.02f);
            return canto < 0 || !ContextoDoAvisoDaFaixa || !grounded || Sliding || rollClock > 0f ? "" :
                textoConducao.Acao(usar, cantoDoAvisoDaFaixa == canto
                    ? L("Cancel crossing chime", "Cancelar aviso de travessia")
                    : L("Request crossing chime", "Pedir aviso de travessia"));
        }

        private bool UsarAvisoDeFaixa()
        {
            int canto = CantoDoSinal(player.transform.position, 1.02f);
            if (canto < 0 || !ContextoDoAvisoDaFaixa || !grounded || Sliding || rollClock > 0f) return false;
            if (cantoDoAvisoDaFaixa == canto) EncerrarAvisoDaFaixa();
            else if (traffic.VerdeEmTempoDaOrla()) TocarAvisoDaFaixa(canto);
            else
            {
                cantoDoAvisoDaFaixa = canto;
                inicioDoAvisoDaFaixa = Time.unscaledTime;
                slotDoAvisoDaFaixa = CostaSlots.Atual;
                contaDoAvisoDaFaixa = jobs.Account;
                ShowWorldNotice(L("Crossing alert on · Wait for the next green.", "Aviso ligado · Aguarde o próximo verde."));
            }
            return true;
        }

        private void TocarAvisoDaFaixa(int canto)
        {
            if (Time.unscaledTime < novaCampainhaDaFaixa) return;
            novaCampainhaDaFaixa = Time.unscaledTime + 1.25f;
            var p = Faixa.Ponto(canto, CostaOrlaPorto.FaixaPortoX, CostaOrlaPorto.FaixaLesteZ);
            effects?.PlayAt(CostaEffects.Cue.LiftChime, new(p.x,1.12f,p.z), .25f);
            ShowWorldNotice(L("Walk signal is green · Check the road.", "Verde para pedestres · Confira a via."));
        }

        private void AtualizarAvisoDaFaixa()
        {
            if (cantoDoAvisoDaFaixa < 0) return;
            if (player == null || !ContextoDoAvisoDaFaixa || !ReferenceEquals(contaDoAvisoDaFaixa, jobs.Account) ||
                slotDoAvisoDaFaixa != CostaSlots.Atual || !Faixa.DentroDoPrazo(Time.unscaledTime, inicioDoAvisoDaFaixa) ||
                CantoDoSinal(player.transform.position, 2.12f) != cantoDoAvisoDaFaixa)
            {
                EncerrarAvisoDaFaixa();
                return;
            }
            if (!grounded || !traffic.VerdeEmTempoDaOrla()) return;
            int canto = cantoDoAvisoDaFaixa;
            EncerrarAvisoDaFaixa();
            TocarAvisoDaFaixa(canto);
        }

        private void EncerrarAvisoDaFaixa()
        {
            cantoDoAvisoDaFaixa = -1;
            contaDoAvisoDaFaixa = null;
        }
    }
}
