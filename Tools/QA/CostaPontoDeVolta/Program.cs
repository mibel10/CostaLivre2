using System;
using V = CostaLivre.CostaPontoDeVolta;
int n=0;
void Check(bool ok){n++;if(!ok)throw new Exception($"case {n}");}
for(int x=-70;x<=70;x++)
for(int z=-70;z<=70;z++)
for(int y=-75;y<=75;y+=5)
{
    float dx=x/100f, dz=z/100f, dy=y/100f;
    if(x*x+z*z!=55*55)
        Check(V.MesmoPiso(dx,dy,dz)==(Math.Abs(y)<=42 && x*x+z*z<55*55));
    Check(V.JaChegou(dx,dy,dz)==(Math.Abs(y)<=65));
}
Check(!V.MesmoPiso(float.NaN,0,0));
Check(!V.MesmoPiso(0,float.PositiveInfinity,0));
Check(!V.JaChegou(3.01f,0,0));
Check(V.JaChegou(3f,0,0));
foreach(bool tem in new[]{false,true})
foreach(bool gps in new[]{false,true})
foreach(bool objetivo in new[]{false,true})Check(V.PodeTrazerGps(tem,gps,objetivo)==(tem&&!gps&&!objetivo));
// The return marker must not disappear from the floor above/below.
for(int y=-200;y<=200;y++)
{
    float dy=y/100f;
    Check(V.JaChegou(0,dy,0)==(Math.Abs(y)<=65));
}
Console.WriteLine($"{n} targeted return-point assertions passed.");
