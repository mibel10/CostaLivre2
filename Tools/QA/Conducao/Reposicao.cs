// Prova do sinal ao desencaixar. Usa o CorrigirEncaixe real e injeta os
// resultados de contato no chassi; não chama PhysX nem SyncTransforms.
using UnityEngine;

namespace CostaLivre;

internal sealed class CaixaDoEnsaio : Collider
{
    internal Vector3 center => Vector3.up;
}

internal static partial class Sondas
{
    internal sealed class ReposicaoDaVez
    {
        internal Vector3 Origem, Normal, Direcao;
        internal bool Sobreposicao, SemPiso, SobreposicaoNoFim;
        internal float? DistanciaAteContato;
        internal bool? PermiteGiro;
        internal bool RecusarAjuste;
        internal int CalculosDeSeparacao, SondasDeSeguranca;
    }
    internal static ReposicaoDaVez Reposicao;

    private static readonly Collider Parede = new GameObject("Parede da bancada").AddComponent<Collider>();
    private static readonly Collider Chao = new GameObject("Chão da bancada").AddComponent<Collider>();

    internal static int OverlapBoxNonAlloc(Vector3 centro, Vector3 metade, Collider[] hits, Quaternion rumo,
        int mascara, QueryTriggerInteraction gatilhos)
    {
        var caso = Reposicao;
        caso.SondasDeSeguranca++;
        Vector3 local = centro - caso.Origem - Vector3.up;
        bool colide = (caso.Sobreposicao && Vector3.Dot(local, caso.Normal) < .16f)
            || (caso.SobreposicaoNoFim && Vector3.Dot(local, caso.Direcao) > .005f);
        if (!colide) return 0;
        hits[0] = Parede;
        return 1;
    }

    internal static bool ComputePenetration(Collider corpo, Vector3 pos, Quaternion rumo, Collider outro,
        Vector3 onde, Quaternion rotacao, out Vector3 normal, out float profundidade)
    {
        Reposicao.CalculosDeSeparacao++;
        normal = Reposicao.Normal;
        profundidade = .17f;
        return true;
    }

    internal static int RaycastNonAlloc(Vector3 pos, Vector3 dir, Contato[] hits, float max,
        int mascara, QueryTriggerInteraction gatilhos)
    {
        if (Reposicao.SemPiso) return 0;
        hits[0] = new Contato(Chao, .4f, Vector3.up);
        return 1;
    }

    internal static int BoxCastNonAlloc(Vector3 pos, Vector3 metade, Vector3 dir, Contato[] hits,
        Quaternion rumo, float alcance, int mascara, QueryTriggerInteraction gatilhos) => 0;
    internal static bool CheckBox(Vector3 pos, Vector3 metade, Quaternion rumo, int mascara,
        QueryTriggerInteraction gatilhos) => Reposicao.RecusarAjuste;
    internal static float PercursoComContato(float velocidade, float trecho) =>
        Reposicao.DistanciaAteContato is float contato ?
        new CostaContatoDaRua(velocidade, trecho, contato, -1f, -1f).Livre : trecho;
}

internal partial class CostaVehicle
{
    private readonly Collider[] nearbyColliders = new Collider[16];
    private readonly Contato[] contacts = new Contato[6];
    private float MaximumCurvature => 23f * 1.12f;
    private Vector3 MeiasDimensoes => new(1f, .7f, 2.2f);
    private bool TrajetoLivre(Vector3 de, Vector3 ate, Quaternion inicio, Quaternion fim) =>
        Sondas.Reposicao.PermiteGiro ?? throw new InvalidOperationException("Este ensaio de reposição tem rumo fixo.");
    private bool PercorreuNoDrive { get; set; }
    private float giroAcumulado, guinadaAplicada;
    private bool amostrouPiso;
    private void SpinWheels(float metros) => giroAcumulado += metros;
    private void AnimateChassis(float dt, float turn, float acc, float? lean, bool sample)
    {
        amostrouPiso = sample;
        guinadaAplicada = turn;
    }

