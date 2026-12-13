using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

namespace CostaLivre
{
    internal static class CostaUi
    {
        internal enum Origem { TecladoMouse, Controle, Toque }
        private static Origem? entrada;
        // No Xbox, eventos do ponteiro virtual não devem trocar instruções de controle pelas de PC.
        internal static Origem Entrada => Xbox ? Origem.Controle : entrada ??
            (CostaTouch.Available && Application.isMobilePlatform ? Origem.Toque : Origem.TecladoMouse);
        internal static bool DicasDeToque => Entrada == Origem.Toque;
        internal static bool DicasDeControle => Entrada == Origem.Controle;
        internal static void RegistrarEntrada(Origem origem) => entrada = origem;
        internal static void LimparOrigem() => entrada = null;

        internal static Gamepad PreferredPad { get; set; }
        internal static Gamepad PadDosAtalhos { get; set; }
        private static bool PadValido(Gamepad pad) => pad != null && pad.added && pad.enabled;

        // Controle desconectado/desabilitado não bloqueia o fallback para o próximo controle.
        internal static Gamepad MenuPad
        {
            get
            {
                if (PreferredPad != null)
                {
                    if (PadValido(PreferredPad))
                        return PreferredPad;
                    // Não limpa a atribuição: um pad momentaneamente inválido pode voltar.
                }
                if (PadDosAtalhos != null)
                {
                    if (PadValido(PadDosAtalhos))
                        return PadDosAtalhos;
                }
                Gamepad atual = Gamepad.current;
                return PadValido(atual) ? atual : null;
            }
        }
        private static Vector2 pointer;
        private static readonly List<(int Id, Vector2 Point)> focusTargets = new();
        private static int focusFrame = -1;
        private static int focusScope = -1;
        private static int? focusedId;
        private static readonly Dictionary<int, int> focoPorTela = new();
        private static int? sliderEmEdicao;
        private static int passoSlider;
        private static Vector2 previousDirection;
        private static float nextFocusMove;
        private static bool active;
        private static bool focoTeclado, registrarTeclado;
        internal static bool ConfirmacaoDeTeclado { get; private set; }
        internal static bool TabDeMenu { get; private set; }
        private static bool click;
        private static bool held;
        private static int menuTouchId = -1;
        private static Vector2 menuTouchStart;
        private static bool menuTouchClick;
        internal static bool TouchPointer { get; private set; }
        internal static event System.Action Clicked;
        private static float clickedAt = -10;
        private static int lastButton;
        private const float DoubleClickWindow = .18f;
        private static readonly (int Identity, float At)[] recentButtons = new (int, float)[32];
        private static int recentButtonCount;
        private static int nextRecentButton;
        private static readonly GUIContent content = new();
        private static readonly Dictionary<int, float> buttonScales = new();

        internal static bool NavigatingWithPad => active && !TouchPointer;
        internal static float FocusOffsetY { get; set; }
        private static bool Xbox => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;

        internal static bool EditandoSlider => sliderEmEdicao.HasValue;

        internal static bool VoltarDoSlider()
        {
            if (!sliderEmEdicao.HasValue)
                return false;
            sliderEmEdicao = null;
            passoSlider = 0;
            return true;
        }

