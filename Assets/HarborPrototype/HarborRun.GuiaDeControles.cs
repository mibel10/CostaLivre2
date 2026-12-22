using UnityEngine;
using static CostaLivre.CostaText;
using Controle = CostaLivre.CostaTouch.Control;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GUIStyle rotuloGuiaControle, teclaGuiaControle;
        private readonly string[] acoesGuiaControle = new string[3];
        private readonly string[] teclasGuiaControle = new string[3];
        private readonly Controle[] iconesGuiaControle = new Controle[3];

        private void MostrarGuiaDeControles(Rect area, bool segundo = false)
        {
            if (Event.current.type != EventType.Repaint || menu.HudMode == HarborHud.Mode.Minimal ||
                tutorialDaBalsaAtivo || AberturaAtiva ||
                pausedForFocus || chatOpen || area.width < 300f || area.height < 180f)
                return;

            bool tocando = !segundo && secondPlayer == null && CostaUi.DicasDeToque && CostaTouch.Available;
            bool controle = segundo || (secondPlayer != null ? !duplaP1Teclado : CostaUi.DicasDeControle);
            bool playstation = segundo && secondPad != null &&
                (secondPad.layout.Contains("DualShock") || secondPad.layout.Contains("DualSense"));
            bool lancha = !segundo && EstouNaLancha;
            bool noVeiculo = segundo ? carroP2 != null : car != null;
            bool piloto = segundo ? noVeiculo : CanUseDrivingControls;
            string usar = !controle ? bindings.Name(3) : segundo ? playstation ? "□" : "X" : padBindings.Name(3);
            string sair = tocando || controle ? usar : bindings.NameByKey("Vehicle");
            string freio = !controle ? bindings.Name(1) :
                segundo ? playstation ? "L1" : "LB" : padBindings.Name(1);
            string rt = playstation ? "R2" : "RT", lt = playstation ? "L2" : "LT";
            var arma = segundo ? secondArsenal : arsenal;
            int linhas = 0;
            if (lancha)
            {
                var barco = Lancha;
                if (!travessiaGuiada.Ativa)
                {
                    if (barco.piloto == MeuAssento)
                        Linha(L("Brake", "Frear"), freio, Controle.Jump);
                    if (CostaArquipelago.Atracado(barco, out _))
                        Linha(L("Disembark", "Desembarcar"), usar, Controle.Use);
                }
                if (linhas == 0) return;
            }
            else if (noVeiculo && piloto)
            {
                Linha(L("Brake", "Frear"), freio, Controle.Jump);
                Linha(L("Exit vehicle", "Sair do veículo"), sair, Controle.Use);
            }
            else if (arma?.HasFirearm == true && (!tocando || !noVeiculo || DisparoNoHudTouch))
            {
                Linha(L("Aim", "Mirar"), controle ? segundo ? lt : padBindings.Name(6) : bindings.NameByKey("Aim"), Controle.Aim);
                Linha(L("Fire", "Atirar"), controle ? segundo ? rt : padBindings.Name(5) : bindings.NameByKey("Shoot"), Controle.Fire);
                if (!arma.Reloading && (!tocando || !noVeiculo))
                    Linha(segundo ? L("Reload / use", "Recarregar/usar") : L("Reload", "Recarregar"),
                        controle ? segundo ? usar : padBindings.Name(4) : bindings.Name(4), Controle.Reload);
            }
            else if (!noVeiculo)
            {
                Linha(L("Interact", "Interagir"), usar, Controle.Use);
                if (!segundo)
                    Linha(L("Crouch", "Agachar"), controle ? padBindings.Name(9) : bindings.NameByKey("Crouch"), Controle.Crouch);
            }
            else
                Linha(L("Exit vehicle", "Sair do veículo"), sair, Controle.Use);

            float escala = Mathf.Clamp(Mathf.Min(area.width / 850f, area.height / 480f), .70f, 1.30f);
            if (secondPlayer != null) escala *= segundo ? menu.EscalaHudP2 : CostaTvSettings.EscalaHud;
            float largura = (tocando ? 118f : 184f) * escala;
            float altura = ((tocando ? 6f : 8f) + linhas * 16f) * escala;
            float x = area.xMax - largura - 17f * escala;
            float y = area.yMax - altura - (secondPlayer != null ? 40f : 67f) * escala;
            if (tocando)
            {
                // O mesmo conjunto de alvos que o HUD realmente mostra, com
                // respiro mesmo quando os botões foram movidos pelo usuário.
                if (!touch.PosicionarGuia(area, largura, altura, 7f * escala,
                    noVeiculo || lancha, lancha, TouchNitro, TouchVehicleHop, MostrarReinicioFrete,
                    PassageiroNoHudTouch, DisparoNoHudTouch, out var posicao))
                {
                    // No layout carregado, atirar/recarregar importam mais que
                    // lembrar a mira. Não cubra os botões só para mostrar três linhas.
                    if (linhas != 3 || iconesGuiaControle[0] != Controle.Aim)
                        return;
                    altura -= 16f * escala;
                    if (!touch.PosicionarGuia(area, largura, altura, 7f * escala,
                        noVeiculo || lancha, lancha, TouchNitro, TouchVehicleHop, MostrarReinicioFrete,
                        PassageiroNoHudTouch, DisparoNoHudTouch, out posicao))
                        return;
                    for (int i = 0; i < 2; i++)
                    {
                        acoesGuiaControle[i] = acoesGuiaControle[i + 1];
                        iconesGuiaControle[i] = iconesGuiaControle[i + 1];
                    }
                    linhas = 2;
                }
                x = posicao.x;
                y = posicao.y;
            }
            if (x < area.xMin || y < area.yMin + 42f * escala) return;

            rotuloGuiaControle ??= new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip,
                padding = new RectOffset(0, 0, 0, 0)
            };
            teclaGuiaControle ??= new GUIStyle(rotuloGuiaControle) { alignment = TextAnchor.MiddleRight };
            rotuloGuiaControle.fontSize = teclaGuiaControle.fontSize = Mathf.RoundToInt(12f * escala);
            Color anterior = GUI.color;
            GUI.color = Color.white;
            bool contraste = CostaTvSettings.ContrasteNaTv;
            var cartao = new Rect(x, y, largura, altura);
            GUI.DrawTexture(cartao, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0,
                contraste ? Color.black : new Color(.025f, .068f, .105f, .82f), 0, 6f * escala);
            for (int i = 0; i < linhas; ++i)
            {
                float yy = y + ((tocando ? 3f : 4f) + 16f * i) * escala;
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 8f * escala, yy, largura - (tocando ? 31f : 86f) * escala, 16f * escala),
                    acoesGuiaControle[i], rotuloGuiaControle);
                if (tocando)
                    GUI.DrawTexture(new Rect(cartao.xMax - 22f * escala, yy + escala, 14f * escala, 14f * escala),
                        touch.IconeDaGuia(iconesGuiaControle[i], noVeiculo && !lancha), ScaleMode.ScaleToFit, true);
                else
                {
                    GUI.color = contraste ? Color.white : new Color(.70f, .95f, .89f);
                    GUI.Label(new Rect(cartao.xMax - 75f * escala, yy, 67f * escala, 16f * escala),
                        teclasGuiaControle[i], teclaGuiaControle);
                }
            }
            GUI.color = anterior;

            void Linha(string acao, string tecla, Controle icone)
            {
                acoesGuiaControle[linhas] = acao;
                teclasGuiaControle[linhas] = tecla;
                iconesGuiaControle[linhas++] = icone;
            }
        }

    }
}
