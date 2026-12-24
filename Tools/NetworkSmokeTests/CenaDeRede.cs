using System;
using System.Collections.Generic;

// Apenas para isolar a lógica do anfitrião do motor Unity. Tempo e poses são
// injetados pelo cenário, não há renderização, física nem jogo controlado aqui.
namespace UnityEngine
{
    internal static class Time { internal static float realtimeSinceStartup; internal static float unscaledTime => realtimeSinceStartup; }
    internal static class Mathf
    {
        internal static float Abs(float v) => MathF.Abs(v);
        internal static float Max(float a, float b) => MathF.Max(a, b);
        internal static float Min(float a, float b) => MathF.Min(a, b);
        internal static float Sqrt(float v) => MathF.Sqrt(v);
        internal static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);
        internal static float Sign(float v) => MathF.Sign(v);
        internal static float Cos(float a) => MathF.Cos(a);
        internal static float Sin(float a) => MathF.Sin(a);
        internal const float PI = MathF.PI;
        internal static float Clamp(float a, float min, float max) => Math.Clamp(a, min, max);
        internal static int Clamp(int a, int min, int max) => Math.Clamp(a, min, max);
        internal static int RoundToInt(float valor) => (int)MathF.Round(valor);
        internal static int CeilToInt(float valor) => (int)MathF.Ceiling(valor);
    }
    internal record struct Vector2(float x, float y)
    {
        internal static Vector2 zero => default;
        internal float sqrMagnitude => x*x + y*y;
        internal float magnitude => MathF.Sqrt(sqrMagnitude);
        internal static float Dot(Vector2 a, Vector2 b) => a.x*b.x + a.y*b.y;
    }
    internal record struct Vector3(float x, float y, float z)
    {
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator *(Vector3 a, float b) => new(a.x * b, a.y * b, a.z * b);
        internal static float Dot(Vector3 a, Vector3 b) => a.x*b.x + a.y*b.y + a.z*b.z;
        internal float sqrMagnitude => Dot(this, this);
        internal float magnitude => MathF.Sqrt(sqrMagnitude);
        internal Vector3 normalized => magnitude > 0 ? this * (1 / magnitude) : zero;
        internal static Vector3 zero => default;
        internal static Vector3 up => new(0, 1, 0);
        internal static Vector3 right => new(1, 0, 0);
        internal static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        internal static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Math.Clamp(t, 0, 1);
        internal static Vector3 ClampMagnitude(Vector3 v, float limite) => v.magnitude > limite ? v.normalized * limite : v;
        internal static Vector3 MoveTowards(Vector3 v, Vector3 destino, float passo) => v + ClampMagnitude(destino - v, passo);
    }
    internal readonly record struct Quaternion(Vector3 eulerAngles)
    {
        internal static Quaternion Euler(float x, float y, float z) => new(new(x, y, z));
        internal static Quaternion LookRotation(Vector3 p) => Euler(0, MathF.Atan2(p.x, p.z) * 180f / MathF.PI, 0);
    }
    internal sealed class Transform
    {
        internal Vector3 position, localPosition;
        internal Quaternion rotation;
        internal Vector3 eulerAngles => rotation.eulerAngles;
        internal void SetPositionAndRotation(Vector3 p, Quaternion r) => (position, rotation) = (p, r);
        internal void SetParent(Transform pai, bool fixo) => throw new NotSupportedException();
    }
    internal sealed class GameObject
    {
        internal GameObject(string nome) => throw new NotSupportedException();
        internal Transform transform => throw new NotSupportedException();
        internal void SetActive(bool ativo) => throw new NotSupportedException();
    }
    internal readonly record struct Color(float r, float g, float b)
    {
        internal static Color Lerp(Color a, Color b, float t) => throw new NotSupportedException();
    }
    internal readonly record struct Bounds(Vector3 center, Vector3 size);
    internal enum PrimitiveType { Cube, Cylinder }
    internal static class Physics { internal static void SyncTransforms() { } }
}

namespace CostaLivre
{
    using UnityEngine;
    internal static class CostaText { internal static string L(string ingles, string portugues) => portugues; }
    internal sealed class HarborBlockout
    {
        internal enum Finish { Standard, Metal }
        internal void Sign(string texto, Vector3 p, float tamanho, Color cor) => throw new NotSupportedException();
        internal void Part(Transform t, PrimitiveType tipo, string nome, Vector3 p, Vector3 tamanho, Color cor, bool solid = false, Finish finish = Finish.Standard) =>
            throw new NotSupportedException();
    }
    internal static class CostaParkour
    {
        internal static bool obstruido;
        internal static bool Fits(Vector3 p) => !obstruido;
    }
    internal sealed class CostaSideJobs
    {
        internal enum JobType { None, Taxi }
        internal sealed class View { internal bool historia; internal JobType job; }
        internal readonly View Current = new();
        internal bool PassageiroAtivo => Current.job == JobType.Taxi;
    }

