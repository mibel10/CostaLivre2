// Sondas de contato injetadas. Não substituem validação de cena, PhysX ou renderização.
using UnityEngine;

namespace UnityEngine
{
    public partial struct Quaternion
    {
        public Vector3 eulerAngles => EulerAngles;
        public static Quaternion Inverse(Quaternion q) => Euler(0, -q.EulerAngles.y, 0);
    }
}

namespace CostaLivre
{
    internal readonly record struct Comando(float x, float y)
    {
        public static Comando zero => default;
        public static Comando one => new(1f, 1f);
    }
    internal readonly record struct Contato(Collider collider, float distance, Vector3 normal = default, Vector3 point = default)
    {
        internal Transform transform => collider.transform;
    }

    internal static class Calculo
    {
        public static float Abs(float x) => MathF.Abs(x);
        // Mathf.Sign na Unity retorna +1 em zero.
        public static float Sign(float x) => x >= 0f ? 1f : -1f;
        public static float Min(float x, float y) => MathF.Min(x, y);
        public static float Max(float x, float y) => MathF.Max(x, y);
        public static bool Approximately(float a, float b) => MathF.Abs(a - b) < .000001f;
        public static float Clamp(float x, float lo, float hi) => Math.Clamp(x, lo, hi);
        public static float Clamp01(float x) => Mathf.Clamp01(x);
        public static float DeltaAngle(float a, float b) => Mathf.DeltaAngle(a, b);
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static float MoveTowards(float a, float b, float d) => Mathf.MoveTowards(a, b, d);
    }

    internal static partial class Sondas
    {
        internal const int DefaultRaycastLayers = 1;
        internal static Vector3 LadoLivre;
        internal static bool LivreEmTodasAsDirecoes;
        internal static Func<Vector3, bool> Apoio, Ocupado;
        internal static Contato[] Obstaculos = Array.Empty<Contato>();
        internal static int BuscasCurtas;
        internal static bool Raycast(Vector3 p, Vector3 d, out Contato piso, float max, int m, QueryTriggerInteraction t)
        {
            Vector3 ponto = new(p.x, 0f, p.z);
            piso = new Contato(null, .5f, Vector3.up, ponto);
            return Apoio?.Invoke(ponto) != false;
        }
        internal static bool CapsuleCast(Vector3 a, Vector3 b, float r, Vector3 dir, float max,
            int m, QueryTriggerInteraction t) => CapsuleCast(a, b, r, dir, out _, max, m, t);
        internal static bool CapsuleCast(Vector3 a, Vector3 b, float r, Vector3 dir, out Contato hit, float max,
            int m, QueryTriggerInteraction t)
        {
            hit = new Contato(null, .04f);
            return !LivreEmTodasAsDirecoes && Vector3.Dot(dir, LadoLivre) < .99f;
        }
        internal static bool CheckCapsule(Vector3 a, Vector3 b, float r, int m, QueryTriggerInteraction t) =>
            Ocupado?.Invoke(a - Vector3.up * .41f) == true;
        internal static int SphereCastNonAlloc(Vector3 p, float r, Vector3 d, Contato[] hits, float max, int m,
            QueryTriggerInteraction t)
        {
            if (hits.Length == 12) BuscasCurtas++;
            int n = Math.Min(hits.Length, Obstaculos.Length);
            Array.Copy(Obstaculos, hits, n);
            return n;
        }
        internal static bool SphereCast(Vector3 p, float r, Vector3 d, out Contato contato, float max, int m,
            QueryTriggerInteraction t)
        {
            contato = Obstaculos.MinBy(c => c.distance);
            return contato.distance < max;
        }
    }

