using CostaLivre;
using UnityEngine;
using Campaign = CostaLivre.CostaCampaign;

static class Program
{
    static int checks;
    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        checks++;
    }

    static void TestarRetomadaDeTrajetos()
    {
        var campanha = CostaMareDeVirada.Build();
        var gate = new CostaPassagemDeCarro();
        var antes = new Vector3(-8.5f,0,0);
        var depois = new Vector3(8.5f,0,0);
        Check(!gate.Observar(antes, 3, default, null) && gate.Observar(depois, 3, default, null), "Portão entre quadros");
        Check(!gate.Observar(antes, 4, default, null), "Não une carros diferentes");
        Check(!gate.Observar(new(0,4,0), 4, default, null), "Viaduto não cruza o asfalto");
        Check(!gate.Observar(depois, 4, default, null), "Não une alturas diferentes");
        Check(!gate.Observar(new(-18,0,0), 4, default, null), "Não une teleporte");
        Check(gate.Observar(new(22,0,0), 4, default, new Vector3(20,0,0)), "Desvio disponível");
        Check(!gate.Observar(new(float.NaN,0,0), 4, default, null), "Amostra inválida interrompe o segmento");
        int cronometrados = 0;
        foreach (var no in campanha)
        for (int i = 0; i < (no.stages?.Length ?? 0); ++i)
        {
            var etapa = no.stages[i];
            var trecho = CostaTrechoDaMare.Em(no, i, 0, default);
            trecho.Reiniciar();
            if (etapa.type != Campaign.StageType.DriveGate || etapa.timeLimit <= 0f)
            {
                Check(!trecho.Partida.HasValue && !trecho.Aguardando, "Retomada comum inalterada");
                continue;
            }
            cronometrados++;
            Check(Campaign.TryPoint(no.stages[i - 1].anchor, out var anterior), "Portão de partida conhecido");
            Check(Campaign.TryPoint(etapa.anchor, out var final), "Portão de destino conhecido");
            Check(trecho.Partida.HasValue && CostaJobs.Near(trecho.Partida.Value, anterior, .01f), "Não nasce na chegada");
            Check(trecho.AguardarLargada(final, true) && trecho.Aguardando, "Atalho direto à chegada não inicia");
            Check(trecho.AguardarLargada(anterior, false) && trecho.Aguardando, "Sem prazo enquanto busca outro carro");
            Check(trecho.AguardarLargada(anterior, true) && !trecho.Aguardando, "A largada não gasta o quadro anterior");
            Check(!trecho.AguardarLargada(anterior, false), "Sair do carro depois da largada não pausa o prazo");
            trecho.Reiniciar();
            Check(trecho.Aguardando, "Outra tentativa exige uma nova passagem");
        }
        Check(cronometrados == 3, "Dois trechos na oficina e um na interceptação");
        var finalista = campanha.Single(no => no.id == "mare_15");
        int acesso = finalista.stages[0].alternateFlag;
        Check(Campaign.TryPoint(finalista.stages[0].transfer, out var ponte), "Atalho da ponte localizado");
        var pelaPonte = CostaTrechoDaMare.Em(finalista, 1, acesso, ponte);
        var semPiloto = CostaTrechoDaMare.Em(finalista, 1, 0, ponte);
        Check(pelaPonte.Partida.HasValue && CostaJobs.Near(pelaPonte.Partida.Value, ponte, .01f), "Retoma o atalho usado");
        Check(semPiloto.Partida.HasValue && !CostaJobs.Near(semPiloto.Partida.Value, ponte, .01f), "Sem piloto não desbloqueia atalho");
        Check(!CostaTrechoDaMare.Em(finalista, -1, 0, ponte).Partida.HasValue &&
            !CostaTrechoDaMare.Em(finalista, 40, 0, ponte).Partida.HasValue, "Índice inválido não cria largada");
    }

    static void TestarReplays()
    {
        var grafo = Campaign.Load(mareDeVirada: true);
        for (int caminho = 0; caminho < 16; caminho++)
        {
            var conta = new CostaLedger.Account();
            var banco = new CostaLedger();
            int bifurcacoes = 0;
            var anteriores = new List<(int flags, int saldo)>();
            for (int i = 0; i < 16; i++)
            {
                var no = grafo.Current(conta.campaign);
                anteriores.Add((conta.campaign?.flags ?? 0, conta.cash));
                int escolha = no.choices.Length == 1 ? 0 : (caminho >> bifurcacoes++) & 1;
                Check(Campaign.ChoicePoint(no, out var pos), "Decisão válida");
                var prova = new Campaign.CompletionProof(conta.campaign, no.id);
                var ponto = new CostaCheckpoint { node = no.id, position = pos };
                banco.FailWrite = true;
                Check(!grafo.TryAdvance(banco, conta, escolha, no.id, 0, pos, false, null, snapshot: ponto, proof: prova)
                    && conta.cash == anteriores[i].saldo && banco.Writes == i, "Falha de gravação não credita");
                banco.FailWrite = false;
                Check(grafo.TryAdvance(banco, conta, escolha, no.id, 0, pos, false, null, snapshot: ponto, proof: prova)
                    && banco.Writes == i + 1, "Uma nova tentativa grava uma vez");
            }
            var principal = conta.campaign;
            int saldo = conta.cash;
            Check(bifurcacoes == 4 && principal.node == "mare_final", "Quatro decisões válidas até o fim");
            int ordem = 0;
            foreach (var no in grafo.CompletedMissions(principal))
            {
                var replay = grafo.ParaReplay(principal, no.id);
                Check(replay?.node == no.id && replay.flags == anteriores[ordem].flags &&
                    replay.decisions.Length == ordem && replay.execution == null,
                    "O replay parte do histórico anterior à decisão");
                Check(Campaign.ChoicePoint(no, out var pos), "Retorno ao marco de escolha");
                var prova = new Campaign.CompletionProof(replay, no.id);
                var ponto = new CostaCheckpoint { node = no.id, position = pos };
                Check(!grafo.TryAdvance(banco, conta, 0, no.id, 0, pos, false, null, snapshot: ponto, proof: prova)
                    && conta.cash == saldo && banco.Writes == 16 && ReferenceEquals(conta.campaign, principal),
                    "A prova do replay não tem acesso ao progresso ou ao saldo principal");
                ordem++;
            }
            Check(ordem == 16, "Todos os capítulos são repetíveis");
            Check(grafo.ParaReplay(principal, "mare_final") == null, "Final sem missão não abre replay");
        }
    }

    static void TestarMare()
    {
        Check(Campaign.TryPoint("mare_foto_pier", out var foto), "Ponto da foto");
        Check(Campaign.TryPoint("mare_alvo_pier", out var alvo), "Carga da foto");
        float cruzamento = (24.7f - foto.x) / (alvo.x - foto.x);
        float zNoPortao = foto.z + (alvo.z - foto.z) * cruzamento;
        Check(foto.x < 24.7f && alvo.x > 24.7f && Math.Max(foto.z, alvo.z) < 21.75f &&
            zNoPortao is > 10.5f and < 13.5f, "A linha central da foto cruza o vão e não a mureta");
        Check(CostaMareDeVirada.Enquadrada(new(.5f,.5f,12f)), "Carga no centro da câmera");
        foreach (Vector3 invalida in new Vector3[] { new(.5f,.5f,-1f), new(.5f,.5f,56f),
            new(.08f,.4f,8f), new(.6f,1.2f,8f), new(float.NaN,.5f,8f), new(.5f,.5f,float.PositiveInfinity) })
            Check(!CostaMareDeVirada.Enquadrada(invalida), "Carga fora do enquadramento ou atrás da câmera");
        var etapasComCarro = new Campaign.Node { stages = new[]{
            new Campaign.Stage { type = Campaign.StageType.DriveGate, vehicleId = CostaVehicle.VentoIndex },
            new Campaign.Stage { type = Campaign.StageType.DriveGate, vehicleId = -1 },
            new Campaign.Stage { type = Campaign.StageType.LootCollect, vehicleId = CostaVehicle.VentoIndex },
            null } };
        for (int i = 0; i < 4; ++i)
            Check(CostaCampaignExecution.VeiculoDaEtapa(etapasComCarro, i) == (i == 0 ? CostaVehicle.VentoIndex : -1),
                "Só a travessia obrigatória restaura o Vento");
        foreach (var token in new[] { CostaMareDeVirada.Duelo, CostaMareDeVirada.Show, CostaMareDeVirada.Frete, null })
        foreach (var venceu in new[] { false, true })
        foreach (var resultado in new[] { false, true })
        for (int troca = 0; troca <= 6; troca++)
        {
            CostaEntradaDePalco ingresso = default;
            ingresso.Abrir("solo", 3, token);
            Check(!ingresso.Consumir("solo", 3, token), "Não antecipa resultado");
            ingresso.Fechar(troca == 1 ? "retry" : "solo", troca == 2 ? 4 : 3,
                troca == 3 ? "outro" : token, resultado, venceu);
            bool aceita = troca == 0 && resultado && (token == CostaMareDeVirada.Show ||
                token == CostaMareDeVirada.Duelo && venceu);
            Check(ingresso.Consumir(troca == 4 ? "replay" : "solo", troca == 5 ? 4 : 3, troca == 6 ? "outro" : token)
                == aceita, "Execução, etapa e desafio devem coincidir");
            Check(!ingresso.Consumir("solo", 3, token), "Resultado nunca reaproveitado");
        }
        Check(CostaPlanoDoCais.Cruzou(-8.1f, 0, 8.1f, 0, 0, 0), "Marco cruzado entre quadros");
        Check(!CostaPlanoDoCais.Cruzou(-12, 0, 12, 0, 0, 0), "Salto de posição não credita trajeto");
        Check(!CostaPlanoDoCais.Cruzou(-8, 9, 8, 9, 0, 0), "Fora da avenida");
        Check(CostaPlanoDoCais.Cruzou(0, 8, 0, 8, 0, 0), "Limite parado");
        Check(!CostaPlanoDoCais.Cruzou(float.NaN, 0, 0, 0, 0, 0), "Posição inválida");
        Check(!CostaPlanoDoCais.Encerrar(.65f, true) && CostaPlanoDoCais.Encerrar(.651f, true),
            "Protege a entrada do cais sem bloquear o atalho");
        Check(CostaPlanoDoCais.Encerrar(float.NaN, false), "Relógio inválido devolve a câmera");
        foreach (int hz in new[] { 15, 30, 45, 60, 120 })
        {
            float anterior = 0f; int fala = 0;
            for (int i = 0; i <= hz * 9; ++i)
            {
                float t = (float)i / hz, agora = CostaPlanoDoCais.Avanco(t, .8f, 6.4f);
                Check(agora >= anterior && agora <= 1f, "Movimento sem recuo");
                int legenda = CostaPlanoDoCais.Fala(t);
                Check(legenda >= fala && legenda <= fala + 1, "Legenda em ordem");
                anterior = agora; fala = legenda;
            }
            Check(anterior == 1f && fala == 2, "Plano final alcançado");
            float decorrido = 0;
            int quadros = 0;
            while (!CostaPlanoDoCais.Encerrar(decorrido, false) && ++quadros <= 9 * hz)
                decorrido += 1f / hz;
            Check(decorrido >= CostaPlanoDoCais.Duracao && decorrido <= CostaPlanoDoCais.Duracao + 1.01f / hz,
                "A saída natural não depende do botão ou da frequência de atualização");
        }
        var graph = Campaign.Load(mareDeVirada: true);
        Check(graph.Current(null).id == "mare_01", "Campanha nova no solo");
        Check(Campaign.Load().Current(null).id == CostaCampaignDefinition.MareBaixa, "Campanha de rede intacta");
        Check(graph.Current(new Campaign.Progress { node = "m2_divida_sangue" }).id == "m2_divida_sangue", "Save antigo continua");
        var audit = graph.AuditarEscolhas();
        Check(audit.bloqueio == null && audit.finais == 16, $"Escolhas novas alcançam final: {audit}");
        var conta = new CostaLedger.Account();
        var banco = new CostaLedger();
        int total = 0;
        for (int i = 1; i <= 16; i++)
        {
            var no = graph.Current(conta.campaign);
            Check(no.id == $"mare_{i:00}" && no.stages.Length > 0, "Ordem dos capítulos");
            foreach (var stage in no.stages)
            {
                Check(Campaign.TryPoint(stage.anchor, out _), "Marco " + stage.anchor);
                Check(!string.IsNullOrEmpty(stage.pt) && !string.IsNullOrEmpty(stage.en), "Texto localizado");
                if (stage.transfer != null && stage.type is Campaign.StageType.DriveGate or Campaign.StageType.Photograph)
                    Check(Campaign.TryPoint(stage.transfer, out _), "Destino adicional");
                total++;
            }
            Check(Campaign.ChoicePoint(no, out var pos), "Validar destino de conclusão");
            var snap = new CostaCheckpoint { position = pos, node = no.id };
            var proof = new Campaign.CompletionProof(conta.campaign, no.id);
            Check(!graph.TryAdvance(banco, conta, 0, no.id, 0, pos, false, null, snapshot: snap), "Sem prova não avança");
            Check(graph.TryAdvance(banco, conta, 0, no.id, 0, pos, false, null, snapshot: snap, proof: proof), "Avança o capítulo " + i);
            Check(!graph.TryAdvance(banco, conta, 0, no.id, 0, pos, false, null, snapshot: snap, proof: proof), "Não duplica prêmio");
        }
        Check(graph.Current(conta.campaign).id == "mare_final" && graph.PorcentagemPrincipal(conta.campaign) == 100, "Final alcançado");
        Check(graph.CompletedMissions(conta.campaign).Count() == 16 && banco.Writes == 16, "Diário e histórico");
        Check(total >= 48, "Encadeamento completo");
        Console.WriteLine($"Maré de Virada: {total} etapas e {audit.finais} desfechos do grafo.");
    }

    static void Main() { TestarRetomadaDeTrajetos(); TestarReplays(); TestarMare(); Console.WriteLine($"Maré de Virada: {checks} verificações puras."); }
}
