using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CostaLivre
{
    internal sealed class CostaHaptics
    {
        internal enum Cue { HeavyStep, Land, Roll, Impact, Thunder, Heartbeat, Slide }

        private const int CueCount = (int)Cue.Slide + 1;
        private static readonly float[] Durations = { .11f, .23f, .32f, .24f, .88f, .38f, CostaSlide.Duration };
        private readonly Pulse[] pulses = new Pulse[CueCount];
        private Gamepad device;
        private float nextBeat;
        private int previousHealth = -1;
        private bool lightning;
        private Vector2 motors;

        private struct Pulse
        {
            internal float Started;
            internal float Strength;
        }

        internal void Play(Cue cue, float strength)
        {
            if (device?.added != true)
                return;
            pulses[(int)cue] = new Pulse { Started = Time.unscaledTime, Strength = Mathf.Clamp01(strength) };
        }

        internal void Update(Gamepad active, int health, float flash)
        {
            if (active == null || !active.added || !active.enabled)
            {
                Stop();
                return;
            }

            if (device != active)
            {
                Stop();
                device = active;
                lightning = flash > .12f;
            }

            if (previousHealth >= 0 && health < previousHealth)
                Play(Cue.Impact, Mathf.Lerp(.32f, 1f, Mathf.InverseLerp(1, 45, previousHealth - health)));
            previousHealth = health;
            bool flashing = flash > .12f;
            if (flashing && !lightning)
                Play(Cue.Thunder, .64f);
            lightning = flashing;

            float now = Time.unscaledTime;
            if (health is > 0 and <= 25)
            {
                float urgency = 1f - health / 25f;
                if (now >= nextBeat)
                {
                    Play(Cue.Heartbeat, Mathf.Lerp(.24f, .48f, urgency));
                    nextBeat = now + Mathf.Lerp(1.04f, .56f, urgency);
                }
            }
            else
            {
                nextBeat = 0;
                pulses[(int)Cue.Heartbeat] = default;
            }

            Vector2 output = Vector2.zero;
            for (int i = 0; i < pulses.Length; i++)
            {
                Pulse pulse = pulses[i];
                float age = (now - pulse.Started) / Durations[i];
                if (pulse.Strength <= 0 || age >= 1f)
                    continue;
                Vector2 envelope = Envelope((Cue)i, age) * pulse.Strength;
                output = Vector2.Max(output, envelope);
            }
            if ((output - motors).sqrMagnitude > .0001f || output == Vector2.zero && motors != Vector2.zero)
            {
                motors = output;
                device.SetMotorSpeeds(output.x, output.y);
            }
        }

        internal void Stop(Cue cue) => pulses[(int)cue] = default;

        internal void Stop()
        {
            if (device == null)
                return;
            if (device.added && motors != Vector2.zero)
                device.SetMotorSpeeds(0, 0);
            device = null;
            motors = Vector2.zero;
            nextBeat = 0;
            previousHealth = -1;
            lightning = false;
            Array.Clear(pulses, 0, pulses.Length);
        }

        internal static Vector2 Envelope(Cue cue, float progress)
        {
            float t = Mathf.Clamp01(progress);
            float decay = 1 - t;
            return cue switch
            {
                Cue.HeavyStep => new Vector2(.48f * decay * decay, .20f * decay),
                Cue.Land => new Vector2(.82f * decay, .46f * decay * decay * decay),
                Cue.Roll => new Vector2(.46f * Mathf.Sin(t * Mathf.PI), .24f * decay),
                Cue.Impact => new Vector2(.82f * decay * decay, decay * decay * decay),
                Cue.Thunder => new Vector2(Mathf.SmoothStep(0, 1, Mathf.Min(t * 8, decay)),
                    .40f * Mathf.Sin(t * Mathf.PI) * decay),
                Cue.Heartbeat => new Vector2(Beat(t, 0, .30f) + .62f * Beat(t, .42f, .32f), .15f * Beat(t, 0, .20f)),
                Cue.Slide => new Vector2(.52f * decay, (.30f + .19f * Mathf.Sin(t * 53f)) * decay * decay),
                _ => Vector2.zero
            };
        }

        private static float Beat(float t, float start, float length)
        {
            float phase = (t - start) / length;
            return phase is >= 0f and < 1f ? Mathf.Sin(phase * Mathf.PI) : 0f;
        }
    }
}
