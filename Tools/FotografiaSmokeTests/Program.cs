using CostaLivre;
using Borda = CostaLivre.CostaFotografia.Borda;

int total = 0;
void Confere(bool ok, string caso)
{
    if (!ok) throw new InvalidOperationException(caso);
    total++;
}

bool[] valores = { false, true };
foreach (bool plano in valores)
foreach (bool movel in valores)
foreach (bool console in valores)
foreach (bool moderno in valores)
foreach (bool limitado in valores)
for (int perfil = 0; perfil <= 4; perfil++)
for (int pressao = 0; pressao <= 6; pressao++)
{
    var foco = CostaFotografia.FocoDoPlano(plano, movel, console, moderno, limitado, perfil, pressao);
    if (!plano || limitado || perfil < 2 || pressao >= 3 || movel && pressao > 0 ||
        (movel || console) && perfil < 3)
        Confere(foco == CostaFotografia.Foco.Desligado, "Não manter desfoque fora do plano ou com orçamento excedido.");
    else if (movel || console || !moderno || pressao > 0)
        Confere(foco == CostaFotografia.Foco.Fundo, "Perfil leve usa só desfoque gaussiano de fundo.");
    else
        Confere(foco == CostaFotografia.Foco.Bokeh, "Plano desktop sem pressão deve receber Bokeh.");
}

Confere(CostaFotografia.CurvaFilmica(true, 3, false, false), "ACES para alto SDR.");
Confere(!CostaFotografia.CurvaFilmica(true, 4, false, true), "Não muda a curva calibrada de saída HDR.");
Confere(!CostaFotografia.CurvaFilmica(false, 4, false, false), "Curva mais simples no perfil portátil.");
Confere(!CostaFotografia.CurvaFilmica(true, 4, true, false), "Curva mais simples no extremo.");
float limiar = CostaFotografia.LimiarDoHalo(.4f, 0f);
for (int t = 1; t <= 100; t++)
{
    float agora = CostaFotografia.LimiarDoHalo(.4f, t * .01f);
    Confere(agora <= limiar && agora > 1f, "Mesmo à noite a parede SDR branca continua abaixo do limiar.");
    limiar = agora;
}
Confere(CostaFotografia.LimiarDoHalo(2f, .01f) == 2f, "Preservar um limiar autoral mais restritivo.");
Confere(CostaFotografia.LimiarDoHalo(float.NaN, float.NaN) > 1f, "Entrada inválida não produz clarão.");

foreach (bool desktop in valores)
foreach (bool limite in valores)
foreach (bool reduzir in valores)
foreach (bool dupla in valores)
for (int preset = 0; preset < 5; preset++)
for (int carga = 0; carga < 7; carga++)
for (int contexto = -1; contexto < 5; contexto++)
{
    bool pode = CostaFotografia.LenteDeCenaDisponivel(desktop, limite, reduzir, dupla, preset, carga, contexto);
    Confere(pode == (desktop && !limite && !reduzir && !dupla && preset >= 3 && carga == 0 &&
        contexto is 0 or 1), "Lente só em desktop elegível: jogo ou cena, nunca menu/foto/dividida.");
    float peso = CostaFotografia.PesoDaLente(.75f, pode, contexto == 1, .025f);
    Confere(pode ? (contexto == 1 ? peso > .75f : peso < .75f) : peso == 0f, "Transição ou corte imediato.");
}
foreach (int fps in new[] { 30, 60, 120, 144 })
{
    float peso = 0, dt = 1f / fps;
    for (int frame = 0; frame < fps; frame++)
    {
        float seguinte = CostaFotografia.PesoDaLente(peso, true, true, dt);
        Confere(seguinte >= peso && seguinte <= 1f, "Entrada sem overshoot.");
        peso = seguinte;
        var lente = CostaFotografia.Lente(.15f, .09f, peso);
        Confere(lente.Halo >= .15f && lente.Halo <= .19f && lente.Vinheta >= .09f &&
            lente.Vinheta <= .116f && lente.Borda <= .631f, "Pós-processo limitado.");
    }
    Confere(peso == 1f, "Lente estabiliza.");
    for (int frame = 0; frame < fps; frame++)
    {
        float seguinte = CostaFotografia.PesoDaLente(peso, true, false, dt);
        Confere(seguinte <= peso && seguinte >= 0f, "Saída sem pulso.");
        peso = seguinte;
    }
    Confere(peso == 0f && CostaFotografia.Lente(.15f, .09f, peso) == (.15f, .09f, .51f),
        "Após a cena volta a curva do clima intocada.");
}
Confere(CostaFotografia.PesoDaLente(.8f, true, true, .25f) == 0f &&
    CostaFotografia.PesoDaLente(.8f, true, true, float.NaN) == 0f, "Sem salto após travar ou suspender.");
