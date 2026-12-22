using System;
using CostaLivre;
using R = CostaLivre.CostaPorcoesDaCidade.Opcao;
static class Program
{
    static int n;
    static void Eq(bool value) { n++; if (!value) throw new Exception("Check " + n); }
    static void Main()
    {
        foreach (bool diner in new[] { false, true })
        {
            int p = diner ? 34 : 18, c = diner ? 65 : 35, vida = diner ? 30 : 15;
            float f = diner ? .4f : .2f;
            for (int money = 0; money <= c * 2; money++)
            for (int hp = 0; hp <= 100; hp++)
            for (int stamina = 0; stamina <= 100; stamina++)
            {
                float deficit = stamina / 100f;
                var decision = CostaPorcoesDaCidade.Escolher(hp, deficit, money, c, p, vida, f);
                if (hp == 0 && stamina <= 1) Eq(decision == R.SemNecessidade);
                else if (money < p) Eq(decision == R.SemDinheiro);
                else if (money < c || hp <= vida && deficit <= f) Eq(decision == R.Pequeno);
                else Eq(decision == R.Completo);
            }
        }
        Console.WriteLine($"{n} portion checks passed");
    }
}
