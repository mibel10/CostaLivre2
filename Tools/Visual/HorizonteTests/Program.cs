using System;
using System.Collections.Generic;
using System.Linq;
using CostaLivre;
using UnityEngine;

// Executa o gerador de produção, sem GraphicsDevice, Editor ou rede.
int total = 0;
void Checar(bool ok, string mensagem)
{
    if (!ok) throw new InvalidOperationException(mensagem);
    total++;
}

void ConferirMalha(CostaHorizonte.Malha m, bool luz, float altura)
{
    var v = m.Pontos;
    var t = m.Indices;
    Checar(v.Count != 0 && v.Count % 4 == 0 && t.Count == v.Count / 4 * 6, "quads incompletos");
    for (int i = 0; i < v.Count; i += 4)
    {
        int k = i / 4 * 6;
        Checar(t[k] == i && t[k+1] == i+1 && t[k+2] == i+2 &&
               t[k+3] == i && t[k+4] == i+2 && t[k+5] == i+3, "triangulação");
        for (int j = i; j < i + 4; j++)
        {
            var p = v[j];
            Checar(p.x is >= -43 and <= 5.11f && p.y >= -2 && p.y <= altura &&
                   p.z is >= -65 and <= 65, "volume exterior ao envelope da serra");
        }
        var n = Vector3.Cross(v[i+1] - v[i], v[i+2] - v[i]);
        var b = Vector3.Cross(v[i+2] - v[i], v[i+3] - v[i]);
        Checar(n.sqrMagnitude > .01f && b.sqrMagnitude > .01f &&
               Vector3.Dot(n.normalized, b.normalized) > .999f, "normal quebrada ou face degenerada");
        if (luz) Checar(n.normalized.x > .999f, "luz de costas para a avenida");
    }
}

for (int bairro = 0; bairro < 3; bairro++)
foreach (bool leve in new[] { false, true })
{
    float teto = new[] { 36.5f, 43.5f, 37.5f }[bairro];
    var (casas, luzes) = CostaHorizonte.Gerar(bairro, leve);
    ConferirMalha(casas, false, teto);
    ConferirMalha(luzes, true, teto);
    var predios = casas.Pontos;
    var lampadas = luzes.Pontos;
    var copia = CostaHorizonte.Gerar(bairro, leve);
    Checar(predios.SequenceEqual(copia.Predios.Pontos) && lampadas.SequenceEqual(copia.Janelas.Pontos),
        "perfil não determinístico");
    var alturas = new HashSet<float>();
    var recuos = new HashSet<float>();
    var fachadas = new List<int>();
    int torres = 0, andares = 0, fundos = 0;
    for (int v = 0; v < predios.Count;)
    {
        // Quatro paredes e topo. Só as paredes nascidas no chão têm fundo.
        bool noChao = predios[v].y == -2;
        float x = predios[v].x;
        int paineis = noChao ? 6 : 5;
        var eixos = new[] { Vector3.right, Vector3.left, Vector3.back, Vector3.forward,
                            Vector3.up, Vector3.down };
        for (int p = 0; p < paineis; p++)
        {
            int i = v + 4*p;
            var n = Vector3.Cross(predios[i+1] - predios[i], predios[i+2] - predios[i]);
            Checar(Vector3.Dot(n.normalized, eixos[p]) > .85f, "face invertida ou telhado excessivo");
        }
        if (!noChao)
        {
            andares++;
            // Cada terraço precisa de apoio na laje imediatamente inferior.
            for (int p = 0; p < 4; p++)
            {
                Vector3 quina = predios[v + 16 + p];
                bool apoio = false;
                for (int k = 0; k < predios.Count; k += 4)
                    if (predios[k].y == predios[v].y && predios[k+2].y == predios[v].y &&
                        predios[k].x > quina.x && predios[k+2].x < quina.x &&
                        predios[k].z < quina.z && predios[k+2].z > quina.z)
                        apoio = true;
                Checar(apoio, "coroamento flutuante");
            }
        }
        else if (x < -20)
        {
            fundos++;
            Checar(x <= -22, "segunda fila atravessa a primeira");
        }
        else
        {
            torres++;
            fachadas.Add(v);
            recuos.Add(x);
            Checar(predios[v+4].x >= -21, "fachada encosta na segunda fila");
            float centro = (torres - 6) * 11;
            Checar(predios[v].z >= centro-5 && predios[v+3].z <= centro+5, "lotes sobrepostos");
            alturas.Add(predios.Where(p => p.x > -22 && Math.Abs(p.z - centro) <= 5).Max(p => p.y));
        }
        v += paineis * 4;
    }
    Checar(torres == 11 && fundos == (leve ? 6 : 11), "quantidade de volumes");
    Checar(alturas.Count >= 9 && recuos.Count >= 8 && alturas.Max() == teto, "retorno à repetição a cada dois lotes");
    Checar(lampadas.Count / 4 >= (leve ? 8 : 30), "iluminação ausente");
    foreach (var p in lampadas)
        Checar(fachadas.Any(j => Math.Abs(predios[j].x + .10f - p.x) < .001f &&
            p.z > predios[j].z && p.z < predios[j+3].z && p.y > 0 &&
            p.y < Mathf.Lerp(predios[j+1].y, predios[j+2].y,
                (p.z - predios[j].z) / (predios[j+3].z - predios[j].z))), "janela sem parede");

    // Referência 5d87598: 11 caixas + segunda fila + topos + uma caixa por fita de luz.
    int caixas = 11 + (leve ? 6 : 11);
    float areaAntes = 0, area = 0;
    for (int i = 0; i < lampadas.Count; i += 4)
        area += Vector3.Cross(lampadas[i+1]-lampadas[i], lampadas[i+2]-lampadas[i]).x;
    if (leve)
    {
        var completa = CostaHorizonte.Gerar(bairro, false);
        // Tirar a segunda fila intercalada e algumas luzes não deve mudar
        // as quinas da frente, os recuos ou a posição das luzes restantes.
        Checar(predios.All(completa.Predios.Pontos.Contains), "troca de volume no perfil leve");
        Checar(lampadas.All(completa.Janelas.Pontos.Contains), "troca de janelas no perfil leve");
    }
    for (int j = 0; j < 11; j++)
    {
        if ((j + bairro) % 3 == 0) caixas++;
        for (int andar = 0; andar < (leve ? 1 : 3); andar++)
            if (andar != 0 || (j + bairro) % 4 != 0) areaAntes += .58f * (3 + (j+andar)%4);
        caixas += (leve ? 1 : 3) - ((j + bairro) % 4 == 0 ? 1 : 0);
    }
    Checar(area >= .93f * areaAntes && area <= 1.07f * areaAntes, "mudança excessiva de área emissiva");
    int vertices = predios.Count + lampadas.Count;
    int tris = (casas.Indices.Count + luzes.Indices.Count) / 3;
    Checar(tris < caixas * 12 && vertices < caixas * 24, "estouro do orçamento conjunto de geometria");
    Console.WriteLine($"Bairro {bairro} | leve {leve} | {alturas.Count} alturas, {recuos.Count} recuos, " +
        $"{andares} coroamentos | área emissiva frontal {areaAntes:F2} -> {area:F2} m² | " +
        $"vértices {caixas * 24} -> {vertices}, triângulos {caixas * 12} -> {tris}");
}
Console.WriteLine($"Horizonte: {total} verificações de geometria. Não mede FPS ou draw calls na Unity.");
