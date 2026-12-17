"""Voz real com dublês .NET instrumentados. Não mede o DSP, a CPU nativa ou os FPS."""
import os
from pathlib import Path
import subprocess
import tempfile

fonte = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype/CostaSpatialAudio.cs"


def voz(codigo):
    inicio = codigo.index("internal sealed class Voice")
    fim = codigo.index("private readonly Voice[] transients;", inicio)
    relevancia = codigo.index("private static float Relevancia(", fim)
    return codigo[inicio:fim] + codigo[relevancia:codigo.index(";", relevancia) + 1]


dubles = """
using System;
using System.Numerics;
using System.Runtime.CompilerServices;

static class Time { public static float unscaledTime; }
class AudioClip { }
enum AudioRolloffMode { Linear, Custom }
enum AudioSourceCurveType { CustomRolloff }
class Keyframe { public Keyframe(float a, float b) { } }
class AnimationCurve { public AnimationCurve(params Keyframe[] keys) { } }
class Transform
{
    public Vector3 position;
    public void SetParent(Transform pai, bool manter) { }
}
class GameObject
{
    public static AudioSource Fonte;
    public static AudioLowPassFilter Filtro;
    public readonly Transform transform = new();
    public GameObject(string nome) { }
    public T AddComponent<T>() where T : new()
    {
        var item = new T();
        if (item is AudioSource s) { Fonte = s; s.Emissor = transform; }
        if (item is AudioLowPassFilter f) Filtro = f;
        return item;
    }
}
class AudioSource
{
    public Transform Emissor;
    public int Consultas, Tons, Inicios, Paradas, priority;
    public float Tom, volume, spatialBlend, reverbZoneMix, dopplerLevel, minDistance, maxDistance, spread;
    public bool loop, playOnAwake, isPlaying;
    public AudioClip clip;
    public AudioRolloffMode rolloffMode;
    public CostaAudioMix.Canal Canal;
    public Transform transform { [MethodImpl(MethodImplOptions.NoInlining)] get { Consultas++; return Emissor; } }
    public float pitch { [MethodImpl(MethodImplOptions.NoInlining)] set { Tons++; Tom = value; } }
    public void Play() { Inicios++; isPlaying = true; }
    public void Stop() { Paradas++; isPlaying = false; }
    public void SetCustomCurve(AudioSourceCurveType tipo, AnimationCurve curva) { }
}
class AudioLowPassFilter
{
    public float lowpassResonanceQ, cutoffFrequency;
    public int Consultas, Escritas;
    public bool Ativo;
    public bool enabled
    {
        [MethodImpl(MethodImplOptions.NoInlining)] get { Consultas++; return Ativo; }
        set { Escritas++; Ativo = value; }
    }
}
static class CostaAudioMix
{
    public enum Canal { Dialogo, Interface, Ambiente, Veiculos, Efeitos }
    public static void Roteiar(AudioSource s, Canal canal) => s.Canal = canal;
}
static class Mathf
{
    public static float Abs(float v) => MathF.Abs(v);
    public static float Min(float a, float b) => MathF.Min(a,b);
    public static float Sqrt(float v) => MathF.Sqrt(v);
    public static float Clamp01(float v) => Math.Clamp(v,0f,1f);
    public static float Lerp(float a, float b, float t) => a + (b-a)*Clamp01(t);
    public static float InverseLerp(float a, float b, float v) => Clamp01((v-a)/(b-a));
}
"""

ambiente = """
class CostaSpatialAudio
{
    public float? Amostra;
    public int Raios;
    public Vector3 Ultimo;
    public bool Fundo;
    public float Alcance;
    float? Obstruction(Vector3 ponto, float longe, bool fundo)
    {
        Raios++; Ultimo = ponto; Fundo = fundo; Alcance = longe;
        return Amostra;
    }
"""

