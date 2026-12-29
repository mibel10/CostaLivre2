using UnityEngine;
using static CostaLivre.CostaText;
using Controle = CostaLivre.CostaTouch.Control;
using Dica = CostaLivre.CostaControlesHud.DicaDeGuia;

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
                // O atalho existente agora é a visão alta na água,
                // sem ocupar mais que o terceiro espaço da guia.
                if(linhas<3&&!MareAltaLocalEmAndamento)
                    Linha(vistaDaMarina.Alta?L("Chase view","Vista de trás"):L("High view","Vista alta"),
                        controle?padBindings.Name(14):bindings.NameByKey("CarCamera"),Controle.Shoulder);
                if (linhas == 0) return;
            }
            else
            {
                bool armaDisponivel=arma?.HasFirearm==true;
                bool armaNoBanco=!segundo && noVeiculo && !piloto &&
                    arma!=null && (arma.Owned(0)||arma.Owned(2));
                bool slotDoBanco=arma!=null && arma.Slot is 0 or 2;
                if (noVeiculo && !piloto) armaDisponivel=armaNoBanco;
                bool ammoConhecida=arma!=null && (!noVeiculo || slotDoBanco);
                var dicas=CostaControlesHud.GuiaDeComandos(noVeiculo,piloto,armaDisponivel,
                    ammoConhecida&&arma.Reloading,ammoConhecida&&arma.Loaded<=0,
                    ammoConhecida&&arma.Loaded<arma.Capacity,segundo);
                Adicionar(dicas.A);
                Adicionar(dicas.B);
                Adicionar(dicas.C);
            }

            float escala = Mathf.Clamp(Mathf.Min(area.width / 850f, area.height / 480f), .70f, 1.30f);
            if (secondPlayer != null) escala *= segundo ? menu.EscalaHudP2 : CostaTvSettings.EscalaHud;
            float largura = (tocando ? 118f : 184f) * escala;
            float altura = ((tocando ? 6f : 8f) + linhas * 16f) * escala;
            float x = area.xMax - largura - 17f * escala;
            float margemInferior = secondPlayer != null ? 40f : (!noVeiculo && !lancha ? 118f : 67f);
            float y = area.yMax - altura - margemInferior * escala;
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
                    if (linhas != 3) return;
                    int retirar=iconesGuiaControle[0]==Controle.Aim ? 0 :
                        iconesGuiaControle[2]==Controle.Crouch ? 2 :
                        iconesGuiaControle[1]==Controle.Aim ? 1 : 2;
                    altura -= 16f * escala;
                    if (!touch.PosicionarGuia(area, largura, altura, 7f * escala,
                        noVeiculo || lancha, lancha, TouchNitro, TouchVehicleHop, MostrarReinicioFrete,
                        PassageiroNoHudTouch, DisparoNoHudTouch, out posicao))
                        return;
                    for (int i=retirar;i<2;i++)
                    {
                        acoesGuiaControle[i]=acoesGuiaControle[i+1];
                        teclasGuiaControle[i]=teclasGuiaControle[i+1];
                        iconesGuiaControle[i]=iconesGuiaControle[i+1];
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
                else if (controle)
                {
                    float alturaIcone = 14f * escala;
                    float larguraIcone = Mathf.Min(67f * escala, CostaPadBindings.LarguraIcone(teclasGuiaControle[i]) * escala * .72f);
                    Rect iconeArea = new(cartao.xMax - larguraIcone - 8f * escala, yy + escala, larguraIcone, alturaIcone);
                    int tamanhoFonte = teclaGuiaControle.fontSize;
                    teclaGuiaControle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10f * escala));
                    CostaPadBindings.DesenharIcone(iconeArea, teclasGuiaControle[i], teclaGuiaControle);
                    teclaGuiaControle.fontSize = tamanhoFonte;
                }
                else
                {
                    GUI.color = contraste ? Color.white : new Color(.70f, .95f, .89f);
                    GUI.Label(new Rect(cartao.xMax - 75f * escala, yy, 67f * escala, 16f * escala),
                        teclasGuiaControle[i], teclaGuiaControle);
                }
            }
            GUI.color = anterior;

            void Adicionar(Dica dica)
            {
                switch (dica)
                {
                    case Dica.Usar: Linha(L("Interact","Interagir"),usar,Controle.Use);break;
                    case Dica.Agachar: Linha(L("Crouch","Agachar"),
                        controle ? padBindings.Name(9) : bindings.NameByKey("Crouch"),Controle.Crouch);break;
                    case Dica.Mirar: Linha(L("Aim","Mirar"),
                        controle ? segundo ? lt : padBindings.Name(6) : bindings.NameByKey("Aim"),Controle.Aim);break;
                    case Dica.Atirar: Linha(L("Fire","Atirar"),
                        controle ? segundo ? rt : padBindings.Name(5) : bindings.NameByKey("Shoot"),Controle.Fire);break;
                    case Dica.Recarregar: Linha(segundo ? L("Reload / use","Recarregar/usar") : L("Reload","Recarregar"),
                        controle ? segundo ? usar : padBindings.Name(4) : bindings.Name(4),Controle.Reload);break;
                    case Dica.Sair: Linha(L("Exit vehicle","Sair do veículo"),sair,Controle.Use);break;
                    case Dica.Frear: Linha(L("Brake","Frear"),freio,Controle.Jump);break;
                }
            }

            void Linha(string acao, string tecla, Controle icone)
            {
                acoesGuiaControle[linhas] = acao;
                teclasGuiaControle[linhas] = tecla;
                iconesGuiaControle[linhas++] = icone;
            }
        }

    }
}
