"""Exercita o despacho de áudio durante a transição e o fade real da camada urbana."""
import os
from pathlib import Path
import subprocess
import tempfile

jogo = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype"
harbor = (jogo / "HarborRun.cs").read_text(encoding="utf8")
cidade = (jogo / "CostaUrbanAudio.cs").read_text(encoding="utf8")
paisagem = (jogo / "CostaPaisagemSonora.cs").read_text(encoding="utf8")


def trecho(fonte, primeiro, ultimo):
    i = fonte.index(primeiro)
    return fonte[i:fonte.index(ultimo, i)]


def antes_de(fonte, raiz, primeiro, ultimo):
    return trecho(fonte[fonte.index(raiz):], primeiro, ultimo)


with tempfile.TemporaryDirectory(prefix="CostaSomAmbiente-") as temp:
    pasta = Path(temp)
    (pasta / "Som.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NoWarn>0649;0414</NoWarn></PropertyGroup>
</Project>""", encoding="utf8")
    (pasta / "Prova.cs").write_text("""
using System;
class HarborRun
{
    bool TransicaoDaSala, worldLoadFailed, trocandoSlot, aplicativoSuspenso, pausedForFocus, inMenu, pauseMenu, quiet;
    object secondPlayer = null;
    readonly Policia policeSystem = new();
    class Policia { public void DefinirSirenesSuspensas(bool pausada) {} }
    readonly Farol farolLocal = new();
    readonly Voz vozFrete = new();
    bool photoActive;
    void SuspenderLanterna() {}
    void EncerrarBoliche22() {}
    void InterromperPtt() {}
    class Farol { public void Suspender() {} }
    class Voz { public void Pausar(bool p) {} }
    readonly Menu menu = new();
    readonly Efeitos effects = new();
    readonly Sede sedeDaOrla = new();
    readonly Cidade city = new();
    readonly CostaUrbanAudio urbanAudio = new();
    class Menu {
        public void SuspenderFotografia(bool dupla) {}
        public void InterromperMedicaoEmAndamento() {}
        public void CancelarMedicaoInterrompida() {}
    }
    class Sede {
        public void AtualizarAmbiente(Vector3 ponto, bool ativo, bool vento = false) {}
        public void PararVentoDaVila() {}
    }
    class Efeitos {
        public void PararVeiculo() { Paradas++; }
        public void UpdateWorldAudio(bool ativo, Vector3 v) {}
        public int Paradas;
    }
    class Interiores {
        public int Fades;
        public bool Parou;
        public void SilenciarAmbiencia(bool imediato = false) { if (imediato) Parou = true; else Fades++; }
    }
    class Cidade { public readonly Interiores Interiors = new(); }
    void LateUpdateAudio()
    {
""" + antes_de(harbor, "private void LateUpdate()", "if (TransicaoDaSala)", "if (worldReady && !blockingWorldLoad") + """
    }
    void NotificarSO(bool paused)
    {
""" + antes_de(harbor, "private void OnApplicationPause(bool paused)", "if (paused)", "if (!bootReady") + """
    }
    float AlvoNormal()
    {
""" + trecho(harbor, "float ambience = ", "bool palcoOcupado") + """
        return ambience;
    }
""" + trecho(harbor, "private void SilenciarAmbiencia()", "private Vector3? NearbyPoliceVehicle") + """
    static int Main()
    {
        int falhas = 0;
        foreach (int hz in new[] { 30, 60, 120 })
        foreach (int saida in new[] { 0, 1, 2, 3 })
        {
            var h = new HarborRun();
            h.TransicaoDaSala = saida == 0;
            h.worldLoadFailed = saida == 1;
            h.trocandoSlot = saida == 2;
            var voz = h.urbanAudio.wind;
            voz.Play();
            voz.volume = .7f;
            Time.unscaledDeltaTime = 1f / hz;
            for (int i = 0; i < 2 * hz; i++) h.LateUpdateAudio();
            bool esperarFim = saida < 3;
            if (voz.isPlaying == esperarFim || (h.city.Interiors.Fades > 0) != esperarFim ||
                (h.effects.Paradas > 0) != esperarFim)
            {
                Console.Error.WriteLine($"FALHA: transição {saida}, {hz} Hz, antigo tocando={voz.isPlaying}");
                falhas++;
            }
            else Console.WriteLine($"OK: estado {saida}, {hz} Hz");
            bool interrompida = !voz.isPlaying;
            int inicios = voz.Inicios;
            h.TransicaoDaSala = h.worldLoadFailed = h.trocandoSlot = false;
            h.urbanAudio.Retomar();
            h.urbanAudio.Retomar();
            if (voz.Inicios != inicios + (interrompida ? 1 : 0)) throw new Exception("duplicou loop na retomada");
        }

        var a = new HarborRun();
        if (a.AlvoNormal() != 1f) throw new Exception("alterou gameplay");
        a.inMenu = a.quiet = true;
        if (a.AlvoNormal() != 0f) throw new Exception("alterou tela inicial");
        a.pauseMenu = true;
        if (a.AlvoNormal() != .31f) throw new Exception("perdeu a cauda no menu de pausa intencional");
        a.pausedForFocus = true;
        if (a.AlvoNormal() != 0f) throw new Exception("alterou pausa de foco");
        a.inMenu = a.quiet = a.pausedForFocus = false;
        a.aplicativoSuspenso = true;
        if (a.AlvoNormal() != 0f)
        {
            Console.Error.WriteLine("FALHA: novo loop permitido durante suspensão");
            falhas++;
        }
        else Console.WriteLine("OK: suspensão, menu inicial, pausa intencional, foco e retorno");
        foreach (bool app in new[] { false, true })
        {
            a = new HarborRun();
            var sons = a.urbanAudio.Acordar();
            foreach (AudioSource v in sons) v.Pause();
            a.NotificarSO(false);
            if (Array.Exists(sons, v => !v.Pausada)) throw new Exception("parou som durante a notificação de retorno");
            if (app) a.NotificarSO(true);
            else a.urbanAudio.Silenciar(imediato: true);
            foreach (AudioSource v in sons) v.UnPause();
            if (Array.Exists(sons, v => v.isPlaying) || app && !a.city.Interiors.Parou)
            {
                Console.Error.WriteLine("FALHA: som pausado retomou no ganho antigo: " + (app ? "notificação" : "silêncio imediato"));
                falhas++;
            }
            else Console.WriteLine("OK: sem retomada de bed, conversa ou detalhe obsoleto, via " +
                (app ? "notificação de pausa" : "silêncio imediato"));
        }
        return falhas;
    }
}
class CostaUrbanAudio
{
    readonly AudioSource streets = new(), chuvaNaRua = new();
    public readonly AudioSource wind = new();
    readonly Paisagem paisagem = new();
    readonly AudioSource conversa = new();
    void PararConversaDaRua() => conversa.Stop();
    public void Retomar() { MixBed(wind, .7f, .12f); }
    public AudioSource[] Acordar()
    {
        AudioSource[] sons = { wind, streets, chuvaNaRua, conversa, paisagem.agua, paisagem.detalhe };
        foreach (var v in sons) { v.Play(); v.volume = .7f; }
        return sons;
    }
    internal class Paisagem
    {
        internal readonly AudioSource agua = new(), detalhe = new();
        bool tocando = true;
        float ganho = .7f, ganhoDetalhe = .7f;
        Vector3 posicao;
        float tom;
        int alvo, toque, espaco;
        void MoverDetalhe(float volume, float blend) { if (volume == 0f) detalhe.Stop(); }
""" + trecho(paisagem, "internal void Silenciar(float blend)", "internal void Release()") + """
    }
    float presence = 1f, proximaAmostraDaZona;
    void AfinarVento(float alvo, float blend) {}
    void AtualizarConversa(Vector3 ouvinte, bool ativa, float noite, float agora, float blend)
    {
        if (conversa.isPlaying && !ativa && blend == 1f) conversa.Stop();
    }
    void SilenciarSirene(float blend) {}
    void AtualizarMotores(object carro, float blend, Vector3 posicao, bool silenciar) {}
""" + trecho(cidade, "private static void MixBed(", "private void SilenciarSirene(") + """
}
struct Vector3 { public static Vector3 zero => default; }
static class Time { public static float unscaledDeltaTime, unscaledTime = 0f; }
enum AudioDataLoadState { Loaded }
class AudioClip { public AudioDataLoadState loadState = AudioDataLoadState.Loaded; }
class AudioSource
{
    public readonly AudioClip clip = new();
    public float volume;
    public bool isPlaying, Pausada;
    public bool Playing => isPlaying;
    public int Inicios;
    public void Play() { isPlaying = true; Inicios++; }
    public void Stop() => isPlaying = Pausada = false;
    public void Pause() { Pausada = isPlaying; isPlaying = false; }
    public void UnPause() { if (Pausada) isPlaying = true; Pausada = false; }
    public void Update(int p, float x, float y) {}
    public void Move(Vector3 p, float x, float y) {}
}
static class Mathf
{
    public static float Exp(float f) => MathF.Exp(f);
    public static float Min(float a, float b) => MathF.Min(a,b);
    public static float Abs(float f) => MathF.Abs(f);
    public static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t,0f,1f);
}
""", encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project", str(pasta / "Som.csproj")], check=True)
