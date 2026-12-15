using System;
using CostaLivre;
using UnityEngine;

// Usar UnityManagedDir do mesmo Player que SessionIntegrationTests. Sem driver ou cena.
int total = 0;
void Testar(bool valor, string contexto)
{
    if (!valor) throw new InvalidOperationException(contexto);
    total++;
}
bool Cor(Color c) => c.r is > 0 and <= 1 && c.g is > 0 and <= 1 && c.b is > 0 and <= 1 && c.a == 1;

for (int hora = 0; hora <= 100; ++hora)
for (int clima = 0; clima <= 10; ++clima)
{
    float dia = hora / 100f, nuvens = clima / 10f;
    var ceu = Color.Lerp(new Color(.18f, .24f, .38f), new Color(.45f,.66f,.84f), dia);
    var parede = Color.Lerp(new Color(.17f,.19f,.25f), new Color(.48f,.53f,.56f), dia);
    var sol = new Color(1f, .94f, .85f);
    var seco = CostaLuzDaRua.Indireta(ceu, parede, sol, dia, 0, nuvens, 0, 1-dia, 1, .2f);
    var molhado = CostaLuzDaRua.Indireta(ceu, parede, sol, dia, 0, nuvens, 1, 1-dia, 1, .2f);
    Testar(Cor(seco.Solo) && Cor(seco.Ceu) && Cor(seco.Parede), "ambiente inválido");
    Testar(Cor(molhado.Solo) && Cor(molhado.Parede), "umidade");
    Testar(molhado.Solo.r <= seco.Solo.r && molhado.Solo.b <= seco.Solo.b, "filme de água");
    Testar(molhado.Ceu == seco.Ceu, "o asfalto não apaga o céu");
    if (dia == 1 && clima == 0) Testar(seco.Solo.r > seco.Solo.b, "calçada aquecida pelo sol");
}
Console.WriteLine($"Luz: {total} verificações de regras, sem renderização.");
