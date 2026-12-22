using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaBoliche22
    {
        private GUISkin peleDosRotulos;
        private GUIStyle rotulos;
        private static readonly float[] marcasDaPista={.17f,.32f,.47f,.62f,.77f,.92f};

        internal void Atualizar()
        {
            if (!Ativo || !Application.isFocused) return;
            var pad=CostaUi.MenuPad;
            bool acao=Keyboard.current?.spaceKey.wasPressedThisFrame==true ||
                pad?.buttonSouth.wasPressedThisFrame==true;
            bool sair=Keyboard.current?.escapeKey.wasPressedThisFrame==true ||
                pad?.buttonEast.wasPressedThisFrame==true;
            if (CostaTouch.Available && Touchscreen.current!=null)
                foreach (var t in Touchscreen.current.touches)
                {
                    if (!t.press.wasPressedThisFrame) continue;
                    var p=CostaTouch.ScreenPoint(t.position.ReadValue());
                    RegistrarClique(p,ref sair,ref acao);
                }
            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                var p=CostaTouch.ScreenPoint(Mouse.current.position.ReadValue());
                RegistrarClique(p,ref sair,ref acao);
            }
            if (sair){Cancelar();return;}
            if (acao && PodeAcionar) Acionar();
            if (AvancaAposImpacto(impactoRestante)) Passo(Time.unscaledDeltaTime);
            AtualizarVisual(Time.unscaledDeltaTime);
        }

        private void RegistrarClique(Vector2 ponto,ref bool sair,ref bool acao)
        {
            var painel=Painel();
            if (RectDe(painel.Sair).Contains(ponto)) sair=true;
            else if (RectDe(painel.Acao).Contains(ponto)) acao=true;
        }

        private AreaBoliche Painel()
        {
            var safe=SafeAreaFitter.Current;
            Rect s=safe.Area;
            return Posicionar(s.xMin, Screen.height-s.yMax, s.width, s.height, safe.Scale,
                cameraBoliche != null, CostaTouch.Available);
        }
        private static Rect RectDe(AreaBoliche p)=>new(p.X,p.Y,p.W,p.H);
        private static void Box(Rect r,Color c)
        {
            Color ant=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=ant;
        }
        private void Txt(Rect r,string s,int size,Color cor,TextAnchor align=TextAnchor.MiddleLeft)
        {
            if(rotulos==null || peleDosRotulos!=GUI.skin)
            {
                peleDosRotulos=GUI.skin;
                rotulos=new GUIStyle(peleDosRotulos.label){fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};
            }
            if(rotulos.fontSize!=size) rotulos.fontSize=size;
            if(rotulos.alignment!=align) rotulos.alignment=align;
            rotulos.normal.textColor=cor;GUI.Label(r,s,rotulos);
        }
        private string DicaSair() => CostaUi.DicasDeToque ? L("Exit","Sair") :
            CostaUi.DicasDeControle ? L("B · Exit","B · Sair") : L("Esc · Exit","Esc · Sair");
        private bool PodeAcionar => AvancaAposImpacto(impactoRestante) && Estado!=Fase.Bola;
        private Color CorDoBotao => PodeAcionar ? new(.17f,.42f,.35f) : new(.19f,.24f,.25f);
        private string DicaAcao()
        {
            if (!PodeAcionar) return L("Wait…","Aguarde…");
            string acao=Estado switch {
                Fase.Resultado=>L("Again","Repetir"),Fase.Mira=>L("Lock aim","Fixar mira"),
                Fase.Forca=>L("Throw","Lançar"),_=>L("Rolling…","Rolando…") };
            return CostaUi.DicasDeToque ? acao : (CostaUi.DicasDeControle ? "A · " : L("Space · ","Espaço · "))+acao;
        }

        private string PlacarDasSobras() => Estado == Fase.Resultado
            ? L($"Cleared {AcertosDoTreino}/{TotalDeSobras} setups", $"Limpou {AcertosDoTreino}/{TotalDeSobras} sobras")
            : L($"Setup {Rodada}/{TotalDeSobras} · One ball", $"Sobra {Rodada}/{TotalDeSobras} · Uma bola");

        private void DesenharCompacto(AreaBoliche area)
        {
            Rect p=RectDe(area);
            Color claro=new(.92f,.94f,.90f), acento=new(.45f,.85f,.68f);
            Box(p,new Color(.025f,.055f,.07f,.88f));
            int fs=Mathf.Max(8,Mathf.RoundToInt(Mathf.Min(p.width/24f,p.height/9f)));
            Txt(RectDe(area.Faixa(.04f,.025f,.92f,.16f)),Treino ? L("SPARE PRACTICE","TREINO DE SOBRAS") : L("COASTAL BOWLING","BOLICHE DA COSTA"),fs+1,claro);
            string placar=Treino ? PlacarDasSobras() : Estado==Fase.Resultado ? L($"Final · {Total} pins",$"Final · {Total} pinos") :
                L($"Frame {Rodada}/5 · Ball {Jogada}/2 · {Total} pins",$"Rodada {Rodada}/5 · Bola {Jogada}/2 · {Total} pinos");
            Txt(RectDe(area.Faixa(.04f,.19f,.92f,.15f)),placar,fs,acento);
            string dica=Estado switch {
                Fase.Mira=>L("Choose direction","Escolha a direção"),
                Fase.Forca=>L($"Power · {Mathf.RoundToInt(Forca*100)}%",$"Força · {Mathf.RoundToInt(Forca*100)}%"),
                Fase.Bola=>L("Ball rolling...","Bola rolando..."),
                _=>L("Play again or exit","Jogar de novo ou sair") };
            Txt(RectDe(area.Faixa(.04f,.35f,.92f,.15f)),dica,fs,claro);
            float v=Estado==Fase.Forca ? Forca : Mathf.InverseLerp(-.72f,.72f,Mira);
            Rect barra=RectDe(area.Faixa(.04f,.56f,.92f,.05f));
            Box(barra,new Color(.16f,.23f,.22f));
            Box(new Rect(barra.x,barra.y,barra.width*Mathf.Clamp01(v),barra.height),acento);
            var sair=RectDe(area.Sair);var botao=RectDe(area.Acao);
            Box(sair,new Color(.17f,.22f,.25f)); Box(botao,CorDoBotao);
            Txt(sair,DicaSair(),fs,claro,TextAnchor.MiddleCenter);
            Txt(botao,DicaAcao(),fs,claro,TextAnchor.MiddleCenter);
        }
        internal void Desenhar()
        {
            // Este painel não usa GUI.Button: os cliques são tratados em Update.
            if(!Ativo || Event.current.type!=EventType.Repaint)return;
            var area=Painel();
            if (cameraBoliche != null) { DesenharCompacto(area); return; }
            var p=RectDe(area);Color claro=new(.92f,.94f,.90f), acento=new(.45f,.85f,.68f);
            Box(p,new Color(.025f,.055f,.07f,.97f));
            float esc=Mathf.Min(p.width/660f,p.height/440f);
            int fs=Mathf.Max(8,Mathf.RoundToInt(18*esc)), titulo=Mathf.Max(9,Mathf.RoundToInt(23*esc));
            Txt(RectDe(area.Faixa(.035f,.02f,.93f,.075f)),Treino ? L("SPARE PRACTICE","TREINO DE SOBRAS") : L("COASTAL BOWLING · 5 FRAMES","BOLICHE DA COSTA · 5 RODADAS"),titulo,claro);
            string placar=Treino ? PlacarDasSobras() : Estado==Fase.Resultado ? L($"Final · {Total} pins", $"Final · {Total} pinos") :
                L($"Frame {Rodada}/5  ·  Ball {Jogada}/2  ·  {Total} pins",$"Rodada {Rodada}/5  ·  Bola {Jogada}/2  ·  {Total} pinos");
            Txt(RectDe(area.Faixa(.035f,.10f,.93f,.06f)),placar,fs,acento);
            float px=p.x+p.width*.16f, pw=p.width*.68f, py=p.y+p.height*.18f, ph=p.height*.44f;
            Box(new Rect(px,py,pw,ph),new Color(.34f,.23f,.14f));
            Box(new Rect(px+pw*.045f,py+4*esc,pw*.91f,ph-8*esc),new Color(.69f,.50f,.30f));
            foreach(var z in marcasDaPista)
                Box(new Rect(px+pw*z,py,1,ph),new Color(.42f,.29f,.18f,.55f));
            for(int i=0;i<10;i++) if((pinos&(1<<i))!=0)
            {
                var v=posicoes[i];float x=px+pw*(.5f+v.x*.68f), y=py+ph*v.y*.58f;
                Box(new Rect(x-5*esc,y-8*esc,10*esc,16*esc),claro);
                Box(new Rect(x-5*esc,y-4*esc,10*esc,3*esc),new Color(.9f,.25f,.20f));
            }
            float bx= Estado==Fase.Bola ? bolaX : Mira;
            float by= Estado==Fase.Bola ? Mathf.Lerp(.88f,.48f,Mathf.Clamp01(tempo/1.05f)) : .88f;
            float xx=px+pw*(.5f+bx*.46f), yy=py+ph*by;
            Box(new Rect(xx-7*esc,yy-7*esc,14*esc,14*esc),new Color(.19f,.66f,.75f));
            string dica=Estado switch
            {
                Fase.Mira=>L("Choose direction","Escolha a direção"),
                Fase.Forca=>L($"Choose power · {Mathf.RoundToInt(Forca*100)}%", $"Escolha a força · {Mathf.RoundToInt(Forca*100)}%"),
                Fase.Bola=>L("Ball rolling...","Bola rolando..."),
                _=>L("Play again or exit","Jogar de novo ou sair")
            };
            Txt(RectDe(area.Faixa(.035f,.65f,.93f,.08f)),dica,fs,claro);
            var sair=RectDe(area.Sair);var botao=RectDe(area.Acao);
            Box(sair,new Color(.17f,.22f,.25f));Box(botao,CorDoBotao);
            Txt(sair,DicaSair(),fs,claro,TextAnchor.MiddleCenter);
            Txt(botao,DicaAcao(),fs,claro,TextAnchor.MiddleCenter);
        }
    }
}
