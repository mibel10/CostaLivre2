using System;
using static CostaLivre.CostaOpticaPerfil;
using static CostaLivre.CostaClimaVisual;

int testes = 0;
void Check(bool ok, string id)
{
    testes++;
    if (!ok) throw new InvalidOperationException(id);
}
float anteriorLuz = 1f;
for (int i = 0; i <= 1000; ++i)
{
    float luz = TransmissaoSolarDasNuvens(i / 1000f);
    Check(luz <= anteriorLuz && luz >= .57999f && anteriorLuz - luz < .001f,
        "transmissão contínua de luz entre frentes");
    anteriorLuz = luz;
}
Check(TransmissaoSolarDasNuvens(float.NaN) == 1f, "clima inválido não escurece o sol");
Check(QuedaVerticalDaNevoa(.85f) < QuedaVerticalDaNevoa(1.18f), "bruma costeira mais baixa");
Check(QuedaVerticalDaNevoa(float.NaN) == .028f && QuedaVerticalDaNevoa(3f) <= .04f,
    "queda vertical confinada aos perfis conhecidos");

// O céu difuso é compartilhado entre os jogadores, sem incorporar o disco solar
// ou depender do sentido de observação da câmera que desenhou por último.
foreach (float valor in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0f, -320f })
    Check(PesoDoZeniteNaNevoa(valor) == 0f && AjusteDaNevoa(-1f, valor) == 0f,
        "alcance inválido conserva a cor original");
Check(AjusteDaNevoa(float.NaN, 900f) == 0f && AjusteDaNevoa(float.PositiveInfinity, 900f) == 0f,
    "altura inválida não altera a cor");
foreach (int alcance in new[] {320, 480, 640, 900})
{
    float anterior = 0f;
    for (int i = 0; i <= 1000; ++i)
    {
        float altura = i / 1000f;
        float mistura = AjusteDaNevoa(-altura, alcance);
        Check(mistura >= anterior && mistura - anterior < .0006f && mistura <= .125f &&
            mistura == AjusteDaNevoa(-altura, 900f), "mistura noturna contínua e estável entre presets");
        Check(AjusteDaNevoa(altura, alcance) == 0f && (altura > .46f || mistura == 0f),
            "preservar luz diurna, contraluz e hora azul");
        anterior = mistura;
    }
}
Check(AjusteDaNevoa(-1f, 320f) == .125f && AjusteDaNevoa(-1f, 900f) == .125f,
    "na noite escura, limitar a contribuição aos dois alcances");
float anteriorZenite = PesoDoZeniteNaNevoa(320f);
for (int d = 320; d <= 1200; d++)
{
    float peso = PesoDoZeniteNaNevoa(d);
    float y = 16f / MathF.Sqrt(d * d + 16f * 16f);
    float real = 1f - MathF.Pow(2f, -6.35f * y);
    Check(peso > 0f && peso <= anteriorZenite && anteriorZenite - peso < .001f &&
        MathF.Abs(real - peso) < .0011f, "cor do corte acompanha o ângulo do casario");
    anteriorZenite = peso;
}
Check(PesoDoZeniteNaNevoa(320f) < .20f && PesoDoZeniteNaNevoa(900f) is > .075f and < .076f,
    "o céu não substitui a faixa baixa");

var todos = Efeitos.Pocas | Efeitos.Vidros | Efeitos.Calor | Efeitos.Agua;
Efeitos P(int sm=50, int ram=8192,
    int vram=4096, int preset=4, int pressao=0, bool agua=true, bool poca=true, bool vidro=true, bool calor=true)
    => AceitaMemoria(ram) && AceitaVideo(sm, vram)
        ? Escolher(preset, pressao, agua, poca, vidro, calor) : Efeitos.Nenhum;

