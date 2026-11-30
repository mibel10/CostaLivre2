using UnityEngine;
using UnityEngine.InputSystem;

namespace CostaLivre
{
    internal static class CostaUi
    {
        private static Vector2 pointer;
        private static bool active;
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

        internal static void Update(bool capturing, bool confirmTouchOnRelease = false)
        {
            click = held = TouchPointer = menuTouchClick = false;
            if (!confirmTouchOnRelease || !Application.isFocused)
                menuTouchId = -1;
            if (Touchscreen.current != null && CostaTouch.Available)
            {
                foreach (var finger in Touchscreen.current.touches)
                {
                    if (!finger.press.wasPressedThisFrame && !finger.press.isPressed && !finger.press.wasReleasedThisFrame)
                        continue;
                    active = TouchPointer = true;
                    pointer = CostaTouch.ScreenPoint(finger.position.ReadValue());
                    held = finger.press.isPressed;
                    if (!confirmTouchOnRelease)
                        click = finger.press.wasPressedThisFrame;
                    else
                    {
                        int id = finger.touchId.ReadValue();
                        if (held && finger.press.wasPressedThisFrame && Application.isFocused)
                        {
                            menuTouchId = id;
                            menuTouchStart = pointer;
                        }
                        if (id == menuTouchId && finger.press.wasReleasedThisFrame)
                        {
                            float tolerance = Mathf.Max(12f, Mathf.Min(Screen.width, Screen.height) * .035f);
                            click = menuTouchClick = finger.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Ended &&
                                (pointer - menuTouchStart).sqrMagnitude <= tolerance * tolerance;
                            menuTouchId = -1;
                        }
                    }
                    return;
                }
            }
            menuTouchId = -1;
            if (capturing)
                return;
            Gamepad pad = Gamepad.current;
            Mouse mouseInput = Mouse.current;
            if (pad == null || mouseInput?.delta.ReadValue().sqrMagnitude > 0.1f
                || mouseInput?.leftButton.wasPressedThisFrame == true)
                active = false;
            if (pad == null)
                return;
            Vector2 move = pad.leftStick.ReadValue();
            if (move.sqrMagnitude < 0.03f)
                move = pad.dpad.ReadValue();
            if (!active && (move.sqrMagnitude > 0.03f || pad.buttonSouth.wasPressedThisFrame))
            {
                active = true;
                Vector2 mouse = Mouse.current?.position.ReadValue() ?? new Vector2(Screen.width / 2f, Screen.height / 2f);
                pointer = new Vector2(mouse.x, Screen.height - mouse.y);
            }
            if (!active)
                return;
            pointer += new Vector2(move.x, -move.y) * (Mathf.Min(Screen.width, Screen.height) * 0.8f * Time.unscaledDeltaTime);
            pointer.x = Mathf.Clamp(pointer.x, 2, Screen.width - 2);
            pointer.y = Mathf.Clamp(pointer.y, 2, Screen.height - 2);
            click = pad.buttonSouth.wasPressedThisFrame;
            held = pad.buttonSouth.isPressed;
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

        internal static bool Button(Rect area, string label, GUIStyle style, bool nativeOnly = false)
        {
            int identity = unchecked(label.GetHashCode() * 397 ^ (int)area.x * 31 ^ (int)area.y);
            bool touch = CostaTouch.Available;
            bool pressed;
            if (nativeOnly)
                pressed = GUI.Button(area, label, style);
            else if (!touch)
                pressed = GUI.Button(area, label, style) || Pick(area);
            else
            {
                if (Event.current.type == EventType.Repaint)
                {
                    content.text = label;
                    style.Draw(area, content, false, held && area.Contains(Position), false, false);
                }
                pressed = Pick(area);
            }
            if (pressed)
            {
                pressed = TryActivateButton(identity, Time.unscaledTime);
                if (pressed)
                    Clicked?.Invoke();
            }
            float time = (Time.unscaledTime - clickedAt) * 5.5f;
            if (Event.current.type == EventType.Repaint && identity == lastButton && time < 1)
            {
                Color old = GUI.color;
                GUI.color = new Color(1,.83f,.59f,old.a * .24f * (1-time));
                GUI.DrawTexture(new Rect(area.x, area.yMax - 2, area.width * Mathf.Lerp(.44f, 1, time), 2),
                    Texture2D.whiteTexture);
                GUI.color = old;
            }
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

        internal static float Slider(Rect area, float value, float min, float max)
        {
            float result = GUI.HorizontalSlider(area, value, min, max);
            if (active && held && Event.current.type == EventType.Repaint && area.Contains(Position))
                return Mathf.Lerp(min, max, (Position.x - area.x) / area.width);
            return result;
        }

        internal static void DrawPointer()
        {
            if (!active || CostaTouch.Available && Gamepad.current == null || Event.current.type != EventType.Repaint)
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
