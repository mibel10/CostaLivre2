using System;
using GuardaChuva = CostaLivre.CostaGuardaChuvaComunitario;

int testes = 0;
void Ok(bool certo, string caso)
{
    testes++;
    if (!certo) throw new Exception(caso);
}

foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
{
    GuardaChuva g = default;
    Ok(!g.Emprestar(.22f) && !g.Emprestar(float.PositiveInfinity) && !g.Emprestar(float.NaN), "só empresta na chuva");
    Ok(g.Emprestar(.55f) && g.Emprestado && !g.Emprestar(.55f), "um empréstimo por vez");
    g.Atualizar(.7f, .92f, true, 1f / fps);
    Ok(!g.Aberto && g.Protecao == 0f, "continua fechado embaixo da marquise");
    for (int i = 0; i < fps; ++i) g.Atualizar(.7f, 0f, true, 1f / fps);
    Ok(g.Aberto && g.Protecao == 1f, "abre e protege ao sair na chuva");
    for (int i = 0; i < fps * 2; ++i)
    {
        g.Atualizar((i & 1) == 0 ? .26f : .31f, (i & 1) == 0 ? .29f : .35f, true, 1f / fps);
        Ok(g.Aberto && g.Protecao == 1f, "histerese impede oscilar no limite");
    }
    for (int i = 0; i < fps; ++i) g.Atualizar(.7f, .8f, true, 1f / fps);
    Ok(!g.Aberto && g.Emprestado && g.Protecao == 0f, "fecha sob teto e mantém empréstimo");
    g.Atualizar(.7f, .38f, true, 1f / fps);
    Ok(!g.Aberto, "não reabre na borda do teto");
    g.Atualizar(.32f, .1f, true, 1f / fps);
    Ok(g.Aberto && g.Protecao > 0f, "reabre quando exposto");
    g.Atualizar(.7f, 0f, false, 1f / fps);
    Ok(!g.Aberto && g.Emprestado && g.Protecao == 0f, "entra em veículo/saca item sem proteção/inventário pendente");
    g.Atualizar(.62f, .0f, true, 1f / fps);
    Ok(g.Aberto, "reabre com as mãos livres");
    g.Dobrar();
    Ok(!g.Aberto && g.Emprestado, "pausa fecha e não perde empréstimo");
    g.Atualizar(.7f, 0f, true, 7f);
    Ok(g.Protecao is > .4f and < .5f, "um quadro longo não salta toda a transição");
    g.Atualizar(float.NaN, 0f, true, 1f / fps);
    Ok(!g.Aberto && g.Protecao == 0f, "tempo inválido não deixa cobertura presa");
    g.Devolver();
    Ok(!g.Emprestado && !g.Aberto && g.Protecao == 0f, "devolução limpa tudo");
    g.Atualizar(.9f, .0f, true, 1f / fps);
    Ok(!g.Aberto, "a devolução não pega novo item");
}

for (int r = 0; r <= 100; ++r)
for (int a = 0; a <= 100; ++a)
{
    float chuva = r / 100f, abrigo = a / 100f, antes = chuva * (1f - abrigo);
    Ok(GuardaChuva.ChuvaNaLente(chuva, abrigo, 0f) == antes, "sem guarda-chuva, comportamento idêntico");
    float meia = GuardaChuva.ChuvaNaLente(chuva, abrigo, .5f);
    float toda = GuardaChuva.ChuvaNaLente(chuva, abrigo, 1f);
    Ok(toda >= 0f && meia >= toda && antes >= meia, "só reduz chuva na lente");
    Ok(antes == 0f || Math.Abs((toda / antes) - .14f) < .0001f, "atenua 86% sem multiplicar o abrigo");
}
Ok(GuardaChuva.ChuvaNaLente(float.NaN, .2f, .9f) == 0f, "resultado finito com chuva inválida");
Console.WriteLine($"{testes:N0} verificações do Guarda-chuva Comunitário passaram.");