    private void TestarPoseAposCurva()
    {
        // A roda deve receber a projeção no rumo aplicado, não no solicitado.
        // A carroceria lê a diferença a partir do rumo do começo do subpasso.
        const float dt = .02f;
        Vector3 origem = new(37f, 0f, -21f);
        foreach (float yaw in new[] { 0f, 90f, -90f, 358f })
        foreach (int sentido in new[] { -1, 1 })
        foreach (float curva in new[] { -8f, 8f })
        for (int tipo = 0; tipo < 5; tipo++)
        {
            StopForBoarding();
            Quaternion rumo = Quaternion.Euler(0, yaw, 0);
            Root.SetPositionAndRotation(origem, rumo);
            Sondas.Reposicao = new Sondas.ReposicaoDaVez {
                Origem = origem, PermiteGiro = tipo != 1, RecusarAjuste = tipo == 3,
                DistanciaAteContato = tipo is 2 or 3 ? .24f : null
            };
            var marcha = new MovimentoDeChassi { Distancia = .42f, Sentido = sentido, Giro = curva, RumoMedio = curva * .5f };
            speed = sentido * 21f;
            pitImpulso = (0f, 4.5f);
            pitDirecao = rumo * Vector3.right;
            giroAcumulado = guinadaAplicada = 0f;
            bool moveu = PercorrerComContatosInjetados(marcha, speed, dt, tipo == 4 ? .7f : 0f);
            string cenario = $"tipo {tipo}, rumo {yaw}, marcha {sentido}, curva {curva}";
            float giro = Mathf.DeltaAngle(yaw, Root.eulerAngles.y);
            Exigir(moveu && (tipo is 1 or 3 ? giro == 0f :
                tipo == 2 ? MathF.Abs(giro) > 0f && MathF.Abs(giro) < 8f : giro == curva),
                "curva aceita, bloqueada ou encurtada: " + cenario);
            Exigir(guinadaAplicada == giro / dt && amostrouPiso, "guinada real: " + cenario);
            Exigir(giroAcumulado == Vector3.Dot(Root.position - origem, Root.forward),
                "projeção final da roda: " + cenario);
        }
        Sondas.Reposicao = null;
    }

    private void TestarSinalDaReposicao()
    {
        Vector3 inicial = new(10f, 0f, -11f);
        var manejo = CategoryHandling(Style.Sedan);
        var balanco = Distribuicao(Style.Sedan);
        var parametros = new ParametrosDeMarcha(21f, 8f, 20f, 1.12f, 1f, 0f, false, false);
        foreach (bool habilitado in new[] { false, true })
        foreach (float yaw in new[] { 0f, 90f, -90f, 180f })
        foreach (int sentido in new[] { -1, 1 })
        for (int tipo = 0; tipo < 7; tipo++)
        {
            StopForBoarding();
            Quaternion rumo = Quaternion.Euler(0f, yaw, 0f);
            Vector3 frente = rumo * Vector3.forward, normal = rumo * Vector3.right;
            Root.SetPositionAndRotation(inicial, rumo);
            body.enabled = habilitado;
            var caso = Sondas.Reposicao = new Sondas.ReposicaoDaVez
            {
                Origem = inicial, Normal = normal, Direcao = frente * sentido,
                Sobreposicao = tipo < 3 || tipo == 6,
                SobreposicaoNoFim = tipo is 1 or 4,
                SemPiso = tipo == 6,
                DistanciaAteContato = tipo is 0 or 3 ? .04f : tipo is 1 or 4 ? .09f : null
            };
            speed = sentido * 1.4f;
            float antes = speed;
            float dt = .02f;
            var marcha = Integrar(manejo, balanco, parametros, PisoDosEixos.Seco,
                ref speed, ref steeringInput, ref slip, dt, 0f, sentido, false, false, 0f);
            PercorreuNoDrive = false;
            giroAcumulado = 0f;
            amostrouPiso = false;
            bool moveu = PercorrerComContatosInjetados(marcha, antes, dt);
            string cenario = $"tipo {tipo}, rumo {yaw}, marcha {sentido}, colisor {habilitado}";
            bool percorreu = tipo is 2 or 5, soltou = tipo < 3;
            Vector3 destino = inicial + (soltou ? normal * (.17f + .035f) : Vector3.zero)
                + (percorreu ? caso.Direcao * marcha.Distancia : Vector3.zero);
            Exigir(Root.position == destino && Root.rotation.Equals(rumo), "posição e rumo preservados: " + cenario);
            Exigir(moveu == (soltou || percorreu), "notifica sincronização ao sair do encaixe: " + cenario);
            Exigir(PercorreuNoDrive == percorreu && amostrouPiso == percorreu &&
                MathF.Abs(giroAcumulado - (percorreu ? sentido * marcha.Distancia : 0f)) < .00001f,
                "o ajuste isolado não gira pneus nem amostra piso novamente: " + cenario);
            int sondasEsperadas = tipo switch { 1 => 5, 2 => 4, 3 => 1, 5 => 2, _ => 3 };
            Exigir(body.enabled == habilitado && caso.CalculosDeSeparacao == (caso.Sobreposicao ? 1 : 0)
                && caso.SondasDeSeguranca == sondasEsperadas,
                "preserva colisor, sondas existentes e uma única correção: " + cenario);
        }
        Sondas.Reposicao = null;
        body.enabled = true;
    }
}
