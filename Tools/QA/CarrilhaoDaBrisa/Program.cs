using System;
using Carrilhao = CostaLivre.CostaCarrilhaoDaBrisa;

int testes = 0;
void Ok(bool condicao, string caso)
{
    testes++;
    if (!condicao) throw new Exception(caso);
}

void Imitacao(ref Carrilhao c, float dt)
{
    int n = 0, frames = 0, anterior = -1;
    while (c.Estado == Carrilhao.Fase.Ouvindo && frames < 2000)
    {
        c.Avancar(dt);
        frames++;
        int atual = c.NotaAcesa;
        if (atual >= 0 && anterior != atual)
        {
            Ok(n < c.Notas && atual == c.Nota(n), "cada nota aparece na ordem correta");
            n++;
        }
        anterior = atual;
    }
    Ok(c.Estado == Carrilhao.Fase.Tocando && n == c.Notas, "demo completa sem saltar nota");
}
foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
foreach (uint semente in new uint[] { 0, 1, 2, 199, uint.MaxValue })
foreach (int erros in new[] { 0, 2, 3 })
{
    Carrilhao c = default;
    c.Iniciar(semente);
    Ok(c.Estado == Carrilhao.Fase.Ouvindo && c.Frase == 1 && c.Notas == 2, "primeira frase");
    Ok(c.NotaAcesa == -1 && c.Tocar(2) == Carrilhao.Resposta.Ignorou, "entrada não modifica demo");
    c.Avancar(float.NaN); c.Avancar(float.PositiveInfinity); c.Avancar(-1f);
    Ok(c.NotaAcesa == -1, "delta inválido");
    for (int i = 0; i < 4; ++i)
        Ok(c.Nota(i) is >= 0 and < Carrilhao.Teclas && c.Nota(i) != c.Nota(i+1), "sem teclas seguidas");
    for (int frase = 1; frase <= 4; ++frase)
    {
        Ok(c.Frase == frase && c.Notas == frase + 1, "frase cresce");
        Imitacao(ref c, 1f / fps);
        Ok(c.Tocar(-1) == Carrilhao.Resposta.Ignorou && c.Tocar(4) == Carrilhao.Resposta.Ignorou, "tecla inválida");
        if (frase == 1)
            for (int e = 0; e < erros; e++)
            {
                Ok(c.Tocar((c.Nota(0) + 1) % 4) == Carrilhao.Resposta.Errou, "erro toca a mesma frase");
                Ok(c.Posicao == 0 && c.Frase == 1 && c.Erros == e+1, "reinicia a frase atual");
                Imitacao(ref c, 1f / fps);
            }
        int notas = c.Notas;
        for (int i = 0; i < notas; ++i)
        {
            var resp = c.Tocar(c.Nota(i));
            var esperado = i+1 < notas ? Carrilhao.Resposta.Acertou :
                frase < 4 ? Carrilhao.Resposta.Frase : Carrilhao.Resposta.Ganhou;
            Ok(resp == esperado, "repetição correta");
        }
    }
    int premio = erros == 0 ? 100 : erros == 2 ? 70 : 35;
    Ok(c.Estado == Carrilhao.Fase.Premio && c.Premio == premio, "categoria de medalha");
    int pago = 0;
    Ok(!c.Creditar(_ => false) && c.Ativo, "falha mantém o prêmio");
    Ok(c.Creditar(v => { pago += v; return true; }), "grava prêmio");
    Ok(!c.Creditar(v => { pago += v; return true; }) && !c.Ativo && pago == premio, "crédito único");
    c.Iniciar(semente);
    c.Parar();
    Ok(!c.Ativo && c.Tocar(0) == Carrilhao.Resposta.Ignorou, "cancelou sem side effect");
}
{
    Carrilhao c = default;
    c.Iniciar(13);
    c.Avancar(3600f);
    Ok(c.Estado == Carrilhao.Fase.Ouvindo && c.NotaAcesa == -1, "travada não come a melodia");
}

// O modo livre não avança frases nem gera recompensas; pode ser encerrado
// e voltar ao desafio original sem saldo, erros ou partitura residual.
for (uint rodada = 0; rodada < 2048; rodada++)
{
    Carrilhao c = default;
    c.IniciarLivre();
    Ok(c.Ativo && c.PodeTocar && c.Estado == Carrilhao.Fase.Livre, "entrada livre");
    for (int i = 0; i < 32; i++)
    {
        int tecla = (int)((rodada + (uint)i) % 6u) - 1;
        var resp = c.Tocar(tecla);
        Ok(resp == (tecla >= 0 && tecla < 4 ? Carrilhao.Resposta.Acertou : Carrilhao.Resposta.Ignorou), "toque livre");
        c.Avancar(i % 2 == 0 ? 0.25f : float.NaN);
        Ok(c.Estado == Carrilhao.Fase.Livre && c.NotaAcesa == -1 && c.Erros == 0 && c.Posicao == 0, "estado livre invariável");
        Ok(c.Premio == 0 && !c.Creditar(_ => throw new Exception("pagamento indevido")), "sem recompensa");
    }
    c.Parar();
    Ok(!c.Ativo && !c.PodeTocar, "sai do modo livre");
    c.Iniciar(rodada);
    Ok(c.Estado == Carrilhao.Fase.Ouvindo && c.Frase == 1, "desafio após modo livre");
}
Console.WriteLine($"{testes:N0} verificações do Carrilhão da Brisa passaram.");
