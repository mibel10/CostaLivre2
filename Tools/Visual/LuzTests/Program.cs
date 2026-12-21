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
// Exercita entradas repetidas, mudanças abaixo do limiar de publicação e
// o relógio da espuma. A linha de base calcula a maré em todos os quadros.
(int Calculos, System.Collections.Generic.List<(int Frame, float Mar, float Chuva, bool Detalhe,
    CostaClimaVisual.CenaDaAgua Cena, float Espuma)> Historico) ReplayDoMar(bool cache)
{
    var entradas = new CostaClimaVisual.EntradaDoMar();
    CostaClimaVisual.RelogioDaEspuma espuma = default;
    var historico = new System.Collections.Generic.List<(int, float, float, bool, CostaClimaVisual.CenaDaAgua, float)>();
    float ultimoMar = 0f, ultimaChuva = 0f;
    bool ultimoDetalhe = false, inicio = true;
    int calculos = 0;
    for (int f = 0; f < 40000; ++f)
    {
        var cena = (CostaClimaVisual.CenaDaAgua)(f / 2500 % 4);
        int ciclo = f % 2000;
        float hora = ciclo < 1000 ? 18.3f : 18.3f + (ciclo - 1000) / 3300f;
        float chuva = f / 1200 % 6 * .127f;
        if (f % 5671 == 0) hora = float.NaN;
        if (f % 4021 == 0) chuva = float.NaN;
        bool detalhe = f / 1807 % 2 == 0;
        if (cache && !entradas.Mudou(hora, chuva, detalhe, cena)) continue;
        ++calculos;
        float mare = CostaClimaVisual.MareDaOrla(hora, chuva);
        bool cenaNova = inicio || cena != espuma.Cena;
        if (!cenaNova && MathF.Abs(ultimoMar - mare) < .002f && ultimoDetalhe == detalhe &&
            !(MathF.Abs(ultimaChuva - chuva) >= .002f)) continue;
        float tempo = f / 60f;
        if (cenaNova || chuva != ultimaChuva)
            espuma = new CostaClimaVisual.RelogioDaEspuma(espuma, cena, tempo, chuva);
        historico.Add((f, mare, chuva, detalhe, cena, espuma.FaseEm(tempo)));
        ultimoMar = mare;
        ultimaChuva = chuva;
        ultimoDetalhe = detalhe;
        inicio = false;
    }
    return (calculos, historico);
}
var marSemCache = ReplayDoMar(false);
var marComCache = ReplayDoMar(true);
Testar(marSemCache.Historico.Count == marComCache.Historico.Count, "mesma quantidade de atualizações da maré");
for (int i = 0; i < marSemCache.Historico.Count; ++i)
    Testar(marSemCache.Historico[i].Equals(marComCache.Historico[i]), "mesmos quadros, valores e fase da espuma");
Testar(marComCache.Calculos < marSemCache.Calculos, "entrada idêntica corta o recálculo");
Console.WriteLine($"Mar isolado: {marSemCache.Calculos} → {marComCache.Calculos} cálculos; {marComCache.Historico.Count} publicações equivalentes.");

var intensidadeDoPoste = new CostaLuzDetalhe.EscalarDoPoste();
var penumbraDoPoste = new CostaLuzDetalhe.EscalarDoPoste();
int antesPoste = 0, depoisPoste = 0;
float ultimaIntensidade = float.NaN, ultimaPenumbra = float.NaN;
for (int f = 0; f < 40000; ++f)
{
    if (f % 998 == 0) // slot recriado
    {
        intensidadeDoPoste = default;
        penumbraDoPoste = default;
        ultimaIntensidade = ultimaPenumbra = float.NaN;
    }
    if (f % 317 < 45) continue; // poste desligado
    float brilho = 11f * (f / 17 % 33) / 32f;
    if (f % 1031 == 0) brilho = MathF.BitIncrement(brilho);
    if (f % 1379 == 0) brilho = float.NaN;
    ++antesPoste;
    if (intensidadeDoPoste.DeveEnviar(brilho)) { ++depoisPoste; ultimaIntensidade = brilho; }
    Testar(ultimaIntensidade.Equals(brilho), "mesma intensidade do poste, sem tolerância");
    if (f % 151 >= 101) continue; // outro poste escolhido para a sombra
    float forca = .61f * (f / 13 % 31) / 30f;
    ++antesPoste;
    if (penumbraDoPoste.DeveEnviar(forca)) { ++depoisPoste; ultimaPenumbra = forca; }
    Testar(ultimaPenumbra.Equals(forca), "mesma força da sombra ao voltar ao poste");
}
Testar(depoisPoste < antesPoste, "retira chamadas nativas redundantes");
Console.WriteLine($"Postes em bancada: {antesPoste} → {depoisPoste} escritas de intensidade e penumbra.");

