using UnityEngine;
using static CostaLivre.CostaText;
using Porta = CostaLivre.CostaPortaDoEntreposto;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private Porta portaDoEntreposto;
        private readonly Collider[] folgaDaPortaDoEntreposto = new Collider[12];
        private CostaLedger.Account contaDaPortaDoEntreposto;
        private int slotDaPortaDoEntreposto;
        private static float EixoDaPortaDoEntreposto => CostaCity.Districts[CostaCity.RegiaoCalado].Center + Porta.ZRelativo;

        private bool ContextoPortaDoEntreposto => Lazer22Livre && car == null && !photoActive && !usandoJet &&
            !pursuit && wantedLevel == 0 && !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot &&
            !worldLoadFailed && jobs?.Account != null;

        private static bool PertoDaPortaDoEntreposto(Vector3 p) =>
            Porta.Perto(p.x-Porta.X,p.y,p.z-EixoDaPortaDoEntreposto);

        private string DicaPortaDoEntreposto(Vector3 p,string usar) =>
            city?.ColisorPortaDoEntreposto == null || !PertoDaPortaDoEntreposto(p) || !ContextoPortaDoEntreposto ||
            !grounded || Sliding || rollClock > 0f ? "" : textoConducao.Acao(usar,portaDoEntreposto.QuerAbrir
                ? L("Close side door","Fechar passagem lateral") : L("Open side door","Abrir passagem lateral"));

        private bool UsarPortaDoEntreposto()
        {
            if (city?.ColisorPortaDoEntreposto == null || !PertoDaPortaDoEntreposto(player.transform.position) ||
                !ContextoPortaDoEntreposto || !grounded || Sliding || rollClock > 0f) return false;
            if (portaDoEntreposto.QuerAbrir && BatenteDoEntrepostoOcupado())
            {
                ShowWorldNotice(L("Keep the doorway clear.","Deixe a passagem livre para fechar."));
                return true;
            }
            portaDoEntreposto.Alternar(Time.unscaledTime);
            contaDaPortaDoEntreposto = jobs.Account;
            slotDaPortaDoEntreposto = CostaSlots.Atual;
            return true;
        }

        private bool NoBatenteDoEntreposto(CharacterController ator)
        {
            if (ator == null || !ator.gameObject.activeInHierarchy) return false;
            Vector3 p = ator.transform.position;
            return Porta.CorpoNoBatente(p.x-Porta.X,p.y,p.z-EixoDaPortaDoEntreposto);
        }

        private bool BatenteDoEntrepostoOcupado()
        {
            if (NoBatenteDoEntreposto(player) || NoBatenteDoEntreposto(secondPlayer)) return true;
            int n = Physics.OverlapBoxNonAlloc(new Vector3(Porta.X,1.03f,EixoDaPortaDoEntreposto),
                new Vector3(.80f,.91f,.52f),folgaDaPortaDoEntreposto,Quaternion.identity,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            bool ocupado = n >= folgaDaPortaDoEntreposto.Length;
            for (int i = 0; i < n; ++i)
            {
                Collider c = folgaDaPortaDoEntreposto[i];
                folgaDaPortaDoEntreposto[i] = null;
                if (c != null && c != city.ColisorPortaDoEntreposto) ocupado = true;
            }
            return ocupado;
        }

        private void AtualizarPortaDoEntreposto()
        {
            if (city?.ColisorPortaDoEntreposto == null) return;
            if (portaDoEntreposto.Fechada)
            {
                // O salvamento padrão pode coincidir com o antigo batente.
                // Salve nada extra: abra somente para não prender P1 no retorno solo.
                if (ContextoPortaDoEntreposto && NoBatenteDoEntreposto(player))
                {
                    portaDoEntreposto.Resgatar(Time.unscaledTime);
                    contaDaPortaDoEntreposto = jobs.Account;
                    slotDaPortaDoEntreposto = CostaSlots.Atual;
                    city.ApresentarPortaDoEntreposto(1f,false);
                }
                return;
            }
            bool contexto = ContextoPortaDoEntreposto && ReferenceEquals(contaDaPortaDoEntreposto,jobs.Account) &&
                slotDaPortaDoEntreposto == CostaSlots.Atual;
            bool ocupado = portaDoEntreposto.ChecarFechamento(Time.unscaledTime,contexto) && BatenteDoEntrepostoOcupado();
            portaDoEntreposto.Avancar(Time.unscaledTime,Time.unscaledDeltaTime,contexto,ocupado);
            city.ApresentarPortaDoEntreposto(portaDoEntreposto.Fracao,portaDoEntreposto.Bloqueia);
            if (portaDoEntreposto.Fechada) contaDaPortaDoEntreposto = null;
        }
    }
}
