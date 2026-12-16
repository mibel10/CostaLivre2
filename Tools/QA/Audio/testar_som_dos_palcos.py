"""Exercita os comandos de áudio do palco à medida que a câmera muda de região."""
import os
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory

raiz = (Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[3]) / "Assets/HarborPrototype"
fonte = (raiz / "HarborRunBanda.cs").read_text(encoding="utf8")
regra = (raiz / "CostaBanda.cs").read_text(encoding="utf8")


def trecho(inicio, fim):
    i = fonte.index(inicio)
    return fonte[i:fonte.index(fim, i)]


principal = """
using System;
using System.Collections.Generic;
using CostaLivre;
using UnityEngine;
class HarborRun
{
    readonly CostaBanda bandaSolo = new();
    readonly Sessao session = new();
    readonly Camera followCamera = new(), player = new();
    readonly int[] ultimasNotasDaBanda = new int[3];
    readonly AudioSource[] audioDosPalcos = { new(), new(), new() };
    static readonly AudioClip[] notas = { new(0), new(1), new(2) };
    int sessaoDaBanda, ultimoPulsoDaBanda = -1, palcoComSom = -1;
""" + trecho("private int ultimoQuadroDaBanda", "private float bandaVistaEm") + """
    float bandaVistaEm;
    class Sessao { public bool Online; public CostaBanda.Vista BandaRecebida; }
    class Camera { public readonly Pose transform = new(); }
    class Pose { public Vector3 position; }
    AudioClip NotaDePalco(int instrumento, int nota) => notas[nota];
""" + trecho("private CostaBanda.Vista BandaAtual", "private void MontarPalcos") + trecho(
    "private void AtualizarPalcos()", "private AudioClip NotaDePalco") + """
    static int falhas;
    static void Verificar(bool confirma, string mensagem)
    {
        if (confirma) return;
        Console.Error.WriteLine("FALHA: " + mensagem);
        falhas++;
    }

    static CostaBanda.Vista Vista(int id, int local) => new()
    {
        id = id, local = local, tempo = .12f, fase = CostaBanda.Fase.Tocando,
        sequencias = new[] { 1, 0, 0 }, notas = new[] { 2, 0, 0 }
    };

    static void SomDoPalco()
    {
        foreach (string motivo in new[] { "fora da região", "banda encerrou", "banda nova no mesmo palco", "mudou de palco" })
        {
            var h = new HarborRun();
            var b = Vista(24, 1);
            h.session.Online = true;
            h.session.BandaRecebida = b;
            Vector3 palco = CostaBanda.Locais[b.local];
            h.followCamera.transform.position = new(palco.x + 4, palco.y, palco.z);
            AudioSource som = h.audioDosPalcos[1];
            h.AtualizarPalcos();
            h.AtualizarPalcos();
            Verificar(som.Oneshots.Count == 2 && som.Oneshots[0] == (1, .17f) &&
                      som.Oneshots[1] == (2, .66f) && som.volume == .53f, "volume e notas perto do palco");
            int paradas = som.Paradas;
            switch (motivo)
            {
                case "fora da região":
                    h.followCamera.transform.position = new(palco.x + 26, palco.y, palco.z);
                    b.sequencias[0]++;
                    b.tempo = .85f;
                    break;
                case "banda encerrou":
                    h.session.BandaRecebida = null;
                    break;
                case "banda nova no mesmo palco":
                    h.session.BandaRecebida = Vista(25, 1);
                    break;
                case "mudou de palco":
                    h.followCamera.transform.position = CostaBanda.Locais[2];
                    h.session.BandaRecebida = Vista(25, 2);
                    break;
            }
            h.AtualizarPalcos();
            h.AtualizarPalcos();
            int pendentes = motivo == "banda nova no mesmo palco" ? 2 : 0;
            Verificar(som.Pendentes == pendentes && som.Paradas == paradas + 1,
                      $"silêncio imediato do palco ao mudar: {motivo}");
            if (motivo == "fora da região")
            {
                h.followCamera.transform.position = palco;
                int antes = som.Oneshots.Count;
                h.AtualizarPalcos();
                Verificar(som.Oneshots.Count == antes, "não reproduz notas anteriores ao retorno");
                int notasAteVoltar = som.Oneshots.Count;
                b.sequencias[0]++;
                h.AtualizarPalcos();
                h.AtualizarPalcos();
                Verificar(som.Oneshots.Count == notasAteVoltar + 1 && som.Oneshots[^1] == (2, .66f),
                          "nota nova dentro dos 25 m toca exatamente uma vez");
            }
            if (motivo == "mudou de palco")
                Verificar(h.audioDosPalcos[2].Pendentes == 2, "preserva som do novo palco");
            Console.WriteLine("Verificado: " + motivo);
        }
    }

    static void Quadro(float tempo)
    {
        Time.unscaledTime = tempo;
        Time.frameCount++;
    }

    static HarborRun Ensaiar()
    {
        Quadro(0f);
        var h = new HarborRun();
        if (!h.bandaSolo.Inscrever(1, 0, 0, Time.unscaledTime) ||
            !h.bandaSolo.Iniciar(1, 1, Time.unscaledTime))
            throw new Exception("Não iniciou ensaio solo.");
        return h;
    }

    static void SaidaEReentrada()
    {
        var h = Ensaiar();
        AudioSource canal = h.audioDosPalcos[0];
        Quadro(3f);
        if (!h.bandaSolo.Tocar(1, 1, 2, Time.unscaledTime))
            throw new Exception("Não registrou nota do músico solo.");
        _ = h.BandaAtual; // Leitor alternativo preenche o cache antes da atualização do palco.
        h.AtualizarPalcos();
        Verificar(canal.Oneshots.Count == 2 && canal.Oneshots[^1] == (2, .66f), "pulso e nota inicial");

        Quadro(3.2f);
        h.player.transform.position = new(3.1f, 0, 0); // Deixou a área de participação (3 m).
        h.followCamera.transform.position = new(7f, 0, 0); // Ainda ouve o palco (25 m).
        var vistaAntes = h.BandaAtual;
        Verificar(vistaAntes.sequencias[0] == 1, "pré-condição: nota válida no cache anterior");
        h.AtualizarPalcos();
        Verificar(canal.Oneshots.Count == 2 && canal.Oneshots[^1] == (2, .66f),
                  "saída não toca a sequência zerada como nota 0");
        Verificar(canal.Paradas == 1, "fonte para no próprio quadro da saída");
        Verificar(h.BandaAtual == null, "outros leitores não recebem a apresentação encerrada");
        h.AtualizarPalcos();
        Verificar(canal.Paradas == 1, "repetir o quadro não manda parar de novo");

        h.player.transform.position = default;
        if (!h.bandaSolo.Inscrever(1, 0, 0, Time.unscaledTime))
            throw new Exception("Não permitiu inscrição para novo ensaio.");
        Verificar(h.BandaAtual?.id == 2 && h.BandaAtual.fase == CostaBanda.Fase.Inscricao,
                  "mesmo quadro vê a nova inscrição depois da saída");
        if (!h.bandaSolo.Iniciar(1, 2, Time.unscaledTime))
            throw new Exception("Não permitiu iniciar novo ensaio.");
        Verificar(h.BandaAtual?.fase == CostaBanda.Fase.Tocando && MathF.Abs(h.BandaAtual.tempo + 3f) < 1e-6f,
                  "mesmo quadro vê a contagem do novo ensaio");
        Quadro(6.2f);
        _ = h.BandaAtual;
        if (!h.bandaSolo.Tocar(1, 2, 1, Time.unscaledTime))
            throw new Exception("Não registrou primeira nota da nova sessão.");
        h.AtualizarPalcos();
        h.AtualizarPalcos();
        Verificar(canal.Oneshots.Count == 4 && canal.Oneshots[^1] == (1, .66f),
                  "ensaio novo toca primeira nota uma vez mesmo após reset da sequência");
        Console.WriteLine($"Saída e reentrada: {canal.Oneshots.Count} comandos de áudio, {canal.Paradas} parada(s)");
    }

    static void MudancasPeloRelogio()
    {
        var h = Ensaiar();
        Quadro(3f + 24 * .68f);
        Verificar(h.BandaAtual?.fase == CostaBanda.Fase.Tocando, "pré-condição: cache preenchido antes do tick");
        h.AtualizarPalcos();
        Verificar(h.BandaAtual?.fase == CostaBanda.Fase.Resultado, "passa para resultado no mesmo quadro");
        Quadro(Time.unscaledTime + 15f);
        Verificar(h.BandaAtual?.fase == CostaBanda.Fase.Resultado, "pré-condição: resultado ainda no cache");
        h.AtualizarPalcos();
        Verificar(h.BandaAtual == null, "resultado expirado deixa de ocupar palco sem atraso");
        Console.WriteLine("Atualização de fase e expiração verificadas no mesmo quadro");
    }

    static void RevisaoECacheEstavel()
    {
        var h = Ensaiar();
        Quadro(3f);
        var antes = h.BandaAtual;
        bool aceita = h.bandaSolo.Tocar(1, 1, 0, Time.unscaledTime);
        var depois = h.BandaAtual;
        Verificar(aceita && depois.notasCertas == 1 && !ReferenceEquals(antes, depois),
                  "mesmo quadro expõe a pontuação nova, além dos arrays compartilhados");
        Verificar(!h.bandaSolo.Tocar(1, 1, 0, Time.unscaledTime) && ReferenceEquals(depois, h.BandaAtual),
                  "nota rejeitada não invalida o cache");
        h.AtualizarPalcos();
        for (int i = 0; i < 1000; i++) h.AtualizarPalcos();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100_000; i++)
        {
            h.AtualizarPalcos();
            if (!ReferenceEquals(depois, h.BandaAtual))
                throw new Exception("Cache alocou outra vista no caminho estável.");
        }
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        Verificar(bytes == 0, "não deve alocar em leituras estáveis do mesmo quadro");
        Console.WriteLine($"Cache estável: 100.000 atualizações/leituras, {bytes} bytes alocados");
        h.bandaSolo.Sair(1);
        Verificar(h.BandaAtual == null, "saída manual também invalida o cache");
    }

    static int Main()
    {
        SomDoPalco();
        SaidaEReentrada();
        MudancasPeloRelogio();
        RevisaoECacheEstavel();
        return falhas == 0 ? 0 : 1;
    }
}
namespace CostaLivre
{
    static class CostaText { public static string L(string en, string pt) => pt; }
    static class CostaSede
    {
        public static Vector3 Clube => default;
        public static bool Perto(Vector3 pe, Vector3 marco) => (pe - marco).sqrMagnitude <= 3f * 3f;
    }
    static class CostaAudioMix { public const float GanhoLocalDaMusica = .53f; }
}
namespace UnityEngine
{
    sealed record AudioClip(int Nota);
    class AudioSource
    {
        public float volume;
        public int Paradas, Pendentes;
        public readonly List<(int, float)> Oneshots = new();
        public void Stop() { Paradas++; Pendentes = 0; }
        public void PlayOneShot(AudioClip clip, float ganho) { Pendentes++; Oneshots.Add((clip.Nota, ganho)); }
    }
    static class Time { public static float unscaledTime; public static int frameCount; }
    static class Mathf
    {
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static float Abs(float x) => MathF.Abs(x);
        public static int FloorToInt(float f) => (int)MathF.Floor(f);
        public static int RoundToInt(float f) => (int)MathF.Round(f);
    }
    readonly record struct Vector3(float x, float y, float z)
    {
        public float sqrMagnitude => x*x + y*y + z*z;
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
    }
}
"""

with TemporaryDirectory(prefix="CostaSomPalco-") as tmp:
    p = Path(tmp)
    (p / "SomPalco.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NoWarn>0649</NoWarn></PropertyGroup>
</Project>""", encoding="utf8")
    (p / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>", encoding="utf8")
    (p / "CostaBanda.cs").write_text(regra, encoding="utf8")
    (p / "Program.cs").write_text(principal, encoding="utf8")
    sys.exit(subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release",
                            "--project", str(p / "SomPalco.csproj")]).returncode)
