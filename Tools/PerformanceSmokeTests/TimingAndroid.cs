using System;
using CostaLivre;

internal static class TimingAndroid
{
    internal static void Testar(Action<bool> verificar)
    {
        var controle = new CostaTimingDeQuadro();
        verificar(!controle.NovaMeta(60) && !controle.Pronto);
        for (int i = 0; i < CostaTimingDeQuadro.Aquecimento - 1; i++)
        {
            controle.Quadro();
            verificar(!controle.Pronto);
        }
        controle.Quadro();
        verificar(controle.Pronto && !controle.NovaMeta(60) && controle.Pronto);

        Span<ulong> novos = stackalloc ulong[8];
        int n = 0;
        ulong maior = 0;
        // Lote nativo fora de ordem, repetido e com marcador indisponível.
        foreach (ulong dado in new ulong[] { 105, 104, 0, 105, 103, 104, 107, 106 })
        {
            if (!controle.Aceitar(dado, novos[..n])) continue;
            novos[n++] = dado;
            maior = Math.Max(dado, maior);
        }
        verificar(n == 5 && maior == 107);
        controle.Confirmar(maior);
        verificar(!controle.Aceitar(105, default) && !controle.Aceitar(107, default) &&
            !controle.Aceitar(0, default) && controle.Aceitar(108, default));
        verificar(controle.NovaMeta(45) && !controle.Pronto);
        for (int i = 0; i < CostaTimingDeQuadro.Aquecimento; ++i) controle.Quadro();
        verificar(controle.Pronto && !controle.Aceitar(107ul, default) && controle.Aceitar(108ul, default));
        controle.Suspender();
        verificar(!controle.Pronto && !controle.NovaMeta(45) && !controle.Pronto);
        verificar(!controle.NovaMeta(0) && !controle.Pronto);

        int[] esperado = { 0, 1, 4, 6 };
        for (int i = 0; i < esperado.Length; ++i)
            verificar(CostaControleTermico.NivelGpuAndroid(i) == esperado[i]);
        for (int i = 45; i <= 100; i += 5)
        {
            int Escala(int nivel) => CostaAdaptiveBudget.Escala(i, CostaControleTermico.NivelGpuAndroid(nivel), 40, true, false);
            verificar(Escala(1) == i && Escala(3) <= Escala(2) && Escala(2) <= Escala(1));
        }

        // Cenário com 60 Hz de orçamento. A mesma leitura GPU ruim não pode
        // acionar o corte de dois degraus em duas janelas consecutivas.
        var orcamento = new CostaAdaptiveBudget();
        orcamento.Sample(.55, 60, 22, 8, 24, false, .65);
        controle.Confirmar(200ul);
        bool repetido = controle.Aceitar(200ul, default);
        verificar(!repetido);
        verificar(!orcamento.Sample(1.1, 60, 22, repetido ? 8 : 0, repetido ? 24 : 0, false, .65) &&
            orcamento.GpuTier == 0);
        orcamento.Reset();
        verificar(!orcamento.Sample(.55, 60, 22, 8, 24, false, .65));
        verificar(controle.Aceitar(201ul, default) && orcamento.Sample(1.1, 60, 22, 8, 24, false, .65) &&
            orcamento.GpuTier == 2);

        controle.Confirmar(201);
        for (int i = 0; i < 500; i++) controle.Aceitar(201, novos[..n]);
        long antes = GC.GetAllocatedBytesForCurrentThread();
        int descartados = 0;
        for (int i = 0; i < 10000; ++i)
            if (!controle.Aceitar(201, novos[..n])) descartados++;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        verificar(descartados == 10000 && bytes == 0);
        Console.WriteLine($"Android: lote repetido não reduz a resolução; 10.000 descartes usaram {bytes} B no teste .NET.");
    }
}
