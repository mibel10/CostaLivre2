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


# Delimitar pela última atribuição de áudio, não pelo if da perseguição que vem depois.
late = harbor[harbor.index("private void LateUpdate()"):]
notificacoes = late[late.index("bool online = session?.Online == true;"):
                    late.index(";", late.index("bool retomandoSirenes =")) + 1]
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
    readonly Auxiliar farolLocal = new(), effects = new(), menu = new(), vozFrete = new(), sedeDaOrla = new(),
        deathScreen = new(), sideJobs = new();
    readonly Sessao session = new();
    bool inMenu, aplicativoSuspenso, pausedForFocus, SuprimeDistante;
    class Auxiliar
    {
        public void Suspender() {}
        public void Cancel() {}
        public void PararVeiculo() {}
        public void PararVentoDaVila() {}
        public void Silenciar(bool imediato) {}
        public void SilenciarAmbiencia(bool imediato) {}
        public void Pausar(bool pausa) {}
        public void CancelarMedicaoInterrompida() {}
    }
    class Predio { public readonly Auxiliar Interiors = new(); }
    class Sessao { public bool Online; }
    bool photoActive;
    void SuspenderLanterna() {}
    void EncerrarBoliche22() {}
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
""" + notificacoes + """
        SuprimeDistante = """ + suprimir + """;
    }

    void AbrirMenu(bool pause)
    {
""" + antes_de("private void ShowMenu(bool pause = false)", "deathScreen.Cancel();", "hud?.HideMeters();") + """
    }
    void FecharMenu()
    {
""" + antes_de("private void ResumeRun(bool restored", "inMenu = false;", "lastInputTime =") + """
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
        foreach (bool mobile in new[] { false, true })
        {
            Application.isMobilePlatform = mobile;
            var p = new CostaPoliceSystem();
            var a = p.Vozes[0];
            var b = p.Vozes[1];
            for (int i = 0; i < 600; ++i) p.Atualizar(0);
            if (a.Paradas != 0 || b.Paradas != 0) throw new Exception("Stop sem perseguição");
            p.Atualizar(5);
            b.PausarApi();
            p.Audiveis(1);
            for (int i = 0; i < 600; ++i) p.Atualizar(5);
            b.RetomarApi();
            if (a.Paradas != 0 || !a.Playing || b.Paradas != 1 || b.Playing || !p.TemSireneAtiva)
                throw new Exception("2→1 deve parar uma única vez a voz dispensada, mesmo pausada");
            p.Audiveis(0);
            for (int i = 0; i < 600; ++i) p.Atualizar(5);
            if (a.Paradas != 1 || b.Paradas != 1 || a.Playing || b.Playing || p.TemSireneAtiva)
                throw new Exception("1→0 sem viatura audível");
            p.Audiveis(2);
            p.Atualizar(5);
            if (!a.Playing || !b.Playing || a.Inicios != 2 || b.Inicios != 2 || !p.TemSireneAtiva)
                throw new Exception("0→2 não rearmou as duas vozes");
            a.PausarApi();
            p.Atualizar(0);
            p.Atualizar(0);
            a.RetomarApi();
            if (a.Playing || b.Playing || a.Paradas != 2 || b.Paradas != 2 || p.TemSireneAtiva)
                throw new Exception("2→0 deixou uma voz ou repetiu a parada");
            Console.WriteLine($"Verificado 0→2→1→0→2→0, {(mobile ? "mobile" : "desktop")}: 4 paradas");
        }
        foreach (bool menuPausa in new[] { true, false })
        {
            var h = new HarborRun();
            Application.isFocused = true;
            const int procurado = 5;
            var distante = h.urbanAudio.Fonte;
            h.urbanAudio.EscutarDistante(procurado, 10f);
            h.urbanAudio.EscutarDistante(procurado, 10f);
            h.urbanAudio.EscutarDistante(procurado, 10f);
            if (distante.Inicios != 1 || distante.Ganho <= .003f) throw new Exception("fixture não abriu sirene antiga");
            h.AbrirMenu(menuPausa);
            h.FecharMenu();
            // Não ocorreu LateUpdate, troca de foco, suspensão nem alteração no nível de procura.
            if (distante.Playing)
            {
                Console.Error.WriteLine("FALHA: sirene antiga tocando depois do menu sem quadro");
                falhas++;
            }
            h.AtualizarAudio();
            if (!h.SuprimeDistante) h.urbanAudio.EscutarDistante(procurado, 35f);
            if (distante.Inicios != 2 || distante.Posicao != 35f || distante.Ganho != 0f)
            {
                Console.Error.WriteLine("FALHA: não abriu um novo fade na posição atual da ocorrência");
                falhas++;
            }
            h.urbanAudio.EscutarDistante(procurado, 35f);
            if (distante.Inicios != 2 || distante.Ganho <= 0f)
            {
                Console.Error.WriteLine("FALHA: não recuperou volume ou duplicou sirene válida");
                falhas++;
            }
            Console.WriteLine($"Verificado abre/fecha {(menuPausa ? "pausa" : "título")} sem quadro, nível 5");
        }
        return falhas;
    }
}
class CostaUrbanAudio
{
    float incidentUntil = 20f, sirenGain = .2f;
    bool sireneSolicitada = true;
    readonly CostaSpatialAudio.Voice siren = new();
    readonly CostaSpatialAudio space = new();
    readonly AudioClip[] clips = { null, null, null, null, new AudioClip() };
    readonly Random random = new(2);
    float sirenAt = 30f, presence = 1f;
    Vector3 incident;
    public CostaSpatialAudio.Voice Fonte => siren;
    public void EscutarDistante(int nivel, float ponto)
    {
        Time.unscaledDeltaTime = 1f / 60f;
        UpdateSiren(default, .3f, nivel, new Vector3(ponto), .13f, 1f);
    }
    static Vector3 OnRoad(Vector3 p, float adiante) => new(p.X + adiante);
    static float Between(float a, float b) => a;

