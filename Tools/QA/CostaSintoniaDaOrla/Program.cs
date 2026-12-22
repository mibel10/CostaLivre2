using System;
using CostaLivre;
static class Program
{
    static void Main()
    {
        int n=0;
        for(int total=1;total<29;total++)
        for(int atual=-2;atual<=total+2;atual++)
        for(int direcao=-100;direcao<=100;direcao++)
        {
            int esperado=atual>=0&&atual<total?atual:0;
            esperado+=direcao;
            while(esperado<0) esperado+=total;
            while(esperado>=total) esperado-=total;
            if(CostaSintoniaDaOrla.Proxima(atual,direcao,total)!=esperado)
                throw new Exception("Invalid station");
            n++;
        }
        if(CostaSintoniaDaOrla.Proxima(4,int.MinValue,5)!=1 ||
           CostaSintoniaDaOrla.Proxima(4,int.MaxValue,5)!=1 ||
           CostaSintoniaDaOrla.Proxima(5,1,0)!=0)
            throw new Exception("Invalid edge");
        Console.WriteLine($"{n+3} station selection checks passed");
    }
}
