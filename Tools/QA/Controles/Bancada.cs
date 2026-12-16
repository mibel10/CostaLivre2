// Os controles, o relógio, o teclado virtual e os serviços são uma bancada .NET.
// O script importa as decisões de produção: não há renderização nem dispositivo físico.
using UnityEngine;
using UnityEngine.InputSystem;

namespace UnityEngine
{
    static class Application
    {
        internal static string persistentDataPath;
        internal static bool isFocused = true, isMobilePlatform;
        internal static int targetFrameRate;
    }
    static class QualitySettings { internal static int vSyncCount; }
    static class Debug { public static void LogWarning(string msg) => throw new Exception(msg); }
    static class Time { internal static int frameCount; internal static float realtimeSinceStartup, timeScale = 1f; }
    static class PlayerPrefs
    {
        public static bool HasKey(string chave) => false;
        public static int GetInt(string chave, int padrao) => padrao;
        public static string GetString(string chave, string padrao) => padrao;
        public static float GetFloat(string chave, float padrao) => padrao;
    }
    static class JsonUtility
    {
        static readonly System.Text.Json.JsonSerializerOptions opcoes = new() { IncludeFields = true };
        public static T FromJson<T>(string json) => System.Text.Json.JsonSerializer.Deserialize<T>(json, opcoes);
        public static string ToJson<T>(T valor) => System.Text.Json.JsonSerializer.Serialize(valor, opcoes);
    }
    enum TouchScreenKeyboardType { Default }
    class TouchScreenKeyboard
    {
        internal enum Status { Visible, Done }
        internal Status status;
        internal static bool isSupported;
        internal string text;
        internal static TouchScreenKeyboard Open(params object[] valores) => new();
    }
}
namespace UnityEngine.InputSystem
{
    class Gamepad
    {
        internal static Gamepad[] all;
        internal bool added = true, enabled = true;
        internal readonly Botao buttonSouth = new();
    }
    enum Key { F, T, H, B, Enter, NumpadEnter, Escape, F6, F7 }
    class Botao
    {
        public Key keyCode;
        public string name => keyCode.ToString().ToLowerInvariant();
        public bool wasPressedThisFrame;
    }
    class Keyboard
    {
        internal static Keyboard current = new();
        internal Botao[] allKeys = Enum.GetValues<Key>().Select(k => new Botao { keyCode = k }).ToArray();
        internal Botao tKey => allKeys[(int)Key.T];
        internal Botao hKey => allKeys[(int)Key.H];
        internal Botao f6Key => allKeys[(int)Key.F6];
        internal Botao escapeKey => allKeys[(int)Key.Escape];
        internal Botao enterKey => allKeys[(int)Key.Enter];
        internal Botao numpadEnterKey => allKeys[(int)Key.NumpadEnter];
    }
    class Mouse
    {
        public static Mouse current;
        public Botao leftButton, rightButton, middleButton, forwardButton, backButton;
    }
    class InputBinding
    {
        internal enum DisplayStringOptions { DontIncludeInteractions }
        internal bool isComposite, isPartOfComposite;
        internal string name, path, effectivePath;
    }
    class InputAction
    {
        internal readonly List<InputBinding> bindings;
        public InputAction(string path) => bindings = new() { new() { path = path, effectivePath = path } };
        public void ApplyBindingOverride(int i, string p) => bindings[i].effectivePath = p;
        public void RemoveBindingOverride(int i) => bindings[i].effectivePath = bindings[i].path;
        public string GetBindingDisplayString(int i, InputBinding.DisplayStringOptions opt) =>
            bindings[i].effectivePath.Split('/')[1].ToUpperInvariant();
    }
}
namespace CostaLivre
{
    static class CostaText
    {
        public static bool Portuguese = true;
        public static string L(string en, string pt) => Portuguese ? pt : en;
    }
    static class HarborGraphics { internal static bool PerfilLeveDoLauncher; }

    internal partial class Bancada
    {
        private bool inMenu, chatOpen, cursorPreso = true;
        private string chatDraft, enviada;
        private TouchScreenKeyboard chatKeyboard;
        private enum FieldOverlay { None, Heists }
        private FieldOverlay overlay;
        private readonly Sala session = new(), deathScreen = new();
        private class Sala
        {
            public bool Online = true, BlocksGameplay, BlocksWorld;
            public void Stop() {}
            public int pedidos;
            public void Request(string acao, int valor)
            {
                Exigir(acao == "seat" && valor == 0, "pedido trocado");
                pedidos++;
            }
        }
        private static bool MenuSimplificado;
        private readonly CostaBindings bindings = new();
        private int pausasPtt;
        private void InterromperPtt() => pausasPtt++;
        private void SetCursor(bool preso) => cursorPreso = preso;
        private void AbrirPlanejadorDeGolpe() => overlay = FieldOverlay.Heists;
        private void SendOnlineChat(string texto) => enviada = texto;
        private static string L(string en, string pt) => CostaText.L(en, pt);

