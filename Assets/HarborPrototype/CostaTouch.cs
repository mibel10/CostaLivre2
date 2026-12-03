using System;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    /// <summary>
    /// Mobile touch HUD controller and PUBG/COD Mobile-style visual layout editor with drag, size, opacity, presets, and foot/driving modes.
    /// </summary>
    internal sealed class CostaTouch
    {
        internal enum Control
        {
            Move, Sprint, Crouch, Jump, Roll, Use, Aim, Fire, Reload, Swap, Map, Bag, Menu, Retry, Shoulder, Threaten, Holster
        }

        private static readonly string[] English =
        {
            "Move", "Run", "Crouch", "Jump", "Roll", "Use / Car", "Aim", "Fire", "Reload",
            "Swap", "Map", "Bag", "Menu", "Retry", "Shoulder", "Threaten", "Holster"
        };
        private static readonly string[] PortugueseNames =
        {
            "Mover", "Correr", "Agachar", "Pular", "Rolar", "Usar / Carro", "Mirar", "Atirar", "Recarregar",
            "Trocar", "Mapa", "Mochila", "Menu", "Repetir", "Ombro", "Ameaçar", "Guardar"
        };
        private static readonly Vector2[] DefaultCenters =
        {
            new(.13f,.76f), new(.24f,.57f), new(.66f,.88f), new(.89f,.77f), new(.77f,.80f),
            new(.91f,.56f), new(.80f,.61f), new(.92f,.39f), new(.72f,.70f), new(.58f,.87f),
            new(.76f,.13f), new(.85f,.13f), new(.94f,.13f), new(.50f,.77f), new(.65f,.13f),
            new(.64f,.56f), new(.52f,.87f)
        };

        private static readonly Vector2[] CentrosAndroid =
        {
            new(.14f,.82f), new(.26f,.56f), new(.55f,.90f), new(.94f,.90f), new(.81f,.90f),
            new(.94f,.62f), new(.81f,.62f), new(.94f,.76f), new(.81f,.76f), new(.68f,.76f),
            new(.68f,.48f), new(.81f,.48f), new(.94f,.48f), new(.15f,.48f), new(.55f,.48f),
            new(.68f,.62f), new(.68f,.90f)
        };
        private static bool Android => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
        private static Vector2 CentroPadrao(int i) => Android ? CentrosAndroid[i] : DefaultCenters[i];

        private readonly Vector2[] centers = new Vector2[DefaultCenters.Length];
        private readonly float[] sizes = new float[DefaultCenters.Length];
        private readonly float[] alphas = new float[DefaultCenters.Length];
        private readonly bool[] down = new bool[DefaultCenters.Length];
        private readonly bool[] pressed = new bool[DefaultCenters.Length];
        private readonly int[] fingers = new int[DefaultCenters.Length];

        private int lookFinger = -1;
        private int selected;
        private int draggingIndex = -1;
        private int dragFingerId = -1;
        private Vector2 dragOffset;
        private bool editorDrivingPreview;
        private bool editorToolbarBottom = true;

        private readonly CostaTouchIcons icons = new();
        private Vector2 stickOffset;
        private Rect layoutArea, areaDosControles;
        private GUIStyle editorTitleStyle;
        private GUIStyle editorButtonStyle;
        private Texture2D darkPanelTex;

        internal Vector2 Move { get; private set; }
        internal Vector2 Look { get; private set; }
        private static bool? forceEnabled;

        internal static bool ForceEnabled
        {
            get => forceEnabled ??= PlayerPrefs.GetInt("CostaTouchForce", 0) == 1;
            set
            {
                forceEnabled = value;
                PlayerPrefs.SetInt("CostaTouchForce", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal static bool Available => CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
            (Application.isMobilePlatform || ForceEnabled);

        internal CostaTouch()
        {
            FitLayout();
            for (int i = 0; i < centers.Length; i++)
            {
                Vector2 padrao = CentroPadrao(i);
                var salvo = new Vector2(
                    Mathf.Clamp(PlayerPrefs.GetFloat($"CostaTouchPosX{i}", padrao.x), 0.05f, 0.95f),
                    Mathf.Clamp(PlayerPrefs.GetFloat($"CostaTouchPosY{i}", padrao.y), 0.08f, 0.93f));
                bool presetAntigo = Android && salvo == DefaultCenters[i];
                centers[i] = presetAntigo ? padrao : salvo;
                sizes[i] = Mathf.Clamp(PlayerPrefs.GetFloat($"CostaTouchSize{i}", DefaultSize(i)), .065f, i == 0 ? .34f : .20f);
                if (presetAntigo && Mathf.Approximately(sizes[i], i == 0 ? .26f : i == (int)Control.Fire ? .145f : .10f))
                    sizes[i] = DefaultSize(i);
                alphas[i] = Mathf.Clamp(PlayerPrefs.GetFloat($"CostaTouchAlpha{i}", 0.85f), 0.25f, 1f);
            }
            ResetInput();
        }

        private void FitLayout()
        {
            if (Android)
            {
                var layout = CostaHudLayout.Current;
                layoutArea = layout.Safe.Area;
                areaDosControles = layout.AreaDosControles;
            }
            else
                areaDosControles = layoutArea = new SafeAreaFitter(Screen.safeArea, Screen.width, Screen.height).Area;
        }

        private void SetSize(int index, float requested)
        {
            sizes[index] = Mathf.Clamp(requested, .065f, index == 0 ? .34f : .20f);
        }

        private static float DefaultSize(int i) => Android
            ? i == 0 ? .24f : i == (int)Control.Fire ? .125f : .105f
            : i == 0 ? .26f : i == (int)Control.Fire ? .145f : .10f;

        internal bool Down(Control control) => down[(int)control];
        internal bool Pressed(Control control) => pressed[(int)control];

        internal void ResetInput()
        {
            Array.Fill(fingers, -1);
            Array.Clear(down, 0, down.Length);
            Array.Clear(pressed, 0, pressed.Length);
            lookFinger = -1;
            Move = Look = stickOffset = Vector2.zero;
        }

        internal void Update(bool gameplay, bool driving, bool retry, bool nitro = false, bool hop = false, bool navegando = false, bool reinicioMissao = false)
        {
            var screen = Touchscreen.current;
            if (!Available || !gameplay || screen == null)
            {
                ResetInput();
                return;
            }

            FitLayout();
            Array.Clear(pressed, 0, pressed.Length);
            Array.Clear(down, 0, down.Length);
            Move = Look = stickOffset = Vector2.zero;
            bool keepLook = false;
            foreach (var finger in screen.touches)
            {
                int id = finger.touchId.ReadValue();
                int button = Array.IndexOf(fingers, id);
                if (!finger.press.isPressed)
                {
                    if (button >= 0)
                        fingers[button] = -1;
                    if (lookFinger == id)
                        lookFinger = -1;
                    continue;
                }

                Vector2 p = ScreenPoint(finger.position.ReadValue());
                if (button < 0 && lookFinger != id && finger.press.wasPressedThisFrame)
                {
                    for (int i = sizes.Length - 1; i >= 0; i--)
                    {
                        if (fingers[i] < 0 && Visible(i, driving, retry, nitro, hop, navegando, reinicioMissao) && Bounds(i).Contains(p))
                        {
                            button = i;
                            fingers[i] = id;
                            pressed[i] = true;
                            break;
                        }
                    }
                    if (button < 0 && lookFinger < 0 && p.x > Screen.width * .33f && !retry &&
                        (!Android || p.y >= Screen.height - areaDosControles.yMax))
                        lookFinger = id;
                }
                if (button >= 0 && Visible(button, driving, retry, nitro, hop, navegando, reinicioMissao))
                {
                    down[button] = true;
                    if (button == (int)Control.Move)
                    {
                        Rect area = Bounds(button);
                        float travel = area.width * .32f;
                        stickOffset = Vector2.ClampMagnitude(p - area.center, travel);
                        Vector2 axes = new Vector2(stickOffset.x, -stickOffset.y) / travel;
                        float magnitude = Mathf.InverseLerp(0.12f, 1f, axes.magnitude);
                        Move = axes.normalized * magnitude;
                    }
                }
                if (lookFinger == id)
                {
                    Look = finger.delta.ReadValue();
                    keepLook = true;
                }
            }
            for (int i = 0; i < fingers.Length; i++)
                if (!down[i])
                    fingers[i] = -1;
            if (!keepLook)
                lookFinger = -1;
        }

        private static bool Visible(int index, bool driving, bool retry, bool nitro = true, bool hop = true, bool navegando = false, bool reinicioMissao = false)
        {
            Control control = (Control)index;
            if (retry)
                return control == Control.Retry || control == Control.Menu;
            if (navegando)
                return control is Control.Move or Control.Jump or Control.Use or Control.Map or Control.Bag or Control.Menu;
            if (control == Control.Retry)
                return reinicioMissao;
            if (!driving)
                return true;
            return control == Control.Move || control == Control.Jump || control == Control.Use
                || control == Control.Menu || control == Control.Map || control == Control.Bag
                || control == Control.Fire || control == Control.Aim
                || nitro && control == Control.Sprint || hop && control == Control.Roll;
        }

        private Rect Bounds(int i) => Bounds(i, sizes[i]);

        private Rect Bounds(int i, float relativeSize)
        {
            Rect safe = layoutArea.width > 0 ? layoutArea : Screen.safeArea;
            return CostaHudLayout.BotaoDeToque(safe, areaDosControles, centers[i], relativeSize, Screen.height);
        }

        internal static Vector2 ScreenPoint(Vector2 p) => new(p.x, Screen.height - p.y);
        private static string Title(int i) => L(English[i], PortugueseNames[i]);

        internal void Draw(bool driving, bool retry, bool nitro = false, bool hop = false, bool navegando = false, bool reinicioMissao = false)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            FitLayout();
            for (int i = 0; i < sizes.Length; i++)
                if (Visible(i, driving, retry, nitro, hop, navegando, reinicioMissao))
                    DrawButton(i, down[i], driving, false);
        }

        private void DrawButton(int i, bool highlighted, bool driving, bool editorMode)
        {
            Rect area = Bounds(i);
            float a = editorMode ? Mathf.Max(0.45f, alphas[i]) : alphas[i];
            Color tint = CostaTouchIcons.CategoryTint(i);
            Color previous = GUI.color;
            GUI.color = highlighted
                ? new Color(tint.r * 0.45f, tint.g * 0.45f, tint.b * 0.45f, Mathf.Min(1f, a + 0.12f))
                : new Color(0.05f, 0.08f, 0.11f, 0.65f * a);
            GUI.DrawTexture(area, icons.Round);
            GUI.color = highlighted
                ? new Color(1f, 0.85f, 0.35f, 0.98f)
                : new Color(tint.r, tint.g, tint.b, 0.78f * a);
            GUI.DrawTexture(area, icons.Rim);

            if (i == (int)Control.Move)
            {
                float thumbSize = area.width * 0.36f;
                Vector2 center = area.center + stickOffset;
                Rect thumb = new(center.x - thumbSize * 0.5f, center.y - thumbSize * 0.5f, thumbSize, thumbSize);
                GUI.color = new Color(tint.r, tint.g, tint.b, 0.85f * a);
                GUI.DrawTexture(thumb, icons.Round);
            }
            else
            {
                GUI.color = new Color(0.97f, 0.98f, 0.96f, 0.95f * a);
                int iconIndex = driving && i == (int)Control.Jump ? 17 : i;
                GUI.DrawTexture(area, icons.Icon(iconIndex));
            }
            GUI.color = previous;
        }

        internal void Release()
        {
            icons.Release();
            if (darkPanelTex != null)
                UnityEngine.Object.Destroy(darkPanelTex);
        }

        private void ApplyPreset(int preset)
        {
            for (int i = 0; i < centers.Length; i++)
            {
                centers[i] = CentroPadrao(i);
                sizes[i] = DefaultSize(i);
                alphas[i] = 0.85f;
            }
            if (preset == 1) // 4-Finger Claw
            {
                centers[(int)Control.Fire] = new Vector2(0.14f, Android ? .48f : .22f);
                sizes[(int)Control.Fire] = 0.14f;
                centers[(int)Control.Aim] = new Vector2(0.86f, 0.24f);
                sizes[(int)Control.Aim] = 0.125f;
                centers[(int)Control.Jump] = new Vector2(0.89f, 0.62f);
                centers[(int)Control.Crouch] = new Vector2(0.76f, 0.78f);
            }
            else if (preset == 2) // Compact
            {
                for (int i = 0; i < sizes.Length; i++)
                {
                    sizes[i] = i == 0 ? 0.22f : 0.088f;
                    alphas[i] = 0.72f;
                }
            }
        }

        private void HandleEditorDrag(Rect toolbarRect, float scale)
        {
            Rect scaledToolbar = new(toolbarRect.x * scale, toolbarRect.y * scale,
                toolbarRect.width * scale, toolbarRect.height * scale);

            if (Available && Touchscreen.current is { } screen)
            {
                foreach (var finger in screen.touches)
                {
                    int id = finger.touchId.ReadValue();
                    Vector2 p = ScreenPoint(finger.position.ReadValue());
                    if (finger.press.wasPressedThisFrame && !scaledToolbar.Contains(p))
                    {
                        for (int i = sizes.Length - 1; i >= 0; i--)
                        {
                            if (!Visible(i, editorDrivingPreview, false))
                                continue;
                            Rect b = Bounds(i);
                            if (b.Contains(p))
                            {
                                selected = i;
                                draggingIndex = i;
                                dragFingerId = id;
                                dragOffset = b.center - p;
                                break;
                            }
                        }
                    }
                    if (draggingIndex >= 0 && dragFingerId == id)
                    {
                        if (finger.press.isPressed)
                            MoveButtonTo(draggingIndex, p + dragOffset);
                        else
                        {
                            draggingIndex = -1;
                            dragFingerId = -1;
                        }
                    }
                }
                return;
            }

            Event e = Event.current;
            Vector2 mouse = GUIUtility.GUIToScreenPoint(e.mousePosition);
            if (e.type == EventType.MouseDown && e.button == 0 && !scaledToolbar.Contains(mouse))
            {
                for (int i = sizes.Length - 1; i >= 0; i--)
                {
                    if (!Visible(i, editorDrivingPreview, false))
                        continue;
                    Rect b = Bounds(i);
                    if (b.Contains(mouse))
                    {
                        selected = i;
                        draggingIndex = i;
                        dragOffset = b.center - mouse;
                        e.Use();
                        break;
                    }
                }
            }
            else if (e.type == EventType.MouseDrag && draggingIndex >= 0)
            {
                MoveButtonTo(draggingIndex, mouse + dragOffset);
                e.Use();
            }
            else if (e.type == EventType.MouseUp && draggingIndex >= 0)
            {
                draggingIndex = -1;
                e.Use();
            }
        }

        private void MoveButtonTo(int index, Vector2 screenCenter)
        {
            Rect safe = layoutArea.width > 0 ? layoutArea : Screen.safeArea;
            float nx = Mathf.Clamp((screenCenter.x - safe.x) / Mathf.Max(1f, safe.width), 0.05f, 0.95f);
            float ny = Mathf.Clamp((screenCenter.y - (Screen.height - safe.yMax)) / Mathf.Max(1f, safe.height), 0.08f, 0.93f);
            centers[index] = new Vector2(nx, ny);
        }

        internal bool DrawEditor()
        {
            FitLayout();
            if (Event.current.type == EventType.Repaint)
                for (int i = 0; i < sizes.Length; i++)
                    if (Visible(i, editorDrivingPreview, false))
                        DrawButton(i, i == selected, editorDrivingPreview, true);

            float scale = Mathf.Min(Screen.width / 820f, Screen.height / 470f);
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            float panelW = Mathf.Min(540f, w - 24f);
            float panelH = 148f;
            float panelX = (w - panelW) * 0.5f;
            float panelY = editorToolbarBottom ? h - panelH - 12f : 12f;
            Rect toolbar = new(panelX, panelY, panelW, panelH);

            HandleEditorDrag(toolbar, scale);

            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (darkPanelTex == null)
            {
                darkPanelTex = new Texture2D(1, 1);
                darkPanelTex.SetPixel(0, 0, new Color(0.05f, 0.08f, 0.11f, 0.92f));
                darkPanelTex.Apply();
            }
            editorTitleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            editorTitleStyle.normal.textColor = new Color(0.95f, 0.97f, 0.98f);
            editorButtonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold };

            GUI.DrawTexture(toolbar, darkPanelTex);
            float lx = panelX + 12f;
            float ly = panelY + 8f;
            GUI.Label(new Rect(lx, ly, 230f, 22f),
                L($"HUD Editor · {Title(selected)}", $"Editor HUD · {Title(selected)}"), editorTitleStyle);

            if (CostaUi.Button(new Rect(panelX + panelW - 154f, ly, 92f, 24f),
                editorDrivingPreview ? L("Driving", "Dirigindo") : L("On Foot", "A Pé"), editorButtonStyle))
                editorDrivingPreview = !editorDrivingPreview;

            if (CostaUi.Button(new Rect(panelX + panelW - 54f, ly, 42f, 24f),
                editorToolbarBottom ? "▲" : "▼", editorButtonStyle))
                editorToolbarBottom = !editorToolbarBottom;

            // Size & Opacity sliders
            GUI.Label(new Rect(lx, ly + 32f, 80f, 20f), L("Size", "Tamanho"));
            float requested = CostaUi.Slider(new Rect(lx + 72f, ly + 35f, 165f, 18f),
                sizes[selected], .065f, selected == 0 ? .34f : .20f);
            if (!Mathf.Approximately(requested, sizes[selected]))
                SetSize(selected, requested);

            GUI.Label(new Rect(lx + 255f, ly + 32f, 80f, 20f), L("Opacity", "Opacidade"));
            alphas[selected] = CostaUi.Slider(new Rect(lx + 332f, ly + 35f, panelW - 356f, 18f),
                alphas[selected], 0.25f, 1.0f);

            // Presets row
            float row2 = ly + 64f;
            if (CostaUi.Button(new Rect(lx, row2, 108f, 26f), L("2-Finger", "2 Dedos"), editorButtonStyle))
                ApplyPreset(0);
            if (CostaUi.Button(new Rect(lx + 114f, row2, 108f, 26f), L("4-Finger Claw", "Garra 4 Dedos"), editorButtonStyle))
                ApplyPreset(1);
            if (CostaUi.Button(new Rect(lx + 228f, row2, 100f, 26f), L("Compact", "Compacto"), editorButtonStyle))
                ApplyPreset(2);

            // Actions row
            float row3 = ly + 100f;
            if (CostaUi.Button(new Rect(lx, row3, 124f, 30f), L("Reset button", "Resetar botão"), editorButtonStyle))
            {
                centers[selected] = CentroPadrao(selected);
                sizes[selected] = DefaultSize(selected);
                alphas[selected] = 0.85f;
            }
            if (CostaUi.Button(new Rect(lx + 132f, row3, 124f, 30f), L("Reset all", "Resetar tudo"), editorButtonStyle))
                ApplyPreset(0);

            bool done = CostaUi.Button(new Rect(panelX + panelW - 150f, row3, 138f, 30f),
                L("Save & Close", "Salvar e Sair"), editorButtonStyle);
            GUI.matrix = old;

            if (done)
            {
                for (int i = 0; i < sizes.Length; i++)
                {
                    PlayerPrefs.SetFloat($"CostaTouchPosX{i}", centers[i].x);
                    PlayerPrefs.SetFloat($"CostaTouchPosY{i}", centers[i].y);
                    PlayerPrefs.SetFloat($"CostaTouchSize{i}", sizes[i]);
                    PlayerPrefs.SetFloat($"CostaTouchAlpha{i}", alphas[i]);
                }
                PlayerPrefs.Save();
            }
            return done;
        }
    }
}
