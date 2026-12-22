using System;
using P = CostaLivre.CostaPortaDoEntreposto;
int n=0;
void C(bool ok){n++;if(!ok)throw new Exception($"check {n}");}
foreach(int fps in new[]{20,24,30,45,60,90,120,144})
{
    P p=default;
    float t=10f;
    p.Alternar(t);
    C(p.Bloqueia&&p.QuerAbrir);
    for(int i=1;i<fps;i++)
    {
        float old=p.Fracao;
        p.Avancar(t+i/(float)fps,1f/fps,true,false);
        C(p.Fracao>=old && p.Fracao<=1);
        if(p.Fracao<1f) C(p.Bloqueia);
    }
    C(p.Fracao==1f&&!p.Bloqueia);
    C(!p.ChecarFechamento(11f,true)&&p.ChecarFechamento(26f,true));
    p.PedirFechar();
    for(int i=0;i<fps*2;i++)
    {
        p.Avancar(25f+i/(float)fps,1f/fps,false,true);
        C(!p.Bloqueia&&p.Fracao==1);
    }
    p.Avancar(28,.05f,false,false);
    C(!p.Bloqueia&&p.Fracao<1f&&p.Fracao>0);
    p.Avancar(28.05f,.05f,false,true);
    C(!p.Bloqueia&&p.Fracao==1f);
    for(int i=0;i<fps;i++)p.Avancar(29f+i/(float)fps,1f/fps,false,false);
    C(p.Fechada&&p.Bloqueia);
    p.Resgatar(31f);
    C(!p.Bloqueia&&p.Fracao==1f);
}
// A soleira do pátio externo (46.6 + 5.6), o piso coberto (51.9..62.7)
// e os dois antigos corredores conservam suas dimensões no modelo fixo.
C(46.6f+5.6f > P.ZRelativo && P.ZRelativo==51.9f);
C(P.X - P.Largura*.5f >33.5f && P.X+P.Largura*.5f <36f && P.Largura>1.5f);
C(P.X+P.Largura*.5f <37.12f-.32f && P.X-P.Largura*.5f >31.5f);
C(P.Perto(0f,0f,.9f)&&P.Perto(0f,0f,-.9f)&&!P.Perto(0f,0f,.1f));
C(P.CorpoNoBatente(.95f,.05f,.44f)&&!P.CorpoNoBatente(1.14f,0f,0f));
Console.WriteLine($"{n} targeted Calado side-door assertions passed.");
