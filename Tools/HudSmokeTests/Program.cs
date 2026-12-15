using CostaLivre;

int total = 0;
void Verificar(bool ok, string cenario)
{
    total++;
    if (!ok) throw new InvalidOperationException(cenario);
}

var gesto = new CostaControlesHud.ArrastoDoMapa();
gesto.Iniciar(4, 43, 30);
Verificar(gesto.Mover(44, 31, false, true, true).Marcar && !gesto.EmCurso, "toque breve");
Verificar(!gesto.Mover(44, 31, false, true, true).Marcar, "toque não repetido");
gesto.Iniciar(7, 40, 30);
Verificar(gesto.Mover(42,30,true,false,true) == default, "zona morta");
Verificar(gesto.Mover(56,30,false,true,true) == (16f,0f,false), "arrasto no quadro da soltura");
gesto.Iniciar(8, 40, 30);
Verificar(gesto.Mover(44,32,false,false,true) == default && !gesto.EmCurso, "cancelamento");
gesto.Iniciar(10, 39, 30);
Verificar(gesto.Mover(74,34,true,false,true) == (35f,4f,false), "arrasto horizontal");
Verificar(gesto.Mover(39,30,false,true,true) == (-35f,-4f,false), "volta não confirma destino");
foreach (float largura in new[] { 102f, 120f, 140f, 152f, 191f })
foreach (float diametro in new[] { 19f, 24f, 32f, 48f })
{
    float altura = largura * .72f;
    var emCima = CostaControlesHud.SeloDeAndar(largura*.5f,altura*.5f,largura,altura,diametro,true);
    Verificar(emCima.X >= 7 && largura*.5f - emCima.X >= diametro*.5f+8f, "não cobrir o jogador no térreo");
    for (int y=12; y<=altura-12; y+=3)
    for (int x=12; x<=largura-12; x+=3)
    {
        var selo = CostaControlesHud.SeloDeAndar(x,y,largura,altura,diametro,false);
        Verificar(selo.X >= 7 && selo.Y >= 7 && selo.X <= largura-7 && selo.Y <= altura-7 &&
            Math.Max(Math.Abs(selo.X-x),Math.Abs(selo.Y-y)) == 12, "selo dentro do minimapa");
    }
}

foreach (bool carro in new[] { false, true })
foreach (float raio in new[] { 12f, 38.5f, 112f, 181f })
{
    for (int angulo = 0; angulo < 360; angulo += 3)
    {
        float x = MathF.Cos(angulo * MathF.PI / 180), y = MathF.Sin(angulo * MathF.PI / 180);
        float anterior = 0f;
        for (int i = 0; i <= 140; i++)
        {
            float curso = raio * i / 100f;
            var a = CostaControlesHud.Analogo(x * curso, y * curso, raio, carro);
            var b = CostaControlesHud.Analogo(-x * curso, -y * curso, raio, carro);
            float intensidade = MathF.Sqrt(a.X * a.X + a.Y * a.Y);
            Verificar(intensidade >= anterior - .00001f && intensidade <= 1.00001f &&
                (i < 100 || intensidade > .9999f) && (i > 11 || intensidade == 0f), "curso/deadzone");
            Verificar(a.X == -b.X && a.Y == -b.Y, "simetria");
            anterior = intensidade;
        }
    }
}
Verificar(CostaControlesHud.Analogo(2, 48, 50, true).X == 0f, "desvio ao acelerar");
Verificar(CostaControlesHud.Analogo(44, -1, 50, true).Y == 0f, "ré fantasma");
Verificar(CostaControlesHud.Analogo(float.NaN, 3, 45, true) == default &&
    CostaControlesHud.Analogo(1, -1, 0, false) == default, "área inválida");
for (float escala = .33f; escala < 3f; escala += .025f)
{
    Verificar(CostaControlesHud.SepararDestino(2f * escala, 2f, 21f) == 0f, "chegada");
    Verificar(CostaControlesHud.SepararDestino(6f * escala, 6f, 21f) >= 21f, "direção próxima");
    Verificar(CostaControlesHud.SepararDestino(150f * escala, 150f, 21f) == 150f * escala, "destino distante");
}
Verificar(CostaControlesHud.ManterPico(.8f, .2f, .02f, .1f) &&
    !CostaControlesHud.ManterPico(.8f, .2f, .06f, .1f) &&
    !CostaControlesHud.ManterPico(.8f, .9f, .02f, .1f), "prioridade tátil");
