using System;
using static CostaLivre.CostaRoteiroAndroid;

internal static class RoteiroAndroid
{
    internal static void Testar(Action<bool> exigir)
    {
        string id = Prefixo + new string('a', 40);
        exigir(PacoteDeEnsaio(id));
        foreach (string ruim in new[] { null, "", "com.costalivre2.game", id + "0", id[..^1],
            Prefixo + new string('A', 40), Prefixo + new string('g', 40), id[..^1] + "/" })
            exigir(!PacoteDeEnsaio(ruim));
        foreach (int valor in new[] { -1, 0, 2, 4, 19, 21, 41, int.MaxValue })
            exigir(!CiclosValidos(valor));

        foreach (int ciclos in new[] { 1, 3, 20, 40 })
        {
            int[] contagem = new int[Rotas];
            for (int i = 0; i < ciclos * Rotas; i++)
            {
                var p = new Plano(i);
                var m = new Medicao(p, ciclos)
                {
                    ensaio = "teste", revisao = "sintetica", modelo = "teste", sistema = "teste", bateria = "teste",
                    fpsPedido = 60, vsync = 0, cargaInicio = -1, cargaFim = -1, telaHz = 60, inicioS = 0, fimS = 35
                };
                exigir(m.ciclo == i / 3 && m.numero == i && m.ciclos == ciclos);
                exigir(p.Cena == (Rota)(i % 3) && m.rota == p.Cena.ToString());
                exigir(p.Pedal(false, 40) == 0 && p.Pedal(true, 0) == 0 && p.Pedal(true, float.NaN) == 0);
                exigir(p.Pedal(true, 1) <= 1);
                exigir(Math.Abs(p.Pedal(true, 40) * 40f - p.Velocidade) < .001f);
                exigir(p.Hora == (i % 3 == 2 ? 22 : 9) && p.Chove == (i % 3 == 2));
                exigir(p.Combate == (i % 3 == 1));
                if (p.Combate)
                {
                    exigir(p.XInicial == 15 && p.ZInicial == 265 && p.Velocidade == 0);
                    exigir(p.Panoramica(0) == 180 && p.Panoramica(2.5) == 192 && p.Panoramica(7.5) == 168);
                }
                else
                {
                    exigir(p.XInicial == -30 && p.ZInicial == (p.Chove ? 168 : 29));
                    exigir(p.Panoramica(5) == 0 && p.Velocidade == (p.Chove ? 15 : 4.7f));
                }
                contagem[(int)p.Cena]++;
                exigir(m.PodeContinuar(-1) == (ciclos < 20) && m.falhasTermicas == 1);
                exigir(m.PodeContinuar(0) && m.PodeContinuar(2) && m.PodeContinuar(1));
                exigir(m.termicoInicial == 0 && m.termicoMaximo == 2 && m.termicoFinal == 1);
                exigir(!m.PodeContinuar(3) && !m.PodeContinuar(6) && m.termicoMaximo == 6);
            }
            foreach (int total in contagem) exigir(total == ciclos);
        }
        foreach (int n in new[] { -1, 120, int.MaxValue })
        {
            try { _ = new Plano(n); exigir(false); }
            catch (ArgumentOutOfRangeException) { exigir(true); }
        }
        try { _ = new Medicao(new Plano(3), 1); exigir(false); }
        catch (ArgumentOutOfRangeException) { exigir(true); }
        var contador = new Medicao(new Plano(1), 20);
        long Medir()
        {
            long inicio = GC.GetAllocatedBytesForCurrentThread();
            for (int n = 0; n < 120_000; n++)
                contador.Observar(n % 2 == 0, n % 20 == 0, n % 37 == 0);
            return GC.GetAllocatedBytesForCurrentThread() - inicio;
        }
        Medir();
        long bytes = Medir();
        exigir(contador.quadrosEmCombate == 120000 && contador.quadrosComReacao == 12000);
        exigir(contador.quadrosComObstaculo == 2 * (119999 / 37 + 1));
        exigir(bytes == 0);
        Console.WriteLine($"Roteiros Android: agendas 1/3/20/40, térmica, isolamento e comandos. Contador: {bytes} B por 120.000 passos .NET.");
    }
}
