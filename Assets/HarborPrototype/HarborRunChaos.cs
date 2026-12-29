using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private GameObject chaosCourse;
        private GameObject chaosRing;
        private GameObject chaosFlagField;
        private Transform chaosFlag;
        private int displayedFlagOwner = -1;
        private GameObject[] chaosGates;
        private int shownChaosGate = -1;
        private float nextChaosDrive;
        private float lastChaosSpeed;
        private GUIStyle chaosHeading;
        private int geracaoRecorde = -1, rodadaRecorde = -1;
        private int recordeCorridaMs;
        private int pilotoAssistido;
        private bool cameraDoPortao = true;
        private string nomeAssistido;

        private bool AssistirRodada(CostaSession.ChaosView rodada, bool focado)
        {
            int primeiro = int.MaxValue, seguinte = int.MaxValue;
            bool manter = false;
            foreach (var piloto in rodada.scores)
            {
                if (piloto.id == session.Local.id || piloto.eliminated || piloto.place > 0) continue;
                primeiro = Mathf.Min(primeiro, piloto.id);
                if (piloto.id == pilotoAssistido) manter = true;
                if (piloto.id > pilotoAssistido) seguinte = Mathf.Min(seguinte, piloto.id);
            }
            if (primeiro == int.MaxValue) return false;
            if (!manter || focado && Pressed(mapKey, TouchControl.Map))
                pilotoAssistido = seguinte == int.MaxValue ? primeiro : seguinte;
            if (focado && Pressed(jump, TouchControl.Jump))
                cameraDoPortao = !cameraDoPortao;

            foreach (var piloto in rodada.scores)
            {
                if (piloto.id != pilotoAssistido) continue;
                foreach (var avatar in session.Players)
                {
                    if (avatar.id != piloto.id || (uint)avatar.vehicle >= (uint)cars.Length ||
                        !session.CarRelevant(avatar.vehicle)) continue;
                    Transform alvo = cars[avatar.vehicle].Root;
                    Vector3 foco = alvo.position + Vector3.up * .8f;
                    Vector3 olho = alvo.TransformPoint(0, 3.4f, -7.5f);
                    if (cameraDoPortao)
                    {
                        Vector3 baseDaCamera = rodada.challenge == CostaChaosChallenge.Race ?
                            CostaChaosCourse.Checkpoints[piloto.progress % CostaChaosCourse.Checkpoints.Length] :
                            CostaChaosCourse.Origin;
                        olho = baseDaCamera + new Vector3(8f, 9f, -7f);
                    }
                    followCamera.transform.SetPositionAndRotation(olho, Quaternion.LookRotation(foco - olho));
                    followCamera.fieldOfView = cameraDoPortao ?
                        Mathf.Clamp(750f / Vector3.Distance(foco, olho), 22f, 62f) : 62f;
                    nomeAssistido = piloto.name;
                    return true;
                }
            }
            return false;
        }

        private void SetChaosCourse(bool visible)
        {
            if (!visible)
            {
                nomeAssistido = null;
                pilotoAssistido = 0;
            }
            if (visible && chaosCourse == null)
                chaosCourse = CostaChaosCourse.Build(harbor, transform, out chaosGates, out chaosRing, out chaosFlagField, out chaosFlag);
            if (chaosCourse != null && chaosCourse.activeSelf != visible)
                chaosCourse.SetActive(visible);
            bool arena = visible && session?.Chaos?.challenge == CostaChaosChallenge.Arena;
            if (chaosRing != null && chaosRing.activeSelf != arena)
                chaosRing.SetActive(arena);
            bool flag = visible && session?.Chaos?.challenge == CostaChaosChallenge.Flag;
            if (chaosFlagField != null && chaosFlagField.activeSelf != flag)
                chaosFlagField.SetActive(flag);
            if (!flag)
            {
                displayedFlagOwner = -1;
                return;
            }
            var state = session.Chaos;
            if (state == null || chaosFlag == null) return;
            Vector3 position = state.flagPoint + Vector3.up * (state.flagOwner == 0 ? 0 : .95f);
            float blend = displayedFlagOwner != state.flagOwner || (chaosFlag.position - position).sqrMagnitude > 36f
                ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 21f);
            chaosFlag.position = Vector3.Lerp(chaosFlag.position, position, blend);
            displayedFlagOwner = state.flagOwner;
        }

        private Vector2 LerEntradaDaCamera(bool recapturing,bool assistencia)
        {
            Vector2 cameraInput = EntradaFinita(look.ReadValue<Vector2>());
            StickControl stick = look.activeControl as StickControl;
            if (stick == null && cameraInput == Vector2.zero)
                stick = P1VinculadoLocal
                    ? CostaUi.PadValido(ControleVinculadoLocal) ? ControleVinculadoLocal.rightStick : null
                    : gamepad ? promptGamepad?.rightStick ?? Gamepad.current?.rightStick : null;
            if (stick?.device is Gamepad)
            {
                // Apply the gameplay deadzone once, before the stick's default processor.
                cameraInput = ShapeGamepadLook(stick.ReadUnprocessedValue(), menu.ZonaCamera, menu.CurvaCamera);
                cameraInput = Vector2.Scale(cameraInput, menu.GanhoCamera);
                cameraInput = Vector2.Scale(cameraInput, new Vector2(166f, 126f)) * Time.deltaTime;
                if(aimingPose) cameraInput *= menu.SensibilidadeMira;
                if(assistencia&&aimingPose&&touch.Look==Vector2.zero)
                    cameraInput = AplicarAssistenciaMira(cameraInput, followCamera.transform);
            }
            else
            {
                cameraInput *= look.activeControl?.device is not Touchscreen &&
                    Cursor.lockState == CursorLockMode.Locked && !recapturing ? .14f * menu.Sensitivity : 0;
                if(aimingPose) cameraInput *= menu.SensibilidadeMira;
            }
            Vector2 deslize=touch.Look*(100f/Mathf.Max(1,Screen.height));
            Vector2 olharToque=CostaHudLayout.Atual==CostaHudLayout.Plataforma.Android?
                Vector2.Scale(deslize,menu.GanhoCameraToque):deslize*menu.Sensitivity;
            if(aimingPose) olharToque *= menu.SensibilidadeMira;
            if(assistencia&&aimingPose&&olharToque.sqrMagnitude>.0001f)
                olharToque = AplicarAssistenciaMira(olharToque, followCamera.transform);
            Vector2 final = EntradaFinita(cameraInput+olharToque);
            final.y = CostaControlesHud.AplicarInversaoY(final.y, menu.InverterY);
            return final;
        }

        private bool estavaMirandoTrava;
        private float travaMiraRestante;

        private void ReadGameplayLook(bool recapturing)
        {
            if (rodaRadial.Aberta) return;
            Vector2 cameraInput=LerEntradaDaCamera(recapturing,true);
            if (!float.IsFinite(yaw)) yaw=0f;
            if (!float.IsFinite(pitch)) pitch=12f;
            if (!float.IsFinite(olharCabine.x) || !float.IsFinite(olharCabine.y)) olharCabine=Vector2.zero;
            if (aimingPose && !estavaMirandoTrava && gamepad && menu.TravaMiraSolo &&
                !session.Online && !session.Hosting && !session.Connecting)
                travaMiraRestante = 0.18f;
            else if (!aimingPose)
                travaMiraRestante = 0f;
            estavaMirandoTrava = aimingPose;
            if(touch.RecentrarCamera&&car!=null&&!car.Wrecked&&!car.AcrobaciaPendente&&
                !EntradaDeMira()&&!touch.Down(CostaTouch.Control.Fire)&&cameraInput.sqrMagnitude<=.0001f)
            {
                yaw=car.Root.eulerAngles.y;pitch=12f;
                olharCabine=Vector2.zero;olharCabineAte=vehicleLookUntil=0f;
                return;
            }
            if (UsaCameraDaCabine && !EntradaDeMira())
            {
                if (car.SignedSpeed >= -.6f && cameraInput.sqrMagnitude > .0001f)
                {
                    olharCabine.x = Mathf.Clamp(olharCabine.x + cameraInput.x, -75f, 75f);
                    olharCabine.y = Mathf.Clamp(olharCabine.y - cameraInput.y, -35f, 35f);
                    olharCabineAte = Time.unscaledTime + Mathf.Max(2f, CostaTvSettings.RetornoCameraSegundos);
                    lastInputTime = Time.unscaledTime;
                }
                return;
            }
            if (car != null && cameraInput.sqrMagnitude > .0001f)
                vehicleLookUntil = Time.unscaledTime + CostaTvSettings.RetornoCameraSegundos;
            yaw = Mathf.Repeat(yaw + cameraInput.x, 360f);
            pitch = Mathf.Clamp(pitch - cameraInput.y, -25f, 55f);
            if (travaMiraRestante > 0f && aimingPose && !session.Online && !session.Hosting && !session.Connecting && menu.TravaMiraSolo)
            {
                if (cameraInput.sqrMagnitude > 2.25f)
                    travaMiraRestante = 0f;
                else
                {
                    if (BuscarMelhorAlvoTrava(followCamera.transform, out float erroYaw, out float erroPitch))
                    {
                        var (dy, dp) = CostaControleXbox.CalcularTravaSuave(
                            erroYaw, erroPitch, Time.deltaTime, travaMiraRestante, online: false, habilitada: true);
                        yaw = Mathf.Repeat(yaw + dy, 360f);
                        pitch = Mathf.Clamp(pitch - dp, -25f, 55f);
                    }
                    travaMiraRestante = Mathf.Max(0f, travaMiraRestante - Time.deltaTime);
                }
            }
        }

        private static Vector2 EntradaFinita(Vector2 v)
        {
            var segura=CostaControlesHud.EntradaFinita(v.x,v.y);
            return new Vector2(segura.X,segura.Y);
        }

        private static Vector2 ShapeGamepadLook(Vector2 stick, float inner,
            CurvaCameraControle curva = CurvaCameraControle.Precisa)
        {
            var modelado = CostaControleXbox.ModelarCamera(stick.x, stick.y, inner, curva);
            return new Vector2(modelado.X, modelado.Y);
        }

        private CostaSession.ChaosScore LocalChaosScore()
        {
            foreach (var entry in session.Chaos.scores)
                if (entry.id == session.Local.id)
                    return entry;
            return null;
        }

        // Chamado a cada resultado aceito, mesmo com menu aberto ou outro
        // snapshot chegando depois dele no mesmo frame.
        private void RegistrarResultadoDaCorrida(CostaSession.ChaosView state)
        {
            CostaSession.ChaosScore score = null;
            foreach (var entry in state.scores)
                if (entry.id == session.Local.id) { score = entry; break; }
            if (state.phase == CostaChaosPhase.Results && state.challenge == CostaChaosChallenge.Race &&
                score is { tempoMs: > 0 } && (geracaoRecorde != session.GeracaoDaSala || rodadaRecorde != state.round))
            {
                geracaoRecorde = session.GeracaoDaSala;
                rodadaRecorde = state.round;
                string chave = CostaSlots.ChaveProgresso($"CostaChaosRace-v1-{state.modoCorrida}-{(int)state.rule}");
                int anterior = PlayerPrefs.GetInt(chave, 0);
                recordeCorridaMs = anterior > 0 ? Mathf.Min(anterior, score.tempoMs) : score.tempoMs;
                if (recordeCorridaMs != anterior)
                {
                    PlayerPrefs.SetInt(chave, recordeCorridaMs);
                    PlayerPrefs.Save();
                }
            }
        }

        private void UpdateChaosControls()
        {
            if (Pressed(openMenu, TouchControl.Menu))
            {
                session.SendChaosDrive(Vector2.zero, true, false);
                menu.ShowDeploy();
                ShowMenu(pause: true);
                return;
            }
            bool focused = Application.isFocused;
            bool capture = focused && Cursor.lockState != CursorLockMode.Locked && Mouse.current?.leftButton.wasPressedThisFrame == true;
            if (capture)
                SetCursor(true);
            if (focused)
                ReadGameplayLook(capture);

            var state = session.Chaos;
            var score = LocalChaosScore();
            if (state.phase != CostaChaosPhase.Results)
                recordeCorridaMs = 0;
            bool competing = score != null && score.place == 0 && !score.eliminated && state.phase == CostaChaosPhase.Playing;
            int next = competing && state.challenge == CostaChaosChallenge.Race ? score.progress : -1;
            if (next != shownChaosGate)
            {
                shownChaosGate = next;
                if (chaosGates != null)
                    for (int i = 0; i < chaosGates.Length; i++)
                        chaosGates[i].SetActive(i == next);
            }
            nomeAssistido = null;
            if (!competing && state.phase == CostaChaosPhase.Playing && AssistirRodada(state, focused))
            {
                engineThrottle = lastChaosSpeed = 0;
                return;
            }
            if (car == null)
            {
                engineThrottle = lastChaosSpeed = 0;
                PositionCamera(false);
                return;
            }

            Vector2 input = focused && competing ? MovementInput() : Vector2.zero;
            if (focused && competing && !touch.Down(TouchControl.Move) &&
                Gamepad.current != null && move.activeControl?.device is not Keyboard)
                input.y = accelerate.ReadValue<float>() - reverse.ReadValue<float>();
            bool brake = !focused || !competing || Held(jump, TouchControl.Jump);
            bool boost = focused && Held(sprint, TouchControl.Sprint);
            if (competing)
            {
                if (focused) RegistrarFreioDaLanterna(brake, input.y);
                float now = Time.unscaledTime;
                if (now >= nextChaosDrive)
                {
                    nextChaosDrive = now + .05f;
                    session.SendChaosDrive(input, brake, boost);
                }
                if (focused && state.rule == CostaChaosRule.BouncyCars && Pressed(roll, TouchControl.Roll))
                    session.Request("chaos_hop", state.round);
            }
            engineThrottle = input.y;
            player.transform.position = car.Root.position;
            if (car.IsBike)
                PositionBikeRider(session.Local.seatIndex);

            AcompanharVeiculo(session.Local.seatIndex > 0);
            float loss = lastChaosSpeed - car.Speed;
            if (loss > 3f)
                CameraKick(Mathf.InverseLerp(3f, 16f, loss) * .57f);
            effects.Brake(car, lastChaosSpeed, car.Speed);
            lastChaosSpeed = car.Speed;
            PositionCamera(false);
            if (!car.IsBike && !vehicleMotion.Active)
                MostrarOcupante(session.Local.seatIndex);
        }

        private void DrawChaosRound()
        {
            var state = session.Chaos;
            var score = LocalChaosScore();
            bool flag = state.challenge == CostaChaosChallenge.Flag;
            if (flag && state.phase == CostaChaosPhase.Playing && Event.current.type == EventType.Repaint)
                DrawChaosTeamMarkers(state);
            Rect safe = Screen.safeArea;
            float width = Mathf.Min(440f, safe.width - 16f);
            float x = safe.center.x - width * .5f;
            float y = Screen.height - safe.yMax + 12f;
            chaosHeading ??= new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold };

            string heading = L($"Round {state.round} · ", $"Rodada {state.round} · ") + CostaSession.ChaosChallengeName(state.challenge, state.modoCorrida);
            bool arena = state.challenge == CostaChaosChallenge.Arena;
            string status = state.phase switch
            {
                CostaChaosPhase.Voting => L($"Vote in Multiplayer · {state.voteSeconds}s", $"Vote em Multiplayer · {state.voteSeconds}s"),
                CostaChaosPhase.Waiting when (arena || flag) && state.phaseSeconds > 0 =>
                    L($"Waiting for rival · solo race in {state.phaseSeconds}s", $"Aguardando rival · corrida solo em {state.phaseSeconds}s"),
                CostaChaosPhase.Waiting => arena || flag ? L("Waiting for two drivers", "Aguardando dois pilotos")
                    : L("Waiting for drivers", "Aguardando pilotos"),
                CostaChaosPhase.Countdown => L($"Start in {state.phaseSeconds}s", $"Largada em {state.phaseSeconds}s"),
                CostaChaosPhase.Playing when flag => $"{CostaChaosCourse.TeamName(0)} {state.teamScores[0]} · {state.phaseSeconds}s · " +
                    $"{state.teamScores[1]} {CostaChaosCourse.TeamName(1)}",
                CostaChaosPhase.Playing when score == null => L("Spectating until next round", "Aguardando a próxima rodada"),
                CostaChaosPhase.Playing when score.eliminated => L("Eliminated · Spectating", "Eliminado · Assistindo"),
                CostaChaosPhase.Playing when arena => L($"{state.remaining} cars in the ring · {state.phaseSeconds}s",
                    $"{state.remaining} carros na arena · {state.phaseSeconds}s"),
                CostaChaosPhase.Playing when score.place > 0 && state.modoCorrida == CostaModosDeCorrida.Tempo =>
                    L($"Clocked · {score.tempoMs / 1000f:0.00}s", $"Tempo marcado · {score.tempoMs / 1000f:0.00}s"),
                CostaChaosPhase.Playing when score.place > 0 => L($"Finished · #{score.place}", $"Chegada · #{score.place}"),
                CostaChaosPhase.Playing when state.modoCorrida == CostaModosDeCorrida.Circuito =>
                    L($"Lap {score.volta + 1}/2 · Gate {score.progress + 1}/{CostaChaosCourse.Checkpoints.Length} · {state.phaseSeconds}s",
                      $"Volta {score.volta + 1}/2 · Portão {score.progress + 1}/{CostaChaosCourse.Checkpoints.Length} · {state.phaseSeconds}s"),
                CostaChaosPhase.Playing => $"Checkpoint {score.progress + 1}/{CostaChaosCourse.Checkpoints.Length} · {state.phaseSeconds}s",
                CostaChaosPhase.Results when flag => state.winnerTeam is 0 or 1
                    ? L($"Winner · {CostaChaosCourse.TeamName(state.winnerTeam)}", $"Vencedor · {CostaChaosCourse.TeamName(state.winnerTeam)}")
                    : L("Draw", "Empate"),
                _ => string.IsNullOrEmpty(state.winner) ? L("Time is up", "Tempo esgotado")
                    : L($"Winner · {state.winner}", $"Vencedor · {state.winner}")
            };
            GUI.Box(new Rect(x, y, width, 79), GUIContent.none);
            GUI.Label(new Rect(x, y + 2, width, 27), heading, chaosHeading);
            GUI.Label(new Rect(x, y + 27, width, 24), status, chaosHeading);
            string rule = CostaSession.ChaosRuleName(state.rule);
            if (state.rule == CostaChaosRule.BouncyCars && car != null)
            {
                string key = CostaTouch.Available ? L("Roll", "Rolar") : gamepad ? padBindings.Name(2) : bindings.Name(2);
                rule += L($" · {key} Hop", $" · {key} Quicar");
            }
            string speed = car != null ? $" · {car.Speed * 3.6f:0} km/h" : "";
            string recorde = recordeCorridaMs > 0 && state.phase == CostaChaosPhase.Results
                ? L($" · PB {recordeCorridaMs / 1000f:0.00}s", $" · Recorde {recordeCorridaMs / 1000f:0.00}s") : "";
            GUI.Label(new Rect(x, y + 50, width, 24), rule + speed + recorde, chaosHeading);

            if (nomeAssistido != null && state.phase == CostaChaosPhase.Playing)
            {
                string proximo = CostaUi.DicasDeToque ? L("Map", "Mapa") :
                    CostaUi.DicasDeControle ? padBindings.Name(10) : bindings.NameByKey("Map");
                string camera = CostaUi.DicasDeToque ? (car == null ? L("Jump", "Pular") : L("Brake", "Frear")) :
                    CostaUi.DicasDeControle ? padBindings.Name(1) : bindings.NameByKey("Jump");
                GUI.Box(new Rect(x, y + 84, width, 48), L($"Watching {nomeAssistido} · Join next round automatically\n{proximo}  Driver     {camera}  Camera",
                    $"Assistindo {nomeAssistido} · Entrada automática na próxima rodada\n{proximo}  Piloto     {camera}  Câmera"));
                return;
            }
            if (flag && state.phase == CostaChaosPhase.Results)
                GUI.Box(new Rect(x, y + 85f, width, 24f), $"{CostaChaosCourse.TeamName(0)} {state.teamScores[0]} · " +
                    $"{state.teamScores[1]} {CostaChaosCourse.TeamName(1)}");
            else if (state.phase == CostaChaosPhase.Results)
                DrawChaosPlacements(state, x, y + 85f, width);
            else if (flag && state.phase == CostaChaosPhase.Playing && score != null)
            {
                bool carrying = state.flagOwner == session.Local.id;
                string team = CostaChaosCourse.TeamName(score.team);
                string objective = carrying ? L("Return to your base", "Leve a bandeira à sua base")
                    : state.flagOwner == 0 ? L("Pick up the flag", "Pegue a bandeira") : L("Track the flag", "Siga a bandeira");
                GUI.Box(new Rect(x, y + 85f, width, 24f), $"{team} · {objective}");
                DrawChaosWaypoint(carrying ? CostaChaosCourse.FlagBase(score.team) : state.flagPoint, safe);
            }
            else if (flag && state.phase == CostaChaosPhase.Playing)
                GUI.Box(new Rect(x, y + 85f, width, 24f), L("Spectating until next round", "Assistindo até a próxima rodada"));
            else if (!arena && !flag && state.phase == CostaChaosPhase.Playing && score != null && score.place == 0 &&
                score.progress < CostaChaosCourse.Checkpoints.Length)
                DrawChaosWaypoint(CostaChaosCourse.Checkpoints[score.progress], safe);
        }

        private void DrawChaosTeamMarkers(CostaSession.ChaosView view)
        {
            Color previous = GUI.color;
            foreach (CostaSession.Avatar avatar in session.Players)
            {
                if (avatar.id == session.Local.id || avatar.vehicle < 0 || !session.CarRelevant(avatar.vehicle))
                    continue;
                foreach (var entry in view.scores)
                {
                    if (entry.id != avatar.id)
                        continue;
                    if (avatar.vehicle < 0 || avatar.vehicle >= cars.Length || cars[avatar.vehicle] == null) continue;
                    Vector3 point = followCamera.WorldToScreenPoint(cars[avatar.vehicle].Root.position + Vector3.up * 2.25f);
                    if (point.z > 0 && point.x > 0 && point.x < Screen.width && point.y > 0 && point.y < Screen.height)
                    {
                        GUI.color = CostaChaosCourse.TeamColor(entry.team);
                        GUI.DrawTexture(new Rect(point.x - 8f, Screen.height - point.y - 3f, 16f, 6f), Texture2D.whiteTexture);
                    }
                    break;
                }
            }
            GUI.color = previous;
        }

        private static void DrawChaosPlacements(CostaSession.ChaosView state, float x, float y, float width)
        {
            const int maxRows = 5;
            int count = 0;
            for (int place = 1; place <= CostaSession.MaxPlayers && count < maxRows; place++)
                foreach (var entry in state.scores)
                    if (entry.place == place)
                    {
                        string tempo = entry.tempoMs > 0 ? $" · {entry.tempoMs / 1000f:0.00}s" : "";
                        GUI.Box(new Rect(x, y + count * 24f, width, 23f), $"{place}.  {entry.name}{tempo}");
                        count++;
                        break;
                    }
        }

        private void DrawChaosWaypoint(Vector3 target, Rect safe)
        {
            Vector3 point = followCamera.WorldToViewportPoint(target + Vector3.up * 2.2f);
            if (point.z < 0)
            {
                point.x = 1f - point.x;
                point.y = .14f;
            }
            float x = Mathf.Clamp(point.x * Screen.width, safe.xMin + 19f, safe.xMax - 19f);
            float y = Mathf.Clamp((1f - point.y) * Screen.height, Screen.height - safe.yMax + 95f, Screen.height - safe.yMin - 24f);
            GUI.Box(new Rect(x - 14f, y - 14f, 28f, 28f), "◆");
        }
    }
}