    internal partial class CostaVehicle
    {
        private sealed class Raiz : Transform
        {
            public void GetPositionAndRotation(out Vector3 p, out Quaternion r) { p = position; r = rotation; }
            public Vector3 right => rotation * Vector3.right;
            public new Vector3 forward => rotation * Vector3.forward;
        }
        private readonly Raiz Root = new();
        private readonly Collider player = new(), carro = new();
        private readonly CaixaDoEnsaio body = new();
        private float ExitOffset => IsBike ? .91f : 1.64f;
        private float BodyLength => IsBike ? 2.33f : 4.44f;
        private readonly Contato[] cameraHits = new Contato[12];
        private Contato[] contatosDaCameraViaria;
        private readonly Vector3 olhoLocal = new(-.4f, 1.3f, .25f);
        private (Vector3 position, Quaternion rotation) olhoDaSaida;
        private Vector3 direitaDaSaida, ImpactPoint, ImpactDirection, ImpactNormal, pitDirecao;
        private (float Giro, float Lateral) pitImpulso;
        private (Quaternion RumoDaPorta, int LadoDaPorta) vehicleMotion;
        private object DriveObstacle;
        private CostaRampas.Voo vooDaRampa;
        // A bancada cobre frota comum; veículos de serviço têm testes próprios.
        private Turbina turbina;
        private Style style;
        private static bool Servico21(Style _) => false;
        private Vector3 GetSeatLocalOffset(int _) => Vector3.zero;
        private float speed, slip, steeringInput, chassisPitch, chassisRoll, wheelVisualAngle, ImpactSpeed, ImpactNormalSpeed;
        private float grau, GrauVisual, pitRestante, pitDuracao, NitroCharge;
        private bool Drifting, RiscandoAoFrear, NitroActive, IsBike, Wrecked;
        private float Speed => MathF.Abs(speed);
        private void PoseSteering() {}
        private float frontDamage, rearDamage, FuelBurnTimer;
        private bool FuelBurning;
        private int ignicoes, ArmorLevel;
        private void EnsureFuelFlame(bool ativar) { if (ativar) ignicoes++; }
        private sealed class Trafego { internal CostaVehicle[] VehiclesForAudio; }
        private Trafego traffic;
        private CostaVehicle car;
        private CostaVehicle RebocadoGuinchoRealSolo;
        private bool VeiculoOcupadoPelaDupla(CostaVehicle _) => false;
        private CostaVehicle[] cars, soloFleet;
        private bool RetiradoDoFluxo;
        private (bool Online, bool Hosting) session;
        private int impactos, varreduras, chamadas;
        private bool Drive(Comando entrada, bool freio, bool acrobacias = false)
        {
            chamadas++;
            return acrobacias && SimularAcrobacias(0, .02f);
        }

        private float piso, teto = 10f;
        private void RegisterDamage(bool impacto, float dano) => impactos++;
        private bool OwnsCollider(Collider c) => c == carro;
        private (Vector3, Quaternion) OlhoDaCabine() => (Root.position + Root.rotation * olhoLocal, Root.rotation);
        private float SimulatedTravel(Vector3 p, Quaternion q, Vector3 d, float max)
        {
            if (Sondas.Reposicao is { } reposicao) return reposicao.SemPiso ? 0f : max;
            if (corredorDoEnsaio is { } corredor)
            {
                sondasDeEncaixe++;
                ultimaDirecaoDeEncaixe = d;
                return Vector3.Dot(d, corredor.Saida) >= .98f ? max : 0f;
            }
            varreduras++;
            return Math.Clamp(d.y > 0 ? teto - p.y : p.y - piso, 0f, max);
        }

