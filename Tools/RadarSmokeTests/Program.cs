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

int antesRadar = contagem;
CostaRadar.Exploracao pedestre = default;
Verificar(pedestre.EmCurso(50,40,0) && !pedestre.EmCurso(50.02f,40,2.6) &&
    pedestre.EmCurso(50.5f,40,2.7) && pedestre.EmCurso(50.5f,40,4.9) &&
    !pedestre.EmCurso(50.5f,40,5.3), "contextual orienta pedestre em movimento, não trepidações");
static bool Perto(float a, float b, float tolerancia = .001f) => Math.Abs(a - b) <= tolerancia;
foreach (var (w, h) in new[] { (102f, 57f), (140f, 84f), (142f, 77f), (152f, 96f),
    (160f, 97f), (191f, 120f), (662f, 361f), (1830f, 800f) })
foreach (int hz in new[] { 10, 30, 45, 60, 90, 120 })
foreach (bool reduzido in new[] { false, true })
foreach (bool dirigindo in new[] { false, true })
{
    float velocidade = dirigindo ? 46f : 6f;
    CostaRadar.Lente ida = default, volta = default;
    CostaRadar.Planta a = default, b = default;
    for (int i = 0; i <= 2 * hz; i++)
    {
        double t = i / (double)hz;
        float x = velocidade * (float)t;
        a = ida.Amostrar(x, 13f, t, dirigindo, reduzido, w, h);
        b = volta.Amostrar(-52f, 773f - x, t, dirigindo, reduzido, w, h);
        var um = a.Tela(x, 13f);
        var dois = b.Tela(-52f, 773f - x);
        Verificar(um.X <= w / 2 + .01f && Perto(um.Y,h / 2) &&
            Perto(dois.X, w / 2) && dois.Y <= h / 2 + .01f, "P1 leste e P2 sul independentes");
        Verificar(um.X >= w / 2 - h * .146f && dois.Y >= h * .354f,
            "antecipação com recuo limitado");
        Verificar(Perto(a.Escala, b.Escala, .01f), "mesma escala em eixos e posições distintos");
        if (reduzido) Verificar(Perto(um.X, w / 2) && Perto(dois.Y, h / 2),
            "reduzir movimento trava a lente, não a projeção");
        var regua = CostaRadar.Regua(a.Escala, Math.Min(35f, w * .24f));
        Verificar(regua.Pixels <= Math.Min(35f,w * .24f) + .01f && regua.Metros > 0 &&
            Perto(regua.Metros * a.Escala, regua.Pixels), "régua proporcional à escala dinâmica");
        var mundo = a.Mundo(um.X, um.Y);
        Verificar(Perto(mundo.X,x) && Perto(mundo.Z,13f), "conversão ida e volta");
    }
    var jogador = a.Tela(velocidade * 2f, 13f);
    if (!reduzido && h >= 77f)
        Verificar(jogador.X < w / 2 - .5f && a.Escala < h / (dirigindo ? 108f : 72f), "mapa antecipa movimento real");
    var norte = a.Tela(velocidade * 2f, 21f);
    var leste = a.Tela(velocidade * 2f + 8f, 13f);
    Verificar(Perto(norte.X, jogador.X) && norte.Y < jogador.Y && leste.X > jogador.X &&
        Perto(leste.Y, jogador.Y), "eixos da textura e seta");
    for (int angulo = 0; angulo < 360; angulo += 5)
    {
        float dx = MathF.Cos(angulo * MathF.PI / 180);
        float dy = MathF.Sin(angulo * MathF.PI / 180);
        var ponto = CostaRadar.Borda(jogador.X + 5000 * dx, jogador.Y + 5000 * dy, jogador.X, jogador.Y, w, h, 9f);
        Verificar(ponto.X >= 8.999f && ponto.Y >= 8.999f &&
            ponto.X <= w - 8.999f && ponto.Y <= h - 8.999f, "sem vazamento além da moldura");
        float sx = ponto.X - jogador.X, sy = ponto.Y - jogador.Y;
        Verificar(MathF.Abs(dx * sy - dy * sx) < .002f && dx * sx + dy * sy > 0,
            "interseção sem distorcer o rumo do destino");
        foreach (bool chegada in new[] { true, false })
        {
            var selo = CostaControlesHud.SeloDeAndar(ponto.X,ponto.Y,w,h,28,chegada,jogador.X,jogador.Y);
            float ax = selo.X - jogador.X, ay = selo.Y - jogador.Y;
            Verificar(selo.X >= 7f && selo.X <= w - 7f && selo.Y >= 7f && selo.Y <= h - 7f &&
                ax * ax + ay * ay >= 16f * 16f, "ícone de outro piso não invade a seta");
        }
    }
    var salto = ida.Amostrar(-135f, 721f, 2.02, dirigindo, reduzido, w, h);
    Verificar(salto.X == -135f && salto.Z == 721f, "teleporte não deixa rastro");
    var pausa = volta.Amostrar(42f, -1f, 9.0, dirigindo, reduzido, w, h);
    Verificar(pausa.X == 42f && pausa.Z == -1f, "retorno do mapa/pausa");
}
var corrida = CostaRadar.Destinos<int>(1, 2, 3);
var passeio = CostaRadar.Destinos<int>(null, 2, 3);
var livre = CostaRadar.Destinos<int>(null, null, 3);
Verificar(corrida == (1, 2, false) && passeio == (2, 3, true) && livre == (3, (int?)null, false) &&
    CostaRadar.Destinos<int>(null,null,null) == default,
    "GPS não desvia a etapa obrigatória, missão visível com GPS, mapa livre sem rota");
foreach (int hz in new[] { 10, 30, 45, 60, 90, 120 })
{
    int buscas = 0;
    double ultima = -1;
    for (int i = 0; i <= hz * 60; i++)
    {
        double agora = i / (double)hz;
        if (CostaRadar.Recalcular(agora, ultima, 81f, 94f, true))
        {
            buscas++;
            ultima = agora;
        }
        Verificar(!CostaRadar.Recalcular(agora, ultima, 81f, 94f, true), "HUD não recalcula o caminho no mesmo quadro");
    }
    Verificar(buscas >= 94 && buscas <= 110, "consulta limitada inclusive em perseguição");
}
Verificar(!CostaRadar.Recalcular(1.99, 0, 0, 0, false) &&
    CostaRadar.Recalcular(2, 0, 0, 0, false) && !CostaRadar.Recalcular(15, 0, 0, 0, true),
    "recuperar NavMesh tardia, sem recálculo ocioso após sucesso");
Console.WriteLine($"{contagem - antesRadar} verificações de mapa, escala, trajetos, etapas e duas lentes passaram.");
