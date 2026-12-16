// Dublês só da bancada .NET: registram comandos de movimento, áudio e física.
// Não simulam cena, rotações nativas, iluminação, colisões ou renderização Unity.
using UnityEngine;
using System.Diagnostics;

namespace UnityEngine
{
    internal record struct Vector3(float x, float y, float z)
    {
        public static Vector3 up => new(0, 1, 0);
        public static Vector3 back => new(0, 0, -1);
        public float sqrMagnitude => x*x + y*y + z*z;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
        public static Vector3 operator *(Vector3 a, float k) => new(a.x*k, a.y*k, a.z*k);
    }
    internal record struct Color(float r, float g, float b);
    internal static class Quaternion { public static float Euler(float x, float y, float z) => y; }
    internal sealed record Transform
    {
        internal Vector3 position, localScale;
        internal float rotation;
    }
    internal sealed class TextMesh { internal string text; }
    internal static class Physics
    {
        internal static int Sincronizacoes;
        internal static void SyncTransforms() => Sincronizacoes++;
    }
    internal static class Mathf
    {
        internal static bool Contar;
        internal static int Passos;
        internal static float Abs(float v) => MathF.Abs(v);
        internal static float Lerp(float a, float b, float t) => a + (b-a)*Math.Clamp(t,0,1);
        internal static float SmoothStep(float a, float b, float t) => Lerp(a,b,t*t*(3-2*t));
        internal static bool Approximately(float a, float b) => Abs(a-b) < MathF.Max(1e-6f*MathF.Max(Abs(a), Abs(b)), 8*float.Epsilon);
        internal static float MoveTowards(float v, float alvo, float delta)
        {
            if (Contar) Passos++;
            return Abs(v-alvo) <= delta ? alvo : v + (alvo >= v ? delta : -delta);
        }
    }
}

namespace CostaLivre
{
    internal sealed class CostaEffects
    {
        internal enum Cue { LiftChime }
        internal readonly List<(Vector3, int, float)> Eventos = new();
        internal void PortaDeInterior(Vector3 p, bool abrir, bool giro) => Eventos.Add((p, abrir ? 1 : -1, giro ? 1 : 0));
        internal void PlayAt(Cue som, Vector3 p, float v) => Eventos.Add((p, 2, v));
    }

    internal sealed partial class CostaInteriors
    {
        private sealed class RoomSet { internal TextMesh FloorNumber = new(); }
        private readonly Building[] buildings = new Building[CostaInteriorPlan.All.Length];

        private CostaInteriors()
        {
            States = new State[buildings.Length];
            for (int i = 0; i < buildings.Length; ++i)
            {
                var p = CostaInteriorPlan.All[i];
                States[i] = new State { height = p.Y(0), computers = 0, OpenUntil = 0, DepartAt = 0 };
                var b = buildings[i] = new Building
                {
                    Plan = p, Doors = new Transform[] { new(), new() },
                    Rooms = new RoomSet[p.Levels], RoomDoors = new Transform[p.Levels],
                    RoomDoorVisual = new float[p.Levels],
                };
                for (int f = 0; f < p.Levels; f++)
                {
                    b.Rooms[f] = new();
                    if (p.HasPartition(f)) b.RoomDoors[f] = new();
                }
                if (!p.Vertical) continue;
                b.Cab = new() { position = p.Cabin(p.Y(0)) };
                b.CabVisual = p.Y(0);
                b.RoofIndicator = new();
                b.Gates = new Transform[p.Levels + 1];
                b.GateVisual = new float[p.Levels + 1];
                for (int f = 0; f <= p.Levels; f++) b.Gates[f] = new();
            }
        }

        private static bool Iguais(Building a, Building b)
        {
            if (a.DoorVisual != b.DoorVisual || a.CabVisual != b.CabVisual || a.Cab != b.Cab ||
                a.IndicatorFloor != b.IndicatorFloor || a.DisplayFloor != b.DisplayFloor ||
                a.RoofIndicator?.text != b.RoofIndicator?.text || !a.Doors.SequenceEqual(b.Doors) ||
                !a.RoomDoors.SequenceEqual(b.RoomDoors) || !a.RoomDoorVisual.SequenceEqual(b.RoomDoorVisual))
                return false;
            for (int i = 0; i < a.Rooms.Length; i++)
                if (a.Rooms[i].FloorNumber.text != b.Rooms[i].FloorNumber.text) return false;
            return !a.Plan.Vertical || a.Gates.SequenceEqual(b.Gates) && a.GateVisual.SequenceEqual(b.GateVisual);
        }

