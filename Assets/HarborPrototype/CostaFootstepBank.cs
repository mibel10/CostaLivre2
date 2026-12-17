using UnityEngine;
using Floor = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed class CostaFootstepBank
    {
        private const int Rate = 22050;
        private const int Variants = 4;
        internal const int Floors = (int)Floor.Sand + 1;

        private readonly AudioClip[,] clips = new AudioClip[Floors, Variants];
        private readonly bool[,] owned = new bool[Floors, Variants];
        private readonly System.Random choice = new();
        private float[,] tentarEm;

        internal AudioClip Pick(Floor surface, ref int previous)
        {
            if ((int)surface < 0 || (int)surface >= clips.GetLength(0))
                return null;
            int opcoes = Quantidade(surface);
            bool repetirAnterior = (uint)previous < opcoes;
            int roll = choice.Next(repetirAnterior ? opcoes - 1 : opcoes);
            int index = repetirAnterior && roll >= previous ? roll + 1 : roll;
            float[] amostras = null;
            AudioClip clip = ClipAt(surface, index, ref amostras);
            if (clip == null)
            {
                // As demais variantes já foram aquecidas. Não criar outra
                // no mesmo passo nem armazenar duas vezes a mesma referência.
                for (int i = 1; i < opcoes; i++)
                {
                    int outra = (index + i) % opcoes;
                    if (outra == previous || clips[(int)surface, outra] == null) continue;
                    previous = outra;
                    return clips[(int)surface, outra];
                }
                return repetirAnterior ? clips[(int)surface, previous] : null;
            }
            previous = index;
            return clip;
        }

        internal static int VariantWithoutRepeat(int previous, int pick) =>
            (uint)previous < Variants && pick >= previous ? pick + 1 : pick;

        private static int Quantidade(Floor surface) => surface switch
        {
            Floor.Asphalt or Floor.Stone => 2,
            Floor.Water => 3,
            _ => Variants
        };

        internal void Warm(int surface)
        {
            // O upload copia a onda para o clipe antes de devolver. A bancada
            // é local a este piso: não alocar por variante, nem reter entre
            // quadros do carregamento ou durante a partida.
            float[] amostras = null;
            for (int variant = 0; variant < Quantidade((Floor)surface); variant++)
                ClipAt((Floor)surface, variant, ref amostras);
        }

        private AudioClip ClipAt(Floor surface, int variant, ref float[] amostras)
        {
            int index = (int)surface;
            if (clips[index, variant] != null)
                return clips[index, variant];
            if (tentarEm != null && Time.unscaledTime < tentarEm[index, variant])
                return null;

            string recurso = surface switch
            {
                Floor.Asphalt or Floor.Stone => "StepHard" + (variant % 2 + 1),
                Floor.Wood => "StepWood" + (variant + 1),
                Floor.Water => "StepWater" + (variant % 3 + 1),
                _ => null
            };
            AudioClip gravado = recurso != null ? Resources.Load<AudioClip>("Harbor/Sfx2026/" + recurso) : null;
            owned[index, variant] = gravado == null;
            AudioClip clip = gravado != null ? gravado : Build(surface, variant, ref amostras);
            if (clip == null)
            {
                tentarEm ??= new float[Floors, Variants];
                tentarEm[index, variant] = Time.unscaledTime + 5f;
            }
            return clips[index, variant] = clip;
        }

        private static AudioClip Build(Floor surface, int variant, ref float[] amostras)
        {
            var random = new System.Random(971 + (int)surface * 41 + variant * 17);
            float weight = .86f + .075f * variant;
            float toeDelay = .045f + .009f * variant;
            float length = surface == Floor.Metal ? .33f : .24f;
            float[] samples = amostras ??= new float[Mathf.RoundToInt(length * Rate)];
            float bass = 0, texture = 0, grit = 0;
            // Os pontos do ruído continuam nos mesmos índices, na mesma
            // ordem do RNG; não refazer a divisão a cada amostra.
            int proximoGrao = 0, intervaloDoGrao = 7 + 2 * variant;
            bool envelopeDePonta = surface is not (Floor.Water or Floor.Sand);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)Rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                bass += (noise - bass) * .039f;
                texture += (noise - texture) * .19f;
                float edge = noise - texture;
                float grain = texture - bass;
                if (i == proximoGrao)
                {
                    grit = (float)(random.NextDouble() * 2 - 1);
                    proximoGrao += intervaloDoGrao;
                }
                float heel = Envelope(t, 37);
                float toe = envelopeDePonta ? Envelope(t - toeDelay, 49) : 0f;
                float thump = (Bass(t, (70 + 4 * variant) * weight) * .56f + bass * 1.45f) * heel;
                float sample = surface switch
                {
                    Floor.Asphalt => thump * .73f + (.66f * edge + .30f * grit + .17f * grain) * (heel * .68f + toe * .80f),
                    Floor.Earth => thump * .47f + (.38f * bass + .47f * grain + .21f * grit) * (heel + toe * .85f)
                        + grit * edge * .17f * Envelope(t - toeDelay * .52f, 24),
                    Floor.Wood => thump * .57f + Resonance(t, 181 * weight, 22) * .31f
                        + Resonance(t, 315 * weight, 30) * .21f + (.27f * grain + .19f * edge) * toe,
                    Floor.Metal => thump * .43f + Resonance(t, 487 * weight, 17) * .23f
                        + Resonance(t, 782 * weight, 23) * .16f + Resonance(t - toeDelay, 1061 * weight, 29) * .12f
                        + (.22f * edge + .14f * grit) * (heel + toe * .51f),
                    Floor.Carpet => thump * .40f + (.71f * bass + .20f * grain) * (heel * .55f + toe * .68f),
                    Floor.Grass => thump * .32f + (.58f * edge + .22f * grit + .24f * grain) *
                        (heel * .32f + toe * .57f + Envelope(t - toeDelay * .52f, 19) * .34f),
                    Floor.Water => thump * .29f + (.70f * edge + .33f * grain) *
                        (heel * .43f + Envelope(t - toeDelay, 22) * .76f) +
                        Resonance(t - toeDelay, 610 * weight, 38) * .24f,
                    Floor.Sand => thump * .28f + (.44f * grain + .26f * grit + .18f * edge) *
                        (heel * .67f + Envelope(t - toeDelay, 24) * 1.05f),
                    _ => thump * .66f + (.35f * edge + .31f * grain) * (heel + toe * .58f)
                        + Resonance(t, 421 * weight, 59) * .14f
                };
                samples[i] = Mathf.Clamp(sample * weight, -.95f, .95f) * Mathf.Clamp01((length - t) * 56);
            }
            return CostaAudioPcm.Criar($"{surface} step {variant + 1}", samples, Rate);
        }

        private static float Envelope(float t, float decay) =>
            t < 0 ? 0 : Mathf.Clamp01(t * 330f) * Mathf.Exp(-t * decay);

        private static float Bass(float t, float hz) => Mathf.Sin(2 * Mathf.PI * hz * t);
        private static float Resonance(float t, float hz, float decay) => Bass(t, hz) * Envelope(t, decay);

        internal void Release()
        {
            for (int i = 0; i < Floors; i++)
                for (int j = 0; j < Variants; j++)
                    if (owned[i, j])
                        Object.Destroy(clips[i, j]);
        }
    }
}
