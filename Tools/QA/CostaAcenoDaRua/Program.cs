using System;
using CostaLivre;
using A = CostaLivre.CostaAcenoDaRua;
int n=0;
void Check(bool b){n++;if(!b)throw new Exception($"case {n}");}
foreach(CostaCitizenActivity kind in Enum.GetValues<CostaCitizenActivity>())
for(int i=-100;i<=100;i++)
{
    float v=i/100f;
    Check(A.Convidativo(kind,v)==((kind is CostaCitizenActivity.Leisure or CostaCitizenActivity.Sheltered) && Math.Abs(i)<=68));
}
for(int j=0;j<360;j++)
for(int d=10;d<=350;d++)
{
    float a=j*MathF.PI/180f;
    float x=MathF.Sin(a)*d/100f, z=MathF.Cos(a)*d/100f;
    float score=A.DistanciaElegivel(x,0f,z,0f,1f);
    if(d>=66&&d<=274) Check(float.IsFinite(score)==(MathF.Cos(a)>=.65f));
    else if(d<64||d>276) Check(float.IsPositiveInfinity(score));
}
Check(float.IsPositiveInfinity(A.DistanciaElegivel(0f,.7f,1.5f,0f,1f)));
Check(float.IsPositiveInfinity(A.DistanciaElegivel(0f,0f,1.5f,0f,.1f)));
Check(float.IsPositiveInfinity(A.DistanciaElegivel(float.NaN,0f,1.5f,0f,1f)));
float last=0f;
for(int i=0;i<=1000;i++)
{
    float t=i/1000f,w=A.Peso(t);
    Check(w>=0 && w<=1.00001f);
    if(t<.23f)Check(w>=last);
    if(t>.76f)Check(w<=last);
    last=w;
}
Check(A.Peso(0f)==0 && A.Peso(1f)==0 && A.Peso(float.NaN)==0);
Check(A.Peso(.5f)==1f && A.Atraso+A.Duracao<A.Espera);
Console.WriteLine($"{n} targeted resident-greeting assertions passed.");
