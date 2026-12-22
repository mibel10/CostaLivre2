using System;
using CostaLivre;
static class Program
{
    static void Main()
    {
        int passes = 0;
        for (int mask = 0; mask < 256; mask++)
        {
            bool B(int i) => (mask & (1 << i)) != 0;
            for (int i = 1; i < 1000; i++)
            {
                float speed = i / 100f;
                float result = CostaPassoLeve.Velocidade(speed,B(0),B(1),B(2),B(3),B(4),B(5),B(6),B(7));
                float want = mask == 3 ? speed * .64f : speed;
                if (result != want) throw new Exception($"Mismatch {mask} {i}");
                passes++;
            }
            if (CostaPassoLeve.CorridaAnalogica(B(0),B(1),B(2)) != ((mask & 7) == 1))
                throw new Exception("Auto-run should stay default except opt-in/bandeja");
            passes++;
        }
        Console.WriteLine($"{passes} walking pace checks passed");
    }
}
