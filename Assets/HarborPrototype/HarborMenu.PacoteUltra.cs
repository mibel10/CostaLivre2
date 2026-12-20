using UnityEngine;
using static CostaLivre.CostaText;
using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        private float ultraMemoriaAte;
        internal bool PacoteUltraPedido { get; private set; } =
            CostaPacoteUltra.Plataforma && PlayerPrefs.GetInt(CostaPacoteUltra.Chave, 0) != 0;
        internal bool PacoteUltraPerfil => graphics != null && !graphics.Extreme &&
            graphics.Preset == HarborGraphics.MaxPreset && graphics.TextureQuality == 3;
        internal bool PacoteUltraPermitido
        {
            get
            {
                if (!PacoteUltraPerfil) return false;
                if (graphics.MemoriaPressionada) ultraMemoriaAte = Time.unscaledTime + 20f;
                return Time.unscaledTime >= ultraMemoriaAte;
            }
        }
        internal CostaPacoteUltra.Estado PacoteUltraEstado { get; set; }
        internal int PacoteUltraMapas { get; set; }

        private void DesenharPacoteUltra(float x, float y)
        {
            Text(new Rect(x + 165, y, 416, 40), L("Ultra Texture Pack", "Pacote Ultra · 4K"), subhead, Paper);
            Fill(new Rect(x, y + 62, 588, 210), Rail);
            string estado = !CostaPacoteUltra.Suporte ?
                L("Requires 4K + BC3, 8 GB RAM and 2 GB VRAM", "Requer 4K + BC3, 8 GB RAM e 2 GB VRAM") :
                !PacoteUltraPedido ? L("Off", "Desligado") :
                !PacoteUltraPerfil ? L("Use the Ultra preset and High textures", "Use o perfil Ultra e texturas no Alto") :
                !PacoteUltraPermitido ? L("Paused to free graphics memory", "Pausado para liberar memória gráfica") :
                PacoteUltraEstado switch
                {
                    CostaPacoteUltra.Estado.Ligado => L("Active · native 4K", "Ativo · 4K nativo"),
                    CostaPacoteUltra.Estado.Incompleto => L("Files invalid or BC3 compression unavailable", "Arquivos inválidos ou compressão BC3 indisponível"),
                    _ => L($"Stay in the menu · {PacoteUltraMapas}/12 maps", $"Fique no menu · {PacoteUltraMapas}/12 mapas")
                };
            Text(new Rect(x + 12, y + 74, 563, 25), estado, label,
                PacoteUltraEstado == CostaPacoteUltra.Estado.Ligado ? Turquoise : Paper);
            Text(new Rect(x + 12, y + 111, 563, 26),
                L("Included in the PC build. Detected automatically.", "Incluído na build de PC. Detecção automática."), label, Grey);
            Text(new Rect(x + 12, y + 145, 563, 26),
                L("Separate from HD. Super Potato never loads Ultra.", "Independente do HD. Super Batata não carrega o Ultra."), label, Grey);
            if (MenuButton(new Rect(x + 12, y + 191, 298, 42), PacoteUltraPedido ?
                    L("Disable Ultra Pack", "Desligar Pacote Ultra") : L("Enable Ultra Pack", "Ligar Pacote Ultra"),
                    PacoteUltraPedido, CostaPacoteUltra.Suporte || PacoteUltraPedido, 7878))
            {
                PacoteUltraPedido = !PacoteUltraPedido;
                PlayerPrefs.SetInt(CostaPacoteUltra.Chave, PacoteUltraPedido ? 1 : 0);
                PlayerPrefs.Save();
            }
        }
    }
}
