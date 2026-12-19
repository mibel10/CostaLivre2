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
Exigir(!bloqueador.Cobre(alto), "não esconder telhado que aparece");
Exigir(!bloqueador.Cobre(parede), "não esconder o próprio bloqueador");
Exigir(!new Corte.Oclusor(new Vector3(0, 2, 0), parede).Cobre(fundo.Caixa), "olho dentro do sólido não oclui");
Exigir(new Corte.Oclusor(new Vector3(-10, 2, 0), parede).Cobre(
    new Bounds(new Vector3(12, 2, 0), Vector3.one)), "face no eixo X");
Exigir(new Corte.Oclusor(new Vector3(0, 14, 0), parede).Cobre(
    new Bounds(new Vector3(0, -6, 0), Vector3.one)), "face no eixo Y");
Exigir(new Corte.Oclusor(new Vector3(0, 2, 10), parede).Cobre(
    new Bounds(new Vector3(0, 2, -12), Vector3.one)), "face traseira");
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
    if (!new Corte.Oclusor(camera, parede).Cobre(alvo)) continue;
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

Streaming.Verificar(Exigir);
Console.WriteLine($"Quadras: {checks} verificações; {bytes} bytes em 1000 passagens estáveis (.NET, sem renderização).");

sealed class Peca
{
    internal Bounds Caixa;
    internal Corte.Quadra Quadra;
    internal bool Oculta;
}