float tregua = CostaClimaVisual.LuzAposChuva(.5f, .55f, .03f, .82f);
Testar(tregua > .95f, "a trégua com nuvens abertas e chão molhado muda a paleta");
Testar(CostaClimaVisual.LuzAposChuva(.5f, .55f, .35f, .82f) == 0f, "preserva temporal ativo");
Testar(CostaClimaVisual.LuzAposChuva(.5f, .55f, .03f, .10f) == 0f, "preserva tempo seco");
Testar(CostaClimaVisual.LuzAposChuva(-.1f, .55f, .03f, .82f) == 0f, "preserva noite");
Testar(CostaClimaVisual.LuzAposChuva(.5f, 0f, .03f, .82f) == 0f &&
    CostaClimaVisual.LuzAposChuva(.5f, 1f, .03f, .82f) == 0f, "só entre nuvens");
Testar(CostaClimaVisual.LuzAposChuva(.5f, float.NaN, .03f, .82f) == 0f, "ignora previsão inválida");
for (int sol = -20; sol <= 20; ++sol)
for (int teto = 0; teto <= 10; ++teto)
for (int piso = 0; piso <= 10; ++piso)
for (int chuva = 0; chuva <= 10; ++chuva)
{
    float peso = CostaClimaVisual.LuzAposChuva(sol / 20f, teto / 10f, chuva / 10f, piso / 10f);
    Testar(float.IsFinite(peso) && peso is >= 0f and <= 1f, "coeficiente de cor limitado");
    Testar(CostaClimaVisual.LuzAposChuva(sol / 20f, teto / 10f, (chuva + 1) / 10f, piso / 10f)
        <= peso + .000001f, "chuva apaga a abertura sem saltos");
}

Testar(CostaClimaVisual.TrilhaDoLuar(1f, 0f, 0f, 0f) == 1f, "lua limpa mantém o brilho");
Testar(CostaClimaVisual.TrilhaDoLuar(1f, .25f, 0f, 0f) > .9f, "lua legível com nuvens esparsas");
Testar(CostaClimaVisual.TrilhaDoLuar(1f, .9f, 0f, 0f) == 0f, "sem faixa sob cobertura fechada");
Testar(CostaClimaVisual.TrilhaDoLuar(1f, 0f, 0f, 1f) == 0f, "sem somar luar ao relâmpago máximo");
for (int lua = 0; lua <= 10; lua++)
for (int nuvem = 0; nuvem <= 100; nuvem++)
for (int chuvaNoMar = 0; chuvaNoMar <= 10; chuvaNoMar++)
{
    float fase = lua / 10f, nuvens = nuvem / 100f, chuva = chuvaNoMar / 10f;
    float brilho = CostaClimaVisual.TrilhaDoLuar(fase, nuvens, chuva, 0f);
    float seguinte = CostaClimaVisual.TrilhaDoLuar(fase, nuvens + .01f, chuva, 0f);
    float flash = CostaClimaVisual.TrilhaDoLuar(fase, nuvens, chuva, .5f);
    Testar(brilho >= 0f && brilho <= fase && brilho >= seguinte &&
        brilho - seguinte < .023f && Mathf.Abs(flash - brilho * .5f) < .000001f,
        "transição de cobertura contínua e brilho limitado");
}

float fosca = CostaLuzDetalhe.BrilhoDoVerniz(2, .5f);
float metalica = CostaLuzDetalhe.BrilhoDoVerniz(1, .5f);
float perolada = CostaLuzDetalhe.BrilhoDoVerniz(3, .5f);
Testar(fosca == .22f && metalica == .86f && perolada == .97f, "acabamentos distinguem o verniz externo");
Testar(CostaLuzDetalhe.BrilhoDoVerniz(0, .6f, .75f) < CostaLuzDetalhe.BrilhoDoVerniz(0, .6f),
    "desgaste reduz o brilho de fábrica");
Testar(CostaLuzDetalhe.BrilhoDoVerniz(3, .5f, 1f) == perolada, "repintura perolada não herda desgaste");

bool Cor(Color c) => c.r is > 0 and <= 1 && c.g is > 0 and <= 1 && c.b is > 0 and <= 1 && c.a == 1;

