// Usa Vector3 do Player e contatos injetados, não simula PhysX.
// A propriedade collider conta as resoluções por ID do mesmo RaycastHit.
using CostaLivre;
using UnityEngine;

namespace UnityEngine
{
    internal enum QueryTriggerInteraction { Ignore }
    internal class Collider
    {
        internal object corpo;
        internal object attachedRigidbody { get { Physics.corpos++; return corpo; } }
    }
    internal sealed class CharacterController : Collider { }
    internal readonly record struct RaycastHit(Collider alvo, Vector3 normal, float distance, Vector3 point = default)
    {
        internal Collider collider { get { Physics.resolucoes++; return alvo; } }
    }

    internal static class Physics
    {
        internal const int DefaultRaycastLayers = -5;
        internal static int resolucoes, consultas, corpos;
        internal static readonly Queue<RaycastHit> raios = new();
        internal static RaycastHit[] pisos;
        internal static readonly Queue<bool> capsulasBloqueadas = new();

        private static void Contar(int camadas, QueryTriggerInteraction gatilhos)
        {
            if (camadas != DefaultRaycastLayers || gatilhos != QueryTriggerInteraction.Ignore)
                throw new Exception("Camadas ou gatilhos da travessia");
            consultas++;
        }

        internal static bool Raycast(Vector3 a, Vector3 d, out RaycastHit hit, float limite, int l, QueryTriggerInteraction t)
        {
            Contar(l, t);
            hit = raios.Dequeue();
            return hit.alvo != null && hit.distance <= limite;
        }

        internal static int RaycastNonAlloc(Vector3 a, Vector3 d, RaycastHit[] hits, float limite, int l, QueryTriggerInteraction t)
        {
            Contar(l, t);
            pisos.CopyTo(hits, 0);
            return pisos.Length;
        }

        internal static bool CheckCapsule(Vector3 a, Vector3 b, float r, int l, QueryTriggerInteraction t)
        {
            Contar(l, t);
            return capsulasBloqueadas.TryDequeue(out bool bloqueada) && bloqueada;
        }

        internal static bool CapsuleCast(Vector3 a, Vector3 b, float r, Vector3 d, out RaycastHit hit, float limite, int l, QueryTriggerInteraction t)
        {
            Contar(l, t);
            hit = default;
            return false;
        }
    }
}