for (int i = 0; i < 6; i++)
{
    Verificar(CostaControlesHud.MudarGuia(i, 6, false, true) == (i + 1) % 6 &&
        CostaControlesHud.MudarGuia(i, 6, true, false) == (i + 5) % 6, "ciclo das guias");
    Verificar(CostaControlesHud.MudarGuia(i, 6, true, true) == i &&
        CostaControlesHud.MudarGuia(i, 6, false, false) == i, "atalhos conflitantes");
}
foreach (int plataforma in new[] { 0, 1, 2 })
foreach (int linhas in new[] { 4, 5 })
foreach (bool campanha in new[] { true, false })
foreach (bool garagem in new[] { true, false })
foreach (bool seletor in new[] { true, false })
for (int width = 650; width <= 1950; width += 73)
for (int height = plataforma == 1 ? 558 : 482; height <= 1470; height += 54)
{
    var a = CostaControlesHud.Capa(width, height, plataforma == 1, plataforma == 2,
        campanha, garagem, seletor, linhas);
    Verificar(a.X >= 23.99f && a.X + a.Largura <= width - (seletor ? 253.99f : 23.99f) &&
        a.Y >= height * (garagem ? .115f : .21f) + 64.99f &&
        a.Y + linhas * a.Passo <= height - 71.99f, "capa sem sobreposição");
    Verificar(a.Passo >= (plataforma == 1 ? 54f : 47f), "alvo mínimo da capa");
}
foreach (bool dividido in new[] { true, false })
foreach (bool principal in new[] { true, false })
foreach (int plataforma in new[] { 0, 1, 2 })
for (int width = 650; width <= 1980; width += 57)
for (int height = plataforma == 1 ? 558 : 482; height <= 1650; height += 31)
{
    var f = new CostaControlesHud.FolhaDePausa(width, height, plataforma == 1,
        plataforma == 2, principal, dividido);
    Verificar(f.X >= 9.99f && f.Y >= 8.99f && f.X + f.Largura * f.Escala <= width - 9.99f &&
        f.Y + f.Altura * f.Escala + 4 <= height - (plataforma == 2 ? 39f : 0f),
        "pausa fora da área segura ou sobreposta ao B");
    if (principal)
        Verificar((f.Passo - 7) * f.Escala >= (plataforma == 1 ? 48f : 40f) &&
            f.Linha + (dividido ? 5 : 4) * f.Passo < f.Altura, "alvos de pausa");
}
var voz = new CostaControlesHud.GestoPtt();
foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
{
    for (int quadro = 0; quadro <= hz; quadro++)
    {
        double segundos = (double)quadro / hz;
        Verificar(voz.Ler(23, quadro == 0, true, segundos, true) == (segundos >= .35),
            "controle: ninguém transmite antes do limiar");
    }
    Verificar(!voz.Ler(23,false,false,1.1,true) && !voz.Capturado, "soltar corta a voz");
    Verificar(!voz.Ler(23,true,true,2,true) && !voz.Ler(23,false,false,2.1,true), "toque curto");
    Verificar(!voz.Ler(23,true,true,3,true) && !voz.Ler(42,false,true,4,true), "outro controle não herda PTT");
    Verificar(!voz.Ler(23,false,true,5,true), "retorno sem pressionar novamente");
    Verificar(voz.Ler(3,true,true,6) && voz.Ler(3,false,true,7), "tecla/dedo explícito");
    voz = default;
    Verificar(!voz.Ler(3,false,true,8), "pausa cancela mesmo segurando o botão");
    Verificar(!voz.Ler(4,false,true,9), "arrasto de fora não ativa o microfone");
    Verificar(!voz.Ler(-1,true,true,10) && !voz.Ler(5,true,true,double.NaN), "entradas inválidas");
}
foreach (var (w, h) in new[] { (640,360), (1024,768), (1280,720), (1680,800), (1920,1080), (2520,1080) })
foreach (int recorte in new[] { 0, 16, 32 })
foreach (bool direita in new[] { true, false })
{
    float escala = Math.Clamp(Math.Min(w/1000f,h/580f),.9f,1.5f);
    float largura = (w-recorte*2)/escala, altura = (h-recorte)/escala;
    var coluna = CostaControlesHud.ColunaDeVoz(largura, altura, direita);
    float borda = direita ? largura - coluna.X - coluna.Largura : coluna.X;
    Verificar(borda > largura * .14f + altura * .12f &&
        borda + coluna.Largura < largura * .33f, "voz fora do analógico e da câmera");
    Verificar(coluna.Y > altura * .62f && coluna.Y + 2*coluna.Altura + 6 < altura &&
        coluna.Largura >= 48 && coluna.Altura >= 36, "alvos na área segura e abaixo de correr");
}
foreach (var (w, h, margem, topo) in new[]{ (745f,420f,179f,155f), (740f,520f,166f,213f),
    (740f,520f,222f,192f), (960f,590f,179f,155f), (1500f,610f,166f,213f) })
foreach (bool carro in new[] { false, true })
foreach (float px in new[] { w*.37f, w*.5f, w*.63f })
foreach (float py in new[] { h*.39f, h*.53f, h*.74f })
foreach (bool atras in new[] { false, true })
for (float x = -100; x < w + 110; x += 41)
for (float y = -30; y < h + 60; y += 33)
{
    var b = CostaControlesHud.Farol(x, y, w, h, margem, topo, px, py, carro, atras, x < w*.5f);
    Verificar(b.X >= margem + 43.99f && b.X <= w - margem - 43.99f && b.Y >= 0f &&
        b.Y + 34f <= h*.66f + .01f, "distância na área segura antes das legendas");
    Verificar(Math.Abs(b.X-px) >= 45.99f + (carro ? Math.Min(w*.17f,143f) : 49f) ||
        b.Y + 34f <= py + .01f, "marcador fora da silhueta");
    if (atras) Verificar(b.Seta == (x < w*.5f ? -1 : 1), "seta atrás da câmera");
    else if (x > w*.09f && x < w*.91f)
        Verificar(b.Seta == (y < h*.08f ? -2 : y > h*.77f ? 2 : 0), "seta vertical e marcador em tela");
}
Console.WriteLine($"{total} verificações de analógico, destino, resposta tátil, capa, pausa e PTT passaram.");
