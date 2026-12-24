using System;
using UnityEngine;
using Corte = CostaLivre.CostaCorteDeQuadras<Peca>;

int checks = 0, mudancas = 0;
void Exigir(bool valor, string motivo)
{
    if (!valor) throw new InvalidOperationException(motivo);
    checks++;
}

Plane[] Vista(float xMin, float xMax, float zMin = -10f, float zMax = 10f) => new Plane[] {
    new(Vector3.right, -xMin), new(Vector3.left, xMax),
    new(Vector3.up, 10f), new(Vector3.down, 10f),
    new(Vector3.forward, -zMin), new(Vector3.back, zMax)
};
var corte = new Corte((p, oculta) => { p.Oculta = oculta; mudancas++; });
Peca Nova(float x, float z = 0f, float largura = 2f)
{
    var p = new Peca { Caixa = new Bounds(new Vector3(x, 0f, z), new Vector3(largura, 2f, 2f)) };
    p.Quadra = corte.Incluir(p, p.Caixa);
    return p;
}

Exigir(Corte.Limiar(0f, 20f, true) == 0f, "não inserir LOD de descarte em silhuetas");
Exigir(Corte.Limiar(.075f, .2f, true) < .01f, "retém adesivos pequenos de perto");
Exigir(Corte.Limiar(.064f, 4f, false) == .064f, "lote comum preserva limiar");
Exigir(Corte.Limiar(.064f, 24f, true) > Corte.Limiar(.064f, 24f, false), "lote longo no perfil leve");
Exigir(Corte.Limiar(.064f, float.NaN, false) == .064f, "sem tamanho válido");
Exigir(Nova(float.NaN).Quadra == null && corte.Total == 0, "não ocultar caixa inválida");

var perto = Nova(5f);
var borda = Nova(60f);
var outroSetor = Nova(-400f);
var longe = Vista(1000f, 1100f);
corte.Atualizar(longe);
Exigir(mudancas == 0, "população pequena usa culling nativo");
while (corte.Total < Corte.Minimo) Nova(-400f - corte.Total * 24f);
var limite = Vista(0f, 53f);
corte.Atualizar(limite);
Exigir(!perto.Oculta && !borda.Oculta && outroSetor.Oculta, "limite tangente à margem de retenção");
Exigir(corte.TestesDeQuadra == 2, "rejeitar setores inteiros antes das quadras");
int anterior = mudancas;
corte.Atualizar(limite);
Exigir(mudancas == anterior, "sem escritas duplicadas no renderer");
corte.Atualizar(Vista(0f, 52f));
Exigir(borda.Oculta, "saiu da margem");
corte.Atualizar(Vista(0f, 55f));
Exigir(borda.Oculta, "histerese");
corte.Atualizar(Vista(0f, 56f));
Exigir(!borda.Oculta, "retorna antes de entrar no campo");
var b = Vista(-410f, -390f);
corte.Atualizar(limite, b);
Exigir(!outroSetor.Oculta && !perto.Oculta, "união das duas câmeras");
corte.Atualizar(limite, new Plane[6]);
Exigir(corte.Ocultos == 0 && !outroSetor.Oculta, "segunda câmera inválida não corta");
corte.Atualizar(longe);
var ampla = Nova(-110f, 0f, 232f);
corte.Atualizar(limite);
Exigir(!ampla.Oculta, "lote atravessa fronteira do setor");
corte.Retirar(outroSetor, outroSetor.Quadra);
Exigir(!outroSetor.Oculta && corte.Total == Corte.Minimo, "retorno limpo ao pool");
corte.Limpar();
corte.Retirar(perto, perto.Quadra);
Exigir(corte.Total == 0 && corte.Ocultos == 0 && !borda.Oculta, "referências do índice descartado");

// Prova de cobertura real: o objeto e o bloqueador estão dentro
// do frustum. Repetir sem mexer nos planos também invalida o cache.
var parede = new Bounds(new Vector3(0, 2, 0), new Vector3(8, 4, 3));
var olho = new Vector3(0, 2, -10);
var bloqueador = new Corte.Oclusor(olho, parede);
var vistaAmpla = Vista(-50, 50, -50, 50);
var edif = new[] { bloqueador };
var indice = new Corte((p, oculta) => p.Oculta = oculta);
var fundo = new Peca { Caixa = new Bounds(new Vector3(0, 2, 12), new Vector3(2, 2, 2)) };
fundo.Quadra = indice.Incluir(fundo, fundo.Caixa);
for (int i = 0; i < 50; i++)
    indice.Incluir(new Peca(), new Bounds(new Vector3(200 + i * 25, 2, 0), Vector3.one));
