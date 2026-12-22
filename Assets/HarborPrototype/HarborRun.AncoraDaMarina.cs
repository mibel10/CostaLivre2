using UnityEngine;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaAncoraDaMarina ancoraDaMarina;
        private Transform caboDaAncora;
        private CostaLedger.Account contaDaAncora;
        private int slotDaAncora;

        private bool ContextoAncoraDaMarina =>
            ContextoManterAncoraDaMarina && !inMenu && overlay == FieldOverlay.None;

        private bool ContextoManterAncoraDaMarina =>
            worldReady && enteredRun && IsSinglePlayer && CampanhaPrincipalPausada && secondPlayer == null &&
            !MareAltaLocalEmAndamento && !travessiaGuiada.Ativa && !usandoJet &&
            !worldLoading && !worldLoadFailed && !blockingWorldLoad && !trocandoSlot &&
            !aplicativoSuspenso && !pausedForFocus && !photoActive &&
            !deathScreen.BlocksGameplay && !CenaLocalIsolada && !AberturaAtiva && !UsandoPlanoSolo &&
            cinematics?.Active != true && barcoSolo?.piloto == 1 && barcoSolo.passageiro == 0 &&
            jobs?.Account != null;

        private bool EmMarParaAncora(CostaArquipelago.Barco barco) =>
            barco == barcoSolo && ContextoAncoraDaMarina &&
            CostaAncoraDaMarina.PodeBaixar(barco.pos.x,barco.pos.z,barco.velocidade);

        private bool PodeRecolherAncora(CostaArquipelago.Barco barco) =>
            ancoraDaMarina.Baixada && barco == barcoSolo && ContextoAncoraDaMarina;

        private string DicaAncoraDaMarina(CostaArquipelago.Barco barco,string usar)
        {
            if (!PodeRecolherAncora(barco) && !EmMarParaAncora(barco)) return "";
            return textoConducao.Acao(usar, ancoraDaMarina.Baixada
                ? L("Raise anchor","Recolher âncora") : L("Drop anchor","Baixar âncora"));
        }

        private bool UsarAncoraDaMarina(CostaArquipelago.Barco barco)
        {
            if (PodeRecolherAncora(barco))
            {
                RecolherAncoraDaMarina();
                ShowWorldNotice(L("Anchor raised.","Âncora recolhida."));
                return true;
            }
            if (!EmMarParaAncora(barco) || modeloDaLancha == null) return false;
            if (caboDaAncora == null) MontarCaboDaAncora();
            contaDaAncora = jobs.Account;
            slotDaAncora = CostaSlots.Atual;
            ancoraDaMarina.Baixar();
            caboDaAncora.gameObject.SetActive(true);
            ShowWorldNotice(L("Anchor down · Use again or move the helm to lift it.",
                "Âncora baixada · Use a ação de novo ou mova o leme para recolher."));
            return true;
        }

        private void MontarCaboDaAncora()
        {
            caboDaAncora = new GameObject("Cabo da âncora da marina").transform;
            caboDaAncora.SetParent(modeloDaLancha,false);
            var corda = new Color(.82f,.75f,.59f);
            var topo = new Vector3(1.01f,.48f,.68f);
            var pe = new Vector3(1.31f,-.21f,.68f);
            var barra = harbor.Part(caboDaAncora,PrimitiveType.Cylinder,"Cabo da âncora",
                (topo+pe)*.5f,new(.064f,(topo-pe).magnitude*.5f,.064f),corda);
            barra.transform.localRotation = Quaternion.FromToRotation(Vector3.up,topo-pe);
            barra.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private void ConferirAncoraDaMarina()
        {
            if (ancoraDaMarina.Baixada && (!ContextoManterAncoraDaMarina ||
                !CostaAncoraDaMarina.PodeManter(barcoSolo.pos.x,barcoSolo.pos.z,barcoSolo.velocidade) ||
                !ReferenceEquals(contaDaAncora,jobs.Account) || slotDaAncora != CostaSlots.Atual))
                RecolherAncoraDaMarina();
        }

        private bool AplicarAncoraDaMarina(CostaArquipelago.Barco barco,Vector2 comando,float delta)
        {
            if (!ancoraDaMarina.Baixada) return false;
            ConferirAncoraDaMarina();
            if (!ancoraDaMarina.Baixada || barco != barcoSolo) return false;
            if (!ancoraDaMarina.Segurar(comando.y,comando.x,delta))
            {
                RecolherAncoraDaMarina();
                ShowWorldNotice(L("Anchor raised.","Âncora recolhida."));
                return false;
            }
            // Continue a desaceleração real e preserve a posição. Não reposicione o barco.
            CostaArquipelago.Navegar(barco,0f,0f,delta);
            return true;
        }

        private void RecolherAncoraDaMarina()
        {
            ancoraDaMarina.Recolher();
            contaDaAncora = null;
            if (caboDaAncora != null && caboDaAncora.gameObject.activeSelf) caboDaAncora.gameObject.SetActive(false);
        }
    }
}
