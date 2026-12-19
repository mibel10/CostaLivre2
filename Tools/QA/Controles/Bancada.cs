// Os controles, o relógio, o teclado virtual e os serviços são uma bancada .NET.
// O script importa as decisões de produção: não há renderização nem dispositivo físico.
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace UnityEngine
{
    static class Application
    {
        internal static string persistentDataPath;
        internal static bool isFocused = true, isMobilePlatform;
        internal static int targetFrameRate;
    }
    readonly record struct Vector2(float X, float Y)
    {
        internal float sqrMagnitude => X * X + Y * Y;
    }
    static class QualitySettings { internal static int vSyncCount; }
    static class Debug { public static void LogWarning(string msg) => throw new Exception(msg); }
    static class Time { internal static int frameCount; internal static float realtimeSinceStartup, timeScale = 1f, unscaledTime; }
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
    class InputControl
    {
        internal string name;
        internal object parent;
    }
    class Gamepad
    {
        internal static Gamepad[] all;
        internal static Gamepad current;
        internal bool added = true, enabled = true;
        internal string layout = "Gamepad";
        internal sealed class Eixo
        {
            internal Vector2 Valor;
            internal Vector2 ReadValue() => Valor;
            internal Vector2 ReadUnprocessedValue() => Valor;
        }
        internal readonly Eixo dpad = new(), leftStick = new(), rightStick = new();
        internal readonly ButtonControl buttonSouth, buttonWest, startButton;
        internal readonly ButtonControl buttonEast = new(), buttonNorth = new(), leftShoulder = new(),
            rightShoulder = new(), leftStickButton = new(), rightStickButton = new(), selectButton = new(),
            leftTrigger = new(), rightTrigger = new();
        internal readonly InputControl[] allControls;
        internal Gamepad()
        {
            buttonSouth = new() { name = "buttonSouth", parent = this };
            buttonWest = new() { name = "buttonWest", parent = this };
            startButton = new() { name = "start", parent = this };
            allControls = new[] { buttonSouth, buttonWest, startButton };
        }
    }
    enum Key { F, T, H, B, Enter, NumpadEnter, Escape, F6, F7, W, Backspace, G, J, Digit0 }
    class Botao
    {
        public Key keyCode;
        public string name => keyCode == Key.Digit0 ? "0" : keyCode.ToString().ToLowerInvariant();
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
        internal Botao backspaceKey => allKeys[(int)Key.Backspace];
        internal Botao gKey => allKeys[(int)Key.G];
        internal Botao jKey => allKeys[(int)Key.J];
        internal Botao digit0Key => allKeys[(int)Key.Digit0];
        internal Botao this[Key tecla] => allKeys[(int)tecla];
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
        internal static bool ApertouLs;
        internal readonly string name;
        internal readonly List<InputBinding> bindings;
        public InputAction(string path, string nome = "")
        {
            name = nome;
            bindings = new() { new() { path = path, effectivePath = path } };
        }
        public void ApplyBindingOverride(int i, string p) => bindings[i].effectivePath = p;
        public void RemoveBindingOverride(int i) => bindings[i].effectivePath = bindings[i].path;
        public string GetBindingDisplayString(int i, InputBinding.DisplayStringOptions opt) =>
            bindings[i].effectivePath.Split('/')[1].ToUpperInvariant();
        public bool WasPressedThisFrame() => bindings.Any(b => b.effectivePath == "<Gamepad>/leftStickPress"
            ? ApertouLs
            : Keyboard.current?.allKeys.Any(k => k.wasPressedThisFrame &&
                string.Equals("<Keyboard>/" + k.name, b.effectivePath, StringComparison.OrdinalIgnoreCase)) == true);
    }
}
namespace UnityEngine.InputSystem.Controls
{
    class ButtonControl : InputControl
    {
        internal bool wasPressedThisFrame, isPressed;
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
    static class CostaHudLayout
    {
        internal enum Plataforma { Padrao, Xbox }
        internal static Plataforma Atual;
    }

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
        private class Carro { public bool IsBike; }
        private Carro car;
        // A bancada injeta o consumo da ação; as regras de fuga pertencem à sessão.
        private bool travaDeAcaoAPe, fugaConsumiuEntrada;
        private bool InteragirFugaDaSala() => fugaConsumiuEntrada;
        private float buzinaEm;
        private int entregas, buzinas, retiradas;
        private InputAction buzina, holsterKey;
        private enum TouchControl { Use, Holster }
        private readonly Toque touch = new();
        private class Toque
        {
            public TouchControl? ToqueAtual;
            public bool Pressed(TouchControl acao) => ToqueAtual == acao;
        }
        private bool Pressed(InputAction action, TouchControl acao) => action.WasPressedThisFrame() || touch.Pressed(acao);
        private static InputAction AddButton(object map, string nome, string principal, string secundario = null)
        {
            var acao = new InputAction(principal);
            if (secundario != null) acao.bindings.Add(new() { path = secundario, effectivePath = secundario });
            return acao;
        }
        private int FindFirstOwnedVehicle() => 0;
        private void SummonOwnedVehicle(int i) => entregas++;

