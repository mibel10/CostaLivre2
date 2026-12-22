using System;
using CostaLivre;
static class Program
{
    static int n;
    static void Eq(bool b) { n++; if (!b) throw new Exception("Check " + n); }
    static void Main()
    {
        for (int consumed = 0; consumed <= 4095; consumed++)
        for (int wallet = -1; wallet <= 99; wallet++)
        {
            var s = new CostaCondicaoVeicular.Estado { combustivelConsumido = consumed / 4095f, desgaste = .26f };
            int full = s.Preco(false);
            bool partial = s.CotarAbastecimentoParcial(wallet, out int cost, out var done);
            Eq(partial == (wallet > 0 && wallet < full));
            if (!partial) { Eq(cost == 0 && done.Nivel() == s.Nivel()); continue; }
            int after = done.Nivel() >> 12;
            int liters = consumed - after;
            Eq(after > 0 && after < consumed && done.desgaste == s.desgaste);
            Eq(cost > 0 && cost <= wallet && cost < full);
            Eq(cost == (95 * liters + 4094) / 4095);
            Eq((95 * (liters + 1) + 4094) / 4095 > wallet);
            Eq(done.Nivel() <= s.Nivel());
        }
        var broken = new CostaCondicaoVeicular.Estado { combustivelConsumido = float.NaN };
        Eq(!broken.CotarAbastecimentoParcial(50, out _, out _));
        Console.WriteLine($"{n} partial refueling checks passed");
    }
}