indice.Atualizar(vistaAmpla, null, edif);
Exigir(fundo.Oculta, "sólido oclui lote dentro do campo de visão");
indice.Atualizar(vistaAmpla, vistaAmpla, edif);
Exigir(!fundo.Oculta, "P2 vê o que P1 não vê");
indice.Atualizar(vistaAmpla, vistaAmpla, edif, edif);
Exigir(fundo.Oculta, "duas vistas precisam provar cobertura");
indice.Atualizar(vistaAmpla);
Exigir(!fundo.Oculta, "um bloqueador que saiu não deixa o lote oculto");
indice.Atualizar(vistaAmpla, null, edif);
Exigir(fundo.Oculta, "reativa a oclusão");
edif[0] = new Corte.Oclusor(new Vector3(18, 2, -10), parede);
indice.Atualizar(vistaAmpla, null, edif);
Exigir(!fundo.Oculta, "olho deslocado revela mesmo com os planos de teste estáveis");
var alto = new Bounds(new Vector3(0, 8, 11), Vector3.one);
Exigir(!bloqueador.Cobre(alto.min, alto.max), "não esconder telhado que aparece");
Exigir(!bloqueador.Cobre(parede.min, parede.max), "não esconder o próprio bloqueador");
Exigir(!new Corte.Oclusor(new Vector3(0, 2, 0), parede).Cobre(fundo.Caixa.min, fundo.Caixa.max), "olho dentro do sólido não oclui");
var caixaX = new Bounds(new Vector3(12, 2, 0), Vector3.one);
Exigir(new Corte.Oclusor(new Vector3(-10, 2, 0), parede).Cobre(
    caixaX.min, caixaX.max), "face no eixo X");
var caixaY = new Bounds(new Vector3(0, -6, 0), Vector3.one);
Exigir(new Corte.Oclusor(new Vector3(0, 14, 0), parede).Cobre(
    caixaY.min, caixaY.max), "face no eixo Y");
var caixaZ = new Bounds(new Vector3(0, 2, -12), Vector3.one);
Exigir(new Corte.Oclusor(new Vector3(0, 2, 10), parede).Cobre(
    caixaZ.min, caixaZ.max), "face traseira");
bool Cruza(Vector3 inicio, Vector3 fim, Bounds b)
{
    double entrada = 0, saida = 1;
    Vector3 minimo = b.min, maximo = b.max;
    for (int eixo = 0; eixo < 3; eixo++)
    {
        double origem = inicio[eixo], rumo = (double)fim[eixo] - inicio[eixo];
        if (Math.Abs(rumo) < 1e-10)
        {
            if (origem < minimo[eixo] || origem > maximo[eixo]) return false;
            continue;
        }
        double a = (minimo[eixo] - origem) / rumo, z = (maximo[eixo] - origem) / rumo;
        if (a > z) (a, z) = (z, a);
        entrada = Math.Max(entrada, a); saida = Math.Min(saida, z);
        if (entrada >= saida) return false;
    }
    return entrada > 0 && saida < 1;
}
var sorteio = new System.Random(242024);
int provasOclusao = 0;
for (int i = 0; i < 5000; i++)
{
    float R(float min, float max) => min + (float)sorteio.NextDouble() * (max - min);
    var camera = new Vector3(R(-12, 12), R(-3, 10), -R(6, 28));
    var alvo = new Bounds(new Vector3(R(-20, 20), R(-3, 10), R(6, 42)),
        new Vector3(R(.2f, 5), R(.2f, 5), R(.2f, 5)));
    if (!new Corte.Oclusor(camera, parede).Cobre(alvo.min, alvo.max)) continue;
    provasOclusao++;
    for (int x = 0; x <= 2; x++)
        for (int y = 0; y <= 2; y++)
            for (int z = 0; z <= 2; z++)
                Exigir(Cruza(camera, alvo.min + Vector3.Scale(alvo.size, new Vector3(.5f*x, .5f*y, .5f*z)), parede),
                    "oclusão conservadora contra prova independente por interseção de segmento");
}
Exigir(provasOclusao > 300, "amostra cobre casos ocluídos, não só caminhos de fallback");
Console.WriteLine($"Oclusão: {provasOclusao}/5.000 caixas comprovadas; {provasOclusao*27} raios independentes.");

var rng = new System.Random(11718);
var pecas = new Peca[480];
for (int i = 0; i < pecas.Length; i++)
    pecas[i] = Nova(rng.Next(-300, 300), rng.Next(-300, 300), rng.Next(1, 85));
