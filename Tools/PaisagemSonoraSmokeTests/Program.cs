using System;
using CostaLivre;
using Timbre = CostaLivre.CostaSinteseDaOrla.Timbre;

// Verifica o PCM entregue a SetData e o custo gerenciado do gerador, não
// executa Unity, mixer, dispositivo nem afirma nada sobre o FPS do jogo.
int amostras = 0;
var gerador = new CostaSinteseDaOrla();
for (Timbre som = 0; som < Timbre.Total; som++)
{
    int n = CostaSinteseDaOrla.Tamanho(som);
    var pcm = new float[n];
    var copia = new float[n];
    int etapas = Gerar(som, pcm);
    long antes = GC.GetAllocatedBytesForCurrentThread();
    int conferir = Gerar(som, copia);
    long alocados = GC.GetAllocatedBytesForCurrentThread() - antes;
    if (alocados != 0 || etapas != conferir || !pcm.AsSpan().SequenceEqual(copia))
        throw new Exception($"{som}: {alocados} bytes alocados, ou gerador não determinístico");
    double pico = 0, soma = 0, energia = 0, diferencas = 0;
    for (int i = 0; i < n; i++)
    {
        float v = pcm[i];
        if (!float.IsFinite(v)) throw new Exception($"{som} produziu valor inválido");
        pico = Math.Max(pico, Math.Abs(v));
        soma += v;
        energia += v * v;
        if (i > 0) diferencas += Math.Pow(v - pcm[i-1], 2);
    }
    double rms = Math.Sqrt(energia / n);
    double salto = Math.Abs(pcm[n-1] - pcm[0]);
    if (Math.Abs(soma / n) > .01 || pico > .961 || rms < .015 || rms > .28)
        throw new Exception($"{som}: pico, RMS ou offset DC fora dos limites");
    if (CostaSinteseDaOrla.Continuo(som))
    {
        if (salto > 4 * Math.Sqrt(diferencas / (n-1)))
            throw new Exception($"{som}: salto anormal na emenda");
        // Nem silêncio na costura nem fade global repetido.
        for (int i = 0; i < n; i += 400)
        {
            double janela = 0;
            for (int j = i; j < i+400; ++j) janela += pcm[j] * pcm[j];
            if (janela < .01) throw new Exception($"{som}: buraco no leito contínuo");
        }
    }
    else if (pcm[0] != 0f || pcm[n-1] != 0f) throw new Exception($"{som}: transiente sem bordas silenciosas");
    Console.WriteLine($"{som}: {n} amostras, {etapas} blocos, pico {pico:F4}, RMS {rms:F4}, fronteira {salto:F4}, {alocados} B gerenciados na segunda síntese.");
    amostras += n;
}
if (amostras * sizeof(float) > 700000) throw new Exception("Excedeu o orçamento de PCM");
Console.WriteLine($"OK, {amostras} amostras únicas, {amostras * sizeof(float)} bytes de PCM mono a {CostaSinteseDaOrla.Taxa} Hz.");

// Lote 3 AAA — Ideias 7, 8 e 9: CostaJatoHidrante, CostaVolumetriaAtmosferica e CostaOclusaoCabine
int checksLote3 = 0;
void Verificar(bool ok, string msg)
{
    if (!ok) throw new Exception(msg);
    checksLote3++;
}

CostaJatoHidrante hidrante = default;
hidrante.Romper();
Verificar(hidrante.Ativo && hidrante.Pressao > 0f, "hidrante inicia ativo com pressão");
for (int i = 0; i < 60; i++) hidrante.Avancar(1f / 60f);
Verificar(hidrante.Ativo && hidrante.Pressao == 1f && Math.Abs(hidrante.AlturaMetros - CostaJatoHidrante.AlturaMaxima) < .01f,
    "hidrante atinge pressão e altura máximas");
Verificar(CostaJatoHidrante.MolhaVeiculo(3f, hidrante.Pressao) && !CostaJatoHidrante.MolhaVeiculo(8f, hidrante.Pressao),
    "raio molhado do hidrante");
for (int i = 0; i < 500; i++) hidrante.Avancar(1f / 60f);
Verificar(!hidrante.Ativo && hidrante.Pressao == 0f && hidrante.AlturaMetros == 0f,
    "hidrante encerra suave aos 8s");
hidrante.Romper();
hidrante.Avancar(float.NaN);
Verificar(!hidrante.Ativo, "hidrante ignora NaN");

CostaVolumetriaAtmosferica vol = default;
vol.Atualizar(18f, 0f, 0f, altaQualidade: true);
Verificar(vol.IntensidadeRaiosSol > .9f, "raios solares fortes no pôr do sol PC/Xbox");
vol.Atualizar(18f, 0f, 0f, altaQualidade: false);
Verificar(vol.IntensidadeRaiosSol == 0f && vol.DensidadeConesNoturnos == 0f, "volumetria zerada em modo leve/mobile");
vol.Atualizar(22f, 1f, .5f, altaQualidade: true);
Verificar(vol.DensidadeConesNoturnos > .7f && vol.DensidadeConesNoturnos <= 1f, "cones noturnos amplificados por chuva e neblina");
vol.Atualizar(float.NaN, 1f, 1f, altaQualidade: true);
Verificar(vol.IntensidadeRaiosSol == 0f && vol.DensidadeConesNoturnos == 0f, "volumetria ignora NaN");

CostaOclusaoCabine ocl = default;
for (int i = 0; i < 60; i++) ocl.Avancar(1f / 60f, true, false, false, 0f);
Verificar(ocl.CorteHz < 2000f, "cabine fechada abafa áudio externo");
float corteFechado = ocl.CorteHz;
for (int i = 0; i < 60; i++) ocl.Avancar(1f / 60f, true, false, true, 0f);
Verificar(ocl.CorteHz > corteFechado && ocl.CorteHz < 12000f, "vidro quebrado abre parcialmente o espectro");
for (int i = 0; i < 60; i++) ocl.Avancar(1f / 60f, true, true, false, .85f);
Verificar(ocl.CorteHz > 18000f && ocl.EcoAmbiente > .75f, "porta aberta libera corte e túnel eleva eco");
ocl.Avancar(1f / 60f, true, false, false, float.NaN);
Verificar(ocl.CorteHz == CostaOclusaoCabine.CorteAbertoHz && ocl.EcoAmbiente == 0f, "oclusão ignora NaN");

Console.WriteLine($"Lote 3 AAA (hidrante, volumetria, oclusão): {checksLote3} verificações OK.");

int Gerar(Timbre som, float[] destino)
{
    gerador.Iniciar(som);
    int blocos = 0;
    int proximo = 0;
    while (!gerador.Pronta)
    {
        var dados = gerador.Avancar(out int deslocamento);
        if (dados == null || dados.Length == 0 || dados.Length > CostaSinteseDaOrla.Bloco)
            throw new Exception("Fatia excede orçamento");
        if (deslocamento == proximo) proximo += dados.Length;
        else if (!(CostaSinteseDaOrla.Continuo(som) && deslocamento == 0 && proximo == destino.Length && gerador.Pronta))
            throw new Exception("Sobreposição ou buraco fora da emenda final");
        Array.Copy(dados, 0, destino, deslocamento, dados.Length);
        if (++blocos > 48) throw new Exception("Trabalho sem fim");
    }
    if (proximo != destino.Length || gerador.Avancar(out _) != null)
        throw new Exception("Áudio parcial ou gerador não encerrado");
    return blocos;
}
