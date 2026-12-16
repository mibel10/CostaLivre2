"""Usa o código original de CostaSede com fontes e relógio simulados."""
import os
import re
from pathlib import Path
import subprocess
import tempfile

jogo = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype"
sede = (jogo / "CostaSede.cs").read_text(encoding="utf8")
harbor = (jogo / "HarborRun.cs").read_text(encoding="utf8")


def trecho(inicio, fim):
    i = sede.index(inicio)
    return sede[i:sede.index(fim, i)]


normal = re.search(r"sedeDaOrla\?\.(AtualizarAmbiente\(listenerArea, [^;]+\))", harbor)[1]
transicao = re.search(r"sedeDaOrla\?\.(AtualizarAmbiente\(Vector3.zero, false(?:, false)?\))", harbor)[1]
with tempfile.TemporaryDirectory(prefix="CostaVentoVila-") as temp:
    pasta = Path(temp)
    (pasta / "Vento.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NoWarn>0649</NoWarn></PropertyGroup>
</Project>""", encoding="utf8")
    (pasta / "Prova.cs").write_text("""
using System;
using System.Collections.Generic;
class CostaSede
{
    static readonly Vector3 Clube = default, Boteco = default;
""" + trecho("private readonly AudioSource vizinhanca", "internal CostaSede(") + """
    CostaSede(Transform pai)
    {
""" + trecho('vizinhanca = Som(pai,', 'private static AudioSource Som(') + """
""" + trecho("private static AudioSource Som(", "internal void Apresentar(") + """
    void AudioNormal(bool manterVento)
    {
        Vector3 listenerArea = Vector3.zero;
        float ambience = manterVento ? 1f : 0f;
        bool fala = true, palcoOcupado = false;
        int heat = 0;
        """ + normal + """;
    }
    void Transicao() { """ + transicao + """; }
    static int Main()
    {
        var primeiro = new CostaSede(new Transform());
        var vento = GameObject.Ventos[0];
        var segundo = new CostaSede(new Transform());
        var outro = GameObject.Ventos[1];
        Time.unscaledDeltaTime = .10f;
        primeiro.AudioNormal(true);
        if (vento.volume != .20f || vento.minDistance != 1.5f || vento.maxDistance != 25f ||
            vento.Inicios != 1 || !vento.loop || vento.spatialBlend != 1f)
            throw new Exception("alterou som normal ou alcance na Vila");
        primeiro.Transicao();
        if (!vento.isPlaying || MathF.Abs(vento.volume - .10f) > .00001f)
        {
            Console.Error.WriteLine("FALHA: volume após 100 ms: " + vento.volume);
            return 1;
        }
        primeiro.Transicao();
        primeiro.Transicao();
        if (vento.isPlaying || vento.volume != 0f || vento.Paradas != 1 || outro.volume != .20f || !outro.isPlaying)
            throw new Exception("loop residual ou vazou o corte à segunda instância");
        primeiro.AudioNormal(true);
        primeiro.AudioNormal(true);
        primeiro.AudioNormal(true);
        if (!vento.isPlaying || vento.volume != .20f || vento.Inicios != 2)
            throw new Exception("retomada duplicada ou ganho incorreto");
        primeiro.AudioNormal(false);
        primeiro.AudioNormal(false);
        if (vento.isPlaying) throw new Exception("fora do jogo, mas ainda há vento");
        vento.Destruida = true;
        primeiro.AudioNormal(true);
        primeiro.Transicao();
        foreach (int hz in new[] { 30, 60, 120 })
        {
            Time.unscaledDeltaTime = 1f / hz;
            var local = new CostaSede(new Transform());
            var som = GameObject.Ventos[^1];
            int quadros = 0;
            while (som.isPlaying && quadros++ < hz)
            {
                float anterior = som.volume;
                local.Transicao();
                if (som.volume > anterior || anterior - som.volume > Time.unscaledDeltaTime + .000001f)
                    throw new Exception("rampa brusca a " + hz + " Hz");
            }
            float segundos = quadros * Time.unscaledDeltaTime;
            if (som.isPlaying || som.volume != 0f || MathF.Abs(segundos - .20f) > Time.unscaledDeltaTime + .000001f)
                throw new Exception("duração incorreta a " + hz + " Hz: " + segundos);
            Console.WriteLine($"{hz} Hz: {quadros} quadros de rampa ({segundos:F3}s)");
        }
        Console.WriteLine("OK: original, rampa de 200 ms, duas sedes, parada, retomada única e referência Unity destruída");
        return 0;
    }
}
struct Vector3
{
    public static Vector3 zero => default;
    public Vector3(float x, float y, float z) {}
    public float sqrMagnitude => 0f;
    public static Vector3 operator +(Vector3 a, Vector3 b) => default;
    public static Vector3 operator -(Vector3 a, Vector3 b) => default;
}
class CostaArquipelago { public static Vector3 Vila => default; }
class Transform
{
    public Vector3 position;
    public void SetParent(Transform pai, bool manter) {}
}
class AudioClip { public float length = 2f; }
class GameObject
{
    public static readonly List<AudioSource> Ventos = new();
    readonly string nome;
    public GameObject(string nome) { this.nome = nome; }
    public T AddComponent<T>() where T : AudioSource, new()
    {
        var a = new T();
        if (nome.Contains("vento no cais")) Ventos.Add(a);
        return a;
    }
}
class AudioSource
{
    public readonly Transform transform = new();
    public AudioClip clip;
    public bool isPlaying, playOnAwake, loop, Destruida;
    public float reverbZoneMix, spatialBlend, minDistance, maxDistance, dopplerLevel, volume;
    public int priority, Inicios, Paradas;
    public AudioRolloffMode rolloffMode;
    public void Play() { if (Destruida) throw new Exception("Play na fonte destruída"); isPlaying = true; Inicios++; }
    public void Stop() { if (Destruida) throw new Exception("Stop na fonte destruída"); isPlaying = false; Paradas++; }
    public static bool operator ==(AudioSource a, AudioSource b) =>
        ReferenceEquals(a,b) || (a is null || a.Destruida) && (b is null || b.Destruida);
    public static bool operator !=(AudioSource a, AudioSource b) => !(a == b);
    public override bool Equals(object b) => ReferenceEquals(this,b);
    public override int GetHashCode() => base.GetHashCode();
}
enum AudioRolloffMode { Linear }
static class Resources { public static T Load<T>(string caminho) where T : new() => new(); }
static class Time { public static float unscaledDeltaTime, unscaledTime = 0f; }
static class CostaAudioMix
{
    public enum Canal { Ambiente }
    public static void Roteiar(AudioSource fonte, Canal c) {}
    public static bool TentarConversa(int i, AudioClip clip) => true;
    public static float GanhoLocalDoAmbiente => 1f;
}
static class Mathf
{
    public static float Min(float a, float b) => MathF.Min(a,b);
    public static float MoveTowards(float a, float b, float delta) =>
        MathF.Abs(b-a) <= delta ? b : a + MathF.Sign(b-a)*delta;
}
""", encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project", str(pasta / "Vento.csproj")], check=True)
