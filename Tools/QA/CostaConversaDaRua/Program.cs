using System;
using CostaLivre;
static class Program
{
    static int n;
    static void E(bool b) { n++; if(!b)throw new Exception("Check "+n); }
    static void Main() {
        for(int seconds=-100;seconds<250;seconds++)
            for(int mask=0;mask<4;mask++) {
                E(CostaConversaDaRua.AindaPode(seconds/10f,(mask&1)!=0,(mask&2)!=0)==
                    (seconds>=0&&seconds<=110&&mask==3));
            }
        for(int x=-255;x<=255;x++) for(int z=-255;z<=255;z++) {
            var dry=CostaConversaDaRua.Nota(x,z,false,false);
            var wet=CostaConversaDaRua.Nota(x,z,true,true);
            bool perto=x*x+z*z>=81&&x*x+z*z<=24025;
            E(float.IsFinite(wet)==perto && wet==dry);
            if(perto) {
                E(wet<CostaConversaDaRua.Nota(x,z,false,true));
                E(dry<CostaConversaDaRua.Nota(x,z,true,false));
            }
        }
        for(int i=0;i<8;i++) {
            double t=i*Math.PI/4;
            E(CostaConversaDaRua.Rumo((float)Math.Sin(t),(float)Math.Cos(t))==i);
        }
        E(CostaConversaDaRua.Rumo(0,0)==-1);
        E(CostaConversaDaRua.Rumo(float.PositiveInfinity,0)==-1);
        E(!CostaConversaDaRua.AindaPode(float.NaN,true,true));
        Console.WriteLine($"{n} resident directions checks passed");
    }
}
