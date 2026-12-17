using System;
using System.Diagnostics;
using CostaLivre;
using UnityEngine;
using Move = CostaLivre.CostaParkour.Move;

namespace CostaLivre
{
    internal sealed class HarborCharacter
    {
        internal enum Motion { Jump }
        internal float quadro;
        internal int amostras;
        internal void Animate(Motion m, float progress)
        { quadro = progress; amostras++; }
    }
    internal sealed class Veiculo
    {
        internal bool Wrecked;
        internal readonly Transform Root = new GameObject("Veículo").transform;
    }

    internal readonly record struct Caso(Move Move, float Passo, float Progresso, Vector3 Pes, Vector3 Gancho,
        Vector3 Rumo, Vector3 Camera, CollisionFlags Colisao, float Proporcao, bool Online, bool Solta,
        bool EmVeiculo, bool VeiculoOcupado, bool VeiculoQuebrou);

    internal abstract class Trajeto
    {
        protected Move parkourMove;
        protected float parkourProgress, airbornePeak, verticalSpeed;
        protected int veiculoDoGancho;
        protected Vector3 alvoDoGancho, encaixeDoGancho, parkourDirection, groundVelocity;
        protected readonly Veiculo[] cars = { new() };
        protected readonly Sessao session = new();
        protected readonly Transform playerModel = new GameObject("Modelo").transform;
        protected readonly GameObject followCamera = new("Câmera");
        protected readonly CharacterController player = new GameObject("Jogador").AddComponent<CharacterController>();
        protected readonly HarborCharacter playerBody = new();
        protected bool crouchToggled;
        protected int fins;

        internal abstract bool Avancar(Vector3 pes, float dt, bool soltarGancho);
        internal bool Moveu => player.passos == 1;
        internal bool Soltou => fins == 1 && parkourMove == Move.None && verticalSpeed == 3.2f;

        protected void FinishParkour()
        {
            fins++;
            parkourMove = Move.None;
            veiculoDoGancho = -1;
            verticalSpeed = -2.3f;
        }

        internal bool Passo(in Caso caso)
        {
            parkourMove = caso.Move;
            parkourProgress = caso.Progresso;
            airbornePeak = caso.Pes.y - .75f;
            verticalSpeed = -1.37f;
            veiculoDoGancho = caso.EmVeiculo ? 0 : -1;
            encaixeDoGancho = new Vector3(.4f,.5f,-.72f);
            alvoDoGancho = caso.Gancho;
            cars[0].Root.position = caso.Gancho - encaixeDoGancho;
            cars[0].Root.gameObject.activeInHierarchy = caso.VeiculoOcupado;
            cars[0].Wrecked = caso.VeiculoQuebrou;
            parkourDirection = caso.Rumo;
            groundVelocity = new(1.37f,0f,-1.37f);
            followCamera.transform.forward = caso.Camera;
            playerModel.rotation = default;
            player.transform.position = caso.Pes;
            player.ultimo = default;
            player.passos = playerBody.amostras = fins = 0;
            playerBody.quadro = -1f;
            crouchToggled = false;
            session.UltimoPedido = default;
            session.Online = caso.Online;
            player.contatos = caso.Colisao;
            player.proporcao = caso.Proporcao;
            return Avancar(caso.Pes, caso.Passo, caso.Solta);
        }

        internal object Saida() => new
        {
            parkourMove, parkourProgress, alvoDoGancho, airbornePeak, verticalSpeed, veiculoDoGancho,
            groundVelocity, crouchToggled, fins, session.UltimoPedido, player.ultimo, player.passos,
            player.transform.position, playerModel.rotation, playerBody.quadro, playerBody.amostras
        };
    }
}

internal static class Program
{
    private static void Exigir(bool ok, string causa)
    { if (!ok) throw new Exception(causa); }

    private static Caso[] Cenarios(bool comChoque, int total)
    {
        var casos = new Caso[total];
        var rng = new Random(comChoque ? 623 : 808);
        for (int i = 0; i < total; i++)
        {
            Move move = i % 3 == 0 ? Move.Dash : i % 3 == 1 ? Move.Dive : Move.Grapple;
            Vector3 pes = new(rng.NextSingle() * 30f, rng.NextSingle() * 5f, rng.NextSingle() * 20f);
            Vector3 cabo = comChoque && i % 7 == 0
                ? new Vector3(i % 2 == 0 ? 29.99f : 30.01f, 0f, 0f)
                : comChoque && i % 11 == 0
                    ? new Vector3(0f, 0f, i % 2 == 0 ? 1.4999f : 1.5001f)
                    : new Vector3(rng.NextSingle() * 10f + 2f, rng.NextSingle() * 12f, rng.NextSingle() * 8f);
            float dt = i % 271 == 0 ? 0f : i % 11 == 0 ? 1f / 15f : i % 7 == 0 ? 1f / 144f : 1f / 60f;
            Vector3 rumo = i % 13 == 0 ? Vector3.zero : new(-.726f, .24f, .765f);
            Vector3 camera = i % 29 == 0 ? new(0f,1f,0f) : new(.842f, -.21f, -.61f);
            casos[i] = new(move, dt, (i % 129) / 128f, pes, pes + Vector3.up * CostaGrapple.Altura + cabo,
                rumo, camera, comChoque ? (CollisionFlags)(i % 8) : CollisionFlags.None,
                comChoque ? rng.NextSingle() : 1f, Online: comChoque && i % 2 == 0,
                Solta: comChoque && i % 19 == 0, EmVeiculo: i % 3 != 1 && i % 5 >= 2,
                VeiculoOcupado: !comChoque || i % 37 != 0, VeiculoQuebrou: comChoque && i % 53 == 0);
        }
        return casos;
    }

