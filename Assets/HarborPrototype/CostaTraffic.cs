using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaTraffic
    {
        internal static CostaTraffic Current { get; private set; }
        private static readonly ProfilerMarker FleetStepMarker = new("Costa.Traffic.FleetStep");
        private static readonly ProfilerMarker SyncMarker = new("Costa.Traffic.SyncTransforms");
        private static readonly ProfilerMarker SyncIncidenteMarker = new("Costa.Traffic.SyncIncident");
        [Serializable]
        internal sealed class Car
        {
            public Vector3 position;
            public float yaw;
            public float speed;
            public bool retirado, oculto;
            // Estado local da IA, não faz parte do quadro sincronizado.
            [NonSerialized] internal bool cedendoAosPedestres;
            [NonSerialized] private bool direcaoDaSondaValida;
            [NonSerialized] private int yawDaSonda;
            [NonSerialized] private Vector3 direcaoDaSonda;

            internal Vector3 DirecaoDaSonda()
            {
                int chave = BitConverter.SingleToInt32Bits(yaw);
                if (!direcaoDaSondaValida || chave != yawDaSonda)
                {
                    direcaoDaSonda = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                    yawDaSonda = chave;
                    direcaoDaSondaValida = true;
                }
                return direcaoDaSonda;
            }
            public float frente, tras;
            public float tempoRetirada;
        }

        [Serializable]
        internal sealed class CityEvent
        {
            public Vector3 escolta;
            public bool interceptado;
            public int site = -1;
            public int kind;
            public float remaining;
        }

        // Right-hand lanes on the existing marked streets. Paths do not cross
        // buildings or use the player vehicle spawn positions as waypoints.
        private static readonly Vector3[][] Routes =
        {
            Loop(-79, -30, 29, 76), Loop(-30, 18, 76, 123), Loop(-123, -79, 76, 123)
        };
        private static readonly Vector3[] EventSites =
        {
            new(-32.25f, 0, 61), new(20.25f, 0, 108), new(-81.25f, 0, 98)
        };
        private const int LegacySharedCars = 6;
        internal const int SharedCars = 10; // Protocolo 33.
        private static int IndiceDaRotaCompartilhada(int i) => i < LegacySharedCars ? i / 2 :
            Routes.Length + 2 + (i - LegacySharedCars);
        private static Vector3[] SharedRoute(int i) => LocalRoutes[IndiceDaRotaCompartilhada(i)];
        private const float SpawnOuter = 105f, DespawnDistance = 140f;
        private static readonly Vector3[][] LocalRoutes = BuildLocalRoutes();
        private readonly Car[] state = new Car[SharedCars];
        private readonly Car[] localState;
        private readonly CostaVehicle[] cars;
        private readonly int[] localRoute;
        private readonly bool[] activeLocal;
        private readonly int[] indicesAtivosLocais;
        private int totalAtivosLocais;

        // As consultas de pedestres e de cruzamentos são repetidas muitas vezes
        // entre surgimentos/retiradas. Densificar só nas mudanças do pool evita
        // testar as vagas vazias, sem reordenar quais carros as sondas encontram.
        private void DefinirVagaLocal(int vaga, bool ativa)
        {
            if (activeLocal[vaga] == ativa) return;
            int pos = Array.BinarySearch(indicesAtivosLocais, 0, totalAtivosLocais, vaga);
            if (ativa)
            {
                pos = ~pos;
                int mover = totalAtivosLocais - pos;
                if (mover != 0)
                    Array.Copy(indicesAtivosLocais, pos, indicesAtivosLocais, pos + 1, mover);
                indicesAtivosLocais[pos] = vaga;
                totalAtivosLocais++;
            }
            else
            {
                totalAtivosLocais--;
                int mover = totalAtivosLocais - pos;
                if (mover != 0)
                    Array.Copy(indicesAtivosLocais, pos + 1, indicesAtivosLocais, pos, mover);
            }
            activeLocal[vaga] = ativa;
        }
        private readonly bool constrained;
        private readonly int capacidadeAnterior;
        private int vagasQuePodemSurgir;
        private bool permitirMaisCarros;
        private int spawnCursor, vagaLocal;
        private readonly int[] ocupacaoDeRota = new int[LocalRoutes.Length];
        private float nextLocalSpawn;
        private float framePressure;
        private bool localPopulation;
        private readonly RaycastHit[] obstacles = new RaycastHit[12];
        private readonly int[] segment;
        private static readonly Vector3[] CruzamentosComSinal =
        {
            new(-30, 0, 76), new(18, 0, 123), new(-79, 0, 123),
            new(CostaVidaDaOrla.CruzX,0,CostaVidaDaOrla.CruzZ)
        };
        private readonly struct TrechoFixo
        {
            internal readonly Vector3 Rumo, Direita, Alvo, Saida, EmLinha, Contorno;
            internal readonly float Curva;
            internal readonly int Sinal;

            internal TrechoFixo(Vector3 origem, Vector3 alvo, Vector3 saida)
            {
                Rumo = (alvo - origem).normalized;
                Direita = Vector3.Cross(Vector3.up, Rumo);
                EmLinha = (Rumo + Direita * 0f).normalized;
                Contorno = (Rumo + Direita * .46f).normalized;
                Alvo = alvo;
                Saida = saida;
                Curva = Vector3.Dot(Direita, (saida - alvo).normalized);
                Sinal = SignalAt(alvo, CruzamentosComSinal.Length);
            }
        }

        private static readonly TrechoFixo[][] TrechosFixos = MontarTrechosFixos();

        private static TrechoFixo[][] MontarTrechosFixos()
        {
            var trechos = new TrechoFixo[LocalRoutes.Length][];
            for (int r = 0; r < LocalRoutes.Length; r++)
            {
                Vector3[] rota = LocalRoutes[r];
                var volta = new TrechoFixo[rota.Length];
                for (int a = 0; a < rota.Length; a++)
                    volta[a] = new TrechoFixo(rota[a], rota[(a + 1) % rota.Length], rota[(a + 2) % rota.Length]);
                trechos[r] = volta;
            }
            return trechos;
        }

        private readonly Renderer[,] sinalPedestre = new Renderer[CruzamentosComSinal.Length, 2];
        private GameObject semaforoOrla;
        private bool iniciouPreparacao, preparacaoConcluida;
        private static int RotaDaOrla => LocalRoutes.Length - 1;
        private int carroDaParada = -1;
        private double proximaParada, sairDaParada;
        // Solo: relógio da simulação, independente de cenas de campanha.
        // Anfitrião: a mesma hora mundial que a sessão envia às réplicas.
        private bool horaSinalValida;
        private long tempoSinalBits;
        private float horaSinalMemo;
        private int chaveDasFases, fasesCalculadas;
        private float[] fasesDoSinal;

        private float HoraDosSinais
        {
            get
            {
                if (!localPopulation) return motorHour;
                long tempo = BitConverter.DoubleToInt64Bits(simulationTime);
                if (!horaSinalValida || tempoSinalBits != tempo)
                {
                    horaSinalValida = true;
                    tempoSinalBits = tempo;
                    horaSinalMemo = HarborDaylight.Advance(6f, simulationTime);
                }
                return horaSinalMemo;
            }
        }

        private float FaseAtual(int indice)
        {
            float hora = HoraDosSinais;
            if ((uint)indice >= (uint)CruzamentosComSinal.Length || indice >= 32)
                return FasePedestre(indice, hora);
            int chave = BitConverter.SingleToInt32Bits(hora);
            if (chave != chaveDasFases)
            {
                chaveDasFases = chave;
                fasesCalculadas = 0;
            }
            int bit = 1 << indice;
            if ((fasesCalculadas & bit) == 0)
            {
                fasesDoSinal ??= new float[CruzamentosComSinal.Length];
                fasesDoSinal[indice] = FasePedestre(indice, hora);
                fasesCalculadas |= bit;
            }
            return fasesDoSinal[indice];
        }
        private const float EntradaParada = -68f, PontoParada = -58f, SaidaParada = -48f;
        private readonly Renderer[,,] lamps = new Renderer[CruzamentosComSinal.Length, 2, 3];
        private readonly HarborCharacter[] streetCrew = new HarborCharacter[3];
        private readonly GameObject[,] eventProps = new GameObject[3, 3];
        private readonly Renderer[,] beacons = new Renderer[3, 3];
        private readonly System.Random random = new();
        private readonly MaterialPropertyBlock light = new();
        private readonly MaterialPropertyBlock hazard = new();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private readonly CityEvent incident = new();
        private float nextEvent = 24;
        private int ultimoIncidente = -1;
        private float accumulator;
        private float motorHour, chuvaLocal;
        internal void ClimaDoTrafego(float chuva) => chuvaLocal = CostaCitizenRules.Finite(chuva) ? Mathf.Clamp01(chuva) : 0f;
        private bool running;
        private Car[] lastTrafficFrame;
        private readonly float[] freioReplica = new float[SharedCars];
        private float horaDoUltimoQuadroDeTrafego = -1f;
        private CityEvent lastEventFrame;
        private readonly CostaCitizenVisibility observers = new();
        private readonly CostaCitizenProgress[] progress;
        private readonly int[] detourSide;
        private readonly double[] colisaoAte;
        private readonly CostaCitizenRules.RitmoDoTrafego[] creditoDeSimulacao;
        internal Action<Vector3> AoColidir;
        private CostaVidaDaOrla.Incidente batidaNaOrla;
        private Vector3 ultimoDesvio;
        private double desvioAte;

        internal bool DesvioNaOrla(out Vector3 ponto)
        {
            ponto = ultimoDesvio;
            return localPopulation && running && simulationTime < desvioAte;
        }

        // Uma consulta de visão no máximo por ocorrência. Nunca escolher
        // uma vaga, um condutor retirado ou um envolvido na própria batida.
        internal void ReagirNaOrla(Vector3 impacto, CostaUrbanAudio audio)
        {
            if (!localPopulation || !running ||
                !batidaNaOrla.Registrar(impacto.x, impacto.y, impacto.z, simulationTime)) return;
            int escolhido = -1;
            float melhor = 21f * 21f;
            for (int i = 0; i < cars.Length; i++)
            {
                if (!activeLocal[i] || cars[i].RetiradoDoFluxo || cars[i].Wrecked ||
                    simulationTime < colisaoAte[i] || localState[i].speed < .6f) continue;
                Vector3 delta = impacto - localState[i].position;
                float d = delta.sqrMagnitude;
                if (d >= melhor || d < 3f * 3f ||
                    Vector3.Dot(cars[i].Root.forward,delta) < .82f * Mathf.Sqrt(d)) continue;
                escolhido = i;
                melhor = d;
            }
            if (escolhido < 0 || audio == null) return;
            Vector3 origem = localState[escolhido].position;
            Vector3 olhos = origem + Vector3.up * 1.52f;
            Vector3 visao = new Vector3(impacto.x,1.5f,impacto.z) - olhos;
            if (!Physics.Raycast(olhos,visao.normalized,visao.magnitude - 1.45f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                audio.AvisoDoCondutor(origem);
        }

        internal Func<bool> EventoDeRuaAtivo;
        private readonly Dictionary<Collider, int> frotaPorCarroceria;
        private Collider bloqueioReportado;
        private RaycastHit contatoDaSonda;
        internal Action<int, Vector3, RaycastHit> ContatoDaFrota;

        internal void FrearAposContato(int i)
        {
            state[i].speed = 0f;
            colisaoAte[i] = simulationTime + .6d;
            cars[i].SetDamage(new Vector2(state[i].frente, state[i].tras));
        }
        private Vector3 buzinaOrigem, buzinaFrente;
        private double buzinaAte;

        internal void OuvirBuzina(Vector3 ponto, Vector3 frente)
        {
            buzinaOrigem = ponto;
            buzinaFrente = frente;
            buzinaAte = simulationTime + 1.4d;
        }
        private ICostaCitizenObstacles citizens;
        private Camera soloCamera;
        private readonly CostaCitizenObserver[] vistasLocais = new CostaCitizenObserver[2];
        private double simulationTime;

        internal bool SetObservers(CostaCitizenObserver[] views, int count) => observers.Set(views, count);
        internal void InvalidarObservadores()=>observers.Invalidar();
        internal void SetCitizenObstacles(ICostaCitizenObstacles provider) => citizens = provider;

        // Protocol 35 derives the first ten styles by index. Local slots (>= SharedCars)
        // misturam toda a frota atual + os 6 novos modelos (~22% de motos com pilotos visíveis).
        private static readonly CostaVehicle.Style[] LocalFleetStyles =
        {
            CostaVehicle.Style.Picape, CostaVehicle.Style.Scooter, CostaVehicle.Style.Compact, CostaVehicle.Style.Brasa,
            CostaVehicle.Style.Conversivel, CostaVehicle.Style.Cross, CostaVehicle.Style.Vila, CostaVehicle.Style.Sedan,
            CostaVehicle.Style.Muscle, CostaVehicle.Style.Serra, CostaVehicle.Style.StreetBike, CostaVehicle.Style.Lince,
            CostaVehicle.Style.Kombi, CostaVehicle.Style.Superbike, CostaVehicle.Style.Executive, CostaVehicle.Style.Duna,
            CostaVehicle.Style.Samba, CostaVehicle.Style.Falcao, CostaVehicle.Style.Cruiser, CostaVehicle.Style.Voluta,
            CostaVehicle.Style.Vertice, CostaVehicle.Style.Super, CostaVehicle.Style.Flecha, CostaVehicle.Style.Track,
            CostaVehicle.Style.Arraia, CostaVehicle.Style.Vento, CostaVehicle.Style.Furia, CostaVehicle.Style.Corvo,
            CostaVehicle.Style.Scooter, CostaVehicle.Style.Picape, CostaVehicle.Style.Muscle, CostaVehicle.Style.Cross,
            CostaVehicle.Style.Conversivel, CostaVehicle.Style.Superbike, CostaVehicle.Style.Brasa, CostaVehicle.Style.Vila
        };

        private static readonly Color[] ExtraFleetPaints =
        {
            new(.09f, .52f, .68f), new(.92f, .34f, .28f), new(.95f, .76f, .18f), new(.16f, .58f, .38f),
            new(.92f, .91f, .86f), new(.72f, .12f, .18f), new(.14f, .78f, .76f), new(.64f, .68f, .72f),
            new(.96f, .48f, .16f), new(.18f, .22f, .28f), new(.56f, .24f, .62f), new(.84f, .74f, .56f),
            new(.22f, .44f, .82f), new(.88f, .28f, .54f), new(.36f, .62f, .24f), new(.90f, .58f, .42f),
            new(.28f, .32f, .38f), new(.78f, .82f, .24f), new(.46f, .18f, .22f), new(.12f, .36f, .42f),
            new(.86f, .86f, .88f), new(.68f, .42f, .20f), new(.30f, .68f, .90f), new(.94f, .22f, .36f)
        };

        private static CostaVehicle.Style FleetStyle(int i)
        {
            if (i < LegacySharedCars)
                return i % 2 == 0 ? CostaVehicle.Style.Compact : CostaVehicle.Style.Sedan;
            if (i < SharedCars)
                return i switch
                {
                    6 => CostaVehicle.Style.Kombi,
                    7 => CostaVehicle.Style.Executive,
                    8 => CostaVehicle.Style.Compact,
                    _ => CostaVehicle.Style.Sedan
                };
            return LocalFleetStyles[(i - SharedCars) % LocalFleetStyles.Length];
        }

        private static Color FleetPaint(int i) => i switch
        {
            0 or 19 => new(.12f, .42f, .49f),
            1 or 13 => new(.65f, .095f, .14f),
            2 or 17 => new(.86f, .80f, .67f),
            3 or 15 => new(.32f, .39f, .46f),
            4 or 14 => new(.77f, .55f, .11f),
            5 or 20 => new(.18f, .47f, .32f),
            6 or 22 => new(.29f, .65f, .68f),
            7 => new(.14f, .18f, .24f),
            8 or 16 => new(.84f, .25f, .18f),
            10 or 18 => new(.94f, .49f, .20f),
            11 => new(.50f, .19f, .40f),
            12 => new(.65f, .94f, .12f),
            _ => ExtraFleetPaints[Math.Abs(i) % ExtraFleetPaints.Length]
        };

        // Interleave local models even on small phones; rotate after each
        // successful spawn so despawning a car does not always recycle its twin.
        private static readonly int[] SoloOrder =
            { 0, 10, 1, 11, 7, 6, 2, 9, 13, 4, 12, 5, 14, 8, 16, 3, 18, 15, 17, 19, 20, 21, 22 };
        private int nextModel;
        private int FreeModel()
        {
            int limit = Math.Min(cars.Length, vagasQuePodemSurgir);
            if (limit <= 0) return -1;
            for (int n = 0; n < limit; n++)
            {
                int slot = (nextModel + n) % limit;
                if (!activeLocal[slot])
                {
                    nextModel = (slot + 1) % limit;
                    return slot;
                }
            }
            return -1;
        }

        private readonly HarborBlockout arteDoFluxo;
        private readonly Transform raizDoFluxo;
        private readonly HarborCharacter[] condutores = new HarborCharacter[SharedCars];
        private readonly CostaCitizenRules.ExibicaoLocal[] exibicaoDosCondutores = new CostaCitizenRules.ExibicaoLocal[SharedCars];

        private void ExibirCondutor(int i, bool ativo)
        {
            if (exibicaoDosCondutores[i].Mudar(ativo) && condutores[i]?.Root != null)
                condutores[i].Root.gameObject.SetActive(ativo);
        }

        internal void AnimarRetiradas(Car[] quadro)
        {
            if (quadro?.Length != SharedCars) return;
            for (int i = 0; i < SharedCars; i++)
            {
                var movimento = quadro[i];
                if (movimento?.retirado != true || movimento.tempoRetirada >= 6f ||
                    !cars[i].Root.gameObject.activeSelf)
                {
                    ExibirCondutor(i, false);
                    continue;
                }
                var corpo = condutores[i];
                if (corpo?.Root == null)
                {
                    corpo = condutores[i] = arteDoFluxo.Person("Motorista", raizDoFluxo,
                        movimento.position, HarborBlockout.Mint);
                    exibicaoDosCondutores[i].ObservarInicial(corpo.Root.gameObject.activeSelf);
                }
                ExibirCondutor(i, true);
                float t = movimento.tempoRetirada;
                Quaternion rumo = Quaternion.Euler(0, movimento.yaw, 0);
                Vector3 queda = movimento.position + rumo * new Vector3(-2.4f, 0, -1.1f);
                float fase = Mathf.InverseLerp(1.16f, 1.68f, t);
                Vector3 ponto = fase < 1 ? Vector3.Lerp(cars[i].RaizOcupante(0), queda, fase) : queda;
                if (t > 2.45f)
                {
                    Vector3 fuga = rumo * Vector3.left;
                    float distancia = (t - 2.45f) * 3.6f;
                    if (Physics.SphereCast(queda + Vector3.up, .28f, fuga, out var hit,
                        distancia, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        distancia = Mathf.Max(0, hit.distance - .1f);
                    ponto += fuga * distancia;
                }
                corpo.Root.SetPositionAndRotation(ponto, rumo * Quaternion.Euler(0, -90f * fase, 0));
                if (fase == 0) corpo.PosaAoVolante(cars[i]);
                else if (t < 2.45f) corpo.Animate(HarborCharacter.Motion.Roll, 1f,
                    .55f * fase + .45f * Mathf.InverseLerp(1.7f, 2.45f, t));
                else corpo.Animate(HarborCharacter.Motion.Run);
            }
        }

        internal CostaTraffic(HarborBlockout art, Transform root)
        {
            arteDoFluxo = art;
            raizDoFluxo = root;
            bool mobile = Application.isMobilePlatform;
            bool xbox = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            constrained = mobile || xbox;
            capacidadeAnterior = CostaDensidadeDaCidade.CarrosOriginais(mobile, xbox);
            vagasQuePodemSurgir = capacidadeAnterior;
            int capacity = CostaDensidadeDaCidade.Carros(mobile, xbox);
            cars = new CostaVehicle[capacity];
            // O pool fixa uma carroceria por vaga. A consulta física já devolveu
            // o colisor: procure a vaga diretamente em vez de varrer a frota.
            frotaPorCarroceria = new Dictionary<Collider, int>(capacity);
            localState = new Car[capacity];
            localRoute = new int[capacity];
            activeLocal = new bool[capacity];
            indicesAtivosLocais = new int[capacity];
            segment = new int[capacity];
            progress = new CostaCitizenProgress[capacity];
            detourSide = new int[capacity];
            colisaoAte = new double[capacity];
            creditoDeSimulacao = new CostaCitizenRules.RitmoDoTrafego[capacity];
            for (int i=0;i<localState.Length;i++) localState[i]=new Car();
        }

        internal IEnumerable<float> PrepararFluxo()
        {
            if (preparacaoConcluida) yield break;
            if (iniciouPreparacao) throw new InvalidOperationException("Preparação do fluxo interrompida.");
            iniciouPreparacao=true;
            var fatia=new CostaWorldBuildSlice(constrained || HarborGraphics.PerfilLeveDoLauncher);
            foreach (var (etapa,i,fracao) in CostaDensidadeDaCidade.Preparacao(capacidadeAnterior,EventSites.Length))
            {
                switch (etapa)
                {
                    case CostaDensidadeDaCidade.EtapaDeFluxo.Carro: MaterializarCarroDoFluxo(i); break;
                    case CostaDensidadeDaCidade.EtapaDeFluxo.Ocorrencia: PrepararOcorrencia(i); break;
                    case CostaDensidadeDaCidade.EtapaDeFluxo.Semaforo: PrepararSemaforoDaOrla(); break;
                    case CostaDensidadeDaCidade.EtapaDeFluxo.Rede: MontarRedeViaria(); break;
                    case CostaDensidadeDaCidade.EtapaDeFluxo.Resgate: PrepararAmbulancia(arteDoFluxo,raizDoFluxo); break;
                    case CostaDensidadeDaCidade.EtapaDeFluxo.Finalizar:
                        Reset();
                        preparacaoConcluida=true;
                        Current=this;
                        break;
                }
                // No celular/Xbox, cada carro (modelo e motorista) é um limite
                // indivisível. PC também cede ao esgotar o orçamento de CPU.
                if (constrained || fatia.Exhausted || preparacaoConcluida)
                {
                    yield return fracao;
                    fatia.BeginFrame();
                }
            }
        }

        private void PrepararOcorrencia(int i)
        {
            var art=arteDoFluxo;
            var root=raizDoFluxo;
            Vector3 site = EventSites[i];
            float x = i == 0 ? -30 : i == 1 ? 18 : -79;
            float z = i == 0 ? 76 : 123;
            BuildSignal(art, i, 0, new Vector3(x - 4.4f, 0, z + 4.4f));
            BuildSignal(art, i, 1, new Vector3(x + 4.4f, 0, z - 4.4f));
            eventProps[i, 0] = EventProp(art, site, "Temporary roadwork", new Color(.84f, .42f, .15f), new(1.25f, .68f, .45f));
            Color acabamento = new(.34f, .29f, .25f);
            GameObject pane = EventProp(art, site, "Stranded vehicle", acabamento, new(1.78f, 1.25f, 3.62f));
            eventProps[i, 1] = pane;
            // O objeto pai mantém a colisão e o sinal luminoso da ocorrência.
            if (art.ExporAtelie(pane.transform, "Pane", "Pane", acabamento))
                pane.GetComponent<Renderer>().enabled = false;
            eventProps[i, 2] = EventProp(art, site, "Delivery trolley", new Color(.29f, .56f, .47f), new(.98f, .83f, .95f));
            streetCrew[i] = art.Person("City service worker", root, site + new Vector3(.85f, 0, 2), new Color(.73f,.64f,.44f));
            streetCrew[i].Root.rotation = Quaternion.Euler(0, 180, 0);
            streetCrew[i].Root.gameObject.SetActive(false);
            for (int kind = 0; kind < 3; kind++)
            {
                GameObject prop = eventProps[i, kind];
                var beacon = art.Part(prop.transform, PrimitiveType.Cube, "Reflective incident marker",
                    new(0, .56f, 0), new(.55f, .15f, .8f), new Color(.92f, .68f, .25f));
                Renderer marker = beacon.GetComponent<Renderer>();
                marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                marker.sharedMaterial = art.RunningLightMaterial(marker.sharedMaterial);
                beacons[i, kind] = marker;
                prop.SetActive(false);
            }
        }

        private void PrepararSemaforoDaOrla()
        {
            var art=arteDoFluxo;
            var root=raizDoFluxo;
            // A nova esquina só recebe tráfego e sinalização no solo.
            semaforoOrla = new GameObject("Travessia da Linha 02");
            semaforoOrla.transform.SetParent(root, false);
            var esquina = CruzamentosComSinal[CostaVidaDaOrla.IndiceSinal];
            BuildSignal(art, CostaVidaDaOrla.IndiceSinal, 0, esquina + new Vector3(-4.4f,0,4.4f), semaforoOrla.transform);
            BuildSignal(art, CostaVidaDaOrla.IndiceSinal, 1, esquina + new Vector3(4.4f,0,-4.4f), semaforoOrla.transform);
            semaforoOrla.SetActive(false);
        }

        private void MaterializarCarroDoFluxo(int i)
        {
            if (cars[i] != null) return;
            // As novas vagas carregam somente quando a cidade tem fôlego.
            var modelo = i < capacidadeAnterior ? FleetStyle(i) : (i % 7) switch
            {
                0 or 3 => CostaVehicle.Style.Kombi,
                1 => CostaVehicle.Style.Compact,
                2 => CostaVehicle.Style.Cruiser,
                4 => CostaVehicle.Style.Duna,
                5 => CostaVehicle.Style.Samba,
                _ => CostaVehicle.Style.StreetBike
            };
            var carro = new CostaVehicle(arteDoFluxo, raizDoFluxo, Vector3.zero, 0,
                FleetPaint(i < capacidadeAnterior ? i : i % 22), style: modelo, traffic: true);
            cars[i] = carro;
            frotaPorCarroceria.Add(carro.ColisorDaCarroceria, i);
            carro.PrepararCondutor(arteDoFluxo, i);
            carro.Root.gameObject.SetActive(false);
        }

        private static GameObject EventProp(HarborBlockout art, Vector3 site, string label, Color color, Vector3 size) =>
            art.Box(label, site + Vector3.up * (size.y * .5f), size, color, true, bake: false);

        // Each corner targets the intersection from the proper lane.
        private static Vector3[] Loop(float left, float right, float bottom, float top) => new Vector3[]
        {
            new(left + 2.25f,0,bottom + 2.25f), new(left + 2.25f,0,top - 2.25f),
            new(right - 2.25f,0,top - 2.25f), new(right - 2.25f,0,bottom + 2.25f)
        };

        private static Vector3[][] BuildLocalRoutes()
        {
            var routes = new Vector3[Routes.Length + 2 + CostaCity.Districts.Length * 2 + 1][];
            Array.Copy(Routes, routes, Routes.Length);
            routes[Routes.Length] = Loop(-123, -79, 29, 76);
            routes[Routes.Length + 1] = Loop(-30, 18, 29, 76);
            int i = Routes.Length + 2;
            foreach (CostaCity.District district in CostaCity.Districts)
            {
                // Both halves of the arterial have independent turnarounds, inside the street.
                routes[i++] = Loop(district.Area.xMin + 7f, CostaCity.HighwayX - 12f,
                    district.Center - 4.5f, district.Center + 4.5f);
                routes[i++] = Loop(CostaCity.HighwayX + 12f, district.Area.xMax - 7f,
                    district.Center - 4.5f, district.Center + 4.5f);
            }
            // Nunca inserir entre os circuitos existentes: SharedRoute usa seus índices.
            var laco = CostaVidaDaOrla.Volta;
            routes[i] = new Vector3[laco.Length];
            for (int n = 0; n < laco.Length; n++)
                routes[i][n] = new Vector3(laco[n].X,0,laco[n].Z);
            return routes;
        }

        internal static bool PontoDeApoioPolicial(Vector3 origem, float distanciaMinima, int variante, out Vector3 apoio)
        {
            float melhor = 130f * 130f;
            float minimoQuadrado = distanciaMinima * distanciaMinima;
            apoio = default;
            bool achou = false;
            for (int i = 0; i < Routes.Length; i++)
            {
                Vector3[] rota = Routes[(i + variante) % Routes.Length];
                for (int j = 0; j < rota.Length; j++)
                {
                    Vector3 inicio = rota[j], fim = rota[(j + 1) % rota.Length];
                    Vector3 trecho = fim - inicio;
                    float t = Mathf.Clamp(Vector3.Dot(origem - inicio, trecho) / trecho.sqrMagnitude, .08f, .92f);
                    Vector3 ponto = inicio + trecho * t;
                    if ((ponto - origem).sqrMagnitude < minimoQuadrado)
                        ponto = inicio + trecho * (t < .5f ? .88f : .12f);
                    float dist = (ponto - origem).sqrMagnitude;
                    if (dist < minimoQuadrado || dist >= melhor)
                        continue;
                    melhor = dist;
                    apoio = ponto;
                    achou = true;
                }
            }
            if (origem.z >= CostaCity.HighwayStart)
                foreach (CostaCity.District distrito in CostaCity.Districts)
                {
                    float x = Mathf.Clamp(origem.x, distrito.Area.xMin + 10f, distrito.Area.xMax - 10f);
                    Vector3 ponto = new(x, 0f, distrito.Center + (variante == 0 ? 2.25f : -2.25f));
                    if ((ponto - origem).sqrMagnitude < minimoQuadrado)
                        ponto.x = x < CostaCity.HighwayX ? distrito.Area.xMax - 12f : distrito.Area.xMin + 12f;
                    float dist = (ponto - origem).sqrMagnitude;
                    if (dist < minimoQuadrado || dist >= melhor)
                        continue;
                    melhor = dist;
                    apoio = ponto;
                    achou = true;
                }
            return achou;
        }

        private void BuildSignal(HarborBlockout art, int site, int axis, Vector3 foot, Transform grupo = null)
        {
            var poste = art.Box("Signal pole", foot + Vector3.up * 1.48f, new(.14f, 2.96f, .14f), new Color(.18f,.21f,.21f), solid: true, bake: grupo == null);
            var caixa = art.Box("Signal housing", foot + Vector3.up * 2.89f, new(.35f,.91f,.35f), new Color(.10f,.12f,.12f), bake: grupo == null);
            var pedestrian = art.Box("Sinal de pedestres", foot + Vector3.up * 1.95f,
                new(.28f,.24f,.28f), Color.gray, bake: false).GetComponent<Renderer>();
            pedestrian.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pedestrian.sharedMaterial = art.RunningLightMaterial(pedestrian.sharedMaterial);
            sinalPedestre[site, axis] = pedestrian;
            if (grupo != null)
            {
                poste.transform.SetParent(grupo, true);
                caixa.transform.SetParent(grupo, true);
                pedestrian.transform.SetParent(grupo, true);
            }
            for (int i = 0; i < 3; i++)
            {
                // A lente atravessa a caixa nos dois sentidos do eixo que controla.
                // Antes a caixa de 35 cm escondia todas as lentes vistas de X.
                Vector3 lente = axis == 0 ? new(.23f,.18f,.39f) : new(.39f,.18f,.23f);
                GameObject lamp = art.Box("Traffic signal lens", foot + Vector3.up * (3.17f - i * .26f),
                    lente, Color.gray, bake: false);
                var renderer = lamp.GetComponent<Renderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.sharedMaterial = art.RunningLightMaterial(renderer.sharedMaterial);
                lamps[site, axis, i] = renderer;
                if (grupo != null) lamp.transform.SetParent(grupo, true);
            }
        }

        internal CostaVehicle ProximoParaEmbarque(Vector3 origem, float limite)
        {
            if (!localPopulation) return null;
            CostaVehicle escolhido = null;
            for (int i = 0; i < cars.Length; i++)
            {
                var candidato = cars[i];
                if (!activeLocal[i] || candidato.Wrecked || candidato.Speed >= 2.2f) continue;
                Vector3 ponto = candidato.Root.position;
                float distancia = (origem - ponto).sqrMagnitude;
                if (distancia >= limite || !candidato.RetiradoDoFluxo &&
                    Vector3.Dot(origem - ponto, candidato.Root.right) >= 0f) continue;
                if (!candidato.TryBoard(origem, ponto, candidato.Root.rotation, out _, out _)) continue;
                limite = distancia;
                escolhido = candidato;
            }
            return escolhido;
        }

        internal bool ReservarCondutor(CostaVehicle veiculo)
        {
            int i = Array.IndexOf(cars, veiculo);
            if (!localPopulation || i < 0 || !activeLocal[i] || veiculo.RetiradoDoFluxo ||
                veiculo.Wrecked || veiculo.Speed >= 2.2f) return false;
            if (carroDaParada == i) LiberarParada();
            LimparViagem(i);
            localState[i].cedendoAosPedestres = false;
            veiculo.StopForBoarding();
            veiculo.RetirarDoFluxo(true);
            return true;
        }

        internal void Reset()
        {
            accumulator = 0;
            vagaLocal = 0;
            AtualizarDesvioVivo(default);
            batidaNaOrla = default;
            ultimoDesvio = default;
            desvioAte = 0d;
            carroDaParada = -1;
            proximaParada = sairDaParada = 0d;
            for (int i=0; i<condutores.Length; i++) ExibirCondutor(i, false);
            RecolherComboio();
            running = false;
            localPopulation = false;
            nextLocalSpawn = 0;
            nextModel = 0;
            framePressure = 0f;
            Array.Clear(activeLocal, 0, activeLocal.Length);
            totalAtivosLocais = 0;
            Array.Clear(progress, 0, progress.Length);
            Array.Clear(detourSide, 0, detourSide.Length);
            Array.Clear(colisaoAte, 0, colisaoAte.Length);
            Array.Clear(creditoDeSimulacao, 0, creditoDeSimulacao.Length);
            buzinaAte = 0d;
            simulationTime = proximaViagem = 0d;
            for (int i = 0; i < viagens.Length; i++) LimparViagem(i);
            EncerrarResgate();
            lastTrafficFrame = null;
            horaDoUltimoQuadroDeTrafego = -1f;
            Array.Clear(freioReplica, 0, freioReplica.Length);
            lastEventFrame = null;
            nextEvent = 24;
            SetIncident(-1, 0);
            incident.remaining = 0;
            for (int i = 0; i < cars.Length; i++)
            {
                localState[i].cedendoAosPedestres = false;
                if (cars[i] == null) continue;
                if (cars[i].RetiradoDoFluxo) cars[i].RetirarDoFluxo(false);
                cars[i].IluminarFreio(0f);
                cars[i].FollowPresentation();
                cars[i].Root.gameObject.SetActive(false);
                if (i >= SharedCars)
                    continue;
                var route = SharedRoute(i);
                segment[i] = (i % 2) * 2;
                int a = segment[i], b = (a + 1) % route.Length;
                state[i] = new Car
                {
                    position = Vector3.Lerp(route[a], route[b], .45f),
                    yaw = Yaw(route[b] - route[a]),
                    oculto = true
                };
                cars[i].ApplyNetwork(state[i].position, state[i].yaw, 0, true);
            }
        }

        internal bool Devolver(int i)
        {
            var carro = cars[i];
            var npc = state[i];
            if (!carro.PodeRestaurarEm(npc.position, Quaternion.Euler(0, npc.yaw, 0), null))
                return false;
            carro.FollowPresentation();
            carro.RetirarDoFluxo(false);
            carro.ApplyNetwork(npc.position, npc.yaw, 0f, true);
            npc.retirado = false;
            npc.cedendoAosPedestres = false;
            npc.tempoRetirada = npc.frente = npc.tras = 0f;
            carro.SetDamage(Vector2.zero);
            progress[i] = default;
            return true;
        }

        internal void Transferir(int i)
        {
            state[i].retirado = true;
            state[i].cedendoAosPedestres = false;
            state[i].speed = 0;
            cars[i].StopForBoarding();
            cars[i].RetirarDoFluxo(true);
        }

        internal void CancelarTransferencia(int i)
        {
            var npc = state[i];
            npc.retirado = false;
            npc.cedendoAosPedestres = false;
            npc.tempoRetirada = 0f;
            cars[i].FollowPresentation();
            cars[i].RetirarDoFluxo(false);
            cars[i].PoseDoor(-1, 0f);
            cars[i].ApplyNetwork(npc.position, npc.yaw, 0f, true);
        }

        internal void Testemunhar(int i)
        {
            foreach (var pessoa in CostaNpcReactions.Active)
                if (pessoa != null && (pessoa.transform.position - state[i].position).sqrMagnitude < 144f)
                    pessoa.ApplyThreat(.48f, false, state[i].position);
        }

        // A simulação é do anfitrião. O cliente que está no menu
        // conhece a capacidade mesmo se Cars ainda é nulo.
        internal int CapacidadeCompartilhada=>state.Length;
        internal Car[] Cars => running ? state : null;
        internal CostaVehicle[] VehiclesForAudio => cars;
        internal CityEvent Incident => incident;
        private CostaVehicle guia, escolta;
        private CostaCitizenRules.ExibicaoLocal exibicaoDoComboio;
        private double comboioAte;
        private float bloqueioDoComboio;

        internal void AcompanharComboio(bool coletar)
        {
            comboioAte = simulationTime + 5;
            if (incident.escolta.z > 0) return;
            GarantirComboio();
            PosicionarComboio(coletar);
        }

        private void GarantirComboio()
        {
            if (guia == null)
            {
                guia = new CostaVehicle(arteDoFluxo, raizDoFluxo, Vector3.zero, 0, HarborBlockout.Mint,
                    style: CostaVehicle.Style.Kombi, traffic: true);
                escolta = new CostaVehicle(arteDoFluxo, raizDoFluxo, Vector3.zero, 0, Color.gray,
                    style: CostaVehicle.Style.Executive, traffic: true);
                guia.PrepararCondutor(arteDoFluxo, 2);
                escolta.PrepararCondutor(arteDoFluxo, 3);
                guia.Root.gameObject.SetActive(false);
                escolta.Root.gameObject.SetActive(false);
                exibicaoDoComboio.ObservarInicial(false);
            }
        }

        private void PosicionarComboio(bool coletar)
        {
            if (!coletar && !running) return;
            for (int j = 0; j < 6; j++)
            {
                Vector3 inicio = new(CostaCity.HighwayX + 4, 0, (coletar ? 410 : 290) + j * 7);
                if (!escolta.PodeRestaurarEm(inicio, Quaternion.identity, null) ||
                    !guia.PodeRestaurarEm(inicio + Vector3.forward * 10, Quaternion.identity, null)) continue;
                incident.escolta = inicio;
                incident.interceptado = coletar;
                break;
            }
        }

        private void RecolherComboio()
        {
            if (exibicaoDoComboio.Mudar(false) && guia != null)
            {
                guia.Root.gameObject.SetActive(false);
                escolta.Root.gameObject.SetActive(false);
            }
            incident.escolta = default;
            incident.interceptado = false;
            bloqueioDoComboio = 0;
        }

        private void ExibirComboio(Vector3 ponto, float velocidade, float noite, bool replicaComboio = false)
        {
            bool novo = exibicaoDoComboio.Mudar(true);
            if (novo)
            {
                guia.Root.gameObject.SetActive(true);
                escolta.Root.gameObject.SetActive(true);
            }
            guia.ApplyNetwork(ponto + Vector3.forward * 10, 0, velocidade, novo || !replicaComboio);
            escolta.ApplyNetwork(ponto, 0, velocidade, novo || !replicaComboio);
            guia.SetRunningLightsLevel(nivelDeLuzDaFrota);
            escolta.SetRunningLightsLevel(nivelDeLuzDaFrota);
        }

        private bool MoverComboio(float dt, float noite)
        {
            if (incident.escolta.z <= 0) return false;
            if (simulationTime > comboioAte)
            {
                RecolherComboio();
                return true;
            }
            if (incident.interceptado || !exibicaoDoComboio.Ativa)
            {
                ExibirComboio(incident.escolta, 0, noite);
                return true;
            }
            float passo = Mathf.Min(420 - incident.escolta.z, dt * (incident.escolta.z < 330 ? 8f : 13f));
            passo = guia.SimulatedTravel(guia.Root.position, Quaternion.identity, Vector3.forward, passo);
            if (passo > .001f)
                passo = escolta.SimulatedTravel(escolta.Root.position, Quaternion.identity, Vector3.forward, passo);
            bloqueioDoComboio = passo < .01f ? bloqueioDoComboio + dt : 0f;
            incident.escolta += Vector3.forward * passo;
            incident.interceptado = incident.escolta.z >= 419.9f || bloqueioDoComboio >= 4f;
            ExibirComboio(incident.escolta, passo / dt, noite);
            return true;
        }

        internal void Simulate(float step, float hour, Vector3? pursuit, float elapsed = -1, Vector3? observer = null,
            Vector3? segundoObservador = null, Camera segundaCamera = null, int orcamentoDoMundo = 0, bool maisTrafego = false)
        {
            if (!CostaCitizenRules.Finite(step) || step <= 0 || !CostaCitizenRules.Finite(hour))
                return;
            if (localPopulation != observer.HasValue)
            {
                Reset();
                localPopulation = observer.HasValue;
            }
            float clock = elapsed >= 0 ? elapsed : step;
            if (!CostaCitizenRules.Finite(clock) || clock < 0) return;
            simulationTime += Mathf.Min(clock, .6f);
            if (observer.HasValue)
            {
                if (soloCamera == null) soloCamera = Camera.main;
                int vistas = 1;
                vistasLocais[0] = new CostaCitizenObserver(observer.Value, soloCamera);
                if (segundoObservador.HasValue && segundaCamera != null && segundaCamera.isActiveAndEnabled)
                {
                    vistasLocais[1] = new CostaCitizenObserver(segundoObservador.Value, segundaCamera);
                    vistas = 2;
                }
                if (!observers.Set(vistasLocais, vistas))
                    return;
            }
            permitirMaisCarros = localPopulation && maisTrafego;
            if (localPopulation)
            {
                float desejado = Mathf.Clamp(orcamentoDoMundo, 0, 4) * .19f;
                framePressure = Mathf.Max(CostaPressaoDeQuadro.Atualizar(framePressure, Time.unscaledDeltaTime, clock), desejado);
            }
            // Carry a bounded amount of physical work into the next frame.
            accumulator = Mathf.Min(accumulator + clock, .6f);
            motorHour = hour;
            running = true;

            bool incidentGeometryChanged = false;
            if (incident.site >= 0)
            {
                incident.remaining -= clock;
                if (incident.remaining <= 0)
                {
                    incidentGeometryChanged = SetIncident(-1, 0);
                    nextEvent = random.Next(30, 66);
                }
            }
            else if ((nextEvent -= clock) <= 0)
            {
                if (localPopulation && CostaCitizenRules.LimiteDeEventos(
                    CostaPreferencias.GetInt("CostaLimiteEventosSolo", constrained ? 1 : 2), constrained, framePressure) <=
                    (EventoDeRuaAtivo?.Invoke() == true ? 1 : 0))
                    nextEvent = 5f;
                else
                {
                    int site = random.Next(EventSites.Length);
                    if (site == ultimoIncidente)
                        site = (site + 1 + random.Next(EventSites.Length - 1)) % EventSites.Length;
                    Vector3 at = EventSites[site] + Vector3.up * .7f;
                    if (!Physics.CheckBox(at, new Vector3(1.15f, .66f, 2f), Quaternion.identity,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    {
                        incidentGeometryChanged = SetIncident(site, random.Next(3));
                        ultimoIncidente = site;
                        incident.remaining = random.Next(16, 31);
                    }
                    else
                        nextEvent = 3;
                }
            }

            // Road props must be visible to this tick's obstruction queries. An
            // incident can also change between fleet ticks.
            if (incidentGeometryChanged)
            {
                using (SyncIncidenteMarker.Auto())
                    Physics.SyncTransforms();
            }
            if (accumulator < .075f)
                return;
            float dt = Mathf.Min(.2f, accumulator);
            accumulator -= dt;
            if (!localPopulation) chuvaLocal = HarborWeather.Conditions.At(hour).Rain;
            float night = HarborDaylight.CityNight(hour);
            nivelDeLuzDaFrota=CostaVehicle.NivelDasLuzes(night);
            bool collidersChanged = MoverComboio(dt, night);
            using (FleetStepMarker.Auto())
            {
                if (observer.HasValue)
                {
                    LerDesvioVivo(observer.Value, observers.Count > 1 ? segundoObservador : null);
                    collidersChanged |= StepLocalFleet(observer.Value, dt, night, pursuit);
                    collidersChanged |= AtualizarResgate(dt, night);
                }
                else
                    for (int i = 0; i < SharedCars; i++)
                        if (!state[i].retirado)
                        {
                            var npc = state[i];
                            var rota = SharedRoute(i);
                            if (npc.oculto)
                            {
                                if (!cars[i].PodeRestaurarEm(npc.position, Quaternion.Euler(0, npc.yaw, 0), null) &&
                                    !TryRecover(i, npc, rota)) continue;
                                npc.oculto = false;
                            }
                            collidersChanged |= StepCar(i, npc, IndiceDaRotaCompartilhada(i), dt, night, pursuit);
                        }
            }
            // A changed incident was already synchronized before the fleet queries.
            // Keep scene-wide synchronization for moved/spawned/retired fleet colliders.
            if (collidersChanged)
                using (SyncMarker.Auto())
                    Physics.SyncTransforms();
        }

        private bool StepLocalFleet(Vector3 observer, float dt, float night, Vector3? pursuit)
        {
            bool changed = false;
            vagasQuePodemSurgir = CostaDensidadeDaCidade.Folego(capacidadeAnterior, cars.Length,
                permitirMaisCarros, framePressure, observers.Count > 1, chuvaLocal >= .55f);
            int baseline = capacidadeAnterior <= 18 ? 11 : capacidadeAnterior <= 26 ? 15 : 19;
            int bonus = Mathf.RoundToInt((capacidadeAnterior - baseline) * Mathf.Clamp01(1f - framePressure * 1.7f)) +
                vagasQuePodemSurgir - capacidadeAnterior;
            int limite = Mathf.Clamp(CostaPreferencias.GetInt("CostaLimiteCarrosSolo", vagasQuePodemSurgir), 3, vagasQuePodemSurgir);
            var bairro = CostaFluxoSantaLuz.Bairro(observer.x, observer.z);
            int target = CostaCitizenRules.LimitarCidade(baseline + bonus - (night > .7f ? 2 : 0), limite,
                CostaCity.RegionAt(observer), motorHour, chuvaLocal, incident.site >= 0 &&
                (observer - EventSites[incident.site]).sqrMagnitude < 60f * 60f);
            target = CostaFluxoSantaLuz.AjustarAlvo(target, limite, bairro, motorHour, chuvaLocal, framePressure);
            int active = totalAtivosLocais;
            Array.Clear(ocupacaoDeRota, 0, ocupacaoDeRota.Length);
            for (int n = 0; n < active; n++)
                ocupacaoDeRota[localRoute[indicesAtivosLocais[n]]]++;
            for (int n = 0; n < totalAtivosLocais;)
            {
                // A lista densa está em ordem de índice. Se uma vaga sair,
                // recuar o cursor para não perder a sucessora que ocupou o lugar.
                int i = indicesAtivosLocais[n++];
                bool retirado = cars[i].RetiradoDoFluxo;
                if (retirado)
                {
                    localState[i].position = cars[i].Root.position;
                    localState[i].yaw = cars[i].Root.eulerAngles.y;
                    localState[i].speed = cars[i].SignedSpeed;
                    localState[i].cedendoAosPedestres = false;
                    cars[i].SetRunningLightsLevel(nivelDeLuzDaFrota);
                }
                float d = observers.DistanceSquared(localState[i].position);
                if (retirado && d <= DespawnDistance * DespawnDistance) continue;
                if ((d > DespawnDistance * DespawnDistance || (active > target && (d > SpawnOuter * SpawnOuter ||
                        i >= vagasQuePodemSurgir && d > 29f * 29f))) &&
                    observers.CanChange(localState[i].position, cars[i].Root, 25, new Vector3(3, 2.5f, 5)))
                {
                    if (cars[i].RetiradoDoFluxo) cars[i].RetirarDoFluxo(false);
                    DefinirVagaLocal(i, false);
                    n--;
                    cars[i].IluminarFreio(0f);
                    if (carroDaParada == i) LiberarParada();
                    LimparViagem(i);
                    ocupacaoDeRota[localRoute[i]]--;
                    cars[i].Root.gameObject.SetActive(false);
                    changed = true;
                    active--;
                    continue;
                }
                if (retirado) continue;
                float intervalo = CostaCitizenRules.IntervaloDeTrafego(d, framePressure, constrained);
                float passo = creditoDeSimulacao[i].Passo(i, intervalo, dt);
                if (passo > 0f)
                    changed |= viagens[i].N > 0 ? Viajar(i, localState[i], passo, night) :
                        StepCar(i, localState[i], localRoute[i], passo, night, pursuit);
            }
            if (active >= target || Time.unscaledTime < nextLocalSpawn)
                return changed;
            bool leve = constrained || framePressure > .22f;
            nextLocalSpawn = Time.unscaledTime + (leve ? .28f : .14f);
            int free = FreeModel();
            if (free >= 0 && cars[free] == null)
            {
                MaterializarCarroDoFluxo(free);
                return changed; // Não acumular criação e sondas físicas no mesmo tick.
            }
            if (free >= 0 && TrySpawnLocal(free, bairro, leve ? 12 : 28))
            {
                nextModel = (nextModel + 1) % SoloOrder.Length;
                changed = true;
            }
            return changed;
        }

        private bool TrySpawnLocal(int slot, CostaFluxoSantaLuz.Polo bairro, int tentativas)
        {
            // Test a bounded rotating batch of lane positions. Do not place a car in viewer's path,
            // on occupied geometry, or next to another newly placed car awaiting transform sync.
            const int pointsPerRoute = 12;
            Vector3 half = cars[slot].TrafficSpawnBounds;
            Vector3 lift = Vector3.up * (half.y + .08f);
            // Testar dois candidatos do bairro sem aumentar o lote de
            // tentativas. As regras de visibilidade valem nas duas telas.
            int preferida = bairro switch
            {
                CostaFluxoSantaLuz.Polo.Morro => Routes.Length,
                CostaFluxoSantaLuz.Polo.Centro => Routes.Length + 1,
                CostaFluxoSantaLuz.Polo.Orla => RotaDaOrla,
                _ => -1
            };
            int tetoPorRota = (constrained ? 2 : 3) + (vagasQuePodemSurgir > capacidadeAnterior ? 1 : 0);
            bool preferir = preferida >= 0 && !circuitosInterditados[preferida] &&
                ocupacaoDeRota[preferida] < tetoPorRota &&
                CostaFluxoSantaLuz.Preferir(bairro, motorHour, chuvaLocal, framePressure);
            for (int attempt = 0; attempt < tentativas; attempt++)
            {
                int location = preferir && attempt < 2
                    ? preferida * pointsPerRoute + vagaLocal++ % pointsPerRoute
                    : spawnCursor++ % (LocalRoutes.Length * pointsPerRoute);
                if (vagaLocal == pointsPerRoute) vagaLocal = 0;
                if (spawnCursor == LocalRoutes.Length * pointsPerRoute) spawnCursor = 0;
                int route = location / pointsPerRoute, point = location % pointsPerRoute;
                if (circuitosInterditados[route] || ocupacaoDeRota[route] >= tetoPorRota)
                    continue;
                int seg = point / 3;
                Vector3[] line = LocalRoutes[route];
                Vector3 a = line[seg], b = line[(seg + 1) % line.Length];
                if ((b - a).sqrMagnitude < 11f * 11f)
                    continue;
                Vector3 at = Vector3.Lerp(a, b, .25f + (point % 3) * .25f);
                float d = observers.DistanceSquared(at);
                if (d < 25f * 25f || d > SpawnOuter * SpawnOuter)
                    continue;
                bool spaced = true;
                for (int n = 0; n < totalAtivosLocais; n++)
                    if ((localState[indicesAtivosLocais[n]].position - at).sqrMagnitude < 13f * 13f)
                    {
                        spaced = false;
                        break;
                    }
                if (!spaced || !observers.CanChange(at, null, 25, new Vector3(3, 2.5f, 5)))
                    continue;
                Vector3 bearing = (b - a).normalized;
                Quaternion rotation = Quaternion.LookRotation(bearing);
                if (!Physics.Raycast(at + Vector3.up, Vector3.down, 1.25f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || Physics.CheckBox(at + lift, half, rotation,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || Blocked(cars[slot], at, bearing, 3.0f))
                    continue;
                localRoute[slot] = route;
                LimparViagem(slot);
                colisaoAte[slot] = 0d;
                creditoDeSimulacao[slot] = default;
                cars[slot].SetDamage(Vector2.zero);
                segment[slot] = seg;
                Car car = localState[slot];
                car.position = at;
                car.yaw = Yaw(bearing);
                car.speed = 3f;
                car.cedendoAosPedestres = false;
                var vehicle = cars[slot];
                vehicle.ApplyNetwork(car.position, car.yaw, car.speed, true);
                vehicle.Root.gameObject.SetActive(true);
                DefinirVagaLocal(slot, true);
                progress[slot] = default;
                return true;
            }
            return false;
        }

        private bool ReterNaEsquina(int index, Vector3 alvo, Vector3 rumo, Vector3 saida,
            float restante, int signal, out float linha)
        {
            if (!localPopulation && signal >= EventSites.Length) signal = -1;
            linha = 0f;
            if (signal < 0) return false;
            Vector3 centro = CruzamentosComSinal[signal];
            Vector3 canto = alvo - centro;
            if (localPopulation && signal == CostaVidaDaOrla.IndiceSinal)
                linha = CostaVidaDaOrla.LinhaDeRetencao(alvo.x, alvo.z, rumo.x, rumo.z);
            else
                linha = CostaFluxoViario.Linha(canto.x, canto.z, rumo.x, rumo.z);

            // A troca para amarelo não deve congelar um carro dentro da caixa.
            // Inclui conectores de viagem de 4,5 m entre vértices do mesmo sinal.
            if (!CostaFluxoViario.AntesDaLinha(restante, linha)) return false;
            if (restante - linha > 14f) return false;
            // No host e nas réplicas o relógio vem de WorldHour. Converter
            // para segundos evita amarelos quatro vezes mais breves à noite.
            Car atual = localPopulation ? localState[index] : state[index];
            if (!CostaFluxoViario.AlcancaVerde(FaseAtual(signal),
                Mathf.Abs(rumo.x) > .5f, restante - linha, atual.speed, chuvaLocal)) return true;

            // Consulta só as posições autoritativas da frota, inclusive movimentos
            // deste passo ainda não enviados ao PhysX. Sem reserva órfã no pool.
            Vector3 proximo = saida - alvo;
            Vector3 via = proximo.sqrMagnitude >= 8f * 8f ? proximo.normalized : Vector3.zero;
            int total = localPopulation ? totalAtivosLocais : SharedCars;
            for (int n = 0; n < total; n++)
            {
                int i = localPopulation ? indicesAtivosLocais[n] : n;
                if (i == index || localPopulation && cars[i].RetiradoDoFluxo) continue;
                Car outro = localPopulation ? localState[i] : state[i];
                if (outro == null || outro.retirado || outro.oculto) continue;
                Vector3 pos = outro.position - centro;
                if (Mathf.Abs(pos.y) > 2f || Mathf.Abs(pos.x) > 18f || Mathf.Abs(pos.z) > 18f) continue;
                if (CostaFluxoViario.OcupaCruzamento(signal, pos.x, pos.z) ||
                    CostaFluxoViario.SaidaFechada(pos.x - canto.x, pos.z - canto.z,
                        via.x, via.z, outro.speed))
                    return true;
            }
            return false;
        }

        private float VelocidadeDoLider(int index, Vector3 rumo, float folga, out bool aguardarFila)
        {
            aguardarFila = false;
            // -1: não é parte da frota. Um veículo parado ou cruzando não é
            // entulho: mantenha a fila, sem tentar passar pela calçada.
            int total = localPopulation ? cars.Length : SharedCars;
            if (!TentarAcharCarroceria(bloqueioReportado, index, total, out int i)) return -1f;
            if (cars[i].RetiradoDoFluxo) return 0f;
            Car outro = localPopulation ? localState[i] : state[i];
            if (outro == null || outro.oculto || outro.retirado) return 0f;
            float alinhamento = Vector3.Dot(cars[i].Root.forward, rumo);
            aguardarFila = CostaFluxoViario.EsperaNaFila(alinhamento, outro.speed, folga);
            return Mathf.Max(0f, outro.speed * alinhamento);
        }

        private bool TentarAcharCarroceria(Collider colisor, int origem, int total, out int indice)
        {
            // Preserve o nulo da Unity (inclusive objeto destruído) e ignore
            // acessórios, outros pools e vagas solo em uma sessão em rede.
            indice = -1;
            return colisor != null && frotaPorCarroceria.TryGetValue(colisor, out indice)
                && indice != origem && indice < total;
        }

        private bool StepCar(int index, Car car, int idRota, float dt, float night, Vector3? pursuit)
        {
            CostaVehicle vehicle = cars[index];
            float velocidadeAntes = car.speed;
            Vector3[] route = LocalRoutes[idRota];
            int a = segment[index], b = (a + 1) % route.Length;
            ref readonly TrechoFixo trecho = ref TrechosFixos[idRota][a];
            Vector3 direction = trecho.Rumo;
            Vector3 right = trecho.Direita;
            float distance = Vector3.Dot(trecho.Alvo - car.position, direction);
            float distanciaDaPerseguicao2 = pursuit.HasValue ? (pursuit.Value - car.position).sqrMagnitude : float.PositiveInfinity;
            bool flee = distanciaDaPerseguicao2 < 24 * 24;
            float targetSpeed = Mathf.Lerp(index % 2 == 0 ? 8.1f : 6.7f, index % 2 == 0 ? 6.4f : 3.7f, night);
            bool resgatePerto = localPopulation && ambulancia.Root.gameObject.activeSelf &&
                (ambulancia.Root.position - car.position).sqrMagnitude < 16f * 16f;
            bool aviso = localPopulation && simulationTime < buzinaAte &&
                (car.position - buzinaOrigem).sqrMagnitude < 23f * 23f &&
                Vector3.Dot(car.position - buzinaOrigem, buzinaFrente) > 0f;
            if (resgatePerto || aviso)
                targetSpeed = Mathf.Min(targetSpeed, resgatePerto ? 2.25f : 3.6f);
            if (flee)
                targetSpeed = Mathf.Min(targetSpeed, CostaFluxoViario.LimiteDaPerseguicao(distanciaDaPerseguicao2));

            bool red = ReterNaEsquina(index, trecho.Alvo, direction, trecho.Saida, distance, trecho.Sinal, out float stopLine);
            if (localPopulation)
            {
                var bairro = CostaFluxoSantaLuz.Bairro(car.position.x, car.position.z);
                targetSpeed = Mathf.Min(targetSpeed, CostaFluxoSantaLuz.Velocidade(bairro, motorHour, chuvaLocal));
                targetSpeed = Mathf.Min(targetSpeed, CostaFluxoSantaLuz.LimiteDaInterdicao(desvioVivo,
                    car.position.x, car.position.z, route[b].x, route[b].z));
            }
            targetSpeed = Mathf.Min(targetSpeed, CostaFluxoViario.VelocidadeDaCurva(distance, chuvaLocal));
            if (red)
                targetSpeed = Mathf.Min(targetSpeed, CostaFluxoViario.ParaReter(distance - stopLine, chuvaLocal));

            // Stay in the lane. A staggered offset permits passing small debris,
            // while full-width obstacles and crossing traffic force a stop.
            float lane = Vector3.Dot(route[b] - car.position, right);
            bool corredorDaParada = localPopulation && localRoute[index] == 0 && a == 1;
            if (corredorDaParada && carroDaParada == -1 && simulationTime >= proximaParada &&
                !flee && !resgatePerto && index % 3 == 0 &&
                car.position.x >= EntradaParada - 2f && car.position.x <= EntradaParada)
            {
                carroDaParada = index;
                sairDaParada = 0d;
            }
            bool naParada = localPopulation && carroDaParada == index;
            if (naParada && (!corredorDaParada || flee || resgatePerto || car.position.x >= SaidaParada))
            {
                LiberarParada();
                naParada = false;
            }
            if (naParada)
            {
                float x = car.position.x;
                bool saindo = sairDaParada > 0d && simulationTime >= sairDaParada;
                float desvio = saindo ? Mathf.InverseLerp(SaidaParada, PontoParada, x) :
                    Mathf.InverseLerp(EntradaParada, PontoParada - 2f, x);
                // Move gently toward the curb before the stop, then merge forward.
                lane += 2.0f * desvio;
                if (!saindo)
                {
                    targetSpeed = Mathf.Min(targetSpeed, Mathf.Sqrt(5f * Mathf.Max(0f, PontoParada - x)));
                    if (x >= PontoParada - .30f && sairDaParada == 0d)
                        sairDaParada = simulationTime + 7d + index % 4;
                    if (sairDaParada > 0d)
                        targetSpeed = 0f;
                }
                targetSpeed = Mathf.Min(2.7f, targetSpeed);
            }
            // No acidente da orla antecipar a saída lateral e retomar
            // a linha depois da cauda. A mesma sonda decide se cabe;
            // sem espaço parar na fila, não atravessar guia nem contramão.
            bool atento = localPopulation && localRoute[index] == RotaDaOrla && a == 0 &&
                batidaNaOrla.Proximo(car.position.x, car.position.z, simulationTime);
            bool contorno = false;
            if (atento)
            {
                targetSpeed = Mathf.Min(targetSpeed, 3.3f);
                if (!red && !resgatePerto && !flee && !aviso && simulationTime >= colisaoAte[index] &&
                    batidaNaOrla.Manobra(car.position.x, car.position.z, vehicle.MeiasDimensoes.x,
                        simulationTime, out float correcao))
                {
                    lane += correcao;
                    contorno = true;
                }
            }
            lane = Mathf.Clamp(lane, -1.4f, 1.4f);
            float curva = distance < 2.65f && !naParada && !red
                ? trecho.Curva : 0f;
            float steer = CostaFluxoViario.Direcao(lane, distance, curva);
            // Reutilize a expressão normalizada do trecho só para zero positivo.
            Vector3 heading = BitConverter.SingleToInt32Bits(steer) == 0
                ? trecho.EmLinha : (direction + right * steer).normalized;
            float probe = CostaFluxoViario.DistanciaDaSonda(car.speed, distance, chuvaLocal);
            float primeiroBloqueio = DistanciaDoBloqueio(vehicle, car.position, heading, probe,
                out bool sondagemCompleta, out bool bloqueadoPorPedestre);
            car.cedendoAosPedestres = bloqueadoPorPedestre;
            bool acidente = sondagemCompleta && primeiroBloqueio <= Mathf.Min(.55f, car.speed * dt + .08f) &&
                car.speed > 3.2f && bloqueioReportado != null;
            if (acidente)
            {
                if (localPopulation)
                    acidente = RegistrarColisaoDeFrota(index, car, bloqueioReportado);
                else
                    ContatoDaFrota?.Invoke(index, heading * car.speed, contatoDaSonda);
            }
            bool clearCorridor = sondagemCompleta && float.IsPositiveInfinity(primeiroBloqueio);
            float lider = VelocidadeDoLider(index, heading, primeiroBloqueio, out bool aguardarFila);
            if (!clearCorridor)
            {
                // Mantém zona de frenagem junto ao cruzamento e nunca usa
                // a contramão para desviar do veículo parado à frente.
                bool bypass = !atento && lider < 0f && !red && !naParada && distance > 14f && Mathf.Abs(lane) < .8f && sondagemCompleta &&
                    primeiroBloqueio > 1.2f && car.speed < 4.5f;
                Vector3 detour = bypass ? trecho.Contorno : default;
                if (bypass && !Blocked(vehicle, car.position, detour, probe + 1f))
                {
                    heading = detour;
                    clearCorridor = true;
                    sondagemCompleta = true;
                    primeiroBloqueio = float.PositiveInfinity;
                    targetSpeed = Mathf.Min(targetSpeed, 2.6f);
                }
                else
                    targetSpeed = sondagemCompleta
                        ? CostaFluxoViario.Seguir(targetSpeed, primeiroBloqueio, lider, chuvaLocal) : 0f;
            }

            if (acidente || simulationTime < colisaoAte[index])
            {
                car.speed = 0f;
                targetSpeed = 0f;
            }
            car.speed = CostaFluxoViario.Aproximar(car.speed, targetSpeed, dt, chuvaLocal);
            float idealYaw = Yaw(heading);
            float angleError = Mathf.Abs(Mathf.DeltaAngle(car.yaw, idealYaw));
            float advance = car.speed * dt * (angleError > 45 ? .18f : 1f);
            if (naParada && (sairDaParada == 0d || simulationTime < sairDaParada))
                advance = Mathf.Min(advance, Mathf.Max(0, PontoParada - car.position.x));
            advance = CostaFluxoViario.Avanco(advance, distance, red, stopLine);
            // Same origin, extent and bearing: a clear long cast covers a shorter move.
            // A blocked long cast must still try the short move so braking behaviour is unchanged.
            float moveProbe = advance + .23f;
            bool percursoLivre = advance > 0 && (sondagemCompleta && moveProbe <= probe
                ? primeiroBloqueio > moveProbe + .45f : !Blocked(vehicle, car.position, heading, moveProbe + .45f));
            float giro = Mathf.MoveTowardsAngle(car.yaw, idealYaw, dt * 116f);
            if (percursoLivre && vehicle.TrajetoLivre(car.position, car.position + heading * advance,
                Quaternion.Euler(0, car.yaw, 0), Quaternion.Euler(0, giro, 0)))
            {
                float antes = car.position.x;
                car.position += heading * advance;
                // Aviso somente após cruzar o ponto pela lateral com movimento
                // efetivo. Uma intenção de virar ou uma fila não viram notícia.
                if (contorno && batidaNaOrla.Contornou(antes,car.position.x,car.position.z,simulationTime,out var lugar))
                {
                    ultimoDesvio = new(lugar.X,0,lugar.Z);
                    desvioAte = simulationTime + 8d;
                }
            }
            else if (advance > 0)
                car.speed = 0;

            float distanciaFinal = Vector3.Dot(route[b] - car.position, direction);
            if (red && distanciaFinal <= stopLine + .001f)
                car.speed = 0f;

            if (distanciaFinal <= .38f)
            {
                segment[index] = b;
                if (localPopulation && !red && !flee && simulationTime >= colisaoAte[index])
                {
                    int circuito = localRoute[index];
                    bool desviou = circuitosInterditados[circuito] && TentarDesvioVivo(index, car, circuito * PontosPorLaco + b);
                    if (!desviou) TentarViagem(index, car, circuito, b);
                }
            }
            if (car.speed > .04f)
                car.yaw = giro;

            // Esperar sinal/jogador não é falha de navegação. Bloqueio persistente tem recuperação
            // limitada, mas só muda de posição quando origem E destino estão fora de todas as vistas.
            // Consultas de corredor só informam a recuperação se não houver
            // outra razão para esperar. A sonda de movimento continua intacta.
            bool deveAvancar = !(red && distance <= stopLine + 1f) && !aguardarFila &&
                (!naParada || sairDaParada == 0d || simulationTime >= sairDaParada) &&
                simulationTime >= colisaoAte[index] && distance > .5f;
            if (deveAvancar)
                deveAvancar = !observers.Blocks(car.position, car.position + heading * (probe + 2.4f), 1.05f, 1.8f) &&
                    citizens?.BlocksTraffic(car.position, heading, probe + 2.4f, 1.05f) != true;
            int stalled = progress[index].Tick(simulationTime, car.position.x, car.position.z, deveAvancar);
            if (stalled > 0)
            {
                detourSide[index]++;
                if (vehicle.CorrigirEncaixe(car.position, Quaternion.Euler(0, car.yaw, 0), out Vector3 saida))
                {
                    car.position = saida;
                    car.speed = 0f;
                    progress[index] = default;
                    stalled = 0;
                }
            }
            if (stalled >= 3 && (!localPopulation || viagens[index].N == 0) &&
                (localPopulation && Descongestionar(index, car, route) || TryRecover(index, car, route)))
            {
                if (naParada) LiberarParada();
                progress[index] = default;
            }

            bool activated = !vehicle.Root.gameObject.activeSelf;
            if (activated) vehicle.Root.gameObject.SetActive(true);
            bool poseChanged = vehicle.ApplyNetwork(car.position, car.yaw, car.speed, true);
            vehicle.SetRunningLightsLevel(nivelDeLuzDaFrota);
            vehicle.IluminarFreio(CostaFluxoViario.LuzDeFreio(velocidadeAntes, car.speed, dt,
                targetSpeed < .35f || red || aguardarFila || car.cedendoAosPedestres));
            return activated || poseChanged;
        }

        private bool RegistrarColisaoDeFrota(int origem, Car carro, Collider outro)
        {
            if (simulationTime < colisaoAte[origem] ||
                !TentarAcharCarroceria(outro, origem, cars.Length, out int i) ||
                !activeLocal[i] || simulationTime < colisaoAte[i])
                return false;
            Vector3 normal = contatoDaSonda.normal;
            float diferenca = CostaConducao.VelocidadeDeContato(
                Vector3.Dot(Quaternion.Euler(0, carro.yaw, 0) * Vector3.forward * carro.speed, normal),
                Vector3.Dot(Quaternion.Euler(0, localState[i].yaw, 0) * Vector3.forward * localState[i].speed, normal));
            if (diferenca < 2.7f) return false;
            colisaoAte[i] = colisaoAte[origem] = simulationTime + Mathf.Clamp(diferenca, 4f, 10f);
            localState[i].speed = 0f;
            float avaria = Mathf.InverseLerp(2.7f, 15f, diferenca) * .55f;
            bool frente = Vector3.Dot(contatoDaSonda.point - localState[i].position, cars[i].Root.forward) > 0;
            cars[i].SetDamage(Vector2.Min(Vector2.one, cars[i].Damage + (frente ? Vector2.right : Vector2.up) * avaria));
            cars[origem].SetDamage(Vector2.Min(Vector2.one, cars[origem].Damage + Vector2.right * avaria));
            Vector3 ponto = (carro.position + localState[i].position) * .5f;
            ReportarAcidente(ponto, ferido: true);
            AoColidir?.Invoke(ponto);
            return true;
        }

        private bool Blocked(CostaVehicle vehicle, Vector3 from, Vector3 bearing, float distance)
        {
            float obstaculo = DistanciaDoBloqueio(vehicle, from, bearing, distance, out bool completa, out _);
            return !completa || !float.IsPositiveInfinity(obstaculo);
        }

        private float DistanciaDoBloqueio(CostaVehicle vehicle, Vector3 from, Vector3 bearing, float distance,
            out bool completa, out bool bloqueadoPorPedestre)
        {
            bloqueioReportado = null;
            bloqueadoPorPedestre = false;
            Vector3 inicio = from - bearing * 1.5f;
            if (observers.Blocks(inicio, from + bearing * (distance + 2.6f), 1.05f, 1.8f) ||
                (bloqueadoPorPedestre = citizens?.BlocksTraffic(inicio, bearing, distance + 4.1f, 1.05f) == true))
            {
                completa = true;
                return 0f;
            }
            float maisProximo = float.PositiveInfinity;
            int count = Physics.BoxCastNonAlloc(from + vehicle.CentroDeColisao,
                vehicle.MeiasDimensoes, bearing, obstacles, Quaternion.LookRotation(bearing), distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider obstacle = obstacles[i].collider;
                if (obstacle != null && !vehicle.OwnsCollider(obstacle) && obstacles[i].distance < maisProximo)
                {
                    maisProximo = obstacles[i].distance;
                    bloqueioReportado = obstacle;
                    contatoDaSonda = obstacles[i];
                }
            }
            // Um buffer saturado pode esconder um bloqueio mais próximo. Refaça a sondagem curta nesse caso.
            completa = count < obstacles.Length;
            return maisProximo;
        }

        private void LiberarParada()
        {
            carroDaParada = -1;
            proximaParada = simulationTime + 22d;
        }

        internal bool ShouldWaitForTraffic(Vector3 from, Vector3 to, float radius)
        {
            if (!running) return false;
            int sinais = localPopulation ? CruzamentosComSinal.Length : EventSites.Length;
            for (int sinal = 0; sinal < sinais; sinal++)
                if (EntrandoNaTravessia(from, to, CruzamentosComSinal[sinal]) && CostaFluxoViario.Pedestre(FaseAtual(sinal)) != 1)
                    return true;
            int count = localPopulation ? totalAtivosLocais : SharedCars;
            float width = 1.12f + radius;
            float width2 = width * width;
            for (int n = 0; n < count; n++)
            {
                int i = localPopulation ? indicesAtivosLocais[n] : n;
                Car car = localPopulation ? localState[i] : state[i];
                if (car == null || car.oculto || car.retirado || Mathf.Abs(car.position.y - from.y) > 2) continue;
                // StepCar atualiza a cortesia tanto na frota solo quanto na frota autoritativa.
                float alcance = CostaCitizenRules.ProjecaoDeCarro(car.speed, car.cedendoAosPedestres);
                // Se o carro já cedeu, não trate a faixa à sua frente como ocupada pelo futuro movimento.
                // A cápsula do pedestre ainda testa a carroceria e a via continua sujeita ao semáforo.
                if (alcance == 0f || CostaCitizenRules.ForaDaSonda(to.x, to.z,
                    car.position.x, car.position.z, CostaCitizenRules.LimiteDaSonda2(alcance, width))) continue;
                Vector3 forward = car.DirecaoDaSonda();
                Vector3 end = car.position + forward * alcance;
                if (CostaCitizenRules.SegmentDistanceSquared(to.x, to.z,
                    car.position.x, car.position.z, end.x, end.z) < width2) return true;
            }
            return false;
        }

        private bool Descongestionar(int index, Car car, Vector3[] original)
        {
            int atual = localRoute[index];
            for (int passo = 1; passo <= 3; passo++)
            {
                int rota = (atual + passo) % LocalRoutes.Length;
                Vector3[] alternativa = LocalRoutes[rota];
                if (ocupacaoDeRota[rota] >= ocupacaoDeRota[atual] ||
                    (alternativa[0] - original[0]).sqrMagnitude > 75f * 75f)
                    continue;
                if (!TryRecover(index, car, alternativa))
                    continue;
                ocupacaoDeRota[atual]--;
                ocupacaoDeRota[rota]++;
                localRoute[index] = rota;
                return true;
            }
            return false;
        }

        private bool TryRecover(int index, Car car, Vector3[] route)
        {
            Vector3 size = new(3, 2.5f, 5);
            if (!observers.CanChange(car.position, cars[index].Root, 30, size)) return false;
            for (int i = 0; i < route.Length * 2; i++)
            {
                int part = (segment[index] + 1 + i / 2) % route.Length;
                Vector3 direction = (route[(part + 1) % route.Length] - route[part]).normalized;
                Vector3 candidate = Vector3.Lerp(route[part], route[(part + 1) % route.Length], i % 2 == 0 ? .3f : .65f);
                if ((localPopulation && desvioVivo.Perto(candidate.x, candidate.z, 4f)) ||
                    !observers.CanChange(candidate, null, 30, size) ||
                    !Physics.Raycast(candidate + Vector3.up, Vector3.down, 1.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    !cars[index].PodeRestaurarEm(candidate, Quaternion.LookRotation(direction), null) ||
                    Blocked(cars[index], candidate, direction, 3)) continue;
                bool separated = true;
                for (int j = 0; j < cars.Length; j++)
                    if (j != index && cars[j]?.Root.gameObject.activeSelf == true &&
                        (cars[j].Root.position - candidate).sqrMagnitude < 13 * 13) { separated = false; break; }
                if (!separated) continue;
                car.position = candidate;
                car.yaw = Yaw(direction);
                car.speed = 0;
                segment[index] = part;
                return true;
            }
            return false;
        }

        internal void Present(Car[] remote, CityEvent worldEvent, float hour)
        {
            if (remote?.Length != SharedCars)
                return;
            if (localPopulation)
                Reset();
            bool receivedTraffic = remote != lastTrafficFrame;
            float agora = Time.unscaledTime;
            float intervalo = horaDoUltimoQuadroDeTrafego >= 0f ? agora - horaDoUltimoQuadroDeTrafego : .2f;
            bool receivedEvent = worldEvent != lastEventFrame;
            bool collisionChanged = false;
            float night = HarborDaylight.CityNight(hour);
            nivelDeLuzDaFrota=CostaVehicle.NivelDasLuzes(night);
            for (int i = 0; i < SharedCars; i++)
            {
                if (remote[i]?.retirado == true)
                {
                    freioReplica[i] = 0f;
                    if (!cars[i].RetiradoDoFluxo)
                    {
                        // O colisor do trânsito seguia a pose recebida separadamente.
                        // A partir da posse ele pertence ao carro dirigido, mesmo fora do recorte.
                        cars[i].FollowPresentation();
                        cars[i].RetirarDoFluxo(true);
                        collisionChanged = true;
                    }
                    continue;
                }
                if (remote[i] == null)
                    continue;
                bool voltou = cars[i].RetiradoDoFluxo;
                if (voltou) cars[i].RetirarDoFluxo(false);
                if (remote[i].oculto)
                {
                    freioReplica[i] = 0f;
                    cars[i].IluminarFreio(0f);
                    if (cars[i].Root.gameObject.activeSelf)
                    {
                        cars[i].FollowPresentation();
                        cars[i].Root.gameObject.SetActive(false);
                        collisionChanged = true;
                    }
                    continue;
                }
                cars[i].SetDamage(new Vector2(remote[i].frente, remote[i].tras));
                bool spawn = voltou || !cars[i].Root.gameObject.activeSelf;
                if (spawn)
                    cars[i].Root.gameObject.SetActive(true);
                if (receivedTraffic || spawn)
                    collisionChanged |= cars[i].SetAuthoritativePose(remote[i].position, remote[i].yaw) || spawn;
                cars[i].ApplyNetwork(remote[i].position, remote[i].yaw, remote[i].speed,
                    spawn || (cars[i].Root.position - remote[i].position).sqrMagnitude > 12f * 12f);
                cars[i].SetRunningLightsLevel(nivelDeLuzDaFrota);
                if (spawn || receivedTraffic)
                {
                    // Sem alterar protocolo: cada réplica usa dois quadros de
                    // velocidade e conserva a sinalização durante a espera.
                    float atual = remote[i].speed;
                    float anterior = lastTrafficFrame?[i]?.speed ?? atual;
                    freioReplica[i] = spawn || lastTrafficFrame?[i] == null ? 0f :
                        CostaFluxoViario.LuzDeFreio(anterior, atual, intervalo,
                            atual < .35f && (anterior >= .35f || freioReplica[i] > 0f));
                    cars[i].IluminarFreio(freioReplica[i]);
                }
            }
            if (receivedEvent && worldEvent != null)
            {
                collisionChanged |= SetIncident(worldEvent.site, worldEvent.kind);
                incident.remaining = incident.site >= 0 ? worldEvent.remaining : 0f;
                if (worldEvent.escolta.z is >= 290 and <= 450)
                {
                    GarantirComboio();
                    incident.escolta = worldEvent.escolta;
                    incident.interceptado = worldEvent.interceptado;
                    ExibirComboio(incident.escolta, incident.interceptado ? 0 : 10f, night, true);
                    collisionChanged = true;
                }
                else if (incident.escolta.z > 0)
                {
                    RecolherComboio();
                    collisionChanged = true;
                }
            }
            if (receivedTraffic) horaDoUltimoQuadroDeTrafego = agora;
            lastTrafficFrame = remote;
            lastEventFrame = worldEvent;
            UpdateSignals(hour);
            if (collisionChanged)
                Physics.SyncTransforms();
        }

        private int previousSignalMask = -1;
        private int nivelDeLuzDaFrota;
        private CostaFluxoViario.QuadroSemaforo quadroSemaforo;
        internal void UpdateSignals(float hour)
        {
            if (localPopulation) hour = HoraDosSinais;
            int total = localPopulation ? CruzamentosComSinal.Length : EventSites.Length;
            quadroSemaforo.Resolver(HarborDaylight.CycleSecondsFromHour(hour),total,localPopulation,out int mask);
            if (incident.site >= 0)
            {
                float pulse = .16f + Mathf.Pow(.5f + .5f * Mathf.Sin(Time.unscaledTime * 9f), 4) * 1.15f;
                hazard.SetColor(EmissionColorId, new Color(1,.41f,.08f) * pulse);
                beacons[incident.site, incident.kind].SetPropertyBlock(hazard);
            }
            if (mask == previousSignalMask)
                return;
            int alteracoes = previousSignalMask < 0 || ((previousSignalMask ^ mask) & CostaFluxoViario.ModoSolo) != 0 ?
                -1 : previousSignalMask ^ mask;
            previousSignalMask = mask;
            if (semaforoOrla.activeSelf != localPopulation) semaforoOrla.SetActive(localPopulation);
            for (int i = 0; i < total; i++)
            {
                for (int a = 0; a < 2; a++)
                {
                    int bit = 2 * (i * 2 + a);
                    if (((alteracoes >> bit) & 3) == 0) continue;
                    int atual = (mask >> bit) & 3;
                    for (int c = 0; c < 3; c++)
                    {
                        Color tint = c == 0 ? new Color(1,.12f,.06f) : c == 1 ? new Color(1,.57f,.07f) : new Color(.12f,1,.30f);
                        bool lit = c == atual;
                        light.SetColor(BaseColorId, tint * (lit ? .78f : .13f));
                        light.SetColor(EmissionColorId, lit ? tint * 1.65f : Color.black);
                        lamps[i,a,c].SetPropertyBlock(light);
                    }
                }
                int inicio = CostaFluxoViario.BitPedestre + 2 * i;
                if (((alteracoes >> inicio) & 3) == 0) continue;
                Color tinta = ((mask >> inicio) & 3) switch
                {
                    1 => new(.15f, .90f, .50f),
                    2 => new(1f, .43f, .04f),
                    _ => new(.85f, .16f, .09f)
                };
                light.SetColor(BaseColorId, tinta * .82f);
                light.SetColor(EmissionColorId, tinta * 1.05f);
                for (int a = 0; a < 2; a++)
                    sinalPedestre[i, a].SetPropertyBlock(light);
            }
        }

        internal void PresentCrew(Vector3 observer, Camera segunda = null)
        {
            ApresentarCondutores(observer, segunda);
            if (incident.site < 0)
                return;
            HarborCharacter worker = streetCrew[incident.site];
            Vector3 ponto = worker.Root.position;
            float distancia2 = (observer - ponto).sqrMagnitude;
            if (segunda != null && segunda.isActiveAndEnabled)
                distancia2 = Mathf.Min(distancia2, (segunda.transform.position - ponto).sqrMagnitude);
            bool nearby = distancia2 < 42 * 42;
            if (worker.Root.gameObject.activeSelf != nearby)
                worker.Root.gameObject.SetActive(nearby);
            if (!nearby)
                return;
            if (distancia2 <= CostaRitmoDaPose.PrimeiroPlano2)
                worker.Animate(HarborCharacter.Motion.Idle);
            else if (!worker.AnimateDistance(HarborCharacter.Motion.Idle, distancia2))
                return;
            float phase = Mathf.Repeat(Time.unscaledTime * .39f, 1);
            if (phase < .74f)
                worker.PlayGesture(incident.kind == 2 ? HarborCharacter.Gesture.PickUp : HarborCharacter.Gesture.Reach,
                    phase / .74f, EventSites[incident.site] + Vector3.up * .72f + Vector3.forward * 1.28f);
        }

        internal void Release()
        {
            if (Current == this) Current = null;
            citizens = null;
            EncerrarResgate();
            foreach (var corpo in condutores) corpo?.Release();
            socorrista?.Release();
            paciente?.Release();
            if (maca != null) UnityEngine.Object.Destroy(maca.gameObject);
            foreach (HarborCharacter worker in streetCrew)
                worker?.Release();
        }

        private bool SetIncident(int site, int kind)
        {
            if (site < 0 || site >= EventSites.Length || kind < 0 || kind >= 3)
            {
                site = -1;
                kind = 0;
            }
            if (site == incident.site && kind == incident.kind)
                return false;
            if (incident.site >= 0)
            {
                eventProps[incident.site, incident.kind].SetActive(false);
                streetCrew[incident.site].Root.gameObject.SetActive(false);
            }
            incident.site = site;
            incident.kind = kind;
            if (site >= 0)
                eventProps[site, kind].SetActive(true);
            return true;
        }

        internal bool NearbyEvent(Vector3 player, out int kind)
        {
            kind = incident.kind;
            return incident.site >= 0 && (EventSites[incident.site] - player).sqrMagnitude < 24 * 24;
        }

        private static float Yaw(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;

        private static int SignalAt(Vector3 corner, int total)
        {
            for (int i = 0; i < total; i++)
                if ((corner - CruzamentosComSinal[i]).sqrMagnitude < 13)
                    return i;
            return -1;
        }

        internal bool VerdeEmTempoDaOrla()
        {
            if (!localPopulation || !semaforoOrla.activeInHierarchy) return false;
            float fase = FaseAtual(CostaVidaDaOrla.IndiceSinal);
            return CostaAvisoDeFaixa.PodeAnunciar(CostaFluxoViario.Pedestre(fase),
                CostaFluxoViario.Pedestre(fase + CostaAvisoDeFaixa.MargemVerde));
        }

        private static float FasePedestre(int index, float hour) =>
            CostaFluxoViario.Fase(index, HarborDaylight.CycleSecondsFromHour(hour));

        internal static bool PodeIniciarTravessia(int index, float hour)
            => CostaFluxoViario.Pedestre(FasePedestre(index, hour)) == 1;

        internal static bool EntrandoNaTravessia(Vector3 from, Vector3 to, Vector3 cruzamento)
        {
            if (Mathf.Abs(from.y - cruzamento.y) > .45f)
                return false;
            Vector3 a = from - cruzamento, b = to - cruzamento;
            return CostaVidaDaOrla.EntrandoNaFaixa(a.x, b.x, a.z) ||
                CostaVidaDaOrla.EntrandoNaFaixa(a.z, b.z, a.x);
        }

    }
}