        private Gamepad primeiroPad = new(), secondPad = new();
        private readonly ConfigTeste menu = new();
        private sealed class ConfigTeste { internal float ZonaCamera => .16f; }
        // O teste usa só o estado neutro dos eixos; curvas são aferidas na bancada de HUD.
        private static Vector2 MoldarCaminhadaDoControle(Vector2 eixo) => eixo;
        private static Vector2 ShapeGamepadLook(Vector2 eixo, float _) => eixo;
        private readonly object secondPlayer = new(), football;
        private readonly Sala minigames = new(), haptics = new();
        private bool esperandoControles, miraAlternadaP2, pausedForFocus, aplicativoSuspenso;
        private bool duplaP1Teclado, splitScreenSuspendedForPhoto;
        private int aplicacoesDaVista;
        private void AplicarVistaDaDupla() => aplicacoesDaVista++;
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
                secondPad.buttonSouth.wasPressedThisFrame = secondPad.buttonSouth.isPressed = true;
                Exigir(AtualizarControlesLocais() && esperandoControles && Time.timeScale == 0f,
                    "esperar soltar A do controle recuperado antes de retomar");
                secondPad.buttonSouth.wasPressedThisFrame = secondPad.buttonSouth.isPressed = false;
                Exigir(AtualizarControlesLocais() && !esperandoControles && Time.timeScale == .75f,
                    "retomar em estado neutro, sem salto");
                Exigir(!AtualizarControlesLocais(), "2P continuou bloqueado depois da retomada");
            }
            int vistas = aplicacoesDaVista;
            splitScreenSuspendedForPhoto = true;
            Exigir(!AtualizarControlesLocais() && aplicacoesDaVista == vistas,
                "a tela dividida não deve recortar a câmera da foto");
            splitScreenSuspendedForPhoto = false;
            Exigir(!AtualizarControlesLocais() && aplicacoesDaVista == vistas + 1,
                "restaurar a vista de P1 e P2 após a foto");

