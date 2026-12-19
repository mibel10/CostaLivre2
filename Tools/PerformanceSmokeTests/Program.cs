using System;
using System.Diagnostics;
using System.Linq;
using System.Text;
using CostaLivre;

int total = 0;
Chuva.Testar(Check);
AderenciaDoCais.Testar(Check);
FilaExterior.Testar(Check);
Trajeto.Testar(Check);
RoteiroAndroid.Testar(Check);
PressaoMobile.Testar(Check);
PressaoDesktop.Testar(Check);
TimingAndroid.Testar(Check);
SerieAndroid.Testar(Check);
MemoriaDoProcesso.Testar(Check);
MemoriaDia25.Testar(Check);
ControleAdaptativo.Testar(Check);
SessaoLonga.Testar(Check);
void Check(bool valor)
{
    if (!valor) throw new InvalidOperationException($"Falha no teste {total + 1}");
    total++;
}
// Isole a frente circular abaixo do limiar de alagamento (0,55).
// Com alagamento ativo, o cais perde aderência adicional e não é radial.
const float pancadaSemAlagar = .54f;
foreach (float baseDaPista in new[] { 0f, .3f, .5f, .55f })
{
    float aderenciaAnterior = 0f;
    for (int raio = 0; raio <= 160; ++raio)
    {
        float grip = CostaClimaVisual.Aderencia(baseDaPista, pancadaSemAlagar, 58f + raio, 56f);
        Check(grip >= aderenciaAnterior && grip >= .6399f && grip <= 1f);
        Check(grip == CostaClimaVisual.Aderencia(baseDaPista, pancadaSemAlagar, 58f, 56f - raio));
        if (raio >= 130) Check(grip == CostaClimaVisual.Aderencia(baseDaPista, 0f, 0f, 0f));
        if (raio <= 38) Check(grip == CostaClimaVisual.Aderencia(baseDaPista, pancadaSemAlagar, 58f, 56f));
        aderenciaAnterior = grip;
    }
}
// Compare dois pontos equidistantes e igualmente molhados, só um no cais.
float ruaMolhada = CostaClimaVisual.Aderencia(1f, .88f, 16f, 56f);
float caisAlagado = CostaClimaVisual.Aderencia(1f, .88f, 100f, 56f);
Check(Math.Abs(ruaMolhada - .64f) < .00001f);
Check(Math.Abs(ruaMolhada - caisAlagado - .14f) < .00001f);
Check(CostaClimaVisual.Aderencia(.8f, float.NaN, 58,56) == CostaClimaVisual.Aderencia(.8f,0,58,56));
// Chuva local: sinal da vegetação, teto de partículas e queda de orçamento.
// A frente desloca a origem da cortina em 0,6 s, sem alterar aderência ou relógio.
foreach (bool movel in new[]{true,false})
for (int perfil = 0; perfil <= 4; ++perfil)
foreach (float chuva in new[] { float.NaN, -.2f, .015f, .016f, .49f, 1f, 1.7f })
foreach (float vento in new[] { float.NaN, -1f, -.35f, .17f, .84f, 1f })
{
    int anteriorNivel = 48, anteriorMaximo = movel ? 320 : 520;
    for (int pressao = 0; pressao <= 6; ++pressao)
    {
        var gotas = CostaClimaVisual.Cortina(chuva, vento, movel, perfil, pressao);
        Check(gotas.Nivel <= anteriorNivel && gotas.Nivel >= 0 && gotas.Maximo <= anteriorMaximo && gotas.Maximo > 0);
        Check((chuva > .015f) == (gotas.Nivel > 0));
        Check(!gotas.Colisao || pressao == 0 && perfil >= (movel ? 4 : 3));
        Check(gotas.Rajada >= 0 && gotas.Rajada <= CostaClimaVisual.Unidade(chuva));
        Check(gotas.X is >= 2.4f and <= 7.4f && gotas.Z is >= .54f and <= 2.62f);
        Check(gotas.PorSegundo <= (perfil < 2 ? 160 : perfil < 3 ? 300 : 520));
        anteriorNivel = gotas.Nivel;
        anteriorMaximo = gotas.Maximo;
    }
}
// O vento cruza o zero, corre entre bairros e teleporta. Nenhum pivô
// próximo pode ficar fora da fila ou conservar o gesto após a saída.
{
    var vento = new CostaRondaDoVento();
    var folhas = new System.Collections.Generic.List<(float X, float Z)>();
    for (int x = -32; x <= 32; ++x)
    for (int z = -32; z <= 32; ++z)
    {
        folhas.Add((x*5,z*5));
        vento.Inserir(x*5,z*5);
    }
    var anterior = new System.Collections.Generic.HashSet<int>();
    var atual = new System.Collections.Generic.HashSet<int>();
    for (int k = 0; k < 97; ++k)
    {
        float x = (k-48)*3, z = (k%17-8)*.67f;
        vento.Atualizar(x,z);
        atual.Clear();
        for (int i=0; i<vento.Candidatos; ++i)
            Check(atual.Add(vento.Proximo()));
        for (int i=0; i<vento.Saidas; ++i)
        {
            int saiu = vento.IndiceQueSaiu(i);
            Check(!atual.Contains(saiu) && anterior.Remove(saiu));
        }
        Check(anterior.IsSubsetOf(atual) && vento.Candidatos < 420);
        bool cobertura = true;
        for (int i=0; i<folhas.Count; ++i)
        {
            var folha = folhas[i];
            float dx = folha.X-x, dz = folha.Z-z;
            if (dx*dx+dz*dz < 48*48 && !atual.Contains(i)) cobertura=false;
        }
        Check(cobertura);
        (anterior, atual) = (atual, anterior);
    }
    vento.Atualizar(-1000,1000);
    Check(vento.Saidas == anterior.Count && vento.Candidatos == 0);
    vento.Inserir(-1000,1000);
    vento.Atualizar(-1000,1000);
    Check(vento.Candidatos == 1 && vento.Proximo() == folhas.Count);
    // P2 distante entra sem expulsar os pivôs do P1; ao sair,
    // o setor do segundo volta ao repouso e os pontos compartilhados não duplicam.
    vento.Atualizar(0, 0, -1000, 1000);
    atual.Clear();
    for (int i = 0; i < vento.Candidatos; ++i) Check(atual.Add(vento.Proximo()));
    Check(atual.Contains(folhas.Count));
    Check(atual.Contains(folhas.FindIndex(f => f.X == 0 && f.Z == 0)));
    vento.Atualizar(0, 0, 3, 0);
    atual.Clear();
    for (int i = 0; i < vento.Candidatos; ++i) Check(atual.Add(vento.Proximo()));
    Check(!atual.Contains(folhas.Count) && vento.Saidas == 1 && vento.IndiceQueSaiu(0) == folhas.Count);
    vento.Atualizar(0, 0);
    long AlocacaoVento()
    {
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i=0; i<1000; ++i)
        {
            vento.Atualizar((i % 35) * 8f - 136f, 0);
            for (int n=0; n<Math.Min(144, vento.Candidatos); ++n) vento.Proximo();
        }
        return GC.GetAllocatedBytesForCurrentThread() - antes;
    }
    AlocacaoVento();
    long quente = AlocacaoVento();
    Console.WriteLine($"Vento: 1000 mudanças de setor / {folhas.Count} pivôs, alocação estável {quente} B.");
    Check(quente == 0);
}
// Compare com busca exaustiva, inclusive nas bordas dos bairros e em empates.
{
    var rede = new CostaIndiceDePostes();
    var todos = new System.Collections.Generic.List<(int Id, float X, float Y, float Z, int G)>();
    var brilho = new[] { 1f, .7f, .25f, 0f };
    var amostras = new CostaIndiceDePostes.Amostra[11];
    for (int x = -24; x <= 24; ++x)
    for (int z = -24; z <= 24; ++z)
    {
        int grupo = (x + z) & 3;
        int id = rede.Inserir(x*11, 4, z*11, grupo);
        todos.Add((id, x*11, 4, z*11, grupo));
    }
    int central = todos.Count / 2;
    for (int passo = 0; passo <= 96; passo++)
    {
        bool desligado = (passo & 1) == 0;
        Check(rede.Alimentar(central, !desligado));
        Check(!rede.Alimentar(central, !desligado));
        float x = (passo-48)*5.5f, z = passo%3 == 0 ? 0 : (passo-48)*1.375f;
        int limite = 1+passo%11;
        int n = rede.Selecionar(x,4,z,brilho,limite,amostras);
        var referencia = todos.Where(p => brilho[p.G] > 0 && !(desligado && p.Id == central))
            .Select(p => (p.Id, Distancia:(x-p.X)*(x-p.X)+(z-p.Z)*(z-p.Z)))
            .Where(p => p.Distancia <= 66*66).OrderBy(p => p.Distancia).ThenBy(p => p.Id).Take(limite).ToArray();
        Check(n == referencia.Length && rede.Consultados <= 18*18);
        for (int i = 0; i < n; i++)
            Check(referencia[i].Id == amostras[i].Id && referencia[i].Distancia == amostras[i].Distancia2);
    }
    Check(rede.Selecionar(float.NaN,0,0,brilho,10,amostras) == 0);
    Check(rede.Selecionar(0,4,0,brilho,11,amostras) == 11 && amostras[0].Id != central);
    Check(rede.Alimentar(central, true));
    Check(rede.Selecionar(0,4,0,brilho,11,amostras) == 11 && amostras[0].Id == central);
    var lado1 = new CostaIndiceDePostes.Amostra[10];
    var lado2 = new CostaIndiceDePostes.Amostra[10];
    int n1 = rede.Selecionar(-220,4,0,brilho,10,lado1), n2 = rede.Selecionar(220,4,0,brilho,10,lado2);
    for (int teto = 2; teto <= 10; ++teto)
    {
        int n = CostaIndiceDePostes.UnirVistas(lado1, n1, lado2, n2, teto, amostras);
        Check(n == teto && amostras[0].Id == lado1[0].Id && amostras[1].Id == lado2[0].Id);
    }
    n1 = rede.Selecionar(0,4,0,brilho,10,lado1);
    int compartilhados = CostaIndiceDePostes.UnirVistas(lado1, n1, lado1, n1, 10, amostras);
    Check(compartilhados == 10 && amostras.Take(10).Select(p => p.Id).Distinct().Count() == 10);
    long MedirPostes()
    {
        long antes = GC.GetAllocatedBytesForCurrentThread();
        for (int i=0; i<10000; i++) rede.Selecionar(i%66, 4, 0, brilho, 6, amostras);
        return GC.GetAllocatedBytesForCurrentThread() - antes;
    }
    long frio = MedirPostes();
    long quente1 = MedirPostes(), quente2 = MedirPostes();
    Console.WriteLine($"Postes: 3 x 10000 buscas / {todos.Count} pontos, alocação inicial {frio} B, estável {quente1} e {quente2} B.");
    Check(quente1 == 0 && quente2 == 0);
}
for (int velocidade = 1; velocidade <= 64; velocidade++)
{
    float frente = CostaOrcamentoExterior.Prioridade(96f, 0f, velocidade, 0f);
    float atras = CostaOrcamentoExterior.Prioridade(-96f, 0f, velocidade, 0f);
    float parada = CostaOrcamentoExterior.Prioridade(96f, 0f, 0f, 0f);
    Check(frente < atras && atras == parada);
    Check(CostaOrcamentoExterior.Prioridade(5f, 0f, velocidade, 0f) < frente);
    Check(CostaOrcamentoExterior.Prioridade(0f, -96f, 0f, -velocidade) == frente);
}
Check(CostaClimaVisual.Hora(float.NaN, 21f) == 21f &&
    CostaClimaVisual.Hora(float.PositiveInfinity, float.NaN) == 12f &&
    CostaClimaVisual.Hora(-.25f, 0f) == 23.75f && CostaClimaVisual.Hora(48f, 18f) == 0f);
