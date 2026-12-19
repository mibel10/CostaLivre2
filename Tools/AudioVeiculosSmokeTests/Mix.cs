using System;
using System.Collections.Generic;
using CostaLivre;
using UnityEngine;
using Canal = CostaLivre.CostaAudioMix.Canal;

internal static class Mix
{
    internal static void Testar(Action<bool, string> verificar)
    {
        CostaAudioMix.Ajustar(Canal.Veiculos, .60f);
        CostaAudioMix.Ajustar(Canal.Dialogo, .82f);
        CostaAudioMix.Aplicar();
        var banco = Resources.Mixer;
        float motor = banco.Valores["VehiclesVolume"], voz = banco.Valores["DialogueVolume"],
            efeitos = banco.Valores["EffectsVolume"], rua = banco.Valores["AmbienceVolume"];
        for (int f = 0; f < 120; f++) CostaAudioMix.PriorizarFala(true, 1f / 60f, vozEmDestaque: false);
        verificar(banco.Valores["VehiclesVolume"] == motor && banco.Valores["EffectsVolume"] == efeitos &&
            banco.Valores["AmbienceVolume"] < rua, "alerta reduz só o som de fundo");
        for (int f = 0; f < 120; f++) CostaAudioMix.PriorizarFala(true, 1f / 60f, vozEmDestaque: true);
        verificar(banco.Valores["VehiclesVolume"] < motor - 3f && banco.Valores["EffectsVolume"] < efeitos - 1f &&
            banco.Valores["DialogueVolume"] == voz, "fala reduz motor/efeitos, não o canal de diálogo");
        verificar(CostaAudioMix.Nivel(Canal.Veiculos) == .60f && CostaAudioMix.Nivel(Canal.Dialogo) == .82f &&
            CostaPreferencias.Gravacoes == 2, "ducking não toca na configuração");
        float motorDucking = banco.Valores["VehiclesVolume"];
        CostaAudioMix.PriorizarFala(false, 0f, vozEmDestaque: false);
        verificar(banco.Valores["VehiclesVolume"] == motorDucking, "pausa ou dt zero mantém envelope");
        CostaAudioMix.Ajustar(Canal.Efeitos, 0f);
        CostaAudioMix.Aplicar();
        int antes = banco.Escritas;
        for (int f = 0; f < 240; f++) CostaAudioMix.PriorizarFala(false, 1f / 60f, vozEmDestaque: false);
        verificar(banco.Valores["VehiclesVolume"] == motor && banco.Valores["AmbienceVolume"] == rua &&
            banco.Valores["EffectsVolume"] == -80f && banco.Valores["DialogueVolume"] == voz,
            "recuperar preferências e não desmutar efeitos");
        verificar(banco.Escritas > antes, "rampa chegou ao mixer");
        antes = banco.Escritas;
        for (int f = 0; f < 10000; f++) CostaAudioMix.PriorizarFala(false, 1f / 60f, vozEmDestaque: false);
        verificar(banco.Escritas == antes, "mix estável para de enviar escritas");
        var fonte = new AudioSource();
        CostaAudioMix.Roteiar(fonte, Canal.Veiculos);
        verificar(fonte.outputAudioMixerGroup?.name == "Vehicles", "fonte passa pelo canal certo");
        CostaAudioMix.Roteiar(fonte, Canal.Radio);
        verificar(fonte.outputAudioMixerGroup == null, "rádio mantém volume próprio");
    }
}

// Substitutos somente neste programa .NET. Medem os parâmetros enviados,
// não a saída do Mixer/driver nem o som ouvido na Unity.
namespace UnityEngine
{
    internal enum RuntimeInitializeLoadType { SubsystemRegistration }
    internal sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType _) {} }
    internal enum AudioDataLoadState { Loaded }
    internal sealed class AudioClip { public AudioDataLoadState loadState => AudioDataLoadState.Loaded; public float length => 1f; }
    internal static class Time { public static float unscaledTime => 1f; }
    internal static class Resources
    {
        internal static readonly Audio.AudioMixer Mixer = new();
        internal static T Load<T>(string _) where T : class => Mixer as T;
    }
    internal sealed class AudioSource { public Audio.AudioMixerGroup outputAudioMixerGroup; }
    internal static class AudioListener { public static float volume; }
    internal static class Debug { internal static void LogWarning(string aviso) => throw new Exception(aviso); }
    internal static class Mathf
    {
        internal static float Clamp01(float f) => Math.Clamp(f, 0f, 1f);
        internal static float Clamp(float v, float lo, float hi) => Math.Clamp(v, lo, hi);
        internal static float Abs(float f) => Math.Abs(f);
        internal static float Max(float a, float b) => Math.Max(a, b);
        internal static float Exp(float f) => MathF.Exp(f);
        internal static float Log10(float f) => MathF.Log10(f);
        internal static float Lerp(float a, float b, float f) => a + (b - a) * f;
        internal static bool Approximately(float a, float b) => Math.Abs(a - b) < .000001f;
    }
}

namespace UnityEngine.Audio
{
    internal sealed class AudioMixerGroup(string n) { internal readonly string name = n; }
    internal sealed class AudioMixer
    {
        internal readonly Dictionary<string, float> Valores = new();
        internal int Escritas;
        internal AudioMixerGroup[] FindMatchingGroups(string n) => new AudioMixerGroup[] { new(n) };
        internal bool SetFloat(string nome, float valor)
        {
            Escritas++;
            Valores[nome] = valor;
            return true;
        }
    }
}

namespace CostaLivre
{
    internal static class CostaPreferencias
    {
        internal static int Gravacoes;
        internal static float GetFloat(string _, float valor) => valor;
        internal static void SetFloat(string _, float valor) => Gravacoes++;
    }
}
