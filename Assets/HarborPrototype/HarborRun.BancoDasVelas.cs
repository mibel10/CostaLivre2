using UnityEngine;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool sentadoNoLargo, poseDoBancoVisivel;
        private float xDoAssento;
        private Quaternion giroAntesDoAssento;
        private int vidaAoSentar, vagaDoBanco;
        private CostaLedger.Account contaNoBanco;
        private static Vector3 BancoDasVelas => CostaCity.Largos[1].Banco;

        private static bool PertoDoBancoDasVelas(Vector3 p)
        {
            Vector3 d = p - BancoDasVelas;
            return CostaBancoDasVelas.Perto(d.x,d.y,d.z);
        }

        private bool ContextoBancoDasVelas =>
            Lazer22Livre && car == null && grounded && !Sliding && rollClock <= 0f && knockbackTimer <= 0f &&
            !crouching && !photoActive && !usandoJet && !AberturaAtiva && !UsandoPlanoSolo &&
            !trocandoSlot && !worldLoadFailed && !pursuit && wantedLevel == 0 &&
            arsenal?.Armed == false && jobs?.Account != null && CurrentBag.Count == 0;

        private string DicaBancoDasVelas(Vector3 p, string usar) =>
            !PertoDoBancoDasVelas(p) || !ContextoBancoDasVelas ? "" :
            textoConducao.Acao(usar, sentadoNoLargo ? L("Stand up", "Levantar") : L("Sit on bench", "Sentar no banco"));

        private bool UsarBancoDasVelas()
        {
            if (sentadoNoLargo) { LevantarDoBancoDasVelas(); return true; }
            Vector3 p = player.transform.position;
            if (!PertoDoBancoDasVelas(p) || !ContextoBancoDasVelas || groundVelocity.sqrMagnitude > .16f)
                return false;
            xDoAssento = CostaBancoDasVelas.Lugar(p.x - BancoDasVelas.x);
            vidaAoSentar = encounter.Health;
            contaNoBanco = jobs.Account;
            vagaDoBanco = CostaSlots.Atual;
            sentadoNoLargo = true;
            return true;
        }

        private void ConferirBancoDasVelas()
        {
            if (sentadoNoLargo && (!ContextoBancoDasVelas || encounter.Health < vidaAoSentar ||
                !ReferenceEquals(contaNoBanco, jobs.Account) || vagaDoBanco != CostaSlots.Atual ||
                !PertoDoBancoDasVelas(player.transform.position))) LevantarDoBancoDasVelas();
        }

        private void ConferirComandoDoBancoDasVelas(Vector2 input)
        {
            if (!sentadoNoLargo) return;
            ConferirBancoDasVelas();
            if (CostaBancoDasVelas.Levantar(input.x, input.y,
                Pressed(jump, TouchControl.Jump) || Pressed(sprint, TouchControl.Sprint) ||
                Pressed(crouchKey, TouchControl.Crouch))) LevantarDoBancoDasVelas();
        }

        private void MostrarBancoDasVelas()
        {
            if (!poseDoBancoVisivel) giroAntesDoAssento = playerModel.rotation;
            Vector3 p = BancoDasVelas + new Vector3(xDoAssento, .04f, 0f);
            // Só o modelo se alinha ao assento. Controller e posição gravada permanecem no chão.
            playerModel.SetPositionAndRotation(p, Quaternion.Euler(0f, 180f, 0f));
            playerBody.Sit();
            poseDoBancoVisivel = true;
        }

        private void LevantarDoBancoDasVelas()
        {
            sentadoNoLargo = false;
            contaNoBanco = null;
            if (!poseDoBancoVisivel) return;
            poseDoBancoVisivel = false;
            if (playerModel == null || car != null || vehicleMotion.Active || EstouNaLancha || Mergulhando) return;
            playerModel.localPosition = Vector3.zero;
            playerModel.rotation = giroAntesDoAssento;
            playerBody.Animate(HarborCharacter.Motion.Idle, progress: 0f, snap: true);
        }
    }
}
