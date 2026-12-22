using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool val) { n++; if(!val) throw new Exception("Check "+n); }
    static void Main()
    {
        for(int hz=12;hz<=240;hz++)
        {
            var r=new CostaVoltaNaRoda();
            double total=0;int guard=0;
            while(!r.Completa && guard++<30000)
            {
                float anterior=r.Progresso;
                float dt=r.Passo(1f/hz);
                Eq(r.Progresso>=anterior && r.Progresso<=1f);
                Eq(dt>0 && dt<=.08001f);
                total+=dt*CostaVoltaNaRoda.GrausPorSegundo;
            }
            Eq(r.Completa && Math.Abs(total-360)<.0001);
            Eq(r.Passo(1)==0f);
            Eq(r.Progresso==1f);
        }
        var h=new CostaVoltaNaRoda();
        Eq(h.Passo(float.NaN)==0);
        Eq(h.Passo(-1)==0);
        Eq(h.Passo(1)==.08f);
        Eq(CostaVoltaNaRoda.PodeEmbarcar(0,.2f,0));
        Eq(!CostaVoltaNaRoda.PodeEmbarcar(0,1f,0));
        Eq(!CostaVoltaNaRoda.PodeEmbarcar(1.8f,0,0));
        Eq(!CostaVoltaNaRoda.PodeEmbarcar(float.NaN,0,0));
        Eq(CostaVoltaNaRoda.Rumo(true)!=CostaVoltaNaRoda.Rumo(false));
        Eq(CostaVoltaNaRoda.Rumo(0)==CostaVoltaNaRoda.Rumo(false));
        Eq(CostaVoltaNaRoda.Rumo(1)==CostaVoltaNaRoda.Rumo(true));
        Eq(CostaVoltaNaRoda.Rumo(2)==310f);
        int vista=0;
        for(int j=1;j<=1000;j++){vista=CostaVoltaNaRoda.ProximaVista(vista);Eq(vista==j%3);}
        for(int x=36;x<=8192;x++){
            float w=CostaVoltaNaRoda.LarguraBotao(x);
            Eq(w>=0&&w<=88f&&12f+w<=x-12f-w);
            if(x>=212)Eq(w==88f);
        }
        Console.WriteLine($"{n} ferris-wheel rules checked");
    }
}