Confere(CostaFotografia.Lente(0f, 0f, 1f).Halo == 0f && CostaFotografia.Lente(0f, 0f, 1f).Vinheta == 0f,
    "Pós desabilitado não ressuscita.");
Confere(CostaFotografia.Lente(.17f, .08f, float.NaN) == (.17f, .08f, .51f), "Peso inválido é neutro.");

foreach (bool escritorio in valores)
foreach (bool pleno in valores)
foreach (bool dividido in valores)
foreach (bool dados in valores)
for (int perfil = 0; perfil <= 4; perfil++)
for (int pressao = 0; pressao <= 6; pressao++)
for (int escala = 40; escala <= 100; escala += 5)
{
    Borda modo = CostaFotografia.Antisserrilhado(escritorio, pleno, dividido, dados, perfil, pressao, escala);
    if (!escritorio || dividido || !dados || perfil < 2 || pressao >= 3)
        Confere(modo == Borda.Rapida, "Escala compatível/leve não pode iniciar histórico temporal.");
    else if (pleno && escala == 100 && perfil >= 3 && pressao <= 1)
        Confere(modo == Borda.Temporal, "Resolução nativa e estável deve permitir qualidade temporal.");
    else
        Confere(modo == Borda.Morfologica, "FSR ou pressão moderada deve usar alternativa espacial.");
}

foreach (bool leve in valores)
{
    float anterior = 0f;
    for (int escala = 0; escala <= 140; escala++)
    {
        float atual = CostaFotografia.NitidezFsr(escala, leve);
        Confere(atual >= anterior && atual <= (leve ? .20f : .33f), "O contorno não pode ser sobreafiado.");
        anterior = atual;
    }
}

Confere(!CostaFotografia.Corte(true, 8f, .999f, 1.8f, 15, 14, .025f), "Travessia contínua não é corte.");
Confere(CostaFotografia.Corte(false, 0f, 1f, 0f, 15, 14, .025f), "Entrada inicial deve invalidar histórico.");
Confere(CostaFotografia.Corte(true, 50f, 1f, 0f, 15, 14, .025f), "Teleporte.");
Confere(CostaFotografia.Corte(true, 0f, .95f, 0f, 15, 14, .025f), "Novo plano.");
Confere(CostaFotografia.Corte(true, 0f, 1f, -8f, 15, 14, .025f), "Mudança brusca de enquadramento.");
Confere(CostaFotografia.Corte(true, 0f, 1f, 0f, 40, 14, .025f), "Voltar de cena sem quadros válidos.");
Confere(CostaFotografia.Corte(true, 0f, 1f, 0f, 15, 14, .20f), "Pausa.");
Confere(CostaFotografia.Corte(true, float.NaN, 1f, 0f, 15, 14, .02f), "Posição inválida.");
Confere(CostaFotografia.Corte(true, 0f, 1f, 0f, 15, 14, float.NaN), "Delta inválido.");
Confere(CostaFotografia.Exposicao(float.NaN, float.NaN, .06f, false) == 0f, "Neutralidade para amostra inválida.");