        internal static void Update(bool capturing, bool confirmTouchOnRelease = false, int scope = 0,
            bool permitirTeclado = false, bool lembrarFoco = true)
        {
            Keyboard teclado = permitirTeclado && !capturing && !Xbox && !Application.isMobilePlatform
                ? Keyboard.current : null;
            registrarTeclado = teclado != null;
            ConfirmacaoDeTeclado = TabDeMenu = false;
            if (!registrarTeclado) focoTeclado = false;
            bool changedScreen = focusScope != scope;
            if (changedScreen)
            {
                if (focusedId.HasValue && focusScope >= 0)
                {
                    if (focoPorTela.Count >= 256 && !focoPorTela.ContainsKey(focusScope))
                        focoPorTela.Clear();
                    focoPorTela[focusScope] = focusedId.Value;
                }
                focusScope = scope;
                focusTargets.Clear();
                focusedId = lembrarFoco && focoPorTela.TryGetValue(scope, out int salvo) ? salvo : (int?)null;
                previousDirection = Vector2.zero;
                menuTouchId = -1;
                sliderEmEdicao = null;
            }
            passoSlider = 0;
            if (TouchPointer)
                active = false;
            click = held = TouchPointer = menuTouchClick = false;
            if (!confirmTouchOnRelease || !Application.isFocused)
                menuTouchId = -1;
            if (Touchscreen.current != null && CostaTouch.Available)
            {
                // Escaneia todos os dedos: um toque novo vence um dedo só segurado.
                bool hasCandidate = false;
                Vector2 candidatePointer = Vector2.zero;
                bool candidateHeld = false;
                bool hasPressed = false;
                int pressedId = -1;
                Vector2 pressedPointer = Vector2.zero;
                bool pressedHeld = false;
                bool hasRelease = false;
                Vector2 releasePointer = Vector2.zero;
                bool releaseClick = false;
                foreach (var finger in Touchscreen.current.touches)
                {
                    int id = finger.touchId.ReadValue();
                    bool pressed = finger.press.wasPressedThisFrame;
                    bool isPressed = finger.press.isPressed;
                    bool released = finger.press.wasReleasedThisFrame;
                    if (!pressed && !isPressed && !released)
                        continue;
                    bool isMenuFinger = menuTouchId >= 0 && id == menuTouchId;
                    if (confirmTouchOnRelease && !isMenuFinger && !pressed)
                        continue;
                    Vector2 point = CostaTouch.ScreenPoint(finger.position.ReadValue());
                    if (!hasCandidate)
                    {
                        hasCandidate = true;
                        candidatePointer = point;
                        candidateHeld = isPressed;
                    }
                    if (!hasPressed && pressed)
                    {
                        hasPressed = true;
                        pressedId = id;
                        pressedPointer = point;
                        pressedHeld = isPressed;
                    }
                    if (confirmTouchOnRelease && isMenuFinger && released)
                    {
                        float tolerance = Mathf.Max(12f, Mathf.Min(Screen.width, Screen.height) * .035f);
                        hasRelease = true;
                        releasePointer = point;
                        releaseClick = finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended &&
                            (point - menuTouchStart).sqrMagnitude <= tolerance * tolerance;
                    }
                }
                if (hasCandidate)
                {
                    focoTeclado = false;
                    active = TouchPointer = true;
                    if (confirmTouchOnRelease && hasRelease)
                    {
                        pointer = releasePointer;
                        held = false;
                        click = menuTouchClick = releaseClick;
                        menuTouchId = -1;
                    }
                    else if (hasPressed)
                    {
                        pointer = pressedPointer;
                        held = pressedHeld;
                        click = !confirmTouchOnRelease;
                        if (confirmTouchOnRelease && held && Application.isFocused && pressedId != menuTouchId)
                        {
                            menuTouchId = pressedId;
                            menuTouchStart = pressedPointer;
                        }
                    }
                    else
                    {
                        pointer = candidatePointer;
                        held = candidateHeld;
                    }
                    return;
                }
            }
            menuTouchId = -1;
            if (capturing || !Application.isFocused)
            {
                active = false;
                sliderEmEdicao = null;
                return;
            }
            Gamepad pad = MenuPad;
            Mouse mouseInput = Mouse.current;
            bool usandoDesktop = Keyboard.current?.anyKey.wasPressedThisFrame == true ||
                mouseInput?.delta.ReadValue().sqrMagnitude >= 9f || mouseInput?.leftButton.wasPressedThisFrame == true;
            Vector2 move = pad != null ? pad.dpad.ReadValue() : Vector2.zero;
            if (pad != null && move.sqrMagnitude < .16f)
                move = pad.leftStick.ReadValue();
            bool cliquePad = pad != null && pad.buttonSouth.wasPressedThisFrame;
            bool mouseReal = mouseInput != null && (mouseInput.delta.ReadValue().sqrMagnitude >= 9f ||
                mouseInput.leftButton.wasPressedThisFrame);
            if (mouseReal || cliquePad || move.sqrMagnitude >= .20f)
                focoTeclado = false;
            bool iniciouTeclado = false;
            int passoTab = 0;
            if (teclado != null && !mouseReal && !cliquePad && move.sqrMagnitude < .20f)
            {
                int dx = (teclado.rightArrowKey.isPressed ? 1 : 0) - (teclado.leftArrowKey.isPressed ? 1 : 0);
                int dy = (teclado.upArrowKey.isPressed ? 1 : 0) - (teclado.downArrowKey.isPressed ? 1 : 0);
                TabDeMenu = teclado.tabKey.wasPressedThisFrame;
                if (TabDeMenu) passoTab = teclado.shiftKey.isPressed ? -1 : 1;
                bool antes = focoTeclado;
                focoTeclado |= passoTab != 0 || dx != 0 || dy != 0;
                iniciouTeclado = focoTeclado && !antes;
                if (focoTeclado)
                {
                    move = new Vector2(dx, dy);
                    ConfirmacaoDeTeclado = teclado.enterKey.wasPressedThisFrame ||
                        teclado.numpadEnterKey.wasPressedThisFrame || teclado.spaceKey.wasPressedThisFrame;
                }
            }
            if (!focoTeclado && (pad == null || usandoDesktop && !Xbox))
            {
                active = false;
                sliderEmEdicao = null;
            }
            if (!focoTeclado && pad == null)
                return;
            Vector2 direction = move.sqrMagnitude < .20f ? Vector2.zero :
                Mathf.Abs(move.x) >= Mathf.Abs(move.y) ? new Vector2(Mathf.Sign(move.x), 0f) :
                new Vector2(0f, -Mathf.Sign(move.y));
            bool validTargets = focusTargets.Count > 0 && focusFrame >= Time.frameCount - 1;
            bool enteredWithPad = !active && (focoTeclado || Xbox || direction != Vector2.zero ||
                cliquePad || !usandoDesktop && DicasDeControle);
            if (enteredWithPad)
            {
                active = true;
                Vector2 mouse = mouseInput?.position.ReadValue() ?? new Vector2(Screen.width / 2f, Screen.height / 2f);
                pointer = new Vector2(mouse.x, Screen.height - mouse.y);
            }
            if (!active)
                return;
            if (validTargets)
            {
                int item = -1;
                for (int i = 0; i < focusTargets.Count; i++)
                    if (focusTargets[i].Id == focusedId)
                    {
                        item = i;
                        break;
                    }
                if (passoTab != 0)
                {
                    int n = focusTargets.Count;
                    int escolhido = ProximoTab(item, n, passoTab, iniciouTeclado);
                    (focusedId, pointer) = focusTargets[escolhido];
                    sliderEmEdicao = null;
                }
                else if (item < 0)
                {
                    (focusedId, pointer) = focusTargets[0];
                    sliderEmEdicao = null;
                    nextFocusMove = Time.unscaledTime + .30f;
                }
                else
                    pointer = focusTargets[item].Point;
                if (passoTab == 0 && item >= 0 && direction != Vector2.zero && (direction != previousDirection || Time.unscaledTime >= nextFocusMove))
                {
                    if (sliderEmEdicao == focusedId && sliderEmEdicao.HasValue && direction.x != 0)
                        passoSlider = (int)direction.x;
                    else
                    {
                        sliderEmEdicao = null;
                        SnapToButton(direction);
                    }
                    nextFocusMove = Time.unscaledTime + (direction == previousDirection ? .14f : .30f);
                }
            }
            else
            {
                pointer += new Vector2(move.x, -move.y) * (Mathf.Min(Screen.width, Screen.height) * .8f * Time.unscaledDeltaTime);
                pointer.x = Mathf.Clamp(pointer.x, 2, Screen.width - 2);
                pointer.y = Mathf.Clamp(pointer.y, 2, Screen.height - 2);
            }
            previousDirection = direction;
            // Reconectar, trocar tela ou acordar o controle nunca confirma um botão no mesmo quadro.
            click = !changedScreen && !enteredWithPad && !iniciouTeclado && passoTab == 0 &&
                (focoTeclado ? validTargets && ConfirmacaoDeTeclado : cliquePad);
            held = focoTeclado ? false : pad != null && pad.buttonSouth.isPressed;
        }

