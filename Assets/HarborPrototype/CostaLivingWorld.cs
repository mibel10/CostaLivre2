using System;
using Unity.Profiling;
using UnityEngine;
using static CostaLivre.CostaText;
using Random = UnityEngine.Random;

namespace CostaLivre
{
    /// <summary>
    /// Proximity-pooled living urban pedestrians and organic dynamic world events.
    /// </summary>
    internal sealed class CostaLivingWorld : ICostaCitizenObstacles, ICostaVizinhos
    {
        private static readonly ProfilerMarker PedestriansMarker = new("Costa.City.Pedestrians");
        private sealed class Citizen
        {
            internal CostaDailyRoutines.Profile Profile;
            internal readonly CostaCitizenLife Life = new(55);
            internal readonly CostaCitizenNavigation Navigation;
            internal Citizen(CostaCitizenNavigation.Consultas consultas) => Navigation = new(consultas);
            internal CostaCitizenProgress Progress;
            internal CostaBloqueiosDePercurso Bloqueios;
            internal CostaReacaoAoTempo Tempo;
            internal CostaSantaLuzAgenda.Cena CenaCosteira;
            internal bool VeioDaPraia;
            internal Vector3 SaidaDaVia;
            internal double SairAte;
            internal CostaVidaDaOrla.Caminhada Linha02;
            internal CostaVidaDaOrla.Cena CenaLocal;
            internal Vector3 Position, Target, DangerOrigin, RotinaAtual, VelocidadeDeRua;
            internal CostaCitizenGoal Goal;
            internal CostaCompromisso Compromisso;
            internal int Visita;
            internal CostaCitizenActivity Activity;
            internal int Generation = 1, Slot = -1, FailedPaths;
            internal bool Initialized, HasGoal, Exposed = true, Completed;
            internal double ThinkAt, MoveAt, ShelterAt, PanicUntil, RetryAt, DeadUntil, TaskAt, ObserveUntil, FimDaConversa;
            internal Citizen Conversa;
            internal int UltimoPar, SondaDeRetorno, SondaDeRota;
            internal float Speed;
            internal CostaNpcReactions.Memory Reactions;
        }

        private sealed class BodySlot
        {
            internal HarborCharacter Body;
            internal CostaNpcReactions Reactions;
            internal readonly CostaCitizenLife DetachedLife = new(55);
            internal Citizen Citizen;
            internal GameObject RainCape;
            internal Renderer CostasDaCapa, CapuzDaCapa;
            internal int TomDaCapa = -1;
            internal HarborBlockout.SilhuetaDeRua Visual;
            internal int ReplicaId, Generation;
            internal CitizenSnapshot Target;
            internal CostaCitizenRules.AngulosReplica AngulosDoAlvo;
            internal Quaternion RotacaoDoAlvo;
            internal CostaCitizenRules.OrientacaoPublicada OrientacaoDaCaptura;
            internal Vector3 EulerDaCaptura;
            internal double RecebidoEm;
            private CostaCitizenRules.ExibicaoLocal exibicao, capa;
            internal bool CapaVisivel => capa.Ativa;
            internal void Exibir(bool ativa)
            {
                // OwnsDespawn: a vida e a visibilidade deste corpo pertencem
                // ao pool; a réplica não precisa reativá-lo a cada snapshot.
                if (exibicao.Mudar(ativa)) Body.Root.gameObject.SetActive(ativa);
            }
            internal void ExibirCapa(bool ativa)
            {
                if (RainCape != null && capa.Mudar(ativa)) RainCape.SetActive(ativa);
            }
        }

        [Serializable]
        public struct CitizenSnapshot
        {
            public int id, generation;
            public Vector3 position;
            public float yaw, pitch, roll, speed, health;
            public int vital, activity, reaction;
        }

        internal enum EventType { StreetFair, CarMeet, LostPackage, MysteryMerchant, NightParty }

        private const float SpawnMin = 18f, SpawnRadius = 50f, RetireRadius = 65f;
        private readonly Citizen[] citizens;
        private readonly BodySlot[] bodies;
        // Ordem do pool preservada: empate, primeiro bloqueio e fluxo usam a mesma sequência.
        private readonly int[] vagasComMorador;
        private int totalComMorador;
        private readonly CostaRodaDeConversa roda;
        private readonly CostaCitizenVisibility observers = new();
        private readonly CostaCitizenObserver[] soloObserver = new CostaCitizenObserver[2];
        private readonly Texture2D[] wardrobe = new Texture2D[CostaPessoasDaRua.AtlasCount];
        // Propriedade da réplica; o tamanho lógico é o do quadro, nunca
        // reapresente a cauda de uma mensagem anterior.
        private readonly CitizenSnapshot[] conversaoReplica = new CitizenSnapshot[CostaCitizenRules.MaxVisible];
        private readonly int[] generations = new int[CostaCitizenRules.MaxIdentities + 1];
        private readonly HarborBlockout art;
        private readonly int visualCapacity, baselineCapacity;
        private bool weekend;
        private int authorityDay;
        private float previousHour = -1f;
        private CostaCitizenSimulationMode mode;
        private CostaCitizenWeather currentWeather;
        private CostaSantaLuzAgenda.TempoDaCosta tempoDaCosta;
        private static readonly Vector3 AmostraDaPraia = new(60, .04f, 18.4f);
        private CostaTraffic currentTraffic;
        private CostaVenueLife estabelecimentos;
        internal void ConectarEstabelecimentos(CostaVenueLife vida)
        {
            estabelecimentos = vida;
            // Se o modo já estiver online ao conectar, os balcões seguem desligados.
            vida?.SetReplicated(mode != CostaCitizenSimulationMode.Solo);
        }
        private Camera soloCamera;
        private float proximaAmeacaDeTransito;
        private double simulationNow = -1, localClock;
        private int epoch = 1, lastSequence = -1, logicalCursor;
        private Func<int, bool> cashCallback;
        private Action policeCallback;
        private double proximoRelato;
        private Vector3 pontoDoRelato;
        private double entregarRelato;
        private Citizen testemunha;
        private bool collisionDirty;
        private readonly bool constrained;
        private int spawnCursor;
        private float framePressure;
        private readonly Transform root;
        private double nextPoolCheck, proximaConversa;
        private float nextEventAt = 18f;
        private float eventEndsAt;
        private int ultimoLocalDeEvento = -1, ultimoTipoDeEvento = -1;
        private GameObject eventProp;
        private Renderer eventRenderer;
        private string chavePromptEvento, tituloPromptEvento, textoPromptEvento;
        private bool detalhePromptEvento, idiomaPromptEvento;
        private static readonly Color[] CoresDeEvento =
        {
            new(.21f,.63f,.48f), new(.22f,.58f,.82f), new(.95f,.64f,.26f),
            new(.73f,.47f,.85f), new(.94f,.45f,.61f)
        };
        private static readonly Vector3[] EventSites =
        {
            // O ponto antigo (-56,41) caía dentro da fonte. Cada largo
            // oferece chão livre para o sorteio já limitado pelo orçamento local.
            CostaCity.Largos[0].Chegada, new(42f, 0f, 106f), new(-25f, 0f, 145f),
            new(14f, 0f, CostaCity.Districts[0].Center - 14f),
            EventoNaPracaRegional(1), EventoNaPracaRegional(2),
            CostaCity.Largos[1].Chegada, CostaCity.Largos[2].Chegada
        };

        // Área livre do calçamento, afastada da bacia central e dos bancos aos lados.
        private static Vector3 EventoNaPracaRegional(int regiao) =>
            CostaCity.CentroDaPracaRegional(regiao) + new Vector3(2f, 0f, 5f);

        internal Action<Vector3> AoRelatarOcorrencia;
        internal Vector3? ActiveEventPoint { get; private set; }
        // O evento opcional só informa presença; não controla objetivo, dinheiro ou save.
        internal Vector3? FeiraDaOrlaAtiva { get; set; }
        internal string ActiveEventTitle => ActiveEventPoint.HasValue ? TituloEvento(CurrentEvent) : "";
        internal EventType CurrentEvent { get; private set; }
        internal bool EventClaimed { get; private set; }

        private readonly int tetoAnterior;
        private bool habilitarDensidadeSolo;
        private int tetoDaVez;

        private bool populacaoPreparada;
        internal CostaLivingWorld(HarborBlockout art, Transform parent, bool adiarPreparacao = false)
        {
            this.art = art;
            bool mobile = Application.isMobilePlatform;
            bool xbox = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            constrained = mobile || xbox;
            baselineCapacity = mobile ? 15 : xbox ? 21 : 30;
            tetoAnterior = CostaDensidadeDaCidade.PedestresOriginais(mobile, xbox);
            tetoDaVez = tetoAnterior;
            visualCapacity = CostaDensidadeDaCidade.Pedestres(mobile, xbox);
            bodies = new BodySlot[visualCapacity];
            vagasComMorador = new int[visualCapacity];
            roda = new CostaRodaDeConversa(visualCapacity);
            citizens = new Citizen[CostaDailyRoutines.Profiles.Length];
            root = new GameObject("Living urban population").transform;
            root.SetParent(parent, false);
            if (!adiarPreparacao)
                foreach (float _ in PrepararPopulacaoInicial(false)) { }
        }

        // Xbox/mobile: manter todas as mesmas pessoas, atlas e ordem. Cada
        // carga/construtor Unity continua indivisível, mas não agrupamos vinte
        // personagens seguidos num quadro de carregamento.
        internal System.Collections.Generic.IEnumerable<float> PrepararPopulacaoInicial(bool emFatias = true)
        {
            if (populacaoPreparada) yield break;
            int feitas = 0, total = wardrobe.Length + baselineCapacity + 2;
            for (int i = 0; i < wardrobe.Length; i++)
            {
                wardrobe[i] = Resources.Load<Texture2D>($"Harbor/Wardrobe/rua-{i + 1:00}") ??
                    Resources.Load<Texture2D>($"Harbor/Wardrobe/look-{i + 1}");
                feitas++;
                if (emFatias) yield return (float)feitas / total;
            }
            var consultas = new CostaCitizenNavigation.Consultas();
            for (int i = 0; i < citizens.Length; i++)
                citizens[i] = new Citizen(consultas) { Profile = CostaDailyRoutines.Profiles[i] };
            feitas++;
            if (emFatias) yield return (float)feitas / total;
            for (int i = 0; i < baselineCapacity; i++)
            {
                EnsureBody(i);
                feitas++;
                if (emFatias) yield return (float)feitas / total;
            }
            eventProp = art.Box("Dynamic event crate", Vector3.zero, new Vector3(1.1f, 0.7f, 1.1f),
                new Color(0.84f, 0.56f, 0.96f), solid: false, bake: false);
            eventRenderer = eventProp.GetComponent<Renderer>();
            eventProp.SetActive(false);
            populacaoPreparada = true;
            if (emFatias) yield return 1f;
        }

        internal void BindCallbacks(System.Func<int, bool> onCashDropped, System.Action onPoliceCalled)
        {
            cashCallback = onCashDropped;
            policeCallback = onPoliceCalled;
            for (int i = 0; i < bodies.Length; i++)
            {
                if (bodies[i] == null) continue;
                // A recompensa online precisa de vítima validada pelo host; nunca chamar cash_pickup legado.
                bodies[i].Reactions.OnCashDropped = mode == CostaCitizenSimulationMode.Solo ? cashCallback : null;
                bodies[i].Reactions.OnPoliceCalled = mode == CostaCitizenSimulationMode.Replica ? null : policeCallback;
            }
        }

