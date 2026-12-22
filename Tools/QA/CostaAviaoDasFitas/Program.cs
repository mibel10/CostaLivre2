using System;
using CostaLivre;
static class Program
{
    static int n;
    static void E(bool b) { n++; if(!b)throw new Exception("Check "+n); }
    static void Main() {
        foreach(bool curto in new[]{true,false})
        for(int hz=20;hz<=240;hz++)
        for(int a=-15;a<=15;a++)
        {
            double ang=a*Math.PI/180;
            var m=new CostaAviaoDasFitas();
            E(m.Lançar((float)Math.Sin(ang),(float)Math.Cos(ang),curto));
            int frames=0;
            while(!m.Pousou && frames++<1000)
            {
                m.Avancar(1f/hz);
                var p=m.Posição;
                // Com origem a <= .78 m do eixo, permanece dentro da área livre
                // em frente às fitas; sem sair dos 13 m do parque.
                E(Math.Abs(p.X)+.78f<3.2f && p.Y>=.099f && p.Y<2f && p.Z>=0f && p.Z<=8.77f);
            }
            E(m.Pousou && frames<1000);
            if(a==0) E(m.ErroDoCentro(0,0)<1.2f);
            m.Recolher(); E(!m.Ativo && !m.Pousou);
        }
        var ruim=new CostaAviaoDasFitas();
        E(!ruim.Lançar(float.NaN,1f,false));
        E(!ruim.Lançar(.8f,.5f,false));
        E(!ruim.Lançar(0,-1f,false));
        Console.WriteLine($"{n} paper glider checks passed");
    }
}
