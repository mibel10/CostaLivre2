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
foreach (bool mobile in new[]{true, false})
foreach (var preset in new[]{(0,512,1), (26,512,1), (48,1024,2), (72,1024,2), (130,2048,4)})
foreach (float camera in new[]{75f, 85f, 135f, 200f, 420f, 900f})
{
    var a = CostaLuzDaRua.Atlas(preset.Item1, preset.Item2, preset.Item3, camera, mobile);
    Testar(a.Alcance < camera && a.Alcance <= preset.Item1, "alcance");
    if (mobile) Testar(a.Lado <= 1024 && a.Faixas <= 2 && a.Alcance <= 58f, "orçamento móvel");
    if (preset.Item1 == 0) { Testar(a.Alcance == 0, "desligado"); continue; }
    Testar(a.Borda > 0 && a.Borda < .3f && a.Normal > 0 && a.Profundidade > 0, "viés e transição");
    if (a.Faixas > 1) Testar(a.Divisao.x * a.Alcance is > 11.9f and < 13.1f, "faixa próxima");
    if (a.Faixas == 4) Testar(a.Divisao.x < a.Divisao.y && a.Divisao.y < a.Divisao.z && a.Divisao.z < 1, "ordem dos recortes");
}
for (int k = -100; k <= 100; ++k)
{
    float altura = k / 100f;
    float sol = CostaLuzDaRua.Sombra(altura, 0, 0, false, false);
    float ultra = CostaLuzDaRua.Sombra(altura, 0, 0, true, true);
    Testar(sol >= 0 && sol <= ultra && ultra <= 1, "intensidade");
    if (altura <= 0) Testar(sol == 0, "sem passe noturno no celular");
    if (Math.Abs(altura) <= .09f) Testar(ultra == 0, "inversão solar");
    if (altura < -.52f) Testar(ultra > 0 && ultra < .25f, "luar");
    Testar(CostaLuzDaRua.Sombra(altura, 1, 1, true, true) <= ultra, "sombra na chuva");
}
for (int perfil = 0; perfil <= 4; perfil++)
foreach (bool movel in new[]{true, false})
for (int pressao = 0; pressao <= 8; pressao++)
{
    int camada = CostaLuzDaRua.DetalheDoCeu(perfil, pressao, movel);
    Testar(camada <= (movel ? 1 : 2) && camada >= 0, "nuvens por plataforma");
    if (perfil < 2 || pressao >= 3) Testar(camada == 0, "céu leve");
    Testar(CostaLuzDaRua.DetalheDoCeu(perfil, pressao+1, movel) <= camada, "custo do céu");
}
for (int i = -100; i <= 100; i++)
{
    float altura = i / 100f;
    float sol = CostaLuzDaRua.Radiancia(altura, 0f, 0f);
    float chuva = CostaLuzDaRua.Radiancia(altura, 1f, 1f);
    Testar(chuva >= 0f && chuva <= sol && sol <= 1.52f, "disco na chuva");
    if (altura <= -.08f) Testar(sol == 0f, "sol abaixo da linha do mar");
    if (altura == 0f) Testar(sol > .5f, "sol no ocaso");
}
Console.WriteLine($"Luz: {total} verificações de regras, sem renderização.");