// A virada rápida na foto não deve reabrir o fotômetro. Uma interrupção
// real, câmera nova ou troca de mundo ainda exigem uma primeira medição.
foreach (bool pausa in new[] { false, true })
foreach (bool corte in new[] { false, true })
{
    Confere(CostaClimaVisual.PodeAdaptar(3, 3, true, true, 10, 9, .02f, corte, pausa) == (!corte || pausa),
        "Corte não deve mudar o EV congelado; retomada deve medir de novo.");
    Confere(!CostaClimaVisual.PodeAdaptar(3, 4, true, true, 10, 9, .02f, corte, pausa), "Não herdar outra câmera.");
    Confere(!CostaClimaVisual.PodeAdaptar(3, 3, true, false, 10, 9, .02f, corte, pausa), "Não herdar o menu.");
    Confere(!CostaClimaVisual.PodeAdaptar(3, 3, true, true, 10, 8, .02f, corte, pausa), "Render interrompido.");
    foreach (float dt in new[] { -.1f, .5f, float.NaN, float.PositiveInfinity })
        Confere(!CostaClimaVisual.PodeAdaptar(3, 3, true, true, 10, 9, dt, corte, pausa), "Delta inválido no fotômetro.");
}

// Meter copia o primeiro EV congelado já saneado para uma textura R16.
// Nenhum padrão de bits (incluindo NaN e infinito) ganha outra cor ao
// reutilizar esse resultado em vez de copiar e limitar outra vez.
static Half Congelar(Half ev) => (Half)(Half.IsFinite(ev) ? Math.Clamp((float)ev, -.68f, .64f) : 0f);
for (int bits = 0; bits <= ushort.MaxValue; ++bits)
{
    Half primeiro = Congelar(BitConverter.UInt16BitsToHalf((ushort)bits));
    Confere(BitConverter.HalfToUInt16Bits(primeiro) == BitConverter.HalfToUInt16Bits(Congelar(primeiro)),
        "Cópia congelada precisa ser idempotente em FP16.");
}

var medidor = new CostaClimaVisual.HistoricoDoFotometro();
Confere(medidor.Leitura == 1 && medidor.Gravar(false, false, false, out bool leu) && !leu && medidor.Leitura == 0,
    "Primeira exposição.");
int escritasNaPausa = 0;
for (int i = 0; i < 600; i++)
{
    if (medidor.Gravar(true, true, true, out leu)) escritasNaPausa++;
    Confere(leu && medidor.Leitura == 1, "Manter a textura que recebeu a primeira cópia congelada.");
}
Confere(escritasNaPausa == 1, "Sem novas cópias da mesma exposição durante a pausa.");
Confere(medidor.Gravar(true, true, false, out leu) && !leu && medidor.Leitura == 0, "Textura perdeu o conteúdo.");
Confere(medidor.Gravar(false, true, true, out leu) && !leu && medidor.Leitura == 1, "Nova câmera ou quadro perdido na pausa.");
Confere(medidor.Gravar(true, true, true, out leu) && leu && medidor.Leitura == 0, "Primeiro congelamento da câmera nova.");
Confere(!medidor.Gravar(true, true, true, out leu) && leu && medidor.Leitura == 0, "Foto contínua.");
Confere(medidor.Gravar(true, false, true, out leu) && leu && medidor.Leitura == 1, "Retomar sem ler um EV antigo.");
Confere(medidor.Gravar(true, false, true, out leu) && leu && medidor.Leitura == 0, "Manter medição em movimento.");
Confere(medidor.Gravar(true, false, false, out leu) && !leu && medidor.Leitura == 1,
    "Perda de superfície durante quadros consecutivos ainda exige remedição.");
Confere(medidor.Gravar(false, false, true, out leu) && !leu && medidor.Leitura == 0,
    "Se a criação falhar, o quadro seguinte não adapta a partir do alvo anterior.");
