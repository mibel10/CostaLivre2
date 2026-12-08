// Apenas suporte ao teste puro. Não substitui Unity/Physics/CostaSession/arquivo transacional.
namespace UnityEngine
{
    public class ScriptableObject { }
    public sealed class CreateAssetMenuAttribute : System.Attribute { public string menuName; }
    public sealed class SerializeField : System.Attribute { }
    public sealed class TooltipAttribute : System.Attribute { public TooltipAttribute(string text) { } }
    public sealed class TextAreaAttribute : System.Attribute { }
    public sealed class ContextMenuAttribute : System.Attribute { public ContextMenuAttribute(string text) { } }
    public static class Resources { public static T Load<T>(string path) where T : class => null; }
    public static class Debug
    {
        public static void Log(object text, object context = null) { }
        public static void LogError(object text, object context = null) { }
        public static void LogWarning(object text) { }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public float sqrMagnitude => x * x + y * y + z * z;
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
    }
    public static class Mathf
    {
        public const float Rad2Deg = 57.29578f;
        public static int Clamp(int value, int min, int max) => System.Math.Clamp(value, min, max);
        public static int Max(int a, int b) => System.Math.Max(a, b);
        public static int Min(int a, int b) => System.Math.Min(a, b);
        public static float Atan2(float a, float b) => System.MathF.Atan2(a, b);
        public static int FloorToInt(float value) => (int)System.MathF.Floor(value);
        public static float Abs(float value) => System.MathF.Abs(value);
        public static float DeltaAngle(float current, float target)
        {
            float delta = (target - current) % 360f;
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }
    }
}

namespace CostaLivre
{
    using UnityEngine;
    internal static class CostaText { internal static string L(string en, string pt) => pt; }
    internal static class HarborBlockout
    {
        internal static Vector3 Cargo = new(5, 0, 10), Safehouse = new(-30, 0, 100);
    }
    internal static class CostaBuildTuning { internal static Vector3 CityWorkshop = new(-60, 0, 50); }
    internal static class CostaCity
    {
        internal sealed class District { internal float Center; }
        internal static District[] Districts = { new() { Center = 60 }, new() { Center = 350 }, new() { Center = 650 } };
        internal static float HighwayX = -140;
        internal static Vector3 Museum = new(-70, 0, 85), Hotel = new(-50, 0, 100), Station = new(-61, 0, 93);
        internal static Vector3[] Vendors = { new(1, 0, 1), new(2, 0, 2) };
    }
    internal sealed class CostaBag
    {
        internal int[] Amounts = System.Array.Empty<int>();
        internal int Count => Amounts.Sum();
    }
    internal static class CostaJobs
    {
        internal static bool Near(Vector3 a, Vector3 b, float radius) => System.MathF.Abs(a.y - b.y) <= 1.2f &&
            (a - b).sqrMagnitude <= radius * radius;
    }
    internal sealed class CostaCheckpoint
    {
        public string node;
        public Vector3 position;
        public Vector3 vehiclePosition, posicaoRafa;
        public float daylight, vehicleYaw, rotacaoRafa;
        public int health, etapaOperacao;
        public int vehicle = -1;
        public bool atObjective, operacaoSalva, segundaFrente, chegadaMareBaixa;
        public CostaCampaignExecution.State execution;
        internal bool Valid(string expected) => node == expected;
        internal CostaCheckpoint CopiarParaGravacao() => (CostaCheckpoint)MemberwiseClone();
    }
    // Sink fake com falha injetável. Os testes validam o plano de commit e seu chamador,
    // NÃO provam rollback de disco, concorrência ou atomicidade do ledger real.
    internal sealed class CostaLedger
    {
        internal enum Operation { Reward }
        internal sealed class Entry { }
        internal sealed class Account
        {
            internal CostaCampaign.Progress campaign;
            internal int cash = 4500, serial;
        }
        internal bool FailWrite;
        internal int Writes;
        internal bool SaveCampaign(Account account, string expected, int serial, CostaCampaign.Progress next,
            int reward, CostaCheckpoint snapshot = null)
        {
            if (FailWrite || account.campaign?.node != expected || reward < 0 || serial > 0 && serial <= account.serial)
                return false;
            Writes++;
            account.campaign = next;
            account.cash += reward;
            if (serial > 0) account.serial = serial;
            return true;
        }
    }
}