        private Gamepad primeiroPad = new(), secondPad = new();
        private readonly object secondPlayer = new(), football;
        private readonly Sala minigames = new(), haptics = new();
        private bool esperandoControles, miraAlternadaP2, pausedForFocus, aplicativoSuspenso;
        private float escalaAntesDosControles, escalaAntesDaSuspensao;
        private bool ControlesInterrompidos => esperandoControles && secondPlayer != null;
        private void LimitarControlesLocais() {}
        private void ClearFootInput() {}
        private void StopSplitScreen() => throw new Exception("2P encerrado ao reconectar");

        private void TestarRetomadaDaDupla()
        {
            session.Online = false;
            Gamepad.all = new[] { primeiroPad, secondPad };
            foreach (bool perdeuFoco in new[] { false, true })
            {
                Time.timeScale = .75f;
                secondPad.added = false;
                Exigir(AtualizarControlesLocais() && Time.timeScale == 0f, "controle desconectado não pausou");
                if (perdeuFoco)
                {
                    Application.isFocused = false;
                    PausarPorFoco();
                    secondPad.added = true;
                    Exigir(AtualizarControlesLocais() && esperandoControles && Time.timeScale == 0f,
                        "2P retomou em segundo plano");
                    Application.isFocused = true;
                    RestaurarDoFoco();
                }
                secondPad.added = true;
                secondPad.buttonSouth.wasPressedThisFrame = true;
                Exigir(AtualizarControlesLocais() && !esperandoControles && Time.timeScale == .75f,
                    "A do controle recuperado não pode provocar um salto");
                secondPad.buttonSouth.wasPressedThisFrame = false;
                Exigir(!AtualizarControlesLocais(), "2P continuou bloqueado depois da retomada");
            }
            Time.timeScale = 1f;
        }

        private Bancada()
        {
            foreach (var (tecla, nome) in new[] { ("f", "Vehicle"), ("t", "Threaten"), ("h", "Holster"), ("b", "PushToTalk") })
                bindings.Add(new InputAction("<Keyboard>/" + tecla), nome, nome, nome, 2);
        }

        private static int verificacoes;
        private static void Exigir(bool ok, string descricao)
        {
            if (!ok) throw new Exception(descricao);
            verificacoes++;
        }

        private static void Teclas(params Key[] teclas)
        {
            Time.frameCount++;
            foreach (var botao in Keyboard.current.allKeys)
                botao.wasPressedThisFrame = teclas.Contains(botao.keyCode);
        }

        private void Apertar(params Key[] teclas)
        {
            Teclas(teclas);
            Quadro();
        }

        private void Trocar(Key tecla, int outraAcao)
        {
            bindings.Begin(0);
            bindings.Tick();
            Exigir(bindings.Waiting && bindings.Conflict < 0, "o quadro da seleção não pode remapear");
            Teclas(tecla);
            bindings.Tick();
            Exigir(bindings.Conflict == outraAcao, "colisão não confirmada");
            bindings.SwapConflict();
            Exigir(!bindings.Waiting && bindings.Name(outraAcao) == "F", "troca sem dono");
            Exigir(bindings.NameByKey("Vehicle") == tecla.ToString(), "rótulo do veículo");
        }

