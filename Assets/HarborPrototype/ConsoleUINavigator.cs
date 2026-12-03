using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace CostaLivre
{
    internal sealed class ConsoleUINavigator
    {
        internal readonly struct Entry
        {
            internal readonly int Id;
            internal readonly Vector2 Position;
            internal readonly bool Slider;

            internal Entry(int id, Vector2 position, bool slider)
            {
                Id = id;
                Position = position;
                Slider = slider;
            }
        }

        private readonly Transform owner;
        private readonly List<GameObject> targets = new(32);
        private List<Entry> previous = new(32);
        private List<Entry> visible = new(32);
        private EventSystem events;
        private EventSystem ownedEvents;
        private GameObject selectedObject;
        private int scope;
        private int focusedId;
        private int focusedIndex = -1;
        private int inputFrame = -1;
        private bool editing;
        private bool submit;
        private int sliderStep;
        private Vector2 lastDirection;
        private float repeatAt;

        internal ConsoleUINavigator(Transform owner) => this.owner = owner;

        internal bool Begin(int screen)
        {
            Gamepad pad = Gamepad.current;
            bool enabled = screen != 0 && pad != null && Application.isFocused &&
                !(TouchScreenKeyboard.isSupported && TouchScreenKeyboard.visible);
            if (!enabled || scope != screen)
            {
                if (scope != 0)
                    Clear();
                scope = enabled ? screen : 0;
            }
            if (!enabled)
                return false;

            visible.Clear();
            submit = false;
            sliderStep = 0;
            if (Time.frameCount == inputFrame)
                return true;
            inputFrame = Time.frameCount;

            Vector2 raw = pad.dpad.ReadValue();
            Vector2 direction = NavigationDirection(raw.sqrMagnitude > .1f ? raw : pad.leftStick.ReadValue());
            float now = Time.unscaledTime;
            bool move = direction != Vector2.zero && (direction != lastDirection || now >= repeatAt);
            if (move)
                repeatAt = now + (direction != lastDirection ? .32f : .105f);
            lastDirection = direction;

            if (focusedIndex < 0 || focusedIndex >= previous.Count)
                return true;
            bool recover = selectedObject == null || events == null || events.currentSelectedGameObject != selectedObject;
            if (recover)
            {
                editing = false;
                Select(focusedIndex, focusedId);
            }
            if (editing && pad.buttonEast.wasPressedThisFrame)
                editing = false;
            if (move && !recover)
            {
                if (editing && direction.x != 0f)
                    sliderStep = (int)direction.x;
                else
                {
                    editing = false;
                    int next = FindNeighbor(previous, focusedIndex, direction);
                    Select(next, previous[next].Id);
                }
            }
            if (pad.buttonSouth.wasPressedThisFrame && !recover)
            {
                if (previous[focusedIndex].Slider)
                    editing = !editing;
                else
                    submit = true;
            }
            return true;
        }

        internal void End()
        {
            if (focusedIndex >= visible.Count || focusedIndex >= 0 && visible[focusedIndex].Id != focusedId)
            {
                int match = -1;
                for (int i = 0; i < visible.Count; i++)
                    if (visible[i].Id == focusedId)
                    {
                        match = i;
                        break;
                    }
                editing = false;
                if (visible.Count > 0)
                {
                    int replacement = match >= 0 ? match : Mathf.Min(focusedIndex, visible.Count - 1);
                    Select(replacement, visible[replacement].Id);
                }
                else
                    ClearSelection();
            }
            (visible, previous) = (previous, visible);
        }

        internal bool Button(int id, Rect area)
        {
            if (!Visit(id, area, false))
                return false;
            bool pressed = submit;
            submit = false;
            return pressed;
        }

        internal int Slider(int id, Rect area) => Visit(id, area, true) ? sliderStep : 0;

        private bool Visit(int id, Rect bounds, bool slider)
        {
            Vector2 point = GUIUtility.GUIToScreenPoint(bounds.center);
            if (point.x < 0 || point.x > Screen.width || point.y < 0 || point.y > Screen.height)
                return false;
            int index = visible.Count;
            visible.Add(new Entry(id, point, slider));
            if (focusedIndex < 0)
                Select(index, id);
            if (focusedIndex != index || focusedId != id)
                return false;
            DrawFocus(bounds, editing && slider);
            return true;
        }

        private void Select(int index, int id)
        {
            events = EventSystem.current;
            if (events == null)
            {
                if (ownedEvents == null)
                {
                    var host = new GameObject("Console Menu EventSystem");
                    host.transform.SetParent(owner, false);
                    ownedEvents = host.AddComponent<EventSystem>();
                }
                events = ownedEvents;
            }
            while (targets.Count <= index)
            {
                var target = new GameObject($"Menu control {targets.Count + 1}");
                target.transform.SetParent(owner, false);
                targets.Add(target);
            }
            focusedId = id;
            focusedIndex = index;
            selectedObject = targets[index];
            if (events.currentSelectedGameObject != selectedObject)
                events.SetSelectedGameObject(selectedObject);
        }

        internal void Clear()
        {
            ClearSelection();
            previous.Clear();
            visible.Clear();
            lastDirection = Vector2.zero;
            scope = 0;
        }

        private void ClearSelection()
        {
            if (events != null && selectedObject != null && events.currentSelectedGameObject == selectedObject)
                events.SetSelectedGameObject(null);
            selectedObject = null;
            focusedIndex = -1;
            editing = false;
        }

        internal static Vector2 NavigationDirection(Vector2 input)
        {
            if (Mathf.Max(Mathf.Abs(input.x), Mathf.Abs(input.y)) < .54f)
                return Vector2.zero;
            return Mathf.Abs(input.x) > Mathf.Abs(input.y)
                ? new Vector2(Mathf.Sign(input.x), 0f) : new Vector2(0f, -Mathf.Sign(input.y));
        }

        internal static int FindNeighbor(List<Entry> entries, int current, Vector2 direction)
        {
            int next = current;
            float best = float.MaxValue;
            for (int i = 0; i < entries.Count; i++)
            {
                Vector2 delta = entries[i].Position - entries[current].Position;
                float along = Vector2.Dot(delta, direction);
                if (along < 1f)
                    continue;
                float across = Mathf.Abs(direction.x != 0f ? delta.y : delta.x);
                float score = along + across * 3.2f + across * across / along;
                if (score >= best)
                    continue;
                best = score;
                next = i;
            }
            return next;
        }

        private static void DrawFocus(Rect area, bool editing)
        {
            Color original = GUI.color;
            GUI.color = editing ? new Color(.48f, 1f, .71f, .97f) : new Color(1f, .79f, .40f, .95f);
            GUI.DrawTexture(new Rect(area.x, area.y, area.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(area.x, area.yMax - 2f, area.width, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(area.x, area.y, 2f, area.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(area.xMax - 2f, area.y, 2f, area.height), Texture2D.whiteTexture);
            GUI.color = original;
        }
    }
}