int amarelos = 0, rosas = 0, verdes = 0;
var girosDaCopa = new System.Collections.Generic.HashSet<float>();
var tintasDaCopa = new System.Collections.Generic.HashSet<Color>();
for (int x = -120; x <= 120; x += 8)
for (int z = -48; z <= 248; z += 7)
{
    int hash = unchecked(x * 73856093 ^ z * 19349663) & int.MaxValue;
    if (hash % 3 != 0) continue; // Mesma seleção de árvore/palmeira do jogo.
    var t = CostaAderecosVivos.CopaTropical(hash);
    Testar(Cor(t.Copa) && Cor(t.Ramo) && t.Ramo.grayscale > t.Copa.grayscale, "ramo com contraste, sem transparência");
    Testar(t == CostaAderecosVivos.CopaTropical(hash), "montagem determinística");
    tintasDaCopa.Add(t.Copa);
    tintasDaCopa.Add(t.Ramo);
    girosDaCopa.Add(t.Giro);
    if (hash % 6 != 0) { verdes++; Testar(t.Copa.g > t.Copa.r && t.Ramo.g > t.Ramo.r, "verde"); }
    else if (((hash >> 14) & 1) == 0) { amarelos++; Testar(t.Ramo.g > 2f * t.Ramo.b, "ipê amarelo"); }
    else { rosas++; Testar(t.Ramo.b > t.Ramo.g && t.Ramo.r > t.Ramo.b, "ipê rosa"); }
}
Testar(amarelos > 0 && rosas > 0 && verdes > 0 && tintasDaCopa.Count == 6 && girosDaCopa.Count == 8,
    "três famílias, seis tintas, oito orientações determinísticas");

foreach (Color tinta in new[]{Color.white, new Color(.76f, .74f, .69f), new Color(.42f, .46f, .45f)})
foreach (bool detalhe in new[]{false, true})
foreach (bool mascara in new[]{false, true})
{
    var seco = CostaLuzDetalhe.FilmeDoPasseio(tinta, 0f, mascara, detalhe);
    var inicioDaGaroa = CostaLuzDetalhe.FilmeDoPasseio(tinta, .37f, mascara, detalhe);
    var molhado = CostaLuzDetalhe.FilmeDoPasseio(tinta, 1f, mascara, detalhe);
    Testar(seco.Cor == tinta && seco.Relevo == (detalhe ? .89f : .65f), "calçada seca não muda");
    Testar(inicioDaGaroa.Cor.grayscale < seco.Cor.grayscale && inicioDaGaroa.Brilho == seco.Brilho &&
        inicioDaGaroa.Relevo == seco.Relevo, "absorção dá contraste antes do brilho, preserva o grão");
    Testar(Mathf.Abs(molhado.Brilho - .57f * (mascara ? 1.29f : 1f)) < .000001f &&
        Mathf.Abs(molhado.Relevo - .43f) < .000001f, "limites antigos preservados");
    Testar(CostaLuzDetalhe.FilmeDoPasseio(tinta, float.NaN, mascara, detalhe) == seco, "chuva inválida");
    var anterior = seco;
    for (int i = 1; i <= 256; ++i)
    {
        var atual = CostaLuzDetalhe.FilmeDoPasseio(tinta, i / 256f, mascara, detalhe);
        Testar(Cor(atual.Cor) && atual.Brilho >= anterior.Brilho && atual.Brilho <= 1f &&
            atual.Relevo <= anterior.Relevo && atual.Cor.grayscale <= anterior.Cor.grayscale + .000001f,
            "rampas do piso poroso");
        anterior = atual;
    }
}

