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
        private Gamepad device;
        private bool playStation;
        private int pending = -1;
        private int captureFrame;
        internal int Count => actions.Length;
        internal bool Waiting => pending >= 0;
        internal string Error { get; private set; } = "";

        internal CostaPadBindings(params InputAction[] actions)
        {
            this.actions = actions;
            promptNames = new string[actions.Length];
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

        internal void SetDevice(Gamepad pad)
        {
            if (device == pad)
                return;
            device = pad;
            string layout = pad?.layout ?? string.Empty;
            playStation = layout.IndexOf("DualShock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                layout.IndexOf("DualSense", StringComparison.OrdinalIgnoreCase) >= 0;
            Array.Clear(promptNames, 0, promptNames.Length);
        }

        internal string Name(int i) => promptNames[i] ??= Describe(i);

        internal string Badge(int i)
        {
            string button = Name(i);
            return button is "A" or "B" or "X" or "Y" or "LB" or "RB" ? "[" + button + "]" : button;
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
                _ => actions[i].GetBindingDisplayString(indices[i], InputBinding.DisplayStringOptions.DontIncludeInteractions)
            };
        }

        internal void Begin(int i)
        {
            pending = i;
            captureFrame = Time.frameCount;
            Error = "";
        }

        internal void Cancel()
        {
            pending = -1;
            Error = "";
        }

        internal void Reset()
        {
            pending = -1;
            Error = "";
            for (int i = 0; i < Count; i++)
            {
                actions[i].RemoveBindingOverride(indices[i]);
                promptNames[i] = null;
                PlayerPrefs.DeleteKey(Key(i));
            }
            PlayerPrefs.Save();
        }

        internal void Tick()
        {
            if (!Waiting || Time.frameCount <= captureFrame)
                return;
            Gamepad pad = Gamepad.current;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true || pad?.startButton.wasPressedThisFrame == true)
            {
                pending = -1;
                return;
            }
            if (pad == null)
            {
                Error = L("Connect a gamepad.", "Conecte um controle.");
                return;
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
                for (int i = 0; i < Count; i++)
                    if (i != pending && actions[i].bindings[indices[i]].effectivePath == path)
                        Apply(i, previous);
                Apply(pending, path);
                PlayerPrefs.Save();
                pending = -1;
                return;
            }
        }

        private void Apply(int i, string path)
        {
            actions[i].ApplyBindingOverride(indices[i], path);
            promptNames[i] = null;
            PlayerPrefs.SetString(Key(i), path);
        }
    }
}
