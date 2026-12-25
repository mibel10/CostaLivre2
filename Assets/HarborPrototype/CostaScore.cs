using System.Collections;
using UnityEngine;

namespace CostaLivre
{
    // Tema do título (Harbor/Score/Shore) + Trilha Sonora Dinâmica Interativa
    // (estilo GTA V: 5 camadas procedurais fase-alinhadas + 3 stingers curtos).
    // Tudo roteado em CostaAudioMix.Canal.Musica; geração PCM sob demanda.
    internal sealed class CostaScore
    {
        private const float Bpm = 118f;
        private const float LoopSegundos = (60f / Bpm) * 8f; // 8 batidas = ~4,0678 s em fase

        private readonly Transform root;
        private AudioSource titleVoice;
        private AudioSource[] stemVoices;
        private AudioClip[] stemClips;
        private AudioSource stingerVoice;
        private AudioClip[] stingerClips;
        private CostaTrilhaDinamicaCore dinamica;
        private bool dinamicaMontada;
        private float faseRelogio;
        private float combatUntil;

        internal float CombatBlend { get; private set; }
        internal float FatorAbafamentoRadio => dinamica.FatorAbafamentoRadio;
        internal EstadoTrilhaDinamica EstadoAtual => dinamica.EstadoAtual;

        internal CostaScore(Transform root)
        {
            this.root = root;
            dinamica.Reset();
        }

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

        internal void Reset()
        {
            combatUntil = 0f;
            dinamica.Reset();
            PausarStems();
        }

        internal void DispararStinger(TipoStingerMusical stinger) => dinamica.DispararStinger(stinger);

        internal void AtualizarDinamica(in EntradaTrilhaDinamica entrada, float volumeMusica)
        {
            dinamica.Atualizar(in entrada);
            float ganhoBase = Mathf.Clamp01(volumeMusica) * .36f;

            bool precisaStem = false;
            if (ganhoBase > 0.001f)
            {
                for (int i = 0; i < CostaTrilhaDinamicaCore.NumeroCamadas; i++)
                    if (dinamica.PesoCamada(i) > 0.004f) { precisaStem = true; break; }
            }

            TipoStingerMusical stinger = dinamica.ConsumirStinger();
            if (!precisaStem && stinger == TipoStingerMusical.Nenhum && !dinamicaMontada)
                return;

            GarantirFontesDinamicas(entrada.ModoLeveAndroid);

            float dt = float.IsFinite(entrada.Dt) && entrada.Dt > 0f ? Mathf.Min(entrada.Dt, 0.12f) : 0f;
            if (precisaStem)
                faseRelogio = Mathf.Repeat(faseRelogio + dt, LoopSegundos);

            int refIdx = -1;
            for (int i = 0; i < stemVoices.Length; i++)
            {
                if (stemVoices[i] != null && stemVoices[i].isPlaying && stemVoices[i].volume > 0.001f)
                {
                    refIdx = i;
                    break;
                }
            }

            for (int i = 0; i < stemVoices.Length; i++)
            {
                AudioSource src = stemVoices[i];
                if (src == null) continue;
                float vol = ganhoBase * dinamica.PesoCamada(i);
                if (vol <= 0.001f)
                {
                    if (src.isPlaying) src.Pause();
                    src.volume = 0f;
                    continue;
                }
                if (stemClips[i] == null)
                {
                    stemClips[i] = CriarStem(i, entrada.ModoLeveAndroid ? 11025 : 22050);
                    src.clip = stemClips[i];
                }
                if (!src.isPlaying && src.clip != null)
                {
                    int targetSample = refIdx >= 0 && stemVoices[refIdx].clip != null && stemVoices[refIdx].clip.frequency == src.clip.frequency
                        ? stemVoices[refIdx].timeSamples % src.clip.samples
                        : Mathf.Clamp(Mathf.RoundToInt((faseRelogio / LoopSegundos) * src.clip.samples), 0, src.clip.samples - 1);
                    src.timeSamples = targetSample;
                    src.Play();
                    if (refIdx < 0) refIdx = i;
                }
                src.volume = vol;
            }

            if (stinger != TipoStingerMusical.Nenhum && entrada.Habilitada && entrada.Gameplay && ganhoBase > 0.001f && stingerVoice != null)
            {
                int idx = (int)stinger - 1;
                if (idx >= 0 && idx < stingerClips.Length)
                {
                    if (stingerClips[idx] == null)
                        stingerClips[idx] = CriarStinger(stinger, entrada.ModoLeveAndroid ? 11025 : 22050);
                    if (stingerClips[idx] != null)
                        stingerVoice.PlayOneShot(stingerClips[idx], Mathf.Clamp01(volumeMusica) * .48f);
                }
            }
        }

