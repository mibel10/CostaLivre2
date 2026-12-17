// Apenas dublês .NET para os contratos de áudio exercitados por esta prova.
using System;
namespace CostaLivre
{
    static class CostaAcousticScene { internal enum Floor { Stone, Asphalt, Earth, Wood, Metal, Carpet, Grass, Water, Sand } }
    enum FaseProcura { Nenhuma, Contato }
    static class CostaText { internal static bool Portuguese => true; }
    static class CostaAudioMix
    {
        internal enum Canal { Interface, Efeitos, Ambiente, Veiculos, Personagem }
        internal static float Efeitos = 1f;
        internal static float Nivel(Canal canal) => canal == Canal.Efeitos ? Efeitos : 1f;
        internal static void Roteiar(UnityEngine.AudioSource fonte, Canal canal) => fonte.Canal = canal;
    }
}
namespace UnityEngine
{
    class Object
    {
        public static void Destroy(Object obj) { if (obj is AudioClip) AudioClip.Liberados++; }
    }
    class MonoBehaviour : Object { public readonly GameObject gameObject = new("Jogo"); }
    class GameObject : Object
    {
        public GameObject(string nome) { }
        public readonly Transform transform = new();
        public T AddComponent<T>() where T : new() => new();
    }
    class Transform { public void SetParent(Transform pai, bool manter) { } }
    static class Time { public static float unscaledTime; }
    static class Random { public static float Range(float a, float b) => b; }
    static class Resources { public static AudioClip Clipe; public static T Load<T>(string caminho) where T : class => Clipe as T; }
    enum AudioDataLoadState { Loaded, Failed }
    class AudioClip : Object
    {
        public AudioDataLoadState loadState = AudioDataLoadState.Loaded;
        public enum Falha { Nenhuma, Criar, Escrever }
        public static Falha Modo;
        public static int Tentativas, Criados, Liberados, FalharEm;
        public static System.Collections.Generic.List<AudioClip> Capturas;
        public string Nome;
        public int Quadros, Canais, Taxa;
        public float[] Pcm;
        private static bool FalhaAtiva => FalharEm == 0 || FalharEm == Tentativas;
        public static AudioClip Create(string nome, int n, int canais, int hz, bool fluxo)
        {
            Tentativas++;
            if (FalhaAtiva && Modo == Falha.Criar) return null;
            Criados++;
            return new AudioClip { Nome = nome, Quadros = n, Canais = canais, Taxa = hz };
        }
        public bool SetData(float[] pcm, int inicio)
        {
            if (FalhaAtiva && Modo == Falha.Escrever) return false;
            if (Capturas != null)
            {
                if (inicio != 0 || pcm.Length != Quadros * Canais)
                    throw new InvalidOperationException("PCM inacabado ou com duração incorreta");
                // A Unity copia os valores para o clipe durante SetData.
                Pcm = (float[])pcm.Clone();
                Capturas.Add(this);
            }
            return true;
        }
    }
    class AudioSource : Object
    {
        public static int Toques;
        public CostaLivre.CostaAudioMix.Canal Canal;
        public bool playOnAwake, isPlaying;
        public float spatialBlend, reverbZoneMix, pitch, volume;
        public int priority;
        public AudioClip clip;
        public void Play()
        {
            if (clip == null || (priority == 104 && (Canal != CostaLivre.CostaAudioMix.Canal.Interface || volume is < .18f or > .22f)))
                throw new InvalidOperationException("clique sem clipe, rota ou ganho");
            isPlaying = true;
            Toques++;
        }
        public void Stop() => isPlaying = false;
        public void PlayOneShot(AudioClip aviso, float nivel)
        {
            if (aviso == null || Canal != CostaLivre.CostaAudioMix.Canal.Efeitos || nivel != .35f)
                throw new InvalidOperationException("rádio sem clipe, rota ou ganho");
            Toques++;
        }
    }
    static class Mathf
    {
        public const float PI = MathF.PI;
        public static float SmoothStep(float a, float b, float t) => Lerp(a, b, t*t*(3-2*t));
        public static float Sin(float t) => MathF.Sin(t);
        public static float Exp(float t) => MathF.Exp(t);
        public static float Min(float a, float b) => MathF.Min(a,b);
        public static int Clamp(int v, int a, int b) => Math.Clamp(v,a,b);
        public static float Clamp(float v, float a, float b) => Math.Clamp(v,a,b);
        public static int RoundToInt(float v) => (int)MathF.Round(v);
        public static float Clamp01(float t) => Math.Clamp(t,0f,1f);
        public static float Lerp(float a, float b, float t) => a + (b-a) * Clamp01(t);
    }
}
