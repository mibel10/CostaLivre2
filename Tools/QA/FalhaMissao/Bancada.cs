// Somente os serviços externos e a entrega do dano são simulados.
// validar.py acrescenta os trechos executáveis sem reescrever as condições.
partial class Bancada
{
    enum RunState { Playing, Delivered, Caught }
    enum CursorLockMode { None, Locked }
    enum TouchControl { Nenhum, Menu, Retry }
    static class Cursor { internal static CursorLockMode lockState; internal static bool visible; }
    static class Time { internal static int frameCount; internal static float unscaledDeltaTime = .05f, timeScale; }
    static class Application { internal static bool isFocused; }
    static class Mathf
    {
        internal static int Max(int a, int b) => Math.Max(a, b);
        internal static float Min(float a, float b) => Math.Min(a, b);
        internal static float Clamp01(float n) => Math.Clamp(n, 0, 1);
        internal static float Lerp(float a, float b, float t) => a + (b - a) * t;
    }
    struct Vector3 {}
    struct Quaternion {}
    struct CostaQueda { internal bool Ativa; internal float Peso; internal void Iniciar(float peso) => Peso = peso; }
    class HarborCharacter { internal void RetirarQueda() {} }
    static string L(string en, string pt) => pt;
    class Sala { internal bool Online; }
    class Campanha
    {
        internal bool Failed, deveFalhar;
        internal bool FalharAoMorrer(Vector3 ponto, bool freteAtivo) => Failed = deveFalhar;
    }
    class Atalho { internal bool WasPressedThisFrame() => false; }
    class Menu { internal void ShowJobs() {} internal void ShowDeploy() {} }
    class Aviso { internal void Begin(string texto, float tempo, float intensidade) {} }
    readonly Sala session = new();
    readonly Campanha campaignRunner = new();
    readonly CostaDeathScreen deathScreen = new();
    readonly Atalho jobsBoard = new(), openMenu = new(), restart = new();
    readonly Menu menu = new();
    readonly Aviso transitions = new();
    RunState state;
    TouchControl comando;
    int quadroDaFalha, respostas;
    bool inMenu, aplicativoSuspenso, pausedForFocus, ParkourActive, harborJob, movimentou, letal, emMissao;
    void ClearFootInput() {}
    void FinishParkour() {}
    bool Pressed(Atalho atalho, TouchControl controle) => comando == controle;
    void ShowMenu(bool pause) { respostas++; inMenu = true; deathScreen.Cancel(); }
    void ResetRun() { respostas++; deathScreen.Cancel(); }
    bool RestaurarUltimoFrete() => false;
    bool ReiniciarReplayEmCurso() => false;
    bool RestoreCheckpoint() => false;

    void UpdateTerritories()
    {
        if (!letal || session.Online) return;
        deathScreen.BeginSolo("Morte", null);
        if (!emMissao) return;
        campaignRunner.Failed = true;
        quadroDaFalha = Time.frameCount;
        SetCursor(false);
    }
    bool AtualizarFugaDaPrisao(bool usar) { UpdateTerritories(); return false; }

    static int casos, falhas;
    void Exigir(bool ok, string nome)
    {
        casos++;
        if (ok) return;
        falhas++;
        Console.Error.WriteLine($"{nome}: {comando}, missão={emMissao}, letal={letal}, online={session.Online}");
    }
    void Verificar(bool prisao)
    {
        Application.isFocused = true;
        SetCursor(true);
        if (prisao) Prisao(); else Territorio();
        if (!letal || session.Online)
        {
            bool atalho = !prisao && (comando == TouchControl.Menu || !session.Online && comando == TouchControl.Retry);
            Exigir(movimentou != atalho && respostas == (atalho ? 1 : 0), "mudou o fluxo sem morte local");
            return;
        }
        Exigir(!movimentou && respostas == 0 && deathScreen.BlocksGameplay,
            prisao ? "a prisão liberou movimento" : "a morte deixou passar entrada");
        if (!emMissao) return;
        SetCursor(true);
        Exigir(!AceitarRespostaDaFalha && Cursor.lockState == CursorLockMode.None && Cursor.visible,
            "recaptura no quadro da falha");
        for (int i = 0; i < 100; i++) deathScreen.Tick(true);
        Exigir(deathScreen.Active && !AceitarRespostaDaFalha, "morte avançou em pausa");
        for (int i = 0; i < 100; i++) deathScreen.Tick(false);
        Exigir(!deathScreen.Active && !AceitarRespostaDaFalha, "F5 reutilizado no mesmo quadro");
        Time.frameCount++;
        Application.isFocused = false;
        Exigir(!AceitarRespostaDaFalha, "tentativa sem foco");
        Application.isFocused = true;
        Exigir(AceitarRespostaDaFalha, "não liberou a tentativa");
        campaignRunner.Failed = false;
        SetCursor(true);
        Exigir(Cursor.lockState == CursorLockMode.Locked && !Cursor.visible, "cursor não voltou ao jogo");
    }
    static int Main()
    {
        foreach (var comando in Enum.GetValues<TouchControl>())
        foreach (var valor in Enumerable.Range(0, 16))
        {
            var jogo = new Bancada { comando = comando, letal = (valor & 1) != 0, emMissao = (valor & 2) != 0 };
            jogo.session.Online = (valor & 4) != 0;
            jogo.Verificar((valor & 8) != 0);
        }
        TestarOutrosDanos();
        Console.WriteLine($"Falha de missão: {casos} verificações, {falhas} falhas.");
        return falhas == 0 ? 0 : 1;
    }
}