Check(P() == todos, "Ultra desktop saudável");
Check(P(sm:45, ram:6000, vram:3000) == todos, "limites mínimos de hardware inclusive");
Check(P(ram:5999) == Efeitos.Nenhum, "RAM abaixo do mínimo");
Check(P(vram:0) == Efeitos.Nenhum, "VRAM indisponível");
Check(P(preset: 3) == (Efeitos.Agua | Efeitos.Vidros | Efeitos.Pocas), "Alto tem SSR solicitado, mas não calor");
Check(P(pressao: 1) == (Efeitos.Agua | Efeitos.Vidros | Efeitos.Pocas), "SSR meia resolução permitido com pressão leve");
Check(!AceitaSsr(4, 0, .20f) && AceitaSsr(4, 0, .21f), "Só habilita acima da umidade de corte");
Check(AceitaSsr(3, 1, .77f) && !AceitaSsr(3, 2, .77f) && !AceitaSsr(2, 0, .77f),
    "SSR limitado a Alto/Ultra e sem pressão pesada");
// Modo inativo, celular, Xbox e viewport parcial usam a câmera de bancada em DuplaSmokeTests.
foreach (var p in new[] { P(sm:44),
    P(ram:4096), P(vram:2999), P(pressao:2), P(preset:2),
    P(agua:false, poca:false, vidro:false, calor:false) })
    Check(p == Efeitos.Nenhum, "Fallback sem leitura da câmera");
for (int i=0; i<16; i++)
    Check(P(agua:(i&8)!=0, poca:(i&1)!=0, vidro:(i&2)!=0, calor:(i&4)!=0) == (Efeitos)i,
        $"Máscara de recursos independente {i}");
Check(CostaProxima(25,1,-61) && CostaProxima(178,45,60) && CostaProxima(50,2,270), "Principais praias e ilha");
Check(!CostaProxima(127,9,550) && !CostaProxima(25,48,-61) && !CostaProxima(25,-2,-61), "Longe ou fora da altura óptica");
Check(PocaProxima(63,3,116) && PocaProxima(-18,4,75) && !PocaProxima(-18,40,75) &&
    !PocaProxima(-90,3,-32), "Somente próximas a poças existentes");
for (int q=0; q<4; q++)
    for (int p=0; p<7; p++)
    {
        int alto = NitidezDaPista(q, p, false), leve = NitidezDaPista(q, p, true);
        Check(amostra(alto) && amostra(leve) && leve <= alto && leve <= 2,
            $"Amostras limitadas por perfil q={q}, p={p}");
        if (p>0)
            Check(alto <= NitidezDaPista(q,p-1,false) && leve <= NitidezDaPista(q,p-1,true),
                "Aumento de pressão não piora custo");
        if (q>0)
            Check(alto >= NitidezDaPista(q-1,p,false) && leve >= NitidezDaPista(q-1,p,true),
                "Nível de textura só aumenta ou mantém a nitidez");
    }
// Percorrer as bordas em passos de 1 cm. Além dos limites absolutos,
// procurar saltos em travessias de carro e órbitas da câmera de foto.
void Travessia(Func<float, float> curva, float inicio, float fim, float maximoPorCm, string id)
{
    Check(curva(inicio) == 1f && curva(fim) == 0f, id);
    float anterior = curva(inicio);
    int passos = (int)MathF.Ceiling(MathF.Abs(fim - inicio) * 100f);
    for (int i = 1; i <= passos; ++i)
    {
        float atual = curva(inicio + (fim - inicio) * i / passos);
        Check(atual >= 0f && atual <= anterior && anterior - atual <= maximoPorCm, id);
        anterior = atual;
    }
}
Check(Miragem(1f, 0f, .45f, 0f) > .45f && Miragem(1f, 0f, .57f, 0f) < .01f &&
    Miragem(1f, 0f, .58f, 0f) == 0f, "calor extinto antes de desligar a miragem");
