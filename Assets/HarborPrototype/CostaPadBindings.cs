using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed class CostaPadBindings
    {
        private readonly InputAction[] actions;
        private readonly int[] indices;
        private readonly string[] promptNames;
        private readonly string[] promptBadges;
        private Gamepad device;
        private Gamepad dispositivoDaCaptura;
        private bool perdeuDispositivoDaCaptura;
        private bool playStation;
        private int pending = -1;
        private int captureFrame;
        private string candidate;
        internal int Conflict { get; private set; } = -1;
        internal int Pending => pending;
        internal int Count => actions.Length;
        internal bool Waiting => pending >= 0;
        internal string Error { get; private set; } = "";

        internal CostaPadBindings(params InputAction[] actions)
        {
            this.actions = actions;
            promptNames = new string[actions.Length];
            promptBadges = new string[actions.Length];
            indices = Array.ConvertAll(actions, action =>
            {
                for (int i = 0; i < action.bindings.Count; i++)
                    if (action.bindings[i].path.StartsWith("<Gamepad>/", StringComparison.Ordinal))
                        return i;
                throw new ArgumentException($"{action.name} has no gamepad binding.");
            });
            for (int i = 0; i < Count; i++)
            {
                string path = PlayerPrefs.GetString(Key(i));
                if (path.StartsWith("<Gamepad>/", StringComparison.Ordinal) && path != "<Gamepad>/start")
                    actions[i].ApplyBindingOverride(indices[i], path);
            promptNames[i] = null;
            }
        }

        private string Key(int i) => "CostaPad." + actions[i].name;

        internal bool PlayStation => playStation;

        internal void SetDevice(Gamepad pad)
        {
            if (device == pad)
                return;
            device = pad;
            string layout = pad?.layout ?? string.Empty;
            playStation = layout.IndexOf("DualShock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                layout.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0;
            Array.Clear(promptNames, 0, promptNames.Length);
            Array.Clear(promptBadges, 0, promptBadges.Length);
        }

        internal string Name(int i) => promptNames[i] ??= Describe(i);

        internal string NavegacaoDoPainel => playStation
            ? L("D-pad · Navigate      × · Select      ○ · Back", "Direcional · Navegar      × · Selecionar      ○ · Voltar")
            : L("D-pad · Navigate      A · Select      B · Back", "Direcional · Navegar      A · Selecionar      B · Voltar");

        internal string Badge(int i)
        {
            string badge = promptBadges[i];
            if (badge == null)
                promptBadges[i] = badge = "[" + Name(i) + "]";
            return badge;
        }

        private string Describe(int i)
        {
            string path = actions[i].bindings[indices[i]].effectivePath;
            return path switch
            {
                "<Gamepad>/buttonSouth" => playStation ? "×" : "A",
                "<Gamepad>/buttonEast" => playStation ? "○" : "B",
                "<Gamepad>/buttonWest" => playStation ? "□" : "X",
                "<Gamepad>/buttonNorth" => playStation ? "△" : "Y",
                "<Gamepad>/leftShoulder" => playStation ? "L1" : "LB",
                "<Gamepad>/rightShoulder" => playStation ? "R1" : "RB",
                "<Gamepad>/leftTrigger" => playStation ? "L2" : "LT",
                "<Gamepad>/rightTrigger" => playStation ? "R2" : "RT",
                "<Gamepad>/leftStickPress" => playStation ? "L3" : "LS",
                "<Gamepad>/rightStickPress" => playStation ? "R3" : "RS",
                "<Gamepad>/select" when CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox => "View",
                "<Gamepad>/start" when CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox => "Menu",
                "<Gamepad>/dpad/up" when CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox => "↑",
                "<Gamepad>/dpad/down" when CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox => "↓",
                "<Gamepad>/dpad/left" when CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox => "←",
                "<Gamepad>/dpad/right" when CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox => "→",
                _ => actions[i].GetBindingDisplayString(indices[i], InputBinding.DisplayStringOptions.DontIncludeInteractions)
            };
        }

        internal static float LarguraIcone(string botao) =>
            string.IsNullOrEmpty(botao) ? 24f : botao.Length == 1 ? 24f : botao.Length > 2 ? 44f : 32f;

        internal static void DesenharIcone(Rect area, string botao, GUIStyle estilo)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            bool face = botao is "A" or "B" or "X" or "Y" or "×" or "○" or "□" or "△";
            Color contorno = botao switch
            {
                "A" => new(.60f, .88f, .39f),
                "B" => new(.99f, .49f, .49f),
                "X" => new(.48f, .77f, 1f),
                "Y" => new(1f, .84f, .40f),
                "×" => new(.45f, .72f, 1f),
                "○" => new(1f, .44f, .44f),
                "□" => new(.95f, .52f, .86f),
                "△" => new(.38f, .92f, .74f),
                _ => new(.81f, .89f, .96f)
            };
            float curva = face ? area.height * .5f : 5f;
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                new Color(.08f, .12f, .17f, .96f), 0f, curva);
            GUI.DrawTexture(area, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, contorno, 2f, curva);
            Color texto = estilo.normal.textColor;
            TextAnchor posicao = estilo.alignment;
            estilo.normal.textColor = contorno;
            estilo.alignment = TextAnchor.MiddleCenter;
            GUI.Label(area, botao, estilo);
            estilo.alignment = posicao;
            estilo.normal.textColor = texto;
        }

        internal void Begin(int i)
        {
            Cancel();
            pending = i;
            captureFrame = Time.frameCount;
            dispositivoDaCaptura = CostaUi.MenuPad;
            Error = "";
        }

        internal void Cancel()
        {
            pending = -1;
            Conflict = -1;
            candidate = null;
            dispositivoDaCaptura = null;
            perdeuDispositivoDaCaptura = false;
            Error = "";
        }

        internal void Reset()
        {
            Cancel();
            for (int i = 0; i < Count; i++)
            {
                actions[i].RemoveBindingOverride(indices[i]);
                promptNames[i] = null;
                promptBadges[i] = null;
                PlayerPrefs.DeleteKey(Key(i));
            }
            PlayerPrefs.Save();
        }

        internal void Tick()
        {
            if (!Waiting || Conflict >= 0 || Time.frameCount <= captureFrame)
                return;
            Gamepad pad = dispositivoDaCaptura ?? CostaUi.MenuPad;
            bool padValido = CostaUi.PadValido(pad);
            bool retomouCaptura = padValido && perdeuDispositivoDaCaptura;
            // Se o controle sumir, outro pode cancelar pelo Menu, não remapear.
            Gamepad padQuePodeCancelar = padValido ? pad : CostaUi.MenuPad;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                !retomouCaptura && padQuePodeCancelar?.startButton.wasPressedThisFrame == true)
            {
                Cancel();
                return;
            }
            if (!padValido)
            {
                perdeuDispositivoDaCaptura = dispositivoDaCaptura != null;
                Error = perdeuDispositivoDaCaptura
                    ? L("Reconnect the original gamepad, or cancel and try again.",
                        "Reconecte o controle original ou cancele e tente de novo.")
                    : L("Connect a gamepad.", "Conecte um controle.");
                return;
            }
            if (retomouCaptura)
            {
                // O primeiro estado pode chegar com botões ainda pressionados.
                // Exija um quadro neutro antes de aceitar outro comando.
                foreach (var controle in pad.allControls)
                    if (controle is ButtonControl botao && (botao.parent == pad || botao.parent == pad.dpad) &&
                        (botao.isPressed || botao.wasPressedThisFrame))
                    {
                        Error = L("Release the gamepad buttons to continue.", "Solte os botões do controle para continuar.");
                        return;
                    }
                perdeuDispositivoDaCaptura = false;
                captureFrame = Time.frameCount;
                Error = "";
                return;
            }
            if (dispositivoDaCaptura == null)
            {
                // Ao abrir sem controle, o primeiro disponível assume a captura.
                dispositivoDaCaptura = pad;
                Error = "";
            }

            foreach (InputControl control in pad.allControls)
            {
                if (control is not ButtonControl button || !button.wasPressedThisFrame)
                    continue;
                string suffix;
                if (button.parent == pad)
                    suffix = button.name;
                else if (button.parent == pad.dpad)
                    suffix = "dpad/" + button.name;
                else
                    continue;
                if (button == pad.startButton)
                {
                    Error = L("Start is reserved for restarting the run.", "Start está reservado para reiniciar a partida.");
                    return;
                }
                string path = "<Gamepad>/" + suffix;
                string previous = actions[pending].bindings[indices[pending]].effectivePath;
                if (path == previous)
                {
                    Cancel();
                    return;
                }
                int owner = -1;
                bool origemCompartilhada = false;
                for (int i = 0; i < Count; i++)
                {
                    if (i == pending) continue;
                    string atual = actions[i].bindings[indices[i]].effectivePath;
                    if (atual == previous) origemCompartilhada = true;
                    if (atual != path) continue;
                    if (owner >= 0 || string.IsNullOrEmpty(previous))
                    {
                        Error = L("This button has overlapping assignments. Remap those first.",
                            "Esse botão tem mapeamentos sobrepostos. Remapeie-os primeiro.");
                        return;
                    }
                    owner = i;
                }
                if (owner >= 0)
                {
                    if (previous == "<Gamepad>/start")
                    {
                        Error = L("The Menu button cannot be assigned to another action.",
                            "O botão Menu não pode ser atribuído a outra ação.");
                        return;
                    }
                    if (origemCompartilhada)
                    {
                        Error = L("Your current button is shared. Choose a free button first.",
                            "O botão atual é compartilhado. Escolha um botão livre primeiro.");
                        return;
                    }
                    candidate = path;
                    Conflict = owner;
                    return;
                }
                Apply(pending, path);
                PlayerPrefs.Save();
                Cancel();
                return;
            }
        }

        internal void SwapConflict()
        {
            if (!Waiting || Conflict < 0 || candidate == null)
                return;
            string previous = actions[pending].bindings[indices[pending]].effectivePath;
            Apply(Conflict, previous);
            Apply(pending, candidate);
            PlayerPrefs.Save();
            Cancel();
        }

        private void Apply(int i, string path)
        {
            actions[i].ApplyBindingOverride(indices[i], path);
            promptNames[i] = null;
            promptBadges[i] = null;
            PlayerPrefs.SetString(Key(i), path);
        }
    }
}
