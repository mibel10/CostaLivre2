using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        internal enum Style { Sedan, Compact, Executive, Super, Track, StreetBike, Cruiser, Kombi, Voluta, Vertice, Arraia, Vento, Duna, Samba }

        internal const float BrakeAcceleration = 20f;
        internal const float NitroSpeedMultiplier = 1.32f;
        internal const float NitroAccelerationMultiplier = 1.48f;
        internal const float NitroThreshold = .04f;
        internal readonly Transform Root;
        private readonly Transform shell;
        private readonly Style style;
        private bool BespokeSuper => style is Style.Voluta or Style.Vertice or Style.Arraia;
        private bool IsSportsBody => style is Style.Super or Style.Track or Style.Vento || BespokeSuper;
        private bool HasTrackHardware => style is Style.Track or Style.Vertice or Style.Arraia;
        private readonly float topSpeed;
        private readonly float engine;
        private readonly float steeringStrength;
        private readonly Handling handling;

        private readonly struct Handling
        {
            internal readonly float SteeringResponse, FastSteer, Cornering, Recovery, Coast, Brakes;
            internal readonly float Launch, Midrange, HighGear, Spring, Damping, BodyRoll, WheelAngle;
            internal Handling(float response, float fastSteer, float cornering, float recovery, float coast, float brakes,
                float launch, float midrange, float highGear, float spring, float damping, float bodyRoll, float wheelAngle)
            {
                SteeringResponse = response;
                FastSteer = fastSteer;
                Cornering = cornering;
                Recovery = recovery;
                Coast = coast;
                Brakes = brakes;
                Launch = launch;
                Midrange = midrange;
                HighGear = highGear;
                Spring = spring;
                Damping = damping;
                BodyRoll = bodyRoll;
                WheelAngle = wheelAngle;
            }

            internal float PowerAt(float speedFraction)
            {
                float speed = Mathf.Clamp01(speedFraction);
                return speed < .46f
                    ? Mathf.Lerp(Launch, Midrange, speed * (1f / .46f))
                    : Mathf.Lerp(Midrange, HighGear, (speed - .46f) * (1f / .54f));
            }
        }

        private static Handling CategoryHandling(Style vehicleStyle) => vehicleStyle switch
        {
            Style.Voluta => new(25f, 86f, 1.14f, 1.20f, 4.3f, 1.16f, .91f, 1.18f, .90f, 1.17f, 1.10f, .79f, 29f),
            Style.Vento => new(23f, 52f, 1.48f, 1.38f, 5.1f, 1.88f, 1.18f, 1.28f, 1.14f, 1.39f, 1.29f, .49f, 26f),
            Style.Duna => new(15f, 71f, .92f, .98f, 4.0f, .95f, 1.18f, 1.02f, .82f, .86f, 1.08f, 1.18f, 31f),
            Style.Samba => new(18f, 80f, .97f, .91f, 4.3f, 1.01f, 1.08f, 1.05f, .93f, .97f, .96f, 1.07f, 29f),
            Style.Arraia => new(20f, 67f, 1.28f, 1.01f, 4.7f, 1.31f, 1.04f, 1.24f, 1.06f, 1.37f, 1.23f, .57f, 27f),
            Style.Vertice => new(17f, 72f, 1.24f, .88f, 4.9f, 1.27f, 1.14f, 1.07f, .96f, 1.34f, 1.20f, .62f, 25f),
            Style.Compact => new(23f, 78f, 1f, 1.15f, 4.7f, 1.02f, 1.14f, 1f, .77f, .96f, 1.01f, 1.10f, 33f),
            Style.Kombi => new(11f, 65f, .81f, .76f, 3.6f, .81f, .88f, 1.04f, .76f, .80f, .96f, 1.36f, 30f),
            Style.Executive => new(14f, 80f, .94f, .87f, 3.8f, .94f, .97f, 1.07f, .97f, .82f, 1.18f, .93f, 27f),
            Style.Super => new(17f, 78f, 1.07f, .91f, 4f, 1.11f, .98f, 1.12f, .88f, 1.13f, 1.10f, .76f, 28f),
            Style.Track => new(22f, 81f, 1.18f, 1.16f, 4.8f, 1.19f, 1.10f, 1.10f, .94f, 1.29f, 1.18f, .69f, 26f),
            Style.StreetBike => new(23f, 73f, 1.04f, .97f, 3.8f, .96f, 1.10f, 1.10f, .92f, 1.08f, 1.06f, 1f, 30f),
            Style.Cruiser => new(15f, 68f, .90f, .84f, 3.5f, .89f, 1.17f, .96f, .74f, .89f, .97f, 1f, 27f),
            _ => new(18f, 88f, 1f, 1f, 4.4f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 28f),
        };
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
        private float wheelVisualAngle;
        private readonly Transform[] doors = new Transform[2];
        private readonly float[] doorUpdated = new float[2];
        private readonly Vector3[] wheelRest;
        private readonly float[] springTravel;
        private readonly float[] springSpeed;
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
        private readonly float[] groundHeights;
        private readonly float[] wheelSpin;
        internal bool Drifting { get; private set; }
        internal bool RiscandoAoFrear { get; private set; }
        private readonly Renderer[] runningLights;
        private readonly MaterialPropertyBlock lampProperties = new();
        private int lampsLevel = -1;
        internal float Grip { get; set; } = 1;
        private Collider apoioDePneu;
        private Vector3 pontoDePneu;
        private float atualizaAtritoDePiso;
        private float atritoDePiso = 1f, atritoAlvo = 1f;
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
                atritoAlvo = atritoDePiso = 1f;
                atualizaAtritoDePiso = 0f;
                cargaDePo = .5f;
                AplicarPo(1);
                return;
            }
            if (pinturaDaRua != null && apoioDePneu != null)
                metrosDePo += Speed * Mathf.Clamp(dt, 0f, .25f);
            if (agora >= atualizaAtritoDePiso)
            {
                atualizaAtritoDePiso = agora + .19f;
                var piso = efeitos.SuperficieDaRoda(apoioDePneu, pontoDePneu);
                if (pinturaDaRua != null && metrosDePo > 0f)
                {
                    if (apoioDePneu != null)
                        cargaDePo = AcumuloDePo(cargaDePo, piso, metrosDePo, pinturaDaRua.FilmeDaRua);
                    AplicarPo(GraduarPo(cargaDePo, camadaDePo));
                }
                float baseDePiso = piso switch
                {
                    CostaAcousticScene.Floor.Sand => .68f,
                    CostaAcousticScene.Floor.Earth => .80f,
                    CostaAcousticScene.Floor.Grass => .77f,
                    CostaAcousticScene.Floor.Water => .71f,
                    _ => 1f
                };
                float categoria = style switch
                {
                    Style.Duna => .58f, // pneu misto: perde menos força na areia
                    Style.Kombi => .80f,
                    Style.Vento or Style.Arraia or Style.Vertice or Style.Track => 1.16f,
                    _ => 1f
                };
                atritoAlvo = 1f - (1f - baseDePiso) * categoria;
            }
            atritoDePiso = Mathf.Lerp(atritoDePiso, atritoAlvo, 1f - Mathf.Exp(-6f * dt));
        }
        internal float NitroCharge { get; private set; } = 1f;
        internal bool NitroActive { get; private set; }
        internal bool HasNitro => CostaBuildTuning.HasNitro(appliedBuild);
        internal float Slip => Mathf.Abs(slip);
        internal Vector2 Damage => new(frontDamage, rearDamage);
        internal float Speed => Mathf.Abs(speed);
        internal float SignedSpeed => speed;
        internal float DirecaoAtual => steeringInput;
        internal float BodyLength => collisionSize.z;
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
        internal bool IsBike => style == Style.StreetBike || style == Style.Cruiser;
        internal float ExitOffset => IsBike ? 0.91f : 1.64f;
        internal float RiderLean => Mathf.DeltaAngle(0, shell.localEulerAngles.z);
        internal Collider DriveObstacle { get; private set; }
        internal Vector3 ImpactDirection { get; private set; }
        internal Vector3 ImpactPoint { get; private set; }
        internal Vector3 ImpactNormal { get; private set; }
        internal float ImpactSpeed { get; private set; }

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
            this.style = style;
            handling = CategoryHandling(style);
            Root = new GameObject(service ? "Police cruiser" : style.ToString()).transform;
            Root.SetParent(parent, false);
            shell = new GameObject("Vehicle bodywork").transform;
            shell.SetParent(Root, false);
            Home = position;
            homeYaw = yaw;

            switch (style)
            {
                case Style.Voluta: topSpeed = 36; engine = 14.1f; steeringStrength = 1.16f; break;
                case Style.Vento: topSpeed = 60; engine = 22.5f; steeringStrength = 1.03f; break;
                case Style.Duna: topSpeed = 23; engine = 9.9f; steeringStrength = 1.02f; break;
                case Style.Samba: topSpeed = 29; engine = 11.4f; steeringStrength = 1.08f; break;
                case Style.Arraia: topSpeed = 43; engine = 15.8f; steeringStrength = .99f; break;
                case Style.Vertice: topSpeed = 40; engine = 15.4f; steeringStrength = 1.01f; break;
                case Style.Kombi: topSpeed = 13.5f; engine = 5.2f; steeringStrength = .95f; break;
                case Style.Super: topSpeed = 34; engine = 13; steeringStrength = 1.05f; break;
                case Style.Track: topSpeed = 39; engine = 15; steeringStrength = 1.04f; break;
                case Style.Compact: topSpeed = 20; engine = 8.8f; steeringStrength = 1.22f; break;
                case Style.Executive: topSpeed = 24; engine = 8.4f; steeringStrength = 1.02f; break;
                case Style.StreetBike: topSpeed = 38; engine = 22; steeringStrength = 1.45f; break;
                case Style.Cruiser: topSpeed = 29; engine = 16.5f; steeringStrength = 1.29f; break;
                default: topSpeed = 21; engine = 8; steeringStrength = 1.12f; break;
            }

            wheels = new Transform[IsBike ? 2 : 4];
            if (IsBike)
            {
                BuildBike(art, paint, !traffic);
                collisionSize = new Vector3(0.73f, 1.20f, 2.33f);
            }
            else
            {
                BuildCar(art, paint, service, !traffic && !preview, !traffic, entregaOrla);
                Vector3 scale = style == Style.Compact ? new Vector3(0.88f, 1.04f, 0.84f)
                    : style == Style.Executive ? new Vector3(1.03f, 1.04f, 1.12f) : Vector3.one;
                shell.localScale = scale;
                collisionSize = Vector3.Scale(new Vector3(2.06f, style == Style.Kombi ? 1.98f : style == Style.Duna ? 1.73f : style == Style.Vento ? 1.18f : 1.40f, 4.44f), scale);
            }

            wheelRest = new Vector3[wheels.Length];
            springTravel = new float[wheels.Length];
            springSpeed = new float[wheels.Length];
            groundHeights = new float[wheels.Length];
            wheelSpin = new float[wheels.Length];
            apoioVisual = new float[wheels.Length];
            pontoDoPiso = new Vector3[wheels.Length];
            decliveDoPiso = new Vector3[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
                wheelRest[i] = wheels[i].localPosition;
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
            Renderer[] renderers = shell.GetComponentsInChildren<Renderer>();
            SetupCustomization(art,!service && !traffic && style != Style.Kombi,paint,renderers);
            luzDeAvaria = art.MaterialNeon(new Color(1f, .42f, .08f));
            InitCombat(renderers);
            PrepararReflexos(art, renderers, traffic);
            if (portasDaOrla && !traffic && !preview) pinturaDaRua = art;
            runningLights = System.Array.FindAll(renderers, renderer => renderer.name is "Headlight" or "Headlamp" or "Tail light" or "Tail lamp");
            foreach (Renderer renderer in runningLights)
                renderer.sharedMaterial = art.RunningLightMaterial(renderer.sharedMaterial);

            var collision = new GameObject("Vehicle collision").transform;
            collision.SetParent(Root, false);
            body = collision.gameObject.AddComponent<BoxCollider>();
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
        }

        private void BuildCar(HarborBlockout art, Color paint, bool service, bool mirrors, bool detailed, bool entregaOrla)
        {
            Color rubber = new(0.075f, 0.078f, 0.081f);
            Color trim = new(0.16f, 0.18f, 0.20f);
            Color window = new(0.13f, 0.22f, 0.25f);
            var vidro = detailed ? HarborBlockout.Finish.VidroTransparente : HarborBlockout.Finish.Glass;
            bool super = IsSportsBody;
            if (BuildOrla(art, paint, entregaOrla ? new Color(.19f,.35f,.40f,.19f) : window, vidro, mirrors, detailed))
            {
                FinishCabin(art, service, detailed, entregaOrla, trim, super);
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
                        BuildWheelDetails(art, wheel, side, HasTrackHardware);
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
                        Part(art, shell, PrimitiveType.Cube, "DRL", new(side * .60f, .61f, 2.187f),
                            new(.30f, .028f, .016f), Color.white);
                        Part(art, shell, PrimitiveType.Cube, "Rear LED", new(side * .60f, .69f, -2.22f),
                            new(.35f, .026f, .016f), new Color(.90f, .10f, .08f));
                    }
                }
                Part(art, shell, PrimitiveType.Sphere, "Mirror", new(side * 0.87f, 1.06f, 0.61f),
                    new(0.24f, 0.11f, 0.18f), trim);
                if (mirrors)
                    art.Mirrors?.Install(shell, new Vector3(side * .895f, 1.06f, .506f),
                        new Vector3(side * .22f, .03f, -1), new Vector2(.205f, .086f), this);
            }

            if (style == Style.Executive || style == Style.Sedan)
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
                    float outlet = style == Style.Voluta ? .21f : style == Style.Vertice ? .67f : .60f;
                    AddExhaust(art, side * outlet, .34f, -2.23f, .12f);
                    if (super && !BespokeSuper)
                        AddExhaust(art, side * .76f, .34f, -2.23f, .12f);
                }
            }
            FinishCabin(art, service, detailed, entregaOrla, trim, super);
        }

        private void FinishCabin(HarborBlockout art, bool service, bool detailed, bool entregaOrla,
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
                MontarPainel(art);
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

        private void MontarVolante(HarborBlockout art, Color finish)
        {
            steeringPivot = new GameObject("Volante").transform;
            steeringPivot.SetParent(shell, false);
            steeringPivot.localPosition = new Vector3(-.48f,
                style == Style.Kombi ? 1.41f : style == Style.Duna ? 1.16f : style == Style.Samba ? .845f : IsSportsBody ? .775f : 1.01f,
                style == Style.Kombi ? 1.65f : style is Style.Samba or Style.Executive ? .595f : IsSportsBody ? .56f : .67f);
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
        private float faseLimpador;
        private Vector3 EspelhoInterno => style == Style.Kombi ? new(0, 1.71f, 1.77f) :
            style == Style.Duna ? new(0, 1.55f, .55f) : IsSportsBody ? new(0, 1.01f, .24f) : new(0, 1.31f, .38f);

        private void MontarPainel(HarborBlockout art)
        {
            Vector3 painel = steeringPivot.localPosition + new Vector3(.11f, .012f, .09f);
            Color preto = new(.042f, .052f, .065f);
            Part(art, shell, PrimitiveType.Cube, "Painel", painel, new(.62f, .125f, .08f), preto);
            luzPainel = Part(art, shell, PrimitiveType.Cube, "Instrumentos", painel + Vector3.back * .044f,
                new(.46f, .058f, .008f), preto).GetComponent<Renderer>();
            luzPainel.sharedMaterial = art.RunningLightMaterial(luzPainel.sharedMaterial);
            indicador = Part(art, shell, PrimitiveType.Cube, "Velocímetro", painel + Vector3.back * .052f,
                new(.02f, .033f, .006f), Color.white).transform;
            Part(art, shell, PrimitiveType.Cube, "Retrovisor interno", EspelhoInterno,
                new(.215f, .065f, .028f), preto);
            bool kombi = style == Style.Kombi;
            float recuo = style == Style.Compact ? 1.75f : style == Style.Executive ? 1.4f : IsSportsBody ? 1.65f : 1.08f;
            if (style == Style.Duna) recuo = .93f;
            else if (style == Style.Vento) recuo = 2.45f;
            else if (style == Style.Samba) recuo = 1.55f;
            var vidro = new GameObject("Base do limpador").transform;
            vidro.SetParent(shell, false);
            vidro.localPosition = style == Style.Duna ? new(.12f, 1.086f, 1.07f) :
                style == Style.Vento ? new(.12f, .73f, 1.30f) :
                style == Style.Samba ? new(.12f, .907f, .886f) : kombi ? new(.12f, 1.26f, 1.905f) :
                new(.12f, IsSportsBody ? .74f : .945f, style == Style.Executive ? .81f : IsSportsBody ? .82f : 1.02f);
            vidro.localRotation = Quaternion.Euler(kombi ? 0 : -Mathf.Atan(recuo) * Mathf.Rad2Deg, 0, 0);
            limpador = Part(art, vidro, PrimitiveType.Cube, "Palheta", Vector3.zero,
                new(.54f, .017f, .014f), preto).transform;
            AtualizarPainel(0f);
        }

        internal void AtualizarPainel(float chuva)
        {
            if (limpador == null)
                return;
            bool ativo = chuva > .06f && (GlassMask & 1) == 0 && !Wrecked;
            faseLimpador = ativo ? Mathf.Repeat(faseLimpador + Time.deltaTime * (3f + chuva * 6f), 2f * Mathf.PI) : 0f;
            limpador.localRotation = Quaternion.Euler(0, 0, -4f - 51f * (1f - Mathf.Cos(faseLimpador)));
            limpador.localPosition = limpador.localRotation * Vector3.left * .29f;
            float velocidade = Mathf.Clamp01(Speed / Mathf.Max(1f, TopSpeed));
            indicador.localPosition = luzPainel.transform.localPosition + new Vector3(.42f * velocidade - .21f, 0, -.008f);
        }

        internal Pose OlhoDaCabine()
        {
            Vector3 olho = steeringPivot.localPosition + (CabineBaixa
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
            float grip = IsBike ? .26f : .134f;
            left = steeringPivot.TransformPoint(new Vector3(-grip, IsBike ? 0f : .04f, 0f));
            right = steeringPivot.TransformPoint(new Vector3(grip, IsBike ? 0f : .04f, 0f));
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

        private static void BuildWheelDetails(HarborBlockout art, Transform wheel, int side, bool track)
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
            Part(art, wheel.parent, PrimitiveType.Cube, "Brake caliper",
                wheel.localPosition + new Vector3(side * .148f, .10f, -.12f), new(.034f, .12f, .075f),
                track ? new Color(.79f, .08f, .05f) : new Color(.22f, .24f, .26f));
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
            if (MotoDoAtelie(art, paint, detailed)) return;
            bool cruiser = style == Style.Cruiser;
            Color rubber = new(0.067f, 0.073f, 0.076f);
            Color engineColor = new(0.27f, 0.29f, 0.30f);
            float axle = cruiser ? 0.91f : 0.83f;
            for (int i = 0; i < wheels.Length; i++)
            {
                Transform wheel = new GameObject("Motorcycle wheel").transform;
                wheel.SetParent(shell, false);
                wheel.localPosition = new Vector3(0, 0.34f, i == 0 ? -axle : axle);
                wheels[i] = wheel;
                Part(art, wheel, PrimitiveType.Cylinder, "Tire", Vector3.zero, new(0.68f, 0.092f, 0.68f), rubber, 90);
                Part(art, wheel, PrimitiveType.Cylinder, "Brake rotor", Vector3.zero, new(0.45f, 0.100f, 0.45f), engineColor, 90);
            }

            if (cruiser)
            {
                art.FinishedModel(shell, "Tank and fairing", paint, HarborBlockout.Finish.Paint,
                    new(-.20f, .11f, .66f, .77f), new(.14f, .24f, .61f, .95f),
                    new(.39f, .22f, .61f, .99f), new(.61f, .095f, .67f, .81f));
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
            open = Mathf.Clamp01(open) * (1f - .22f * Mathf.Max(frontDamage, rearDamage));
            door.localRotation = style == Style.Arraia
                ? Quaternion.Euler(64f * open, -side * 18f * Mathf.SmoothStep(0f,1f,open), 0f)
                : Quaternion.Euler(0f, -side * 62f * open, 0f);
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
            for (int i = 0; i < doors.Length; i++)
                if (doors[i] != null && Time.unscaledTime - doorUpdated[i] > 0.08f
                    && doors[i].localRotation != Quaternion.identity)
                {
                    doors[i].localRotation = Quaternion.RotateTowards(doors[i].localRotation, Quaternion.identity,
                        300f * Time.unscaledDeltaTime);
                    RecolherJanela(i, Quaternion.Angle(doors[i].localRotation, Quaternion.identity) / 62f);
                }
        }

        internal bool TryBoard(Vector3 from, Vector3 position, Quaternion rotation, out int side, out Vector3 step)
        {
            side = Vector3.Dot(from - position, rotation * Vector3.right) < 0 ? -1 : 1;
            Vector3 handHeight = Vector3.up * 0.65f;
            return TryExit(position, rotation, side, out step)
                && !Physics.Linecast(from + handHeight, step + handHeight,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        internal bool OwnsCollider(Collider collider) => collider == body;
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
            grau = 0f;
            vooDaRampa = default;
            tombo = sentidoDoTombo = capotadoHa = 0f;
            speed = slip = steeringInput = wheelVisualAngle = 0;
            PoseSteering();
            NitroActive = false;
        }

        internal float TopSpeed => SpeedForBuild(appliedBuild);
        internal float Acceleration => AccelerationForBuild(appliedBuild);
        private float SpeedForBuild(long build) => topSpeed * CostaBuildTuning.Gearbox(build);
        private float AccelerationForBuild(long build) => engine * CostaBuildTuning.Engine(build);

        // Valores de referência em piso seco, sem dano nem nitro, usando a física de condução.
        internal (float Kmh, float Accel, float Brake, float Corner) WorkshopPerformance(long build)
        {
            float aderencia = TireGripForBuild(build, 1f);
            return (SpeedForBuild(build) * 3.6f, AccelerationForBuild(build) * Mathf.Lerp(.64f, 1f, aderencia),
                BrakePowerForBuild(build) * aderencia, CorneringForGrip(aderencia));
        }

        private float CorneringForGrip(float grip) =>
            Mathf.LerpUnclamped(3.6f, IsBike ? 11.5f : 9.2f, grip) * handling.Cornering;
        internal float ReverseSpeed => IsBike ? 3f : 7f;
        private const float YawPerMeter = 23f;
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

            Vector3 offset = rotation * Vector3.right * (side * ExitOffset);
            exit += offset;
            int layers = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
            bool wasEnabled = body.enabled;
            body.enabled = false;
            try
            {
                if (Physics.CapsuleCast(position + Vector3.up * 0.38f, position + Vector3.up * 1.46f,
                        0.34f, offset.normalized, offset.magnitude, layers, triggers)
                    || !Physics.Raycast(exit + Vector3.up, Vector3.down, out RaycastHit ground, 1.45f, layers, triggers)
                    || ground.normal.y < 0.65f)
                    return false;

                exit.y = ground.point.y + 0.03f;
                return !Physics.CheckCapsule(exit + Vector3.up * 0.38f, exit + Vector3.up * 1.46f,
                    0.34f, layers, triggers);
            }
            finally
            {
                body.enabled = wasEnabled;
            }
        }

        internal bool TryBestExit(int preferredSide, out int side, out Vector3 exit) =>
            TryBestExit(Root.position, Root.rotation, preferredSide, out side, out exit);

        internal bool TryBestExit(Vector3 pos, Quaternion rotation, int preferredSide, out int side, out Vector3 exit)
        {
            side = preferredSide == 1 ? 1 : -1;
            bool first = TryExit(pos, rotation, side, out exit);
            if (!TryExit(pos, rotation, -side, out Vector3 other))
                return first;
            if (!first || ExitClearance(other, -side) > ExitClearance(exit, side) + .18f)
            {
                side = -side;
                exit = other;
            }
            return true;
        }

        private float ExitClearance(Vector3 exit, int side)
        {
            Vector3 outwards = Root.right * side;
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
            speed = slip = steeringInput = chassisPitch = chassisRoll = wheelVisualAngle = 0;
            Drifting = false;
            RiscandoAoFrear = false;
            DriveObstacle = null;
            ImpactSpeed = 0f;
            pitRestante = 0f;
            pitDuracao = 0f;
            pitDirecao = Vector3.zero;
            pitImpulso = default;
            PoseSteering();
            NitroCharge = 1;
            NitroActive = false;
            ResetCombat();
            SetDamage(Vector2.zero);
            npcReactionsCache.Clear();
            RestaurarSuspensao();
            System.Array.Clear(wheelSpin, 0, wheelSpin.Length);
            for (int i = 0; i < wheels.Length; i++)
                wheels[i].localRotation = Quaternion.identity;
            AjustarAtritoDePiso(null, 0f, 0f);
            Root.SetPositionAndRotation(posicao, Quaternion.Euler(0, homeYaw, 0));
            FollowPresentation();
            VerCabineDoTrafego(false);
            RecolherJanela(0, 0);
            RecolherJanela(1, 0);
            foreach (Transform door in doors)
                if (door != null)
                    door.localRotation = Quaternion.identity;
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
            Vector3 previous = Root.position;
            Quaternion previousRotation = Root.rotation;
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
            PoseSteering();
            if (snap || changed || Mathf.Abs(velocity) > .001f || Mathf.Abs(acceleration) > .001f || Mathf.Abs(lean) > .001f)
                settleUntil = Time.unscaledTime + .85f;
            speed = velocity;
            if (snap)
            {
                steeringInput = slip = 0f;
                Drifting = false;
            }
            AnimateChassis(dt, turnRate, acceleration, IsBike ? lean : null, sample: changed);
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

        internal bool Drive(Vector2 input, bool braking, bool nitro = false, bool infiniteNitro = false, float elapsed = -1f, float nitroMultiplier = 1f, bool acrobacias = false)
        {
            DriveObstacle = null;
            ImpactSpeed = 0f;
            float dt = elapsed < 0 ? Time.deltaTime : elapsed;
            if (!(dt > 0) || !float.IsFinite(dt) || !float.IsFinite(input.x) || !float.IsFinite(input.y))
                return false;
            dt = Mathf.Min(dt, .12f);
            int passos = Mathf.CeilToInt(dt / .02f);
            bool moveu = false;
            Collider obstaculo = null;
            Vector3 rumo = default, ponto = default, normal = default;
            float impacto = 0f;
            for (int passo = 0; passo < passos; passo++)
            {
                DriveObstacle = null;
                ImpactSpeed = 0f;
                float fatia = dt / passos;
                moveu |= PassoDeConducao(input, braking, nitro, infiniteNitro, fatia, nitroMultiplier, acrobacias);
                if (acrobacias) moveu |= SimularAcrobacias(input.x, fatia);
                if (DriveObstacle == null || obstaculo != null && ImpactSpeed <= impacto) continue;
                obstaculo = DriveObstacle;
                impacto = ImpactSpeed;
                rumo = ImpactDirection;
                ponto = ImpactPoint;
                normal = ImpactNormal;
            }
            DriveObstacle = obstaculo;
            ImpactSpeed = impacto;
            if (obstaculo != null)
            {
                ImpactDirection = rumo;
                ImpactPoint = ponto;
                ImpactNormal = normal;
            }
            return moveu;
        }

        private bool PassoDeConducao(Vector2 input, bool braking, bool nitro, bool infiniteNitro,
            float dt, float nitroMultiplier, bool acrobacias)
        {
            if (acrobacias && capotadoHa > 0f)
            {
                input *= .16f;
                braking = true;
            }
            // O relógio do empurrão avança mesmo se uma barreira parar o carro.
            // Use só o trecho que ainda resta do impulso neste quadro.
            float pitK = CostaConducao.ConsumirImpulso(ref pitRestante, pitDuracao, dt);
            bool boosting = nitro && TireMask == 0 && !Wrecked && !braking && input.y > 0.1f
                && (infiniteNitro || HasNitro && NitroCharge > (NitroActive ? 0f : NitroThreshold));
            NitroActive = boosting;
            if (HasNitro && !infiniteNitro)
                NitroCharge = StepNitro(NitroCharge, boosting, dt * (boosting ? 1f / nitroMultiplier : nitroMultiplier));

            float before = speed;
            if (Wrecked)
            {
                Drifting = false;
                speed = Mathf.MoveTowards(speed, 0f, BrakeAcceleration * dt);
                slip = 0f;
                AnimateChassis(dt, 0f, (speed - before) / dt, null, false);
                return false;
            }
            float effectiveGrip = TireGrip * CombatGripFactor * atritoDePiso;
            if (pitK > 0f) effectiveGrip *= Mathf.Lerp(1f, .35f, pitK);
            float effectiveTop = LimiteDosPneus(TireMask) * CombatTopSpeedFactor;
            float top = boosting ? effectiveTop * NitroSpeedMultiplier : effectiveTop;
            float request = Mathf.Clamp(input.x, -1, 1);
            if (pitK > 0f) request *= 1f - .8f * pitK;
            float throttle = Mathf.Abs(input.y) > .03f ? Mathf.Clamp(input.y, -1f, 1f) : 0f;
            if (IsBike && grau > 0f) request *= Mathf.Lerp(1f, .80f, grau / 30f);
            bool handbrakeDrift = braking && speed > 7f && Mathf.Abs(request) > .12f && input.y >= -0.2f;
            float target = braking ? 0 : throttle >= 0 ? top * throttle : ReverseSpeed * throttle;
            bool changingDirection = target * speed < 0 && Speed > .045f;
            if (changingDirection)
                target = 0;
            // A mesma curva determinística alimenta a condução local e a validação do anfitrião.
            float power = throttle > 0f ? handling.PowerAt(Speed / Mathf.Max(top, 1f)) : 1f;
            float accelBase = Acceleration * TracaoDanificada(TireMask) * power * (boosting ? NitroAccelerationMultiplier : 1f);
            // O pneu já em deriva tem menos tração para acelerar. O freio de
            // mão dissipa velocidade em vez de sustentar uma curva indefinida.
            float acceleration = handbrakeDrift ? CostaConducao.PerdaEmDeriva(slip, effectiveGrip, handling.Recovery)
                : braking || changingDirection ? BrakePower * effectiveGrip
                : throttle != 0f ? accelBase * Mathf.Lerp(.64f, 1f, effectiveGrip) *
                    CostaConducao.Tracao(slip, effectiveGrip, handling.Recovery) : handling.Coast;
            speed = Mathf.MoveTowards(speed, target, acceleration * dt);
            if (TireMask != 0) speed = Mathf.Clamp(speed, -Mathf.Min(ReverseSpeed, top), top);
            float y = Root.eulerAngles.y;
            float steeringResponse = handling.SteeringResponse * (request * steeringInput < 0f ? 1.45f : 1f);
            steeringInput = Mathf.Lerp(steeringInput, request, 1f - Mathf.Exp(-dt * steeringResponse));
            // Feedback de baixa velocidade continua no volante. Em alta a roda usa
            // um ângulo menor, consistente com a curva do chassi e sem girar o carro parado.
            wheelVisualAngle = steeringInput * handling.WheelAngle *
                Mathf.Lerp(1f, .38f, Mathf.InverseLerp(2.5f, Mathf.Max(8f, effectiveTop), Speed));
            PoseSteering();
            float steer = steeringInput * Mathf.Sign(speed)
                * Mathf.Lerp(145f, handling.FastSteer, Speed / Mathf.Max(1f, effectiveTop)) * steeringStrength
                + CombatSteerDrift * Mathf.Clamp01(Speed / 6f);
            // Progressively soften full-lock steering only on the solo flagship;
            // keep parking response and intentional handbrake drifts intact.
            if (style == Style.Vento && !handbrakeDrift)
            {
                float highSpeed = Mathf.InverseLerp(16f, 60f, Speed);
                float limit = Mathf.Lerp(155f, 22f, Mathf.Sqrt(highSpeed));
                steer = Mathf.Clamp(steer, -limit, limit);
            }
            float available = CorneringForGrip(effectiveGrip) *
                CostaConducao.ReservaLateral((speed - before) / dt, braking || changingDirection, handbrakeDrift);
            steer = CostaConducao.LimitarCurva(steer, Speed, available, handbrakeDrift);
            steer = RollingYaw(steer, Speed, MaximumCurvature);
            float cornerLoad = Mathf.Abs(steer) * Speed * Mathf.Deg2Rad;
            float excess = Mathf.Clamp01((cornerLoad - available) / 12f);
            float slipLimit = handbrakeDrift ? (IsBike ? 22f : 26f) : IsBike ? 8 : 13;
            float targetSlip = -Mathf.Sign(steer) * excess * slipLimit;
            if (Speed < 3)
                targetSlip = 0;
            slip = Mathf.Lerp(slip, targetSlip, 1 - Mathf.Exp(-dt * Mathf.Lerp(3.5f, 11f, effectiveGrip) * handling.Recovery));
            Drifting = handbrakeDrift && Mathf.Abs(slip) > 6f;
            RiscandoAoFrear = (braking || changingDirection) && Speed > 7f;
            if (handbrakeDrift)
                steer += -slip * .18f;
            steer *= 1 - .14f * excess;
            if (Speed < .04f)
            {
                AnimateChassis(dt, 0, (speed - before) / dt, null, false);
                return false;
            }

            bool bodyWasEnabled = body.enabled;
            body.enabled = false;
            try
            {
                Vector3 origin = Root.position;
                Quaternion initial = Root.rotation;
                bool encaixado = !PodeRestaurarEm(origin, initial, null);
                if (encaixado && CorrigirEncaixe(origin, initial, out Vector3 solto))
                {
                    Root.position = origin = solto;
                    speed *= .55f;
                    slip *= .45f;
                    encaixado = false;
                }
                float requestedDistance = Speed * dt;
                float requestedYaw = RollingYaw(steer * dt, requestedDistance, MaximumCurvature);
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

                Quaternion bearing = Quaternion.Euler(0, slip, 0) * steering;
                Vector3 direction = bearing * Vector3.forward * Mathf.Sign(speed);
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
                        direction = Quaternion.Euler(0, slip, 0) * initial * Vector3.forward * Mathf.Sign(speed);
                        livre = SimulatedTravel(origin, initial, direction, requestedDistance);
                    }
                    requestedDistance = livre;
                }
                float distance = requestedDistance;
                Vector3 desvio = Vector3.zero;
                if (Physics.BoxCast(center, halves, direction, out RaycastHit hit, steering,
                    distance + 0.07f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    CostaNpcReactions hitNpc = ResolveNpcReactions(hit.collider);
                    CostaKnockdownProp knockdown = hitNpc == null ? hit.collider.GetComponentInParent<CostaKnockdownProp>() : null;
                    bool atravessavel = acrobacias && CostaRampas.EhRampa(hit.collider);
                    if (hitNpc != null && Speed >= 3.2f)
                    {
                        atravessavel = true;
                        Vector3 launch = direction * Speed * 1.2f + Vector3.up * Mathf.Clamp(Speed * 0.45f, 3.8f, 9.5f);
                        hitNpc.LaunchFromVehicle(launch, Speed * 5f);
                        speed *= 0.92f;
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
                        if (DriveObstacle == null || Speed > ImpactSpeed)
                        {
                            DriveObstacle = hit.collider;
                            ImpactDirection = direction;
                            ImpactPoint = hit.point;
                            ImpactNormal = hit.normal;
                            ImpactSpeed = Speed;
                        }
                        distance = Mathf.Clamp(hit.distance - 0.07f, 0f, requestedDistance);
                        float impactoNormal = Mathf.Max(0f, -Vector3.Dot(direction, hit.normal)) * Speed;
                        if (acrobacias && !IsBike && impactoNormal >= 16f &&
                            Mathf.Abs(Vector3.Dot(hit.normal, Root.right)) > .54f)
                            ComecarCapotamento(Mathf.Sign(Vector3.Dot(hit.normal, Root.right)));
                        if (impactoNormal > 4f)
                        {
                            float localZ = Root.InverseTransformPoint(hit.point).z;
                            RegisterDamage(Mathf.Abs(localZ) > .23f ? localZ > 0f : speed > 0f, impactoNormal);
                        }
                        // Em vez de substituir todo o movimento por uma diagonal
                        // desde a origem, chegue ao contato e só então gaste a
                        // distância restante, em XZ. A rampa não levanta a raiz.
                        Vector3 normal = hit.normal;
                        normal.y = 0f;
                        float alinhamento = normal.sqrMagnitude < .0001f ? -1f :
                            Vector3.Dot(direction, normal.normalized);
                        float retencao = CostaConducao.RetencaoNaParede(alinhamento);
                        Vector3 tangent = Vector3.ProjectOnPlane(direction, normal);
                        if (retencao > .001f && tangent.sqrMagnitude > .001f)
                        {
                            tangent.Normalize();
                            float restante = CostaConducao.DesvioRestante(requestedDistance, distance, retencao);
                            float livre = restante;
                            if (restante > .0001f &&
                                Physics.BoxCast(center + direction * distance, halves, tangent, out RaycastHit segundo, steering,
                                    restante + .07f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                                livre = Mathf.Clamp(segundo.distance - .07f, 0f, restante);
                            desvio = tangent * livre;
                            speed *= retencao * (restante > .0001f ? livre / restante : 1f);
                            slip *= .45f;
                        }
                        else speed = slip = 0;
                        if (hit.collider.name == "Perimeter seawall" && normal.sqrMagnitude > .1f)
                        {
                            Vector3 contato = origin + direction * distance + desvio;
                            Vector3 livreDaBorda = contato + normal.normalized * .065f;
                            if (PodeRestaurarEm(livreDaBorda, steering, null))
                                desvio += livreDaBorda - contato;
                        }
                        if (Speed < 3.5f) Drifting = false;
                    }
                }

                if (Speed >= 3.5f)
                {
                    // Em frames longos, varre o trecho em subpassos para não perder
                    // pedestres ao lado do meio do caminho; Collide porque há NPCs
                    // com hitbox trigger (ex.: policiais), resolvidos pelo cache.
                    float meiaExtensao = halves.z + .15f;
                    float trecho = distance + desvio.magnitude;
                    int passos = trecho > meiaExtensao * 2f
                        ? Mathf.Min(8, Mathf.CeilToInt(trecho / meiaExtensao)) : 0;
                    for (int passo = 0; passo <= passos; passo++)
                    {
                        float fracao = passos > 0 ? passo / (float)passos : 1f;
                        float percorrido = trecho * fracao;
                        Vector3 sweepCenter = center + direction * Mathf.Min(percorrido, distance);
                        if (DriveObstacle == null) sweepCenter += direction * .35f;
                        else if (percorrido > distance)
                            sweepCenter += desvio * ((percorrido - distance) / (trecho - distance));
                        int hitCount = Physics.OverlapBoxNonAlloc(sweepCenter, halves + Vector3.one * 0.15f, npcHitBuffer, steering,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
                        for (int h = 0; h < Mathf.Min(hitCount, npcHitBuffer.Length); h++)
                        {
                            CostaNpcReactions npc = ResolveNpcReactions(npcHitBuffer[h]);
                            if (npc != null && npc.Alive && !npc.IsLaunched)
                            {
                                Vector3 launch = direction * Speed * 1.2f + Vector3.up * Mathf.Clamp(Speed * 0.45f, 3.8f, 9.5f);
                                npc.LaunchFromVehicle(launch, Speed * 5f);
                            }
                        }
                    }
                }

                Root.position += direction * distance + desvio;
                if (pitK > 0f)
                {
                    float lateralDist = Mathf.Abs(pitImpulso.Lateral) * pitK * dt;
                    float safeLateral = SimulatedTravel(Root.position, Root.rotation, pitDirecao, lateralDist);
                    Root.position += pitDirecao * safeLateral;
                }
                Vector3 movement = Root.position - origin;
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
                        if (!Physics.CheckBox(Root.position + Vector3.up * body.center.y, halves, settled,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            Root.rotation = settled;
                    }
                }
                if (actualDistance > 0f && !PodeRestaurarEm(Root.position, Root.rotation, null) &&
                    PodeRestaurarEm(origin, initial, null))
                {
                    Root.SetPositionAndRotation(origin, initial);
                    StopForBoarding();
                    return false;
                }
                if (actualDistance > 0f)
                    SpinWheels(Vector3.Dot(movement, Root.forward));
                AnimateChassis(dt, Mathf.DeltaAngle(y, Root.eulerAngles.y) / dt,
                    Mathf.Clamp((speed - before) / dt, -34, 16), null, sample: actualDistance > 0f);
                return actualDistance > 0f || !Root.position.Equals(origin);
            }
            finally
            {
                body.enabled = bodyWasEnabled;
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
        private float tombo, sentidoDoTombo, capotadoHa;
        internal float GrauVisual { get; private set; }

        internal void ApresentarAcrobacias(float arfagem, float giro, float empinada)
        {
            GrauVisual = empinada;
            shell.localRotation = Quaternion.Euler(chassisPitch + arfagem - empinada, 0f, chassisRoll + giro);
        }

        private bool SimularAcrobacias(float direcao, float dt)
        {
            Vector3 posicao = Root.position;
            float y = vooDaRampa.Passo(posicao, dt, out float impacto);
            if (impacto > 5f) RegisterDamage(true, impacto * 2f);
            if (!IsBike && impacto > 8f && Mathf.Abs(Slip) > 7f) ComecarCapotamento(Mathf.Sign(Slip));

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
                    if (capotadoHa >= 3f) AvaliarIncendioPorImpacto(28f);
                    if (capotadoHa < 3f && Mathf.Abs(direcao) > .65f && Speed < 1f)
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

        private void AnimateChassis(float dt, float turn, float acceleration, float? bikeLean, bool sample)
        {
            if (sample && Time.unscaledTime >= nextGroundSample)
            {
                nextGroundSample = Time.unscaledTime + CostaConducao.IntervaloDoPiso(Speed, Application.isMobilePlatform);
                apoioDePneu = null;
                float pisoMaisAlto = float.NegativeInfinity;
                for (int i = 0; i < wheels.Length; i++)
                {
                    // Root não oscila junto com a carroceria; a escala é aplicada uma só vez.
                    Vector3 wheel = Root.TransformPoint(Vector3.Scale(wheelRest[i], shell.localScale));
                    int n = Physics.RaycastNonAlloc(wheel + Vector3.up * .38f, Vector3.down, contacts, 1.02f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    float offset = -.095f;
                    decliveDoPiso[i] = Vector3.zero;
                    for (int j = 0; j < Mathf.Min(n, contacts.Length); j++)
                    {
                        RaycastHit hit = contacts[j];
                        if (OwnsCollider(hit.collider) || hit.normal.y < .65f)
                            continue;
                        float h = hit.point.y - Root.position.y;
                        if (h >= offset)
                        {
                            offset = h;
                            pontoDoPiso[i] = hit.point;
                            decliveDoPiso[i] = hit.normal / hit.normal.y;
                        }
                        if (hit.point.y > pisoMaisAlto)
                        {
                            apoioDePneu = hit.collider;
                            pontoDePneu = hit.point;
                            pisoMaisAlto = hit.point.y;
                        }
                    }
                    groundHeights[i] = Mathf.Clamp(offset, -.095f, .17f);
                }
            }

            float lateral = Mathf.Clamp(turn * Speed * Mathf.Deg2Rad, -14, 14);
            float front = 0, rear = 0, left = 0, right = 0, mean = 0;
            float springRate = 115f * handling.Spring * CostaBuildTuning.Spring(appliedBuild);
            float damping = 15f * handling.Damping;
            for (int i = 0; i < wheels.Length; i++)
            {
                Vector3 rest = wheelRest[i];
                float eixo = rest.z > 0f ? 1f : -1f;
                // Acelerar levanta a frente, frear comprime a dianteira.
                float transferencia = CostaConducao.Transferencia(eixo, acceleration, handling.BodyRoll);
                float cargaLateral = Mathf.Sign(rest.x) * lateral * .003f;
                float target = groundHeights[i] + transferencia + cargaLateral +
                    (rest.z < 0 && NitroActive ? .045f : 0f);
                float suporteDoEixo = (IsBike ? 1f : rest.z > 0f && style == Style.Kombi ? 1.16f : 1.03f)
                    * (1f - .22f * (rest.z > 0f ? frontDamage : rearDamage));
                CostaMolaNumerica.Avancar(ref springTravel[i], ref springSpeed[i], target, dt,
                    springRate * suporteDoEixo, damping * (1f + .16f * Mathf.InverseLerp(16f, 38f, Speed)));
                mean += springTravel[i];
                if (rest.z > 0) front += springTravel[i]; else rear += springTravel[i];
                if (rest.x > 0) right += springTravel[i]; else left += springTravel[i];
            }
            float alpha = 1 - Mathf.Exp(-dt * 9f);
            chassisPitch = Mathf.Lerp(chassisPitch, CostaConducao.Arfagem(rear - front, acceleration), alpha);
            float roll = IsBike ? bikeLean ?? Mathf.Clamp(-lateral * 1.85f, -24, 24)
                : Mathf.Clamp(((right - left) * 11 + lateral * .10f) * handling.BodyRoll, -8, 8);
            chassisRoll = Mathf.Lerp(chassisRoll, roll, alpha);
            shell.localPosition = Vector3.up * (mean / wheels.Length * .25f);
            ApresentarAcrobacias(-Mathf.Clamp(vooDaRampa.Velocidade * 2.4f, -18f, 23f), tombo * sentidoDoTombo, grau);
            ApoiarPneus(dt);
        }

        internal void RegisterDamage(bool front, float impact)
        {
            Vector2 amount = Damage;
            float increase = Mathf.InverseLerp(3.5f, 27, impact) * .66f;
            if (front) amount.x += increase; else amount.y += increase;
            SetDamage(amount);
        }

        internal void SetDamage(Vector2 amount)
        {
            Vector2 limit = new(Mathf.Clamp01(amount.x), Mathf.Clamp01(amount.y));
            if (Damage == limit)
                return;
            frontDamage = limit.x;
            rearDamage = limit.y;
            frontPanel.SetLocalPositionAndRotation(frontRest + new Vector3(.065f,.10f,-.18f) * frontDamage,
                Quaternion.Euler(18f * frontDamage, -10f * frontDamage, -9f * frontDamage));
            rearPanel.SetLocalPositionAndRotation(rearRest + new Vector3(-.07f,.07f,.16f) * rearDamage,
                Quaternion.Euler(-17f * rearDamage, 9f * rearDamage, 8f * rearDamage));
            AtualizarEscalaDosParaChoques();
            AtualizarRetrovisoresDanificados();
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

        internal void SetRunningLights(float night)
        {
            int level = Mathf.RoundToInt(night * 16);
            if (level == lampsLevel)
                return;
            lampsLevel = level;
            AtualizarLuzPainel();
            foreach (Renderer renderer in runningLights)
            {
                Color color = renderer.name.StartsWith("Tail", System.StringComparison.Ordinal)
                    ? new Color(.90f,.06f,.025f) : new Color(.91f,.79f,.58f);
                renderer.GetPropertyBlock(lampProperties);
                lampProperties.SetColor("_EmissionColor", color * (level / 16f * 1.8f));
                renderer.SetPropertyBlock(lampProperties);
                lampProperties.Clear();
            }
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
            lampProperties.SetColor("_EmissionColor", cor * (.42f + Mathf.Max(0, lampsLevel) * .065f));
            luzPainel.SetPropertyBlock(lampProperties);
        }

        private void SpinWheels(float distance)
        {
            float giro = distance * Mathf.Rad2Deg / shell.localScale.z;
            for (int i = 0; i < wheels.Length; i++)
                wheelSpin[i] = Mathf.Repeat(wheelSpin[i] + giro / RaioDaRoda(i), 360f);
            PoseSteering();
        }

        private void PoseSteering()
        {
            if (steeringPivot != null)
                steeringPivot.localRotation = IsBike ? Quaternion.Euler(0f, wheelVisualAngle, 0f)
                    : Quaternion.Euler(0f, 0f, -wheelVisualAngle * 2.9f);
            if (wheelSpin == null)
                return;
            for (int i = 0; i < wheels.Length; i++)
            {
                bool frontWheel = wheelRest[i].z > 0f;
                wheels[i].localRotation = Quaternion.Euler(0f, frontWheel ? wheelVisualAngle : 0f, 0f)
                    * Quaternion.Euler(wheelSpin[i], 0f, 0f);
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