            var mouse = Mouse.current;
            duplaP1Teclado = true;
            primeiroPad = null;
            Mouse.current = null;
            Gamepad.all[0].buttonSouth.wasPressedThisFrame = true;
            Exigir(AtualizarControlesLocais() && esperandoControles && primeiroPad == null && Time.timeScale == 0f,
                "um controle avulso não deve tomar o lugar do mouse ausente de P1");
            Gamepad.all[0].buttonSouth.wasPressedThisFrame = false;
            Mouse.current = new Mouse();
            Exigir(AtualizarControlesLocais() && !esperandoControles && Time.timeScale == .75f,
                "retomar P1 no teclado sem exigir dois controles");
            Mouse.current = mouse;
            Time.timeScale = 1f;
        }

        private Bancada()
        {
            foreach (var (tecla, nome) in new[] { ("f", "Vehicle"), ("t", "Threaten"), ("h", "Holster"), ("b", "PushToTalk") })
            {
                var acao = new InputAction("<Keyboard>/" + tecla);
                bindings.Add(acao, nome, nome, nome, 2);
                if (nome == "Holster") holsterKey = acao;
            }
            var movimento = new InputAction("<Keyboard>/w");
            movimento.bindings[0].isPartOfComposite = true;
            movimento.bindings[0].name = "up";
            bindings.AddCompositePart(movimento, "up", "MoveUp", "Move forward", "Mover frente", 0);
            bindings.Add(new InputAction("<Mouse>/rightButton"), "Aim", "Aim", "Mirar", 1);
            VincularBuzina();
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
            TrocarCom(0, tecla, outraAcao);
            Exigir(bindings.Name(outraAcao) == "F", "troca sem dono");
            Exigir(bindings.NameByKey("Vehicle") == tecla.ToString(), "rótulo do veículo");
        }

        private void TrocarCom(int alvo, Key tecla, int outraAcao)
        {
            bindings.Begin(alvo);
            bindings.Tick();
            Exigir(bindings.Waiting && bindings.Conflict < 0, "o quadro da seleção não pode remapear");
            Teclas(tecla);
            bindings.Tick();
            Exigir(bindings.Conflict == outraAcao, "colisão não confirmada");
            bindings.SwapConflict();
            Exigir(!bindings.Waiting && bindings.Name(alvo) == tecla.ToString(), "troca não aplicada");
        }

        private void TestarAtalhosDaSala()
        {
            Exigir(bindings.DicaDaSala(true) == "Chat: T" && bindings.DicaDaSala(false) == "Banco: H",
                "atalhos originais no painel");
            TrocarCom(3, Key.T, 1);
            Exigir(bindings.DicaDaSala(true) == "Chat: Enter", "dica após trocar o comando de voz");
            Apertar(Key.T);
            Exigir(!chatOpen && pausasPtt == 0, "T remapeado para voz não deve abrir chat");
            TrocarCom(4, Key.H, 2);
            Exigir(bindings.DicaDaSala(false) == "Banco: Backspace", "dica após a segunda troca");
            Apertar(Key.H);
            Exigir(session.pedidos == 0 && bindings.NameByKey("MoveUp") == "H",
                "acelerar com H remapeado não pode solicitar outro banco");
            Apertar(Key.T, Key.Enter);
            Apertar(Key.H, Key.Enter);
            Apertar(Key.H, Key.Backspace);
            Exigir(!chatOpen && session.pedidos == 0, "as ações remapeadas têm prioridade");
            Apertar(Key.Enter);
            Exigir(chatOpen, "Enter deve abrir o chat quando T e H estão ocupados");
            chatDraft = "mensagem";
            Apertar(Key.Backspace);
            Exigir(chatOpen && session.pedidos == 0, "editar o chat não deve trocar o banco");
            Apertar(Key.NumpadEnter);
            Exigir(!chatOpen && enviada == "mensagem", "envio do chat com Enter numérico");
            Apertar(Key.Backspace);
            Exigir(!chatOpen && session.pedidos == 1, "Backspace deve solicitar só um banco");
            session.Online = false;
            Apertar(Key.Backspace);
            Exigir(session.pedidos == 1, "não solicitar banco fora da sessão");
            session.Online = true;
            bindings.Reset();
            TrocarCom(5, Key.T, 1);
            Exigir(bindings.Name(1) == "Botão Dir.", "preservar a atribuição do mouse após a troca");
            Apertar(Key.T);
            Exigir(!chatOpen, "trocar com o mouse também deve bloquear T para o chat");
            var anterior = Keyboard.current;
            Keyboard.current = null;
            Quadro();
            Keyboard.current = anterior;
            Exigir(!chatOpen && session.pedidos == 1, "não inventar uma entrada sem teclado");
            TouchScreenKeyboard.isSupported = true;
            Apertar(Key.Enter);
            Exigir(chatOpen && chatKeyboard != null, "preservar teclado de toque");
            chatKeyboard.text = "toque";
            chatKeyboard.status = TouchScreenKeyboard.Status.Done;
            Apertar();
            Exigir(!chatOpen && enviada == "toque" && cursorPreso, "envio pelo teclado de toque");
            TouchScreenKeyboard.isSupported = false;
            bindings.Reset();
            Apertar(Key.Backspace);
            Exigir(!chatOpen && session.pedidos == 1, "reset deve liberar Backspace");
            Exigir(bindings.DicaDaSala(true) == "Chat: T" && bindings.DicaDaSala(false) == "Banco: H",
                "reset deve restaurar as dicas do painel");
        }

        private static void TestarPerfisAntigos()
        {
            // Combinações reais e sobrepostas. Cada bit representa uma tecla já usada
            // por outro comando: T=1, H=2, Enter=4, Backspace=8. Não gravar migrações.
            Key?[] chat = { Key.T, Key.Enter, Key.T, Key.Enter, Key.T, Key.Backspace, Key.T, Key.Backspace,
                Key.T, Key.Enter, Key.T, Key.Enter, Key.T, null, Key.T, null };
            Key?[] banco = { Key.H, Key.H, Key.Enter, Key.Backspace, Key.H, Key.H, Key.Backspace, null,
                Key.H, Key.H, Key.Enter, null, Key.H, Key.H, null, null };
            for (int perfil = 0; perfil < 16; perfil++)
            {
                CostaPreferencias.SetString("CostaBind.Vehicle", (perfil & 1) != 0 ? "<Keyboard>/T" : "<Keyboard>/f");
                CostaPreferencias.SetString("CostaBind.MoveUp", (perfil & 2) != 0 ? "<Keyboard>/H" : "<Keyboard>/w");
                CostaPreferencias.SetString("CostaBind.PushToTalk", (perfil & 4) != 0 ? "<Keyboard>/Enter" : "<Keyboard>/b");
                CostaPreferencias.SetString("CostaBind.Aim", (perfil & 8) != 0 ? "<Keyboard>/Backspace" : "<Mouse>/rightButton");
                CostaPreferencias.SetString("CostaBind.Threaten", "<Keyboard>/t");
                CostaPreferencias.SetString("CostaBind.Holster", "<Keyboard>/h");
                var antigo = new Bancada();
                Exigir(chat[perfil] != null ? antigo.bindings.DicaDaSala(true) == "Chat: " + chat[perfil] :
                    antigo.bindings.DicaDaSala(true).Contains("libere"), $"dica de chat no perfil {perfil}");
                Exigir(banco[perfil] != null ? antigo.bindings.DicaDaSala(false) == "Banco: " + banco[perfil] :
                    antigo.bindings.DicaDaSala(false).Contains("libere"), $"dica de banco no perfil {perfil}");
                CostaText.Portuguese = false;
                Exigir(antigo.bindings.DicaDaSala(false).StartsWith("Seat: "), "troca de idioma");
                CostaText.Portuguese = true;
                foreach (var tecla in new[] { Key.T, Key.H, Key.Enter, Key.Backspace })
                {
                    int antes = antigo.session.pedidos;
                    antigo.Apertar(tecla);
                    Exigir(antigo.chatOpen == (tecla == chat[perfil]), $"chat em {tecla}, perfil {perfil}");
                    Exigir(antigo.session.pedidos - antes == (tecla == banco[perfil] ? 1 : 0),
                        $"banco em {tecla}, perfil {perfil}");
                    if (antigo.chatOpen) antigo.Apertar(Key.Escape);
                }
                if ((perfil & 12) != 0)
                {
                    int antes = antigo.session.pedidos;
                    antigo.Apertar(Key.Enter, Key.Backspace);
                    Exigir(!antigo.chatOpen && antigo.session.pedidos == antes,
                        $"prioridade das teclas reservadas já ocupadas, perfil {perfil}");
                }
            }
        }

        private static void TestarTrocaSobreposta()
        {
            CostaPreferencias.SetString("CostaBind.PushToTalk", "<Keyboard>/F");
            var perfil = new Bancada();
            var teclas = perfil.bindings;
            // F tem dois donos; nem F -> T, nem T -> F deve transferir a sobreposição.
            foreach (int alvo in new[] { 0, 1 })
            {
                teclas.Begin(alvo);
                Teclas(alvo == 0 ? Key.T : Key.F);
                teclas.Tick();
                teclas.SwapConflict();
                Exigir(teclas.Waiting && teclas.Conflict < 0 && teclas.Error != "",
                    "trocar uma tecla já compartilhada deve pedir outra tecla livre");
                var atual = new Bancada();
                Exigir(atual.bindings.Name(0) == "F" && atual.bindings.Name(1) == "T" &&
                    atual.bindings.Name(3) == "F", "não migrar mapeamento legado automaticamente");
            }
            teclas.Begin(0);
            Teclas(Key.Backspace);
            teclas.Tick();
            Exigir(!teclas.Waiting && teclas.Name(0) == "BACKSPACE" && teclas.Name(3) == "F",
                "permitir resolver a colisão escolhendo uma tecla livre");
            perfil.TrocarCom(0, Key.T, 1);
            Exigir(teclas.Name(1) == "BACKSPACE" && teclas.Name(3) == "F", "troca normal após resolver conflito");
            teclas.Reset();
        }

        private static void TestarAtalhoReservadoLegado()
        {
            foreach (string caminho in new[] { "enter", "F6", "f7", "Escape" })
            {
                string legado = "<Keyboard>/" + caminho;
                CostaPreferencias.SetString("CostaBind.Vehicle", legado);
                var perfil = new Bancada();
                var teclas = perfil.bindings;
                teclas.Begin(0);
                Teclas(Key.T);
                teclas.Tick();
                teclas.SwapConflict();
                Exigir(teclas.Waiting && teclas.Conflict < 0 && teclas.Error.Contains("reservada"),
                    "atalho legado reservado não pode ser transferido por troca");
                Exigir(CostaPreferencias.GetString("CostaBind.Vehicle") == legado &&
                    !CostaPreferencias.HasKey("CostaBind.Threaten") && teclas.Name(1) == "T",
                    "a recusa preserva os dois atalhos");
                Teclas(Key.Backspace);
                teclas.Tick();
                Exigir(!teclas.Waiting && teclas.Name(0) == "BACKSPACE" && teclas.Name(1) == "T",
                    "a tecla livre substitui o atalho legado");
                teclas.Reset();
            }
        }

        private static void TestarAtalhosFixos()
        {
            var falhas = new List<string>();
            // 8 perfis legados: G na interação do carro, J para voz e 0 para avançar.
            for (int caso = 0; caso < 8; caso++)
            {
                void Verificar(bool condicao, string descricao)
                {
                    if (condicao) verificacoes++;
                    else falhas.Add($"perfil {caso}: {descricao}");
                }
                CostaPreferencias.SetString("CostaBind.Vehicle", (caso & 1) != 0 ? "<Keyboard>/G" : "<Keyboard>/f");
                CostaPreferencias.SetString("CostaBind.PushToTalk", (caso & 2) != 0 ? "<Keyboard>/J" : "<Keyboard>/b");
                CostaPreferencias.SetString("CostaBind.MoveUp", (caso & 4) != 0 ? "<Keyboard>/0" : "<Keyboard>/w");
                var perfil = new Bancada();
                perfil.session.Online = false;
                foreach (bool pt in new[] { true, false })
                {
                    CostaText.Portuguese = pt;
                    string rotulo = perfil.RotuloDaGaragem();
                    Verificar(rotulo == (pt ? "Retirar veículo" : "Collect"),
                        "ação da garagem permanece neutra mesmo com tecla remapeada");
                }
                CostaText.Portuguese = true;
                Teclas(Key.G, Key.Digit0);
                perfil.AcionarAtalhosFixos();
                Verificar(perfil.entregas == ((caso & 1) == 0 ? 1 : 0), "G remapeado não deve solicitar entrega da garagem");
                Verificar(perfil.retiradas == ((caso & 4) == 0 ? 1 : 0), "0 remapeado não deve retirar item equipado");
                int antes = perfil.retiradas;
                perfil.touch.ToqueAtual = TouchControl.Holster;
                perfil.AcionarAtalhosFixos();
                Verificar(perfil.retiradas == ++antes, "atalho de toque independe da atribuição do 0");
                perfil.touch.ToqueAtual = null;
                Teclas(Key.H);
                perfil.AcionarAtalhosFixos();
                Verificar(perfil.retiradas == ++antes, "preservar ação pelo teclado");

                perfil.car = new();
                Teclas(Key.J);
                perfil.AcionarAtalhosFixos();
                int esperado = (caso & 2) == 0 ? 1 : 0;
                Verificar(perfil.buzinas == esperado, "J remapeado não deve acionar buzina de teclado");
                esperado = perfil.buzinas;
                InputAction.ApertouLs = true;
                perfil.AcionarAtalhosFixos();
                InputAction.ApertouLs = false;
                Verificar(perfil.buzinas == ++esperado, "LS deve continuar tocando uma vez mesmo junto de J");
                perfil.touch.ToqueAtual = TouchControl.Use;
                perfil.AcionarAtalhosFixos();
                Verificar(perfil.buzinas == ++esperado, "preservar buzina de toque com teclado conectado");
                perfil.session.Online = true;
                perfil.AcionarAtalhosFixos();
                Verificar(perfil.buzinas == esperado, "não ampliar escopo da buzina para partidas online");
                perfil.bindings.Reset();
            }
            if (falhas.Count > 0) throw new Exception(string.Join("\n", falhas));

            var atual = new Bancada();
            atual.session.Online = false;
            atual.bindings.Begin(0);
            Teclas(Key.G);
            atual.bindings.Tick();
            atual.AcionarAtalhosFixos();
            Exigir(!atual.bindings.Waiting && atual.bindings.Name(0) == "G" && atual.entregas == 0,
                "remapeamento pela interface deve ter efeito imediato, sem reiniciar");
            atual.bindings.Reset();
            atual.AcionarAtalhosFixos();
            Exigir(atual.entregas == 1, "restaurar comandos deve recuperar G");
            atual.session.Online = true;
            atual.fugaConsumiuEntrada = true;
            Teclas(Key.Digit0);
            atual.AcionarAtalhosFixos();
            Exigir(atual.retiradas == 0, "uma interação de fuga consumida não pode guardar a arma também");
            atual.fugaConsumiuEntrada = false;
            atual.AcionarAtalhosFixos();
            Exigir(atual.retiradas == 1, "sem interação de fuga a ação volta a funcionar");
            atual.session.Online = false;
            var teclado = Keyboard.current;
            Keyboard.current = null;
            atual.car = new();
            InputAction.ApertouLs = true;
            atual.AcionarAtalhosFixos();
            InputAction.ApertouLs = false;
            Keyboard.current = teclado;
            Exigir(atual.buzinas == 1, "funcionar com controle e nenhum teclado");
        }

        private static void TestarCapturaDoControle()
        {
            var primeiro = new Gamepad();
            var segundo = new Gamepad { layout = "DualSenseGamepad" };
            Gamepad.all = new[] { primeiro, segundo };
            Gamepad.current = segundo;
            CostaUi.PreferredPad = primeiro;
            var pular = new InputAction("<Gamepad>/buttonSouth", "Jump");
            var atalhos = new CostaPadBindings(pular);
            atalhos.Begin(0);
            primeiro.buttonWest.wasPressedThisFrame = true;
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Name(0) == "A", "não capturar tecla usada no quadro de abertura");
            primeiro.buttonWest.wasPressedThisFrame = false;
            primeiro.added = false;
            segundo.buttonWest.wasPressedThisFrame = true;
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Name(0) == "A" &&
                CostaPreferencias.GetString("CostaPad.Jump", "") == "",
                "P2 não deve remapear P1 após perder o controle que iniciou a captura");
            Exigir(atalhos.Error.Contains("Reconecte"), "explicar como sair da captura quando desconecta");
            CostaText.Portuguese = false;
            atalhos.Tick();
            Exigir(atalhos.Error.Contains("Reconnect"), "traduzir aviso de desconexão");
            CostaText.Portuguese = true;
            segundo.startButton.wasPressedThisFrame = true;
            atalhos.Tick();
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "A", "Menu no controle substituto só cancela");
            segundo.startButton.wasPressedThisFrame = segundo.buttonWest.wasPressedThisFrame = false;

            primeiro.added = true;
            atalhos.Begin(0);
            CostaUi.PreferredPad = segundo;
            segundo.startButton.wasPressedThisFrame = segundo.buttonWest.wasPressedThisFrame = true;
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Name(0) == "A", "não entregar captura válida ao controle das dicas");
            segundo.startButton.wasPressedThisFrame = segundo.buttonWest.wasPressedThisFrame = false;
            CostaUi.PreferredPad = primeiro;
            primeiro.enabled = false;
            Teclas();
            atalhos.Tick();
            primeiro.enabled = true;
            primeiro.buttonWest.isPressed = primeiro.startButton.isPressed = true;
            primeiro.buttonWest.wasPressedThisFrame = primeiro.startButton.wasPressedThisFrame = true;
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Error.Contains("Solte") && atalhos.Name(0) == "A",
                "o quadro da reconexão não pode modificar o comando ou cancelar por botão retido");
            primeiro.buttonWest.wasPressedThisFrame = primeiro.startButton.wasPressedThisFrame = false;
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Error.Contains("Solte") && atalhos.Name(0) == "A",
                "a espera deve continuar mesmo sem borda nova quando o botão continua retido");
            primeiro.buttonWest.isPressed = primeiro.startButton.isPressed = false;
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Error == "" && atalhos.Name(0) == "A", "o quadro neutro só reabre a captura");
            primeiro.buttonWest.wasPressedThisFrame = true;
            Teclas();
            atalhos.Tick();
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "X" &&
                CostaPreferencias.GetString("CostaPad.Jump", "") == "<Gamepad>/buttonWest",
                "controle original deve conseguir concluir e salvar a captura");
            atalhos.Reset();

            atalhos.Begin(0);
            primeiro.added = false;
            var reconstruido = new Gamepad { layout = primeiro.layout };
            Gamepad.current = reconstruido;
            reconstruido.buttonWest.wasPressedThisFrame = true;
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Error.Contains("original") && atalhos.Name(0) == "A",
                "um Gamepad reconstruído com o mesmo layout não é o mesmo dispositivo");
            reconstruido.startButton.wasPressedThisFrame = true;
            atalhos.Tick();
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "A", "o dispositivo novo pode cancelar");
            reconstruido.startButton.wasPressedThisFrame = false;
            atalhos.Begin(0);
            Teclas();
            atalhos.Tick();
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "X", "após nova captura, o novo dispositivo pode remapear");
            atalhos.SetDevice(segundo);
            Exigir(atalhos.Name(0) == "□" && atalhos.Badge(0) == "[□]", "ícones respondem à troca de controle");
            atalhos.Reset();

            CostaUi.PreferredPad = null;
            Gamepad.current = null;
            atalhos.Begin(0);
            Teclas();
            atalhos.Tick();
            Exigir(atalhos.Waiting && atalhos.Error.Contains("Conecte"), "configuração pode começar sem controle");
            Gamepad.current = segundo;
            segundo.buttonWest.wasPressedThisFrame = true;
            Teclas();
            atalhos.Tick();
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "□", "primeiro controle conectado pode concluir o remapeamento");
            atalhos.Reset();
            atalhos.Begin(0);
            Teclas(Key.Escape);
            atalhos.Tick();
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "×", "Esc cancela mesmo junto de botão de controle");
            Gamepad.current = null;
        }

        private void TestarCancelamentoPrioritario()
        {
            string anterior = bindings.Name(0);
            bindings.Begin(0);
            Teclas(Key.H, Key.Escape);
            bindings.Tick();
            Exigir(!bindings.Waiting && bindings.Conflict < 0 && bindings.Name(0) == anterior,
                "Esc cancela antes de ler outra tecla do mesmo quadro");
            Teclas();
        }

        private static void TestarTrocaControleSobreposta()
        {
            var pad = Gamepad.current = new();
            CostaUi.PreferredPad = pad;
            var pular = new InputAction("<Gamepad>/buttonSouth", "Dia02Jump");
            var frear = new InputAction("<Gamepad>/buttonSouth", "Dia02Brake");
            var mapa = new InputAction("<Gamepad>/buttonWest", "Dia02Map");
            var atalhos = new CostaPadBindings(pular, frear, mapa);
            void Capturar(int indice, bool x)
            {
                pad.buttonWest.wasPressedThisFrame = pad.buttonSouth.wasPressedThisFrame = false;
                atalhos.Begin(indice);
                Teclas();
                pad.buttonWest.wasPressedThisFrame = x;
                pad.buttonSouth.wasPressedThisFrame = !x;
                atalhos.Tick();
            }
            Capturar(0, true);
            Exigir(atalhos.Waiting && atalhos.Conflict < 0 && atalhos.Error.Contains("compartilhado") &&
                atalhos.Name(0) == "A" && atalhos.Name(2) == "X",
                "não transferir a colisão de A para o mapa");
            atalhos.Cancel();

            mapa = new InputAction("<Gamepad>/buttonEast", "Dia02Map");
            atalhos = new CostaPadBindings(pular, frear, mapa);
            Capturar(0, true);
            Exigir(!atalhos.Waiting && atalhos.Name(0) == "X" && atalhos.Name(1) == "A",
                "um botão livre pode resolver o perfil antigo");
            Capturar(0, false);
            Exigir(atalhos.Waiting && atalhos.Conflict == 1, "atalhos únicos ainda permitem troca confirmada");
            atalhos.SwapConflict();
            Exigir(atalhos.Name(0) == "A" && atalhos.Name(1) == "X", "troca aplicada só depois da confirmação");
            atalhos.Reset();
            Gamepad.current = CostaUi.PreferredPad = null;
        }

        private void Gravar(int limite)
        {
            Exigir(frameCap == 60 && !vsync && bindings.Name(0) == "F", "perfil inicial");
            TestarCapturaDoControle();
            TestarCancelamentoPrioritario();
            TestarTrocaControleSobreposta();
            TestarAtalhosFixos();
            TestarTrocaSobreposta();
            TestarAtalhoReservadoLegado();
            new Bancada().TestarAtalhosDaSala();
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
            TestarPerfisAntigos();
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
