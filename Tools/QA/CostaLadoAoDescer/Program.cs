using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool value) { n++; if (!value) throw new Exception("Check " + n); }
    static void Main()
    {
        for (int v = -45; v <= 45; v++)
        for (int x = -100; x <= 100; x++)
        for (int y = -100; y <= 100; y++)
        {
            int expected = Math.Abs(v) <= 30 && Math.Abs(x) >= 72 && Math.Abs(y) <= 20 ? Math.Sign(x) : 0;
            Eq(CostaLadoAoDescer.Preferencia(v / 100f, x / 100f, y / 100f) == expected);
        }
        Eq(CostaLadoAoDescer.Preferencia(float.NaN,1,0) == 0);
        Eq(CostaLadoAoDescer.Preferencia(0,float.NegativeInfinity,0) == 0);
        Eq(CostaLadoAoDescer.Preferencia(0,1,float.NaN) == 0);
        Eq(CostaLadoAoDescer.Estacionado(0));
        Eq(!CostaLadoAoDescer.Estacionado(.31f));
        Console.WriteLine($"{n} vehicle exit choice checks passed");
    }
}
