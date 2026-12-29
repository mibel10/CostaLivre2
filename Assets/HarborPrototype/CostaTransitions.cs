using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaTransitions
    {
        private float began = -20;
        private float length = 1;
        private float cover;
        internal bool TransicaoZeroCorteAtiva { get; private set; }
        internal void MarcarZeroCorte(bool ativa) => TransicaoZeroCorteAtiva = ativa;
        private string title = "";
        private GUIStyle heading, resultadoDetalhe;
        private string resultado = "";

        private const float DiscoveryDuration = 3.1f;
        private int region = -1, candidateRegion = -1, discoveryRegion = -1;
        private float candidateSince, discoverySince;
        private GUIStyle discoveryHeading;
        private readonly GUIContent glyph = new();
        private static readonly string[] Glyphs = BuildGlyphs();

        internal void ResetDiscovery(Vector3 position)
        {
            region = candidateRegion = CostaCity.RegionAt(position);
            discoveryRegion = -1;
        }

        internal bool ObserveRegion(Vector3 position)
        {
            int next = CostaCity.RegionAt(position);
            float now = Time.time;
            if (region < 0)
            {
                ResetDiscovery(position);
                return false;
            }
            if (next != candidateRegion)
            {
                candidateRegion = next;
                candidateSince = now;
            }
            if (candidateRegion == region || now - candidateSince < .7f)
                return false;

            region = discoveryRegion = candidateRegion;
            discoverySince = Time.time;
            return true;
        }

        internal void DrawDiscovery()
        {
            if (discoveryRegion < 0 || Event.current.type != EventType.Repaint)
                return;

            float t = (Time.time - discoverySince) / DiscoveryDuration;
            if (t >= 1f)
                return;
            Rect safe = Screen.safeArea;
            float appear = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 5.5f));
            float alpha = appear * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.64f, 1f, t)));
            discoveryHeading ??= new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            string name = CostaCity.RegionName(discoveryRegion);
            float sizeLimit = safe.width / (name.Length * 1.02f);
            discoveryHeading.fontSize = Mathf.Max(10, Mathf.FloorToInt(Mathf.Min(safe.height * .043f, sizeLimit, 50f)));
            float gap = Mathf.Lerp(.26f, .08f, appear) * discoveryHeading.fontSize;
            float width = Mathf.Max(0, (name.Length - 1) * gap);
            System.Span<float> advances = stackalloc float[name.Length];
            for (int i = 0; i < name.Length; i++)
            {
                glyph.text = name[i] < Glyphs.Length ? Glyphs[name[i]] : name[i].ToString();
                width += advances[i] = discoveryHeading.CalcSize(glyph).x;
            }

            float x = safe.center.x - width * .5f;
            float y = Screen.height - safe.yMax + safe.height * .215f + (1f - appear) * 11f;
            float height = discoveryHeading.fontSize * 1.62f;
            Color previous = GUI.color;
            GUI.color = new Color(.012f, .022f, .03f, alpha * .83f);
            for (int i = 0; i < name.Length; i++)
            {
                glyph.text = name[i] < Glyphs.Length ? Glyphs[name[i]] : name[i].ToString();
                GUI.Label(new Rect(x + 1f, y + 2f, advances[i] + 2f, height), glyph, discoveryHeading);
                x += advances[i] + gap;
            }
            x = safe.center.x - width * .5f;
            GUI.color = new Color(1f, .93f, .81f, alpha);
            for (int i = 0; i < name.Length; i++)
            {
                glyph.text = name[i] < Glyphs.Length ? Glyphs[name[i]] : name[i].ToString();
                GUI.Label(new Rect(x, y, advances[i] + 2f, height), glyph, discoveryHeading);
                x += advances[i] + gap;
            }
            GUI.DrawTexture(new Rect(safe.center.x - 27f, y + height, 54f, 1.5f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static string[] BuildGlyphs()
        {
            // The region titles authored in CostaCity use ASCII.
            var letters = new string[128];
            for (int i = 0; i < letters.Length; i++)
                letters[i] = ((char)i).ToString();
            return letters;
        }

        internal bool Active => Time.unscaledTime - began < length;

        internal void Begin(string caption, float duration, float opacity, string detalhe = "")
        {
            began = Time.unscaledTime;
            length = duration;
            cover = opacity;
            title = caption;
            resultado = detalhe;
        }

        internal void Draw()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            float t = (Time.unscaledTime - began) / length;
            if (t >= 1)
                return;
            float alpha = cover * (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 1.8f)));
            Color previous = GUI.color;
            GUI.color = new Color(.014f,.035f,.045f,alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            if (title.Length > 0)
            {
                float visible = Mathf.SmoothStep(0, 1, t * 9f) * (1 - Mathf.SmoothStep(.60f, 1, t));
                heading ??= new GUIStyle(GUI.skin.label)
                    { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                heading.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .045f), 18, 48);
                float offset = 9 * (1 - Mathf.SmoothStep(0, 1, t * 5));
                GUI.color = new Color(.99f,.88f,.71f,visible);
                float y = Screen.height * .32f + offset;
                GUI.Label(new Rect(0, y, Screen.width, heading.fontSize * 2), title, heading);
                GUI.DrawTexture(new Rect(Screen.width*.5f - 31, y + heading.fontSize * 1.64f, 62, 2), Texture2D.whiteTexture);
                if (resultado.Length > 0)
                    DesenharResultado(y + heading.fontSize * 1.88f, visible);
            }
            GUI.color = previous;
        }
        private void DesenharResultado(float y, float alpha, string detalhe = null)
        {
            Rect safe = SafeAreaFitter.AreaDaTela;
            if (safe.width <= 0 || safe.height <= 0)
                safe = new Rect(0, 0, Screen.width, Screen.height);
            resultadoDetalhe ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold
            };
            resultadoDetalhe.fontSize = Mathf.Clamp(Mathf.RoundToInt(safe.height * .029f), 13, 34);
            float width = Mathf.Min(safe.width * .8f, 39f * resultadoDetalhe.fontSize);
            Rect painel = new(safe.center.x - width * .5f, y, width, resultadoDetalhe.fontSize * 3.5f);
            GUI.color = new Color(.027f, .05f, .063f, .88f * alpha);
            GUI.DrawTexture(painel, Texture2D.whiteTexture);
            GUI.color = new Color(.99f, .91f, .78f, alpha);
            GUI.Label(painel, detalhe ?? resultado, resultadoDetalhe);
        }
    }
}
