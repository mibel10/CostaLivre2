using CostaLivre;
using Ritmo = CostaLivre.CostaRitmoDaPatrulha;

internal static class TestesRitmoDaPatrulha
{
    internal static void Rodar(Action<bool, string> verificar)
    {
        foreach (float baseDoRelogio in new[] { 0f, 10f, 120f, 3600f })
        {
            verificar(Ritmo.AdiarPlacaAposFuga(0f, baseDoRelogio) ==
                baseDoRelogio + Ritmo.IntervaloDaPlaca, "placa não reinicia a busca no quadro da fuga");
            float bloqueio = baseDoRelogio + 2f;
            verificar(Ritmo.AdiarPlacaAposFuga(bloqueio, baseDoRelogio) == bloqueio,
                "fim de busca não adianta uma consulta futura");

            foreach (float reacao in new[] { .55f, .60f, .72f, .85f, 1f })
            {
                float prazo = 0f;
                verificar(!Ritmo.ConfirmarSinal(ref prazo, true, baseDoRelogio, reacao), "primeiro sinal não confirma");
                float primeiroPrazo = prazo;
                verificar(!Ritmo.ConfirmarSinal(ref prazo, true, baseDoRelogio + reacao * .5f, reacao) &&
                    prazo == primeiroPrazo, "ver outra vez não reinicia a janela");
                verificar(Ritmo.ConfirmarSinal(ref prazo, true, primeiroPrazo, reacao), "sinal contínuo confirma");
                verificar(!Ritmo.ConfirmarSinal(ref prazo, false, primeiroPrazo + 1f, reacao) && prazo == 0f,
                    "perder sinal limpa a confirmação");
                verificar(!Ritmo.ConfirmarSinal(ref prazo, true, primeiroPrazo + 2f, reacao) &&
                    prazo > primeiroPrazo + 2f, "reencontro precisa de nova confirmação");
            }
        }

        foreach (int hz in new[] { 10, 15, 30, 60, 90, 120, 240 })
        foreach (int nivel in new[] { 1, 2, 3, 4, 5 })
        {
            float dt = 1f / hz, progresso = 0f;
            for (int quadro = 0; quadro < 1.35f * hz - 1; quadro++)
            {
                progresso = Ritmo.ProgressoDaPrisao(progresso, nivel, true, dt);
                verificar(progresso is > 0f and < 1f, "contato contínuo respeita a janela");
            }
            for (int i = 0; i <= hz * 2; i++)
                progresso = Ritmo.ProgressoDaPrisao(progresso, nivel, false, dt);
            verificar(progresso == 0f, "sem contato o medidor esvazia");
            for (int i = 0; i <= hz * 2; i++)
                progresso = Ritmo.ProgressoDaPrisao(progresso, nivel, true, dt);
            verificar(progresso == 1f, "contato confirmado completa a prisão sem ultrapassar o teto");
        }
        verificar(Ritmo.ProgressoDaPrisao(.42f, 0, true, 1f) == 0f, "busca encerrada limpa o medidor");
        verificar(Ritmo.ProgressoDaPrisao(.42f, 1, true, float.NaN) == .42f &&
            Ritmo.ProgressoDaPrisao(.42f, 1, true, float.PositiveInfinity) == .42f &&
            Ritmo.ProgressoDaPrisao(.42f, 1, true, -.1f) == .42f &&
            Ritmo.ProgressoDaPrisao(.42f, 1, true, 0f) == .42f, "relógio inválido ou pausado não altera medidor");
        verificar(Ritmo.ProgressoDaPrisao(.2f, 1, true, 3f) == Ritmo.ProgressoDaPrisao(.2f, 1, true, .15f) &&
            Ritmo.ProgressoDaPrisao(.8f, 1, false, 3f) == Ritmo.ProgressoDaPrisao(.8f, 1, false, .15f),
            "um quadro longo não conclui prisão ou fuga");
    }
}
