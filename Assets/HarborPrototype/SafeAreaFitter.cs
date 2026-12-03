using UnityEngine;

namespace CostaLivre
{
    internal readonly struct SafeAreaFitter
    {
        private readonly Rect area;
        private readonly Vector2 display;
        internal float Scale { get; }
        internal float Width => area.width / Scale;
        internal float Height => area.height / Scale;
        internal Vector2 TopLeft => new(area.xMin, display.y - area.yMax);

        internal Rect Area => area;
        internal static Rect AreaDaTela => CostaTvSettings.AplicarMargem(Screen.safeArea);
        internal static SafeAreaFitter Current => new(AreaDaTela, Screen.width, Screen.height, CostaTvSettings.EscalaHud);

        internal SafeAreaFitter(Rect safeArea, int width, int height, float interfaceScale = 1f,
            CostaHudLayout.Plataforma gameplay = CostaHudLayout.Plataforma.Padrao)
        {
            display = new Vector2(Mathf.Max(1, width), Mathf.Max(1, height));
            float left = Mathf.Clamp(safeArea.xMin, 0, display.x);
            float right = Mathf.Clamp(safeArea.xMax, 0, display.x);
            float bottom = Mathf.Clamp(safeArea.yMin, 0, display.y);
            float top = Mathf.Clamp(safeArea.yMax, 0, display.y);
            area = right > left && top > bottom
                ? Rect.MinMaxRect(left, bottom, right, top)
                : new Rect(Vector2.zero, display);
            if (gameplay != CostaHudLayout.Plataforma.Padrao)
            {
                float preferida = Mathf.Min(area.width / 960f, area.height / 590f) * interfaceScale;
                Scale = Mathf.Min(preferida, Mathf.Min(area.width / 740f, area.height / 520f));
                return;
            }
            float baseScale = Mathf.Max(.5f, Mathf.Min(1.5f, Mathf.Min(area.width / 840f, area.height / 520f)));
            float maxFit = Mathf.Min(area.width / 745f, area.height / (CostaTouch.Available ? 470f : 420f));
            Scale = Mathf.Max(.35f, Mathf.Min(baseScale * interfaceScale, Mathf.Max(baseScale, maxFit)));
        }

        internal Vector2 ViewportPoint(float x, float y) =>
            new((x * display.x - area.xMin) / Scale, (area.yMax - y * display.y) / Scale);

        internal Rect FullScreenInHud => new(-TopLeft.x / Scale, -TopLeft.y / Scale,
            display.x / Scale, display.y / Scale);

        internal void Fit(RectTransform content)
        {
            Vector2 min = new(area.xMin / display.x, area.yMin / display.y);
            Vector2 max = new(area.xMax / display.x, area.yMax / display.y);
            if (content.anchorMin != min)
                content.anchorMin = min;
            if (content.anchorMax != max)
                content.anchorMax = max;
        }
    }
}
