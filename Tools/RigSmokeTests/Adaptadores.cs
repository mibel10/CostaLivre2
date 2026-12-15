// Teste fora do Unity. A hierarquia vem do .controller do jogo; a álgebra é de
// System.Numerics, vetores-linha, portanto a composição inverte os operandos.
using N = System.Numerics;

namespace UnityEngine;

internal readonly record struct Pose(Vector3 position, Quaternion rotation);

internal readonly record struct Quaternion(N.Quaternion Q)
{
    internal static Quaternion identity => new(N.Quaternion.Identity);
    internal static Quaternion Slerp(Quaternion a, Quaternion b, float t) => new(N.Quaternion.Slerp(a.Q, b.Q, t));
    internal static Quaternion Euler(float x, float y, float z)
    {
        const float rad = MathF.PI / 180;
        return new(N.Quaternion.CreateFromYawPitchRoll(y * rad, x * rad, z * rad));
    }
    public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.Q * b.Q);
}

internal readonly record struct Vector3(N.Vector3 V)
{
    internal Vector3(float x, float y, float z) : this(new N.Vector3(x, y, z)) { }
    internal static Vector3 zero => default;
    internal static float Dot(Vector3 a, Vector3 b) => N.Vector3.Dot(a.V, b.V);
    public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.V + b.V);
    public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.V - b.V);
}

internal readonly record struct Matrix4x4(N.Matrix4x4 M)
{
    internal Matrix4x4 inverse => N.Matrix4x4.Invert(M, out var i) ? new(i) : throw new Exception("base singular");
    internal Vector3 MultiplyPoint3x4(Vector3 v) => new(N.Vector3.Transform(v.V, M));
    internal static Matrix4x4 TRS(Vector3 p, Quaternion q, Vector3 s) =>
        new(N.Matrix4x4.CreateScale(s.V) * N.Matrix4x4.CreateFromQuaternion(q.Q) * N.Matrix4x4.CreateTranslation(p.V));
    public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new(b.M * a.M);
    internal Quaternion rotation => N.Matrix4x4.Decompose(M, out _, out var q, out _) ? new(q) : throw new Exception();
    internal Vector3 lossyScale => N.Matrix4x4.Decompose(M, out var s, out _, out _) ? new(s) : throw new Exception();
}

internal sealed class Transform(string nome, Transform pai = null)
{
    internal readonly string name = nome;
    internal readonly Dictionary<string, Transform> filhos = new();
    internal Transform parent = pai;
    internal Vector3 localPosition;
    internal Quaternion localRotation = Quaternion.Euler(0, 0, 0);
    internal Vector3 localScale = new(1, 1, 1);
    internal Matrix4x4 Mundo => (parent?.Mundo ?? new Matrix4x4(N.Matrix4x4.Identity))
        * Matrix4x4.TRS(localPosition, localRotation, localScale);
    internal Quaternion rotation
    {
        get => (parent?.rotation ?? Quaternion.identity) * localRotation;
        set => localRotation = new(N.Quaternion.Inverse((parent?.rotation ?? Quaternion.identity).Q) * value.Q);
    }
    internal Vector3 position => Mundo.MultiplyPoint3x4(default);
    internal Vector3 forward => new(N.Vector3.Transform(N.Vector3.UnitZ, Mundo.rotation.Q));
    internal Transform Find(string filho) => filhos.GetValueOrDefault(filho);
    internal void SetLocalPositionAndRotation(Vector3 p, Quaternion r) => (localPosition, localRotation) = (p, r);
    internal void SetParent(Transform t, bool preservar)
    {
        if (preservar) throw new NotSupportedException();
        parent = t;
    }
}
