using CostaLivre;
using Botao = CostaLivre.CostaControlesHud.BotoesConvite;
using Escolha = CostaLivre.CostaControlesHud.EscolhaConvite;

int total = 0;
void Verificar(bool ok, string cenario)
{
    total++;
    if (!ok) throw new InvalidOperationException(cenario);
}

var dupla = new CostaControlesHud.EntradaDeDupla();
Verificar(!dupla.Ler(9, 4, true, true), "segurar Menu ao entrar no contexto não junta");
Verificar(!dupla.Ler(9, 4, false, false), "soltar só arma a entrada");
Verificar(dupla.Ler(9, 4, true, true), "Menu novo junta uma vez");
Verificar(!dupla.Ler(9, 4, true, false), "Menu segurado não repete");
Verificar(!dupla.Ler(9, 4, false, false), "neutral voltou");
Verificar(!dupla.Ler(10, 4, true, true), "troca do P1 invalida gesto anterior");
Verificar(!dupla.Ler(10, 4, false, false), "novo par neutral");
Verificar(!dupla.Ler(10, 7, true, true), "substituir P2 exige soltar de novo");
Verificar(!dupla.Ler(10, 10, false, false), "o mesmo controle não vira dois");
Verificar(!dupla.Ler(10, 7, true, true), "reentrada após contexto inválido exige neutral");
Verificar(!dupla.Ler(10, 7, false, false) && dupla.Ler(10, 7, false, true), "toque breve de Menu é aceito");

var entradaP1 = new CostaControlesHud.ControleLocal();
var entradaP2 = new CostaControlesHud.ControleLocal();
Verificar(!entradaP1.Atualizar(true, false, true, 0) && !entradaP2.Atualizar(true, false, true, 0),
    "uma dupla pronta aceita ambos os controles desde o primeiro quadro");
Verificar(entradaP1.Atualizar(false, false, true, 1) && !entradaP2.Atualizar(true, false, true, 1),
    "perder P1 mantém P2 ativo mesmo com analógicos em uso");
Verificar(entradaP1.Atualizar(true, false, true, 2), "controle reencontrado com A pressionado continua suspenso");
Verificar(entradaP1.Atualizar(true, true, false, 3), "não libera controle enquanto janela estiver sem foco");
Verificar(entradaP1.Atualizar(true, true, true, 4) && entradaP1.Atualizar(true, true, true, 4),
    "o quadro de soltura continua sem ações mesmo com duas consultas");
Verificar(!entradaP1.Atualizar(true, false, true, 5) && entradaP2.Atualizar(false, false, true, 5),
    "P1 retoma normalmente enquanto P2 fica sem controle");
entradaP2.AguardarRepouso();
Verificar(entradaP2.Atualizar(true, false, true, 6) && entradaP2.Atualizar(true, true, true, 7) &&
    !entradaP2.Atualizar(true, false, true, 8), "controle substituto só vale depois do quadro neutro");

var conviteTeclado = new CostaControlesHud.EntradaDeDupla();
int tecladoP1 = CostaControlesHud.EntradaDeDupla.Teclado;
Verificar(!conviteTeclado.Ler(tecladoP1, 41, true, true), "o primeiro A só chama o P2");
Verificar(!conviteTeclado.Ler(tecladoP1, 41, false, false), "soltura arma P2 com teclado no P1");
Verificar(conviteTeclado.Ler(tecladoP1, 41, true, true), "novo A confirma P2 com um controle");
Verificar(!conviteTeclado.Ler(tecladoP1, 41, true, false), "A segurado não confirma duas vezes");

var escolhaControle = new CostaControlesHud.DecisaoDeControle();
Verificar(escolhaControle.Ler(tecladoP1, 41, Botao.Assumir, Botao.Assumir) == Escolha.Nenhuma,
    "X que chamou não troca P1");
Verificar(escolhaControle.Ler(tecladoP1, 41, Botao.Assumir, Botao.Nenhum) == Escolha.Nenhuma,
    "X mantido não troca P1");
Verificar(escolhaControle.Ler(tecladoP1, 41, 0, 0) == Escolha.Nenhuma &&
    escolhaControle.Ler(tecladoP1, 41, 0, Botao.Assumir) == Escolha.UsarNoP1,
    "X novo assume P1 sem pedir a entrada de P2");
