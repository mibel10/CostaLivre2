using System;
using CostaLivre;

int casos = 0;
void Exigir(bool ok, string falha)
{
    if (!ok) throw new InvalidOperationException(falha);
    casos++;
}

foreach (var (mobile, ram, vram, teto, fila) in new[]
{
    (false, 4096, 0, 256, 32),     // integrada sem leitura de VRAM
    (false, 16384, 1024, 256, 32), // dedicada pequena
    (false, 0, 0, 384, 64),        // leituras indisponíveis
    (false, 8192, 2048, 384, 64),
    (false, 16384, 8192, 768, 128),
    (true, 3072, 4096, 256, 32),
    (true, 6144, 512, 384, 64)
})
{
    var mips = new CostaOrcamentoMips();
    (float memoria, int leituras) Amostra(float t, bool alerta = false, bool auto = true) =>
        mips.Calcular(auto, mobile, ram, vram, 512f, 1024, alerta, t);
    var normal = Amostra(0f);
    Exigir(normal == (teto, fila) && !mips.Recuperando, "perfil inicial");
    var crise = Amostra(1f, true);
    Exigir(crise == (teto * .625f, fila * 5 / 8) && mips.Recuperando, "pressão");
    Exigir(Amostra(3.9f) == crise, "histerese");
    Exigir(Amostra(4) == (teto * .75f, fila * 6 / 8), "degrau 1");
    Exigir(Amostra(4, true) == crise, "recaída");
    Exigir(Amostra(1000) == (teto * .75f, fila * 6 / 8), "retomada gradual");
    Exigir(Amostra(1000) == (teto * .75f, fila * 6 / 8), "mesmo quadro");
    Exigir(Amostra(1003) == (teto * .875f, fila * 7 / 8), "degrau 2");
    Exigir(Amostra(1006) == normal && !mips.Recuperando, "recuperação completa");
    Exigir(Amostra(1007, true) == crise, "novo ciclo");
    Exigir(Amostra(1008, true, false) == (512f, 1024) && !mips.Recuperando, "manual/Ultra");
    Exigir(Amostra(1009) == normal, "automático sem pressão residual");
    Exigir(mips.Calcular(true, mobile, ram, vram, 512, 7, true, 1010).leituras == 7, "limite local");
}

var estado = new CostaOrcamentoMips();
long antes = GC.GetAllocatedBytesForCurrentThread();
int soma = 0;
for (int i = 0; i < 100000; i++)
    soma += estado.Calcular(true, true, 4096, 0, 512, 1024, i % 15 == 0, i).leituras;
long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
Exigir(soma > 0 && bytes == 0, "alocação no cálculo do orçamento");
Console.WriteLine($"Mips: {casos} verificações; 100000 cálculos da política em .NET: {bytes} B alocados (sem Unity).");
