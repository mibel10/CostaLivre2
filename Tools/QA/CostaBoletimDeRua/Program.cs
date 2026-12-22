using System;
using B = CostaLivre.CostaBoletimDeRua;
int n=0;
void Check(bool a){n++;if(!a)throw new Exception($"case {n}");}
for(int i=0;i<B.Total;i++)
{
    var p=B.Parada(i);
    float x=p.x+B.DeslocamentoDoPoste(p.x),z=p.z+.85f;
    Check(B.Perto(x,p.y,z,1.22f)==i);
    Check(B.Perto(x,p.y+1.23f,z,1.22f)<0);
    Check(B.Perto(x+.99f,p.y,z,1.22f)==i);
    Check(B.Perto(x+1.4f,p.y,z,1.22f)<0);
    Check(B.Perto(x+1.4f,p.y,z,4.5f)==i);
}
Check(B.Perto(float.NaN,0f,0f,1.22f)<0);
float Rain(float h) => h>=13.5f && h<19f ? 1f : 0f;
for(int m=0;m<1440;m++)
{
    float h=m/60f+.0001f;
    bool wet=Rain(h)>0f;
    Check(B.ProximaMudanca(h,wet,Rain)==(wet?1140:810));
}
Check(B.ProximaMudanca(-.01f,false,Rain)<0);
Check(B.ProximaMudanca(24f,false,Rain)<0);
Check(B.ProximaMudanca(1f,false,_=>float.NaN)<0);
Check(B.ProximaMudanca(1f,false,_=>0f)<0);
Check(B.LeituraLocal(.25f,.22f) && !B.LeituraLocal(.75f,.28f));
Check(!B.Avisar(.02f,.01f,.80f) && B.Avisar(.02f,.01f,.82f));
Check(!B.Avisar(.2f,0f,2f) && !B.Avisar(.02f,float.PositiveInfinity,2f));
foreach(bool chegada in new[]{false,true})
foreach(float chuva in new[]{float.NaN,float.PositiveInfinity,-.2f,0f,.12f,.1201f,.45f,1f})
foreach(float inicio in new[]{float.PositiveInfinity,0f,.1f,1f})
foreach(float agora in new[]{float.NaN,.5f,.8f,1f,2f})
{
    bool cond=float.IsFinite(chuva)&&(chegada?chuva>B.LimiarSeco:chuva<=B.LimiarSeco);
    Check(B.CondicaoDoAviso(chuva,chegada)==cond);
    Check(B.Avisar(chuva,inicio,agora,chegada)==(cond&&float.IsFinite(inicio)&&float.IsFinite(agora)&&agora-inicio>=.8f));
}
Check(B.FimDaChuvaPrevista(810,Rain)==1140);
Check(B.FimDaChuvaPrevista(-1,Rain)<0);
Check(B.FimDaChuvaPrevista(1440,Rain)<0);
Check(B.FimDaChuvaPrevista(1200,h=>h>=20f||h<2f?1f:0f)==120);
Console.WriteLine($"{n} targeted street weather assertions passed.");