foreach (Color tinta in new[]{Color.white, new Color(.91f, .68f, .13f, .85f)})
foreach (bool android in new[]{false, true})
foreach (bool detalhe in new[]{false, true})
foreach (bool mascara in new[]{false, true})
{
    var seca = CostaLuzDetalhe.FilmeDaTintaViaria(tinta, 0f, mascara, detalhe, android);
    var garoa = CostaLuzDetalhe.FilmeDaTintaViaria(tinta, .25f, mascara, detalhe, android);
    var temporal = CostaLuzDetalhe.FilmeDaTintaViaria(tinta, 1f, mascara, detalhe, android);
    Testar(seca.Cor.Equals(tinta) && seca.Relevo == (detalhe ? .78f : .51f), "tinta seca inalterada");
    Testar(garoa.Cor.Equals(tinta) && garoa.Relevo == seca.Relevo && garoa.Brilho > seca.Brilho,
        "o reflexo surge antes de apagar a textura da tinta");
    Testar(Mathf.Abs(temporal.Brilho - (android ? .68f : .91f) * (mascara ? 1f : .77f)) < .000001f &&
        Mathf.Abs(temporal.Relevo - .28f) < .000001f, "mesmo teto de brilho e relevo por plataforma");
    Testar(CostaLuzDetalhe.FilmeDaTintaViaria(tinta, float.NaN, mascara, detalhe, android) == seca,
        "estado inválido volta à tinta seca");
    var anterior = seca;
    for (int i = 1; i <= 256; ++i)
    {
        var agora = CostaLuzDetalhe.FilmeDaTintaViaria(tinta, i / 256f, mascara, detalhe, android);
        float fator = agora.Cor.r / tinta.r;
        Testar(agora.Cor.a == tinta.a && fator >= .96999f && fator <= 1f &&
            Mathf.Abs(agora.Cor.g - tinta.g * fator) < .000001f &&
            Mathf.Abs(agora.Cor.b - tinta.b * fator) < .000001f &&
            agora.Brilho >= anterior.Brilho && agora.Relevo <= anterior.Relevo,
            "mesmo tom da sinalização e rampas contínuas");
        anterior = agora;
    }
}

float LuminanciaAtelie(Color c)
{
    static double Linear(double v) => v <= .04045 ? v / 12.92 : Math.Pow((v + .055) / 1.055, 2.4);
    return (float)(.2126 * Linear(c.r) + .7152 * Linear(c.g) + .0722 * Linear(c.b));
}
for (int g = 0; g <= 20; ++g)
for (int b = 0; b <= g; ++b)
{
    var ambar = new Color(1f, g / 20f, b / 20f, .8f);
    var principal = CostaLuzDetalhe.LuzDoAtelie(ambar, true);
    var apoio = CostaLuzDetalhe.LuzDoAtelie(ambar, false);
    Testar(Mathf.Abs(LuminanciaAtelie(principal) - LuminanciaAtelie(ambar)) < .000001f &&
        Mathf.Abs(LuminanciaAtelie(apoio) - LuminanciaAtelie(ambar)) < .000001f,
        "focos mantêm luminância linear");
    Testar(principal.a == ambar.a && apoio.a == ambar.a && principal.r <= 1f &&
        principal.b >= 0f && principal.r - principal.b <= apoio.r - apoio.b + .000001f &&
        apoio.r - apoio.b <= ambar.r - ambar.b + .000001f, "apoio mais quente que o foco principal");
}
var ambarDoAtelie = new Color(1f, .76f, .43f);
Testar(CostaLuzDetalhe.LuzDoAtelie(ambarDoAtelie, true).b > .70f &&
    CostaLuzDetalhe.LuzDoAtelie(ambarDoAtelie, false).b < .66f, "o foco neutro deixa ler a pintura sob a luz de apoio");

var caisNoturno = CostaLuzDetalhe.EmissaoDoHorizonte(0, 1f);
var torresNoturnas = CostaLuzDetalhe.EmissaoDoHorizonte(1, 1f);
var hoteisNoturnos = CostaLuzDetalhe.EmissaoDoHorizonte(2, 1f);
Testar(caisNoturno.r > caisNoturno.b && torresNoturnas.b > torresNoturnas.r &&
    hoteisNoturnos.r > hoteisNoturnos.g && hoteisNoturnos.b > caisNoturno.b, "três paletas no horizonte");
Testar(CostaLuzDetalhe.EmissaoDoHorizonte(0, .22f).r > 0f &&
    CostaLuzDetalhe.EmissaoDoHorizonte(1, .22f) == Color.black, "as torres acendem depois do cais");
for (int bairro = 0; bairro < 3; ++bairro)
{
    var anterior = Color.black;
    Testar(CostaLuzDetalhe.EmissaoDoHorizonte(bairro, 0f) == anterior &&
        CostaLuzDetalhe.EmissaoDoHorizonte(bairro, float.NaN) == anterior, "sem emissão durante o dia");
    for (int i = 1; i <= 256; ++i)
    {
        var atual = CostaLuzDetalhe.EmissaoDoHorizonte(bairro, i / 256f);
        Testar(atual.a == 1f && atual.r >= anterior.r && atual.g >= anterior.g &&
            atual.b >= anterior.b && atual.r <= 1.58f && atual.g <= 1.58f && atual.b <= 1.58f &&
            atual.r - anterior.r < .017f && atual.g - anterior.g < .017f && atual.b - anterior.b < .017f,
            "emissão estável, com transição suave e limite anterior por canal");
        anterior = atual;
    }
}

