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
        for(int mask=0;mask<16;mask++)
            E(CostaConversaDaRua.PodeMarcarDica((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,(mask&8)!=0)==(mask==1));
        for(int max=1;max<=200;max++)
        for(int vida=0;vida<=max+1;vida++)
            E(CostaConversaDaRua.PrecisaDeCuidados(vida,max)==(vida>0&&vida<max&&vida*100<=55*max));
        E(!CostaConversaDaRua.PrecisaDeCuidados(10,0));
        E(float.IsPositiveInfinity(CostaConversaDaRua.Nota(10,0,true,false,true,false)));
        E(CostaConversaDaRua.Nota(3,0,true,true,true,true)<CostaConversaDaRua.Nota(10,0,true,true));
        E(CostaConversaDaRua.Nota(150,0,true,false,true,true)<CostaConversaDaRua.Nota(10,0,false,false));
        E(float.IsPositiveInfinity(CostaConversaDaRua.Nota(1,0,true,true,true,true)));
        E(float.IsPositiveInfinity(CostaConversaDaRua.Nota(156,0,true,true,true,true)));
        for(int mask=0;mask<32;mask++)
            E(CostaConversaDaRua.PodeMarcarDica((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,(mask&8)!=0,(mask&16)!=0)==(mask==17));
        for(int t=-100;t<=2500;t++)
        foreach(bool feira in new[]{false,true})
        foreach(bool aberto in new[]{false,true})
        {
            float hora=t/100f;
            E(CostaConversaDaRua.DicaDisponivel(feira,aberto,hora)==
                (aberto&&(!feira||hora>=0f&&hora<24f&&(hora<5f||hora>=18f))));
        }
        E(!CostaConversaDaRua.DicaDisponivel(true,true,float.NaN));
        for(int h=-250;h<=250;h++)
        {
            float y=h*.1f;
            float a=CostaConversaDaRua.Nota(12,12,false,false,false,false,y);
            E(Math.Abs(a-(288f+y*y*6f))<.0001f||float.IsPositiveInfinity(a)&&Math.Abs(y)>25f);
        }
        E(float.IsPositiveInfinity(CostaConversaDaRua.Nota(12,12,false,false,false,false,float.NaN)));
        E(CostaConversaDaRua.Nota(12,12,false,false,false,false,8f)>CostaConversaDaRua.Nota(14,14,false,false));
        Console.WriteLine($"{n} resident directions checks passed");
    }
}
