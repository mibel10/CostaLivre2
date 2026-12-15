using CostaLivre;
int total = 0;
void Exigir(bool ok, string teste)
{
    total++;
    if (!ok) throw new InvalidOperationException(teste);
}
foreach (double invalido in new[] { -1d, double.NaN, double.NegativeInfinity, double.PositiveInfinity })
    Exigir(CostaPlanos.Terminou(invalido, 5) && CostaPlanos.Terminou(0, invalido),
        "Relógio inválido devolve o controle");
foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
{
    const double fim = 5.438;
    int quadros = 0;
    while (quadros < 12 * hz && !CostaPlanos.Terminou((double)quadros / hz, fim)) quadros++;
    Exigir(quadros == (int)Math.Ceiling(hz * fim), "Fim no primeiro quadro após a saída");
}
// Tempos dos dois planos e da última fala dos três assets autorais.
// Cada fala ultrapassa o começo da saída de câmera, não o fim da cena.
foreach (var (a, b, fusao, inicio, duracao) in new[]
{
    (5.45f, 7.05f, .38f, 5.83f, 6.37f), // SantaLuzArrival
    (3.38f, 3.64f, .42f, 1.03f, 5.97f), // PaperTrail
    (3.26f, 3.08f, .38f, 1.06f, 5.08f)  // SignedRecord
})
{
    double saida = .72f + a - CostaPlanos.Sobreposicao(.72f, a, .5) +
        b - CostaPlanos.Sobreposicao(a, b, fusao) - CostaPlanos.Sobreposicao(b, 1.02, .65);
    double fim = saida + 1.02;
    float legenda = inicio + duracao;
    Exigir(legenda > saida && legenda < fim && CostaPlanos.FaixaInferior(legenda, saida, fim, legenda) == 1f,
        "Leitura preservada durante a transição final");
    foreach (int hz in new[] { 15, 24, 30, 45, 60, 90, 120 })
    {
        float ultima = 1;
        for (int i = (int)(saida * hz); i <= Math.Ceiling(fim * hz); i++)
        {
            float t = (float)i / hz;
            float vis = CostaPlanos.FaixaInferior(t, saida, fim, legenda);
            Exigir(vis >= 0 && vis <= ultima && (t > legenda || vis == 1) && (t < fim || vis == 0),
                "Faixa permanece até a última fala e desaparece com a cena");
            ultima = vis;
        }
    }
}
Exigir(CostaPlanos.FaixaInferior(4.5f, 4, 5, 0) == .5f &&
    CostaPlanos.FaixaInferior(4.99f, 4, 5, 9) == 1f && CostaPlanos.FaixaInferior(5f, 4, 5, 9) == 0f,
    "Sem fala usa a dissolução normal; fala longa não prende a câmera");
foreach (double a in new[] { .1, .5, .72, 1.02, 3.6, 10 })
foreach (double b in new[] { .1, .5, .72, 1.02, 3.6, 10 })
foreach (double pedido in new[] { -.6, 0, .32, .65, .9, 15, double.NaN })
{
    double r = CostaPlanos.Sobreposicao(a, b, pedido);
    Exigir(r >= 0 && r <= .45*a && r <= .45*b && a-r > 0 && b-r > 0, "Sem três planos simultâneos");
}
foreach (float duracao in new[] { .2f, .5f, 1.6f, 3.5f, 12f })
{
    Exigir(CostaPlanos.Atencao(0, duracao) == 0 && CostaPlanos.Atencao(duracao, duracao) == 0 &&
        CostaPlanos.Atencao(duracao*.5f, duracao) == 1, "Rosto neutro na troca de fala");
    for (int i = 0; i <= 100; i++)
    {
        float fase = i / 100f;
        Exigir(CostaPlanos.Atencao(duracao * fase, duracao) is >= 0f and <= 1f, "Atenção contínua");
        Exigir(Math.Abs(CostaPlanos.Enfase(fase, 4)) <= 1f &&
            Math.Abs(CostaPlanos.Enfase(fase, .8f) + CostaPlanos.Enfase(fase, -.8f)) < .00001f, "Acento limitado");
    }
}
Exigir(!CostaPlanos.FalaValida(-1, 1, 0) && !CostaPlanos.FalaValida(0, float.NaN, 0) &&
    !CostaPlanos.FalaValida(0, 1, float.NaN) && CostaPlanos.FalaValida(1, 2, 0), "Intervalo e expressão");
