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

        private void SetChaosCourse(bool visible)
        {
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

        private void ReadGameplayLook(bool recapturing)
        {
            Vector2 cameraInput = look.ReadValue<Vector2>();
            StickControl stick = look.activeControl as StickControl;
            if (stick == null && cameraInput == Vector2.zero && gamepad)
                stick = promptGamepad?.rightStick ?? Gamepad.current?.rightStick;
            if (stick?.device is Gamepad)
            {
                // Apply the gameplay deadzone once, before the stick's default processor.
                cameraInput = ShapeGamepadLook(stick.ReadUnprocessedValue(), menu.ZonaCamera);
                cameraInput = Vector2.Scale(cameraInput, new Vector2(166f, 126f)) * (Time.deltaTime * menu.GanhoCamera);
                if (gamepad && aimingPose)
                {
                    Transform view = followCamera.transform;
                    float best = 6f;
                    Vector3 desired = Vector3.zero;
                    var npcList = CostaNpcReactions.Active;
                    if (npcList != null)
                    {
                        for (int i = 0; i < npcList.Count; i++)
                        {
                            CostaNpcReactions npc = npcList[i];
                            if (npc == null || !npc.Alive) continue;
                            Vector3 to = npc.transform.position + Vector3.up * 1.1f - view.position;
                            float distance = to.magnitude;
                            if (distance < 0.5f || distance > 45f) continue;
                            to /= distance;
                            float angle = Vector3.Angle(view.forward, to);
                            if (angle < best && !Physics.Linecast(view.position, view.position + to * (distance - .45f),
                                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            {
                                best = angle;
                                desired = to;
                            }
                        }
                    }
                    if (desired != Vector3.zero)
                    {
                        cameraInput *= .85f;
                        Vector3 euler = Quaternion.LookRotation(desired).eulerAngles;
                        float targetPitch = euler.x > 180f ? euler.x - 360f : euler.x;
                        targetPitch = Mathf.Clamp(-targetPitch, -25f, 55f);
                        float pull = (1f - Mathf.Exp(-4f * Time.deltaTime)) * (1f - best / 6f);
                        yaw = Mathf.LerpAngle(yaw, euler.y, pull);
                        pitch = Mathf.Lerp(pitch, targetPitch, pull);
                    }
                }
            }
            else
                cameraInput *= look.activeControl?.device is not Touchscreen &&
                    Cursor.lockState == CursorLockMode.Locked && !recapturing ? .14f * menu.Sensitivity : 0;
            cameraInput += touch.Look * (100f / Mathf.Max(1, Screen.height)) * menu.Sensitivity;
            if (car != null && cameraInput.sqrMagnitude > .015f)
                vehicleLookUntil = Time.unscaledTime + .85f;
            yaw = Mathf.Repeat(yaw + cameraInput.x, 360f);
            pitch = Mathf.Clamp(pitch - cameraInput.y, -25f, 55f);
        }

        private static Vector2 ShapeGamepadLook(Vector2 stick, float inner)
        {
            const float outer = .96f;
            float magnitude = stick.magnitude;
            if (magnitude <= inner)
                return Vector2.zero;
            float range = Mathf.InverseLerp(inner, outer, magnitude);
            float gain = Mathf.SmoothStep(.34f, 1f, range);
            return stick * (range * gain / magnitude);
        }

        private CostaSession.ChaosScore LocalChaosScore()
        {
            foreach (var entry in session.Chaos.scores)
                if (entry.id == session.Local.id)
                    return entry;
            return null;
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
            bool competing = score != null && score.place == 0 && !score.eliminated && state.phase == CostaChaosPhase.Playing;
            int next = competing && state.challenge == CostaChaosChallenge.Race ? score.progress : -1;
            if (next != shownChaosGate)
            {
                shownChaosGate = next;
                if (chaosGates != null)
                    for (int i = 0; i < chaosGates.Length; i++)
                        chaosGates[i].SetActive(i == next);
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
            {
                Vector3 seat = car.Root.TransformPoint(car.GetSeatLocalOffset(0));
                Quaternion attitude = car.Root.rotation * Quaternion.Euler(11, 0, car.RiderLean);
                playerModel.SetPositionAndRotation(seat - attitude * Vector3.up * .94f, attitude);
                playerBody.Ride();
            }

            float dt = Time.deltaTime;
            bool reversing = car.SignedSpeed < -.6f || reverseCameraBlend > .5f && car.SignedSpeed < .1f;
            reverseCameraBlend = Mathf.Lerp(reverseCameraBlend, reversing ? 1 : 0, 1f - Mathf.Exp(-dt * 4.5f));
            if (Time.unscaledTime >= vehicleLookUntil)
            {
                yaw = Mathf.LerpAngle(yaw, car.Root.eulerAngles.y + reverseCameraBlend * 180f, 1f - Mathf.Exp(-dt * 6f));
                pitch = Mathf.Lerp(pitch, Mathf.Lerp(15f, 23f, reverseCameraBlend), 1f - Mathf.Exp(-dt * 4f));
            }
            float loss = lastChaosSpeed - car.Speed;
            if (loss > 3f)
                CameraKick(Mathf.InverseLerp(3f, 16f, loss) * .57f);
            effects.Brake(lastChaosSpeed, car.Speed);
            lastChaosSpeed = car.Speed;
            PositionCamera(false);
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

            string heading = L($"Round {state.round} · ", $"Rodada {state.round} · ") + CostaSession.ChaosChallengeName(state.challenge);
            bool arena = state.challenge == CostaChaosChallenge.Arena;
            string status = state.phase switch
            {
                CostaChaosPhase.Voting => L($"Vote in Multiplayer · {state.voteSeconds}s", $"Vote em Multiplayer · {state.voteSeconds}s"),
                CostaChaosPhase.Waiting => arena || flag ? L("Waiting for two drivers", "Aguardando dois pilotos")
                    : L("Waiting for drivers", "Aguardando pilotos"),
                CostaChaosPhase.Countdown => L($"Start in {state.phaseSeconds}s", $"Largada em {state.phaseSeconds}s"),
                CostaChaosPhase.Playing when flag => $"{CostaChaosCourse.TeamName(0)} {state.teamScores[0]} · {state.phaseSeconds}s · " +
                    $"{state.teamScores[1]} {CostaChaosCourse.TeamName(1)}",
                CostaChaosPhase.Playing when score == null => L("Spectating until next round", "Aguardando a próxima rodada"),
                CostaChaosPhase.Playing when score.eliminated => L("Eliminated · Spectating", "Eliminado · Assistindo"),
                CostaChaosPhase.Playing when arena => L($"{state.remaining} cars in the ring · {state.phaseSeconds}s",
                    $"{state.remaining} carros na arena · {state.phaseSeconds}s"),
                CostaChaosPhase.Playing when score.place > 0 => L($"Finished · #{score.place}", $"Chegada · #{score.place}"),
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
            GUI.Label(new Rect(x, y + 50, width, 24), rule + speed, chaosHeading);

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
                        GUI.Box(new Rect(x, y + count * 24f, width, 23f), $"{place}.  {entry.name}");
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
