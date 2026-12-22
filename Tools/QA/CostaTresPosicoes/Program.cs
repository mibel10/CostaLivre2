using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool b) { n++; if(!b) throw new Exception($"Check {n}"); }
    static void Main() {
        for(int mask=0;mask<8;mask++)
        {
            var a=new CostaTresPosicoes();
            for(int i=0;i<3;i++)
            {
                var p=a.Ponto;
                Eq(p.X>54.5f && p.X<65.5f && p.Z>100.5f && p.Z<115.5f);
                Eq(p.Ritmo>0 && p.Largura>0 && p.Largura<1);
                for(int x=0;x<=10000;x++)
                    Eq(a.Acertou(x/10000f) == (Math.Abs(x/10000f-p.Centro)<=p.Largura*.5f));
                Eq(!a.Acertou(float.NaN)); Eq(!a.Acertou(float.PositiveInfinity));
                Eq(a.Registrar((mask & 1<<i)!=0));
            }
            Eq(a.Completo && a.Tentadas==3);
            int acertos=(mask&1) + ((mask >> 1)&1) + ((mask>>2)&1);
            Eq(a.Cestas==acertos); Eq(!a.Acertou(a.Ponto.Centro));
            Eq(!a.Registrar(true) && a.Cestas==acertos);
        }
        Console.WriteLine($"{n} three-point court checks passed");
    }
}
