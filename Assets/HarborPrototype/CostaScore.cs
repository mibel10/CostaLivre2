using System.Collections;
using UnityEngine;

namespace CostaLivre
{
    // Só existe trilha no título. Em jogo ficam os sons da rua, rádio
    // escolhido pelo jogador e fontes de música que fazem parte de uma cena.
    internal sealed class CostaScore
    {
        private readonly Transform root;
        private AudioSource titleVoice;
        private float combatUntil;
        internal float CombatBlend { get; private set; }

        internal CostaScore(Transform root) => this.root = root;

        internal IEnumerator Load()
        {
            ResourceRequest request = Resources.LoadAsync<AudioClip>("Harbor/Score/Shore");
            float limite = Time.realtimeSinceStartup + 30f;
            while (!request.isDone && Time.realtimeSinceStartup < limite)
                yield return null;
            if (!request.isDone || !(request.asset is AudioClip clip)) yield break;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            limite = Time.realtimeSinceStartup + 12f;
            while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < limite)
                yield return null;
            if (clip.loadState != AudioDataLoadState.Loaded || root == null) yield break;

            titleVoice = new GameObject("Title Music").AddComponent<AudioSource>();
            titleVoice.transform.SetParent(root, false);
            CostaAudioMix.Roteiar(titleVoice, CostaAudioMix.Canal.Musica);
            titleVoice.playOnAwake = false;
            titleVoice.clip = clip;
            titleVoice.loop = true;
            titleVoice.spatialBlend = 0f;
            titleVoice.reverbZoneMix = 0f;
            titleVoice.priority = 56;
            // Nunca começar no callback de carregamento: o jogo pode já estar aberto.
        }

        internal void Combat(float duration = 3.4f) =>
            combatUntil = Mathf.Max(combatUntil, Time.unscaledTime + duration);

        internal void Reset() => combatUntil = 0f;

        internal void Update(float volume, bool noTitulo, bool gameplay, bool fight)
        {
            float dt = Time.unscaledDeltaTime;
            CombatBlend = BlendCombat(CombatBlend, gameplay && (fight || Time.unscaledTime < combatUntil), dt);
            if (titleVoice == null) return;
            // Interromper no mesmo quadro da transição, sem cauda na gameplay.
            if (!noTitulo)
            {
                if (titleVoice.isPlaying) titleVoice.Stop();
                titleVoice.volume = 0f;
                return;
            }

            float alvo = Mathf.Clamp01(volume) * .42f;
            if (!titleVoice.isPlaying && alvo > 0f)
            {
                titleVoice.volume = 0f;
                titleVoice.Play();
            }
            if (!titleVoice.isPlaying) return;
            titleVoice.volume = Mathf.MoveTowards(titleVoice.volume, alvo, dt * .8f);
            if (alvo <= 0f && titleVoice.volume <= 0f) titleVoice.Stop();
        }

        internal static float BlendCombat(float current, bool combat, float dt)
        {
            float duration = combat ? .72f : 1.75f;
            return Mathf.MoveTowards(current, combat ? 1f : 0f, Mathf.Min(.10f, dt) / duration);
        }
    }
}
