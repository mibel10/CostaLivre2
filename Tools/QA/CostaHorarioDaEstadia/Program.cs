using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool b) { n++; if(!b) throw new Exception("Check " + n); }
    static void Main()
    {
        for(int cycle=0;cycle<=500;cycle++)
        for(int tenth=0;tenth<15000;tenth+=5)
        {
            double from = cycle*1500 + tenth/10d;
            Eq(CostaHorarioDaEstadia.ProximaVirada(from,200,1200,1500,out double to,out int hour));
            Eq(to>from && to-from<=1200);
            double phase = (to + 200)%1500;
            Eq(hour==6 ? Math.Min(phase,1500-phase)<1e-7 : hour==18 && Math.Abs(phase-1200)<1e-7);
        }
        Eq(CostaHorarioDaEstadia.ProximaVirada(1000,200,1200,1500,out double sunset,out int next) && sunset==1300 && next==6);
        Eq(CostaHorarioDaEstadia.ProximaVirada(1300,200,1200,1500,out double dawn,out next) && dawn==2500 && next==18);
        Eq(!CostaHorarioDaEstadia.ProximaVirada(double.PositiveInfinity,200,1200,1500,out _,out _));
        Eq(!CostaHorarioDaEstadia.ProximaVirada(-1,200,1200,1500,out _,out _));
        Console.WriteLine($"{n} motel time checks passed");
    }
}
