using System;
using CostaLivre;
static class Program
{
    static void Main() {
        int n=0;
        for(int mask=0;mask<8;mask++)
        for(int x=-48;x<=48;x++) for(int y=-12;y<=12;y++) for(int z=-48;z<=48;z++)
        {
            bool dentro = Math.Abs(y / 10f) <= .85f && x/10f*(x/10f)+z/10f*(z/10f)<4.5f*4.5f;
            if(CostaEntregaLocal.PodeDevolver((mask&1)!=0,(mask&2)!=0,(mask&4)!=0,x/10f,y/10f,z/10f) != (mask==1 && dentro))
                throw new Exception("Permission mismatch");
            n++;
        }
        if(CostaEntregaLocal.NoBalcao(float.NaN,0,0) || CostaEntregaLocal.NoBalcao(0,float.PositiveInfinity,0))
            throw new Exception("Bad coordinates allowed");
        foreach (var (x,z) in new[] {(-42f,92f),(-79f,76f)})
        {
            double dist=Math.Sqrt((x+48)*(x+48)+(z-51.5)*(z-51.5));
            // Both actual stops remain within band anywhere in the accepted desk radius.
            if(dist-4.5<CostaEntregaLocal.IdaMinima || dist+4.5>CostaEntregaLocal.IdaMaxima)
                throw new Exception("No local stop for entire hub");
        }
        Console.WriteLine($"{n+4} local delivery checks passed");
    }
}
