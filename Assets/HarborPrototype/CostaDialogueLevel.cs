using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Imported dialogue is normalized once per decoded clip. This is an RMS
    // approximation over speech-active windows, not a broadcast LUFS meter.
    internal sealed class CostaDialogueLevel
    {
        private const int WindowFrames = 4096;
        private const int WindowsPerClip = 12;
        private const float ActiveThreshold = .018f;
        private const float TargetRms = .125f; // roughly -18 dBFS
        private readonly Dictionary<AudioClip, float> ganhos = new();
        private float[] bloco;

        internal void Prepare(AudioClip clip)
        {
            if (clip != null && !ganhos.ContainsKey(clip) && clip.loadType == AudioClipLoadType.DecompressOnLoad)
                clip.LoadAudioData();
        }

        internal bool Measure(AudioClip clip)
        {
            if (clip == null || ganhos.ContainsKey(clip))
                return true;
            if (clip.loadType != AudioClipLoadType.DecompressOnLoad || clip.loadState == AudioDataLoadState.Failed)
            {
                ganhos.Add(clip, 1f);
                return true;
            }
            if (clip.loadState != AudioDataLoadState.Loaded)
                return false;

            int canais = clip.channels;
            int frames = Mathf.Min(WindowFrames, clip.samples);
            if (canais <= 0 || frames <= 0)
            {
                ganhos.Add(clip, 1f);
                return true;
            }

            int amostras = frames * canais;
            if (bloco == null || bloco.Length != amostras)
                bloco = new float[amostras];
            double soma = 0;
            int janelasAtivas = 0;
            float pico = 0;
            int ultInicio = clip.samples - frames;
            int janelas = Mathf.Clamp((clip.samples + frames - 1) / frames, 1, WindowsPerClip);
            for (int i = 0; i < janelas; i++)
            {
                int ponto = janelas == 1 ? 0 : (int)((long)ultInicio * i / (janelas - 1));
                if (!clip.GetData(bloco, ponto))
                    continue;
                double energia = 0;
                for (int j = 0; j < amostras; j++)
                {
                    float sample = bloco[j];
                    energia += sample * sample;
                    pico = Mathf.Max(pico, Mathf.Abs(sample));
                }
                float rms = Mathf.Sqrt((float)(energia / amostras));
                if (rms >= ActiveThreshold)
                {
                    soma += rms * rms;
                    janelasAtivas++;
                }
            }
            float voz = janelasAtivas > 0 ? Mathf.Sqrt((float)(soma / janelasAtivas)) : 0;
            ganhos.Add(clip, Gain(voz, pico));
            return true;
        }

        internal static float Gain(float rms, float peak)
        {
            if (rms < ActiveThreshold || float.IsNaN(rms) || float.IsInfinity(rms) ||
                float.IsNaN(peak) || float.IsInfinity(peak))
                return 1f;
            // Headroom also leaves room for unsampled peaks and the ambient mix.
            return Mathf.Max(.2f, Mathf.Min(Mathf.Clamp(TargetRms / rms, .46f, 1.62f),
                .82f / Mathf.Max(.001f, peak)));
        }

        internal float For(AudioClip clip) => clip != null && ganhos.TryGetValue(clip, out float ganho) ? ganho : 1f;
    }
}