Verificar(escolhaControle.Ler(tecladoP1, 41, 0, Botao.Entrar) == Escolha.Nenhuma,
    "sem nova soltura não há outra escolha");
Verificar(escolhaControle.Ler(tecladoP1, 41, 0, 0) == Escolha.Nenhuma &&
    escolhaControle.Ler(tecladoP1, 41, Botao.Entrar, Botao.Entrar) == Escolha.EntrarComoP2,
    "A novo entra como P2 mantendo teclado no P1");
Verificar(escolhaControle.Ler(tecladoP1, 41, 0, 0) == Escolha.Nenhuma &&
    escolhaControle.Ler(tecladoP1, 41, 0, Botao.Assumir | Botao.Entrar) == Escolha.Nenhuma,
    "A e X simultâneos não escolhem por conta própria");
Verificar(escolhaControle.Ler(tecladoP1, 41, 0, 0) == Escolha.Nenhuma &&
    escolhaControle.Ler(tecladoP1, 41, 0, Botao.Entrar | Botao.Cancelar) == Escolha.Cancelar,
    "B tem prioridade e impede entrada");
Verificar(escolhaControle.Ler(tecladoP1, 41, 0, 0) == Escolha.Nenhuma &&
    escolhaControle.Ler(tecladoP1, 42, 0, Botao.Assumir) == Escolha.Nenhuma,
    "trocar de dispositivo exige nova soltura");
Verificar(escolhaControle.Ler(1, 42, 0, 0) == Escolha.Nenhuma &&
    escolhaControle.Ler(1, 42, Botao.Assumir, Botao.Assumir) == Escolha.Nenhuma &&
    escolhaControle.Ler(1, 42, Botao.Entrar, Botao.Entrar) == Escolha.EntrarComoP2,
    "com P1 no controle o P2 não pode assumir o P1; A continua funcionando");

Verificar(CostaControlesHud.EscolherDupla(true, 0, 41, 42) == (tecladoP1, 41),
    "teclado permanece P1 mesmo com dois controles conectados");
Verificar(CostaControlesHud.EscolherDupla(true, 0, 41, 0) == (tecladoP1, 41), "teclado e um controle");
Verificar(CostaControlesHud.EscolherDupla(true, 0, 0, 0) == default, "teclado sozinho não inicia P2");
Verificar(CostaControlesHud.EscolherDupla(false, 42, 41, 42) == (42, 41), "controle ativo permanece P1");
Verificar(CostaControlesHud.EscolherDupla(false, 56, 41, 42) == (56, 41), "controle ativo de terceiro slot não troca dono");
Verificar(CostaControlesHud.EscolherDupla(false, 0, 41, 42) == (41, 42), "fallback de dois controles");
Verificar(CostaControlesHud.EscolherDupla(false, 41, 41, 0) == default, "um controle não compartilha P1 e P2");
Verificar(!CostaControlesHud.ControleNeutro(true, false, 0f, 0f), "A de reconexão não pula");
Verificar(!CostaControlesHud.ControleNeutro(false, true, 0f, 0f), "gatilho segurado não dirige ou dispara na retomada");
Verificar(!CostaControlesHud.ControleNeutro(false, false, .10f, 0f) &&
    !CostaControlesHud.ControleNeutro(false, false, 0f, .2f), "espera soltar os dois analógicos");
Verificar(CostaControlesHud.ControleNeutro(false, false, 0f, 0f) &&
    !CostaControlesHud.ControleNeutro(false, false, float.NaN, 0f), "neutro real libera a retomada");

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
Verificar(CostaControlesHud.CurvaAPe(.15f, 0f, .20f, .3f) == default, "zona morta configurada");
Verificar(CostaControlesHud.CurvaAPe(.50f, 0f, .12f, 1f).X <
    CostaControlesHud.CurvaAPe(.50f, 0f, .12f, 0f).X, "curva de baixa velocidade");
Verificar(CostaControlesHud.CurvaAPe(1f, 0f, .35f, 1f).X == 1f, "curso cheio preservado");
Verificar(CostaControlesHud.CurvaAPe(float.NaN, 0f, .1f, .3f) == default, "eixo fisico invalido");
Verificar(CostaControlesHud.Analogo(8f, 0f, 40f, false, .22f) == default &&
    CostaControlesHud.Analogo(8f, 0f, 40f, true, .22f).X > 0f, "zona a pe nao altera direcao");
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

