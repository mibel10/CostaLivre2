// A física implementa o contrato de Unity: SphereCast não retorna a
// cápsula que a esfera já sobrepõe no início. Não é um teste de PhysX.
using Vector3 = Vetor;

record struct Vetor(float x, float y, float z)
{
    internal static Vetor up => new(0, 1, 0);
    internal float sqrMagnitude => Dot(this, this);
    internal Vetor normalized => sqrMagnitude > 0 ? this * (1f / MathF.Sqrt(sqrMagnitude)) : default;
    internal static float Dot(Vetor a, Vetor b) => a.x * b.x + a.y * b.y + a.z * b.z;
    public static Vetor operator -(Vetor a, Vetor b) => new(a.x - b.x, a.y - b.y, a.z - b.z);
    public static Vetor operator +(Vetor a, Vetor b) => new(a.x + b.x, a.y + b.y, a.z + b.z);
    public static Vetor operator *(Vetor a, float b) => new(a.x * b, a.y * b, a.z * b);
}

sealed class GameObject
{
    internal bool activeInHierarchy = true;
    internal void SetActive(bool v) => activeInHierarchy = v;
}
sealed class Transform
{
    internal Vector3 position, forward = new(0, 0, 1);
    internal Transform parent;
    internal readonly GameObject gameObject = new();
    internal Vector3 TransformPoint(Vector3 p) => position + p;
    internal bool IsChildOf(Transform outro) => parent != null && (parent == outro || parent.IsChildOf(outro));
}
class Collider
{
    internal readonly Transform transform = new();
    internal bool enabled = true;
    internal GameObject gameObject => transform.gameObject;
}
sealed class CapsuleCollider : Collider
{
    internal Vector3 center = new(0, .91f, 0);
    internal float raio = .32f;
    internal Bounds bounds => new(transform.position + center, new(raio, .91f, raio));
    internal Vector3 ClosestPoint(Vector3 posicao)
    {
        Vector3 meio = transform.position + center;
        float faixa = .91f - raio;
        Vetor eixo = new(meio.x, Math.Clamp(posicao.y, meio.y - faixa, meio.y + faixa), meio.z);
        Vector3 delta = posicao - eixo;
        return delta.sqrMagnitude <= raio * raio ? posicao : eixo + delta.normalized * raio;
    }
}
readonly record struct Bounds(Vector3 MeiaAltura, Vector3 Extensao)
{
    internal bool Contains(Vector3 posicao) => SqrDistance(posicao) == 0;
    internal float SqrDistance(Vector3 posicao)
    {
        Vector3 d = posicao - MeiaAltura;
        float x = MathF.Max(0, MathF.Abs(d.x) - Extensao.x);
        float y = MathF.Max(0, MathF.Abs(d.y) - Extensao.y);
        float z = MathF.Max(0, MathF.Abs(d.z) - Extensao.z);
        return x * x + y * y + z * z;
    }
}
enum QueryTriggerInteraction { Ignore, Collide }
readonly record struct RaycastHit(Collider collider);
static class Physics
{
    internal const int DefaultRaycastLayers = -5;
    internal static List<CapsuleCollider> alvos;
    internal static bool parede;
    internal static int casts;
    internal static bool Linecast(Vector3 a, Vector3 b, int mask, QueryTriggerInteraction tipo) => parede;
    internal static bool SphereCast(Vector3 origem, float raio, Vector3 direcao, out RaycastHit hit, float alcance,
                                    int mask, QueryTriggerInteraction tipo)
    {
        casts++;
        hit = default;
        if (parede) return false;
        float menor = float.PositiveInfinity;
        foreach (var alvo in alvos)
        {
            if (!alvo.enabled || !alvo.gameObject.activeInHierarchy ||
                (alvo.ClosestPoint(origem) - origem).sqrMagnitude <= raio * raio)
                continue;
            Vector3 delta = alvo.transform.position - new Vector3(origem.x, 0, origem.z);
            float projecao = Vector3.Dot(delta, direcao);
            if (projecao <= 0 || projecao > alcance + alvo.raio + raio ||
                (delta - direcao * projecao).sqrMagnitude >= (alvo.raio + raio) * (alvo.raio + raio) ||
                projecao >= menor)
                continue;
            hit = new RaycastHit(alvo);
            menor = projecao;
        }
        return hit.collider != null;
    }
}
static class Time { internal const float time = 10f; }
static class Mathf
{
    internal static float Min(float a, float b) => MathF.Min(a, b);
    internal static int Max(int a, int b) => Math.Max(a, b);
    internal static int Clamp(int n, int a, int b) => Math.Clamp(n, a, b);
}
sealed class HarborCharacter { internal Transform Root; }
sealed partial class CostaCampaignRunner
{
    sealed class Guard
    {
        internal HarborCharacter Character;
        internal CapsuleCollider Hitbox;
        internal object Agent;
        internal int Health;
        internal bool Boss;
        internal float BuscarAbrigoAte, ReverFlanco;
    }
    sealed class Escolta { internal bool APeNaHistoria; }
    sealed class Capitulo { internal string id; }
    readonly List<Guard> guards = new();
    readonly Capitulo Current = new();
    Escolta escoltaSolo;
    CapsuleCollider caixaDoContato, caixaDaTestemunha, caixaDoPassageiro;
    bool IsReplica, failed;
    bool Active => !failed;
    Action<Vector3> Showcase;
    Action<string> notice;
    int health = 85, kills;
    string nodeId;
    Vector3? DamageSource;
    static string L(string en, string br) => br;
    void Fail(string motivo) => failed = true;
    void CompleteStage() => Etapa++;
    internal int Etapa = 1;
    internal bool Falhou => failed;
    internal CostaCampaignRunner(string capitulo, bool online) { Current.id = nodeId = capitulo; IsReplica = online; }
    internal void Alvo(CapsuleCollider caixa, int tipo)
    {
        if (tipo == 1) caixaDaTestemunha = caixa;
        else if (tipo == 2) caixaDoContato = caixa;
        else guards.Add(new Guard { Character = new() { Root = caixa.transform }, Hitbox = caixa, Health = 70 });
    }
    internal int Vida(int i) => guards[i].Health;
}
sealed partial class HarborArsenal
{
    sealed record Weapon(string Name, int Mask, int Damage, int Pellets, float Range,
                         float Interval, float Spread, float Reload, int Magazine, bool Automatic) { internal string Shot => Name; }
    readonly record struct Resposta { internal float Volume => .5f; }
    sealed class Efeitos { internal void PlayShot(string s, Vector3 p, float v, bool melee) {} }
    readonly Transform mount = new() { parent = new() };
    readonly Efeitos effects = new();
    bool aiming, KnifeEquipped = true;
    float nextShot, knifeSwingUntil;
    Vector3 ShotDirection;
    RaycastHit? AcertoCentral;
    internal Action<RaycastHit, int, bool> applyHit;
    internal int? onlineWeapons;
    void RegistrarRecuo(Resposta r, bool a) {}
}
sealed partial class HarborRun
{
    sealed class Sala { internal bool Online; }
    readonly Sala session = new();
    readonly CostaCampaignRunner campaignRunner;
    readonly HarborArsenal arsenal = new();
    int acertos, baixas;
    void RegisterCombatHit(bool baixa) { acertos++; if (baixa) baixas++; }
    HarborRun(string capitulo, bool online)
    {
        session.Online = online;
        arsenal.onlineWeapons = online ? 1 : null;
        campaignRunner = new(capitulo, online);
        arsenal.applyHit = (hit, dano, _) =>
        {
            if (campaignRunner.TryHit(hit.collider, dano, out bool baixa)) RegisterCombatHit(baixa);
        };
        Ligar();
        Physics.alvos = new();
        Physics.casts = 0;
    }
    void Criar(float x, float z, int tipo = 0, bool ativo = true)
    {
        var alvo = new CapsuleCollider();
        alvo.transform.position = new(x, 0f, z);
        alvo.enabled = ativo;
        Physics.alvos.Add(alvo);
        campaignRunner.Alvo(alvo, tipo);
    }
    bool Golpe()
    {
        bool fez = arsenal.Golpe();
        campaignRunner.Passo();
        return fez;
    }

