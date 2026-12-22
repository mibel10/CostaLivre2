using UnityEngine;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private bool sentadoNoLargo, poseDoBancoVisivel;
        private float eixoDoAssento;
        private int indiceDoAssento = -1;
        private Quaternion giroAntesDoAssento;
        private int vidaAoSentar, vagaDoBanco;
        private CostaLedger.Account contaNoBanco;
        private static Vector3 BancoDasVelas => CostaCity.Largos[1].Banco;

        private static bool PertoDoBancoDasVelas(Vector3 p)
        {
            Vector3 d = p - BancoDasVelas;
            return CostaBancoDasVelas.Perto(d.x,d.y,d.z);
        }

        // -1 é o banco original do largo; -2 é ausência de ponto de uso.
        private static int BancoParaSentar(Vector3 p)
        {
            if (PertoDoBancoDasVelas(p)) return -1;
            if (p.z < CostaCity.InicioPasseioRemake || Mathf.Abs(p.x - CostaCity.HighwayX) < 10f) return -2;
            var abrigos = CostaCity.MarcosRemakeLigacoes;
            for (int i = 0; i < abrigos.Length; i++)
            {
                var abrigo = abrigos[i];
                Vector3 d = p - abrigo.Banco;
                if (CostaBancoDasVelas.PertoDoAbrigo(d.x, d.y, d.z, abrigo.Lado))
                    return i;
            }
            return -2;
        }

        private bool ContextoBancoDasVelas =>
            Lazer22Livre && car == null && grounded && !Sliding && rollClock <= 0f && knockbackTimer <= 0f &&
            !crouching && !photoActive && !usandoJet && !AberturaAtiva && !UsandoPlanoSolo &&
            !trocandoSlot && !worldLoadFailed && !pursuit && wantedLevel == 0 &&
            arsenal?.Armed == false && jobs?.Account != null && CurrentBag.Count == 0;

        private string DicaBancoDasVelas(Vector3 p, string usar)
        {
            int banco = BancoParaSentar(p);
            if (banco < -1 || !ContextoBancoDasVelas) return "";
            if (!sentadoNoLargo && groundVelocity.sqrMagnitude > .16f)
                return L("Stop to sit", "Pare para sentar");
            return textoConducao.Acao(usar, sentadoNoLargo ? L("Stand up", "Levantar") :
                banco < 0 ? L("Sit on bench", "Sentar no banco") : L("Sit under the shelter", "Sentar no abrigo"));
        }

        private bool UsarBancoDasVelas()
        {
            if (sentadoNoLargo) { LevantarDoBancoDasVelas(); return true; }
            Vector3 p = player.transform.position;
            int banco = BancoParaSentar(p);
            if (banco < -1 || !ContextoBancoDasVelas || groundVelocity.sqrMagnitude > .16f) return false;
            indiceDoAssento = banco;
            eixoDoAssento = banco < 0 ? CostaBancoDasVelas.Lugar(p.x - BancoDasVelas.x) :
                CostaBancoDasVelas.LugarDoAbrigo(p.z - CostaCity.MarcosRemakeLigacoes[banco].Z);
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
                BancoParaSentar(player.transform.position) != indiceDoAssento)) LevantarDoBancoDasVelas();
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
            Vector3 p;
            float giro = 180f;
            if (indiceDoAssento < 0) p = BancoDasVelas + new Vector3(eixoDoAssento, .04f, 0f);
            else
            {
                var abrigo = CostaCity.MarcosRemakeLigacoes[indiceDoAssento];
                // Banco aponta para a abertura rumo à calçada. O tampo do
                // abrigo está .18 m acima das réguas do banco do largo.
                p = abrigo.Banco + new Vector3(-abrigo.Lado * .045f, .22f, eixoDoAssento);
                giro = -abrigo.Lado * 90f;
            }
            // Só o modelo se alinha ao assento. Controller e posição gravada permanecem no chão.
            playerModel.SetPositionAndRotation(p, Quaternion.Euler(0f, giro, 0f));
            playerBody.Sit();
            poseDoBancoVisivel = true;
        }

        private void LevantarDoBancoDasVelas()
        {
            sentadoNoLargo = false;
            indiceDoAssento = -1;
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
