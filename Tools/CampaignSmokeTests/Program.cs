using CostaLivre;
using UnityEngine;
using Execution = CostaLivre.CostaCampaignExecution;
using Campaign = CostaLivre.CostaCampaign;
using Elenco = CostaLivre.CostaElencoDaCampanha;
using Pessoa = CostaLivre.CostaElencoDaCampanha.Pessoa;

static class Program
{
    static int checks;
    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        checks++;
    }

    static Execution.Observation Actor(Vector3 point, int vehicle = -1, int wanted = 0, float speed = 0f,
        int health = 100, bool canAct = true, bool wrecked = false) => new(point, vehicle, speed, health, wanted, canAct, wrecked);

    static void Tick(Execution run, Campaign.Progress progress, Execution.Observation actor, bool use = false,
        float dt = .1f, Action<int> escalate = null) =>
        run.Step(actor, progress, dt, use, point => point, (_, _) => true, escalate);

    static Campaign.Stage Stage(Campaign.StageType type, string anchor = "cais", int count = 1) =>
        new() { type = type, anchor = anchor, targetCount = count };

    static void TestarElenco(Campaign campanha)
    {
        Campaign.Node No(string id) => campanha.Current(new Campaign.Progress { node = id });
        bool Visto(string id, Pessoa pessoa, int etapa = 0, Campaign.Progress progresso = null) =>
            (Elenco.Conhecidos(No(id), progresso, etapa) & Elenco.Bit(pessoa)) != 0;
        var inicio = No("cl2_01");
        Check(Elenco.Conhecidos(inicio, null, 0) == (Elenco.Bit(Pessoa.Rafa) | Elenco.Bit(Pessoa.Duda)), "Só Rafa e Duda no início");
        Check(!Visto("cl2_01", Pessoa.Rui, inicio.stages.Length - 1) &&
            Visto("cl2_01", Pessoa.Rui, inicio.stages.Length) && Visto("cl2_02", Pessoa.Rui), "Entrega do crachá apresenta Rui");
        Check(!Visto("cl2_02", Pessoa.Nando) && Visto("cl2_03", Pessoa.Nando), "Ficha de Nando no capítulo correto");
        Check(!Visto("cl2_03", Pessoa.Varela) && Visto("cl2_04", Pessoa.Varela), "O malote liga Varela a Calado");
        Check(!Visto("cl2_04", Pessoa.Lia) && Visto("cl2_05", Pessoa.Lia), "Lia no desfile");
        var mare = No("cl2_07");
        Check(!Visto(mare.id, Pessoa.Celia) && Visto(mare.id, Pessoa.Celia, 2) && Visto("cl2_08", Pessoa.Celia),
            "Conhecer Célia após alcançar a tripulação");
        var ligacao = No("cl2_09");
        int conversa = Array.FindIndex(ligacao.stages, s => s.type == Campaign.StageType.WorldContact && s.speaker == "Lia");
        Check(conversa >= 0 && !ligacao.stages[conversa].en.Contains("Bento") && !ligacao.stages[conversa].pt.Contains("Bento"),
            "Objetivos do diário não antecipam o nome de Bento");
        Check(ligacao.stages[conversa].responseEn.Contains("Bento") && ligacao.stages[conversa].responsePt.Contains("Bento"),
            "O contato confirma a descoberta nos dois idiomas");
        for (int i = 0; i < conversa + 1; i++)
            Check(!Elenco.LigacaoConfirmada(ligacao, i) && !Visto(ligacao.id, Pessoa.Bento, i), "Sem spoiler antes de falar com Lia");
        Check(Elenco.LigacaoConfirmada(ligacao, conversa + 1) && Visto(ligacao.id, Pessoa.Bento, conversa + 1) &&
            Visto("cl2_10", Pessoa.Bento), "Fala registrada na ficha e descoberta persiste no capítulo seguinte");
        Check(!Elenco.LigacaoConfirmada(ligacao, int.MaxValue), "Estágio inválido não expõe revelação");
        Check(Elenco.Conhecidos(new Campaign.Node { id = "m1_mare_baixa" }, null, 99) == 0, "Campanha legada não ganha elenco errado");
        var antes = CostaCampaignDefinition.MareDeTinta;
        Check(!Visto("cl2_02", Pessoa.Nelio) && Visto(antes, Pessoa.Nelio) &&
            !Visto(antes, Pessoa.Iris) && Visto(antes, Pessoa.Iris, 1), "Desvio de tinta libera ficha depois da apresentação");
        Check(!Visto("cl2_06", Pessoa.Tome) && Visto(CostaCampaignDefinition.OndaCurta, Pessoa.Tome) &&
            Visto(CostaCampaignDefinition.OndaCurta, Pessoa.Gaspar, 1), "Onda Curta não aparece na rota principal");
        Check(!Visto("cl2_16", Pessoa.Iris) && Visto("cl2_16", Pessoa.Iris, 0,
            new Campaign.Progress { decisions = new[] { "cl2_tinta_sigilo" } }), "Jornal conserva só o desvio efetivamente concluído");
        var equipe = new Campaign.Progress { node = "cl2_14", decisions = new[] { "cl2_12_equipe", "cl2_09_equipe" } };
        var negocio = new Campaign.Progress { node = "cl2_14", decisions = new[] { "cl2_12_negocio", "cl2_09_equipe" } };
        var liaSemEscuta = new Campaign.Progress { node = "cl2_14", decisions = new[] { "cl2_12_equipe" } };
        Check(Elenco.Ficha(Pessoa.Lia, equipe).Contains("mostrou a escuta") &&
            Elenco.Ficha(Pessoa.Rui, equipe).Contains("escolheu Lia"), "Ficha segue o resgate de Lia");
        Check(Elenco.Ficha(Pessoa.Rui, negocio).Contains("tirou Rui") &&
            Elenco.Ficha(Pessoa.Lia, negocio).Contains("escolheu Rui"), "Ficha segue o resgate de Rui");
        Check(Elenco.Ficha(Pessoa.Lia, liaSemEscuta).Contains("não mostrou a escuta"), "Sem apoio de Lia sem a escuta");
        equipe.node = "cl2_queda";
        Check(Elenco.Ficha(Pessoa.Lia, equipe).Contains("mostrou a escuta") &&
            CostaCampaignConsequences.Equipe(equipe).Contains("dissolvida"), "O fim não reescreve a decisão");
        Check(Elenco.Conhecidos(No("cl2_queda"), equipe, 0) != 0 && equipe.decisions.Length == 2 && equipe.flags == 0,
            "Consultar o diário não edita escolhas nem save");
        var epilogo = new Campaign.Node { id = "calado_epilogo_cais" };
        Check(Elenco.Conhecidos(epilogo, null, 0) == 0 &&
            (Elenco.Conhecidos(epilogo, new Campaign.Progress { decisions = new[] { "cl2_publicar" } }, 0) &
                Elenco.Bit(Pessoa.Bento)) != 0, "No pós-jogo, só herdar o elenco com final confirmado");
    }

    static void TestarPerseguicoesCinematicas(Campaign curso)
    {
        CostaPerseguicaoCinema.Tom Ler(int capitulo, int i, bool calor = false, bool contato = false,
            bool busca = false, bool refugio = false, bool parado = false)
        {
            var no = curso.Current(new Campaign.Progress { node = $"cl2_{capitulo:00}" });
            var etapa = no.stages[i];
            return CostaPerseguicaoCinema.DaEtapa(no.id, i, etapa.type == Campaign.StageType.DriveGate,
                etapa.type == Campaign.StageType.VehicleDelivery, etapa.type == Campaign.StageType.EscapePolice,
                etapa.wantedStars, calor ? 3 : 0, contato, busca, refugio, parado);
        }
        Check(Ler(1, 0) == CostaPerseguicaoCinema.Tom.Nenhum, "Entrega normal de passageira não vira perseguição");
        Check(Ler(1, 1) == CostaPerseguicaoCinema.Tom.Saida, "Bifurcação do táxi recebe indicação cinematográfica");
        Check(Ler(4, 2) == CostaPerseguicaoCinema.Tom.Travessia, "Travessia costeira");
        Check(Ler(8, 0) == CostaPerseguicaoCinema.Tom.Nenhum, "Apagão não antecipa condução antes do relé");
        Check(Ler(8, 1) == CostaPerseguicaoCinema.Tom.Apagao && Ler(8, 2) == CostaPerseguicaoCinema.Tom.Apagao,
            "Duas vias e entrega do cofre têm mesma sequência");
        Check(Ler(10, 0) == CostaPerseguicaoCinema.Tom.Comboio &&
            Ler(10, 0, parado: true) == CostaPerseguicaoCinema.Tom.EscoltaParada &&
            Ler(10, 1) == CostaPerseguicaoCinema.Tom.EscoltaParada,
            "Aviso do comboio acompanha a escolta real, sem repetir ao passar de etapa");
        Check(Ler(13, 7) == CostaPerseguicaoCinema.Tom.Divisa && Ler(15, 4) == CostaPerseguicaoCinema.Tom.Provas,
            "Divisa e fuga com provas têm identidades distintas");
        Check(Ler(2, 2, calor: true) == CostaPerseguicaoCinema.Tom.Patrulha &&
            Ler(2, 2, calor: true, contato: true) == CostaPerseguicaoCinema.Tom.Contato &&
            Ler(2, 2, calor: true, busca: true) == CostaPerseguicaoCinema.Tom.Busca &&
            Ler(2, 2, calor: true, refugio: true) == CostaPerseguicaoCinema.Tom.Refugio,
            "Leitura das fases de perseguição existentes");
    }

    static void TestarFurtividadeDoHotel(Campaign campanha)
    {
        var progresso = new Campaign.Progress { node = "cl2_11" };
        var no = campanha.Current(progresso);
        var rota = new Execution(no);
        Check(Campaign.TryPoint("entrada_hotel", out var entrada) && Campaign.TryPoint("lista_hotel", out _),
            "Entrada e lista continuam com os marcos da missão anterior");
        Campaign.TryPoint("lista_hotel", out var lista);
        Tick(rota, progresso, Actor(entrada));
        Execution.Observation APe(Vector3 ponto, bool agachado, int procurado = 0) =>
            new(ponto, -1, 0, 100, procurado, true, false, agachado);
        Tick(rota, progresso, APe(lista, false), true);
        Tick(rota, progresso, APe(lista + Vector3.up * 3.3f, true), true);
        Tick(rota, progresso, APe(lista, true, 1), true);
        Check(rota.Data.stage == 1, "Não copia lista de pé, de outro andar ou em alerta");
        Tick(rota, progresso, APe(lista, true), true);
        Check(rota.Data.stage == 2, "Lista copiada no saguão em condições válidas");

        for (int etapa = 2; etapa <= 3; etapa++)
        {
            Check(Execution.PatamarDiscreto(no, no.stages[etapa], out var pausa), "Rota discreta definida no grafo");
            Check(Campaign.StagePoint(no, no.stages[etapa], out var combate), "Rota de combate preservada");
            Check(Math.Abs(pausa.y - (etapa == 2 ? 3.335f : 16.535f)) < .001f && pausa.x < CostaCity.Hotel.x - 7f,
                "Marcador na laje do patamar autorado, não no mesmo andar dos guardas");
            // Iniciar a cena como no jogo e simular oclusão. A simulação não
            // altera inimigos, inventário ou recompensa para concluir a rota.
            rota.Step(APe(combate, true), progresso, .1f, false, p => p, (_, _) => true, null);
            Check(rota.Data.guards.Length > 0, "Sem criar progresso antes da cena");
            var guardas = rota.Data.guards;
            int vida = Array.Find(guardas, g => g.health > 0).health;
            void Usar(Vector3 ponto, bool agacha, bool avistado, int alerta = 0) =>
                rota.Step(APe(ponto, agacha, alerta), progresso, 0, true, p => p, (_, _) => avistado, null);
            Usar(pausa, false, false);
            Usar(pausa, true, false, 1);
            Usar(pausa + Vector3.up * 3.3f, true, false);
            Usar(pausa, true, true);
            Check(rota.Data.stage == etapa, "Postura, alerta, andar e visão são todos verificados");
            Tick(rota, progresso, APe(pausa, true), false, 0);
            Check(rota.Data.stage == etapa, "Não avança só por pisar no marcador");
            Usar(pausa, true, false);
            Check(rota.Data.stage == etapa + 1 && guardas[0].health == vida && rota.Data.guards.Length == 0,
                "Rota válida avança uma única etapa, sem eliminar capangas");
            rota = new Execution(no, rota.Data); // checkpoint normal já conhece a etapa avançada
            Check(rota.Data.stage == etapa + 1, "Checkpoint restaura a rota sem repetir o salto");
        }
        Check(no.stages[rota.Data.stage].terminal && rota.Data.stage == 4 &&
            progresso.decisions.Length == 0 && progresso.flags == 0, "Rota discreta ainda exige a etapa do terminal e não cria prêmio");

        for (int etapa = 4; etapa <= 6; ++etapa)
        {
            Check(Campaign.StagePoint(no, no.stages[etapa], out var ponto), "Marco de saída do hotel existe");
            Tick(rota, progresso, APe(ponto, true), true);
            Check(rota.Data.stage == etapa + 1, "A rota discreta ainda exige terminal, porta de serviço e redação");
        }
        Check(Campaign.TryPoint("press", out var redacao), "Redação tem ponto confirmado");
        var antesDaFuga = rota.Data.Copy();
        int novosAlertas = 0;
        void Fechar(Execution exec, Execution.Observation observacao) =>
            exec.Step(observacao, progresso, .1f, false, p => p, (_, _) => true, _ => novosAlertas++);
        Fechar(rota, Actor(redacao, 4));
        Fechar(rota, APe(redacao + Vector3.up * 3.3f, true));
        Fechar(rota, APe(redacao, true, 1));
        Check(rota.Data.stage == 7 && novosAlertas == 0, "Na saída, não vale estar no carro, no andar errado ou com alerta ativo");
        Fechar(rota, APe(redacao, true));
        Check(rota.Data.stage == 8 && novosAlertas == 0, "Após perder alerta real, finaliza sem fabricar outra perseguição");
        var retomada = new Execution(no, antesDaFuga);
        Fechar(retomada, APe(redacao, false));
        Check(retomada.Data.stage == 8 && novosAlertas == 0,
            "Checkpoint anterior da fuga preserva o índice e conclui sem nunca ganhar estrelas");
    }

    static void TestarResgateAntecipado(Campaign campanha)
    {
        var progresso = new Campaign.Progress { node = "cl2_12" };
        var no = campanha.Current(progresso);
        var legado = new Execution(no);
        legado.Data.stage = 1;
        Check(Execution.PontoDeResgate(1, out var lia) && Execution.PessoaAoAlcance(lia) == 1,
            "Lia tem área própria de seleção");
        Check(Execution.PontoDeResgate(2, out var rui) && Execution.PessoaAoAlcance(rui) == 2,
            "Rui tem área própria de seleção");
        Check(Execution.PessoaAoAlcance((lia + rui) * .5f) == 0 &&
            Execution.PessoaAoAlcance(lia + Vector3.up * 3.3f) == 0, "Não escolhe no vazio nem em outro andar");
        foreach (int pessoa in new[] { 1, 2 })
        {
            var exec = new Execution(no, legado.Data);
            var alvo = pessoa == 1 ? lia : rui;
            Tick(exec, progresso, Actor(alvo, 4), true);
            Tick(exec, progresso, Actor(alvo), false);
            Check(exec.Data.stage == 1 && exec.Data.resgatado == 0, "Só interação a pé confirma resgate");
            Tick(exec, progresso, Actor(alvo), false, dt: 22f);
            int revisao = exec.Data.revision;
            Tick(exec, progresso, Actor(alvo), true);
            Check(exec.Data.stage == 1 && exec.Data.resgatado == pessoa && exec.Data.revision == revisao + 1 &&
                exec.Data.elapsed == 0f && Execution.PodeAutossalvarEtapa(no, exec.Data, legado.Data, true),
                "Escolhe antes de pilotar e salva sem antecipar progresso/recompensa");
            Check(!Execution.PodeAutossalvarEtapa(no, exec.Data, exec.Data, true),
                "A mesma escolha não agenda outro salvamento");
            var retomada = new Execution(no, Execution.RetomadaSolo(no, exec.Data));
            Tick(retomada, progresso, Actor(pessoa == 1 ? rui : lia), true);
            Check(retomada.Data.resgatado == pessoa &&
                Execution.EmbarqueDaHistoria(no.id, 1, pessoa, out var embarque) && (embarque - alvo).sqrMagnitude == 0f,
                "Escolha travada e embarque da pessoa certa após retomar");
            Campaign.TryPoint("plaza", out var praca);
            Tick(retomada, progresso, Actor(praca, 4));
            Check(retomada.Data.stage == 1, "Praça vazia não encerra a missão");
            retomada.Step(Actor(praca, 4), progresso, .1f, false, p => p, (_, _) => false, null, escoltaConcluida: true);
            Check(retomada.Data.stage == 2 && retomada.Data.resgatado == pessoa,
                "Desembarque confirmado avança sem esquecer personagem");
            var prova = new Campaign.CompletionProof(progresso, no.id, retomada.Data.resgatado);
            Check(prova.Permite(pessoa - 1) && !prova.Permite(2 - pessoa),
                "Fechamento confirma a escolha original, não deixa trocar");
            retomada.Fail();
            Check(retomada.Retry() && retomada.Data.resgatado == pessoa, "Retry não oferece outra escolha");
        }
        var prontoAntigo = legado.Data.Copy();
        prontoAntigo.stage = no.stages.Length;
        prontoAntigo.outcome = Execution.Outcome.Ready;
        var concluido = new Execution(no, prontoAntigo);
        concluido.Saved();
        Check(concluido.Ready && concluido.Proof(progresso).Permite(0) &&
            concluido.Proof(progresso).Permite(1), "Checkpoint concluído legado mantém as duas escolhas");
    }

    static void TestarFechamento(Campaign campanha)
    {
        foreach (var (decisao, destino, precoCentro, precoLonge) in new[]
        {
            ("cl2_publicar", "cl2_liberdade", -.045f, -.03f),
            ("cl2_assumir", "cl2_imperio", -.03f, .015f),
            ("cl2_perder", "cl2_queda", .03f, .03f)
        })
        {
            var novo = new Campaign.Progress { node = "cl2_16", decisions = new[] { decisao } };
            Check(campanha.DesfechoRegistrado(novo) == null, "Escolha não antecipa cena durante o capítulo");
            novo.node = destino;
            var final = campanha.DesfechoRegistrado(novo);
            Check(final?.id == destino && final.ending != 0, "Desfecho confirmado");
            Check(campanha.DesfechoRegistrado(new Campaign.Progress { node = destino }) == final,
                "Save antigo sem histórico ainda reconhece final atual");
            var ledger = new CostaLedger();
            var conta = new CostaLedger.Account { campaign = novo };
            var marco = new CostaCheckpoint { node = destino };
            Check(campanha.IniciarEpilogo(ledger, conta, marco) && conta.cash == 4500 && ledger.Writes == 1,
                "Epílogo muda o nó sem repagar o final");
            foreach (string no in new[] { conta.campaign.node, "calado_epilogo_mirante", Campaign.InicioPorto, "porto_final_coop" })
            {
                var pos = conta.campaign.Copy();
                pos.node = no;
                Check(campanha.DesfechoRegistrado(pos) == final, "Apenas o final confirmado continua acessível no pós-jogo");
                Check(MathF.Abs(CostaCampaignConsequences.FatorDeReputacao(pos, 0) - (1 + precoCentro)) < .00001f &&
                    MathF.Abs(CostaCampaignConsequences.FatorDeReputacao(pos, 2) - (1 + precoLonge)) < .00001f,
                    "Preços não perdem a consequência ao sair do nó final");
                Check(CostaCampaignConsequences.ConsequenciaFinal(pos) == CostaCampaignConsequences.ConsequenciaFinal(novo) &&
                    pos.decisions.Length == 1, "Rever não edita roteiro nem histórico");
            }
            for (int i = 0; i < 3; i++)
            {
                conta.campaign = campanha.PrepararProgresso(conta.campaign);
                var ep = campanha.Current(conta.campaign);
                Check(ep.soloOnly && ep.stages.Length == 1 && campanha.DesfechoRegistrado(conta.campaign) == final,
                    "Epílogo retoma o mesmo desfecho a cada carregamento");
                Check(Campaign.StagePoint(ep, ep.stages[0], out var local), "Contato tem destino no mapa");
                var jornada = new Execution(ep);
                Tick(jornada, conta.campaign, Actor(local), use: true);
                Tick(jornada, conta.campaign, Actor(local));
                jornada.Saved();
                int[] opcoes = Enumerable.Range(0, ep.choices.Length)
                    .Where(n => Campaign.Available(ep.choices[n], conta.campaign)).ToArray();
                Check(jornada.Ready && opcoes.Length == 1, "Só há uma saída válida, inclusive no mirante");
                Check(campanha.TryAdvance(ledger, conta, opcoes[0], ep.id, 0, local, false, new CostaBag(),
                    snapshot: new CostaCheckpoint { node = ep.id }, proof: jornada.Proof(conta.campaign)),
                    "Contato confirmado e etapa gravada");
            }
            conta.campaign = campanha.PrepararProgresso(conta.campaign);
            Check(conta.campaign.node == destino && conta.cash == 4500 && ledger.Writes == 4 &&
                !campanha.PodeIniciarEpilogo(conta.campaign), "Fim correto sem segundo prêmio nem ciclo");

        }

        Check(campanha.DesfechoRegistrado(new Campaign.Progress { node = Campaign.InicioEpilogo,
            decisions = new[] { "cl2_publicar", "cl2_perder" } }) == null, "Histórico contraditório não abre outra cena");
        Check(campanha.DesfechoRegistrado(new Campaign.Progress { node = Campaign.InicioPorto }) == null,
            "Rota antiga não inventa final novo");
        var noAtual = campanha.Current(new Campaign.Progress { node = "cl2_15" });
        var atual = new Execution(noAtual).Data;
        Check(Execution.EtapaDoMarco(noAtual, null) == 0 &&
            Execution.EtapaDoMarco(noAtual, new Execution.State()) == 0, "Checkpoint legado sem execução retoma início");
        Check(Execution.EtapaDoMarco(noAtual, atual) == 0, "Checkpoint atual válido");
        var outraEtapa = atual.Copy();
        outraEtapa.stage = 1;
        Check(Execution.EtapaDoMarco(noAtual, outraEtapa) == 1 && outraEtapa.stage == 1,
            "Confirmar mostra a etapa certa sem mudar o registro");
        outraEtapa.node = "cl2_11";
        Check(Execution.EtapaDoMarco(noAtual, outraEtapa) == -1, "Checkpoint de outro capítulo não substitui o atual");
        outraEtapa.node = noAtual.id;
        outraEtapa.stage = noAtual.stages.Length + 1;
        Check(Execution.EtapaDoMarco(noAtual, outraEtapa) == -1, "Etapa impossível não é apresentada nem restaurada");
        outraEtapa.stage = 1;
        outraEtapa.version = Execution.Version + 1;
        Check(Execution.EtapaDoMarco(noAtual, outraEtapa) == -1, "Formato futuro rejeitado");
    }

    static void TestarPolimentoAto1(Campaign campanha)
    {
        var cap1 = campanha.Current(new Campaign.Progress { node = "cl2_01" });
        Check(cap1.edicaoEtapas == 3 && cap1.stages[3].anchor == "entrada_eletronicos" && cap1.stages[3].targetCount == 2 &&
            cap1.stages[5].anchor == "terminal_eletronicos" && cap1.stages[5].targetCount == 3,
            "Cap 1 concentra confronto no cofre preservando edicaoEtapas 3");

        var progresso4 = new Campaign.Progress { node = "cl2_04" };
        var cap4 = campanha.Current(progresso4);
        Check(cap4.edicaoEtapas == 3 && cap4.stages[3].wantedStars == 0 &&
            Execution.ConclusaoLimpaDaFuga(cap4, cap4.stages[4]) && cap4.stages[4].anchor == "calado",
            "Cap 4 fecha em Calado com conclusão limpa");
        var rota4 = new Execution(cap4);
        rota4.Data.stage = 4;
        var antesDaFuga = rota4.Data.Copy();
        Check(Campaign.TryPoint("calado", out var calado), "Marco de Calado existe");
        int novosAlertas = 0;
        void Fechar(Execution exec, Execution.Observation observacao) =>
            exec.Step(observacao, progresso4, .1f, false, p => p, (_, _) => true, _ => novosAlertas++);
        Fechar(rota4, Actor(calado, vehicle: 9));
        Fechar(rota4, Actor(calado + Vector3.up * 3.3f));
        Fechar(rota4, Actor(calado, wanted: 1));
        Check(rota4.Data.stage == 4 && novosAlertas == 0, "Cap 4 não fecha no carro, em outro andar ou com alerta ativo");
        Fechar(rota4, Actor(calado));
        Check(rota4.Data.stage == 5 && novosAlertas == 0, "Cap 4 conclui limpo em Calado sem fabricar estrelas");
        var retomada4 = new Execution(cap4, antesDaFuga);
        Fechar(retomada4, Actor(calado));
        Check(retomada4.Data.stage == 5 && novosAlertas == 0, "Checkpoint anterior do Cap 4 retoma e conclui limpo");
    }

    static void TestarPolimentoMeio(Campaign campanha)
    {
        var cap6 = campanha.Current(new Campaign.Progress { node = "cl2_06" });
        Check(cap6.edicaoEtapas == 3 &&
            cap6.stages[4].terminal && cap6.stages[4].anchor == "terminal_escritorio_2" &&
            cap6.stages[5].terminal && cap6.stages[5].anchor == "terminal_escritorio_5" &&
            cap6.stages[4].pt != cap6.stages[5].pt,
            "Cap 6 diferencia os dois terminais da torre");

        var progresso8 = new Campaign.Progress { node = "cl2_08" };
        var cap8 = campanha.Current(progresso8);
        Check(cap8.edicaoEtapas == 3 && cap8.stages[1].limiteDeLeituraKmh == 45 &&
            cap8.stages[1].alertaPortaoAlternativo == 3 && cap8.stages[2].wantedStars == 0 &&
            Execution.ConclusaoLimpaDaFuga(cap8, cap8.stages[3]) && cap8.stages[3].anchor == "vertice",
            "Cap 8 diferencia vias do apagão e fecha em Vértice");
        Check(Campaign.TryPoint("desvio_oeste", out var oeste), "Via oeste do apagão existe");
        Check(Campaign.TryPoint("desvio_leste", out var leste), "Via leste do apagão existe");

        int alertasOesteRapido = 0;
        var execOesteRapido = new Execution(cap8);
        execOesteRapido.Data.stage = 1;
        execOesteRapido.Step(Actor(oeste + Vector3.back * 10f, vehicle: 4, speed: 15f), progresso8, .1f, false, p => p, (_, _) => true, e => alertasOesteRapido += e);
        execOesteRapido.Step(Actor(oeste, vehicle: 4, speed: 15f), progresso8, .1f, false, p => p, (_, _) => true, e => alertasOesteRapido += e);
        Check(execOesteRapido.Data.stage == 1 && alertasOesteRapido == 0,
            "Via oeste acima de 45 km/h é rejeitada sem estrelas");

        int alertasOesteLento = 0;
        var execOesteLento = new Execution(cap8);
        execOesteLento.Data.stage = 1;
        execOesteLento.Step(Actor(oeste + Vector3.back * 10f, vehicle: 4, speed: 10f), progresso8, .1f, false, p => p, (_, _) => true, e => alertasOesteLento += e);
        execOesteLento.Step(Actor(oeste, vehicle: 4, speed: 10f), progresso8, .1f, false, p => p, (_, _) => true, e => alertasOesteLento += e);
        Check(execOesteLento.Data.stage == 2 && alertasOesteLento == 0,
            "Via oeste abaixo de 45 km/h é aceita no escuro sem estrelas");

        int alertasLeste = 0;
        var execLeste = new Execution(cap8);
        execLeste.Data.stage = 1;
        execLeste.Step(Actor(leste + Vector3.back * 10f, vehicle: 4, speed: 18f), progresso8, .1f, false, p => p, (_, _) => true, e => alertasLeste += e);
        execLeste.Step(Actor(leste, vehicle: 4, speed: 18f), progresso8, .1f, false, p => p, (_, _) => true, e => alertasLeste += e);
        Check(execLeste.Data.stage == 2 && alertasLeste == 3,
            "Via leste rápida aceita acima de 45 km/h e dispara 3 estrelas");

        Check(Campaign.TryPoint("vertice", out var vertice), "Marco de Vértice existe");
        var rota8 = new Execution(cap8);
        rota8.Data.stage = 3;
        int novosAlertas8 = 0;
        rota8.Step(Actor(vertice, wanted: 1), progresso8, .1f, false, p => p, (_, _) => true, e => novosAlertas8 += e);
        Check(rota8.Data.stage == 3 && novosAlertas8 == 0, "Cap 8 bloqueia fechamento com alerta ativo");
        rota8.Step(Actor(vertice), progresso8, .1f, false, p => p, (_, _) => true, e => novosAlertas8 += e);
        Check(rota8.Data.stage == 4 && novosAlertas8 == 0, "Cap 8 conclui limpo em Vértice sem fabricar estrelas");

        var cap9 = campanha.Current(new Campaign.Progress { node = "cl2_09" });
        foreach (var etapa in cap9.stages)
            Check(!etapa.en.Contains("Bento") && !etapa.pt.Contains("Bento"),
                "Cap 9 não antecipa o nome de Bento antes do contato com Lia");
    }

    static void TestarPolimentoClimax(Campaign campanha)
    {
        var cap13 = campanha.Current(new Campaign.Progress { node = "cl2_13" });
        Check(cap13.edicaoEtapas == 3 &&
            cap13.stages[1].anchor == "entrada_hospital" && cap13.stages[1].targetCount == 2 &&
            cap13.stages[3].anchor == "enfermaria_hospital" && cap13.stages[3].targetCount == 2 &&
            cap13.stages[5].escoltarTestemunha,
            "Cap 13 reduz ondas do hospital e mantém escolta da testemunha");

        var vazia = new Campaign.Progress { node = "cl2_14" };
        var parcial = new Campaign.Progress { node = "cl2_14", decisions = new[] { "cl2_03_equipe", "cl2_12_equipe" } };
        var cheiaLia = new Campaign.Progress { node = "cl2_14", decisions = new[] { "cl2_03_equipe", "cl2_07_equipe", "cl2_09_equipe", "cl2_12_equipe", "cl2_14_equipe" } };
        var comRuiEChefes = new Campaign.Progress { node = "cl2_14", decisions = new[] { "cl2_03_equipe", "cl2_07_equipe", "cl2_12_negocio", "cl2_14_negocio" } };

        Check(CostaCampaignConsequences.AliadosNoMirante(vazia) == 0 &&
            CostaCampaignConsequences.ResumoDoMirante(vazia).Contains("Ausentes"),
            "Mirante vazio lista ausentes");
        Check(CostaCampaignConsequences.AliadosNoMirante(parcial) == CostaCampaignConsequences.MiranteNando &&
            CostaCampaignConsequences.ResumoDoMirante(parcial).Contains("Nando") &&
            CostaCampaignConsequences.ResumoDoMirante(parcial).Contains("Lia"),
            "Mirante parcial exclui Lia sem escuta e nomeia presentes/ausentes");

        var cap15 = campanha.Current(new Campaign.Progress { node = "cl2_15" });
        var pier = cap15.stages[2];
        var portao = cap15.stages[4];
        var fugaFinal = cap15.stages[6];
        Check(CostaCampaignConsequences.GuardCount(cap15, pier, vazia) == 6 &&
            CostaCampaignConsequences.GuardCount(cap15, pier, comRuiEChefes) == 5 &&
            CostaCampaignConsequences.GuardCount(cap15, pier, cheiaLia) == 3,
            "Apoios no píer reduzem guardas cumulativamente (Célia, Lia e Testemunhas)");
        Check(CostaCampaignConsequences.FatorCadenciaGuardas(cap15, comRuiEChefes) == 1.25f &&
            CostaCampaignConsequences.FatorCadenciaGuardas(cap15, vazia) == 1f,
            "Nando desacelera tiros dos guardas no Grande Golpe");
        Check(CostaCampaignConsequences.Wanted(cap15, portao, vazia) == 4 &&
            CostaCampaignConsequences.Wanted(cap15, portao, comRuiEChefes) == 2 &&
            CostaCampaignConsequences.Wanted(cap15, fugaFinal, comRuiEChefes) == 3,
            "Rui e Chefes do Porto aliviam o portão preservando a perseguição final");
        Check(CostaCampaignConsequences.ResumoApoioDoGolpe(vazia).Contains("Sem reforços") &&
            CostaCampaignConsequences.ResumoApoioDoGolpe(cheiaLia).Contains("Testemunhas") &&
            CostaCampaignConsequences.ResumoApoioDoGolpe(comRuiEChefes).Contains("Chefes do porto"),
            "Resumo de apoio do golpe reflete cada escolha");
        Check(cap15.stages[2].anchor == "porto" &&
            CostaCampaignConsequences.GuardCount(cap15, new Campaign.Stage { type = Campaign.StageType.CombatEliminate, targetCount = 1 }, cheiaLia) == 2,
            "Piso mínimo de guardas no píer é preservado");
    }

    static void Main()
    {
        var rotaSolo = new Campaign.Choice { id = "teste_so_no_solo", somenteLocal = true };
        Check(Campaign.Available(rotaSolo, null) && !Campaign.Available(rotaSolo, null, online: true),
            "Desvio com executor do mundo local não aparece no online");
        rotaSolo.somenteLocal = false;
        Check(Campaign.Available(rotaSolo, null, online: true),
            "Escolhas antigas permanecem disponíveis no online");
        var liberdade = CostaCampaignDefinition.PrecoDaLiberdade();
        TestarElenco(liberdade);
        TestarPolimentoAto1(liberdade);
        TestarPolimentoMeio(liberdade);
        TestarPolimentoClimax(liberdade);
        TestarFechamento(liberdade);
        TestarFurtividadeDoHotel(liberdade);
        TestarResgateAntecipado(liberdade);
        TestarPerseguicoesCinematicas(liberdade);
        var sinais = Enumerable.Range(0, 128).Select(i => Execution.SequenciaDoRadio(i.ToString("D32"))).ToArray();
        Check(sinais.All(c => c.ToString().Length == 4 && c.ToString().All(d => d is >= '1' and <= '4')) &&
            sinais.Distinct().Count() > 32, "Sinais válidos e variados por execução");
        Check(Execution.SequenciaDoRadio(null) == 0, "Execução ausente não tem sinal válido");
        var caminhos = liberdade.AuditarEscolhas();
        Check(caminhos.bloqueio == null && caminhos.finais >= 3, "Escolhas da campanha atual");
        for (int numero = 1; numero <= 16; numero++)
        {
            var progresso = new Campaign.Progress { node = $"cl2_{numero:00}" };
            var capitulo = liberdade.Current(progresso);
            Check(capitulo.id == progresso.node, "Capítulo " + numero);
            var partida = new Execution(capitulo);
            foreach (var etapa in capitulo.stages)
            {
                int anterior = partida.Data.stage;
                Check(Campaign.StagePoint(capitulo, etapa, out var ponto), etapa.Title);
                var jogador = Actor(ponto, etapa.vehicleId);
                if (etapa.type == Campaign.StageType.DriveGate)
                {
                    Tick(partida, progresso, jogador);
                    Check(partida.Data.stage == anterior, "Parado não cruza o portão " + capitulo.id);
                    Tick(partida, progresso, Actor(ponto + new Vector3(0, 0, -10), etapa.vehicleId, speed: 8f));
                    jogador = Actor(ponto, etapa.vehicleId, speed: 8f);
                }
                if (numero == 11 && etapa.anchor == "lista_hotel")
                {
                    Tick(partida, progresso, jogador, true);
                    Check(partida.Data.stage == anterior, "A infiltração exige discrição");
                    jogador = new Execution.Observation(ponto, -1, 0, 100, 0, true, false, true);
                }
                if (numero == 7 && etapa.transfer == "estaleiro")
                {
                    Check(Campaign.TryPoint(etapa.transfer, out var alternativa), "Saída alternativa da marina");
                    jogador = Actor(alternativa);
                }
                Tick(partida, progresso, jogador, true);
                if (Execution.RadioDoGrandeGolpe(capitulo.id, anterior))
                {
                    Check(partida.Data.stage == anterior, "O rádio não avança por aproximação nem interação genérica");
                    int sinal = Execution.SequenciaDoRadio(partida.Data.runId);
                    Check(!partida.ConfirmarRadio(jogador, sinal + 1) && partida.Data.stage == anterior,
                        "Sinal errôneo não avança nem encerra a operação");
                    Check(!partida.ConfirmarRadio(Actor(ponto + Vector3.up * 3.3f), sinal) &&
                        !partida.ConfirmarRadio(Actor(ponto, vehicle: 4), sinal), "Rádio exige alcance a pé");
                    partida = new Execution(capitulo, partida.Data);
                    Check(Execution.SequenciaDoRadio(partida.Data.runId) == sinal &&
                        partida.ConfirmarRadio(jogador, sinal) && !partida.ConfirmarRadio(jogador, sinal),
                        "Retomar sintoniza a mesma sequência, avança uma vez, sem pular a etapa seguinte");
                }
                if (numero == 5 && etapa.anchor == "cais_calado")
                {
                    Check(partida.Data.stage == anterior, "O destino vazio não substitui o mensageiro");
                    Check((ponto - Execution.Mensageiro(54f)).sqrMagnitude < .0001f, "Marco e destino final concordam");
                    Check((Execution.AreaDeBuscaDoDesfile - ponto).sqrMagnitude > 2.6f * 2.6f,
                        "GPS mostra a zona, não entrega a posição exata do alvo");
                    Check(etapa.timeLimit == Execution.DuracaoDoDesfile &&
                        Execution.CarroAlegoricoDoDesfile(0).z < Execution.CarroAlegoricoDoDesfile(27.5f).z &&
                        Execution.CarroAlegoricoDoDesfile(27.5f).z < Execution.CarroAlegoricoDoDesfile(etapa.timeLimit).z,
                        "O último carro progride segundo o relógio da missão");
                    foreach (float tempo in new[] { 0f, 4f, 6f, 8f, 54f })
                    {
                        var alvo = Execution.Mensageiro(tempo);
                        Check(alvo.x >= 43f && alvo.x < 49f && alvo.z >= 268f && alvo.z <= 298f,
                            "Mensageiro permanece no passeio terrestre da orla");
                    }
                    Tick(partida, progresso, Actor(new Vector3(58f, .305f, 289f)), true, dt: 53.8f);
                    Check(partida.Data.stage == anterior, "O cais do outro lado do paredão não substitui o mensageiro");
                    Tick(partida, progresso, Actor(ponto), true);
                    Check(partida.Data.stage == anterior + 1, "Ainda dá para alcançar o mensageiro a pé aos 54 s");
                }
                if (numero == 10 && anterior < 2)
                {
                    Check(partida.Data.stage == anterior, "A ponte vazia não substitui o comboio");
                    var escolta = new Vector3(-26, 0, 419);
                    partida.Step(Actor(escolta, etapa.vehicleId), progresso, .1f, true,
                        p => p, (_, _) => true, null, comboio: escolta);
                }
                if (etapa.type == Campaign.StageType.VehicleDelivery &&
                    Campaign.EmbarqueDaHistoria(capitulo.id, out _))
                {
                    Check(partida.Data.stage == anterior, "Sem entrega antes do desembarque");
                    if (Execution.EtapaDeResgate(capitulo.id, anterior))
                    {
                        Check(Execution.PontoDeResgate(1, out var local), "Local de Lia na evacuação");
                        Tick(partida, progresso, Actor(local), true);
                    }
                    partida.Step(jogador, progresso, .1f, false, p => p, (_, _) => true, null, true);
                }
                if (etapa.type == Campaign.StageType.CombatEliminate)
                {
                    foreach (var guarda in partida.Data.guards)
                        partida.Hit(guarda.id, guarda.health, out _);
                    Tick(partida, progresso, jogador);
                }
                if (etapa.type == Campaign.StageType.EscapePolice)
                {
                    Tick(partida, progresso, Actor(ponto, wanted: 1));
                    Tick(partida, progresso, jogador);
                }
                if (etapa.escoltarTestemunha)
                {
                    Check(partida.Data.stage == anterior, "A saída não basta sem a testemunha");
                    for (int passo = 0; passo < 100 && partida.Data.stage == anterior; passo++)
                        Tick(partida, progresso, jogador);
                }
                Check(partida.Data.stage == anterior + 1, capitulo.id + " " + etapa.Title);
                Check(Execution.Valid(partida.Data.Copy(), capitulo), "Estado recuperável " + capitulo.id);
            }
            Check(partida.Ready, "Conclusão " + capitulo.id);
        }
        var production = CostaCampaignDefinition.CreateDefaultCampaign();
        foreach (var (id, marcado) in new[] { ("m2_divida_sangue", 2), ("m4_comboio_fantasma", 13),
            ("m9_porto_fantasma", 4), ("m14_ultima_travessia", 9) })
        {
            var missao = production.Current(new Campaign.Progress { node = id });
            Check(missao.id == id && Execution.RequiredVehicle(missao) == marcado, "Contrato de entrega: " + id);
            int encontradas = 0;
            for (int etapa = -1; etapa <= missao.stages.Length; ++etapa)
            {
                bool entrega = etapa >= 0 && etapa < missao.stages.Length &&
                    missao.stages[etapa].type == Campaign.StageType.VehicleDelivery;
                if (entrega) ++encontradas;
                Check(Execution.VeiculoDaEtapa(missao, etapa) == (entrega ? marcado : -1),
                    "Recupera somente nas etapas de entrega: " + id);
            }
            Check(encontradas == 1, "Entrega obrigatória em " + id);
        }
        Check(Execution.VeiculoDaEtapa(null, 0) == -1, "Missão ausente");
        var auditoria = production.AuditarEscolhas();
        Check(auditoria.bloqueio == null && auditoria.finais >= 3, "Grafo vivo da campanha: " + auditoria.bloqueio);
        var impossivel = new Campaign.Node { id = "entrada", choices = new[] { new Campaign.Choice { id = "fechado", next = "fim", needs = 8 } } };
        var outro = new Campaign("entrada", new[] { impossivel, new Campaign.Node { id = "fim", ending = 1 } });
        Check(outro.AuditarEscolhas().bloqueio?.StartsWith("entrada:") == true, "Exigência impossível detectada");
        var entrada = new Campaign.Node { id = "inicio", choices = new[] { new Campaign.Choice { id = "direto", next = "fim" },
            new Campaign.Choice { id = "entrar", next = "beco" } } };
        var becoComCiclo = new Campaign.Node { id = "beco", choices = new[] { new Campaign.Choice { id = "repetir", next = "beco" },
            new Campaign.Choice { id = "impossivel", next = "fim", needs = 16 } } };
        var beco = new Campaign("inicio", new[] { entrada, becoComCiclo, new Campaign.Node { id = "fim", ending = 1 } });
        Check(beco.AuditarEscolhas().bloqueio?.StartsWith("beco:") == true, "Ciclo sem saída detectado apesar de final acessível em outra rota");
        Console.WriteLine($"Grafo de decisões: {auditoria.estados} estados, {auditoria.finais} chegadas a final.");
        Check(production.Current(null).id == CostaCampaignDefinition.MareBaixa, "Primeira missão preservada");
        var bay = production.Current(new Campaign.Progress { node = "m2_divida_sangue" });
        var favorLia = new Campaign.Progress { node = bay.id, flags = 1, decisions = new[] { "c5_expor", "c6_proteger" } };
        var favorRui = new Campaign.Progress { node = bay.id, flags = 2, decisions = new[] { "c2_tomar_divida" } };
        Check(Campaign.Dialogue(bay, favorLia).StartsWith("Lia:"), "Rota da Lia altera a fala do resgate");
        Check(Campaign.Dialogue(bay, favorRui).StartsWith("Rui:"), "Rota do Rui altera a fala do resgate");
        Check(CostaCampaignConsequences.FatorDeReputacao(favorLia, 1) < 1f, "Ações benéficas abaixam a cotação local");
        Check(CostaCampaignConsequences.FatorDeReputacao(favorRui, 0) > 1f, "Reputação negativa aumenta a cotação local");
        Check(CostaCampaignConsequences.FatorDeReputacao(favorRui, 0, 100) == 1f, "Apoio da comunidade recupera reputação");
        Check(CostaCampaignConsequences.FatorDeReputacao(favorRui, 0, 800) == 1f, "Recuperação não vira desconto extra");
        Check(CostaCampaignConsequences.FatorDeReputacao(new Campaign.Progress(), 0) == 1f, "Save antigo sem escolhas mantém os preços");
        bool rejeitouCiclo = false;
        try
        {
            var ciclo = new Campaign.Node { id = "ciclo", choices = new[] { new Campaign.Choice { id = "seguir", next = "ciclo" } } };
            _ = new Campaign("ciclo", new[] { ciclo, new Campaign.Node { id = "fim", ending = 1 } });
        }
        catch (ArgumentException) { rejeitouCiclo = true; }
        Check(rejeitouCiclo, "Grafo rejeita ramo cíclico sem fim");
        Campaign.TryPoint("oficina", out var workshop);
        Campaign.TryPoint("porto", out var port);
        Check(Campaign.ChoicePoint(bay, out var final) && (final - workshop).sqrMagnitude < .01f, "C04: decisão na oficina");
        Check(!production.Checkpoint(new Campaign.Progress { node = bay.id }, port, false, new CostaBag()), "C04: porto não é destino final");
        Check(Execution.RequiredVehicle(bay) == 2, "C05: frota estável m2");
        Check(Execution.RequiredVehicle(production.Current(new Campaign.Progress { node = "m9_porto_fantasma" })) == 4, "C05: frota estável porto");
        Check(Execution.RequiredVehicle(production.Current(new Campaign.Progress { node = "m14_ultima_travessia" })) == 9, "C05: frota estável travessia");

        foreach (string rota in new[] { "coop", "oficina" })
        {
            string first = "porto_parceria_" + rota, second = "porto_entrega_" + rota;
            var previous = production.Current(new Campaign.Progress { node = "porto_fase_" + rota });
            var part = production.Current(new Campaign.Progress { node = first });
            var delivery = production.Current(new Campaign.Progress { node = second });
            Check(previous.choices.Any(x => x.next == first) &&
                part.choices.Any(x => x.next == second) &&
                delivery.choices.Any(x => x.next == "porto_abertura_" + rota), "Capítulos integrados à rota " + rota);
            foreach (var chapter in new[] { part, delivery })
            {
                Check(chapter.soloOnly && chapter.stages.Length == 4 &&
                    chapter.stages[0].type == Campaign.StageType.PortSwitch && chapter.stages[0].targetCount == 1 &&
                    chapter.stages[2].type == Campaign.StageType.PortSwitch && chapter.stages[2].targetCount == 2,
                    "As duas trocas permanecem no limite do checkpoint");
                Check(Campaign.TryPoint(chapter.stages[0].transfer, out _) &&
                    Campaign.TryPoint(chapter.stages[2].transfer, out _) &&
                    CostaCampaignDefinition.FrenteDaCooperativa(chapter.id) == (rota == "coop"),
                    "Destinos e identidade do parceiro estão cadastrados");
            }
            Check(part.stages[1].type == (rota == "coop" ? Campaign.StageType.WorldContact : Campaign.StageType.LootCollect),
                "Lia e Rui têm objetivos diferentes");
        }

        var stages = new[] { Stage(Campaign.StageType.ReachLocation), Stage(Campaign.StageType.CombatEliminate, count: 2),
            Stage(Campaign.StageType.LootCollect), Stage(Campaign.StageType.EscapePolice), Stage(Campaign.StageType.KeyChoice) };
        var choice = new Campaign.Choice { id = "test_choice", next = "end", pay = 125, journalist = 1 };
        var node = new Campaign.Node { id = "test", anchor = "cais", objective = "action", stages = stages, choices = new[] { choice } };
        var campaign = new Campaign(node.id, new[] { node, new Campaign.Node { id = "end", ending = 1 } });
        var old = new Campaign.Progress { node = node.id };
        var account = new CostaLedger.Account { campaign = old };
        var ledger = new CostaLedger();
        Campaign.TryPoint("cais", out var quay);
        Campaign.TryPoint("safehouse", out var safehouse);
        // Destinos distintos precisam ficar fora um do alcance do outro (Near em XZ, raio 4.5 de Execution):
        // se dois âncoras se aproximarem, completar um estágio satisfaria o outro sem sair do lugar.
        foreach (var (de, ate) in new[] { (quay, workshop), (quay, port), (quay, safehouse), (workshop, port), (workshop, safehouse), (port, safehouse) })
            Check((de - ate).sqrMagnitude > 81f, "Destinos distintos separados além do alcance (81 = (4.5+4.5)^2)");
        // Near real (CostaJobs.cs:444-447) ignora Y: ator 50 acima do cais ainda completa ReachLocation.
        var reachY = new Execution(new Campaign.Node { id = "reach_y", anchor = "cais", stages = new[] { Stage(Campaign.StageType.ReachLocation) } });
        Tick(reachY, new Campaign.Progress { node = "reach_y" }, Actor(new Vector3(quay.x, quay.y + 50f, quay.z)));
        Check(reachY.Data.stage == 1, "Reach ignora Y: ponto 50 acima do cais satisfaz Near XZ-only");
        Check(!campaign.TryAdvance(ledger, account, 0, node.id, 1, quay, false, new CostaBag()), "C01: decisão sem etapas é rejeitada");
        Check(ledger.Writes == 0 && account.cash == 4500, "C01: rejeição não grava nem paga");
        Check(!campaign.TryAdvance(ledger, account, 0, node.id, 1, quay, false, new CostaBag(),
            snapshot: new CostaCheckpoint { node = node.id, atObjective = true }), "C01: checkpoint físico não substitui prova de etapas");

        var run = new Execution(node);
        Tick(run, old, Actor(new(float.NaN, 0, 0)));
        Check(run.Data.stage == 0, "Pose NaN não é prova");
        int revision = run.Data.revision;
        string firstRun = run.Data.runId;
        Tick(run, old, Actor(quay));
        Check(run.Data.stage == 1 && !run.Matches(firstRun, revision, 0), "Revisão obsoleta rejeitada");
        Check(Execution.PodeAutossalvarEtapa(node, run.Data, null), "Checkpoint antes do combate");
        Check(!Execution.PodeAutossalvarEtapa(node, run.Data, run.Data.Copy()), "Não regrava a mesma etapa");
        var stale = run.Data.Copy();
        Check(!ReferenceEquals(stale, run.Data) && stale.revision == run.Data.revision &&
            ReferenceEquals(stale.guards, Array.Empty<Execution.GuardState>()),
            "Snapshot de espera mantém a revisão e reutiliza somente o vetor vazio");
        var semVetor = new Execution.State { guards = null };
        Check(semVetor.Copy().guards is { Length: 0 } && semVetor.guards == null,
            "Guarda ausente vira vetor vazio só na cópia");
        stale.elapsed = 4.01f;
        Check(!Execution.PodeAutossalvarEtapa(node, stale, null), "Não grava etapa já em andamento");
        stale.elapsed = 0;
        stale.stage = 3;
        Check(!Execution.PodeAutossalvarEtapa(node, stale, null), "Não grava uma fuga");
        Tick(run, old, Actor(quay));
        Check(!Execution.PodeAutossalvarEtapa(node, run.Data, null), "Não grava combate já montado");
        Check(run.Data.guards.Length == 2 && !run.Ready, "C03: guardas pertencem à execução autoritativa");
        Check(run.Proof(old) == null, "C01: combate não gera prova final");
        Check(run.Hit(0, 70, out var killed) && killed, "Dano real elimina guarda");
        Check(!run.Hit(0, 70, out _), "Baixa repetida não reaplica");
        var copy = run.Data.Copy();
        copy.guards[1].health = 0;
        Check(run.Data.guards[1].health == 70, "Snapshot não compartilha HP mutável");
        copy.guards[0] = null;
        Check(run.Data.guards[0] != null && copy.Copy().guards[0] == null,
            "Snapshot não compartilha o vetor de combate e conserva posições nulas");
        run.Hit(1, 70, out _);
        Tick(run, old, Actor(quay));
        Check(run.Data.stage == 2, "Etapa só avança com todos mortos no domínio");
        Tick(run, old, Actor(workshop), use: true);
        Check(run.Data.stage == 2, "Saque remoto não avança");
        var intent = run.CopyForIntent();
        int originalRevision = run.Data.revision;
        Tick(intent, old, Actor(quay), use: true);
        Check(intent.Data.stage == 3 && run.Data.stage == 2 && run.Data.revision == originalRevision,
            "Intenção sem commit não modifica execução autoritativa");
        Tick(run, old, Actor(quay), use: true);
        Check(run.Data.stage == 3, "Saque próximo avança uma vez");
        int escalations = 0;
        Tick(run, old, Actor(quay), dt: 10f, escalate: stars => escalations += stars);
        Check(run.Data.stage == 3 && escalations == 1, "C03: wanted zero por 10s não completa fuga");
        Tick(run, old, Actor(quay, wanted: 1));
        var escapeSave = run.Data.Copy();
        var resumedEscape = new Execution(node, escapeSave);
        Check(!resumedEscape.Data.sawWanted && !resumedEscape.Data.escapeStarted, "Reload reexige perseguição real");
        Tick(run, old, Actor(quay));
        Check(run.Data.stage == 4, "Fuga exige ter visto wanted e depois zero");
        Tick(run, old, Actor(workshop));
        Check(!run.Ready, "Decisão exige ponto final");
        Tick(run, old, Actor(quay));
        Check(run.Ready && run.Proof(old) == null, "Pronto ainda não salvo não gera prova");
        run.Saved();
        var proof = run.Proof(old);
        Check(proof != null && !proof.Matches(old.Copy(), node.id), "Prova vinculada à revisão de Progress em memória");
        var resumed = new Execution(node, run.Data.Copy());
        Check(resumed.Ready && resumed.Data.stage == stages.Length, "C14: Ready conserva etapas no reload");
        ledger.FailWrite = true;
        Check(!campaign.TryAdvance(ledger, account, 0, node.id, 1, quay, false, new CostaBag(), proof: proof), "Falha de save não confirma");
        Check(ReferenceEquals(account.campaign, old) && account.cash == 4500 && old.decisions.Length == 0, "Falha conserva decisão e saldo (sink fake)");
        ledger.FailWrite = false;
        Check(campaign.TryAdvance(ledger, account, 0, node.id, 1, quay, false, new CostaBag(), proof: proof), "Commit após retry");
        Check(account.cash == 4625 && account.campaign.journalist == 1 && account.campaign.decisions.Length == 1, "Prêmio/relação/decisão no mesmo commit");
        Check(account.campaign.consequences.Length == 1 && account.campaign.consequences[0].version == 1 &&
            account.campaign.consequences[0].scope == "personal", "Recibo versionado pessoal");
        Check(!campaign.TryAdvance(ledger, account, 0, node.id, 2, quay, false, new CostaBag(), proof: proof) && ledger.Writes == 1,
            "Replay da decisão não repaga");
        CostaCampaignConsequences.Record(account.campaign, node.id, choice, 125);
        Check(account.campaign.consequences.Length == 1, "Aplicação idempotente do recibo");

        var vehicleNode = new Campaign.Node { id = "vehicle", anchor = "porto", stages = new[]
            { new Campaign.Stage { type = Campaign.StageType.VehicleDelivery, anchor = "oficina", vehicleId = 2 } } };
        var vehicleRun = new Execution(vehicleNode);
        var vehicleProgress = new Campaign.Progress { node = vehicleNode.id };
        Tick(vehicleRun, vehicleProgress, Actor(workshop, vehicle: 1));
        Check(!vehicleRun.Ready, "C05: carro errado rejeitado");
        Tick(vehicleRun, vehicleProgress, Actor(workshop, vehicle: 2, speed: 2));
        Check(!vehicleRun.Ready, "C05: carro em movimento rejeitado");
        Tick(vehicleRun, vehicleProgress, Actor(workshop, vehicle: 2));
        Check(vehicleRun.Ready, "Carro correto e parado no destino é aceito");
        var failed = new Execution(vehicleNode);
        Tick(failed, vehicleProgress, Actor(port, wrecked: true));
        string failedId = failed.Data.runId;
        Check(failed.Data.outcome == Execution.Outcome.Failed && failed.Retry() && failed.Data.runId != failedId, "Falha/retry cria execução distinta");
        failed.Fail(abandon: true);
        Check(failed.Data.outcome == Execution.Outcome.Abandoned && failed.Proof(vehicleProgress) == null, "Abandono não paga");

        var legacy = new Campaign.Progress { decisions = new[] { "c2_reconstruir_oficina", "c5_expor", "c6_proteger", "c10_guerra", "c12_capturar" } };
        Check(CostaCampaignConsequences.WorkshopSupport(legacy), "Save antigo projeta serviço sem recibo novo");
        Check(CostaCampaignConsequences.GuardCount(new Campaign.Node { id = "m6_cerco_favela" }, stages[1], legacy) == 1, "Relação altera objetivo real");
        Check(CostaCampaignConsequences.Wanted(new Campaign.Node { id = "m11_livro_varela" }, new Campaign.Stage { wantedStars = 2 }, legacy) == 3,
            "Guerra altera perseguição real");
        Check(CostaCampaignConsequences.Wanted(new Campaign.Node { id = "m13_sangue_marina" }, new Campaign.Stage { wantedStars = 2 }, legacy) == 1,
            "Captura altera perseguição real");
        var timedNode = new Campaign.Node { id = "timed", anchor = "cais", stages = new[]
            { new Campaign.Stage { type = Campaign.StageType.LootCollect, anchor = "cais", timeLimit = 10f } } };
        var timed = new Execution(timedNode);
        timed.Data.deadlineUtc = 1;
        Tick(timed, new Campaign.Progress { node = timedNode.id }, Actor(quay));
        Check(timed.Data.outcome == Execution.Outcome.Failed, "Deadline antigo não renova por reload");
        Console.WriteLine($"Campanha: {checks} verificações puras concluídas. Isto não valida Unity, transporte ou disco real.");
    }
}
