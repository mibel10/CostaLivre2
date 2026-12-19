using CostaLivre;
using static CostaLivre.CostaFaixasHud;

int contagem = 0;
void Verificar(bool ok, string caso)
{
    contagem++;
    if (!ok) throw new InvalidOperationException(caso);
}

// Both camera layouts and all HUD elements share the same safe viewport.
foreach (var (w,h) in new[] { (640,360), (1024,768), (1920,1080), (2560,1080), (3840,1080), (720,1280) })
foreach (bool lado in new[] { false, true })
foreach (bool segundo in new[] { false, true })
foreach (float margem in new[] { 0f, .03f, .09f })
{
    var v = VistaDupla(segundo, lado);
    float sx = margem * w, sy = margem * h;
    var area = RecorteDupla(segundo, lado, w, h, sx, sy, w - 2*sx, h - 2*sy, 1.25f);
    Verificar(v.W*v.H == .5f && (lado ? v.X == (segundo ? .5f : 0f) : v.Y == (segundo ? 0f : .5f)),
        "metade correta da câmera");
    Verificar(area.Escala > 0f && area.Esquerda >= sx && area.Topo >= sy &&
        area.Esquerda >= v.X * w - .01f && area.Esquerda + area.Largura <= (v.X + v.W)*w + .01f &&
        area.Topo >= (1f - v.Y - v.H) * h - .01f && area.Topo + area.Altura <= (1f - v.Y)*h + .01f,
        "HUD confinado à metade segura");
    Verificar(area.Largura / area.Escala >= 619.99f && area.Altura / area.Escala >= 169.99f,
        "recorte aloja HUD sem sobrepor a outra metade");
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
    var repetida = ida.Amostrar(velocidade * 2f, 13f, 2.0, dirigindo, reduzido, w, h);
    Verificar(repetida.X == a.X && repetida.Z == a.Z && repetida.Escala == a.Escala,
        "redesenho no mesmo instante mantém antecipação e abertura");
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

int antesRumo = contagem;
foreach (var (x, z, graus, quadro) in new[] { (0,1,0,0), (1,1,45,8), (1,0,90,16), (1,-1,135,24),
    (0,-1,180,32), (-1,-1,-135,40), (-1,0,-90,48), (-1,1,-45,56) })
{
    Verificar(Perto(CostaRumo.Angulo(x,z), graus) && CostaRumo.Indice(graus,64) == quadro,
        "rumo do corpo e orientação do atlas");
    Verificar(CostaRumo.Projetar(41*x,41*z,graus,58,true,out var sentido) && Perto(sentido,0),
        "mesmo alvo nos cardeais, mapa e bússola");
}
Verificar(CostaRumo.Angulo(.002f, .002f, 73f) == 73 && CostaRumo.Angulo(float.NaN, 1, 73) == 73 &&
    CostaRumo.Angulo(float.PositiveInfinity, 1, 73) == 73 &&
    CostaRumo.Angulo(0,0,float.NaN) == 0 && CostaRumo.Indice(float.NaN,64) == 0 &&
    CostaRumo.Indice(359f,64) == 0, "mergulho, impacto, entradas inválidas e volta a norte");
Verificar(!CostaRumo.Projetar(1,0,0,45,true,out _) &&
    !CostaRumo.Projetar(20,0,0,45,false,out _) &&
    CostaRumo.Projetar(699,0,0,45,true,out var direitaExtrema) && direitaExtrema == 1 &&
    CostaRumo.Projetar(-699,0,0,45,true,out var esquerdaExtrema) && esquerdaExtrema == -1 &&
    CostaRumo.Projetar(0,10,359,40,false,out var rumoZero) && Perto(rumoZero,1f/40f),
    "borda do campo de visão, ponto no lugar do jogador e volta de 359 graus");
Verificar(CostaRumo.Projetar(0f, 2f, 0f, 45f, false, out var perto) && perto == 0f &&
    CostaRumo.Projetar(155f, 0f, 90f, 45f, false, out var longe) && longe == 0f &&
    !CostaRumo.Projetar(0f, MathF.BitDecrement(2f), 0f, 45f, true, out _) &&
    !CostaRumo.Projetar(MathF.BitIncrement(155f), 0f, 90f, 45f, false, out _) &&
    !CostaRumo.Projetar(float.NaN, 0f, 0f, 45f, true, out _) &&
    !CostaRumo.Projetar(0f, float.MaxValue, 0f, 45f, true, out _),
    "a bússola valida o vetor antes de extrair o rumo, inclusive nos limites de distância");

foreach (float w in new[] { 601f, 948f, 1750f })
foreach (float h in new[] { 357f, 490f, 1050f })
foreach (float raio in new[] { 9.5f,13f,22f })
for (int i=0; i<360; i++)
{
    float seno = MathF.Sin(i * MathF.PI / 180), cosseno = MathF.Cos(i * MathF.PI / 180);
    var naTela = CostaRumo.Localizar(w*.5f + seno*50, h*.5f - cosseno*50,w,h,73,raio);
    Verificar(!naTela.Fora && naTela.Rumo == 73 &&
        Perto(naTela.X, w*.5f + seno*50) && Perto(naTela.Y, h*.5f - cosseno*50),
        "panorâmica não muda o rumo de um jogador visível");
    var fora = CostaRumo.Localizar(w*.5f + seno*2000, h*.5f - cosseno*2000,w,h,73,raio);
    Verificar(fora.Fora && fora.X >= raio && fora.X <= w-raio && fora.Y >= raio && fora.Y <= h-raio &&
        CostaRumo.Indice(fora.Rumo,64) == CostaRumo.Indice(i,64), "voltar ao jogador sem cortar a seta");
}

// Amostragem de produção, não uma recriação. Confere cobertura da textura e
// posição da ponta por setor em todos os 64 quadros dos dois atlas gerados.
foreach (bool olhar in new[] { false, true })
for (int i=0; i<64; i++)
{
    int tamanho = olhar ? 20 : 32;
    float seno = MathF.Sin(i * 2f * MathF.PI / 64), cosseno = MathF.Cos(i * 2f * MathF.PI / 64);
    var uv = CostaRumo.Recorte(i,8,tamanho);
    Verificar(uv.U > (i%8) / 8f && uv.U + uv.Lado < (i%8+1) / 8f &&
        uv.V > (i/8) / 8f && uv.V + uv.Lado < (i/8+1) / 8f, "sem vazamento de UV entre quadros");
    int frente = 0, costa = 0;
    float tinta = 0;
    for (int y=0; y<tamanho; y++)
    for (int x=0; x<tamanho; x++)
    {
        var pixel = CostaRumo.Amostra(x,y,tamanho,seno,cosseno,olhar);
        Verificar(pixel.Cobertura >= 0 && pixel.Cobertura <= 1 &&
            pixel.Interior >= 0 && pixel.Interior <= 1, "cobertura e antisserrilhado");
        if (pixel.Cobertura <= 0) continue;
        tinta += pixel.Interior;
        float u = (x+.5f)/tamanho - .5f, v = (y+.5f)/tamanho - .5f;
        float rumo = u*seno + v*cosseno;
        if (rumo > .35f) frente++;
        if (rumo < (olhar ? 0f : -.38f)) costa++;
    }
    Verificar(frente > 0 && costa == 0 && tinta > (olhar ? 4f : 20f), $"orientação do quadro {i} (câmera: {olhar})");
}
Console.WriteLine($"{contagem - antesRumo} verificações do indicador de jogador, bússola e dois atlas passaram.");
Console.WriteLine($"Total: {contagem} verificações .NET. Não é uma captura da Unity.");

int antesPolimento = contagem;
foreach (float topo in new[] { 0f, 27f, 64f, 101f, 142f, 203f })
foreach (float limite in new[] { 45f, 64f, 104f, 173f, 204f, 280f })
foreach (float acao in new[] { 0f, 30f, 55f, 120f })
{
    float y = TopoDaAcao(topo);
    float espaco = AlturaDaAcao(y, limite, acao);
    Verificar(y >= 62 && y >= topo + 5 && espaco >= 0 && espaco <= acao &&
        (espaco == 0 || y + espaco <= limite), "ação não invade HUD ou área de toque");
    if (limite - y >= acao)
        Verificar(espaco == acao, "não cortar uma ação que cabe inteira");
}

foreach (int pontos in new[] { 0, 1, 2, 96 })
foreach (float origem in new[] { -1f, 0f, 25f, 624.99f, 625f, 625.01f, float.NaN, float.PositiveInfinity })
foreach (float destino in new[] { -1f, 0f, 3.99f, 4f, 4.01f, 64f, float.NaN, float.PositiveInfinity })
    Verificar(CostaRadar.RotaUtilizavel(pontos, origem, destino) == (pontos >= 2 &&
        origem >= 0 && origem <= 625 && destino >= 0 && destino <= 4), "rota antiga/ausente não pode indicar curva");
Verificar(CostaRadar.MudancaVertical(3, 4) && CostaRadar.MudancaVertical(-3, 0) &&
    !CostaRadar.MudancaVertical(3, 100) && !CostaRadar.MudancaVertical(1.8f, 9),
    "lembrar do piso sem bloquear subidas normais");

Avisos notificacoes = default;
Verificar(notificacoes.Apresentar("Obras", 0, 0) == "Obras", "aviso normal imediato");
Verificar(notificacoes.Apresentar("Concluído", 1, .2) == "Obras", "sucesso aguarda leitura");
Verificar(notificacoes.Apresentar("Nitro", 0, .3) == "Obras", "contexto não vira fila");
Verificar(notificacoes.Apresentar("Falhou", 2, .4) == "Falhou", "erro tem prioridade");
Verificar(notificacoes.Apresentar("Falhou", 2, 1.9) == "Falhou", "não sumir no meio");
Verificar(notificacoes.Apresentar(null, 0, 2.21) == "Concluído", "sucesso breve não sumiu atrás de erro");
Verificar(notificacoes.Apresentar("Nitro", 0, 3) == "Concluído", "terminar a leitura");
Verificar(notificacoes.Apresentar("Nitro", 0, 3.5) == "Nitro", "repetição não prolongou o sucesso");
Verificar(notificacoes.Apresentar(null, 0, 4.8) == "", "contexto encerrado");
notificacoes = default;
Verificar(notificacoes.Apresentar("Falhou", 2, 0) == "Falhou", "reset da sessão");
notificacoes.Apresentar("Pneu furou", 2, .1);
notificacoes.Apresentar("Concluído", 1, .2);
Verificar(notificacoes.Apresentar("", 0, 1.81) == "Pneu furou", "sucesso não expulsa erro pendente");
notificacoes = default;
notificacoes.Apresentar("Obras", 0, 0);
notificacoes.Apresentar("Concluído", 1, .1);
Verificar(notificacoes.Apresentar(null, 0, 5) == "", "notificação velha não aparece após retorno");
notificacoes.Apresentar("Obras", 0, 5);
long antesBytes = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 10000; i++) notificacoes.Apresentar("Obras", 0, 5 + i*.001);
long bytesDaFila = GC.GetAllocatedBytesForCurrentThread() - antesBytes;
Verificar(bytesDaFila == 0, "repetir aviso não aloca em bancada .NET");
Console.WriteLine($"Dia 30: {contagem - antesPolimento} verificações novas de GPS, faixa de interação e avisos; {bytesDaFila} B em 10.000 repetições.");