        internal static int ProximoTab(int atual, int quantidade, int passo, bool iniciou)
        {
            if (quantidade <= 0) return -1;
            if (atual < 0 || iniciou) return passo < 0 ? quantidade - 1 : 0;
            return (atual + passo + quantidade) % quantidade;
        }

        private static void SnapToButton(Vector2 direction)
        {
            Vector2 best = pointer;
            float score = float.PositiveInfinity;
            bool bestAligned = false;
            bool horizontal = direction.x != 0f;
            foreach (var target in focusTargets)
            {
                Vector2 offset = target.Point - pointer;
                float forward = Vector2.Dot(offset, direction);
                if (forward < 2f)
                    continue;
                float lateral = Mathf.Abs(horizontal ? offset.y : offset.x);
                // On TV, prioritize the current row/column for horizontal and vertical navigation.
                // Where there is no aligned neighbor (e.g. a full-width header), use geometry.
                bool aligned = Xbox && lateral <= (horizontal ? Screen.height : Screen.width) * .036f;
                float cost = forward + 3f * lateral + lateral * lateral / forward;
                if (bestAligned && !aligned || bestAligned == aligned && cost >= score)
                    continue;
                bestAligned = aligned;
                score = cost;
                best = target.Point;
                focusedId = target.Id;
            }
            pointer = best;
        }

