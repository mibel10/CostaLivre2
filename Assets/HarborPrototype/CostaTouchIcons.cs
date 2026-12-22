using UnityEngine;

namespace CostaLivre
{
    /// <summary>
    /// High-resolution 128x128 anti-aliased SDF icons and category color accents for mobile touch controls.
    /// </summary>
    internal sealed class CostaTouchIcons
    {
        internal const int PedalFreio = (int)CostaTouch.Control.Reverse + 1;
        internal const int SairDoVeiculo = PedalFreio + 1;
        internal const int Conversar = SairDoVeiculo + 1;
        private readonly Texture2D[] icons = new Texture2D[Conversar + 1];
        private Texture2D round;
        private Texture2D rim;
        private const int Size = 128;

        internal Texture2D Round=>round??=Make("Control disk",point=>point.magnitude-9.8f,relevo:true);
        internal Texture2D Rim => rim ??= Make("Control rim", point => Mathf.Abs(point.magnitude - 9.4f) - 0.36f);
        internal Texture2D Icon(int index) => icons[index] ??= CriarIcone(index);

        // Capturar o índice só no primeiro uso. Na consulta por botão/quadro,
        // a captura no próprio Icon alocava mesmo quando a textura já existia.
        private static Texture2D CriarIcone(int index) => Make($"Control icon {index}", point => Glyph(index, point));

        internal static Color CategoryTint(int index)
        {
            return (CostaTouch.Control)index switch
            {
                CostaTouch.Control.Fire or CostaTouch.Control.Aim or CostaTouch.Control.Reload or CostaTouch.Control.Threaten
                    => new Color(0.98f, 0.38f, 0.34f),
                CostaTouch.Control.Use or CostaTouch.Control.Swap or CostaTouch.Control.Holster
                    => new Color(0.98f, 0.76f, 0.28f),
                CostaTouch.Control.Move or CostaTouch.Control.Sprint or CostaTouch.Control.Jump or CostaTouch.Control.Crouch or CostaTouch.Control.Roll
                    => new Color(0.36f, 0.78f, 0.98f),
                _ => new Color(0.76f, 0.90f, 0.94f)
            };
        }

        internal void Release()
        {
            Object.Destroy(round);
            Object.Destroy(rim);
            foreach (Texture2D icon in icons)
                Object.Destroy(icon);
        }

