using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaAudioVariation
    {
        private uint state;

        internal CostaAudioVariation(uint seed) => state = seed == 0 ? 1u : seed;

        internal float Next(ref float gain)
        {
            gain *= Mathf.Lerp(.93f, 1.06f, Sample());
            return Mathf.Lerp(.93f, 1.07f, Sample());
        }

        private float Sample()
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0xffffffu) / 16777215f;
        }
    }

    // A criação pode falhar sem lançar uma exceção. Só entregar ao banco
    // um clipe completo; um PCM recusado ainda pertence ao chamador.
    internal static class CostaAudioPcm
    {
        internal static AudioClip Criar(string nome, float[] amostras, int taxa)
        {
            AudioClip clipe = AudioClip.Create(nome, amostras.Length, 1, taxa, false);
            if (clipe == null) return null;
            if (clipe.SetData(amostras, 0)) return clipe;
            Object.Destroy(clipe);
            return null;
        }
    }

    internal sealed class CostaUiClickAudio
    {
        private readonly GameObject root;
        private AudioClip clip;
        private float novaTentativa;
        private readonly bool ownsClip;
        private readonly AudioSource[] voices = new AudioSource[3];
        private readonly CostaAudioVariation variation = new(57313);

        internal CostaUiClickAudio(Transform parent)
        {
            root = new GameObject("Menu feedback");
            root.transform.SetParent(parent, false);
            clip = Resources.Load<AudioClip>("Harbor/Foley2026/MenuClick");
            ownsClip = clip == null;
            if (ownsClip) PrepararClique();
            for (int i = 0; i < voices.Length; i++)
            {
                AudioSource audio = root.AddComponent<AudioSource>();
                audio.playOnAwake = false;
                audio.spatialBlend = 0f;
                audio.reverbZoneMix = 0f;
                audio.priority = 104;
                CostaAudioMix.Roteiar(audio, CostaAudioMix.Canal.Interface);
                audio.clip = clip;
                voices[i] = audio;
            }
        }

        private void PrepararClique()
        {
            clip = MakeClick();
            if (clip == null) novaTentativa = Time.unscaledTime + 5f;
        }

        internal void Play() => TocarInterno(.20f, 1f);

        internal void PlayFocus() => TocarInterno(.095f, 1.18f);

        private void TocarInterno(float baseGain, float pitchMultiplier)
        {
            if (clip == null)
            {
                if (!ownsClip || Time.unscaledTime < novaTentativa) return;
                PrepararClique();
                if (clip == null) return;
                foreach (AudioSource voice in voices) voice.clip = clip;
            }
            foreach (AudioSource voice in voices)
            {
                if (voice.isPlaying)
                    continue;
                float gain = baseGain;
                voice.pitch = variation.Next(ref gain) * pitchMultiplier;
                voice.volume = gain;
                voice.Play();
                return;
            }
        }

        internal void Release()
        {
            foreach (AudioSource voice in voices)
                if (voice != null)
                    voice.Stop();
            if (ownsClip) Object.Destroy(clip);
            Object.Destroy(root);
        }

        private static AudioClip MakeClick()
        {
            const int sampleRate = 22050;
            var samples = new float[1152];
            for (int i = 0; i < samples.Length; i++)
            {
                float time = i / (float)sampleRate;
                float envelope = Mathf.Min(time * 750f, 1f) * Mathf.Exp(-90f * time);
                envelope *= Mathf.Clamp01((samples.Length - i - 1) / 90f);
                samples[i] = envelope * (.45f * Mathf.Sin(time * 4900f) + .14f * Mathf.Sin(time * 9100f));
            }
            return CostaAudioPcm.Criar("Menu confirmation", samples, sampleRate);
        }
    }
}