        internal static bool Pick(Rect area)
        {
            if (!active || !click || !GUI.enabled || Event.current.type != EventType.Repaint || !area.Contains(Position) ||
                menuTouchClick && !area.Contains(GUIUtility.ScreenToGUIPoint(menuTouchStart)))
                return false;
            click = false;
            return true;
        }

        internal static bool PointerActive => active;
        internal static bool PointerPressed => active && click;
        internal static bool PointerHeld => active && held;

        internal static Vector2 Position => GUIUtility.ScreenToGUIPoint(pointer);

        internal static bool Hovering(Rect area) => active && area.Contains(Position);

        internal static bool NativeButton(Rect area, string label) => Button(area, label, GUI.skin.button, nativeOnly: true);

        private static bool ControlFocused(Rect area, int id)
        {
            if (Event.current.type != EventType.Repaint || !GUI.enabled || !registrarTeclado && MenuPad == null)
                return false;
            if (focusFrame != Time.frameCount)
            {
                focusTargets.Clear();
                focusFrame = Time.frameCount;
            }
            Vector2 target = GUIUtility.GUIToScreenPoint(area.center);
            if (target.x < 0f || target.x >= Screen.width || target.y < 0f || target.y >= Screen.height)
                return false;
            focusTargets.Add((id, target));
            return NavigatingWithPad && focusedId == id;
        }

        internal static bool FocusArea(Rect area, int id)
        {
            if (!ControlFocused(area, id))
                return false;
            DrawFocus(area);
            if (!click)
                return false;
            click = false;
            Clicked?.Invoke();
            return true;
        }

