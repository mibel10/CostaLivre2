using System;
using CostaLivre;
using A = CostaLivre.CostaAvisoDeFaixa;

int n=0;
void Check(bool a){n++;if(!a)throw new Exception($"case {n}");}
for (int i=0;i<A.Total;i++)
{
    var p=A.Ponto(i,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ);
    Check(A.Perto(p.x,.10f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,1.02f)==i);
    Check(A.Perto(p.x,.69f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,1.02f)<0);
    Check(A.Perto(p.x+1.07f,.10f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,1.02f)<0);
    Check(A.Perto(p.x+1.07f,.10f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,2.12f)==i);
}
for (int frame=-24000;frame<=24000;frame++)
{
    float fase=CostaFluxoViario.Fase(CostaVidaDaOrla.IndiceSinal, frame/60d);
    bool announce=A.PodeAnunciar(CostaFluxoViario.Pedestre(fase),CostaFluxoViario.Pedestre(fase+A.MargemVerde));
    Check(announce==(fase>=39f && fase<47.5f));
    if (announce)
    {
        Check(CostaVidaDaOrla.CorSolo(fase,false)==0);
        Check(CostaVidaDaOrla.CorSolo(fase,true)==0);
    }
}
Check(!A.DentroDoPrazo(1f,2f));
Check(A.DentroDoPrazo(1f,1f));
Check(A.DentroDoPrazo(65.9f,1f));
Check(!A.DentroDoPrazo(66f,1f));
Check(!A.DentroDoPrazo(float.PositiveInfinity,1f));
Console.WriteLine($"{n} targeted crossing-chime assertions passed.");
