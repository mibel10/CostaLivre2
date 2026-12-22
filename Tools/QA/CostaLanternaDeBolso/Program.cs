using System;
using L = CostaLivre.CostaLanternaDeBolso;
int n=0;
void C(bool pass){n++;if(!pass)throw new Exception($"test {n}");}
for(int budget=0;budget<=12;budget++)
for(int pressao=0;pressao<=4;pressao++)
foreach(bool ram in new[]{false,true})
    C(L.Orcamento(budget,pressao,ram)==(budget>0 && pressao<=1 && !ram));
foreach(bool leve in new[]{false,true})
foreach(bool conforto in new[]{false,true})
foreach(int fps in new[]{20,30,60,90,120,144})
{
    float antes=0f;
    for(int i=0;i<=fps*96;i++)
    {
        float t=i/(float)fps, luz=L.Intensidade(t,leve,conforto);
        C(luz >= 0 && luz<=(leve?1.22f:1.72f));
        if(t<.33f)C(luz>=antes);
        if(t>L.Duracao-.65f)C(luz<=antes);
        if(t>=L.Duracao)C(luz==0);
        if(t>1&&t<94)C(luz==(leve?1.22f:1.72f)*(conforto?.62f:1f));
        antes=luz;
    }
}
C(L.Alcance(true)<L.Alcance(false));
C(L.LimitarPelaParede(3.7f,1.15f)<1.2f);
C(L.LimitarPelaParede(3.7f,float.PositiveInfinity)==3.7f);
C(L.LimitarPelaParede(3.7f,0f)==.16f);
C(L.LimitarPelaParede(3.7f,20f)==3.7f);
C(L.Intensidade(float.NaN,false,false)==0);
foreach(bool economia in new[]{false,true})
foreach(bool leve in new[]{false,true})
foreach(bool conforto in new[]{false,true})
foreach(int fps in new[]{20,30,60,120})
{
    float usado=0f, dt=1f/fps, dura=L.DuracaoAtual(economia);
    for(int f=0;f<fps*180;f++)
    {
        bool acesa=f%400<300;
        float anterior=usado;
        usado=L.Consumir(usado,dt,acesa,economia);
        C(usado>=anterior&&usado<=dura);
        if(!acesa)C(usado==anterior);
        float luz=L.Intensidade(usado,leve,conforto,economia);
        C(luz>=0f&&luz<=(leve?1.22f:1.72f)*(economia?.60f:1f));
        if(usado>=dura)C(luz==0f);
    }
    C(L.Consumir(usado,float.NaN,true,economia)==usado);
    C(L.Alcance(leve,true)<L.Alcance(leve,false));
}
C(L.DuracaoAtual(true)==150f && L.DuracaoAtual(false)==95f);
Console.WriteLine($"{n} targeted pocket-flashlight assertions passed.");
