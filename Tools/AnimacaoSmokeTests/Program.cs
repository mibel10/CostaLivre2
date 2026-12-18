using CostaLivre;
int total = 0;
void Exigir(bool ok, string teste)
{
    total++;
    if (!ok) throw new InvalidOperationException(teste);
}
int antesDaAbertura = total;
var direcoes = new HashSet<float>();
for (int i = 0; i < 16; i++)
{
    float rumo = CostaPlanos.RumoDoContato(i);
    Exigir(rumo >= 0f && rumo < 360f && direcoes.Add(rumo), "Sonda de fala inédita e finita");
    Exigir(i >= 8 || rumo == i * 45f, "Oito âncoras antigas mantidas");
}
for (int i = 0; i < 16; i++)
    Exigir(direcoes.Contains(i * 22.5f), "Cobrir todas as direções intermediárias");
foreach (int etapa in new[] { 0, 1 })
for (int concluidas = 0; concluidas <= 8; concluidas++)
{
    Exigir(CostaPlanos.BriefingAindaPertenceAoCapitulo("id", "id", "id", concluidas, etapa, false) ==
        (concluidas <= etapa), "Não tocar briefing depois daquele objetivo");
    Exigir(CostaPlanos.BriefingAindaPertenceAoCapitulo("id", "id", "id", concluidas, etapa, true),
        "Desfecho não tem etapa jogável para invalidar o briefing");
    Exigir(!CostaPlanos.BriefingAindaPertenceAoCapitulo("id", "novo", "id", concluidas, etapa, false) &&
        !CostaPlanos.BriefingAindaPertenceAoCapitulo("id", null, "id", concluidas, etapa, false),
        "Descartar briefing de capítulo antigo ou ausente");
}
Exigir(CostaPlanos.BriefingAindaPertenceAoCapitulo("novo", "novo", "antigo", 7, 0, false),
    "Etapas do capítulo anterior não contam");
Console.WriteLine($"Abertura: {total - antesDaAbertura} verificações de âncora e briefing.");
int antesDaVoz = total;
foreach (int frequencia in new[] { 8000, 22050, 44100, 48000, 96000 })
{
    int quadros = 4 * frequencia;
    Exigir(CostaPlanos.AmostraDaFala(0, frequencia, quadros) == 0 &&
        CostaPlanos.AmostraDaFala(2.5f, frequencia, quadros) == 5 * frequencia / 2,
        "Retomar o WAV no quadro onde a legenda/host já estão");
    for (int i = 1; i < 400; ++i)
    {
        float tempo = i * .01f;
        int amostra = CostaPlanos.AmostraDaFala(tempo, frequencia, quadros);
        Exigir(amostra >= 0 && amostra < quadros &&
            Math.Abs(amostra / (double)frequencia - tempo) < 1d / frequencia,
            "Erro de busca dentro de uma amostra PCM");
    }
    Exigir(CostaPlanos.AmostraDaFala(MathF.BitDecrement(4f), frequencia, quadros) == quadros - 1 &&
        CostaPlanos.AmostraDaFala(4f, frequencia, quadros) == -1 &&
        CostaPlanos.AmostraDaFala(18f, frequencia, quadros) == -1, "Não tocar voz já encerrada");
}
Exigir(CostaPlanos.AmostraDaFala(-.01f, 44100, 10) == -1 &&
    CostaPlanos.AmostraDaFala(float.NaN, 44100, 10) == -1 &&
    CostaPlanos.AmostraDaFala(float.PositiveInfinity, 44100, 10) == -1 &&
    CostaPlanos.AmostraDaFala(0f, 0, 10) == -1 && CostaPlanos.AmostraDaFala(0f, 44100, 0) == -1,
    "Não entregar um índice inválido ao AudioSource");
Exigir(CostaPlanos.PassoDaCena(8f, true) == .05f && CostaPlanos.PassoDaCena(8f, false) == 8f &&
    CostaPlanos.PassoDaCena(.012f, true) == .012f && CostaPlanos.PassoDaCena(float.NaN, true) == 0f &&
    CostaPlanos.PassoDaCena(-1f, false) == 0f, "Somente a retomada limita delta válido para não pular falas");
Console.WriteLine($"{total - antesDaVoz} verificações de retomada e sincronização de voz.");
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
// Dia 5: a mesma fala em dois idiomas, sem exigir WAV ou inventar boca.
// Conferir troca de cartão, identificação da voz e sincronização após saltos.
int inicioDosPlanos = total;
const string longa = "Lia: As luzes da ponte voltaram. Ainda falta procurar as caixas no cais.";
var primeira = new CostaPlanos.Legenda(longa, null, 4.8f);
var mesma = new CostaPlanos.Legenda(null, "Lia: Tem alguém aí?", 1.5f);
var outra = new CostaPlanos.Legenda(" ", "Rafa: Eu vi a caminhonete.", 2);
var semNome = new CostaPlanos.Legenda("Aqui é Santa Luz.", null, 1);
var abertura = new CostaPlanos.Legenda("Duda: As luzes da ponte voltaram. Ainda falta procurar as caixas no cais.",
    null, 4.8f, apresentar: true, portugues: true);