var originalVitrine = new Color(.91f, .78f, .62f);
var tiposVitrine = new[]{ CostaLuzDetalhe.Vitrine.Cafe, CostaLuzDetalhe.Vitrine.Joalheria,
    CostaLuzDetalhe.Vitrine.Informatica };
var cafe = CostaLuzDetalhe.TomDaVitrine(originalVitrine, tiposVitrine[0], 1f, 1f);
var joias = CostaLuzDetalhe.TomDaVitrine(originalVitrine, tiposVitrine[1], 1f, 1f);
var informatica = CostaLuzDetalhe.TomDaVitrine(originalVitrine, tiposVitrine[2], 1f, 1f);
Testar(cafe.r > cafe.g && cafe.g > cafe.b && cafe.b < joias.b, "café âmbar");
Testar(joias.r > joias.g && joias.g > joias.b && joias.g > cafe.g, "joalheria creme");
Testar(informatica.b > informatica.g && informatica.g > informatica.r, "informática fria");
Testar(CostaLuzDetalhe.TomDaVitrine(originalVitrine, CostaLuzDetalhe.Vitrine.Padrao, 1f, 1f)
    == originalVitrine, "não altera outros estabelecimentos");
foreach (var tipo in tiposVitrine)
{
    Testar(CostaLuzDetalhe.TomDaVitrine(originalVitrine, tipo, 0f, 1f) == originalVitrine, "dia preservado");
    Testar(CostaLuzDetalhe.TomDaVitrine(originalVitrine, tipo, 1f, 0f) == originalVitrine, "fechada preservada");
    Testar(CostaLuzDetalhe.TomDaVitrine(originalVitrine, tipo, float.NaN, 1f) == originalVitrine, "hora inválida preservada");
    for (int n = 0; n <= 100; n++)
    for (int aberto = 0; aberto <= 10; aberto++)
    {
        Color atual = CostaLuzDetalhe.TomDaVitrine(originalVitrine, tipo, n / 100f, aberto / 10f);
        Color depois = CostaLuzDetalhe.TomDaVitrine(originalVitrine, tipo, (n + 1) / 100f, aberto / 10f);
        Testar(Cor(atual) && Mathf.Abs(depois.r - atual.r) < .015f && Mathf.Abs(depois.g - atual.g) < .015f &&
            Mathf.Abs(depois.b - atual.b) < .015f, "cores seguras; transição sem salto");
    }
}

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
    if (maximo == 64)
        Testar(CostaSondasDaRua.PedeCaptura(perfil, pressao) == (perfil >= 3 && pressao < 4), "consulta ao driver");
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
// Mesmo balanço da luz nos perfis normal e econômico. Silenciar o
// bloom mesmo com o volume base em Ultra, sem adulterar a gradação.
foreach (float altura in new[]{ -1f, -.10f, 0f, .08f, .33f, 1f })
foreach (float chuva in new[]{ 0f, .25f, 1f })
foreach (float neblina in new[]{ 0f, .8f, 1f })
foreach (float noite in new[]{0f, .5f, 1f})
{
    CostaLuzDaRua.Fotografia Foto(int perfil, int pressao, bool movel, bool extremo, bool reduzir) =>
        new(altura, noite, chuva, chuva, neblina, .9f, movel, perfil, pressao, extremo, reduzir);
    var ultra = Foto(4, 0, false, false, false);
    Testar(Cor(ultra.Sombras) && Cor(ultra.Luzes), "crominância");
    Testar(ultra.Sombras.b > ultra.Sombras.r && ultra.Luzes.r > ultra.Luzes.b, "direção de cor");
    Testar(ultra.Base.w is >=0 and <.02f && ultra.Topo.w is >-.02f and <=0, "margem tonal");
    Testar(ultra.Temperatura is >-6 and <6 && ultra.Contraste is >-2 and <7, "balanço");
    Testar(ultra.Halo is >0 and <.20f && ultra.Limiar > 1 && ultra.FiltragemFina, "óptica");
    var leve = Foto(0, 0, true, true, false);
    Testar(leve.Halo == 0f && leve.Vinheta == 0f && leve.Saturacao == 0f && leve.Temperatura == 0f &&
        leve.Sombras == Color.gray && leve.Luzes == Color.gray, "extremo neutro");
    var acessivel = Foto(4, 0, false, false, true);
    Testar(acessivel.Halo == 0f && !acessivel.FiltragemFina && acessivel.Luzes == ultra.Luzes, "redução de clarões");
    foreach (bool movel in new[]{false,true})
    for (int perfil = 0; perfil <= 4; perfil++)
    for (int pressao = 0; pressao <= 4; pressao++)
    {
        var foto = Foto(perfil, pressao, movel, false, false);
        Testar((foto.Halo > 0) == (!movel && perfil >= 2 && pressao < 3), "custo de halo");
        Testar(foto.FiltragemFina == (!movel && perfil >= 3 && pressao == 0), "filtragem");
        Testar(foto.Sombras == ultra.Sombras && foto.Luzes == ultra.Luzes &&
            foto.Contraste == ultra.Contraste && foto.Saturacao == ultra.Saturacao, "gradação estável");
    }
}
for (int i = 0; i <= 100; ++i)
{
    float f = i / 100f;
    var baixo = CostaLuzDetalhe.Facho(0f, false, f, 0f);
    var alto = CostaLuzDetalhe.Facho(1f, false, f, 0f);
    var celular = CostaLuzDetalhe.Facho(f, true, f, 0f);
    Testar(alto.Alcance > baixo.Alcance && baixo.Alcance > celular.Alcance, "alcance progressivo");
    Testar(alto.Externo < baixo.Externo && baixo.Inclinacao > alto.Inclinacao, "facho longo estreito");
    Testar(alto.Interno < alto.Externo && baixo.Interno < baixo.Externo, "crista");
    Testar(CostaLuzDetalhe.Facho(1f, false, f, 1f).Intensidade <= alto.Intensidade, "sem superexposição na chuva");
    Testar(CostaLuzDetalhe.SombraDeContato(f, .16f, false) >= 0f, "sombra limitada");
    Testar(CostaLuzDetalhe.ReboteDoPiso(f, 8f) <= .95f, "rebote limitado");
    float penumbra = CostaLuzDetalhe.PenumbraDeContato(f);
    Testar(penumbra is >= 1f and <= 2.12f &&
        penumbra <= CostaLuzDetalhe.PenumbraDeContato(f + .01f), "penumbra cresce com separação");
    var amostra = CostaLuzDetalhe.MisturaDeRebote(Color.white, Color.white, Color.white,
        new Color(.62f, .42f, .28f), f, 0f);
    Testar(Cor(amostra) && amostra.r >= amostra.g && amostra.g >= amostra.b, "rebote de piso colorido linear");
}
// Faróis da oficina: cor muda sem alterar a luminância de referência da
// lente ou do facho (o shader da chuva usa esses mesmos pesos em linear).
float Linear(float v) => v <= .04045f ? v / 12.92f : MathF.Pow((v + .055f) / 1.055f, 2.4f);
float Luminancia(Color c) => .2126f * Linear(c.r) + .7152f * Linear(c.g) + .0722f * Linear(c.b);
var original = CostaLuzDetalhe.TomDoFarol(0);
Testar(original.Emissao == new Color(.91f, .79f, .58f) && original.Facho == new Color(1f, .923f, .795f),
    "preserva ótica de fábrica");