        public static void Main()
        {
            var anterior = new CostaInteriors();
            var atual = new CostaInteriors();
            var estados = atual.States;
            var somA = new CostaEffects();
            var somB = new CostaEffects();
            var rnd = new Random(117);
            var tempos = new[] { 0f, .1f, 1f/30, 1f/60, 1f/120, .00001f };
            const int quadros = 12000;
            int passosA = 0, passosB = 0;
            Mathf.Contar = true;
            for (int k = 0; k < quadros; ++k)
            {
                // Inversões rápidas, paradas entre andares, cobertura, estações sem
                // divisórias, mudança de mundo e remontagem de indicador em repouso.
                int i = rnd.Next(estados.Length);
                var p = CostaInteriorPlan.All[i];
                var s = estados[i];
                if (k % 5 == 0) s.roomDoors ^= 1 << rnd.Next(p.Levels);
                if (k % 7 == 0) s.open = !s.open;
                if (k % 13 == 0)
                {
                    s.target = rnd.Next(p.Levels + 1);
                    s.moving = !s.moving;
                }
                if (k % 3 == 0)
                    s.height = p.Y(s.target) + (k % 9 == 0 ? 0f : k % 2 == 0 ? .039f : .041f);
                if (k % 113 == 0 && p.Vertical)
                {
                    anterior.buildings[i].IndicatorFloor = atual.buildings[i].IndicatorFloor = -2;
                    anterior.buildings[i].Rooms[0].FloorNumber = new();
                    atual.buildings[i].Rooms[0].FloorNumber = new();
                }
                if (k % 389 == 0)
                {
                    estados = estados.Select(v => new State { open = v.open, roomDoors = v.roomDoors,
                        target = v.target, moving = v.moving, height = v.height }).ToArray();
                }
                anterior.Read(estados);
                atual.Read(estados);
                Vector3 ouvinte = k % 2 == 0 ? p.Entrance : p.Cabin(s.height);
                bool exato = k % 600 < 210;
                float dt = tempos[rnd.Next(tempos.Length)];
                Physics.Sincronizacoes = Mathf.Passos = 0;
                anterior.Antes(dt, exato, somA, ouvinte);
                passosA += Mathf.Passos;
                int sync = Physics.Sincronizacoes;
                Physics.Sincronizacoes = Mathf.Passos = 0;
                atual.Present(dt, exato, somB, ouvinte);
                passosB += Mathf.Passos;
                if (Physics.Sincronizacoes != sync || !somA.Eventos.SequenceEqual(somB.Eventos))
                    throw new Exception($"Efeito divergente no quadro {k}");
                somA.Eventos.Clear();
                somB.Eventos.Clear();
                for (int j = 0; j < estados.Length; j++)
                    if (!Iguais(anterior.buildings[j], atual.buildings[j]))
                        throw new Exception($"Pose divergente no quadro {k}, prédio {j}");
            }
            Console.WriteLine($"{quadros} quadros × {estados.Length} prédios equivalentes; MoveTowards: {passosA} → {passosB}.");
            if (passosB >= passosA) throw new Exception("Nenhum trabalho poupado.");

            // Repouso: mesmo processo, alternância A/B, sem contar os passos no tempo.
            Mathf.Contar = false;
            const int n = 100000;
            double Medir(bool antes, int quadros)
            {
                long bytes = GC.GetAllocatedBytesForCurrentThread();
                long inicio = Stopwatch.GetTimestamp();
                if (antes)
                    for (int i = 0; i < quadros; i++) anterior.Antes(1f/60, true, null, default);
                else
                    for (int i = 0; i < quadros; i++) atual.Present(1f/60, true, null, default);
                double ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
                if (quadros == n && GC.GetAllocatedBytesForCurrentThread() != bytes)
                    throw new Exception("Alocação em repouso após aquecimento");
                return ms;
            }
            anterior = new CostaInteriors();
            atual = new CostaInteriors();
            Medir(true, 10000); Medir(false, 10000);
            Mathf.Contar = true;
            Mathf.Passos = 0;
            anterior.Antes(1f/60, true, null, default);
            int repousoAntes = Mathf.Passos;
            Mathf.Passos = 0;
            atual.Present(1f/60, true, null, default);
            if (Mathf.Passos != atual.States.Length || Mathf.Passos >= repousoAntes)
                throw new Exception("Portas estáveis ainda são percorridas");
            Console.WriteLine($"MoveTowards por quadro em repouso: {repousoAntes} → {Mathf.Passos}.");
            Mathf.Contar = false;
            var a = new double[7];
            var b = new double[7];
            for (int k = 0; k < a.Length; k++)
            {
                if (k % 2 == 0) { a[k] = Medir(true, n); b[k] = Medir(false, n); }
                else { b[k] = Medir(false, n); a[k] = Medir(true, n); }
            }
            Array.Sort(a); Array.Sort(b);
            Console.WriteLine($"Repouso .NET com dublês: mediana de 7 × {n}: {a[3]:F2} → {b[3]:F2} ms, 0 B alocados em ambos.");
        }
    }
}