static float Ciclico(float a, float b) => Math.Abs(a - b - MathF.Round(a - b));
foreach (int hz in new[] { 15, 24, 30, 45, 60, 90, 120, 144 })
{
    foreach (int salto in new[] { 1, 2, 3, 4 })
    foreach (int ator in new[] { -111, -7, 0, 1, 2, 3 })
    foreach (bool leve in new[] { true, false })
    {
        var pose = new CostaRitmoDaPose();
        float soma = 0, ultima = 0;
        int anterior = 0;
        for (int quadro = 0; quadro <= hz * 4; quadro += salto)
        {
            if (!pose.Avancar(quadro, ator, (double)quadro / hz, 1f / hz, 80f * 80f,
                false, leve, out float delta)) continue;
            Exigir(quadro - anterior <= 6, "congelou em paridade fixa");
            if (quadro != 0) soma += delta;
            anterior = quadro;
            ultima = (float)quadro / hz;
        }
        Exigir(Math.Abs(soma - ultima) <= .0001f,
            $"tempo não acumulado {hz}/{salto}/{ator}/{soma}/{ultima}");
        Exigir(pose.Avancar(10000, ator, 1000, 1f / hz, 100, false, leve, out float pausa)
            && pausa <= .1f, "retorno de pausa longa");
    }
    foreach (bool escalada in new[] { false, true })
    {
        float ultimo = 0f;
        for (int frame = 0; frame <= hz; frame++)
        {
            float t = (float)frame / hz;
            float p = CostaPassada.ApoioDeTravessia(t, escalada);
            Exigir(p >= 0f && p <= 1f && (frame != 0 && frame != hz || p == 0f), "apoio sem saltos");
            Exigir(Math.Abs(p - ultimo) <= 12f / hz, "inclinação brusca");
            ultimo = p;
            Exigir(CostaPassada.AproximacaoDaPorta(0f,t) == CostaPassada.NoClipe(0f,false), "passo sem deslocamento");
        }
    }
}
for (int i = 0; i < 1000; ++i)
{
    float ciclo = i / 1000f;
    float andar = CostaPassada.FaseDirecional(ciclo, 0, .48f);
    float correr = CostaPassada.FaseDirecional(ciclo, 0, 1f);
    Exigir(Ciclico(andar, CostaPassada.NoClipe(ciclo, false)) < .000001f, "apoio na caminhada");
    Exigir(Ciclico(correr, CostaPassada.NoClipe(ciclo, true)) < .000001f, "apoio na corrida");
    float antes = CostaPassada.FaseDirecional(.7f, 0f, ciclo);
    float depois = CostaPassada.FaseDirecional(.7f, 0f, ciclo + .001f);
    Exigir(Ciclico(antes, depois) < .001f, "salto ao trocar de marcha");
    Exigir(CostaPassada.Apoio(ciclo, true, 0) * CostaPassada.Apoio(ciclo, true, 1) == 0f, "duplo apoio aéreo");
}
Exigir(CostaPassada.AjusteDaPorta(true,.29f) == 0f && CostaPassada.AjusteDaPorta(false,1f) == 0f &&
    CostaPassada.AjusteDaPorta(true,.42f) == 1f, "transição da maçaneta");
