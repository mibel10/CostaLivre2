using System;
using Pipa = CostaLivre.CostaPipasDasVelas;

int testes = 0;
void Verificar(bool ok, string caso)
{
    testes++;
    if (!ok) throw new Exception(caso);
}

void Chegar(ref Pipa p, float alvo, float dt)
{
    int limite = 5000;
    while (p.Ponteiro < alvo && --limite > 0)
        Verificar(p.Avancar(dt) == Pipa.Resultado.Nenhum, "não estourar duração");
    Verificar(limite > 0, "relógio avança");
}

foreach (float fps in new[] { 10f, 20f, 30f, 60f, 120f, 240f })
{
    Pipa p = default;
    p.Iniciar();
    for (int i = 0; i < Pipa.Total; i++)
    {
        Verificar(p.Rajadas == i && p.Ativa && p.Premio == 0, "progressão");
        Verificar(p.Puxar() == Pipa.Resultado.Nenhum, "não contabilizar no descanso");
        Chegar(ref p, p.Centro - .5f / (fps * p.Duracao), 1f / fps);
        Verificar(p.Puxar() == Pipa.Resultado.Perfeita, "centro é perfeito em todos os FPS");
    }
    Verificar(p.Terminou && !p.Ativa && p.Pontos == 30 && p.Perfeitas == 6 && p.Premio == 125, "ouro");
    Verificar(p.Puxar() == Pipa.Resultado.Nenhum && p.Avancar(1f) == Pipa.Resultado.Nenhum, "prêmio não duplica");
    p.Cancelar();
    Verificar(!p.Ativa && !p.Terminou && p.Premio == 0, "cancelar limpa");
}

foreach (int boas in new[] { 2, 4, 6 })
{
    Pipa p = default;
    p.Iniciar();
    for (int i = 0; i < Pipa.Total; ++i)
    {
        if (i < boas)
        {
            Chegar(ref p, p.Centro - p.Janela * .75f, .005f);
            Verificar(p.Puxar() == Pipa.Resultado.Boa, "faixa externa vale boa");
        }
        else
        {
            Chegar(ref p, .01f, .005f);
            Verificar(p.Puxar() == Pipa.Resultado.Erro, "fora da faixa");
        }
    }
    Verificar(p.Terminou && p.Perfeitas == 0 && p.Pontos == boas * 3, "pontuação");
    Verificar(p.Premio == (boas == 2 ? 0 : boas == 4 ? 35 : 70), "categoria de prêmio");
}
{
    Pipa p = default;
    p.Iniciar();
    float inicio = p.Ponteiro;
    p.Avancar(float.NaN);
    p.Avancar(float.NegativeInfinity);
    p.Avancar(float.PositiveInfinity);
    p.Avancar(-1f);
    Verificar(p.Ponteiro == inicio, "delta inválido não avança");
    p.Avancar(50f);
    Verificar(p.Rajadas == 0 && p.Ponteiro < 0f, "travada não consome rajada");
    int n = 0;
    for (int i = 0; i < 1000 && p.Ativa; i++)
        if (p.Avancar(.1f) == Pipa.Resultado.Erro) n++;
    Verificar(p.Terminou && n == 6 && p.Pontos == 0 && p.Premio == 0, "seis timeouts encerram");
    p.Iniciar();
    Verificar(p.Ativa && p.Rajadas == 0 && p.Ultima == Pipa.Resultado.Nenhum, "reinício limpo");
}
Console.WriteLine($"{testes:N0} verificações das Pipas da Praia passaram.");
