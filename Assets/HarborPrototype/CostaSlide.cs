using UnityEngine;

namespace CostaLivre
{
    internal static class CostaSlide
    {
        internal const float Duration = .72f;
        internal const float Cooldown = 1.20f;
        internal const float Cost = .65f;
        internal const float Height = 1.16f;
        internal const float PacketGrace = .14f;

        internal static float EntrySpeed(float momentum) => momentum * 1.16f;

        internal static float Speed(float entrySpeed, float progress) =>
            Mathf.Lerp(2f, entrySpeed, Mathf.Pow(1f - Mathf.Clamp01(progress), 1.45f));
    }

    public sealed partial class HarborRun
    {
        private float slideRemaining, slideEntrySpeed, slideDustAt;
        private Vector3 slideDirection;
        private bool Sliding => slideRemaining > 0f;
        private float SlideProgress => 1f - slideRemaining / CostaSlide.Duration;

        private void TryStartSlide(bool aiming)
        {
            float speed = groundVelocity.magnitude;
            if (!runningPose || aiming || !grounded || crouching || ParkourActive || rollClock > 0f ||
                rollCooldown > 0f || knockbackTimer > 0f || stamina < CostaSlide.Cost ||
                speed < HarborArsenal.SprintSpeed(arsenal.Slot) * .70f || HarborArsenal.SprintSpeed(arsenal.Slot) <= 0f)
                return;

            if (speed <= 0f) return;
            slideDirection = groundVelocity / speed;
            slideEntrySpeed = CostaSlide.EntrySpeed(speed);
            slideRemaining = CostaSlide.Duration;
            rollCooldown = CostaSlide.Cooldown;
            sprintRecoveryDelay = .75f;
            stamina -= CostaSlide.Cost;
            crouching = true;
            landing = 0f;
            ResizeController(CostaSlide.Height);
            playerBody.ClearFootContacts();
            slideDustAt = Time.unscaledTime;
            CameraKick(.20f);
            haptics.Play(CostaHaptics.Cue.Slide, .67f);
        }

        private void UpdateSlide(float now, float step, bool blocked)
        {
            playerBody.PoseSlide(SlideProgress);
            if (grounded && now >= slideDustAt)
            {
                slideDustAt = now + .075f;
                effects.SlideDust(player.transform.position, slideDirection, 1f - SlideProgress);
            }

            if (blocked || !grounded)
                CancelSlide();
            else
                slideRemaining = Mathf.Max(0f, slideRemaining - step);
        }

        private void CancelSlide()
        {
            if (!Sliding)
                return;
            slideRemaining = 0f;
            haptics.Stop(CostaHaptics.Cue.Slide);
        }
    }
}
