using CostaLivre;
using static CostaLivre.CostaHeistPlan;
using UnityEngine;
using C = CostaLivre.CostaCampaign;
using Exec = CostaLivre.CostaCampaignExecution;

var dir = Path.Combine(Path.GetTempPath(), "cl2-liberdade-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(dir);
try
{
    string path = Path.Combine(dir, "livro");
    var antigo = new CostaLedger.Account
    {
        key = "solo", cash = 9172, personal = 661, business = 400, properties = 3,
        ownedVehicles = 9, activeGarageVehicle = 3, soloMigrated = true,
        soloBag = new int[CostaBag.Catalog.Length], completedJobs = 81, estiloCasa = 3,
        campaign = new() { node = "m2_divida_sangue", decisions = new[] { "c1_lia" } },
        checkpoint = new() { node = "m2_divida_sangue", position = new(-32,0,64) },
        retomadaLivre = new() { node = CostaCheckpoint.Livre, position = new(-44,0,75) }
    };
    antigo.mods[3] = 193; antigo.soloBag[1] = 2;
    File.WriteAllText(path, JsonUtility.ToJson(new Livro { version = 1, accounts = new[] { antigo } }));
    string backup = null;
    for (int i = 0; i < 3; i++)
    {
        var livro = new CostaLedger(path);
        var a = livro.ContaSoloExistente;
        Check(livro.Disponivel && a != null && a.versaoNarrativa == 1, "livro carregado");
        Check(a.campaign == null && a.checkpoint == null && a.retomadaLivre.position.x == -44, "somente narrativa reinicia");
        Check(a.personal == 661 && a.cash == 9172 && a.business == 400 && a.properties == 3 &&
            a.ownedVehicles == 9 && a.mods[3] == 193 && a.activeGarageVehicle == 3 && a.soloBag[1] == 2 &&
            a.completedJobs == 81 && a.estiloCasa == 3 && a.history.Length == 0, "patrimônio preservado");
        backup ??= a.narrativaAnterior;
        var lido = JsonUtility.FromJson<Arquivo>(backup);
        Check(lido.ativa.node == antigo.campaign.node && lido.ativa.decisions.SequenceEqual(antigo.campaign.decisions) &&
            lido.ponto.position.x == -32 && backup == a.narrativaAnterior, "backup legível e estável");
        Check(livro.SaveSolo(a), "persistir geração");
    }
    Console.WriteLine("Livro: migração de cópia antiga e duas reaberturas sem perda ou pagamento, com backup legível.");
    for (int ultima = 0; ultima < 2; ultima++)
    {
        string temporario = Path.Combine(dir, $"leitura-incerta-{ultima}");
        var origem = new CostaLedger(temporario);
        var solo = origem.Get("solo", 100);
        origem.MigrateSolo(solo, 0, 0, 0, new int[CostaBag.Catalog.Length]);
        Check(origem.SaveSolo(solo, 1) && origem.SaveSolo(solo, 2), "duas gerações para reabertura");
        if (ultima == 0) Check(origem.SaveSolo(solo, 4), "inverter slot da geração mais recente");
        int saldo = solo.cash;
        byte[] bytes = File.ReadAllBytes(temporario + "." + ultima);
        CostaLedger fechado;
        using (var trava = new FileStream(temporario + "." + ultima, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            fechado = new CostaLedger(temporario);
        Check(!fechado.Disponivel && fechado.LeituraInsegura && fechado.ContaSoloExistente == null,
            "nenhum fallback antigo é aberto para jogar");
        var tentativa = fechado.Get("solo");
        Check(!fechado.SaveSolo(tentativa, 9) && File.ReadAllBytes(temporario + "." + ultima).SequenceEqual(bytes),
            "a instância antiga não grava quando o arquivo volta a ficar legível");
        var reaberto = new CostaLedger(temporario);
        var salvo = reaberto.ContaSoloExistente;
        Check(reaberto.Disponivel && !reaberto.LeituraInsegura && salvo.cash == saldo &&
            reaberto.SaveSolo(salvo, 9) && new CostaLedger(temporario).ContaSoloExistente.cash == saldo + 9,
            "reabertura integral retoma a geração mais recente e permite gravar");
    }
    Console.WriteLine("Livro: abertura bloqueada por E/S, duas orientações de slot e nova sessão com saldo preservado.");
    string arquivoRecibo = Path.Combine(dir, "servico-duravel.json");
    var livroCheio = new CostaLedger(arquivoRecibo);
    var contaCheia = livroCheio.Get("servico-duravel", CostaLedger.Limit);
    var recibo = livroCheio.RegistrarServico(contaCheia, 50, 0f, evento: true);
    Check(recibo != null && !recibo.Pago, "mantém o prêmio pendente com a carteira cheia");
    var livroReaberto = new CostaLedger(arquivoRecibo);
    var contaReaberta = livroReaberto.Get("servico-duravel");
    Check(livroReaberto.TemPagamentoServico(contaReaberta, evento: true),
        "recupera o recebível após reabrir o ledger");
    Check(livroReaberto.Apply(contaReaberta, CostaLedger.Operation.Deposit, 100),
        "abre espaço na carteira para o crédito");
    livroReaberto.ProcessarServicos(4f);
    var livroPago = new CostaLedger(arquivoRecibo);
    var contaPaga = livroPago.Get("servico-duravel");
    livroPago.ProcessarServicos(8f);
    Check(contaPaga.cash == CostaLedger.Limit - 50 &&
        !livroPago.TemPagamentoServico(contaPaga, evento: true),
        "publica saldo e baixa do recebível na mesma geração");

    string balsa = Path.Combine(dir, "balsa");
    var arquivoBalsa = new CostaArquivoTransacional(balsa);
    arquivoBalsa.Ler(bytes => bytes);
    bool blocoBalsa = false;
    var livroBalsa = new CostaLedger(balsa, bytes => !blocoBalsa && arquivoBalsa.Gravar(bytes));
    var umBalsa = livroBalsa.Get("balsa-um");
    var doisBalsa = livroBalsa.Get("balsa-dois");
    int antesUm = umBalsa.cash, antesDois = doisBalsa.cash;
    blocoBalsa = true;
    Check(!livroBalsa.ConcluirBalsa(new[] { umBalsa, doisBalsa }) && !umBalsa.ultimaBalsaConcluida &&
        !doisBalsa.ultimaBalsaConcluida && umBalsa.cash == antesUm && doisBalsa.cash == antesDois,
        "falha do livro conserva o estado de ambos os participantes");
    blocoBalsa = false;
    Check(livroBalsa.ConcluirBalsa(new[] { umBalsa, doisBalsa }), "conclusão da balsa gravada em uma operação");
    var relidoBalsa = new CostaLedger(balsa);
    umBalsa = relidoBalsa.Get("balsa-um");
    doisBalsa = relidoBalsa.Get("balsa-dois");
    Check(relidoBalsa.ConcluirBalsa(new[] { umBalsa, doisBalsa }) &&
        umBalsa.ultimaBalsaConcluida && doisBalsa.ultimaBalsaConcluida &&
        umBalsa.cash == antesUm + CostaLedger.PremioBalsa && doisBalsa.cash == antesDois + CostaLedger.PremioBalsa &&
        umBalsa.history.Length == 1 && doisBalsa.history.Length == 1 &&
        umBalsa.history[0].id == doisBalsa.history[0].id,
        "repetição após reabrir conserva um recibo compartilhado");
    Console.WriteLine("Última Balsa: gravação atômica, rollback e prêmio único confirmados no ledger reaberto.");

    var campanha = C.Load();
    OndaCurtaTests.Run(campanha, dir);
    MareDeTintaTests.Run(campanha, dir);
    var auditoria = campanha.AuditarEscolhas();
    Check(auditoria.bloqueio == null, auditoria.bloqueio);
    int passos = 0, migrados = 0, gravados = 0, fugas = 0, terminais = 0, radios = 0;
    var resultados = new Dictionary<string, int>();
    for (int numero = 1; numero <= 16; numero++)
    {
        var node = campanha.Current(new C.Progress { node = $"cl2_{numero:00}" });
        Check(node.avancoAutomatico == (node.choices.Length == 1) && node.stages[^1].type == C.StageType.KeyChoice, "encontro e política de escolha: " + node.id);
        fugas += node.stages.Count(e => e.type == C.StageType.EscapePolice);
        for (int i = 0; i < node.stages.Length; i++)
            if (node.stages[i].terminal)
            {
                if (Exec.RadioDoGrandeGolpe(node.id, i)) radios++;
                else terminais++;
            }
        bool reformulado = numero is 1 or 6 or 11 or 13;
        var antigas = node.stages.Where(e => !e.inserida).ToArray();
        for (int i = 0; i <= antigas.Length; i++)
        {
            var original = new Exec.State
            {
                node = node.id, stage = i, runId = Guid.NewGuid().ToString("N"),
                outcome = i == antigas.Length ? Exec.Outcome.Ready : Exec.Outcome.Active,
                targetVehicle = Exec.RequiredVehicle(node), elapsed = i == antigas.Length ? 0 : 2
            };
            var convertido = Exec.AtualizarEtapas(original, node);
            Check(original.edicao == 0 && original.stage == i && Exec.Valid(convertido, node) &&
                convertido.runId == original.runId && convertido.edicao == 3 &&
                (i == antigas.Length ? convertido.stage == node.stages.Length :
                    reformulado ? convertido.stage == 0 : node.stages[convertido.stage] == antigas[i]), "checkpoint antigo " + node.id);
            Check(ReferenceEquals(convertido, Exec.AtualizarEtapas(convertido, node)), "migração não pode ser repetida");
            migrados++;
        }
    }
    // O mesmo índice bruto representa objetivos diferentes nas duas branches.
    // Ambos os estados retomam o objetivo gravado sem editar a origem.
    foreach (var (id, edicao, indice, ancora) in new[]
    {
        ("cl2_01", 1, 1, "curva_taxi"), ("cl2_01", 2, 1, "entrada_eletronicos"),
        ("cl2_06", 1, 0, "curva_oficina"), ("cl2_06", 2, 1, "terminal_escritorio_2"),
        ("cl2_11", 1, 0, "lista_hotel"), ("cl2_11", 2, 3, "terminal_hotel"),
        ("cl2_13", 1, 2, "divisa_vice"), ("cl2_13", 2, 4, "enfermaria_hospital"),
    })
    {
        var no = campanha.Current(new C.Progress { node = id });
        var anterior = new Exec.State { node = id, edicao = edicao, stage = indice, runId = Guid.NewGuid().ToString("N") };
        var atual = Exec.AtualizarEtapas(anterior, no);
        Check(Exec.Valid(atual, no) && no.stages[atual.stage].anchor == ancora &&
            anterior.stage == indice && anterior.edicao == edicao, $"integração: {id} edição {edicao}");
    }
    Check(fugas == 11 && terminais == 5 && radios == 1,
        $"fugas da Reborn, cinco terminais e rádio separado ({fugas}, {terminais}, {radios})");
    for (int rota = 0; rota < 2; rota++)
    {
        string slot = Path.Combine(dir, "rota-" + rota);
        var livro = new CostaLedger(slot);
        var a = livro.Get("solo");
        for (int numero = 1; numero <= 16; numero++)
        {
            var proximo = campanha.Current(a.campaign);
            Check(proximo.id == $"cl2_{numero:00}", "sequência de capítulos");
            var exec = new Exec(proximo);
            for (int i = 0; i < proximo.stages.Length; ++i)
            {
                var etapa = proximo.stages[i];
                Check(C.StagePoint(proximo, etapa, out var ponto), "sem marco");
                void Atualizar(Vector3 onde, int veiculo = -1, bool usar = false, int alerta = 0, bool escolta = false,
                    bool agachar = false, float velocidade = 0f, Vector3? comboio = null)
                {
                    var ator = new Exec.Observation(onde, veiculo, velocidade, 100, alerta, true, false, agachar);
                    exec.Step(ator, a.campaign, .1f, usar, p => p, (_, _) => true, null, escolta, comboio);
                }
                if (!Exec.Habilitada(proximo, etapa, a.campaign))
                    Atualizar(Vector3.zero);
                else if (etapa.type == C.StageType.DriveGate)
                {
                    if ((numero == 1 || numero == 8) && rota % 2 == 0)
                        Check(C.TryPoint(etapa.transfer, out ponto), "desvio");
                    Atualizar(ponto, etapa.vehicleId + 1, velocidade: 7);
                    Atualizar(ponto, etapa.vehicleId, velocidade: 0);
                    Check(exec.Data.stage == i, "não vale surgir no portão/usar outro carro");
                    Atualizar(ponto + Vector3.back * 11, etapa.vehicleId, velocidade: 8);
                    Atualizar(ponto, etapa.vehicleId, velocidade: 8);
                }
                else if (etapa.type == C.StageType.EscapePolice)
                {
                    Atualizar(ponto);
                    Check(exec.Data.stage == i, "fuga precisa de perseguição");
                    Atualizar(ponto, alerta: 2);
                    Atualizar(ponto);
                }
                else if (etapa.type == C.StageType.CombatEliminate)
                {
                    if (numero == 3)
                    {
                        Atualizar(Vector3.zero);
                        Check(exec.Data.elapsed == 0 && exec.Data.deadlineUtc == 0, "o prazo do resgate não corre à distância");
                    }
                    Atualizar(ponto);
                    foreach (var guarda in exec.Data.guards) exec.Hit(guarda.id, guarda.health, out _);
                    Atualizar(ponto);
                }
                else if (etapa.escoltarTestemunha)
                {
                    Atualizar(ponto);
                    Check(exec.Data.stage == i, "jogador sem a testemunha não conclui a extração");
                    for (int trecho = 0; trecho < 60 && exec.Data.stage == i; trecho++)
                        Atualizar(ponto);
                }
                else if (Exec.RadioDoGrandeGolpe(proximo.id, i))
                {
                    Atualizar(ponto, usar: true);
                    var certo = Exec.SequenciaDoRadio(exec.Data.runId);
                    var aPe = new Exec.Observation(ponto, -1, 0, 100, 0, true, false, false);
                    var deCarro = new Exec.Observation(ponto, 0, 0, 100, 0, true, false, false);
                    Check(exec.Data.stage == i && !exec.ConfirmarRadio(aPe, 0) &&
                        !exec.ConfirmarRadio(deCarro, certo), "rádio exige sequência correta e jogador a pé");
                    Check(exec.ConfirmarRadio(aPe, certo) && !exec.ConfirmarRadio(aPe, certo),
                        "rádio avança apenas uma vez");
                }
                else if (etapa.anchor == "cais_calado")
                {
                    Atualizar(ponto, usar: true);
                    Check(exec.Data.stage == i, "o cais vazio não substitui o mensageiro");
                    if ((rota & 1) == 1)
                    {
                        var ator = new Exec.Observation(ponto, -1, 0, 100, 0, true, false, false);
                        var tentativa = exec.Data.runId;
                        exec.Step(ator, a.campaign, 56f, false, null, null, null);
                        Check(exec.Data.outcome == Exec.Outcome.Failed && exec.Retry() &&
                            exec.Data.elapsed == 0 && exec.Data.runId != tentativa && exec.Data.stage == i,
                            "perdeu o mensageiro: recomeçar o percurso sem voltar ao início");
                        exec.Step(ator, a.campaign, 9f, false, null, null, null);
                    }
                    Atualizar(Exec.Mensageiro(exec.Data.elapsed), usar: true);
                }
                else if (numero == 10 && i <= 1)
                {
                    Atualizar(ponto, etapa.vehicleId, true);
                    Check(exec.Data.stage == i, "comboio ausente");
                    var alvo = new Vector3(-26, 0, 419);
                    Atualizar(alvo, etapa.vehicleId, true, comboio: alvo);
                }
                else if (etapa.type == C.StageType.VehicleDelivery && C.EmbarqueDaHistoria(proximo.id, out _))
                {
                    Atualizar(ponto, etapa.vehicleId);
                    Check(exec.Data.stage == i, "chegar vazio não completa a corrida");
                    Atualizar(ponto, etapa.vehicleId, escolta: true);
                }
                else
                {
                    if (numero == 7 && rota % 2 == 1 && etapa.transfer != null)
                        Check(C.TryPoint(etapa.transfer, out ponto), "entrada/saída alternativa");
                    if (etapa.anchor == "lista_hotel")
                    {
                        Atualizar(ponto + Vector3.up * 3.3f, usar: true, agachar: true);
                        Atualizar(ponto, usar: true, alerta: 1, agachar: true);
                        Check(exec.Data.stage == i, "andar errado ou procurado no hotel");
                    }
                    Atualizar(ponto, etapa.vehicleId, true, agachar: true);
                }
                Check(exec.Data.stage == i + 1, $"{proximo.id}:{i} não avançou");
                var salvo = exec.Data.Copy();
                exec = new Exec(proximo, salvo);
                Check(exec.Data.stage == i + 1 && exec.Data.runId == salvo.runId, "reabertura da execução");
                passos++;
            }
            Check(exec.Ready && C.ChoicePoint(proximo, out _), "etapas incompletas");
            C.ChoicePoint(proximo, out var fim);
            const int escolha = 0;
            if (numero == 16)
            {
                string desfecho = proximo.choices[escolha].next;
                resultados[desfecho] = resultados.GetValueOrDefault(desfecho) + 1;
            }
            // O ator e a pose são simulados. O comprovante continua vinculado ao progresso,
            // e a decisão/pagamento vão para o livro e o arquivo transacional de produção.
            var atual = a.campaign ?? new C.Progress { node = proximo.id };
            if (a.campaign == null) Check(livro.SaveCampaign(a, null, 0, atual, 0), "abrir conta");
            exec.Saved();
            var prova = exec.Proof(a.campaign);
            int antes = a.cash;
            bool Aplicar() => campanha.TryAdvance(livro, a, escolha, proximo.id, numero, fim, false, new CostaBag(), proof: prova, automatico: proximo.avancoAutomatico);
            Check(Aplicar() && !Aplicar(), "gravação única");
            livro = new CostaLedger(slot);
            a = livro.ContaSoloExistente;
            Check(a.cash == antes + proximo.choices[escolha].pay && a.campaign.decisions.Length == numero &&
                a.campaign.consequences.Length == numero && a.campaign.node == proximo.choices[escolha].next,
                "pagamento, recibos e história persistem juntos");
            a.campaign = campanha.PrepararProgresso(a.campaign);
            gravados++;
        }
    }
    Check(resultados.Count == 1 && resultados.GetValueOrDefault("cl2_liberdade") == 2, "desfecho linear");
    Console.WriteLine($"O Preço da Liberdade: {auditoria.estados} estados; {passos} etapas com retomada, {migrados} checkpoints antigos, {gravados} capítulos concluídos no disco em duas partidas. Acessos: " +
        string.Join(", ", resultados.Select(x => x.Key + "=" + x.Value)));

    int jornadas = 0, recibos = 0;
    for (int tamanho = 1; tamanho <= 4; tamanho++)
    for (int alvo = 2; alvo <= 3; alvo++)
    for (int modo = 0; modo <= 1; modo++)
    for (int rota = 0; rota <= 1; rota++)
    for (int carro = 0; carro <= 1; carro++)
    {
        string slot = Path.Combine(dir, "operacao-" + jornadas);
        var livro = new CostaLedger(slot);
        string[] ids = Enumerable.Range(1, tamanho).Select(i => "grupo" + i).ToArray();
        foreach (string id in ids) livro.Get(id, 200);
        var plano = CostaHeistRun.Criar("autoridade", tamanho == 1, alvo, ids, ids);
        Check(livro.SalvarAssalto(plano), "novo plano");
        const long agora = 1000;
        void Executar(int ator, Acao acao, int valor = 0)
        {
            var proximo = plano.Copiar();
            Check(proximo.Agir(ids[ator], plano.revisao, acao, valor, agora, 3), $"ação: {acao}, {plano.fase}");
            Check(livro.SalvarAssalto(proximo, plano.revisao) && !livro.SalvarAssalto(proximo, plano.revisao),
                "versão antiga recusada");
            plano = livro.Assalto(proximo.id);
        }
        void Recusar(int ator, Acao acao, int valor = 0) =>
            Check(!plano.Copiar().Agir(ids[ator], plano.revisao, acao, valor, agora, 3), "não podia aceitar: " + acao);
        Executar(0, Acao.Rota, alvo == 3 ? 1 - rota : rota);
        Executar(0, Acao.Abordagem, modo);
        Executar(0, Acao.Transporte, carro);
        for (int i = 0; i < tamanho; ++i) Executar(i, Acao.Pronto);
        Executar(0, Acao.Iniciar);
        Check(!plano.VotarCena("estranho", agora), "voto de fora");
        if (!plano.solo)
        {
            var fimNatural = plano.Copiar();
            Check(fimNatural.Agir(ids[0], plano.revisao, Acao.Objetivo, 0, agora + 9500), "fim da janela da cena");
            foreach (string id in ids)
            {
                Recusar(0, Acao.Objetivo);
                Check(plano.VotarCena(id, agora) && !plano.VotarCena(id, agora), "um voto por participante");
            }
            Check(plano.Consenso, "consenso");
            var suspenso = plano.Copiar();
            Check(suspenso.Observar(2000, false, false) && suspenso.TempoDaCena(2100) < 0 &&
                suspenso.Observar(2200, true, false) && suspenso.TempoDaCena(2300) == 1100,
                "reconexão congela o relógio coletivo");
        }
        for (int fase = 0; fase <= 1; fase++)
        {
            int total = Objetivos(plano);
            for (int i = 0; i < total; ++i)
            {
                int ator = tamanho == 1 ? 0 : (int)PapelDoObjetivo(plano, i);
                if (tamanho > 1) Recusar((ator + 1) % tamanho, Acao.Objetivo, i);
                Executar(ator, Acao.Objetivo, i);
                if (fase == 1 && i == 0 && tamanho > 1)
                {
                    var atrasado = plano.Copiar();
                    int antes = atrasado.membros[0].contribuicao;
                    Check(atrasado.Observar(agora + atrasado.JanelaDaEquipe + 1, true, false) && atrasado.objetivos == 0 &&
                        atrasado.membros[0].contribuicao == antes, "tentativa vencida não rende cotas extras");
                }
            }
        }
        Check(plano.fase == Fase.Fuga && plano.TrechoDeFuga && plano.PodeDesviar == (alvo == 3), "complicação");
        Recusar(0, Acao.Extrair);
        if (alvo == 3)
        {
            Recusar(0, Acao.Objetivo);
            if (tamanho >= 2) Recusar(1, Acao.Rota, rota);
            Executar(0, Acao.Rota, rota);
            Check(plano.destinoRevisto && plano.rota == rota && !plano.PodeDesviar, "destino da carga");
        }
        Recusar(0, Acao.Rota, 1 - rota);
        Recusar(0, Acao.Extrair);
        int guia = carro == 1 && tamanho >= 3 ? 2 : 0;
        if (tamanho >= 2) Recusar((guia + 1) % tamanho, Acao.Objetivo);
        Executar(guia, Acao.Objetivo);
        Recusar(guia, Acao.Objetivo);
        for (int i = tamanho - 1; i >= 0; --i) Executar(i, Acao.Extrair);
        Check(plano.fase == Fase.PagamentoPendente && plano.passagemRegistrada && livro.ResolverAssalto(plano.id),
            "ponto de fuga e conclusão");
        livro = new CostaLedger(slot);
        Check(ids.Sum(id => livro.Recebivel(id)) == Premio(plano), "rateio não altera o prêmio total");
        if (tamanho > 1 && alvo == 2)
            Check(livro.Recebivel(ids[guia]) > livro.Recebivel(ids[1]), "guia participa do rateio");
        livro.PagarRecebiveis();
        livro = new CostaLedger(slot);
        Check(livro.ResolverAssalto(plano.id), "repetição idempotente");
        livro.PagarRecebiveis();
        for (int i = 0; i < tamanho; ++i)
        {
            var a = livro.Get(ids[i]);
            Check(a.cash == 200 + Parcela(plano, i) && livro.Recebivel(ids[i]) == 0 && a.heists.concluidos == 1 &&
                a.heists.furtivos == 1 - modo && a.heists.forcados == modo, "crédito único por participante");
            Check((a.heists.rotas & 12) == (alvo == 2 ? 0 : 4 << rota), "consequência persistida");
            Check(CostaHeistConsequences.ValorDeVenda(a.heists, 100) ==
                100 + (modo == 0 ? 10 : 0) + (alvo == 3 && rota == 0 ? 5 : 0), "efeito após carregar");
            recibos++;
        }
        jornadas++;
    }
    Console.WriteLine($"Cassino/Mar Negro: {jornadas} operações, 1 a 4 participantes simulados; {recibos} pagamentos validados no disco.");
}
finally { Directory.Delete(dir, true); }
static void Check(bool ok, string teste) { if (!ok) throw new Exception(teste); }
sealed class Arquivo { public CostaCampaign.Progress ativa; public CostaCheckpoint ponto; }
sealed class Livro { public int version; public CostaLedger.Account[] accounts; }