        private int casos, erros;
        private void Exigir(bool ok, string caso)
        {
            casos++;
            if (!ok) { erros++; Console.Error.WriteLine("Falha: " + caso); }
        }
        private void Testar()
        {
            grau = GrauVisual = 15f;
            tombo = 180f;
            sentidoDoTombo = 1f;
            capotadoHa = 2f;
            vooDaRampa.Velocidade = 7f;
            ImpactPoint = Vector3.one;
            RestaurarNaVaga(Vector3.zero);
            Exigir(grau == 0f && GrauVisual == 0f && tombo == 0f && sentidoDoTombo == 0f && capotadoHa == 0f
                && vooDaRampa.Velocidade == 0f && ImpactPoint == Vector3.zero, "reinício durante manobra");
            StopForBoarding();
            for (int i = 0; i < 100; i++) SimularAcrobacias(0, .02f);
            Exigir(varreduras == 0, "sem consulta vertical no plano");
            foreach (float dt in new[] { .02f, 1f/60f, 1f/120f })
            {
                teto = 2.03f;
                Root.position = Vector3.up * 2f;
                vooDaRampa.Velocidade = 11f;
                SimularAcrobacias(0, dt);
                Exigir(Root.position.y == teto && vooDaRampa.Velocidade == 0f, $"teto {dt}");
                impactos = 0;
                piso = 1.5f;
                Root.position = Vector3.up * 1.53f;
                vooDaRampa.Velocidade = -9f;
                for (int i = 0; i < 320; i++) SimularAcrobacias(0, dt);
                Exigir(Root.position.y == piso && impactos == 1, $"laje com impacto único {dt}");
                piso = 0f;
                for (int i = 0; i < 100; i++) SimularAcrobacias(0, dt);
                Exigir(Root.position.y == 0f && impactos == 2, $"queda após deixar laje {dt}");
            }

            // O indicador de deriva não tem sinal; a dinâmica do capotamento
            // precisa do lado real, inclusive ao pousar numa laje acima da rua.
            foreach (float dt in new[] { .02f, 1f/60f, 1f/120f })
            foreach (float laje in new[] { 0f, 1.5f })
            foreach (float angulo in new[] { -10f, 10f, -7f, 7f, 0f })
            foreach (bool moto in new[] { false, true })
            {
                StopForBoarding();
                IsBike = moto;
                piso = laje;
                Root.position = Vector3.up * (piso + .03f);
                vooDaRampa.Velocidade = -9f;
                slip = angulo;
                SimularAcrobacias(0f, dt);
                float esperado = moto || MathF.Abs(angulo) <= 7f ? 0f : MathF.Sign(angulo);
                Exigir(sentidoDoTombo == esperado && Slip == MathF.Abs(angulo) &&
                    (tombo > 0f) == (esperado != 0f), $"lado do pouso: deriva {angulo}, moto {moto}, piso {laje}, dt {dt}");
            }
            StopForBoarding();
            IsBike = false;
            piso = 0f;

            // O carro passa pela ponta da rampa, perde o condutor e para
            // horizontalmente. O host não deve ganhar uma segunda simulação.
            cars = soloFleet = new[] { this };
            teto = 8f;
            Root.position = new Vector3(-22, 0, 192.75f);
            SimularAcrobacias(0, .02f);
            Root.position += Vector3.forward * .2f;
            SimularAcrobacias(0, .02f);
            Root.position += Vector3.forward * .2f;
            speed = 10f;
            float altura = Root.position.y;
            CoastIdleVehicles();
            Exigir(Root.position.y > altura, "decolagem depois de perder o condutor");
            speed = 0f;
            session.Hosting = true;
            altura = Root.position.y;
            CoastIdleVehicles();
            Exigir(Root.position.y == altura, "host sem dupla simulação");
            session.Hosting = false;
            for (int i = 0; i < 100; i++) CoastIdleVehicles();
            Exigir(Root.position.y == 0f, "pouso sem condutor nem velocidade horizontal");
            chamadas = 0;
            for (int i = 0; i < 100; i++) CoastIdleVehicles();
            Exigir(chamadas == 0, "não simula carro já estacionado");

            // Um carro vazio pode parar de avançar antes de terminar o giro.
            // Simular somente até a janela de recuperação acabar, e só no solo.
            foreach (bool tomado in new[] { false, true })
            foreach (float sentido in new[] { -1f, 1f })
            {
                StopForBoarding();
                RetiradoDoFluxo = tomado;
                cars = soloFleet = tomado ? Array.Empty<CostaVehicle>() : new[] { this };
                traffic = tomado ? new Trafego { VehiclesForAudio = new[] { this } } : null;
                Root.position = Vector3.up * .03f;
                vooDaRampa.Velocidade = -9f;
                slip = sentido * 10f;
                speed = 0f;
                FuelBurning = false;
                FuelBurnTimer = 0f;
                ignicoes = chamadas = 0;
                SimularAcrobacias(0, .02f);
                string cenario = $"tomado {tomado}, lado {sentido}";
                Exigir(!PousoPendente && tombo > 0f && tombo < 180f, "início do giro: " + cenario);
                session = (false, true);
                CoastIdleVehicles();
                session = (true, false);
                CoastIdleVehicles();
                Exigir(chamadas == 0, "rede sem simulação ociosa do giro: " + cenario);
                session = default;
                for (int i = 0; i < 48; i++) CoastIdleVehicles();
                Exigir(tombo == 180f && capotadoHa > 0f && !FuelBurning, "termina o giro sem acelerar o prazo: " + cenario);
                for (int i = 0; i < 160; i++) CoastIdleVehicles();
                Exigir(capotadoHa >= 3f && capotadoHa < 3.021f && FuelBurning && ignicoes == 1,
                    "avalia o impacto uma vez ao esgotar o prazo: " + cenario);
                chamadas = 0;
                for (int i = 0; i < 120; i++) CoastIdleVehicles();
                Exigir(chamadas == 0 && ignicoes == 1, "volta ao repouso depois do giro: " + cenario);
            }
            StopForBoarding();
            FuelBurning = false;
            RetiradoDoFluxo = false;
            traffic = null;
            cars = soloFleet = new[] { this };
            ComecarCapotamento(-1f);
            for (int i = 0; i < 65; i++) SimularAcrobacias(0, .02f);
            SimularAcrobacias(1f, .02f);
            chamadas = 0;
            for (int i = 0; i < 200; i++) CoastIdleVehicles();
            Exigir(tombo == 0f && chamadas == 0 && !FuelBurning, "giro recuperado não reinicia sem piloto");

            var centro = new Vector3(10, 0, 20);
            Root.position = new Vector3(3, 0, -6);
            foreach (float angulo in new[] { -90f, 90f, 180f })
            {
                Quaternion rumo = Quaternion.Euler(0, angulo, 0);
                vehicleMotion = (rumo, -1);
                Sair(centro);
                Exigir(olhoDaSaida.position == centro + rumo * olhoLocal && direitaDaSaida == rumo * Vector3.right
                    && olhoDaSaida.rotation * Vector3.forward == rumo * Vector3.forward, $"janela a {angulo}°");
                foreach (int lado in new[] { 1, -1 })
                {
                    Sondas.LadoLivre = rumo * Vector3.right * lado;
                    Exigir(TryBestExit(centro, rumo, -lado, out int escolhido, out Vector3 saida)
                        && escolhido == lado && saida == centro + Sondas.LadoLivre * ExitOffset + Vector3.up * .03f, $"calçada {angulo}° lado {lado}");
                }
            }

            var parede = new Collider();
            float Braco() => CameraClearance(Vector3.zero, Vector3.back, 6f, this);
            Sondas.Obstaculos = new[] { new Contato(player, .12f), new Contato(carro, .3f), new Contato(parede, 3f) };
            Exigir(MathF.Abs(Braco() - 2.93f) < .0001f, "ignora corredor e veículo");
            Sondas.Obstaculos = new[] { new Contato(parede, .08f) };
            Exigir(Braco() <= .08f, "parede quase colada ao pivô");
            Sondas.BuscasCurtas = 0;
            foreach (int n in new[] { 13, 23, 48, 60 })
            {
                Sondas.Obstaculos = Enumerable.Repeat(new Contato(parede, 5f), n).ToArray();
                Sondas.Obstaculos[^1] = new Contato(parede, .6f);
                float limite = Braco();
                Exigir(limite > .5f && limite < .6f, $"parede omitida pelo primeiro lote ({n})");
            }
            Exigir(Sondas.BuscasCurtas == 1, "reúso do buffer ampliado");
            var reforcado = new CostaVehicle { ArmorLevel = 1 };
            reforcado.AvaliarIncendioPorImpacto(28f);
            Exigir(!reforcado.FuelBurning, "carro reforçado usa seu próprio limiar");
            reforcado.AvaliarIncendioPorImpacto(33f);
            Exigir(reforcado.FuelBurning, "carro reforçado não é invulnerável");
            TestarCombustao();
            TestarExpulsao();
            TestarSaidaComSobreposicao();
            TestarSinalDaReposicao();
            TestarPoseAposCurva();
            Console.WriteLine($"Condução: {casos - erros}/{casos} casos .NET com contatos injetados.");
        }

        static int Main()
        {
            var teste = new CostaVehicle();
            teste.Testar();
            Painel.Validar();
            Rodas.Validar();
            return teste.erros == 0 ? 0 : 1;
        }
    }
}