Check(CostaClimaVisual.PodeAdaptar(4, 4, true, true, 5, 4, .017f));
Check(!CostaClimaVisual.PodeAdaptar(4, 4, true, true, 5, 4, .8f));
Check(!CostaClimaVisual.PodeAdaptar(4, 4, true, false, 5, 4, .01f));
Check(!CostaClimaVisual.PodeAdaptar(4, 3, true, true, 5, 4, .01f));
Check(!CostaClimaVisual.PodeAdaptar(4, 4, true, true, 7, 4, .01f));
foreach (float n in new[] { float.NaN, float.NegativeInfinity, -.1f, 0f, .5f, .8f, 1f, 2f })
foreach (float c in new[] { 0f, .25f, .75f, 1f, float.PositiveInfinity })
foreach (float r in new[] { -.1f, .1f, .7f, 1f, float.NaN })
{
    Check(CostaClimaVisual.Reflexo(n,r,c) is >= .75f and <= 1.051f);
    Check(CostaClimaVisual.HaloUrbano(n,c,r,0f) is >= 0f and <= .521f);
    Check(CostaClimaVisual.HaloUrbano(n,c,r,1f) == 0f);
}
int terminou = 0;
System.Collections.Generic.IEnumerator<object> Texturas(bool falhar)
{
    try
    {
        yield return "recurso";
        if (falhar) throw new InvalidOperationException("textura");
    }
    finally { terminou++; }
}
System.Collections.Generic.IEnumerator<float> Mundo(bool falhar)
{
    try
    {
        yield return .4f;
        if (falhar) throw new InvalidOperationException("montagem");
        yield return float.NaN;
        yield return .3f;
        yield return 1f;
    }
    finally { terminou++; }
}
for (int falha = 0; falha < 4; falha++)
{
    terminou = 0;
    using var carga = new CostaPreparacaoDaCidade(Texturas(falha == 1), Mundo(falha == 2));
    Check(carga.Avancar(out var recurso) && (string)recurso == "recurso" && carga.Fracao == 0f);
    if (falha == 3) carga.Dispose();
    float anterior = 0f;
    while (carga.Avancar(out var espera))
    {
        Check(espera == null && carga.Fracao >= anterior && carga.Fracao <= 1f);
        anterior = carga.Fracao;
    }
    Check(carga.Falha?.Message == (falha == 1 ? "textura" : falha == 2 ? "montagem" : null));
    Check(!carga.Avancar(out _) && (falha != 0 || carga.Fracao == 1f));
    carga.Dispose();
    Check(terminou == (falha is 1 or 3 ? 1 : 2));
}
float[] quadros = Enumerable.Repeat(16f, 998).Concat(new[] { 80f, 40f }).ToArray();
var m = CostaAmostraDesempenho.Resumir(quadros, quadros.Length);
Check(Math.Abs(m.Media - 16.088) < .000001);
Check(m.P95 == 16 && m.P99 == 16 && m.Pior01 == 12.5);
Check(Math.Abs(m.Pior1 - 10000d / 248) < .000001);
Check(CostaAmostraDesempenho.Resumir(new[] { 16f }, 1).Pior1 == 0);
Check(CostaAmostraDesempenho.Resumir(new[] { float.NaN }, 1).Media == 0);
Check(CostaAmostraDesempenho.Resumir(quadros, quadros.Length + 1).Media == 0);
foreach (var (pedido, hz, cadenciaEsperada) in new (int, double, int)[] {
    (60, 90, 45), (90, 120, 60), (45, 90, 45), (45, 60, 30), (45, 120, 40),
    (60, 120, 60), (60, 60000d / 1001d, 60), (60, 144, 48),
    (120, 60, 60), (60, 0, 60), (45, double.NaN, 45), (-1, 120, 30)
})
    Check(CostaCadenciaMobile.Efetiva(pedido, hz) == cadenciaEsperada);
