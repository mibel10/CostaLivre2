using System;
using CostaLivre;

int n = 0;
void Check(bool ok, string name) { if (!ok) throw new Exception(name); n++; }
int[] indices = { 16, 21, 27 };
for (int i = 0; i < indices.Length; i++)
{
    Check(CostaAchadosVeiculares24.TryGet(i, out int value) && value == indices[i], "stable mapping");
    for (int bits = 0; bits < 256; bits++)
        for (int vehicle = 0; vehicle < 28; vehicle++)
        {
            bool expected = vehicle == indices[i] && (bits & (1 << i)) != 0;
            if (vehicle == indices[i]) Check(CostaAchadosVeiculares24.DescobertaAssociada(bits, vehicle) == expected, "flag is independent of ownership");
        }
}
foreach (int invalid in new[] { -1, 3, 4, 31, int.MinValue, int.MaxValue })
    Check(!CostaAchadosVeiculares24.TryGet(invalid, out int value) && value == -1, "invalid discovery");
for (int i = 0; i < 28; i++)
    Check(CostaAchadosVeiculares24.DescobertaAssociada(7, i) == Array.Exists(indices, x => x == i), "only mapped vehicles");
Check(CostaAchadosVeiculares24.RecompensaEmDinheiro == 2500, "cash reward");
Console.WriteLine($"{n}/{n} regras do mapeamento de achados especiais OK; persistência e Unity não testadas.");
