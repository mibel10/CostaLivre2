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
Console.WriteLine($"{n} targeted street weather assertions passed.");
