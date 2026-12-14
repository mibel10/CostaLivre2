using UnityEngine;
using TouchControl = CostaLivre.CostaTouch.Control;
using static CostaLivre.CostaText;
using MissaoDeRitmo = CostaLivre.CostaDesafioDeRitmo.Missao;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        internal static Vector3 PracaDoDesafio => new(12f, 0f, CostaCity.Districts[0].Center - 18f);
        private const int PalcoDoRefrao = 2;
        internal static Vector3 PalcoDoDesafio => CostaBanda.Locais[PalcoDoRefrao];
        private readonly CostaDesafioDeRitmo desafioDeRitmo = new();
        [SerializeField] private CostaDesafioDeRitmo.Marcacao marcacaoPose = new()
            { intervalo = .5608f, pontoNaFaixa = 1.16f, ganhoDaFaixa = .90f };
        [SerializeField] private CostaDesafioDeRitmo.Marcacao marcacaoRefrao = new()
            { intervalo = 2f / 3f, pontoNaFaixa = 11.15f, ganhoDaFaixa = .16f };
        [SerializeField, HideInInspector] private GameObject modeloDio;
        [SerializeField, HideInInspector] private GameObject modeloManon;
        [SerializeField, HideInInspector] private GameObject modeloDaniela;
        [SerializeField, HideInInspector] private AudioClip faixaPose, faixaRefrao;
        private AudioSource somDoDesafio;
        private AudioClip faixaAguardada;
        private double limiteDaFaixa;
        private bool AguardarFaixa(MissaoDeRitmo missao)
        {
            AudioClip faixa = missao == MissaoDeRitmo.Pose ? faixaPose : faixaRefrao;
            if (faixa == null || faixa.loadState is AudioDataLoadState.Loaded or AudioDataLoadState.Failed)
            {
                faixaAguardada = null;
                return false;
            }
            if (faixaAguardada != faixa)
            {
                faixaAguardada = faixa;
                limiteDaFaixa = Time.realtimeSinceStartupAsDouble + 12d;
                if (faixa.loadState == AudioDataLoadState.Unloaded && !faixa.LoadAudioData())
                    limiteDaFaixa = 0d;
            }
            if (faixa.loadState != AudioDataLoadState.Loading || Time.realtimeSinceStartupAsDouble >= limiteDaFaixa)
                return false;
            ShowWorldNotice(L("Preparing audio · interact again shortly.", "Preparando o áudio · interaja novamente em instantes."));
            return true;
        }
        private bool desafioUsaRelogioDeAudio;
        private CostaPulsoMusical.Nivel dificuldadeDoRefrao =>
            (CostaPulsoMusical.Nivel)Mathf.Clamp(PlayerPrefs.GetInt("costa.refrao.nivel", 1), 0, 2);
        private int atrasoDoRefrao => CostaPulsoMusical.Milissegundos(PlayerPrefs.GetInt("costa.refrao.latencia"));
        private CostaPulsoMusical.Acerto feedbackDoRefrao;
        private double fimFeedbackDoRefrao;
        private int ultimoImpactoDio, ultimaFaseDio;
        private double fimDicaDio;
        private float ganhoDoDesafio;
        private double fimAudioDoDesafio;
        private CostaCenaConvidados cenaDeRitmo;
        private float escalaAntesDoDesafio;
        private Vector3 entradaDoDesafio;
        private Quaternion corpoAntesDoDesafio;
        private CursorLockMode cursorAntesDoDesafio;
        private bool cursorVisivelAntesDoDesafio;
        private bool tempoParadoPeloDesafio;
        private float passadaNoDesafio;
        private GUIStyle tituloDoDesafio, dicaDoDesafio;
        private int quadroDeSaidaDoDesafio = -1;
        private Vector3 cameraAntesDoDesafio;
        private Quaternion rotacaoAntesDoDesafio;
        private float fovAntesDoDesafio;

        private bool PodeIniciarDesafio => PodeComecarDesafio(false);
        private bool PodeComecarDesafio(bool etapaDaCampanha) => worldReady && enteredRun && !inMenu && !pausedForFocus &&
            Application.isFocused && IsSinglePlayer && secondPlayer == null &&
            car == null && !EstouNaLancha && !Mergulhando &&
            !vehicleMotion.Active && !ParkourActive && !Sliding && grounded && rollClock <= 0f && !FreteAtivo &&
            CurrentSeat < 0 && CurrentLift < 0 && !deathScreen.BlocksGameplay &&
            !pursuit && wantedLevel == 0 && !encounter.Active && !jobs.InProgress &&
            (etapaDaCampanha || campaignRunner?.BloqueiaDesafioDeRitmo(player.transform.position) != true) &&
            sideJobs?.Active != true && !chamado.Ativo && cinematics?.Active != true &&
            !CampaignShowcaseActive && minigames?.BlocksWorld != true && football == null &&
            state is not (RunState.Delivered or RunState.Caught);

        private bool NaPracaDoDesafio =>
            Mathf.Abs(player.transform.position.y - PracaDoDesafio.y) < 1.8f && IsNear(PracaDoDesafio, 4f);

        private string RequisitoDoDesafio()
        {
            if (!IsSinglePlayer || secondPlayer != null)
                return L("Available in solo play.", "Disponível no modo solo.");
            if (car != null || EstouNaLancha || Mergulhando)
                return L("Approach on foot.", "Aproxime-se a pé.");
            if (pursuit || wantedLevel > 0)
                return L("Lose the police first.", "Despiste a polícia primeiro.");
            return L("Finish the current activity to begin.", "Encerre a atividade atual para jogar.");
        }

        private static string NomeDoDesafio(MissaoDeRitmo missao) => missao == MissaoDeRitmo.Pose
            ? L("Pose or Lose (JoJo)", "Pose ou Perde (JoJo)") : L("Last Chorus (KATSEYE)", "Último Refrão (KATSEYE)");

        private void MontarCenaDosConvidados()
        {
#if UNITY_EDITOR
            const string pasta = "Assets/HarborPrototype/ArteConvidados/";
            modeloDio ??= UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(pasta + "DioBrando.fbx");
            modeloManon ??= UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(pasta + "Manon.fbx");
            modeloDaniela ??= UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(pasta + "Daniela.fbx");
            faixaPose ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(pasta + "GoldenWind.mp3");
            faixaRefrao ??= UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(pasta + "Gnarly.mp3");
#endif
            cenaDeRitmo = new CostaCenaConvidados(harbor, transform, PracaDoDesafio, PalcoDoDesafio);
        }

        private void IniciarDesafio(MissaoDeRitmo missao, bool etapaDaCampanha = false)
        {
            if (desafioDeRitmo.Ativo || !PodeComecarDesafio(etapaDaCampanha) || !etapaDaCampanha && AguardarFaixa(missao))
                return;
            if (cenaDeRitmo == null || !cenaDeRitmo.Ativar(missao, player.transform, playerModel, modeloDio, modeloManon, modeloDaniela))
            {
                ShowWorldNotice(L("Guest models unavailable for this challenge.", "Modelos dos convidados indisponíveis para este desafio."));
                return;
            }
            escalaAntesDoDesafio = Time.timeScale;
            Transform camera = followCamera.transform;
            cameraAntesDoDesafio = camera.position;
            rotacaoAntesDoDesafio = camera.rotation;
            fovAntesDoDesafio = followCamera.fieldOfView;
            entradaDoDesafio = player.transform.position;
            corpoAntesDoDesafio = playerModel.rotation;
            cursorAntesDoDesafio = Cursor.lockState;
            cursorVisivelAntesDoDesafio = Cursor.visible;
            tempoParadoPeloDesafio = false;
            passadaNoDesafio = 0f;
            touch.ResetInput();
            arsenal.SetVisible(false);
            menu.UpdateMotionBlur(false);
            bool pose = missao == MissaoDeRitmo.Pose;
            var marcacao = pose ? marcacaoPose : marcacaoRefrao;
            double dsp = AudioSettings.dspTime;
            feedbackDoRefrao = CostaPulsoMusical.Acerto.Nenhum;
            fimFeedbackDoRefrao = 0d;
            ultimoImpactoDio = 0;
            ultimaFaseDio = -1;
            fimDicaDio = 0d;
            desafioDeRitmo.Iniciar(missao, marcacao, dsp, Time.realtimeSinceStartupAsDouble,
                dificuldadeDoRefrao, atrasoDoRefrao);
            desafioUsaRelogioDeAudio = desafioDeRitmo.UsaDsp &&
                ProgramarFaixaDoDesafio(pose ? faixaPose : faixaRefrao, marcacao, dsp);
            if (!desafioUsaRelogioDeAudio)
            {
                ShowWorldNotice(L("Track unavailable · visual timing only.", "Faixa indisponível · siga os sinais visuais."));
                desafioDeRitmo.UsarPistasVisuais();
            }
            if (pose)
                desafioDeRitmo.ObservarPose(player.transform.position - PracaDoDesafio);
            hud?.HideMeters();
            haptics.Stop();
            ApresentarDesafio(.1f, corte: true);
        }

        private void EncerrarDesafio(bool restaurarCursor = true)
        {
            if (!desafioDeRitmo.Ativo)
                return;
            RegistrarSaidaDoDesafioMare();
            desafioDeRitmo.Cancelar();
            RestaurarTempoDoDesafio();
            PararFaixaDoDesafio();
            quadroDeSaidaDoDesafio = Time.frameCount;
            cenaDeRitmo?.Desativar();
            if (player != null)
            {
                bool habilitado = player.enabled;
                player.enabled = false;
                player.transform.position = entradaDoDesafio;
                player.enabled = habilitado;
                playerModel.rotation = corpoAntesDoDesafio;
                ResetFootMotion();
                verticalSpeed = 0;
                playerBody.Animate(HarborCharacter.Motion.Idle, snap: true);
                ApplyVehiclePresentation();
            }
            touch?.ResetInput();
            if (followCamera != null)
            {
                followCamera.transform.SetPositionAndRotation(cameraAntesDoDesafio, rotacaoAntesDoDesafio);
                followCamera.fieldOfView = fovAntesDoDesafio;
            }
            if (restaurarCursor)
            {
                Cursor.lockState = cursorAntesDoDesafio;
                Cursor.visible = cursorVisivelAntesDoDesafio;
            }
        }

        private void RestaurarTempoDoDesafio()
        {
            if (!tempoParadoPeloDesafio)
                return;
            Time.timeScale = escalaAntesDoDesafio;
            tempoParadoPeloDesafio = false;
        }

        private void AtualizarDesafio()
        {
            double decorridoAnterior = desafioDeRitmo.Decorrido;
            desafioDeRitmo.Atualizar(desafioUsaRelogioDeAudio ? AudioSettings.dspTime : 0d,
                Time.realtimeSinceStartupAsDouble);
            if (desafioUsaRelogioDeAudio && !desafioDeRitmo.UsaDsp)
            {
                PararFaixaDoDesafio();
                ShowWorldNotice(L("Audio interrupted · follow the visual cues.",
                    "Áudio interrompido · siga os sinais visuais."));
            }
            // O compasso anda pelo relógio absoluto; o tempo de tela abaixo também.
            float tempoDoRelogio = Mathf.Max(0f, (float)(desafioDeRitmo.Decorrido - decorridoAnterior));
            var fase = desafioDeRitmo.Etapa;
            bool resultado = fase == CostaDesafioDeRitmo.Fase.Resultado;
            bool podeAndar = fase is not (CostaDesafioDeRitmo.Fase.Revelacao or CostaDesafioDeRitmo.Fase.Bis) && !resultado;
            touch.Update(!resultado, false, false, cena: ControlesDoDesafio(fase));
            if (resultado)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                CostaUi.Update(false, confirmTouchOnRelease: true, scope: 701);
                if (restart.WasPressedThisFrame())
                {
                    RepetirDesafio();
                    return;
                }
            }

            bool interagir = Pressed(interact, TouchControl.Use);
            if (Pressed(openMenu, TouchControl.Menu) || desafioDeRitmo.Encerrado ||
                CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true &&
                !interagir)
            {
                EncerrarDesafio();
                return;
            }

            if (fase == CostaDesafioDeRitmo.Fase.TempoParado)
            {
                if (!tempoParadoPeloDesafio)
                {
                    tempoParadoPeloDesafio = true;
                    Time.timeScale = 0f;
                }
                // A ação é processada depois de mover e validar a nova posição.
            }
            else
                RestaurarTempoDoDesafio();

            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            if (podeAndar)
            {
                // Subdividir o tempo decorrido mantém o ritmo abaixo de 20 fps
                // sem um passo só depois de um travamento longo.
                float restante = Mathf.Min(tempoDoRelogio, .25f);
                while (restante > 0f)
                {
                    float passo = Mathf.Min(.05f, restante);
                    MoverNoDesafio(passo, fase == CostaDesafioDeRitmo.Fase.TempoParado);
                    restante -= passo;
                }
            }

            if (desafioDeRitmo.Tipo == MissaoDeRitmo.Refrao)
            {
                desafioDeRitmo.OcuparMarca(player.transform.position - PalcoDoDesafio, tempoDoRelogio);
                if (interagir && fase == CostaDesafioDeRitmo.Fase.Formacao)
                {
                    feedbackDoRefrao = desafioDeRitmo.MarcarBatida();
                    fimFeedbackDoRefrao = desafioDeRitmo.Decorrido + .38;
                    if (feedbackDoRefrao is CostaPulsoMusical.Acerto.Bom or CostaPulsoMusical.Acerto.Perfeito)
                        effects.PlayWithPitch(CostaEffects.Cue.LiftChime, CostaFeelConfig.VolumeFrequente,
                            CostaFeelConfig.PitchCombo(desafioDeRitmo.Combo));
                }
            }
            else
            {
                desafioDeRitmo.ObservarPose(player.transform.position - PracaDoDesafio);
                if (fase == CostaDesafioDeRitmo.Fase.TempoParado)
                {
                    var duelo = desafioDeRitmo.Duelo;
                    if (ultimaFaseDio != duelo.Fase)
                    {
                        ultimaFaseDio = duelo.Fase;
                        fimDicaDio = desafioDeRitmo.Decorrido + .9d;
                        effects.Play(CostaEffects.Cue.Alert, .22f);
                    }
                    if (ultimoImpactoDio != duelo.Impactos)
                    {
                        ultimoImpactoDio = duelo.Impactos;
                        effects.Play(CostaEffects.Cue.Blast, .28f);
                    }
                    if (interagir && duelo.Revidar())
                    {
                        desafioDeRitmo.TrocarPose();
                        effects.Play(CostaEffects.Cue.MetalHit, .37f);
                    }
                }
            }
            if (desafioUsaRelogioDeAudio)
                AtualizarGanhoDoDesafio();
            ApresentarDesafio(dt);
        }

        private static CostaTouch.CenaConvidada ControlesDoDesafio(CostaDesafioDeRitmo.Fase fase) => fase switch
        {
            CostaDesafioDeRitmo.Fase.TempoParado => CostaTouch.CenaConvidada.Pose,
            CostaDesafioDeRitmo.Fase.Revelacao or CostaDesafioDeRitmo.Fase.Bis => CostaTouch.CenaConvidada.Revelacao,
            CostaDesafioDeRitmo.Fase.Formacao => CostaTouch.CenaConvidada.Batida,
            _ => CostaTouch.CenaConvidada.Movimento
        };

        private void RepetirDesafio()
        {
            var missao = desafioDeRitmo.Tipo;
            var etapa = mareTokenRitmo;
            mareTokenRitmo = null; // Repetir não é aceitar o resultado.
            EncerrarDesafio();
            IniciarDesafio(missao, etapaDaCampanha: etapa != null);
            if (desafioDeRitmo.Ativo) mareTokenRitmo = etapa;
        }

        private void MoverNoDesafio(float dt, bool posando)
        {
            bool pose = desafioDeRitmo.Tipo == MissaoDeRitmo.Pose;
            Vector3 origem = pose ? PracaDoDesafio : PalcoDoDesafio;
            Vector2 entrada = Vector2.ClampMagnitude(MovementInput(), 1f);
            Vector3 posicao = player.transform.position;
            Vector3 passo = CostaDesafioDeRitmo.LimitarPasso(posicao,
                new Vector3(entrada.x, -1.4f, entrada.y) * (2.4f * dt),
                origem, pose ? CostaDesafioDeRitmo.LimitesDaPraca : CostaDesafioDeRitmo.LimitesDoPalco);
            player.Move(passo);
            Vector3 movimento = player.transform.position - posicao;
            movimento.y = 0;
            bool caminhando = movimento.sqrMagnitude > .000005f;
            if (entrada.sqrMagnitude > .045f)
                playerModel.rotation = Quaternion.RotateTowards(playerModel.rotation,
                    Quaternion.LookRotation(new Vector3(entrada.x, 0, entrada.y)), 700f * dt);
            passadaNoDesafio = Mathf.Repeat(passadaNoDesafio + movimento.magnitude * .82f, 1f);
            if (posando && !caminhando)
                playerBody.PosaParaConvidado(desafioDeRitmo.Pose);
            else
                playerBody.AmostraDoConvidado(caminhando ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle,
                    caminhando ? passadaNoDesafio : 0f);
        }

        private void ApresentarDesafio(float dt, bool corte = false)
        {
            var fase = desafioDeRitmo.Etapa;
            if (desafioDeRitmo.Tipo == MissaoDeRitmo.Pose &&
                fase is CostaDesafioDeRitmo.Fase.Revelacao or CostaDesafioDeRitmo.Fase.Resultado)
                playerBody.PosaParaConvidado(desafioDeRitmo.Pose);
            cenaDeRitmo.Apresentar(desafioDeRitmo, followCamera, dt, corte);
        }

        private void PararFaixaDoDesafio()
        {
            if (!desafioUsaRelogioDeAudio) return;
            if (somDoDesafio != null) somDoDesafio.Stop();
            score?.SilenciarNoDesafio(false);
            desafioUsaRelogioDeAudio = false;
        }

        private bool ProgramarFaixaDoDesafio(AudioClip faixa, CostaDesafioDeRitmo.Marcacao marcacao, double dsp)
        {
            if (faixa == null || faixa.loadState != AudioDataLoadState.Loaded || faixa.frequency <= 0 ||
                marcacao == null || !float.IsFinite(marcacao.pontoNaFaixa))
                return false;
            double trecho = desafioDeRitmo.FimDaFaixa - desafioDeRitmo.EntradaDaFaixa;
            double ponto = System.Math.Max(0d, marcacao.pontoNaFaixa);
            double restante = faixa.samples / (double)faixa.frequency - ponto;
            if (restante < .5) return false;
            fimAudioDoDesafio = desafioDeRitmo.EntradaDaFaixa + System.Math.Min(trecho, restante - .01d);
            if (somDoDesafio == null)
            {
                somDoDesafio = gameObject.AddComponent<AudioSource>();
                somDoDesafio.playOnAwake = false;
                somDoDesafio.spatialBlend = 0f;
                somDoDesafio.reverbZoneMix = 0f;
                somDoDesafio.priority = 54;
                CostaAudioMix.Roteiar(somDoDesafio, CostaAudioMix.Canal.Musica);
            }
            somDoDesafio.Stop();
            somDoDesafio.clip = faixa;
            somDoDesafio.loop = false;
            somDoDesafio.timeSamples = (int)System.Math.Round(ponto * faixa.frequency);
            somDoDesafio.volume = 0f;
            ganhoDoDesafio = float.IsFinite(marcacao.ganhoDaFaixa) ? Mathf.Clamp01(marcacao.ganhoDaFaixa) : 0f;
            somDoDesafio.PlayScheduled(dsp + desafioDeRitmo.EntradaDaFaixa);
            somDoDesafio.SetScheduledEndTime(dsp + fimAudioDoDesafio);
            score?.SilenciarNoDesafio(true);
            return true;
        }

        private void AtualizarGanhoDoDesafio()
        {
            double agora = desafioDeRitmo.Decorrido;
            float entrada = Mathf.Clamp01((float)((agora - desafioDeRitmo.EntradaDaFaixa) / .05));
            float saida = Mathf.Clamp01((float)((fimAudioDoDesafio - agora) / .24));
            somDoDesafio.volume = ganhoDoDesafio * CostaAudioMix.GanhoLocalDaMusica * Mathf.Min(entrada, saida);
        }

        private void DesenharDesafio()
        {
            var jogo = desafioDeRitmo;
            var fase = jogo.Etapa;
            bool pose = jogo.Tipo == MissaoDeRitmo.Pose;
            if (fase == CostaDesafioDeRitmo.Fase.Resultado)
            {
                DrawServiceFrame(NomeDoDesafio(jogo.Tipo), 148, () => EncerrarDesafio(), rodape: true);
                GUI.Label(new Rect(22, 51, 568, 26), pose ? (jogo.Venceu ?
                    L("All three counters landed. Dio is defeated!", "Três contra-ataques certeiros. Dio foi derrotado!") :
                    L($"Dio won · counters {jogo.Duelo.Respostas}/3.", $"Dio venceu · contra-ataques {jogo.Duelo.Respostas}/3.")) :
                    jogo.Venceu ? L("The trio brought the lights back!", "O trio trouxe as luzes de volta!") :
                    mareTokenRitmo == CostaMareDeVirada.Show
                        ? L("Assisted show · story continues without a win.", "Show assistido · a história segue sem vitória.") :
                    L($"Formations completed: {jogo.Formacoes}/{CostaDesafioDeRitmo.TotalFormacoes}.",
                      $"Formações completas: {jogo.Formacoes}/{CostaDesafioDeRitmo.TotalFormacoes}."));
                if (!pose)
                    GUI.Label(new Rect(267, 98, 326, 25), L($"{jogo.Pontos} pts · Rank {jogo.CategoriaDoShow} · combo {jogo.MelhorCombo}",
                        $"{jogo.Pontos} pts · Classe {jogo.CategoriaDoShow} · combo {jogo.MelhorCombo}"));
                if (jogo.Ativo && CostaUi.Button(new Rect(22, 88, 224, 44), L("Play again", "Jogar novamente"), serviceButton))
                    RepetirDesafio();
                EndServiceFrame();
                return;
            }

            bool toque = CostaUi.DicasDeToque;
            bool controle = CostaUi.DicasDeControle;
            string faixaSegura = jogo.Duelo.Fase switch
            {
                0 => L("right side", "lado direito"),
                1 => L("left side", "lado esquerdo"),
                _ => L("center strip", "faixa central")
            };
            string comando = toque ? L("Use button", "Botão de ação") :
                controle ? padBindings.Badge(3) : bindings.Name(3);
            string dica = fase switch
            {
                CostaDesafioDeRitmo.Fase.Entrada when pose => L("Dio is preparing to stop time. Explore the marked square.",
                    "Dio vai parar o tempo. Explore a área marcada na praça."),
                CostaDesafioDeRitmo.Fase.TempoParado => L(
                    $"Duel {jogo.Duelo.Fase + 1}/3 · {jogo.Duelo.Vitais} lives · " +
                    (jogo.Duelo.Janela ? $"COUNTER with {comando}!" : $"Safe: {faixaSegura}."),
                    $"Duelo {jogo.Duelo.Fase + 1}/3 · {jogo.Duelo.Vitais} vidas · " +
                    (jogo.Duelo.Janela ? $"CONTRA-ATAQUE: {comando}!" : $"Área segura: {faixaSegura}.")),
                CostaDesafioDeRitmo.Fase.Revelacao => L("Time moves again. The pose is revealed.", "O tempo voltou. Hora de ver sua pose."),
                CostaDesafioDeRitmo.Fase.Bis when jogo.Venceu => L("Lookout Stage · Thanks, Calado!", "Palco do Mirante · Valeu, Calado!"),
                CostaDesafioDeRitmo.Fase.Bis => L("Final bow · check your score next", "Agradecimento final · confira seu resultado a seguir"),
                _ when jogo.ReporLuz => L(
                    $"Blackout · hit the beat to relight the stage: {jogo.LampadasRecuperadas}/4 · formations {jogo.Formacoes}/3",
                    $"Apagão · recupere a luz no ritmo: {jogo.LampadasRecuperadas}/4 · formações {jogo.Formacoes}/3"),
                _ when jogo.Venceu => L("All three formations are complete. Enjoy the chorus!", "As três formações estão completas. Aproveite o refrão!"),
                _ when jogo.MarcaDisponivel => L(
                    $"Formation {jogo.Formacoes + 1}/{CostaDesafioDeRitmo.TotalFormacoes} · {jogo.Segundos}s. Stand inside the lit mark briefly.",
                    $"Formação {jogo.Formacoes + 1}/{CostaDesafioDeRitmo.TotalFormacoes} · {jogo.Segundos}s. Fique um instante na marca iluminada."),
                _ when jogo.Formacoes == 3 => L(
                    $"Keep the beat · {jogo.Acertos} hits · stay ready for the blackout.",
                    $"Segure o ritmo · {jogo.Acertos} acertos · prepare-se para o apagão."),
                _ => L("Manon and Daniela are making room for you.", "Manon e Daniela estão abrindo espaço para você.")
            };
            if (fase == CostaDesafioDeRitmo.Fase.TempoParado && jogo.Decorrido < fimDicaDio)
                dica = (jogo.Duelo.Fase switch
                {
                    0 => L("DIO · SWEEP", "DIO · VARRIDA"),
                    1 => L("DIO · REVERSE SWEEP", "DIO · VARRIDA REVERSA"),
                    _ => L("DIO · DOUBLE STRIKE", "DIO · GOLPE DUPLO")
                }) + "  ·  " + dica;
            if (fase == CostaDesafioDeRitmo.Fase.TempoParado && jogo.Duelo.SegundoGolpe)
                dica = L("Second pulse! Hold the center.", "Segundo pulso! Fique no centro.");
            if (fase == CostaDesafioDeRitmo.Fase.TempoParado && !jogo.NaAreaDaPose)
                dica += L(" Step inside the floor lines.", " Entre nas linhas do chão.");
            if (!pose && fase == CostaDesafioDeRitmo.Fase.Formacao)
            {
                double ate = jogo.ProximaBatida - jogo.Decorrido;
                string tecla = toque ? L("Use button", "Botão de ação") : controle ? padBindings.Badge(3) : bindings.Name(3);
                string tempo = double.IsPositiveInfinity(ate) ? L("End of chart", "Fim da sequência") :
                    System.Math.Abs(ate) <= jogo.JanelaDeAcerto ? L("NOW", "AGORA") : $"{ate:0.00}s";
                string feedback = jogo.Decorrido < fimFeedbackDoRefrao ? feedbackDoRefrao switch
                {
                    CostaPulsoMusical.Acerto.Perfeito => L(" · PERFECT", " · PERFEITO"),
                    CostaPulsoMusical.Acerto.Bom => L(" · Good", " · Bom"),
                    CostaPulsoMusical.Acerto.Fora => L(" · Off-beat", " · Fora do tempo"),
                    _ => ""
                } : "";
                dica += L($"\n{tecla}: {tempo} · {jogo.Pontos} pts · combo {jogo.Combo}{feedback}",
                    $"\n{tecla}: {tempo} · {jogo.Pontos} pts · combo {jogo.Combo}{feedback}");
            }
            DesenharFaixaDoDesafio(NomeDoDesafio(jogo.Tipo), dica);
            if (CostaTouch.Available)
                touch.Draw(false, false, cena: ControlesDoDesafio(fase));
        }

        private void DesenharFaixaDoDesafio(string titulo, string dica)
        {
            SafeAreaFitter safe = CostaHudLayout.Current.Safe;
            Matrix4x4 anterior = GUI.matrix;
            GUI.matrix = anterior * Matrix4x4.TRS(safe.TopLeft, Quaternion.identity, new Vector3(safe.Scale, safe.Scale, 1f));
            bool tv = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            tituloDoDesafio ??= new GUIStyle(GUI.skin.label) { fontSize = tv ? 20 : 17, fontStyle = FontStyle.Bold };
            dicaDoDesafio ??= new GUIStyle(GUI.skin.label) { fontSize = tv ? 18 : 15, wordWrap = true };
            float largura = Mathf.Min(safe.Width - 36f, 600f);
            float altura = dicaDoDesafio.CalcHeight(new GUIContent(dica), largura - 24f);
            Rect painel = new((safe.Width - largura) * .5f, 14f, largura, altura + 38f);
            Color cor = GUI.color;
            GUI.color = new Color(.045f, .072f, .09f, .94f);
            GUI.DrawTexture(painel, Texture2D.whiteTexture);
            GUI.color = cor;
            GUI.Label(new Rect(painel.x + 12f, painel.y + 4f, largura - 24f, 30f), titulo, tituloDoDesafio);
            GUI.Label(new Rect(painel.x + 12f, painel.y + 32f, largura - 24f, altura), dica, dicaDoDesafio);
            var jogo = desafioDeRitmo;
            bool duelo = jogo.Etapa == CostaDesafioDeRitmo.Fase.TempoParado;
            double ate = jogo.ProximaBatida - jogo.Decorrido;
            if (duelo && (jogo.Duelo.Aviso || jogo.Duelo.Janela) ||
                jogo.Etapa == CostaDesafioDeRitmo.Fase.Formacao && double.IsFinite(ate))
            {
                bool agora = duelo ? jogo.Duelo.Janela : System.Math.Abs(ate) <= jogo.JanelaDeAcerto;
                float progresso = agora ? 1f : duelo ? jogo.Duelo.Antecipacao : Mathf.Clamp01(1f - (float)ate);
                GUI.color = agora ? new Color(.30f, .91f, .69f) : new Color(1f, .72f, .32f);
                GUI.DrawTexture(new Rect(painel.x, painel.yMax - 4f, painel.width * progresso, 4f), Texture2D.whiteTexture);
                GUI.color = cor;
            }
            GUI.matrix = anterior;
        }
    }
}
