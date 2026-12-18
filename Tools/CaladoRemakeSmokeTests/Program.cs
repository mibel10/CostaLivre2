using System;
using System.Collections.Generic;
using System.Linq;
using CostaLivre;
using UnityEngine;

var resultados = new List<(int solides, int detalhes, int quadros)>();
foreach (bool leve in new[] { false, true })
foreach (float centro in new[] { 245f, 265f, 300f })
{
    CostaCity.Districts[0].Center = centro;
    var cidade = new CostaCity(leve);
    var fatia = new CostaWorldBuildSlice();
    var passos = cidade.MontarNoTeste(fatia).ToArray();
    var art = cidade.ArteNoTeste;
    var solidos = art.Caixas.Where(x => x.Solid).ToArray();
    if (solidos.Length != 14 || art.Emissores != 7 || passos.Length != 9 || fatia.Reinicios != 8)
        throw new Exception($"Orçamento alterado: {solidos.Length} sólidos, {art.Emissores} emissores, " +
            $"{passos.Length} quadros, {fatia.Reinicios} reinícios.");
    Exigir(passos.SequenceEqual(passos.Order()), "progresso monótono");
    Exigir(art.Detalhes < 135, "orçamento de detalhes em malha agrupada");
    Exigir(art.Caixas.All(x => x.Size.x > 0f && x.Size.y > 0f && x.Size.z > 0f), "todas as caixas são válidas");
    Exigir(solidos.All(x => x.P.x - x.Size.x * .5f > 2.5f && x.P.x + x.Size.x * .5f < 44f &&
        x.P.z + x.Size.z * .5f <= centro + 65f && x.P.z - x.Size.z * .5f > centro + 46.6f), "sólidos dentro do lote");

    var oeste = CostaCity.AcessoOesteTerminalCalado;
    var leste = CostaCity.AcessoLesteTerminalCalado;
    var patio = CostaCity.PatioTerminalCalado;
    var faixa = CostaCity.FaixaTerminalCalado;
    var entrada = CostaCity.EntradaTerminalCalado;
    var meio = CostaCity.PassagemTerminalCalado;
    Exigir(oeste.Overlaps(patio) && leste.Overlaps(patio) && oeste.Overlaps(faixa) && leste.Overlaps(faixa),
        "pátio e travessia conectam os dois acessos");
    Exigir(patio.Contains(new(entrada.x, entrada.z)) && faixa.Contains(new(meio.x, meio.z)),
        "pins sobre o piso respectivo");
    foreach (var pegada in cidade.Footprints)
    {
        var mioloFaixa = new Rect(faixa.xMin, faixa.yMin + .02f, faixa.width, faixa.height - .04f);
        Exigir(!pegada.Overlaps(mioloFaixa), "corredor livre no mapa");
        var mioloPatio = new Rect(patio.xMin, patio.yMin, patio.width, patio.height - .5f);
        Exigir(!pegada.Overlaps(mioloPatio), "pátio não é prédio");
    }

    // Amostra cápsula de pedestre em 3 linhas (centro e bordas seguras)
    // por segmento. Os sólidos são os realmente emitidos pelo construtor.
    Faixa(4.2f, 4.2f, 8.9f, 55.5f); // do passeio do centro
    Faixa(43.9f, 43.9f, 18f, 55.5f); // do passeio do Mirante
    Faixa(4.2f, 43.9f, 55.5f, 55.5f); // dentro do terminal
    Faixa(20.25f, 20.25f, 48.7f, 55.5f); // entrada da via de carga
    resultados.Add((solidos.Length, art.Detalhes, passos.Length));
    void Faixa(float x0, float x1, float z0, float z1)
    {
        bool vertical = x0 == x1;
        for (int i = 0; i <= 320; i++)
        for (int lado = -1; lado <= 1; lado++)
        {
            float x = x0 + (x1 - x0) * i / 320f + (vertical ? lado * .78f : 0f);
            float z = centro + z0 + (z1 - z0) * i / 320f + (vertical ? 0f : lado * .78f);
            Exigir(!solidos.Any(b => Math.Abs(x - b.P.x) < b.Size.x * .5f + .35f &&
                Math.Abs(z - b.P.z) < b.Size.z * .5f + .35f), $"passagem limpa em {x}/{z}");
        }
    }
}
Exigir(resultados.Take(3).All(x => x.detalhes == resultados[0].detalhes) &&
    resultados.Skip(3).All(x => x.detalhes == resultados[3].detalhes), "variante determinística por distrito");
Exigir(resultados[3].detalhes < resultados[0].detalhes, "preservação da rota na variante leve");
Console.WriteLine($"6 conjuntos; 23.112 pontos de percurso; {resultados[0].solides} sólidos; " +
    $"{resultados[0].detalhes} detalhes normal / {resultados[3].detalhes} leve; 7 emissivos, nenhuma luz dinâmica.");
static void Exigir(bool ok, string nome) { if (!ok) throw new Exception(nome); }
