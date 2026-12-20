namespace UnityEngine
{
    internal readonly struct Vector3
    {
        internal readonly float x, y, z;
        internal Vector3(float x, float y, float z) => (this.x, this.y, this.z) = (x, y, z);
    }

    internal static class Mathf
    {
        internal static float Abs(float valor) => System.Math.Abs(valor);
    }
}

namespace CostaLivre
{
    internal static class CostaText
    {
        internal static string L(string en, string pt) => pt;
    }
}
