using System;
using CostaLivre;
static class Program
{
    static int n;
    static void E(bool v) { n++; if(!v)throw new Exception("Check " + n); }
    static void Main()
    {
        for(int g=-2;g<=102;g++)
        for(int w=-2;w<=102;w++)
        for(int d=-2;d<=102;d++)
        {
            bool want = g>=22&&g<=100&&w>=0&&w<=65&&d>=0&&d<=60;
            int p=CostaProntidaoDaGaragem.Nota(g/100f,w/100f,d/100f,0,200,true);
            E((p>=0)==want);
        }
        E(CostaProntidaoDaGaragem.Nota(.25f,.64f,.55f,0,625,true) >
            CostaProntidaoDaGaragem.Nota(1f,0f,0f,0,626,true));
        E(CostaProntidaoDaGaragem.Nota(.9f,.1f,0f,0,626,true) >
            CostaProntidaoDaGaragem.Nota(.6f,.2f,.1f,0,626,true));
        E(CostaProntidaoDaGaragem.Nota(1f,0f,0f,.31f,0,true)==-1);
        E(CostaProntidaoDaGaragem.Nota(1f,0f,0f,0,0,false)==-1);
        E(CostaProntidaoDaGaragem.Nota(float.NaN,0f,0f,0,0,true)==-1);
        E(CostaProntidaoDaGaragem.Nota(1f,0f,0f,0,float.PositiveInfinity,true)==-1);
        Console.WriteLine($"{n} garage suggestion checks passed");
    }
}
