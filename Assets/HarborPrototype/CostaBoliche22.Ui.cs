using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaBoliche22
    {
        internal void Atualizar()
        {
            if (!Ativo) return;
            bool acao=Keyboard.current?.spaceKey.wasPressedThisFrame==true ||
                CostaUi.MenuPad?.buttonSouth.wasPressedThisFrame==true;
            bool sair=Keyboard.current?.escapeKey.wasPressedThisFrame==true ||
                CostaUi.MenuPad?.buttonEast.wasPressedThisFrame==true;
            if (CostaTouch.Available && Touchscreen.current!=null)
                foreach (var t in Touchscreen.current.touches)
                {
                    if (!t.press.wasPressedThisFrame) continue;
                    var p=CostaTouch.ScreenPoint(t.position.ReadValue());
                    if (Sair(Painel()).Contains(p)) sair=true;
                    else if (Botao(Painel()).Contains(p))acao=true;
                }
            if (Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                var p=CostaTouch.ScreenPoint(Mouse.current.position.ReadValue());
                if (Sair(Painel()).Contains(p)) sair=true;
                else if (Botao(Painel()).Contains(p)) acao=true;
            }
            if (sair){Cancelar();return;}
            if (acao && impactoRestante <= 0f) Acionar();
            Passo(Time.unscaledDeltaTime);
            AtualizarVisual(Time.unscaledDeltaTime);
        }
        private Rect Painel()
        {
            Rect s=Screen.safeArea;
            if (cameraBoliche != null) { float cw=Mathf.Min(s.width*.48f,340f), ch=Mathf.Min(s.height*.40f,190f); return new Rect(s.xMax-cw-8,Screen.height-s.yMax+8,cw,ch); }
            float w=Mathf.Min(s.width*.94f,660f), h=Mathf.Min(s.height*.88f,440f);
            return new(s.center.x-w*.5f, Screen.height-s.center.y-h*.5f,w,h);
        }
        private static Rect Sair(Rect p)=>new(p.x+p.width*.04f,p.yMax-p.height*.16f,p.width*.25f,p.height*.12f);
        private static Rect Botao(Rect p)=>new(p.x+p.width*.39f,p.yMax-p.height*.16f,p.width*.57f,p.height*.12f);
        private static void Box(Rect r,Color c)
        {
            Color ant=GUI.color;GUI.color=c;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=ant;
        }
        private static void Txt(Rect r,string s,int size,Color cor,TextAnchor align=TextAnchor.MiddleLeft)
        {
            var st=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=FontStyle.Bold,alignment=align,clipping=TextClipping.Clip};
            st.normal.textColor=cor;GUI.Label(r,s,st);
        }
        private string PlacarDasSobras() => Estado == Fase.Resultado
            ? L($"Cleared {AcertosDoTreino}/{TotalDeSobras} setups", $"Limpou {AcertosDoTreino}/{TotalDeSobras} sobras")
            : L($"Setup {Rodada}/{TotalDeSobras} · One ball", $"Sobra {Rodada}/{TotalDeSobras} · Uma bola");

        private void DesenharCompacto()
        {
            Rect p=Painel();
            Color claro=new(.92f,.94f,.90f), acento=new(.45f,.85f,.68f);
            Box(p,new Color(.025f,.055f,.07f,.88f));
            int fs=Mathf.Clamp(Mathf.RoundToInt(p.width/27f),11,16);
            Txt(new Rect(p.x+10,p.y+4,p.width-20,23),Treino ? L("SPARE PRACTICE","TREINO DE SOBRAS") : L("COASTAL BOWLING","BOLICHE DA COSTA"),fs+1,claro);
            string placar=Treino ? PlacarDasSobras() : Estado==Fase.Resultado ? L($"Final · {Total} pins",$"Final · {Total} pinos") :
                L($"Frame {Rodada}/5 · Ball {Jogada}/2 · {Total} pins",$"Rodada {Rodada}/5 · Bola {Jogada}/2 · {Total} pinos");
            Txt(new Rect(p.x+10,p.y+28,p.width-20,22),placar,fs,acento);
            string dica=Estado switch {
                Fase.Mira=>L("Choose direction","Escolha a direção"),
                Fase.Forca=>L($"Power · {Mathf.RoundToInt(Forca*100)}%",$"Força · {Mathf.RoundToInt(Forca*100)}%"),
                Fase.Bola=>L("Ball rolling...","Bola rolando..."),
                _=>L("Play again or exit","Jogar de novo ou sair") };
            Txt(new Rect(p.x+10,p.y+52,p.width-20,22),dica,fs,claro);
            float v=Estado==Fase.Forca ? Forca : Mathf.InverseLerp(-.72f,.72f,Mira);
            Rect barra=new(p.x+10,p.y+78,p.width-20,7);
            Box(barra,new Color(.16f,.23f,.22f));
            Box(new Rect(barra.x,barra.y,barra.width*Mathf.Clamp01(v),barra.height),acento);
            var sair=Sair(p);var botao=Botao(p);
            Box(sair,new Color(.17f,.22f,.25f)); Box(botao,new Color(.17f,.42f,.35f));
            Txt(sair,L("B / Esc","B / Esc"),fs,claro,TextAnchor.MiddleCenter);
            Txt(botao,Estado==Fase.Resultado?L("A / Space: Again","A / Espaço: Repetir"):
                L("A / Space: Confirm","A / Espaço: Confirmar"),fs,claro,TextAnchor.MiddleCenter);
        }
        internal void Desenhar()
        {
            if(!Ativo)return;
            if (cameraBoliche != null) { DesenharCompacto(); return; }
            var p=Painel();Color claro=new(.92f,.94f,.90f), acento=new(.45f,.85f,.68f);
            Box(p,new Color(.025f,.055f,.07f,.97f));
            float esc=Mathf.Clamp(p.width/660f,.65f,1f);
            int fs=Mathf.RoundToInt(18*esc), titulo=Mathf.RoundToInt(23*esc);
            Txt(new Rect(p.x+18,p.y+8,p.width-36,31),Treino ? L("SPARE PRACTICE","TREINO DE SOBRAS") : L("COASTAL BOWLING · 5 FRAMES","BOLICHE DA COSTA · 5 RODADAS"),titulo,claro);
            string placar=Treino ? PlacarDasSobras() : Estado==Fase.Resultado ? L($"Final · {Total} pins", $"Final · {Total} pinos") :
                L($"Frame {Rodada}/5  ·  Ball {Jogada}/2  ·  {Total} pins",$"Rodada {Rodada}/5  ·  Bola {Jogada}/2  ·  {Total} pinos");
            Txt(new Rect(p.x+18,p.y+39,p.width-36,24),placar,fs,acento);
            float px=p.x+p.width*.16f, pw=p.width*.68f, py=p.y+75, ph=p.height*.52f;
            Box(new Rect(px,py,pw,ph),new Color(.34f,.23f,.14f));
            Box(new Rect(px+pw*.045f,py+4,pw*.91f,ph-8),new Color(.69f,.50f,.30f));
            foreach(var z in new[]{.17f,.32f,.47f,.62f,.77f,.92f})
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
            Txt(new Rect(p.x+18,p.y+ph+80,p.width-36,25),dica,fs,claro);
            var sair=Sair(p);var botao=Botao(p);
            Box(sair,new Color(.17f,.22f,.25f));Box(botao,new Color(.17f,.42f,.35f));
            Txt(sair,L("B / Esc: Exit","B / Esc: Sair"),fs,claro,TextAnchor.MiddleCenter);
            Txt(botao,Estado==Fase.Resultado?L("A / Space: Again","A / Espaço: Repetir"):
                L("A / Space: Confirm","A / Espaço: Confirmar"),fs,claro,TextAnchor.MiddleCenter);
        }
    }
}
