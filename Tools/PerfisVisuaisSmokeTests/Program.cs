using System;
using System.Globalization;
using System.IO;
using System.Linq;
using CostaLivre;

int verificacoes = 0;
void Exigir(bool ok, string contexto)
{
    verificacoes++;
    if (!ok) throw new InvalidOperationException(contexto);
}

bool Foto(bool computador = true, bool economico = false, bool pressao = false,
    int ram = 8192, int gpu = 2048, int shader = 45, int w = 1920, int h = 1080) =>
    CostaPerfisVisuais.FotoDisponivel(computador, economico, pressao, ram, gpu, shader, w, h);

Exigir(Foto(), "Foto 1080p em PC compatível");
Exigir(Foto(w: 1920, h: 1200), "Limite exato de área");
Exigir(!Foto(w: 1921, h: 1200), "Limite acima da área máxima");
Exigir(!Foto(ram: 4096) && !Foto(gpu: 512) && !Foto(shader: 40), "Sem modo caro em hardware limitado");
Exigir(!Foto(computador: false) && !Foto(economico: true) && !Foto(pressao: true), "Bloqueios de plataforma e memória");
Exigir(!Foto(w: int.MaxValue, h: int.MaxValue) && !Foto(w: 0) && !Foto(h: -1), "Dimensões inválidas");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(85f, true) == 320f, "Muito Baixo corta apenas o fundo remoto");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(75f, true) == 320f, "Sem oscilação com o orçamento adaptativo");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(85f, false) == 900f, "Outros perfis preservam o horizonte");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(560f, true) == 560f, "Não cortar alcance explícito");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(float.NaN, false) == 900f, "Alcance inválido não escapa para a câmera");
for (int escolha = 0; escolha <= 4; escolha++)
{
    Exigir(CostaPerfisVisuais.OrcamentoDeEspelho(false, escolha) == escolha, "Preservar escolha");
    Exigir(CostaPerfisVisuais.OrcamentoDeEspelho(true, escolha) == 1, "Desligamento explícito durante perfil mobile");
    Exigir(CostaPerfisVisuais.ParticulasMoveis(true, escolha) == Math.Min(4, escolha + 1), "Orçamento de partículas mobile");
    Exigir(CostaPerfisVisuais.ParticulasMoveis(false, escolha) == escolha, "Preservar outras opções");
}

for (int n = 1; n <= 900; n++)
{
    float h = n / 1000f;
    float anterior = 0f;
    for (int q = 10; q <= 45; q += 5)
    {
        float largura = CostaPerfisVisuais.FaixaDeLod(1f, h, q / 100f);
        Exigir(largura >= anterior && largura <= .38f, "Faixa monotônica e limitada");
        Exigir(h + largura * (1f - h) < 1f, "Fade contido no intervalo atual");
        anterior = largura;
    }
}
Exigir(CostaPerfisVisuais.FaixaDeLod(1f, float.NaN, .25f) == 0f
    && CostaPerfisVisuais.FaixaDeLod(.20f, .21f, .25f) == 0f, "Rejeitar limites inválidos");
for (int tamanho = 1; tamanho < 100; tamanho++)
{
    float ultima = 1f;
    for (int distancia = 55; distancia <= 175; distancia += 5)
    {
        float h = CostaPerfisVisuais.AlturaDeCasca(tamanho, distancia);
        Exigir(h is >= .008f and <= .70f && h <= ultima, "Silhueta com limite por tamanho e alcance");
        ultima = h;
    }
}
Exigir(CostaEspessuraDaPele.Mascara(.073f, .045f, .03f, .59f, .119f, .042f) > .9f, "Orelha calibrada");
Exigir(CostaEspessuraDaPele.Mascara(-.073f, .045f, -.03f, .59f, .119f, .042f) > .9f, "Outro lado");
Exigir(CostaEspessuraDaPele.Mascara(0f, .038f, .116f, .59f, .119f, .042f) > .60f, "Narina calibrada");
Exigir(CostaEspessuraDaPele.Mascara(.073f, .045f, .03f, .60f, .193f, .009f) == 0f, "Cabelo dourado");
Exigir(CostaEspessuraDaPele.Mascara(.073f, .045f, .03f, .78f, .191f, .0097f) == 0f, "Roupa dourada");
Exigir(CostaEspessuraDaPele.Mascara(0f, -.54f, .12f, .59f, .119f, .042f) == 0f, "Pele fora da face");
Exigir(CostaEspessuraDaPele.Mascara(float.NaN, 0f, .12f, .59f, .119f, .042f) == 0f, "Valor inválido");

if (args.Length != 0)
{
    int ativos = 0, total = 0;
    foreach (string linha in File.ReadLines(args[0]))
    {
        var v = linha.Split(',').Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        float a = CostaEspessuraDaPele.Mascara(v[0], v[1], v[2], v[3], v[4], v[5]);
        Exigir(a is >= 0f and <= 1f, "Máscara finita do FBX real");
        if (a > 0f)
        {
            Exigir(v[1] is > .004f and < .083f && Math.Abs(v[0]) < .088f, "Apenas o volume da cabeça");
            ativos++;
        }
        total++;
    }
    Exigir(total > 10000 && ativos > 100 && ativos < total / 12, "Máscara pequena com cobertura visível");
    Console.WriteLine($"FBX Dio: {ativos}/{total} cantos de vértice com máscara (via Blender).");
}
Console.WriteLine($"Perfis, transições e máscara de pele: {verificacoes} verificações.");