        internal void PausarStems()
        {
            if (stemVoices == null) return;
            for (int i = 0; i < stemVoices.Length; i++)
            {
                if (stemVoices[i] == null) continue;
                if (stemVoices[i].isPlaying) stemVoices[i].Pause();
                stemVoices[i].volume = 0f;
            }
        }

        private void GarantirFontesDinamicas(bool mobile)
        {
            if (dinamicaMontada || root == null) return;
            dinamicaMontada = true;
            stemVoices = new AudioSource[CostaTrilhaDinamicaCore.NumeroCamadas];
            stemClips = new AudioClip[CostaTrilhaDinamicaCore.NumeroCamadas];
            stingerClips = new AudioClip[3];

            for (int i = 0; i < stemVoices.Length; i++)
            {
                var src = new GameObject($"Dynamic Score Stem {i}").AddComponent<AudioSource>();
                src.transform.SetParent(root, false);
                CostaAudioMix.Roteiar(src, CostaAudioMix.Canal.Musica);
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.reverbZoneMix = 0f;
                src.priority = 64;
                src.volume = 0f;
                stemVoices[i] = src;
            }

            stingerVoice = new GameObject("Dynamic Score Stinger").AddComponent<AudioSource>();
            stingerVoice.transform.SetParent(root, false);
            CostaAudioMix.Roteiar(stingerVoice, CostaAudioMix.Canal.Musica);
            stingerVoice.playOnAwake = false;
            stingerVoice.loop = false;
            stingerVoice.spatialBlend = 0f;
            stingerVoice.reverbZoneMix = 0f;
            stingerVoice.priority = 52;
        }

        internal void Release()
        {
            PausarStems();
            if (stemClips != null)
            {
                for (int i = 0; i < stemClips.Length; i++)
                {
                    if (stemClips[i] != null) Object.Destroy(stemClips[i]);
                    stemClips[i] = null;
                }
            }
            if (stingerClips != null)
            {
                for (int i = 0; i < stingerClips.Length; i++)
                {
                    if (stingerClips[i] != null) Object.Destroy(stingerClips[i]);
                    stingerClips[i] = null;
                }
            }
        }

        private static AudioClip CriarStem(int indice, int sr)
        {
            int samples = Mathf.Max(sr, Mathf.RoundToInt(LoopSegundos * sr));
            float[] data = new float[samples];
            float beatDur = 60f / Bpm;

            // Arpejos leves alinhados em C menor / solar
            float[] arpTensao = { 130.81f, 155.56f, 196.00f, 155.56f };
            float[] arpVelocidade = { 261.63f, 329.63f, 392.00f, 523.25f };
            float[] bassPerseg = { 65.41f, 65.41f, 77.78f, 58.27f };

            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float beat = t / beatDur;
                int beatIdx = (int)beat;
                float bf = beat - beatIdx;
                float s = 0f;

                switch (indice)
                {
                    case 0: // Stealth: sub-senoide 55 Hz + pulso grave contido
                        float envS = 0.55f + 0.45f * Mathf.Sin(t * (2f * Mathf.PI / LoopSegundos));
                        s = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.42f * envS
                            + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.12f * Mathf.Exp(-bf * 3.5f);
                        break;
                    case 1: // Tensão/Busca: baixo pulsado + arpejo menor sutil
                        float arpHz = arpTensao[(beatIdx * 2 + (bf >= 0.5f ? 1 : 0)) & 3];
                        float subBf = Mathf.Repeat(bf * 2f, 1f);
                        s = Mathf.Sin(2f * Mathf.PI * 65.41f * t) * 0.30f * Mathf.Exp(-bf * 2.2f)
                            + Mathf.Sin(2f * Mathf.PI * arpHz * t) * 0.18f * Mathf.Exp(-subBf * 4.5f);
                        break;
                    case 2: // Perseguição Leve (1★-2★): bumbo 4/4 + caixa 2/4 + baixo sincopado
                        float kickFreq = Mathf.Lerp(135f, 46f, Mathf.Clamp01(bf * 5f));
                        float kick = Mathf.Sin(2f * Mathf.PI * kickFreq * bf * beatDur) * Mathf.Exp(-bf * 8f) * 0.52f;
                        float snare = (beatIdx & 1) == 1 ? Mathf.Sin(2f * Mathf.PI * 240f * bf * beatDur) * Mathf.Exp(-bf * 14f) * 0.24f : 0f;
                        float bHz = bassPerseg[(beatIdx >> 1) & 3];
                        float bass = Mathf.Sin(2f * Mathf.PI * bHz * t) * (0.28f + 0.12f * Mathf.Sin(t * 2f * Mathf.PI * 2f));
                        s = kick + snare + bass;
                        break;
                    case 3: // Ação Pesada (3★+/SWAT/Combate/Raid): percussão dobrada + baixo saturado suave + lead urgência
                        float subB = Mathf.Repeat(bf * 2f, 1f);
                        float k2 = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(150f, 44f, Mathf.Clamp01(subB * 6f)) * subB * beatDur * 0.5f) * Mathf.Exp(-subB * 9f) * 0.48f;
                        float rawBass = Mathf.Sin(2f * Mathf.PI * 58.27f * t) * 1.4f + Mathf.Sin(2f * Mathf.PI * 116.54f * t) * 0.55f;
                        float drive = rawBass / (1f + Mathf.Abs(rawBass)); // soft clip sem alocar
                        float leadHz = (beatIdx & 2) == 0 ? 311.13f : 277.18f;
                        float lead = Mathf.Sin(2f * Mathf.PI * leadHz * t) * 0.14f * Mathf.Exp(-subB * 5f);
                        s = k2 + drive * 0.36f + lead;
                        break;
                    default: // Alta Velocidade/Racha: synth solar arpejado + pulso rápido
                        float sf = Mathf.Repeat(bf * 4f, 1f);
                        int aIdx = (beatIdx * 4 + (int)(bf * 4f)) & 3;
                        float syn = Mathf.Sin(2f * Mathf.PI * arpVelocidade[aIdx] * t) * 0.22f * Mathf.Exp(-sf * 3.8f);
                        float pulse = Mathf.Sin(2f * Mathf.PI * 82.41f * t) * 0.30f * Mathf.Exp(-bf * 3.2f);
                        float kickH = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(130f, 48f, Mathf.Clamp01(bf * 6f)) * bf * beatDur) * Mathf.Exp(-bf * 9f) * 0.36f;
                        s = syn + pulse + kickH;
                        break;
                }

