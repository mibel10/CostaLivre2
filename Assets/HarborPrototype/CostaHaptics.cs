using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CostaLivre
{
    internal sealed class CostaHaptics
    {
        internal enum Cue { HeavyStep, Land, Roll, Impact, Thunder, Heartbeat, Slide, SandStep, WoodStep, WaterStep, VehicleImpact, Shot, DriveKick, RoughRoad, Abs, GearShift, CaliberHeavy, CobbleRoad, GlassCrunch }

        private const int CueCount = (int)Cue.GlassCrunch + 1;
        private static readonly float[] Durations = { .11f, .23f, .32f, .24f, .88f, .38f, CostaSlide.Duration,
            .13f, .16f, .19f, .33f, .10f, .18f, .08f, .09f, .07f, .14f, .06f, .08f };
        private readonly Pulse[] pulses = new Pulse[CueCount];
        private Gamepad device;
        private float nextBeat, proximoImpacto, ladoDoImpacto;
        private int previousHealth = -1;
        private Vector2 motors;
        private bool mobile, pulsosPendentes;
        private float nextMobilePulse, lastMobileAmplitude;
        private readonly CostaAndroidHaptics android = new();

        private struct Pulse
        {
            internal float Started;
            internal float Strength;
        }

        internal void Play(Cue cue, float strength)
        {
            if (device?.added != true && !mobile)
                return;
            if (!(strength > 0f) || float.IsInfinity(strength))
                return;
            float agora = Time.unscaledTime;
            ref Pulse atual = ref pulses[(int)cue];
            if (CostaControlesHud.ManterPico(atual.Strength, strength, agora - atual.Started, Durations[(int)cue]))
                return;
            atual = new Pulse { Started = agora, Strength = Mathf.Clamp01(strength) };
            pulsosPendentes = true;
        }

        internal void Colisao(float velocidade, float perda, float resposta = 1f, float lado = 0f)
        {
            float agora = Time.unscaledTime;
            if ((device?.added != true && !mobile) || agora < proximoImpacto)
                return;
            float intensidade = ForcaDaColisao(velocidade, perda);
            if (intensidade <= 0f)
                return;
            proximoImpacto = agora + .42f;
            ladoDoImpacto = float.IsFinite(lado) ? Mathf.Clamp(lado, -1f, 1f) : 0f;
            Play(Cue.VehicleImpact, Mathf.Clamp01(intensidade * resposta));
        }

        internal static float ForcaDaColisao(float velocidade, float perda) =>
            .65f * Mathf.SmoothStep(0f, 1f, Mathf.Min(
                Mathf.InverseLerp(2.5f, 22f, velocidade), Mathf.InverseLerp(2f, 13f, perda)));

        internal void Update(Gamepad active, int health, float intensidade, float motor = 0f, bool lancha = false, float derrapagem = 0f,
            bool allowMobile = false, float ganhoDeImpacto = 1f)
        {
            if (active?.added != true || !active.enabled)
                active = null;
            bool useMobile = active == null && allowMobile && Application.platform == RuntimePlatform.Android;
            if (!(intensidade > 0f) || float.IsInfinity(intensidade) || (active == null && !useMobile))
            {
                Stop();
                return;
            }

            if (device != active || mobile != useMobile)
            {
                Stop();
                device = active;
                mobile = useMobile;
            }

            if (previousHealth >= 0 && health < previousHealth)
                Play(Cue.Impact, Mathf.Clamp01(ganhoDeImpacto) *
                    Mathf.Lerp(.32f, 1f, Mathf.InverseLerp(1, 45, previousHealth - health)));
            previousHealth = health;

            bool batimento = health is > 0 and <= 25;
            // Validar troca/desconexão e dano antes do atalho. Um motor ainda
            // ligado deve passar pelo envio normal, inclusive para voltar a zero.
            if (!batimento && !pulsosPendentes &&
                (mobile || motor == 0f && derrapagem == 0f && motors == Vector2.zero))
            {
                nextBeat = 0f;
                return;
            }

            float now = Time.unscaledTime;
            if (batimento)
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

            if (mobile)
            {
                if (pulsosPendentes)
                    UpdateMobile(now, intensidade);
                return;
            }

            float marcha = motor == 0f && derrapagem == 0f ? 1f : .65f + .35f * Mathf.Sin(now * (lancha ? 23f : 37f));
            Vector2 output = new Vector2(motor * .19f * marcha, motor * (lancha ? .045f : .087f));
            output = Vector2.Max(output, new Vector2(.11f * derrapagem, .21f * derrapagem * marcha));
            int limite = pulsosPendentes ? pulses.Length : 0;
            pulsosPendentes = false;
            for (int i = 0; i < limite; i++)
            {
                Pulse pulse = pulses[i];
                if (pulse.Strength <= 0f)
                    continue;
                float duration = (Cue)i == Cue.VehicleImpact
                    ? Mathf.Lerp(.105f, .285f, pulse.Strength / .65f) : Durations[i];
                float age = (now - pulse.Started) / duration;
                if (age >= 1f)
                {
                    pulses[i] = default;
                    continue;
                }
                pulsosPendentes = true;
                Vector2 envelope = Envelope((Cue)i, age) * pulse.Strength;
                // Controle padrão separa motor de baixa (x) e alta (y) frequência:
                // aproximação direcional da batida sem exigir API de gatilho exclusiva.
                if ((Cue)i == Cue.VehicleImpact && ladoDoImpacto != 0f)
                {
                    envelope.x = Mathf.Clamp01(envelope.x * (1f + .35f * Mathf.Max(0f, -ladoDoImpacto)));
                    envelope.y = Mathf.Clamp01(envelope.y * (1f + .35f * Mathf.Max(0f, ladoDoImpacto)));
                }
                output = Vector2.Max(output, envelope);
            }
            output *= Mathf.Clamp01(intensidade);
            if ((output - motors).sqrMagnitude > .0001f || output == Vector2.zero && motors != Vector2.zero)
            {
                motors = output;
                device.SetMotorSpeeds(output.x, output.y);
            }
        }

        // A phone needs discrete events, not a continuous motor RPM feed.
        // If multiple cues start together, play only the meaningful strongest one.
        private void UpdateMobile(float now, float intensity)
        {
            pulsosPendentes = false;
            float best = 0f;
            int duration = 0, bestIndex = -1;
            for (int i = 0; i < pulses.Length; i++)
            {
                Pulse pulse = pulses[i];
                if (pulse.Strength <= 0f)
                    continue;
                if (now - pulse.Started > .18f)
                {
                    pulses[i] = default;
                    continue;
                }
                var cue = (Cue)i;
                float weight = pulse.Strength * (cue switch
                {
                    Cue.VehicleImpact => 1.15f,
                    Cue.Impact or Cue.Land => .82f,
                    Cue.Shot => .84f,
                    Cue.DriveKick => .57f,
                    Cue.RoughRoad => .50f,
                    Cue.Abs => 0f,
                    Cue.Roll => .55f,
                    Cue.Thunder or Cue.Slide => .48f,
                    Cue.Heartbeat => .34f,
                    _ => .23f
                });
                if (weight <= best)
                    continue;
                best = weight;
                bestIndex = i;
                duration = cue switch
                {
                    Cue.VehicleImpact => 92,
                    Cue.Impact => 76,
                    Cue.Land => 50,
                    Cue.Roll => 36,
                    Cue.Thunder => 68,
                    Cue.Shot => 41,
                    Cue.DriveKick => 53,
                    Cue.RoughRoad => 29,
                    _ => 22
                };
            }
            float amplitude = Mathf.Clamp01(best * intensity);
            if (bestIndex < 0 || duration <= 0)
                return;
            if (amplitude < .075f)
            {
                Array.Clear(pulses, 0, pulses.Length);
                return;
            }
            bool impactoPrioritario = (Cue)bestIndex is Cue.VehicleImpact or Cue.Impact;
            if (now < nextMobilePulse && !(impactoPrioritario && amplitude >= .34f &&
                amplitude >= lastMobileAmplitude + .15f))
            {
                // Drop stale ambient feedback rather than queuing several vibrations.
                // Retain a pending impact briefly, or let a strong one replace a weak pulse.
                for (int i = 0; i < pulses.Length; i++)
                    if ((Cue)i is not (Cue.VehicleImpact or Cue.Impact))
                        pulses[i] = default;
                pulsosPendentes = pulses[(int)Cue.Impact].Strength > 0f || pulses[(int)Cue.VehicleImpact].Strength > 0f;
                return;
            }
            Array.Clear(pulses, 0, pulses.Length);
            lastMobileAmplitude = amplitude;
            nextMobilePulse = now + (amplitude >= .43f ? .15f : .28f);
            android.Play(Mathf.RoundToInt(Mathf.Lerp(15f, duration, amplitude)), amplitude);
        }

        internal void Stop(Cue cue) => pulses[(int)cue] = default;

        internal void Release()
        {
            Stop();
            android.Release();
        }

        internal void Stop()
        {
            if (device == null && !mobile)
                return;
            if (mobile)
                android.Stop();
            mobile = pulsosPendentes = false;
            nextMobilePulse = lastMobileAmplitude = 0f;
            if (device?.added == true && motors != Vector2.zero)
                device.SetMotorSpeeds(0, 0);
            device = null;
            motors = Vector2.zero;
            nextBeat = proximoImpacto = ladoDoImpacto = 0;
            previousHealth = -1;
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
                Cue.SandStep => new Vector2(.34f * decay, .08f * decay * decay),
                Cue.WoodStep => new Vector2(.36f * decay * decay, .42f * decay * (1f - .6f * Mathf.Sin(t * 16f))),
                Cue.WaterStep => new Vector2(.16f * decay, .32f * Mathf.Sin(t * Mathf.PI) * decay),
                Cue.Shot => new Vector2(decay * decay * .52f, decay * .76f),
                Cue.DriveKick => new Vector2(decay * .63f, decay * decay * .26f),
                Cue.RoughRoad => new Vector2(decay * .24f, decay * .50f),
                Cue.Abs => new Vector2(.16f * decay, Mathf.Sin(t * Mathf.PI * 3f) > 0f ? .32f * decay : 0f),
                Cue.VehicleImpact => new Vector2(decay * decay,
                    .69f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .48f, t)))),
                Cue.GearShift => new Vector2(.34f * decay * decay, .28f * decay * (1f - .5f * t)),
                Cue.CaliberHeavy => new Vector2(.88f * decay, .64f * decay * decay),
                Cue.CobbleRoad => new Vector2(.28f * decay * (.65f + .35f * Mathf.Sin(t * 28f)),
                    .46f * decay * (.55f + .45f * Mathf.Sin(t * 41f))),
                Cue.GlassCrunch => new Vector2(.18f * decay * decay,
                    .72f * decay * (.5f + .5f * Mathf.Sin(t * 62f))),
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