    // Apenas para o callback existente de suspensão do app, cuja parada
    // de ambiente já tem a prova integral em testar_transicao_ambiente.py.
    public void Silenciar(bool imediato) { if (imediato) PararSirene(); }
""" + trecho(cidade, inicio_distante, "private static Vector3 OnRoad(") + """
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
    public void Audiveis(int n)
    {
        for (int i = 0; i < patrolCars.Length; ++i)
            patrolCars[i].Active = i == 2 && n >= 1 || i == 1 && n >= 2;
    }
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
static class CostaAudioMix
{
    public enum Canal { Veiculos, Ambiente }
    public static bool AmbienteAudivel => true;
    public static float GanhoLocalDoAmbiente => 1f;
}
static class CostaCity { public const float HighwayStart = 200f; }
static class Time { public static float unscaledDeltaTime; }
class CostaSpatialAudio
{
    public bool TryGetListener(out Vector3 p) { p = new(0f); return true; }
    public class Voice
    {
        public bool Playing, Pausada;
        public int Inicios, Paradas;
        public float Posicao, Ganho, Tom;
        public Vector3 Position => new(Posicao);
        public void Play(AudioClip clip, Vector3 ponto, float ganho, float near, float max, int pr, float tom, bool loop, CostaSpatialAudio a, CostaAudioMix.Canal c)
        {
            bool distante = c == CostaAudioMix.Canal.Ambiente;
            if (clip == null || near != 9f || max != (distante ? 178f : 165f) || !loop || pr != (distante ? 96 : 92))
                throw new Exception("mudou a voz do mixer");
            Move(ponto, ganho, tom);
            Playing = true;
            Pausada = false;
            Inicios++;
        }
        public void Move(Vector3 v, float ganho, float tom) { Posicao = v.X; Ganho = ganho; Tom = tom; }
        public void Stop() { Paradas++; Playing = Pausada = false; }
        public void PausarApi() { Pausada = Playing; Playing = false; }
        public void RetomarApi() { Playing |= Pausada; Pausada = false; }
        public void AtenuarPeloAr(float a) {}
        public void Update(CostaSpatialAudio a, float blend, float tick) {}
    }
}
static class Application { public static bool isMobilePlatform, isFocused; }
readonly struct Vector3 {
    public readonly float X;
    public float z => X;
    public static float Distance(Vector3 a, Vector3 b) => MathF.Abs(a.X - b.X);
    public static Vector3 Lerp(Vector3 a, Vector3 b, float p) => new(Mathf.Lerp(a.X,b.X,p));
    public Vector3(float x) => X = x;
    public float sqrMagnitude => X * X;
    public static Vector3 up => default;
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.X + b.X);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.X - b.X);
    public static Vector3 operator *(Vector3 a, float v) => new(a.X * v);
}
static class Mathf
{
    public static int Max(int a, int b) => Math.Max(a,b);
    public static float Min(float a, float b) => MathF.Min(a,b);
    public static int Clamp(int v, int a, int b) => Math.Clamp(v,a,b);
    public static float Exp(float f) => MathF.Exp(f);
    public static float Sqrt(float f) => MathF.Sqrt(f);
    public static float InverseLerp(float a, float b, float p) => Math.Clamp((p-a)/(b-a),0f,1f);
    public static float Lerp(float a, float b, float p) => a+(b-a)*p;
    public static float SmoothStep(float a, float b, float p) => Lerp(a,b,p*p*(3f-2f*p));
}
""", encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "-c", "Release", "--project", str(pasta / "Sirenes.csproj")], check=True)