var piloto = new CostaPlanos.Legenda("Rafa: Hold on.", null, 1, apresentar: true);
Exigir(abertura.Primeira == "Duda · Olheira: As luzes da ponte voltaram." &&
    abertura.Segunda == "Duda · Olheira: Ainda falta procurar as caixas no cais." &&
    piloto.Primeira == "Rafa · Driver: Hold on." && piloto.Resposta(abertura, 1), "créditos na abertura");
Exigir(primeira.Primeira == "Lia: As luzes da ponte voltaram." &&
    primeira.Segunda == "Lia: Ainda falta procurar as caixas no cais.", "frase inteira por cartão");
Exigir(!mesma.Resposta(primeira, 1) && outra.Resposta(primeira, 2) &&
    semNome.Resposta(primeira, 3) && !semNome.Resposta(primeira, 4), "atribuição por pessoa e fallback");
Exigir(mesma.Texto(0) == "Lia: Tem alguém aí?" && outra.Texto(0) == "Rafa: Eu vi a caminhonete." &&
    new CostaPlanos.Legenda(null, null, 1).Texto(0) == "", "idioma ausente");
foreach (float segundos in new[] { .1f, 2.79f, float.NaN, float.PositiveInfinity })
    Exigir(new CostaPlanos.Legenda(longa, null, segundos).Segunda == null, "sem flash de texto curto");

void TestarLegenda(string frase, float segundos)
{
    var cartao = new CostaPlanos.Legenda(frase, null, segundos);
    Exigir(cartao.Texto(0) == cartao.Primeira, "começo sincronizado");
    if (cartao.Segunda == null)
    {
        Exigir(cartao.Texto(segundos) == frase, "texto integral");
        return;
    }
    int nome = frase.IndexOf(": ", StringComparison.Ordinal);
    string credito = nome is > 0 and <= 22 ? frase.Substring(0, nome + 2) : "";
    Exigir(cartao.Segunda.StartsWith(credito, StringComparison.Ordinal) &&
        cartao.Primeira + " " + cartao.Segunda.Substring(credito.Length) == frase,
        "sem cortar ou duplicar palavras");
    Exigir(cartao.Troca >= 1.2f && cartao.Troca <= segundos - 1.2f, "tempo para os dois cartões");
    foreach (int hz in new[] { 10, 15, 30, 45, 60, 120 })
    {
        int frame = (int)MathF.Ceiling(cartao.Troca * hz);
        Exigir(cartao.Texto(segundos-.01f) == cartao.Segunda &&
            cartao.Texto((frame-1.1f)/hz) == cartao.Primeira &&
            cartao.Texto((frame+.1f)/hz) == cartao.Segunda,
            "buscar o cartão certo após adiantar/retornar o relógio");
    }
}
TestarLegenda(longa, 4.8f);
TestarLegenda("When we met in Santa Luz I already knew something had changed by the docks.", 4.7f);

foreach (float aspecto in new[] { .56f, 1f, 1.3333f, 1.78f, 2.4f })
foreach (float fov in new[] { 25f, 34f, 52f, 74f, 80f })
{
    float anterior = fov;
    for (int i = 100; i >= 0; i--)
    {
        float lente = CostaPlanos.Lente(fov, aspecto, 2f, 2f * i / 100f);
        Exigir(lente >= anterior && lente <= Math.Max(fov, 75f), "recuo da câmera sem inverter o zoom");
        anterior = lente;
    }
}
Exigir(CostaPlanos.Lente(42, 1.78f, 3, 3) == 42 && CostaPlanos.Lente(42, 1f, 3, 3) > 42 &&
    CostaPlanos.Lente(42, float.NaN, 3, 3) == 42 && CostaPlanos.Lente(34, 1.78f, 3, 1.5f) > 34,
    "preservar lente livre; compensar tela estreita ou muro");
foreach (float distancia in new[] { .2f, .8f, 1.95f, 2.8f, 4.5f })
{
    float desvio = distancia - 1.95f;
    var conjunto = CostaPlanos.Marca(1, Math.Abs(desvio));
    var a = CostaPlanos.Marca(2, Math.Abs(desvio));
    var b = CostaPlanos.Marca(3, Math.Abs(desvio));
    Exigir(Math.Abs(.975f + conjunto.peso * desvio - distancia * .5f) < .0001f &&
        conjunto.recuo >= 0 && a.peso == 0 && b.peso == 1 && a.respiro > 0 && b.respiro == -a.respiro,
        "conjunto centralizado e campos opostos nos dois atores");
}
Exigir(CostaPlanos.CorteLongo(1, 78) && CostaPlanos.CorteLongo(25, 5) && !CostaPlanos.CorteLongo(2, 30),
    "evitar o giro pelo interior da dupla e preservar movimento curto");
Exigir(CostaPlanos.Mascara(0) == 0 && CostaPlanos.Mascara(.5f) == 1 &&
    CostaPlanos.Mascara(1) == 0 && CostaPlanos.Mascara(float.NaN) == 0, "corte no escuro sem preto permanente");