        private static void DrawFocus(Rect area)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.06f, .08f, .10f, previous.a);
            DrawBorder(area, Xbox ? 6f : 4f);
            GUI.color = Xbox && CostaTvSettings.ContrasteNaTv
                ? new Color(.48f, 1f, 1f, previous.a) : new Color(1f, .85f, .48f, previous.a);
            DrawBorder(area, Xbox ? 3f : 2f);
            GUI.color = previous;
        }

        private static void DrawBorder(Rect area, float size)
        {
            Texture2D pixel = Texture2D.whiteTexture;
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, size), pixel);
            GUI.DrawTexture(new Rect(area.x, area.yMax - size, area.width, size), pixel);
            GUI.DrawTexture(new Rect(area.x, area.y, size, area.height), pixel);
            GUI.DrawTexture(new Rect(area.xMax - size, area.y, size, area.height), pixel);
        }

        internal static bool Button(Rect area, string label, GUIStyle style, bool nativeOnly = false, int? focusId = null, bool animarEscala = true)
        {
            int identity = unchecked(label.GetHashCode() * 397 ^ (int)area.x * 31 ^ (int)area.y * 17 ^ (int)area.width * 13 ^ (int)area.height);
            int id = focusId ?? unchecked(label.GetHashCode() * 397 ^ (int)area.x * 31 ^
                Mathf.RoundToInt(area.y - FocusOffsetY) * 17);
            bool focused = !nativeOnly && ControlFocused(area, id);
            bool hovering = active && area.Contains(Position);
            Rect drawArea = area;
            // Menus principais têm uma hitbox fixa: o feedback visual não empurra outros controles.
            if (animarEscala)
            {
                if (!buttonScales.TryGetValue(identity, out float scale))
                    scale = 1f;
                float targetScale = hovering && !Xbox ? (held ? 0.96f : 1.04f) : 1f;
                scale = Mathf.Lerp(scale, targetScale, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
                if (buttonScales.Count >= 256 && !buttonScales.ContainsKey(identity)) buttonScales.Clear();
                buttonScales[identity] = scale;
                if (Mathf.Abs(scale - 1f) > 0.001f)
                {
                    Vector2 center = area.center;
                    drawArea = new Rect(center.x - area.width * scale * .5f, center.y - area.height * scale * .5f,
                        area.width * scale, area.height * scale);
                }
            }
            bool touch = CostaTouch.Available;
            bool pressed;
            if (nativeOnly)
                pressed = GUI.Button(drawArea, label, style);
            else if (!touch || !TouchPointer)
            {
                pressed = GUI.Button(drawArea, label, style);
                if (NavigatingWithPad)
                {
                    if (focused && click)
                    {
                        pressed = true;
                        click = false;
                    }
                }
                else
                    pressed |= Pick(area);
            }
            else
            {
                if (Event.current.type == EventType.Repaint)
                {
                    content.text = label;
                    style.Draw(drawArea, content, false, held && area.Contains(Position), false, false);
                }
                pressed = Pick(area);
            }
            if (animarEscala && Event.current.type == EventType.Repaint && hovering)
            {
                Color oldGlow = GUI.color;
                GUI.color = new Color(1f, 0.83f, 0.59f, 0.18f);
                GUI.DrawTexture(drawArea, Texture2D.whiteTexture);
                GUI.color = oldGlow;
            }
            if (pressed)
            {
                pressed = TryActivateButton(identity, Time.unscaledTime);
                if (pressed)
                    Clicked?.Invoke();
            }
            float time = (Time.unscaledTime - clickedAt) * 8f;
            if (Event.current.type == EventType.Repaint && identity == lastButton && time < 1)
            {
                Color old = GUI.color;
                GUI.color = new Color(1,.83f,.59f,old.a * .24f * (1-time));
                GUI.DrawTexture(new Rect(area.x, area.yMax - 2, area.width * Mathf.Lerp(.44f, 1, time), 2),
                    Texture2D.whiteTexture);
                GUI.color = old;
            }
            if (focused)
                DrawFocus(area);
            return pressed;
        }

        internal static bool TryActivateButton(int identity, float now)
        {
            for (int i = 0; i < recentButtonCount; i++)
            {
                var recent = recentButtons[i];
                float elapsed = now - recent.At;
                if (identity == recent.Identity && elapsed >= 0f && elapsed < DoubleClickWindow)
                    return false;
            }
            recentButtons[nextRecentButton] = (identity, now);
            nextRecentButton = (nextRecentButton + 1) % recentButtons.Length;
            recentButtonCount = Mathf.Min(recentButtonCount + 1, recentButtons.Length);
            clickedAt = now;
            lastButton = identity;
            return true;
        }

        private static GUIStyle thumbOrla;

        internal static float Slider(Rect area, float value, float min, float max, bool orla = false)
        {
            float result;
            if (orla)
            {
                // Mantém os IDs e o arraste nativo do IMGUI, com alvo alto mesmo para uma trilha fina.
                thumbOrla ??= new GUIStyle { fixedWidth = 14 };
                result = GUI.HorizontalSlider(area, value, min, max, GUIStyle.none, thumbOrla);
                if (Event.current.type == EventType.Repaint)
                {
                    float x = area.x + 7, y = area.center.y;
                    float width = Mathf.Max(0, area.width - 14);
                    float fill = width * Mathf.InverseLerp(min, max, result);
                    Color antes = GUI.color;
                    GUI.color = CostaTvSettings.ContrasteNaTv ? Color.gray : new Color(.18f, .31f, .38f);
                    GUI.DrawTexture(new Rect(x, y - 2, width, 4), Texture2D.whiteTexture);
                    GUI.color = CostaTvSettings.ContrasteNaTv ? Color.white : new Color(.38f, .94f, .8f);
                    if (fill > 0)
                        GUI.DrawTexture(new Rect(x, y - 2, fill, 4), Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    GUI.DrawTexture(new Rect(x + fill - 7, y - 7, 14, 14), Texture2D.whiteTexture,
                        ScaleMode.StretchToFill, true, 0, Color.white, 0, 7);
                    GUI.color = antes;
                }
            }
            else
                result = GUI.HorizontalSlider(area, value, min, max);
            if (!GUI.enabled) return value;
            if (Xbox || orla && (registrarTeclado || MenuPad != null))
            {
                int id = unchecked(int.MinValue ^ (int)area.x * 31 ^ Mathf.RoundToInt(area.y - FocusOffsetY) * 17);
                if (ControlFocused(area, id))
                {
                    DrawFocus(area);
                    if (click)
                    {
                        sliderEmEdicao = sliderEmEdicao == id ? null : id;
                        click = false;
                        Clicked?.Invoke();
                    }
                    if (sliderEmEdicao == id)
                    {
                        // O contorno externo indica o foco; o contorno interno e as setas indicam edição.
                        var interior = new Rect(area.x + 4, area.y + 4, area.width - 8, area.height - 8);
                        Color cor = GUI.color;
                        GUI.color = Color.white;
                        DrawBorder(interior, 1f);
                        GUI.color = cor;
                        GUI.Label(new Rect(area.x + 4, area.y, 18, area.height), "‹");
                        GUI.Label(new Rect(area.xMax - 14, area.y, 14, area.height), "›");
                        float passo = passoSlider;
                        passoSlider = 0;
                        return Mathf.Clamp(value + passo * (max - min) / 20f, min, max);
                    }
                }
                if (NavigatingWithPad)
                    return result;
            }
            if (active && held && Event.current.type == EventType.Repaint && area.Contains(Position))
                return area.width > 0f ? Mathf.Lerp(min, max, (Position.x - area.x) / area.width) : result;
            return result;
        }

        internal static void DrawPointer()
        {
            if (!active || NavigatingWithPad && focusedId.HasValue || CostaTouch.Available && MenuPad == null ||
                Event.current.type != EventType.Repaint)
                return;
            Matrix4x4 matrix = GUI.matrix;
            Color color = GUI.color;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = new Color(1, 0.80f, 0.52f);
            GUI.DrawTexture(new Rect(pointer.x - 5, pointer.y - 1, 10, 2), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(pointer.x - 1, pointer.y - 5, 2, 10), Texture2D.whiteTexture);
            GUI.color = color;
            GUI.matrix = matrix;
        }
    }
}
