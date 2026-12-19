using System;
using CostaLivre;

int verificacoes = 0;
void Exigir(bool ok, string contexto)
{
    verificacoes++;
    if (!ok) throw new InvalidOperationException(contexto);
}

bool Foto(bool computador = true, bool economico = false, bool pressao = false,
    int ram = 8192, int gpu = 2048, int shader = 45, int w = 1920, int h = 1080) =>
    CostaPerfisVisuais.FotoDisponivel(computador, economico, pressao, ram, gpu, shader, w, h);

Exigir(Foto(), "Foto 1080p em PC compatível");
Exigir(Foto(w: 1920, h: 1200), "Limite exato de área");
Exigir(!Foto(w: 1921, h: 1200), "Limite acima da área máxima");
Exigir(!Foto(ram: 4096) && !Foto(gpu: 512) && !Foto(shader: 40), "Sem modo caro em hardware limitado");
Exigir(!Foto(computador: false) && !Foto(economico: true) && !Foto(pressao: true), "Bloqueios de plataforma e memória");
Exigir(!Foto(w: int.MaxValue, h: int.MaxValue) && !Foto(w: 0) && !Foto(h: -1), "Dimensões inválidas");
foreach (string nome in new[] { "llvmpipe (LLVM 20)", "LAVAPIPE", "Google SwiftShader",
             "Microsoft Basic Render Driver", "GDI Generic", "WARP Adapter", "softpipe" })
    Exigir(CostaPerfisVisuais.GpuDeSoftware(nome), "renderização por CPU: " + nome);
foreach (string nome in new[] { "", null, "Intel HD Graphics 4400", "AMD Radeon RX 7600", "NVIDIA GeForce RTX 3060" })
    Exigir(!CostaPerfisVisuais.GpuDeSoftware(nome), "não classificar GPU física como CPU");
Exigir(CostaPerfisVisuais.SugerirPerfil(false, false, true, 4096, 1024, 45, 1366, 768) == 0,
    "i5/HD 4400 e 4 GiB têm opção Super baixa.");
Exigir(CostaPerfisVisuais.SugerirPerfil(false, false, true, -1, -1, 45, 1920, 1080) == 1,
    "Memória desconhecida começa conservadora.");
Exigir(CostaPerfisVisuais.SugerirPerfil(false, false, true, 16384, 8192, 50, 2560, 1440) == 3 &&
       CostaPerfisVisuais.SugerirPerfil(false, false, true, 16384, 8192, 50, 3840, 2160) == 2,
    "Compensação do custo por pixel acima de QHD.");
Exigir(CostaPerfisVisuais.SugerirPerfil(false, true, true, 65536, 16384, 50, 1920, 1080) == 0 &&
       CostaPerfisVisuais.SugerirPerfil(false, false, false, 65536, 16384, 50, 1920, 1080) == 0,
    "Atalho leve/software não são promovidos pela RAM reportada.");
Exigir(CostaPerfisVisuais.SugerirPerfil(true, false, true, 8192, 256, 45, 1920, 1080) == 2,
    "Android usa RAM sem punir VRAM compartilhada.");
bool[] bools = { false, true };
foreach (bool gpu in bools)
foreach (bool leve in bools)
foreach (bool memoria in bools)
foreach (int pressao in new[] { 0, 1, 2, 3, 6 })
foreach (int ram in new[] { 0, 4096, 6144, 8192, 16384, 32768 })
foreach (int vram in new[] { 0, 512, 1536, 4096, 6144 })
foreach (int shader in new[] { 0, 40, 45, 50 })
foreach ((int w, int h) in new[] { (1280,720), (1920,1080), (1920,1200), (1921,1200),
                                  (1280,719), (1,int.MaxValue), (int.MaxValue,int.MaxValue) })
{
    int perfil = CostaPerfisVisuais.PerfilDaFoto(gpu, leve, memoria, pressao, ram, vram, shader, w, h);
    bool pode = gpu && !leve && !memoria && pressao < 3 && ram >= 6144 && vram >= 1536 &&
        shader >= 45 && w > 0 && h > 0 && Math.Max(w, h) >= 720 && (long)w * h <= 2_304_000;
    Exigir(perfil == (!pode ? -1 : pressao == 0 && ram >= 16384 && vram >= 6144 ? 4 : 3),
        "Limite cinematográfico deve ter fallback seguro.");
}
Exigir(CostaPerfisVisuais.HorizonteDaCamera(85f, true) == 320f, "Muito Baixo corta apenas o fundo remoto");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(75f, true) == 320f, "Sem oscilação com o orçamento adaptativo");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(85f, false) == 900f, "Outros perfis preservam o horizonte");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(560f, true) == 560f, "Não cortar alcance explícito");
Exigir(CostaPerfisVisuais.HorizonteDaCamera(float.NaN, false) == 900f, "Alcance inválido não escapa para a câmera");
for (int escolha = 0; escolha <= 4; escolha++)
{
    Exigir(CostaPerfisVisuais.OrcamentoDeEspelho(false, escolha) == escolha, "Preservar escolha");
    Exigir(CostaPerfisVisuais.OrcamentoDeEspelho(true, escolha) == 1, "Desligamento explícito durante perfil mobile");
    Exigir(CostaPerfisVisuais.ParticulasMoveis(true, escolha) == Math.Min(4, escolha + 1), "Orçamento de partículas mobile");
    Exigir(CostaPerfisVisuais.ParticulasMoveis(false, escolha) == escolha, "Preservar outras opções");
}

for (int n = 1; n <= 900; n++)
{
    float h = n / 1000f;
    float anterior = 0f;
    for (int q = 10; q <= 45; q += 5)
    {
        float largura = CostaPerfisVisuais.FaixaDeLod(1f, h, q / 100f);
        Exigir(largura >= anterior && largura <= .38f, "Faixa monotônica e limitada");
        Exigir(h + largura * (1f - h) < 1f, "Fade contido no intervalo atual");
        anterior = largura;
    }
}
Exigir(CostaPerfisVisuais.FaixaDeLod(1f, float.NaN, .25f) == 0f
    && CostaPerfisVisuais.FaixaDeLod(.20f, .21f, .25f) == 0f, "Rejeitar limites inválidos");
for (int tamanho = 1; tamanho < 100; tamanho++)
{
    float ultima = 1f;
    for (int distancia = 55; distancia <= 175; distancia += 5)
    {
        float h = CostaPerfisVisuais.AlturaDeCasca(tamanho, distancia);
        Exigir(h is >= .008f and <= .70f && h <= ultima, "Silhueta com limite por tamanho e alcance");
        ultima = h;
    }
}
Console.WriteLine($"Perfis e transições: {verificacoes} verificações.");