        private double proximaBatida;

        internal void ReagirABatida(Vector3 ponto, float alcance)
        {
            if (mode != CostaCitizenSimulationMode.Solo || !CostaVidaDaOrla.NaRua(ponto.x,ponto.y,ponto.z))
            {
                AlertDanger(ponto, alcance);
                return;
            }
            double agora = Math.Max(0,simulationNow);
            if (agora < proximaBatida) return;
            proximaBatida = agora + 2.4d;

            // Só os dois corpos próximos. Uma parede bloqueia a reação;
            // cidadãos distantes/invisíveis não interrompem rotas ou conversas.
            Citizen primeiro = null, segundo = null;
            float d1 = 15f * 15f, d2 = d1;
            foreach (var vaga in bodies)
            {
                Citizen c = vaga?.Citizen;
                if (c == null || !c.Life.Alive || !Tranquilo(vaga.Reactions) ||
                    c.SairAte > agora || c.PanicUntil > agora || c.ObserveUntil > agora ||
                    c.Position.x < 24f || c.Position.x > 62f || c.Position.z < 22f || c.Position.z > 41f) continue;
                float d = (c.Position - ponto).sqrMagnitude;
                if (d >= d2) continue;
                if (d < d1)
                {
                    segundo = primeiro; d2 = d1;
                    primeiro = c; d1 = d;
                }
                else { segundo = c; d2 = d; }
            }

            for (int i = 0; i < 2; i++)
            {
                Citizen c = i == 0 ? primeiro : segundo;
                if (c == null) break;
                Vector3 olhos = c.Position + Vector3.up * 1.51f;
                Vector3 rumo = new Vector3(ponto.x,1.48f,ponto.z) - olhos;
                if (rumo.sqrMagnitude > 2.25f && Physics.Raycast(olhos, rumo.normalized,
                    rumo.magnitude - 1.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (c.Position.z <= 35f || i == 0 && c.Position.z <= 37f && rumo.sqrMagnitude <= 11.6f * 11.6f)
                {
                    var saida = CostaVidaDaOrla.Recuo(c.Position.x, c.Position.z, ponto.x);
                    Afastar(c,ponto,agora,2.45d);
                    c.SaidaDaVia = NaOrla(saida);
                    c.SairAte = agora + 2.45d;
                }
                else
                {
                    c.Conversa = null;
                    c.DangerOrigin = ponto;
                    c.ObserveUntil = agora + (i == 0 ? 1.65d : 1.12d);
                }
            }
        }

        internal void AlertDanger(Vector3 origin, float radius)
        {
            if (!CostaCitizenNavigation.Finite(origin) || !CostaCitizenRules.Finite(radius) || radius <= 0) return;
            float rSq = radius * radius;
            for (int i = 0; i < citizens.Length; i++)
            {
                Citizen c = citizens[i];
                if (!c.Initialized || !c.Life.Alive || mode == CostaCitizenSimulationMode.Replica) continue;
                Vector3 delta = c.Position - origin;
                if (delta.sqrMagnitude <= rSq)
                {
                    double now = Math.Max(simulationNow, 0);
                    // Eventos repetidos não congelam o pedestre interessado indefinidamente.
                    if (c.PanicUntil > now || c.ObserveUntil > now && delta.sqrMagnitude > 36f) continue;
                    switch (CostaCitizenRules.WitnessResponse(c.Profile.Id, delta.sqrMagnitude))
                    {
                        case 1:
                            Afastar(c, origin, now, 7d);
                            break;
                        case 2:
                            c.Conversa = null;
                            c.ObserveUntil = now + 1.4d;
                            break;
                        default: continue;
                    }
                    c.DangerOrigin = origin;
                }
            }
        }

        internal void PerceberDisparo(Vector3 origem, float alcance)
        {
            AlertDanger(origem, alcance);
            if (mode != CostaCitizenSimulationMode.Solo || simulationNow < proximoRelato ||
                !CostaCitizenNavigation.Finite(origem))
                return;
            proximoRelato = simulationNow + 4d;
            Citizen melhor = null;
            float menor = alcance * alcance;
            foreach (BodySlot slot in bodies)
            {
                Citizen c = slot?.Citizen;
                if (c == null || !c.Life.Alive || slot.Reactions.IsLaunched ||
                    slot.Reactions.IsIntimidated) continue;
                Vector3 delta = origem - c.Position;
                float d = delta.sqrMagnitude;
                if (d >= menor) continue;
                menor = d;
                melhor = c;
            }
            if (melhor == null) return;
            testemunha = melhor;
            Vector3 olhos = melhor.Position + Vector3.up * 1.5f;
            Vector3 alvo = origem + Vector3.up * 1.35f;
            Vector3 rumo = alvo - olhos;
            bool viu = menor < 18f * 18f && !Physics.Raycast(olhos, rumo.normalized, Mathf.Max(0f, rumo.magnitude - .82f),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float erro = viu ? 0f : 5f;
            pontoDoRelato = origem + new Vector3(erro, 0f, -erro);
            entregarRelato = simulationNow + (viu ? 1.8d : 3.2d);
        }

        private static void Afastar(Citizen c, Vector3 origem, double agora, double duracao)
        {
            if (agora >= c.PanicUntil || c.Completed && c.Goal == CostaCitizenGoal.Escape)
            {
                c.HasGoal = false;
                c.ThinkAt = 0;
            }
            c.Conversa = null;
            c.ObserveUntil = 0;
            c.DangerOrigin = origem;
            c.PanicUntil = Math.Max(c.PanicUntil, agora + duracao);
        }

        internal void ReagirAVeiculo(CostaVehicle veiculo)
        {
            float agora = Time.time;
            if (mode != CostaCitizenSimulationMode.Solo || veiculo == null ||
                veiculo.Speed < 4.8f || agora < proximaAmeacaDeTransito)
                return;
            proximaAmeacaDeTransito = agora + .18f;
            Vector3 frente = veiculo.Root.forward;
            frente.y = 0f;
            if (frente.sqrMagnitude < .1f) return;
            frente.Normalize();
            Vector3 direita = new(frente.z, 0f, -frente.x);
            Vector3 origem = veiculo.Root.position;
            double tempo = Math.Max(simulationNow, 0d);
            foreach (BodySlot slot in bodies)
            {
                Citizen c = slot?.Citizen;
                if (c == null || !c.Life.Alive || c.SairAte > tempo ||
                    slot.Reactions.IsLaunched || slot.Reactions.IsRecovering) continue;
                Vector3 delta = c.Position - origem;
                int lado = CostaCitizenRules.LadoDeSaida(c.Profile.Id, veiculo.SignedSpeed,
                    Vector3.Dot(delta, frente), Vector3.Dot(delta, direita), delta.y);
                if (lado == 0) continue;
                Afastar(c, origem, tempo, 2.8d);
                c.SaidaDaVia = c.Position + direita * (lado * 5.4f);
                c.SairAte = tempo + 2.8d;
                c.HasGoal = false;
                c.ThinkAt = 0d;
            }
        }

        internal void Update(Vector3 viewer, float hour, bool dangerActive, int orcamentoDoMundo = 0,
            Vector3? segundo = null, Camera segundaCamera = null, CostaCitizenWeather? climaDaRua = null,
            double? segundosDoDiaSalvo = null, bool maisMoradores = false)
        {
            habilitarDensidadeSolo = maisMoradores;
            if (mode != CostaCitizenSimulationMode.Solo || Time.deltaTime <= 0f) return;
            if (soloCamera == null) soloCamera = Camera.main;
            soloObserver[0] = new CostaCitizenObserver(viewer, soloCamera, emPerseguicao: dangerActive);
            soloObserver[1] = segundo.HasValue ? new CostaCitizenObserver(segundo.Value, segundaCamera) : default;
            if (!climaDaRua.HasValue)
            {
                var natural = HarborWeather.Conditions.At(hour);
                climaDaRua = new CostaCitizenWeather(natural.Rain, natural.Mist);
            }
            localClock += Mathf.Min(Time.deltaTime, .1f);
            TickAuthority(Time.deltaTime, localClock, hour, soloObserver, segundo.HasValue ? 2 : 1,
                climaDaRua.Value, CostaTraffic.Current, dangerActive, orcamentoDoMundo, segundosDoDiaSalvo);
            if (testemunha != null && simulationNow >= entregarRelato)
            {
                if (testemunha.Life.Alive && testemunha.Slot >= 0 &&
                    bodies[testemunha.Slot].Reactions is { IsIntimidated: false, IsLaunched: false })
                    AoRelatarOcorrencia?.Invoke(pontoDoRelato);
                testemunha = null;
            }
            UpdateDynamicEvents(viewer, hour, Time.time);
        }

        public void SetReplicated(bool replica) => SetMode(replica ? CostaCitizenSimulationMode.Replica : CostaCitizenSimulationMode.Host, epoch);

        internal void SetMode(CostaCitizenSimulationMode value, int worldEpoch = 1)
        {
            if (worldEpoch <= 0) throw new ArgumentOutOfRangeException(nameof(worldEpoch));
            if (value == mode && epoch == worldEpoch) return;
            HidePopulation();
            mode = value;
            epoch = worldEpoch;
            lastSequence = -1;
            simulationNow = -1;
            localClock = 0;
            authorityDay = 0;
            previousHour = -1f;
            tempoDaCosta = default;
            FeiraDaOrlaAtiva = null;
            proximaBatida = 0d;
            proximaAmeacaDeTransito = 0;
            proximaConversa = 0;
            roda.Reiniciar();
            Array.Clear(generations, 0, generations.Length);
            foreach (BodySlot slot in bodies)
                if (slot != null)
                {
                    slot.Reactions.SetReplica(value == CostaCitizenSimulationMode.Replica || value == CostaCitizenSimulationMode.Disabled);
                    // Uma réplica jamais pode escrever na vida lógica solo anteriormente ligada à vaga.
                    slot.Reactions.BindLife(slot.DetachedLife);
                }
            foreach (Citizen c in citizens)
            {
                c.MoveAt = c.ThinkAt = c.RetryAt = c.PanicUntil = c.ObserveUntil = 0;
                // Prazos do relógio anterior (host usa realtime; solo reinicia) não valem no novo modo.
                c.DeadUntil = c.ShelterAt = c.TaskAt = c.FimDaConversa = 0;
                c.Conversa = null;
                c.UltimoPar = c.SondaDeRetorno = c.SondaDeRota = 0;
                c.FailedPaths = 0;
                c.Bloqueios = default;
                c.Progress = default;
                c.VelocidadeDeRua = default;
                c.Tempo = default;
                c.CenaCosteira = default;
                c.VeioDaPraia = false;
                c.SairAte = 0;
                c.Exposed = true;
                c.Linha02 = default;
                c.CenaLocal = default;
                c.Navigation.Clear();
                c.HasGoal = false;
                c.Reactions = default;
            }
            if (currentTraffic != null) currentTraffic.SetCitizenObstacles(
                value is CostaCitizenSimulationMode.Solo or CostaCitizenSimulationMode.Host ? this : null);
            // Atendentes de balcão não estão no snapshot: desligados online em todos os peers.
            estabelecimentos?.SetReplicated(value != CostaCitizenSimulationMode.Solo);
            BindCallbacks(cashCallback, policeCallback);
        }

        internal void UpdateAuthoritative(CostaCitizenObserver[] views, float hour, bool danger, float delta)
        {
            if (mode != CostaCitizenSimulationMode.Host) return;
            var weather = HarborWeather.Conditions.At(hour);
            localClock += Mathf.Clamp(delta, 0, .1f);
            TickAuthority(delta, localClock, hour, views, views?.Length ?? 0,
                new CostaCitizenWeather(weather.Rain, weather.Mist), CostaTraffic.Current, danger);
        }

        internal void TickAuthority(float delta, double now, float hour, CostaCitizenObserver[] views,
            int count, CostaCitizenWeather weather, CostaTraffic traffic = null, bool dangerActive = false,
            int orcamentoDoMundo = 0, double? segundosDoDiaSalvo = null)
        {
            if (!populacaoPreparada || mode is CostaCitizenSimulationMode.Replica or CostaCitizenSimulationMode.Disabled ||
                !CostaCitizenRules.Finite(delta) || delta <= 0 || !CostaCitizenRules.Finite(now) || now < 0 ||
                !CostaCitizenRules.Finite(hour) || now <= simulationNow) return;
            if (!observers.Set(views,count))
            {
                traffic?.InvalidarObservadores();
                return;
            }
            using var profiling = PedestriansMarker.Auto();
            simulationNow = now;
            delta = Mathf.Min(delta, .1f);
            hour = CostaCitizenRules.Hour(hour);
            if (mode == CostaCitizenSimulationMode.Solo)
                weekend = CostaCitizenRules.Weekend(
                    (segundosDoDiaSalvo ?? now) + HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour),
                    HarborDaylight.CycleSeconds);
            else
            {
                // O dia vira na virada do ciclo (06:00), como no solo — não à meia-noite.
                if (previousHour >= 0f && previousHour < 6f && hour >= 6f)
                    authorityDay = (authorityDay + 1) % 7;
                weekend = authorityDay is 1 or 2;
            }
            previousHour = hour;
            currentWeather = weather;
            bool choveNaCosta = tempoDaCosta.Atualizar(weather.RainAt(AmostraDaPraia), now);
            currentTraffic = traffic;
            if (traffic != null)
            {
                traffic.SetObservers(views, count);
                traffic.SetCitizenObstacles(this);
            }
            framePressure = CostaPressaoDeQuadro.Atualizar(framePressure, Time.unscaledDeltaTime, delta);
            if (mode == CostaCitizenSimulationMode.Solo)
                framePressure = Mathf.Max(framePressure, Mathf.Clamp(orcamentoDoMundo, 0, 4) * .19f);
            if (mode == CostaCitizenSimulationMode.Solo && now >= proximaConversa && !dangerActive)
            {
                proximaConversa = now + (constrained ? 3.8d : 2.2d);
                FormarConversa(now);
            }
            // Orçamento de até dois cálculos de caminho/inicializações por tick.
            int paths = mode == CostaCitizenSimulationMode.Solo && orcamentoDoMundo >= 3 && !dangerActive ? 1 : 2;
            bool podeSondarRetorno = true;
            int indiceLogico = logicalCursor;
            bool extrasPermitidos = mode == CostaCitizenSimulationMode.Solo && habilitarDensidadeSolo && !(framePressure >= .48f);
            for (int n = 0; n < citizens.Length; n++)
            {
                Citizen c = citizens[indiceLogico];
                if (++indiceLogico == citizens.Length) indiceLogico = 0;
                float distanciaExtra = 0f;
                bool distanciaExtraCalculada = false;
                if (c.Profile.Id > CostaDensidadeDaCidade.PerfisOriginais && c.Slot < 0)
                {
                    if (!extrasPermitidos) continue;
                    distanciaExtra = observers.DistanceSquared(c.Initialized ? c.Position : c.Profile.Home);
                    if (distanciaExtra > 120f * 120f) continue;
                    // Um corpo ainda não inicializado pode adquirir outra
                    // posição em FindPoint; somente o já existente é idêntico.
                    distanciaExtraCalculada = c.Initialized;
                }
                BodySlot slot = c.Slot >= 0 ? bodies[c.Slot] : null;
                const double passoLogico = 1d;
                if (slot != null)
                {
                    slot.Reactions.TickAuthority(delta, now);
                    c.Position = slot.Body.Root.position;
                }
                // Sem corpo, nenhuma animação precisa da distância. Preserve os
                // prazos de pensamento, passo e planejamento, bem como as reações.
                else if (!dangerActive && c.Initialized && c.Life.Alive && c.SairAte == 0d &&
                    now < c.ThinkAt && now - c.MoveAt < passoLogico &&
                    (paths <= 0 || now < c.RetryAt || c.Completed || c.Navigation.HasPath))
                    continue;
                bool moradorDaOrla = mode == CostaCitizenSimulationMode.Solo && CostaVidaDaOrla.Morador(c.Profile.Id);
                bool noturno = c.Profile.NightShift || moradorDaOrla && CostaVidaDaOrla.Noturno(c.Profile.Id);
                int vagaNaCosta = c.Profile.VagaNaCosta;
                if (!c.Initialized)
                {
                    if (paths > 0 && now >= c.RetryAt)
                    {
                        paths--;
                        var turno = TurnoDaRua(c.Profile.Id, hour, noturno);
                        var cena = moradorDaOrla ? CostaVidaDaOrla.Agenda(c.Profile.Id, hour, ref turno) : default;
                        var costa = vagaNaCosta >= 0
                            ? CostaSantaLuzAgenda.Agenda(c.Profile.Id, hour, weekend, choveNaCosta, ref turno)
                            : CostaSantaLuzAgenda.Cena.Nenhuma;
                        CostaCitizenGoal inicio = turno.Meta;
                        Vector3 seed = moradorDaOrla && CostaVidaDaOrla.Destino(cena, c.Profile.Id, inicio, 0, 0, out var endereco)
                            ? NaOrla(endereco) : EnderecoDoTurno(c.Profile, turno, inicio, hour, weekend, vagaNaCosta, costa);
                        bool inicializarSobTeto = costa == CostaSantaLuzAgenda.Cena.Recolhimento;
                        if (inicializarSobTeto && (c.FailedPaths & 1) != 0)
                            seed = NaCosta(CostaSantaLuzAgenda.Abrigo(vagaNaCosta, segundoTeto: true));
                        c.Initialized = FindPoint(c, seed, inicializarSobTeto, out c.Position);
                        if (inicializarSobTeto) c.FailedPaths = c.Initialized ? 0 : (c.FailedPaths + 1) & 7;
                        c.RetryAt = now + 5;
                        c.MoveAt = now;
                    }
                    if (!c.Initialized) continue;
                }
                if (!c.Life.Alive)
                {
                    slot?.Body.GuardarObjetos();
                    c.Activity = slot?.Reactions.IsLaunched == true ? CostaCitizenActivity.Injured : CostaCitizenActivity.Dead;
                    c.Speed = 0;
                    if (c.DeadUntil == 0) c.DeadUntil = now + 120;
                    if (slot == null && now >= c.DeadUntil && observers.CanChange(c.Position))
                    {
                        Vector3 home = c.Profile.Point(CostaCitizenGoal.Home);
                        if (FindPoint(c, home, false, out Vector3 newHome))
                        {
                            int generation = CostaCitizenRules.GenerationAfter(c.Generation);
                            if (generation > 0)
                            {
                                c.Generation = generation;
                                c.Life.Reset(55);
                                c.Position = newHome;
                                c.DeadUntil = c.SairAte = c.PanicUntil = c.ThinkAt = c.ObserveUntil = c.ShelterAt = 0;
                                c.Conversa = null;
                                c.FimDaConversa = 0;
                                c.UltimoPar = c.SondaDeRetorno = 0;
                                c.Tempo = default;
                                c.CenaCosteira = default;
                                c.VeioDaPraia = false;
                                c.Exposed = true;
                                c.HasGoal = false;
                                c.Completed = false;
                                c.Activity = CostaCitizenActivity.Home;
                                c.Reactions = default;
                            }
                        }
                    }
                    continue;
                }
                float distance = distanciaExtraCalculada ? distanciaExtra : observers.DistanceSquared(c.Position);
                // Encerrar a esquiva mesmo se já havia outra ameaça. Não
                // permanecer na borda da rua com o antigo destino concluído.
                if (c.SairAte > 0 && now >= c.SairAte)
                {
                    c.SairAte = 0;
                    c.HasGoal = false;
                    c.ThinkAt = 0;
                }
                if (dangerActive && now >= c.SairAte &&
                    observers.PerseguicaoProxima(c.Position, out Vector3 perigo))
                    Afastar(c, perigo, now, 3.5d);
                CostaNpcReactions reaction = slot?.Reactions;
                if (reaction != null && (reaction.IsLaunched || reaction.IsRecovering || reaction.IsIntimidated ||
                    reaction.Surrender == CostaNpcReactions.SurrenderState.CallingPolice))
                {
                    c.Activity = reaction.IsLaunched || reaction.IsRecovering ? CostaCitizenActivity.Injured :
                        reaction.IsIntimidated ? CostaCitizenActivity.Surrendered : CostaCitizenActivity.CallingPolice;
                    c.Speed = 0;
                    c.MoveAt = now;
                    c.Progress = default;
                    c.HasGoal = false;
                    c.Conversa = null;
                    c.ThinkAt = 0;
                    Animate(c, distance);
                    continue;
                }
                if (reaction?.Surrender == CostaNpcReactions.SurrenderState.Fleeing && now >= c.SairAte)
                    Afastar(c, reaction.ThreatOrigin, now, 1d);
                if (slot != null && now < c.ObserveUntil && now >= c.PanicUntil)
                {
                    c.Speed = 0f;
                    c.MoveAt = now;
                    c.Progress = default;
                    Vector3 toward = c.DangerOrigin - c.Position; toward.y = 0f;
                    if (toward.sqrMagnitude > .04f)
                        slot.Body.Root.rotation = Quaternion.RotateTowards(slot.Body.Root.rotation,
                            Quaternion.LookRotation(toward), delta * 160f);
                    slot.Body.Morador(art, c.Profile.Id, c.Activity, 0f, distance, (float)now, constrained,
                        c.DangerOrigin + Vector3.up * .87f);
                    continue;
                }
                if (slot != null && c.Conversa != null)
                {
                    Citizen par = c.Conversa;
                    if (c.FimDaConversa > now && par.Slot >= 0 && par.Life.Alive &&
                        par.Conversa != null && par.FimDaConversa == c.FimDaConversa &&
                        par.PanicUntil <= now && par.ObserveUntil <= now && c.PanicUntil <= now &&
                        Tranquilo(bodies[par.Slot].Reactions) &&
                        (par.Position - c.Position).sqrMagnitude < 3.9f * 3.9f)
                    {
                        c.MoveAt = now;
                        c.Speed = 0f;
                        c.Progress = default;
                        Vector3 rumo = par.Position - c.Position;
                        rumo.y = 0f;
                        if (rumo.sqrMagnitude > .04f)
                            slot.Body.Root.rotation = Quaternion.RotateTowards(slot.Body.Root.rotation,
                                Quaternion.LookRotation(rumo), delta * 140f);
                        slot.Body.Morador(art, c.Profile.Id, c.Activity, 0f, distance, (float)now, constrained,
                            par.Position + Vector3.up * 1.61f, true);
                        continue;
                    }
                    c.Conversa = null;
                }
                if (now >= c.ThinkAt)
                {
                    float chuvaLocal = currentWeather.RainAt(c.Position);
                    if (slot != null && mode == CostaCitizenSimulationMode.Solo && distance < 35f * 35f)
                        ApplyRainCape(c, slot, chuvaLocal);
                    c.ThinkAt = now + (distance < 30 * 30 ? .25 :
                        distance < 65 * 65 ? framePressure > .45f && mode == CostaCitizenSimulationMode.Solo ? .96 : .65 :
                        framePressure > .55f && mode == CostaCitizenSimulationMode.Solo ? 2.8 : 2);
                    bool perdeuTeto = false;
                    if (now >= c.ShelterAt && (chuvaLocal >= .28f ||
                        c.Goal == CostaCitizenGoal.Shelter))
                    {
                        c.ShelterAt = now + 2;
                        bool protegido = !c.Exposed && c.Completed && c.Goal == CostaCitizenGoal.Shelter;
                        c.Exposed = !CostaCitizenNavigation.Covered(c.Position);
                        // Só reabrir quando o teto confirmado sumir durante
                        // a chuva. Não repetir a busca se já estava exposto.
                        perdeuTeto = protegido && c.Exposed && chuvaLocal >= .30f;
                    }
                    var turno = TurnoDaRua(c.Profile.Id, hour, noturno);
                    var cena = moradorDaOrla ? CostaVidaDaOrla.Agenda(c.Profile.Id, hour, ref turno) : default;
                    var costa = vagaNaCosta >= 0
                        ? CostaSantaLuzAgenda.Agenda(c.Profile.Id, hour, weekend, choveNaCosta, ref turno)
                        : CostaSantaLuzAgenda.Cena.Nenhuma;
                    if (CostaSantaLuzAgenda.IrAFeira(vagaNaCosta, costa,
                        mode == CostaCitizenSimulationMode.Solo && turno.Meta != CostaCitizenGoal.Work &&
                        FeiraDaOrlaAtiva is Vector3 feira && (feira - c.Position).sqrMagnitude < 32f * 32f,
                        choveNaCosta, chuvaLocal, dangerActive || now < c.PanicUntil))
                    {
                        costa = CostaSantaLuzAgenda.Cena.Feira;
                        turno = new(CostaPeriodo.Praca);
                    }
                    bool naAreia = vagaNaCosta >= 0 && CostaCity.NaPraia(c.Position);
                    // Um banhista permanece no abrigo enquanto o temporal estiver na
                    // praia, mesmo se a pancada tiver uma borda mais seca no passeio.
                    c.VeioDaPraia = choveNaCosta && (c.VeioDaPraia || naAreia);
                    float chuvaParaTurno = c.VeioDaPraia ? Mathf.Max(chuvaLocal, .44f) : chuvaLocal;
                    bool buscandoAbrigo = c.HasGoal && c.Goal == CostaCitizenGoal.Shelter && !c.Completed;
                    CostaCitizenGoal goal = c.Tempo.Decidir(turno, now, chuvaParaTurno, c.Exposed, now < c.PanicUntil,
                        buscandoAbrigo ? c.FailedPaths : 0, buscandoAbrigo ? c.Bloqueios.Falhas : 0);
                    Vector3 agenda = goal == CostaCitizenGoal.Escape ? c.DangerOrigin
                        : goal == CostaCitizenGoal.Shelter ? (vagaNaCosta >= 0
                            ? NaCosta(CostaSantaLuzAgenda.Abrigo(vagaNaCosta)) : c.Profile.Shelter)
                        : EnderecoDoTurno(c.Profile, turno, goal, hour, weekend, vagaNaCosta, costa);
                    if (moradorDaOrla)
                    {
                        if (goal == CostaCitizenGoal.Shelter && c.HasGoal && c.Goal == goal)
                            agenda = c.RotinaAtual;
                        else if (CostaVidaDaOrla.Destino(cena, c.Profile.Id, goal, c.Position.x, c.Position.z, out var endereco))
                            agenda = NaOrla(endereco);
                    }
                    bool pontoDaQuadra = mode == CostaCitizenSimulationMode.Solo && goal == CostaCitizenGoal.Leisure &&
                        CostaPessoasDaRua.Treino(c.Profile.Id, hour, weekend);
                    if (!pontoDaQuadra && goal == CostaCitizenGoal.Leisure && costa == CostaSantaLuzAgenda.Cena.Nenhuma &&
                        turno.Periodo is not (CostaPeriodo.Passeio or CostaPeriodo.Praca) && c.Profile.Id % 3 == 0 &&
                        estabelecimentos?.DestinoDeCliente(c.Profile.Id,
                            vagaNaCosta < 0 ? c.Profile.Leisure : NaCosta(CostaSantaLuzAgenda.Calcada(vagaNaCosta)),
                            hour, out Vector3 mercado) == true)
                        agenda = mercado;
                    if (!pontoDaQuadra && mode == CostaCitizenSimulationMode.Solo && goal == CostaCitizenGoal.Leisure &&
                        costa == CostaSantaLuzAgenda.Cena.Nenhuma && c.Profile.Id % 4 == 1 && ActiveEventPoint is Vector3 encontro &&
                        (encontro - c.Profile.Leisure).sqrMagnitude < 55f * 55f)
                    {
                        float lado = (c.Profile.Id % 3 - 1) * 1.8f;
                        agenda = encontro + new Vector3(lado, 0f, 2.8f + lado * .25f);
                    }
                    bool mudouParada = goal == CostaCitizenGoal.Leisure &&
                        (c.Compromisso.Periodo != turno.Periodo || c.CenaLocal != cena || c.CenaCosteira != costa);
                    c.CenaLocal = cena;
                    c.CenaCosteira = costa;
                    c.Compromisso = turno;
                    if (!c.HasGoal || goal != c.Goal || mudouParada || perdeuTeto ||
                        (agenda - c.RotinaAtual).sqrMagnitude > 9f)
                    {
                        c.Visita = 0;
                        c.Goal = goal;
                        c.RotinaAtual = agenda;
                        c.Linha02 = moradorDaOrla && goal != CostaCitizenGoal.Escape
                            ? CostaVidaDaOrla.Caminhada.Iniciar(c.Position.x, c.Position.z, agenda.x, agenda.z) : default;
                        c.Target = goal == CostaCitizenGoal.Escape
                            ? (now < c.SairAte ? c.SaidaDaVia : EscapePoint(c))
                            : c.Linha02.Ativa ? NaOrla(c.Linha02.Proximo) : agenda;
                        c.Navigation.Clear();
                        c.HasGoal = true;
                        c.Completed = false;
                        c.Progress = default;
                        c.FailedPaths = c.SondaDeRota = 0;
                        c.Bloqueios = default;
                        c.RetryAt = now;
                    }
                    else if (c.Completed && now >= c.TaskAt && (goal is CostaCitizenGoal.Work or CostaCitizenGoal.Leisure))
                    {
                        // Só mudar de posto depois de permanecer no destino.
                        c.Visita = (c.Visita + 1) & 255;
                        c.SondaDeRota = 0;
                        c.Target = cena == CostaVidaDaOrla.Cena.Cooper
                            ? NaOrla(CostaVidaDaOrla.RetornoCooper(c.Visita))
                            : TarefaCosteira(c, turno, moradorDaOrla);
                        c.Completed = (c.Target - c.Position).sqrMagnitude < .15f * .15f;
                        if (c.Completed) c.TaskAt = now + turno.Permanencia(c.Profile.Id, c.Visita);
                        c.Navigation.Clear();
                        c.RetryAt = now;
                    }
                }
                if (!c.Completed && !c.Navigation.HasPath && now >= c.RetryAt && paths > 0)
                {
                    paths--;
                    c.RetryAt = now + 1.2 + c.Profile.Id % 4 * .2;
                    Transform own = slot?.Body.Root;
                    // Não substituir um ponto de faixa ocupado por outro até 3,2 m
                    // afastado na pista. Aguarde a vaga sem desviar do sinal.
                    Vector3 target;
                    if (c.Linha02.Ativa) c.Target = NaOrla(c.Linha02.Proximo);
                    // Alterna entre os dois tetos em tentativas sucessivas.
                    // Cada morador mantém uma única busca no orçamento do tick.
                    bool sobTeto = c.Goal == CostaCitizenGoal.Shelter ||
                        c.Goal == CostaCitizenGoal.Leisure && c.CenaCosteira == CostaSantaLuzAgenda.Cena.Recolhimento;
                    bool livre = c.Linha02.Ativa
                        ? c.Navigation.Sample(c.Target, own, out target) && (target - c.Target).sqrMagnitude < .30f * .30f
                        : sobTeto && vagaNaCosta >= 0 && (c.FailedPaths & 1) != 0
                            ? FindPoint(c, NaCosta(CostaSantaLuzAgenda.Abrigo(vagaNaCosta, segundoTeto: true)), true,
                                out target, c.FailedPaths + c.SondaDeRota)
                            : FindPoint(c, c.Target, sobTeto, out target, c.FailedPaths + c.SondaDeRota);
                    if (livre && c.Navigation.Plan(c.Position, target, own))
                    {
                        // A projeção livre não substitui o endereço da agenda.
                        // Após um bloqueio, a nova busca parte do endereço original.
                        c.FailedPaths = 0;
                    }
                    else
                    {
                        // Repetir sem overflow: 78 preserva os ciclos de 2, 3 e 13 tentativas.
                        c.FailedPaths = c.FailedPaths >= 85 ? 8 : c.FailedPaths + 1;
                        // Fracasso por destino ocupado ou rota isolada não
                        // autoriza deslocar um morador que já pisa na malha.
                        if (c.FailedPaths % 3 == 0)
                            TentarRetorno(c, slot, ref podeSondarRetorno, soForaDaMalha: true);
                        c.Activity = CostaCitizenActivity.WaitingPath;
                        if (c.FailedPaths >= 3 && c.Goal == CostaCitizenGoal.Escape)
                            c.Target = EscapePoint(c) + new Vector3(c.FailedPaths % 2 == 0 ? 3 : -3, 0, 2);
                        // Caminho inválido nunca vira deslocamento em linha reta ou teleporte visível.
                        c.RetryAt = now + Math.Min(8, 1.2 * c.FailedPaths);
                    }
                }
                double movePeriod = slot == null ? passoLogico : distance > 45 * 45 ? .2 : distance > 30 * 30 ? .08 : 0;
                // Só no jogo solo. Não atrase reações próximas, travessias ou fugas,
                // nem mude a cadência do estado replicado pelo anfitrião.
                if (mode == CostaCitizenSimulationMode.Solo && framePressure > .45f &&
                    distance > 60 * 60 && c.Goal != CostaCitizenGoal.Escape &&
                    c.Activity != CostaCitizenActivity.WaitingTraffic)
                {
                    movePeriod = slot == null ? 1.15 : .23;
                }
                if (now - c.MoveAt >= movePeriod)
                {
                    float dt = Mathf.Min(slot == null ? 1.2f : .24f, (float)(now - c.MoveAt));
                    c.MoveAt = now;
                    Vector3 before = c.Position;
                    bool waiting = false;
                    float speed = c.Goal == CostaCitizenGoal.Escape ? 4.8f : c.Profile.Speed *
                        Mathf.Lerp(1f, 1.18f, currentWeather.RainAt(c.Position)) *
                        (c.Goal == CostaCitizenGoal.Shelter ? CostaSantaLuzAgenda.RitmoDeAbrigo(c.VeioDaPraia) : c.Compromisso.Ritmo);
                    if (CostaVidaDaOrla.NoCooper(c.CenaLocal, c.Goal, c.Position.x, c.Position.z))
                        speed = 3.25f;
                    if (c.Navigation.HasPath)
                    {
                        bool fisico = slot != null || c.Linha02.Ativa && distance < RetireRadius * RetireRadius;
                        // Uma leitura a cada 100/160 ms, limitada ao pool. Fora
                        // de cena e nas faixas da Linha 02 manter a rota exata.
                        if (c.Navigation.LerFluxo(c.Position, now, speed, observers,
                            slot != null && !c.Linha02.Ativa && distance < 45f * 45f,
                            constrained || framePressure > .45f))
                        {
                            for (int v = 0; v < totalComMorador; v++)
                            {
                                var outro = bodies[vagasComMorador[v]];
                                if (outro?.Citizen is Citizen vizinho && vizinho != c && vizinho.Life.Alive)
                                    c.Navigation.ConsiderarPassagem(vizinho.Position,
                                        vizinho.Speed > .01f ? vizinho.VelocidadeDeRua : default);
                            }
                        }
                        int cursorAnterior = c.Navigation.Cursor;
                        c.Navigation.Step(ref c.Position, speed * dt, slot?.Body.Root, fisico,
                            observers, currentTraffic, out waiting);
                        if (slot != null && TooCloseToCitizen(c, c.Position))
                        {
                            c.Position = before;
                            c.Navigation.RecusarPasso(cursorAnterior);
                        }
                        c.Completed = !c.Navigation.HasPath &&
                            (c.Position - c.Navigation.Destination).sqrMagnitude < .5f * .5f;
                        if (c.Completed && c.Linha02.Ativa)
                        {
                            c.Linha02.Avancar();
                            c.Target = c.Linha02.Ativa ? NaOrla(c.Linha02.Proximo) : c.RotinaAtual;
                            c.Completed = false;
                            c.Progress = default;
                            c.RetryAt = now;
                        }
                        else if (c.Completed)
                            c.TaskAt = now + (c.CenaLocal == CostaVidaDaOrla.Cena.Cooper ? 1.7d :
                                c.Compromisso.Permanencia(c.Profile.Id, c.Visita));
                    }
                    c.VelocidadeDeRua = dt > 0 ? (c.Position - before) / dt : default;
                    c.Speed = c.VelocidadeDeRua.magnitude;
                    c.Activity = waiting ? CostaCitizenActivity.WaitingTraffic :
                        c.Navigation.HasPath && c.Navigation.Cedendo && c.Goal != CostaCitizenGoal.Escape
                            ? CostaCitizenActivity.Yielding : ActivityFor(c);
                    bool shouldMove = c.Navigation.HasPath && !waiting;
                    int stuck = c.Progress.Tick(now, c.Position.x, c.Position.z, shouldMove);
                    int bloqueios = c.Bloqueios.Atualizar(c.Position.x, c.Position.z, stuck > 0);
                    if (stuck > 0)
                    {
                        // Mesmo centro e orçamento, mas não repetir a primeira
                        // amostra cujo trajeto foi bloqueado por uma colisão.
                        c.SondaDeRota = CostaCitizenNavigation.OrdemDaAmostra(1, c.SondaDeRota);
                        c.Navigation.Clear();
                        c.RetryAt = now + stuck * .5;
                        c.Completed = false;
                        c.Activity = CostaCitizenActivity.WaitingPath;
                        if (bloqueios >= 3 && TentarRetorno(c, slot, ref podeSondarRetorno))
                            before = c.Position; // Sem fingir velocidade ou giro pelo ajuste oculto.
                    }
                    if (slot != null && c.Slot >= 0)
                    {
                        Vector3 direction = c.Position - before;
                        direction.y = 0;
                        if ((slot.Body.Root.position - c.Position).sqrMagnitude > .000001f) collisionDirty = true;
                        slot.Body.Root.position = c.Position;
                        if (direction.sqrMagnitude > .000001f)
                            slot.Body.Root.rotation = Quaternion.RotateTowards(slot.Body.Root.rotation,
                                Quaternion.LookRotation(direction), dt * 320f);
                    }
                }
                Animate(c, distance);
            }
            logicalCursor = (logicalCursor + 2) % citizens.Length;
            if (now >= nextPoolCheck)
            {
                nextPoolCheck = now + (constrained ? .42f : .3f);
                RefreshPopulation(hour, now);
            }
            if (collisionDirty) { Physics.SyncTransforms(); collisionDirty = false; }
        }

        private void FormarConversa(double now)
        {
            if (!roda.Formar(this, now, !constrained && framePressure < .40f, out int i, out int j, out int k))
                return;
            Citizen a = bodies[i].Citizen, b = bodies[j].Citizen;
            a.Conversa = b;
            b.Conversa = a;
            a.UltimoPar = b.Profile.Id;
            b.UltimoPar = a.Profile.Id;
            a.FimDaConversa = b.FimDaConversa = now + 4d;
            if (k < 0) return;
            Citizen c = bodies[k].Citizen;
            c.Conversa = a;
            c.UltimoPar = a.Profile.Id;
            c.FimDaConversa = a.FimDaConversa;
        }

        private static bool Tranquilo(CostaNpcReactions r) => r != null && !r.IsLaunched && !r.IsRecovering &&
            r.Surrender == CostaNpcReactions.SurrenderState.None;

        bool ICostaVizinhos.Disponivel(int vaga, double agora)
        {
            Citizen c = bodies[vaga]?.Citizen;
            return c != null && c.Life.Alive && c.HasGoal && c.Goal == CostaCitizenGoal.Leisure &&
                c.Completed && c.Speed < .2f && c.PanicUntil <= agora && c.ObserveUntil <= agora &&
                c.FimDaConversa + 9d < agora && Tranquilo(bodies[vaga].Reactions) &&
                observers.DistanceSquared(c.Position) < 34f * 34f;
        }

        bool ICostaVizinhos.UltimaDupla(int i, int j)
        {
            Citizen a = bodies[i].Citizen, b = bodies[j].Citizen;
            return a.UltimoPar == b.Profile.Id || b.UltimoPar == a.Profile.Id;
        }

        bool ICostaVizinhos.AoAlcance(int i, int j, int outro)
        {
            Citizen vizinho = bodies[j]?.Citizen;
            if (vizinho == null) return false;
            Vector3 ponto = vizinho.Position;
            return (bodies[i].Citizen.Position - ponto).sqrMagnitude is >= 1.1f * 1.1f and <= 3.1f * 3.1f &&
                (outro < 0 || (bodies[outro].Citizen.Position - ponto).sqrMagnitude >= 1.1f * 1.1f);
        }

        bool ICostaVizinhos.SemParede(int i, int j)
        {
            Vector3 a = bodies[i].Citizen.Position, b = bodies[j].Citizen.Position;
            Vector3 margem = (b - a).normalized * .43f;
            return !Physics.Linecast(a + margem + Vector3.up * 1.45f, b - margem + Vector3.up * 1.45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private static Vector3 NaOrla(CostaOrlaPorto.Ponto p) => new(p.X, .04f, p.Z);

        private bool TentarRetorno(Citizen c, BodySlot slot, ref bool disponivel, bool soForaDaMalha = false)
        {
            if (!disponivel) return false;
            Transform own = slot?.Body.Root;
            Vector3 origem = c.Position;
            // Um passo pendente ainda não atualizou o corpo visível. Espere
            // uma origem estável, em vez de testar uma posição hipotética.
            if (own != null && (own.position - origem).sqrMagnitude > .000001f) return false;
            disponivel = false; // Uma sonda de recuperação por mundo/tick, sem CalculatePath.
            if (!observers.CanChange(origem, own) ||
                soForaDaMalha && CostaCitizenNavigation.NaMalhaDePartida(origem)) return false;

            int i = CostaRetornoDePedestre.ProximaSonda(ref c.SondaDeRetorno, soForaDaMalha);
            Vector3 consulta = i == 0 ? origem : origem + DeslocamentosDaSonda[(c.Profile.Id % 8) * 13 + i];
            if (!c.Navigation.Sample(consulta, own, out Vector3 destino)) return false;
            Vector3 delta = destino - origem;
            if (!CostaRetornoDePedestre.Perto(delta.x, delta.y, delta.z) ||
                !c.Navigation.CorredorDeRetornoLivre(origem, destino, own, observers, currentTraffic) ||
                !observers.CanChange(destino, own)) return false;

            // Só publicar a mudança depois de validar os dois pontos para
            // todos os observadores. Preservar corpo, HP e geração no pool.
            c.Position = destino;
            c.Progress = default;
            c.Bloqueios = default;
            c.VelocidadeDeRua = default;
            c.Speed = 0f;
            if (own != null)
            {
                own.position = destino;
                collisionDirty = true;
            }
            return true;
        }

        private static Vector3 NaCosta((float x, float z) ponto) => new(ponto.x, .04f, ponto.z);

        private CostaCompromisso TurnoDaRua(int id, float hora, bool noturno)
        {
            return mode == CostaCitizenSimulationMode.Solo && CostaPessoasDaRua.Treino(id, hora, weekend)
                ? new(CostaPeriodo.Praca) : CostaCitizenRules.Compromisso(id, hora, noturno, weekend);
        }

        private Vector3 EnderecoDoTurno(CostaDailyRoutines.Profile perfil, CostaCompromisso turno,
            CostaCitizenGoal goal, float hora, bool fimDeSemana, int vagaNaCosta, CostaSantaLuzAgenda.Cena costa)
        {
            if (mode == CostaCitizenSimulationMode.Solo &&
                CostaPessoasDaRua.PontoSolo(perfil.Id, goal, hora, fimDeSemana, out float x, out float z))
                return new(x, .07f, z);
            if (vagaNaCosta < 0) return CostaDailyRoutines.Endereco(perfil, turno, hora, fimDeSemana);
            return costa switch
            {
                CostaSantaLuzAgenda.Cena.Praia => NaCosta(CostaSantaLuzAgenda.Praia(vagaNaCosta)),
                CostaSantaLuzAgenda.Cena.Recolhimento => NaCosta(CostaSantaLuzAgenda.Abrigo(vagaNaCosta)),
                CostaSantaLuzAgenda.Cena.Orla => NaCosta(CostaSantaLuzAgenda.Calcada(vagaNaCosta)),
                CostaSantaLuzAgenda.Cena.Feira => NaCosta(CostaSantaLuzAgenda.NaFeira(vagaNaCosta)),
                _ => turno.Meta switch
                {
                    CostaCitizenGoal.Home => NaCosta(CostaSantaLuzAgenda.Residencia(vagaNaCosta)),
                    CostaCitizenGoal.Work => NaCosta(CostaSantaLuzAgenda.Posto(vagaNaCosta)),
                    _ => NaCosta(CostaSantaLuzAgenda.Calcada(vagaNaCosta))
                }
            };
        }

        private static Vector3 TarefaCosteira(Citizen c, CostaCompromisso turno, bool moradorDaOrla)
        {
            if (c.CenaCosteira == CostaSantaLuzAgenda.Cena.Nenhuma)
                return CostaDailyRoutines.TarefaLocal(c.Profile, turno, c.Visita, c.RotinaAtual, moradorDaOrla);
            // Variações pequenas: ficam dentro da área coberta, arenal ou
            // calçada. Evitar que o passeio de uma visita vá parar na pista.
            int passo = (c.Visita + c.Profile.Id) & 3;
            float lado = passo == 0 ? 0f : passo == 1 ? .32f : -.32f;
            return c.RotinaAtual + new Vector3(lado, 0f, passo == 3 ? -.38f : .06f);
        }

        private static readonly Vector3[] DeslocamentosDaSonda = MontarDeslocamentosDaSonda();

        private static Vector3[] MontarDeslocamentosDaSonda()
        {
            var pontos = new Vector3[8 * 13];
            for (int fase = 0; fase < 8; fase++)
                for (int i = 0; i < 13; i++)
                {
                    float angle = (i + fase) * 2.399963f;
                    float radius = i == 0 ? 0 : i <= 4 ? .75f : i <= 8 ? 1.8f : 3.2f;
                    pontos[fase * 13 + i] = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                }
            return pontos;
        }

        private bool FindPoint(Citizen c, Vector3 center, bool covered, out Vector3 point, int falhas = 0)
        {
            Transform own = c.Slot >= 0 ? bodies[c.Slot].Body.Root : null;
            int baseSonda = (c.Profile.Id % 8) * 13;
            int i = CostaCitizenNavigation.OrdemDaAmostra(0, falhas);
            for (int tentativa = 0; tentativa < 13; tentativa++, i = i + 1 == 13 ? 0 : i + 1)
            {
                Vector3 target = center + DeslocamentosDaSonda[baseSonda + i];
                if (c.Navigation.Sample(target, own, out point) && (!covered || CostaCitizenNavigation.Covered(point))) return true;
            }
            point = default;
            return false;
        }

        private static Vector3 EscapePoint(Citizen c)
        {
            Vector3 away = c.Position - c.DangerOrigin;
            away.y = 0;
            if (away.sqrMagnitude < .01f) away = c.Profile.Id % 2 == 0 ? Vector3.left : Vector3.right;
            return c.Position + away.normalized * 12;
        }

        private static CostaCitizenActivity ActivityFor(Citizen c)
        {
            if (!c.Completed && !c.Navigation.HasPath) return CostaCitizenActivity.WaitingPath;
            return c.Goal switch
            {
                CostaCitizenGoal.Work => c.Completed ? CostaCitizenActivity.Working : CostaCitizenActivity.GoingToWork,
                CostaCitizenGoal.Leisure => c.Completed ? CostaCitizenActivity.Leisure : CostaCitizenActivity.GoingToLeisure,
                CostaCitizenGoal.Shelter => c.Completed ? CostaCitizenActivity.Sheltered : CostaCitizenActivity.SeekingShelter,
                CostaCitizenGoal.Escape => CostaCitizenActivity.Fleeing,
                _ => c.Completed ? CostaCitizenActivity.Home : CostaCitizenActivity.ReturningHome
            };
        }

        private bool TooCloseToCitizen(Citizen citizen, Vector3 point)
        {
            for (int v = 0; v < totalComMorador; v++)
            {
                var slot = bodies[vagasComMorador[v]];
                if (slot?.Citizen is Citizen other && other != citizen && other.Life.Alive &&
                    (other.Position - point).sqrMagnitude < .76f * .76f) return true;
            }
            return false;
        }

        private void Animate(Citizen c, float distance)
        {
            if (c.Slot < 0 || !c.Life.Alive) return;
            BodySlot slot = bodies[c.Slot];
            if (slot.Reactions.IsLaunched || slot.Reactions.IsRecovering)
            {
                slot.Body.GuardarObjetos();
                return;
            }
            bool pescando = CostaVidaDaOrla.Pescando(c.Profile.Id, c.CenaLocal, c.Activity, c.Position.x, c.Position.z);
            if (pescando)
            {
                Quaternion alvo = Quaternion.Euler(0,CostaVidaDaOrla.RumoDaPesca,0);
                slot.Body.Root.rotation = Quaternion.RotateTowards(slot.Body.Root.rotation, alvo, Time.deltaTime * 165f);
                pescando = Quaternion.Angle(slot.Body.Root.rotation, alvo) < 1f;
            }
            slot.Body.Morador(art, c.Profile.Id, c.Activity, c.Speed, distance, (float)simulationNow,
                constrained || framePressure > .48f, pescando: pescando);
        }

        internal CostaNpcReactions AlvoCalmoParaAceno(Vector3 pe,Vector3 frente,out int id,out int geracao)
        {
            id = geracao = 0;
            if (mode != CostaCitizenSimulationMode.Solo) return null;
            float melhor = float.PositiveInfinity;
            CostaNpcReactions alvo = null;
            foreach (BodySlot slot in bodies)
            {
                if (!PodeAcenar(slot)) continue;
                var c = slot.Citizen;
                Vector3 d = slot.Reactions.transform.position - pe;
                float nota = CostaAcenoDaRua.DistanciaElegivel(d.x,d.y,d.z,frente.x,frente.z);
                if (nota >= melhor) continue;
                melhor = nota; id = c.Profile.Id; geracao = c.Generation; alvo = slot.Reactions;
            }
            return alvo;
        }

        internal bool MoradorRespondeAceno(int id,int geracao,out CostaNpcReactions pessoa)
        {
            pessoa = null;
            if (mode != CostaCitizenSimulationMode.Solo || (uint)(id-1) >= (uint)citizens.Length) return false;
            var c = citizens[id-1];
            if (c.Generation != geracao || c.Slot < 0 || !PodeAcenar(bodies[c.Slot])) return false;
            pessoa = bodies[c.Slot].Reactions;
            return true;
        }

        private static bool PodeAcenar(BodySlot slot) => slot?.Citizen is Citizen c &&
            c.Life.Alive && c.Conversa == null && CostaAcenoDaRua.Convidativo(c.Activity,c.Speed) &&
            slot.Reactions != null && slot.Reactions.isActiveAndEnabled && slot.Reactions.Alive &&
            !slot.Reactions.IsLaunched && !slot.Reactions.IsRecovering && !slot.Reactions.IsReplica &&
            slot.Reactions.Character != null && slot.Reactions.Surrender == CostaNpcReactions.SurrenderState.None &&
            !CostaVidaDaOrla.Pescando(c.Profile.Id,c.CenaLocal,c.Activity,c.Position.x,c.Position.z);

        public bool TryGetCitizen(int id, int generation, out CostaNpcReactions reactions)
        {
            reactions = null;
            if (mode is CostaCitizenSimulationMode.Replica or CostaCitizenSimulationMode.Disabled || id < 1 || id > citizens.Length)
                return false;
            Citizen c = citizens[id - 1];
            if (c.Generation != generation || c.Slot < 0) return false;
            reactions = bodies[c.Slot].Reactions;
            return true;
        }

        public bool BlocksTraffic(Vector3 from, Vector3 bearing, float length, float halfWidth)
        {
            if (mode is CostaCitizenSimulationMode.Replica or CostaCitizenSimulationMode.Disabled) return false;
            Vector3 end = from + bearing * length;
            var faixa = new CostaCitizenRules.FaixaDaSonda(end.x - from.x, end.z - from.z, halfWidth + .45f);
            for (int v = 0; v < totalComMorador; v++)
            {
                var slot = bodies[vagasComMorador[v]];
                if (slot?.Citizen is Citizen c && c.Life.Alive && Mathf.Abs(c.Position.y - from.y) < 2 &&
                    faixa.Dentro(c.Position.x - from.x, c.Position.z - from.z)) return true;
            }
            return false;
        }

        private int MaterializedCount()
        {
            if (mode is CostaCitizenSimulationMode.Replica or CostaCitizenSimulationMode.Disabled) return 0;
            return totalComMorador;
        }

        private static CitizenSnapshot CaptureBody(BodySlot slot, Citizen citizen)
        {
            Transform body = slot.Body.Root;
            Quaternion publicada=slot.Reactions.RotacaoPublicada;
            if(slot.OrientacaoDaCaptura.Mudou(publicada.x,publicada.y,publicada.z,publicada.w))
                slot.EulerDaCaptura=publicada.eulerAngles;
            Vector3 angles=slot.EulerDaCaptura;
            return new CitizenSnapshot { id = citizen.Profile.Id, generation = citizen.Generation,
                position = body.position, yaw = angles.y, pitch = angles.x, roll = angles.z,
                health = citizen.Life.Health, speed = citizen.Speed,
                vital = (int)(slot.Reactions.IsLaunched ? CostaCitizenVital.Launched : !citizen.Life.Alive ? CostaCitizenVital.Dead :
                    citizen.Life.Health < citizen.Life.Maximum ? CostaCitizenVital.Injured : CostaCitizenVital.Alive),
                activity = (int)citizen.Activity, reaction = (int)slot.Reactions.Surrender };
        }

        public CitizenSnapshot[] CaptureState()
        {
            int count = MaterializedCount();
            if (count == 0) return Array.Empty<CitizenSnapshot>();
            var result = new CitizenSnapshot[count];
            int index = 0;
            foreach (BodySlot slot in bodies)
                if (slot?.Citizen is Citizen citizen) result[index++] = CaptureBody(slot, citizen);
            return result;
        }

        public bool ApplyState(CitizenSnapshot[] states)
        {
            if (mode != CostaCitizenSimulationMode.Replica || !ValidateStates(states) || states.Length > bodies.Length) return false;
            return ApresentarLote(states, states.Length);
        }

        private bool ApresentarLote(CitizenSnapshot[] states, int quantidade)
        {
            double recebidoEm = Time.unscaledTimeAsDouble;
            ulong presentes = 0;
            for (int i = 0; i < quantidade; i++)
            {
                int id = states[i].id;
                if(!CostaCitizenRules.RegistrarIdValidado(ref presentes,id))return false;
            }
            Span<int> vagaPorId = stackalloc int[CostaCitizenRules.MaxIdentities + 1];
            vagaPorId.Clear();
            for (int i = 0; i < bodies.Length; i++)
            {
                BodySlot slot = bodies[i];
                if (slot == null || slot.ReplicaId == 0) continue;
                int id = slot.ReplicaId;
                if ((uint)(id - 1) >= CostaCitizenRules.MaxIdentities ||
                    (presentes & (1UL << (id - 1))) == 0)
                {
                    slot.Exibir(false);
                    slot.ReplicaId = 0;
                }
                else if (vagaPorId[id] == 0)
                    vagaPorId[id] = i + 1;
            }
            // O cursor conserva a ordem original do pool, sem varrer as vagas usadas de novo.
            int primeiraLivre = 0;
            for (int k = 0; k < quantidade; k++)
            {
                CitizenSnapshot state = states[k];
                int vaga = vagaPorId[state.id];
                BodySlot slot = vaga == 0 ? null : bodies[vaga - 1];
                bool spawn = slot == null || slot.Generation != state.generation;
                if (slot == null)
                {
                    while (primeiraLivre < bodies.Length && bodies[primeiraLivre] != null &&
                        bodies[primeiraLivre].ReplicaId != 0) primeiraLivre++;
                    if (primeiraLivre == bodies.Length) return false;
                    slot = EnsureBody(primeiraLivre);
                    vagaPorId[state.id] = ++primeiraLivre;
                }
                bool reposicao = !spawn && CostaContinuidadeVisual.CortarMorador(recebidoEm - slot.RecebidoEm,
                    (state.position - slot.Target.position).sqrMagnitude, slot.Target.speed, state.speed);
                slot.Reactions.SetReplica(true);
                slot.Reactions.OnCashDropped = null;
                slot.Reactions.OnPoliceCalled = null;
                slot.Reactions.ApplyReplica(state.health, (CostaCitizenVital)state.vital, state.reaction);
                slot.ExibirCapa(false);
                slot.ReplicaId = state.id;
                slot.Generation = state.generation;
                slot.Target = state;
                if (slot.AngulosDoAlvo.Mudou(state.pitch, state.yaw, state.roll))
                    slot.RotacaoDoAlvo = Quaternion.Euler(state.pitch, state.yaw, state.roll);
                slot.RecebidoEm = recebidoEm;
                generations[state.id] = state.generation;
                if (spawn)
                {
                    slot.Body.RetirarQueda();
                    slot.Body.LimparMorador();
                    // A réplica não passa por ResetForSpawn. Apenas uma troca
                    // de identidade/geração, e não cada pacote, repõe os ossos.
                    slot.Body.ReporRigDoOcupante();
                    slot.Body.WearTexture(wardrobe[CostaPessoasDaRua.AtlasIndex(state.id)]);
                    art.VestirMorador(slot.Visual, state.id);
                }
                if (spawn || reposicao)
                {
                    slot.Body.Root.SetPositionAndRotation(state.position, slot.RotacaoDoAlvo);
                    slot.Body.ClearFootContacts();
                }
                slot.Exibir(true);
            }
            return true;
        }

        private bool ValidateStates(CitizenSnapshot[] states)
        {
            if (states == null || states.Length > CostaCitizenRules.MaxVisible) return false;
            ulong vistos = 0;
            for (int i = 0; i < states.Length; i++)
            {
                CitizenSnapshot c = states[i];
                if (!CostaCitizenRules.GeracaoDaReplicaValida(c.id,c.generation,generations) ||
                    !CostaCitizenNavigation.Finite(c.position) || c.position.x < -512 || c.position.x > 512 ||
                    c.position.z < -256 || c.position.z > 1200 || c.position.y < -256 || c.position.y > 100 ||
                    !CostaCitizenRules.Finite(c.yaw) || !CostaCitizenRules.Finite(c.pitch) || !CostaCitizenRules.Finite(c.roll) ||
                    !CostaCitizenRules.Finite(c.health) || !CostaCitizenRules.Finite(c.speed) || c.health < 0 || c.health > 55 ||
                    c.speed < 0 || c.speed > 40 || c.vital < 0 || c.vital > 3 || c.activity < 0 ||
                    c.activity > (int)CostaCitizenActivity.WaitingPath || c.reaction < 0 || c.reaction > 4 ||
                    (c.vital == (int)CostaCitizenVital.Dead && c.health != 0) ||
                    (c.health == 0 && c.vital != (int)CostaCitizenVital.Dead && c.vital != (int)CostaCitizenVital.Launched)) return false;
                if (!CostaCitizenRules.RegistrarIdValidado(ref vistos, c.id)) return false;
            }
            return true;
        }

        internal CostaCitizenFrame CaptureSnapshot(int sequence,double now,CostaCitizenFrame reutilizar=null)
        {
            int count=MaterializedCount();
            var frame=CostaCitizenFrame.PrepararCaptura(reutilizar,epoch,sequence,now,count);
            if (count == 0) return frame;
            int index = 0;
            // A lista materializada já é mantida ordenada pelo índice
            // do pool. A ordem de captura continua igual à varredura total.
            for(int v=0;v<count;v++)
            {
                var slot=bodies[vagasComMorador[v]];
                if(slot?.Citizen is not Citizen citizen)continue;
                CitizenSnapshot c=CaptureBody(slot,citizen);
                frame.citizens[index++] = new CostaCitizenSnapshot { id = c.id, generation = c.generation,
                    x = c.position.x, y = c.position.y, z = c.position.z, yaw = c.yaw, pitch = c.pitch, roll = c.roll,
                    speed = c.speed, health = c.health, vital = (CostaCitizenVital)c.vital,
                    activity = (CostaCitizenActivity)c.activity, surrender = c.reaction };
            }
            // Se o contador do pool divergir, nunca mandar linhas antigas.
            if(index<count)Array.Resize(ref frame.citizens,index);
            return frame;
        }

        internal bool ApplySnapshot(CostaCitizenFrame frame) =>
            CostaCitizenRules.Valid(frame) && AplicarQuadroValidado(frame);

        // O leitor da sessão já validou esquema, finitude, limites e unicidade
        // antes de selecionar o quadro. Ainda conferir estado próprio da réplica
        // para o lote inteiro antes de ligar ou desligar qualquer corpo.
        internal bool AplicarQuadroValidado(CostaCitizenFrame frame)
        {
            if (mode != CostaCitizenSimulationMode.Replica || frame?.citizens == null ||
                frame.epoch != epoch || frame.sequence <= lastSequence ||
                frame.citizens.Length > bodies.Length || frame.citizens.Length > conversaoReplica.Length) return false;
            var states = conversaoReplica;
            for (int i = 0; i < frame.citizens.Length; i++)
            {
                CostaCitizenSnapshot c = frame.citizens[i];
                if (!CostaCitizenRules.GeracaoDaReplicaValida(c.id,c.generation,generations))
                    return false;
                states[i] = new CitizenSnapshot { id = c.id, generation = c.generation,
                    position = new Vector3(c.x, c.y, c.z), yaw = c.yaw, pitch = c.pitch, roll = c.roll,
                    speed = c.speed, health = c.health, vital = (int)c.vital, activity = (int)c.activity, reaction = c.surrender };
            }
            if (!ApresentarLote(states, frame.citizens.Length)) return false;
            lastSequence = frame.sequence;
            return true;
        }

        public void PresentReplicas(float delta)
        {
            if (mode != CostaCitizenSimulationMode.Replica || !CostaCitizenRules.Finite(delta) || delta <= 0) return;
            float blend = 1 - Mathf.Exp(-15 * Mathf.Min(delta, .1f));
            if (soloCamera == null) soloCamera = Camera.main;
            Vector3 olho = soloCamera != null ? soloCamera.transform.position : Vector3.zero;
            double agora = Time.unscaledTimeAsDouble;
            foreach (BodySlot slot in bodies)
            {
                if (slot == null || slot.ReplicaId == 0) continue;
                CitizenSnapshot state = slot.Target;
                slot.Body.Root.position = Vector3.Lerp(slot.Body.Root.position, state.position, blend);
                slot.Body.Root.rotation = Quaternion.Slerp(slot.Body.Root.rotation, slot.RotacaoDoAlvo, blend);
                // Só apresentação: sem física, dano, callback ou segundo relógio
                // de recuperação. Um pacote repetido nunca reinicia uma queda.
                if (state.vital is (int)CostaCitizenVital.Dead or (int)CostaCitizenVital.Launched ||
                    state.activity == (int)CostaCitizenActivity.Injured)
                {
                    slot.Body.GuardarObjetos();
                    slot.Body.ApresentarQuedaRemota((olho - state.position).sqrMagnitude, constrained);
                    continue;
                }
                slot.Body.RetirarQueda();
                var tarefa = state.reaction is 1 or 2 ? CostaCitizenActivity.Surrendered :
                    state.health <= 0f || state.vital == (int)CostaCitizenVital.Launched ? CostaCitizenActivity.Dead :
                    (CostaCitizenActivity)state.activity;
                float velocidade = CostaContinuidadeVisual.MovimentoObsoleto(agora - slot.RecebidoEm) ? 0f : state.speed;
                slot.Body.Morador(art, state.id, tarefa, velocidade, (olho - state.position).sqrMagnitude,
                    Time.time, constrained);
            }
        }

        private void RefreshPopulation(float hour, double now)
        {
            bool chuva = observers.Count > 0 && currentWeather.RainAt(observers[0].Feet) >= .42f;
            int capacity = mode == CostaCitizenSimulationMode.Host ? Mathf.Min(CostaCitizenRules.HostCapacity, tetoAnterior) :
                CostaDensidadeDaCidade.Folego(tetoAnterior, visualCapacity, habilitarDensidadeSolo,
                    framePressure, observers.Count > 1, chuva);
            tetoDaVez = capacity;
            int baseline = Mathf.Min(capacity, framePressure > .8f ? baselineCapacity - 3 : baselineCapacity);
            int target = CostaCitizenRules.PopulationBudget(capacity, baseline, hour, framePressure, weekend, chuva);
            if (mode == CostaCitizenSimulationMode.Solo && observers.Count > 0)
            {
                Vector3 ponto = observers[0].Feet;
                int limite = Mathf.Clamp(CostaPreferencias.GetInt("CostaLimitePedestresSolo", capacity), 3, capacity);
                bool ativoAqui = ActiveEventPoint.HasValue && (ActiveEventPoint.Value - ponto).sqrMagnitude < 60f * 60f;
                target = CostaCitizenRules.LimitarCidade(target, limite, CostaCity.RegionAt(ponto), hour,
                    currentWeather.RainAt(ponto), ativoAqui);
            }
            int active = totalComMorador;
            foreach (Citizen c in citizens)
            {
                if (c.Slot < 0) continue;
                BodySlot slot = bodies[c.Slot];
                float d = observers.DistanceSquared(c.Position);
                bool corpse = !c.Life.Alive && slot.Reactions.DespawnReady;
                bool passive = !slot.Reactions.IsLaunched && !slot.Reactions.IsRecovering &&
                    slot.Reactions.Intimidation <= .01f && slot.Reactions.Surrender == CostaNpcReactions.SurrenderState.None;
                if ((corpse || passive && (d > RetireRadius * RetireRadius || (active > target && d > SpawnRadius * SpawnRadius))) &&
                    !slot.Reactions.IsLaunched && observers.CanChange(c.Position, slot.Body.Root))
                {
                    Retire(c);
                    active--;
                }
            }
            int limiteDeAparicoes = framePressure > .8f ? 1 : 3;
            int cadastro = mode == CostaCitizenSimulationMode.Solo && capacity > tetoAnterior ?
                citizens.Length : CostaDensidadeDaCidade.PerfisOriginais;
            if (spawnCursor >= cadastro) spawnCursor = 0;
            int examined = capacity > tetoAnterior ? 16 : 12;
            bool podeCriarCorpo = true;
            for (int i = 0; i < examined && active < target && limiteDeAparicoes > 0; i++)
            {
                Citizen c = citizens[spawnCursor];
                spawnCursor = (spawnCursor + 1) % cadastro;
                if (c.Slot < 0 && c.Initialized && c.Life.Alive && c.PanicUntil <= now &&
                    observers.DistanceSquared(c.Position) is >= SpawnMin * SpawnMin and <= SpawnRadius * SpawnRadius &&
                    observers.CanChange(c.Position) && c.Navigation.Free(c.Position, null) &&
                    !observers.Blocks(c.Position, c.Position, .5f, 1.8f))
                {
                    if (!Materialize(c, ref podeCriarCorpo)) break;
                    active++;
                    limiteDeAparicoes--;
                }
            }
        }

        private BodySlot EnsureBody(int index)
        {
            if (bodies[index] != null) return bodies[index];
            HarborCharacter body = art.Person($"Citizen body {index + 1}", root, Vector3.zero, Color.white);
            var reactions = CostaNpcReactions.Attach(body.Root.gameObject, body, 55f);
            reactions.SetExternalTick(true);
            reactions.OwnsDespawn = true;
            body.Root.gameObject.SetActive(false);
            return bodies[index] = new BodySlot
            {
                Body = body, Reactions = reactions, RainCape = MakeRainCape(body, out var costas, out var capuz),
                CostasDaCapa = costas, CapuzDaCapa = capuz,
                Visual = body.Head != null ? new HarborBlockout.SilhuetaDeRua(body) : null
            };
        }

        private bool Materialize(Citizen c, ref bool podeCriarCorpo)
        {
            for (int i = 0; i < tetoDaVez; i++)
            {
                if (bodies[i]?.Citizen != null) continue;
                if (bodies[i] == null)
                {
                    if (!podeCriarCorpo) continue;
                    podeCriarCorpo = false;
                }
                BodySlot slot = EnsureBody(i);
                slot.Reactions.SetReplica(false);
                slot.Body.Root.position = c.Position;
                slot.Reactions.BindLife(slot.DetachedLife);
                slot.Reactions.ResetForSpawn(55);
                // ResetState limpa pose/cooldowns da vaga; a vida lógica do cidadão é a única fonte de HP.
                slot.Reactions.BindLife(c.Life);
                slot.Reactions.RestoreMemory(c.Reactions, simulationNow);
                slot.Reactions.Courage = .2f + (CostaCitizenRules.Hash(c.Profile.Id) % 56) * .01f;
                slot.Reactions.OnCashDropped = mode == CostaCitizenSimulationMode.Solo ? cashCallback : null;
                slot.Reactions.OnPoliceCalled = policeCallback;
                slot.Body.LimparMorador();
                slot.Body.WearTexture(wardrobe[CostaPessoasDaRua.AtlasIndex(c.Profile.Id)]);
                art.VestirMorador(slot.Visual, c.Profile.Id);
                if ((c.Profile.Id & 1) == 0)
                {
                    int tom = CostaPessoasDaRua.TomDaCapa(c.Profile.Id);
                    if (tom != slot.TomDaCapa)
                    {
                        art.VestirCapaDeChuva(slot.CostasDaCapa, slot.CapuzDaCapa, tom);
                        slot.TomDaCapa = tom;
                    }
                }
                ApplyRainCape(c, slot, mode == CostaCitizenSimulationMode.Solo ? currentWeather.RainAt(c.Position) : 0f);
                slot.Citizen = c;
                c.Slot = i;
                IncluirVagaComMorador(i);
                c.MoveAt = simulationNow;
                c.VelocidadeDeRua = default;
                c.Progress = default;
                slot.Exibir(true);
                collisionDirty = true;
                return true;
            }
            return false;
        }

        private GameObject MakeRainCape(HarborCharacter body, out Renderer costas, out Renderer capuz)
        {
            var cape = new GameObject("Capa de chuva dobrada");
            body.Rig.Fixar(cape.transform, body.Chest, new Vector3(0f, 1.26f, -.14f));
            Color tecido = new(.85f,.65f,.12f);
            costas = art.Part(cape.transform, PrimitiveType.Capsule, "Waterproof back", new(0,-.10f,-.03f), new(.44f,.31f,.15f), tecido).GetComponent<Renderer>();
            capuz = art.Part(cape.transform, PrimitiveType.Capsule, "Folded hood", new(0,.13f,-.047f), new(.27f,.12f,.17f), tecido).GetComponent<Renderer>();
            cape.SetActive(false);
            return cape;
        }

        private static void ApplyRainCape(Citizen c, BodySlot slot, float rain)
        {
            bool needed = rain >= (slot.CapaVisivel ? .42f : .56f) && (c.Profile.Id & 1) == 0;
            slot.ExibirCapa(needed);
        }

        private void IncluirVagaComMorador(int vaga)
        {
            int p = Array.BinarySearch(vagasComMorador, 0, totalComMorador, vaga);
            if (p >= 0) return;
            p = ~p;
            Array.Copy(vagasComMorador, p, vagasComMorador, p + 1, totalComMorador - p);
            vagasComMorador[p] = vaga;
            totalComMorador++;
        }

        private void RemoverVagaComMorador(int vaga)
        {
            int p = Array.BinarySearch(vagasComMorador, 0, totalComMorador, vaga);
            if (p < 0) return;
            totalComMorador--;
            Array.Copy(vagasComMorador, p + 1, vagasComMorador, p, totalComMorador - p);
        }

        private void Retire(Citizen c)
        {
            int indice = c.Slot;
            BodySlot slot = bodies[indice];
            c.Reactions = slot.Reactions.CaptureMemory();
            c.Conversa = null;
            slot.Exibir(false);
            collisionDirty = true;
            slot.Citizen = null;
            RemoverVagaComMorador(indice);
            c.Slot = -1;
            c.MoveAt = simulationNow;
        }

        internal void HidePopulation()
        {
            // These pedestrians only exist in the solo simulation and must not
            // leave local-only colliders behind when joining a synchronized world.
            for (int i = 0; i < bodies.Length; i++)
            {
                BodySlot slot = bodies[i];
                if (slot == null) continue;
                if (slot.Citizen != null)
                {
                    slot.Citizen.Slot = -1;
                    slot.Citizen = null;
                    RemoverVagaComMorador(i);
                }
                slot.ReplicaId = 0;
                slot.Exibir(false);
            }
            nextPoolCheck = 0f;
            testemunha = null;
            entregarRelato = proximoRelato = proximaConversa = 0d;
            framePressure = 0f;
            if (ActiveEventPoint.HasValue)
                ClearEvent(Time.time);
        }

        internal static float ObstacleInterval(float distanceSquared, bool urgent)
            => urgent || distanceSquared < 30f * 30f ? .22f :
                distanceSquared < 45f * 45f ? .40f : .62f;

        private void UpdateDynamicEvents(Vector3 viewer, float hour, float now)
        {
            if (ActiveEventPoint.HasValue && now >= eventEndsAt &&
                observers.CanChange(ActiveEventPoint.Value, eventProp.transform, 20, new Vector3(1.3f, 1.3f, 1.3f)))
                ClearEvent(now);

            if (!ActiveEventPoint.HasValue && now >= nextEventAt)
            {
                int limite = CostaCitizenRules.LimiteDeEventos(
                    CostaPreferencias.GetInt("CostaLimiteEventosSolo", constrained ? 1 : 2), constrained, framePressure);
                int ocupados = currentTraffic?.Incident.site >= 0 ? 1 : 0;
                if (limite <= ocupados || !SpawnOrganicEvent(viewer, hour, now))
                    nextEventAt = now + 8f;
            }
        }

        private bool SpawnOrganicEvent(Vector3 viewer, float hour, float now)
        {
            Vector3 chosen = default;
            int nearby = 0, localEscolhido = -1;
            for (int i = 0; i < EventSites.Length; i++)
            {
                Vector3 site = EventSites[i];
                if (i == ultimoLocalDeEvento)
                    continue;
                float distance = (site - viewer).sqrMagnitude;
                if (distance < 35f * 35f || distance > 175f * 175f)
                    continue;
                if (!observers.CanChange(site, null, 35, new Vector3(1.3f, 1.3f, 1.3f))) continue;
                if (!Physics.Raycast(site + Vector3.up * .8f, Vector3.down, out RaycastHit ground,
                    1.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || ground.normal.y < .67f)
                    continue;
                if (Physics.CheckBox(ground.point + Vector3.up * .45f, new Vector3(.57f, .38f, .57f),
                    Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                if (Random.Range(0, ++nearby) == 0)
                {
                    chosen = ground.point;
                    localEscolhido = i;
                }
            }
            if (nearby == 0)
            {
                ultimoLocalDeEvento = -1;
                return false;
            }

            bool night = hour >= 20f || hour < 5f;
            bool tempestade = currentWeather.RainAt(chosen) > .6f;
            int sorteio = Random.Range(0, night && !tempestade ? 5 : 4);
            int tipos = night && !tempestade ? 5 : 4;
            if (sorteio == ultimoTipoDeEvento) sorteio = (sorteio + 1) % tipos;
            CurrentEvent = (EventType)sorteio;
            ultimoTipoDeEvento = sorteio;
            ultimoLocalDeEvento = localEscolhido;
            ActiveEventPoint = chosen;
            EventClaimed = false;
            eventEndsAt = now + 75f;
            if (eventRenderer != null)
                eventRenderer.sharedMaterial = art.MaterialDeCena(CoresDeEvento[sorteio]);
            eventProp.transform.position = chosen + Vector3.up * 0.35f;
            eventProp.SetActive(true);
            return true;
        }

        private static string TituloEvento(EventType tipo) => tipo switch
        {
            EventType.StreetFair => L("Street Market Pop-up", "Feira Relâmpago"),
            EventType.CarMeet => L("Underground Car Meet", "Encontro Automotivo"),
            EventType.LostPackage => L("Lost Courier Crate", "Caixa de Carga Perdida"),
            EventType.MysteryMerchant => L("Mystery Merchant", "Comerciante Misterioso"),
            _ => L("Late Night Block Party", "Festa de Rua Noturna")
        };

        private int RecompensaDoEvento => CurrentEvent switch
        {
            EventType.LostPackage => 450,
            EventType.MysteryMerchant => 320,
            EventType.CarMeet => 400,
            _ => 280
        };

        private bool EventoPerto(Vector3 pos) =>
            CostaCitizenRules.EventoAcessivel(mode == CostaCitizenSimulationMode.Solo,
                ActiveEventPoint.HasValue, EventClaimed,
                ActiveEventPoint is Vector3 ponto ? (pos - ponto).sqrMagnitude : float.PositiveInfinity);

        internal bool TentarLerEvento(Vector3 pos, out string texto)
        {
            texto = "";
            if (!EventoPerto(pos)) return false;
            texto = L($"{ActiveEventTitle} · Reward: ${RecompensaDoEvento} · Stand and use to collect.",
                $"{ActiveEventTitle} · Recompensa: ${RecompensaDoEvento} · Levante e use para receber.");
            return true;
        }

        internal bool TryClaimEvent(Vector3 playerPos, System.Func<int, string, bool> claim)
        {
            if (!EventoPerto(playerPos) || claim == null) return false;
            int cashReward = RecompensaDoEvento;
            if (!claim(cashReward, $"{ActiveEventTitle}: +${cashReward}"))
                return true;
            EventClaimed = true;
            ClearEvent(Time.time);
            return true;
        }

        internal void Release()
        {
            if (currentTraffic != null) currentTraffic.SetCitizenObstacles(null);
            foreach (BodySlot slot in bodies) slot?.Body?.Release();
            UnityEngine.Object.Destroy(eventProp);
            UnityEngine.Object.Destroy(root.gameObject);
        }

        internal string EventPrompt(Vector3 playerPos, string useKey, bool detalhes)
        {
            if (!EventoPerto(playerPos)) return "";
            string titulo = ActiveEventTitle;
            if (textoPromptEvento == null || chavePromptEvento != useKey || tituloPromptEvento != titulo ||
                detalhePromptEvento != detalhes || idiomaPromptEvento != Portuguese)
            {
                chavePromptEvento = useKey;
                tituloPromptEvento = titulo;
                detalhePromptEvento = detalhes;
                idiomaPromptEvento = Portuguese;
                textoPromptEvento = detalhes ? L($"{useKey} Event details", $"{useKey} Ver detalhes") :
                    $"{useKey} {titulo}";
            }
            return textoPromptEvento;
        }

        private void ClearEvent(float now)
        {
            ActiveEventPoint = null;
            eventEndsAt = 0f;
            nextEventAt = now + 55f;
            eventProp.SetActive(false);
        }
    }
}