for (int nivel = 1; nivel <= 3; nivel++)
{
    var (lente, facho) = CostaLuzDetalhe.TomDoFarol(nivel);
    foreach (Color c in new[] { lente, facho })
    {
        Testar(Cor(c), "sem canal fora da faixa");
        Testar(nivel switch
        {
            1 => c.r == c.g && c.g == c.b,
            2 => c.r < c.g && c.g < c.b,
            _ => c.r > c.g && c.g > c.b && c.r - c.b > .5f
        }, "tom da lente acompanha o facho");
    }
    Testar(MathF.Abs(Luminancia(lente) - Luminancia(original.Emissao)) < .0002f, "luz da lente");
    Testar(MathF.Abs(Luminancia(facho) - Luminancia(original.Facho)) < .0002f, "luz na pista e na chuva");
}
// Frear ao trocar de sentido é diferente de acelerar de ré.
foreach (float v in new[] { -12f, 0f, 12f })
{
    Testar(CostaLuzDetalhe.PedidoDeFreio(true, 0f, v), "botão de freio mesmo parado");
    Testar(!CostaLuzDetalhe.PedidoDeFreio(false, 0f, v), "soltar o acelerador");
    Testar(!CostaLuzDetalhe.PedidoDeFreio(false, .03f, v) &&
        !CostaLuzDetalhe.PedidoDeFreio(false, -.03f, v), "zona morta do pedal");
    Testar(CostaLuzDetalhe.PedidoDeFreio(false, -.031f, v) == (v > 0f), "ré só freia indo para frente");
    Testar(CostaLuzDetalhe.PedidoDeFreio(false, .031f, v) == (v < 0f), "sair da ré");
}
foreach (int hz in new[] { 15, 30, 45, 60, 90, 120, 240 })
foreach (bool reduzir in new[] { false, true })
{
    float intensidade = 0f, pico = reduzir ? .375f : 1f;
    foreach (bool pisando in new[] { true, false })
    {
        for (int i = 0; i <= hz / 4; ++i)
        {
            float anterior = intensidade;
            intensidade = CostaLuzDetalhe.FreioDaLanterna(anterior, pisando, reduzir, 1f / hz);
            Testar(intensidade >= 0f && intensidade <= pico &&
                (pisando ? intensidade >= anterior : intensidade <= anterior), "sem pulso na lanterna");
            if (reduzir) Testar(MathF.Abs(anterior - intensidade) <= 2f / hz + .00001f, "transição acessível");
        }
        Testar(intensidade == (pisando ? pico : 0f), "resposta do freio independe do FPS");
    }
}
Testar(CostaLuzDetalhe.FreioDaLanterna(1f, true, true, 0f) == .375f, "ativar clarões reduzidos durante freada");
Testar(CostaLuzDetalhe.FreioDaLanterna(.25f, true, false, float.NaN) == .25f, "tempo de quadro inválido");
Testar(!CostaLuzDetalhe.FarolAlto(21, 0, false) && CostaLuzDetalhe.FarolAlto(21, 0, true), "histerese do alto");
Testar(!CostaLuzDetalhe.FarolAlto(25, .8f, true) && !CostaLuzDetalhe.FarolAlto(-35,0,true), "chuva e ré");
Testar(!CostaLuzDetalhe.SombraDoPoste(false, 1, 5, true), "não projeta em perfil baixo");
Testar(CostaLuzDetalhe.SombraDoPoste(true, 1, 16, true) && !CostaLuzDetalhe.SombraDoPoste(true, 1, 16, false), "histerese do poste");
Testar(!CostaLuzDetalhe.TrocarPoste(11f, 13f) && CostaLuzDetalhe.TrocarPoste(10f, 13f),"troca de poste estável");
// Teto de sombras reais para evitar atlas 4K por câmera; nem o
// custo do SSAO nem a qualidade escolhida vazam para o modo econômico.
foreach (bool dupla in new[]{ false, true })
foreach (bool memoria in new[]{ false, true })
for (int pressao = 0; pressao < 6; pressao++)
for (int qualidade = 0; qualidade < 5; qualidade++)
for (int escolha = 0; escolha <= 2; escolha++)
{
    int ao = CostaLuzDetalhe.OclusaoDaRua(escolha, true, false, qualidade, pressao, memoria, !dupla);
    bool aceita = qualidade >= 2 && !dupla && !memoria && pressao < 2;
    Testar(ao == (!aceita ? 0 : qualidade == 2 || pressao > 0 ? Math.Min(escolha, 1) : escolha), "SSAO por câmera/perfil");
    Testar(CostaLuzDetalhe.OclusaoDaRua(escolha, true, true, qualidade, pressao, memoria, !dupla) == 0, "SSAO no Super Batata");
    var sombra = CostaLuzDetalhe.OrcamentoSombraDaRua(qualidade * 45, 4096, 4, dupla, memoria, pressao);
    bool reduzida = dupla || memoria || pressao >= 2;
    Testar(qualidade == 0 ? sombra == (0, 512, 1) : sombra.Distancia <= (reduzida ? 48 : 82) &&
        sombra.Lado <= (reduzida ? 1024 : 2048) && sombra.Faixas <= (reduzida ? 2 : 4), "orçamento de sombra próxima");
}
Testar(CostaLuzDetalhe.Oclusao(2, true, false, 0) == 2 && CostaLuzDetalhe.Oclusao(2, true, false, 2) == 0 &&
    CostaLuzDetalhe.Oclusao(2, false, false, 0) == 0 && CostaLuzDetalhe.Oclusao(2, true, true, 0) == 0, "orçamento SSAO");
