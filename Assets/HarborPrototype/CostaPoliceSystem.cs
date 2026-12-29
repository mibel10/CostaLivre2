using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaPoliceSystem
    {
        internal sealed class Officer
        {
            internal HarborCharacter Character;
            internal NavMeshAgent Agent;
            internal CapsuleCollider Hitbox;
            internal GameObject Flash;
            internal Vector3 Post;
            internal int Health;
            internal int MaxHealth;
            internal CostaNpcReactions Reaction;
            // Fonte única de vida: a reação. Sem componente, vale a cópia local.
            // Lançado (morte só na aterrissagem) ainda conta como em voo: não revive.
            internal bool Vivo => Reaction != null ? Reaction.Alive : Health > 0;
            internal bool PodeVigiar => Vivo && Reaction?.IsLaunched != true &&
                Agent.isActiveAndEnabled && Agent.isOnNavMesh;
            internal int Ammo;
            internal int MagSize;
            internal float FireCooldown;
            internal float ReloadUntil;
            internal float FlashUntil;
            internal bool Elite;
            internal bool EmServico, Viu, PrioridadeDoTurno;
            internal float ConfirmarEm, ProximoCaminho;
            internal int PontoDeBusca, PassoDePatrulha;
            internal CostaVigiaDeslocamento Vigia;
        }

        private sealed class PatrolCar
        {
            internal Transform Root;
            internal GameObject[] Beacons;
            internal float Speed;
            internal bool Active, EmApoio;
            internal float TentarEm, ConfirmarEm, PlanejarEm;
            internal int Entrada, PassoBusca, UltimoFarol = -1;
            internal bool Sirene, TemDestino;
            internal FaseProcura FaseDaRota;
            internal Vector3 Destino, CentroDaRota;
            internal CostaManobraViatura Manobra;
            internal EstadoViatura Estado;
            internal int Lado;
            internal float RecuperarAte;
            internal bool Blindado, Desembarcando;
        }

        private readonly HarborBlockout art;
        private readonly CostaEffects effects;
        private readonly Transform root;
        private readonly Officer[] officers;
        private readonly PatrolCar[] patrolCars = new PatrolCar[CostaPerseguicaoRegras.MaxViaturas + 1];
        private readonly RaycastHit[] patrolObstacleHits = new RaycastHit[16];
        private readonly Collider[] patrolOverlaps = new Collider[16];
        internal System.Action<Vector3, RaycastHit> ContatoDeViatura;
        private readonly GameObject[] roadblocks = new GameObject[2];
        private Transform helicopter;
        private Transform heliRotor;
        private Light heliSpotlight;
        private AudioClip shotClip;

        private float nextAiTick, proximaVistoria;
        private CostaRondaDeBairro ronda;
        private CostaTurnoDaPatrulha turnoDeRotas;
        private Vector3 pontoDaVistoria;
        private Officer agenteDaVistoria;
        private CostaRastroPolicial rastro;
        private int nivelDoApoio, nivelPedido;
        private float apoioEm, proximoReforco, contatoAereoEm, proximoImpacto;
        private readonly Plane[] enquadramento = new Plane[6];
        private static readonly Vector3[] voltasDaBusca =
        {
            new(-5, 0, 0), new(0, 0, 6), new(6, 0, 0), new(0, 0, -7)
        };
        private CostaVehicle veiculoDescrito;
        private string descricaoBusca = "";
        private FaseProcura faseDoAviso;
        private int segundosDoAviso = -1;
        private bool idiomaDoAviso;
        private float heliSpotCos;
        private float heliSpotRangeSq;
        private static readonly Vector3 PatrolBoxHalfExtents = new(.96f, .60f, 2.175f);
        private static readonly Vector3 CentroPatrulha = Vector3.up * .79f;

        private static bool VagaDaViatura(Transform carro, Vector3 ponto, Quaternion rumo)
        {
            Vector3 escala = carro.lossyScale;
            return Physics.Raycast(ponto + Vector3.up * .38f, Vector3.down, out var chao, .82f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && chao.normal.y > .68f &&
                !Physics.CheckBox(ponto + CentroPatrulha * escala.y,
                    Vector3.Scale(PatrolBoxHalfExtents, escala), rumo,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void VirarViatura(Transform carro, Vector3 rumo, float graus)
        {
            Quaternion atual = carro.rotation;
            Quaternion proximo = Quaternion.RotateTowards(atual, Quaternion.LookRotation(rumo), graus);
            if (Quaternion.Angle(atual, proximo) <= .005f) return;
            Vector3 escala = carro.lossyScale;
            Vector3 ponto = carro.position;
            if (CostaVarredura.Livre(ponto, ponto, atual, proximo,
                CentroPatrulha * escala.y, Vector3.Scale(PatrolBoxHalfExtents, escala), carro,
                patrolOverlaps, patrolObstacleHits))
                carro.rotation = proximo;
        }

        internal bool IdentificarViatura(Collider contato, out Vector3 velocidade, bool frear)
        {
            velocidade = default;
            foreach (var carro in patrolCars)
            {
                if (!carro.Active || !contato.transform.IsChildOf(carro.Root)) continue;
                velocidade = carro.Root.forward * carro.Speed;
                if (frear) carro.Speed = 0f;
                return true;
            }
            return false;
        }

        private const int MaxSirenesDesktop = 2;
        private const int MaxSirenesMobile = 2;
        private const float GanhoSirene = .22f;
        private readonly CostaSpatialAudio.Voice[] sirenes = new CostaSpatialAudio.Voice[MaxSirenesDesktop];
        private readonly int[] indicesSirene = new int[MaxSirenesDesktop];
        private readonly float[] distSirene = new float[MaxSirenesDesktop];
        private ResourceRequest sirenRequest;
        private AudioClip sirenClip;
        private bool sirenesSuspensas;
        // As vozes pedidas ocupam sempre o início do pool, inclusive quando
        // uma pausa do SO faz isPlaying retornar false antes da notificação.
        private int sirenesSolicitadas;

        internal Vector3 LastKnownPosition => rastro.Ponto;
        internal FaseProcura Fase => rastro.Fase(Time.time);
        internal CostaRastroPolicial Rastro => rastro;
        internal void PausarBusca(float intervalo)
        {
            rastro.DeslocarRelogio(intervalo);
            if (apoioEm > 0f)
                apoioEm += intervalo;
        }
        internal int DamageThisFrame { get; private set; }
        internal Vector3? DamageSource { get; private set; }
        internal float ArrestProgress { get; private set; }
        internal string StatusBanner { get; private set; } = "";

        internal void BuscarAlvoDeMira(ref CostaAssistenciaMira mira)
        {
            foreach (Officer policial in officers)
                if (policial.EmServico && policial.Vivo && policial.Agent.gameObject.activeInHierarchy)
                    mira.Considerar(policial.Hitbox);
        }

        private const float ArrestDistance = 1.85f;

        internal CostaPoliceSystem(HarborBlockout art, Transform parent, CostaEffects effects, Vector3[] posts)
        {
            this.art = art;
            this.effects = effects;
            root = new GameObject("Costa · resposta policial").transform;
            root.SetParent(parent, false);
            if (posts == null) posts = System.Array.Empty<Vector3>();
            officers = new Officer[Mathf.Max(16, posts.Length + 4)];
            for (int i = 0; i < officers.Length; i++)
                officers[i] = CreateOfficer(i, posts.Length > 0 ? (i < posts.Length ? posts[i] : posts[i % posts.Length]) : Vector3.zero, i >= posts.Length);

            BuildPatrolCars();
            BuildRoadblocks();
            BuildHelicopter();
            shotClip = HarborArsenal.MakeShot("Patrulha de Santa Luz", 0);
            if (effects?.WorldAudio != null)
            {
                for (int i = 0; i < sirenes.Length; i++)
                {
                    sirenes[i] = effects.WorldAudio.LoopVoice("Police siren " + (i + 1));
                    sirenes[i].UsarCurvaDaSirene();
                }
            }
            sirenRequest = Resources.LoadAsync<AudioClip>("Harbor/CityAudio/Siren");
        }

        private Officer CreateOfficer(int index, Vector3 post, bool elite)
        {
            Color tint = elite ? new Color(0.22f, 0.25f, 0.30f) : new Color(0.51f, 0.59f, 0.62f);
            HarborCharacter character = art.Person($"Police unit {index + 1}", root, post, tint);
            Transform model = character.Root;
            art.PoliceUniform(character, elite);

            NavMeshAgent agent = model.gameObject.AddComponent<NavMeshAgent>();
            agent.speed = elite ? 6.8f : 5.9f;
            agent.acceleration = 16f;
            agent.angularSpeed = 720f;
            agent.radius = 0.42f;
            agent.height = 1.8f;
            agent.stoppingDistance = 0.7f;

            CapsuleCollider hitbox = model.gameObject.AddComponent<CapsuleCollider>();
            hitbox.center = Vector3.up * 0.91f;
            hitbox.radius = 0.33f;
            hitbox.height = 1.82f;
            hitbox.isTrigger = true;

            GameObject flash = art.Part(model, PrimitiveType.Sphere, "Officer muzzle flash",
                new Vector3(0.16f, 1.32f, 0.48f), new Vector3(0.14f, 0.14f, 0.24f), HarborBlockout.Amber);
            flash.SetActive(false);

            CostaNpcReactions reactions = CostaNpcReactions.Attach(model.gameObject, character, elite ? 110f : 70f, 1f, false, false);
            if (reactions != null)
                reactions.ImmuneToIntimidation = true;
            if (elite)
                model.gameObject.SetActive(false);

            Officer officer = new Officer
            {
                Character = character, Agent = agent, Hitbox = hitbox, Flash = flash,
                Post = post, MaxHealth = elite ? 110 : 70, Health = elite ? 110 : 70,
                Reaction = reactions,
                MagSize = elite ? 14 : 8, Ammo = elite ? 14 : 8, Elite = elite
            };
            if (reactions != null)
                reactions.Died += () => OfficerDied(officer);
            return officer;
        }

        private static void OfficerDied(Officer o)
        {
            // Morte fora de TryHit (lançamento veicular, tiros do P2): a cópia
            // local acompanha e o oficial sai de serviço, sem reviver com HP cheio.
            o.Health = 0;
            o.EmServico = o.Viu = false;
            o.ConfirmarEm = o.ProximoCaminho = 0f;
            o.Flash.SetActive(false);
            o.Agent.gameObject.SetActive(false);
        }

        private void BuildPatrolCars()
        {
            for (int i = 0; i < patrolCars.Length; i++)
            {
                bool isArmored = i == patrolCars.Length - 1;
                GameObject car = new GameObject(isArmored ? "SWAT armored van" : $"Police cruiser {i + 1}");
                car.transform.SetParent(root, false);
                Color bodyColor = isArmored ? new Color(0.16f, 0.18f, 0.22f) : new Color(0.14f, 0.19f, 0.26f);
                Color cabinColor = isArmored ? new Color(0.16f, 0.18f, 0.22f) : new Color(0.88f, 0.90f, 0.92f);
                var chassi = art.Part(car.transform, PrimitiveType.Cube, "Cruiser body", new Vector3(0f, 0.55f, 0f),
                    new Vector3(1.92f, 0.72f, 4.35f), bodyColor, true);
                var cabine = art.Part(car.transform, PrimitiveType.Cube, "Cruiser cabin", new Vector3(0f, 1.12f, -0.15f),
                    new Vector3(1.62f, 0.54f, 2.15f), cabinColor, true);
                if (art.ExporSocorro(car.transform, isArmored ? "Forte" : "Patrulha", bodyColor))
                {
                    // A colisão original continua ativa e não depende da qualidade visual.
                    chassi.GetComponent<Renderer>().forceRenderingOff = true;
                    cabine.GetComponent<Renderer>().forceRenderingOff = true;
                }
                GameObject red = art.Part(car.transform, PrimitiveType.Cube, "Lightbar red",
                    new Vector3(-0.34f, 1.44f, -0.1f), new Vector3(0.42f, 0.12f, 0.25f), new Color(0.95f, 0.18f, 0.18f));
                GameObject blue = art.Part(car.transform, PrimitiveType.Cube, "Lightbar blue",
                    new Vector3(0.34f, 1.44f, -0.1f), new Vector3(0.42f, 0.12f, 0.25f), new Color(0.18f, 0.52f, 0.98f));
                if (isArmored)
                    car.transform.localScale = new Vector3(1.22f, 1.32f, 1.18f);
                car.SetActive(false);
                patrolCars[i] = new PatrolCar { Root = car.transform, Beacons = new[] { red, blue }, Blindado = isArmored };
            }
        }

        private void BuildRoadblocks()
        {
            Vector3[] positions = { new(-30f, 0f, 165f), new(-30f, 0f, 52f) };
            for (int i = 0; i < roadblocks.Length; i++)
            {
                GameObject block = new GameObject($"Police roadblock {i + 1}");
                block.transform.SetParent(root, false);
                block.transform.position = positions[i];
                for (int side = -1; side <= 1; side += 2)
                {
                    float bx = side * 4.2f;
                    art.Part(block.transform, PrimitiveType.Cube, "Barrier beam",
                        new Vector3(bx, 0.78f, 0f), new Vector3(2.8f, 0.22f, 0.14f),
                        new Color(0.92f, 0.93f, 0.95f), true);
                    art.Part(block.transform, PrimitiveType.Cube, "Barrier stripe",
                        new Vector3(bx, 0.78f, 0f), new Vector3(1.1f, 0.23f, 0.15f),
                        new Color(0.14f, 0.34f, 0.72f));
                    for (int leg = -1; leg <= 1; leg += 2)
                        art.Part(block.transform, PrimitiveType.Cube, "Barrier leg",
                            new Vector3(bx + leg * 1.1f, 0.42f, 0f), new Vector3(0.12f, 0.84f, 0.52f),
                            new Color(0.22f, 0.24f, 0.28f), true);
                }
                block.SetActive(false);
                roadblocks[i] = block;
            }
        }

        private void BuildHelicopter()
        {
            GameObject heli = new GameObject("Police helicopter");
            heli.transform.SetParent(root, false);
            var partes = art.ConsultarAtelie(HarborBlockout.AlbumBaia, "Gaivota");
            if (partes != null && System.Array.Exists(partes, p => p.Eixo == 4))
            {
                foreach (var peca in partes)
                {
                    var detalhe = art.InstalarPeca(heli.transform, peca, new Color(.16f, .21f, .27f));
                    if (peca.Eixo == 4) heliRotor = detalhe;
                }
            }
            else
            {
                art.Part(heli.transform, PrimitiveType.Cube, "Fuselage", Vector3.zero,
                    new Vector3(1.8f, 1.4f, 4.8f), new Color(0.16f, 0.21f, 0.27f));
                art.Part(heli.transform, PrimitiveType.Cube, "Tail", new Vector3(0f, 0.2f, -3.6f),
                    new Vector3(0.35f, 0.45f, 3.2f), new Color(0.16f, 0.21f, 0.27f));
                heliRotor = art.Part(heli.transform, PrimitiveType.Cube, "Main rotor", new Vector3(0f, 0.95f, 0f),
                    new Vector3(7.4f, 0.08f, 0.35f), new Color(0.32f, 0.36f, 0.40f)).transform;
            }
            heliSpotlight = new GameObject("Heli searchlight").AddComponent<Light>();
            heliSpotlight.transform.SetParent(heli.transform, false);
            heliSpotlight.transform.localPosition = new Vector3(0f, -0.75f, 1.2f);
            heliSpotlight.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            heliSpotlight.type = LightType.Spot;
            heliSpotlight.range = 65f;
            heliSpotlight.spotAngle = 42f;
            heliSpotlight.intensity = 10f;
            heliSpotlight.color = new Color(0.92f, 0.96f, 1f);
            heliSpotlight.shadows = LightShadows.None;
            heliSpotCos = Mathf.Cos(heliSpotlight.spotAngle * .5f * Mathf.Deg2Rad);
            heliSpotRangeSq = heliSpotlight.range * heliSpotlight.range;
            heli.SetActive(false);
            helicopter = heli.transform;
        }

        internal void ResetAll()
        {
            veiculoDescrito = null;
            descricaoBusca = "";
            ArrestProgress = 0f;
            proximaVistoria = proximaPlacaEm = 0f;
            ronda = default;
            turnoDeRotas = default;
            agenteDaVistoria = null;
            rastro = default;
            alvoDaSala = 0;
            comAlvoNaSala = false;
            swatAtivaReplica = false;
            nivelDoApoio = nivelPedido = 0;
            nextAiTick = apoioEm = proximoReforco = contatoAereoEm = proximoImpacto = 0f;
            StatusBanner = "";
            faseDoAviso = FaseProcura.Nenhuma;
            segundosDoAviso = -1;
            DamageThisFrame = 0;
            DamageSource = null;

            for (int i = 0; i < officers.Length; i++)
            {
                Officer o = officers[i];
                o.Health = o.MaxHealth;
                o.Ammo = o.MagSize;
                o.ReloadUntil = 0f;
                o.FireCooldown = 0.5f + (i % 3) * 0.25f;
                o.EmServico = o.Viu = false;
                o.PassoDePatrulha = i % voltasDaBusca.Length;
                o.ConfirmarEm = o.ProximoCaminho = 0f;
                o.PontoDeBusca = i % voltasDaBusca.Length;
                o.Vigia = default;
                o.Flash.SetActive(false);
                o.Reaction?.ResetForSpawn(o.MaxHealth);
                bool baseGuard = !o.Elite;
                o.Agent.gameObject.SetActive(baseGuard);
                if (baseGuard)
                {
                    if (NavMesh.SamplePosition(o.Post, out NavMeshHit hit, 2.8f, NavMesh.AllAreas))
                        o.Agent.Warp(hit.position);
                    if (o.Agent.isOnNavMesh)
                        o.Agent.ResetPath();
                }
            }
            for (int i = 0; i < patrolCars.Length; i++)
            {
                Recolher(patrolCars[i]);
                patrolCars[i].TentarEm = 0f;
                patrolCars[i].Entrada = 0;
            }
            ResetPerseguicao();
            swatRelogio.Reset();
            for (int i = 0; i < roadblocks.Length; i++)
                roadblocks[i].SetActive(false);
            helicopter.gameObject.SetActive(false);
            PararSirenes();
        }

        internal void SetActiveForOnline(bool online)
        {
            root.gameObject.SetActive(true);
            ResetAll();
            modoRede = online ? ModoPoliciaRede.Replica : ModoPoliciaRede.Solo;
            swatAtivaReplica = false;
        }

        internal void Release()
        {
            PararSirenes();
            foreach (Officer officer in officers)
                officer.Character.Release();
            if (shotClip != null)
            {
                HarborArsenal.ReleaseShot(shotClip);
                shotClip = null;
            }
        }

        internal bool EhElite(Collider hit)
        {
            if (hit == null) return false;
            for (int i = 0; i < officers.Length; i++)
                if (officers[i].Hitbox == hit)
                    return officers[i].Elite;
            return false;
        }

        internal bool TryHit(Collider hit, int damage, out bool kill) =>
            TryHitComImpulso(hit, damage, Vector3.back * 4f, out kill);

        internal bool TryHit(Collider hit, int damage, Vector3 origem, out bool kill)
        {
            Vector3 impulso = Vector3.back * 4f;
            if (hit != null)
            {
                Vector3 direcao = hit.bounds.center - origem;
                direcao.y = 0f;
                if (direcao.sqrMagnitude > .01f)
                    impulso = direcao.normalized * 4f;
            }
            return TryHitComImpulso(hit, damage, impulso, out kill);
        }

        private bool TryHitComImpulso(Collider hit, int damage, Vector3 impulso, out bool kill)
        {
            kill = false;
            for (int i = 0; i < officers.Length; i++)
            {
                Officer o = officers[i];
                if (!o.Agent.gameObject.activeSelf || o.Hitbox != hit)
                    continue;
                CostaNpcReactions reacao = o.Reaction ?? o.Character.Root.GetComponent<CostaNpcReactions>();
                if (reacao == null)
                {
                    o.Health -= damage;
                    kill = o.Health <= 0;
                    if (kill)
                        o.Agent.gameObject.SetActive(false);
                    return true;
                }
                // Fonte única de HP: a reação decide dano e morte (inclusive
                // morte prévia por lançamento/P2, honrada via Alive/Died).
                if (!reacao.TakeHit(damage, hit.bounds.center, Vector3.up, impulso))
                    return false;
                o.Health = Mathf.CeilToInt(reacao.Health);
                kill = !reacao.Alive;
                if (kill)
                    o.Agent.gameObject.SetActive(false);
                return true;
            }
            return false;
        }

        internal void RegistrarRelato(Vector3 ponto)
        {
            if (!CostaCitizenNavigation.Finite(ponto)) return;
            if (!rastro.ReceberRelato(ponto, Time.time))
                RegistrarVistoria(ponto);
        }

        internal void RegistrarVistoria(Vector3 ponto)
        {
            if (rastro.Ativo || ronda.Ativa || Time.time < proximaVistoria || !CostaCitizenNavigation.Finite(ponto))
                return;
            float menor = 115f * 115f;
            agenteDaVistoria = null;
            foreach (Officer agente in officers)
            {
                if (agente.Elite || !agente.Vivo || agente.Reaction?.IsLaunched == true ||
                    !agente.Agent.isActiveAndEnabled || !agente.Agent.isOnNavMesh)
                    continue;
                float d = (ponto - agente.Agent.transform.position).sqrMagnitude;
                if (d < menor)
                {
                    menor = d;
                    agenteDaVistoria = agente;
                }
            }
            if (agenteDaVistoria == null)
                return;
            pontoDaVistoria = ponto;
            ronda.Iniciar(Time.time, agenteDaVistoria.PassoDePatrulha);
            agenteDaVistoria.ProximoCaminho = 0f;
            agenteDaVistoria.Vigia = default;
        }

        private Vector3 DestinoDaVistoria => ronda.Ponto < 0 ? pontoDaVistoria
            : pontoDaVistoria + voltasDaBusca[ronda.Ponto] * .54f;

        private void EncerrarVistoria(float agora)
        {
            if (agenteDaVistoria != null)
            {
                agenteDaVistoria.ProximoCaminho = 0f;
                agenteDaVistoria.Vigia = default;
            }
            agenteDaVistoria = null;
            ronda = default;
            proximaVistoria = agora + 2f;
        }

        internal void RegistrarOcorrencia(Vector3 ponto, int nivel, float aviso, CostaVehicle veiculo)
        {
            float agora = Time.time;
            rastro.Registrar(ponto, nivel, agora, PerfilProcurado.Para(nivel).Resposta + aviso);
            Descrever(veiculo);
        }

        internal void Retomar(CostaRastroPolicial anterior, float intervalo, int nivel, Vector3 ponto, CostaVehicle veiculo)
        {
            rastro = anterior;
            rastro.DeslocarRelogio(intervalo);
            if (!rastro.Ativo)
                RegistrarOcorrencia(ponto, nivel, 0f, veiculo);
            Descrever(veiculo);
        }

        private void Descrever(CostaVehicle veiculo)
        {
            veiculoDescrito = veiculo;
            descricaoBusca = Descricao(veiculo);
            segundosDoAviso = -1;
        }

        internal bool Update(Vector3 posicao, CostaVehicle veiculo, bool protegido, bool agachado,
            Camera camera, ref int nivel, out bool preso, float fatorDeteccao = 1f)
        {
            if (modoRede != ModoPoliciaRede.Solo)
            {
                DamageThisFrame = 0;
                DamageSource = null;
                preso = false;
                return false;
            }
            DamageThisFrame = 0;
            DamageSource = null;
            preso = false;
            float agora = Time.time;
            float dt = Time.deltaTime;
            if (nivel > 0 && !rastro.Ativo)
                RegistrarOcorrencia(posicao, nivel, 0f, veiculo);

            FaseProcura fase = rastro.Fase(agora);
            bool tick = agora >= nextAiTick;
            Vector3 olho = posicao + Vector3.up * (veiculo != null ? 1.45f : agachado ? .92f : 1.24f);
            if (tick)
            {
                nextAiTick = agora + .18f;
                if (nivel > 0 && fase != FaseProcura.Aviso)
                    Observar(posicao, olho, veiculo, nivel, agora, fatorDeteccao);
                else
                    contatoAereoEm = 0f;
            }

            bool refugio = veiculo == null && !protegido && CostaRefugios.Dentro(posicao);
            bool tinhaBusca = rastro.Ativo;
            rastro.Atualizar(ref nivel, 0, agora, refugio);
            if (tinhaBusca && nivel == 0)
            {
                // Uma placa não pode reiniciar o alerta no quadro do fim da
                // busca, antes de a cena registrar a fuga e sua recompensa.
                proximaPlacaEm = CostaRitmoDaPatrulha.AdiarPlacaAposFuga(proximaPlacaEm, agora);
                ResetPerseguicao();
                contatoAereoEm = 0f;
                veiculoDescrito = null;
                descricaoBusca = "";
                nextAiTick = agora + .18f;
                tick = true;
            }
            fase = rastro.Fase(agora);
            if (tick)
            {
                if (camera != null)
                    GeometryUtility.CalculateFrustumPlanes(camera, enquadramento);
                DimensionarResposta(posicao, nivel, fase, agora, camera);
                AtualizarRotas(posicao, nivel, fase, agora, camera);
            }

            bool aoAlcance = false;
            for (int i = 0; i < officers.Length; i++)
            {
                Officer agente = officers[i];
                if (!agente.Agent.gameObject.activeSelf)
                    continue;
                if (agente.Flash.activeSelf && agora >= agente.FlashUntil)
                    agente.Flash.SetActive(false);
                if (!agente.Vivo || agente.Reaction?.IsLaunched == true)
                    continue;
                // CreateOfficer instala o NavMeshAgent na raiz já mantida pelo personagem.
                Transform corpo = agente.Character.Root;
                Vector3 ponto = corpo.position;
                float distancia = (ponto - posicao).sqrMagnitude;
                if (distancia < 64f * 64f)
                {
                    float movimento = agente.Agent.isOnNavMesh ? agente.Agent.velocity.sqrMagnitude : 0f;
                    agente.Character.AnimateDistance(movimento > .15f
                        ? agente.EmServico ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Walk
                        : HarborCharacter.Motion.Idle, distancia, .82f,
                        essencial: fase == FaseProcura.Contato && agente.EmServico && agente.Viu);
                }

                if (fase != FaseProcura.Contato || !agente.EmServico || !agente.Viu || !agente.PodeVigiar)
                    continue;
                Vector3 frente = Vector3.ProjectOnPlane(posicao - ponto, Vector3.up);
                if (frente.sqrMagnitude > .05f && distancia < 28f * 28f)
                    corpo.rotation = Quaternion.RotateTowards(corpo.rotation,
                        Quaternion.LookRotation(frente), dt * 320f);
                if (!protegido && veiculo == null && distancia < ArrestDistance * ArrestDistance &&
                    LinhaLivre(ponto + Vector3.up, olho, veiculo))
                    aoAlcance = true;
                if (nivel >= 2 && distancia < 26f * 26f)
                {
                    agente.Character.HoldWeapon(true, 0f, false);
                    if (distancia > 2.2f * 2.2f)
                        ApresentarPressao(agente, ponto + Vector3.up * 1.45f, olho, veiculo, protegido, nivel, agora);
                }
            }

            var alvo = fase == FaseProcura.Contato && veiculo != null && !veiculo.Wrecked
                ? new AlvoViatura(veiculo.Root.position, veiculo.Root.forward, veiculo.Root.right, veiculo.Speed, veiculo)
                : default;
            AtualizarSwat(nivel, fase, posicao, veiculo != null, camera, dt, agora);
            UpdatePatrolCars(alvo, nivel, fase, dt, tick, agora);
            UpdateHelicopter(dt);
            ArrestProgress = CostaRitmoDaPatrulha.ProgressoDaPrisao(ArrestProgress, nivel, aoAlcance, dt);
            preso = ArrestProgress >= 1f;
            AtualizarAviso(fase, rastro.Segundos(agora, nivel, 0));
            return nivel > 0;
        }

        private float proximaPlacaEm;
        internal bool AlgumPolicialVendo()
        {
            float agora = Time.time;
            if (rastro.Fase(agora) != FaseProcura.Contato) return false;
            foreach (Officer agente in officers)
                if (agente.EmServico && agente.Viu && agente.PodeVigiar) return true;
            foreach (PatrolCar carro in patrolCars)
                if (carro.Active && carro.EmApoio && carro.ConfirmarEm > 0f && agora >= carro.ConfirmarEm) return true;
            return helicopter.gameObject.activeInHierarchy && contatoAereoEm > 0f && agora >= contatoAereoEm;
        }

        internal bool VerificarPlacaProcurada(CostaVehicle veiculo, Vector3 posicao, bool agachado, ref int nivel, out string aviso, float fatorDeteccao = 1f)
        {
            aviso = null;
            if (modoRede != ModoPoliciaRede.Solo || nivel > 0 || veiculo == null || veiculo.PlateHeat <= 0)
                return false;
            float agora = Time.time;
            if (agora < proximaPlacaEm) return false;
            proximaPlacaEm = agora + CostaRitmoDaPatrulha.IntervaloDaPlaca;
            float alcance = CostaRitmoDaPatrulha.RaioComDisfarce(16f + veiculo.PlateHeat * 3.5f, fatorDeteccao);
            Vector3 olho = posicao + Vector3.up * (agachado ? .92f : 1.45f);
            foreach (Officer agente in officers)
            {
                if (!agente.PodeVigiar) continue;
                if (SinalVisivel(agente.Character.Root, 1.45f, olho, alcance, false, veiculo))
                {
                    nivel = Mathf.Max(1, Mathf.Min(2, (veiculo.PlateHeat + 1) / 2));
                    RegistrarOcorrencia(posicao, nivel, 0f, veiculo);
                    aviso = L($"Plate {veiculo.PlateCode(0)} spotted by patrol!",
                        $"Placa identificada pela ronda!");
                    return true;
                }
            }
            return false;
        }

        internal bool PodeRenderSe(Vector3 posicao, int nivel, bool aPe)
        {
            if (modoRede != ModoPoliciaRede.Solo || !aPe || nivel is < 1 or > 2)
                return false;
            foreach (Officer agente in officers)
                if (agente.EmServico && agente.PodeVigiar &&
                    (agente.Agent.transform.position - posicao).sqrMagnitude <= 14f * 14f)
                    return true;
            return false;
        }

        internal void ReduzirEstrelasPorFuga(ref int nivel, int quantidade)
        {
            if (nivel <= 0 || quantidade <= 0) return;
            nivel = Mathf.Max(0, nivel - quantidade);
            if (nivel == 0)
                ResetAll();
        }

        private void Observar(Vector3 posicao, Vector3 olho, CostaVehicle veiculo, int nivel, float agora, float fatorDeteccao = 1f)
        {
            bool viu = false;
            bool contato = rastro.Fase(agora) == FaseProcura.Contato;
            bool novoAspecto = veiculoDescrito != veiculo;
            float alcance = CostaRitmoDaPatrulha.RaioComDisfarce(
                (contato ? 38f : novoAspecto ? 15f : 25f) + (veiculo != null ? veiculo.PlateHeat * 3f : 0f),
                fatorDeteccao);
            float alcanceViatura = CostaRitmoDaPatrulha.RaioComDisfarce(20f, fatorDeteccao);
            float reacao = PerfilProcurado.Para(nivel).Reacao;
            foreach (Officer agente in officers)
            {
                bool sinal = agente.EmServico && agente.PodeVigiar &&
                    SinalVisivel(agente.Character.Root, 1.45f, olho, alcance, contato, veiculo);
                bool confirmou = CostaRitmoDaPatrulha.ConfirmarSinal(ref agente.ConfirmarEm, sinal, agora, reacao);
                if (!sinal && agente.Viu)
                    agente.FireCooldown = agora + reacao;
                if (confirmou && !agente.Viu)
                    agente.FireCooldown = Mathf.Max(agente.FireCooldown, agora + reacao);
                agente.Viu = confirmou;
                viu |= confirmou;
            }

            foreach (PatrolCar carro in patrolCars)
            {
                bool sinal = carro.Active && carro.EmApoio &&
                    SinalVisivel(carro.Root, 1.64f, olho, alcanceViatura, contato, veiculo);
                viu |= CostaRitmoDaPatrulha.ConfirmarSinal(ref carro.ConfirmarEm, sinal, agora, reacao);
            }

            bool sobLuz = false;
            if (helicopter.gameObject.activeSelf && (!novoAspecto || contato))
            {
                Transform holofote = heliSpotlight.transform;
                Vector3 luz = holofote.position;
                Vector3 feixe = olho - luz;
                float distanciaSq = feixe.sqrMagnitude;
                sobLuz = distanciaSq > .001f && distanciaSq <= heliSpotRangeSq &&
                    Vector3.Dot(holofote.forward, feixe.normalized) >= heliSpotCos && LinhaLivre(luz, olho, veiculo);
            }
            bool viuDoHelicoptero = CostaRitmoDaPatrulha.ConfirmarSinal(ref contatoAereoEm, sobLuz, agora, reacao);
            if (viu || viuDoHelicoptero)
            {
                rastro.Observar(posicao, nivel, agora);
                if (novoAspecto)
                    Descrever(veiculo);
            }
        }

        private static bool LinhaLivre(Vector3 origem, Vector3 destino, CostaVehicle veiculo) =>
            !Physics.Linecast(origem, destino, out RaycastHit bloqueio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || veiculo != null && veiculo.OwnsCollider(bloqueio.collider);

        private static bool SinalVisivel(Transform observador, float altura, Vector3 alvo, float alcance, bool contato,
            CostaVehicle veiculo)
        {
            Vector3 origem = observador.position + Vector3.up * altura;
            Vector3 rumo = alvo - origem;
            float distanciaSq = rumo.sqrMagnitude;
            // A orientação só participa da decisão fora de contato e a partir de 4 m.
            return distanciaSq < alcance * alcance &&
                (contato || distanciaSq < 4f * 4f || Vector3.Dot(observador.forward, rumo.normalized) > .14f) &&
                LinhaLivre(origem, alvo, veiculo);
        }

        private void ApresentarPressao(Officer agente, Vector3 origem, Vector3 alvo, CostaVehicle veiculo,
            bool protegido, int nivel, float agora)
        {
            if (agente.ReloadUntil > 0f)
            {
                if (agora >= agente.ReloadUntil)
                {
                    agente.Ammo = agente.MagSize;
                    agente.ReloadUntil = 0f;
                }
                return;
            }
            if (agora < agente.FireCooldown || !LinhaLivre(origem, alvo, veiculo))
                return;
            agente.FireCooldown = agora + Mathf.Lerp(.65f, .35f, (nivel - 2f) / 3f);
            if (--agente.Ammo == 0)
                agente.ReloadUntil = agora + 1.85f;
            agente.Flash.SetActive(!CostaTvSettings.ReduzirClaroes);
            agente.FlashUntil = agora + .055f;
            effects.PlayShot(shotClip, origem, .36f);
            if (!protegido && agora >= proximoImpacto && Random.value < (veiculo != null ? .24f : .42f))
            {
                // Reconhecer a silhueta não permite acertar quem está atrás do
                // primeiro vidro intacto. A próxima rajada ainda pode ferir.
                if(CostaDanoVeicular.CabineProtegePrimeiroImpacto(veiculo!=null,veiculo?.IsBike==true,
                    veiculo?.Wrecked==true,veiculo?.GlassMask??0))
                {
                    veiculo.QuebrarJanelaDoCondutor(effects);
                    proximoImpacto = agora + 1.15f;
                    return;
                }
                DamageThisFrame = nivel >= 4 ? 8 : 6;
                DamageSource = origem;
                proximoImpacto = agora + .28f;
            }
        }

        private void DimensionarResposta(Vector3 jogador, int nivel, FaseProcura fase,
            float agora, Camera camera)
        {
            if (nivelPedido != nivel)
            {
                if (nivel < nivelDoApoio)
                    nivelDoApoio = nivel;
                else
                    apoioEm = agora + (nivelDoApoio == 0 ? 0f : PerfilProcurado.Para(nivel).Resposta);
                nivelPedido = nivel;
            }
            if (agora >= apoioEm && fase != FaseProcura.Aviso)
                nivelDoApoio = nivel;
            var perfil = PerfilProcurado.Para(nivelDoApoio);
            int vagas = nivelDoApoio == 0 ? 0 : Mathf.Min(perfil.Agentes, Application.isMobilePlatform ? 8 : officers.Length);
            Vector3 centro = LastKnownPosition;
            foreach (Officer agente in officers)
            {
                if (nivel == 0 && !agente.Vivo && !(agente.Reaction != null && agente.Reaction.IsLaunched))
                {
                    agente.Health = agente.MaxHealth;
                    agente.Ammo = agente.MagSize;
                    agente.ReloadUntil = 0f;
                    agente.Flash.SetActive(false);
                    if (agente.Reaction != null)
                        agente.Reaction.ResetForSpawn(agente.MaxHealth);
                }
                if (!agente.EmServico)
                    continue;
                if (vagas > 0 && (!agente.Elite || nivelDoApoio >= 5 && SwatAtiva) &&
                    agente.Vivo && agente.Agent.gameObject.activeSelf &&
                    (centro - agente.Agent.transform.position).sqrMagnitude < 95f * 95f)
                {
                    vagas--;
                    continue;
                }
                agente.EmServico = agente.Viu = false;
                agente.ConfirmarEm = agente.ProximoCaminho = 0f;
                agente.Vigia = default;
            }

            int escolhido = -1;
            float melhor = 52f * 52f;
            if (vagas > 0)
            {
                for (int i = 0; i < officers.Length; i++)
                {
                    Officer agente = officers[i];
                    // O reforço comum nunca usa a reserva do blindado.
                    if (agente.Elite || agente.EmServico || !agente.PodeVigiar)
                        continue;
                    float d = (agente.Agent.transform.position - centro).sqrMagnitude;
                    if (d < melhor)
                    {
                        melhor = d;
                        escolhido = i;
                    }
                }
                if (escolhido >= 0)
                    Acionar(officers[escolhido], agora);
                else if (agora >= proximoReforco)
                {
                    proximoReforco = agora + .45f;
                    foreach (Officer agente in officers)
                    {
                        if (agente.Elite || agente.EmServico || !agente.Vivo || agente.Reaction?.IsLaunched == true ||
                            agente.Agent.gameObject.activeSelf &&
                            !ForaDaVista(agente.Agent.transform.position, jogador, camera, 20f))
                            continue;
                        if (BuscarEntrada(centro, jogador, camera, out Vector3 ponto))
                        {
                            agente.Agent.gameObject.SetActive(true);
                            if (agente.Agent.Warp(ponto))
                                Acionar(agente, agora);
                            else
                                agente.Agent.gameObject.SetActive(false);
                        }
                        break;
                    }
                }
            }

            int carros = nivelDoApoio == 0 ? 0 : CostaPerseguicaoRegras.Viaturas(nivelDoApoio, Application.isMobilePlatform);
            for (int i = 0; i < CostaPerseguicaoRegras.MaxViaturas; i++)
            {
                PatrolCar carro = patrolCars[i];
                if (i < carros && !carro.Active && agora >= carro.TentarEm && agora >= proximoReforco)
                {
                    proximoReforco = agora + .45f;
                    carro.TentarEm = agora + 1.6f;
                    float distancia = 33f + 7f * (carro.Entrada++ % 5) + i * 6f;
                    if (CostaTraffic.PontoDeApoioPolicial(centro, distancia, i, out Vector3 saida) &&
                        ForaDaVista(saida, jogador, camera, 24f) &&
                        VagaDaViatura(carro.Root, saida, Quaternion.LookRotation(CostaParkour.Planar(centro - saida))))
                    {
                        carro.Root.position = saida;
                        carro.Root.LookAt(new Vector3(centro.x, saida.y, centro.z));
                        carro.Active = true;
                        carro.Root.gameObject.SetActive(true);
                    }
                }
                // Mesma regra de visibilidade do pool normal: nunca retirar
                // uma viatura em cena apenas porque a manobra não funcionou.
                bool presa = carro.Manobra.Presa;
                if (carro.Active && (i >= carros || presa) &&
                    ForaDaVista(carro.Root.position, jogador, camera, presa ? 45f : 13f, carro.Root))
                {
                    Recolher(carro);
                    carro.TentarEm = agora + 1f;
                }
                carro.EmApoio = carro.Active && i < carros;
            }
            foreach (GameObject barreira in roadblocks)
                if (barreira.activeSelf != (nivelDoApoio >= 4) &&
                    ForaDaVista(barreira.transform.position, jogador, camera, 18f, barreira.transform))
                    barreira.SetActive(nivelDoApoio >= 4);
            bool helicopteroAtivo = nivelDoApoio >= 5;
            if (helicopteroAtivo && !helicopter.gameObject.activeSelf)
                helicopter.position = centro + new Vector3(-45f, 28f, -45f);
            helicopter.gameObject.SetActive(helicopteroAtivo);
        }

        private static void Acionar(Officer agente, float agora)
        {
            agente.EmServico = true;
            agente.Viu = false;
            agente.Vigia = default;
            agente.ProximoCaminho = 0f;
            agente.ConfirmarEm = 0f;
            agente.FireCooldown = agora + .55f;
        }

        private bool BuscarEntrada(Vector3 centro, Vector3 jogador, Camera camera, out Vector3 ponto)
        {
            for (int i = 0; i < 5; i++)
            {
                float angulo = Random.Range(0f, 2f * Mathf.PI);
                Vector3 candidato = new(centro.x + Mathf.Cos(angulo) * 33f, 0f, centro.z + Mathf.Sin(angulo) * 33f);
                if (NavMesh.SamplePosition(candidato, out NavMeshHit hit, 4f, NavMesh.AllAreas) &&
                    Mathf.Abs(hit.position.y) < .85f && ForaDaVista(hit.position, jogador, camera, 21f))
                {
                    ponto = hit.position;
                    return true;
                }
            }
            ponto = default;
            return false;
        }

        private bool ForaDaVista(Vector3 ponto, Vector3 jogador, Camera camera, float limite, Transform propria = null) =>
            (ponto - jogador).sqrMagnitude >= limite * limite && (camera == null ||
                !GeometryUtility.TestPlanesAABB(enquadramento, new Bounds(ponto + Vector3.up, new Vector3(3f, 2.8f, 4.7f))) ||
                Physics.Linecast(camera.transform.position, ponto + Vector3.up, out RaycastHit cobertura,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                (propria == null || !cobertura.collider.transform.IsChildOf(propria)));

        private void AtualizarRotas(Vector3 observador, int nivel, FaseProcura fase, float agora, Camera camera)
        {
            if (ronda.Ativa)
            {
                Officer atendente = agenteDaVistoria;
                bool livre = nivel == 0 && atendente != null && atendente.Vivo &&
                    atendente.Reaction?.IsLaunched != true && atendente.Agent.isActiveAndEnabled;
                bool chegou = livre && (atendente.Agent.transform.position - DestinoDaVistoria).sqrMagnitude <= 2.25f;
                if (!ronda.Atualizar(agora, chegou, !livre)) EncerrarVistoria(agora);
            }

            int inicio = turnoDeRotas.Iniciar(officers.Length, Application.isMobilePlatform);
            for (int grupo = 0; grupo < 2; grupo++)
            for (int i = 0; i < officers.Length; i++)
            {
                Officer agente = officers[(i + inicio) % officers.Length];
                // Uma rota recusada pode encerrar a vistoria neste tick. Não
                // processe o mesmo agente outra vez no grupo de passeio.
                if (grupo == 0) agente.PrioridadeDoTurno = agente.EmServico || agente == agenteDaVistoria;
                if (agente.PrioridadeDoTurno != (grupo == 0) || !agente.Vivo || agente.Reaction?.IsLaunched == true)
                    continue;
                NavMeshAgent nav = agente.Agent;
                if (!nav.gameObject.activeSelf)
                {
                    // Um retorno de serviço mal sucedido antes deixava o posto
                    // sem agente até o próximo reset do mapa.
                    if (nivel == 0 && !agente.Elite && agora >= agente.ProximoCaminho &&
                        ForaDaVista(agente.Post, observador, camera, 20f) && turnoDeRotas.Reservar())
                    {
                        agente.ProximoCaminho = agora + 1.2f;
                        if (NavMesh.SamplePosition(agente.Post, out NavMeshHit volta, 3f, NavMesh.AllAreas) &&
                            ForaDaVista(volta.position, observador, camera, 16f))
                        {
                            nav.gameObject.SetActive(true);
                            if (!nav.Warp(volta.position)) nav.gameObject.SetActive(false);
                            else
                            {
                                nav.ResetPath();
                                agente.Vigia = default;
                                agente.ProximoCaminho = agora + .18f;
                            }
                        }
                    }
                    continue;
                }
                if (!nav.isActiveAndEnabled) continue;
                Vector3 ponto = nav.transform.position;
                if (!agente.EmServico && agente.Elite && ForaDaVista(ponto, observador, camera, 16f))
                {
                    nav.gameObject.SetActive(false);
                    continue;
                }
                if (!nav.isOnNavMesh)
                {
                    if (agora >= agente.ProximoCaminho && ForaDaVista(ponto, observador, camera, 15f)
                        && turnoDeRotas.Reservar())
                    {
                        agente.ProximoCaminho = agora + 1f;
                        if (NavMesh.SamplePosition(ponto, out NavMeshHit retorno, 2f, NavMesh.AllAreas))
                            nav.Warp(retorno.position);
                    }
                    continue;
                }

                Vector3 objetivo = agente.Post;
                if (nivel == 0 && !agente.Elite)
                {
                    if (agenteDaVistoria == agente)
                    {
                        objetivo = DestinoDaVistoria;
                        if (ronda.Observando)
                        {
                            if (nav.hasPath || nav.pathPending) nav.ResetPath();
                            agente.Vigia = default;
                            Vector3 olhar = pontoDaVistoria - ponto;
                            olhar.y = 0f;
                            if (olhar.sqrMagnitude > .01f)
                                nav.transform.rotation = Quaternion.RotateTowards(nav.transform.rotation,
                                    Quaternion.LookRotation(olhar), 33f);
                            continue;
                        }
                    }
                    else
                    {
                        objetivo += voltasDaBusca[agente.PassoDePatrulha] * 1.55f;
                        if ((ponto - objetivo).sqrMagnitude < 5f)
                        {
                            agente.PassoDePatrulha = (agente.PassoDePatrulha + 1) % voltasDaBusca.Length;
                            objetivo = agente.Post + voltasDaBusca[agente.PassoDePatrulha] * 1.55f;
                        }
                    }
                }
                if (agente.EmServico)
                {
                    Vector3 centro = LastKnownPosition;
                    objetivo = fase == FaseProcura.Contato ? centro : centro + voltasDaBusca[agente.PontoDeBusca];
                    if (fase != FaseProcura.Contato && (ponto - objetivo).sqrMagnitude < 4f)
                    {
                        agente.PontoDeBusca = (agente.PontoDeBusca + 1) % voltasDaBusca.Length;
                        objetivo = centro + voltasDaBusca[agente.PontoDeBusca];
                    }
                }
                float raio = agente.EmServico && agente.Viu && nivel >= 2 ? 8.5f : 1.15f;
                bool ir = (ponto - objetivo).sqrMagnitude > raio * raio;
                if (!ir)
                {
                    if (nav.hasPath)
                        nav.ResetPath();
                    agente.Vigia = default;
                    continue;
                }
                var acao = agente.Vigia.Atualizar(ponto, ir, agora);
                if (nav.pathPending && acao == AcaoDeNavegacao.Nenhuma)
                    continue;
                if (acao == AcaoDeNavegacao.Reposicionar && ForaDaVista(ponto, observador, camera, 20f))
                {
                    agente.EmServico = agente.Viu = false;
                    agente.Vigia = default;
                    nav.ResetPath();
                    if (nivel > 0 || agente.Elite)
                        nav.gameObject.SetActive(false);
                    else
                    {
                        // Uma patrulha de bairro não perde o único agente por um
                        // destino sem acesso. Deixa de insistir e tenta outro ponto.
                        if (ForaDaVista(agente.Post, observador, camera, 20f) && turnoDeRotas.Reservar() &&
                            NavMesh.SamplePosition(agente.Post, out NavMeshHit retorno, 3f, NavMesh.AllAreas) &&
                            ForaDaVista(retorno.position, observador, camera, 16f))
                            nav.Warp(retorno.position);
                        agente.PassoDePatrulha = (agente.PassoDePatrulha + 1) % voltasDaBusca.Length;
                        agente.ProximoCaminho = agora + .8f;
                        if (agenteDaVistoria == agente) EncerrarVistoria(agora);
                    }
                    continue;
                }
                if (acao != AcaoDeNavegacao.Nenhuma)
                {
                    nav.ResetPath();
                    agente.PontoDeBusca = (agente.PontoDeBusca + 1) % voltasDaBusca.Length;
                    objetivo = ponto + voltasDaBusca[agente.PontoDeBusca] * .5f;
                }
                if (agora >= agente.ProximoCaminho && (!nav.hasPath || nav.pathStatus != NavMeshPathStatus.PathComplete ||
                    (nav.destination - objetivo).sqrMagnitude >= 2.2f * 2.2f) && turnoDeRotas.Reservar())
                {
                    agente.ProximoCaminho = agora + .45f;
                    nav.speed = agente.EmServico ? Mathf.Lerp(4.65f, 6.3f, (nivel - 1f) / 4f) : 2.2f;
                    if (!NavMesh.SamplePosition(objetivo, out NavMeshHit destino, 3f, NavMesh.AllAreas)
                        || !nav.SetDestination(destino.position))
                    {
                        if (agente == agenteDaVistoria) EncerrarVistoria(agora);
                        if (!agente.EmServico)
                            agente.PassoDePatrulha = (agente.PassoDePatrulha + 1) % voltasDaBusca.Length;
                    }
                }
            }
        }

        private static void LimparTrajeto(PatrolCar carro)
        {
            carro.Estado = EstadoViatura.Apoio;
            carro.TemDestino = false;
            carro.FaseDaRota = FaseProcura.Nenhuma;
            carro.ConfirmarEm = carro.RecuperarAte = carro.PlanejarEm = 0f;
            carro.PassoBusca = carro.Lado = 0;
            carro.Manobra = default;
            carro.Desembarcando = false;
        }

        private static void Recolher(PatrolCar carro)
        {
            LimparTrajeto(carro);
            carro.Active = carro.Sirene = carro.EmApoio = false;
            carro.UltimoFarol = -1;
            carro.Speed = 0f;
            carro.Root.gameObject.SetActive(false);
        }

        private static void AtualizarSinal(PatrolCar carro, bool ligado, int fase)
        {
            carro.Sirene = ligado;
            int visivel = !ligado ? 0 : CostaTvSettings.ReduzirClaroes ? 3 : fase;
            if (carro.UltimoFarol == visivel) return;
            carro.UltimoFarol = visivel;
            carro.Beacons[0].SetActive((visivel & 1) != 0);
            carro.Beacons[1].SetActive((visivel & 2) != 0);
        }

        // Único avanço para solo e anfitrião. Réplicas só interpolam o quadro.
        private void UpdatePatrolCars(in AlvoViatura veiculo, int nivel, FaseProcura fase, float dt,
            bool tick, float agora, int alvoId = 0)
        {
            int flash = Mathf.Repeat(agora * 3f, 1f) < .5f ? 1 : 2;
            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                if (!carro.Active) continue;
                bool acionada = carro.EmApoio && nivel > 0 && fase != FaseProcura.Nenhuma &&
                    (!carro.Blindado || SwatAtiva);
                AtualizarSinal(carro, acionada, flash);
                if (!acionada)
                {
                    // O retorno do carro especial ocorre em AtualizarSwat.
                    if (!carro.Blindado || SwatAtiva) carro.Speed = 0f;
                    LimparTrajeto(carro);
                    continue;
                }
                if (carro.Desembarcando) continue;
                if (!AtualizarPerseguicao(carro, i, veiculo, nivel, fase, dt, tick, agora, alvoId))
                    SeguirRotaDeApoio(carro, i, fase, dt, tick, agora);
            }
            AtualizarSirenes(nivel, fase, dt);
        }

        internal float DistanciaViaturaMaisProxima(Vector3 ponto)
        {
            float menorSq = float.MaxValue;
            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                if (!carro.Active || (carro.Blindado && !SwatAtiva))
                    continue;
                float dSq = (carro.Root.position - ponto).sqrMagnitude;
                if (dSq < menorSq)
                    menorSq = dSq;
            }
            return menorSq < float.MaxValue ? Mathf.Sqrt(menorSq) : float.MaxValue;
        }

        internal bool TemSireneAtiva => sirenesSolicitadas != 0;

        internal bool DefinirSirenesSuspensas(bool suspender)
        {
            if (sirenesSuspensas == suspender) return false;
            sirenesSuspensas = suspender;
            if (suspender) PararSirenes();
            // Não retomar as vozes antigas por UnPause: a próxima seleção
            // é que decide se viaturas ativas e audíveis ainda existem.
            return !suspender;
        }

        private void PararSirenes()
        {
            for (int i = 0; i < sirenesSolicitadas; i++)
                sirenes[i]?.Stop();
            sirenesSolicitadas = 0;
        }

        private void AtualizarSirenes(int nivel, FaseProcura fase, float dt)
        {
            if (sirenesSuspensas) return;
            if (nivel <= 0 || fase == FaseProcura.Nenhuma || effects?.WorldAudio == null
                || !effects.WorldAudio.TryGetListener(out Vector3 ouvinte))
            {
                PararSirenes();
                return;
            }

            if (sirenClip == null && sirenRequest != null && sirenRequest.isDone)
                sirenClip = sirenRequest.asset as AudioClip;
            if (sirenClip == null || sirenClip.loadState != AudioDataLoadState.Loaded)
            {
                PararSirenes();
                return;
            }

            int limite = Application.isMobilePlatform ? MaxSirenesMobile : MaxSirenesDesktop;
            int encontrados = 0;
            for (int i = 0; i < patrolCars.Length; i++)
            {
                PatrolCar carro = patrolCars[i];
                if (!carro.Active || !carro.Sirene || (carro.Blindado && !SwatAtiva))
                    continue;
                float dSq = (carro.Root.position - ouvinte).sqrMagnitude;
                if (!(dSq < 165f * 165f)) continue;
                int pos = encontrados;
                while (pos > 0 && dSq < distSirene[pos - 1])
                {
                    if (pos < limite)
                    {
                        distSirene[pos] = distSirene[pos - 1];
                        indicesSirene[pos] = indicesSirene[pos - 1];
                    }
                    pos--;
                }
                if (pos < limite)
                {
                    distSirene[pos] = dSq;
                    indicesSirene[pos] = i;
                    if (encontrados < limite)
                        encontrados++;
                }
            }

            if (encontrados == 0)
            {
                PararSirenes();
                return;
            }
            // Só a redução de vozes exige Stop; uma vaga vazia já está muda.
            int atualizar = Mathf.Max(encontrados, sirenesSolicitadas);
            sirenesSolicitadas = encontrados;
            float ganho = GanhoSirene * Mathf.Lerp(0.75f, 1f, Mathf.InverseLerp(1f, 5f, nivel));
            float blend = 1f - Mathf.Exp(-6f * Mathf.Min(.1f, dt));
            for (int v = 0; v < atualizar; v++)
            {
                CostaSpatialAudio.Voice voz = sirenes[v];
                if (voz == null)
                    continue;
                if (v >= encontrados)
                {
                    voz.Stop();
                    continue;
                }

                PatrolCar carro = patrolCars[indicesSirene[v]];
                Vector3 ponto = carro.Root.position + Vector3.up * 1.3f;
                float pitch = 1f + v * 0.018f;
                if (!voz.Playing)
                    voz.Play(sirenClip, ponto, ganho, 9f, 165f, 92, pitch, true,
                        effects.WorldAudio, CostaAudioMix.Canal.Veiculos);
                else
                    voz.Move(ponto, ganho, pitch);
                voz.AtenuarPeloAr(Mathf.SmoothStep(0f, .85f, Mathf.InverseLerp(12f, 160f, Mathf.Sqrt(distSirene[v]))));
                voz.Update(effects.WorldAudio, blend, .18f);
            }
        }

        private float CalcularPercursoSemObstaculo(Vector3 posicao, Vector3 direcao, Quaternion rotacao,
            float percurso, Transform viatura, out bool colidiu)
        {
            Vector3 escala = viatura.lossyScale;
            Vector3 centro = posicao + CentroPatrulha * escala.y;
            Vector3 meiaCaixa = Vector3.Scale(PatrolBoxHalfExtents, escala);
            int n = Physics.OverlapBoxNonAlloc(centro, meiaCaixa,
                patrolOverlaps, rotacao, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            colidiu = true;
            if (n == patrolOverlaps.Length) return 0f;
            for (int i = 0; i < n; i++)
                if (!patrolOverlaps[i].transform.IsChildOf(viatura)) return 0f;
            int hits = Physics.BoxCastNonAlloc(
                centro,
                meiaCaixa,
                direcao,
                patrolObstacleHits,
                rotacao,
                percurso + .14f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            if (hits == patrolObstacleHits.Length) return 0f;
            float menorDistancia = float.MaxValue;
            RaycastHit maisPerto = default;
            for (int h = 0; h < hits; h++)
            {
                RaycastHit hit = patrolObstacleHits[h];
                float distancia = hit.distance;
                if (!(distancia < menorDistancia) || hit.collider.transform.IsChildOf(viatura))
                    continue;
                menorDistancia = distancia;
                maisPerto = hit;
            }
            if (menorDistancia < float.MaxValue)
            {
                if (modoRede == ModoPoliciaRede.Host && ContatoDeViatura != null)
                    foreach (var carro in patrolCars)
                        if (carro.Root == viatura)
                        {
                            ContatoDeViatura(direcao * Mathf.Abs(carro.Speed), maisPerto);
                            break;
                        }
                return Mathf.Clamp(menorDistancia - .14f, 0f, percurso);
            }
            colidiu = false;
            return percurso;
        }

        private void AtualizarAviso(FaseProcura fase, int segundos)
        {
            if (fase == faseDoAviso && segundos == segundosDoAviso && idiomaDoAviso == Portuguese)
                return;
            if (idiomaDoAviso != Portuguese)
                descricaoBusca = Descricao(veiculoDescrito);
            faseDoAviso = fase;
            segundosDoAviso = segundos;
            idiomaDoAviso = Portuguese;
            StatusBanner = fase switch
            {
                FaseProcura.Aviso => L($"PATROL RESPONDING · {segundos}s", $"PATRULHA A CAMINHO · {segundos}s"),
                FaseProcura.Contato => L("PATROL IN CONTACT", "PATRULHA EM CONTATO"),
                FaseProcura.Busca => L($"SEARCH · {descricaoBusca} · {segundos}s", $"BUSCA · {descricaoBusca} · {segundos}s"),
                FaseProcura.Refugio => L("REFUGE · Hold your position", "REFÚGIO · Permaneça no ponto"),
                _ => ""
            };
        }

        internal bool HelicopteroAtivo => helicopter != null && helicopter.gameObject.activeSelf;

        internal static CategoriaVeiculoDespacho CategoriaDeEstilo(CostaVehicle.Style style) => style switch
        {
            CostaVehicle.Style.Compact or CostaVehicle.Style.Brasa or CostaVehicle.Style.Lince => CategoriaVeiculoDespacho.Compacto,
            CostaVehicle.Style.Executive => CategoriaVeiculoDespacho.Seda,
            CostaVehicle.Style.Super or CostaVehicle.Style.Track or CostaVehicle.Style.Voluta or CostaVehicle.Style.Vertice or
                CostaVehicle.Style.Arraia or CostaVehicle.Style.Vento or CostaVehicle.Style.Furia or
                CostaVehicle.Style.Corvo or CostaVehicle.Style.Falcao => CategoriaVeiculoDespacho.Esportivo,
            CostaVehicle.Style.StreetBike or CostaVehicle.Style.Cruiser or CostaVehicle.Style.Flecha => CategoriaVeiculoDespacho.Moto,
            CostaVehicle.Style.Caminhao or CostaVehicle.Style.Guincho => CategoriaVeiculoDespacho.Caminhao,
            CostaVehicle.Style.Ambulancia => CategoriaVeiculoDespacho.Ambulancia,
            CostaVehicle.Style.Kombi or CostaVehicle.Style.Samba or CostaVehicle.Style.Vila => CategoriaVeiculoDespacho.Utilitario,
            CostaVehicle.Style.Duna or CostaVehicle.Style.Serra => CategoriaVeiculoDespacho.Suv4x4,
            _ => CategoriaVeiculoDespacho.Seda
        };

        private static string Descricao(CostaVehicle vehicle)
        {
            if (vehicle == null)
                return L("suspect on foot", "suspeito a pé");
            return vehicle.VisualStyle switch
            {
                CostaVehicle.Style.Compact or CostaVehicle.Style.Brasa or CostaVehicle.Style.Lince => L("compact", "compacto"),
                CostaVehicle.Style.Executive => L("executive sedan", "sedã executivo"),
                CostaVehicle.Style.Super or CostaVehicle.Style.Track or CostaVehicle.Style.Voluta or CostaVehicle.Style.Vertice or CostaVehicle.Style.Arraia or
                    CostaVehicle.Style.Vento or CostaVehicle.Style.Furia or CostaVehicle.Style.Corvo or CostaVehicle.Style.Falcao => L("sports car", "carro esportivo"),
                CostaVehicle.Style.StreetBike or CostaVehicle.Style.Cruiser or CostaVehicle.Style.Flecha => L("motorcycle", "moto"),
                CostaVehicle.Style.Caminhao or CostaVehicle.Style.Guincho => L("truck", "caminhão"),
                CostaVehicle.Style.Ambulancia => L("ambulance", "ambulância"),
                CostaVehicle.Style.Kombi or CostaVehicle.Style.Samba or CostaVehicle.Style.Vila => L("van", "utilitário"),
                CostaVehicle.Style.Duna or CostaVehicle.Style.Serra => L("4x4 SUV", "utilitário 4x4"),
                _ => L("sedan", "sedã")
            };
        }

        private void UpdateHelicopter(float dt)
        {
            if (!helicopter.gameObject.activeSelf)
                return;
            heliRotor.Rotate(Vector3.up, dt * 1450f, Space.Self);
            Vector3 centro = LastKnownPosition;
            Vector3 destino = centro + new Vector3(Mathf.Sin(Time.time * .38f) * 18f, 26f,
                Mathf.Cos(Time.time * .38f) * 18f);
            helicopter.position = Vector3.Lerp(helicopter.position, destino, dt * 1.25f);
            Vector3 rumo = Vector3.ProjectOnPlane(centro - helicopter.position, Vector3.up);
            if (rumo.sqrMagnitude > .5f)
                helicopter.rotation = Quaternion.Slerp(helicopter.rotation, Quaternion.LookRotation(rumo), dt * 2f);
            Vector3 feixe = centro + Vector3.up - heliSpotlight.transform.position;
            if (feixe.sqrMagnitude > .001f)
                heliSpotlight.transform.rotation = Quaternion.LookRotation(feixe);
        }
    }
}
