using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using MissaoDeRitmo = CostaLivre.CostaDesafioDeRitmo.Missao;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool PreviaDeRitmoDisponivel => true;
#else
        private static bool PreviaDeRitmoDisponivel => false;
#endif
        internal static Vector3 PracaDoDesafio => new(12f, 0f, CostaCity.Districts[0].Center - 18f);
        private const int PalcoDoRefrao = 2;
        private const int TotalLuzesDoRefrao = 6;
        private readonly CostaDesafioDeRitmo desafioDeRitmo = new();
        [SerializeField] private CostaDesafioDeRitmo.Marcacao marcacaoPose = new();
        [SerializeField] private CostaDesafioDeRitmo.Marcacao marcacaoRefrao = new();
        private readonly Light[] luzesDoRefrao = new Light[TotalLuzesDoRefrao];
        private float escalaAntesDoDesafio;
        private int quadroInicioDoDesafio;
        private int quadroDeSaidaDoDesafio = -1;
        private Vector3 cameraAntesDoDesafio;
        private Quaternion rotacaoAntesDoDesafio;

        private bool PodeIniciarDesafio => PreviaDeRitmoDisponivel && worldReady && enteredRun && !inMenu && !pausedForFocus &&
            Application.isFocused && !session.Online && !session.Hosting && !session.Connecting &&
            !session.Migrating && secondPlayer == null && car == null && !EstouNaLancha && !Mergulhando &&
            !vehicleMotion.Active && !ParkourActive && !Sliding && !FreteAtivo &&
            CurrentSeat < 0 && CurrentLift < 0 && !deathScreen.BlocksGameplay &&
            !pursuit && wantedLevel == 0 && !encounter.Active && !jobs.InProgress &&
            campaignRunner?.Active != true && sideJobs?.Active != true && cinematics?.Active != true &&
            !CampaignShowcaseActive && minigames?.BlocksWorld != true && football == null &&
            state is not (RunState.Delivered or RunState.Caught);

        private bool PertoDoDesafioDePose => PodeIniciarDesafio &&
            Mathf.Abs(player.transform.position.y - PracaDoDesafio.y) < 1.5f && IsNear(PracaDoDesafio, 3f);

        private static string NomeDoDesafio(MissaoDeRitmo missao) => missao == MissaoDeRitmo.Pose
            ? L("Pose or Lose", "Pose ou Perde") : L("Last Chorus", "Último Refrão");

        private void MontarLuzesDoRefrao()
        {
            if (!PreviaDeRitmoDisponivel)
                return;
            Vector3 palco = CostaBanda.Locais[PalcoDoRefrao];
            for (int i = 0; i < luzesDoRefrao.Length; i++)
            {
                var luz = new GameObject("Luz do Último Refrão").AddComponent<Light>();
                luz.transform.SetParent(transform, false);
                luz.transform.position = palco + new Vector3((i % 3 - 1) * 1.65f, 2.8f, i < 3 ? .4f : 2.25f);
                luz.color = i < 3 ? new Color(.3f, .85f, 1f) : new Color(1f, .45f, .25f);
                luz.intensity = 1.8f;
                luz.range = 5f;
                luz.shadows = LightShadows.None;
                luz.enabled = false;
                luzesDoRefrao[i] = luz;
            }
        }

        private void IniciarDesafio(MissaoDeRitmo missao)
        {
            if (desafioDeRitmo.Ativo || !PodeIniciarDesafio)
                return;
            escalaAntesDoDesafio = Time.timeScale;
            SetCursor(false);
            Time.timeScale = 0f;
            quadroInicioDoDesafio = Time.frameCount;
            desafioDeRitmo.Iniciar(missao, missao == MissaoDeRitmo.Pose ? marcacaoPose : marcacaoRefrao,
                Time.realtimeSinceStartupAsDouble);
            if (missao == MissaoDeRitmo.Refrao)
            {
                Transform camera = followCamera.transform;
                cameraAntesDoDesafio = camera.position;
                rotacaoAntesDoDesafio = camera.rotation;
                Vector3 palco = CostaBanda.Locais[PalcoDoRefrao];
                Vector3 foco = palco + new Vector3(0f, 1.2f, 1.4f);
                Vector3 vista = palco + new Vector3(-2.8f, 2.9f, -4.1f);
                camera.SetPositionAndRotation(vista, Quaternion.LookRotation(foco - vista));
            }
            hud?.HideMeters();
            haptics.Stop();
            AtualizarLuzesDoRefrao();
        }

        private void EncerrarDesafio(bool restaurarCursor = true)
        {
            if (!desafioDeRitmo.Ativo)
                return;
            bool pose = desafioDeRitmo.Tipo == MissaoDeRitmo.Pose;
            desafioDeRitmo.Cancelar();
            quadroDeSaidaDoDesafio = Time.frameCount;
            AtualizarLuzesDoRefrao();
            if (pose)
                playerBody?.Animate(HarborCharacter.Motion.Idle, snap: true);
            else if (followCamera != null)
                followCamera.transform.SetPositionAndRotation(cameraAntesDoDesafio, rotacaoAntesDoDesafio);
            Time.timeScale = escalaAntesDoDesafio;
            if (restaurarCursor)
                SetCursor(true);
        }

        private void AtualizarLuzesDoRefrao()
        {
            int acesas = 0;
            if (desafioDeRitmo.Ativo && desafioDeRitmo.Tipo == MissaoDeRitmo.Refrao)
                acesas = desafioDeRitmo.Etapa == CostaDesafioDeRitmo.Fase.Entrada ? TotalLuzesDoRefrao :
                    Mathf.Min(TotalLuzesDoRefrao, desafioDeRitmo.Acertos * TotalLuzesDoRefrao /
                        CostaDesafioDeRitmo.AcertosParaVencer);
            for (int i = 0; i < luzesDoRefrao.Length; i++)
                if (luzesDoRefrao[i] != null && luzesDoRefrao[i].enabled != (i < acesas))
                    luzesDoRefrao[i].enabled = i < acesas;
        }

        private void AtualizarDesafio()
        {
            double agora = Time.realtimeSinceStartupAsDouble;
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
            AtualizarLuzesDoRefrao();
        }

        private void ResponderAoDesafio(int comando, double agora)
        {
            if (Time.frameCount == quadroInicioDoDesafio || !desafioDeRitmo.Responder(comando, agora) ||
                desafioDeRitmo.Tipo != MissaoDeRitmo.Pose)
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
                CostaDesafioDeRitmo.Fase.Entrada => pose ? L("Get ready. Hold still.", "Prepare-se. Segure a pose.") :
                    L("Get ready for the blackout.", "Prepare-se para o apagão."),
                CostaDesafioDeRitmo.Fase.Demonstracao => pose ? L("Watch the three poses.", "Observe as três poses.") :
                    L("Follow the visual claps and memorize the cues.", "Siga as palmas visuais e memorize as marcações."),
                CostaDesafioDeRitmo.Fase.Resposta => pose ? L("Strike one pose on each beat.", "Responda com uma pose por batida.") :
                    L("Repeat the sequence to bring back the lights.", "Repita a sequência para reacender as luzes."),
                CostaDesafioDeRitmo.Fase.Pausa => L("Next sequence coming up.", "Próxima sequência a caminho."),
                _ => desafio.Venceu ? (pose ? L("You held your pose!", "Você segurou a pose!") :
                    L("The chorus is back!", "O refrão voltou!")) : L("Try the challenge again whenever you like.",
                    "Repita o desafio quando quiser.")
            };

            DrawServiceFrame(NomeDoDesafio(desafio.Tipo), 247, SairDoPainelDoDesafio);
            GUI.Label(new Rect(22, 53, 570, 24),
                L("Development preview · visual beat", "Prévia de desenvolvimento · batida visual"));
            GUI.Label(new Rect(22, 82, 570, 28), instrucoes);
            const int total = CostaDesafioDeRitmo.Rodadas * CostaDesafioDeRitmo.Respostas;
            GUI.Label(new Rect(22, 111, 570, 25), L(
                $"Round {desafio.Rodada}/{CostaDesafioDeRitmo.Rodadas}  ·  {desafio.Segundos}s  ·  Hits {desafio.Acertos}/{total}",
                $"Rodada {desafio.Rodada}/{CostaDesafioDeRitmo.Rodadas}  ·  {desafio.Segundos}s  ·  Acertos {desafio.Acertos}/{total}"));
            if (fase != CostaDesafioDeRitmo.Fase.Resultado)
            {
                Color cor = GUI.color;
                GUI.color = desafio.AndamentoDoPulso < .23f ? new Color(1f, .82f, .35f) : new Color(.28f, .75f, .67f);
                GUI.DrawTexture(new Rect(22, 136, 552 * (1f - desafio.AndamentoDoPulso), 3), Texture2D.whiteTexture);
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
                GUI.Box(new Rect(22 + 188 * i, 144, 176, 34), texto + marca);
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
                if (CostaUi.Button(new Rect(22 + 188 * i, 188, 176, 40), botao, serviceButton))
                    ResponderAoDesafio(i, Time.realtimeSinceStartupAsDouble);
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