Testar(CostaLuzDetalhe.ReboteDoPiso(0f,4f) == 0f && CostaLuzDetalhe.ReboteDoPiso(2f,0f) == 0f, "porta e interruptor");
// A regra que alimenta o Volume não deve alocar objetos por quadro.
float somar = 0f;
long inicio = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 50000; ++i)
{
    var amostra = new CostaLuzDaRua.Fotografia(i / 50000f, 0f, .75f, 0f, 0f, 0f, false, 4, 1, false, false);
    somar += amostra.Contraste;
}
long alocados = GC.GetAllocatedBytesForCurrentThread() - inicio;
Testar(somar > 0 && alocados <= 128, "alocação da regra de gradação");
// A abertura responde ao mesmo relógio e clima da rua, sem flashes.
for (int h = -100; h <= 100; h++)
for (int n = 0; n <= 20; n++)
for (int r = 0; r <= 20; r++)
{
    float altura = h * .01f, nuvens = n * .05f, chuva = r * .05f;
    float f = CostaLuzDetalhe.EntradaDiurna(altura, nuvens, chuva);
    Testar(f is >= 0f and <= 1f && (h >= -3 || f == 0f), "entrada difusa não fica acesa à noite");
    Testar(f <= CostaLuzDetalhe.EntradaDiurna(altura + .01f, nuvens, chuva) &&
        f >= CostaLuzDetalhe.EntradaDiurna(altura, nuvens + .05f, chuva) &&
        f >= CostaLuzDetalhe.EntradaDiurna(altura, nuvens, chuva + .05f), "transição gradual com céu e chuva");
    Testar(Cor(CostaLuzDetalhe.CorDaFachada(altura, nuvens)), "faixa útil de cor");
}
foreach (bool visivel in new[] { false, true })
foreach (bool a in new[] { false, true })
foreach (bool b in new[] { false, true })
{
    Testar(CostaLuzDetalhe.PisoIluminado(visivel, 0f, a, b) == (visivel && (a || b)), "à noite segue os interruptores");
    Testar(CostaLuzDetalhe.PisoIluminado(visivel, .1f, a, b) == visivel, "luz natural independente do interruptor");
}
// Dia 16: cubos reaproveitados, faixas suaves e perfis econômicos sem sondas no vidro.
for (int hora = 0; hora <= 100; hora++)
for (int clima = 0; clima <= 100; clima++)
{
    float noite = hora * .01f, nuvens = clima * .01f;
    foreach (var (dentro, orla) in new[] {(false, false), (false, true), (true, false)})
    {
        float atual = CostaLuzDetalhe.IntensidadeDoReflexo(noite, nuvens, dentro, orla);
        float depois = CostaLuzDetalhe.IntensidadeDoReflexo(noite + .01f, nuvens, dentro, orla);
        float coberto = CostaLuzDetalhe.IntensidadeDoReflexo(noite, nuvens + .01f, dentro, orla);
        Testar(atual is >= .13f and <= 1.02f && atual >= depois && atual >= coberto &&
            atual - depois <= .009f && atual - coberto <= .004f, "transição de cada zona");
        if (dentro) Testar(atual >= .65f, "garagem e oficina conservam luz ao anoitecer");
    }
}
foreach (bool mundo in new[] {false, true})
foreach (bool movel in new[] {false, true})
foreach (bool local in new[] {false, true})
foreach (bool captura in new[] {false, true})
for (int preset = 0; preset < 5; preset++)
for (int carga = 0; carga < 6; carga++)
for (int tier = 0; tier < 4; tier++)
{
    float f = CostaLuzDetalhe.MisturaDaSondaNoVidro(mundo, preset, movel, tier, carga, captura, local);
    Testar(f is 0f or .42f or .55f or .85f, "pesos conhecidos");
    if (!mundo || carga >= 5 || movel && (preset <= 1 || tier >= 2 || !local))
        Testar(f == 0f, "nenhuma leitura de sonda no vidro leve");
    else if (movel) Testar(f == .42f, "só cubo estático no celular");
    else if (captura) Testar(f == .85f, "conserva cubo pronto no desktop");
    else Testar(f == (local || preset >= 2 ? .55f : 0f), "fallback de sonda no desktop");
}
var metalica16 = CostaLuzDetalhe.ReflexoDaPintura(1);
var fosca16 = CostaLuzDetalhe.ReflexoDaPintura(2);
var perola16 = CostaLuzDetalhe.ReflexoDaPintura(3);
Testar(fosca16.Metal < perola16.Metal && perola16.Metal < metalica16.Metal, "metallic não cromado");
Testar(fosca16.Polimento < metalica16.Polimento && metalica16.Polimento < perola16.Polimento &&
    fosca16.Verniz == 0f && perola16.Verniz > metalica16.Verniz, "assinatura óptica da oficina");
Console.WriteLine($"Fotografia: 50000 cálculos isolados, {alocados} B gerenciados.");
Console.WriteLine($"Luz: {total} verificações de regras, sem renderização.");
