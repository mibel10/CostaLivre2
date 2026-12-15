using CostaLivre;
using static CostaLivre.CostaFaixasHud;

int contagem = 0;
void Verificar(bool ok, string caso)
{
    contagem++;
    if (!ok) throw new InvalidOperationException(caso);
}

foreach (float largura in new[] { 650f, 740f, 745f, 840f, 960f, 1280f, 2200f })
foreach (var (mapa, coluna) in new[] { (170, 196), (152, 164), (216, 226) })
{
    Canal canal = new(largura, mapa, largura - coluna);
    Verificar(canal.Centro - canal.Largura / 2 >= mapa + 10 &&
        canal.Centro + canal.Largura / 2 <= largura - coluna - 10 &&
        canal.Largura >= 188 && canal.Largura <= 520, "faixa não invade mapa nem estado");
}
foreach (var (w,h) in new[] { (640,360), (1024,768), (1280,720), (1920,1080), (2560,1080), (3840,2160) })
foreach (float superior in new[] { 0f, 8f, h * .08f })
foreach (float inferior in new[] { 0f, 24f, h * .08f })
foreach (float escala in new[] { .5f, 1f, 1.3f, 1.6f, 3.5f })
foreach (bool segundo in new[] { false, true })
{
    var parte = Metade(segundo, h, superior, h - superior - inferior, w * .84f, escala);
    Verificar(parte.Topo >= (segundo ? h / 2 : superior) &&
        parte.Topo + parte.Altura <= (segundo ? h - inferior : h / 2) + .01f &&
        parte.Altura >= 170f * parte.Escala - .01f && 620f * parte.Escala <= w * .84f + .01f &&
        parte.Escala <= escala && parte.Escala > 0, "painéis de P1 e P2 com recorte assimétrico");
}
Verificar(!CabeCurva(30, 180, 56, true, true) && CabeCurva(30, 180, 56, true, false),
    "ceder a orientação secundária, nunca a interação");
Verificar(Segundos(0) == 0 && Segundos(.01f) == 1 && Segundos(9.001f) == 10 &&
    Segundos(-.1f) == -1 && Segundos(float.NaN) == -1 && Segundos(float.PositiveInfinity) == -1 &&
    Segundos(float.MaxValue) == int.MaxValue, "cronômetro arredondado para cima sem resíduos inválidos");
Console.WriteLine($"{contagem} verificações de composição do HUD passaram.");