// O tempo de apoio não depende da direção ou da velocidade da troca.
foreach (bool corre in new[] { true, false })
for (int i = 0; i < 1000; i++)
{
    float ciclo = i * .001f;
    float fase = CostaPassada.NoClipe(ciclo, corre);
    Exigir(Ciclico(CostaPassada.FaseReborn(fase, corre), ciclo) < .000001f, "registro da perna no apoio");
    float v = i * .01f;
    float m = CostaPassada.MarchaReborn(v, corre);
    Exigir((corre ? m >= 2 && m <= 3 : m >= 0 && m <= 1) &&
        m >= CostaPassada.MarchaReborn(Math.Max(0, v-.01f), corre), "marcha monotônica");
    if (!corre)
        Exigir(Math.Abs(CostaPassada.MetrosPorCiclo(v, false, false) - (1.242f + .838f * m)) < .000001f,
            "passo firme acompanha o som");
    foreach (int direcao in new[] { -1, 0, 1 })
    {
        float janela = CostaPassada.JanelaReborn(m, direcao, 1);
        float a = CostaPassada.ApoioNaJanela(ciclo, 0, janela);
        float b = CostaPassada.ApoioNaJanela(ciclo, 1, janela);
        Exigir(janela >= .13299f && janela <= .49001f && a * b == 0 && (ciclo < janela || a == 0),
            "apoio não retém o pé em voo");
    }
}
Exigir(CostaPassada.MarchaReborn(7.9f, true) == 3 && CostaPassada.MarchaReborn(4.15f, false) == 1,
    "sprint e passo firme atingíveis");
Exigir(CostaPassada.MarchaReborn(float.NaN, true) == 2 &&
    CostaPassada.JanelaReborn(3, 0, -1) == .365f && CostaPassada.JanelaReborn(2, 1, 0) == .25f,
    "estado defensivo e direções cardinais");
// Mesmo quadro: a direção entregue ao controlador não muda se um novo
// comando chega depois da avaliação; o fallback usa a fonte mais presente.
foreach (bool corre in new[] { false, true })
foreach (float ciclo in new[] { 0f, .041f, .141f, .419f, .541f, .641f, .919f })
{
    float antes = CostaPassada.NoClipe(ciclo, corre);
    float amostra = (ciclo + .25f) % 1f;
    var mixerNovo = CostaPassada.AmostrarApoio(antes, ciclo, corre, true, .499f, false, .1f, 3f, 1f, 0f);
    var legado = CostaPassada.AmostrarApoio(antes, ciclo, corre, true, .5f, false, .1f, 3f, 1f, 0f);
    var mixerOriginal = CostaPassada.AmostrarApoio(antes, -1f, corre, false, 0f, false, .1f, 3f, 1f, 0f);
    var arvoreNova = CostaPassada.AmostrarApoio(antes, ciclo, corre, true, 1f, true, amostra, 3f, 1f, 0f);
    var comandoSeguinte = CostaPassada.AmostrarApoio(antes, ciclo, corre, true, 1f, true, amostra, 3f, 0f, -1f);
    var legadoSemPasso = CostaPassada.AmostrarApoio(antes, -1f, corre, true, 1f, false,
        CostaPassada.NoClipe(amostra, corre), 3f, 0f, 1f);
    Exigir(mixerNovo.Ciclo == ciclo && mixerNovo.Janela == (corre ? .158f : .49f), "apoio do mixer predominante");
    Exigir(legado.Ciclo == ciclo && legado.Janela == (corre ? .133f : .49f), "apoio da árvore de fallback após cruzamento");
    Exigir(Ciclico(mixerOriginal.Ciclo, ciclo) < .000001f && mixerOriginal.Janela == legado.Janela,
        "mixer legado sem distância usa seu clipe e não a direção futura");
    Exigir(arvoreNova.Ciclo == amostra && arvoreNova.Janela == .25f && comandoSeguinte.Janela == .365f &&
        arvoreNova.Peso(0) == CostaPassada.ApoioNaJanela(amostra, 0, .25f), "janela da direção amostrada, independente do próximo comando");
    Exigir(Ciclico(legadoSemPasso.Ciclo, amostra) < .000001f, "fallback sem relógio espacial usa a fase do controlador");
}
Console.WriteLine($"{total} verificações de legendas, cadência, passadas, porta e parkour passaram.");