var termico = new CostaControleTermico();
Check(!termico.Amostrar(-1) && !termico.Amostrar(7) && !termico.Amostrar(1));
Check(termico.Amostrar(4) && termico.Nivel == 3);
for (int i = 0; i < 3; i++) Check(!termico.Amostrar(0) && termico.Nivel == 3);
Check(!termico.Amostrar(4));
for (int i = 0; i < 3; i++) Check(!termico.Amostrar(0));
Check(termico.Amostrar(0) && termico.Nivel == 2);
for (int i = 0; i < 3; i++) Check(!termico.Amostrar(0));
Check(termico.Amostrar(0) && termico.Nivel == 1);
Check(termico.Amostrar(3) && termico.Nivel == 2);
termico.Reset();
Check(termico.Nivel == 0);
foreach (bool leve in new[] { false, true })
{
    for (int nivel = 1; nivel <= 4; nivel++)
    {
        Check(CostaOrcamentoExterior.Limite(leve, nivel, false) < CostaOrcamentoExterior.Limite(leve, nivel - 1, false));
        Check(CostaOrcamentoExterior.Limite(leve, nivel, true) < CostaOrcamentoExterior.Limite(leve, nivel, false));
    }
}
using var envio = new CostaWire();
using var leitura = new CostaWire();
string mundo = "{\"bairro\":\"Praça da Orla\",\"amostra\":\"" + new string('x', 9000) + "\"}";
string pessoal = "{\"nome\":\"João\"}";
string esperado = mundo[..^1] + "," + pessoal[1..];
byte[] compartilhado = new byte[Encoding.UTF8.GetMaxByteCount(mundo.Length)];
int tamanho = Encoding.UTF8.GetBytes(mundo, 0, mundo.Length, compartilhado, 0);
envio.SendState(compartilhado, tamanho, pessoal);
Array.Fill(compartilhado, (byte)0); // O frame enfileirado não depende do buffer do tick.
Check(envio.TakeOutgoing(out var frame) && leitura.ReceiveDatagram(frame, frame.Length));
Check(leitura.Receive(out string texto, out int bytes) && texto == esperado && bytes == Encoding.UTF8.GetByteCount(esperado) + 4);