                // Micro-fade nas bordas para eliminar clique na costura do loop
                float edge = 1f;
                if (i < 64) edge = i / 64f;
                else if (i > samples - 65) edge = (samples - 1 - i) / 64f;
                data[i] = Mathf.Clamp(s * edge, -0.92f, 0.92f);
            }

            return CostaAudioPcm.Criar($"ScoreStem_{indice}", data, sr);
        }

        private static AudioClip CriarStinger(TipoStingerMusical tipo, int sr)
        {
            float dur = tipo switch
            {
                TipoStingerMusical.EscalouPesada => 0.85f,
                TipoStingerMusical.MissaoConcluida => 1.25f,
                _ => 1.10f
            };
            int samples = Mathf.RoundToInt(dur * sr);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)sr;
                float p = t / dur;
                float s = 0f;
                if (tipo == TipoStingerMusical.EscalouPesada)
                {
                    float env = Mathf.Exp(-p * 3.6f);
                    float raw = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(98f, 49f, p) * t) + 0.45f * Mathf.Sin(2f * Mathf.PI * 146.83f * t);
                    s = (raw / (1f + Mathf.Abs(raw))) * env * 0.85f;
                }
                else if (tipo == TipoStingerMusical.MissaoConcluida)
                {
                    float env = Mathf.Sin(Mathf.Min(1f, p * 8f) * Mathf.PI * 0.5f) * Mathf.Exp(-p * 2.1f);
                    float n = t < 0.22f ? 261.63f : t < 0.44f ? 329.63f : 392.00f;
                    s = (Mathf.Sin(2f * Mathf.PI * n * t) * 0.45f + Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.22f * p) * env;
                }
                else // EscapouLimpo: acorde maior quente
                {
                    float env = Mathf.Sin(Mathf.Min(1f, p * 6f) * Mathf.PI * 0.5f) * Mathf.Exp(-p * 2.4f);
                    s = (Mathf.Sin(2f * Mathf.PI * 261.63f * t) * 0.30f
                        + Mathf.Sin(2f * Mathf.PI * 329.63f * t) * 0.24f
                        + Mathf.Sin(2f * Mathf.PI * 392.00f * t) * 0.20f) * env;
                }
                data[i] = Mathf.Clamp(s, -0.9f, 0.9f);
            }
            return CostaAudioPcm.Criar($"ScoreStinger_{tipo}", data, sr);
        }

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