for (int passo = 0; passo < 360; passo++)
{
    int x = rng.Next(-370, 370), z = rng.Next(-370, 370);
    var a = new Bounds(new Vector3(x, 0f, z), new Vector3(80f, 20f, 70f));
    var c = new Bounds(new Vector3(-x, 0f, -z), a.size);
    corte.Atualizar(Vista(x - 40, x + 40, z - 35, z + 35), Vista(-x - 40, -x + 40, -z - 35, -z + 35));
    int ocultos = 0;
    foreach (var p in pecas)
    {
        Exigir(!p.Oculta || !(p.Caixa.Intersects(a) || p.Caixa.Intersects(c)), "corte falso após salto de câmera");
        if (p.Oculta) ocultos++;
    }
    Exigir(corte.Ocultos == ocultos, "contagem após saltos");
}

for (int i = 0; i < 20; i++) corte.Atualizar(limite, b);
long inicio = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 1000; i++) corte.Atualizar(limite, b);
long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(bytes == 0, "alocação recorrente no cálculo de quadras estáveis");

// Mesmo índice e visibilidade, lado a lado com a prova anterior por
// todos os planos. Usa caixas de até 3,8 células, rota, saltos e 2 vistas.
var atual = new Corte((p, oculto) => p.Oculta = oculto);
var previo = new Corte((p, oculto) => p.Oculta = oculto) { SemMascaraParaBanco = true };
var novaSerie = new Peca[960];
var antigaSerie = new Peca[novaSerie.Length];
for (int i = 0; i < novaSerie.Length; i++)
{
    Vector3 centro = new(rng.Next(-360, 360), rng.Next(-12, 42), rng.Next(-550, 1450));
    var dim = new Vector3(rng.Next(1, 91), rng.Next(1, 18), rng.Next(1, 64));
    var caixa = new Bounds(centro, dim);
    novaSerie[i] = new Peca { Caixa = caixa };
    antigaSerie[i] = new Peca { Caixa = caixa };
    novaSerie[i].Quadra = atual.Incluir(novaSerie[i], caixa);
    antigaSerie[i].Quadra = previo.Incluir(antigaSerie[i], caixa);
}
Plane[] VistaObliqua(float x, float z, float giro)
{
    var frente = new Vector3(MathF.Sin(giro), 0, MathF.Cos(giro));
    var lado = new Vector3(frente.z, 0, -frente.x);
    var olho = new Vector3(x, 8, z);
    Plane P(Vector3 n, Vector3 origem) => new(n, -Vector3.Dot(n, origem));
    return new Plane[] {
        P(lado * .8f + frente * .6f, olho), P(-lado * .8f + frente * .6f, olho),
        P(Vector3.up * .8f + frente * .6f, olho), P(Vector3.down * .8f + frente * .6f, olho),
        P(frente, olho + frente * .4f), P(-frente, olho + frente * 243f)
    };
}
long antesSolo = 0, depoisSolo = 0, antesP2 = 0, depoisP2 = 0;
for (int i = 0; i < 720; i++)
{
    bool dupla = i % 3 == 1;
    float x = i % 20 == 0 ? rng.Next(-340, 340) : -200f + i * .55f;
    float z = i % 20 == 0 ? rng.Next(-580, 1480) : -445f + i * 2.3f;
    var vistaA = i % 2 == 0 ? Vista(x - 130, x + 130, z - 95, z + 200) : VistaObliqua(x, z, i * .035f);
    var vistaB = dupla ? VistaObliqua(-x, z + 75, -i * .032f) : null;
    Corte.Oclusor[] barreiras = i % 4 != 0 ? Array.Empty<Corte.Oclusor>() :
        new[] { new Corte.Oclusor(new Vector3(x, 3f, z),
            new Bounds(new Vector3(x + 7f, 4f, z + 22f), new Vector3(28f, 13f, 7f))) };
    atual.Atualizar(vistaA, vistaB, barreiras);
    previo.Atualizar(vistaA, vistaB, barreiras);
    if (dupla) { antesP2 += previo.TestesDePlano; depoisP2 += atual.TestesDePlano; }
    else { antesSolo += previo.TestesDePlano; depoisSolo += atual.TestesDePlano; }
    Exigir(atual.Ocultos == previo.Ocultos, "quantidade idêntica à prova sem máscara");
    for (int j = 0; j < novaSerie.Length; j++)
        Exigir(novaSerie[j].Oculta == antigaSerie[j].Oculta, "visibilidade idêntica à prova sem máscara");
}
Exigir(depoisSolo < antesSolo && depoisP2 < antesP2, "menos planos examinados solo e em dupla");
Console.WriteLine($"Planos provados: solo {antesSolo} → {depoisSolo}; dupla {antesP2} → {depoisP2}. Sem alterar a visibilidade.");
Streaming.Verificar(Exigir);
Console.WriteLine($"Quadras: {checks} verificações; {bytes} bytes em 1000 passagens estáveis (.NET, sem renderização).");

sealed class Peca
{
    internal Bounds Caixa;
    internal Corte.Quadra Quadra;
    internal bool Oculta;
}
