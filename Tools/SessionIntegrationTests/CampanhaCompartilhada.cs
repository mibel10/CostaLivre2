using System;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void AbrirHistoria(Laboratorio l, string capitulo, float segundos = 0)
        {
            foreach (var s in l.salas) s.Campaign = CostaCampaign.Load();
            l.Host.DuracaoDaAbertura = _ => segundos;
            for (int i = 0; i < l.salas.Length; i++) l.Par(i).Account.campaign = new CostaCampaign.Progress { node = capitulo };
            l.Esperar(() => l.salas.All(s => s.CampaignAuthorityView?.node == capitulo && !s.CampaignAuthorityView.savePending),
                "abertura da história " + capitulo);
        }

        private static void TestarHistoriaColetiva()
        {
            using var l = new Laboratorio(3, transito: true);
            AbrirHistoria(l, "cl2_09", 15f);
            l.Formar(1, 2);
            var a = l.salas[1];
            var b = l.salas[2];
            var contaA = l.Par(1).Account;
            var contaB = l.Par(2).Account;
            int saldoA = contaA.cash, saldoB = contaB.cash;
            var antigo = a.CampaignAuthorityView;
            a.JogarHistoriaEmEquipe();
            l.Esperar(() => a.GrupoHistoria == 1, "primeira adesão");
            Verificar(b.GrupoHistoria == 0 && a.CampaignAuthorityView.runId != b.CampaignAuthorityView.runId, "adesão implícita");
            l.gravacoesRestantes = 0;
            b.JogarHistoriaEmEquipe();
            l.Esperar(() => l.errosDeDisco > 0, "erro atômico de formação");
            Verificar(l.Host.gruposDaHistoria.Count == 0 && contaA.campaign.execution.runId != contaB.campaign.execution.runId,
                "grupo parcialmente criado");
            l.gravacoesRestantes = int.MaxValue;
            b.JogarHistoriaEmEquipe();
            l.Esperar(() => a.GrupoHistoria == 2 && b.GrupoHistoria == 2 && a.CenaHistoria > 0 && b.CenaHistoria > 0, "grupo na cena");
            string id = a.CampaignAuthorityView.runId;
            Verificar(id == b.CampaignAuthorityView.runId && id != antigo.runId && l.Host.GrupoHistoria == 0,
                "execução da equipe e observador independente");
            a.VotarNaHistoria();
            a.VotarNaHistoria();
            l.Esperar(() => a.VotouHistoria, "voto confirmado");
            CostaCampaign.TryPoint("station", out var station);
            l.Posicionar(1, station);
            a.CampaignAuthorityUse(a.CampaignAuthorityView);
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(b.CenaHistoria > 0 && !b.VotouHistoria && contaA.campaign.stage == 0, "sem atalho por um só jogador");
            b.VotarNaHistoria();
            l.Esperar(() => a.CenaHistoria == 0 && b.CenaHistoria == 0, "consenso da equipe");
            a.CampaignAuthorityUse(antigo);
            for (int i = 0; i < 8; i++) l.Passo();
            Verificar(contaA.campaign.stage == 0, "pedido de outra execução reaproveitado");
            l.gravacoesRestantes = 0;
            int falhas = l.errosDeDisco;
            a.CampaignAuthorityUse(a.CampaignAuthorityView);
            l.Esperar(() => l.errosDeDisco > falhas, "simular falha na gravação da etapa");
            Verificar(contaA.campaign.stage == 0 && contaB.campaign.stage == 0, "etapa parcialmente aplicada");
            l.gravacoesRestantes = int.MaxValue;
            a.CampaignAuthorityUse(a.CampaignAuthorityView);
            l.Esperar(() => a.CampaignAuthorityView.stage == 1 && b.CampaignAuthorityView.stage == 1, "registro coletado em dupla");
            var reaberto = new CostaLedger(l.caminho);
            Verificar(reaberto.Get(contaA.key).campaign.stage == 1 && reaberto.Get(contaB.key).campaign.stage == 1 &&
                contaA.campaign.execution != contaB.campaign.execution, "duas contas independentes no arquivo");
            l.Cair(1);
            l.Esperar(() => b.GrupoHistoria == -2, "pausa por queda");
            CostaCampaign.TryPoint("workshop", out var workshop);
            l.Posicionar(2, workshop);
            b.CampaignAuthorityUse(b.CampaignAuthorityView);
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(contaB.campaign.stage == 1, "avançou sem o parceiro");
            l.Voltar(1);
            l.Esperar(() => a.GrupoHistoria == 2 && b.GrupoHistoria == 2 && a.CampaignAuthorityView?.runId == id, "execução restaurada");
            b.CampaignAuthorityUse(b.CampaignAuthorityView);
            l.Esperar(() => a.CampaignAuthorityView.stage == 2 && b.CampaignAuthorityView.stage == 2, "segundo membro contribuiu");
            CostaCampaign.TryPoint("press", out var press);
            l.Posicionar(2, press);
            b.CampaignAuthorityUse(b.CampaignAuthorityView);
            l.Esperar(() => a.CampaignAuthorityView.stage == 3 && b.CampaignAuthorityView.stage == 3, "contato realizado");
            b.CampaignAuthorityChoice(0);
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(contaB.cash == saldoB && contaA.cash == saldoA && contaB.campaign.node == "cl2_09", "decisão sem reunião");
            l.Posicionar(1, press);
            l.Esperar(() => l.salas.Skip(1).All(s => s.GrupoHistoria == 0 &&
                s.CampaignAuthorityView is { outcome: CostaCampaignExecution.Outcome.Ready, savePending: false }), "decisões pessoais");
            b.CampaignAuthorityChoice(1);
            b.CampaignAuthorityChoice(1);
            l.Esperar(() => contaB.campaign.node == "cl2_10", "decisão B");
            Verificar(contaA.campaign.node == "cl2_09" && contaA.cash == saldoA, "decisão sobrescreveu parceiro");
            a.CampaignAuthorityChoice(0);
            l.Esperar(() => contaA.campaign.node == "cl2_10", "decisão A");
            var fim = new CostaLedger(l.caminho);
            Verificar(fim.Get(contaA.key).campaign.decisions.SequenceEqual(new[] { "cl2_09_equipe" }) &&
                fim.Get(contaB.key).campaign.decisions.SequenceEqual(new[] { "cl2_09_negocio" }) &&
                contaA.cash == saldoA + 3600 && contaB.cash == saldoB + 4350 &&
                l.Par(0).Account.campaign.stage == 0 && l.Par(0).Account.campaign.node == "cl2_09",
                "desfechos, pagamento único e isolamento do observador");
        }

        private static void TestarCenasDaHistoria()
        {
            const string rota = "Assets/HarborPrototype/Resources/Harbor/Cinematics";
            static DirectoryInfo LocalizarRaiz(string pasta)
            {
                var raiz = new DirectoryInfo(pasta);
                while (raiz != null && !Directory.Exists(Path.Combine(raiz.FullName, rota))) raiz = raiz.Parent;
                return raiz;
            }
            var raiz = LocalizarRaiz(Directory.GetCurrentDirectory()) ?? LocalizarRaiz(AppContext.BaseDirectory);
            Verificar(raiz != null, "diretório das aberturas");
            float duracao = 0;
            for (int i = 1; i <= 16; i++)
            {
                string yaml = File.ReadAllText(Path.Combine(raiz.FullName, rota, $"cl2_{i:00}.asset"));
                float Valor(string numero) => float.Parse(numero, CultureInfo.InvariantCulture);
                var planos = Regex.Matches(yaml, @"- seconds:\s*([0-9.]+)\s+dissolve:\s*([0-9.]+)")
                    .Select(m => new CostaCinematic.Shot { seconds = Valor(m.Groups[1].Value), dissolve = Valor(m.Groups[2].Value) }).ToArray();
                var falas = Regex.Matches(yaml, @"- start:\s*([0-9.]+)\s+seconds:\s*([0-9.]+)");
                float segundos = HarborRun.DuracaoDaAberturaColetiva(planos);
                Verificar(planos.Length > 0 && falas.Count > 0 && segundos is > 0 and <= 45 &&
                    falas.All(m => Valor(m.Groups[1].Value) + Valor(m.Groups[2].Value) <= segundos + .02f),
                    "abertura " + i + " termina antes da fala ou fora do limite");
                if (i == 9) duracao = segundos;
            }
            using var l = new Laboratorio(3, transito: true);
            AbrirHistoria(l, "cl2_09", duracao);
            l.Formar(0, 1, 2);
            foreach (var sala in l.salas) sala.JogarHistoriaEmEquipe();
            l.Esperar(() => l.salas.All(s => s.CenaHistoria > 0), "abertura tripla");
            l.salas[1].VotarNaHistoria();
            l.Host.VotarNaHistoria();
            l.Esperar(() => l.salas[1].VotouHistoria && l.Host.VotouHistoria, "dois dos três votos");
            l.Cair(2);
            l.Esperar(() => l.Host.GrupoHistoria == -3 && l.salas[1].GrupoHistoria == -3, "pausa durante a cena");
            for (int i = 0; i < 8; i++) l.Passo();
            Verificar(l.Host.CenaHistoria > 0 && l.salas[1].CenaHistoria > 0 && !l.Host.VotouHistoria &&
                !l.salas[1].VotouHistoria, "queda do único não votante pulou cena ou reteve votos");
            l.salas[1].VotarNaHistoria();
            l.Esperar(() => l.salas[1].VotouHistoria, "novo voto sem consenso");
            Verificar(l.Host.CenaHistoria > 0, "reaproveitou voto anterior à queda");
            l.Host.VotarNaHistoria();
            l.Esperar(() => l.Host.CenaHistoria == 0 && l.salas[1].CenaHistoria == 0, "consenso dos presentes");
            l.Voltar(2);
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 3 && s.CenaHistoria == 0), "sem repetir abertura na reconexão");
            string id = l.Host.CampaignAuthorityView.runId;
            l.gravacoesRestantes = 0;
            l.salas[1].SairDaHistoriaEmEquipe();
            l.Esperar(() => l.errosDeDisco > 0 && l.Host.CampaignAuthorityView.savePending, "falha ao separar");
            Verificar(l.Host.gruposDaHistoria.Count == 1, "separação parcial");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 0 && s.CampaignAuthorityView.runId != id), "saída voluntária");
            foreach (var sala in l.salas) sala.JogarHistoriaEmEquipe();
            l.Esperar(() => l.salas.All(s => s.CenaHistoria > 0), "segunda formação");
            l.Host.ClearCampaignAuthority();
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 0 && s.CenaHistoria == 0 && !s.VotouHistoria), "limpeza da autoridade");
            Verificar(l.Host.campaignAuthorityRuns.Values.Distinct().Count() == 3, "o livro recriou um grupo sem nova adesão");
        }

        private static void TestarInterrupcoesDaHistoria()
        {
            using var l = new Laboratorio(4, transito: true);
            AbrirHistoria(l, "cl2_09", 2.5f);
            l.Formar(0, 1, 2, 3);
            for (int i = 0; i < 3; i++)
            {
                var cliente = l.salas[i];
                cliente.JogarHistoriaEmEquipe();
                l.Esperar(() => cliente.GrupoHistoria == 1, "adesão ao grupo de quatro");
            }
            l.salas[3].JogarHistoriaEmEquipe();
            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 4 && s.CenaHistoria > 0), "abertura para os quatro");
            var run = l.Host.gruposDaHistoria.Single();
            int etapaInicial = run.Execution.Data.stage;
            var capitulo = l.Host.Campaign.Current(l.Par(0).Account.campaign);
            foreach (int indice in new[] { -1, capitulo.stages.Length })
            {
                run.Execution.Data.stage = indice;
                Verificar(!CostaCampaignExecution.Valid(run.Execution.Data, capitulo) && l.Host.AtorDaEtapa(run) == null,
                    "etapa ativa fora dos limites");
            }
            run.Execution.Data.stage = etapaInicial;
            float noInicio = run.Execution.Data.elapsed;
            l.salas[2].VotarNaHistoria();
            l.Esperar(() => l.salas[2].VotouHistoria, "voto sem consenso");
            Verificar(run.Execution.Data.elapsed == noInicio, "simulação da etapa durante a abertura");
            l.Esperar(() => l.salas.All(s => s.CenaHistoria == 0), "encerramento natural");
            float antes = run.Execution.Data.elapsed;
            l.Host.TickCampaignAuthorityHost(.12f);
            Verificar(Math.Abs(run.Execution.Data.elapsed - antes - .12f) < .001, "o mesmo grupo avançou múltiplas vezes em um tick");
            int saldo = l.Par(2).Account.cash;
            l.salas[2].CampaignAuthorityAbandon();
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(run.Execution.Data.outcome == CostaCampaignExecution.Outcome.Active, "abandono por outro jogador");
            string execucao = run.Execution.Data.runId;
            l.Host.FailCampaignAuthority(l.Par(3));
            l.Esperar(() => l.salas.All(s => s.CampaignAuthorityView?.outcome == CostaCampaignExecution.Outcome.Failed),
                "falha coletiva");
            l.salas[0].CampaignAuthorityRetry();
            l.salas[3].CampaignAuthorityRetry();
            l.Esperar(() => l.salas.All(s => s.CampaignAuthorityView is { outcome: CostaCampaignExecution.Outcome.Active } d &&
                d.runId != execucao && d.runId == run.Execution.Data.runId), "retry da equipe");
            Verificar(saldo == l.Par(2).Account.cash && l.salas.All(s => !s.noticeEvents.Contains(39)), "retry ou abandono concedeu prêmio");
            l.Cair(2);
            l.Esperar(() => l.Host.GrupoHistoria == -4, "pausa para um dos quatro");
            l.Esperar(() => l.Host.GrupoHistoria == 0, "prazo de retorno esgotado", 240, .25f);
            l.Voltar(2);
            l.Esperar(() => l.salas[2].CampaignAuthorityView != null && l.salas[2].GrupoHistoria == 0, "retorno pessoal");
            Verificar(l.Host.gruposDaHistoria.Count == 0 && l.Host.campaignAuthorityRuns.Values.Distinct().Count() == 4,
                "estado coletivo órfão após expiração");
            CostaCampaign.TryPoint("station", out var ponto);
            l.Posicionar(0, ponto);
            l.Host.CampaignAuthorityUse(l.Host.CampaignAuthorityView);
            l.Esperar(() => l.Host.CampaignAuthorityView.stage == 1, "jogador continua independentemente");
            l.salas[3].JogarHistoriaEmEquipe();
            l.Esperar(() => l.salas[3].noticeEvents.Contains(PedidoHistoriaRecusado), "etapas diferentes rejeitadas");
            Verificar(l.Host.gruposDaHistoria.Count == 0 && l.Par(3).Account.campaign.stage == 0, "squad com etapas divergentes");
        }

        // Dublês da cena, restritos ao executável de testes: piso plano de Cena.cs,
        // sem malha Unity. O posicionamento, autoridade, recibos e TCP são os da sessão.
        private static class NavMesh
        {
            internal const int AllAreas = -1;
            internal static bool SamplePosition(Vector3 p, out global::UnityEngine.AI.NavMeshHit hit, float raio, int areas)
            {
                hit = new global::UnityEngine.AI.NavMeshHit { position = p };
                return true;
            }
            internal static bool Raycast(Vector3 a, Vector3 b, out global::UnityEngine.AI.NavMeshHit hit, int areas)
            {
                hit = default;
                return false;
            }
        }

        private static void TestarTodaHistoriaEmEquipe(int final)
        {
            using var l = new Laboratorio(2, transito: true);
            var host = l.Host;
            AbrirHistoria(l, "cl2_01");
            l.Formar(0, 1);
            var contas = new[] { l.Par(0).Account, l.Par(1).Account };
            int etapas = 0;
            for (int cap = 1; cap <= 16; cap++)
            {
                string chave = $"cl2_{cap:00}";
                bool MesmaEtapa(int n) => l.salas.All(s => s.CampaignAuthorityView is { } d &&
                    d.node == chave && d.stage == n && !d.savePending);
                l.Esperar(() => MesmaEtapa(0), $"preparo de {chave}");
                var no = host.Campaign.Current(contas[0].campaign);
                host.JogarHistoriaEmEquipe();
                l.Esperar(() => host.GrupoHistoria == 1, $"primeira adesão a {chave}");
                l.salas[1].JogarHistoriaEmEquipe();
                l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 2), $"início de {chave}");
                var run = host.gruposDaHistoria.Single();
                int anterior = -1;
                while (!run.Execution.Ready)
                {
                    var d = run.Execution.Data;
                    int n = d.stage;
                    Verificar(d.outcome == CostaCampaignExecution.Outcome.Active && n > anterior, "etapa não avançou: " + chave + "/" + n);
                    anterior = n;
                    var etapa = no.stages[n];
                    Verificar(CostaCampaign.StagePoint(no, etapa, out var ponto), "sem destino: " + chave);
                    int i = n % 2;
                    if (cap == 15 && n is 0 or 1 or 3)
                    {
                        l.Esperar(() => MesmaEtapa(n) && host.ResponsavelHistoria > 0 &&
                            l.salas[1].ResponsavelHistoria == host.ResponsavelHistoria, "papel do golpe " + n);
                        i = host.ResponsavelHistoria == l.Id(0) ? 0 : 1;
                        int outro = 1 - i;
                        l.Posicionar(outro, ponto);
                        l.salas[outro].CampaignAuthorityUse(l.salas[outro].CampaignAuthorityView);
                        l.Esperar(() => l.salas[outro].noticeEvents.Contains(AcaoDeOutro), "papel incorreto " + n);
                        Verificar(run.Execution.Data.stage == n, "ação atribuída ao parceiro");
                    }
                    var p = l.Par(i);
                    string onde = chave + "/" + n + ": " + etapa.type;
                    if (!CostaCampaignExecution.Habilitada(no, etapa, contas[0].campaign))
                        host.TickCampaignAuthorityHost(.05f);
                    else switch (etapa.type)
                    {
                        case CostaCampaign.StageType.LootCollect:
                        case CostaCampaign.StageType.WorldContact:
                            if (etapa.anchor == "cais_calado") ponto = CostaCampaignExecution.Mensageiro(d.elapsed);
                            if (chave == "cl2_10") ponto = host.traffic.Incident.escolta;
                            if (chave == "cl2_07" && final == 1) CostaCampaign.TryPoint(etapa.transfer, out ponto);
                            l.Posicionar(i, ponto, etapa.anchor == "lista_hotel");
                            l.Esperar(() => MesmaEtapa(n), "objetivo recebido: " + onde);
                            if (CostaCampaignExecution.RadioDoGrandeGolpe(chave, n))
                            {
                                int sinal = CostaCampaignExecution.SequenciaDoRadio(run.Execution.Data.runId);
                                if (final == 0)
                                {
                                    l.salas[i].noticeEvents.Clear();
                                    l.salas[i].CampaignAuthorityUse(l.salas[i].CampaignAuthorityView, sinal + 1);
                                    l.Esperar(() => l.salas[i].noticeEvents.Contains(37), "sinal incorreto recusado");
                                    Verificar(run.Execution.Data.stage == n && run.Execution.Data.outcome ==
                                        CostaCampaignExecution.Outcome.Active, "rádio não reseta a missão com sinal errado");

                                    int papelAntes = l.Id(i);
                                    l.Cair(1);
                                    l.Esperar(() => host.GrupoHistoria == -2, "sala pausa durante a etapa do rádio");
                                    l.Voltar(1);
                                    l.Esperar(() => MesmaEtapa(n) && host.ResponsavelHistoria == papelAntes &&
                                        host.GrupoHistoria == 2, "rádio volta à mesma pessoa e etapa");
                                    l.Posicionar(i, ponto);
                                    Verificar(CostaCampaignExecution.SequenciaDoRadio(run.Execution.Data.runId) == sinal,
                                        "o rádio mantém a sequência após reconexão do operador");
                                }
                                l.salas[i].CampaignAuthorityUse(l.salas[i].CampaignAuthorityView, sinal);
                                l.Esperar(() => MesmaEtapa(n + 1), "rádio confirmado nos dois perfis");
                                Verificar(contas.All(c => c.campaign.execution?.stage == n + 1),
                                    "progresso da operação salvo nos dois perfis");
                            }
                            else if (etapa.terminal)
                                l.salas[i].CampaignAuthorityUse(l.salas[i].CampaignAuthorityView, CostaHackingMinigame.Codigo(chave, n));
                            else
                                l.salas[i].CampaignAuthorityUse(l.salas[i].CampaignAuthorityView);
                            l.Esperar(() => run.Execution.Data.stage > n, "interação: " + onde);
                            break;
                        case CostaCampaign.StageType.ReachLocation:
                            if (chave == "cl2_07" && final == 1) CostaCampaign.TryPoint(etapa.transfer, out ponto);
                            l.Posicionar(i, ponto);
                            l.Esperar(() => run.Execution.Data.stage > n, "chegada: " + onde, etapa.escoltarTestemunha ? 560 : 100);
                            break;
                        case CostaCampaign.StageType.CombatEliminate:
                            // O piso do cenário simulado acompanha o andar autorado.
                            Physics.PisoDoEnsaio = ponto.y;
                            try
                            {
                            l.Posicionar(i, ponto);
                            l.Esperar(() => run.Execution.Data.guards.Length > 0, "guarda conjunto: " + onde);
                            if (final == 0 && CostaCampaignExecution.PatamarDiscreto(no, etapa, out var patamar))
                            {
                                // Só a geometria é simulada. O cliente usa a
                                // interação normal, que o host confirma e grava.
                                Physics.PisoDoEnsaio = patamar.y;
                                Physics.LajeFurtivaDoEnsaio = true;
                                l.Posicionar(i, patamar, agachar: true);
                                l.Esperar(() => MesmaEtapa(n), "chegou ao patamar: " + onde);
                                l.salas[i].CampaignAuthorityUse(l.salas[i].CampaignAuthorityView);
                                l.Esperar(() => run.Execution.Data.stage == n + 1 && MesmaEtapa(n + 1),
                                    "rota discreta confirmada para a dupla: " + onde);
                                Verificar(contas.All(c => c.campaign.node == chave &&
                                    c.campaign.execution?.stage == n + 1), "ambos persistiram a mesma etapa do patamar");
                                break;
                            }
                            // O combate real depende do motor. Simule a baixa na fronteira
                            // interna do host, nunca por um comando "matei o guarda".
                            foreach (var guarda in run.Execution.Data.guards)
                                Verificar(run.Execution.Hit(guarda.id, guarda.health, out var caiu) && caiu, "estado do guarda");
                            host.TickCampaignAuthorityHost(.05f);
                            }
                            finally { Physics.PisoDoEnsaio = 0f; Physics.LajeFurtivaDoEnsaio = false; }
                            break;
                        case CostaCampaign.StageType.VehicleDelivery:
                        case CostaCampaign.StageType.DriveGate:
                            // Injetar a observação do carro na autoridade: sem simulação
                            // da física. Não escrever no estado da missão nem na carteira.
                            int id = etapa.vehicleId;
                            var carro = host.hostCars[id];
                            void Posicao(Vector3 lugar, float velocidade)
                            {
                                carro.pos = p.Pose.pos = lugar;
                                carro.speed = velocidade;
                                host.TickSideJobs(.05f);
                                host.TickCampaignAuthorityHost(.05f);
                            }
                            if (CostaCampaignExecution.EtapaDeResgate(chave, n))
                            {
                                int escolhaDoResgate = final == 0 ? 1 : 2;
                                Verificar(CostaCampaignExecution.PontoDeResgate(escolhaDoResgate, out var aliado),
                                    "ponto da pessoa escolhida: " + onde);
                                l.Esperar(() => MesmaEtapa(n), "evacuação sincronizada antes de escolher");
                                l.Posicionar(i, aliado);
                                l.salas[i].CampaignAuthorityUse(l.salas[i].CampaignAuthorityView);
                                l.Esperar(() => MesmaEtapa(n) && l.salas.All(s =>
                                    s.CampaignAuthorityView.resgatado == escolhaDoResgate), "escolha confirmada sem pular o embarque");
                                Verificar(contas.All(c => c.campaign.execution?.resgatado == escolhaDoResgate),
                                    "ambos persistiram a mesma pessoa do resgate");
                            }
                            p.Pose.vehicle = id;
                            carro.driver = p.Pose.id;
                            if (etapa.type == CostaCampaign.StageType.DriveGate)
                            {
                                if ((chave == "cl2_01" || chave == "cl2_08") && final == 1)
                                    Verificar(CostaCampaign.TryPoint(etapa.transfer, out ponto), "desvio da dupla: " + onde);
                                Posicao(ponto + Vector3.back * 10f, 11f);
                                Posicao(ponto + Vector3.back * 6f, 11f);
                                if (chave == "cl2_01")
                                {
                                    int estrelas = final == 1 ? 1 : 2;
                                    Verificar(l.Par(0).Pose.wantedLevel == estrelas && l.Par(1).Pose.wantedLevel == estrelas,
                                        "a saída escolhida pelo motorista define o nível da dupla: " + onde);
                                }
                            }
                            else
                            {
                                if (CostaCampaignExecution.EmbarqueDaHistoria(chave, n, run.Execution.Data.resgatado, out var origem))
                                {
                                    for (int k = 0; k < 100 && !run.Escolta.Current.boarded; k++)
                                        Posicao(origem + 2f * Vector3.right, 0);
                                    Verificar(run.Escolta.Current.boarded, "embarque: " + onde);
                                }
                                if (chave == "cl2_10")
                                {
                                    host.traffic.Incident = new CostaTraffic.CityEvent { escolta = ponto + Vector3.right * 15 };
                                    Posicao(ponto, 0);
                                    Verificar(run.Execution.Data.stage == n, "entrega no ponto fixo sem o comboio");
                                    host.traffic.Incident.interceptado = true;
                                    ponto = host.traffic.Incident.escolta;
                                }
                                for (int k = 0; k < 65 && run.Execution.Data.stage == n; k++) Posicao(ponto, 0f);
                            }
                            Verificar(run.Execution.Data.stage > n, "condução: " + onde);
                            p.Pose.vehicle = -1;
                            p.Pose.revision++;
                            carro.driver = 0;
                            carro.speed = 0;
                            break;
                        case CostaCampaign.StageType.EscapePolice:
                            if (CostaCampaignExecution.ConclusaoLimpaDaFuga(no, etapa))
                            {
                                l.Par(1).Pose.wantedLevel = 1;
                                l.Posicionar(0, ponto);
                                host.TickCampaignAuthorityHost(.05f);
                                Verificar(run.Execution.Data.stage == n, "parceiro procurado não fecha o hotel");
                                l.Par(1).Pose.wantedLevel = 0;
                                l.Esperar(() => MesmaEtapa(n + 1), "hotel termina sem criar alerta dos dois lados");
                                Verificar(l.Par(0).Pose.wantedLevel == 0 && l.Par(1).Pose.wantedLevel == 0, "nenhuma perseguição imposta");
                                break;
                            }
                            host.TickCampaignAuthorityHost(.05f);
                            Verificar(l.Par(0).Pose.wantedLevel > 0 && l.Par(1).Pose.wantedLevel > 0, "perseguição pessoal: " + onde);
                            l.Par(0).Pose.wantedLevel = 0;
                            host.TickCampaignAuthorityHost(.05f);
                            Verificar(run.Execution.Data.stage == n, "deixou o parceiro para trás");
                            l.Par(1).Pose.wantedLevel = 0;
                            host.TickCampaignAuthorityHost(.05f);
                            break;
                        case CostaCampaign.StageType.KeyChoice:
                            l.Posicionar(0, ponto);
                            l.Posicionar(1, ponto + Vector3.right);
                            l.Esperar(() => l.salas.All(s => s.GrupoHistoria == 0 && s.CampaignAuthorityView?.outcome ==
                                CostaCampaignExecution.Outcome.Ready && !s.CampaignAuthorityView.savePending), "reunião " + onde);
                            break;
                        default: throw new InvalidOperationException("tipo sem teste " + onde);
                    }
                    Verificar(run.Execution.Data.stage > n, "parou em " + onde);
                    etapas++;
                }
                // Império requer 2–3 negócios e Rui ou chefes; fechar todos os
                // negócios deixa a equipe sem saída e habilita apenas a Queda.
                int escolha = cap == 16 ? final : cap is not (2 or 6) && no.choices.Length > 1 &&
                    (final == 2 || final == 1 && cap is 7 or 12 or 14) ? 1 : 0;
                Verificar(contas.All(c => CostaCampaign.Available(no.choices[escolha], c.campaign)), "rota bloqueada " + chave);
                if (cap == 16)
                {
                    int indisponivel = Array.FindIndex(no.choices, o => !CostaCampaign.Available(o, contas[0].campaign));
                    Verificar(indisponivel >= 0, "desfecho não condicionado");
                    host.CampaignAuthorityChoice(indisponivel);
                    for (int t = 0; t < 10; t++) l.Passo();
                    Verificar(contas[0].campaign.node == chave && contas[0].campaign.decisions.Length == 15,
                        "atalho para um final bloqueado");
                }
                string proximo = no.choices[escolha].next;
                foreach (var cliente in l.salas) cliente.CampaignAuthorityChoice(escolha);
                l.Esperar(() => contas.All(c => c.campaign.node == proximo && c.campaign.decisions.Length == cap), "decisão " + chave);
                var recarregado = new CostaLedger(l.caminho);
                foreach (var conta in contas)
                {
                    var disco = recarregado.Get(conta.key);
                    Verificar(disco.campaign.node == proximo && disco.cash == conta.cash &&
                        disco.campaign.decisions.Distinct().Count() == cap, "histórico salvo " + chave);
                }
            }
            string destino = final switch { 0 => "cl2_liberdade", 1 => "cl2_imperio", _ => "cl2_queda" };
            Verificar(contas.All(c => c.campaign.node == destino), destino);
            Console.WriteLine($"  {destino}: 16 capítulos, {etapas} etapas observadas em dupla e 16 reaberturas do livro.");
        }
    }
}