Travessia(d => PesoDaBruma(d*d, true), 83f, 115f, .00053f, "marina");
Travessia(d => PesoDaBruma(d*d, false), 63f, 95f, .00053f, "túnel");
Travessia(x => PesoDoAsfalto(x, 0f, 1f), 14f, 19f, .0031f, "pista leste");
Travessia(z => PesoDoAsfalto(0f, z, 1f), -13f, -18f, .0031f, "pista sul");
Travessia(y => PesoDoAsfalto(0f, 0f, y), 2.5f, 5f, .0042f, "pista vista de cima");
Travessia(d => PesoDoEscape(d*d, -d, 2f), 2.5f, 1.5f, .016f, "cabine");
Travessia(d => PesoDoEscape(d*d, -d, 2f), 12f, 16f, .004f, "câmera distante");
Travessia(x => PesoDoEscape(16f, x, 2f), -1.5f, -.30f, .013f, "câmera lateral");
Travessia(y => PesoDoEscape(16f, -3f, y), 4.5f, 6f, .011f, "câmera alta");
Check(PesoDoAsfalto(-16.5f, 15.5f, 1f) == .5f &&
    PesoDoAsfalto(-19f, 17f, 1f) == 0 && PesoDoAsfalto(0, 18f, 1f) == 0, "cantos da laje");
foreach (float invalido in new[]{float.NaN, float.PositiveInfinity, float.NegativeInfinity})
    Check(PesoDaBruma(invalido, false) == 0f && PesoDoAsfalto(invalido, 0, 1) == 0f &&
        PesoDoEscape(16f, invalido, 1f) == 0f, "câmera inválida");
// A névoa integrada no URP usa o intervalo linear entre começo/fim.
static float CorDoObjeto(float z, (float Inicio, float Fim) faixa) =>
    Math.Clamp((faixa.Fim - z) / (faixa.Fim - faixa.Inicio), 0f, 1f);
foreach (float farClip in new[]{ 75f, 300f, 900f, 1800f })
{
    var inicioSeco = FaixaDaNevoa(farClip, 0f, false);
    var fimMolhado = FaixaDaNevoa(farClip, 1f, false);
    Check(inicioSeco.Inicio == farClip * .68f && inicioSeco.Fim <= farClip * .99501f, "seco");
    Check(fimMolhado.Inicio == farClip * .42f && fimMolhado.Fim == farClip * .98f, "neblina densa");
    Check(FaixaDaNevoa(farClip, float.NaN, false) == inicioSeco, "umidade inválida");
    float ultimoFim = inicioSeco.Fim, ultimoPeso = 1f;
    for (int i = 0; i <= 1000; ++i)
    {
        float umidade = i / 1000f;
        var volumetrica = FaixaDaNevoa(farClip, umidade, true);
        var nova = FaixaDaNevoa(farClip, umidade, false);
        Check(volumetrica.Inicio == nova.Inicio && volumetrica.Fim == farClip * (1.12f + (.98f - 1.12f) * umidade),
            "não afeta o início nem a volumetria");
        Check(nova.Fim <= volumetrica.Fim && nova.Fim >= farClip * .98f &&
            ultimoFim >= nova.Fim && ultimoFim - nova.Fim < farClip * .00015f, "mudança contínua de clima");
        Check(CorDoObjeto(nova.Inicio, nova) == 1f && CorDoObjeto(farClip - .3f, nova) == 0f,
            "mesmos detalhes próximos e sem cor própria no corte, descontando near clip");
        float peso = CorDoObjeto(.9f * farClip, nova);
        Check(peso <= ultimoPeso && peso > 0f, "continua visível antes do plano");
        ultimoPeso = peso;
        ultimoFim = nova.Fim;
    }
}
foreach (var caso in new[]{ ("seco", 0f), ("chuva", .46f), ("névoa forte", .83f), ("máximo", 1f) })
{
    var anterior = FaixaDaNevoa(900f, caso.Item2, true);
    var nova = FaixaDaNevoa(900f, caso.Item2, false);
    Console.WriteLine($"Névoa {caso.Item1}: início {nova.Inicio:F2} m, fim {anterior.Fim:F2} → {nova.Fim:F2} m; "
        + $"cor própria no corte {CorDoObjeto(899.82f, anterior):F6} → {CorDoObjeto(899.82f, nova):F6}.");
}
// A coordenada da espuma amplifica a altura da maré por quatro. O deslocamento
// bruto abaixo é anterior ao limiar de envio do material (2 mm no eixo vertical).
static float MareAnterior(float h) => MathF.Sin(h * (MathF.PI / 6.2f)) * .19f;
foreach (float chuva in new[]{ 0f, .5f, 1f })
{
    const float dt = .001f;
    foreach (float h in new[]{ 0f, 6f, 18f, 24f })
    {
        float antesDaHora = MareDaOrla(h - dt, chuva);
        float naHora = MareDaOrla(h, chuva);
        float depoisDaHora = MareDaOrla(h + dt, chuva);
        Check(MathF.Abs(naHora - antesDaHora) < .00011f && MathF.Abs(depoisDaHora - naHora) < .00011f,
            "maré não salta na virada");
        Check(MathF.Abs((naHora - antesDaHora) - (depoisDaHora - naHora)) < .000001f,
            "velocidade contínua da maré");
    }
    for (int i = 0; i <= 24 * 60; ++i)
    {
        float h = i / 60f;
        float nivel = MareDaOrla(h, chuva);
        Check(nivel >= -.19f && nivel <= .27f, "mantém limites do leito e píeres");
        Check(MathF.Abs(nivel - MareDaOrla(h - 24f, chuva)) < .000001f, "mesma água em relógios equivalentes");
        Check(MathF.Abs(nivel - MareDaOrla(h, 0f) - .08f * chuva) < .000001f, "chuva preserva a elevação");
        if (h >= 6f && h <= 18f)
            Check(nivel == MareAnterior(h) + chuva * .08f, "sem deslocar a maré diurna");
    }
}
Check(float.IsFinite(MareDaOrla(float.NaN,float.PositiveInfinity)), "estado de água inválido");
const float passoNoturno = 1f / (25f * 60f);
float saltoAnterior = MathF.Abs(MareAnterior(24f - passoNoturno) - MareAnterior(0f));
float saltoNovo = MathF.Abs(MareDaOrla(24f - passoNoturno,0f) - MareDaOrla(0f,0f));
Check(saltoAnterior > .074f && saltoNovo < .000072f, "travessia em um passo noturno de 60 Hz");
Console.WriteLine($"Passo na meia-noite: altura {saltoAnterior*1000:F4} → {saltoNovo*1000:F4} mm; "
    + $"espuma {saltoAnterior*4000:F4} → {saltoNovo*4000:F4} mm (antes do envio ao material).");
