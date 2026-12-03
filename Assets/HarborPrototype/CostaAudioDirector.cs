using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaAudioDirector : MonoBehaviour
    {
        private AudioSource radio;
        private AudioClip beepClip;
        private float nextRadio;
        private int lastWanted;
        private FaseProcura ultimaFase;
        private static readonly string[] radioPt = { "Central, suspeito em fuga.", "Todas as unidades, atenção.", "Código 2 na área.", "Reforço solicitado.", "Suspeito armado, cuidado." };
        private static readonly string[] radioEn = { "Central, suspect fleeing.", "All units, stand by.", "Code 2 in the area.", "Backup requested.", "Armed suspect, caution." };

        internal void Tick(int wantedLevel, FaseProcura fase)
        {
            if (wantedLevel > 0 && (wantedLevel != lastWanted || fase != ultimaFase))
            {
                nextRadio = Time.unscaledTime + (fase == FaseProcura.Contato ? 1f : 2.6f);
            }
            lastWanted = wantedLevel;
            ultimaFase = fase;
            if (wantedLevel > 0 && Time.unscaledTime >= nextRadio)
            {
                nextRadio = Time.unscaledTime + (fase == FaseProcura.Contato ? Random.Range(7f, 12f) : Random.Range(11f, 16f));
                PlayRadioBeep();
            }
        }

        private void PlayRadioBeep()
        {
            if (radio == null)
            {
                radio = gameObject.AddComponent<AudioSource>();
                radio.playOnAwake = false;
                radio.spatialBlend = 0f;
                radio.reverbZoneMix = 0f;
                CostaAudioMix.Roteiar(radio, CostaAudioMix.Canal.Efeitos);
            }
            if (beepClip == null) beepClip = MakeBeep();
            radio.PlayOneShot(beepClip, 0.35f);
        }

        private void OnDestroy()
        {
            if (beepClip != null) Destroy(beepClip);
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
