using System;
using C = CostaLivre.CostaChaveLocalizadora;
int n=0;
void Check(bool ok){n++;if(!ok)throw new Exception($"check {n}");}
for(int x=-310;x<=310;x++)
for(int z=-310;z<=310;z++)
{
    float dx=x/10f,dz=z/10f;
    float d=dx*dx+dz*dz;
    Check(C.Proximo(dx,0,dz,0)==(d>=9&&d<=900));
}
Check(C.Proximo(3f,4f,0f,-.25f));
Check(!C.Proximo(3f,4.01f,0f,.25f));
Check(!C.Proximo(3f,0f,0f,.251f));
Check(!C.Proximo(float.NaN,0f,0f,0f));
foreach(bool conforto in new[]{true,false})
foreach(int fps in new[]{20,30,60,90,120,144})
{
    int anterior=0, picos=0;
    for(int i=0;i<=fps*4;i++)
    {
        float t=i/(float)fps;
        int valor=C.Nivel(t,conforto);
        Check(valor>=0 && valor<=(conforto?3:8));
        if(t<=.301f)Check(valor>=anterior);
        if(t>=C.Duracao-.46f)Check(valor<=anterior);
        if(t>=.30f&&t<=C.Duracao-.46f)Check(valor==(conforto?3:8));
        if(valor>0&&anterior==0)picos++;
        anterior=valor;
    }
    Check(picos==1 && anterior==0);
}
Check(C.Nivel(float.NaN,false)==0 && C.Nivel(-.01f,false)==0 && C.Nivel(C.Duracao,false)==0);
Console.WriteLine($"{n} targeted car locator assertions passed.");
