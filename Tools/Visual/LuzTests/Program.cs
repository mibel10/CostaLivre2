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
for (int perfil = 0; perfil <= 4; ++perfil)
for (int pressao = 0; pressao <= 8; ++pressao)
foreach (int maximo in new[]{0, 32, 64, 128, 4096})
{
    Testar(CostaSondasDaRua.Orcamento(perfil, pressao, maximo, false) == 0, "sem suporte");
    int lado = CostaSondasDaRua.Orcamento(perfil, pressao, maximo, true);
    Testar(lado <= maximo && lado is 0 or 64 or 128, "teto da GPU");
    Testar((lado > 0) == (perfil >= 3 && pressao < 4 && maximo >= 64), "orçamento");
    if (lado == 128) Testar(perfil == 4 && pressao < 2, "resolução alta");
}
Testar(CostaSondasDaRua.Escolher(new Vector3(0, 2, 265), -1) == 7, "Calado");
Testar(CostaSondasDaRua.Escolher(new Vector3(55, 2, 265), 7) == -1, "fora do volume lateral");
Testar(CostaSondasDaRua.Escolher(new Vector3(0, 22, 265), 7) == -1, "acima da caixa");
Testar(CostaSondasDaRua.Escolher(new Vector3(-5, 2, 22), 0) == 0, "histerese A");
Testar(CostaSondasDaRua.Escolher(new Vector3(-5, 2, 22), 2) == 2, "histerese B");
Console.WriteLine($"Luz: {total} verificações de regras, sem renderização.");
