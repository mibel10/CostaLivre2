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
        public float sqrMagnitude
        {
            get { if (Mathf.Contar) ++Mathf.Distancias; return x*x + y*y + z*z; }
        }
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
        internal static int Passos, Distancias;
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

        private static void VerificarEntradas()
        {
            var a = new CostaInteriors();
            var b = new CostaInteriors();
            int casos = 0;
            void Verificar(Vector3 posicao, float agora, float hora)
            {
                a.ObservarAntes(posicao, agora, hora);
                b.ObserveDoor(posicao, agora, hora);
                for (int k = 0; k < a.States.Length; ++k)
                    if (a.States[k].open != b.States[k].open || a.States[k].OpenUntil != b.States[k].OpenUntil)
                        throw new Exception($"Abertura/prazo divergente em {posicao}, prédio {k}, hora {hora}");
                ++casos;
            }
            // Compare os dois lados das fronteiras estritas (incluindo o float vizinho)
            // em todas as plantas, com portas abertas e fechadas em horários distintos.
            static float[] Vizinhos(float v) => new[] { MathF.BitDecrement(v), v, MathF.BitIncrement(v) };
            foreach (var p in CostaInteriorPlan.All)
                if (p.Entrance.z != p.Front || p.Entrance.x != p.Entry.x)
                    throw new Exception("A porta saiu do centro da fachada: revisar pré-filtro.");
            foreach (var p in CostaInteriorPlan.All)
            foreach (float hora in new float[] { 2, 12, p.Opens, p.Closes })
            foreach (bool aberta in new[] { false, true })
            foreach (float raio in new[] { 6f, 2.45f, 2.1f, .1f })
            foreach (int sinal in new[] { -1, 1 })
            foreach (bool lateral in new[] { false, true })
            foreach (float coord in Vizinhos((lateral ? p.Entry.x : p.Front) + sinal*raio))
            {
                foreach (var estado in a.States) estado.open = aberta;
                foreach (var estado in b.States) estado.open = aberta;
                Verificar(lateral ? p.Entrance with { x = coord } : p.Entrance with { z = coord }, casos, hora);
            }
            foreach (var p in CostaInteriorPlan.All)
            foreach (int sinal in new[] { -1, 1 })
            foreach (float y in Vizinhos(p.Entrance.y + sinal*.6f))
                Verificar(p.Entrance with { y = y }, casos, 12);

            // Partida simulada de 16 posições, incluindo quem cruza a entrada no
            // mesmo passo, expiração de OpenUntil e grandes deslocamentos.
            var planos = CostaInteriorPlan.All;
            var posicoes = new Vector3[16];
            for (int i = 0; i < posicoes.Length; i++)
                posicoes[i] = i % 4 == 0 ? planos[i % planos.Length].Entrance : new Vector3(12*i, 0, 37*i);
            int inicioPartida = casos;
            for (int i = 0; i < 1000; i++)
            {
                float agora = inicioPartida + i/60f;
                foreach (var pos in posicoes) Verificar(pos + new Vector3(0,0, i%128-12), agora, i % 24);
                a.Step(agora,1f/60);
                b.Step(agora,1f/60);
            }

            // Mesmo caminho estável, sem contador durante a medição de tempo.
            double Medir(bool antes, int grupos)
            {
                long bytes = GC.GetAllocatedBytesForCurrentThread();
                long inicio = Stopwatch.GetTimestamp();
                for (int i = 0; i < grupos; ++i)
                    foreach (var pos in posicoes)
                        if (antes) a.ObservarAntes(pos, i, 12);
                        else b.ObserveDoor(pos, i, 12);
                double ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
                if (grupos == 10000 && GC.GetAllocatedBytesForCurrentThread() != bytes)
                    throw new Exception("Alocação em ObserveDoor após aquecimento");
                return ms;
            }
            Mathf.Contar = true;
            Mathf.Distancias = 0;
            Medir(true, 1);
            int antes = Mathf.Distancias;
            Mathf.Distancias = 0;
            Medir(false, 1);
#if REGRESSAO_INTERIORES
            if (Mathf.Distancias <= 0 || Mathf.Distancias > antes)
#else
            if (Mathf.Distancias <= 0 || Mathf.Distancias >= antes)
#endif
                throw new Exception("A consulta deve refinar só candidatos próximos");
            Console.WriteLine($"{casos} consultas equivalentes; distâncias 3D por 16 posições: {antes} → {Mathf.Distancias}.");
            Mathf.Contar = false;
            var ta = new double[7];
            var tb = new double[7];
            Medir(true, 1000); Medir(false, 1000);
            for (int i = 0; i < ta.Length; ++i)
            {
                if (i % 2 == 0) { ta[i] = Medir(true, 10000); tb[i] = Medir(false, 10000); }
                else { tb[i] = Medir(false, 10000); ta[i] = Medir(true, 10000); }
            }
            Array.Sort(ta); Array.Sort(tb);
            Console.WriteLine($"ObserveDoor .NET com dublês: mediana de 7 × 160000: {ta[3]:F2} → {tb[3]:F2} ms, 0 B em ambos.");
        }

        public static void Main()
        {
            VerificarEntradas();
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
                if (k % 67 == 0 && p.Vertical)
                {
                    // Corrigir deslocamento externo da cabine mesmo em repouso.
                    anterior.buildings[i].Cab.position = atual.buildings[i].Cab.position = p.Cabin(-1);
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
#if REGRESSAO_INTERIORES
            if (passosB > passosA) throw new Exception("O custo de movimentação dos interiores aumentou.");
#else
            if (passosB >= passosA) throw new Exception("Nenhum trabalho poupado.");
#endif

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
#if REGRESSAO_INTERIORES
            if (Mathf.Passos != 0)
#else
            if (Mathf.Passos != 0 || Mathf.Passos >= repousoAntes)
#endif
                throw new Exception("Portas estáveis ainda são percorridas");
            Console.WriteLine($"MoveTowards por quadro em repouso: {repousoAntes} → {Mathf.Passos}.");
            atual.Present(1f/60, false, null, default);
            if (Mathf.Passos != 0) throw new Exception("Cabines estáveis ainda interpolam");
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
