using System;
using System.Collections.Generic;
using Despacho = CostaLivre.CostaDespachoDeCalado;

int testes = 0;
void Ok(bool certo, string caso)
{
    testes++;
    if (!certo) throw new Exception(caso);
}

List<(int caixa, Despacho.Direcao direcao)> Resolver(int nivel)
{
    int Empacotar(int a, int b, int c) => a | (b << 5) | (c << 10);
    int inicio = Empacotar(Despacho.Comeco(nivel,0), Despacho.Comeco(nivel,1), Despacho.Comeco(nivel,2));
    int fim = Empacotar(Despacho.Alvo(nivel,0), Despacho.Alvo(nivel,1), Despacho.Alvo(nivel,2));
    var visitados = new Dictionary<int, (int anterior, int caixa, Despacho.Direcao direcao)> { [inicio] = (-1,-1,default) };
    var fila = new Queue<int>(); fila.Enqueue(inicio);
    while (fila.Count > 0)
    {
        int pacote = fila.Dequeue();
        if (pacote == fim)
        {
            var passos = new List<(int, Despacho.Direcao)>();
            while (pacote != inicio)
            {
                var passo = visitados[pacote];
                passos.Add((passo.caixa, passo.direcao)); pacote = passo.anterior;
            }
            passos.Reverse();
            return passos;
        }
        for (int caixa=0; caixa<3; ++caixa)
        for (int i=0; i<4; ++i)
        {
            Despacho.Direcao d = (Despacho.Direcao)i;
            int cel = (pacote >> (5*caixa)) & 31;
            int novo = Despacho.Vizinho(cel,d), atras = Despacho.Vizinho(cel,(Despacho.Direcao)(i ^ 1));
            bool Ocupado(int casa) => casa == (pacote & 31) || casa == ((pacote >> 5) & 31) || casa == (pacote >> 10) ||
                casa == Despacho.Mureta(nivel,0) || casa == Despacho.Mureta(nivel,1) || casa == Despacho.Mureta(nivel,2);
            if (novo < 0 || Ocupado(novo) || atras >= 0 && Ocupado(atras)) continue;
            int estado = pacote & ~(31 << (5*caixa)) | (novo << (5*caixa));
            if (visitados.TryAdd(estado,(pacote,caixa,d))) fila.Enqueue(estado);
        }
    }
    throw new Exception($"Sem solução para {nivel}");
}
List<(int caixa, Despacho.Direcao direcao)>[] solucoes = { Resolver(0), Resolver(1), Resolver(2) };
Ok(solucoes[0].Count == 6 && solucoes[1].Count == 9 && solucoes[2].Count == 12, "três soluções mínimas calculadas");
Ok(solucoes[0].Count + solucoes[1].Count + solucoes[2].Count == Despacho.Otimo, "ouro cabe em 27");
Ok(Despacho.Vizinho(5, Despacho.Direcao.Leste) == -1 && Despacho.Vizinho(6, Despacho.Direcao.Oeste) == -1, "não passar para a linha vizinha");

foreach (int extras in new[] { 0, 1, 2, 5 })
{
    Despacho d = new();
    d.Iniciar();
    for (int n = 0; n < 3; ++n)
    {
        Ok(d.Nivel == n && d.Estado == Despacho.Fase.Manobra && !d.PodeDesfazer, "lote limpo");
        Ok(!d.Proximo() && !d.Creditar(_ => true), "não pular fase ou creditar cedo");
        Ok(!d.Empurrar(-1, Despacho.Direcao.Leste, _ => true), "caixa inválida");
        Ok(!d.Empurrar(0, (Despacho.Direcao)77, _ => true), "direção inválida");
        for (int e = 0; e < extras; e++)
        {
            var passo = solucoes[n][0];
            int antes = d.Posicao(passo.caixa), acoes = d.Acoes;
            Ok(!d.Empurrar(passo.caixa, passo.direcao, _ => false), "não empurrar sobre ocupante dinâmico");
            Ok(d.Acoes == acoes && d.Posicao(passo.caixa) == antes, "ocupante não move nem conta");
            Ok(d.Empurrar(passo.caixa, passo.direcao, _ => true), "empurrão livre");
            int depois = d.Posicao(passo.caixa);
            Ok(depois != antes && d.PodeDesfazer, "pilha de undo");
            Ok(!d.Desfazer(_ => false) && d.Posicao(passo.caixa) == depois, "undo respeita ocupação");
            Ok(d.Desfazer(_ => true) && d.Posicao(passo.caixa) == antes, "undo recupera a posição");
            Ok(d.Acoes == acoes+2 && !d.PodeDesfazer, "undo é um movimento, não apaga o custo");
        }
        foreach (var passo in solucoes[n])
            Ok(d.Empurrar(passo.caixa, passo.direcao, _ => true), "aplicar passo mínimo real");
        for (int caixa=0; caixa<3; ++caixa)
            Ok(d.Posicao(caixa) == Despacho.Alvo(n, caixa), "letra certa na vaga");
        Ok(!d.Desfazer(_ => true), "fim de lote não reabre a fase");
        if (n<2) Ok(d.Estado == Despacho.Fase.Mesa && d.Proximo(), "só mesa avança para próximo lote");
    }
    int pontos = extras == 0 ? 160 : extras == 1 ? 110 : 70;
    Ok(d.Acoes == Despacho.Otimo + extras*6 && d.Premio == pontos, "custo e medalha");
    Ok(d.Estado == Despacho.Fase.Premio && !d.Proximo(), "último lote");
    Ok(!d.Creditar(_ => false) && d.Ativo, "falha de save mantém a recompensa");
    int total = 0;
    Ok(d.Creditar(v => { total += v; return true; }), "confirma recompensa");
    Ok(!d.Creditar(v => { total += v; return true; }) && total == pontos, "não duplica recompensa");
}
{
    var d = new Despacho(); d.Iniciar();
    for (int i = 0; i < 80; i++)
        Ok(d.Empurrar(2, (i & 1) == 0 ? Despacho.Direcao.Leste : Despacho.Direcao.Oeste, _ => true),
            "histórico circular admite mais de 64 movimentos");
    for (int i = 0; i < 64; i++) Ok(d.Desfazer(_ => true), "64 ações ainda desfeitas");
    Ok(!d.Desfazer(_ => true) && d.Posicao(2) == 21, "histórico para no limite sem corromper");
    d.Encerrar();
    Ok(!d.Ativo && d.Acoes == 0, "cancelamento");
}
Console.WriteLine($"{testes:N0} verificações do Despacho de Calado passaram.");
