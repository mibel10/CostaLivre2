using C = CostaLivre.CostaCopaDaMareRegras;
int testes = 0;
void Check(bool valor, string motivo)
{
    if (!valor) throw new InvalidOperationException(motivo);
    testes++;
}
for (int a = 0; a < 4; a++)
for (int b = 0; b < 4; b++)
{
    Check(C.Dupla(a) != a && C.Dupla(C.Dupla(a)) == a && C.Time(a) == C.Time(C.Dupla(a)), "passe fica no time");
    foreach (float distancia2 in new[] { 0f, .7f, 1.44f, 1.45f, -1f, float.NaN })
    foreach (float protegido in new[] { -.2f, 0f, .5f, float.NaN })
        Check(C.PodeTomarPosse(a, b, distancia2, protegido) ==
              (a / 2 != b / 2 && distancia2 is >= 0f and <= 1.44f && protegido <= 0f), "regra do roubo");
}
for (int azul = 0; azul <= 10; azul += 2)
for (int laranja = 0; laranja <= 10; laranja += 2)
{
    Check(C.ModoNoCronometro(azul, laranja, 5) == (azul < 10 && laranja < 10), "placar máximo");
    Check(C.ModoNoCronometro(azul, laranja, 0) == (azul < 10 && azul == laranja), "morte súbita");
    Check(C.ProximaEtapa(0, azul, laranja) == (azul > laranja ? 1 : 0) && C.ProximaEtapa(1, azul, laranja) == 0, "final ou revanche");
}
int ia = 0;
Check(C.Acertou(6f, 5f, true, ref ia) && !C.Acertou(6f, 1f, true, ref ia), "marcação limita a cesta");
Check(ia == 0 && !C.Acertou(10.1f, 4f, false, ref ia) && ia == 0, "arremesso fora da distância");
for (int i = 1; i <= 16; i++) Check(C.Acertou(5f, .7f, false, ref ia) == (i % 4 == 0), "IA sob pressão");
foreach (float aspecto in new[] { .52f, .88f, 1f, 1.78f, 3.56f, float.NaN })
    Check(C.AlturaDaCamera(aspecto) is >= 20f and <= 46f, "câmera contém a quadra");
Console.WriteLine($"{testes} verificações da Copa da Maré passaram.");
