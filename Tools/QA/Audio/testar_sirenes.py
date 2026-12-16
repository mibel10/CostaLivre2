"""Executa a seleção real de sirenes e as notificações no HarborRun com fontes simuladas."""
import os
from pathlib import Path
import subprocess
import tempfile

jogo = Path(__file__).resolve().parents[3] / "Assets/HarborPrototype"
policia = (jogo / "CostaPoliceSystem.cs").read_text(encoding="utf8")
harbor = (jogo / "HarborRun.cs").read_text(encoding="utf8")
cidade = (jogo / "CostaUrbanAudio.cs").read_text(encoding="utf8")


def trecho(fonte, inicial, final):
    p = fonte.index(inicial)
    return fonte[p:fonte.index(final, p)]


def antes_de(metodo, inicio, fim):
    return trecho(harbor[harbor.index(metodo):], inicio, fim)


suprimir = trecho(harbor, "score.CombatBlend, fala, palcoOcupado,", ");").split(",", 3)[-1]
inicio_distante = ("internal void PararSireneDaRua()" if "internal void PararSireneDaRua()" in cidade
                   else "private void PararSirene()")
with tempfile.TemporaryDirectory(prefix="CostaSirenes-") as temp:
    pasta = Path(temp)
    (pasta / "Sirenes.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework><NoWarn>0649;0219;0169;0414</NoWarn></PropertyGroup>
</Project>""", encoding="utf8")
    (pasta / "Prova.cs").write_text("""
using System;
using System.Linq;
class HarborRun
{
    readonly CostaPoliceSystem policeSystem = new();
    readonly Predio city = new();
    readonly CostaUrbanAudio urbanAudio = new();
    readonly Auxiliar farolLocal = new(), effects = new(), menu = new(), vozFrete = new(), sedeDaOrla = new();
    readonly Sessao session = new();
    bool inMenu, aplicativoSuspenso, pausedForFocus, SuprimeDistante;
    class Auxiliar
    {
        public void Suspender() {}
        public void PararVeiculo() {}
        public void PararVentoDaVila() {}
        public void Silenciar(bool imediato) {}
        public void SilenciarAmbiencia(bool imediato) {}
        public void Pausar(bool pausa) {}
        public void CancelarMedicaoInterrompida() {}
    }
    class Predio { public readonly Auxiliar Interiors = new(); }
    class Sessao { public bool Online; }
    void InterromperPtt() {}

    void Foco(bool focused)
    {
        Application.isFocused = focused;
""" + antes_de("private void OnApplicationFocus(bool focused)", "if (!focused)", "if (!bootReady)") + """
    }
    void Pausa(bool paused)
    {
        aplicativoSuspenso = paused;
""" + antes_de("private void OnApplicationPause(bool paused)", "if (paused)", "if (!bootReady") + """
    }
    void AtualizarAudio()
    {
""" + antes_de("private void LateUpdate()", "bool online = session?.Online == true;", "if (!quiet && !closeShot && !online") + """
        SuprimeDistante = """ + suprimir + """;
    }

    static int Main()
    {
        int falhas = 0;
        foreach (bool mobile in new[] { false, true })
        foreach (string motivo in new[] { "foco", "aplicativo", "menu" })
        {
            var h = new HarborRun();
            Application.isMobilePlatform = mobile;
            Application.isFocused = true;
            var p = h.policeSystem;
            void Exigir(bool ok, string motivoFalha)
            {
                if (ok) return;
                Console.Error.WriteLine($"FALHA {motivo}/{(mobile ? "mobile" : "desktop")}: {motivoFalha}");
                falhas++;
            }

            h.AtualizarAudio();
            p.Atualizar(5);
            const int limite = 2;
            Exigir(p.Vozes.Count(v => v.Playing) == limite && p.TemSireneAtiva, "orçamento normal de sirenes");
            Exigir(p.Vozes[0].Posicao == 8f && p.Vozes[1].Posicao == 24f,
                "seleção real das duas viaturas mais próximas");
            Exigir(p.Vozes[0].Ganho == .22f && p.Vozes[0].Tom == 1f, "ganho/tom/rota");
            Exigir(h.SuprimeDistante == false, "silenciou a paisagem antes da ocorrência");
            var distante = h.urbanAudio.Fonte;
            distante.Playing = true;
            distante.PausarApi();
            foreach (var v in p.Vozes) v.PausarApi();
            if (motivo == "foco") h.Foco(false);
            if (motivo == "aplicativo") h.Pausa(true);
            if (motivo == "menu") { h.inMenu = true; h.AtualizarAudio(); }
            Exigir(!p.TemSireneAtiva && p.Vozes.All(v => !v.Playing && !v.Pausada), "guardou sirene que já estava pausada no sistema");

            if (motivo != "menu")
            {
                distante.RetomarApi();
                Exigir(!distante.Playing, "sirene distante retomou sem quadro (a voz e o rádio não fazem parte dela)");
            }

            h.AtualizarAudio();
            Exigir(h.SuprimeDistante, "camada distante não foi suprimida durante a pausa");
            // Update de host/réplica no mesmo método, até durante o menu.
            p.Atualizar(5);
            p.Atualizar(5);
            Exigir(p.Vozes.All(v => !v.Playing) && !p.TemSireneAtiva, "snapshot rearmou sirene durante pausa");

            if (motivo == "foco") h.Foco(true);
            if (motivo == "aplicativo") h.Pausa(false);
            h.inMenu = false;
            foreach (var v in p.Vozes) v.RetomarApi();
            Exigir(p.Vozes.All(v => !v.Playing), "retomou sem quadro autorizando áudio");
            h.AtualizarAudio();
            Exigir(h.SuprimeDistante, "sirene distante reabriu antes de revalidar as viaturas");
            p.Atualizar(0);
            Exigir(!p.TemSireneAtiva && p.Vozes.All(v => !v.Playing), "reativou viatura após perseguição encerrada");
            h.AtualizarAudio();
            Exigir(!h.SuprimeDistante, "continuou silenciando o clima normal após a retomada");

            int antes = p.Vozes.Sum(v => v.Inicios);
            p.Atualizar(5);
            p.Atualizar(5);
            Exigir(p.TemSireneAtiva && p.Vozes.Count(v => v.Playing) == limite &&
                p.Vozes.Sum(v => v.Inicios) == antes + limite,
                "não revalidou as viaturas ou duplicou o som");
            Console.WriteLine($"Verificado {motivo}/{(mobile ? "mobile" : "desktop")}");
        }
        return falhas;
    }
}
class CostaUrbanAudio
{
    float incidentUntil = 20f, sirenGain = .2f;
    bool sireneSolicitada = true;
    readonly CostaSpatialAudio.Voice siren = new();
    public CostaSpatialAudio.Voice Fonte => siren;

    // Apenas para o callback existente de suspensão do app, cuja parada
    // de ambiente já tem a prova integral em testar_transicao_ambiente.py.
    public void Silenciar(bool imediato) { if (imediato) PararSirene(); }
""" + trecho(cidade, inicio_distante, "private void UpdateSiren(") + """
}
class CostaPoliceSystem
{
""" + trecho(policia, "private const int MaxSirenes", "internal Vector3 LastKnownPosition") + """
    readonly PatrolCar[] patrolCars = { new(170f), new(24f), new(8f), new(4f, blindado: true), new(47f) };
    readonly bool SwatAtiva;
    readonly Efeitos effects = new();
    class Efeitos { public readonly CostaSpatialAudio WorldAudio = new(); }
    class PatrolCar
    {
        public bool Active = true, Sirene = true, Blindado;
        public RootTransform Root;
        public PatrolCar(float x, bool blindado = false) { Root = new(new(x)); Blindado = blindado; }
    }
    class RootTransform { public Vector3 position; public RootTransform(Vector3 p) => position = p; }
    public CostaSpatialAudio.Voice[] Vozes => sirenes;
    public CostaPoliceSystem()
    {
        for (int i = 0; i < sirenes.Length; i++) sirenes[i] = new();
        sirenClip = new();
    }
    public void Atualizar(int nivel) => AtualizarSirenes(nivel, nivel > 0 ? FaseProcura.Contato : FaseProcura.Nenhuma, .016f);
""" + trecho(policia, "internal bool TemSireneAtiva", "private float CalcularPercursoSemObstaculo") + """
}
enum FaseProcura { Nenhuma, Contato }
enum AudioDataLoadState { Loaded }
class AudioClip { public AudioDataLoadState loadState = AudioDataLoadState.Loaded; }
class ResourceRequest { public bool isDone; public object asset; }
static class CostaAudioMix { public enum Canal { Veiculos } }
class CostaSpatialAudio
{
    public bool TryGetListener(out Vector3 p) { p = new(0f); return true; }
    public class Voice
    {
        public bool Playing, Pausada;
        public int Inicios;
        public float Posicao, Ganho, Tom;
        public void Play(AudioClip clip, Vector3 ponto, float ganho, float near, float max, int pr, float tom, bool loop, CostaSpatialAudio a, CostaAudioMix.Canal c)
        {
            if (clip == null || near != 9f || max != 165f || !loop || pr != 92 || c != CostaAudioMix.Canal.Veiculos)
                throw new Exception("mudou a voz do mixer");
            Move(ponto, ganho, tom);
            Playing = true;
            Pausada = false;
            Inicios++;
        }
        public void Move(Vector3 v, float ganho, float tom) { Posicao = v.X; Ganho = ganho; Tom = tom; }
        public void Stop() => Playing = Pausada = false;
        public void PausarApi() { Pausada = Playing; Playing = false; }
        public void RetomarApi() { Playing |= Pausada; Pausada = false; }
        public void AtenuarPeloAr(float a) {}
        public void Update(CostaSpatialAudio a, float blend, float tick) {}
    }
}
static class Application { public static bool isMobilePlatform, isFocused; }
readonly struct Vector3 {
    public readonly float X;
    public Vector3(float x) => X = x;
    public float sqrMagnitude => X * X;
    public static Vector3 up => default;
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.X + b.X);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.X - b.X);
    public static Vector3 operator *(Vector3 a, float v) => new(a.X * v);
}
static class Mathf
{
    public static float Min(float a, float b) => MathF.Min(a,b);
    public static float Exp(float f) => MathF.Exp(f);
    public static float Sqrt(float f) => MathF.Sqrt(f);
    public static float InverseLerp(float a, float b, float p) => Math.Clamp((p-a)/(b-a),0f,1f);
    public static float Lerp(float a, float b, float p) => a+(b-a)*p;
    public static float SmoothStep(float a, float b, float p) => Lerp(a,b,p*p*(3f-2f*p));
}
""", encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project", str(pasta / "Sirenes.csproj")], check=True)
