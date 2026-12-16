using CostaLivre;
using T = CostaLivre.CostaTutorialDaBalsa;
using F = CostaLivre.CostaTutorialDaBalsa.Fase;

int checks = 0;
void Check(bool ok, string c)
{
    if (!ok) throw new InvalidOperationException(c);
    checks++;
}

foreach (int fps in new[] { 10, 15, 30, 60, 90, 120, 144 })
{
    float dt = 1f/fps;
    foreach (bool atrasado in new[] { false, true })
    foreach (bool desvio in new[] { false, true })
    foreach (bool saiDoCarro in new[] { false, true })
    {
        var t = new T();
        t.Avancar(float.NaN, -42, 257, 2, 0, false, true, false);
        Check(t.Etapa == F.Caminhar && t.Tempo == 0, "entrada inválida não avança");
        for (int f = 0; f < fps; f++)
            t.Avancar(dt, -42 + f * dt, 258, dt * 2f, 0, false, false, false);
        Check(t.Etapa == F.Entrar, "caminhou antes de dirigir");
        t.Avancar(dt, -38, 262, 0, 0, false, true, false);
        Check(t.Etapa == F.Entrar, "chegar perto não entra no carro sozinho");
        t.Avancar(dt, -38, 262, 0, 0, true, true, false);
        Check(t.Etapa == F.Dirigir && t.Marco == 0, "embarque real");
        if (atrasado) for (int i = 0; i < 305 * fps; i++) t.Avancar(dt, -38, 262, 0, 0, true, true, false);
        Check(t.Atrasado == atrasado && t.Etapa == F.Dirigir, "perder a balsa não falha");
        if (desvio)
        {
            t.Avancar(dt, 18, 277, 0, 6, true, false, false);
            Check(t.Marco == 0, "atalho longe da rua não conclui");
            t.Avancar(dt, 18, 268, 0, 7, true, false, false);
        }
        else
        {
            t.Avancar(dt, -13, 262, 0, 6, true, false, false);
            Check(t.Marco == 1, "primeiro marco");
            t.Avancar(dt, 12, 262, 0, 7, true, false, false);
        }
        Check(t.Etapa == F.Parar && t.Marco == 2, "a próxima esquina é válida");
        t.Avancar(dt, 35, 262, 0, 6, true, false, false);
        Check(t.Etapa == F.Parar, "não completa em velocidade");
        t.Avancar(dt, 35, 262, 0, 0, true, false, false);
        Check(t.Etapa == F.Encontrar, "estacionamento alcançado");
        if (saiDoCarro) t.Avancar(dt, 36, 258, 0, 0, false, false, false);
        t.Avancar(dt, 36, 258, 0, 0, !saiDoCarro, false, true);
        Check(t.Etapa == F.Concluido, "fala confirma em carro parado ou a pé");
    }
}
Console.WriteLine($"{checks} verificações da Última Balsa (sete taxas de quadro).");