internal static class ProvaParkour
{
    internal static void Conferir()
    {
        var estatico = new Collider();
        var movel = new Collider { corpo = new object() };
        var proprio = new CharacterController();
        var outro = new CharacterController();
        var apoios = new[] {
            new RaycastHit(estatico, Vector3.up, .26f), new(estatico, Vector3.up, .12f),
            new(movel, Vector3.up, .12f), new(proprio, Vector3.up, .02f),
            new(outro, Vector3.up, .09f), new(estatico, Vector3.right, .08f)
        };
        int casos = 0;
        foreach (var a in apoios)
        foreach (var b in apoios)
        foreach (var c in apoios)
        {
            Physics.pisos = new[] { a, b, c };
            var primeiro = Physics.pisos.Where(h => h.alvo != proprio).OrderBy(h => h.distance).FirstOrDefault();
            bool esperado = primeiro.alvo == estatico && primeiro.normal.y >= .82f;
            if (CostaParkour.ApoioNaBorda(default, proprio) != esperado) throw new Exception("apoio mais próximo / empate");
            casos++;
        }
        Physics.pisos = Enumerable.Repeat(apoios[0], 8).ToArray();
        if (CostaParkour.ApoioNaBorda(default, proprio)) throw new Exception("buffer cheio sem garantia de apoio");

        foreach (var colisor in new[] { estatico, movel, outro })
        {
            Physics.raios.Enqueue(new(estatico, Vector3.right, .45f));
            Physics.raios.Enqueue(new(colisor, Vector3.left, .35f));
            bool direito = colisor == estatico;
            if (!CostaParkour.TryWall(default, Vector3.forward, out var normal, out var rumo, out float distancia) ||
                normal != (direito ? Vector3.left : Vector3.right) || rumo != Vector3.forward ||
                distancia != (direito ? .35f : .45f)) throw new Exception("parede/rumo/distância");

            Physics.raios.Enqueue(new(estatico, Vector3.back, .42f, Vector3.forward * .42f));
            Vector3 topo = new(0f, .72f, .98f);
            Physics.raios.Enqueue(new(colisor, Vector3.up, .33f, topo));
            bool subiu = CostaParkour.TryLedge(default, Vector3.forward, true, out var borda);
            if (subiu != (colisor == estatico) || (subiu && borda.End != topo + Vector3.up * .055f))
                throw new Exception("topo/chegada");
        }
        Console.WriteLine($"Parkour: {casos} combinações de apoios + saturação, laterais e bordas; " +
            $"{Physics.consultas} consultas simuladas, {Physics.resolucoes} leituras de collider e {Physics.corpos} de corpo.");
        if (Physics.raios.Count != 0 || Physics.consultas != casos + 16) throw new Exception("consultas inesperadas");
        // O código anterior fazia 1.131 resoluções e 157 leituras de corpo neste mesmo conjunto.
        if (Physics.resolucoes > 434 || Physics.corpos > 73) throw new Exception("resolução redundante do contato");
        foreach (var alvo in new Collider[] { estatico, movel, outro })
        {
            Physics.raios.Enqueue(new(alvo, Vector3.back, .45f));
            if (CostaParkour.TryWallClimb(default, Vector3.forward, out var parede) != (alvo == estatico) ||
                (alvo == estatico && parede != Vector3.back))
                throw new Exception("escalada frontal não deve apoiar em personagem ou corpo móvel");
        }
        ConferirBancos(estatico);
    }

    private static void ConferirBancos(Collider obstaculo)
    {
        var face = new RaycastHit(obstaculo, Vector3.back, .46f, Vector3.forward * .46f);
        var perto = new Vector3(0f, .50f, .80f);
        var longe = new Vector3(0f, .50f, 1.02f);
        Physics.raios.Enqueue(face);
        Physics.raios.Enqueue(new(obstaculo, Vector3.up, .55f, longe));
        Physics.raios.Enqueue(new(obstaculo, Vector3.up, .55f, perto));
        Physics.capsulasBloqueadas.Enqueue(true);
        if (!CostaParkour.TryLedge(default, Vector3.forward, true, out var borda, bancoEstreito: true) ||
            borda.End != perto + Vector3.up * .055f)
            throw new Exception("o topo mais próximo livre precisa substituir o fundo bloqueado");

        var baixo = new Vector3(0f, .28f, .80f);
        var outraPeca = new Collider();
        foreach (bool mesmaPeca in new[] { true, false })
        {
            Physics.raios.Enqueue(default); // Sonda canônica passa por cima.
            Physics.raios.Enqueue(face);
            Physics.raios.Enqueue(default); // Sonda funda passa do banco.
            Physics.raios.Enqueue(new(mesmaPeca ? obstaculo : outraPeca, Vector3.up, .77f, baixo));
            if (CostaParkour.TryLedge(default, Vector3.forward, true, out borda, bancoEstreito: true) != mesmaPeca ||
                (mesmaPeca && borda.End != baixo + Vector3.up * .055f))
                throw new Exception("o banco baixo só pode usar o próprio topo");
        }

        Physics.raios.Enqueue(default);
        if (CostaParkour.TryLedge(default, Vector3.forward, true, out _) || Physics.raios.Count != 0 ||
            Physics.capsulasBloqueadas.Count != 0)
            throw new Exception("o modo canônico não deve fazer sondas extras");
        Console.WriteLine("Parkour Dia 27: topo próximo livre, banco baixo, peça alheia e modo canônico aprovados.");

    }
}
