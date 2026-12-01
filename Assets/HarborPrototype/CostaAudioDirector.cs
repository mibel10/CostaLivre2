using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaAudioDirector : MonoBehaviour
    {
        private AudioSource music;
        private AudioSource radio;
        private AudioClip musicClip;
        private AudioClip beepClip;
        private float nextRadio;
        private int lastWanted;
        private static readonly string[] radioPt = { "Central, suspeito em fuga.", "Todas as unidades, atenção.", "Código 2 na área.", "Reforço solicitado.", "Suspeito armado, cuidado." };
        private static readonly string[] radioEn = { "Central, suspect fleeing.", "All units, stand by.", "Code 2 in the area.", "Backup requested.", "Armed suspect, caution." };

        internal void Tick(int wantedLevel, bool inCombat, bool driving)
        {
            if (gameObject == null) return;
            if (music == null)
            {
                music = gameObject.AddComponent<AudioSource>();
                music.loop = true; music.volume = 0.18f; music.spatialBlend = 0f;
                musicClip = MakeTone(110f, 220f);
                music.clip = musicClip;
                music.Play();
            }
            float target = inCombat || wantedLevel >= 3 ? 0.32f : wantedLevel > 0 ? 0.24f : driving ? 0.20f : 0.16f;
            music.volume = Mathf.MoveTowards(music.volume, target, Time.unscaledDeltaTime * 0.15f);
            music.pitch = Mathf.Lerp(music.pitch, inCombat ? 1.08f : wantedLevel > 0 ? 1.03f : 1f, Time.unscaledDeltaTime * 0.5f);

            if (wantedLevel > 0 && wantedLevel != lastWanted)
            {
                lastWanted = wantedLevel;
                nextRadio = Time.unscaledTime + 1.5f;
            }
            if (wantedLevel <= 0) lastWanted = 0;
            if (wantedLevel > 0 && Time.unscaledTime >= nextRadio)
            {
                nextRadio = Time.unscaledTime + Random.Range(8f, 14f);
                PlayRadioBeep();
            }
        }

        private void PlayRadioBeep()
        {
            if (radio == null) { radio = gameObject.AddComponent<AudioSource>(); radio.spatialBlend = 0f; }
            if (beepClip == null) beepClip = MakeBeep();
            radio.PlayOneShot(beepClip, 0.35f);
        }

        private void OnDestroy()
        {
            if (musicClip != null) Destroy(musicClip);
            if (beepClip != null) Destroy(beepClip);
        }

        private static AudioClip MakeTone(float a, float b)
        {
            int sr = 22050; int len = sr;
            var clip = AudioClip.Create("music", len, 1, sr, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++) { float t = i / (float)sr; data[i] = (Mathf.Sin(t * a * Mathf.PI * 2f) * 0.4f + Mathf.Sin(t * b * Mathf.PI * 2f) * 0.2f) * 0.3f; }
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeBeep()
        {
            int sr = 22050; int len = sr / 5;
            var clip = AudioClip.Create("beep", len, 1, sr, false);
            float[] data = new float[len];
            for (int i = 0; i < len; i++) { float t = i / (float)sr; float env = 1f - i / (float)len; data[i] = Mathf.Sin(t * 880f * Mathf.PI * 2f) * env * 0.5f; }
            clip.SetData(data, 0);
            return clip;
        }

        internal string RadioHint(int wantedLevel)
        {
            if (wantedLevel <= 0) return null;
            string[] arr = CostaText.Portuguese ? radioPt : radioEn;
            return arr[Mathf.Clamp(wantedLevel - 1, 0, arr.Length - 1)];
        }
    }
}
