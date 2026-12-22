using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool v) { n++; if (!v) throw new Exception("Check " + n); }
    static void Main()
    {
        for (int i = 0; i <= 100; i++)
        for (int j = 0; j <= 100; j++)
        for (int k = 0; k <= 30; k++)
        {
            double x = i / 10d, z = j / 10d, y = k / 10d;
            Eq(CostaCaminhadaNoMapa.PontasValidas(3,96,x,z,y,-y) == (i <= 40 && j <= 90 && k <= 12));
        }
        for (int m = 1; m < 30000; m += 7)
        for (int x = 10; x <= 80; x++)
        {
            double speed = x / 10d;
            Eq(CostaCaminhadaNoMapa.Medir(m, m - .5, speed, out int meters, out int sec) &&
                meters == m && sec == Math.Ceiling(m / speed));
            Eq(!CostaCaminhadaNoMapa.Medir(m, m + 1, speed, out _, out _));
        }
        Eq(!CostaCaminhadaNoMapa.PontasValidas(96,96,0,0,0,0));
        Eq(!CostaCaminhadaNoMapa.PontasValidas(1,96,0,0,0,0));
        Eq(!CostaCaminhadaNoMapa.Medir(double.NaN,0,4,out _,out _));
        Eq(!CostaCaminhadaNoMapa.Medir(1,0,double.PositiveInfinity,out _,out _));
        Console.WriteLine($"{n} walking estimate checks passed");
    }
}