const int iteracoes = 50000;
for (int i = 0; i < 2; i++) { Medir(false, 2000); Medir(true, 2000); }
Medir(false, iteracoes);
long alocacaoReuso = Medir(true, iteracoes);
// O caminho com buffer reusado não pode voltar a alocar por chamada: após o aquecimento,
// 50 mil iterações ficam em ~0 B (tolerância cobre só o objeto Stopwatch criado na medição).
// Alocar a matriz nova por chamada, como no ramo sem reuso, somaria centenas de MB aqui.
Check(alocacaoReuso <= 1024);
Console.WriteLine($"{total} verificações de desempenho, térmica e enquadramento passaram.");
long Medir(bool reusar, int repeticoes)
{
    byte[] area = reusar ? new byte[Encoding.UTF8.GetMaxByteCount(mundo.Length)] : null;
    long inicio = GC.GetAllocatedBytesForCurrentThread();
    var t = Stopwatch.StartNew();
    int acumulado = 0;
    for (int i = 0; i < repeticoes; i++)
    {
        if (reusar) acumulado += Encoding.UTF8.GetBytes(mundo, 0, mundo.Length, area, 0);
        else acumulado += Encoding.UTF8.GetBytes(mundo).Length;
    }
    t.Stop();
    long delta = GC.GetAllocatedBytesForCurrentThread() - inicio;
    if (repeticoes == iteracoes)
        Console.WriteLine($"UTF-8 isolado {(reusar ? "reuso" : "nova matriz")}: {repeticoes} iterações; {delta} B; {t.Elapsed.TotalMilliseconds:F2} ms; {acumulado} bytes codificados.");
    return delta;
}
namespace UnityEngine
{
    internal static class Debug { internal static void LogWarning(string texto) => Console.Error.WriteLine(texto); }
}