    internal sealed class CostaVehicle
    {
        internal const int NetworkGarageSize = 28;
        internal readonly Transform Root = new();
        internal Vector3 Home => default;
        internal bool IsBike => false;
        internal int SeatCount = 4;
        internal int ladoBloqueado;
        internal bool TryExit(Vector3 pos, Quaternion rot, int lado, out Vector3 saida)
        {
            saida = pos + Vector3.right * (lado * 2.2f);
            return ladoBloqueado != lado && ladoBloqueado != 2;
        }
        internal bool TryBoard(Vector3 origem, Vector3 pos, Quaternion rot, out int lado, out Vector3 passo)
        {
            lado = origem.x < pos.x ? -1 : 1;
            return TryExit(pos, rot, lado, out passo);
        }
        internal float SignedSpeed => 0;
        internal float RiderLean => 0;
        internal bool NitroActive => false;
        internal float NitroCharge => 1;
        internal Vector2 Damage => default;
        internal object DriveObstacle => null;
        internal float ImpactSpeed => 0;
        internal float ImpactNormalSpeed => 0;
        internal Vector3 ImpactDirection => default;
        internal void Reset() => Root.position = Home;
        internal void Drive(Vector2 input, bool freio, bool nitro, bool infinito, float delta) { } // posição injetada
        internal bool SetAuthoritativePose(Vector3 p, float rumo) => false;
        internal bool OwnsCollider(object objeto) => throw new NotSupportedException();
        internal float SimulatedTravel(Vector3 p, Quaternion rot, Vector3 direcao, float distancia) => throw new NotSupportedException();
        internal bool FollowChaosHeight(float y, bool snap) => throw new NotSupportedException();
        internal void StopForBoarding() { }
    }
    internal sealed partial class CostaSession
    {
        internal const int MaxPlayers = 16;
        private const int identity = 1, MaxPendingPeers = 8;
        private sealed class RosterEntry { internal int id; }
        private sealed class Frame
        {
            public string type { get; set; }
            public int index { get; set; }
            public int option { get; set; }
            public int amount { get; set; }
            public Vector3 direction { get; set; }
            internal Vehicle[] vehicles;
            internal int[] vehicleIds;
            internal RosterEntry[] roster;
            internal Avatar[] players;
        }
        private sealed class Avatar
        {
            internal Vector3 pos;
            internal int id, vehicle = -1, wantedLevel, seatIndex, seat = -1, lift = -1, revision;
            internal string name;
            internal bool playing = true, moving, running, aiming, crouched, standing;
            internal float yaw, jumpPose, rollPose, bikeLean;
            internal bool police, boosting, braking, sliding = false;
            internal int parkourRace, health = 100;
        }
        private sealed class Peer
        {
            internal CostaSideJobs SideJob;
            internal CostaWire Wire;
            internal object Football => null;
            internal string ResumeKey;
            internal float PedidoEventoAte;
            internal bool RondasUrbanas = true;
            internal (int CarroMaisUm, int Banco, int Geracao, float Ate, Vector3 Saida) BancoAoCair;
            internal CostaLedger.Account Account;
            internal bool Ready = true;
            internal Avatar Pose = new();
            internal float InicioContrarrelogio, LastPose, ChaosDriveAt, DoorUntil = 0, HeldUntil = 0;
            internal bool ChaosEntered, ChaosCompeting;
            internal int ChaosCar = -1, ChaosPedals, ChaosGridSlot;
            internal Vector2 ChaosDrive;
            internal Vector3 ChaosPush, LargadaContrarrelogio;
            internal CostaChaosRule ChaosVote;
            internal readonly ChaosScore ChaosScore = new();
        }
        private sealed class Vehicle
        {
            internal CostaSideJobs.View corrida;
            internal int driver, tireMask, glassMask, GeracaoDeUso;
            internal float speed, yaw, lean, frontDamage, rearDamage, nitroCharge, chaosVerticalSpeed, chaosNextHop;
            internal float sujeira, brilhoDiscoFreio, pulsoBackfire, intensidadeFaroisIgnicao = 1f;
            internal bool nitroActive, wrecked, fuelBurning, chaosBraking, chaosRebounded;
            internal Vector3 pos;
        }
        private readonly Vehicle[] hostCars = new Vehicle[17];
        private readonly CostaVehicle[] sceneVehicles = new CostaVehicle[17];
        private readonly float[] doorBusyUntil = new float[17], initialHomes = new float[17];
        private readonly List<Peer> peers = new();
        private CostaSession()
        {
            for (int i = 0; i < hostCars.Length; i++)
            {
                hostCars[i] = new Vehicle();
                sceneVehicles[i] = new CostaVehicle();
            }
        }
        private static bool Finite(float v) => float.IsFinite(v);
        private static void Copy<T>(List<T> src, ref T[] dst) => dst = src.ToArray();
        private static void ResetMotion(Peer p) { }
        private static readonly Vector3 PoliceSpawn = new(70, 0, 20);
        private static Vector3 FindCriminalSpawn() => new(30, 0, 20);
        private static bool ValidPoint(Vector3 p) => CostaQuadrosDaSessao.PontoRepresentavel(p.x, p.y, p.z);
        private static bool Near(Vector3 a, Vector3 b, float r) => Mathf.Abs(a.y-b.y) < 1.5f && (a-b).sqrMagnitude <= r*r;
        private static bool Supported(Vector3 p) => p.y is >= -.1f and <= .1f;
    }
}
