using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Manages all rebindable keyboard and mouse controls (including WASD composite parts) with conflict auto-swap and PlayerPrefs persistence.
    /// </summary>
    internal sealed class CostaBindings
    {
        internal readonly struct Entry
        {
            internal readonly InputAction Action;
            internal readonly int BindingIndex;
            internal readonly string SaveKey;
            internal readonly string En;
            internal readonly string Pt;
            internal readonly int Category; // 0 = Movement, 1 = Combat, 2 = General

            internal Entry(InputAction action, int bindingIndex, string saveKey, string en, string pt, int category)
            {
                Action = action;
                BindingIndex = bindingIndex;
                SaveKey = saveKey;
                En = en;
                Pt = pt;
                Category = category;
            }
        }

        private readonly List<Entry> entries = new();
        private int pending = -1;
        private int beginFrame = -1;

        internal int Count => entries.Count;
        internal bool Waiting => pending >= 0;
        internal string Error { get; private set; } = "";

        internal void Add(InputAction action, string saveKey, string en, string pt, int category)
        {
            if (action == null)
                return;
            int idx = FindFirstKeyboardOrMouseBinding(action);
            if (idx < 0)
                return;
            AddExplicit(action, idx, saveKey, en, pt, category);
        }

        internal void AddCompositePart(InputAction action, string partName, string saveKey, string en, string pt, int category)
        {
            if (action == null)
                return;
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].isPartOfComposite &&
                    string.Equals(bindings[i].name, partName, StringComparison.OrdinalIgnoreCase) &&
                    (bindings[i].path.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase) ||
                     bindings[i].path.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase)))
                {
                    AddExplicit(action, i, saveKey, en, pt, category);
                    return;
                }
            }
        }

        private void AddExplicit(InputAction action, int bindingIndex, string saveKey, string en, string pt, int category)
        {
            entries.Add(new Entry(action, bindingIndex, saveKey, en, pt, category));
            string saved = PlayerPrefs.GetString($"CostaBind.{saveKey}", "");
            if (saved.Length > 0)
                action.ApplyBindingOverride(bindingIndex, saved);
        }

        private static int FindFirstKeyboardOrMouseBinding(InputAction action)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings[i].isComposite)
                    continue;
                string p = bindings[i].path ?? "";
                if (p.StartsWith("<Keyboard>/", StringComparison.OrdinalIgnoreCase) ||
                    p.StartsWith("<Mouse>/", StringComparison.OrdinalIgnoreCase))
                    return i;
            }
            return -1;
        }

        internal Entry GetEntry(int index) => index >= 0 && index < entries.Count ? entries[index] : default;

        internal string Label(int index) => CostaText.L(entries[index].En, entries[index].Pt);

        internal string Name(int index)
        {
            if (index < 0 || index >= entries.Count)
                return "-";
            Entry e = entries[index];
            string path = e.Action.bindings[e.BindingIndex].effectivePath ?? "";
            if (path.Equals("<Mouse>/leftButton", StringComparison.OrdinalIgnoreCase))
                return CostaText.L("LMB", "Botão Esq.");
            if (path.Equals("<Mouse>/rightButton", StringComparison.OrdinalIgnoreCase))
                return CostaText.L("RMB", "Botão Dir.");
            if (path.Equals("<Mouse>/middleButton", StringComparison.OrdinalIgnoreCase))
                return CostaText.L("MMB", "Botão Meio");
            if (path.Equals("<Mouse>/forwardButton", StringComparison.OrdinalIgnoreCase))
                return CostaText.L("Mouse 5", "Mouse 5");
            if (path.Equals("<Mouse>/backButton", StringComparison.OrdinalIgnoreCase))
                return CostaText.L("Mouse 4", "Mouse 4");

            string name = e.Action.GetBindingDisplayString(e.BindingIndex,
                InputBinding.DisplayStringOptions.DontIncludeInteractions);
            if (!CostaText.Portuguese)
                return name;

            return name switch
            {
                "Space" => "Espaço",
                "Left Shift" => "Shift Esq.",
                "Right Shift" => "Shift Dir.",
                "Left Ctrl" => "Ctrl Esq.",
                "Right Ctrl" => "Ctrl Dir.",
                "Escape" => "Esc",
                _ => name
            };
        }

        internal string NameByKey(string saveKey)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].SaveKey == saveKey)
                    return Name(i);
            return "-";
        }

        internal void Begin(int index)
        {
            pending = index;
            beginFrame = Time.frameCount;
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
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                e.Action.RemoveBindingOverride(e.BindingIndex);
                PlayerPrefs.DeleteKey($"CostaBind.{e.SaveKey}");
            }
            PlayerPrefs.Save();
        }

        internal void Tick()
        {
            if (!Waiting || Time.frameCount == beginFrame)
                return;

            string newPath = null;
            if (Keyboard.current != null)
            {
                foreach (var key in Keyboard.current.allKeys)
                {
                    if (!key.wasPressedThisFrame)
                        continue;
                    if (key.keyCode == Key.Enter)
                    {
                        Error = CostaText.L("That key is reserved.", "Essa tecla é reservada.");
                        return;
                    }
                    newPath = "<Keyboard>/" + key.name;
                    break;
                }
            }

            if (newPath == null && Mouse.current != null)
            {
                if (Mouse.current.rightButton.wasPressedThisFrame) newPath = "<Mouse>/rightButton";
                else if (Mouse.current.middleButton.wasPressedThisFrame) newPath = "<Mouse>/middleButton";
                else if (Mouse.current.forwardButton.wasPressedThisFrame) newPath = "<Mouse>/forwardButton";
                else if (Mouse.current.backButton.wasPressedThisFrame) newPath = "<Mouse>/backButton";
                else if (Mouse.current.leftButton.wasPressedThisFrame) newPath = "<Mouse>/leftButton";
            }

            if (newPath == null)
                return;

            Entry target = entries[pending];
            string oldPath = target.Action.bindings[target.BindingIndex].effectivePath;

            // Auto-swap if another entry already uses this key/button
            for (int i = 0; i < entries.Count; i++)
            {
                if (i == pending)
                    continue;
                Entry other = entries[i];
                string otherPath = other.Action.bindings[other.BindingIndex].effectivePath;
                if (string.Equals(otherPath, newPath, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(oldPath))
                {
                    other.Action.ApplyBindingOverride(other.BindingIndex, oldPath);
                    PlayerPrefs.SetString($"CostaBind.{other.SaveKey}", oldPath);
                    break;
                }
            }

            target.Action.ApplyBindingOverride(target.BindingIndex, newPath);
            PlayerPrefs.SetString($"CostaBind.{target.SaveKey}", newPath);
            PlayerPrefs.Save();
            pending = -1;
            Error = "";
        }
    }
}