// Fase circular: 0,999 → 0,001 é um avanço de 0,002, não um recuo de 0,998.
static float DeltaCiclo(float a, float b) => MathF.Abs((a - b) - MathF.Round(a - b));
float picoAntigo = 0f, picoNovo = 0f;
foreach (int hz in new[]{ 15, 30, 60, 120 })
foreach (int partida in new[]{ 0, 600, 1200, 3600, 21600 })
{
    float ultimaChuva = 0f, ultimoTempo = partida;
    var relogio = new RelogioDaEspuma(default, CenaDaAgua.Solo, partida, 0f);
    for (int i = 1; i <= 16 * hz; ++i)
    {
        float tempo = partida + i / (float)hz;
        float chuva = 1f - MathF.Abs(1f - i / (8f * hz));
        float passo = (tempo - ultimoTempo) * relogio.Ritmo;
        float antesDaTroca = relogio.FaseEm(tempo);
        float anterior = relogio.FaseEm(ultimoTempo);
        if (MathF.Abs(ultimaChuva - chuva) >= .002f)
        {
            picoAntigo = MathF.Max(picoAntigo, DeltaCiclo(tempo * (.25f + ultimaChuva * .17f),
                tempo * (.25f + chuva * .17f)));
            relogio = new RelogioDaEspuma(relogio, CenaDaAgua.Solo, tempo, chuva);
            ultimaChuva = chuva;
        }
        float atual = relogio.FaseEm(tempo);
        picoNovo = MathF.Max(picoNovo, DeltaCiclo(antesDaTroca, atual));
        Check(DeltaCiclo(atual, anterior + passo) < .0011f, "chuva não reposiciona a crista");
        Check(MathF.Abs(relogio.Ritmo - (.25f + ultimaChuva * .17f)) < .000001f, "velocidade de chuva");
        ultimoTempo = tempo;
    }
}
Check(picoAntigo > .40f && picoNovo == 0f, "trocas de velocidade sem salto instantâneo");
Console.WriteLine($"Pico de salto ao trocar chuva, em ciclos: {picoAntigo:F6} → {picoNovo:F6}.");
Check(CenaDoMar(true,false,true,false) == CenaDaAgua.Capa &&
    CenaDoMar(true,true,false,false) == CenaDaAgua.Solo &&
    CenaDoMar(false,false,true,false) == CenaDaAgua.Rede &&
    CenaDoMar(true,true,false,true) == CenaDaAgua.Replay, "a pausa não inicia outra cena");
