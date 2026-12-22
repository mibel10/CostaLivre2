using System;
using Bandeja = CostaLivre.CostaBandejaDoMorro;

int testes = 0;
void Ok(bool b, string caso)
{
    testes++;
    if (!b) throw new Exception(caso);
}

foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
{
    Bandeja b = default;
    b.Iniciar();
    for (int i = 0; i < fps * 35; i++)
        Ok(b.Avancar(1f / fps, .0f, -4.15f, false) == Bandeja.Desfecho.Nenhum, "caminhada normal preserva os copos");
    Ok(b.Copos == 4 && b.Gorjeta == 90 && b.Risco == 0f, "caminhada completa");
    b.Avancar(.05f, 0, 0, false);
    Ok(b.Avancar(.05f, 0, 0, true) == Bandeja.Desfecho.Derramou, "salto/rolamento derrama um copo");
    for (int i = 0; i < fps; i++)
        Ok(b.Avancar(1f / fps, 0f, 3f, true) == Bandeja.Desfecho.Nenhum, "um salto não perde copos extras");
    Ok(b.Copos == 3 && b.Gorjeta == 65, "gorjeta parcial");
    int total = 0, tentativas = 0;
    Ok(!b.Entregar(p => { tentativas++; return false; }), "falha no save");
    Ok(b.Ativa && b.Copos == 3 && tentativas == 1, "falha não perde a bandeja");
    Ok(b.Entregar(p => { total += p; return true; }), "salva ao tentar novamente");
    Ok(!b.Entregar(p => { total += p; return true; }) && total == 65, "entrega única");
    b.Iniciar();
    for (int i = 0; i < fps * 4 && b.Ativa; i++) b.Avancar(1f / fps, 7.9f, 0f, false);
    Ok(!b.Ativa && b.Copos == 0 && b.Gorjeta == 0, "corrida longa derrama tudo");
}
{
    Bandeja b = default;
    b.Iniciar();
    b.Avancar(.05f, 4.1f, 0f, false);
    b.Avancar(.05f, -4.1f, 0f, false);
    Ok(b.Risco > .32f && b.Copos == 4, "virada brusca balança a bandeja");
    b.PausarAmostra();
    b.Avancar(.05f, 4.1f, 0f, false);
    Ok(b.Risco < .34f, "retomar não interpreta a amostra antiga como virada");
    b.Avancar(3600, 0f, 8.9f, false);
    Ok(b.Copos == 4 && b.Risco < 1f, "quadro longo não resvala");
    float antes = b.Risco;
    b.Avancar(float.NaN, 10, 10, false);
    b.Avancar(.05f, float.NaN, 1f, true);
    Ok(b.Risco == antes, "valores inválidos são descartados");
    for (int i = 0; i < 120; i++) b.Avancar(1f / 60f, 0, .5f, false);
    Ok(b.Risco == 0f, "caminhar devagar estabiliza sem restaurar copo");
    b.Cancelar();
    Ok(!b.Ativa && b.Copos == 0, "cancelamento não concede gorjeta");
}
foreach (float x in new[] { -119f, -75f })
{
    var baixada = Bandeja.PontoGuia(x, .0f, -32f);
    Ok(baixada.x == x && baixada.y == 1.2f && baixada.z == -40f, "rota em ambos os lados da quadra");
    var meio = Bandeja.PontoGuia(x, 4.2f, -57.5f);
    Ok(meio.x == x && meio.y == 5.55f, "primeiro patamar do Alto");
    var alto = Bandeja.PontoGuia(x, 7.25f, -73.6f);
    Ok(alto == Bandeja.Destino, "as duas vielas alcançam o mirante");
    Ok(Bandeja.Perto(alto, alto.x, alto.y, alto.z, 2.23f), "terminal exato");
    Ok(!Bandeja.Perto(alto, alto.x, .0f, alto.z, 2.23f), "o piso de baixo não entrega");
}
Console.WriteLine($"{testes:N0} verificações da Bandeja do Morro passaram.");
