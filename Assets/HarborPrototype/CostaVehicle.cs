using System.Runtime.CompilerServices;
using UnityEngine;
using TipoDeAcerto = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        internal readonly Transform Root;
        private readonly Transform shell;
        private readonly Style style;
        private bool BespokeSuper => style is Style.Voluta or Style.Vertice or Style.Arraia;
        private bool IsSportsBody => style is Style.Super or Style.Track or Style.Vento or Style.Furia or Style.Corvo or Style.Falcao or Style.Lince or Style.Conversivel or Style.Muscle || BespokeSuper;
        private bool HasTrackHardware => style is Style.Track or Style.Vertice or Style.Arraia or Style.Furia or Style.Corvo or Style.Falcao;
        private readonly float topSpeed;
        private readonly float engine;
        private readonly float steeringStrength;
        private readonly Handling handling;
        private readonly Balanco balanco;

        private readonly Vector3 collisionSize;
        internal Vector3 TrafficSpawnBounds => new(
            Mathf.Max(1.04f, collisionSize.x * .5f + .07f),
            Mathf.Max(.65f, collisionSize.y * .5f),
            Mathf.Max(2.4f, collisionSize.z * .5f + .12f));
        internal readonly Vector3 Home;
        internal readonly CostaVagaDeRetomada VagaInicial;

        internal CostaVagaDeRetomada VagaEm(Vector3 posicao, float rumo) =>
            new(posicao.x, posicao.y, posicao.z, collisionSize.x, collisionSize.y, collisionSize.z, rumo);
        private readonly float homeYaw;
        private readonly BoxCollider body;
        private readonly Collider[] nearbyColliders = new Collider[16];
        private readonly Collider[] npcHitBuffer = new Collider[32];
        private readonly System.Collections.Generic.Dictionary<Collider, CostaNpcReactions> npcReactionsCache = new();
        private readonly Transform[] wheels;
        private Transform steeringPivot;
        private bool manoplasDoAtelie;
        internal CostaPoseDoPiloto PosturaDoPiloto => new(wheelVisualAngle, chassisPitch,
            chassisRoll, speed, IsBike, style == Style.Cruiser, manoplasDoAtelie);
        private float wheelVisualAngle;
        private readonly Transform[] doors = new Transform[2];
        private readonly float[] doorUpdated = new float[2];
        private int portasParaFechar;
        private CostaAberturaDaPorta portaEsquerda, portaDireita;
        private Transform[] pincasDaReserva;
        private (Vector3 Centro, Quaternion Direcao, bool Valida)[] poseDasPincas;
        private Quaternion estercoDasPincas = Quaternion.identity;

        private struct PoseDaRoda
        {
            internal Vector3 Posicao;
            internal Quaternion Rotacao;

            internal void Aplicar(Transform roda, Vector3? posicao, Quaternion? rotacao)
            {
                bool p = posicao.HasValue && !Posicao.Equals(posicao.Value);
                bool r = rotacao.HasValue && !Rotacao.Equals(rotacao.Value);
                if (p && r) roda.SetLocalPositionAndRotation(posicao.Value, rotacao.Value);
                else if (p) roda.localPosition = posicao.Value;
                else if (r) roda.localRotation = rotacao.Value;
                if (p) Posicao = posicao.Value;
                if (r) Rotacao = rotacao.Value;
            }
        }
        private readonly PoseDaRoda[] posesDasRodas;

        private readonly Vector3[] wheelRest;
        private readonly RaycastHit[] contacts = new RaycastHit[6];
        private readonly Transform frontPanel;
        private readonly Transform rearPanel;
        private readonly Vector3 frontRest, rearRest;
        private readonly Vector3 frontEscalaInteira, rearEscalaInteira;
        private float speed;
        private float slip;
        private float steeringInput;
        private float chassisPitch, chassisRoll;
        private float frontDamage, rearDamage;
        private float nextGroundSample;
        private float settleUntil;
        private readonly float[] wheelSpin;
        internal bool Drifting { get; private set; }
        internal bool RiscandoAoFrear { get; private set; }
        private enum GrupoVisual : byte { Outro, Vidro, Farol, Lanterna, FileteFrontal, FileteTraseiro }
        private readonly (Renderer Peca, bool Traseira, float Lateral, bool Filete)[] runningLights;
        private readonly MaterialPropertyBlock lampProperties = new();
        private CostaLuzDetalhe.RoteamentoDeLentes caminhoDasLentes;
        private readonly int lampEmissionId = Shader.PropertyToID("_EmissionColor");
        private int lampsLevel = -1;
        internal float Grip { get; set; } = 1;
        private Collider apoioDePneu;
        private Vector3 pontoDePneu;
        private float atualizaAtritoDePiso;
        private PisoDosEixos pisoDosEixos = PisoDosEixos.Seco, alvoDosEixos = PisoDosEixos.Seco;
        private readonly Collider[] contatoDeRoda;
        private readonly HarborBlockout mapaDaPista;
        private bool novaAmostra;
        private float proximaLeituraDoPiso;
        private float atritoDePiso => pisoDosEixos.Medio;
        private float pitRestante, pitDuracao;
        private Vector3 pitDirecao;
        private PitImpulso pitImpulso;
        internal float TremorDoPiso => Mathf.InverseLerp(1f, .62f, atritoDePiso);
        internal bool EmPit => pitRestante > 0f;
        internal float PitIntensidade => CostaPerseguicaoRegras.IntensidadePit(pitRestante, pitDuracao);

        internal void ReceberPit(Vector3 direcaoLateralMundo, PitImpulso impulso)
        {
            if (Wrecked || impulso.Duracao <= 0f)
                return;
            Vector3 dir = new(direcaoLateralMundo.x, 0f, direcaoLateralMundo.z);
            if (dir.sqrMagnitude < 1e-6f)
                dir = new Vector3(Root.right.x, 0f, Root.right.z);
            pitDirecao = dir.sqrMagnitude >= 1e-6f ? dir.normalized : Vector3.right;
            pitImpulso = impulso;
            pitDuracao = impulso.Duracao;
            pitRestante = impulso.Duracao;
            RegisterDamage(false, impulso.Dano);
        }

        internal void AjustarAtritoDePiso(CostaEffects efeitos, float agora, float dt)
        {
            if (efeitos == null)
            {
                alvoDosEixos = pisoDosEixos = PisoDosEixos.Seco;
                atualizaAtritoDePiso = 0f;
                cargaDePo = .5f;
                AplicarPo(1);
                return;
            }
            if (pinturaDaRua != null && apoioDePneu != null)
                metrosDePo += Speed * Mathf.Clamp(dt, 0f, .25f);
            if (agora < atualizaAtritoDePiso || pinturaDaRua == null || metrosDePo <= 0f) return;
            atualizaAtritoDePiso = agora + .19f;
            if (apoioDePneu != null)
            {
                var piso = efeitos.SuperficieDaRoda(apoioDePneu, pontoDePneu);
                cargaDePo = AcumuloDePo(cargaDePo, piso, metrosDePo, pinturaDaRua.FilmeDaRua);
            }
            AplicarPo(GraduarPo(cargaDePo, camadaDePo));
        }

        private void AtualizarContatoDosEixos(float dt)
        {
            // Também vale para o anfitrião em corridas, sem depender de som ou
            // de partículas locais. O piso muda por roda; a suspensão já sondou
            // esses pontos. Não refaça a classificação sem um novo contato.
            float agora = Time.unscaledTime;
            if (novaAmostra && agora >= proximaLeituraDoPiso)
            {
                novaAmostra = false;
                proximaLeituraDoPiso = agora + (Application.isMobilePlatform ? .11f : .075f);
                var amostra = new Apoios();
                for (int i = 0; i < wheels.Length; i++)
                {
                    if (contatoDeRoda[i] == null) continue;
                    var material = mapaDaPista.Acoustics.PisoDeRoda(contatoDeRoda[i], pontoDoPiso[i], mapaDaPista.Damage);
                    amostra.Somar(wheelRest[i].z > 0f, wheelRest[i].x, balanco.Atrito(AtritoBase(material)), suspensao[i].Piso);
                }
                alvoDosEixos = amostra.NoTerreno(balanco);
            }
            pisoDosEixos.Aproximar(alvoDosEixos, dt);
        }

        // Só quando existe um efeito para tocar. Reaproveita o plano da
        // suspensão inclusive na pose remota; não lance novos raios nem
        // aplique som de piso se todas as rodas estiverem suspensas.
        internal bool ContatoSonoro(ref int inicio, out Vector3 ponto, out CostaAcousticScene.Floor material)
        {
            for (int j = 0; j < wheels.Length; j++)
            {
                int i = (inicio + j) % wheels.Length;
                if (contatoDeRoda[i] == null || !LerPegada(i, out ponto, out _)) continue;
                inicio = (i + 1) % wheels.Length;
                material = mapaDaPista.Acoustics.PisoDeRoda(contatoDeRoda[i], pontoDoPiso[i], mapaDaPista.Damage);
                return true;
            }
            ponto = default;
            material = default;
            return false;
        }

        private static float AtritoBase(CostaAcousticScene.Floor piso) => piso switch
        {
            CostaAcousticScene.Floor.Sand => .68f,
            CostaAcousticScene.Floor.Earth => .80f,
            CostaAcousticScene.Floor.Grass => .77f,
            CostaAcousticScene.Floor.Water => .71f,
            _ => 1f
        };

        private Turbina turbina;
        internal float PressaoDoTurbo => turbina.Ler(CostaBuildTuning.Option(appliedBuild, TipoDeAcerto.Engine));
        internal int NivelDeEscape => CostaBuildTuning.Option(appliedBuild, TipoDeAcerto.Exhaust);
        internal float NitroCharge { get; private set; } = 1f;
        internal bool NitroActive { get; private set; }
        internal bool HasNitro => CostaBuildTuning.HasNitro(appliedBuild);
        internal float Slip => Mathf.Abs(slip);
        internal Vector2 Damage => new(frontDamage, rearDamage);
        internal float Speed => Mathf.Abs(speed);
        internal Vector3 DimensoesNaVaga => collisionSize;
        internal Vector2 AvariaAtual =>new(frontDamage,rearDamage);
        internal float SignedSpeed => speed;
        internal float DirecaoAtual => steeringInput;
        internal float BodyLength => collisionSize.z;
        // Três raios curtos reutilizam o buffer físico. A informação é
        // aproximada; não altera colisões, velocidade ou controle.
        internal (float Distancia,bool Confiavel) ObstaculoDeManobra(int lado)
        {
            if (lado is not (-1 or 1) || Root==null) return (float.PositiveInfinity,false);
            Vector3 tras = lado < 0 ? -Root.forward : Root.forward;
            tras.y = 0f;
            if (tras.sqrMagnitude < .6f) return (float.PositiveInfinity,false);
            tras.Normalize();
            Vector3 transversal = Vector3.Cross(Vector3.up, tras);
            Vector3 meio = Root.position + tras * (collisionSize.z * .5f + .02f) +
                Vector3.up * Mathf.Min(.66f, collisionSize.y * .5f);
            float minimo = float.PositiveInfinity;
            for (int i = -1; i <= 1; i++)
            {
                int n = Physics.RaycastNonAlloc(meio + transversal * (i * collisionSize.x * .33f), tras,
                    contacts, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                // Unity não garante que os hits mais próximos cabem em um
                // buffer cheio. Não exibir uma folga falsa ou tocar um aviso
                // de distância inventada quando a leitura foi truncada.
                if(n>=contacts.Length)return (float.PositiveInfinity,false);
                for (int j = 0; j < n; j++)
                {
                    var hit = contacts[j];
                    if (hit.collider == null || hit.collider.transform.IsChildOf(Root) ||
                        Mathf.Abs(hit.normal.y) > .7f) continue;
                    minimo = Mathf.Min(minimo, hit.distance + .02f);
                }
            }
            return (minimo,true);
        }

        internal Collider ColisorDaCarroceria => body;
        internal Vector3 CentroDeColisao => body.center;
        internal Quaternion RotacaoDeColisao => body.transform.rotation;
        internal Vector3 MeiasDimensoes => body.size * .5f - new Vector3(.015f, .075f, .015f);

        internal bool TrajetoLivre(Vector3 de, Vector3 ate, Quaternion inicio, Quaternion fim) =>
            CostaVarredura.Livre(de, ate, inicio, fim, body.center, MeiasDimensoes,
                body.transform, nearbyColliders, contacts);

        // Proponha só uma correção curta pela normal de menor separação.
        // O destino deve estar livre de TODOS os sólidos, no mesmo piso.
        internal bool CorrigirEncaixe(Vector3 ponto, Quaternion rumo, out Vector3 livre)
        {
            livre = ponto;
            int n = Physics.OverlapBoxNonAlloc(ponto + rumo * body.center, MeiasDimensoes, nearbyColliders,
                rumo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (n == nearbyColliders.Length) return false;
            float maior = .001f;
            Vector3 ajuste = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                var obstaculo = nearbyColliders[i];
                if (obstaculo == body || obstaculo.transform.IsChildOf(Root)) continue;
                if (!Physics.ComputePenetration(body, ponto, rumo, obstaculo, obstaculo.transform.position,
                    obstaculo.transform.rotation, out Vector3 normal, out float profundidade)) continue;
                if (Mathf.Abs(normal.y) > .2f || profundidade > .8f) return false;
                if (profundidade <= maior) continue;
                normal.y = 0;
                ajuste = normal.normalized * (profundidade + .035f);
                maior = profundidade;
            }
            if (ajuste.sqrMagnitude < .00001f) return false;
            var proposto = ponto + ajuste;
            if (!PodeRestaurarEm(proposto, rumo, null)) return false;
            int pisos = Physics.RaycastNonAlloc(proposto + Vector3.up * .4f, Vector3.down,
                contacts, .82f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (pisos == contacts.Length) return false;
            bool apoiado = false;
            for (int i = 0; i < pisos; ++i)
                if (contacts[i].normal.y > .7f && !contacts[i].transform.IsChildOf(Root)) apoiado = true;
            if (!apoiado) return false;
            int hits = Physics.BoxCastNonAlloc(ponto + rumo * body.center, MeiasDimensoes, ajuste.normalized,
                contacts, rumo, ajuste.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (hits == contacts.Length) return false;
            for (int i = 0; i < hits; ++i)
                if (contacts[i].collider != body && contacts[i].distance > .0001f) return false;
            livre = proposto;
            return true;
        }
        internal bool IsBike => style is Style.StreetBike or Style.Cruiser or Style.Flecha
            or Style.Scooter or Style.Cross or Style.Superbike;
        private Color corBaseAtual;
        internal int EstiloId => (int)style;
        internal int AssinaturaCor => ((int)(corBaseAtual.r * 31f) << 10) | ((int)(corBaseAtual.g * 31f) << 5) | (int)(corBaseAtual.b * 31f);
        internal float ExitOffset => IsBike ? .91f : Servico21(style) ? DimensoesServico21(style).x * .5f + .65f : 1.64f;
        internal float RiderLean => Mathf.DeltaAngle(0, shell.localEulerAngles.z);
        // O ajuste de sobreposição sincroniza a pose, mas não é percurso de atropelamento.
        internal bool PercorreuNoDrive { get; private set; }
        internal Collider DriveObstacle { get; private set; }
        internal Vector3 ImpactDirection { get; private set; }
        internal Vector3 ImpactPoint { get; private set; }
        internal Vector3 ImpactNormal { get; private set; }
        internal float ImpactSpeed { get; private set; }
        internal float ImpactNormalSpeed { get; private set; }
        // A associação não segura veículos já descartados ao trocar de mundo.
        private static readonly ConditionalWeakTable<Collider, CostaVehicle> donosDosColisores = new();

        internal static float StepNitro(float charge, bool boosting, float delta) =>
            Mathf.Clamp01(charge + (boosting ? -.32f : .14f) * delta);

        internal void ApplyNitro(float charge, bool active, bool predicting)
        {
            if (predicting)
            {
                if (!active && NitroActive && charge <= NitroThreshold)
                {
                    NitroActive = false;
                    NitroCharge = charge;
                    return;
                }
                if (NitroActive)
                    NitroCharge = Mathf.Min(NitroCharge, charge + .025f);
                else
                    NitroCharge = Mathf.Max(NitroCharge, charge - .025f);
                return;
            }
            NitroCharge = charge;
            NitroActive = active;
        }

        internal CostaVehicle(HarborBlockout art, Transform parent, Vector3 position, float yaw, Color paint,
            bool service = false, Style style = Style.Sedan, bool traffic = false, bool preview = false, bool entregaOrla = false)
        {
            using var acabamentoHd = art.EscopoDoCarroHd(!traffic && !service);
            this.style = style;
            corBaseAtual = paint;
            handling = CategoryHandling(style);
            balanco = Distribuicao(style);
            mapaDaPista = art;
            (topSpeed, engine, steeringStrength) = MotorOriginal(style);
            Root = new GameObject(service ? "Police cruiser" : style.ToString()).transform;
            Root.SetParent(parent, false);
            shell = new GameObject("Vehicle bodywork").transform;
            shell.SetParent(Root, false);
            Home = position;
            homeYaw = yaw;

            wheels = new Transform[IsBike ? 2 : 4];
            if (IsBike)
            {
                BuildBike(art, paint, !traffic);
                collisionSize = new Vector3(0.73f, 1.20f, 2.33f);
            }
            else if (Servico21(style))
            {
                collisionSize = DimensoesServico21(style);
                MontarVeiculoServico21(art, paint, !preview);
            }
            else
            {
                BuildCar(art, paint, service, !traffic && !preview, !traffic, entregaOrla,
                    traffic && !preview && !service && style == Style.Sedan);
                Vector3 scale = style switch
                {
                    Style.Compact or Style.Brasa => new Vector3(0.88f, 1.04f, 0.84f),
                    Style.Vila => new Vector3(0.93f, 1.02f, 0.95f),
                    Style.Executive => new Vector3(1.03f, 1.04f, 1.12f),
                    Style.Serra => new Vector3(1.08f, 1.08f, 1.04f),
                    Style.Falcao => new Vector3(0.97f, 0.98f, 0.99f),
                    Style.Lince => new Vector3(0.92f, 1.00f, 0.90f),
                    Style.Furia => new Vector3(0.99f, 0.96f, 1.01f),
                    Style.Corvo => new Vector3(1.01f, 0.94f, 1.03f),
                    Style.Picape => new Vector3(1.04f, 1.08f, 1.10f),
                    Style.Conversivel => new Vector3(0.99f, 0.92f, 1.00f),
                    Style.Muscle => new Vector3(1.04f, 0.95f, 1.05f),
                    _ => Vector3.one
                };
                shell.localScale = scale;
                float altura = style switch
                {
                    Style.Kombi => 1.98f,
                    Style.Duna or Style.Serra or Style.Picape => 1.73f,
                    Style.Vento or Style.Furia or Style.Corvo => 1.18f,
                    Style.Falcao or Style.Lince or Style.Muscle => 1.30f,
                    Style.Conversivel => 1.16f,
                    _ => 1.40f
                };
                collisionSize = Vector3.Scale(new Vector3(2.06f, altura, 4.44f), scale);
            }

            wheelRest = new Vector3[wheels.Length];
            wheelSpin = new float[wheels.Length];
            suspensao = new EstadoDaMola[wheels.Length];
            pontoDoPiso = new Vector3[wheels.Length];
            contatoDeRoda = new Collider[wheels.Length];
            decliveDoPiso = new Vector3[wheels.Length];
            posesDasRodas = new PoseDaRoda[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
            {
                wheelRest[i] = wheels[i].localPosition;
                posesDasRodas[i] = new PoseDaRoda { Posicao = wheelRest[i], Rotacao = wheels[i].localRotation };
            }
            float width = IsBike ? .26f : style is Style.Vertice or Style.Arraia ? 1.60f : style == Style.Voluta ? 1.28f : 1.48f;
            float nose = IsBike ? 1.02f : BespokeSuper ? 2.13f : 2.18f;
            float frontHeight = IsBike ? .54f : BespokeSuper ? .33f : .38f;
            float trimDepth = BespokeSuper ? .055f : .13f;
            float trimHeight = BespokeSuper ? .065f : .14f;
            frontPanel = orlaFront != null ? orlaFront : art.Part(shell, PrimitiveType.Cube, "Deformable front trim",
                new(0, frontHeight, nose), new(width,trimHeight,trimDepth), paint,
                finish: HarborBlockout.Finish.Paint).transform;
            rearPanel = orlaRear != null ? orlaRear : art.Part(shell, PrimitiveType.Cube, "Deformable rear trim",
                new(0, IsBike ? .55f : BespokeSuper ? .35f : .39f, -nose), new(width,trimHeight,trimDepth), paint,
                finish: HarborBlockout.Finish.Paint).transform;
            frontRest = frontPanel.localPosition;
            frontEscalaInteira = frontPanel.localScale;
            rearEscalaInteira = rearPanel.localScale;
            rearRest = rearPanel.localPosition;
            SetupCustomization(art, !service && !traffic && style != Style.Kombi && !Servico21(style), paint);
            luzDeAvaria = art.MaterialNeon(new Color(1f, .42f, .08f));
            runningLights = CatalogarPecas(preview);
            PrepararVidroDoTrafego(art, traffic);
            if (portasDaOrla && !traffic && !preview) pinturaDaRua = art;
            foreach (var farol in runningLights)
                farol.Peca.sharedMaterial = art.RunningLightMaterial(farol.Peca.sharedMaterial);
            CapturarLentesDePerto();

            var collision = new GameObject("Vehicle collision").transform;
            collision.SetParent(Root, false);
            body = collision.gameObject.AddComponent<BoxCollider>();
            if (!preview) donosDosColisores.Add(body, this);
            if (!preview) art.Damage.Mark(collision.gameObject, CostaWorldDamage.Surface.Metal, 0);
            body.center = Vector3.up * (collisionSize.y / 2 + 0.01f);
            body.size = collisionSize;
            VagaInicial = VagaEm(Home, homeYaw);
            if (!traffic && !preview)
            {
                var obstacle = Root.gameObject.AddComponent<UnityEngine.AI.NavMeshObstacle>();
                obstacle.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
                obstacle.size = body.size;
                obstacle.center = body.center;
                obstacle.carving = true;
            }
            Reset();
            if (preview) body.enabled = false;
            podeEsculturaHd = !traffic && !service && customizable &&
                style is (Style.Brasa or Style.Vila or Style.Serra or Style.Furia or Style.Corvo or Style.Falcao);
            if (preview && art.PacoteHdAtivo) DefinirEsculturaHd(art, true);
        }

        private (Renderer Peca, bool Traseira, float Lateral, bool Filete)[] CatalogarPecas(bool preview)
        {
            // A leitura de Object.name atravessa o limite nativo. Todas as
            // classificações usam o mesmo nome, sem manter as strings na frota.
            var pecas = shell.GetComponentsInChildren<Renderer>();
            System.Span<GrupoVisual> grupos = pecas.Length <= 256
                ? stackalloc GrupoVisual[pecas.Length] : new GrupoVisual[pecas.Length];
            int vidros = 0, luzes = 0;
            for (int i = 0; i < pecas.Length; i++)
            {
                var peca = pecas[i];
                grupos[i] = GrupoVisual.Outro;
                if (peca == null) continue;
                string nome = peca.name;
                if (customizable) RegistrarPecaDaOficina(peca, nome);
                AncorarReflexo(peca, nome);
                if (nome is "Glass cabin" or "Swept glazing" or "Glazing" or "Windshield")
                {
                    grupos[i] = GrupoVisual.Vidro;
                    vidros++;
                }
                else if (nome is "Mirror" or "Planar mirror glass")
                    RegistrarRetrovisor(peca, nome);
                else if (nome is "Headlight" or "Headlamp" or "Tail light" or "Tail lamp" or "DRL" or "Rear LED")
                {
                    grupos[i] = nome switch
                    {
                        "DRL" => GrupoVisual.FileteFrontal,
                        "Rear LED" => GrupoVisual.FileteTraseiro,
                        "Tail light" or "Tail lamp" => GrupoVisual.Lanterna,
                        _ => GrupoVisual.Farol
                    };
                    luzes++;
                }

                // Nas rodas, basta girar o filho para produzir o vetor em relação à lataria.
                if (!preview && peca is MeshRenderer)
                    peca.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            }

            // Tamanho exato sem listas auxiliares. Preserve a ordem da hierarquia:
            // o primeiro vidro define o material e as sombras do trânsito.
            glassRenderers = vidros == 0 ? System.Array.Empty<Renderer>() : new Renderer[vidros];
            var farois = luzes == 0 ? System.Array.Empty<(Renderer, bool, float, bool)>() : new (Renderer, bool, float, bool)[luzes];
            int v = 0, l = 0;
            for (int i = 0; i < pecas.Length; i++)
            {
                if (grupos[i] == GrupoVisual.Vidro) glassRenderers[v++] = pecas[i];
                else if (grupos[i] is GrupoVisual.Farol or GrupoVisual.Lanterna or GrupoVisual.FileteFrontal or GrupoVisual.FileteTraseiro)
                    farois[l++] = (pecas[i], grupos[i] is GrupoVisual.Lanterna or GrupoVisual.FileteTraseiro,
                        pecas[i].transform.localPosition.x,
                        grupos[i] is GrupoVisual.FileteFrontal or GrupoVisual.FileteTraseiro);
            }
            return farois;
        }

        private void BuildCar(HarborBlockout art, Color paint, bool service, bool mirrors, bool detailed,
            bool entregaOrla, bool sedanDoTrafego)
        {
            Color rubber = new(0.075f, 0.078f, 0.081f);
            Color trim = new(0.16f, 0.18f, 0.20f);
            Color window = new(0.13f, 0.22f, 0.25f);
            var vidro = detailed ? HarborBlockout.Finish.VidroTransparente : HarborBlockout.Finish.Glass;
            bool super = IsSportsBody;
            if (BuildOrla(art, paint, entregaOrla ? new Color(.19f,.35f,.40f,.19f) : window, vidro, mirrors, detailed, sedanDoTrafego))
            {
                FinishCabin(art, service, mirrors, detailed, entregaOrla, trim, super);
                return;
            }
            if (style == Style.Kombi)
            {
                art.FinishedModel(shell, "Carroceria da Kombi", paint, HarborBlockout.Finish.Paint,
                    new(-2.17f, .91f, .38f, 1.21f), new(-1.91f, .98f, .30f, 1.28f),
                    new(1.89f, .98f, .30f, 1.23f), new(2.14f, .91f, .40f, 1.16f));
                art.FinishedModel(shell, "Vidros da Kombi", window, vidro,
                    new(-1.92f, .89f, 1.18f, 1.80f), new(1.89f, .89f, 1.18f, 1.80f));
                art.FinishedModel(shell, "Teto da Kombi", new Color(.87f,.81f,.69f), HarborBlockout.Finish.Paint,
                    new(-1.96f, .87f, 1.80f, 1.96f), new(1.93f, .87f, 1.80f, 1.96f));
                for (int lado = -1; lado <= 1; lado += 2)
                    for (int montante = -1; montante <= 1; montante++)
                        Part(art, shell, PrimitiveType.Cube, "Montante", new(lado * .887f, 1.50f, montante * 1.19f),
                            new(.055f,.64f,.12f), paint);
            }
            else if (style == Style.Picape)
            {
                // Picape costeira: cabine curta à frente e caçamba aberta traseira com tampa.
                art.FinishedModel(shell, "Sculpted body", paint, HarborBlockout.Finish.Paint,
                    new(-2.22f, 0.78f, 0.42f, 1.02f), new(-0.52f, 0.92f, 0.34f, 1.02f),
                    new(1.06f, 0.94f, 0.32f, 0.98f), new(1.94f, 0.89f, 0.36f, 0.90f),
                    new(2.20f, 0.78f, 0.40f, 0.78f));
                art.FinishedModel(shell, "Glazing", entregaOrla ? new Color(.19f, .35f, .40f, .19f) : window, vidro,
                    new(-0.22f, 0.76f, 1.01f, 1.56f), new(0.68f, 0.75f, 1.00f, 1.56f),
                    new(1.12f, 0.80f, 0.98f, 1.06f));
                art.FinishedModel(shell, "Roof", paint, HarborBlockout.Finish.Paint,
                    new(-0.32f, 0.75f, 1.54f, 1.62f), new(0.68f, 0.74f, 1.54f, 1.62f));
                Part(art, shell, PrimitiveType.Cube, "Bed liner", new(0, 0.70f, -1.34f), new(1.56f, 0.14f, 1.62f), trim);
                for (int lado = -1; lado <= 1; lado += 2)
                    Part(art, shell, PrimitiveType.Cube, "Bed rail", new(lado * 0.82f, 1.02f, -1.34f), new(0.11f, 0.22f, 1.66f), paint);
                Part(art, shell, PrimitiveType.Cube, "Tailgate", new(0, 0.94f, -2.14f), new(1.74f, 0.34f, 0.10f), paint);
            }
            else if (style == Style.Conversivel)
            {
                // Conversível tropical sem teto: para-brisa inclinado e bancos expostos.
                art.FinishedModel(shell, "Sculpted body", paint, HarborBlockout.Finish.Paint,
                    new(-2.16f, 0.76f, 0.32f, 0.74f), new(-1.72f, 0.94f, 0.25f, 0.82f),
                    new(-0.62f, 0.95f, 0.24f, 0.80f), new(1.06f, 0.95f, 0.24f, 0.80f),
                    new(1.94f, 0.90f, 0.28f, 0.72f), new(2.20f, 0.72f, 0.32f, 0.56f));
                art.FinishedModel(shell, "Glazing", entregaOrla ? new Color(.19f, .35f, .40f, .19f) : window, vidro,
                    new(0.42f, 0.78f, 0.84f, 1.18f), new(0.92f, 0.80f, 0.82f, 0.88f));
                Part(art, shell, PrimitiveType.Cube, "Windshield header", new(0, 1.19f, 0.42f), new(1.52f, 0.06f, 0.09f), trim);
                Part(art, shell, PrimitiveType.Cube, "Roll hoop", new(0, 0.97f, -0.78f), new(1.36f, 0.08f, 0.14f), trim);
                Part(art, shell, PrimitiveType.Cube, "Interior deck", new(0, 0.74f, -0.22f), new(1.48f, 0.16f, 1.38f), new Color(0.32f, 0.22f, 0.16f));
            }
            else if (style == Style.Muscle)
            {
                // Muscle V8 clássico: capô longo, tomada de ar central e traseira larga.
                art.FinishedModel(shell, "Sculpted body", paint, HarborBlockout.Finish.Paint,
                    new(-2.26f, 0.78f, 0.32f, 0.82f), new(-1.74f, 0.99f, 0.24f, 0.90f),
                    new(-0.58f, 1.00f, 0.22f, 0.88f), new(1.22f, 0.98f, 0.23f, 0.86f),
                    new(2.04f, 0.94f, 0.27f, 0.78f), new(2.28f, 0.78f, 0.31f, 0.64f));
                art.FinishedModel(shell, "Glazing", entregaOrla ? new Color(.19f, .35f, .40f, .19f) : window, vidro,
                    new(-1.38f, 0.76f, 0.84f, 0.92f), new(-0.74f, 0.75f, 0.86f, 1.29f),
                    new(0.28f, 0.74f, 0.84f, 1.29f), new(0.84f, 0.80f, 0.82f, 0.89f));
                art.FinishedModel(shell, "Roof", paint, HarborBlockout.Finish.Paint,
                    new(-0.80f, 0.71f, 1.28f, 1.34f), new(0.34f, 0.71f, 1.28f, 1.34f));
                Part(art, shell, PrimitiveType.Cube, "Hood scoop", new(0, 0.92f, 1.34f), new(0.58f, 0.12f, 0.84f), trim);
                Part(art, shell, PrimitiveType.Cube, "Ducktail spoiler", new(0, 0.93f, -2.06f), new(1.56f, 0.10f, 0.24f), trim);
            }
            else if (BespokeSuper)
                BuildSignatureBody(art, paint, window, vidro);
            else if (super)
                BuildSuperBody(art, paint, window, vidro);
            else if (style == Style.Compact)
                BuildCompactBody(art, paint, window, trim, vidro);
            else if (style == Style.Executive)
                BuildExecutiveBody(art, paint, window, vidro);
            else
            {
                art.FinishedModel(shell, "Sculpted body", paint, HarborBlockout.Finish.Paint, new(-2.23f, 0.73f, 0.36f, 0.76f),
                    new(-1.86f, 0.93f, 0.29f, 0.94f), new(-0.75f, 0.97f, 0.26f, 0.92f),
                    new(1.01f, 0.97f, 0.26f, 0.87f), new(1.91f, 0.92f, 0.31f, 0.78f),
                    new(2.20f, 0.76f, 0.35f, 0.65f));
                art.FinishedModel(shell, "Glazing", entregaOrla ? new Color(.19f, .35f, .40f, .19f) : window,
                    vidro,
                    new(-1.32f, 0.75f, 0.86f, 0.96f),
                    new(-0.72f, 0.74f, 0.89f, 1.40f), new(0.51f, 0.72f, 0.85f, 1.40f),
                    new(1.04f, 0.80f, 0.84f, 0.91f));
                art.FinishedModel(shell, "Roof", paint, HarborBlockout.Finish.Paint, new(-0.79f, 0.70f, 1.39f, 1.43f),
                    new(-0.63f, 0.75f, 1.39f, 1.46f), new(0.37f, 0.73f, 1.39f, 1.46f),
                    new(0.54f, 0.68f, 1.38f, 1.43f));
            }

            int count = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int axle = -1; axle <= 1; axle += 2)
                {
                    Transform wheel = new GameObject("Wheel").transform;
                    wheel.SetParent(shell, false);
                    wheel.localPosition = new Vector3(side * 0.93f, 0.35f, axle * 1.40f);
                    if (style == Style.Executive)
                        wheel.localPosition += new Vector3(0, 0, axle * .10f);
                    wheels[count++] = wheel;
                    Part(art, wheel, PrimitiveType.Cylinder, "Tire", Vector3.zero, new(0.70f, 0.14f, 0.70f), rubber, 90);
                    if (detailed)
                    {
                        pincasDaReserva ??= new Transform[wheels.Length];
                        poseDasPincas ??= new (Vector3, Quaternion, bool)[wheels.Length];
                        pincasDaReserva[count - 1] = BuildWheelDetails(art, wheel, side, HasTrackHardware);
                    }
                    else
                        Part(art, wheel, PrimitiveType.Cylinder, "Alloy rim", new(side * 0.146f, 0, 0),
                        new(0.42f, 0.018f, 0.42f), new Color(0.51f, 0.53f, 0.54f), 90);
                }

                // Mesmo no modelo reserva, ambos os lados precisam de dobradiça.
                {
                    Transform door = new GameObject("Door hinge").transform;
                    door.SetParent(shell, false);
                    door.localPosition = new Vector3(side * (style == Style.Voluta ? .88f : super ? 1.01f : .98f), .63f, .65f);
                    doors[DoorIndex(side)] = door;
                    Part(art, door, PrimitiveType.Cube, "Door skin", new(0, 0.035f, -0.60f),
                        new(0.035f, super ? 0.29f : 0.39f, 1.17f), paint);
                    Part(art, door, PrimitiveType.Cube, "Door seal", new(side * 0.018f, -0.18f, -0.60f),
                        new(0.016f, 0.017f, 1.18f), trim);
                    Part(art, door, PrimitiveType.Cube, "Door handle", new(side * 0.028f, 0.13f, -0.91f),
                        new(0.038f, 0.023f, 0.14f), trim);
                }
                if (detailed && !BespokeSuper && style != Style.Kombi)
                {
                    Part(art, shell, PrimitiveType.Cube, "Body sill accent",
                        new(side * .99f, .285f, -.04f), new(.048f, .065f, 2.41f), trim);
                    Part(art, shell, PrimitiveType.Cube, "Side marker",
                        new(side * .989f, .553f, 1.24f), new(.027f, .047f, .154f), new(.92f,.43f,.14f));
                }

                if (BespokeSuper)
                    AddSignatureLamps(art, side);
                else
                {
                    Part(art, shell, PrimitiveType.Cube, "Headlight", new(side * 0.60f, 0.58f, 2.115f),
                        new(0.38f, 0.16f, 0.13f), new Color(0.83f, 0.83f, 0.73f));
                    Part(art, shell, PrimitiveType.Cube, "Tail light", new(side * 0.60f, 0.68f, -2.146f),
                        new(0.43f, 0.16f, 0.13f), new Color(0.45f, 0.075f, 0.060f));
                    if (detailed)
                    {
                        // Filetes encaixados nas lentes, com assinatura própria por carroceria.
                        var (largura, altura, frenteY, traseiraL, traseiraY) = style switch
                        {
                            Style.Executive => (.332f, .022f, .628f, .370f, .712f),
                            Style.Vila => (.280f, .033f, .602f, .310f, .696f),
                            Style.Compact => (.244f, .030f, .573f, .285f, .672f),
                            _ => (.300f, .028f, .610f, .350f, .690f)
                        };
                        Part(art, shell, PrimitiveType.Cube, "DRL", new(side * .60f, frenteY, 2.184f),
                            new(largura, altura, .016f), Color.white);
                        Part(art, shell, PrimitiveType.Cube, "Rear LED", new(side * .60f, traseiraY, -2.215f),
                            new(traseiraL, .026f, .016f), new Color(.90f, .10f, .08f));
                    }
                }
                Part(art, shell, PrimitiveType.Sphere, "Mirror", new(side * 0.87f, 1.06f, 0.61f),
                    new(0.24f, 0.11f, 0.18f), trim);
                if (mirrors)
                    art.Mirrors?.Install(shell, new Vector3(side * .895f, 1.06f, .506f),
                        new Vector3(side * .22f, .03f, -1), new Vector2(.205f, .086f), this);
            }

            if (style == Style.Executive || style == Style.Sedan || style == Style.Vila)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Part(art, shell, PrimitiveType.Cube, "Grille trim", new(side * .223f, .53f, 2.20f),
                        new(.39f, .19f, .05f), style == Style.Executive ? Color.gray : trim);
                    Part(art, shell, PrimitiveType.Cube, "Grille", new(side * .223f, .53f, 2.231f),
                        new(.34f, .145f, .020f), rubber);
                }
            }
            else if (!BespokeSuper)
                Part(art, shell, PrimitiveType.Cube, "Lower intake", new(0, .44f, 2.21f), new(.84f, .13f, .052f), trim);

            if (detailed && style != Style.Compact)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float outlet = style == Style.Voluta ? .21f : style == Style.Vertice ? .67f : style == Style.Corvo ? .29f : style == Style.Furia ? .53f : .60f;
                    AddExhaust(art, side * outlet, .34f, -2.23f, .12f);
                    if (super && !BespokeSuper)
                        AddExhaust(art, side * (style == Style.Falcao ? .72f : .76f), .34f, -2.23f, style is Style.Furia or Style.Corvo ? .13f : .12f);
                }
            }
            FinishCabin(art, service, mirrors, detailed, entregaOrla, trim, super);
        }

        private void FinishCabin(HarborBlockout art, bool service, bool mirrors, bool detailed, bool entregaOrla,
            Color trim, bool super)
        {
            if (service)
            {
                Part(art, shell, PrimitiveType.Cube, "Lightbar", new(-0.34f, 1.52f, 0),
                    new(0.64f, 0.12f, 0.23f), new Color(0.58f, 0.11f, 0.09f));
                Part(art, shell, PrimitiveType.Cube, "Lightbar", new(0.34f, 1.52f, 0),
                    new(0.64f, 0.12f, 0.23f), new Color(0.13f, 0.28f, 0.56f));
            }
            if (detailed)
            {
                MontarVolante(art, trim);
                MontarPainel(art, mirrors);
                foreach (Transform p in shell)
                    if (p.name == "Painel")
                        RegistrarAcabamentoCabine(art,p.gameObject,new(.095f,.122f,.136f),HarborBlockout.Finish.Rubber);
                if (!entregaOrla) MontarConsole(art);
            }
            if (entregaOrla)
                MontarAcabamentoDaEntrega(art);
            else if (detailed)
                MontarBancos(art, style switch {
                    Style.Kombi => new Color(.47f, .34f, .23f),
                    Style.Vento => new Color(.11f, .14f, .145f),
                    Style.Compact => new Color(.26f, .28f, .29f),
                    _ => new Color(.17f, .20f, .22f)
                }, super ? .92f : 1f);
        }

        private Vector3 PivoDoVolante => Servico21(style) ? PivoServico21(style) : new(-.48f,
            style == Style.Kombi ? 1.41f : style == Style.Duna || style == Style.Serra ? 1.16f : style == Style.Samba ? .845f : IsSportsBody ? .775f : 1.01f,
            style == Style.Kombi ? 1.65f : style is Style.Samba or Style.Executive or Style.Vila ? .595f : IsSportsBody ? .56f : .67f);

        private void MontarVolante(HarborBlockout art, Color finish)
        {
            steeringPivot = new GameObject("Volante").transform;
            steeringPivot.SetParent(shell, false);
            steeringPivot.localPosition = PivoDoVolante;
            GameObject renderer = Part(art, steeringPivot, PrimitiveType.Cube, "Volante · aro, cubo e raios",
                Vector3.zero, Vector3.one, finish);
            string variante = ModeloDoPainel;
            Mesh aro = variante == null ? null : art.MalhaDoAtelie("CabinesDaRua", "Volante" + variante);
            if (aro == null) aro = art.MalhaDoAtelie("CidadeCabine", "VolanteDaCosta");
            renderer.GetComponent<MeshFilter>().sharedMesh = aro != null ? aro : MalhaCompartilhadaDoVolante();
            if (IsSportsBody)
                renderer.transform.localScale = new Vector3(1.05f, .82f, 1f);
        }

        private Transform limpador, indicador;
        private Renderer luzPainel;
        private Vector3 inicioDoIndicador;
        private float cursoDoIndicador, faseLimpador;
        private CostaConducao.RitmoLimpador ritmoLimpador;
        private float fracaoNoPainel = -1f;
        private Vector3 EspelhoInterno => Servico21(style) ? PivoServico21(style) + new Vector3(.55f, .45f, .24f) : style == Style.Kombi ? new(0, 1.71f, 1.77f) :
            style == Style.Duna || style == Style.Serra ? new(0, 1.55f, .55f) : IsSportsBody ? new(0, 1.01f, .24f) : new(0, 1.31f, .38f);

        private void MontarPainel(HarborBlockout art, bool mirrors)
        {
            // Nas cabines baixas, o cubo e a coluna atravessavam a linha de
            // visão do ponteiro. A faixa compacta fica no centro, à direita do
            // aro, mas não cresce para fora da vista estreita em tela dividida.
            bool esportivo = IsSportsBody;
            float largura = esportivo ? .50f : 1f;
            Vector3 painel = steeringPivot.localPosition + (esportivo
                ? new Vector3(.30f, .043f, .19f) : new Vector3(.11f, .012f, .09f));
            Color preto = new(.042f, .052f, .065f);
            // A capela já existente continua apoiada na coluna; só a faixa
            // e seu ponteiro ocupam o lado direito, sem flutuar atrás do vidro.
            Vector3 capela = esportivo ? painel + new Vector3(-.065f, -.018f, 0f) : painel;
            Part(art, shell, PrimitiveType.Cube, "Painel", capela,
                new(esportivo ? .42f : .62f, esportivo ? .132f : .125f, .08f), preto);
            luzPainel = Part(art, shell, PrimitiveType.Cube, "Instrumentos", painel + Vector3.back * .044f,
                new(.46f * largura, .058f, .008f), preto).GetComponent<Renderer>();
            luzPainel.sharedMaterial = art.RunningLightMaterial(luzPainel.sharedMaterial);
            cursoDoIndicador = .42f * largura;
            inicioDoIndicador = painel + new Vector3(-.5f * cursoDoIndicador, 0, -.052f);
            indicador = Part(art, shell, PrimitiveType.Cube, "Velocímetro", inicioDoIndicador,
                new(.02f * largura, .033f, .006f), Color.white).transform;
            Part(art, shell, PrimitiveType.Cube, "Retrovisor interno", EspelhoInterno,
                new(.215f, .065f, .028f), preto);
            if (mirrors)
                art.Mirrors?.Install(shell, EspelhoInterno + Vector3.back * .018f,
                    new Vector3(-.055f, -.025f, -1f), new Vector2(.182f, .048f), this);
            bool kombi = style == Style.Kombi;
            float recuo = style == Style.Compact || style == Style.Brasa ? 1.75f : style == Style.Executive || style == Style.Vila ? 1.4f : IsSportsBody ? 1.65f : 1.08f;
            if (style == Style.Duna || style == Style.Serra) recuo = .93f;
            else if (style == Style.Vento) recuo = 2.45f;
            else if (style == Style.Samba) recuo = 1.55f;
            var vidro = new GameObject("Base do limpador").transform;
            vidro.SetParent(shell, false);
            vidro.localPosition = Servico21(style) ? new(.12f, PivoServico21(style).y + .10f, FrenteServico21(style) - .12f) :
                style == Style.Duna || style == Style.Serra ? new(.12f, 1.086f, 1.07f) :
                style == Style.Vento ? new(.12f, .73f, 1.30f) :
                style == Style.Samba ? new(.12f, .907f, .886f) : kombi ? new(.12f, 1.26f, 1.905f) :
                new(.12f, IsSportsBody ? .74f : .945f, style == Style.Executive || style == Style.Vila ? .81f : IsSportsBody ? .82f : 1.02f);
            vidro.localRotation = Quaternion.Euler(kombi || Servico21(style) ? 0 : -Mathf.Atan(recuo) * Mathf.Rad2Deg, 0, 0);
            limpador = Part(art, vidro, PrimitiveType.Cube, "Palheta", Vector3.zero,
                new(.54f, .017f, .014f), preto).transform;
            AtualizarPainel(0f);
        }

        // Teste gerenciado: a frota pode ter motos e tráfego sem painel.
        // A atualização em si mantém a checagem de objeto Unity destruído.
        internal bool TemPainelMontado => limpador is not null;

        internal void AtualizarPainel(float chuva)
        {
            if (limpador == null)
                return;
            float fase = ritmoLimpador.Avancar(chuva, Time.deltaTime, (GlassMask & 1) == 0 && !Wrecked);
            // O painel é filho da cabine. Só as poses locais mudam aqui, inclusive
            // o primeiro repouso e o retorno da palheta ao parar de chover.
            if (fase != faseLimpador || fracaoNoPainel < 0f)
            {
                faseLimpador = fase;
                limpador.localRotation = Quaternion.Euler(0, 0, -4f - 51f * (1f - Mathf.Cos(faseLimpador)));
                limpador.localPosition = limpador.localRotation * Vector3.left * .29f;
            }
            float velocidade = Speed == 0f ? 0f : Mathf.Clamp01(Speed / Mathf.Max(1f, TopSpeed));
            EsculturaPainel(velocidade);
            if (velocidade == fracaoNoPainel) return;
            fracaoNoPainel = velocidade;
            indicador.localPosition = inicioDoIndicador + Vector3.right * (cursoDoIndicador * velocidade);
        }

        internal Pose OlhoDaCabine()
        {
            // O carro do trânsito continua sem volante detalhado ao ser assumido.
            // Preserve o ponto de vista do modelo sem criar uma cabine em jogo.
            Vector3 pivo = steeringPivot != null ? steeringPivot.localPosition : PivoDoVolante;
            Vector3 olho = pivo + (CabineBaixa
                ? new Vector3(.12f, .19f, -.39f) : new Vector3(.10f, .23f, -.48f));
            return new Pose(shell.TransformPoint(olho), shell.rotation * Quaternion.Euler(6, 0, 0));
        }

        internal void PosicionarNaCabine(Camera camera)
        {
            Pose pose = OlhoDaCabine();
            camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
            camera.fieldOfView = 81f;
        }

        internal bool TryGetSteeringHands(out Vector3 left, out Vector3 right)
        {
            if (steeringPivot == null)
            {
                left = right = default;
                return false;
            }
            // Centro das manoplas CLM2, relativo ao pivô, nos dois níveis de
            // detalhe. A moto primitiva de contingência tem uma barra reta.
            Vector3 pega = manoplasDoAtelie ? new Vector3(.311f, style == Style.Cruiser ? .0705f : -.0105f, -.111f)
                : IsBike ? new Vector3(.26f, 0f, 0f) : new Vector3(.134f, .04f, 0f);
            right = steeringPivot.TransformPoint(pega);
            pega.x = -pega.x;
            left = steeringPivot.TransformPoint(pega);
            return true;
        }

        private void BuildCompactBody(HarborBlockout art, Color paint, Color glass, Color trim, HarborBlockout.Finish vidro)
        {
            art.FinishedModel(shell, "Sculpted body", paint, HarborBlockout.Finish.Paint,
                new(-2.23f, .83f, .35f, .96f), new(-1.81f, .95f, .26f, .99f),
                new(.76f, .95f, .26f, .92f), new(1.69f, .88f, .28f, .77f), new(2.20f, .72f, .35f, .63f));
            art.FinishedModel(shell, "Glazing", glass, vidro,
                new(-2.11f, .78f, .91f, 1.04f), new(-1.84f, .72f, .92f, 1.42f),
                new(.13f, .70f, .89f, 1.42f), new(1.04f, .80f, .86f, .91f));
            art.FinishedModel(shell, "Roof", paint, HarborBlockout.Finish.Paint,
                new(-1.91f, .70f, 1.39f, 1.43f), new(-1.71f, .74f, 1.40f, 1.46f), new(.20f, .70f, 1.39f, 1.43f));
            Part(art, shell, PrimitiveType.Cube, "Roof spoiler", new(0, 1.39f, -2.00f), new(1.44f, .055f, .24f), trim);
        }

        private void BuildExecutiveBody(HarborBlockout art, Color paint, Color glass, HarborBlockout.Finish vidro)
        {
            art.FinishedModel(shell, "Sculpted body", paint, HarborBlockout.Finish.Paint,
                new(-2.20f, .82f, .34f, .80f), new(-1.69f, .95f, .28f, .94f),
                new(-.84f, .98f, .26f, .93f), new(.95f, .96f, .25f, .88f),
                new(1.84f, .91f, .29f, .81f), new(2.20f, .78f, .34f, .71f));
            art.FinishedModel(shell, "Glazing", glass, vidro,
                new(-1.70f, .77f, .87f, .91f), new(-.73f, .73f, .89f, 1.37f),
                new(.15f, .72f, .88f, 1.39f), new(.84f, .78f, .86f, .90f));
            art.FinishedModel(shell, "Roof", paint, HarborBlockout.Finish.Paint,
                new(-1.40f, .68f, 1.03f, 1.08f), new(-.74f, .71f, 1.35f, 1.41f),
                new(.06f, .71f, 1.36f, 1.42f), new(.31f, .68f, 1.32f, 1.37f));
            for (int side = -1; side <= 1; side += 2)
                Part(art, shell, PrimitiveType.Cube, "Chrome beltline", new(side * .76f, .92f, -.45f),
                    new(.034f, .023f, 2.05f), new Color(.67f, .71f, .74f));
        }

        private void AddExhaust(HarborBlockout art, float x, float y, float z, float diameter)
        {
            Transform pipe = Part(art, shell, PrimitiveType.Cylinder, "Exhaust", new(x, y, z),
                new(diameter, .08f, diameter), new Color(.42f, .46f, .49f)).transform;
            pipe.localRotation = Quaternion.Euler(90, 0, 0);
        }

        private static Transform BuildWheelDetails(HarborBlockout art, Transform wheel, int side, bool track)
        {
            Color alloy = new(.51f, .54f, .57f);
            Part(art, wheel, PrimitiveType.Cylinder, "Brake rotor", new(side * .13f, 0, 0),
                new(.36f, .018f, .36f), new Color(.23f, .25f, .27f), 90);
            Part(art, wheel, PrimitiveType.Cylinder, "Alloy rim", new(side * .159f, 0, 0),
                new(.135f, .022f, .135f), alloy, 90);
            for (int i = 0; i < 5; i++)
            {
                Quaternion rotation = Quaternion.Euler(i * 72f, 0, 0);
                Vector3 center = new Vector3(side * .161f, 0, 0) + rotation * new Vector3(0, .126f, 0);
                var spoke = Part(art, wheel, PrimitiveType.Cube, "Alloy spoke", center, new(.021f, .19f, .027f), alloy);
                spoke.transform.localRotation = rotation;
            }
            return Part(art, wheel.parent, PrimitiveType.Cube, "Brake caliper",
                wheel.localPosition + new Vector3(side * .148f, .10f, -.12f), new(.034f, .12f, .075f),
                track ? new Color(.79f, .08f, .05f) : new Color(.22f, .24f, .26f)).transform;
        }

        private void BuildSuperBody(HarborBlockout art, Color paint, Color glass, HarborBlockout.Finish vidro)
        {
            bool track = style == Style.Track;
            art.FinishedModel(shell, "Wedge body", paint, HarborBlockout.Finish.Paint,
                new(-2.24f, 0.80f, 0.32f, 0.72f), new(-1.63f, 1.04f, 0.24f, 0.87f),
                new(-0.62f, 1.00f, 0.22f, 0.77f), new(0.95f, 0.97f, 0.22f, 0.67f),
                new(1.85f, 0.98f, 0.25f, 0.57f), new(2.23f, 0.69f, 0.31f, 0.49f));
            art.FinishedModel(shell, "Swept glazing", glass, vidro, new(-1.68f, 0.62f, 0.77f, 0.83f),
                new(track ? -.85f : -.32f, 0.66f, 0.76f, track ? 1.20f : 1.07f), new(0.48f, 0.61f, 0.70f, 1.13f),
                new(1.27f, 0.66f, 0.65f, 0.69f));
            art.FinishedModel(shell, "Swept roof", paint, HarborBlockout.Finish.Paint, new(-0.87f, 0.52f, 1.08f, 1.18f),
                new(-0.51f, 0.60f, 1.13f, 1.22f), new(0.30f, 0.55f, 1.10f, 1.19f));
            Color dark = new(.085f, .096f, .105f);
            Part(art, shell, PrimitiveType.Cube, "Front splitter", new(0, .30f, 2.09f), new(1.61f, .036f, .32f), dark);
            Part(art, shell, PrimitiveType.Cube, "Rear diffuser", new(0, .31f, -2.10f), new(1.56f, .075f, .37f), dark);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(art, shell, PrimitiveType.Cube, "Side intake", new(side * .99f, .61f, -.70f),
                    new(.06f, .23f, .38f), dark);
                if (track)
                {
                    Part(art, shell, PrimitiveType.Cube, "Wing endplate", new(side * .94f, 1.35f, -1.87f),
                        new(.045f, .17f, .38f), dark);
                    Part(art, shell, PrimitiveType.Cube, "Canard", new(side * .87f, .48f, 1.96f),
                        new(.26f, .038f, .21f), dark);
                }
            }
            if (track)
            {
                Part(art, shell, PrimitiveType.Cube, "Hood duct", new(0, .665f, 1.36f), new(.34f, .028f, .30f), dark);
                Color carbon = new(0.11f, 0.13f, 0.15f);
                Part(art, shell, PrimitiveType.Cube, "Rear wing", new(0, 1.35f, -1.88f),
                    new(1.92f, 0.055f, 0.38f), carbon);
                foreach (int side in new[] { -1, 1 })
                    Part(art, shell, PrimitiveType.Cube, "Wing mount", new(side * 0.64f, 1.10f, -1.91f),
                        new(0.09f, 0.50f, 0.12f), carbon);
            }
        }

        private void BuildBike(HarborBlockout art, Color paint, bool detailed)
        {
            manoplasDoAtelie = MotoDoAtelie(art, paint, detailed);
            if (manoplasDoAtelie) return;
            bool cruiser = style == Style.Cruiser;
            bool flecha = style == Style.Flecha;
            bool scooter = style == Style.Scooter;
            bool cross = style == Style.Cross;
            bool superbike = style == Style.Superbike;
            Color rubber = new(0.067f, 0.073f, 0.076f);
            Color engineColor = new(0.27f, 0.29f, 0.30f);
            float wheelDiam = scooter ? 0.48f : cross ? 0.74f : 0.68f;
            float wheelY = wheelDiam * 0.5f;
            float axle = cruiser ? 0.91f : scooter ? 0.68f : cross ? 0.89f : superbike ? 0.85f : flecha ? 0.86f : 0.83f;
            for (int i = 0; i < wheels.Length; i++)
            {
                Transform wheel = new GameObject("Motorcycle wheel").transform;
                wheel.SetParent(shell, false);
                wheel.localPosition = new Vector3(0, wheelY, i == 0 ? -axle : axle);
                wheels[i] = wheel;
                Part(art, wheel, PrimitiveType.Cylinder, "Tire", Vector3.zero, new(wheelDiam, superbike ? 0.115f : scooter ? 0.078f : 0.092f, wheelDiam), rubber, 90);
                Part(art, wheel, PrimitiveType.Cylinder, "Brake rotor", Vector3.zero, new(wheelDiam * 0.66f, 0.100f, wheelDiam * 0.66f), engineColor, 90);
            }

            if (cruiser)
            {
                art.FinishedModel(shell, "Tank and fairing", paint, HarborBlockout.Finish.Paint,
                    new(-.20f, .11f, .66f, .77f), new(.14f, .24f, .61f, .95f),
                    new(.39f, .22f, .61f, .99f), new(.61f, .095f, .67f, .81f));
            }
            else if (scooter)
            {
                // Scooter da orla: assoalho plano e escudo frontal alto.
                art.FinishedModel(shell, "Tank and fairing", paint, HarborBlockout.Finish.Paint,
                    new(-.76f, .18f, .38f, .78f), new(-.24f, .22f, .32f, .76f),
                    new(.26f, .19f, .28f, .38f), new(.52f, .23f, .28f, .98f), new(.76f, .14f, .44f, .92f));
                Part(art, shell, PrimitiveType.Cube, "Floorboard", new(0, 0.30f, 0.06f), new(0.42f, 0.06f, 0.62f), rubber);
            }
            else if (cross)
            {
                // Moto trail: tanque esguio alto e para-lama dianteiro elevado.
                art.FinishedModel(shell, "Tank and fairing", paint, HarborBlockout.Finish.Paint,
                    new(-1.02f, .08f, .86f, 1.00f), new(-.40f, .14f, .76f, .98f),
                    new(.22f, .18f, .60f, 1.12f), new(.66f, .13f, .64f, 1.08f));
                Part(art, shell, PrimitiveType.Cube, "High fender", new(0, 0.80f, axle - 0.04f), new(0.16f, 0.05f, 0.56f), paint);
            }
            else if (superbike)
            {
                // Superbike RR: carenagem frontal cheia, bolha escura e rabeta afiada.
                art.FinishedModel(shell, "Tank and fairing", paint, HarborBlockout.Finish.Paint,
                    new(-1.06f, .09f, .88f, 1.02f), new(-.42f, .22f, .66f, .92f),
                    new(.28f, .31f, .34f, 1.04f), new(.82f, .24f, .36f, 1.00f), new(1.12f, .08f, .68f, .82f));
                art.FinishedModel(shell, "Windshield", new Color(.14f, .22f, .28f),
                    detailed ? HarborBlockout.Finish.VidroTransparente : HarborBlockout.Finish.Glass,
                    new(.42f, .17f, .98f, 1.24f), new(.70f, .16f, .94f, 1.14f), new(.98f, .13f, .82f, .94f));
            }
            else
            {
                art.FinishedModel(shell, "Tank and fairing", paint, HarborBlockout.Finish.Paint,
                    new(-1.06f, .10f, .81f, .95f), new(-.48f, .20f, .70f, .88f),
                    new(.30f, .28f, .40f, 1.01f), new(.73f, .22f, .43f, .98f), new(1.07f, .08f, .74f, .83f));
                art.FinishedModel(shell, "Windshield", new Color(.19f, .29f, .34f),
                    detailed ? HarborBlockout.Finish.VidroTransparente : HarborBlockout.Finish.Glass,
                    new(.47f, .15f, .97f, 1.20f), new(.69f, .15f, .94f, 1.11f), new(.94f, .13f, .85f, .94f));
            }
            art.Model(shell, "Saddle", rubber, new(-0.82f, 0.15f, 0.79f, 0.87f),
                new(-0.38f, 0.20f, 0.77f, 0.85f), new(0.04f, 0.15f, 0.77f, 0.83f));
            Part(art, shell, PrimitiveType.Cube, "Engine", new(0, 0.48f, -0.04f),
                new(0.47f, 0.30f, 0.46f), engineColor);
            steeringPivot = new GameObject("Guidao").transform;
            steeringPivot.SetParent(shell, false);
            steeringPivot.localPosition = new Vector3(0, 1.10f, .51f);
            Part(art, steeringPivot, PrimitiveType.Cylinder, "Handlebar", Vector3.zero,
                new(0.042f, 0.37f, 0.042f), engineColor, 90);
            foreach (int side in new[] { -1, 1 })
            {
                Transform fork = art.Part(shell, PrimitiveType.Cylinder, "Fork", new(side * 0.112f, 0.65f, axle - 0.10f),
                    new(0.043f, 0.33f, 0.043f), engineColor).transform;
                fork.localRotation = Quaternion.Euler(cruiser ? -29 : -18, 0, 0);
            }
            Color led = new(.85f, .89f, .92f);
            if (cruiser)
                Part(art, shell, PrimitiveType.Sphere, "Headlamp", new(0, .87f, .87f), new(.25f, .25f, .14f), led);
            else
                for (int side = -1; side <= 1; side += 2)
                    Part(art, shell, PrimitiveType.Sphere, "Headlamp", new(side * .12f, .82f, 1.0f), new(.18f, .066f, .13f), led);
            if (detailed)
            {
                AddExhaust(art, .23f, cruiser ? .36f : .65f, -.88f, .11f);
                if (cruiser)
                    AddExhaust(art, .24f, .48f, -.82f, .11f);
            }
            Part(art, shell, PrimitiveType.Cube, "Tail lamp", new(0, 0.74f, -0.98f),
                new(0.22f, 0.076f, 0.085f), new Color(0.48f, 0.065f, 0.060f));
        }

        private static int DoorIndex(int side) => side < 0 ? 0 : 1;

        internal void PoseDoor(int side, float open)
        {
            Transform door = doors[DoorIndex(side)];
            if (door == null)
                return;
            doorUpdated[DoorIndex(side)] = Time.unscaledTime;
            // Avaria limita a abertura visual, nunca impede saída de emergência.
            open = side < 0 ? portaEsquerda.Compor(Time.frameCount, open) : portaDireita.Compor(Time.frameCount, open);
            open = Mathf.Clamp01(open) * (1f - .22f * Mathf.Max(frontDamage, rearDamage));
            door.localRotation = style == Style.Arraia
                ? Quaternion.Euler(64f * open, -side * 18f * Mathf.SmoothStep(0f,1f,open), 0f)
                : Quaternion.Euler(0f, -side * 62f * open, 0f);
            portasParaFechar |= 1 << DoorIndex(side);
            RecolherJanela(DoorIndex(side), open);
        }

        internal Vector3? DoorHandle(int side)
        {
            Transform hinge = doors[DoorIndex(side)];
            return hinge == null ? null : hinge.TransformPoint(portasDaOrla
                ? MacanetaLocal(side) : new Vector3(side * .028f, .13f, -.91f));
        }

        internal void CloseIdleDoors()
        {
            if (portasParaFechar == 0) return; // As dobradiças nascem fechadas; PoseDoor marca as usadas.
            for (int i = 0; i < doors.Length; i++)
            {
                int bit = 1 << i;
                if ((portasParaFechar & bit) == 0) continue;
                Transform door = doors[i];
                if (door == null)
                {
                    portasParaFechar &= ~bit;
                    continue;
                }
                if (!(Time.unscaledTime - doorUpdated[i] > .08f)) continue;
                Quaternion anterior = door.localRotation;
                if (anterior == Quaternion.identity)
                {
                    portasParaFechar &= ~bit;
                    continue;
                }
                door.localRotation = Quaternion.RotateTowards(anterior, Quaternion.identity, 300f * Time.unscaledDeltaTime);
                Quaternion aplicada = door.localRotation; // Mantém a leitura pós-normalização do Transform da Unity.
                RecolherJanela(i, Quaternion.Angle(aplicada, Quaternion.identity) / 62f);
                if (aplicada == Quaternion.identity) portasParaFechar &= ~bit;
            }
        }

        internal bool TryBoard(Vector3 from, Vector3 position, Quaternion rotation, out int side, out Vector3 step)
        {
            side = Vector3.Dot(from - position, rotation * Vector3.right) < 0 ? -1 : 1;
            if (PortaAcessivel(from, position, rotation, side, out step))
                return true;
            // Não atravesse a carroceria para chegar à outra porta: teste a aproximação
            // com o colisor restaurado, incluindo quando o jogador está em frente ao capô.
            side = -side;
            return PortaAcessivel(from, position, rotation, side, out step);
        }

        private bool PortaAcessivel(Vector3 from, Vector3 position, Quaternion rotation, int side, out Vector3 step)
        {
            Vector3 mao = Vector3.up * .65f;
            const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
            const int layers = Physics.DefaultRaycastLayers;
            return TryExit(position, rotation, side, out step)
                && !Physics.Linecast(from + mao, step + mao, layers, triggers)
                && !Physics.Linecast(from + Vector3.up * 1.25f, step + Vector3.up * 1.25f, layers, triggers);
        }

        internal bool OwnsCollider(Collider collider) => collider == body;

        internal void RetirarSuperficieTemporaria(CostaWorldDamage dano) =>
            dano.RemoverSuperficieTemporaria(body);
        internal Vector3 NearestBodyPoint(Vector3 point) => body.ClosestPoint(point);

        internal bool SweepsPedestrian(Vector3 from, Vector3 to, Quaternion facing, Vector3 feet, float height, float radius)
        {
            Vector3 travel = to - from;
            Vector3 planar = new(travel.x, 0f, travel.z);
            if (planar.sqrMagnitude < .000004f || Vector3.Dot(feet - from, planar) <= 0f)
                return false;

            Quaternion inverse = Quaternion.Inverse(facing);
            Vector3 start = inverse * (feet - from) - body.center;
            Vector3 localTravel = inverse * travel;
            Vector3 half = body.size * .5f;
            if (Mathf.Abs(start.x) > half.x + radius + Mathf.Abs(localTravel.x) ||
                Mathf.Abs(start.z) > half.z + radius + Mathf.Abs(localTravel.z))
                return false;

            // Sample the swept box against the upright player capsule, including its rounded sides.
            int steps = Mathf.Max(1, Mathf.CeilToInt(travel.magnitude / Mathf.Max(0.01f, radius * .5f)));
            for (int step = 0; step <= steps; step++)
            {
                Vector3 foot = start - localTravel * (step / (float)steps);
                float x = Mathf.Max(0f, Mathf.Abs(foot.x) - half.x);
                float y = Mathf.Max(0f, Mathf.Max(foot.y + radius - half.y, -half.y - (foot.y + height - radius)));
                float z = Mathf.Max(0f, Mathf.Abs(foot.z) - half.z);
                if (x * x + y * y + z * z < radius * radius)
                    return true;
            }
            return false;
        }

        internal bool SetAuthoritativePose(Vector3 position, float yaw)
        {
            Transform collision = body.transform;
            if (collision.parent == Root)
                collision.SetParent(Root.parent, true);
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            if (collision.position.Equals(position) && collision.rotation.Equals(rotation))
                return false;
            collision.SetPositionAndRotation(position, rotation);
            return true;
        }

        internal void FollowPresentation()
        {
            Transform collision = body.transform;
            collision.SetParent(Root, false);
            collision.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        internal void StopForBoarding()
        {
            grau = GrauVisual = 0f;
            vooDaRampa = default;
            PousoPendente = false;
            tombo = sentidoDoTombo = capotadoHa = 0f;
            speed = slip = steeringInput = wheelVisualAngle = 0;
            Drifting = RiscandoAoFrear = false;
            PoseSteering();
            NitroActive = false;
            turbina = default;
        }

        internal float TopSpeed => SpeedForBuild(appliedBuild);
        internal float Acceleration => AccelerationForBuild(appliedBuild);
        private float SpeedForBuild(long build) => topSpeed * CostaBuildTuning.Gearbox(build);
        internal float VelocidadeDaPrevia(long build)=>SpeedForBuild(build)*3.6f;
        private float AccelerationForBuild(long build) => engine * CostaBuildTuning.Engine(build);

        // Valores de referência em piso seco, sem dano nem nitro, usando a física de condução.
        internal (float Kmh, float Accel, float Brake, float Corner) WorkshopPerformance(long build) =>
            WorkshopPerformance(build, Setup);

        internal (float Kmh, float Accel, float Brake, float Corner) WorkshopPerformance(long build,
            CostaBuildExtras.SetupProfile setup)
        {
            var mod = CostaBuildExtras.SetupModifiers(setup, IsBike);
            float aderencia = TireGripForBuild(build, 1f) * mod.Grip;
            float motorFrio = AccelerationForBuild(build) * mod.Accel *
                EntregaDoMotor(CostaBuildTuning.Option(build, TipoDeAcerto.Engine), 0f);
            float arranque = motorFrio * handling.PowerAt(0f) * Mathf.Lerp(.64f, 1f, Mathf.Clamp01(aderencia)) *
                mod.LowEndLaunch;
            return (SpeedForBuild(build) * mod.TopSpeed * 3.6f, arranque,
                BrakePowerForBuild(build) * mod.Brake * aderencia, CorneringForGrip(aderencia) * mod.Corner);
        }

        internal static int PerdaPercentualDaCondicao(CostaCondicaoVeicular.Estado estado) =>
            Mathf.RoundToInt((1f - Mathf.Clamp01(Mathf.Min(estado.Motor, estado.Velocidade))) * 100f);

        private float CorneringForGrip(float grip) =>
            ForcaEmCurva(IsBike, handling.Cornering, grip);
        internal float ReverseSpeed => IsBike ? 3f : 7f;
        internal float MaximumTurnRate => Mathf.Max(1, 155f * steeringStrength + Mathf.Abs(CombatSteerDrift));
        private float MaximumCurvature => YawPerMeter * steeringStrength;

        internal static float RollingYaw(float request, float distance, float curvature)
        {
            float limit = Mathf.Max(0f, distance) * curvature;
            return Mathf.Clamp(request, -limit, limit);
        }

        internal static float SettledYaw(float requested, float requestedDistance, float actualDistance) =>
            requestedDistance > 0f ? requested * Mathf.Clamp01(actualDistance / requestedDistance) : 0f;

        internal static float PlanarVehicleDistance(Vector3 movement) =>
            Mathf.Sqrt(movement.x * movement.x + movement.z * movement.z);

        internal static float TravelYawLimit(float yaw, Vector3 movement, float elapsed, float turnRate, float curvature)
        {
            float distance = PlanarVehicleDistance(movement);
            // A distância entre duas poses é a corda da curva. Em amostras
            // espaçadas, recupere o arco usando a diferença de direção.
            float halfAngle = Mathf.Min(Mathf.Abs(yaw), 180f) * (.5f * Mathf.Deg2Rad);
            if (halfAngle > .1f)
                distance *= halfAngle / Mathf.Sin(halfAngle);
            return Mathf.Min(turnRate * elapsed + 8f, .1f + distance * curvature * 1.05f);
        }

        internal bool ValidTravelYaw(float delta, Vector3 movement, float elapsed) =>
            Mathf.Abs(delta) <= TravelYawLimit(delta, movement, elapsed, MaximumTurnRate, MaximumCurvature);
        internal static int EncodeSpeed(float speed) => Mathf.RoundToInt(speed * 10f);
        internal static float DecodeSpeed(int speed) => speed / 10f;

        internal bool TryExit(Vector3 position, Quaternion rotation, int side, out Vector3 exit)
        {
            exit = position;
            if (side != -1 && side != 1)
                return false;

            var origem = Servico21(style) ? position + rotation * Vector3.forward * GetSeatLocalOffset(0).z : position;
            return TentarSaidaNaDirecao(origem, rotation * Vector3.right * (side * ExitOffset), out exit);
        }

        internal bool TentarSaidaNaDirecao(Vector3 posicao, Vector3 deslocamento, out Vector3 saida)
        {
            saida = posicao + deslocamento;
            bool estavaAtivo = body.enabled;
            body.enabled = false;
            try
            {
                if (!TentarPisoDaSaida(saida, out saida))
                    return false;
                Vector3 percurso = saida - posicao;
                float distancia = percurso.magnitude;
                if (!float.IsFinite(distancia) || distancia <= .001f) return false;
                // Projete a travessia até o chão confirmado, não na altura fixa do chassi.
                // A cápsula final já verifica pernas e cabeça; a varredura procura
                // obstáculos no trajeto apoiado, sem confundir o piso inclinado com muro.
                return !Physics.CapsuleCast(posicao + Vector3.up * .54f, posicao + Vector3.up * 1.46f,
                    .34f, percurso / distancia, distancia,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            finally
            {
                body.enabled = estavaAtivo;
            }
        }

        internal static bool TentarPisoDaSaida(Vector3 ponto, out Vector3 saida)
        {
            saida = ponto;
            int layers = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
            if (!Physics.Raycast(ponto + Vector3.up, Vector3.down, out RaycastHit piso, 1.45f, layers, triggers)
                    || piso.normal.y < .65f)
                return false;
            saida.y = piso.point.y + .03f;
            return !Physics.CheckCapsule(saida + Vector3.up * .38f, saida + Vector3.up * 1.46f, .34f, layers, triggers);
        }

        internal Vector3 SaidaDeEmergencia(Vector3 retorno)
        {
            if (TryBestExit(-1, out _, out Vector3 saida))
                return saida;

            Vector3 posicao = Root.position;
            Vector3 ponta = Root.forward * (BodyLength * .5f + .55f);
            if (TentarSaidaNaDirecao(posicao, ponta, out saida) ||
                TentarSaidaNaDirecao(posicao, -ponta, out saida))
                return saida;

            // Se não cabe uma evacuação ao redor do carro, use a zona de
            // retorno da partida. Não recoloque o personagem atrás de um muro.
            if (TentarPisoDaSaida(retorno, out saida)) return saida;
            for (int i = 0; i < 8; i++)
            {
                Vector3 deslocamento = Quaternion.Euler(0f, i * 45f, 0f) * Vector3.forward * 1.25f;
                if (TentarPisoDaSaida(retorno + deslocamento, out saida)) return saida;
            }
            // Mesmo com obstáculo no ponto inicial, não deixe o controle preso
            // ao veículo destruído. Use o mesmo retorno que ResetRun.
            return retorno;
        }

        internal bool TryBestExit(int preferredSide, out int side, out Vector3 exit) =>
            TryBestExit(Root.position, Root.rotation, preferredSide, out side, out exit);

        internal bool TryBestExit(Vector3 pos, Quaternion rotation, int preferredSide, out int side, out Vector3 exit)
        {
            side = preferredSide == 1 ? 1 : -1;
            bool first = TryExit(pos, rotation, side, out exit);
            if (!TryExit(pos, rotation, -side, out Vector3 other))
                return first;
            // Avalie as duas calçadas no rumo da pose validada. A raiz
            // desenhada no cliente ainda pode estar interpolando outra curva.
            Vector3 lado = rotation * Vector3.right * side;
            if (!first || ExitClearance(other, -lado) > ExitClearance(exit, lado) + .18f)
            {
                side = -side;
                exit = other;
            }
            return true;
        }

        private static float ExitClearance(Vector3 exit, Vector3 outwards)
        {
            int layers = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
            const float stepAside = .70f;
            bool hasGround = Physics.Raycast(exit + outwards * stepAside + Vector3.up * .5f, Vector3.down,
                out RaycastHit floor, .95f, layers, triggers) && floor.normal.y >= .65f;
            if (!hasGround)
                return 0f;
            return Physics.CapsuleCast(exit + Vector3.up * .38f, exit + Vector3.up * 1.46f,
                .34f, outwards, out RaycastHit hit, stepAside, layers, triggers) ? hit.distance : stepAside;
        }

        internal bool ValidNetworkTravel(Vector3 from, float fromYaw, Vector3 to, float toYaw, float currentSpeed, float proposedSpeed, bool allowLateralSlide = false)
        {
            Quaternion rotation = Quaternion.Euler(0, toYaw, 0);
            Vector3 movement = to - from;
            float distance = movement.magnitude;
            if (distance > 0.02f)
            {
                Vector3 direction = movement / distance;
                Vector3 heading = Quaternion.Euler(0, Mathf.LerpAngle(fromYaw, toYaw, 0.5f), 0) * Vector3.forward;
                float speed = Mathf.Abs(currentSpeed) > Mathf.Abs(proposedSpeed) ? currentSpeed : proposedSpeed;
                if ((!allowLateralSlide && Mathf.Abs(Vector3.Dot(direction, heading * Mathf.Sign(speed)) - 1f) * distance > 0.55f)
                    || SimulatedTravel(from, rotation, direction, distance) + .075f < distance ||
                    Mathf.Abs(Mathf.DeltaAngle(fromYaw, toYaw)) > .1f &&
                    !TrajetoLivre(from, to, Quaternion.Euler(0, fromYaw, 0), rotation))
                    return false;
            }

            bool wasEnabled = body.enabled;
            body.enabled = false;
            try
            {
                int total = Physics.OverlapBoxNonAlloc(to + rotation * body.center, MeiasDimensoes,
                    nearbyColliders, rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (total == nearbyColliders.Length) return false;
                // A saída gradual de uma sobreposição só é válida se reduzir
                // a penetração em cada obstáculo, sem criar novos contatos.
                for (int i = 0; i < total; i++)
                {
                    var outro = nearbyColliders[i];
                    var t = outro.transform;
                    if (!Physics.ComputePenetration(body, from, Quaternion.Euler(0, fromYaw, 0),
                        outro, t.position, t.rotation, out var normal, out float antes) ||
                        Vector3.Dot(movement, normal) <= 0 ||
                        Physics.ComputePenetration(body, to, rotation, outro, t.position, t.rotation,
                            out _, out float depois) && depois >= antes) return false;
                }
                return true;
            }
            finally
            {
                body.enabled = wasEnabled;
            }
        }

        internal void Reset() => RestaurarNaVaga(Home);

        internal float RumoDeOrigem => homeYaw;

        internal void RestaurarNaVaga(Vector3 posicao)
        {
            // Um reinício também encerra voo, grau e capotamento, mesmo que
            // o carro tenha sido restaurado sem ninguém entrar nele novamente.
            chassisPitch = chassisRoll = 0f;
            StopForBoarding();
            DriveObstacle = null;
            ImpactPoint = ImpactNormal = ImpactDirection = Vector3.zero;
            ImpactSpeed = ImpactNormalSpeed = 0f;
            pitRestante = 0f;
            pitDuracao = 0f;
            pitDirecao = Vector3.zero;
            pitImpulso = default;
            NitroCharge = 1;
            ResetCombat();
            ritmoLimpador = default;
            AtualizarPainel(0f);
            SetDamage(Vector2.zero);
            npcReactionsCache.Clear();
            RestaurarSuspensao();
            System.Array.Clear(wheelSpin, 0, wheelSpin.Length);
            for (int i = 0; i < wheels.Length; i++)
                posesDasRodas[i].Aplicar(wheels[i], null, Quaternion.identity);
            AjustarAtritoDePiso(null, 0f, 0f);
            Root.SetPositionAndRotation(posicao, Quaternion.Euler(0, homeYaw, 0));
            FollowPresentation();
            VerCabineDoTrafego(false);
            portaEsquerda = portaDireita = default;
            RecolherJanela(0, 0);
            RecolherJanela(1, 0);
            foreach (Transform door in doors)
                if (door != null)
                    door.localRotation = Quaternion.identity;
            portasParaFechar = 0;
        }

        // O resgate de missão não repara danos nem repõe combustível/nitro.
        internal bool RecolocarNaOrigem()
        {
            Quaternion rotacao = Quaternion.Euler(0f, homeYaw, 0f);
            if (Wrecked || !PodeRestaurarEm(Home, rotacao, null))
                return false;
            StopForBoarding();
            pitRestante = pitDuracao = 0f;
            Root.SetPositionAndRotation(Home, rotacao);
            FollowPresentation();
            RestaurarSuspensao();
            return true;
        }

        internal bool PodeRestaurarEm(Vector3 posicao, Quaternion rotacao, Collider jogador)
        {
            Vector3 centro = posicao + rotacao * body.center;
            Vector3 metade = MeiasDimensoes;
            int n = Physics.OverlapBoxNonAlloc(centro, metade, nearbyColliders, rotacao,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool livre = n < nearbyColliders.Length;
            for (int i = 0; i < n; i++)
            {
                var obstaculo = nearbyColliders[i];
                nearbyColliders[i] = null;
                if (obstaculo != body && obstaculo != jogador && !obstaculo.transform.IsChildOf(Root))
                    livre = false;
            }
            return livre;
        }

        internal float SimulatedTravel(Vector3 position, Quaternion rotation, Vector3 direction, float distance) =>
            SimulatedTravel(position, rotation, direction, distance, out _);

        internal float SimulatedTravel(Vector3 position, Quaternion rotation, Vector3 direction, float distance,
            out RaycastHit contato)
        {
            contato = default;
            bool enabled = body.enabled;
            body.enabled = false;
            try
            {
                Vector3 center = position + rotation * body.center;
                Vector3 halves = MeiasDimensoes;
                int overlaps = Physics.OverlapBoxNonAlloc(center, halves, nearbyColliders, rotation,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (overlaps == nearbyColliders.Length) return 0;
                for (int i = 0; i < overlaps; i++)
                {
                    Collider obstacle = nearbyColliders[i];
                    bool dentro = Physics.ComputePenetration(body, position, rotation, obstacle, obstacle.transform.position,
                        obstacle.transform.rotation, out Vector3 separation, out _);
                    if (dentro ? Vector3.Dot(direction, separation) < -.001f :
                        Vector3.Dot(direction, obstacle.ClosestPoint(center) - center) > .01f)
                        return 0;
                }
                if (Physics.BoxCast(center, halves, direction, out contato, rotation, distance + 0.07f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    return Mathf.Max(0, contato.distance - 0.07f);
                return distance;
            }
            finally
            {
                body.enabled = enabled;
            }
        }

        internal bool ApplyNetwork(Vector3 position, float yaw, float velocity, bool snap, float lean = 0,
            bool interpolado = false)
        {
            // Uma pose amostrada no tempo de apresentação já foi suavizada.
            float blend = snap || interpolado ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 15f);
            Root.GetPositionAndRotation(out Vector3 previous, out Quaternion previousRotation);
            Quaternion targetRotation = Quaternion.Euler(0, yaw, 0);
            if (!snap && previous.Equals(position) && previousRotation.Equals(targetRotation)
                && Mathf.Abs(velocity) <= .001f && Mathf.Abs(speed) <= .001f
                && Mathf.Abs(lean) <= .001f && Time.unscaledTime >= settleUntil)
                return false;
            Vector3 next = (position - previous).sqrMagnitude < 0.000001f
                ? position : Vector3.Lerp(previous, position, blend);
            Quaternion rotation = Quaternion.Angle(previousRotation, targetRotation) < 0.05f
                ? targetRotation : Quaternion.Slerp(previousRotation, targetRotation, blend);
            bool changed = !previous.Equals(next) || !previousRotation.Equals(rotation);
            if (changed)
            {
                Root.SetPositionAndRotation(next, rotation);
                if ((next - previous).sqrMagnitude > 16f) RestaurarSuspensao();
                if ((next - previous).sqrMagnitude < 4 && !previous.Equals(next))
                    SpinWheels(Vector3.Dot(next - previous, Root.forward));
            }
            float dt = Mathf.Max(Time.unscaledDeltaTime, .012f);
            float turnRate = Mathf.DeltaAngle(previousRotation.eulerAngles.y, rotation.eulerAngles.y) / dt;
            float acceleration = Mathf.Clamp((velocity - speed) / dt, -28, 15);
            RiscandoAoFrear = !snap && Mathf.Abs(velocity) > 7f &&
                acceleration * Mathf.Sign(velocity) < -12f;
            float rolling = Mathf.InverseLerp(.45f, 2.5f, Mathf.Abs(velocity));
            float inferredSteering = Mathf.Clamp(turnRate * Mathf.Sign(velocity) / 85f, -1f, 1f) * rolling;
            wheelVisualAngle = Mathf.Lerp(wheelVisualAngle, inferredSteering * 28f, 1f - Mathf.Exp(-12f * dt));
            if (snap || changed || Mathf.Abs(velocity) > .001f || Mathf.Abs(acceleration) > .001f || Mathf.Abs(lean) > .001f)
                settleUntil = Time.unscaledTime + .85f;
            speed = velocity;
            if (snap)
            {
                steeringInput = slip = 0f;
                Drifting = false;
                turbina = default;
            }
            AnimateChassis(dt, turnRate, acceleration, IsBike ? lean : null, sample: changed,
                corte: snap || (next - previous).sqrMagnitude > 16f);
            return changed;
        }

        internal bool FollowChaosHeight(float height, bool snap = false)
        {
            Vector3 position = Root.position;
            float next = snap || Mathf.Abs(position.y - height) < .012f ? height
                : Mathf.Lerp(position.y, height, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 24f));
            if (next == position.y)
                return false;
            position.y = next;
            Root.position = position;
            return true;
        }

        private CostaNpcReactions ResolveNpcReactions(Collider collider)
        {
            if (npcReactionsCache.TryGetValue(collider, out CostaNpcReactions npc))
                return npc;
            npc = collider.GetComponentInParent<CostaNpcReactions>();
            if (npcReactionsCache.Count >= 128)
                npcReactionsCache.Clear();
            npcReactionsCache[collider] = npc;
            return npc;
        }

        internal bool Drive(Vector2 input, bool braking, bool nitro = false, bool infiniteNitro = false,
            float elapsed = -1f, float nitroMultiplier = 1f, bool predicaoDeRede = false, bool acrobacias = false,
            CostaCondicaoVeicular.Estado condicao = default, int limitePasseio = 0)
        {
            PercorreuNoDrive = false;
            DriveObstacle = null;
            ImpactDirection = ImpactPoint = ImpactNormal = Vector3.zero;
            ImpactSpeed = ImpactNormalSpeed = 0f;
            float dt = elapsed < 0 ? Time.deltaTime : elapsed;
            if (!(dt > 0) || !float.IsFinite(dt) || !float.IsFinite(input.x) || !float.IsFinite(input.y))
                return false;
            dt = Mathf.Min(dt, .12f);
            if (!float.IsFinite(nitroMultiplier) || nitroMultiplier <= 0f) nitroMultiplier = 1f;
            int passos = Mathf.CeilToInt(dt / .02f);
            bool moveu = false;
            Collider obstaculo = null;
            Vector3 rumo = default, ponto = default, normal = default;
            float velocidadeDaBatida = 0f, impacto = 0f;
            for (int passo = 0; passo < passos; passo++)
            {
                DriveObstacle = null;
                ImpactSpeed = ImpactNormalSpeed = 0f;
                float fatia = dt / passos;
                bool plano = PassoDeConducao(input, braking, nitro, infiniteNitro, fatia, nitroMultiplier,
                    acrobacias, predicaoDeRede, condicao, predicaoDeRede?0:limitePasseio,
                    out float turno, out float aceleracao, out bool orientar, out bool amostrarPlano);
                moveu |= plano;
                bool vertical = acrobacias && SimularAcrobacias(input.x, fatia);
                if (vertical) PercorreuNoDrive = moveu = true;
                // Um único avanço da mola por subpasso, já na altura final da
                // rampa/pouso. O relógio mantém o limite de sondagens anterior.
                AnimateChassis(fatia, turno, aceleracao, null, sample: amostrarPlano || vertical, orientarRodas: orientar);
                if (DriveObstacle == null || obstaculo != null && ImpactNormalSpeed <= impacto) continue;
                obstaculo = DriveObstacle;
                velocidadeDaBatida = ImpactSpeed;
                impacto = ImpactNormalSpeed;
                rumo = ImpactDirection;
                ponto = ImpactPoint;
                normal = ImpactNormal;
            }
            DriveObstacle = obstaculo;
            ImpactSpeed = velocidadeDaBatida;
            ImpactNormalSpeed = impacto;
            ImpactDirection = rumo;
            ImpactPoint = ponto;
            ImpactNormal = normal;
            AtualizarDetalhesMecanicos(dt, braking ? 1f : 0f, Mathf.Max(0f, input.y), boosting || NitroActive);
            float saude01 = Wrecked ? 0f : FuelBurning ? 0.10f : Mathf.Clamp01(1f - Mathf.Max(frontDamage, rearDamage) * 0.85f);
            EstagioFumacaAtual = CostaAvariaVisual.EstagioDeFumaca(saude01);
            return moveu;
        }

        internal float IntegridadeVisual01 => Wrecked ? 0f : FuelBurning ? 0.10f : Mathf.Clamp01(1f - Mathf.Max(frontDamage, rearDamage) * 0.85f);

        private bool PassoDeConducao(Vector2 input, bool braking, bool nitro, bool infiniteNitro,
            float dt, float nitroMultiplier, bool acrobacias, bool predicaoDeRede, CostaCondicaoVeicular.Estado condicao,
            int limitePasseio, out float turnoVisual, out float aceleracaoVisual, out bool orientarRodas, out bool amostrarPlano)
        {
            turnoVisual = aceleracaoVisual = 0f;
            orientarRodas = true;
            amostrarPlano = false;
            if (acrobacias && capotadoHa > 0f)
            {
                input *= .16f;
                braking = true;
            }
            // O relógio do empurrão avança mesmo se uma barreira parar o carro.
            // Use só o trecho que ainda resta do impulso neste quadro.
            float pitK = CostaConducao.ConsumirImpulso(ref pitRestante, pitDuracao, dt);
            bool boosting = nitro && condicao.TemNitro && speed >= 0f && TireMask == 0 && !Wrecked && !braking && input.y > 0.1f
                && (infiniteNitro || HasNitro && NitroCharge > (NitroActive ? 0f : NitroThreshold));
            NitroActive = boosting;
            if (HasNitro && !infiniteNitro)
                NitroCharge = StepNitro(NitroCharge, boosting, dt * (boosting ? 1f / nitroMultiplier : nitroMultiplier));

            float before = speed;
            if (Wrecked)
            {
                Drifting = RiscandoAoFrear = false;
                turbina = default;
                speed = Mathf.MoveTowards(speed, 0f, BrakeAcceleration * dt);
                slip = 0f;
                aceleracaoVisual = (speed - before) / dt;
                orientarRodas = false;
                return false;
            }
            AtualizarContatoDosEixos(dt);
            var setupMod = CostaBuildExtras.SetupModifiers(Setup, IsBike);
            float effectiveTop = LimiteDosPneus(TireMask) * CombatTopSpeedFactor * condicao.Velocidade * setupMod.TopSpeed;
            if(limitePasseio!=0&&!braking)
                input.y=CostaControlesHud.PedalDePasseio(input.y,effectiveTop,limitePasseio,boosting);
            int nivelTurbo = condicao.TemNitro ? CostaBuildTuning.Option(appliedBuild, TipoDeAcerto.Engine) : 0;
            turbina.Avancar(nivelTurbo, speed, effectiveTop, input.y, braking, dt);
            float respostaDoMotor = input.y > 0f && speed >= 0f ? EntregaDoMotor(nivelTurbo, turbina.Pressao) : 1f;
            float launchSetup = setupMod.LowEndLaunch > 1f
                ? Mathf.Lerp(setupMod.LowEndLaunch, 1f, Mathf.Clamp01(Speed / Mathf.Max(6f, effectiveTop * 0.45f)))
                : 1f;
            float motorSetup = Mathf.Min(1f, setupMod.Accel * launchSetup);
            // Em Arrancada, o ganho de saída vem da tração extra (Grip) e resposta mais cheia
            // em baixa rotação, sem ultrapassar o teto nominal de aceleração do anfitrião.
            float gripEfetivo = TireGrip * CombatGripFactor * setupMod.Grip;
            int suspensaoAjustada = CostaBuildTuning.Option(appliedBuild, TipoDeAcerto.Suspension);
            var parametros = new ParametrosDeMarcha(effectiveTop,
                Acceleration * TracaoDanificada(TireMask) * respostaDoMotor * condicao.Motor * motorSetup,
                BrakePower * setupMod.Brake, steeringStrength, gripEfetivo, CombatSteerDrift, IsBike, TireMask != 0,
                RespostaDosAros(CostaBuildTuning.Option(appliedBuild, TipoDeAcerto.Wheels)) * setupMod.SteerResp,
                RecuperacaoDoAcerto(suspensaoAjustada) * setupMod.Recovery);
            float comandoDirecao = IsBike && grau > 0f ? input.x * Mathf.Lerp(1f, .80f, grau / 30f) : input.x;
            var marcha = Integrar(handling, balanco, parametros, pisoDosEixos, ref speed, ref steeringInput, ref slip,
                dt, comandoDirecao, input.y, braking, boosting, pitK, predicaoDeRede);
            Drifting = marcha.Derrapando;
            RiscandoAoFrear = marcha.Riscando;
            wheelVisualAngle = steeringInput * handling.WheelAngle *
                Mathf.Lerp(1f, .38f, Mathf.InverseLerp(2.5f, Mathf.Max(8f, effectiveTop), Speed));
            if (marcha.Distancia < .00001f)
            {
                aceleracaoVisual = (speed - before) / dt;
                return false;
            }

            bool bodyWasEnabled = body.enabled;
            body.enabled = false;
            try
            {
                // Não conte a despenetração como rolagem dos pneus, mas
                // informe ao chamador que a pose do colisor mudou.
                Root.GetPositionAndRotation(out Vector3 inicioDoPasso, out Quaternion initial);
                Vector3 origin = inicioDoPasso;
                bool encaixado = !PodeRestaurarEm(origin, initial, null);
                if (encaixado && CorrigirEncaixe(origin, initial, out Vector3 solto))
                {
                    Root.position = origin = solto;
                    speed *= .55f;
                    slip *= .45f;
                    encaixado = false;
                }
                float requestedDistance = marcha.Distancia;
                float requestedYaw = RollingYaw(marcha.Giro, requestedDistance, MaximumCurvature);
                if (pitK > 0f)
                    requestedYaw += pitImpulso.Giro * pitK * dt;
                Quaternion steering = initial * Quaternion.Euler(0, requestedYaw, 0);
                Vector3 center = origin + Vector3.up * body.center.y;
                Vector3 halves = MeiasDimensoes;
                if (!encaixado && requestedYaw != 0f && !TrajetoLivre(origin, origin, initial, steering))
                {
                    steering = initial;
                    requestedYaw = 0f;
                }

                // A corda do arco usa a direção média; não desloque o carro inteiro
                // já com o rumo final. A parada ainda percorre o último trecho.
                float rumo = requestedYaw == 0f ? marcha.DerivaMedia :
                    marcha.RumoMedio + (requestedYaw - marcha.Giro) * .5f;
                Quaternion bearing = Quaternion.Euler(0, rumo, 0) * initial;
                Vector3 direction = bearing * Vector3.forward * marcha.Sentido;
                // Uma sobreposição sem correção disponível só permite sair, nunca
                // avançar para o lado oposto de uma parede a partir do interior.
                if (encaixado)
                {
                    float livre = SimulatedTravel(origin, steering, direction, requestedDistance);
                    Vector3 destino = origin + direction * livre;
                    // Só mantém o giro se as quatro quinas já couberem fora da parede.
                    if (livre <= .001f || !PodeRestaurarEm(destino, steering, null))
                    {
                        steering = initial;
                        requestedYaw = 0f;
                        // A velocidade já pode ter zerado na frenagem, mas o
                        // último trecho ainda segue o sentido integrado.
                        direction = Quaternion.Euler(0, slip, 0) * initial * Vector3.forward * marcha.Sentido;
                        livre = SimulatedTravel(origin, initial, direction, requestedDistance);
                    }
                    requestedDistance = livre;
                }
                float distance = requestedDistance;
                Vector3 desvio = Vector3.zero;
                float velocidadeDeEntrada = Speed, velocidadeNaTangente = 0f;
                if (Physics.BoxCast(center, halves, direction, out RaycastHit hit, steering,
                    distance + CostaContatoDaRua.Margem, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    Collider primeiroColisor = hit.collider;
                    CostaNpcReactions hitNpc = ResolveNpcReactions(primeiroColisor);
                    CostaKnockdownProp knockdown = hitNpc == null && velocidadeDeEntrada >= 4.2f
                        ? primeiroColisor.GetComponentInParent<CostaKnockdownProp>() : null;
                    bool atravessavel = acrobacias && CostaRampas.EhRampa(primeiroColisor);
                    if (hitNpc != null && Speed >= 3.2f)
                    {
                        atravessavel = true;
                        Vector3 launch = direction * Speed * 1.2f + Vector3.up * Mathf.Clamp(Speed * 0.45f, 3.8f, 9.5f);
                        if (!hitNpc.IsReplica && hitNpc.Alive && !hitNpc.IsLaunched)
                        {
                            hitNpc.LaunchFromVehicle(launch, Speed * 5f);
                            speed *= .92f;
                        }
                    }
                    else if (knockdown != null && !knockdown.IsKnocked && Speed >= 4.2f)
                    {
                        knockdown.KnockDown(direction * Speed, hit.point);
                        atravessavel = knockdown.IsKnocked;
                        RegisterDamage(speed > 0, Speed * 0.35f);
                        speed *= 0.84f;
                    }
                    // O primeiro contato pode cair, mas uma parede logo atrás
                    // dele continua sólida. A segunda sondagem só é necessária
                    // quando houve esse tipo de contato.
                    if (!atravessavel || HaObstaculoAtras(center, halves, direction, steering, distance, ref hit))
                    {
                        bool avante = Vector3.Dot(direction, steering * Vector3.forward) >= 0f;
                        CostaContatoDaRua primeiro = ResolverContato(Speed, requestedDistance, direction, hit,
                            out Vector3 tangent);
                        distance = primeiro.Livre;
                        if (acrobacias && !IsBike && primeiro.Normal >= 16f &&
                            CostaDanoVeicular.ContatoConfirmado(hit.distance, hit.point.sqrMagnitude) &&
                            Mathf.Abs(Vector3.Dot(hit.normal, Root.right)) > .54f)
                            ComecarCapotamento(Mathf.Sign(Vector3.Dot(hit.normal, Root.right)));
                        float final = primeiro.Saida;
                        float intensidade = primeiro.Normal;
                        float distanciaDoImpacto = hit.distance;
                        Vector3 centroNaBatida = center + direction * hit.distance;
                        DriveObstacle = hit.collider;
                        ImpactDirection = direction;
                        ImpactPoint = hit.point;
                        ImpactNormal = hit.normal;
                        ImpactSpeed = Speed;
                        ImpactNormalSpeed = intensidade;
                        Vector3 rumoFinal = tangent;
                        if (primeiro.Desvio > .0001f && tangent.sqrMagnitude > .001f)
                        {
                            velocidadeNaTangente = primeiro.Saida;
                            Vector3 quina = center + direction * distance;
                            float livre = primeiro.Desvio;
                            if (Physics.BoxCast(quina, halves, tangent, out RaycastHit segundo, steering,
                                livre + CostaContatoDaRua.Margem, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            {
                                // Sem um terceiro avanço: o segundo contato decide
                                // a velocidade do quadro seguinte e pode ser a batida principal.
                                var colisao = ResolverContato(primeiro.Saida, livre, tangent, segundo, out rumoFinal);
                                livre = colisao.Livre;
                                final = colisao.Saida;
                                if (colisao.PredominaSobre(primeiro))
                                {
                                    DriveObstacle = segundo.collider;
                                    ImpactDirection = tangent;
                                    ImpactPoint = segundo.point;
                                    ImpactNormal = segundo.normal;
                                    ImpactSpeed = primeiro.Saida;
                                    ImpactNormalSpeed = intensidade = colisao.Normal;
                                    distanciaDoImpacto = segundo.distance;
                                    centroNaBatida = quina + tangent * segundo.distance;
                                }
                            }
                            desvio = tangent * livre;
                        }
                        if (hit.collider.name == "Perimeter seawall" && hit.normal.sqrMagnitude > .1f)
                        {
                            Vector3 contato = origin + direction * distance + desvio;
                            Vector3 livreDaBorda = contato + hit.normal.normalized * .065f;
                            if (PodeRestaurarEm(livreDaBorda, steering, null))
                                desvio += livreDaBorda - contato;
                        }

                        // Um contato já sobreposto pode vir sem ponto nem
                        // normal útil. Pare sem disparar efeitos na origem do mapa.
                        if (!CostaDanoVeicular.ContatoConfirmado(distanciaDoImpacto, ImpactPoint.sqrMagnitude))
                        {
                            DriveObstacle = null;
                            intensidade = ImpactSpeed = ImpactNormalSpeed = 0f;
                        }
                        if (intensidade > 4f)
                        {
                            // Classifique no referencial do chassi no instante do
                            // toque, não no ponto antes de percorrer o quadro.
                            Vector3 local = Quaternion.Inverse(steering) * (ImpactPoint - centroNaBatida);
                            RegisterDamage(Mathf.Abs(local.z) > .23f ? local.z > 0f : avante,
                                intensidade, CostaAvariaVisual.Lado(local.x, collisionSize.x));
                        }
                        speed = avante ? final : -final;
                        if (final < 3.5f)
                        {
                            slip = 0f;
                            Drifting = false;
                        }
                        else
                        {
                            // Um roçar acompanha a parede em vez de repetir a
                            // mesma batida a cada quadro. Nunca inverte a marcha.
                            Vector3 local = Quaternion.Inverse(steering) * (avante ? rumoFinal : -rumoFinal);
                            float ajuste = local.z > .01f ? Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg : 0f;
                            float limite = IsBike ? 6f : 8f;
                            slip = Mathf.Clamp(ajuste, -limite, limite);
                        }
                    }
                }

                // Consulte a trajetória que o carro de fato percorreu. Não
                // prolongue a caixa além do fim nem atravesse a quina na diagonal.
                VarrerContatoComAtores(center, halves, steering, direction, distance, velocidadeDeEntrada);
                if (desvio.sqrMagnitude > .000001f)
                    VarrerContatoComAtores(center + direction * distance, halves, steering,
                        desvio.normalized, desvio.magnitude, velocidadeNaTangente);

                Root.position += direction * distance + desvio;
                if (pitK > 0f)
                {
                    float lateralDist = Mathf.Abs(pitImpulso.Lateral) * pitK * dt;
                    Root.GetPositionAndRotation(out Vector3 antesDoPit, out Quaternion rumoDoPit);
                    float safeLateral = SimulatedTravel(antesDoPit, rumoDoPit, pitDirecao, lateralDist);
                    Root.position += pitDirecao * safeLateral;
                }
                // Releia o resultado aplicado, não o deslocamento pedido. Daqui
                // em diante só muda a rotação, salvo a volta imediata à origem.
                Vector3 posicaoFinal = Root.position;
                Vector3 movement = posicaoFinal - origin;
                float actualDistance = PlanarVehicleDistance(movement);
                // Rodas esterçam mesmo paradas, mas só aplicar a rotação do
                // chassi depois do avanço confirmado pela colisão.
                float appliedYaw = SettledYaw(requestedYaw, requestedDistance, actualDistance);
                if (Mathf.Abs(appliedYaw) > .0001f)
                {
                    if (distance == requestedDistance && Mathf.Abs(appliedYaw - requestedYaw) < .0001f)
                        Root.rotation = steering;
                    else
                    {
                        Quaternion settled = initial * Quaternion.Euler(0, appliedYaw, 0);
                        if (!Physics.CheckBox(posicaoFinal + Vector3.up * body.center.y, halves, settled,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            Root.rotation = settled;
                    }
                }
                Quaternion rotacaoFinal = Root.rotation;
                if (actualDistance > 0f && !PodeRestaurarEm(posicaoFinal, rotacaoFinal, null) &&
                    PodeRestaurarEm(origin, initial, null))
                {
                    Root.SetPositionAndRotation(origin, initial);
                    StopForBoarding();
                    return !origin.Equals(inicioDoPasso);
                }
                if (actualDistance > 0f)
                    SpinWheels(Vector3.Dot(movement, rotacaoFinal * Vector3.forward));
                amostrarPlano = actualDistance > 0f;
                turnoVisual = Mathf.DeltaAngle(initial.eulerAngles.y, rotacaoFinal.eulerAngles.y) / dt;
                aceleracaoVisual = Mathf.Clamp((speed - before) / dt, -34, 16);
                bool percorreu = actualDistance > 0f || !posicaoFinal.Equals(origin);
                PercorreuNoDrive |= percorreu;
                return percorreu || !posicaoFinal.Equals(inicioDoPasso);
            }
            finally
            {
                body.enabled = bodyWasEnabled;
            }
        }

        private static CostaContatoDaRua ResolverContato(float velocidade, float trecho, Vector3 rumo,
            RaycastHit contato, out Vector3 tangente)
        {
            if (contato.distance <= .00001f && contato.point.sqrMagnitude < .000001f)
            {
                tangente = Vector3.zero;
                return default;
            }
            Vector3 normal = contato.normal;
            normal.y = 0f;
            float projecao = normal.sqrMagnitude < .0001f ? -1f : Vector3.Dot(rumo, normal.normalized);
            tangente = Vector3.ProjectOnPlane(rumo, normal).normalized;
            var colisor = contato.collider;
            Vector3 velocidadeDoAlvo = Vector3.zero;
            if (colisor != null && donosDosColisores.TryGetValue(colisor, out var veiculo))
            {
                // O tráfego e os outros carros são cinemáticos e não possuem Rigidbody.
                Vector3 orientacao = Quaternion.Euler(0f, veiculo.slip, 0f) * veiculo.Root.forward;
                velocidadeDoAlvo = orientacao * veiculo.SignedSpeed;
            }
            else if (contato.rigidbody is { } rigido)
                velocidadeDoAlvo = rigido.GetPointVelocity(contato.point);
            return new CostaContatoDaRua(velocidade, trecho, contato.distance, projecao,
                Vector3.Dot(rumo, contato.normal), Vector3.Dot(velocidadeDoAlvo, contato.normal));
        }

        private void VarrerContatoComAtores(Vector3 centro, Vector3 metade, Quaternion rumo,
            Vector3 direcao, float distancia, float velocidade)
        {
            if (velocidade < 3.5f) return;
            int passos = CostaContatoDaRua.Amostras(distancia, metade.z);
            for (int i = 1; i <= passos; i++)
            {
                Vector3 ponto = centro + direcao * (distancia * i / passos);
                int n = Physics.OverlapBoxNonAlloc(ponto, metade, npcHitBuffer, rumo,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                for (int j = 0; j < n; j++)
                {
                    var colisor = npcHitBuffer[j];
                    npcHitBuffer[j] = null;
                    if (colisor == null) continue;
                    CostaNpcReactions npc = ResolveNpcReactions(colisor);
                    if (npc == null || npc.IsReplica || !npc.Alive || npc.IsLaunched) continue;
                    Vector3 impulso = direcao * velocidade * 1.2f + Vector3.up * Mathf.Clamp(velocidade * .45f, 3.8f, 9.5f);
                    npc.LaunchFromVehicle(impulso, velocidade * 5f);
                }
            }
        }

        private bool HaObstaculoAtras(Vector3 centro, Vector3 metades, Vector3 rumo, Quaternion rotacao,
            float alcance, ref RaycastHit hit)
        {
            var primeiro = hit.collider;
            int n = Physics.BoxCastNonAlloc(centro, metades, rumo, contacts, rotacao, alcance + .07f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // NonAlloc não garante ordem nem o contato mais próximo se o buffer lotar.
            if (n == contacts.Length) return true;
            float maisPerto = float.PositiveInfinity;
            for (int i = 0; i < n; ++i)
            {
                var contato = contacts[i];
                if (contato.collider == null || contato.collider == primeiro || contato.distance >= maisPerto)
                    continue;
                hit = contato;
                maisPerto = contato.distance;
            }
            return float.IsFinite(maisPerto);
        }

        private float grau;
        private CostaRampas.Voo vooDaRampa;
        internal bool PousoPendente { get; private set; }
        private float tombo, sentidoDoTombo, capotadoHa;
        internal bool AcrobaciaPendente => PousoPendente || sentidoDoTombo != 0f;
        internal float GrauVisual { get; private set; }

        internal void ApresentarAcrobacias(float arfagem, float giro, float empinada) =>
            shell.localRotation = AtualizarInclinacao(arfagem, giro, empinada);

        private Quaternion AtualizarInclinacao(float arfagem, float giro, float empinada)
        {
            GrauVisual = empinada;
            return Quaternion.Euler(chassisPitch + arfagem - empinada, 0f, chassisRoll + giro);
        }

        private bool SimularAcrobacias(float direcao, float dt)
        {
            Vector3 posicao = Root.position;
            float y = vooDaRampa.Passo(posicao, dt, out float impacto);
            // A rampa é analítica, mas o trajeto vertical também precisa
            // respeitar lajes, passarelas e o teto dos túneis no modo local.
            float curso = Mathf.Abs(y - posicao.y);
            bool apoiado = false;
            if (curso > 0f)
            {
                float sinal = Mathf.Sign(y - posicao.y);
                float livre = SimulatedTravel(posicao, Root.rotation, Vector3.up * sinal, curso);
                if (livre < curso)
                {
                    y = posicao.y + sinal * livre;
                    apoiado = sinal < 0f;
                    vooDaRampa.Colidir(sinal, ref impacto);
                }
            }
            PousoPendente = !apoiado && !vooDaRampa.NaRampa && y > .001f;
            if (impacto > 5f) RegisterDamage(true, impacto * 2f);
            // Slip é a magnitude para som e efeitos. Só a deriva assinada
            // distingue pousos espelhados ao decidir o lado do capotamento.
            if (!IsBike && impacto > 8f && Slip > 7f) ComecarCapotamento(Mathf.Sign(slip));

            if (!IsBike && sentidoDoTombo == 0f && Speed > 30f && Mathf.Abs(direcao) > .90f && Mathf.Abs(Slip) > 14f)
                ComecarCapotamento(Mathf.Sign(direcao));
            if (sentidoDoTombo != 0f)
            {
                if (tombo < 180f)
                    tombo = Mathf.MoveTowards(tombo, 180f, dt * 210f);
                else
                {
                    capotadoHa += dt;
                    speed = Mathf.MoveTowards(speed, 0f, 22f * dt);
                    if (!Wrecked && !FuelBurning && Mathf.Abs(direcao) > .65f && Speed < 1f)
                    {
                        tombo = 0f;
                        sentidoDoTombo = 0f;
                        capotadoHa = 0f;
                    }
                }
            }
            if (Mathf.Approximately(posicao.y, y)) return false;
            posicao.y = y;
            Root.position = posicao;
            return true;
        }

        private void ComecarCapotamento(float sentido)
        {
            if (sentidoDoTombo == 0f && !Wrecked)
                sentidoDoTombo = sentido;
        }

        internal void AtualizarGrau(bool solicitado, float dt)
        {
            if (!IsBike) return;
            float alvo = solicitado && SignedSpeed > 3f && !Wrecked ? 30f : 0f;
            grau = Mathf.MoveTowards(grau, alvo, 110f * dt);
        }

        private void AnimateChassis(float dt, float turn, float acceleration, float? bikeLean,
            bool sample, bool corte = false, bool orientarRodas = true)
        {
            if (sample && Time.unscaledTime >= nextGroundSample)
            {
                novaAmostra = true;
                nextGroundSample = Time.unscaledTime + CostaConducao.IntervaloDoPiso(Speed, Application.isMobilePlatform);
                Vector3 escala = shell.localScale;
                float altura = Root.position.y;
                apoioDePneu = null;
                float pisoMaisAlto = float.NegativeInfinity;
                for (int i = 0; i < wheels.Length; i++)
                {
                    // Root não oscila junto com a carroceria; a escala é aplicada uma só vez.
                    Vector3 wheel = Root.TransformPoint(Vector3.Scale(wheelRest[i], escala));
                    float offset = -.095f;
                    decliveDoPiso[i] = Vector3.zero;
                    contatoDeRoda[i] = null;
                    // As rampas do jogo ficam em Ignore Raycast para não
                    // bloquear os varrimentos do carro. Só sondamos essa layer
                    // perto delas e aceitamos exclusivamente seu colisor ativo.
                    int consultas = CostaRampas.Altura(wheel, out _) ? 2 : 1;
                    for (int consulta = 0; consulta < consultas; consulta++)
                    {
                        int mascara = consulta == 0 ? Physics.DefaultRaycastLayers : 1 << 2;
                        int n = Physics.RaycastNonAlloc(wheel + Vector3.up * .38f, Vector3.down, contacts, 1.02f,
                            mascara, QueryTriggerInteraction.Ignore);
                        int fimDosContatos = Mathf.Min(n, contacts.Length);
                        for (int j = 0; j < fimDosContatos; j++)
                        {
                            RaycastHit hit = contacts[j];
                            Vector3 normal = hit.normal;
                            if (normal.y < .65f) continue;
                            Vector3 ponto = hit.point;
                            float h = ponto.y - altura;
                            bool mudaRoda = h >= offset;
                            // Piso abaixo do alcance não sustenta o carro.
                            bool mudaApoio = h >= -.095f && ponto.y > pisoMaisAlto;
                            if (!mudaRoda && !mudaApoio) continue;
                            Collider colisor = hit.collider;
                            if (OwnsCollider(colisor) || (consulta == 1 && !CostaRampas.EhRampa(colisor)))
                                continue;
                            if (mudaRoda)
                            {
                                offset = h;
                                contatoDeRoda[i] = colisor;
                                pontoDoPiso[i] = ponto;
                                decliveDoPiso[i] = normal / normal.y;
                            }
                            if (mudaApoio)
                            {
                                apoioDePneu = colisor;
                                pontoDePneu = ponto;
                                pisoMaisAlto = ponto.y;
                            }
                        }
                    }
                    suspensao[i].Piso = Mathf.Clamp(offset, -.095f, .17f);
                }
            }

            float lateral = Mathf.Clamp(turn * speed * Mathf.Deg2Rad, -14, 14);
            float front = 0, rear = 0, left = 0, right = 0, mean = 0;
            int nivelDeSuspensao = CostaBuildTuning.Option(appliedBuild, TipoDeAcerto.Suspension);
            float springRate = 115f * handling.Spring * CostaBuildTuning.Spring(appliedBuild);
            float damping = 15f * handling.Damping * (1f + .16f * Mathf.InverseLerp(16f, 38f, Speed)) *
                AmortecimentoDoAcerto(nivelDeSuspensao);
            float rolagem = handling.BodyRoll * RolagemDoAcerto(nivelDeSuspensao);
            float desnivelFrontal = 0f, desnivelTraseiro = 0f;
            if (!IsBike)
                for (int i = 0; i < wheels.Length; i++)
                {
                    float lado = wheelRest[i].x > 0f ? 1f : -1f;
                    if (wheelRest[i].z > 0f) desnivelFrontal += suspensao[i].Piso * lado;
                    else desnivelTraseiro += suspensao[i].Piso * lado;
                }
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 rest = wheelRest[i];
                float eixo = rest.z > 0f ? 1f : -1f;
                // Acelerar levanta a frente, frear comprime a dianteira.
                float transferencia = CostaConducao.Transferencia(eixo, acceleration, rolagem);
                float lado = IsBike ? 0f : Mathf.Sign(rest.x);
                float cargaLateral = lado * lateral * .0036f;
                ref var mola = ref suspensao[i];
                float piso = balanco.Apoio(mola.Piso, lado, rest.z > 0f ? desnivelFrontal : desnivelTraseiro);
                float target = piso + transferencia + cargaLateral +
                    (rest.z < 0 && NitroActive ? .058f : 0f);
                float suporteDoEixo = (IsBike ? 1f : rest.z > 0f && style == Style.Kombi ? 1.16f : 1.03f)
                    * (1f - .22f * (rest.z > 0f ? frontDamage : rearDamage));
                CostaMolaNumerica.Avancar(ref mola.Curso, ref mola.Velocidade, target, dt,
                    springRate * suporteDoEixo, damping, progressiva: true);
                mean += mola.Curso;
                if (rest.z > 0) front += mola.Curso; else rear += mola.Curso;
                if (rest.x > 0) right += mola.Curso; else left += mola.Curso;
            }
            float alpha = 1 - Mathf.Exp(-dt * 9f);
            chassisPitch = Mathf.Lerp(chassisPitch, CostaConducao.Arfagem(rear - front, acceleration), alpha);
            float roll = IsBike ? bikeLean ?? Mathf.Clamp(-lateral * 1.95f, -25, 25)
                : Mathf.Clamp(((right - left) * 12f + lateral * .16f) * rolagem, -10, 10);
            chassisRoll = Mathf.Lerp(chassisRoll, roll, alpha);
            float compressao = assentamento.Avancar(dt, speed, acceleration, springRate, damping,
                !corte && !IsBike && !PousoPendente && sentidoDoTombo == 0f && apoioDePneu != null);
            Quaternion inclinacao = AtualizarInclinacao(-Mathf.Clamp(vooDaRampa.Velocidade * 2.4f, -18f, 23f),
                tombo * sentidoDoTombo, grau);
            shell.SetLocalPositionAndRotation(Vector3.up * (mean / wheels.Length * .25f - compressao), inclinacao);
            ApoiarPneus(dt, orientarRodas);
        }

        // Lado só para a apresentação local. O livro, a autoridade da sala
        // e os veículos remotos continuam usando os dois valores originais.
        private int ladoFrontal, ladoTraseiro;
        internal int ExtrasMask { get; private set; }
        internal int ArmorLevel => CostaBuildExtras.GetArmor(ExtrasMask);
        internal bool BulletproofTires => CostaBuildExtras.HasBulletproofTires(ExtrasMask);
        internal int PlateHeat => CostaBuildExtras.GetPlateHeat(ExtrasMask);
        internal CostaBuildExtras.SetupProfile Setup => CostaBuildExtras.GetSetup(ExtrasMask);
        internal string PlateCode(int index) => CostaBuildExtras.GetPlateCode(ExtrasMask, index);

        internal void ApplyExtras(int extras) => ExtrasMask = extras;

        internal void RegisterDamage(bool front, float impact, int lado = 0)
        {
            float aumento = CostaDanoVeicular.Incremento(impact, CostaBuildExtras.DamageMultiplier(ExtrasMask));
            if (aumento <= 0f) return;
            float anterior = front ? frontDamage : rearDamage;
            float dano = Mathf.Min(1f, anterior + aumento);
            ref int ladoAtual = ref (front ? ref ladoFrontal : ref ladoTraseiro);
            int novoLado = CostaDanoVeicular.LadoDaAvaria(ladoAtual, lado, anterior, aumento);
            if (dano.Equals(anterior) && ladoAtual == novoLado) return;
            ladoAtual = novoLado;
            AplicarAvaria(front ? new Vector2(dano, rearDamage) : new Vector2(frontDamage, dano));
        }

        internal void SetDamage(Vector2 amount)
        {
            if (!float.IsFinite(amount.x) || !float.IsFinite(amount.y)) return;
            Vector2 limit = new(Mathf.Clamp01(amount.x), Mathf.Clamp01(amount.y));
            if (frontDamage.Equals(limit.x) && rearDamage.Equals(limit.y)) return;
            if (!frontDamage.Equals(limit.x)) ladoFrontal = 0;
            if (!rearDamage.Equals(limit.y)) ladoTraseiro = 0;
            AplicarAvaria(limit);
        }

        private void AplicarAvaria(Vector2 limit)
        {
            frontDamage = limit.x;
            rearDamage = limit.y;
            ApresentarFriso(frontPanel, frontRest, frisoFrontal, vincosFrontais, frontDamage, ladoFrontal, 1f);
            ApresentarFriso(rearPanel, rearRest, frisoTraseiro, vincosTraseiros, rearDamage, ladoTraseiro, -1f);
            if (lampsLevel >= 0 || nivelFreio != 0) AtualizarFarois();
            AtualizarEscalaDosParaChoques();
            AtualizarRetrovisoresDanificados();
        }

        private static void ApresentarFriso(Transform painel, Vector3 repouso, MeshFilter filtro,
            Mesh[] perfis, float dano, int lado, float eixo)
        {
            bool catalogado = perfis != null && filtro != null;
            if (catalogado)
            {
                Mesh forma = perfis[CostaAvariaVisual.Perfil(dano, lado)];
                if (filtro.sharedMesh != forma) filtro.sharedMesh = forma;
            }
            // A dobra local já desloca os vértices. Para motos e carrocerias
            // reservas a mesma intensidade move a peça inteira, sem trocar a malha.
            float curso = catalogado ? .028f : .115f;
            Vector3 posicao = repouso + new Vector3(-.035f * lado, -.025f, -curso * eixo) * dano;
            painel.SetLocalPositionAndRotation(posicao, Quaternion.Euler(12f * eixo * dano,
                (catalogado ? 2f : 7f) * lado * eixo * dano, -3f * lado * dano));
        }

        private void AtualizarEscalaDosParaChoques()
        {
            // Compor a escala paga na oficina com a avaria, em ambas as ordens.
            int nivel = CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.Bumper);
            Vector3 escalaDaOficina = new(1f + nivel * .035f, 1f + nivel * .30f, 1f + nivel * .22f);
            // Mobile quantiza o detalhe visual, sem alocar malhas nem refazer colisores.
            float dianteira = Application.isMobilePlatform ? Mathf.Round(frontDamage * 4f) * .25f : frontDamage;
            float traseira = Application.isMobilePlatform ? Mathf.Round(rearDamage * 4f) * .25f : rearDamage;
            frontPanel.localScale = Vector3.Scale(Vector3.Scale(frontEscalaInteira, escalaDaOficina),
                new Vector3(1f - .17f * dianteira, 1f - .07f * dianteira, 1f + .36f * dianteira));
            rearPanel.localScale = Vector3.Scale(Vector3.Scale(rearEscalaInteira, escalaDaOficina),
                new Vector3(1f - .12f * traseira, 1f - .09f * traseira, 1f + .29f * traseira));
        }

        internal static int NivelDasLuzes(float night)=>Mathf.RoundToInt(CostaClimaVisual.Unidade(night)*16);

        internal void SetRunningLights(float night)=>SetRunningLightsLevel(NivelDasLuzes(night));

        internal void SetRunningLightsLevel(int level)
        {
            if (level == lampsLevel)
                return;
            lampsLevel = level;
            AtualizarLuzPainel();
            AtualizarFarois();
        }

        private int nivelFreio, nivelDaChave, nivelDaParada;

        internal void DefinirLuzDeParada(int nivel)
        {
            nivel = Mathf.Clamp(nivel, 0, 3);
            if (nivelDaParada == nivel) return;
            nivelDaParada = nivel;
            AtualizarFarois();
        }

        internal void DefinirLuzDaChave(int nivel)
        {
            nivel = Mathf.Clamp(nivel,0,8);
            if (nivelDaChave == nivel) return;
            nivelDaChave = nivel;
            AtualizarFarois();
        }

        internal void IluminarFreio(float intensidade)
        {
            int nivel = Mathf.RoundToInt(CostaFluxoViario.LimitarBrilhoFreio(intensidade,
                CostaTvSettings.ReduzirClaroes) * 8f);
            if (nivel == nivelFreio) return;
            nivelFreio = nivel;
            AtualizarFarois(soTraseiras: true);
        }

        private void AtualizarFarois(bool soTraseiras = false)
        {
            Color farol = soTraseiras ? default : CostaLuzDetalhe.TomDoFarol(NivelDoFarol).Emissao;
            if (caminhoDasLentes.DeveEnviarOriginais())
            {
                foreach (var (renderer, tras, lateral, filete) in runningLights)
                {
                    if (soTraseiras && !tras || renderer == null) continue;
                    renderer.GetPropertyBlock(lampProperties);
                    AplicarLuzNaLente(lampProperties, lateral, tras, farol, filete);
                    renderer.SetPropertyBlock(lampProperties);
                    lampProperties.Clear();
                }
            }
            EsculturaFarois(soTraseiras, farol);
        }

        private void AplicarLuzNaLente(MaterialPropertyBlock bloco, float lateral, bool tras, Color farol, bool filete = false)
        {
            float emissao = CostaAvariaVisual.Emissao(tras ? rearDamage : frontDamage,
                tras ? ladoTraseiro : ladoFrontal, lateral);
            float fatorIgnicao = tras ? 1f : farolIgnicaoAplicado;
            Color cor = tras ? new Color(.90f,.06f,.025f) : farol;
            Color luz = cor * (Mathf.Max(0, lampsLevel) / 16f * 1.8f * emissao * fatorIgnicao);
            // A segunda intensidade é visível também de dia. A mesma avaria
            // atenua o sinal de freio e a luz de posição da peça atingida.
            if (tras && nivelFreio > 0)
                luz += new Color(1.02f, .195f, .075f, 0f) * (nivelFreio * .125f * emissao);
            if (nivelDaChave > 0)
                luz += (tras ? new Color(.91f,.16f,.04f) : new Color(.92f,.74f,.51f)) *
                    (nivelDaChave * .12f * emissao);
            if (nivelDaParada > 0)
                luz += new Color(.93f, .46f, .045f, 0f) * (nivelDaParada * .16f * emissao);
            bloco.SetColor(lampEmissionId, filete ? CostaLuzDetalhe.EmissaoDoFilete(luz, tras) : luz);
        }

        private void AtualizarLuzPainel()
        {
            if (luzPainel == null) return;
            Color cor = CostaBuildTuning.Option(appliedBuild, CostaBuildTuning.Part.CabinLight) switch
            {
                1 => new(1f, .36f, .08f),
                2 => new(.08f, .54f, 1f),
                3 => new(.76f, .19f, .95f),
                _ => new(.14f, .83f, .64f)
            };
            lampProperties.SetColor(lampEmissionId, cor * (.42f + Mathf.Max(0, lampsLevel) * .065f));
            luzPainel.SetPropertyBlock(lampProperties);
            if (estadoEscultura?.Mostrador is Renderer painelHd)
            {
                painelHd.SetPropertyBlock(lampProperties);
                estadoEscultura.LedPonteiro.SetPropertyBlock(lampProperties);
            }
            lampProperties.Clear();
        }

        // A rolagem pode chegar antes do novo esterço (rede) ou depois
        // da colisão (local). Envie só a pose final para os Transforms.
        private void SpinWheels(float distance)
        {
            float giro = distance * Mathf.Rad2Deg / shell.localScale.z;
            for (int i = 0; i < wheels.Length; i++)
                wheelSpin[i] = Mathf.Repeat(wheelSpin[i] + giro / RaioDaRoda(i), 360f);
        }

        // Uma pose por subpasso. Pneus iguais giram juntos, mas uma avaria
        // ou reparo pode separar seus ângulos. Nunca aproxime o giro por eixo.
        private struct GiroDasRodas
        {
            private readonly Quaternion frente;
            private Quaternion giro;
            private float angulo;

            internal GiroDasRodas(Quaternion frente, float inicial)
            {
                this.frente = frente;
                angulo = inicial;
                giro = Quaternion.Euler(inicial, 0f, 0f);
            }

            internal Quaternion Proxima(float atual, bool dianteira)
            {
                if (angulo != atual)
                {
                    angulo = atual;
                    giro = Quaternion.Euler(angulo, 0f, 0f);
                }
                return (dianteira ? frente : Quaternion.identity) * giro;
            }
        }

        // A pinça gira com o cubo ao esterçar e acompanha a suspensão, mas
        // não acompanha o giro axial do disco. Não altera física/collider.
        private void PosarPincaDaReserva(int i, Vector3 centro)
        {
            if (pincasDaReserva == null || pincasDaReserva[i] == null) return;
            Quaternion direcao = wheelRest[i].z > 0f ? estercoDasPincas : Quaternion.identity;
            ref var anterior = ref poseDasPincas[i];
            if (anterior.Valida && anterior.Centro.Equals(centro) && anterior.Direcao.Equals(direcao)) return;
            anterior = (centro, direcao, true);
            Vector3 offset = new(Mathf.Sign(wheelRest[i].x) * .148f, .10f, -.12f);
            pincasDaReserva[i].SetLocalPositionAndRotation(centro + direcao * offset, direcao);
        }

        private GiroDasRodas PosarVolante()
        {
            Quaternion frente = Quaternion.Euler(0f, wheelVisualAngle, 0f);
            estercoDasPincas = frente;
            if (steeringPivot != null)
                steeringPivot.localRotation = IsBike ? frente : Quaternion.Euler(0f, 0f, -wheelVisualAngle * 2.9f);
            return wheelSpin == null ? default : new GiroDasRodas(frente, wheelSpin[0]);
        }

        private void PoseSteering()
        {
            GiroDasRodas giro = PosarVolante();
            if (wheelSpin == null)
                return;
            for (int i = 0; i < wheels.Length; i++)
            {
                posesDasRodas[i].Aplicar(wheels[i], null, giro.Proxima(wheelSpin[i], wheelRest[i].z > 0f));
                if (pincasDaReserva != null) PosarPincaDaReserva(i, posesDasRodas[i].Posicao);
            }
        }

        private static GameObject Part(HarborBlockout art, Transform parent, PrimitiveType type, string name,
            Vector3 center, Vector3 size, Color color, float z = 0)
        {
            var finish = name switch
            {
                "Tire" => HarborBlockout.Finish.Rubber,
                "Door skin" => HarborBlockout.Finish.Paint,
                "Alloy rim" or "Alloy spoke" or "Brake rotor" or "Engine" or "Door handle" => HarborBlockout.Finish.Metal,
                _ => HarborBlockout.Finish.Standard
            };
            GameObject part = art.Part(parent, type, name, center, size, color, finish: finish);
            part.transform.localRotation = Quaternion.Euler(0, 0, z);
            return part;
        }
    }
}
