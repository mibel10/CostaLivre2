using System;
using A = CostaLivre.CostaApoioDaBandeja;
int n=0;
void Check(bool ok){n++;if(!ok)throw new Exception($"case {n}");}
for(int i=0;i<A.Total;i++)
{
    var pe=A.Pe(i); var shelf=A.Parapeito(i);
    Check(A.Perto(pe.x,pe.y,pe.z)==i);
    Check(Math.Abs(shelf.y-pe.y-.7675f)<.00001f);
    Check(A.Perto(pe.x,pe.y+.43f,pe.z)<0);
    Check(A.Perto(pe.x,pe.y,pe.z+.85f)<0);
    Check(A.Perto(pe.x,pe.y,pe.z+.70f)==i);
    Check(A.Perto(shelf.x,shelf.y,shelf.z)<0);
    A m=default;
    Check(!m.Ativo && !m.Abandonou(0,0,0,999f));
    m.Apoiar(i,150f);
    Check(m.Ativo && m.Indice==i);
    Check(!m.Abandonou(pe.x,pe.y,pe.z,204.99f));
    Check(m.Abandonou(pe.x,pe.y,pe.z,205f));
    Check(!m.Abandonou(pe.x+21.98f,pe.y,pe.z,151f));
    Check(m.Abandonou(pe.x+22.01f,pe.y,pe.z,151f));
    Check(m.Abandonou(pe.x,pe.y,pe.z,149f));
    m.Recolher();
    Check(!m.Ativo);
    for(int a=-90;a<=90;a++)
    for(int b=-90;b<=90;b++)
    {
        if(Math.Abs(a*a+b*b-82*82)<18)continue;
        Check((A.Perto(pe.x+a/100f,pe.y,pe.z+b/100f)==i)==(a*a+b*b<82*82));
    }
}
A ruim=default;
ruim.Apoiar(12,0);Check(!ruim.Ativo);
ruim.Apoiar(0,float.NaN);Check(!ruim.Ativo);
Check(A.Perto(float.NaN,1.2f,-33f)<0);
var bandeja = new CostaLivre.CostaBandejaDoMorro();
bandeja.Iniciar();
Check(bandeja.Avancar(.06f,0,0,true)==CostaLivre.CostaBandejaDoMorro.Desfecho.Derramou);
bandeja.Avancar(.06f,6f,0,false);
int antesDosCopos = bandeja.Copos, antesDaGorjeta = bandeja.Gorjeta;
float antesDoRisco = bandeja.Risco;
A prot=default;
prot.Apoiar(0,10f);
bandeja.PausarAmostra();
for(int i=0;i<500;i++)Check(!prot.Abandonou(A.Pe(0).x,A.Pe(0).y,A.Pe(0).z,10f+i*.1f));
prot.Recolher();
bandeja.PausarAmostra();
Check(bandeja.Copos==antesDosCopos&&bandeja.Gorjeta==antesDaGorjeta&&bandeja.Risco==antesDoRisco);
Console.WriteLine($"{n} targeted tray-rest assertions passed.");
