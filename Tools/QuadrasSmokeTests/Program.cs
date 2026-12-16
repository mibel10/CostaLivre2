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
