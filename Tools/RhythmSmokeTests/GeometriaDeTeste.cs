// Suporte ao teste de lógica de CostaDesafioDeRitmo. Não emula áudio, cena nem entrada da Unity.
using System;

namespace CostaLivre
{
    internal static class CostaBanda { internal const float Intervalo = .68f; }
}

namespace UnityEngine
{
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    public sealed class MinAttribute : Attribute { public MinAttribute(float value) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float min, float max) { } }
    public readonly record struct Vector2(float x, float y);
    public record struct Vector3(float x, float y, float z)
    {
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    }
    public readonly record struct Rect(float xMin, float yMin, float width, float height)
    {
        public float xMax => xMin + width;
        public float yMax => yMin + height;
        public bool Contains(Vector2 p) => xMin <= p.x && p.x < xMax && yMin <= p.y && p.y < yMax;
    }
    public static class Mathf
    {
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Clamp(int a, int min, int max) => Math.Clamp(a, min, max);
        public static float Clamp(float a, float min, float max) => Math.Clamp(a, min, max);
        public static float Clamp01(float a) => Math.Clamp(a, 0f, 1f);
        public static float Abs(float a) => Math.Abs(a);
        public static float Repeat(float a, float b) => a - MathF.Floor(a / b) * b;
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
    }
}
