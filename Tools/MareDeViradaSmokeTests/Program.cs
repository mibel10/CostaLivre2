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
        // Exercita a compatibilidade do trecho legado sem reinstalar um capítulo retirado.
        var finalista = new Campaign.Node { id = "mare_15", stages = new[]
        {
            new Campaign.Stage { type = Campaign.StageType.DriveGate, anchor = "mare_circuito_a",
                transfer = "mare_circuito_c", alternateFlag = 16 },
            new Campaign.Stage { type = Campaign.StageType.DriveGate, anchor = "mare_circuito_b", timeLimit = 55f }
        }};
        Check(!CostaTrechoDaMare.Em(finalista, 0, 0, default).Partida.HasValue, "Sem largada anterior");
        var trecho = CostaTrechoDaMare.Em(finalista, 1, 0, default);
        trecho.Reiniciar();
        Check(Campaign.TryPoint(finalista.stages[0].anchor, out var anterior), "Portão de partida conhecido");
        Check(Campaign.TryPoint(finalista.stages[1].anchor, out var final), "Portão de destino conhecido");
        Check(trecho.Partida.HasValue && CostaJobs.Near(trecho.Partida.Value, anterior, .01f), "Não nasce na chegada");
        Check(trecho.AguardarLargada(final, true) && trecho.Aguardando, "Atalho direto à chegada não inicia");
        Check(trecho.AguardarLargada(anterior, false) && trecho.Aguardando, "Sem prazo enquanto busca outro carro");
        Check(trecho.AguardarLargada(anterior, true) && !trecho.Aguardando, "A largada não gasta o quadro anterior");
        Check(!trecho.AguardarLargada(anterior, false), "Sair do carro depois da largada não pausa o prazo");
        trecho.Reiniciar();
        Check(trecho.Aguardando, "Outra tentativa exige uma nova passagem");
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
        var audit = grafo.AuditarEscolhas();
        Check(audit.bloqueio == null, "Escolhas sem bloqueios");
        Check(grafo.Current(null).id == "cl2_01" && Campaign.Load().Current(null).id == "cl2_01",
            "Mapa único das cargas solo e online");
        int finais = 0;
        var destinos = new HashSet<string>();
        for (int caminho = 0; caminho < 32; caminho++)
        {
            var conta = new CostaLedger.Account();
            var banco = new CostaLedger();
            int bifurcacoes = 0;
            var anteriores = new List<(int flags, int saldo)>();
            for (int i = 0; i < 16; i++)
            {
                var no = grafo.Current(conta.campaign);
                anteriores.Add((conta.campaign?.flags ?? 0, conta.cash));
                Check(no.id == $"cl2_{i+1:00}" && no.stages.Length > 0, "Ordem dos capítulos");
                foreach (var etapa in no.stages)
                {
                    Check(Campaign.StagePoint(no, etapa, out _), "Posição de " + no.id);
                    Check(!string.IsNullOrEmpty(etapa.pt) && !string.IsNullOrEmpty(etapa.en), "Texto localizado");
                }
                int[] opcoes = Enumerable.Range(0, no.choices.Length)
                    .Where(k => Campaign.Available(no.choices[k], conta.campaign)).ToArray();
                Check(opcoes.Length != 0, "Existe uma saída");
                int escolha = i is 1 or 5 ? 0 : i != 15 && opcoes.Length == 2 ? opcoes[(caminho >> bifurcacoes++) & 1] : opcoes[0];
                Check(Campaign.ChoicePoint(no, out var pos), "Decisão válida");
                var prova = new Campaign.CompletionProof(conta.campaign, no.id);
                var ponto = new CostaCheckpoint { node = no.id, position = pos };
                var estado = conta.campaign;
                Check(!grafo.TryAdvance(banco, conta, escolha, no.id, 0, pos, false, null, snapshot: ponto),
                    "Sem prova não avança");
                if (i == 15)
                {
                    finais += opcoes.Length;
                    foreach (int proibida in Enumerable.Range(0, no.choices.Length).Except(opcoes))
                        Check(!grafo.TryAdvance(banco, conta, proibida, no.id, 0, pos, false, null, snapshot: ponto, proof: prova),
                            "Não concede um desfecho indisponível");
                }
                banco.FailWrite = true;
                Check(!grafo.TryAdvance(banco, conta, escolha, no.id, 0, pos, false, null, snapshot: ponto, proof: prova)
                    && ReferenceEquals(estado, conta.campaign) && conta.cash == anteriores[i].saldo && banco.Writes == i, "Falha de gravação não credita");
                banco.FailWrite = false;
                Check(grafo.TryAdvance(banco, conta, escolha, no.id, 0, pos, false, null, snapshot: ponto, proof: prova)
                    && banco.Writes == i + 1, "Uma nova tentativa grava uma vez");
                int pago = conta.cash;
                Check(!grafo.TryAdvance(banco, conta, escolha, no.id, 0, pos, false, null, snapshot: ponto, proof: prova)
                    && conta.cash == pago && banco.Writes == i + 1, "Reenvio não paga de novo");
            }
            var principal = conta.campaign;
            int saldo = conta.cash;
            destinos.Add(principal.node);
            Check(bifurcacoes == 5 && grafo.Current(principal).ending != 0 &&
                grafo.PorcentagemPrincipal(principal) == 100, "Cinco decisões válidas até o fim");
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
            Check(grafo.ParaReplay(principal, principal.node) == null, "Final sem missão não abre replay");
        }
        Check(finais == audit.finais && destinos.SetEquals(new[] { "cl2_liberdade", "cl2_imperio", "cl2_queda" }),
            "Os três desfechos são atingíveis e todas as saídas foram contadas");
        Console.WriteLine($"O Preço da Liberdade: 32 rotas, {finais} combinações com desfecho, {destinos.Count} finais.");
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
    }

    static void Main() { TestarRetomadaDeTrajetos(); TestarReplays(); TestarMare(); Console.WriteLine($"Compatibilidade e replay: {checks} verificações puras."); }
}
