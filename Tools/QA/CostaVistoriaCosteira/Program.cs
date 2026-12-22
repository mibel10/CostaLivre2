using System;
using V = CostaLivre.CostaVistoriaCosteira;

int n = 0;
void Check(bool ok)
{
    n++;
    if (!ok) throw new Exception($"Assertion {n}");
}

for (int x = -30; x <= 30; x++)
for (int z = -25; z <= 25; z++)
for (int speed = 0; speed <= 6; speed++)
{
    float px = x / 10f, pz = z / 10f, s = speed / 20f;
    float d = V.PosicaoNaVaga(px, 0f, pz, s, false);
    bool inside = Math.Abs(x) <= 21 && Math.Abs(z) <= 15 && speed <= 5;
    Check(float.IsFinite(d) == inside);
    if (inside) Check(Math.Abs(d - (px*px+pz*pz)) < .000001f);
}
Check(float.IsFinite(V.PosicaoNaVaga(2.1f, .55f, -1.55f, -.25f, false)));
Check(float.IsPositiveInfinity(V.PosicaoNaVaga(0f, .551f, 0f, 0f, false)));
Check(float.IsPositiveInfinity(V.PosicaoNaVaga(0f, 0f, float.NaN, 0f, false)));
Check(float.IsPositiveInfinity(V.PosicaoNaVaga(0f, 0f, 0f, float.PositiveInfinity, false)));
Check(float.IsPositiveInfinity(V.PosicaoNaVaga(0f, 0f, 0f, 0f, true)));
Check(V.Ambigua(1, 1.25f) && !V.Ambigua(1, 1.251f) && !V.Ambigua(1, float.PositiveInfinity));
Check(V.Percentual(-1) == 0 && V.Percentual(2) == 100 && V.Percentual(.51f) == 51 && V.Percentual(float.NaN) == 0);
for (int i = -20; i < 256; i++)
    Check(V.Pneus(i) == System.Numerics.BitOperations.PopCount((uint)(i & 15)));
Check(V.Prioridade(true, true, 4, 1, 1, 0, 100) == 5);
Check(V.Prioridade(false, true, 4, 1, 1, 0, 100) == 4);
Check(V.Prioridade(false, false, 4, 1, 1, 0, 100) == 3);
Check(V.Prioridade(false, false, 0, .3f, 0, 0, 100) == 2);
Check(V.Prioridade(false, false, 0, 0, .3f, 0, 100) == 2);
Check(V.Prioridade(false, false, 0, .299f, 0, 12, 100) == 1);
Check(V.Prioridade(false, false, 0, 0, 0, 13, 45) == 0);
Check(V.Prioridade(false, false, 0, 0, 0, 13, 44) == -1);
Console.WriteLine($"{n} targeted inspection assertions passed.");