var diagnostico = new CostaDiagnosticoHud();
int inicioDoHud = total;
foreach (bool ligado in new[] { false, true })
foreach (bool jogando in new[] { false, true })
foreach (bool benchmark in new[] { false, true })
    Verificar(CostaDiagnosticoHud.DeveColetar(ligado, jogando, benchmark) == (ligado && jogando && !benchmark),
        "não ligar contador no menu, fora de jogo ou durante benchmark");
void Ler(int n, bool online = false, bool host = false, float? ms = null, double media = 20) =>
    diagnostico.Amostrar(n, true, media, 30, 45, 7, 11, 80, 1345, 1, 250, online, host, ms, 12288);
Ler(1, media: double.NaN);
Verificar(!diagnostico.Visivel, "sem amostra, sem HUD");
Ler(2);
Verificar(diagnostico.Visivel && diagnostico.Ritmo == "50 FPS · 20 ms" &&
    diagnostico.Custo == "CPU 7  GPU 11 ms" && diagnostico.Imagem == "3D 80% · 1345 MiB" &&
    diagnostico.Trabalho == "DC 250 · GC 1" && diagnostico.Contexto == "P95 30  P99 45 ms", "janela real do controlador");
string anteriorHud = diagnostico.Ritmo;
for (int i = 0; i < 1000; i++) Ler(2);
long inicioAlocacao = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 50000; i++) Ler(2);
long alocacoes = GC.GetAllocatedBytesForCurrentThread() - inicioAlocacao;
Verificar(alocacoes == 0 && ReferenceEquals(anteriorHud, diagnostico.Ritmo), "sem realocar entre amostras");
diagnostico.Ocultar();
Verificar(!diagnostico.Visivel, "sem leitura antiga após pausa");
Ler(3, online: true, host: true);
Verificar(diagnostico.Contexto == "Anfitrião local", "host não inventa ping");
Ler(4, online: true, ms: 31.6f);
Verificar(diagnostico.Contexto == "RTT 32 ms · 12 KiB/s", "cliente usa ida e volta e KiB/s de recepção");
Ler(5, online: true, ms: float.NaN);
Verificar(diagnostico.Contexto.Contains("RTT N/D"), "RTT inválido");
Ler(6, online: true, ms: 0);
Verificar(diagnostico.Contexto.Contains("RTT <1 ms"), "RTT inferior a um ms");
diagnostico.Amostrar(7, false, 25, 0, -1, 0, double.PositiveInfinity, 0, 0, -1, -1, true, false, null, 0);
Verificar(diagnostico.Custo == "CPU N/A  GPU N/A ms" && diagnostico.Imagem == "3D N/A · N/A MiB" &&
    diagnostico.Trabalho == "DC N/A · GC N/A" && diagnostico.Contexto == "RTT N/A ms · N/A KiB/s",
    "ausência de API ou medidas não conta como zero");
foreach (float w in new[] { 740f, 960f, 1088f, 1800f })
foreach (var (tv, limite, x, fim, largura) in new[] {
    (false, 210f, 12f, 134.8f, 140f), (true, 520f, 25f, 188f, 191f), (false, 420f, 18f, 151f, 152f) })
{
    var r = CostaDiagnosticoHud.Posicao(false, tv, w, limite, x, fim, largura);
    Verificar(r.X == x && r.Y > fim && r.Linha >= 14f && r.Largura <= largura && r.Y + 5 * r.Linha <= limite + .001f,
        "cartão abaixo do mapa e fora dos controles");
    foreach (float altura in new[] { 170f, 192f, 236f, 470f })
    {
        var q = CostaDiagnosticoHud.Posicao(true, tv, w, altura, x, fim, largura);
        Verificar(q.Linha >= 14f && q.Y > 40 && q.Y + q.Linha * 5 <= altura &&
            q.X > w * .5f && q.X + q.Largura <= w - 12f, "uma leitura, dentro do P1, abaixo do saldo");
    }
}
Verificar(CostaDiagnosticoHud.Posicao(false, false, 720, 100, 12, 110, 140) == default,
    "recorte transitório não invade a região de interação");
Console.WriteLine($"HUD de diagnóstico: {total - inicioDoHud} verificações; {alocacoes} B em 50.000 leituras da mesma janela (.NET).");