foreach (var cena in new[]{CenaDaAgua.Solo, CenaDaAgua.Replay, CenaDaAgua.Rede, CenaDaAgua.Capa})
{
    var espuma = new RelogioDaEspuma(default, cena, 0f, .5f);
    var chuva = new RelogioDaEspuma(espuma, cena, 7f, 1f);
    var pausa = new RelogioDaEspuma(chuva, cena, 7f, 0f);
    Check(pausa.Fase == chuva.Fase && pausa.Fase > 0f, "troca de chuva com relógio pausado");
    var retorno = new RelogioDaEspuma(pausa, cena, 1f, .5f);
    Check(retorno.Inicio == 0f && retorno.Fase == 0f, "relógio da cena reiniciado");
    var destino = cena == CenaDaAgua.Solo ? CenaDaAgua.Replay : CenaDaAgua.Solo;
    var corte = new RelogioDaEspuma(chuva, destino, 35f, 0f);
    Check(corte.Inicio == 0f && corte.Fase == 0f && corte.FaseEm(35f) == .75f, "sem fase herdada");
}
float acumulado = 0f;
RelogioDaEspuma testeDaOnda = default;
long antes = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 60000; i++)
{
    float d = (i % 1200) * .1f;
    testeDaOnda = new RelogioDaEspuma(testeDaOnda, CenaDaAgua.Solo, i / 60f, d / 120f);
    acumulado += AjusteDaNevoa(-d / 120f, 320f + d) + PesoDoZeniteNaNevoa(320f + d) +
        testeDaOnda.Fase + PesoDaBruma(d*d, (i & 1) == 0) + PesoDoAsfalto(d, 0f, 1f) +
        PesoDoEscape(d*d, -d, 2f) + FaixaDaNevoa(900f, d / 120f, false).Fim + MareDaOrla(d / 5f, d / 120f);
}
long alocados = GC.GetAllocatedBytesForCurrentThread() - antes;
Check(alocados == 0 && acumulado > 0f, "pesos ópticos sem alocação gerenciada");
Console.WriteLine($"Óptica costeira: 60000 amostras de óptica, névoa e maré; {alocados} B alocados.");
// Chuva e reserva cosméticas não compartilham o tempo de secagem.
float SimularFilme(int fps, int segundosMolhados, int segundosSecos)
{
    float filme = 0f;
    for (int quadro = 0; quadro < (segundosMolhados + segundosSecos) * fps; quadro++)
        filme = AguaNaSuperficie(filme, quadro < segundosMolhados * fps ? 1f : 0f, 1f / fps, false);
    return filme;
}
float referencia = SimularFilme(60, 2, 5);
foreach (int fps in new[] { 15, 30, 60, 90, 120, 240 })
{
    Check(MathF.Abs(SimularFilme(fps, 2, 5) - referencia) < .00003f, "reserva independente do FPS");
    Check(SimularFilme(fps, 2, 10) < referencia && referencia > .27f, "secagem gradual depois da chuva");
    float cortina = 1f;
    for (int q = 0; q < 3 * fps; q++)
        cortina = ChuvaNaCortina(cortina, 0f, 1f / fps, false);
    Check(cortina < .015f && SimularFilme(fps, 2, 3) > .44f, "parou de chover sem apagar as poças");
}
Check(AguaNaSuperficie(.8f, 0f, 0f, false) == .8f, "pausa não seca o piso");
Check(AguaNaSuperficie(.78f, 0f, 120f, false) == AguaNaSuperficie(.78f, 0f, .2f, false),
    "limitar delta de retomada");
Check(AguaNaSuperficie(.8f, 0f, 0f, true) == 0f &&
    AguaNaSuperficie(0f, .75f, 0f, true) == .75f, "não carregar umidade de outra partida");
