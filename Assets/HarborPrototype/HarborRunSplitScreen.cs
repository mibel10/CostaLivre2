using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.Rendering.Universal;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CharacterController secondPlayer;
        private HarborCharacter secondBody;
        private HarborArsenal secondArsenal;
        private Camera secondCamera;
        private Gamepad secondPad, primeiroPad;
        private bool esperandoControles, miraAlternadaP2, duplaP1Teclado, filtroDoConvite;
        private float escalaAntesDosControles;
        private GUIStyle reconectarControlesStyle, reconectarBotao, estiloParceiroDupla;
        private bool ControlesInterrompidos => esperandoControles && secondPlayer != null;
        private Rect singleViewport;
        private int singleCameraMask;
        private float secondYaw, secondPitch, secondFall;
        private CostaTravessia.PousoLocal travessiaP2;
        private int secondHealth;
        private Keyboard tecladoLocalP1;
        private Mouse mouseLocalP1;
        private float avisoDeEntradaDuplaAte;

        private bool CanSplitScreen => DuplaDisponivel(out _, out _);

        private bool DuplaDisponivel(out Gamepad primeiro, out Gamepad segundo)
        {
            primeiro = segundo = null;
            if (tutorialDaBalsaAtivo || !worldReady || session?.Online == true || session?.Hosting == true || session?.Connecting == true ||
                MissaoCriada23Ativa || CorridaCriada23Ativa || boliche22.Ativo || ceu22.Ativo || FreteAtivo || RebocadoGuinchoRealSolo != null || EstouNaLancha || football != null || photoActive) return false;
            // A ordem de conexão não define quem estava jogando: preserve o
            // controle em uso do P1 também no Xbox, mesmo com três controles.
            // O teclado continua uma opção só no desktop.
            Gamepad a = null, b = null;
            foreach (Gamepad pad in Gamepad.all)
            {
                if (!CostaUi.PadValido(pad)) continue;
                if (a == null) a = pad;
                else { b = pad; break; }
            }
            Gamepad preferido = ControleAtualDoP1();
            var papeis = CostaControlesHud.EscolherDupla(TecladoPodeSerP1,
                preferido?.deviceId ?? 0, a?.deviceId ?? 0, b?.deviceId ?? 0);
            if (papeis.P2 == 0) return false;
            primeiro = papeis.P1 == preferido?.deviceId ? preferido : papeis.P1 == a?.deviceId ? a : null;
            segundo = papeis.P2 == a?.deviceId ? a : b;
            return true;
        }

        private void ToggleSplitScreen()
        {
            if (secondPlayer != null)
            {
                StopSplitScreen();
                return;
            }
            if (!DuplaDisponivel(out var primeiro, out var segundo))
                return;
            if (!TentarSpawnLocalP2(out Vector3 spawn))
            {
                avisoDeEntradaDuplaAte = Time.unscaledTime + 4.2f;
                return;
            }
            primeiroPad = primeiro;
            secondPad = segundo;
            duplaP1Teclado = primeiroPad == null;
            avisoDeEntradaDuplaAte = 0f;
            IniciarDupla(spawn);
        }

        private void IniciarDupla(Vector3 spawn)
        {
            LimitarControlesLocais();

            var runner = new GameObject("Jogador 2") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            runner.transform.SetParent(transform, false);
            runner.transform.position = spawn;
            secondPlayer = runner.AddComponent<CharacterController>();
            // Entrar enquanto o P1 rola ou se agacha não deve encolher o P2.
            secondPlayer.height = CostaEscalaHumana.Altura;
            secondPlayer.radius = player.radius;
            secondPlayer.center = Vector3.up * (secondPlayer.height * .5f);
            secondPlayer.stepOffset = .25f;
            secondBody = harbor.Person("Modelo do jogador 2", runner.transform, runner.transform.position, new Color(.90f, .91f, .88f));
            var visualDoSegundo = new CostaLook(harbor, secondBody);
            visualDoSegundo.VestirParceiroLocal();
            secondBody.EnableDirectionalBlendTree();
            secondArsenal = new HarborArsenal(harbor, secondBody.Root, blockoutShader, jobs);
            secondArsenal.Select(arsenal.Slot);
            secondYaw = yaw;
            secondPitch = Mathf.Clamp(pitch, -25f, 55f);
            saltoP2 = default;
            cameraAPeP2 = default;
            velocidadeP2 = Vector3.zero;
            focoP2 = 0f;
            secondFall = 0f;
            oclusaoParceiroP1 = oclusaoParceiroP2 = default;
            travessiaP2 = default;
            secondHealth = 100;
            miraAlternadaP2 = false;

            secondCamera = new GameObject("Câmera do jogador 2").AddComponent<Camera>();
            secondCamera.transform.SetParent(transform, false);
            secondCamera.CopyFrom(followCamera);
            singleCameraMask = followCamera.cullingMask;
            followCamera.cullingMask = (singleCameraMask | (1 << HarborWeather.CamadaChuvaP1)) & ~(1 << HarborWeather.CamadaChuvaP2);
            secondCamera.cullingMask = (singleCameraMask | (1 << HarborWeather.CamadaChuvaP2)) & ~(1 << HarborWeather.CamadaChuvaP1);
            menu.VincularVistaSecundaria(secondCamera);
            secondCamera.depth = followCamera.depth + 1f;
            secondCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            HarborAtmosphereFeature.SplitScreenCamera = secondCamera;
            singleViewport = followCamera.rect;
            AplicarVistaDaDupla();
            PositionSecondCamera(false, true);
        }

        private Gamepad reservadoP1, candidatoP2, controleQuePediuEscolha;
        private int quadroDoPedidoDeEscolha = -1;
        private bool conviteComTeclado;
        private float conviteLocalAte;
        private CostaControlesHud.DecisaoDeControle entradaDeDupla;
        private bool P1VinculadoLocal => secondPlayer != null || filtroDoConvite;
        private bool VinculoLocalUsaTeclado => filtroDoConvite ? conviteComTeclado : duplaP1Teclado;
        private Gamepad ControleVinculadoLocal => filtroDoConvite ? reservadoP1 : primeiroPad;

        private bool DuplaDeDesktop => !Application.isMobilePlatform && CostaHudLayout.Atual == CostaHudLayout.Plataforma.Padrao;
        private bool TecladoPodeSerP1 => DuplaDeDesktop && Keyboard.current != null && Mouse.current != null &&
            CostaUi.Entrada == CostaUi.Origem.TecladoMouse;

        private Gamepad ControleAtualDoP1()
        {
            if (CostaUi.Entrada != CostaUi.Origem.Controle) return null;
            if (move?.activeControl?.device is Gamepad mover && CostaUi.PadValido(mover)) return mover;
            if (look?.activeControl?.device is Gamepad mirar && CostaUi.PadValido(mirar)) return mirar;
            return CostaUi.PadValido(promptGamepad) ? promptGamepad : null;
        }
        private GUIStyle dicaConviteLocal;

        private bool AceitaConviteLocal => !MissaoCriada23Ativa && !CorridaCriada23Ativa && !boliche22.Ativo && !ceu22.Ativo && !tutorialDaBalsaAtivo && secondPlayer == null && worldReady && session != null && enteredRun &&
            !inMenu && overlay == FieldOverlay.None && CampanhaPrincipalPausada &&
            !session.Online && !session.Hosting && !session.Connecting && !session.EmRetomada &&
            !pausedForFocus && !aplicativoSuspenso && !trocandoSlot && Application.isFocused &&
            !worldLoading && !deathScreen.BlocksGameplay && !vehicleMotion.Active && car == null && grounded &&
            !EstouNaLancha && !Mergulhando && RebocadoGuinchoRealSolo == null && football == null && !photoActive &&
            wantedLevel == 0 && !pursuit && encounter?.Active != true && !jobs.InProgress && soloLootSite < 0 &&
            !AberturaAtiva && !UsandoPlanoSolo && !CampaignShowcaseActive && cinematics?.Active != true &&
            !EmCenaDoCais && minigames?.BlocksWorld != true &&
            state is not (RunState.Delivered or RunState.Caught);

        private bool EvitarQueConviteRoubeP1(Gamepad pad)
        {
            if (!AceitaConviteLocal) return false;
            if (candidatoP2 != null) return candidatoP2 == pad;
            if (TecladoPodeSerP1) return true;
            if (CostaUi.PadValido(reservadoP1)) return reservadoP1 != pad;
            return CostaUi.PadValido(promptGamepad) && promptGamepad != pad;
        }

        private static bool ChamouSegundoJogador(Gamepad pad) =>
            pad.buttonSouth.wasPressedThisFrame || pad.buttonNorth.wasPressedThisFrame ||
            pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame ||
            pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame ||
            pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame ||
            pad.leftStickButton.wasPressedThisFrame || pad.rightStickButton.wasPressedThisFrame ||
            pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
            pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame ||
            pad.leftTrigger.wasPressedThisFrame || pad.rightTrigger.wasPressedThisFrame;

        private void FecharConviteLocal(bool aplicarSolo = true)
        {
            reservadoP1 = candidatoP2 = controleQuePediuEscolha = null;
            quadroDoPedidoDeEscolha = -1;
            conviteComTeclado = false;
            conviteLocalAte = 0f;
            entradaDeDupla = default;
            if (!filtroDoConvite) return;
            filtroDoConvite = false;
            if (!aplicarSolo || controls == null) return;
            controls.devices = null;
            tecladoLocalP1 = null;
            mouseLocalP1 = null;
        }

        private bool TentarConviteLocal()
        {
            if (!AceitaConviteLocal)
            {
                FecharConviteLocal();
                return false;
            }
            if (candidatoP2 != null && (!CostaUi.PadValido(candidatoP2) ||
                (!conviteComTeclado && !CostaUi.PadValido(reservadoP1)) ||
                (conviteComTeclado && (Keyboard.current == null || Mouse.current == null)) ||
                Time.unscaledTime >= conviteLocalAte))
            {
                FecharConviteLocal();
                return true;
            }
            if (candidatoP2 == null)
            {
                bool comTeclado = TecladoPodeSerP1;
                if (comTeclado)
                    reservadoP1 = null;
                else if (!CostaUi.PadValido(reservadoP1))
                {
                    reservadoP1 = move.activeControl?.device as Gamepad ?? look.activeControl?.device as Gamepad ?? promptGamepad;
                    if (!CostaUi.PadValido(reservadoP1))
                    {
                        reservadoP1 = null;
                        foreach (Gamepad pad in Gamepad.all)
                            if (CostaUi.PadValido(pad)) { reservadoP1 = pad; break; }
                    }
                }
                foreach (Gamepad pad in Gamepad.all)
                {
                    bool analogico = comTeclado && pad == controleQuePediuEscolha &&
                        quadroDoPedidoDeEscolha == Time.frameCount;
                    if (!CostaUi.PadValido(pad) || pad == reservadoP1 || (!analogico && !ChamouSegundoJogador(pad)))
                        continue;
                    candidatoP2 = pad;
                    conviteComTeclado = comTeclado;
                    conviteLocalAte = Time.unscaledTime + 12f;
                    entradaDeDupla = default;
                    FiltrarDispositivosDoP1(reservadoP1, comTeclado);
                    filtroDoConvite = true;
                    // O botão que abriu a indicação não confirma a entrada.
                    ClearFootInput();
                    return true;
                }
                return false;
            }

            int dono = conviteComTeclado ? CostaControlesHud.EntradaDeDupla.Teclado : reservadoP1.deviceId;
            var ativos = CostaControlesHud.BotoesConvite.Nenhum;
            var novos = CostaControlesHud.BotoesConvite.Nenhum;
            LerBotao(candidatoP2.buttonSouth, CostaControlesHud.BotoesConvite.Entrar);
            LerBotao(candidatoP2.buttonWest, CostaControlesHud.BotoesConvite.Assumir);
            LerBotao(candidatoP2.buttonEast, CostaControlesHud.BotoesConvite.Cancelar);
            switch (entradaDeDupla.Ler(dono, candidatoP2.deviceId, ativos, novos))
            {
                case CostaControlesHud.EscolhaConvite.Cancelar:
                    FecharConviteLocal();
                    return true;
                case CostaControlesHud.EscolhaConvite.UsarNoP1:
                    var escolhido = candidatoP2;
                    FecharConviteLocal();
                    SelecionarControleParaDicas(escolhido);
                    ClearFootInput();
                    return true;
                case CostaControlesHud.EscolhaConvite.EntrarComoP2:
                    break;
                default:
                    return false;
            }

            void LerBotao(UnityEngine.InputSystem.Controls.ButtonControl botao, CostaControlesHud.BotoesConvite opcao)
            {
                if (botao.isPressed) ativos |= opcao;
                if (botao.wasPressedThisFrame) novos |= opcao;
            }
            if (!TentarSpawnLocalP2(out Vector3 spawn))
            {
                ShowWorldNotice(L("Find room on the street for player 2.", "Procure espaço na rua para o jogador 2."));
                return true;
            }
            primeiroPad = reservadoP1;
            secondPad = candidatoP2;
            duplaP1Teclado = conviteComTeclado;
            FecharConviteLocal(aplicarSolo: false);
            IniciarDupla(spawn);
            ClearFootInput();
            return true;
        }

        private bool TentarSpawnLocalP2(out Vector3 spawn)
        {
            var origem = player.transform.position;
            for (int i = 0; i < 4; i++)
            {
                Vector3 dir = i == 0 ? playerModel.right : i == 1 ? -playerModel.right :
                    i == 2 ? -playerModel.forward : playerModel.forward;
                Vector3 perto = origem + dir * 1.55f;
                if (!Physics.Raycast(perto + Vector3.up * .8f, Vector3.down, out RaycastHit piso,
                        1.55f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .78f ||
                    piso.collider == null || piso.collider == player || piso.collider.attachedRigidbody != null)
                    continue;
                Vector3 p = piso.point + Vector3.up * .045f;
                float raio = Mathf.Clamp(player.radius, .26f, .40f);
                if (!Physics.CheckCapsule(p + Vector3.up * (raio + .04f),
                        p + Vector3.up * (CostaEscalaHumana.Altura - raio - .04f), raio,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !Physics.Linecast(origem + Vector3.up, p + Vector3.up,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    spawn = p;
                    return true;
                }
            }
            spawn = default;
            return false;
        }

        private void DesenharConviteLocal()
        {
            if (!AceitaConviteLocal || !CostaUi.PadValido(candidatoP2) || Time.unscaledTime >= conviteLocalAte)
                return;
            dicaConviteLocal ??= new GUIStyle(GUI.skin.box)
                { alignment = TextAnchor.MiddleCenter, fontSize = 16, wordWrap = true };
            Rect segura = Screen.safeArea;
            float largura = Mathf.Min(conviteComTeclado ? 520f : 460f, segura.width);
            float altura = conviteComTeclado || largura < 370f ? 56f : 32f;
            string texto = conviteComTeclado
                ? L("Who’s using this controller?\nX Use for P1    •    A Join as P2    •    B Cancel",
                    "Quem vai usar este controle?\nX Usar no P1    •    A Entrar como P2    •    B Cancelar")
                : L("Player 2: press A to join · B to cancel", "Jogador 2: aperte A para entrar · B para cancelar");
            GUI.Box(new Rect(segura.center.x - largura / 2f, Screen.height - segura.yMax + 12f, largura, altura),
                texto, dicaConviteLocal);
        }

        private void AplicarVistaDaDupla()
        {
            Aplicar(followCamera, false);
            Aplicar(secondCamera, true);
            static void Aplicar(Camera camera, bool segundo)
            {
                if (camera == null) return;
                var v = CostaFaixasHud.VistaDupla(segundo, HarborMenu.DuplaLadoALado);
                Rect viewport = new Rect(v.X, v.Y, v.W, v.H);
                if (camera.rect != viewport) camera.rect = viewport;
            }
        }

        private void StopSplitScreen()
        {
            if (secondPlayer == null)
                return;

            EncerrarRouboLojaP2();
            ReiniciarProfissoesP2(liberar: true);
            FecharDeposito(restaurar: true, apurar: true);
            RestaurarRelogioLocal();
            if (followCamera != null)
            {
                followCamera.rect = singleViewport;
                followCamera.cullingMask = singleCameraMask;
            }
            if (controls != null)
                controls.devices = null;
            secondArsenal.Dispose();
            secondBody.Release();
            Destroy(secondPlayer.gameObject);
            if (ReferenceEquals(HarborAtmosphereFeature.SplitScreenCamera, secondCamera))
                HarborAtmosphereFeature.SplitScreenCamera = null;
            if (secondCamera != null)
            {
                secondCamera.enabled = false;
                Destroy(secondCamera.gameObject);
            }
            secondPlayer = null;
            secondBody = null;
            secondArsenal = null;
            secondCamera = null;
            menu?.VincularVistaSecundaria(null);
            miraAlternadaP2 = false;
            primeiroPad = secondPad = null;
            tecladoLocalP1 = null;
            mouseLocalP1 = null;
            duplaP1Teclado = false;
            CostaUi.ApenasTecladoNoMenuLocal = false;
            CostaUi.PreferredPad = null;
        }

        private void LimitarControlesLocais()
        {
            CostaUi.PreferredPad = primeiroPad;
            CostaUi.ApenasTecladoNoMenuLocal = duplaP1Teclado;
            FiltrarDispositivosDoP1(primeiroPad, duplaP1Teclado);
        }

        private void FiltrarDispositivosDoP1(Gamepad controle, bool soTeclado)
        {
            var devices = new List<InputDevice>(4);
            if (!soTeclado && CostaUi.PadValido(controle)) devices.Add(controle);
            if (soTeclado || !DuplaDeDesktop)
            {
                if (!DispositivoDeMesaValido(tecladoLocalP1)) tecladoLocalP1 = Keyboard.current;
                if (!DispositivoDeMesaValido(mouseLocalP1)) mouseLocalP1 = Mouse.current;
                if (DispositivoDeMesaValido(tecladoLocalP1)) devices.Add(tecladoLocalP1);
                if (DispositivoDeMesaValido(mouseLocalP1)) devices.Add(mouseLocalP1);
            }
            if (!soTeclado && !DuplaDeDesktop && Touchscreen.current != null) devices.Add(Touchscreen.current);
            controls.devices = new ReadOnlyArray<InputDevice>(devices.ToArray());
        }

        private static bool DispositivoDeMesaValido(InputDevice device) =>
            device != null && device.added && device.enabled;

        private Keyboard TecladoDeJogoP1 => P1VinculadoLocal && DuplaDeDesktop
            ? VinculoLocalUsaTeclado && DispositivoDeMesaValido(tecladoLocalP1) ? tecladoLocalP1 : null
            : Keyboard.current;

        private bool ApertouAtalhoFixoP1(Key tecla) =>
            TecladoDeJogoP1?[tecla].wasPressedThisFrame == true && bindings.AtalhoFixoDisponivel(tecla);

        private bool DispositivosTecladoP1Prontos => (DispositivoDeMesaValido(tecladoLocalP1) ||
            DispositivoDeMesaValido(Keyboard.current)) && (DispositivoDeMesaValido(mouseLocalP1) ||
            DispositivoDeMesaValido(Mouse.current));

        private void RestaurarRelogioLocal()
        {
            if (!esperandoControles)
                return;
            esperandoControles = false;
            if (!inMenu && overlay == FieldOverlay.None && !aplicativoSuspenso)
            {
                if (pausedForFocus)
                    escalaAntesDaSuspensao = escalaAntesDosControles > 0f ? escalaAntesDosControles : escalaAntesDaSuspensao;
                else
                    Time.timeScale = escalaAntesDosControles;
            }
        }

        private bool ControleEmRepouso(Gamepad pad)
        {
            if (!CostaUi.PadValido(pad)) return false;
            bool botoes = pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed ||
                pad.buttonNorth.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed ||
                pad.leftStickButton.isPressed || pad.rightStickButton.isPressed ||
                pad.startButton.isPressed || pad.selectButton.isPressed || pad.dpad.ReadValue().sqrMagnitude > .01f;
            return CostaControlesHud.ControleNeutro(botoes, pad.leftTrigger.isPressed || pad.rightTrigger.isPressed,
                MoldarCaminhadaDoControle(pad.leftStick.ReadUnprocessedValue()).sqrMagnitude,
                ShapeGamepadLook(pad.rightStick.ReadUnprocessedValue(), menu.ZonaCamera).sqrMagnitude);
        }

        private bool DuplaEmRepouso() => (duplaP1Teclado || ControleEmRepouso(primeiroPad)) && ControleEmRepouso(secondPad);

        private bool AtualizarControlesLocais()
        {
            if (secondPlayer != null && !splitScreenSuspendedForPhoto) AplicarVistaDaDupla();
            if (secondPlayer == null)
                return false;
            if (session.Online || football != null)
            {
                StopSplitScreen();
                return false;
            }
            bool primeiroPronto = duplaP1Teclado ? DispositivosTecladoP1Prontos : CostaUi.PadValido(primeiroPad);
            if (primeiroPronto && CostaUi.PadValido(secondPad))
            {
                if (esperandoControles)
                {
                    // O mesmo dispositivo pode reaparecer sem precisar de nova
                    // atribuição. Não solte a pausa com a janela em segundo plano.
                    if (!Application.isFocused || aplicativoSuspenso) return true;
                    // A do novo controle e gatilhos mantidos não atravessam para
                    // o mundo no primeiro quadro após reconectar.
                    if (!DuplaEmRepouso())
                    {
                        CostaUi.Update(capturing: true, confirmTouchOnRelease: true, scope: 743);
                        return true;
                    }
                    LimitarControlesLocais();
                    RestaurarRelogioLocal();
                    RestaurarDoFoco();
                    ClearFootInput();
                    miraAlternadaP2 = false;
                    if (!inMenu && overlay == FieldOverlay.None)
                        SetCursor(true);
                    // O A pedido pela tela de reconexão não é um salto do P2.
                    return true;
                }
                // Uma troca pode deixar outro teclado/mouse pronto entre dois frames.
                // Vincule o substituto sem soltar a primeira tecla dele no jogo.
                if (duplaP1Teclado && (!DispositivoDeMesaValido(tecladoLocalP1) || !DispositivoDeMesaValido(mouseLocalP1)))
                {
                    LimitarControlesLocais();
                    ClearFootInput();
                    return true;
                }
                return false;
            }

            if (!esperandoControles)
            {
                esperandoControles = true;
                escalaAntesDosControles = Time.timeScale;
                Time.timeScale = 0f;
                haptics.Stop();
                SetCursor(false);
                LimitarControlesLocais();
            }

            CostaUi.AtualizarReconexaoLocal(ref primeiroPad, ref secondPad, duplaP1Teclado);
            return true;
        }

        private void MostrarReconexaoControles()
        {
            SafeAreaFitter safe = SafeAreaFitter.Current;
            Rect area = safe.Area;
            float w = Mathf.Min(area.width - 24f, 470f * safe.Scale);
            float y = Screen.height - area.center.y - 60f * safe.Scale;
            Rect panel = new(area.center.x - w * .5f, y, w, 120f * safe.Scale);
            Color previous = GUI.color;
            GUI.color = new Color(.035f, .06f, .08f, .96f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = previous;
            reconectarControlesStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };
            reconectarControlesStyle.fontSize = Mathf.RoundToInt(17f * safe.Scale);
            reconectarBotao ??= new GUIStyle(GUI.skin.button);
            reconectarBotao.fontSize = Mathf.RoundToInt(15f * safe.Scale);
            string slot = duplaP1Teclado || CostaUi.PadValido(primeiroPad) ? "2" : "1";
            string instrucao = duplaP1Teclado && !DispositivosTecladoP1Prontos
                ? L("Player 1 · Reconnect your keyboard and mouse", "Jogador 1 · Reconecte o teclado e o mouse")
                : (duplaP1Teclado || CostaUi.PadValido(primeiroPad)) && CostaUi.PadValido(secondPad)
                    ? L("Release controller buttons and sticks to continue", "Solte os botões e os analógicos para continuar")
                : slot == "2" ? L("Player 2 · Connect a controller and press A", "Jogador 2 · Conecte um controle e aperte A")
                : L("Player 1 · Connect a controller and press A", "Jogador 1 · Conecte um controle e aperte A");
            GUI.Label(new Rect(panel.x + 12f, y + 8f * safe.Scale, w - 24f, 51f * safe.Scale),
                instrucao, reconectarControlesStyle);
            if (CostaUi.Button(new Rect(area.center.x - w * .25f, y + 65f * safe.Scale, w * .5f, 36f * safe.Scale),
                    L("End split screen", "Encerrar 2P"), reconectarBotao))
            {
                StopSplitScreen();
                if (!inMenu && overlay == FieldOverlay.None)
                    ShowMenu(pause: true);
            }
        }

        private void UpdateSplitScreen()
        {
            PagarProfissaoP2();
            if (secondPlayer == null)
                return;
            if (inMenu || pausedForFocus || overlay != FieldOverlay.None || deathScreen.BlocksGameplay)
                return;

            float delta = Time.deltaTime;
            if (!(delta > 0f) || state is RunState.Delivered or RunState.Caught) return;
            if (quadroAnteriorP2 != Time.frameCount - 1)
            {
                // O P1 limpa comandos todo quadro ao dirigir: o buffer do P2
                // só expira por interrupção dos próprios comandos.
                saltoP2 = default;
                velocidadeP2 = Vector3.zero;
                cameraAPeP2 = default;
            }
            quadroAnteriorP2 = Time.frameCount;
            if (carroP2 != null)
            {
                DirigirCarroP2(delta);
                return;
            }
            if (CostaTvSettings.AlternarMira && secondPad.leftTrigger.wasPressedThisFrame)
                miraAlternadaP2 = !miraAlternadaP2;
            bool aiming = (CostaTvSettings.AlternarMira ? miraAlternadaP2 : secondPad.leftTrigger.isPressed)
                && secondArsenal.HasFirearm && !secondArsenal.Reloading;
            Vector2 lookInput = Vector2.Scale(ShapeGamepadLook(secondPad.rightStick.ReadUnprocessedValue(), menu.ZonaCamera), menu.GanhoCamera);
            Vector2 giro = new(lookInput.x * 150f * delta, lookInput.y * 108f * delta);
            if (aiming)
                giro = AplicarAssistenciaMira(giro, secondCamera.transform);
            secondYaw += giro.x;
            secondPitch = Mathf.Clamp(secondPitch - giro.y, -25f, 55f);
            Quaternion heading = Quaternion.Euler(0f, secondYaw, 0f);
            Vector2 moveInput = MoldarCaminhadaDoControle(secondPad.leftStick.ReadUnprocessedValue());
            Vector3 alvo = heading * new Vector3(moveInput.x, 0f, moveInput.y) * 5.2f;
            bool solo = secondPlayer.isGrounded;
            bool saltar = saltoP2.Consumir(Time.unscaledTime, secondPad.buttonSouth.wasPressedThisFrame, solo);
            if (saltar)
            {
                secondFall = 6f;
                solo = false;
            }
            else if (solo)
                secondFall = -1f;
            bool freio = alvo.sqrMagnitude < velocidadeP2.sqrMagnitude || Vector3.Dot(alvo, velocidadeP2) < 0f;
            float aceleracao = GroundAcceleration(solo, freio, aiming, false, Mathf.Clamp01(velocidadeP2.magnitude / 5.2f));
            var passo = CostaLocomocao.Integrar(velocidadeP2.x, velocidadeP2.z, alvo.x, alvo.z,
                5.2f, aceleracao, delta, solo, freio, aiming);
            float vertical = solo ? secondFall * delta : CostaLocomocao.Queda(ref secondFall, 17f, delta);
            float degrau = solo ? .25f : 0f;
            if (Mathf.Abs(secondPlayer.stepOffset - degrau) > .001f)
                secondPlayer.stepOffset = degrau;
            Vector3 anterior = secondPlayer.transform.position;
            CollisionFlags contacts = AvancarCapsula(secondPlayer, new Vector3(passo.X, vertical, passo.Z), degrau);
            if ((contacts & CollisionFlags.Above) != 0 && secondFall > 0f) secondFall = 0f;
            float verticalVisual = secondFall;
            if ((contacts & CollisionFlags.Below) != 0 && secondFall < -13f)
            {
                secondHealth = Mathf.Max(0, secondHealth - Mathf.RoundToInt((-secondFall - 12f) * 5f));
                secondFall = -1f;
            }
            bool reapareceu = secondHealth == 0 || secondPlayer.transform.position.y < -15f;
            if (reapareceu)
            {
                travessiaP2 = default;
                saltoP2 = default;
                ReiniciarProfissoesP2();
                secondPlayer.enabled = false;
                secondPlayer.transform.position = HarborBlockout.Spawn;
                anterior = secondPlayer.transform.position;
                secondBody.ClearFootContacts();
                secondPlayer.enabled = true;
                secondHealth = 100;
                secondFall = 0f;
            }

            secondBody.Root.localPosition = Vector3.zero;
            secondBody.Root.rotation = heading;
            // O stick pode apontar contra uma parede. Só avance pela distância
            // realmente percorrida, como no P1, sem alterar o movimento físico.
            Vector3 deslocamento = secondPlayer.transform.position - anterior;
            deslocamento.y = 0f;
            float metros = deslocamento.magnitude;
            Vector3 velocidadeReal = delta > .0001f ? deslocamento / delta : Vector3.zero;
            float rapidez = velocidadeReal.magnitude;
            bool livre = (contacts & CollisionFlags.Sides) == 0 &&
                CostaLocomocao.Livre(passo.X, passo.Z, deslocamento.x, deslocamento.z);
            velocidadeP2 = reapareceu ? Vector3.zero : livre ? new Vector3(passo.Vx, 0f, passo.Vz)
                : Vector3.ClampMagnitude(velocidadeReal, 5.2f);
            bool apoiado = !reapareceu && (contacts & CollisionFlags.Below) != 0 && verticalVisual <= 0f;
            bool decolou = false;
            float compressao = 0f;
            float salto = reapareceu ? -1f : travessiaP2.Avancar(apoiado, verticalVisual, delta, out decolou, out compressao);
            bool correr = salto < 0f && secondBody.PassoDeCorrida(rapidez, rapidez > 4.15f);
            if (salto >= 0f)
            {
                if (decolou) secondBody.ClearFootContacts();
                secondBody.PoseSalto(salto, rapidez);
                secondBody.BodyMotion(velocidadeReal, Vector3.zero, apoiado, false, compressao, 0f);
            }
            else
            {
                secondBody.PassoRemoto(rapidez > .15f, correr, false, metros, rapidez, 1f, reapareceu);
                secondBody.DirectionalGait(velocidadeReal, 5.2f, 0f, 0f);
            }
            if (apoiado) secondBody.PlantFeet(secondPlayer);
            if (compressao > 0f)
                secondBody.BraceLanding(compressao, !secondArsenal.HasFirearm && !secondArsenal.KnifeEquipped);
            PositionSecondCamera(aiming, reapareceu);
            bool acaoLojaP2 = secondPad.buttonWest.wasPressedThisFrame;
            // Depois do Move: o apoio atual exclui salto, queda e reaparecimento.
            // Mira, disparo/golpe e a atividade do banco têm precedência.
            bool disponivelLojaP2 = deposito == null && apoiado && salto < 0f &&
                !aiming && !secondPad.rightTrigger.isPressed && !secondPad.rightTrigger.wasPressedThisFrame;
            bool trabalho = AtualizarProfissaoP2(delta, acaoLojaP2 && disponivelLojaP2,
                apoiado && salto < 0f);
            if (!AtualizarRouboLojaP2(acaoLojaP2 && !trabalho, disponivelLojaP2 && turnoP2?.Ativo != true) &&
                !trabalho && acaoLojaP2)
            {
                if (disponivelLojaP2 && ProfissoesDaDuplaDisponiveis && lojaP2 < 0 &&
                    TentarEntrarCarroP2(secondPlayer.transform.position)) return;
                secondArsenal.Reload();
            }
            if (secondPad.buttonNorth.wasPressedThisFrame)
            {
                int total = HarborArsenal.Knife + 1;
                for (int indice = 1; indice <= total; ++indice)
                {
                    int candidato = (secondArsenal.Slot + indice) % total;
                    if (!secondArsenal.Owned(candidato)) continue;
                    secondArsenal.Select(candidato);
                    break;
                }
            }
            // A seleção do P2 já ocorreu nesta amostra. Só a apresentação muda.
            secondBody.PoseDeAcao(secondArsenal.Slot, aiming, secondPitch, correr, secondArsenal.KnifeSwing);
            if (secondArsenal.Update(secondCamera, secondBody, secondPitch, secondPad.rightTrigger.wasPressedThisFrame,
                secondPad.rightTrigger.isPressed, aiming, false, ResolveSecondHit, effects, -1f, true,
                moving: moveInput.sqrMagnitude > .02f) && secondArsenal.HasFirearm)
                secondBody.BatidaDaAcao(secondArsenal.Slot);
        }

        private void ResolveSecondHit(RaycastHit hit, int damage, bool primary)
        {
            var npc = hit.collider.GetComponentInParent<CostaNpcReactions>();
            if (npc != null && npc.Alive)
            {
                npc.TakeHit(damage, hit.point, hit.normal, secondBody.Root.forward * 5f);
                secondArsenal.ShowHit(!npc.Alive);
                return;
            }
            var surface = harbor.Damage.Resolve(hit.collider);
            bool broken = harbor.Damage.Hit(hit.collider, surface == CostaWorldDamage.Surface.Glass ? int.MaxValue : damage);
            if (primary || broken)
                effects.SurfaceHit(surface, hit.point, hit.normal, broken, secondCamera.transform.position);
        }

        private void PositionSecondCamera(bool aiming, bool corte)
        {
            float dt = Mathf.Min(Time.deltaTime, .1f);
            Quaternion aimRotation = Quaternion.Euler(Mathf.Clamp(secondPitch - (secondArsenal?.RecuoDeCamera ?? 0f), -25f, 55f), secondYaw, 0f);
            Vector3 posicao = secondPlayer.transform.position;
            float nivel = cameraAPeP2.Nivelar(posicao.y, secondPlayer.isGrounded, dt, corte || aiming);
            Vector3 pivot = posicao + Vector3.up * (1.49f + nivel);
            float alvo = aiming ? 1f : 0f;
            focoP2 = corte ? alvo : Mathf.Lerp(focoP2, alvo, 1f - Mathf.Exp(-dt * 16f));
            Vector3 offset = aimRotation * Vector3.Lerp(new Vector3(.41f, .22f, -3.2f), new Vector3(.41f, .10f, -2.05f), focoP2);
            float alcance = offset.magnitude;
            Vector3 direcao = offset / alcance;
            float livre = AlcanceAPe(pivot, direcao, alcance + CameraWallCushion, RaioDaCamera);
            bracoP2 = SmoothCameraBoom(bracoP2, alcance, livre, dt, aiming, corte);
            secondCamera.transform.SetPositionAndRotation(pivot + direcao * bracoP2, aimRotation);
            secondCamera.fieldOfView = Mathf.Lerp(DefaultFov, secondArsenal.AimFov, focoP2);
        }

        private void DrawSplitHud()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Vector3? etapa = ObjetivoCarga21 ?? PontoServico21 ?? PontoDoRacha ?? CheckpointDaTemporada ?? CheckpointDaProva ??
                DestinoChamado ?? sideJobs?.Destination ?? MissionLocation() ??
                (!CampanhaPrincipalPausada && CurrentBag.Count == 0 && cityMap.Waypoint.HasValue ? campaignRunner?.Objective : null);
            var navegacao = CostaRadar.Destinos(DestinoDaAbertura ?? ObjetivoCarga21 ?? PontoServico21 ??
                PontoDoRacha ?? DestinoChamado, cityMap.Waypoint, etapa);
            var alvo1 = DestinoDeposito(0);
            var rota1 = alvo1.HasValue || deposito != null ? (alvo1, (Vector3?)null, false) : navegacao;
            var rota2 = deposito != null ? (DestinoDeposito(1), (Vector3?)null, false) :
                turnoP2?.Ativo == true || apontamentoP2.HasValue
                    ? CostaRadar.Destinos(turnoP2?.Destino(Time.time), apontamentoP2, null) : navegacao;
            // Só este Repaint: radar, marcador e painel leem o mesmo par de posições.
            Vector3 p1 = player.transform.position, p2 = secondPlayer.transform.position;
            int alturaTela = Screen.height;
            DrawSplitPlayer(false, encounter.Health, encounter.MaximumHealth, arsenal, CurrentCash, rota1, p1, p2, alturaTela);
            DrawSplitPlayer(true, secondHealth, 100, secondArsenal, CurrentCash, rota2, p2, p1, alturaTela);
        }

        private void DrawSplitPlayer(bool segundo, int health, int maximo, HarborArsenal weapon, int cash,
            (Vector3? Principal, Vector3? Secundario, bool Gps) navegacao,
            Vector3 local, Vector3 parceiro, int alturaTela)
        {
            string nome = deposito != null ? L("Stealth", "Furtivo") : weapon.Armed && weapon.Slot >= 0 ? Weapon(weapon.Slot) : L("Unarmed", "Desarmado");
            float rumo = segundo ? CostaMarcadorJogador.Angulo(secondBody.Root.forward, secondYaw) : MapHeading;
            Camera cameraLocal = segundo ? secondCamera : followCamera;
            float olhar = cameraLocal != null ? CostaMarcadorJogador.Angulo(cameraLocal.transform.forward, rumo) : rumo;
            hud.DesenharMetade(segundo, health, maximo, nome, cash, local, parceiro,
                rumo, olhar, segundo ? carroP2 != null : car != null || EstouNaLancha, wantedLevel,
                policeSystem?.Fase ?? FaseProcura.Nenhuma,
                navegacao, menu.HudMode, menu.ReduzirMovimento);
            var vista = cameraLocal == null ? default : cameraLocal.pixelRect;
            if (deposito == null && cameraLocal != null)
                MostrarGuiaDeControles(new Rect(vista.x, alturaTela - vista.yMax, vista.width, vista.height), segundo);
            if (deposito == null)
            {
                var centro = vista.center;
                // A confirmação de cada metade vem do próprio jogador.
                if (!segundo || carroP2 == null)
                    HarborHud.DrawCrosshair(centro.x, alturaTela - centro.y, weapon.RetornoDeAcao(menu.ReduzirMovimento));
                if (menu.HudMode != HarborHud.Mode.Minimal)
                    DesenharMarcadorDoParceiro(cameraLocal, segundo ? playerBody : secondBody, segundo ? "P1" : "P2", vista, alturaTela);
            }
            DesenharUltimoDeposito(segundo ? 1 : 0, vista, local, navegacao.Principal, alturaTela);
            if (deposito == null)
            {
                if (segundo)
                {
                    int loja = carroP2 == null ? CostaRobberies.PertoDoBalcao(local, incluirLegados: true) : -1;
                    if (turnoP2?.Ativo != true && (lojaP2 >= 0 || NaFrenteDoSaque(local, loja) ||
                        Time.unscaledTime < avisoDaLojaP2Ate)) DesenharRouboLojaP2(vista);
                    else DesenharProfissaoP2(vista);
                }
                else DesenharDicaDeSaqueLocal(vista, Carga21Ativa ? StatusCarga21() : Servico21Ativo ? StatusServico21() :
                    sideJobs?.Active == true ? sideJobs.HudStatus : RachaEmCurso ? StatusDoRacha(compacto: true) : DicaRouboDeLojaP1());
            }
        }
        private struct OclusaoDoParceiro
        {
            private Vector3 origem, alvo;
            private float proximaConsulta;
            private bool ocluido;

            internal bool Bloqueado(Vector3 de, Vector3 ate, float agora)
            {
                const float deslocamento = .30f * .30f;
                if (agora >= proximaConsulta || (de - origem).sqrMagnitude >= deslocamento ||
                    (ate - alvo).sqrMagnitude >= deslocamento)
                {
                    origem = de;
                    alvo = ate;
                    proximaConsulta = agora + .075f;
                    ocluido = Physics.Linecast(de, ate, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                }
                return ocluido;
            }
        }

        private OclusaoDoParceiro oclusaoParceiroP1, oclusaoParceiroP2;

        private void DesenharMarcadorDoParceiro(Camera cameraLocal, HarborCharacter parceiro, string rotulo,
            Rect area, int alturaTela)
        {
            if (cameraLocal == null || parceiro == null || parceiro.Root == null ||
                !parceiro.Root.gameObject.activeInHierarchy || parceiro.Head == null)
                return;
            Vector3 topo = parceiro.Head.position + Vector3.up * .36f;
            Vector3 origem = cameraLocal.transform.position;
            float distancia = (topo - origem).sqrMagnitude;
            if (distancia < 2.25f || distancia > 45f * 45f)
                return;
            Vector3 ponto = cameraLocal.WorldToViewportPoint(topo);
            float w = 34f, h = 20f;
            float x = area.xMin + ponto.x * area.width;
            float y = alturaTela - area.yMin - ponto.y * area.height;
            if (!CabeMarcadorDupla(ponto.z, x - area.xMin, (1f - ponto.y) * area.height,
                area.width, area.height, w, h))
                return;
            ref OclusaoDoParceiro oclusao = ref (cameraLocal == secondCamera ? ref oclusaoParceiroP2 : ref oclusaoParceiroP1);
            if (oclusao.Bloqueado(origem, topo, Time.unscaledTime))
                return;
            estiloParceiroDupla ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip,
                fontSize = 12, fontStyle = FontStyle.Bold
            };
            Rect caixa = new(x - w * .5f, y - h * .5f, w, h);
            Color anterior = GUI.color;
            GUI.color = new Color(.035f, .052f, .065f, .94f);
            GUI.DrawTexture(caixa, Texture2D.whiteTexture);
            GUI.color = new Color(.87f, .92f, .95f);
            GUI.DrawTexture(new Rect(caixa.x + 1f, caixa.y + 1f, caixa.width - 2f, 1f), Texture2D.whiteTexture);
            GUI.color = anterior;
            estiloParceiroDupla.normal.textColor = Color.white;
            GUI.Label(caixa, rotulo, estiloParceiroDupla);
        }

        private static bool CabeMarcadorDupla(float profundidade, float x, float y, float largura, float altura,
            float w, float h) =>
            profundidade > 0f && x >= w * .5f + 8f && x <= largura - w * .5f - 8f &&
            y >= h * .5f + 8f && y <= altura - h * .5f - 8f;
    }
}
