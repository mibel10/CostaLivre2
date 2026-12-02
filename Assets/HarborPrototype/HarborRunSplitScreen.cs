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
        private Gamepad secondPad;
        private Rect singleViewport;
        private float secondYaw, secondPitch, secondFall;
        private int secondHealth, secondCash;
        private GUIStyle splitLabel;

        private bool CanSplitScreen => worldReady && session?.Online != true && Gamepad.all.Count >= 2
            && football == null && !photoActive;

        private void ToggleSplitScreen()
        {
            if (secondPlayer != null)
            {
                StopSplitScreen();
                return;
            }
            if (!CanSplitScreen)
                return;

            secondPad = Gamepad.all[1];
            var devices = new List<InputDevice> { Gamepad.all[0] };
            if (Keyboard.current != null) devices.Add(Keyboard.current);
            if (Mouse.current != null) devices.Add(Mouse.current);
            if (Touchscreen.current != null) devices.Add(Touchscreen.current);
            controls.devices = new ReadOnlyArray<InputDevice>(devices.ToArray());

            var runner = new GameObject("Jogador 2") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            runner.transform.SetParent(transform, false);
            Vector3 spawn = player.transform.position + playerModel.right * 1.5f;
            runner.transform.position = Physics.CheckCapsule(spawn + Vector3.up * .37f, spawn + Vector3.up * 1.43f, .36f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? HarborBlockout.Spawn : spawn;
            secondPlayer = runner.AddComponent<CharacterController>();
            secondPlayer.height = player.height;
            secondPlayer.radius = player.radius;
            secondPlayer.center = player.center;
            secondPlayer.stepOffset = player.stepOffset;
            secondBody = harbor.Person("Modelo do jogador 2", runner.transform, runner.transform.position, new Color(.24f, .59f, .53f));
            secondBody.EnableDirectionalBlendTree();
            secondArsenal = new HarborArsenal(harbor, secondBody.Root, blockoutShader, jobs);
            secondArsenal.Select(arsenal.Slot);
            secondYaw = yaw;
            secondPitch = pitch;
            secondFall = 0f;
            secondHealth = 100;
            secondCash = 0;

            secondCamera = new GameObject("Câmera do jogador 2").AddComponent<Camera>();
            secondCamera.transform.SetParent(transform, false);
            secondCamera.CopyFrom(followCamera);
            secondCamera.depth = followCamera.depth + 1f;
            secondCamera.rect = new Rect(0f, 0f, 1f, .5f);
            secondCamera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            singleViewport = followCamera.rect;
            followCamera.rect = new Rect(0f, .5f, 1f, .5f);
            PositionSecondCamera();
        }

        private void StopSplitScreen()
        {
            if (secondPlayer == null)
                return;

            if (followCamera != null)
                followCamera.rect = singleViewport;
            if (controls != null)
                controls.devices = null;
            secondArsenal.Dispose();
            secondBody.Release();
            Destroy(secondPlayer.gameObject);
            if (secondCamera != null)
            {
                secondCamera.enabled = false;
                Destroy(secondCamera.gameObject);
            }
            secondPlayer = null;
            secondCamera = null;
            secondPad = null;
        }

        private void UpdateSplitScreen()
        {
            if (secondPlayer == null)
                return;
            if (!CanSplitScreen || secondPad?.added != true || secondPad != Gamepad.all[1])
            {
                StopSplitScreen();
                return;
            }
            if (inMenu || pausedForFocus || overlay != FieldOverlay.None || deathScreen.BlocksGameplay)
                return;

            float delta = Time.deltaTime;
            Vector2 lookInput = ShapeGamepadLook(secondPad.rightStick.ReadUnprocessedValue());
            secondYaw += lookInput.x * 150f * delta;
            secondPitch = Mathf.Clamp(secondPitch + lookInput.y * 108f * delta, -25f, 55f);
            Quaternion heading = Quaternion.Euler(0f, secondYaw, 0f);
            Vector2 moveInput = Vector2.ClampMagnitude(secondPad.leftStick.ReadValue(), 1f);
            Vector3 velocity = heading * new Vector3(moveInput.x, 0f, moveInput.y) * 5.2f;
            if (secondPlayer.isGrounded)
                secondFall = secondPad.buttonSouth.wasPressedThisFrame ? 6f : -1f;
            secondFall -= 17f * delta;
            velocity.y = secondFall;
            CollisionFlags contacts = secondPlayer.Move(velocity * delta);
            if ((contacts & CollisionFlags.Below) != 0 && secondFall < -13f)
            {
                secondHealth = Mathf.Max(0, secondHealth - Mathf.RoundToInt((-secondFall - 12f) * 5f));
                secondFall = -1f;
            }
            if (secondHealth == 0 || secondPlayer.transform.position.y < -15f)
            {
                secondPlayer.enabled = false;
                secondPlayer.transform.position = HarborBlockout.Spawn;
                secondPlayer.enabled = true;
                secondHealth = 100;
                secondFall = 0f;
            }

            secondBody.Root.localPosition = Vector3.zero;
            secondBody.Root.rotation = heading;
            secondBody.Animate(moveInput.sqrMagnitude > .02f ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Idle);
            bool aiming = secondPad.leftTrigger.isPressed && secondArsenal.HasFirearm;
            secondBody.HoldWeapon(aiming, secondPitch, secondArsenal.HasFirearm);
            PositionSecondCamera();
            if (secondPad.buttonWest.wasPressedThisFrame)
                secondArsenal.Reload();
            if (secondPad.buttonNorth.wasPressedThisFrame)
                secondArsenal.Select(secondArsenal.KnifeEquipped && secondArsenal.Owned(0) ? 0 : HarborArsenal.Knife);
            secondArsenal.Update(secondCamera, secondBody, secondPitch, secondPad.rightTrigger.wasPressedThisFrame,
                secondPad.rightTrigger.isPressed, aiming, false, ResolveSecondHit, effects, -1f, true);
        }

        private void ResolveSecondHit(RaycastHit hit, int damage, bool primary)
        {
            var npc = hit.collider.GetComponentInParent<CostaNpcReactions>();
            if (npc != null && npc.Alive)
            {
                npc.TakeHit(damage, hit.point, hit.normal, secondBody.Root.forward * 5f);
                secondArsenal.ShowHit(!npc.Alive);
                if (!npc.Alive)
                    secondCash += 25;
                return;
            }
            var surface = harbor.Damage.Resolve(hit.collider);
            bool broken = harbor.Damage.Hit(hit.collider, surface == CostaWorldDamage.Surface.Glass ? int.MaxValue : damage);
            if (primary || broken)
                effects.SurfaceHit(surface, hit.point, hit.normal, broken, secondCamera.transform.position);
        }

        private void PositionSecondCamera()
        {
            Quaternion aimRotation = Quaternion.Euler(-secondPitch, secondYaw, 0f);
            Vector3 pivot = secondPlayer.transform.position + Vector3.up * 1.49f;
            Vector3 offset = aimRotation * new Vector3(.41f, .22f, -3.2f);
            if (Physics.SphereCast(pivot, .15f, offset.normalized, out RaycastHit wall, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                offset = offset.normalized * Mathf.Max(.18f, wall.distance - .19f);
            secondCamera.transform.SetPositionAndRotation(pivot + offset, aimRotation);
        }

        private void DrawSplitHud()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            splitLabel ??= new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            DrawSplitPlayer(0f, "P1", encounter.Health, arsenal, CurrentCash);
            DrawSplitPlayer(Screen.height * .5f, "P2", secondHealth, secondArsenal, secondCash);
        }

        private void DrawSplitPlayer(float top, string name, int health, HarborArsenal weapon, int cash)
        {
            string weaponName = weapon.Armed && weapon.Slot >= 0 ? HarborArsenal.WeaponNames[weapon.Slot] : L("Unarmed", "Desarmado");
            GUI.Label(new Rect(16, top + 13, 395, 27), $"{name}   ♥ {health}   {weaponName}   $ {cash:N0}", splitLabel);
            float x = Screen.width * .5f;
            float y = top + Screen.height * .25f;
            GUI.DrawTexture(new Rect(x - 6, y, 12, 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x, y - 6, 1, 12), Texture2D.whiteTexture);
        }
    }
}
