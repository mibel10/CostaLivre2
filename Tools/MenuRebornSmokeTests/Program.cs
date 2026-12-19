using CostaLivre;

int testes = 0;
void Exigir(bool resultado, string causa)
{
    if (!resultado) throw new InvalidOperationException(causa);
    testes++;
}

var opcoes = new[] { false, true };
foreach (int plataforma in new[] { 0, 1, 2 })
{
    bool android = plataforma == 1, xbox = plataforma == 2;
    foreach (int largura in new[] { 650, 720, 800, 930, 1010, 1280, 1400, 2048, 3090 })
    foreach (int altura in new[] { android ? 558 : 482, 570, 640, 980, 1400 })
    {
        foreach (bool pausa in opcoes)
        {
            bool compacto = android || largura < 1010 || largura < altura * 1.5;
            var area = new FolhaDaOrla(largura, altura, compacto, android, xbox, pausa);
            int margem = pausa || compacto ? 10 : 230;
            int topo = pausa || !compacto ? 10 : android ? 39 : 85;
            int rodape = xbox ? 39 : !pausa && compacto && android ? 66 : 10;
            Exigir(area.X >= margem - .01f && area.Y >= topo - .01f && area.Scale > 0 &&
                area.X + area.Width * area.Scale <= largura - 9.99f &&
                area.Y + area.Height * area.Scale <= altura - rodape + .01f, "área segura das configurações");
            Exigir(area.BodyX + 588 <= area.Width - 16 && area.BodyY + 377 < area.Height - 24,
                "configurações invadem aviso de gravação");
            for (int i = 0; i < 6; i++)
            {
                var a = area.Guia(i);
                Exigir(a.X >= 0 && a.Y >= 60 && a.X + a.Largura <= area.Width &&
                    (a.X + a.Largura < area.BodyX || a.Y + a.Altura < area.BodyY),
                    "guia intercepta cabeçalho ou conteúdo");
                for (int j = 0; j < i; j++)
                {
                    var b = area.Guia(j);
                    Exigir(a.X >= b.X + b.Largura || a.Y >= b.Y + b.Altura, "guias sobrepostas");
                }
            }
        }
        foreach (bool dividido in opcoes)
        foreach (bool principal in opcoes)
        foreach (bool profissoes in opcoes)
        {
            var folha = new CostaControlesHud.FolhaDePausa(largura, altura, android, xbox, principal, dividido, profissoes);
            float lateral = CostaPainelDaOrla.ColunaDePausa(folha, largura, principal);
            float x = folha.X - lateral * folha.Escala * .5f;
            Exigir(x >= 9.99f && x + (lateral + folha.Largura) * folha.Escala <= largura - 9.99f, "limites da pausa");
            Exigir(principal || lateral == 0, "submenus deslocados");
            float ultima = folha.Linha + ((dividido ? 4 : 3) + (profissoes ? 1 : 0)) * folha.Passo;
            if (principal)
                Exigir(folha.Y >= 0 && folha.Y + folha.Altura * folha.Escala <= altura - (xbox ? 39 : 0) &&
                    ultima + folha.Passo <= folha.Altura, "ações de pausa e profissões fora da área segura");
            Exigir(lateral == 0 || ultima > 307 && ultima + folha.Passo <= folha.Altura,
                "história invade o progresso");
        }
        foreach (bool campanha in opcoes)
        foreach (bool garagem in opcoes)
        foreach (bool seletor in opcoes)
        foreach (int linhas in new[] { 4, 5 })
        {
            var capa = new CostaPainelDaOrla.Capa(largura, altura, android, xbox, campanha,
                garagem, seletor, linhas);
            Exigir(capa.X >= 12 && capa.TopoMarca >= 8 && capa.Largura >= 315, "marca/ações cortadas");
            Exigir(capa.Passo >= (android ? 54 : 47) && capa.Y + linhas * capa.Passo <= altura - 71.99f,
                "ações cobrem o aviso");
            Exigir(capa.X + capa.Largura + 12 <= capa.XBilhete && capa.XBilhete + capa.LarguraBilhete <= largura - 23,
                "bilhete sobreposto");
            int alvo = android ? 48 : xbox ? 41 : 33;
            float topoGaragem = altura - (android ? 64 : 40) - 3 * alvo - 10;
            Exigir(capa.YBilhete >= 0 && capa.YBilhete + 153 <= topoGaragem, "bilhete cobre garagem");
            Exigir(!seletor || capa.X + capa.Largura + 12 <= largura - 242, "ações cobrem garagem");
            var historiaDaCapa = CostaPainelDaOrla.ModoDaCapa(capa.X, capa.Largura, false);
            var livreDaCapa = CostaPainelDaOrla.ModoDaCapa(capa.X, capa.Largura, true);
            Exigir(historiaDaCapa.X == capa.X && historiaDaCapa.Largura >= 150f &&
                livreDaCapa.X >= historiaDaCapa.X + historiaDaCapa.Largura + 7.99f &&
                Math.Abs(livreDaCapa.X + livreDaCapa.Largura - capa.X - capa.Largura) < .01f,
                "atalhos da capa sobrepostos ou fora do painel");
            float yDosModos = capa.Y + (linhas == 5 ? capa.Passo : 0f);
            Exigir(yDosModos + 4 * capa.Passo <= altura - 71.99f, "atalho direto invadiu navegação/aviso");
        }
    }
}
foreach (bool servico in opcoes)
foreach (bool online in opcoes)
foreach (bool contrato in opcoes)
foreach (bool historia in opcoes)
{
    var contexto = CostaPainelDaOrla.Pausa(servico, online, contrato, historia);
    Exigir((contexto == CostaPainelDaOrla.Contexto.Servico) == servico, "aviso de perda do serviço");
    Exigir(!online || contexto is CostaPainelDaOrla.Contexto.Servico or CostaPainelDaOrla.Contexto.Online,
        "não mostrar livro solo na rede");
    Exigir(servico || online || !contrato || contexto == CostaPainelDaOrla.Contexto.Contrato, "missão corrente");
    Exigir(servico || online || contrato || (contexto == CostaPainelDaOrla.Contexto.Campanha) == historia, "história ou livre");
}
foreach (double hz in new[] { 0d, -1, 60, 89.94, 90, 120, 135, 144, double.NaN, double.PositiveInfinity })
foreach (int salvo in new[] { 30, 45, 60, 90, 120 })
{
    Exigir(CostaPainelDaOrla.ExibirLimite(salvo, true, hz, salvo), "limite atual fora da grade");
    Exigir(CostaPainelDaOrla.ExibirLimite(30, true, hz, salvo) && CostaPainelDaOrla.ExibirLimite(60, true, hz, salvo),
        "limites básicos ausentes");
    bool ok45 = salvo == 45 || hz is 89.94 or 90 or 135;
    Exigir(CostaPainelDaOrla.ExibirLimite(45, true, hz, salvo) == ok45, $"45 não entrega 45 em {hz} Hz");
    Exigir(CostaPainelDaOrla.ExibirLimite(120, true, hz, salvo) ==
        (salvo == 120 || hz is 120 or 135 or 144), "120 fora da política");
}
for (int total = 2; total <= 6; total++)
{
    float fim = 118f;
    for (int i = 0; i < total; i++)
    {
        var botao = CostaPainelDaOrla.BotaoDoLimite(i, total);
        Exigir(botao.X - fim >= 5.99f && botao.Largura >= 72, "limites sem espaço");
        fim = botao.X + botao.Largura;
    }
    Exigir(Math.Abs(fim - 588) < .01f, "limites não preenchem a linha");
}
foreach (int total in new[] { 1, 8, 9, 10, 11 })
{
    float fim = 73;
    for (int i = 0; i < total; i++)
    {
        var tecla = CostaPainelDaOrla.Tecla(i, total);
        Exigir(tecla.Y >= fim + 3.99f && tecla.Altura >= 21 && tecla.Y + tecla.Altura < 365,
            "remapeamento: última tecla, PTT e limites verticais");
        fim = tecla.Y + tecla.Altura;
    }
}
foreach (bool voltar in opcoes)
foreach (bool confirmacaoNoFoco in opcoes)
foreach (bool capa in opcoes)
foreach (bool atalho in opcoes)
{
    bool deveAtivar = (voltar, confirmacaoNoFoco, capa, atalho) == (false, false, true, true);
    Exigir(CostaPainelDaOrla.AtalhoPrincipal(voltar, confirmacaoNoFoco, capa, atalho) == deveAtivar,
        "confirmar duas vezes ou iniciar a sessão enquanto Voltando");
}
Console.WriteLine($"Menu Reborn: {testes} verificações de regras e geometria, sem renderização Unity.");
