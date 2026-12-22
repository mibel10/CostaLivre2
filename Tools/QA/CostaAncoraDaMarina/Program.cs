using System;
using A = CostaLivre.CostaAncoraDaMarina;
int n=0;
void Check(bool ok){n++;if(!ok)throw new Exception($"check {n}");}
for (int x=885;x<=1340;x++)
for (int z=415;z<=775;z++)
{
    bool espera=x>=940&&x<=1270&&z>=440&&z<=750;
    Check(A.PodeBaixar(x/10f,z/10f,0f)==espera);
    if(espera)
    {
        Check(A.PodeBaixar(x/10f,z/10f,.62f));
        Check(A.PodeManter(x/10f+.06f,z/10f+.06f,.50f));
    }
}
Check(!A.PodeBaixar(112f,58f,float.NaN));
Check(!A.PodeBaixar(112f,58f,.63f));
Check(!A.PodeBaixar(112f,58f,-.63f));
Check(!A.PodeManter(112f,58f,.68f));
foreach (int fps in new[]{20,24,30,45,60,90,120,144})
foreach (float eixo in new[]{-.98f,-.43f,.43f,.98f})
{
    A a=default;
    Check(!a.Segurar(0,0,1f/fps));
    a.Baixar();
    for(int i=0;i<fps;i++) Check(a.Segurar(eixo,.03f,1f/fps));
    for(int i=0;i<fps/20;i++) Check(a.Segurar(0,0,1f/fps));
    Check(a.Segurar(eixo,0,1f/fps));
    for(int i=0;i<fps/3;i++) Check(a.Segurar(.06f,.05f,1f/fps));
    for(int i=0;i<fps;i++) Check(a.Segurar(.30f,.30f,1f/fps));
    Check(!a.Segurar(0,eixo,1f/fps));
    Check(!a.Baixada);
    a.Baixar();
    Check(a.Segurar(float.NaN,0,1f/fps));
    a.Recolher();
    Check(!a.Baixada);
}
Console.WriteLine($"{n} targeted anchor assertions passed.");
