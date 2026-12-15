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