teste = """
class Prova
{
    static void Exigir(bool certo, string motivo)
    {
        if (!certo) throw new Exception(motivo);
    }
    static void Main()
    {
        var audio = new CostaSpatialAudio { Amostra = 0f };
        var voz = new CostaSpatialAudio.Voice(new Transform(), "Motor");
        var s = GameObject.Fonte;
        var f = GameObject.Filtro;
        var clipe = new AudioClip();
        var ponto = new Vector3(3, 4, 5);
        voz.Play(clipe, ponto, .5f, 3.5f, 45f, 144, 1f, true, audio, CostaAudioMix.Canal.Veiculos);
        for (int i=0; i<1200; ++i)
        {
            Time.unscaledTime = i/60f;
            ponto.X = i;
            voz.Move(ponto, .5f, 1f);
            voz.Update(audio, 1f, .18f);
            Exigir(voz.Position == ponto && s.Emissor.position == ponto && s.volume == .5f &&
                s.Tom == 1f && !f.Ativo && s.Inicios == 1 && s.Paradas == 1, "posição ou voz mudou");
        }
        Exigir(audio.Raios > 100 && audio.Raios < 120 && audio.Fundo && audio.Alcance == 45f, "cadência");
        int tons = s.Tons, raios = audio.Raios;
        float fino = MathF.BitIncrement(1f);
        voz.Move(ponto, 0f, fino);
        Exigir(s.Tom == fino, "mudança de pitch de 1 ULP perdida");
        voz.AtenuarPeloAr(.025f);
        voz.AtualizarAtiva(audio, 1f, .18f, 21f);
        Exigir(!f.Ativo && s.volume == 0f, "limite do ar e silêncio");
        voz.AtenuarPeloAr(MathF.BitIncrement(.025f));
        voz.AtualizarAtiva(audio, 1f, .18f, 21.01f);
        Exigir(f.Ativo && f.cutoffFrequency < 22000, "filtro de ar inativo");

        s.isPlaying = false;
        Time.unscaledTime = 22f;
        voz.Update(audio, 1f, .18f);
        Exigir(!voz.Playing && audio.Raios == raios + 1, "voz pausada consultou o mundo");
        s.isPlaying = true;
        s.Emissor.position += Vector3.UnitZ;
        audio.Amostra = null;
        voz.Update(audio, 1f, .18f);
        Exigir(audio.Ultimo == ponto + Vector3.UnitZ && audio.Raios == raios + 2, "posição antiga");
        audio.Amostra = .5f;
        voz.AtenuarPeloAr(0f);
        voz.AtualizarAtiva(audio, 1f, .18f, 22.02f);
        Exigir(!f.Ativo && audio.Raios == raios + 2, "orçamento indisponível");
        voz.AtualizarAtiva(audio, 1f, .18f, 22.04f);
        Exigir(f.Ativo && audio.Raios == raios + 3, "nova tentativa de oclusão");
        voz.Stop();
        audio.Amostra = 0;
        voz.Play(new AudioClip(), ponto, .75f, 1, 20, 60, 1f, false, audio, CostaAudioMix.Canal.Dialogo);
        Exigir(!f.Ativo && s.Tom == 1f && s.volume == .75f && s.reverbZoneMix == 0f &&
            s.clip != clipe && !audio.Fundo && s.Inicios == 2 && s.Paradas == 3, "reuso da voz");
        voz.Move(ponto, .75f, fino);
        Exigir(s.Tom == fino, "reuso herdou pitch anterior");
        Console.WriteLine($"1200 passos estáveis: {tons} pitch; consultas transform={s.Consultas}, filtro={f.Consultas}");
        Exigir(tons == 1 && s.Consultas <= 1 && f.Consultas <= 2 && f.Escritas == 5,
            "acessos nativos redundantes");
    }
}
"""


def executar(codigo):
    with tempfile.TemporaryDirectory(prefix="CostaVozEspacial-") as temp:
        pasta = Path(temp)
        projeto = pasta / "Voz.csproj"
        projeto.write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup>
<OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NuGetAudit>false</NuGetAudit>
</PropertyGroup></Project>""", encoding="utf8")
        (pasta / "Prova.cs").write_text(codigo, encoding="utf8")
        subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project", str(projeto)], check=True)


if __name__ == "__main__":
    executar(dubles + ambiente + voz(fonte.read_text(encoding="utf8")) + "}" + teste)
