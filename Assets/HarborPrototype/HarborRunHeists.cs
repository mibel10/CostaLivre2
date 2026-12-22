using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaHeistPlan;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaHeistRun planoSolo;
        private CostaLedger livroDoPlanoSolo;
        private string avisoDoPlano = "";
        private int alvoDoPlano;

        private string golpeApresentado;

        private bool IniciarCenaDoGolpe()
        {
            var plano = session.Online ? session.GolpeAtual?.plano : planoSolo;
            if (plano == null || plano.id == golpeApresentado || plano.alvo < 2 ||
                plano.fase != Fase.Preparacao || inMenu || pausedForFocus || deathScreen.BlocksGameplay ||
                overlay != FieldOverlay.None && (overlay != FieldOverlay.Heists || !session.Online) ||
                car != null || secondPlayer != null || vehicleMotion.Active || session.Connecting ||
                (session.Online ? session.Local == null || session.Local.wantedLevel > 0 : pursuit || wantedLevel > 0)) return false;
            var vista = PlanoVisivel;
            if (vista == null || vista.tempoCena < 0 || vista.tempoCena > (session.Online ? 7800 : 2000) ||
                vista.membro < 0 || vista.votosCena == (1 << vista.equipe) - 1) return false;
            // Quem não é líder ainda está na tela de preparação quando chega a confirmação do host.
            // Só dispense o planejador dessa equipe, nunca outro menu nem uma conversa pessoal.
            if (overlay == FieldOverlay.Heists) CloseOverlay();
            golpeApresentado = plano.id;
            var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/golpe_" + plano.alvo);
            if (cena?.lines == null || cena.lines.Length != 2 ||
                !EncenaContato(cena, "Bia", CostaSession.NomeGolpe(plano.alvo),
                    L(cena.lines[0].english, cena.lines[0].portuguese), InstrucaoDoPlano(vista))) return false;
            if (session.Online)
            {
                cinematics.VotarParaPular = VotarNaCena;
                AtualizarVotacaoDaCena();
            }
            return true;
        }

        private void VotarNaCena()
        {
            if (session.GolpeAtual?.plano?.id == golpeApresentado && !cinematics.VotoEnviado)
                session.ComandarGolpe(Acao.PularCena);
        }

        private void AtualizarVotacaoDaCena()
        {
            var vista = session.GolpeAtual;
            if (!session.Online || vista?.plano?.id != golpeApresentado || vista.tempoCena < 0 ||
                vista.plano.fase != Fase.Preparacao || deathScreen.BlocksGameplay || car != null || session.Local?.wantedLevel > 0)
            {
                if (vista?.pausa == true) golpeApresentado = null;
                cinematics.Finish();
                return;
            }
            cinematics.Sincronizar(vista.tempoCena * .001f);
            cinematics.VotoEnviado = (vista.votosCena & (1 << vista.membro)) != 0;
            if (vista.votosCena == (1 << vista.equipe) - 1)
            {
                cinematics.VotarParaPular = null;
                cinematics.Skip();
            }
        }

        private int ContratoProximo()
        {
            if (car != null || !PodePlanejarGolpe || (session.Online ? session.GolpeAtual?.plano : planoSolo) is { Encerrado: false }) return -1;
            for (int i = 2; i < 4; i++)
                if ((player.transform.position - CostaSession.Contratante(i)).sqrMagnitude < 9f) return i;
            return -1;
        }
        private GUIStyle prosaDoPlano;
        private float proximoTickDoPlano;
        private Fase? ultimaFaseGolpeHud;
        private Papel? hudPapelCache;
        private bool hudExecucaoOuFugaCache;
        private bool hudAlertaVigiaCache;
        private string hudPapelTextoCache = "";
        private bool UsandoPlanoSolo => session?.Online == false && planoSolo?.EmJogo == true;
        private CostaSession.GolpeVista PlanoVisivel => session?.Online == true ? session.GolpeAtual :
            CostaSession.VistaDoPlano(planoSolo, "solo", jobs?.Ledger.Recebivel("solo") ?? 0, jobs.Account.heists);

        private void AtualizarPlanoSolo()
        {
            if (jobs == null || session == null || session.Online || session.Hosting || session.Connecting || !worldReady) return;
            if (!ReferenceEquals(livroDoPlanoSolo, jobs.Ledger))
            {
                livroDoPlanoSolo = jobs.Ledger;
                planoSolo = null;
                foreach (var run in jobs.Ledger.Assaltos())
                    if (run.solo && run.Indice("solo") >= 0) planoSolo = run;
            }
            if (Time.unscaledTime < proximoTickDoPlano) return;
            proximoTickDoPlano = Time.unscaledTime + .5f;
            if (planoSolo != null)
            {
                var proximo = planoSolo.Copiar();
                bool falha = encounter.Health <= 0 || deathScreen.BlocksGameplay ||
                    planoSolo.fase == Fase.Execucao && planoSolo.abordagem == Abordagem.Furtiva && wantedLevel > 0 ||
                    planoSolo.veiculo >= 0 && cars[planoSolo.veiculo].Wrecked;
                if (proximo.Observar(CostaSession.AgoraDoGolpe, true, falha) && jobs.Ledger.SalvarAssalto(proximo, planoSolo.revisao))
                    planoSolo = proximo;
                if ((planoSolo.fase == Fase.PagamentoPendente || planoSolo.Encerrado) && jobs.Ledger.ResolverAssalto(planoSolo.id))
                    planoSolo = jobs.Ledger.Assalto(planoSolo.id);
            }
            jobs.Ledger.PagarRecebiveis();
        }

        private bool PodePlanejarGolpe => !CenaLocalIsolada && worldReady && session != null && !session.UsesChaosRounds &&
            !deathScreen.BlocksGameplay && football == null && !(session.Online && session.Local?.police == true);

        private void AbrirPlanejadorDeGolpe()
        {
            if (!PodePlanejarGolpe) return;
            if (inMenu && pauseMenu) ResumeRun();
            inMenu = pauseMenu = false;
            if (menuStage != null) menuStage.gameObject.SetActive(false);
            OpenOverlay(FieldOverlay.Heists);
        }

        private void CriarPlanoPelaInterface()
        {
            avisoDoPlano = "";
            if (session?.Online == true)
            {
                if (session.Local.squad <= 0) { avisoDoPlano = L("Create or join a squad in Multiplayer first.", "Crie ou entre num esquadrão em Multiplayer primeiro."); return; }
                session.PedirGolpe(alvoDoPlano);
                return;
            }
            if (jobs.InProgress || harborJob || FreteAtivo || suspendedCampaign != null || segundaFrentePorto)
            { avisoDoPlano = L("Finish or leave the current contract first.", "Termine ou deixe o contrato atual primeiro."); return; }
            var novo = CostaHeistRun.Criar("solo-slot-" + CostaSlots.Atual, true, alvoDoPlano, new[] { "solo" }, new[] { L("You", "Você") });
            if (!jobs.Ledger.SalvarAssalto(novo)) avisoDoPlano = L("Save busy or unavailable.", "Save ocupado ou indisponível.");
            else { planoSolo = novo; livroDoPlanoSolo = jobs.Ledger; }
        }

        private void ComandoDoPlanejador(Acao acao, int valor = 0)
        {
            if (session.Online) { session.ComandarGolpe(acao, valor); return; }
            if (planoSolo == null) return;
            var proximo = planoSolo.Copiar();
            int objetivo = CostaSession.ProximoObjetivo(planoSolo, 0);
            if (acao == Acao.Objetivo && planoSolo.fase == Fase.Fuga && !planoSolo.TrechoDeFuga) acao = Acao.Extrair;
            int veiculo = car == null ? -1 : Array.IndexOf(cars, car);
            bool apto = encounter.Health > 0 && !deathScreen.BlocksGameplay && soloSeat < 0 && soloLift < 0 &&
                !vehicleMotion.Active && !Sliding && rollClock <= 0;
            if (!CostaSession.ValidarAcaoNoMundo(planoSolo, 0, acao, objetivo, player.transform.position, apto,
                car != null, veiculo, car?.Speed ?? 0f, wantedLevel, crouching) ||
                !proximo.Agir("solo", planoSolo.revisao, acao, acao == Acao.Objetivo ? objetivo : valor,
                    CostaSession.AgoraDoGolpe, veiculo) || !jobs.Ledger.SalvarAssalto(proximo, planoSolo.revisao))
            { avisoDoPlano = L("Action rejected or not saved. Check the objective and retry.", "Ação recusada ou não salva. Confira o objetivo e tente novamente."); return; }
            bool alerta = planoSolo.fase != proximo.fase && proximo.fase == Fase.Execucao && proximo.abordagem == Abordagem.Forcada;
            bool entrouEmFuga = proximo.fase == Fase.Fuga && !proximo.PodeDesviar &&
                (planoSolo.fase != proximo.fase || acao == Acao.Rota && planoSolo.PodeDesviar);
            planoSolo = proximo;
            if (alerta) StartPursuit(.45f, nivelDaMissao: 2);
            if (entrouEmFuga)
            {
                int nivelFuga = CostaHeistCoopRegras.NivelDeFuga(1, proximo.abordagem == CostaHeistPlan.Abordagem.Forcada);
                if (proximo.alvo == 3 && proximo.rota == 1) nivelFuga = Mathf.Min(5, nivelFuga + 1);
                StartPursuit(PerfilProcurado.Para(nivelFuga).Resposta, nivelDaMissao: nivelFuga);
            }
            avisoDoPlano = "";
        }

        private bool UsarObjetivoDoPlano()
        {
            var vista = PlanoVisivel;
            var run = vista?.plano;
            if (run == null || !run.EmJogo || run.pausa || vista.concluido ||
                !CostaJobs.Near(player.transform.position, vista.ponto, 4.5f)) return false;
            ComandoDoPlanejador(Acao.Objetivo);
            return true;
        }

        private static string NomeDaFase(Fase fase) => fase switch
        {
            Fase.Planejamento => L("Planning", "Planejamento"), Fase.Preparacao => L("Preparation", "Preparação"),
            Fase.Execucao => L("Execution", "Execução"), Fase.Fuga => L("Getaway", "Fuga"),
            Fase.PagamentoPendente => L("Saving result", "Salvando resultado"), Fase.Concluido => L("Completed", "Concluído"),
            Fase.Abandonado => L("Abandoned", "Abandonado"), Fase.Interrompido => L("Interrupted safely", "Interrompido com segurança"),
            _ => L("Failed", "Falhou")
        };

        private static string NomeDoPapel(Papel papel) => papel switch
        {
            Papel.Operador => L("Operator", "Operador"), Papel.Vigia => L("Lookout", "Vigia"),
            Papel.Motorista => L("Driver", "Motorista"), _ => L("Support", "Apoio")
        };

        private string InstrucaoDoPlano(CostaSession.GolpeVista vista)
        {
            var run = vista.plano;
            if (run.pausa) return L("Waiting for the original team to reconnect (60s maximum).", "Aguardando a equipe original reconectar (até 60s).");
            if (run.Encerrado) return run.motivo ?? NomeDaFase(run.fase);
            if (run.fase == Fase.Planejamento) return L("Choose a plan, assign roles, everybody ready, then launch.", "Escolha o plano, distribua papéis, todos prontos e então inicie.");
            if (run.fase == Fase.PagamentoPendente) return L("Escape accepted. Durable reward pending; do not restart the heist.", "Fuga aceita. Recompensa durável pendente; não reinicie o golpe.");
            if (run.PodeDesviar)
                return vista.membro == 0
                    ? L("Cargo recovered. Confirm delivery (+5% resale) or divert (+$1100, +1 star). This is final.",
                        "Carga recuperada. Confirme entrega (+5% nas vendas) ou desvio (+$1100, +1 estrela). A escolha é definitiva.")
                    : L("Waiting for the leader to choose a destination.", "Aguarde o líder escolher o destino.");
            if (run.TrechoDeFuga)
            {
                if (!run.ConduzTrecho(vista.membro))
                    return L("Cover the teammate taking the detour.", "Acompanhe o colega responsável pelo desvio.");
                string desafio = run.alvo == 2
                    ? L("The casino shuttle is gone. Confirm the detour at Mirante", "A van do cassino sumiu. Confirme o desvio no Mirante")
                    : L("Cross the waterfront and confirm the route", "Cruze a orla e confirme o trajeto");
                return desafio + (run.transporte == 1 ? L(" in the reserved vehicle.", " no veículo reservado.") : L(" on foot.", " a pé."));
            }
            if (run.fase == Fase.Fuga)
            {
                string contagem = L($"{vista.feitos}/{vista.equipe} confirmed. ", $"{vista.feitos}/{vista.equipe} confirmados. ");
                if (vista.membro >= 0 && vista.membro < run.membros.Length && run.membros[vista.membro].extraido)
                    return contagem + L("Stay here until the crew confirms.", "Fique aqui até a equipe confirmar.");
                return contagem + (run.transporte == 1
                    ? L("Stop in the reserved vehicle, lose the police and confirm.", "Pare no veículo reservado, despiste a polícia e confirme.")
                    : L("Reach the exit on foot without a wanted level and confirm.", "Chegue a pé e sem nível de procurado à saída e confirme."));
            }
            int objetivo = CostaSession.ProximoObjetivo(run, vista.membro);
            if (objetivo < 0) return L("Hold position while the other roles act.", "Aguarde a ação dos outros papéis.");
            if (run.fase == Fase.Preparacao && objetivo == 0 && run.alvo >= 2)
                return run.alvo == 2 ? L("Meet the casino insider outside the club.", "Encontre o informante do cassino na entrada do clube.")
                    : L("Trace the last shipment on the Calado waterfront.", "Rastreie a última remessa na orla de Calado.");
            if (run.fase == Fase.Preparacao) return objetivo == 0
                ? L("Scout the marked access and secure the access codes.", "Reconheça o acesso marcado e obtenha os códigos.")
                : run.transporte == 1 ? L("Bring a vehicle to the staging point and stop to reserve it.", "Leve um veículo ao ponto de preparação e pare para reservá-lo.")
                : L("Secure the pedestrian escape route.", "Prepare a rota de fuga a pé.");
            long segundos = run.JanelaDaEquipe / 1000;
            string janela = run.solo ? "" : L($" · coordinate in {segundos}s", $" · coordenem em {segundos}s");
            if (run.alvo is 2 or 3)
            {
                string tarefa = objetivo == 2 ? L("Confirm support", "Confirme o apoio") :
                    run.alvo == 2 ? (objetivo == 0 ? L("Enter the casino", "Entre no cassino") : L("Recover the fortune", "Recupere a fortuna")) :
                    (objetivo == 0 ? L("Check the night shipment", "Confira a remessa noturna") : L("Retrieve the cargo", "Recupere a carga"));
                return tarefa + (run.abordagem == Abordagem.Furtiva ? L(" · crouch, no wanted level", " · agache, sem procurado") :
                    L(" · rapid approach", " · abordagem acelerada")) + janela;
            }
            return run.abordagem == Abordagem.Furtiva
                ? L("Crouch at the assigned point without a wanted level", "Agache no ponto do seu papel e fique sem nível de procurado") + janela
                : L("Complete the action at your assigned point", "Conclua a ação no ponto do seu papel") + janela;
        }

        private void DesenharEntradaDoPlanejador()
        {
            if (!worldReady || inMenu || overlay != FieldOverlay.None || deathScreen.BlocksGameplay || session.UsesChaosRounds) return;
            AtualizarHudPapelGolpe(out bool alertaVigia, out string textoPapel);
            Rect safe = Screen.safeArea;
            if (textoPapel.Length > 0)
            {
                Color corAnterior = GUI.color;
                if (alertaVigia)
                    GUI.color = HarborBlockout.Amber;
                GUI.Label(new Rect(safe.xMax - 336, Screen.height - safe.yMin - 74, 324, 24), textoPapel);
                GUI.color = corAnterior;
            }
        }

        private void AtualizarHudPapelGolpe(out bool alertaVigia, out string texto)
        {
            alertaVigia = false;
            texto = "";

            CostaHeistRun runAtivo = session?.Online == true ? session.GolpeAtual?.plano : planoSolo;
            if (runAtivo == null || !runAtivo.EmJogo)
            {
                ultimaFaseGolpeHud = null;
                return;
            }

            if (ultimaFaseGolpeHud.HasValue && ultimaFaseGolpeHud.Value != runAtivo.fase)
                effects?.Play(CostaEffects.Cue.Lock);
            ultimaFaseGolpeHud = runAtivo.fase;

            int idx = session?.Online == true ? (session.GolpeAtual?.membro ?? -1) : 0;
            if (idx < 0 || idx >= runAtivo.membros.Length)
                return;

            Papel papel = runAtivo.membros[idx].papel;
            bool emExecucaoOuFuga = runAtivo.fase == Fase.Execucao || runAtivo.fase == Fase.Fuga;
            float distViatura = policeSystem != null && player != null
                ? policeSystem.DistanciaViaturaMaisProxima(player.transform.position)
                : float.MaxValue;
            bool swatAtiva = policeSystem != null && policeSystem.SwatAtiva;
            alertaVigia = CostaHeistCoopRegras.AlertaVigiaAtivo(
                papel == Papel.Vigia,
                emExecucaoOuFuga,
                distViatura,
                swatAtiva);

            if (hudPapelCache != papel || hudExecucaoOuFugaCache != emExecucaoOuFuga || hudAlertaVigiaCache != alertaVigia)
            {
                hudPapelCache = papel;
                hudExecucaoOuFugaCache = emExecucaoOuFuga;
                hudAlertaVigiaCache = alertaVigia;

                string baseTexto = papel switch
                {
                    Papel.Motorista => L("Driver · -35% PIT in getaway", "Motorista · -35% PIT na fuga"),
                    Papel.Operador => L("Operator · 25s sync window", "Operador · janela 25s"),
                    Papel.Vigia => L("Lookout · patrol radar", "Vigia · alerta de patrulha"),
                    _ => L("Support · +15% intact bonus", "Apoio · +15% bônus intacto")
                };
                hudPapelTextoCache = alertaVigia
                    ? baseTexto + " · " + L("POLICE NEARBY!", "POLÍCIA PRÓXIMA!")
                    : baseTexto;
            }

            texto = hudPapelTextoCache;
        }

        private void DesenharPlanejadorDeGolpe()
        {
            prosaDoPlano ??= new GUIStyle(GUI.skin.label) { wordWrap = true };
            Rect safe = Screen.safeArea;
            // Todas as ações, inclusive a última de uma equipe de quatro, ficam
            // dentro da mesma área de toque/foco. Não depende de roda do mouse.
            float escala = Mathf.Min(1.35f, safe.width / 640f, safe.height / 800f);
            Matrix4x4 anterior = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.center.x - 310f * escala, Screen.height - safe.center.y - 390f * escala, 0),
                Quaternion.identity, Vector3.one * escala);
            GUI.Box(new Rect(0, 0, 620, 780), L("PLANNED HEIST · SQUAD / SOLO", "GOLPE PLANEJADO · ESQUADRÃO / SOLO"));
            var vista = PlanoVisivel;
            var run = vista?.plano;
            GUI.BeginGroup(new Rect(12, 30, 596, 684));
            float y = 0;
            if (run == null || run.Encerrado)
            {
                if (run != null)
                {
                    string parte = run.fase == Fase.Concluido && vista.membro >= 0
                        ? $"{L("Your share", "Sua parte")}: ${Parcela(run, vista.membro)} · " : "";
                    GUI.Label(new Rect(0, y, 560, 65), $"{NomeDaFase(run.fase)} · {run.motivo}\n{parte}{L("Pending credit", "Crédito pendente")}: ${vista.recebivel}", prosaDoPlano); y += 70;
                }
                for (int i = 0; i < 4; i++)
                {
                    if (CostaUi.Button(new Rect(i % 2 * 280, y + i / 2 * 40, 270, 35), (alvoDoPlano == i ? "✓ " : "") + CostaSession.NomeGolpe(i), GUI.skin.button)) alvoDoPlano = i;
                }
                y += 85;
                if (CostaUi.Button(new Rect(0, y, 550, 38), L("Create plan for this target", "Criar plano para este alvo"), GUI.skin.button)) CriarPlanoPelaInterface();
                y += 48;
                GUI.Label(new Rect(0, y, 550, 95), L("Online: 2–4 original squad members. Solo: the same tasks, performed sequentially. Existing quick robberies and contracts remain available.",
                    "Online: 2–4 membros originais do esquadrão. Solo: as mesmas tarefas, feitas em sequência. Roubos rápidos e contratos existentes continuam disponíveis."), prosaDoPlano);
            }
            else
            {
                GUI.Label(new Rect(0, y, 560, 28), $"{CostaSession.NomeGolpe(run.alvo)} · {NomeDaFase(run.fase)} · {vista.segundos}s"); y += 32;
                bool editavel = run.fase == Fase.Planejamento;
                bool lider = vista.membro == 0;
                string[] opcoes = { L("Target", "Alvo"), L("Approach", "Abordagem"), L("Escape", "Fuga"), L("Transport", "Transporte") };
                string[] valores = { CostaSession.NomeGolpe(run.alvo), run.abordagem == Abordagem.Furtiva ? L("Silent controls", "Controles furtivos") : L("Forced entry", "Entrada forçada"),
                    run.alvo == 3 ? (run.rota == 0 ? L("Return the cargo", "Devolver a carga") : L("Divert cargo (+$1100, +1 star)", "Desviar carga (+$1100, +1 estrela)")) :
                    run.alvo == 2 ? (run.rota == 0 ? "Mirante" : "Vértice") :
                    run.rota == 0 ? L("Original safehouse", "Esconderijo original") : L("Fence / exchange", "Receptador / posto de venda"), run.transporte == 0 ? L("On foot", "A pé") : L("Reserved vehicle", "Veículo reservado") };
                for (int i = 0; i < 4; i++)
                {
                    bool habilitado = GUI.enabled; GUI.enabled = habilitado && lider && editavel;
                    if (CostaUi.Button(new Rect(0, y, 550, 34), opcoes[i] + ": " + valores[i] + "  ›", GUI.skin.button))
                        ComandoDoPlanejador((Acao)i, i == 0 ? (run.alvo + 1) % 4 : i == 1 ? 1 - (int)run.abordagem : i == 2 ? 1 - run.rota : 1 - run.transporte);
                    GUI.enabled = habilitado; y += 40;
                }
                if (lider && run.PodeDesviar)
                {
                    if (CostaUi.Button(new Rect(0, y, 265, 34), L("Deliver cargo", "Entregar carga"), GUI.skin.button))
                        ComandoDoPlanejador(Acao.Rota, 0);
                    if (CostaUi.Button(new Rect(275, y, 265, 34), L("Divert cargo", "Desviar carga"), GUI.skin.button))
                        ComandoDoPlanejador(Acao.Rota, 1);
                    y += 42;
                }
                foreach (var membro in run.membros)
                {
                    string estado = editavel ? (membro.pronto ? L("ready", "pronto") : L("not ready", "não pronto"))
                        : run.fase == Fase.Fuga && !run.TrechoDeFuga
                            ? (membro.extraido ? L("exit confirmed", "saída confirmada") : L("exit pending", "saída pendente")) : "";
                    GUI.Label(new Rect(0, y, 550, 25), $"{membro.nome} · {NomeDoPapel(membro.papel)}" +
                        (estado.Length == 0 ? "" : " · " + estado));
                    y += 27;
                }
                if (editavel && vista.membro >= 0)
                {
                    var proprio = run.membros[vista.membro];
                    if (!run.solo && CostaUi.Button(new Rect(0, y, 270, 34), L("Change my role", "Trocar meu papel"), GUI.skin.button))
                        ComandoDoPlanejador(Acao.Papel, ((int)proprio.papel + 1) % 4);
                    if (CostaUi.Button(new Rect(280, y, 270, 34), proprio.pronto ? L("Not ready", "Não pronto") : L("Ready", "Pronto"), GUI.skin.button)) ComandoDoPlanejador(Acao.Pronto);
                    y += 42;
                    bool habilitado = GUI.enabled;
                    GUI.enabled = habilitado && lider && !run.pausa && PapeisValidos(run) && Array.TrueForAll(run.membros, m => m.pronto);
                    if (lider && CostaUi.Button(new Rect(0, y, 550, 36), L("Launch the agreed plan", "Iniciar o plano combinado"), GUI.skin.button))
                    {
                        ComandoDoPlanejador(Acao.Iniciar);
                        if (!session.Online && planoSolo?.fase == Fase.Preparacao) CloseOverlay();
                    }
                    GUI.enabled = habilitado;
                    y += 44;
                }
                GUI.Label(new Rect(0, y, 550, 100), InstrucaoDoPlano(vista), prosaDoPlano); y += 105;
                GUI.Label(new Rect(0, y, 550, 60), run.alvo == 2
                    ? L("Four base shares per person, plus one for each confirmed contribution. Only completed stages count.",
                        "Quatro cotas por pessoa e mais uma por contribuição confirmada. Só contam etapas concluídas.")
                    : L("Silent success unlocks +10% loot sales. Reserving a vehicle adds $400 to the team pool.",
                        "Sucesso furtivo libera +10% nas vendas de saque. Reservar veículo soma $400 ao prêmio da equipe."), prosaDoPlano); y += 65;
                if (run.fase != Fase.PagamentoPendente && CostaUi.Button(new Rect(0, y, 550, 33), L("Abandon operation (whole original team)", "Abandonar operação (toda a equipe original)"), GUI.skin.button)) ComandoDoPlanejador(Acao.Abandonar);
            }
            GUI.EndGroup();
            GUI.Label(new Rect(16, 718, 580, 23), !string.IsNullOrEmpty(avisoDoPlano) ? avisoDoPlano : session.Online ? session.CurrentNotice : jobs.Notice);
            if (CostaUi.Button(new Rect(16, 744, 588, 32), L("Back to the world", "Voltar ao mundo"), GUI.skin.button)) CloseOverlay();
            GUI.matrix = anterior;
        }
    }
}
