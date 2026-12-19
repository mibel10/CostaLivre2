using System;
using CostaLivre;
using UnityEngine;
using UnityEngine.Rendering;

int testes = 0;
void Exigir(bool ok, string detalhe)
{
    if (!ok) throw new Exception(detalhe);
    ++testes;
}

var malha = new Mesh();
var tinta = new Material();
var outra = new Material();
CostaKnockdownProp Poste(int id, float x = 10, float z = 10, Material material = null, Mesh modelo = null)
{
    var p = new CostaKnockdownProp();
    p.transform.position = new Vector3(x, 0, z);
    var r = new MeshRenderer { sharedMaterial = material ?? tinta, localToWorldMatrix = new(id, 1) };
    r.filtro.sharedMesh = modelo ?? malha;
    p.Partes.Add(r);
    return p;
}

foreach (bool nulo in new[]{true, false})
{
    SystemInfo.supportsInstancing = nulo;
    SystemInfo.graphicsDeviceType = nulo ? GraphicsDeviceType.Null : GraphicsDeviceType.Hardware;
    var fraco = new CostaLotesDePostes();
    var original = Poste(0);
    fraco.Registrar(original, 0);
    for (int i = 1; i < 10; ++i) fraco.Registrar(Poste(i), i);
    fraco.Finalizar();
    fraco.Desenhar(true);
    Exigir(!fraco.Suportado && fraco.Envios == 0 && !original.Partes[0].forceRenderingOff &&
        !tinta.enableInstancing, "fallback antes de alterar material ou renderer");
}
SystemInfo.supportsInstancing = true;
var lotes = new CostaLotesDePostes();
var postes = new CostaKnockdownProp[6];
for (int i=0; i<6; ++i)
{
    var p = postes[i] = Poste(i);
    // Haste e difusor com materiais distintos e sombras distintas.
    var difusor = Poste(i + 10, material: outra).Partes[0];
    difusor.shadowCastingMode = 0;
    p.Partes.Add(difusor);
    lotes.Registrar(p, i);
}
var outraCelula = Poste(30, -.1f);
var outroModelo = Poste(31, modelo: new Mesh());
var outroPasse = Poste(32);
outroPasse.Partes[0].receiveShadows = false;
lotes.Registrar(outraCelula, 30);
lotes.Registrar(outroModelo, 31);
lotes.Registrar(outroPasse, 32);
for (int i = 0; i < 8; ++i)
{
    var p = Poste(40+i);
    var r = p.Partes[0];
    switch(i)
    {
        case 0: r.bloco = true; break;
        case 1: r.localToWorldMatrix = new(i, -1); break;
        case 2: r.lightmapIndex = 13; break;
        case 3: r.gameObject.activeInHierarchy = false; break;
        case 4: r.forceRenderingOff = true; break;
        case 5: r.enabled = false; break;
        case 6: r.lightProbeUsage = LightProbeUsage.CustomProvided; break;
        case 7: r.probeAnchor = new(); break;
    }
    lotes.Registrar(p, i+40);
}
lotes.Desenhar(true);
Exigir(Graphics.Chamadas == 0, "sem suprimir originais durante montagem");
lotes.Finalizar();
void Quadro(bool ativo = true)
{
    Graphics.Chamadas = 0;
    lotes.Desenhar(ativo);
}
Quadro();
Exigir(Graphics.Chamadas == 2 && lotes.Envios == 2 && lotes.Instancias == 12 &&
    Graphics.Envios[0].Soma == 15 && Graphics.Envios[1].Soma == 75, "partição por tinta e célula");
var primeiro = Graphics.Envios[0];
var opcoes = primeiro.Opcoes;
Exigir(primeiro.Malha == malha && opcoes.material == tinta && opcoes.camera == null && opcoes.layer == 2 &&
    opcoes.renderingLayerMask == 9 && opcoes.receiveShadows && opcoes.lightProbeUsage == LightProbeUsage.BlendProbes &&
    opcoes.motionVectorMode == 4 && opcoes.reflectionProbeUsage == 8 && opcoes.rendererPriority == 3 &&
    opcoes.shadowCastingMode == 2 && Graphics.Envios[1].Opcoes.shadowCastingMode == 0,
    "mantém máscaras, câmeras, sombras e probes");
