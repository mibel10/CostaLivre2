using System;
using CostaLivre;
using static CostaLivre.CostaHudObjetivoCache;

internal static class MemoriaDia25
{
    internal static void Testar(Action<bool> verificar)
    {
        var janela = new CostaJanelaDeLimpeza();
        verificar(!janela.Pendente && !janela.Passo(8, true, false));
        janela.AoAbrir(false);
        verificar(!janela.Passo(30, true, false));
        janela.AoAbrir(true);
        verificar(janela.Pendente && !janela.Passo(40, true, false));
        verificar(!janela.Passo(41.99, true, false));
        verificar(janela.Passo(42, true, false));
        verificar(!janela.Pendente && !janela.Passo(43, true, false));
        janela.AoAbrir(true);
        verificar(!janela.Passo(50, true, true));
        verificar(!janela.Passo(70, true, false));
        verificar(!janela.Passo(71.99, true, false));
        verificar(!janela.Passo(72, false, false)); // perda de foco/sala
        verificar(!janela.Passo(75, true, false) && janela.Passo(77, true, false));
        janela.AoAbrir(true);
        verificar(!janela.Passo(80, true, false) && !janela.Passo(82, true, false)); // intervalo de 30 s
        verificar(!janela.Passo(double.NaN, true, false));
        verificar(!janela.Passo(107, true, false));
        janela.AoAbrir(false); // sair da capa antes da limpeza
        verificar(!janela.Passo(109, true, false));
        janela.AoAbrir(true);
        verificar(!janela.Passo(200, true, false) && janela.Passo(202, true, false));
        verificar(!CostaJanelaDeLimpeza.EspelhoOcioso(14.99, 0, false));
        verificar(CostaJanelaDeLimpeza.EspelhoOcioso(15, 0, false));
        verificar(!CostaJanelaDeLimpeza.EspelhoOcioso(2.99, 0, true));
        verificar(CostaJanelaDeLimpeza.EspelhoOcioso(3, 0, true));

        var cache = new CostaHudObjetivoCache();
        verificar(cache.Texto(Modo.Ar, 13, true) == "Ar 13 s · Pular sobe · Rolar desce");
        verificar(cache.Texto(Modo.Ar, 12, false) == "Air 12s · Jump up · Roll down");
        verificar(cache.Texto(Modo.Carga, 28, true) == "Carga valiosa · Recolher · 28s");
        verificar(cache.Texto(Modo.Carga, 28, true, "Ana") == "Carga valiosa · Ana · 28s");
        verificar(cache.Texto(Modo.Carga, 28, true, "") == "Carga valiosa ·  · 28s");
        verificar(cache.Texto(Modo.Parkour, 1, false, "Orla", 3) == "Orla · 1/3");
        verificar(cache.Texto(Modo.Parkour, 1, false, "Orla", 8) == "Orla · 1/8");
        verificar(cache.Texto(Modo.Votacao, 9, true) == "Caos · Vote em Multiplayer (9s)");
        string atual = cache.Texto(Modo.Votacao, 9, false);
        verificar(atual == "Chaos · Vote in Multiplayer (9s)");
        for (int i = 0; i < 500; ++i) cache.Texto(Modo.Votacao, 9, false);
        long antes = GC.GetAllocatedBytesForCurrentThread();
        bool mesma = true;
        for (int i = 0; i < 10000; ++i) mesma &= ReferenceEquals(atual, cache.Texto(Modo.Votacao, 9, false));
        long bytes = GC.GetAllocatedBytesForCurrentThread() - antes;
        verificar(mesma && bytes == 0);
        Console.WriteLine($"Dia 25: {bytes} B em 10.000 leituras repetidas do HUD; agenda e limites de retenção verificados.");
    }
}
