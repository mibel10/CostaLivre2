using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using Pessoa = CostaLivre.CostaElencoDaCampanha.Pessoa;
using PaginaDiario = CostaLivre.CostaInterfaceNativa.PaginaDiario;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GUIStyle campaignProse;
        private GUIStyle campaignConsequenceStyle;
        private CostaCampaignRunner suspendedCampaign;
        private CostaInterfaceNativa.Diario diario;
        private int EscopoDoDiario => diario.Escopo(suspendedCampaign != null);
        private bool VoltarPaginaDoDiario() => diario.Voltar(suspendedCampaign != null);
        private string replayRecord;
        private double replayStart;
        private int replayShots, replayHits, replayDamage;
        private bool replayHitThisShot;
        private readonly int[] penteAntesDoReplay = new int[HarborArsenal.Knife + 1];
        private int armaAntesDoReplay, armaPesadaAntesDoReplay, vidaAntesDoReplay;
        private Vector3 posicaoAntesDoReplay;
        private float rumoAntesDoReplay;
        private static string ReplayRecordKey(string node, string field) =>
            CostaSlots.ChaveProgresso("CostaReplay.v1." + node + "." + field);
        private static string ReplayMedal(int tier) => tier switch
        {
            4 => L("Platinum", "Platina"), 3 => L("Gold", "Ouro"), 2 => L("Silver", "Prata"),
            1 => L("Bronze", "Bronze"), _ => L("Unranked", "Sem medalha")
        };

        private void RecordReplay()
        {
            if (replayRecord == null || suspendedCampaign == null || campaignRunner?.Complete != true)
                return;
            var node = CampanhaAtual.Current(new CostaCampaign.Progress { node = replayRecord });
            double segundos = System.Math.Max(0d, Time.realtimeSinceStartupAsDouble - replayStart);
            int tempo = (int)System.Math.Min(segundos, 25_000d);
            int precisao = replayShots > 0 ? Mathf.Clamp(Mathf.RoundToInt(replayHits * 100f / replayShots), 0, 100) : -1;
            int alvo = Mathf.Max(180, (node.stages?.Length ?? 1) * 85);
            int nota = tempo <= alvo && replayDamage == 0 && (precisao == -1 || precisao >= 80) ? 4 :
                tempo <= alvo * 1.35f && replayDamage <= 40 && (precisao == -1 || precisao >= 55) ? 3 :
                tempo <= alvo * 2f && replayDamage <= 100 ? 2 : 1;
            string medalha = ReplayRecordKey(replayRecord, "medal");
            string recorde = ReplayRecordKey(replayRecord, "time");
            int anterior = PlayerPrefs.GetInt(medalha);
            int melhorTempo = PlayerPrefs.GetInt(recorde, int.MaxValue);
            bool provaLimpa = replayRecord == CostaCampaignDefinition.MareBaixa && replayShots == 0 && replayDamage == 0 &&
                campaignRunner.PassagemSilenciosa;
            if (provaLimpa) PlayerPrefs.SetInt(ReplayRecordKey(replayRecord, "quiet"), 1);
            if (nota > anterior) PlayerPrefs.SetInt(medalha, nota);
            if (tempo < melhorTempo) PlayerPrefs.SetInt(recorde, tempo);
            PlayerPrefs.Save();
            string acerto = precisao < 0 ? L("no shots", "sem disparos") : $"{precisao}%";
            string prova = provaLimpa ? L(" · Ghost Quay", " · Cais Fantasma") : "";
            transitions.Begin(ReplayMedal(nota), 3.2f, .1f,
                L($"{tempo}s · {acerto} · {replayDamage} damage · no rewards{prova}",
                  $"{tempo}s · {acerto} · {replayDamage} de dano · sem prêmio{prova}"));
        }
        private float showcaseUntil;
        private Vector3 showcaseFocus;
        private int quadroDaFalha = -1;
        private void DesenharAtividadesDoDiario()
        {
            if (CostaUi.Button(new Rect(18, 52, 213, 35), L("Back to journal", "Voltar ao diário"), serviceButton))
            {
                VoltarPaginaDoDiario();
                return;
            }
            for (int i = 0; i < 3; i++)
            {
                string titulo = i == 0 ? L("Campaign", "Campanha") : i == 1 ? L("Side activities", "Secundárias") : L("City events", "Eventos");
                if (CostaUi.Button(new Rect(18 + 192 * i, 99, 177, 40),
                    diario.Filtro == i ? "• " + titulo : titulo, serviceButton))
                    diario.Filtro = i;
            }
            switch (diario.Filtro)
            {
                case 0:
                    GUI.Label(new Rect(18, 164, 561, 25), CampanhaAtual.Current(CampaignProgress).Title);
                    GUI.Label(new Rect(18, 194, 561, 25), campaignRunner?.Status ?? "");
                    if (campaignRunner?.Objective is Vector3 ponto)
                        MarcarPeloDiario(234, ponto, L("Track active objective", "Rastrear objetivo ativo"), etapaDaCampanha: true);
                    if (!session.Online && CostaUi.Button(new Rect(18, 294, 294, 39),
                        L("Replays, extras & records", "Replays, extras e recordes"), serviceButton))
                    {
                        diario.Abrir(PaginaDiario.Repeticoes);
                    }
                    break;
                case 1:
                    if (DestinoChamado is Vector3 destinoChamado)
                    {
                        GUI.Label(new Rect(18, 160, 565, 31), ObjetivoChamado());
                        MarcarPeloDiario(206, destinoChamado, NomeChamado(chamado.Trabalho));
                        if (CostaUi.Button(new Rect(18, 267, 228, 39), L("Cancel side dispatch", "Abandonar chamado"), serviceButton))
                            CancelarChamado();
                    }
                    else if (IsSinglePlayer)
                    {
                        int regiao = Mathf.Clamp(CostaCity.RegionAt(player.transform.position), 0, CostaCity.Districts.Length - 1);
                        MarcarPeloDiario(164, BalcaoChamados(regiao), L("City dispatch · six call types", "Central de chamados · seis tipos"));
                        if (sideJobs?.Destination is Vector3 secundarioSolo)
                            MarcarPeloDiario(222, secundarioSolo, sideJobs.HudStatus);
                        else
                        {
                            MarcarPeloDiario(222, CostaSideJobs.DeliveryHub, L("Fast delivery", "Entrega rápida"));
                            MarcarPeloDiario(280, PatioDaProva(regiao), L("Precision parking · Regional garage", "Estacionamento de precisão · Garagem regional"));
                            MarcarPeloDiario(338, InicioDaTrilhaDaMare, L("Tide Trail · Calado promenade", "Trilha da Maré · Passeio de Calado"));
                        }
                    }
                    else if (sideJobs?.Destination is Vector3 secundario)
                    {
                        GUI.Label(new Rect(18, 164, 561, 25), sideJobs.HudStatus);
                        MarcarPeloDiario(202, secundario, L("Track active side job", "Rastrear serviço ativo"));
                    }
                    else
                    {
                        MarcarPeloDiario(164, CostaSideJobs.DeliveryHub, L("Fast delivery", "Entrega rápida"));
                        MarcarPeloDiario(222, CostaSideJobs.TaxiStand, L("Taxi stand", "Ponto de táxi"));
                    }
                    break;
                default:
                    if (!IsSinglePlayer)
                        menu.GaragemTexto(new Rect(18, 170, 561, 28),
                            L("City events are listed in solo play.", "Os eventos da cidade aparecem no modo solo."));
                    else if (livingWorld?.ActiveEventPoint is Vector3 evento)
                    {
                        menu.GaragemTexto(new Rect(18, 170, 561, 28),
                            L("Active city event · Mark it below", "Evento ativo · Marque o local abaixo"), destaque: true);
                        MarcarPeloDiario(216, evento, livingWorld.ActiveEventTitle);
                    }
                    else
                        GUI.Label(new Rect(18, 170, 561, 28), L("No city events visible right now.", "Nenhum evento da cidade visível agora."));
                    break;
            }
        }

        private void MarcarPeloDiario(float linha, Vector3 destino, string titulo, bool etapaDaCampanha = false)
        {
            if (!CostaUi.Button(new Rect(18, linha, 557, 43), titulo, serviceButton))
                return;
            bool etapaSolo = etapaDaCampanha && !session.Online;
            cityMap.Marcar(destino, etapaSolo ? L("Campaign objective", "Objetivo da campanha") : titulo, etapaSolo);
            CloseOverlay();
        }

        private Pessoa elencoSelecionado;

        private int EtapaParaOElenco(CostaCampaign.Node no, CostaCampaign.Progress progresso)
        {
            if (!session.Online && campaignRunner?.NoEmExecucao == no.id)
                return campaignRunner.EtapaEmExecucao;
            var estado = session.Online ? session.CampaignAuthorityView : progresso?.execution;
            if (estado == null || estado.node != no.id || estado.savePending ||
                estado.outcome is CostaCampaignExecution.Outcome.Abandoned)
                return 0;
            estado = session.Online ? estado : CostaCampaignExecution.AtualizarEtapas(estado, no);
            return CostaCampaignExecution.Valid(estado, no) ? estado.stage : 0;
        }

        private void DesenharElencoDaCampanha(CostaCampaign.Node no, CostaCampaign.Progress progresso)
        {
            if (menu.GaragemBotao(new Rect(18, 54, 216, 36), L("Back to contacts", "Voltar a contatos"),
                0xCA0202, centralizar: true))
            {
                VoltarPaginaDoDiario();
                return;
            }
            menu.GaragemTexto(new Rect(254, 54, 343, 36),
                L("Find out more as the story unfolds.", "Novas fichas aparecem ao avançar na história."));
            int vistos = CostaElencoDaCampanha.Conhecidos(no, progresso, EtapaParaOElenco(no, progresso));
            if (vistos == 0)
            {
                menu.GaragemTexto(new Rect(18, 110, 575, 28),
                    L("No entries for this story.", "Não há fichas para esta história."));
                return;
            }
            if ((vistos & CostaElencoDaCampanha.Bit(elencoSelecionado)) == 0) elencoSelecionado = Pessoa.Rafa;
            int ordem = 0;
            for (int i = 0; i < CostaElencoDaCampanha.Total; i++)
            {
                var pessoa = (Pessoa)i;
                if ((vistos & CostaElencoDaCampanha.Bit(pessoa)) == 0) continue;
                Rect cartao = new(18 + ordem % 2 * 292f, 100 + ordem / 2 * 39f, 282, 36);
                ordem++;
                if (menu.GaragemBotao(cartao, CostaElencoDaCampanha.Nome(pessoa), 0xCA0210 + i,
                    destaque: pessoa == elencoSelecionado))
                    elencoSelecionado = pessoa;
            }
            menu.GaragemCartao(new Rect(18, 337, 574, 93), painelPrincipal: true);
            menu.GaragemTexto(new Rect(28, 340, 550, 26),
                CostaElencoDaCampanha.Nome(elencoSelecionado) + " · " + CostaElencoDaCampanha.Papel(elencoSelecionado),
                destaque: true);
            campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
            campaignProse.fontSize = Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas);
            GUI.Label(new Rect(29, 366, 551, 61), CostaElencoDaCampanha.Ficha(elencoSelecionado, progresso), campaignProse);
        }

        private void DesenharContatosDaCampanha(CostaCampaign.Node no, CostaCampaign.Progress progress)
        {
            if (CostaUi.Button(new Rect(18, 54, 205, 36), L("Back to journal", "Voltar ao diário"), serviceButton))
            {
                VoltarPaginaDoDiario();
                return;
            }
            int etapa = EtapaParaOElenco(no, progress);
            if (CostaElencoDaCampanha.Conhecidos(no, progress, etapa) != 0 &&
                menu.GaragemBotao(new Rect(374, 54, 224, 36), L("Story cast", "Elenco da história"),
                    0xCA0201, destaque: true, centralizar: true))
            {
                elencoSelecionado = Pessoa.Rafa;
                diario.Abrir(PaginaDiario.Elenco);
                return;
            }
            GUI.Label(new Rect(18, 110, 560, 24), L("Relationships from campaign decisions", "Relações construídas pelas decisões da campanha"));
            GUI.Label(new Rect(18, 150, 560, 32), L("Crew: ", "Equipe: ") + CostaCampaignConsequences.Equipe(progress));
            int aliados = progress?.journalist ?? 0, acordos = progress?.mechanic ?? 0;
            GUI.Label(new Rect(18, 194, 560, 32), L($"Support: {aliados} · Deals: {acordos}", $"Apoios: {aliados} · Negócios: {acordos}"));
            GUI.Label(new Rect(18, 238, 560, 40), CostaCampaignConsequences.ConsequenciaFinal(progress));
            if (!session.Online)
                for (int i = 0; i < 3; i++)
                {
                    int apoio = worldInteractive?.ApoioDeBairro(BalcaoChamados(i)) ?? 0;
                    int reputacao = CostaCampaignConsequences.ReputacaoComApoio(progress, i, apoio);
                    GUI.Label(new Rect(18, 292 + i * 32, 570, 24), L("Campaign reputation · ", "Reputação de campanha · ") +
                        CostaCity.RegionName(i) + $"   {reputacao:+0;-0;0}");
                }
        }

        private CostaPerseguicaoCinema.Beat batidaDaHistoria;
        private CostaPerseguicaoCinema.Tom tomDaPerseguicao;

        private void AtualizarPerseguicaoDaHistoria(bool mostrar, int calor, bool dialogo)
        {
            var etapa = mostrar && !CampanhaPrincipalPausada && !tutorialDaBalsaAtivo &&
                !harborJob && !photoActive && !CenaLocalIsolada && Application.isFocused
                ? campaignRunner?.EtapaParaCinema : null;
            if (etapa == null || session.Online && session.Local?.playing != true)
            {
                batidaDaHistoria = default;
                tomDaPerseguicao = default;
                return;
            }
            // A versão online só usa uma etapa recebida do anfitrião. Nunca
            // avança a missão para combinar com um efeito de câmera.
            if (session.Online && session.CampaignAuthorityView is not
                { outcome: CostaCampaignExecution.Outcome.Active, savePending: false })
            {
                batidaDaHistoria = default;
                tomDaPerseguicao = default;
                return;
            }
            var fase = session.Online ? session.Local.procuraFase : policeSystem?.Fase ?? FaseProcura.Nenhuma;
            tomDaPerseguicao = CostaPerseguicaoCinema.DaEtapa(campaignRunner.NoEmExecucao,
                campaignRunner.EtapaEmExecucao, etapa.type == CostaCampaign.StageType.DriveGate,
                etapa.type == CostaCampaign.StageType.VehicleDelivery, etapa.type == CostaCampaign.StageType.EscapePolice,
                etapa.wantedStars, calor, fase == FaseProcura.Contato, fase == FaseProcura.Busca,
                fase == FaseProcura.Refugio, traffic?.Incident?.interceptado == true);
            bool sinal = batidaDaHistoria.Observar(campaignRunner.ExecucaoParaCinema, tomDaPerseguicao, Time.unscaledTime);
            if (sinal && !dialogo && !menu.ReduzirMovimento && secondPlayer == null)
                effects?.Play(CostaEffects.Cue.Lock, .18f);
        }

        private float LuzDaRuaDuranteApagao(float noite, Vector3 observador)
        {
            if (inMenu || session?.Online != false || campaignRunner?.ApagaoAtivo != true ||
                !CostaCampaign.TryPoint("calado", out Vector3 praca))
                return noite;
            Vector3 distancia = observador - praca;
            distancia.y = 0f;
            return noite * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 92f, distancia.magnitude));
        }

        private bool FalhaDaCampanhaAtiva => !inMenu && session?.Online == false && campaignRunner?.Failed == true;

        private float tempoDaCenaDeFalha;
        private Vector3 focoDaFalha, posicaoAntesDaFalha;
        private Quaternion rotacaoAntesDaFalha;
        private const float DuracaoCenaDeFalha = 1.7f;

        private void AbrirFalhaDaCampanha()
        {
            // O Diário pode ter fixado o local anterior, inclusive de um alvo móvel.
            // No replay, conserve o rastreio que pertencia à campanha suspensa.
            if (suspendedCampaign == null)
                cityMap?.LimparMarcadorDaEtapaSolo();
            quadroDaFalha = Time.frameCount;
            showcaseUntil = 0f;
            touch.ResetInput();
            ClearFootInput();
            aimingPose = walking = runningPose = false;
            groundVelocity = knockbackVelocity = Vector3.zero;
            knockbackTimer = engineThrottle = 0f;
            vehicleBraking = false;
            arsenal.CancelarRecarga();
            arsenal.HideEffects();
            hud.HideMeters();
            haptics.Stop();
            SetCursor(false);
            tempoDaCenaDeFalha = 0f;
            if (!deathScreen.Active && !menu.ReduzirMovimento)
            {
                int veiculo = campaignRunner.VeiculoDaRetomada;
                focoDaFalha = veiculo >= 0 && veiculo < cars.Length && cars[veiculo].Wrecked
                    ? cars[veiculo].Root.position + Vector3.up
                    : (campaignRunner.DamageSource ?? player.transform.position) + Vector3.up * .9f;
                posicaoAntesDaFalha = followCamera.transform.position;
                rotacaoAntesDaFalha = followCamera.transform.rotation;
                tempoDaCenaDeFalha = DuracaoCenaDeFalha;
                Time.timeScale = .35f;
            }
            else if (!deathScreen.Active)
                Time.timeScale = 0f;
        }

        private bool AceitarRespostaDaFalha => Time.frameCount != quadroDaFalha && !aplicativoSuspenso &&
            !pausedForFocus && Application.isFocused && !deathScreen.Active;

        private void AtualizarFalhaDaCampanha()
        {
            // Em Android Pause(false) e Focus(true) não têm ordem garantida.
            // O Update principal retorna aqui antes da lógica normal de foco.
            if (pausedForFocus && Application.isFocused) RestaurarDoFoco();
            if (deathScreen.Active)
            {
                deathScreen.Tick(pausedForFocus || !Application.isFocused);
                if (deathScreen.Active)
                {
                    deathScreen.UpdateCameraAndBody(followCamera, player.transform, playerBody, yaw, pitch,
                        car != null, menu.ReduzirMovimento);
                    if (deathScreen.PulsarBatimento()) effects.Play(CostaEffects.Cue.Batimento, .38f);
                    return;
                }
            }
            if (!AceitarRespostaDaFalha)
                return;
            if (tempoDaCenaDeFalha > 0f)
            {
                tempoDaCenaDeFalha = Mathf.Max(0, tempoDaCenaDeFalha - Time.unscaledDeltaTime);
                float t = 1f - tempoDaCenaDeFalha / DuracaoCenaDeFalha;
                Vector3 afastamento = posicaoAntesDaFalha - focoDaFalha;
                if (afastamento.sqrMagnitude < .25f)
                    afastamento = -(rotacaoAntesDaFalha * Vector3.forward) * 3f;
                Vector3 direcao = Quaternion.AngleAxis(24f * t, Vector3.up) * afastamento.normalized;
                float alcance = Mathf.Lerp(afastamento.magnitude, Mathf.Min(afastamento.magnitude, 4.2f), t);
                alcance = CameraClearance(focoDaFalha, direcao, alcance, null, RaioDaCamera);
                Quaternion olhar = Quaternion.LookRotation(-direcao, Vector3.up);
                followCamera.transform.SetPositionAndRotation(focoDaFalha + direcao * alcance,
                    Quaternion.Slerp(rotacaoAntesDaFalha, olhar, Mathf.SmoothStep(0f, 1f, t)));
                if (tempoDaCenaDeFalha > 0f) return;
            }
            Time.timeScale = 0f;
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                SetCursor(false);
            CostaUi.Update(false, confirmTouchOnRelease: true, scope: 713, permitirTeclado: true, lembrarFoco: false);
            if (openMenu.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true)
                ResponderFalhaDaCampanha(HarborHud.MissionChoice.Back);
            else if (!CostaUi.ConfirmacaoDeTeclado && (restart.WasPressedThisFrame() ||
                Keyboard.current?.enterKey.wasPressedThisFrame == true || Keyboard.current?.numpadEnterKey.wasPressedThisFrame == true))
                ResponderFalhaDaCampanha(HarborHud.MissionChoice.Retry);
        }

        private void DesenharFalhaDaCampanha()
        {
            if (tempoDaCenaDeFalha > 0f) return;
            if (deathScreen.Active)
            {
                deathScreen.Draw();
                return;
            }
            bool entrada = GUI.enabled;
            HarborHud.MissionChoice escolha;
            try
            {
                GUI.enabled = entrada && AceitarRespostaDaFalha;
                escolha = hud.DrawMissionResult(L("Mission failed", "Missão falhou"), campaignRunner.Status, HarborHud.Danger);
            }
            finally
            {
                GUI.enabled = entrada;
            }
            if (escolha != HarborHud.MissionChoice.None)
                ResponderFalhaDaCampanha(escolha);
            CostaUi.DrawPointer();
        }

        private void VoltarDaFalha(string motivo = null)
        {
            // Uma geometria sem saída não pode manter o mundo congelado em
            // Tentar novamente. Não salve a tentativa perdida sobre o último ponto.
            if (suspendedCampaign != null)
                FinishCampaignReplay();
            else
                campaignRunner.Retry(avisar: false);
            ReturnToMainMenu();
            skipCheckpointOnStart = false;
            if (!string.IsNullOrEmpty(motivo)) menu.AvisarNoInicio(motivo);
        }

        private void ResponderFalhaDaCampanha(HarborHud.MissionChoice escolha)
        {
            if (!FalhaDaCampanhaAtiva || !AceitarRespostaDaFalha || escolha == HarborHud.MissionChoice.None)
                return;
            touch.ResetInput();
            if (escolha == HarborHud.MissionChoice.Back)
            {
                VoltarDaFalha();
                return;
            }

            if (!TentarPontoDeRetomada(out Vector3 destino, out float rumo, out CostaVehicle veiculo))
            {
                VoltarDaFalha(L("No safe space. Try Continue from your last save.",
                    "Sem espaço seguro. Use Continuar no último save."));
                return;
            }

            int idObrigatorio = campaignRunner.VeiculoDaRetomada;
            if (idObrigatorio >= 0)
            {
                // Antes, só o Vento era recuperado. As entregas da campanha
                // anterior falhavam de novo no primeiro quadro após "Repetir".
                CostaVehicle marcado = idObrigatorio < cars.Length ? cars[idObrigatorio] : null;
                if (marcado == null || marcado.Root == null)
                {
                    VoltarDaFalha(L("Marked vehicle missing. Your save was kept.",
                        "Veículo da missão indisponível. Seu save foi preservado."));
                    return;
                }
                if (marcado.Wrecked)
                {
                    if (!VagaLivreParaMissao(marcado, VagaDoJogador(destino, veiculo, rumo), out var vaga))
                    {
                        VoltarDaFalha(L("No space for the marked vehicle. Your save was kept.",
                            "Sem vaga para o veículo da missão. Seu save foi preservado."));
                        return;
                    }
                    marcado.RestaurarNaVaga(vaga);
                }
            }

            // Keep the current stage and loadout. ResetRun restores the whole city and
            // refills every weapon, losing the player's position, selection and ammo.
            campaignRunner.Retry(avisar: false);
            lastInputTime = Time.unscaledTime;
            deathScreen.Cancel();
            effects.ResetCombat();
            showcaseUntil = 0f;
            StopPursuit();
            vehicleMotion.Clear();
            if (EstouNaLancha)
                CostaArquipelago.Liberar(Lancha, MeuAssento);
                if (usandoJet) EncerrarJet();
            mergulhoSolo = false;
            soloSeat = soloLift = -1;
            crouching = aimingPose = walking = runningPose = false;
            groundVelocity = knockbackVelocity = Vector3.zero;
            knockbackTimer = engineThrottle = 0f;
            rollClock = rollCooldown = sprintRecoveryDelay = 0f;
            stamina = MaxStamina;
            grounded = true;
            arsenal.CancelarRecarga();
            arsenal.HideEffects();

            player.enabled = false;
            ResizeController(1.8f);
            if (car != null)
                car.StopForBoarding();
            car = veiculo;
            if (veiculo != null)
            {
                veiculo.Root.SetPositionAndRotation(destino, Quaternion.Euler(0f, rumo, 0f));
                veiculo.FollowPresentation();
            }
            player.transform.position = destino;
            yaw = rumo;
            pitch = 4f;
            verticalSpeed = -2.3f;
            ResetFootMotion();
            ApplyVehiclePresentation();
            if (car == null)
            {
                playerModel.rotation = Quaternion.Euler(0f, rumo, 0f);
                playerBody.Animate(HarborCharacter.Motion.Idle, progress: 0, snap: true);
            }
            encounter.RestoreHealth(encounter.MaximumHealth);
            Physics.SyncTransforms();
            PositionCamera(false, true);
            Time.timeScale = 1f;
            SetCursor(true);
            ShowWorldNotice(L("Back at the stage checkpoint", "De volta ao checkpoint da etapa"));
        }

        private bool VagaLivreParaMissao(CostaVehicle alvo, CostaVagaDeRetomada jogador, out Vector3 livre)
        {
            livre = default;
            var rotacao = Quaternion.Euler(0f, alvo.RumoDeOrigem, 0f);
            // Primeiro a vaga original, depois oito vagas vizinhas. Não remova
            // outro carro, nem leve o objetivo para o fim da etapa como atalho.
            for (int i = 0; i < 9; i++)
            {
                int x = (i + 1) % 3 - 1, z = ((i + 4) % 9) / 3 - 1;
                Vector3 ponto = alvo.Home + rotacao * new Vector3(x * 3.4f, 0f, z * 6.4f);
                if (!TemPisoDeRetomada(ponto, out var piso) || piso.normal.y < .84f ||
                    Mathf.Abs(piso.point.y - alvo.Home.y) > .35f || piso.collider.attachedRigidbody != null ||
                    (modeloDaLancha != null && piso.collider.transform.IsChildOf(modeloDaLancha)) ||
                    AcertouVeiculoDaRetomada(piso.collider, cars) ||
                    AcertouVeiculoDaRetomada(piso.collider, traffic?.VehiclesForAudio) ||
                    jogador.OcupadaPor(alvo.VagaEm(piso.point, alvo.RumoDeOrigem)) ||
                    !alvo.PodeRestaurarEm(piso.point, rotacao, player) ||
                    !VizinhoAcessivel(alvo.Home, piso.point, alvo)) continue;
                livre = piso.point;
                return true;
            }
            return false;
        }

        private bool TentarPontoDeRetomada(out Vector3 destino, out float rumo, out CostaVehicle veiculo)
        {
            destino = default;
            rumo = yaw;
            veiculo = null;
            Physics.SyncTransforms();
            Vector3 origem = campaignRunner.EntradaDoCombate ?? campaignRunner.EntradaDaEtapa ?? player.transform.position;
            Vector3 marco = campaignRunner.MarcoDaRetomada ?? origem;
            // Em entregas, investigações e portões, a posição do alvo é o FIM do
            // trecho, não o checkpoint. Procure no início, sem concluir por teleporte.
            if (campaignRunner.EntradaDoCombate == null && campaignRunner.EntradaDaEtapa.HasValue &&
                campaignRunner.NoEmExecucao?.StartsWith("cl2_", System.StringComparison.Ordinal) == true)
            {
                int id = campaignRunner.VeiculoNaEntrada;
                CostaVehicle mesmoCarro = id >= 0 && id < cars.Length && cars[id] == car && car?.Wrecked == false ? car : null;
                for (int modo = mesmoCarro == null ? 1 : 0; modo < 2; modo++)
                {
                    var candidato = modo == 0 ? mesmoCarro : null;
                    for (int i = -1; i < 24; i++)
                    {
                        Vector3 ponto = origem;
                        if (i >= 0)
                        {
                            float angulo = (i % 8) * Mathf.PI * .25f;
                            float raio = (candidato == null ? 1.2f : 2.8f) + (i / 8) * 1.4f;
                            ponto += new Vector3(Mathf.Cos(angulo), 0, Mathf.Sin(angulo)) * raio;
                        }
                        if (!TestarPontoDeRetomada(ponto, marco, candidato, out destino, out rumo) ||
                            i >= 0 && !VizinhoAcessivel(origem, destino, candidato)) continue;
                        veiculo = candidato;
                        return true;
                    }
                }
                return TestarPontoDeRetomada(player.transform.position, marco, null, out destino, out rumo);
            }
            Vector3 deOnde = origem - marco;
            deOnde.y = 0f;
            Vector3 preferido = deOnde.sqrMagnitude > 1f ? deOnde.normalized : -player.transform.forward;
            preferido.y = 0f;
            if (preferido.sqrMagnitude < .01f)
                preferido = Vector3.back;
            preferido.Normalize();
            for (int modo = car != null && !car.Wrecked ? 0 : 1; modo < 2; modo++)
            {
                CostaVehicle candidato = modo == 0 ? car : null;
                // Prefer a genuine approach point; if combat spawned before the player
                // reached the area, try nearby approaches before falling back to it.
                if (deOnde.sqrMagnitude >= 8f * 8f && deOnde.sqrMagnitude <= 26f * 26f &&
                    TestarPontoDeRetomada(origem, marco, candidato, out destino, out rumo))
                {
                    veiculo = candidato;
                    return true;
                }
                for (int anel = 0; anel < 3; anel++)
                    for (int lado = 0; lado < 8; lado++)
                    {
                        int passo = (lado + 1) / 2 * ((lado & 1) == 0 ? 1 : -1);
                        Vector3 margem = Quaternion.Euler(0f, passo * 45f, 0f) * preferido * (10f + 6f * anel);
                        if (!TestarPontoDeRetomada(marco + margem, marco, candidato, out destino, out rumo))
                            continue;
                        veiculo = candidato;
                        return true;
                    }
            }
            return TestarPontoDeRetomada(origem, marco, null, out destino, out rumo);
        }

        private bool TestarPontoDeRetomada(Vector3 candidato, Vector3 marco, CostaVehicle veiculo,
            out Vector3 destino, out float rumo)
        {
            destino = default;
            rumo = yaw;
            if (!Physics.Raycast(candidato + Vector3.up * .7f, Vector3.down, out RaycastHit piso, 1.65f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .68f ||
                Mathf.Abs(piso.point.y - candidato.y) > .52f || piso.collider.attachedRigidbody != null ||
                (modeloDaLancha != null && piso.collider.transform.IsChildOf(modeloDaLancha)) ||
                AcertouVeiculoDaRetomada(piso.collider, cars) ||
                AcertouVeiculoDaRetomada(piso.collider, traffic?.VehiclesForAudio))
                return false;
            destino = piso.point;
            Vector3 olhar = marco - destino;
            olhar.y = 0f;
            if (olhar.sqrMagnitude > .01f)
                rumo = Mathf.Atan2(olhar.x, olhar.z) * Mathf.Rad2Deg;
            if (veiculo != null)
                return veiculo.PodeRestaurarEm(destino, Quaternion.Euler(0f, rumo, 0f), player);
            return TemEspacoDeRetomada(destino);
        }

        private static bool AcertouVeiculoDaRetomada(Collider piso, CostaVehicle[] veiculos)
        {
            if (veiculos != null)
                foreach (CostaVehicle veiculo in veiculos)
                    if (veiculo?.Root != null && piso.transform.IsChildOf(veiculo.Root))
                        return true;
            return false;
        }

        private void StartCampaignShowcase(Vector3 point)
        {
            if (session.Online || inMenu || overlay != FieldOverlay.None)
                return;
            showcaseFocus = point + Vector3.up * 1.2f;
            showcaseUntil = Time.unscaledTime + 3f;
        }

        private bool CampaignShowcaseActive => Time.unscaledTime < showcaseUntil && !inMenu && !session.Online
            && overlay == FieldOverlay.None && !deathScreen.BlocksGameplay && !pausedForFocus;

        private void TickCampaignShowcase()
        {
            float elapsed = 3f - (showcaseUntil - Time.unscaledTime);
            Vector3 toward = player.transform.position - showcaseFocus;
            toward.y = 0f;
            if (toward.sqrMagnitude < .1f)
                toward = -player.transform.forward;
            Vector3 offset = Quaternion.Euler(0f, Mathf.Lerp(-17f, 17f, elapsed / 3f), 0f) * toward.normalized;
            Vector3 destination = showcaseFocus + offset * 6.5f + Vector3.up * 1.7f;
            Vector3 delta = destination - showcaseFocus;
            if (Physics.SphereCast(showcaseFocus, .14f, delta.normalized, out RaycastHit wall, delta.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                destination = showcaseFocus + delta.normalized * Mathf.Max(.3f, wall.distance - .2f);
            if (delta.sqrMagnitude < .01f) return;
            float blend = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.60f,elapsed)) *
                Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0f,.72f,3f-elapsed)) * .49f;
            var camera = followCamera.transform;
            Vector3 start = camera.position;
            Vector3 cameraMove = destination - start;
            float length = cameraMove.magnitude;
            if (length > .01f && Physics.SphereCast(start, .15f, cameraMove/length, out var obstacle, length * blend,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                blend = Mathf.Min(blend, Mathf.Max(0f, obstacle.distance - .10f) / length);
            camera.SetPositionAndRotation(Vector3.Lerp(start,destination,blend),
                Quaternion.Slerp(camera.rotation, Quaternion.LookRotation(showcaseFocus - destination), blend));
        }

        private void DrawCampaignShowcase()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Color old = GUI.color;
            float elapsed = 3f - (showcaseUntil - Time.unscaledTime);
            float weight = Mathf.Min(Mathf.InverseLerp(0f,.6f,elapsed),Mathf.InverseLerp(0f,.72f,3f-elapsed));
            GUI.color = new Color(0,0,0,weight * .78f);
            float bar = Screen.height * .038f * weight;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, bar), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - bar, Screen.width, bar), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void StartCampaignReplay(CostaCampaign.Node node)
        {
            if (session.Online || session.Hosting || session.Connecting || campaignRunner == null ||
                suspendedCampaign != null || segundaFrentePorto || pursuit || wantedLevel > 0 ||
                campaignRunner.EntradaDoCombate.HasValue || jobs.InProgress || FreteAtivo || harborJob ||
                encounter.Active || AberturaAtiva || car != null || EstouNaLancha || Mergulhando ||
                CurrentSeat >= 0 || CurrentLift >= 0 || !grounded || chamado.Ativo || sideJobs?.Active == true)
            {
                ShowWorldNotice(L("Finish the active operation before starting a replay.",
                    "Finalize a operação ativa antes de iniciar um replay."));
                return;
            }
            var replay = CampanhaAtual.ParaReplay(jobs.Account.campaign, node.id);
            if (replay == null || (node.id == CostaMareDeVirada.Primeiro && secondPlayer != null))
            {
                ShowWorldNotice(L("Replay unavailable in this session.", "Replay indisponível nesta sessão."));
                return;
            }
            armaAntesDoReplay = arsenal.Slot;
            armaPesadaAntesDoReplay = arsenal.Heavy;
            arsenal.GuardarPenteDoReplay(penteAntesDoReplay);
            vidaAntesDoReplay = encounter.Health;
            posicaoAntesDoReplay = player.transform.position;
            rumoAntesDoReplay = yaw;
            replayRecord = node.id;
            replayStart = Time.realtimeSinceStartupAsDouble;
            replayShots = replayHits = replayDamage = 0;
            replayHitThisShot = false;
            suspendedCampaign = campaignRunner;
            if (FreteEmReplay)
                PrepararFreteReplay();
            suspendedCampaign.MostrarDuranteReplay(false);
            campaignRunner = new CostaCampaignRunner(harbor, transform, effects, CampanhaAtual, () => replay,
                stars =>
                {
                    wantedLevel = Mathf.Max(wantedLevel, stars);
                    StartPursuit(.45f);
                }, ShowWorldNotice, emReplay: true);
            LigarAtividadesMare(campaignRunner);
            campaignRunner.Showcase += StartCampaignShowcase;
            PrepararCampanhaPorto();
            CloseOverlay();
        }

        private bool ReiniciarReplayEmCurso()
        {
            if (suspendedCampaign == null) return false;
            // Consuma o comando mesmo antes do primeiro Step. O save principal
            // nunca deve reinicializar a cidade do replay nem trocar seu objetivo.
            if (campaignRunner?.Active != true) return true;
            touch.ResetInput();
            campaignRunner.Retry(avisar: false);
            ShowWorldNotice(L("Replay stage restarted here.", "Etapa do replay reiniciada no local."));
            return true;
        }

        private void FinishCampaignReplay(bool restaurarJogador = true)
        {
            if (suspendedCampaign == null)
                return;
            if (segundaFrentePorto)
            {
                MoverFrentePorto(rafaPorto, yawRafaPorto);
                AplicarAtorPorto(false, null);
            }
            campaignRunner.Dispose();
            campaignRunner = suspendedCampaign;
            campaignRunner.MostrarDuranteReplay(true);
            if (FreteEmReplay)
                EncerrarFreteReplay(restaurarJogador);
            suspendedCampaign = null;
            if (restaurarJogador && IsSinglePlayer && worldReady && encounter != null && player != null)
            {
                arsenal.RestaurarPenteDoReplay(penteAntesDoReplay, armaAntesDoReplay, armaPesadaAntesDoReplay);
                encounter.RestoreHealth(vidaAntesDoReplay - encounter.Health);
                StopPursuit();
                // Só volta ao ponto anterior após confirmar piso e cápsula livres.
                if (car == null && !EstouNaLancha && TemPisoDeRetomada(posicaoAntesDoReplay, out var piso) &&
                    TemEspacoDeRetomada(piso.point))
                    MoverFrentePorto(piso.point, rumoAntesDoReplay);
            }
            replayRecord = null;
            showcaseUntil = 0f;
        }

        private void DrawReplayList(CostaCampaign campaign, CostaCampaign.Progress progress)
        {
            if (CostaUi.Button(new Rect(18, 54, 205, 31), diario.VoltarDasRepeticoes, serviceButton))
            {
                VoltarPaginaDoDiario();
                return;
            }
            const int pageSize = 5;
            int replayPage = diario.PaginaDeRepeticoes;
            int index = 0;
            foreach (var (mission, extra) in campaign.ParaRepetir(progress))
            {
                int row = index++ - replayPage * pageSize;
                if (row < 0 || row >= pageSize)
                    continue;
                int nota = PlayerPrefs.GetInt(ReplayRecordKey(mission.id, "medal"));
                int segundos = PlayerPrefs.GetInt(ReplayRecordKey(mission.id, "time"), -1);
                string rotulo = nota > 0 && segundos >= 0
                    ? $"{mission.Title} · {ReplayMedal(nota)} · {segundos}s"
                    : mission.Title;
                if (extra)
                    rotulo = L("Extra · ", "Extra · ") + rotulo + L(" · no payout", " · sem prêmio");
                if (PlayerPrefs.GetInt(ReplayRecordKey(mission.id, "quiet")) != 0)
                    rotulo += L(" · Ghost Quay", " · Cais Fantasma");
                if (CostaUi.Button(new Rect(18, 96 + row * 43, 577, 36), rotulo, serviceButton))
                {
                    StartCampaignReplay(mission);
                    return;
                }
            }
            if (index == 0)
                GUI.Label(new Rect(18, 105, 570, 38), L("Finish a chapter to unlock its replay.",
                    "Conclua um capítulo para liberar o replay."));
            if (replayPage > 0 && CostaUi.Button(new Rect(18, 324, 120, 27), L("Previous", "Anterior"), serviceButton))
                diario.PaginaDeRepeticoes--;
            else if (index > (replayPage + 1) * pageSize &&
                CostaUi.Button(new Rect(474, 324, 120, 27), L("Next", "Próxima"), serviceButton))
                diario.PaginaDeRepeticoes++;
            if (menu.GaragemBotao(new Rect(18, 363, 577, 46),
                L("Waterfront stage · Solo rehearsal", "Palco da Orla · Ensaio solo"), 0x6E5104, destaque: true))
                AbrirEspecial();
        }
        private CostaCampaign.Progress CampaignProgress => session.Online ? session.Narrative : jobs.Account.campaign;

        private float tentarAvancoAutomaticoEm;

        private void ConcluirCapituloAutomatico(CostaCampaign.Node capitulo)
        {
            if (suspendedCampaign != null || encounter.Health <= 0 || deathScreen.BlocksGameplay ||
                Time.unscaledTime < tentarAvancoAutomaticoEm)
                return;

            tentarAvancoAutomaticoEm = Time.unscaledTime + 1f;
            int saldoAnterior = jobs.Credits;
            var checkpoint = CaptureCheckpoint(capitulo.id);
            bool apagao = capitulo.choices[0].next == "cl2_08";
            float inicioDoApagao = (float)(HarborDaylight.CycleSecondsFromHour(20.7f) -
                HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour));
            if (apagao && checkpoint != null)
                checkpoint.daylight = inicioDoApagao;

            if (!CampanhaAtual.TryAdvance(jobs.Ledger, jobs.Account, 0, capitulo.id, 0,
                    player.transform.position, car != null, CurrentBag, car?.Speed ?? 0f,
                    checkpoint, campaignRunner.Proof, automatico: true))
                return;

            if (apagao) soloDaySeconds = inicioDoApagao;
            tentarAvancoAutomaticoEm = 0f;
            progression.Award(225);
            string recompensa = Money(jobs.Credits - saldoAnterior);
            ShowWorldNotice(L($"Mission complete · {capitulo.Title} · +{recompensa}",
                $"Missão concluída · {capitulo.Title} · +{recompensa}"));
            ExibirCartaoMissaoConcluida(L("Mission complete", "Missão concluída"), $"{capitulo.Title} · +{recompensa}");
            cenaPendente = CampanhaAtual.Current(CampaignProgress);
        }

        private CostaCampaign.Progress origemDaFicha, fichaNaPausa;
        private CostaCampaign.Progress ProgressoDaPausa()
        {
            // O livro solo registra decisões, não cada passo em tempo real.
            // A ficha acompanha o executor sem editar o save ou a réplica.
            var atual = CampaignProgress;
            var executor = suspendedCampaign ?? campaignRunner;
            string id = executor?.NoEmExecucao;
            if (session.Online) return atual;
            bool mesmoNo = id != null && id == CampanhaAtual?.Current(atual).id;
            if (!mesmoNo && atual == null) return null;
            int etapa = mesmoNo ? executor.CompletedStages : -1;
            if (!mesmoNo) id = atual.node;
            if (fichaNaPausa == null || origemDaFicha != atual || fichaNaPausa.node != id || fichaNaPausa.stage != etapa)
            {
                origemDaFicha = atual;
                fichaNaPausa = atual?.Copy() ?? new CostaCampaign.Progress();
                fichaNaPausa.node = id;
                fichaNaPausa.stage = etapa;
            }
            return fichaNaPausa;
        }

        private bool CanOpenCampaign() => suspendedCampaign == null && CampanhaAtual != null
            && campaignRunner?.ReadyForChoice == true
            && (!session.Online || session.CampaignAuthorityView?.savePending == false)
            && CampanhaAtual.Checkpoint(CampaignProgress, player.transform.position, car != null, CurrentBag,
                car?.Speed ?? 0);

        private void DesenharResgateVento()
        {
            if (campaignRunner?.NoEmExecucao != "mare_10" || campaignRunner.EtapaEmExecucao is not (1 or 2) ||
                !IsSinglePlayer || secondPlayer != null || car != null || EstouNaLancha || !grounded ||
                vehicleMotion.Active || pursuit || encounter.Active || cars.Length <= CostaVehicle.VentoIndex ||
                cars[CostaVehicle.VentoIndex] is not { Wrecked: false } vento)
                return;
            if (!CostaUi.Button(new Rect(18, 396, 560, 32), L("Return the Vento to Lia", "Levar o Vento de volta à Lia"), serviceButton))
                return;
            Physics.SyncTransforms();
            if (CostaJobs.Near(player.transform.position, vento.Home, 4f) || !vento.RecolocarNaOrigem())
                ShowWorldNotice(L("Clear the parking space by Lia first.", "Libere a vaga perto da Lia primeiro."));
            else
            {
                cityMap.Marcar(vento.Home, "Vento Corsa");
                ShowWorldNotice(L("Vento returned to Lia.", "Vento devolvido à Lia."));
            }
        }

        // A duração é dos planos publicados, não de um temporizador fixo por missão.
        // O servidor não aceita durações, falas ou posições de câmera enviadas pelo cliente.
        internal static float DuracaoDaAberturaColetiva(CostaCinematic.Shot[] planos)
        {
            if (planos == null || planos.Length == 0) return 0;
            double anterior = .72f, tempo = anterior;
            for (int i = 0; i < planos.Length; i++)
            {
                var plano = planos[i];
                if (!float.IsFinite(plano.seconds) || plano.seconds <= 0 || !float.IsFinite(plano.dissolve)) return 0;
                double fusao = System.Math.Min(i == 0 ? .52 : .9, System.Math.Max(0, plano.dissolve));
                tempo += plano.seconds - CostaPlanos.Sobreposicao(anterior, plano.seconds, fusao);
                anterior = plano.seconds;
            }
            return (float)(tempo + 1.02 - CostaPlanos.Sobreposicao(anterior, 1.02, .65));
        }

        private static float MedirAberturaDaHistoria(string id)
        {
            var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/" + id);
            return cena?.lines == null || cena.lines.Length == 0 ? 0 : DuracaoDaAberturaColetiva(cena.shots);
        }

        private string aberturaColetiva;

        private bool IniciarAberturaColetiva()
        {
            if (!session.Online || session.CenaHistoria == 0 || inMenu || pausedForFocus || !grounded ||
                car != null || vehicleMotion.Active || deathScreen.BlocksGameplay || session.Local.wantedLevel > 0 ||
                secondPlayer != null || encounter.Active || overlay is not (FieldOverlay.None or FieldOverlay.Campaign))
                return false;
            var dados = session.CampaignAuthorityView;
            var no = CampanhaAtual?.Current(CampaignProgress);
            if (dados == null || no == null || dados.node != no.id || dados.runId == aberturaColetiva ||
                dados.stage != (no.id == "cl2_05" ? 1 : 0) || no.stages == null || dados.stage >= no.stages.Length) return false;
            aberturaColetiva = dados.runId;
            var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/" + no.id);
            if (cena?.lines == null || cena.lines.Length == 0) return false;
            if (overlay == FieldOverlay.Campaign) CloseOverlay();
            if (!EncenaContato(cena, no.speaker, no.Title, CostaCampaign.Dialogue(no, CampaignProgress),
                L(no.stages[dados.stage].en, no.stages[dados.stage].pt))) return false;
            cinematics.VotarParaPular = VotarAberturaColetiva;
            AtualizarAberturaColetiva();
            return true;
        }

        private void VotarAberturaColetiva()
        {
            if (session.CampaignAuthorityView?.runId == aberturaColetiva && !session.VotouHistoria)
                session.VotarNaHistoria();
        }

        private void AtualizarAberturaColetiva()
        {
            if (!session.Online || session.CampaignAuthorityView?.runId != aberturaColetiva ||
                deathScreen.BlocksGameplay || car != null || session.Local.wantedLevel > 0)
            {
                cinematics.Finish();
                return;
            }
            if (session.CenaHistoria == 0)
            {
                cinematics.VotarParaPular = null;
                cinematics.Skip();
                return;
            }
            cinematics.Sincronizar((session.CenaHistoria - 1) * .001f);
            cinematics.VotoEnviado = session.VotouHistoria;
        }

        private string nomeDaVez, objetivoDaVez, avisoDePapel;

        private string ObjetivoDaCampanha()
        {
            string atual = campaignRunner?.Status ?? "";
            if (!session.Online) return atual;
            if (session.GrupoHistoria < 0) return L("Waiting for the crew", "Aguardando a equipe");
            if (session.ResponsavelHistoria <= 0) return atual;
            foreach (var colega in session.Players)
            {
                if (colega == null || colega.id != session.ResponsavelHistoria) continue;
                string nome = colega.id == session.Local.id ? L("You", "Você") : colega.name;
                if (nome != nomeDaVez || objetivoDaVez != atual)
                {
                    nomeDaVez = nome;
                    objetivoDaVez = atual;
                    avisoDePapel = nome + " · " + atual;
                }
                return avisoDePapel;
            }
            return atual;
        }

        private void DesenharHistoriaEmEquipe(CostaCampaign.Node no, CostaCampaignExecution.State dados)
        {
            if (dados == null || session.Local.squad <= 0 || session.Local.police || no == null ||
                !no.id.StartsWith("cl2_", System.StringComparison.Ordinal) ||
                dados.outcome == CostaCampaignExecution.Outcome.Ready) return;
            int grupo = session.GrupoHistoria;
            var texto = new Rect(18, 345, 577, 43);
            var botao = new Rect(18, 394, 361, 36);
            if (grupo == 0)
            {
                if (dados.outcome != CostaCampaignExecution.Outcome.Active) return;
                GUI.Label(texto, L("Same stage and contacts. Everyone joins in 45 s. Personal decisions.",
                    "Mesma etapa e contatos. Adesão em 45 s. Decisões pessoais."));
                if (CostaSession.PodeUnirEtapa(dados) &&
                    CostaUi.Button(botao, L("Play chapter with squad", "Jogar capítulo com esquadrão"), serviceButton))
                    session.JogarHistoriaEmEquipe();
                return;
            }
            GUI.Label(texto, grupo == 1 ? L("Waiting for squad members to join in their journals.",
                "Aguardando os colegas aceitarem no diário.") :
                grupo < 0 ? L("Waiting up to 45 s for the crew. Your stage is kept.", "Aguardando a equipe por até 45 s. A etapa será mantida.") :
                L($"Shared stage · {grupo} players. Meet on foot for the final decision.",
                    $"Etapa em grupo · {grupo} jogadores. Reúnam-se a pé na decisão final."));
            if (CostaUi.Button(botao, grupo == 1 ? L("Withdraw", "Cancelar pedido") :
                L("Split into individual runs", "Continuar cada um por si"), serviceButton))
                session.SairDaHistoriaEmEquipe();
            if (session.CenaHistoria > 0 && !session.VotouHistoria &&
                CostaUi.Button(new Rect(400, 394, 195, 36), L("Vote to skip", "Votar para pular"), serviceButton))
                session.VotarNaHistoria();
        }

        private void DesenharPlanoDoGrandeGolpe(CostaCampaign.Node no, CostaCampaign.Progress progresso)
        {
            if (no.id != "cl2_15" || no.stages == null)
            {
                VoltarPaginaDoDiario();
                return;
            }
            if (menu.GaragemBotao(new Rect(18, 53, 174, 37), L("Back", "Voltar"), 0xCA0500, centralizar: true))
            {
                VoltarPaginaDoDiario();
                return;
            }
            var estado = session.Online ? session.CampaignAuthorityView : null;
            bool aguardandoRede = session.Online && (estado?.node != no.id || estado.savePending);
            int feitas = Mathf.Clamp(session.Online
                ? aguardandoRede ? progresso?.stage ?? 0 : estado.stage
                : campaignRunner?.NoEmExecucao == no.id ? campaignRunner.CompletedStages : progresso?.stage ?? 0,
                0, no.stages.Length);
            menu.GaragemTexto(new Rect(211, 54, 380, 33),
                L($"{feitas}/{no.stages.Length} stages confirmed", $"{feitas}/{no.stages.Length} etapas confirmadas"), destaque: true);
            bool ativa = session.Online
                ? !aguardandoRede && estado?.outcome == CostaCampaignExecution.Outcome.Active
                : campaignRunner?.Failed != true;
            for (int i = 0; i < no.stages.Length; i++)
            {
                float y = 96 + i * 40;
                bool atual = i == feitas && ativa;
                menu.GaragemCartao(new Rect(18, y, 575, 37), painelPrincipal: atual);
                menu.GaragemTexto(new Rect(27, y, 62, 37), (i < feitas ? "✓  " : atual ? "›  " : "    ") + (i + 1));
                menu.GaragemTexto(new Rect(79, y, 504, 37), no.stages[i].Title, destaque: atual);
            }
            string recado = aguardandoRede ? L("Waiting for the host to confirm the stage.", "Aguardando o anfitrião confirmar a etapa.")
                : session.Online && session.GrupoHistoria < 0
                    ? L("Crew disconnected. The last confirmed stage is kept.", "Equipe desconectada. A última etapa confirmada foi mantida.")
                : feitas == no.stages.Length
                    ? L("Meet at the last marker to close the job.", "Vá ao último marcador para encerrar o golpe.")
                : ObjetivoDaCampanha();
            menu.GaragemTexto(new Rect(19, 382, 572, 35), recado ?? "");
        }

        private void DrawCampaign()
        {
            var campaign = CampanhaAtual;
            if (campaign == null) return;
            var progress = CampaignProgress;
            var node = campaign.Current(progress);
            PaginaDiario pagina = diario.Pagina;
            DrawServiceFrame(L("THE PRICE OF FREEDOM", "O PREÇO DA LIBERDADE"), 440,
                voltarPagina: diario.TemVolta(suspendedCampaign != null));
            if (overlay != FieldOverlay.Campaign || diario.Pagina != pagina)
            {
                EndServiceFrame();
                return;
            }
            campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
            campaignProse.fontSize = Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas);
            if (suspendedCampaign == null && pagina == PaginaDiario.Retomada)
            {
                if (IsSinglePlayer) DesenharConfirmacaoDaRetomada(node);
                else VoltarPaginaDoDiario();
                EndServiceFrame();
                return;
            }
            var finalRegistrado = campaign.DesfechoRegistrado(progress);
            if (suspendedCampaign == null && pagina == PaginaDiario.Desfecho)
            {
                DesenharDesfechoRegistrado(finalRegistrado, progress);
                EndServiceFrame();
                return;
            }
            if (suspendedCampaign == null && pagina == PaginaDiario.PlanoGrandeGolpe)
            {
                DesenharPlanoDoGrandeGolpe(node, progress);
                EndServiceFrame();
                return;
            }
            if (suspendedCampaign == null && pagina == PaginaDiario.Filtros)
            {
                DesenharAtividadesDoDiario();
                EndServiceFrame();
                return;
            }
            if (suspendedCampaign == null && pagina == PaginaDiario.Contatos)
            {
                DesenharContatosDaCampanha(node, progress);
                EndServiceFrame();
                return;
            }
            if (suspendedCampaign == null && pagina == PaginaDiario.Elenco)
            {
                DesenharElencoDaCampanha(node, progress);
                EndServiceFrame();
                return;
            }
            if (!session.Online && suspendedCampaign == null && pagina == PaginaDiario.Resumo)
            {
                if (CostaUi.Button(new Rect(18, 54, 205, 31), L("Back to journal", "Voltar ao diário"), serviceButton))
                {
                    VoltarPaginaDoDiario();
                    EndServiceFrame();
                    return;
                }
                int totalEtapas = node?.stages?.Length ?? 0;
                if (totalEtapas > 0)
                {
                    int feitas = Mathf.Clamp(campaignRunner?.NoEmExecucao == node.id
                        ? campaignRunner.CompletedStages : progress?.stage ?? 0, 0, totalEtapas);
                    menu.GaragemTexto(new Rect(240, 54, 351, 33),
                        L($"{feitas}/{totalEtapas} stages completed", $"{feitas}/{totalEtapas} etapas concluídas"), destaque: true);
                }
                campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
                campaignProse.fontSize = Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas);
                GUI.Label(new Rect(18, 99, 555, 88), campaign.ResumoDoCapitulo(progress), campaignProse);
                if (campaignRunner?.Objective is Vector3 destino &&
                    CostaUi.Button(new Rect(18, 195, 340, 36), L("Pin active objective", "Marcar objetivo atual no GPS"), serviceButton))
                {
                    cityMap.Marcar(destino, node.Title, etapaSolo: true);
                    CloseOverlay();
                    EndServiceFrame();
                    return;
                }
                if (PodePlanejarGolpe && CostaUi.Button(new Rect(366, 195, 225, 36),
                    L("Plan heist", "Planejar golpe"), serviceButton))
                {
                    AbrirPlanejadorDeGolpe();
                    EndServiceFrame();
                    return;
                }
                DesenharResgateVento();
                string[] decisoes = progress?.decisions ?? System.Array.Empty<string>();
                GUI.Label(new Rect(18, 244, 566, 29), L("Recent decisions", "Decisões recentes"));
                int exibidas = 0;
                for (int i = decisoes.Length - 1; i >= 0 && exibidas < 4; i--)
                {
                    string escolha = campaign.Caption(decisoes[i]);
                    if (string.IsNullOrEmpty(escolha) || escolha == decisoes[i]) continue;
                    GUI.Label(new Rect(18, 276 + exibidas++ * 29, 555, 27), escolha, campaignProse);
                }
                if (exibidas == 0)
                    GUI.Label(new Rect(18, 276, 555, 32), L("No decisions saved yet.", "Nenhuma decisão salva ainda."));
                EndServiceFrame();
                return;
            }
            if (pagina == PaginaDiario.Repeticoes && !session.Online && suspendedCampaign == null)
            {
                DrawReplayList(campaign, progress);
                EndServiceFrame();
                return;
            }
            if (!session.Online && suspendedCampaign != null)
            {
                DesenharResgateVento();
                if (CostaUi.Button(new Rect(18, 74, 210, 36), L("End replay", "Encerrar replay"), serviceButton))
                {
                    FinishCampaignReplay();
                    CloseOverlay();
                }
                EndServiceFrame();
                return;
            }
            if (!session.Online && CostaUi.Button(new Rect(18, 401, 221, 28), L("Replays & extras", "Replays e extras"), serviceButton))
                diario.Abrir(PaginaDiario.Repeticoes);
            if (finalRegistrado != null && CostaUi.Button(new Rect(250, 401, 145, 28),
                L("Your ending", "Seu final"), serviceButton))
                diario.Abrir(PaginaDiario.Desfecho);
            else if (finalRegistrado == null && !session.Online && CostaUi.Button(new Rect(250, 401, 195, 28),
                L("Chapter recap", "Resumo do capítulo"), serviceButton))
                diario.Abrir(PaginaDiario.Resumo);
            if (CostaUi.Button(new Rect(442, 45, 153, 35), L("Contacts", "Contatos"), serviceButton))
                diario.Abrir(PaginaDiario.Contatos);
            if (CostaUi.Button(new Rect(328, 45, 108, 35), L("Filters", "Filtros"), serviceButton))
                diario.Abrir(PaginaDiario.Filtros);
            GUI.Label(new Rect(18, 51, 306, 25), $"{L("Mission", "Missão")} · {node.Title}   ·   {node.speaker}");
            campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
            campaignProse.fontSize = Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas);
            GUI.Label(new Rect(18, 86, 555, 54), CostaCampaign.Dialogue(node, progress), campaignProse);
            if (node.ending != 0)
            {
                GUI.Label(new Rect(18, 152, 555, 64), CostaCampaignConsequences.ConsequenciaFinal(progress), campaignProse);
                GUI.Label(new Rect(18, 222, 555, 58), CostaCampaignConsequences.Equipe(progress), campaignProse);
            }
            bool progressoOcupado = !session.Online && jobs.Ledger.GravacaoOcupada;
            if (campaignRunner != null && node.ending == 0)
            {
                string status = progressoOcupado ? L("Wait until the current save finishes.", "Aguarde o salvamento atual terminar.") :
                    session.Online && session.CampaignAuthorityView?.savePending == true
                        ? L("Host save pending · decision not committed", "Save do anfitrião pendente · decisão não confirmada") : ObjetivoDaCampanha();
                if (session.Online && node.id == "cl2_09" &&
                    CostaElencoDaCampanha.LigacaoConfirmada(node, EtapaParaOElenco(node, progress)))
                    status = CostaText.L("The dispatcher Bento called Varela.", "Bento, o despachante, ligou pro Varela.");
                GUI.Label(new Rect(18, 148, 570, 21), status);
            }
            if (node.id == "cl2_15" && menu.GaragemBotao(new Rect(18, 306, 577, 35),
                L("Operation stages", "Etapas da operação"), 0xCA0501, centralizar: true))
            {
                diario.Abrir(PaginaDiario.PlanoGrandeGolpe);
                EndServiceFrame();
                return;
            }
            if (session.Online)
            {
                var execution = session.CampaignAuthorityView;
                DesenharHistoriaEmEquipe(node, execution);
                if (execution?.outcome is CostaCampaignExecution.Outcome.Failed or CostaCampaignExecution.Outcome.Abandoned)
                {
                    if (CostaUi.Button(new Rect(18, 266, 577, 36), L("Retry current stage (no reward)", "Retomar etapa atual (sem prêmio)"), serviceButton))
                        session.CampaignAuthorityRetry();
                    EndServiceFrame();
                    return;
                }
                else if (session.GrupoHistoria == 0 && execution?.outcome == CostaCampaignExecution.Outcome.Active &&
                    CostaUi.Button(new Rect(400, 401, 195, 28), L("Abandon operation", "Abandonar operação"), serviceButton))
                    session.CampaignAuthorityAbandon();
            }
            if (!session.Online && campaign.PodeIniciarEpilogo(progress))
            {
                bool habilitado = GUI.enabled;
                GUI.enabled = habilitado && !jobs.InProgress && !progressoOcupado;
                bool iniciar = CostaUi.Button(new Rect(18, 266, 577, 36),
                    L("Play epilogue · A Look Back", "Jogar epílogo · Uma Última Volta"), serviceButton);
                GUI.enabled = habilitado;
                if (iniciar)
                {
                    CostaCheckpoint chegada = CaptureCheckpoint(node.id);
                    if (chegada != null && campaign.IniciarEpilogo(jobs.Ledger, jobs.Account, chegada))
                    {
                        CloseOverlay();
                        transitions.Begin(L("Epilogue · A Look Back", "Epílogo · Uma Última Volta"), 3.8f, .12f,
                            L("The quay, the plaza, the lookout. In your own time.",
                                "O cais, a praça, o mirante. No teu tempo."));
                        EndServiceFrame();
                        return;
                    }
                    ShowWorldNotice(L("Stop somewhere safe to begin the epilogue.",
                        "Pare em um lugar seguro para iniciar o epílogo."));
                }
            }
            if (!session.Online && campaign.PodeIniciarPorto(progress))
            {
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !jobs.InProgress && !progressoOcupado && car == null &&
                    CostaJobs.Near(player.transform.position, CostaCampaign.EntradaPorto, 4.2f);
                bool iniciar = CostaUi.Button(new Rect(18, 187, 577, 36),
                    L("Begin Dock Shift", "Iniciar Turno do Cais"), serviceButton);
                GUI.enabled = enabled;
                if (iniciar)
                    TentarIniciarArcoPorto();
                GUI.Label(new Rect(18, 232, 577, 25), L("Meet Lia at the quay radio shed.", "Encontre Lia no posto de rádio do cais."));
            }
            if (node.ending == 0)
            {
                bool atCheckpoint = CanOpenCampaign();
                var options = node.choices;
                if (options == null)
                {
                    EndServiceFrame();
                    return;
                }
                bool rotaDoEpilogo = node.id.StartsWith("calado_epilogo_", System.StringComparison.Ordinal);
                int linha = 0;
                int resgate = session.Online ? session.CampaignAuthorityView?.resgatado ?? 0 :
                    campaignRunner?.PessoaResgatada ?? 0;
                for (int i = 0; i < options.Length; i++)
                {
                    if (options[i] == null || session.Online && options[i].somenteLocal ||
                        !CostaCampaign.ResgatePermite(node.id, resgate, i))
                        continue;
                    bool disponivel = CostaCampaign.Available(options[i], progress, session.Online);
                    if (rotaDoEpilogo && !disponivel)
                        continue;
                    string title = options[i].Caption;
                    int row = linha++;
                    campaignConsequenceStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 12 };
                    GUI.Label(new Rect(18, 210 + row * 56, 577, 18), CostaCampaignConsequences.Preview(options[i], progress), campaignConsequenceStyle);
                    GUI.enabled = atCheckpoint && disponivel && !progressoOcupado;
                    if (CostaUi.Button(new Rect(18, 172 + row * 56, 577, 38), title, serviceButton))
                    {
                        if (session.Online)
                            session.CampaignAuthorityChoice(i);
                        else
                        {
                            int saldoAnterior = jobs.Credits;
                            CostaCheckpoint checkpoint = CaptureCheckpoint(node.id);
                            bool iniciarApagao = options[i].next == "cl2_08";
                            if (checkpoint != null && iniciarApagao)
                                checkpoint.daylight = HarborDaylight.CycleSecondsFromHour(20.7f) -
                                    HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour);
                            if (checkpoint == null)
                                ShowWorldNotice(L("Stop in a safe place to save the campaign.", "Pare em um lugar seguro para salvar a campanha."));
                            else if (campaign.TryAdvance(jobs.Ledger, jobs.Account, i, node.id, 0, player.transform.position,
                                car != null, CurrentBag, car?.Speed ?? 0, checkpoint, campaignRunner?.Proof))
                            {
                                if (iniciarApagao)
                                    soloDaySeconds = checkpoint.daylight;
                                progression.Award(225);
                                CloseOverlay();
                                if (!options[i].optional)
                                {
                                    int etapas = node.stages?.Length ?? 0;
                                    string saldo = Money(jobs.Credits - saldoAnterior);
                                    if (node.id == CostaCampaignDefinition.MareBaixa)
                                    {
                                        string destinatario = i == 0 ? "Lia Navarro" : "Rui “Chave”";
                                        transitions.Begin(node.Title, 4.2f, .12f,
                                            L($"Santa Luz quay\n{destinatario} has the manifest  ·  +{saldo}",
                                                $"Cais de Santa Luz\n{destinatario} ficou com o manifesto  ·  +{saldo}"));
                                    }
                                    else if (campaign.PodeIniciarEpilogo(CampaignProgress))
                                        transitions.Begin(L("The campaign is complete", "Campanha concluída"), 5f, .14f,
                                            L("Open the campaign journal to play the epilogue.",
                                                "Abra o diário da campanha para jogar o epílogo."));
                                    else
                                        transitions.Begin(L("Mission complete", "Missão concluída"), 4.2f, .19f,
                                            L($"{node.Title}\n{etapas} stages  ·  +{saldo}", $"{node.Title}\n{etapas} etapas  ·  +{saldo}"));
                                }
                                var destino = campaign.Current(CampaignProgress);
                                // O epílogo já é o fecho da história. A cena do final
                                // fica no diário, sem tocar de novo automaticamente.
                                cenaPendente = destino.ending != 0 && node.id.StartsWith("calado_epilogo_", System.StringComparison.Ordinal)
                                    ? null : destino;
                            }
                            else
                                ShowWorldNotice(L("Campaign could not be saved.", "Não foi possível salvar a campanha."));
                        }
                    }
                    GUI.enabled = true;
                }
            }
            if (IsSinglePlayer && !jobs.InProgress && jobs.Account.checkpoint?.node == node.id &&
                CostaUi.Button(new Rect(456, 401, 139, 28), L("Reload save", "Recarregar save"), serviceButton))
                AbrirConfirmacaoDaRetomada(node);
            EndServiceFrame();
        }
    }
}
