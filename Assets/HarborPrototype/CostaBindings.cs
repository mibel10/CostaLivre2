using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Manages all rebindable keyboard and mouse controls (including WASD composite parts) with explicit conflict resolution and PlayerPrefs persistence.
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
        private readonly List<string> nameCache = new();
        private bool? nameCachePortuguese;
        private enum TeclaDaSala { Original, Enter, Backspace, Bloqueada }
        private bool recalcularSala = true;
        private bool enterOcupado, apagarOcupado;
        private TeclaDaSala chat, banco;
        private int pending = -1;
        private int beginFrame = -1;
        private string candidate;
        internal int Conflict { get; private set; } = -1;
        internal int Pending => pending;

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
            recalcularSala = true;
            nameCache.Add(null);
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

        internal string Label(int index)
        {
            Entry e = entries[index];
            if (e.SaveKey == "Vehicle")
            {
                AtualizarAtalhosDaSala();
                if (chat == TeclaDaSala.Enter && UsaAtalho(e, "<Keyboard>/t"))
                    return CostaText.L("Car · Enter: chat", "Carro · Enter: chat");
                if (banco == TeclaDaSala.Enter && UsaAtalho(e, "<Keyboard>/h"))
                    return CostaText.L("Car · Enter: seat", "Carro · Enter: banco");
            }
            return CostaText.L(e.En, e.Pt);
        }

        private static bool UsaAtalho(Entry e, string caminho) =>
            string.Equals(e.Action.bindings[e.BindingIndex].effectivePath, caminho, StringComparison.OrdinalIgnoreCase);

        // Mantenha as duplas contextuais de fábrica. Qualquer outro dono de T/H
        // (inclusive em save antigo com sobreposição) tem prioridade sobre a sala.
        // Resolva na mudança das teclas, não a cada quadro da partida.
        private void AtualizarAtalhosDaSala()
        {
            if (!recalcularSala) return;
            bool moverChat = false, moverBanco = false;
            foreach (var e in entries)
            {
                if (e.SaveKey != "Threaten" && UsaAtalho(e, "<Keyboard>/t")) moverChat = true;
                if (e.SaveKey != "Holster" && UsaAtalho(e, "<Keyboard>/h")) moverBanco = true;
            }
            enterOcupado = EmUso("<Keyboard>/enter");
            apagarOcupado = EmUso("<Keyboard>/backspace");
            chat = moverChat ? ReservaLivre(TeclaDaSala.Original) : TeclaDaSala.Original;
            banco = moverBanco ? ReservaLivre(chat) : TeclaDaSala.Original;
            recalcularSala = false;
        }

        private TeclaDaSala ReservaLivre(TeclaDaSala outra)
        {
            if (!enterOcupado && outra != TeclaDaSala.Enter) return TeclaDaSala.Enter;
            if (!apagarOcupado && outra != TeclaDaSala.Backspace) return TeclaDaSala.Backspace;
            return TeclaDaSala.Bloqueada;
        }

        internal string DicaDaSala(bool doChat)
        {
            AtualizarAtalhosDaSala();
            if (doChat)
                return chat switch
                {
                    TeclaDaSala.Original => "Chat: T",
                    TeclaDaSala.Enter => "Chat: Enter",
                    TeclaDaSala.Backspace => "Chat: Backspace",
                    _ => CostaText.L("Chat: free Enter", "Chat: libere Enter")
                };
            return banco switch
            {
                TeclaDaSala.Original => CostaText.L("Seat: H", "Banco: H"),
                TeclaDaSala.Enter => CostaText.L("Seat: Enter", "Banco: Enter"),
                TeclaDaSala.Backspace => CostaText.L("Seat: Backspace", "Banco: Backspace"),
                _ when chat == TeclaDaSala.Backspace => CostaText.L("Seat: free Enter", "Banco: libere Enter"),
                _ => CostaText.L("Seat: free Backspace", "Banco: libere Backspace")
            };
        }

        internal bool AtalhoDaSala(string caminho, bool pressionado, bool enter)
        {
            var teclado = Keyboard.current;
            bool apagar = teclado?.backspaceKey.wasPressedThisFrame == true;
            if (!pressionado && !enter && !apagar) return false;
            AtualizarAtalhosDaSala();
            if (enterOcupado && enter || apagarOcupado && apagar ||
                chat != TeclaDaSala.Original && teclado?.tKey.wasPressedThisFrame == true ||
                banco != TeclaDaSala.Original && teclado?.hKey.wasPressedThisFrame == true)
                return false;
            var tecla = string.Equals(caminho, "<Keyboard>/t", StringComparison.OrdinalIgnoreCase) ? chat : banco;
            return tecla switch
            {
                TeclaDaSala.Original => pressionado,
                TeclaDaSala.Enter => enter && !pressionado,
                TeclaDaSala.Backspace => apagar && !pressionado,
                _ => false
            };
        }

        internal string Name(int index)
        {
            if (index < 0 || index >= entries.Count)
                return "-";
            if (nameCachePortuguese != CostaText.Portuguese)
            {
                for (int i = 0; i < nameCache.Count; i++)
                    nameCache[i] = null;
                nameCachePortuguese = CostaText.Portuguese;
            }
            string cached = nameCache[index];
            if (cached == null)
                nameCache[index] = cached = ComputeName(index);
            return cached;
        }

        private string ComputeName(int index)
        {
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

        // Um save anterior pode usar F6/F7. Respeitar o atalho já salvo
        // em vez de disparar a câmera/planejador e a ação ao mesmo tempo.
        internal bool EmUso(string caminho)
        {
            foreach (var e in entries)
                if (UsaAtalho(e, caminho))
                    return true;
            return false;
        }

        // Atalhos extras só existem enquanto o jogador não atribui a tecla
        // a um comando. A atribuição vale também ao carregar um perfil antigo.
        internal bool AtalhoFixoDisponivel(Key tecla)
        {
            string caminho = tecla switch
            {
                Key.G => "<Keyboard>/g",
                Key.J => "<Keyboard>/j",
                Key.Digit0 => "<Keyboard>/0",
                _ => null
            };
            return caminho != null && !EmUso(caminho);
        }

        internal bool ApertouAtalhoFixo(Key tecla) =>
            Keyboard.current?[tecla].wasPressedThisFrame == true && AtalhoFixoDisponivel(tecla);

        internal void Begin(int index)
        {
            Cancel();
            pending = index;
            beginFrame = Time.frameCount;
            Error = "";
        }

        internal void Cancel()
        {
            pending = -1;
            Conflict = -1;
            candidate = null;
            Error = "";
        }

        internal void Reset()
        {
            Cancel();
            recalcularSala = true;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                e.Action.RemoveBindingOverride(e.BindingIndex);
                if (i < nameCache.Count)
                    nameCache[i] = null;
                PlayerPrefs.DeleteKey($"CostaBind.{e.SaveKey}");
            }
            PlayerPrefs.Save();
        }

        private static bool AtalhoReservado(string caminho) =>
            string.Equals(caminho, "<Keyboard>/escape", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(caminho, "<Keyboard>/enter", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(caminho, "<Keyboard>/f6", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(caminho, "<Keyboard>/f7", StringComparison.OrdinalIgnoreCase);

        internal void Tick(bool reservarCliqueDeCancelamento = false)
        {
            if (!Waiting || Conflict >= 0 || Time.frameCount <= beginFrame || reservarCliqueDeCancelamento)
                return;

            string newPath = null;
            if (Keyboard.current is { } teclado)
            {
                if (teclado.escapeKey.wasPressedThisFrame)
                {
                    Cancel();
                    return;
                }
                foreach (var key in teclado.allKeys)
                {
                    if (!key.wasPressedThisFrame)
                        continue;
                    if (key.keyCode is Key.Enter or Key.F6 or Key.F7)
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

            if (string.Equals(oldPath, newPath, StringComparison.OrdinalIgnoreCase))
            {
                Cancel();
                return;
            }
            int owner = -1;
            bool origemCompartilhada = false;
            for (int i = 0; i < entries.Count; i++)
            {
                if (i == pending)
                    continue;
                Entry other = entries[i];
                if (UsaAtalho(other, oldPath)) origemCompartilhada = true;
                if (!UsaAtalho(other, newPath))
                    continue;
                if (owner >= 0 || string.IsNullOrEmpty(oldPath))
                {
                    Error = CostaText.L("This key already has overlapping assignments. Remap those first.",
                        "Essa tecla tem mapeamentos sobrepostos. Remapeie-os primeiro.");
                    return;
                }
                owner = i;
            }
            if (owner >= 0)
            {
                // Um perfil antigo pode continuar usando o atalho reservado,
                // mas a troca não deve atribuí-lo a uma ação diferente.
                if (AtalhoReservado(oldPath))
                {
                    Error = CostaText.L("Your current key is reserved. Choose a free key first.",
                        "A tecla atual é reservada. Escolha uma tecla livre primeiro.");
                    return;
                }
                // Não transfira uma colisão de perfil antigo para o outro comando.
                // Uma tecla livre continua disponível para desfazer a sobreposição.
                if (origemCompartilhada)
                {
                    Error = CostaText.L("Your current key is shared. Choose a free key first.",
                        "A tecla atual é compartilhada. Escolha uma tecla livre primeiro.");
                    return;
                }
                candidate = newPath;
                Conflict = owner;
                return;
            }
            Apply(pending, newPath);
            PlayerPrefs.Save();
            Cancel();
        }

        internal void SwapConflict()
        {
            if (!Waiting || Conflict < 0 || candidate == null)
                return;
            Entry target = entries[pending];
            string oldPath = target.Action.bindings[target.BindingIndex].effectivePath;
            Apply(Conflict, oldPath);
            Apply(pending, candidate);
            PlayerPrefs.Save();
            Cancel();
        }

        private void Apply(int index, string path)
        {
            Entry entry = entries[index];
            entry.Action.ApplyBindingOverride(entry.BindingIndex, path);
            recalcularSala = true;
            if (index >= 0 && index < nameCache.Count)
                nameCache[index] = null;
            PlayerPrefs.SetString($"CostaBind.{entry.SaveKey}", path);
        }
    }
}