for (int i = 0; i <= 100; i++)
{
    float t = i / 100f;
    float opacidade = CostaPlanos.Mascara(t);
    Exigir(opacidade is >= 0 and <= 1 && Math.Abs(opacidade - CostaPlanos.Mascara(1-t)) < .00001f,
        "simetria do corte e retorno");
}

Cortes.Verificar(Exigir);

int AmostrarMontagem()
{
    int soma = 0;
    for (int i = 0; i < 100000; i++)
    {
        float fase = i % 100 * .01f;
        soma += primeira.Texto(4.8f * fase).Length + (outra.Resposta(primeira, 1) ? 1 : 0);
        soma += (int)(CostaPlanos.Lente(34, 1.2f, 2, fase) + CostaPlanos.Mascara(fase));
        soma += new CostaPlanos.Troca(1, 1, 2, fase, (i & 1) == 0, false).Dominante;
    }
    return soma;
}
AmostrarMontagem();
long antesMontagem = GC.GetAllocatedBytesForCurrentThread();
int somaMontagem = AmostrarMontagem();
long memoriaMontagem = GC.GetAllocatedBytesForCurrentThread() - antesMontagem;
Exigir(memoriaMontagem == 0 && somaMontagem > 0, "sem alocações recorrentes no cálculo de montagem");
Console.WriteLine($"Montagem pura .NET: {memoriaMontagem} B gerenciados em 100 mil amostras após preparo.");

// Aceita o caminho explícito para validar inclusive uma cópia externa dos assets.
if (args.Length == 2 && args[0] == "--legendas")
{
    int cenas = 0, traducoes = 0, divididas = 0;
    foreach (string caminho in Directory.GetFiles(args[1], "*.asset"))
    {
        string[] falas = File.ReadAllText(caminho).Replace("\r", "").Split("\n  lines:")[1].Split("\n  - start: ");
        Exigir(falas.Length > 1, "faltam falas: " + caminho);
        foreach (string dados in falas.Skip(1))
        {
            string Campo(string chave) => dados.Split('\n').First(l => l.Trim().StartsWith(chave + ": ")).Split(": ", 2)[1];
            float segundos = float.Parse(Campo("seconds"), System.Globalization.CultureInfo.InvariantCulture);
            foreach (string idioma in new[] { "portuguese", "english" })
            {
                var texto = System.Text.Json.JsonSerializer.Deserialize<string>(Campo(idioma));
                Exigir(!string.IsNullOrWhiteSpace(texto), "legenda ausente: " + caminho);
                TestarLegenda(texto, segundos);
                if (new CostaPlanos.Legenda(texto, null, segundos).Segunda != null) divididas++;
                traducoes++;
            }
        }
        cenas++;
    }
    Exigir(cenas > 0 && traducoes > 0, "catálogo vazio");
    Console.WriteLine($"{cenas} cenas, {traducoes} legendas PT/EN, {divididas} divididas em duas frases.");
}
Console.WriteLine($"{total - inicioDosPlanos} verificações de montagem, enquadramento, legendas e transição.");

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
int antesDirecao = total;
foreach (int hz in new[] { 15, 30, 60, 90, 120, 144 })
{
    var direcao = new CostaPassada.DirecaoVisual();
    float dt = 1f / hz;
    Exigir(direcao.Eixo == (0f, 1f), "sem leitura, eixo inicial para frente");
    direcao.Avancar(-1f, 0f, dt);
    var parada = direcao.Eixo;
    for (int i = 0; i < hz; i++)
    {
        direcao.Avancar(i % 2 == 0 ? .008f : -.008f, .006f, dt);
        Exigir(direcao.Eixo == parada, "depois de andar de lado, parada não vira para frente");
    }
    direcao.Avancar(float.NaN, .5f, dt);
    Exigir(direcao.Eixo == parada, "entrada inválida não contamina pose");
    float minimoDoGiro = MathF.Cos(22f * dt) - .0001f;
    for (int i = 0; i < hz; i++)
    {
        var (anteriorX, anteriorZ) = direcao.Eixo;
        direcao.Avancar(1f, 0f, dt);
        var (x, z) = direcao.Eixo;
        Exigir(x * anteriorX + z * anteriorZ >= minimoDoGiro, "a inversão limita o giro visual por quadro");
        Exigir(MathF.Abs(x * x + z * z - 1f) < .00001f, "sem encurtar a mistura na inversão");
    }
    Exigir(direcao.Eixo.lateral > .999f, "direção oposta concluída");
    direcao = default;
    direcao.Avancar(.02f, -1f, dt);
    var acimaDaEmenda = direcao.Eixo;
    direcao.Avancar(-.02f, -1f, dt);
    var abaixoDaEmenda = direcao.Eixo;
    Exigir(acimaDaEmenda.lateral > 0 && abaixoDaEmenda.lateral < 0 && abaixoDaEmenda.frente < -.99f,
        "travessia do ângulo ±180° segue diretamente, sem passar pela frente");
}
Console.WriteLine($"Direção visual na parada, inversão e retorno: {total - antesDirecao} verificações.");
Console.WriteLine($"{total} verificações de legendas, cadência, passadas, porta e parkour passaram.");