        private void Gravar(int limite)
        {
            Exigir(frameCap == 60 && !vsync && bindings.Name(0) == "F", "perfil inicial");
            Apertar(Key.Enter);
            Exigir(!chatOpen && session.pedidos == 0, "Enter não deve acionar atalhos por padrão");
            Apertar(Key.H);
            Exigir(session.pedidos == 1, "H abre banco");
            Apertar(Key.T);
            Exigir(chatOpen && !cursorPreso && pausasPtt == 1, "T abre chat e interrompe transmissão");
            chatDraft = "teste";
            Apertar(Key.F6);
            Exigir(chatOpen && chatDraft == "teste" && overlay == FieldOverlay.None, "F6 sobre chat");
            Apertar(Key.H);
            Exigir(session.pedidos == 1, "banco durante digitação");
            Apertar(Key.Enter);
            Exigir(!chatOpen && enviada == "teste" && cursorPreso, "submissão do chat");
            Apertar(Key.F6);
            Exigir(overlay == FieldOverlay.Heists, "F6 fora do chat");
            overlay = FieldOverlay.None;
            foreach (var reservada in new[] { Key.F6, Key.F7, Key.Enter })
            {
                bindings.Begin(0);
                Teclas(reservada);
                bindings.Tick();
                Exigir(bindings.Waiting && bindings.Error != "" && bindings.Name(0) == "F", "tecla reservada");
                bindings.Cancel();
            }
            Trocar(Key.H, 2);
            Exigir(bindings.Label(0).Contains("Enter: banco"), "descoberta do novo atalho");
            Apertar(Key.H);
            Exigir(session.pedidos == 1, "H do carro não pode pedir troca de banco");
            Apertar(Key.Enter);
            Exigir(session.pedidos == 2 && !chatOpen, "Enter abre banco após remapear H");
            Apertar(Key.H,Key.Enter);
            Exigir(session.pedidos == 2, "prioridade do carro com H simultâneo");
            Apertar(Key.T);
            Apertar(Key.Enter);
            Exigir(!chatOpen && session.pedidos == 2, "enviar a mensagem não deve trocar de banco");
            bindings.Reset();
            Exigir(bindings.Name(0) == "F" && bindings.Label(0) == "Vehicle", "reset limpa atalho");
            Trocar(Key.T, 1);
            Apertar(Key.T);
            Exigir(!chatOpen && bindings.NameByKey("PushToTalk") == "B", "T remapeado");
            Apertar(Key.T, Key.Enter);
            Exigir(!chatOpen, "prioridade do carro com T simultâneo");
            inMenu = true; Apertar(Key.Enter); inMenu = false;
            Exigir(!chatOpen, "menu não abre chat");
            deathScreen.BlocksGameplay = true; Apertar(Key.Enter); deathScreen.BlocksGameplay = false;
            Exigir(!chatOpen, "não abrir chat durante morte");
            session.Online = false; Apertar(Key.Enter); session.Online = true;
            Exigir(!chatOpen, "não abrir chat em solo");
            Apertar(Key.Enter);
            Exigir(chatOpen, "Enter abre chat com T remapeado");
            Apertar(Key.Escape);
            Exigir(!chatOpen && cursorPreso, "escape devolve controle");
            frameCap = FrameCapValido(limite);
            vsync = true;
            ApplyFrameSettings();
            Exigir(Application.targetFrameRate == limite && QualitySettings.vSyncCount == (limite < 0 ? 0 : 1), "limite/VSync");
            TestarRetomadaDaDupla();
            CostaPreferencias.Encerrar();
        }

        private void Reabrir(int limite)
        {
            Exigir(frameCap == limite && vsync == (limite != -1), "limite perdeu estado ao reiniciar");
            Exigir(bindings.Name(0) == "T" && bindings.Name(1) == "F" && bindings.Label(0).Contains("Enter: chat"), "atalhos reabertos");
            Apertar(Key.T);
            Exigir(!chatOpen, "T do carro após reiniciar");
            Apertar(Key.Enter);
            Exigir(chatOpen, "Enter após reiniciar");
            session.Online = false;
            Apertar();
            Exigir(!chatOpen && cursorPreso, "desconexão fecha chat");
            CostaPreferencias.SetString("CostaBind.Holster", "<Keyboard>/enter");
            CostaPreferencias.SetString("CostaBind.PushToTalk", "<Keyboard>/f6");
            var antigo = new Bancada();
            antigo.Apertar(Key.Enter);
            antigo.Apertar(Key.F6);
            Exigir(!antigo.chatOpen && antigo.overlay == FieldOverlay.None && antigo.bindings.Label(0) == "Vehicle",
                "atalho de sala não deve atropelar perfil legado");
            Application.isMobilePlatform = true;
            Exigir(FrameCapValido(-1) == 60 && FrameCapValido(45) == 45, "limites mobile");
            Application.isMobilePlatform = false;
            MenuSimplificado = true;
            Exigir(FrameCapValido(-1) == 60 && FrameCapValido(0) == 60, "limites simplificados");
            CostaPreferencias.Encerrar();
        }

        public static void Main(string[] args)
        {
            Application.persistentDataPath = args[0];
            int limite = int.Parse(args[1]);
            var teste = new Bancada();
            if (args[2] == "gravar") teste.Gravar(limite);
            else teste.Reabrir(limite);
            Console.WriteLine($"{args[2]} {limite}: {verificacoes} verificações.");
        }
    }
}
