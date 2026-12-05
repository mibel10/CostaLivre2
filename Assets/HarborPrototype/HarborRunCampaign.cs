using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GUIStyle campaignProse;
        private CostaCampaignRunner suspendedCampaign;
        private int replayPage;
        private bool replayList, recapList;
        private float showcaseUntil;
        private Vector3 showcaseFocus;
        private float LuzDaRuaDuranteApagao(float noite, Vector3 observador)
        {
            if (inMenu || session?.Online != false || campaignRunner?.ApagaoAtivo != true ||
                !CostaCampaign.TryPoint("praca", out Vector3 praca))
                return noite;
            Vector3 distancia = observador - praca;
            distancia.y = 0f;
            return noite * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 92f, distancia.magnitude));
        }

        private bool FalhaDaCampanhaAtiva => !inMenu && session?.Online == false && campaignRunner?.Failed == true;

        private void AbrirFalhaDaCampanha()
        {
            showcaseUntil = 0f;
            touch.ResetInput();
            aimingPose = walking = runningPose = false;
            groundVelocity = knockbackVelocity = Vector3.zero;
            knockbackTimer = engineThrottle = 0f;
            vehicleBraking = false;
            arsenal.CancelarRecarga();
            arsenal.HideEffects();
            hud.HideMeters();
            haptics.Stop();
            SetCursor(false);
            if (!deathScreen.Active)
                Time.timeScale = 0f;
        }

        private void AtualizarFalhaDaCampanha()
        {
            if (deathScreen.Active)
            {
                deathScreen.Tick(pausedForFocus || !Application.isFocused);
                if (deathScreen.Active)
                    return;
            }
            if (pausedForFocus || !Application.isFocused)
                return;
            Time.timeScale = 0f;
            if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                SetCursor(false);
            CostaUi.Update(false, confirmTouchOnRelease: true, scope: 713);
            if (openMenu.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true)
                ResponderFalhaDaCampanha(HarborHud.MissionChoice.Back);
            else if (restart.WasPressedThisFrame() || Keyboard.current?.enterKey.wasPressedThisFrame == true)
                ResponderFalhaDaCampanha(HarborHud.MissionChoice.Retry);
        }

        private void DesenharFalhaDaCampanha()
        {
            if (deathScreen.Active)
            {
                deathScreen.Draw();
                return;
            }
            bool entrada = GUI.enabled;
            HarborHud.MissionChoice escolha;
            try
            {
                GUI.enabled = entrada && !pausedForFocus && Application.isFocused;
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

        private void ResponderFalhaDaCampanha(HarborHud.MissionChoice escolha)
        {
            if (!FalhaDaCampanhaAtiva || deathScreen.Active || !Application.isFocused ||
                escolha == HarborHud.MissionChoice.None)
                return;
            touch.ResetInput();
            if (escolha == HarborHud.MissionChoice.Back)
            {
                FinishCampaignReplay();
                campaignRunner.Retry(avisar: false);
                ReturnToMainMenu();
                return;
            }

            Vector3? entrada = campaignRunner.EntradaDoCombate;
            campaignRunner.Retry();
            deathScreen.Cancel();
            effects.ResetCombat();
            showcaseUntil = 0f;
            bool checkpointDaMare = campaignRunner.NoAtual == CostaCampaignDefinition.MareBaixa &&
                jobs.Account.checkpoint?.chegadaMareBaixa == true;
            bool restaurada = (segundaFrentePorto || checkpointDaMare) && suspendedCampaign == null &&
                RestoreCheckpoint(notify: false, capturarCursor: false);
            if (!restaurada)
            {
                ResetRun(resetJob: false, capturarCursor: false);
                if (entrada is Vector3 ponto &&
                    Physics.Raycast(ponto + Vector3.up * .35f, Vector3.down, 1.25f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && !Physics.CheckCapsule(ponto + Vector3.up * .42f,
                        ponto + Vector3.up * 1.42f, .36f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    MoverFrentePorto(ponto, yaw);
                    Physics.SyncTransforms();
                    // ResetRun posiciona a câmera na origem padrão antes deste reposicionamento.
                    PositionCamera(false, true);
                }
            }
            encounter.RestoreHealth(encounter.MaximumHealth);
            Time.timeScale = 1f;
            SetCursor(true);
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
            followCamera.transform.SetPositionAndRotation(destination, Quaternion.LookRotation(showcaseFocus - destination));
        }

        private void DrawCampaignShowcase()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Color old = GUI.color;
            GUI.color = Color.black;
            float bar = Screen.height * .085f;
            GUI.DrawTexture(new Rect(0, 0, Screen.width, bar), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, Screen.height - bar, Screen.width, bar), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void StartCampaignReplay(CostaCampaign.Node node)
        {
            if (session.Online || suspendedCampaign != null || segundaFrentePorto)
                return;
            var replay = new CostaCampaign.Progress { node = node.id };
            suspendedCampaign = campaignRunner;
            campaignRunner = new CostaCampaignRunner(harbor, transform, effects, session.Campaign, () => replay,
                stars =>
                {
                    wantedLevel = Mathf.Max(wantedLevel, stars);
                    StartPursuit(.45f);
                }, ShowWorldNotice);
            campaignRunner.Showcase += StartCampaignShowcase;
            PrepararCampanhaPorto();
            replayList = false;
            CloseOverlay();
        }

        private void FinishCampaignReplay()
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
            suspendedCampaign = null;
            showcaseUntil = 0f;
        }

        private void DrawReplayList(CostaCampaign campaign, CostaCampaign.Progress progress)
        {
            if (CostaUi.Button(new Rect(18, 54, 205, 31), L("Back to journal", "Voltar ao diário"), serviceButton))
                replayList = false;
            const int pageSize = 5;
            int index = 0;
            foreach (var mission in campaign.CompletedMissions(progress))
            {
                int row = index++ - replayPage * pageSize;
                if (row < 0 || row >= pageSize)
                    continue;
                if (CostaUi.Button(new Rect(18, 96 + row * 43, 577, 36), mission.Title, serviceButton))
                {
                    StartCampaignReplay(mission);
                    return;
                }
            }
            if (replayPage > 0 && CostaUi.Button(new Rect(18, 324, 120, 27), L("Previous", "Anterior"), serviceButton))
                replayPage--;
            if (index > (replayPage + 1) * pageSize &&
                CostaUi.Button(new Rect(474, 324, 120, 27), L("Next", "Próxima"), serviceButton))
                replayPage++;
        }
        private CostaCampaign.Progress CampaignProgress => session.Online ? session.Narrative : jobs.Account.campaign;

        private bool CanOpenCampaign() => suspendedCampaign == null && session.Campaign != null
            && (campaignRunner == null || campaignRunner.ReadyForChoice)
            && session.Campaign.Checkpoint(CampaignProgress, player.transform.position, car != null, CurrentBag,
                car?.Speed ?? 0);

        private void DrawCampaign()
        {
            var campaign = session.Campaign;
            if (campaign == null) return;
            var progress = CampaignProgress;
            var node = campaign.Current(progress);
            DrawServiceFrame(L("ACTION CAMPAIGN · SANTA LUZ", "CAMPANHA DE AÇÃO · SANTA LUZ"), 360);
            if (overlay != FieldOverlay.Campaign)
            {
                EndServiceFrame();
                return;
            }
            if (!session.Online && suspendedCampaign == null && recapList)
            {
                if (CostaUi.Button(new Rect(18, 54, 205, 31), L("Back to journal", "Voltar ao diário"), serviceButton))
                    recapList = false;
                campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
                campaignProse.fontSize = Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas);
                GUI.Label(new Rect(18, 98, 555, 186), campaign.ResumoDoCapitulo(progress), campaignProse);
                EndServiceFrame();
                return;
            }
            if (replayList && !session.Online && suspendedCampaign == null)
            {
                DrawReplayList(campaign, progress);
                EndServiceFrame();
                return;
            }
            if (!session.Online && suspendedCampaign != null)
            {
                if (CostaUi.Button(new Rect(18, 74, 210, 36), L("End replay", "Encerrar replay"), serviceButton))
                {
                    FinishCampaignReplay();
                    CloseOverlay();
                }
                EndServiceFrame();
                return;
            }
            if (!session.Online && CostaUi.Button(new Rect(18, 321, 221, 28), L("Completed missions", "Missões concluídas"), serviceButton))
            {
                replayPage = 0;
                replayList = true;
            }
            if (!session.Online && CostaUi.Button(new Rect(250, 321, 195, 28),
                L("Chapter recap", "Resumo do capítulo"), serviceButton))
                recapList = true;
            GUI.Label(new Rect(18, 51, 570, 25), $"{L("Mission", "Missão")} · {node.Title}   ·   {node.speaker}");
            campaignProse ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 16 };
            campaignProse.fontSize = Mathf.RoundToInt(16f * CostaTvSettings.EscalaLegendas);
            GUI.Label(new Rect(18, 86, 555, 80), CostaCampaign.Dialogue(node, progress), campaignProse);
            if (campaignRunner != null && node.ending == 0)
                GUI.Label(new Rect(18, 148, 570, 21), campaignRunner.Status);
            if (!session.Online && campaign.PodeIniciarEpilogo(progress))
            {
                bool habilitado = GUI.enabled;
                GUI.enabled = habilitado && !jobs.InProgress;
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
                GUI.enabled = enabled && !jobs.InProgress && car == null &&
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
                for (int i = 0; i < options.Length; i++)
                {
                    bool disponivel = CostaCampaign.Available(options[i], progress);
                    if (rotaDoEpilogo && !disponivel)
                        continue;
                    GUI.enabled = atCheckpoint && disponivel;
                    string title = options[i].Caption;
                    if (CostaUi.Button(new Rect(18, 172 + linha++ * 44, 577, 38), title, serviceButton))
                    {
                        if (session.Online)
                            session.CampaignRequest(node.id, i);
                        else
                        {
                            int saldoAnterior = jobs.Credits;
                            CostaCheckpoint checkpoint = CaptureCheckpoint(node.id);
                            bool iniciarApagao = options[i].next == CostaCampaignDefinition.Apagao;
                            if (checkpoint != null && iniciarApagao)
                                checkpoint.daylight = HarborDaylight.CycleSecondsFromHour(20.7f) -
                                    HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour);
                            if (checkpoint == null)
                                ShowWorldNotice(L("Stop in a safe place to save the campaign.", "Pare em um lugar seguro para salvar a campanha."));
                            else if (campaign.TryAdvance(jobs.Ledger, jobs.Account, i, node.id, 0, player.transform.position,
                                car != null, CurrentBag, car?.Speed ?? 0, checkpoint))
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
                                if (campaign.Current(CampaignProgress).act > node.act &&
                                    CostaCampaign.TryPoint(node.anchor, out Vector3 focus))
                                    StartCampaignShowcase(focus);
                            }
                            else
                                ShowWorldNotice(L("Campaign could not be saved.", "Não foi possível salvar a campanha."));
                        }
                    }
                    GUI.enabled = true;
                }
            }
            if (!session.Online && !jobs.InProgress && jobs.Account.checkpoint?.node == node.id &&
                CostaUi.Button(new Rect(400, 293, 195, 28), L("Restart stage", "Reiniciar etapa"), serviceButton))
            {
                campaignRunner?.Retry();
                CloseOverlay();
                RestoreCheckpoint();
            }
            EndServiceFrame();
        }
    }
}