    static int verificacoes, falhas;
    static void Exigir(bool correto, string motivo)
    {
        verificacoes++;
        if (correto) return;
        falhas++;
        Console.Error.WriteLine(motivo);
    }
    static int Main()
    {
        foreach (string capitulo in new[] { "m1_mare_baixa", "m12_cerco_vice", "cl2_13", "mare_08" })
        {
            var jogo = new HarborRun(capitulo, false);
            jogo.Criar(0f, .57f);
            Exigir(jogo.Golpe() && jogo.acertos == 1 && jogo.campaignRunner.Vida(0) == 30, capitulo + ": golpe colado");
            Exigir(jogo.Golpe() && jogo.baixas == 1 && jogo.campaignRunner.Etapa == 2, capitulo + ": não liberou o objetivo");
            Exigir(Physics.casts == 0, "sobreposição já resolvida não deveria consultar de novo");

            jogo = new HarborRun(capitulo, false);
            jogo.Criar(.16f, -.46f);    // atrás → não pega, não consome o cast
            jogo.Criar(0f, 1.2f);      // alvo fora da sobreposição → cast normal
            Exigir(jogo.Golpe() && jogo.campaignRunner.Vida(0) == 70 && jogo.campaignRunner.Vida(1) == 30 &&
                Physics.casts == 1, capitulo + ": atrás/frente");

            jogo = new HarborRun(capitulo, false);
            jogo.Criar(0f, .57f);
            Physics.parede = true;
            Exigir(jogo.Golpe() && jogo.acertos == 0 && jogo.campaignRunner.Etapa == 1, capitulo + ": parede");
            Physics.parede = false;

            jogo = new HarborRun(capitulo, true);
            jogo.Criar(0f, .57f);
            Exigir(jogo.Golpe() && jogo.acertos == 0 && jogo.campaignRunner.Vida(0) == 70 &&
                Physics.casts == 1, capitulo + ": decisão online local");

            jogo = new HarborRun(capitulo, false);
            jogo.Criar(.05f, .5f, tipo: 1);
            Exigir(jogo.Golpe() && jogo.campaignRunner.Falhou && jogo.baixas == 0, capitulo + ": testemunha");

            jogo = new HarborRun(capitulo, false);
            jogo.Criar(0f, .68f);
            jogo.Criar(0f, .44f);
            Exigir(jogo.Golpe() && jogo.campaignRunner.Vida(0) == 70 && jogo.campaignRunner.Vida(1) == 30,
                capitulo + ": seleção do alvo próximo");

            jogo = new HarborRun(capitulo, false);
            jogo.Criar(0f, .57f);
            Exigir(!jogo.campaignRunner.AtingirGuardaNaOrigem(new(0, 1.22f, 0), new(0, 0, 1), 35, out _) &&
                jogo.campaignRunner.Vida(0) == 70, capitulo + ": o raio não ganhou espessura");
            Exigir(jogo.campaignRunner.AtingirGuardaNaOrigem(new(0, 1.22f, .45f), new(0, 0, 1), 35, out _) &&
                jogo.campaignRunner.Vida(0) == 35, capitulo + ": preserva o tiro dentro da cápsula");

            jogo = new HarborRun(capitulo, false);
            jogo.Criar(0f, .5f, tipo: 2, ativo: false);
            jogo.Criar(0f, .57f);
            Exigir(jogo.Golpe() && !jogo.campaignRunner.Falhou && jogo.campaignRunner.Vida(0) == 30,
                capitulo + ": alvo antigo bloqueou golpe");
        }
        Console.WriteLine($"Combate virtual: {verificacoes} verificações, {falhas} falhas.");
        return falhas == 0 ? 0 : 1;
    }
}
