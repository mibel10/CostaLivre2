using System;

namespace CostaLivre
{
    // One clock for traversal, the Walker clip and multiplayer.
    internal static class CostaRoll
    {
        internal enum LandingKind { Stride, Knee, Roll, Stumble }

        internal static LandingKind Landing(float drop, float verticalSpeed, bool buffered)
        {
            float impact = Math.Max(0f, -verticalSpeed);
            if (buffered && (drop >= 1.35f || drop >= .70f && impact >= 7f))
                return LandingKind.Roll;
            if (drop >= 3.35f || drop >= 1.45f && impact >= 10.5f)
                return LandingKind.Stumble;
            return drop >= .68f ? LandingKind.Knee : LandingKind.Stride;
        }

        internal const float Duration = .44f;
        internal const float Cooldown = 1.25f;
        internal const float PacketGrace = .13f;
        internal const float Cost = .75f;
        internal const float Height = 1f;
        internal const float PeakSpeed = 14.1f;
        internal const float NetworkPeakSpeed = 7.3f; // Teto da rede no protocolo atual.
        internal const float ExitSpeed = 4.1f;
        internal const float BadPoseBegin = .40f;
        internal const float BadPoseEnd = .50f;
        internal const float GroundGrace = .065f;

        // From the authored character poses sampled at each authored roll key.
        // Cosmetic vertical offset only: never move the capsule or network position.
        private static readonly float[] Lift =
        {
            0f, .09f, .13f, .07f, 0f, .06f, .15f, .33f, .42f, .39f, .20f,
            0f, -.15f, -.22f, -.24f, -.15f, -.05f, 0f, .034f, .025f, 0f
        };

        internal const float SoloDuration = .35f;
        internal static float Clock(bool online) => online ? Duration : SoloDuration;
        internal static float Progress(float remaining, bool online = true) => Clamp01(1f - remaining / Clock(online));

        // Curls early, carries the existing authored rotation, releases before standing.
        internal static float Tuck(float phase)
        {
            float t = Clamp01(phase / .24f);
            float release = Clamp01((phase - .65f) / .28f);
            return t * t * (3f - 2f * t) * (1f - release * release * (3f - 2f * release));
        }
        private const float OnlineBrakeAt = .82f;

        internal static float Speed(float progress, bool online = false)
        {
            float t = Clamp01(online ? (progress - OnlineBrakeAt) / (1f - OnlineBrakeAt) : progress);
            float peak = online ? NetworkPeakSpeed : PeakSpeed;
            return peak - (peak - ExitSpeed) * t * t * (3f - 2f * t);
        }

        private static float DistanceAt(float remaining, bool online)
        {
            float phase = Progress(remaining, online);
            float peak = online ? NetworkPeakSpeed : PeakSpeed;
            float brakeStart = online ? OnlineBrakeAt : 0f;
            float brakeLength = 1f - brakeStart;
            float t = Clamp01((phase - brakeStart) / brakeLength);
            return Clock(online) * (peak * phase -
                (peak - ExitSpeed) * brakeLength * t * t * t * (1f - .5f * t));
        }

        internal static float Distance(float remaining, float step, bool online = false) =>
            step > 0f && remaining > 0f ? DistanceAt(remaining - step, online) - DistanceAt(remaining, online) : 0f;

        internal static float RemoteProgress(float progress, float age)
        {
            if (!(progress >= 0f && progress < 1f))
                return -1f;
            float advanced = progress + Math.Max(0f, age) / Duration;
            return advanced < 1f ? advanced : -1f;
        }

        internal static float VisualLift(float progress)
        {
            float key = Clamp01(progress) * (Lift.Length - 1);
            int i = Math.Min((int)key, Lift.Length - 2);
            return Lift[i] + (Lift[i + 1] - Lift[i]) * (key - i);
        }

        internal static bool BlocksFootActions(float remaining, bool sliding) => remaining > 0f || sliding;

        internal static bool AuthorizedWindow(float now, float deadline) => deadline > 0f && now < deadline;

        internal static bool Blocked(bool hitSide, float intended, float along) =>
            hitSide && intended > .003f && along < intended * .51f;

        private static float Clamp01(float t) => Math.Min(1f, Math.Max(0f, t));
    }

    internal struct CostaRemoteRollClock
    {
        private bool active;
        private float progress;
        private float sampledAt;
        private float lastProgressAt;
        private float lastReportedProgress;

        // Room broadcasts also carry unchanged avatars. They are not new motion samples.
        // Retain the leading visual phase across asynchronous delivery of real samples.
        internal void Observe(float reported, float now, bool discontinuity)
        {
            if (!(reported >= 0f && reported < 1f))
            {
                this = default;
                return;
            }
            if (discontinuity || !active)
            {
                active = true;
                progress = lastReportedProgress = reported;
                sampledAt = lastProgressAt = now;
                return;
            }
            if (reported == lastReportedProgress)
                return;
            if (reported < lastReportedProgress && now - lastProgressAt < CostaRoll.Cooldown)
                return;
            float displayed = now - lastProgressAt >= CostaRoll.Cooldown ? -1f : Sample(now);
            // An expired roll stays finished even if one final packet arrives late.
            bool finished = displayed < 0f && now - lastProgressAt < CostaRoll.Cooldown;
            lastReportedProgress = reported;
            lastProgressAt = now;
            if (finished)
                return;
            progress = Math.Max(displayed, reported);
            sampledAt = now;
        }

        internal float Sample(float now) =>
            active ? CostaRoll.RemoteProgress(progress, now - sampledAt) : -1f;
    }

    internal struct CostaDoorRevision
    {
        private bool consumed;
        private int revision;

        internal bool TryBegin(int snapshotRevision, float timeLeft)
        {
            // O relógio de revisão pertence ao ator, não ao quadro; admite a
            // volta do Int32, mas não reabre uma porta por uma revisão atrasada.
            if (!(timeLeft > 0f) || !float.IsFinite(timeLeft) ||
                (consumed && unchecked(snapshotRevision - revision) <= 0))
                return false;
            consumed = true;
            revision = snapshotRevision;
            return true;
        }
    }

}