Confere(medidor.Gravar(true, true, true, out leu) && leu && medidor.Leitura == 1, "Novo ciclo de pausa.");

// Compare o caminho original para toda sequência que possui histórico válido.
// Alterar o agendamento ou o índice nesse caso alteraria a cor sem motivo.
bool congelava = false;
int escritaAntiga = 0, iguais = 0;
var medidorAB = new CostaClimaVisual.HistoricoDoFotometro();
var sorte = new Random(2039);
for (int quadro = 0; quadro < 120000; ++quadro)
{
    bool continuo = quadro > 0 && sorte.Next(10) > 0;
    bool pausa = sorte.Next(4) != 0;
    bool copiar = !(continuo && pausa && congelava);
    congelava = continuo && pausa;
    if (copiar) escritaAntiga = 1 - escritaAntiga;
    Confere(medidorAB.Gravar(continuo, pausa, true, out leu) == copiar &&
        medidorAB.Leitura == 1 - escritaAntiga && leu == continuo, "Fotômetro válido mudou.");
    iguais++;
}
Console.WriteLine($"Fotômetro: {iguais} quadros com histórico válido preservaram leitura, escrita e pausa.");

// Um perfil anterior pode trazer EV finito mas fora da faixa. O primeiro
// quadro (inclusive com dt=0) já precisa ser seguro para o pós-processamento.
foreach (float antigo in new[] { 16f, -16f, float.MaxValue, float.MinValue, float.NaN, float.PositiveInfinity })
foreach (float alvo in new[] { 0f, -.24f, .26f, float.MaxValue, float.MinValue, float.NegativeInfinity })
foreach (float dt in new[] { 0f, 1f / 144f, .8f, float.NaN, float.PositiveInfinity })
foreach (bool cena in new[] { false, true })
{
    float ev = CostaFotografia.Exposicao(antigo, alvo, dt, cena);
    Confere(float.IsFinite(ev) && ev >= -.24f && ev <= .26f,
        $"Exposição herdada fora da faixa: {antigo} → {ev} em {dt}s.");
}

var fpsAmostra = new[] { 15, 24, 30, 45, 60, 90, 120 };
foreach (int hz in fpsAmostra)
{
    float caverna = -.24f, sol = .26f, cena = 0f;
    for (int i = 0; i < hz; i++)
    {
        float entrou = CostaFotografia.Exposicao(caverna, 1.7f, 1f / hz, false);
        float saiu = CostaFotografia.Exposicao(sol, -1.7f, 1f / hz, false);
        cena = CostaFotografia.Exposicao(cena, .18f, 1f / hz, true);
        Confere(entrou >= caverna && entrou <= .26f, "Exposição não deve saltar em cena escura.");
        Confere(saiu <= sol && saiu >= -.24f, "Saída ao sol deve recuperar sem excesso.");
        caverna = entrou;
        sol = saiu;
    }
    Confere(Math.Abs(caverna - (.26f - .5f * MathF.Exp(-1.30f))) < .00001f, "Adaptação escura por segundo.");
    Confere(Math.Abs(sol - (-.24f + .5f * MathF.Exp(-7.5f))) < .00001f, "Adaptação clara por segundo.");
    Confere(Math.Abs(cena - (.18f * (1 - MathF.Exp(-8f)))) < .00001f, "Acompanha plano novo, sem herdar a sala antiga.");
    Confere(CostaDesfoque.Percentual(hz, 4, 0, false, false, true, 0) == 0, "Desligado explicitamente continua desligado.");
    Confere(CostaFotografia.DesfoqueObjetos(100, hz, true) == 0f, "Modo ultraleve sem amostragem dos vetores.");
    Confere(CostaFotografia.DesfoqueObjetos(1000, hz, false) <= .49f, "Exposição do obturador limitada.");
}
Console.WriteLine($"{total} verificações da política de fotografia (C# sem GPU/Unity).");
