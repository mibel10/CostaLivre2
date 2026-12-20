using UnityEngine;
using static CostaLivre.CostaText;
using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        internal bool PacoteHdPedido { get; private set; } =
            CostaPacoteHd.Plataforma && PlayerPrefs.GetInt(CostaPacoteHd.Chave, 0) != 0;
        internal bool PacoteHdPermitido => graphics != null && !graphics.Extreme &&
            graphics.Preset >= 2 && graphics.TextureQuality == 3;
        internal CostaPacoteHd.Estado PacoteHdEstado { get; set; }

        private void DesenharPacoteHd(float x, float y)
        {
            Text(new Rect(x + 165, y, 278, 40), L("HD Texture Pack", "Pacote de Texturas HD"), subhead, Paper);
            if (MenuButton(new Rect(x + 456, y, 132, 40), L("Ultra Pack", "Pacote Ultra"), false, true, 7877))
                graphicsPage = GraphicsPage.PacoteUltra;
            Fill(new Rect(x, y + 62, 588, 188), Rail);
            string estado = !CostaPacoteHd.Suporte ? L("Graphics device unsupported", "Dispositivo gráfico incompatível") :
                !PacoteHdPedido ? L("Off", "Desligado") :
                !PacoteHdPermitido ? L("Paused by your graphics profile", "Pausado pelo perfil gráfico") :
                PacoteHdEstado switch
                {
                    CostaPacoteHd.Estado.Ligado => L("Active", "Ativo"),
                    CostaPacoteHd.Estado.Incompleto =>
                        L("Pack files missing or invalid", "Arquivos do pacote ausentes ou inválidos"),
                    CostaPacoteHd.Estado.SemSuporte => L("Graphics device unsupported", "Dispositivo gráfico incompatível"),
                    _ => L("Loading · stay in the menu", "Carregando · fique no menu")
                };
            Text(new Rect(x + 12, y + 72, 555, 26), estado, label, PacoteHdEstado == CostaPacoteHd.Estado.Ligado ? Turquoise : Paper);
            Text(new Rect(x + 12, y + 106, 558, 28),
                L("Included in the PC build. Detected automatically.", "Incluído na build de PC. Detecção automática."), label, Grey);
            Text(new Rect(x + 12, y + 142, 558, 28),
                L("Use Medium or higher with High textures; potato modes keep their original textures.",
                    "Use Médio ou acima, com texturas no Alto; modo Batata mantém texturas originais."), label, Grey);
            bool antes = GUI.enabled;
            GUI.enabled = antes && CostaPacoteHd.Suporte;
            if (MenuButton(new Rect(x + 12, y + 191, 298, 43), PacoteHdPedido ?
                L("Disable HD Pack", "Desligar Pacote HD") : L("Enable HD Pack", "Ligar Pacote HD"),
                    PacoteHdPedido, true, 7876))
            {
                PacoteHdPedido = !PacoteHdPedido;
                PlayerPrefs.SetInt(CostaPacoteHd.Chave, PacoteHdPedido ? 1 : 0);
                PlayerPrefs.Save();
            }
            GUI.enabled = antes;
        }
    }
}