        private static Texture2D Make(string name,System.Func<Vector2,float> distance,bool relevo=false)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = texture.GetRawTextureData<Color32>().AsSpan();
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    Vector2 point = new((x + 0.5f) * 20f / Size - 10f, (y + 0.5f) * 20f / Size - 10f);
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(0.5f - distance(point) * 3.8f) * 255f);
                    // Um relevo discreto na base do botão (mesma textura,
                    // mesmo alpha e hitbox). Não escurecer os ícones brancos.
                    byte cinza=relevo?(byte)Mathf.RoundToInt(255f*(1f-.065f*Mathf.Clamp01(point.sqrMagnitude/96f))):(byte)255;
                    pixels[y*Size+x]=new Color32(cinza,cinza,cinza,alpha);
                }
            }
            texture.Apply(false, true);
            return texture;
        }

        private static float Segment(Vector2 p, float x1, float y1, float x2, float y2, float thickness = 0.72f)
        {
            Vector2 a = new(x1, y1);
            Vector2 b = new(x2, y2);
            Vector2 delta = b - a;
            float lenSq = delta.sqrMagnitude;
            if (lenSq < 0.0001f)
                return (p - a).magnitude - thickness;
            Vector2 nearest = a + delta * Mathf.Clamp01(Vector2.Dot(p - a, delta) / lenSq);
            return (p - nearest).magnitude - thickness;
        }

        private static float Circle(Vector2 p, float x, float y, float radius) =>
            (p - new Vector2(x, y)).magnitude - radius;

        private static float Ring(Vector2 p, float x, float y, float radius, float thickness = 0.68f) =>
            Mathf.Abs((p - new Vector2(x, y)).magnitude - radius) - thickness;

        private static float Box(Vector2 p, float cx, float cy, float hw, float hh, float round = 0.35f)
        {
            Vector2 d = new Vector2(Mathf.Abs(p.x - cx) - hw + round, Mathf.Abs(p.y - cy) - hh + round);
            return Mathf.Min(Mathf.Max(d.x, d.y), 0f) + new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f)).magnitude - round;
        }

        // Sobrecargas de aridade fixa: sem o array de params alocado a cada pixel.
        private static float Min(float a, float b) => Mathf.Min(a, b);
        private static float Min(float a, float b, float c) => Mathf.Min(a, Mathf.Min(b, c));
        private static float Min(float a, float b, float c, float d) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d));
        private static float Min(float a, float b, float c, float d, float e) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, Mathf.Min(d, e)));
        private static float Min(float a, float b, float c, float d, float e, float f) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, Mathf.Min(d, Mathf.Min(e, f))));
        private static float Min(float a, float b, float c, float d, float e, float f, float g) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, Mathf.Min(d, Mathf.Min(e, Mathf.Min(f, g)))));
        private static float Min(float a, float b, float c, float d, float e, float f, float g, float h) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, Mathf.Min(d, Mathf.Min(e, Mathf.Min(f, Mathf.Min(g, h))))));
        private static float Min(float a, float b, float c, float d, float e, float f, float g, float h, float i) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, Mathf.Min(d, Mathf.Min(e, Mathf.Min(f, Mathf.Min(g, Mathf.Min(h, i)))))));
        private static float Min(float a, float b, float c, float d, float e, float f, float g, float h, float i, float j) => Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, Mathf.Min(d, Mathf.Min(e, Mathf.Min(f, Mathf.Min(g, Mathf.Min(h, Mathf.Min(i, j))))))));

        private static float Glyph(int index, Vector2 p)
        {
            if (index == PedalFreio)
            {
                return Min(
                    Box(p, 0f, 0f, 4.8f, 4.4f, 1.0f),
                    Segment(p, -2.5f, 1.5f, 2.5f, 1.5f, 0.55f),
                    Segment(p, -2.5f, -1.5f, 2.5f, -1.5f, 0.55f)
                );
            }
            if (index == Conversar)
            {
                return Min(Mathf.Abs(Box(p, 0f, 1f, 5.9f, 4.1f, 1.9f)) - .55f,
                    Segment(p, -1.9f, -3.1f, -3.8f, -5.55f, .6f),
                    Circle(p, -2.75f, 1f, .82f), Circle(p, 0f, 1f, .82f), Circle(p, 2.75f, 1f, .82f));
            }
            if (index == SairDoVeiculo)
            {
                return Min(
                    Segment(p, -1.5f, 5.5f, -5.2f, 5.5f), Segment(p, -5.2f, 5.5f, -5.2f, -5.5f),
                    Segment(p, -5.2f, -5.5f, -1.5f, -5.5f), Segment(p, -1.6f, 0f, 5.7f, 0f),
                    Segment(p, 2.9f, 2.8f, 5.7f, 0f), Segment(p, 2.9f, -2.8f, 5.7f, 0f));
            }

            switch ((CostaTouch.Control)index)
            {
                case CostaTouch.Control.Sprint:
                    return Min(
                        Segment(p, -5.5f, 4.2f, -0.8f, 0f), Segment(p, -0.8f, 0f, -5.5f, -4.2f),
                        Segment(p, 0.4f, 4.2f, 5.2f, 0f), Segment(p, 5.2f, 0f, 0.4f, -4.2f));
                case CostaTouch.Control.Crouch:
                    return Min(
                        Circle(p, 0.4f, 3.8f, 1.5f),
                        Segment(p, 0.2f, 2.2f, -1.8f, -0.5f),
                        Segment(p, -1.8f, -0.5f, 1.8f, -2.2f),
                        Segment(p, 1.8f, -2.2f, 1.8f, -4.8f),
                        Segment(p, -5.0f, -5.0f, 5.0f, -5.0f, 0.55f));
                case CostaTouch.Control.Reverse:
                    return Min(
                        Segment(p, 0f, 5.2f, 0f, -5.2f),
                        Segment(p, -4f, -1.4f, 0f, -5.4f),
                        Segment(p, 4f, -1.4f, 0f, -5.4f));
                case CostaTouch.Control.Accelerate:
                case CostaTouch.Control.Jump:
                    return Min(
                        Segment(p, 0f, -5.2f, 0f, 5.2f),
                        Segment(p, -4.0f, 1.4f, 0f, 5.4f),
                        Segment(p, 4.0f, 1.4f, 0f, 5.4f));
                case CostaTouch.Control.Roll:
                    float rollArc = p.x > 0.5f && p.y < -0.5f ? 10f : Ring(p, 0f, 0f, 4.6f);
                    return Min(rollArc, Segment(p, 2.2f, -4.4f, 5.2f, -2.2f), Segment(p, 2.2f, -4.4f, 0.2f, -1.4f));
                case CostaTouch.Control.Use: // Steering wheel / enter
                    return Min(
                        Ring(p, 0f, 0f, 5.0f, 0.72f),
                        Circle(p, 0f, 0f, 1.4f),
                        Segment(p, -4.4f, 0.4f, 4.4f, 0.4f, 0.6f),
                        Segment(p, 0f, 0f, 0f, -4.6f, 0.6f));
                case CostaTouch.Control.Aim:
                    return Min(
                        Ring(p, 0f, 0f, 4.6f, 0.62f),
                        Circle(p, 0f, 0f, 1.0f),
                        Segment(p, -6.8f, 0f, -3.0f, 0f, 0.55f), Segment(p, 3.0f, 0f, 6.8f, 0f, 0.55f),
                        Segment(p, 0f, -6.8f, 0f, -3.0f, 0.55f), Segment(p, 0f, 3.0f, 0f, 6.8f, 0.55f));
                case CostaTouch.Control.Fire: // Bullet / shot
                    return Min(
                        Box(p, -1.0f, 0f, 3.4f, 2.0f, 0.4f),
                        Circle(p, 2.8f, 0f, 2.0f),
                        Segment(p, -5.8f, 2.8f, -4.8f, 2.8f, 0.5f),
                        Segment(p, -6.2f, 0f, -4.8f, 0f, 0.5f),
                        Segment(p, -5.8f, -2.8f, -4.8f, -2.8f, 0.5f));
                case CostaTouch.Control.Reload:
                case CostaTouch.Control.Retry:
                    float arc = p.x > 0.4f && p.y > 0.8f ? 10f : Ring(p, 0f, 0f, 4.8f);
                    return Min(arc, Segment(p, 0.4f, 4.8f, 4.8f, 4.8f), Segment(p, 4.8f, 4.8f, 3.4f, 1.0f));
                case CostaTouch.Control.Swap:
                    return Min(
                        Segment(p, -5.2f, 2.2f, 5.2f, 2.2f), Segment(p, 2.2f, 5.0f, 5.2f, 2.2f),
                        Segment(p, -5.2f, -2.2f, 5.2f, -2.2f), Segment(p, -5.2f, -2.2f, -2.2f, -5.0f));
                case CostaTouch.Control.Map:
                    return Min(
                        Segment(p, -5.6f, -4.6f, -5.6f, 4.0f, 0.55f), Segment(p, -5.6f, 4.0f, -1.8f, 5.6f, 0.55f),
                        Segment(p, -1.8f, 5.6f, 1.8f, 4.0f, 0.55f), Segment(p, 1.8f, 4.0f, 5.6f, 5.6f, 0.55f),
                        Segment(p, 5.6f, 5.6f, 5.6f, -3.6f, 0.55f), Segment(p, -5.6f, -4.6f, -1.8f, -3.0f, 0.55f),
                        Segment(p, -1.8f, -3.0f, 1.8f, -4.6f, 0.55f), Segment(p, 1.8f, -4.6f, 5.6f, -3.6f, 0.55f),
                        Segment(p, -1.8f, -3.0f, -1.8f, 5.6f, 0.45f), Segment(p, 1.8f, -4.6f, 1.8f, 4.0f, 0.45f));
                case CostaTouch.Control.Bag:
                    return Min(
                        Box(p, 0f, -0.6f, 4.2f, 4.4f, 0.9f),
                        Segment(p, -2.0f, 5.4f, 2.0f, 5.4f, 0.65f),
                        Segment(p, -2.0f, 3.8f, -2.0f, 5.4f, 0.55f),
                        Segment(p, 2.0f, 3.8f, 2.0f, 5.4f, 0.55f),
                        Segment(p, -2.4f, -0.8f, 2.4f, -0.8f, 0.55f));
                case CostaTouch.Control.Shoulder:
                    return Min(
                        Circle(p, 0f, 3.0f, 1.5f),
                        Segment(p, 0f, 1.5f, 0f, -4.8f),
                        Segment(p, -5.6f, -1.0f, 5.6f, -1.0f),
                        Segment(p, -5.6f, -1.0f, -2.8f, 1.8f),
                        Segment(p, 5.6f, -1.0f, 2.8f, 1.8f));
                case CostaTouch.Control.Threaten: // Exclamation / intimidation
                    return Min(
                        Segment(p, 0f, -0.8f, 0f, 5.4f, 0.95f),
                        Circle(p, 0f, -4.2f, 1.15f));
                case CostaTouch.Control.Holster: // Empty hand / holster slash
                    return Min(
                        Box(p, 0f, -1.0f, 2.8f, 2.4f, 0.8f),
                        Segment(p, -2.4f, 1.2f, -2.4f, 4.6f, 0.55f),
                        Segment(p, -0.8f, 1.2f, -0.8f, 5.2f, 0.55f),
                        Segment(p, 0.8f, 1.2f, 0.8f, 5.0f, 0.55f),
                        Segment(p, 2.4f, 1.0f, 2.4f, 4.0f, 0.55f));
                case CostaTouch.Control.Menu:
                    return Min(
                        Segment(p, -4.8f, 3.6f, 4.8f, 3.6f),
                        Segment(p, -4.8f, 0f, 4.8f, 0f),
                        Segment(p, -4.8f, -3.6f, 4.8f, -3.6f));
                default:
                    return Circle(p, 0f, 0f, 3.0f);
            }
        }
    }
}
