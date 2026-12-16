using System.Collections;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaScore
    {
        private static readonly string[] Tracks = { "Shore", "Tension", "Pursuit", "Combat" };
        private readonly Transform root;
        private readonly AudioSource[] voices = new AudioSource[Tracks.Length];
        private float combatUntil, pesoDaRua;
        private bool ready;
        private bool desafioComTrilha;
        internal float CombatBlend { get; private set; }

        internal CostaScore(Transform root) => this.root = root;

        internal IEnumerator Load()
        {
            var loading = new ResourceRequest[Tracks.Length];
            for (int i = 0; i < Tracks.Length; i++)
                loading[i] = Resources.LoadAsync<AudioClip>("Harbor/Score/" + Tracks[i]);
            var clips = new AudioClip[Tracks.Length];
            var deadlines = new float[Tracks.Length];
            var settled = new bool[Tracks.Length];
            double epoch = 0;
            float requestDeadline = Time.realtimeSinceStartup + 30;
            int remaining = Tracks.Length;
            while (remaining > 0)
            {
                for (int i = 0; i < Tracks.Length; i++)
                {
                    if (settled[i])
                        continue;
                    if (!loading[i].isDone)
                    {
                        if (Time.realtimeSinceStartup >= requestDeadline)
                        {
                            settled[i] = true;
                            remaining--;
                        }
                        continue;
                    }
                    if (deadlines[i] == 0)
                    {
                        deadlines[i] = Time.realtimeSinceStartup + 12;
                        clips[i] = loading[i].asset as AudioClip;
                        if (clips[i] != null && clips[i].loadState == AudioDataLoadState.Unloaded)
                            clips[i].LoadAudioData();
                    }
                    AudioClip clip = clips[i];
                    if (clip != null && clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < deadlines[i])
                        continue;
                    settled[i] = true;
                    remaining--;
                    if (clip == null || clip.loadState != AudioDataLoadState.Loaded)
                        continue;
                    var source = new GameObject("Score " + Tracks[i]).AddComponent<AudioSource>();
                    source.transform.SetParent(root, false);
                    CostaAudioMix.Roteiar(source, CostaAudioMix.Canal.Musica);
                    source.clip = clip;
                    source.loop = true;
                    source.playOnAwake = false;
                    source.spatialBlend = 0;
                    if (i == 0)
                    {
                        // O som do boteco é uma abertura estéreo da própria faixa
                        // Shore. Sem segundo stream, eco, Doppler ou atenuação
                        // de distância no raio de mistura.
                        source.transform.position = CostaSede.Boteco + new Vector3(0, 1.86f, 2.26f);
                        source.dopplerLevel = 0;
                        source.minDistance = 32f;
                    }
                    source.reverbZoneMix = 0;
                    source.volume = 0;
                    source.mute = desafioComTrilha;
                    source.priority = 56;
                    double start = AudioSettings.dspTime + .18;
                    if (epoch == 0) epoch = start;
                    if (clip.samples > 0)
                        source.timeSamples = (int)((start - epoch) * clip.frequency % clip.samples);
                    source.PlayScheduled(start);
                    voices[i] = source;
                    ready = true;
                }
                if (remaining > 0) yield return null;
            }
        }

        internal void Boteco(Vector3 ouvinte, float hora, bool livre)
        {
            var voz = voices[0];
            if (voz == null) return;
            // Não localizar a trilha na pausa, em palco ou em tela dividida.
            float novo = CostaVidaDaOrla.AbrirSom(pesoDaRua, (ouvinte - CostaSede.Boteco).sqrMagnitude,
                hora, livre && !desafioComTrilha && CombatBlend < .05f, Time.unscaledDeltaTime);
            if (novo == pesoDaRua) return;
            voz.spatialBlend = pesoDaRua = novo;
        }

        internal void Combat(float duration = 3.4f) =>
            combatUntil = Mathf.Max(combatUntil, Time.unscaledTime + duration);

        internal void Reset() => combatUntil = 0;

        internal void SilenciarNoDesafio(bool silenciar)
        {
            if (desafioComTrilha == silenciar)
                return;
            desafioComTrilha = silenciar;
            foreach (AudioSource voz in voices)
                if (voz != null)
                    voz.mute = silenciar;
        }

        internal void Update(float volume, bool menu, int wanted, float danger, bool fight)
        {
            bool combat = !menu && (fight || Time.unscaledTime < combatUntil);
            float dt = Time.unscaledDeltaTime;
            CombatBlend = BlendCombat(CombatBlend, combat, dt);
            if (!ready)
                return;
            float chase = menu ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 4, wanted));
            float tension = menu ? 0 : Mathf.Clamp01(Mathf.Max(danger, wanted * .29f));
            float output = Mathf.Clamp01(volume);
            // Reutiliza cada envelope só neste quadro, inclusive durante a carga parcial.
            float attack = -1f, release = -1f;
            Mix(0, output * (menu ? .42f : Mathf.Lerp(.70f, .38f, CombatBlend)));
            Mix(1, output * tension * Mathf.Lerp(.68f, .49f, CombatBlend));
            Mix(2, output * chase * Mathf.Lerp(.77f, .49f, CombatBlend));
            Mix(3, output * .69f * CombatBlend);

            void Mix(int index, float level)
            {
                AudioSource voice = voices[index];
                if (voice == null) return;
                float current = voice.volume;
                if (current == level) return;
                bool rising = level > current;
                ref float step = ref (rising ? ref attack : ref release);
                if (step < 0f)
                    step = 1f - Mathf.Exp(-dt / (rising ? .62f : 1.65f));
                float next = Mathf.Lerp(current, level, step);
                if (next != current)
                    voice.volume = next;
            }
        }

        internal static float BlendCombat(float current, bool combat, float dt)
        {
            float duration = combat ? .72f : 1.75f;
            return Mathf.MoveTowards(current, combat ? 1f : 0f, Mathf.Min(.10f, dt) / duration);
        }
    }
}
