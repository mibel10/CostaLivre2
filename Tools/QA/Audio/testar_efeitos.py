"""Testa o banco e a disputa de vozes do CostaEffects real sem iniciar o Player."""
import os
from pathlib import Path
import subprocess
import tempfile

qa = Path(__file__).resolve().parent
jogo = qa.parents[2] / "Assets/HarborPrototype"
fonte = (jogo / "CostaEffects.cs").read_text(encoding="utf8")
sons = (jogo / "CostaSomDeConducao.cs").read_text(encoding="utf8")


def trecho(inicio, fim):
    i = fonte.index(inicio)
    return fonte[i:fonte.index(fim, i)]


with tempfile.TemporaryDirectory(prefix="Efeitos-") as temp:
    pasta = Path(temp)
    (pasta / "Efeitos.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework></PropertyGroup>
</Project>""", encoding="utf8")
    for arquivo in (qa / "UnityAudio.cs", jogo / "CostaFeelConfig.cs", jogo / "CostaAudioVariation.cs"):
        (pasta / arquivo.name).write_bytes(arquivo.read_bytes())
    (pasta / "Prova.cs").write_text("""
using System;
using UnityEngine;
namespace CostaLivre {
""" + sons[sons.index("internal struct CostaSomInteracao"):].rstrip()[:-1] + """
class CostaEffects {
""" + trecho("internal enum Cue", "internal struct Footfalls") +
        trecho("private const int Rate", "private readonly CostaSpatialAudio") +
        trecho("private readonly CostaSomInteracao[]", "internal static int MarchaSonora") +
        trecho("internal bool AlertaSonoroAtivo", "private int varianteDaAgua") +
        trecho("internal void Play(Cue", "internal void RespostaDeInteracao") +
        trecho("private static CostaAudioMix.Canal CanalDoCue", "internal void SurfaceHit") +
        fonte[fonte.index("private AudioClip Get(Cue"):fonte.rindex("    }")] + """
    class Voz
    {
        public bool Playing;
        public int inicios;
        public void Stop() => Playing = false;
        public void Play(AudioClip clip, int p, float v, float a, float b, int pr, float tom, bool loop, int e, CostaAudioMix.Canal canal)
        {
            if (clip == null || clip.loadState != AudioDataLoadState.Loaded || canal != CostaAudioMix.Canal.Veiculos)
                throw new Exception("tentou tocar motor indisponível");
            Playing = true;
            inicios++;
        }
    }
    // Recorte de Drive: testar a decisão Play/Stop, sem simular chassi, posição ou DSP.
    static void TestarMotor(AudioClip clip)
    {
        var engine = new Voz();
        AudioClip engineClip = null;
        float engineGain = .2f, enginePitch = 1;
        int motor = 0, spatialAudio = 0;
        void Tocar(AudioClip clip)
        {
""" + trecho("Vector3 motor = carro.TransformPoint(", "engine.AtenuarPeloAr(").split("\n", 1)[1] + """
        }
        Tocar(clip);
        if (clip == null && engineGain != 0f) throw new Exception("ganho sem amostra");
        var valido = new AudioClip();
        Tocar(valido);
        int antes = engine.inicios;
        Tocar(null);
        if (!engine.Playing || engineClip != valido || engine.inicios != antes) throw new Exception("perdeu a amostra boa");
        valido.loadState = AudioDataLoadState.Failed;
        Tocar(null);
        if (engine.Playing || engineGain > 0f) throw new Exception("voz sem amostra válida");
    }
    static int Main()
    {
        int erros = 0;
        foreach (var falha in Enum.GetValues<AudioClip.Falha>())
        try
        {
            AudioClip.FalharEm = 0;
            Resources.Clipe = null;
            Time.unscaledTime = 0;
            var fx = new CostaEffects();
            var valido = new AudioClip();
            for (int i = 0; i < fx.feedback.Length; ++i)
                fx.feedback[i] = new AudioSource { isPlaying = true, clip = valido, priority = 96 };
            AudioClip.Modo = falha;
            AudioClip.Criados = AudioClip.Liberados = AudioClip.Tentativas = 0;
            fx.Play(Cue.Batimento);
            bool ok = falha == AudioClip.Falha.Nenhuma;
            if (fx.AlertaSonoroAtivo != ok || !fx.feedback[0].isPlaying ||
                !ok && fx.feedback[0].clip != valido) throw new Exception("interrompeu voz útil por um som inválido");
            for (int i=0; i<600; ++i)
                if ((fx.Get(Cue.CarEngine) != null) != ok) throw new Exception("motor com PCM inválido");
            if (AudioClip.Tentativas != 2 || !ok && AudioClip.Criados != AudioClip.Liberados)
                throw new Exception("vazamento ou repetição por quadro");
            TestarMotor(fx.Get(Cue.CarEngine));
            AudioClip.Modo = AudioClip.Falha.Nenhuma;
            Time.unscaledTime = 5f;
            var motor = fx.Get(Cue.CarEngine);
            if (motor == null || motor != fx.Get(Cue.CarEngine)) throw new Exception("motor não recuperado");
            fx.Play(Cue.Batimento);
            if (!fx.AlertaSonoroAtivo) throw new Exception("aviso não recuperado");
            Console.WriteLine("OK " + falha + ": pool, 600 chamadas ao banco, descarte e recuperação");
        }
        catch (Exception e)
        {
            Console.Error.WriteLine("FALHA " + falha + ": " + e);
            erros++;
        }
        foreach (Cue aviso in new[] { Cue.Alert, Cue.Batimento, Cue.Wasted, Cue.Hurt })
        {
            Resources.Clipe = new AudioClip();
            AudioClip.Modo = AudioClip.Falha.Nenhuma;
            var fx = new CostaEffects();
            for (int i = 0; i < fx.feedback.Length; ++i) fx.feedback[i] = new AudioSource();
            fx.Play(aviso);
            foreach (float nivel in new[] { 1f, 0f, .5f })
            {
                CostaAudioMix.Efeitos = nivel;
                if (fx.feedback[0].Canal != CostaAudioMix.Canal.Efeitos || !fx.feedback[0].isPlaying ||
                    fx.AlertaSonoroAtivo != (nivel > 0f))
                {
                    Console.Error.WriteLine($"FALHA {aviso}: nível {nivel}, atenuando={fx.AlertaSonoroAtivo}");
                    erros++;
                }
            }
        }
        if (erros == 0) Console.WriteLine("OK 4 avisos: normal, mudo, retomada durante a mesma reprodução");
        return erros;
    }
}}
""", encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project",
                    str(pasta / "Efeitos.csproj")], check=True)
