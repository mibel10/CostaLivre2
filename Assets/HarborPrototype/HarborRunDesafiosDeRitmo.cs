using UnityEngine;
using UnityEngine.InputSystem;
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
            { intervalo = .5608f, rodadas = 12, pontoNaFaixa = 1.16f, ganhoDaFaixa = .90f };
        [SerializeField] private CostaDesafioDeRitmo.Marcacao marcacaoRefrao = new()
            { intervalo = 2f / 3f, pontoNaFaixa = 11.15f, ganhoDaFaixa = .16f };
        [SerializeField, HideInInspector] private GameObject modeloDio;
        [SerializeField, HideInInspector] private GameObject modeloManon;
        [SerializeField, HideInInspector] private GameObject modeloDaniela;
        [SerializeField, HideInInspector] private AudioClip faixaPose, faixaRefrao;
        private AudioSource somDoDesafio;
        private bool desafioUsaRelogioDeAudio;
        private float ganhoDoDesafio;
        private CostaCenaConvidados cenaDeRitmo;
        private float escalaAntesDoDesafio;
        private int quadroInicioDoDesafio;
        private int quadroDeSaidaDoDesafio = -1;
        private Vector3 cameraAntesDoDesafio;
        private Quaternion rotacaoAntesDoDesafio;
        private float fovAntesDoDesafio;

        private bool PodeIniciarDesafio => worldReady && enteredRun && !inMenu && !pausedForFocus &&
            Application.isFocused && IsSinglePlayer && secondPlayer == null &&
            car == null && !EstouNaLancha && !Mergulhando &&
            !vehicleMotion.Active && !ParkourActive && !Sliding && !FreteAtivo &&
            CurrentSeat < 0 && CurrentLift < 0 && !deathScreen.BlocksGameplay &&
            !pursuit && wantedLevel == 0 && !encounter.Active && !jobs.InProgress &&
            campaignRunner?.BloqueiaDesafioDeRitmo(player.transform.position) != true &&
            sideJobs?.Active != true && cinematics?.Active != true &&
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

        private void IniciarDesafio(MissaoDeRitmo missao)
        {
            if (desafioDeRitmo.Ativo || !PodeIniciarDesafio)
                return;
            if (cenaDeRitmo == null || !cenaDeRitmo.Ativar(missao, player.transform, modeloDio, modeloManon, modeloDaniela))
            {
                ShowWorldNotice(L("Guest models unavailable for this challenge.", "Modelos dos convidados indisponíveis para este desafio."));
                return;
            }
            escalaAntesDoDesafio = Time.timeScale;
            Transform camera = followCamera.transform;
            cameraAntesDoDesafio = camera.position;
            rotacaoAntesDoDesafio = camera.rotation;
            fovAntesDoDesafio = followCamera.fieldOfView;
            SetCursor(false);
            Time.timeScale = 0f;
            quadroInicioDoDesafio = Time.frameCount;
            bool pose = missao == MissaoDeRitmo.Pose;
            var marcacao = pose ? marcacaoPose : marcacaoRefrao;
            double dsp = AudioSettings.dspTime;
            desafioDeRitmo.Iniciar(missao, marcacao, dsp);
            desafioUsaRelogioDeAudio = ProgramarFaixaDoDesafio(pose ? faixaPose : faixaRefrao, marcacao, dsp);
            if (!desafioUsaRelogioDeAudio)
                desafioDeRitmo.Iniciar(missao, marcacao, Time.realtimeSinceStartupAsDouble);
            hud?.HideMeters();
            haptics.Stop();
            cenaDeRitmo.Apresentar(desafioDeRitmo, followCamera, .10f, corte: true);
        }

        private void EncerrarDesafio(bool restaurarCursor = true)
        {
            if (!desafioDeRitmo.Ativo)
                return;
            bool pose = desafioDeRitmo.Tipo == MissaoDeRitmo.Pose;
            desafioDeRitmo.Cancelar();
            somDoDesafio?.Stop();
            if (desafioUsaRelogioDeAudio)
            {
                score?.SilenciarNoDesafio(false);
                desafioUsaRelogioDeAudio = false;
            }
            quadroDeSaidaDoDesafio = Time.frameCount;
            cenaDeRitmo?.Desativar();
            if (pose)
                playerBody?.Animate(HarborCharacter.Motion.Idle, snap: true);
            if (followCamera != null)
            {
                followCamera.transform.SetPositionAndRotation(cameraAntesDoDesafio, rotacaoAntesDoDesafio);
                followCamera.fieldOfView = fovAntesDoDesafio;
            }
            Time.timeScale = escalaAntesDoDesafio;
            if (restaurarCursor)
                SetCursor(true);
        }

        private void AtualizarDesafio()
        {
            double agora = RelogioDoDesafio();
            desafioDeRitmo.Atualizar(agora);
            CostaUi.Update(capturing: true, scope: 701);
            var controle = CostaUi.MenuPad;
            bool pular = jump.WasPressedThisFrame();
            bool recarregar = reload.WasPressedThisFrame();
            bool interagir = interact.WasPressedThisFrame();
            if (openMenu.WasPressedThisFrame() ||
                controle?.buttonEast.wasPressedThisFrame == true && !pular && !recarregar && !interagir ||
                desafioDeRitmo.Encerrado)
            {
                EncerrarDesafio();
                return;
            }

            if (pular)
                ResponderAoDesafio(0, agora);
            if (recarregar)
                ResponderAoDesafio(1, agora);
            if (interagir)
                ResponderAoDesafio(2, agora);
            if (desafioUsaRelogioDeAudio)
                AtualizarGanhoDoDesafio();
            cenaDeRitmo.Apresentar(desafioDeRitmo, followCamera, Mathf.Min(.1f, Time.unscaledDeltaTime));
        }

        private double RelogioDoDesafio() =>
            desafioUsaRelogioDeAudio ? AudioSettings.dspTime : Time.realtimeSinceStartupAsDouble;

        private bool ProgramarFaixaDoDesafio(AudioClip faixa, CostaDesafioDeRitmo.Marcacao marcacao, double dsp)
        {
            if (faixa == null || faixa.loadState != AudioDataLoadState.Loaded || faixa.frequency <= 0 ||
                marcacao == null || !float.IsFinite(marcacao.pontoNaFaixa))
                return false;
            double trecho = desafioDeRitmo.FimDasBatidas - desafioDeRitmo.PrimeiraBatida;
            double ponto = System.Math.Max(0d, marcacao.pontoNaFaixa);
            if (ponto + trecho >= faixa.samples / (double)faixa.frequency)
                return false;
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
            somDoDesafio.PlayScheduled(dsp + desafioDeRitmo.PrimeiraBatida);
            somDoDesafio.SetScheduledEndTime(dsp + desafioDeRitmo.FimDasBatidas);
            score?.SilenciarNoDesafio(true);
            return true;
        }

        private void AtualizarGanhoDoDesafio()
        {
            double agora = desafioDeRitmo.Decorrido;
            float entrada = Mathf.Clamp01((float)((agora - desafioDeRitmo.PrimeiraBatida) / .05));
            float saida = Mathf.Clamp01((float)((desafioDeRitmo.FimDasBatidas - agora) / .24));
            somDoDesafio.volume = ganhoDoDesafio * CostaAudioMix.GanhoLocalDaMusica * Mathf.Min(entrada, saida);
        }

        private void ResponderAoDesafio(int comando, double agora)
        {
            if (Time.frameCount == quadroInicioDoDesafio || !desafioDeRitmo.Responder(comando, agora))
                return;
            var estadoDaResposta = desafioDeRitmo.Estado(desafioDeRitmo.Pulso);
            cenaDeRitmo.MostrarResposta(comando, estadoDaResposta == CostaDesafioDeRitmo.Julgamento.Acerto,
                desafioDeRitmo.Decorrido);
            if (desafioDeRitmo.Tipo != MissaoDeRitmo.Pose)
                return;
            var movimento = comando switch
            {
                0 => HarborCharacter.Motion.Jump,
                1 => HarborCharacter.Motion.Roll,
                _ => HarborCharacter.Motion.Run
            };
            playerBody.Animate(movimento, progress: .35f, snap: true);
        }

        private void DesenharDesafio()
        {
            var desafio = desafioDeRitmo;
            var fase = desafio.Etapa;
            bool pose = desafio.Tipo == MissaoDeRitmo.Pose;
            bool touchAtivo = CostaTouch.Available;
            bool controle = gamepad || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            string instrucoes = fase switch
            {
                CostaDesafioDeRitmo.Fase.Entrada => pose ? L("Dio Brando challenges you to a duel of poses.", "Dio Brando desafia você para um duelo de poses.") :
                    L("Manon and Daniela are ready for the chorus.", "Manon e Daniela estão prontas para o refrão."),
                CostaDesafioDeRitmo.Fase.Demonstracao => pose ? L("Dio shows the next three poses.", "Dio mostra as próximas três poses.") :
                    L("Manon claps. Daniela shows the sequence.", "Manon marca as palmas. Daniela mostra a sequência."),
                CostaDesafioDeRitmo.Fase.Resposta => pose ? L("Strike one pose on each beat.", "Responda com uma pose por batida.") :
                    L("Repeat the sequence to bring back the lights.", "Repita a sequência para reacender as luzes."),
                CostaDesafioDeRitmo.Fase.Pausa => L("Next sequence coming up.", "Próxima sequência a caminho."),
                _ => desafio.Venceu ? (pose ? L("You held your pose!", "Você segurou a pose!") :
                    L("The chorus is back!", "O refrão voltou!")) : L("Try the challenge again whenever you like.",
                    "Repita o desafio quando quiser.")
            };

            DrawServiceFrame(NomeDoDesafio(desafio.Tipo), 186, SairDoPainelDoDesafio, rodape: true);
            GUI.Label(new Rect(22, 37, 570, 24), desafioUsaRelogioDeAudio
                ? L("Music and visual cues", "Música e marcações visuais")
                : L("Visual beat", "Batida visual"));
            GUI.Label(new Rect(22, 59, 570, 24), instrucoes);
            int total = desafio.Rodadas * CostaDesafioDeRitmo.Respostas;
            GUI.Label(new Rect(22, 81, 570, 23), L(
                $"Round {desafio.Rodada}/{desafio.Rodadas}  ·  {desafio.Segundos}s  ·  Hits {desafio.Acertos}/{total}",
                $"Rodada {desafio.Rodada}/{desafio.Rodadas}  ·  {desafio.Segundos}s  ·  Acertos {desafio.Acertos}/{total}"));
            if (fase != CostaDesafioDeRitmo.Fase.Resultado)
            {
                Color cor = GUI.color;
                GUI.color = desafio.AndamentoDoPulso < .23f ? new Color(1f, .82f, .35f) : new Color(.28f, .75f, .67f);
                GUI.DrawTexture(new Rect(22, 106, 552 * (1f - desafio.AndamentoDoPulso), 3), Texture2D.whiteTexture);
                GUI.color = cor;
            }

            for (int i = 0; i < CostaDesafioDeRitmo.Respostas; i++)
            {
                var estado = desafio.Estado(i);
                bool visivel = fase == CostaDesafioDeRitmo.Fase.Demonstracao && i <= desafio.Pulso ||
                    estado != CostaDesafioDeRitmo.Julgamento.Pendente;
                string texto = visivel ? RotuloDoComando(desafio.Comando(i), pose) : "·";
                string marca = estado == CostaDesafioDeRitmo.Julgamento.Acerto ? " ✓" :
                    estado == CostaDesafioDeRitmo.Julgamento.Erro ? " ×" : "";
                Color cor = GUI.color;
                if (i == desafio.Pulso && (fase == CostaDesafioDeRitmo.Fase.Demonstracao || desafio.NaJanela))
                    GUI.color = new Color(1f, .82f, .35f);
                GUI.Box(new Rect(22 + 188 * i, 113, 176, 24), texto + marca);
                GUI.color = cor;

                string tecla = i switch
                {
                    0 => controle ? padBindings.Name(1) : bindings.Name(1),
                    1 => controle ? padBindings.Name(4) : bindings.NameByKey("Reload"),
                    _ => controle ? padBindings.Badge(3) : bindings.Name(3)
                };
                string botao = RotuloDoComando(i, pose);
                if (!touchAtivo || controle)
                    botao += $" · {tecla}";
                if (CostaUi.Button(new Rect(22 + 188 * i, 140, 176, 39), botao, serviceButton))
                    ResponderAoDesafio(i, RelogioDoDesafio());
            }

            EndServiceFrame();
        }

        private void SairDoPainelDoDesafio() => EncerrarDesafio();

        private static string RotuloDoComando(int comando, bool pose) => (pose, comando) switch
        {
            (true, 0) => L("High", "Alta"),
            (true, 1) => L("Low", "Baixa"),
            (true, _) => L("Side", "Lateral"),
            (false, 0) => L("Clap", "Palma"),
            (false, 1) => L("Step", "Passo"),
            _ => L("Point", "Gesto")
        };
    }
}
