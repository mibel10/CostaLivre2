using System;
using System.Diagnostics;
using Vista = CostaLivre.CostaRegioesExternas.Vista;
using Janela = CostaLivre.CostaRegioesExternas.Janela;

internal static class RotaEmDupla
{
    private const int Lotes = 1920;
    private const float Inicio = 180f, Fim = 540f, Alcance = 108f;
    private static readonly (float x, float z, float raio, int bytes)[] malhas = MontarLotes();

    private static (float, float, float, int)[] MontarLotes()
    {
        var resultado = new (float, float, float, int)[Lotes];
        var dados = new Random(42);
        for (int i = 0; i < resultado.Length; i++)
            resultado[i] = (dados.Next(-220, 210), dados.Next(70, 675), dados.Next(3, 18), dados.Next(4, 96) * 1024);
        return resultado;
    }

    private static Vista Observar(float x, float z, float velocidade) =>
        new(x, z, x, z + Math.Min(64f, velocidade * 1.05f), Alcance);

    internal static void Verificar()
    {
        for (int i = 0; i <= 60; i++)
        {
            float z = Inicio + (Fim - Inicio) * i / 60f;
            var um = Observar(-30f, z, 4.4f);
            var dois = Observar(-48f, z - 33f, 4.4f);
            var dupla = new Janela(um, dois, true);
            var visaoUnica = new Janela(um, dois, false);
            foreach (var lote in malhas)
            {
                bool primeiro = um.Quer(lote.x, lote.z, lote.raio, false);
                bool segundo = dois.Quer(lote.x, lote.z, lote.raio, false);
                if (dupla.Quer(lote.x, lote.z, lote.raio, false) != (primeiro || segundo) ||
                    visaoUnica.Quer(lote.x, lote.z, lote.raio, false) != primeiro)
                    throw new InvalidOperationException("A união perdeu um lote ou incluiu um lote fora das duas vistas.");
            }
        }
    }

    internal static void Medir()
    {
        Console.WriteLine("Bancada sintética .NET: consulta de streaming a 30 amostras/s virtuais; sem render, física ou FPS.");
        Medir(4.4f, false, publicar: false);
        Medir(19f, true, publicar: false);
        foreach (float velocidade in new[] { 4.4f, 19f })
            foreach (bool dupla in new[] { false, true })
                Medir(velocidade, dupla, publicar: true);
    }

    private static void Medir(float velocidade, bool dupla, bool publicar)
    {
        int n = (int)Math.Ceiling(30f * (Fim - Inicio) / velocidade) + 1;
        double[] tempos = new double[n];
        long bytesMax = 0;
        using Process processo = Process.GetCurrentProcess();
        long rssInicio = processo.WorkingSet64, rssPico = rssInicio;
        long alocados = 0;
        for (int i = 0; i < n; i++)
        {
            float z = Math.Min(Fim, Inicio + i * velocidade / 30f);
            var janela = new Janela(Observar(-30f, z, velocidade), Observar(-48f, z - 33f, velocidade), dupla);
            long bytes = 0;
            long antes = GC.GetAllocatedBytesForCurrentThread();
            long inicio = Stopwatch.GetTimestamp();
            foreach (var lote in malhas)
                if (janela.Quer(lote.x, lote.z, lote.raio, false)) bytes += lote.bytes;
            tempos[i] = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            alocados += GC.GetAllocatedBytesForCurrentThread() - antes;
            bytesMax = Math.Max(bytesMax, bytes);
            if (i % 120 == 0 || i == n - 1)
            {
                processo.Refresh();
                rssPico = Math.Max(rssPico, processo.WorkingSet64);
            }
        }
        if (!publicar) return;
        Array.Sort(tempos);
        double soma = 0;
        foreach (double tempo in tempos) soma += tempo;
        double P(double p) => tempos[(int)Math.Ceiling(p * n) - 1];
        Console.WriteLine(FormattableString.Invariant(
            $"{(velocidade < 10f ? "a pé" : "carro")}/{(dupla ? "dupla" : "solo")}: n={n}, média={soma / n:F5} ms, P95={P(.95):F5} ms, P99={P(.99):F5} ms, pico={tempos[^1]:F5} ms, seleção estimada pico={bytesMax / 1048576d:F2} MiB, RSS início/pico={rssInicio / 1048576d:F2}/{rssPico / 1048576d:F2} MiB, alocação consulta={alocados} B"));
    }
}