int inicioIndicador = total;
var indicador = new CostaIndicadorDeDano();
Verificar(indicador.Alfa(0, 1f) == 0f, "indicador vazio");
indicador.Registrar(0f, 0f, 0f, 0f, 0f, 1f, 1f);
Verificar(indicador.Alfa(0, 1f) == 0f, "origem igual à câmera é ignorada");
indicador.Registrar(0f, 5f, 0f, 0f, 0f, 1f, 1f);
Verificar(Math.Abs(indicador.Angulo(0) - 0f) < .01f && indicador.Alfa(0, 1.5f) == 1f, "dano à frente");
indicador.Registrar(5f, 0f, 0f, 0f, 0f, 1f, 1.1f);
Verificar(Math.Abs(indicador.Angulo(1) - 90f) < .01f, "dano à direita");
indicador.Registrar(-5f, 0f, 0f, 0f, 0f, 1f, 1.2f);
Verificar(Math.Abs(indicador.Angulo(2) + 90f) < .01f, "dano à esquerda");
indicador.Registrar(0f, -5f, 0f, 0f, 0f, 1f, 1.3f);
Verificar(Math.Abs(Math.Abs(indicador.Angulo(3)) - 180f) < .01f, "dano atrás");
float meioFade = indicador.Alfa(0, 1.8f);
Verificar(meioFade > .4f && meioFade < .6f && indicador.Alfa(0, 2.0f) == 0f, "fade e expiração em 1,0 s");
indicador.Registrar(3f, 4f, 0f, 0f, 0f, 1f, 1.4f);
Verificar(Math.Abs(indicador.Angulo(0) - 36.87f) < .2f, "quinta entrada substitui a mais antiga");
indicador.Registrar(3.1f, 3.9f, 0f, 0f, 0f, 1f, 1.9f);
Verificar(indicador.Alfa(0, 2.4f) == 1f && indicador.Alfa(0, 2.91f) == 0f, "mesma direção renova sem duplicar");
Console.WriteLine($"Indicador de dano: {total - inicioIndicador} verificações OK.");

int inicioPcXbox = total;
Verificar(CostaControlesHud.FovBaseValido(float.NaN) == CostaControlesHud.FovBasePadrao &&
    CostaControlesHud.FovBaseValido(40f) == CostaControlesHud.FovBaseMinimo &&
    CostaControlesHud.FovBaseValido(120f) == CostaControlesHud.FovBaseMaximo &&
    CostaControlesHud.FovBaseValido(72f) == 72f, "FOV base clamp e NaN-safe");
Verificar(CostaControlesHud.MultiplicadorMiraValido(float.NaN) == .78f &&
    CostaControlesHud.MultiplicadorMiraValido(.1f) == .35f &&
    CostaControlesHud.MultiplicadorMiraValido(3f) == 1.50f &&
    CostaControlesHud.MultiplicadorMiraValido(.9f) == .9f, "multiplicador ADS clamp e NaN-safe");
Verificar(CostaControlesHud.AplicarInversaoY(2.5f, false) == 2.5f &&
    CostaControlesHud.AplicarInversaoY(2.5f, true) == -2.5f &&
    CostaControlesHud.AplicarInversaoY(float.NaN, true) == 0f, "inversão Y segura");
Verificar(CostaControlesHud.ModoTelaDesktopValido(0) == 0 &&
    CostaControlesHud.ModoTelaDesktopValido(1) == 1 &&
    CostaControlesHud.ModoTelaDesktopValido(2) == 2 &&
    CostaControlesHud.ModoTelaDesktopValido(99) == 1 &&
    CostaControlesHud.ModoTelaDesktopValido(-1) == 1, "modo de tela desktop válido");
Verificar(CostaControlesHud.ProximoIndiceResolucao(0, 0, 1) == -1 &&
    CostaControlesHud.ProximoIndiceResolucao(2, 3, 1) == 0 &&
    CostaControlesHud.ProximoIndiceResolucao(0, 3, -1) == 2 &&
    CostaControlesHud.ProximoIndiceResolucao(9, 4, 1) == 1, "ciclo circular de resoluções");
Console.WriteLine($"Polimento PC/Xbox: {total - inicioPcXbox} verificações OK.");
