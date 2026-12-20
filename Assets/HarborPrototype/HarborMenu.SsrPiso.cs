using UnityEngine;
using static CostaLivre.CostaText;
using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        private const string ChaveSsrPiso = "CostaReflexoPisoSSRv2";
        internal bool SsrPisoPedido { get; private set; } = CostaPacoteHd.Plataforma && PlayerPrefs.GetInt(ChaveSsrPiso,0) == 1;
        private void BotaoSsrPiso(Rect retangulo)
        {
            bool elegivel = GUI.enabled && CostaSsrPisoFeature.Disponivel &&
                CostaOpticaPerfil.AceitaVideo(SystemInfo.graphicsShaderLevel,SystemInfo.graphicsMemorySize) &&
                CostaOpticaPerfil.AceitaMemoria(SystemInfo.systemMemorySize);
            string estado = !elegivel ? L("N/A", "N/D") : !SsrPisoPedido ? L("Off","Deslig.") :
                GraphicsPreset < 3 || PressaoGrafica >= 2 || HarborAtmosphereFeature.SplitScreenCamera != null ? L("Paused","Pausado") : L("On","Ligado");
            bool antes = GUI.enabled;
            GUI.enabled = elegivel;
            if (MenuButton(retangulo,L("Wet SSR","SSR molhado") + " · " + estado,SsrPisoPedido,true,7877))
            {
                SsrPisoPedido = !SsrPisoPedido;
                PlayerPrefs.SetInt(ChaveSsrPiso,SsrPisoPedido ? 1 : 0);
                PlayerPrefs.Save();
            }
            GUI.enabled = antes;
        }
    }
}
