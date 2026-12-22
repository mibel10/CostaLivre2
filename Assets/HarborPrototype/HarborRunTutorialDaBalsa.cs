using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;
using FaseBalsa = CostaLivre.CostaTutorialDaBalsa.Fase;
using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaTutorialDaBalsa treinoDaBalsa;
        private bool tutorialDaBalsaAtivo, tutorialDaBalsaAvulso;
        private CostaVehicle carroDaBalsa;
        private HarborCharacter dudaDaBalsa;
        private Vector3 voltaDaBalsa, peInicialDaBalsa;
        private float voltaBalsaYaw, voltaBalsaPitch, avisoDoTreinoAte;
        private static string ChaveTutorialDaBalsa => CostaSlots.ChaveProgresso("CostaUltimaBalsa.intro.v1");
        private static readonly Vector3 EncontroDaBalsa = new(CostaTutorialDaBalsa.DudaX, .1f, CostaTutorialDaBalsa.DudaZ);
        private static readonly Vector3 VagaDaBalsa = new(-38f, 0, CostaTutorialDaBalsa.RuaZ);
        private const float RumoDaBalsa = 90f;

        private static readonly CostaVozFrete.Recado BalsaProxima = new("balsa_proxima", 4.0f,
            "Duda: Next ferry, then. We can still make it.",
            "Duda: A gente vai na próxima. Ainda dá tempo.");
        private static readonly CostaVozFrete.Recado BalsaNaHora = new("balsa_na_hora", 3.6f,
            "Duda: Just in time. I'll see you at the quay.",
            "Duda: Bem na hora. Te vejo no cais.");
        private static readonly CostaVozFrete.Recado BalsaEmprestado = new("balsa_emprestado", 3.6f,
            "Duda: The loaner is back at the start.",
            "Duda: O emprestado tá de volta no começo.");
        private static readonly CostaVozFrete.Recado BalsaTrajeto = new("balsa_trajeto", 4.2f,
            "Duda: Back to the start of the route. No penalty.",
            "Duda: De volta ao começo do trajeto. Sem penalidade.");
        private static readonly CostaVozFrete.Recado BalsaAtraso = new("balsa_atraso", 3.8f,
            "Duda: We missed this one. The next ferry is fine.",
            "Duda: Essa saiu, mas a próxima serve.");
        private static readonly CostaVozFrete.Recado BalsaCurva = new("balsa_curva", 3.2f,
            "Duda: Don't worry. Turn at the next corner.",
            "Duda: Relaxa, vira na próxima.");

        private void AbrirTutorialDaBalsa() => WithWorld(() =>
        {
            if (!PodeAbrirSlot() || session.Online || session.Hosting || session.Connecting || secondPlayer != null) return;
            FinishCampaignReplay();
            ResetRun();
            enteredRun = true;
            ResumeRun(restored: true);
            if (!IniciarTutorialDaBalsa(avulso: true))
            {
                ReturnToMainMenu();
                menu.AvisarNoInicio(L("Training start is occupied. Try again.", "A saída do treino está ocupada. Tente de novo."));
            }
        });

        private bool IniciarTutorialDaBalsa(bool avulso)
        {
            if (!avulso && PlayerPrefs.GetInt(ChaveTutorialDaBalsa, 0) != 0) return false;
            if (!IsSinglePlayer || session.Hosting || session.Connecting || secondPlayer != null || car != null) return false;
            // Procura um piso e a faixa de rua livres, sem mover tráfego nem garagem.
            Vector3 local = default, inicio = default;
            bool vaga = false;
            for (int k = 0; k < 5; k++)
            {
                Vector3 tentativa = VagaDaBalsa + Vector3.right * (k * 2.5f);
                if (Physics.CheckBox(tentativa + Vector3.up * .85f, new Vector3(.98f, .69f, 2.2f),
                    Quaternion.Euler(0, RumoDaBalsa, 0), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    !TemPisoDeRetomada(tentativa + Vector3.up * .2f, out RaycastHit piso)) continue;
                Vector3 pe = tentativa + new Vector3(-3.5f, .24f, -3.6f);
                if (!TemPisoDeRetomada(pe, out RaycastHit chao) || !TemEspacoDeRetomada(chao.point + Vector3.up * .045f))
                    continue;
                local = new Vector3(tentativa.x, piso.point.y, tentativa.z);
                inicio = chao.point + Vector3.up * .05f;
                vaga = true;
                break;
            }
            if (!vaga) return false;
            voltaDaBalsa = player.transform.position;
            voltaBalsaYaw = yaw;
            voltaBalsaPitch = pitch;
            peInicialDaBalsa = inicio;
            carroDaBalsa = new CostaVehicle(harbor, transform, local, RumoDaBalsa,
                new Color(.23f, .59f, .61f), style: CostaVehicle.Style.Compact);
            dudaDaBalsa = harbor.Person("Duda · Última balsa", transform, EncontroDaBalsa,
                new Color(.33f, .56f, .63f));
            dudaDaBalsa.Root.rotation = Quaternion.Euler(0, 0, 0);
            tutorialDaBalsaAtivo = true;
            tutorialDaBalsaAvulso = avulso;
            treinoDaBalsa = default;
            avisoDoTreinoAte = 0;
            ClearFootInput();
            RecolocarNoTutorial(inicio);
            transitions.Begin(L("Last ferry", "Última balsa"), 2.65f, .05f,
                L("Calado · Duda is waiting on the coast", "Calado · A Duda tá esperando na orla"));
            return true;
        }

        private void RecolocarNoTutorial(Vector3 local)
        {
            player.enabled = false;
            player.transform.position = local;
            grounded = true;
            verticalSpeed = -1.5f;
            airbornePeak = local.y;
            yaw = RumoDaBalsa;
            pitch = 4f;
            player.enabled = true;
            Physics.SyncTransforms();
            ResetFootMotion();
            PositionCamera(false, true);
        }

        private void PularTutorialDaBalsa() => EncerrarTutorialDaBalsa(concluiu: false, seguir: true);

        private void EncerrarTutorialDaBalsa(bool concluiu, bool seguir, bool restaurar = true)
        {
            if (!tutorialDaBalsaAtivo) return;
            bool avulso = tutorialDaBalsaAvulso, tarde = treinoDaBalsa.Atrasado;
            tutorialDaBalsaAtivo = tutorialDaBalsaAvulso = false;
            if (vehicleMotion.Active) vehicleMotion.Clear();
            if (car == carroDaBalsa) car = null;
            if (carroDaBalsa != null) harbor.LiberarVeiculoTemporario(carroDaBalsa);
            carroDaBalsa = null;
            if (dudaDaBalsa != null)
            {
                dudaDaBalsa.Release();
                if (dudaDaBalsa.Root != null) Destroy(dudaDaBalsa.Root.gameObject);
                dudaDaBalsa = null;
            }
            worldBeacon?.Set(null);
            engineThrottle = 0;
            vehicleBraking = false;
            blockedExitUntil = 0f;
            if (restaurar)
            {
                // A câmera salva na pausa pertence ao treino, não à campanha.
                pauseViewStored = false;
                RecolocarNoTutorial(voltaDaBalsa);
                yaw = voltaBalsaYaw;
                pitch = voltaBalsaPitch;
                ClearFootInput();
                ApplyVehiclePresentation();
                PositionCamera(false, true);
            }
            if (!concluiu) vozFrete?.Parar();
            if (!seguir) return;
            if (avulso)
            {
                ReturnToMainMenu();
                menu.AvisarNoInicio(concluiu ? L("Training complete. No save changed.", "Treino concluído. Nenhum save alterado.") :
                    L("Training ended.", "Treino encerrado."));
                return;
            }
            PlayerPrefs.SetInt(ChaveTutorialDaBalsa, 1);
            PlayerPrefs.Save();
            if (inMenu) ResumeRun(restored: true);
            if (concluiu)
            {
                var recadoFinal = tarde ? BalsaProxima : BalsaNaHora;
                VozFrete.Tocar(recadoFinal);
                transitions.Begin(L("Meet Duda at the quay", "Encontre a Duda no cais"), 2.4f, .09f, recadoFinal.Texto);
            }
            MostrarAberturaDaCosta();
        }

        private bool AtualizarTutorialDaBalsa()
        {
            if (!tutorialDaBalsaAtivo) return false;
            if (!IsSinglePlayer || session.Hosting || session.Connecting || secondPlayer != null)
            {
                EncerrarTutorialDaBalsa(concluiu: false, seguir: false);
                return false;
            }
            if (Pressed(openMenu, TouchControl.Menu))
            {
                menu.ShowDeploy();
                ShowMenu(pause: true);
                return true;
            }
            if (Time.deltaTime <= 0 || pausedForFocus || aplicativoSuspenso || !Application.isFocused) return true;
            if (Pressed(mapKey, TouchControl.Map))
            {
                OpenOverlay(FieldOverlay.Map);
                return true;
            }
            if (vehicleMotion.Active)
            {
                if (!vehicleMotion.Sample(playerBody, effects, exibirCorpo: false)) ApplyVehiclePresentation();
                PositionCamera(false);
                return true;
            }

            bool recapturar = Cursor.lockState != CursorLockMode.Locked && Mouse.current?.leftButton.wasPressedThisFrame == true;
            if (recapturar) SetCursor(true);
            ReadGameplayLook(recapturar);
            bool usar = Pressed(interact, TouchControl.Use);
            bool embarque = vehicleKey.WasPressedThisFrame() ||
                usar && (touch.Pressed(TouchControl.Use) || interact.activeControl?.device is Gamepad || CostaUi.DicasDeControle);
            // Se o jogador viu o balão e voltou a acelerar no mesmo quadro,
            // não converter a tentativa de conversa em descida/embarque.
            bool tocouNaConversa = usar && PodeChamarDudaDaBalsa;
            Vector3 antes = player.transform.position;
            bool dirigindo = car == carroDaBalsa;
            bool encontro = false;
            if (dirigindo)
            {
                Vector2 entrada = MovementInput();
                AplicarDirecaoControle(ref entrada);
                engineThrottle = entrada.y;
                vehicleBraking = Held(jump, TouchControl.Jump);
                RegistrarFreioDaLanterna(vehicleBraking, entrada.y);
                if (entrada.sqrMagnitude > .01f || vehicleBraking || usar || embarque)
                    lastInputTime = Time.unscaledTime;
                float previa = car.Speed;
                car.AjustarAtritoDePiso(effects, Time.unscaledTime, Time.deltaTime);
                if (car.Drive(entrada, vehicleBraking, acrobacias: false)) Physics.SyncTransforms();
                effects.Brake(car, previa, car.Speed);
                effects.Skid(car, car.Slip, car.Speed);
                player.transform.position = car.Root.position;
                if (EmprestadoDaBalsaSemUso())
                {
                    VozFrete.Tocar(BalsaEmprestado);
                    ReporVeiculoDaBalsa(BalsaEmprestado.Texto);
                    return true;
                }
                AcompanharVeiculo(false);
                MostrarOcupante(0);
                encontro = usar && PodeChamarDudaDaBalsa;
                if (!encontro && !tocouNaConversa && embarque)
                {
                    // Validar a parada antes de TryUseVehicle trocar a posição
                    // do jogador e zerar o contexto do carro neste quadro.
                    Vector3 posicao = car.Root.position;
                    treinoDaBalsa.AmostrarEstacionamento(posicao.x, posicao.z, car.Speed);
                    TryUseVehicle();
                }
            }
            else
            {
                engineThrottle = 0f;
                vehicleBraking = false;
                if (EmprestadoDaBalsaSemUso())
                {
                    VozFrete.Tocar(BalsaEmprestado);
                    ReporVeiculoDaBalsa(BalsaEmprestado.Texto);
                    return true;
                }
                if (player.transform.position.y < -.85f)
                    RecolocarNoTutorial(peInicialDaBalsa);
                MovePlayer(false);
                encontro = usar && PodeChamarDudaDaBalsa;
                if (!encontro && !tocouNaConversa && embarque && grounded && !crouching &&
                    CostaJobs.Near(player.transform.position, carroDaBalsa.Root.position, 3.25f))
                    BeginSoloBoarding(carroDaBalsa);
            }
            PositionCamera(false);
            Vector3 p = player.transform.position;
            var etapaAntes = treinoDaBalsa.Etapa;
            int marcoAntes = treinoDaBalsa.Marco;
            bool estavaAtrasado = treinoDaBalsa.Atrasado;
            treinoDaBalsa.Avancar(Mathf.Min(.15f, Time.deltaTime), p.x, p.z,
                (p - antes).magnitude, car?.Speed ?? 0f, car == carroDaBalsa,
                CostaJobs.Near(p, carroDaBalsa.Root.position, 3.25f), encontrou: encontro);
            if (CostaJobs.Near(p, VagaDaBalsa, 165f) == false)
            {
                VozFrete.Tocar(BalsaTrajeto);
                ReporVeiculoDaBalsa(BalsaTrajeto.Texto);
                return true;
            }
            if (treinoDaBalsa.Etapa == FaseBalsa.Concluido)
            {
                EncerrarTutorialDaBalsa(concluiu: true, seguir: true);
                return true;
            }
            if (!estavaAtrasado && treinoDaBalsa.Atrasado)
            {
                VozFrete.Tocar(BalsaAtraso);
                ShowWorldNotice(BalsaAtraso.Texto);
            }
            else if (marcoAntes != treinoDaBalsa.Marco || etapaAntes != treinoDaBalsa.Etapa)
                effects.Play(CostaEffects.Cue.Discovery, .33f);
            else if (treinoDaBalsa.Etapa == FaseBalsa.Dirigir && Time.unscaledTime >= avisoDoTreinoAte &&
                Mathf.Abs(p.z - CostaTutorialDaBalsa.RuaZ) > 12f)
            {
                avisoDoTreinoAte = Time.unscaledTime + 12f;
                VozFrete.Tocar(BalsaCurva);
                ShowWorldNotice(BalsaCurva.Texto);
            }
            dudaDaBalsa?.AnimateDistance(HarborCharacter.Motion.Idle, (p-EncontroDaBalsa).sqrMagnitude);
            worldBeacon?.Set(DestinoDaBalsaTutorial);
            worldBeacon?.Update(Time.unscaledTime);
            return true;
        }

        private bool EmprestadoDaBalsaSemUso() =>
            carroDaBalsa != null && (carroDaBalsa.Wrecked || carroDaBalsa.Root.position.y < -3f);

        private void ReporVeiculoDaBalsa(string aviso)
        {
            if (vehicleMotion.Active) vehicleMotion.Clear();
            if (car == carroDaBalsa) car = null;
            carroDaBalsa.Reset();
            treinoDaBalsa.ReposicaoDoCarro();
            engineThrottle = 0f;
            vehicleBraking = false;
            blockedExitUntil = 0f;
            ClearFootInput();
            RecolocarNoTutorial(peInicialDaBalsa);
            ApplyVehiclePresentation();
            worldBeacon?.Set(DestinoDaBalsaTutorial);
            ShowWorldNotice(aviso);
        }

        private Vector3? DestinoDaBalsaTutorial => !tutorialDaBalsaAtivo ? null : treinoDaBalsa.Etapa switch
        {
            FaseBalsa.Caminhar or FaseBalsa.Entrar => carroDaBalsa.Root.position,
            FaseBalsa.Encontrar => EncontroDaBalsa,
            _ => new Vector3(treinoDaBalsa.ProximoX, .09f, CostaTutorialDaBalsa.RuaZ)
        };

        private bool PodeChamarDudaDaBalsa
        {
            get
            {
                if (!tutorialDaBalsaAtivo || vehicleMotion.Active) return false;
                Vector3 posicao = player.transform.position;
                return treinoDaBalsa.PodeChamar(posicao.x, posicao.z, car?.Speed ?? 0f, car == carroDaBalsa);
            }
        }

        private string ObjetivoTutorialDaBalsa()
        {
            string interagir = NomeDoAtalho(3, "Use", "Usar");
            if (PodeChamarDudaDaBalsa)
                return CostaUi.DicasDeToque ? L("Tap the speech bubble to call Duda", "Toque no balão para chamar a Duda") :
                    L($"{interagir} · Call Duda", $"{interagir} · Chame a Duda");
            string entrar = CostaUi.DicasDeToque || CostaUi.DicasDeControle ? interagir : bindings.NameByKey("Vehicle");
            string mover = CostaUi.DicasDeToque ? L("Joystick", "Joystick") : CostaUi.DicasDeControle ?
                L("Left stick", "Analógico esquerdo") : $"{bindings.Name(6)}/{bindings.Name(8)}/{bindings.Name(7)}/{bindings.Name(9)}";
            bool toque = CostaUi.DicasDeToque;
            bool controle = !toque && CostaUi.DicasDeControle;
            string layoutDoControle = controle ? (promptGamepad ?? Gamepad.current)?.layout : null;
            bool playStation = layoutDoControle != null &&
                (layoutDoControle.Contains("DualShock") || layoutDoControle.Contains("DualSense"));
            string dirigir = toque
                ? CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android
                    ? L("Accelerator pedal + stick", "Pedal de acelerar + analógico")
                    : L("Driving stick", "Analógico de direção")
                : controle
                    ? playStation ? L("R2 + left stick", "R2 + analógico esquerdo")
                        : L("RT + left stick", "RT + analógico esquerdo")
                    : mover;
            string frear = CostaUi.DicasDeToque || CostaUi.DicasDeControle ? NomeDoAtalho(1, "Brake", "Frear") : bindings.Name(1);
            if (car == carroDaBalsa && Time.unscaledTime < blockedExitUntil)
                return L("No room to get out · Move the car a little", "Sem espaço pra sair · Mova um pouco o carro");
            return treinoDaBalsa.Etapa switch
            {
                FaseBalsa.Caminhar => L($"{mover} · Walk to the loaner car", $"{mover} · Vá a pé até o carro emprestado"),
                FaseBalsa.Entrar => L($"{entrar} · Get in the loaner car", $"{entrar} · Entre no carro emprestado"),
                FaseBalsa.Dirigir => L($"{dirigir} · Follow the marker", $"{dirigir} · Siga o marcador"),
                FaseBalsa.Parar => L($"{frear} · Slow down and stop at the marker", $"{frear} · Freie e pare na marca"),
                _ => L($"{mover} · Walk up to Duda", $"{mover} · Chegue perto da Duda")
            };
        }
    }
}