Exigir(!outraCelula.Partes[0].forceRenderingOff && !outroModelo.Partes[0].forceRenderingOff &&
    !outroPasse.Partes[0].forceRenderingOff, "instâncias incompatíveis ficam individuais");
for (int i = 0; i < 4; ++i)
{
    postes[i].IsKnocked = true;
    postes[i].Partes[1].enabled = false;
    lotes.Invalidar(i);
    Quadro();
    int restantes = 5 - i;
    Exigir(lotes.Instancias == (restantes >= 3 ? 2 * restantes : 0), "compacta e devolve sobras");
    Exigir(!postes[i].Partes[0].forceRenderingOff && !postes[i].Partes[1].enabled, "queda e difusor");
}
for (int i = 0; i < 4; ++i)
{
    postes[i].IsKnocked = false;
    postes[i].Partes[0].localToWorldMatrix = new(i + 20, 1);
    postes[i].Partes[1].enabled = true;
    lotes.Invalidar(i);
}
Quadro();
Exigir(lotes.Instancias == 12 && Graphics.Envios[0].Soma == 95, "reconstrói matrizes ao voltar");
Quadro(false);
Exigir(lotes.Envios == 0 && !postes[0].Partes[0].forceRenderingOff, "suspensão devolve originais");
Quadro();
Exigir(postes[0].Partes[0].forceRenderingOff && Graphics.Chamadas == 2, "retomada");
for (int i=0; i<256; i++) Quadro();
long antes = GC.GetAllocatedBytesForCurrentThread();
for (int i=0; i<10000; i++) Quadro();
long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
Exigir(bytes == 0, "alocações no laço gerenciado: " + bytes);
Graphics.Falha = outra;
Quadro();
Exigir(lotes.Envios == 1 && lotes.Instancias == 6 && Graphics.Rejeitados == 1 &&
    postes[0].Partes[0].forceRenderingOff && !postes[0].Partes[1].forceRenderingOff, "fallback isolado");
Quadro();
Exigir(Graphics.Rejeitados == 1, "não insiste no driver");
lotes.Liberar();
Quadro();
Exigir(lotes.Envios == 0 && !postes[0].Partes[0].forceRenderingOff, "troca de cena");

lotes = new CostaLotesDePostes();
var semVariante = new Material {shader = new Shader {name = "Outro"}};
var transparente = new Material {renderQueue = 3000};
for(int i=0; i<259; ++i)
{
    lotes.Registrar(Poste(i), i);
    lotes.Registrar(Poste(i, material: semVariante), 300+i);
    lotes.Registrar(Poste(i, material: transparente), 600+i);
}
lotes.Finalizar();
Quadro();
Exigir(!semVariante.enableInstancing && !transparente.enableInstancing &&
    lotes.Envios == 3 && lotes.Instancias == 259 && Graphics.Envios[2].Quantidade == 3, "limite por lote");
lotes.Liberar();
lotes = new CostaLotesDePostes();
var mistos = new CostaKnockdownProp[15];
for (int i = 0; i < mistos.Length; i++)
{
    mistos[i] = Poste(i);
    mistos[i].Partes[0].renderingLayerMask = (i & 1) == 0 ? 9u : 10u;
    lotes.Registrar(mistos[i], i);
}
lotes.Finalizar();
Quadro();
Exigir(lotes.Envios == 2 && lotes.Instancias == 15 &&
    Graphics.Envios[0].Opcoes.renderingLayerMask == 9 && Graphics.Envios[0].Quantidade == 8 &&
    Graphics.Envios[1].Opcoes.renderingLayerMask == 10 && Graphics.Envios[1].Quantidade == 7,
    "mesma tinta e malha com passes diferentes entram em dois lotes independentes");
mistos[3].IsKnocked = true;
mistos[4].Partes[0].localToWorldMatrix = new(99, 1); // Uma parte de outro lote não será relida.
lotes.Invalidar(3);
Quadro();
Exigir(lotes.Instancias == 14 && Graphics.Envios[0].Soma == 56 && Graphics.Envios[1].Soma == 46,
    "queda atualiza só os lotes do ID invalidado, preserva o passe vizinho");
lotes.Liberar();
Quadro();
Exigir(lotes.Instancias == 0 && !mistos[4].Partes[0].forceRenderingOff,
    "libera o índice junto dos lotes");
Console.WriteLine($"{testes} verificações; {bytes} B no laço de 10.000 quadros .NET com coletor de comandos. Sem GPU/Unity.");
