// Dublês instrumentam argumentos e estado; não reproduzem Unity, rede ou PhysX.
using System;
using UnityEngine;

namespace UnityEngine
{
    internal class Component
    {
        internal GameObject gameObject;
        internal Transform transform => gameObject.transform;
    }
    internal sealed class GameObject
    {
        internal readonly Transform transform;
        internal bool activeInHierarchy = true;
        internal GameObject(string nome = "") => transform = new Transform { gameObject = this };
        internal T AddComponent<T>() where T : Component, new() => new T { gameObject = this };
    }
    internal sealed class Transform : Component
    {
        internal Vector3 position;
        internal Quaternion rotation;
        internal Vector3 forward;
        internal Vector3 TransformPoint(Vector3 local) => position + local;
    }
    [Flags] internal enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    internal sealed class CharacterController : Component
    {
        internal int passos;
        internal Vector3 ultimo;
        internal float proporcao = 1f;
        internal CollisionFlags contatos;
        internal CollisionFlags Move(Vector3 passo)
        {
            passos++;
            ultimo = passo;
            transform.position += passo * proporcao;
            return contatos;
        }
    }
    internal record struct Vector3(float x, float y, float z)
    {
        internal static Vector3 up => new(0, 1, 0);
        internal static Vector3 zero => default;
        internal static long medidas, planos;
        internal float sqrMagnitude { get { medidas++; return x*x + y*y + z*z; } }
        internal Vector3 normalized
        {
            get { float l = MathF.Sqrt(sqrMagnitude); return l <= .00001f ? default : this * (1f / l); }
        }
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator *(Vector3 a, float f) => new(a.x*f, a.y*f, a.z*f);
    }
    internal readonly record struct Quaternion(float x, float y, float z, byte origem = 0)
    {
        internal static Quaternion LookRotation(Vector3 v) => new(v.x, v.y, v.z, 1);
        internal static Quaternion Euler(float x, float y, float z) => new(x,y,z,2);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.x+b.x, a.y+b.y, a.z+b.z, 3);
    }
    internal static class Mathf
    {
        internal const float PI = MathF.PI;
        internal static float Min(float a,float b) => MathF.Min(a,b);
        internal static float Max(float a,float b) => MathF.Max(a,b);
        internal static float Sin(float v) => MathF.Sin(v);
        internal static float Clamp01(float x) => Math.Clamp(x, 0f, 1f);
        internal static float Lerp(float a,float b,float f) => a + (b-a)*Clamp01(f);
    }
}

namespace CostaLivre
{
    internal sealed class Sessao
    {
        internal bool Online;
        internal Vector3 UltimoPedido;
        internal Vector3 LimitRacerMotion(Vector3 pes, Vector3 displacement)
        {
            UltimoPedido = displacement;
            // Fronteira simulada: preserve o pedido antes de uma limitação autoritativa.
            return Online ? displacement * .87f : displacement;
        }
    }
}
