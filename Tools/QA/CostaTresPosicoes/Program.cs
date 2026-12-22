using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool b) { n++; if(!b) throw new Exception($"Check {n}"); }
    static void Main() {
        Eq(CostaTresPosicoes.QuadraAceita("minigame_basket")&&CostaTresPosicoes.QuadraAceita("minigame_basket_mare"));
        Eq(!CostaTresPosicoes.QuadraAceita(null)&&!CostaTresPosicoes.QuadraAceita("minigame_fish"));
        foreach(bool mare in new[]{false,true})
        for(int mask=0;mask<8;mask++)
        {
            var a=new CostaTresPosicoes();
            a.Iniciar(mare);
            Eq(a.Mare==mare);
            for(int i=0;i<3;i++)
            {
                var p=a.Ponto;
                Eq(a.PosicaoAtual==i+1&&(int)a.LadoAtual==i);
                if(i==1)Eq(mare?p.Z>-22.5f:p.X<60f);
                if(i==2)Eq(mare?p.Z<-22.5f:p.X>60f);
                Eq(mare?p.X>-109.3f&&p.X<-82.5f&&p.Z>-29.8f&&p.Z<-15.2f:
                    p.X>54.5f&&p.X<65.5f&&p.Z>100.5f&&p.Z<115.5f);
                if(mare)
                {
                    float cx=p.X-3.12f,cz=p.Z-.42f;
                    Eq(cx>-109.3f&&cx<-82.5f&&cz>-29.8f&&cz<-15.2f);
                    float distancia=MathF.Sqrt(MathF.Pow(p.X+81.84f,2)+MathF.Pow(p.Z+22.5f,2));
                    Eq(distancia>4f&&distancia<9f);
                }
                Eq(p.Ritmo>0 && p.Largura>0 && p.Largura<1);
                for(int x=0;x<=10000;x++)
                    Eq(a.Acertou(x/10000f) == (Math.Abs(x/10000f-p.Centro)<=p.Largura*.5f));
                Eq(!a.Acertou(float.NaN)); Eq(!a.Acertou(float.PositiveInfinity));
                Eq(a.Registrar((mask & 1<<i)!=0));
            }
            Eq(a.Completo && a.Tentadas==3 && a.PosicaoAtual==3);
            int acertos=(mask&1) + ((mask >> 1)&1) + ((mask>>2)&1);
            Eq(a.Cestas==acertos); Eq(!a.Acertou(a.Ponto.Centro));
            Eq(!a.Registrar(true) && a.Cestas==acertos);
        }
        Console.WriteLine($"{n} three-point court checks passed");
    }
}