Check(AguaNaSuperficie(float.NaN, float.PositiveInfinity, float.NaN, false) == 0f,
    "valores inválidos não chegam ao shader");
for (int q = 0; q <= 13000; ++q)
{
    float raio = q * .01f;
    float u = ChuvaNaRua(.12f, .9f, 58f + raio, 56f);
    float v = ChuvaNaRua(.12f, .9f, 58f, 56f - raio);
    Check(MathF.Abs(u - v) < .000003f && u is >= .12f and <= .9f, "câmeras compartilham a frente no espaço");
    if (raio <= 38) Check(u == .9f, "núcleo molhado");
    if (raio >= 130) Check(u == .12f, "fora da frente, só clima global");
}
Check(FrentePerto(219.99f, 56f, 32f) && !FrentePerto(220f, 56f, 32f),
    "sem simular respingos fora do alcance do observador");
// Dia 18: nuvens, cirros e cor do sol seguem a fase já sincronizada.
(float BaixaX, float BaixaZ, float AltaX, float AltaZ) Deriva(float hora)
{
    float fase = (hora - 6f) * (MathF.PI / 12f);
    return DerivaDoCeu(MathF.Sin(fase), MathF.Cos(fase));
}
for (int f = 0; f <= 14400; f++)
{
    float h = f / 600f;
    var a = Deriva(h);
    var b = Deriva(h + 1f / 600f);
    Check(MathF.Abs(a.BaixaX) <= 2.05f && MathF.Abs(a.BaixaZ) <= 1f &&
        MathF.Abs(a.AltaX) <= .81f && MathF.Abs(a.AltaZ) <= .77f, "deriva limitada no hemisfério");
    Check(MathF.Abs(a.BaixaX - b.BaixaX) < .0011f && MathF.Abs(a.BaixaZ - b.BaixaZ) < .0005f &&
        MathF.Abs(a.AltaX - b.AltaX) < .0004f && MathF.Abs(a.AltaZ - b.AltaZ) < .0005f, "sem pulo de uma fase à próxima");
    var outroCiclo = Deriva(h + 24f);
    Check(MathF.Abs(a.BaixaX - outroCiclo.BaixaX) < .00001f &&
        MathF.Abs(a.AltaZ - outroCiclo.AltaZ) < .00001f, "mesmo céu ao repetir a hora");
}
var antesDaVirada = Deriva(23.999f);
var meiaNoite = Deriva(0f);
Check(MathF.Abs(antesDaVirada.BaixaX - meiaNoite.BaixaX) < .001f &&
    MathF.Abs(antesDaVirada.AltaZ - meiaNoite.AltaZ) < .001f, "virada de meia-noite contínua");
var aurora = HorasDouradas(.08f, -.8f, 0f);
var poente = HorasDouradas(.08f, .8f, 0f);
Check(aurora.Aurora > .9f && aurora.Poente == 0f && poente.Poente == aurora.Aurora &&
    poente.Aurora == 0f, "cores distintas em lados opostos");
Check(HorasDouradas(-1f, 0f, 0f) == default && HorasDouradas(1f, 0f, 0f) == default &&
    HorasDouradas(float.NaN, -.8f, 0f) == default, "sem aurora indevida à meia-noite ou ao meio-dia");
for (int h = -100; h <= 100; h++)
for (int c = 0; c <= 100; c++)
{
    float altura = h * .01f, nuvens = c * .01f;
    var a = HorasDouradas(altura, -.7f, nuvens);
    var b = HorasDouradas(altura, .7f, nuvens);
    Check(a.Aurora == b.Poente && a.Aurora is >= 0f and <= 1f &&
        a.Aurora >= HorasDouradas(altura, -.7f, nuvens + .01f).Aurora, "frente densa reduz a cor dourada");
}
Console.WriteLine($"{testes} verificações do perfil óptico. Renderização no Unity não foi exercitada.");
static bool amostra(int n) => n is 1 or 2 or 4 or 8 or 12;

var sampler = CostaLivre.HarborBlockout.VerificarSampler();
Console.WriteLine($"Sampler da pista: {sampler.Verificacoes} verificações equivalentes; {sampler.Leituras} leituras de RAM no total.");
