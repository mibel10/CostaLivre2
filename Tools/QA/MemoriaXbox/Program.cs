using System;
using CostaLivre;

const ulong MiB = CostaMemoriaProcessoXbox.MiB, Ultra = 300 * MiB;
int testes = 0;
void Exigir(bool v, string caso)
{
    if (!v) throw new Exception(caso);
    testes++;
}

var m = new CostaMemoriaProcessoXbox();
Exigir(!m.PodeIniciarUltra(Ultra), "Nunca autorizar sem amostra");
Exigir(!m.Amostrar(400 * MiB, 1024 * MiB, 900 * MiB, false) && m.MedidaPeloSistema &&
    m.LimiteMiB == 1024 && m.PodeIniciarUltra(Ultra), "Uso real tem preferência sobre o profiler");
Exigir(!m.Amostrar(520 * MiB, 1024 * MiB, 400 * MiB, false) && !m.PodeIniciarUltra(Ultra),
    "Impedir upload opcional antes de cruzar a marca de pressão");
Exigir(m.Amostrar(820 * MiB, 1024 * MiB, 400 * MiB, false) && m.Pressionada,
    "Pressão perto de 80% do orçamento UWP, não da RAM física");
Exigir(!m.Amostrar(750 * MiB, 1024 * MiB, 400 * MiB, false) && m.Pressionada,
    "Histerese evita liga-desliga na fronteira");
Exigir(m.Amostrar(700 * MiB, 1024 * MiB, 400 * MiB, false) && !m.Pressionada,
    "Folga sustentada devolve o orçamento");
Exigir(!m.Amostrar(2200 * MiB, 5120 * MiB, 400 * MiB, false) && m.PodeIniciarUltra(Ultra),
    "Xbox com orçamento maior continua podendo usar Ultra");
Exigir(m.Amostrar(130 * MiB, 128 * MiB, 800 * MiB, false) && m.Pressionada,
    "Queda do limite interrompe extra sem underflow");
Exigir(!m.Amostrar(0, 0, 0, false) && m.Pressionada && !m.PodeIniciarUltra(Ultra),
    "Não limpar proteção com leitura inválida");
Exigir(m.Amostrar(0, 0, 400 * MiB, false) && !m.MedidaPeloSistema &&
    m.LimiteMiB == 1024 && m.PodeIniciarUltra(Ultra), "Fallback sem WinMD pode liberar Ultra com folga estimada");
Exigir(!m.Amostrar(100 * MiB, ulong.MaxValue, 400 * MiB, false) &&
    !m.MedidaPeloSistema && m.PodeIniciarUltra(Ultra), "Orçamento inválido não vira RAM ilimitada");
Exigir(m.Amostrar(400 * MiB, 1024 * MiB, 400 * MiB, true) && !m.PodeIniciarUltra(Ultra),
    "Aviso do sistema sobrepõe orçamento aparentemente livre");
Exigir(!m.PodeIniciarUltra(ulong.MaxValue), "Estimativa de upload inválida é recusada");

foreach (int cap in new[] { 128, 256, 512, 1024, 1280, 2048, 5120 })
foreach (bool anterior in new[] { false, true })
for (int usado = 1; usado < 6600; usado += 11)
{
    var t = new CostaMemoriaProcessoXbox();
    if (anterior) t.Amostrar(1, (ulong)cap * MiB, 0, true);
    t.Amostrar((ulong)usado * MiB, (ulong)cap * MiB, 0, false);
    bool esperado = anterior ? usado >= cap * .70 || cap - usado < 256 :
        usado >= cap * .80 || cap - usado < 160;
    Exigir(t.Pressionada == esperado, "Histerese e reserva absoluta");
    Exigir(t.PodeIniciarUltra(Ultra) == (!esperado && cap - usado >= 460 && usado + 300 < cap * .80),
        "Só admitir Ultra quando todo o pico de vídeo cabe no limite");
}

Console.WriteLine($"{testes} checagens de orçamento Xbox passaram.");