    private static void Rodar(bool comChoque, bool medir)
    {
        var casos = Cenarios(comChoque, 240000);
        Trajeto antes = new Antes(), depois = new Depois();
        long planosA = 0, planosB = 0, medidasA = 0, medidasB = 0;
        for (int i = 0; i < casos.Length; i++)
        {
            Caso caso = casos[i];
            long p = Vector3.planos, m = Vector3.medidas;
            bool caminhoA = antes.Passo(caso);
            planosA += Vector3.planos - p; medidasA += Vector3.medidas - m;
            p = Vector3.planos; m = Vector3.medidas;
            bool caminhoB = depois.Passo(caso);
            planosB += Vector3.planos - p; medidasB += Vector3.medidas - m;
            Exigir(caminhoA == caminhoB && antes.Saida().Equals(depois.Saida()),
                "Movimento, pose, cancelamento ou contato divergiu no passo " + i);
        }
        Exigir(planosB < planosA && medidasB < medidasA, "Não reaproveitou a projeção horizontal.");
        Console.WriteLine($"{(comChoque ? "Colisões, gancho em veículo e sala" : "Trajeto desimpedido")}: {casos.Length:N0} passos iguais. " +
            $"Projeções {planosA:N0} → {planosB:N0}; magnitudes² {medidasA:N0} → {medidasB:N0}.");
        if (!medir) return;
        (long ticks, long bytes) Rodada(Trajeto trajeto)
        {
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long t = Stopwatch.GetTimestamp();
            foreach (ref readonly var caso in casos.AsSpan()) trajeto.Passo(caso);
            return (Stopwatch.GetTimestamp() - t, GC.GetAllocatedBytesForCurrentThread()-bytes);
        }
        Rodada(antes); Rodada(depois);
        const int n = 14;
        var a = new long[n]; var b = new long[n]; int melhor = 0;
        for (int i = 0; i < n; i++)
        {
            bool ab = i % 2 == 0;
            var um = Rodada(ab ? antes : depois);
            var dois = Rodada(ab ? depois : antes);
            Exigir(um.bytes == 0 && dois.bytes == 0 && antes.Saida().Equals(depois.Saida()), "Benchmark não equivalente.");
            a[i] = ab ? um.ticks : dois.ticks;
            b[i] = ab ? dois.ticks : um.ticks;
            if (b[i] < a[i]) melhor++;
        }
        Array.Sort(a); Array.Sort(b);
        double ms = 500d/Stopwatch.Frequency;
        Console.WriteLine($"AB/BA {n} × {casos.Length:N0}, 0 B; {(a[6]+a[7])*ms:F3} → {(b[6]+b[7])*ms:F3} ms .NET " +
            $"({melhor}/{n} menores), sem PhysX/renderização/FPS.");
    }

    private static void LimitesDoCabo()
    {
        var a = new Antes();
        var b = new Depois();
        foreach (var (raio, pode) in new[] {
            (MathF.BitDecrement(1.5f), false), (1.5f, true), (MathF.BitIncrement(1.5f), true),
            (MathF.BitDecrement(30f), true), (30f, true), (MathF.BitIncrement(30f), false)
        })
        {
            var caso = new Caso(Move.Grapple, 1f/60f, .38f, default, new(raio,CostaGrapple.Altura,0f),
                new(1f,0f,0f), new(0f,0f,1f), CollisionFlags.None, 1f, false, false, false, true, false);
            a.Passo(caso); b.Passo(caso);
            Exigir(a.Saida().Equals(b.Saida()) && b.Moveu == pode && b.Soltou == !pode,
                "Mudou o limite inclusivo do alcance do cabo.");
        }
        Console.WriteLine("Gancho: 1,5 e 30 m inclusivos, cancelando apenas fora da faixa.");
    }

    internal static void Main(string[] args)
    {
        bool medir = Array.IndexOf(args, "--medir") >= 0;
        LimitesDoCabo();
        Rodar(false, medir);
        Rodar(true, medir);
    }
}
