using System;
using UnityEngine;
using Random = UnityEngine.Random;
using static CostaLivre.CostaText;
using EstadoPagamento = CostaLivre.CostaLedger.EstadoOperacao;
using EscritaPagamento = CostaLivre.CostaArquivoTransacional.Gravacao;

namespace CostaLivre
{
    // A simulação do passageiro usa a pose física. A apresentação pode interpolar
    // o modelo sem alterar a porta, o desvio ou o cronômetro vistos pela sala.
    internal interface ICostaAcessoAoCarro
    {
        bool Disponivel { get; }
        Vector3 Direita { get; }
        bool Saida(Vector3 centro, int lado, out Vector3 ponto);
        bool Livre(Vector3 de, Vector3 ate);
        bool Contorno(Vector3 porta, int indice, out Vector3 ponto);
    }

    internal sealed partial class CostaVehicle : ICostaAcessoAoCarro
    {
        bool ICostaAcessoAoCarro.Disponivel => !IsBike && !Wrecked && !FuelBurning;
        Vector3 ICostaAcessoAoCarro.Direita => RotacaoDeColisao * Vector3.right;
        bool ICostaAcessoAoCarro.Saida(Vector3 centro, int lado, out Vector3 ponto) =>
            TryExit(centro, RotacaoDeColisao, lado, out ponto);

        bool ICostaAcessoAoCarro.Livre(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            if (Physics.CheckCapsule(b + Vector3.up * .39f, b + Vector3.up * 1.42f, .28f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            return d.sqrMagnitude < .0001f || !Physics.CapsuleCast(a + Vector3.up * .39f,
                a + Vector3.up * 1.42f, .28f, d.normalized, d.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        bool ICostaAcessoAoCarro.Contorno(Vector3 porta, int indice, out Vector3 ponto)
        {
            ponto = porta + RotacaoDeColisao * Quaternion.Euler(0, 45f * indice, 0) * Vector3.forward * 2.8f;
            if (!Physics.Raycast(ponto + Vector3.up, Vector3.down, out var piso, 1.45f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .65f ||
                Mathf.Abs(piso.point.y - porta.y) > .30f) return false;
            ponto.y = piso.point.y + .03f;
            return true;
        }
    }

    internal sealed partial class CostaSideJobs
    {
        internal enum JobType { None, Taxi, Delivery, PrivateDriver }
        internal enum Notice { None, TaxiStarted, DeliveryStarted, Boarded, LeftTaxi, TimedOut, Paid, SaveFailed, PrivateStarted, PassengerCancelled, InterruptedConnection }

        [Serializable]
        internal sealed class View
        {
            public JobType job;
            public bool boarded, paymentPending, historia;
            public int resgatado;
            public Vector3 passageiro, porta, passo;
            public float transicao;
            public int lado;
            public bool andando;
            public Vector3 target;
            public float seconds = -1f;
            public int streak, conforto;
        }

        private static readonly Vector3[] CityStops =
        {
            new(-30f, 0f, 38f),
            new(-42f, 0f, 92f),
            new(18f, 0f, 108f),
            new(-79f, 0f, 76f),
            new(-30f, 0f, 152f),
            new(-30f, 0f, CostaCity.Districts[0].Center),
            new(-30f, 0f, CostaCity.Districts[1].Center),
            new(-30f, 0f, CostaCity.Districts[2].Center),
            new(24f, 0f, 22f),
            new(-123f, 0f, 64f)
        };

        internal static readonly Vector3 TaxiStand = new(-24f, 0f, 44f);
        // Lado de fora do Grand Hotel: o ponto anterior ficava atrás da fachada.
        internal static readonly Vector3 DeliveryHub = new(-48f, 0f, 51.5f);
        internal static readonly Vector3 PrivateStand = new(-24f, 0f, 65f);

        internal static bool IsPassengerJob(JobType job) => job is JobType.Taxi or JobType.PrivateDriver;
        internal bool PassageiroAtivo => IsPassengerJob(Current.job);
        internal bool LevandoEncomenda => Current.job == JobType.Delivery && !Current.paymentPending;
        internal static bool PodeIniciar(JobType job, bool motorista, bool emVeiculo, float velocidade = 0f) =>
            float.IsFinite(velocidade) && Mathf.Abs(velocidade) <= .65f &&
            (IsPassengerJob(job) ? motorista : job == JobType.Delivery && (!emVeiculo || motorista));


        private readonly GameObject beacon;
        private readonly HarborBlockout arteDosPassageiros;
        private readonly Transform paiDosPassageiros;
        private readonly HarborCharacter passageiraPadrao;
        private HarborCharacter passageira, liaDaEscolta, ruiDaEscolta;
        private bool servicoEmCena, passageiraEmCena;
        internal HarborCharacter PassageiroDaHistoria => APeNaHistoria ? passageira : null;
        internal bool APeNaHistoria => Current is { job: JobType.Taxi, historia: true, boarded: false,
            paymentPending: false, transicao: <= 0f };
        private readonly CostaVehicleMotion embarque = new();
        private CostaVehicle taxi;
        internal void Liberar()
        {
            passageiraPadrao?.Release();
            liaDaEscolta?.Release();
            ruiDaEscolta?.Release();
        }
        private readonly View idle = new();
        private float totalTime;
        private int basePay;
        private float confortoExato, velocidadeAnterior, esperaDeEntrega;
        private bool mediuVelocidade;
        private CostaConducao.AvaliacaoTaxi avaliacaoTaxi;
        private int notaTaxiConfirmada;
        private int ultimoDestino = -1, penultimoDestino = -1;
        private readonly int[] candidatosDeRota = new int[CityStops.Length];
        private CostaLedger.PagamentoServico pagamento;
        private bool falhaAvisada;
        private string cachedHud = "";
        private JobType cachedHudJob;
        private bool cachedHudBoarded;
        private bool cachedHudPortuguese;
        private int cachedHudStreak, cachedHudConforto;
        private string cachedPromptKey, cachedPromptSuffix, cachedPrompt;

        internal View Current { get; private set; }
        internal bool Active => Current.job != JobType.None;
        internal Vector3? Destination => Active ? Current.target : null;
        internal float Timer => Current.paymentPending ? -1f : Current.seconds;

        internal string HudStatus
        {
            get
            {
                // A réplica já recebe os movimentos da passageira. Não gere strings por
                // quadro nem adivinhe pelo movimento local se a porta está liberada.
                if (Current.paymentPending)
                    return AvisoPagamentoPendente(pagamento);
                if (PassageiroAtivo)
                {
                    if (Current.transicao > 0f)
                        return Current.job == JobType.Taxi
                            ? Current.boarded ? L("Taxi · Wait for drop-off", "Táxi · Aguarde o desembarque") :
                                L("Taxi · Wait for boarding", "Táxi · Aguarde o embarque")
                            : Current.boarded ? L("Private driver · Wait for drop-off", "Motorista particular · Aguarde o desembarque") :
                                L("Private driver · Wait for boarding", "Motorista particular · Aguarde o embarque");
                    if (Current.andando)
                        return Current.job == JobType.Taxi ? L("Taxi · Stay put for pickup", "Táxi · Aguarde o passageiro") :
                            L("Private driver · Stay put for pickup", "Motorista particular · Aguarde o passageiro");
                }
                bool pt = CostaText.Portuguese;
                if (cachedHudJob == Current.job && cachedHudBoarded == Current.boarded &&
                    cachedHudStreak == Current.streak && cachedHudConforto == Current.conforto && cachedHudPortuguese == pt)
                    return cachedHud;
                cachedHudJob = Current.job;
                cachedHudBoarded = Current.boarded;
                cachedHudStreak = Current.streak;
                cachedHudConforto = Current.conforto;
                cachedHudPortuguese = pt;
                cachedHud = Current.job switch
                {
                    JobType.Taxi when Current.boarded =>
                        L($"Taxi · Drop off passenger (x{Current.streak + 1})", $"Táxi · Leve o passageiro (x{Current.streak + 1})"),
                    JobType.Taxi => L("Taxi · Stop by the passenger", "Táxi · Pare junto ao passageiro"),
                    JobType.PrivateDriver when Current.boarded =>
                        L($"Private driver · Drive smoothly · {Current.conforto}%", $"Motorista particular · Dirija com suavidade · {Current.conforto}%"),
                    JobType.PrivateDriver => L("Private driver · Pick up your client", "Motorista particular · Busque o cliente"),
                    JobType.Delivery =>
                        L($"Delivery · Stop for handoff (x{Current.streak + 1})", $"Entrega · Pare para entregar (x{Current.streak + 1})"),
                    _ => ""
                };
                return cachedHud;
            }
        }

        internal CostaSideJobs() => Current = idle;

        internal CostaSideJobs(HarborBlockout art, Transform parent, bool replica = false) : this()
        {
            arteDosPassageiros = art;
            paiDosPassageiros = parent;
            passageira = passageiraPadrao = art.Person("Passageira", parent, Vector3.zero, new Color(.95f, .78f, .22f));
            art.VestirCena(passageira, "Passeio", HarborBlockout.Amber);
            passageira.Root.gameObject.SetActive(false);
            if (replica) return;
            beacon = art.Part(parent, PrimitiveType.Cylinder, "SideJobBeacon", Vector3.zero,
                new Vector3(0.75f, 1.4f, 0.75f), new Color(0.20f, 0.88f, 0.56f));
            Collider col = beacon.GetComponent<Collider>();
            if (col != null)
                UnityEngine.Object.Destroy(col);
            beacon.SetActive(false);
        }


        internal static JobType AtStand(Vector3 point)
        {
            if ((point - TaxiStand).sqrMagnitude < 4.5f * 4.5f)
                return JobType.Taxi;
            if ((point - DeliveryHub).sqrMagnitude < 4.5f * 4.5f)
                return JobType.Delivery;
            if ((point - PrivateStand).sqrMagnitude < 4.5f * 4.5f)
                return JobType.PrivateDriver;
            return JobType.None;
        }

        internal string Prompt(Vector3 point, bool taxiDriver, string useKey, bool emVeiculo = false,
            bool motoristaDaEntrega = true, float velocidade = 0f)
        {
            if (Active || !float.IsFinite(velocidade) || Mathf.Abs(velocidade) > .65f)
                return "";
            return AtStand(point) switch
            {
                JobType.Taxi when taxiDriver =>
                    DicaComTecla(useKey, L(" Start taxi ride", " Iniciar corrida de táxi")),
                JobType.Taxi when emVeiculo => "",
                JobType.Taxi => L("Drive a car to start a taxi ride", "Dirija um carro para iniciar uma corrida"),
                JobType.PrivateDriver when taxiDriver =>
                    DicaComTecla(useKey, L(" Start private shift", " Iniciar serviço particular")),
                JobType.PrivateDriver when emVeiculo => "",
                JobType.PrivateDriver => L("Bring a car for private driving", "Traga um carro para o serviço particular"),
                JobType.Delivery when !emVeiculo || motoristaDaEntrega =>
                    DicaComTecla(useKey, L(" Start Fast Delivery", " Iniciar Entrega Rápida")),
                _ => ""
            };
        }

        private string DicaComTecla(string tecla, string sufixo)
        {
            // O sufixo já distingue o idioma e o serviço. A tecla pode mudar com o dispositivo.
            if (cachedPromptSuffix != sufixo || cachedPromptKey != tecla)
            {
                cachedPromptKey = tecla;
                cachedPromptSuffix = sufixo;
                cachedPrompt = tecla + sufixo;
            }
            return cachedPrompt;
        }

        internal Notice TryStart(Vector3 point, bool taxiDriver, bool inCar = false, float speed = 0f,
            bool motoristaDaEntrega = true, bool entregaLocal = false)
        {
            var tipo = AtStand(point);
            if (Active || !PodeIniciar(tipo, tipo == JobType.Delivery ? motoristaDaEntrega : taxiDriver, inCar, speed))
                return Notice.None;
            esperaDeEntrega = 0f;
            if (IsPassengerJob(tipo))
            {
                Current = new View { job = tipo };
                PrepararEmbarque(point, primeiro: true);
                return tipo == JobType.Taxi ? Notice.TaxiStarted : Notice.PrivateStarted;
            }
            Current = new View { job = tipo };
            SetTimedStop(point, entregaLocal && !inCar);
            return Notice.DeliveryStarted;
        }

        internal bool PodeDevolverEncomenda(Vector3 p)
        {
            Vector3 d = p - DeliveryHub;
            return CostaEntregaLocal.PodeDevolver(LevandoEncomenda, Current.paymentPending,
                pagamento != null, d.x,d.y,d.z);
        }

        internal bool DevolverEncomenda(Vector3 p)
        {
            if (!PodeDevolverEncomenda(p)) return false;
            Cancel();
            return true;
        }

        private void PrepararEmbarque(Vector3 point, bool primeiro = false)
        {
            bool particular = Current.job == JobType.PrivateDriver;
            Current.boarded = false;
            InterromperPasso();
            Current.target = particular ? PickStop(point, 58f, 185f)
                : primeiro ? PickStop(point, 28f, 80f) : PickStop(point, 35f, 95f);
            Current.passageiro = Current.target;
            Current.seconds = particular ? 64f : 50f;
            confortoExato = particular ? 100f : 0f;
            Current.conforto = (int)confortoExato;
            mediuVelocidade = false;
            avaliacaoTaxi = default;
        }

        private Vector3 destinoHistoria;
        private Vector3 referenciaVeiculo;
        private bool aproximando;
        internal bool TempoEsgotado { get; private set; }
        internal CostaEffects Efeitos { get; set; }

        private ICostaAcessoAoCarro acesso;

        private void InterromperPasso()
        {
            Current.transicao = 0;
            Current.andando = false;
            Current.passo = Current.passageiro;
            aproximando = false;
        }

        internal bool Escoltar(Vector3 partida, Vector3 destino, ICostaAcessoAoCarro carro,
            Vector3 posicao, float velocidade, float dt, int resgatado = 0)
        {
            TempoEsgotado = false;
            if (Active && (carro != acesso || destino != destinoHistoria || Current.resgatado != resgatado)) Cancel();
            if (!Active)
            {
                destinoHistoria = destino;
                Current = new View { job = JobType.Taxi, historia = true, target = partida, passageiro = partida, resgatado = resgatado };
            }
            // O pagamento pertence à missão. Não abrir um serviço na carteira.
            var resultado = Update(dt, posicao, true, true, velocidade, null, null, carro);
            TempoEsgotado = resultado.notice == Notice.TimedOut;
            return resultado.notice == Notice.Paid;
        }

        internal void Cancel()
        {
            Current = idle;
            aproximando = false;
            taxi = null;
            acesso = null;
            TempoEsgotado = false;
            avaliacaoTaxi = default;
            notaTaxiConfirmada = 0;
            // Desvincula apenas a apresentação. O ledger mantém o crédito já conquistado.
            pagamento = null;
            falhaAvisada = false;
            Present();
        }

        internal void Present(View remote, CostaVehicle veiculo)
        {
            taxi = veiculo;
            Current = remote ?? idle;
            Present();
        }

        internal void Present()
        {
            // A simulação do anfitrião não precisa tocar no relógio ou na cena.
            if (passageira != null) ApresentarNaCena();
        }

        private void ApresentarNaCena()
        {
            // Só este apresentador ativa as duas raízes. Guarde os estados
            // já aplicados, não a referência à View mutável da réplica.
            bool ativo = Active;
            if (!ativo && !servicoEmCena && !embarque.Active) return;
            if (ativo != servicoEmCena)
            {
                beacon?.SetActive(ativo);
                servicoEmCena = ativo;
            }
            bool visivel = PassageiroAtivo && !Current.paymentPending;
            if (visivel)
            {
                // Só cria um ator nomeado quando um resgate realmente acontece.
                var visual = Current.historia ? Current.resgatado switch
                {
                    1 => liaDaEscolta ??= arteDosPassageiros.CriarPassageiroDoResgate(1, paiDosPassageiros, Current.passageiro),
                    2 => ruiDaEscolta ??= arteDosPassageiros.CriarPassageiroDoResgate(2, paiDosPassageiros, Current.passageiro),
                    _ => passageiraPadrao
                } : passageiraPadrao;
                if (visual != passageira)
                {
                    embarque.Clear();
                    passageira.Root.gameObject.SetActive(false);
                    passageira = visual;
                    passageiraEmCena = false;
                }
            }
            if (visivel != passageiraEmCena)
            {
                passageira.Root.gameObject.SetActive(visivel);
                passageiraEmCena = visivel;
            }
            if (ativo && beacon != null)
            {
                Transform marcador = beacon.transform;
                Vector3 alvo = Current.target + Vector3.up * 1.4f;
                if (!marcador.position.Equals(alvo)) marcador.position = alvo;
                marcador.Rotate(Vector3.up, 90f * Time.deltaTime);
            }
            // O último quadro da porta pode cair entre dois snapshots.
            if (embarque.Active)
            {
                if (Current.transicao <= 0 &&
                    (visivel && embarque.Entering == Current.boarded || !visivel && !embarque.Entering))
                    embarque.Sample(passageira, Efeitos, false, 0f);
                if (!visivel || Current.transicao <= 0 || embarque.Vehicle != taxi ||
                    embarque.Entering == Current.boarded) embarque.Clear();
            }
            if (!visivel) return;
            if (Current.transicao > 0 && taxi != null)
            {
                if (!embarque.Active)
                    embarque.Begin(taxi, !Current.boarded, Current.lado, Current.porta, Current.porta,
                        taxi.Root.position, taxi.Root.eulerAngles.y, Current.transicao, 1);
                embarque.Sample(passageira, Efeitos, false, Current.transicao);
            }
            else if (Current.boarded && taxi != null)
            {
                passageira.Root.SetPositionAndRotation(taxi.RaizOcupante(1), taxi.RotacaoCabine);
                passageira.Passageiro(taxi);
            }
            else
            {
                if (Current.andando || !passageira.Root.position.Equals(Current.passageiro))
                    passageira.Root.position = Current.passageiro;
                if (Current.andando)
                {
                    Vector3 rumo = Current.passo - Current.passageiro;
                    rumo.y = 0;
                    if (rumo.sqrMagnitude > .001f) passageira.Root.rotation = Quaternion.LookRotation(rumo);
                }
                passageira.Animate(Current.andando ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
            }
        }

        private bool CaminhoAtePorta(Vector3 centro, out int lado, out Vector3 porta, out Vector3 passo)
        {
            Vector3 de = Current.passageiro;
            lado = Vector3.Dot(de - centro, acesso.Direita) < 0 ? -1 : 1;
            porta = passo = de;
            for (int tentativa = 0; tentativa < 2; tentativa++, lado = -lado)
            {
                if (!acesso.Saida(centro, lado, out porta)) continue;
                passo = porta;
                if (acesso.Livre(de, porta)) return true;
                // Reutilize o desvio apenas enquanto todo o caminho continuar livre.
                if (Current.andando && lado == Current.lado && (de - Current.passo).sqrMagnitude > .0025f &&
                    acesso.Livre(de, Current.passo) && acesso.Livre(Current.passo, porta))
                {
                    passo = Current.passo;
                    return true;
                }
                float melhor = float.PositiveInfinity;
                for (int i = 0; i < 8; i++)
                {
                    if (!acesso.Contorno(porta, i, out var ponto)) continue;
                    float custo = Vector3.Distance(de, ponto) + Vector3.Distance(ponto, porta);
                    if (custo >= melhor || !acesso.Livre(de, ponto) || !acesso.Livre(ponto, porta)) continue;
                    melhor = custo;
                    passo = ponto;
                }
                if (melhor < float.PositiveInfinity) return true;
            }
            return false;
        }

        internal (Notice notice, int pay) Update(float dt, Vector3 point, bool inCar, bool taxiDriver, float speed,
            CostaLedger ledger, CostaLedger.Account account, ICostaAcessoAoCarro veiculo = null,
            bool podeEntregar = true, bool avaliarTaxi = false)
        {
            if (!Active || !float.IsFinite(dt) || dt <= 0f)
                return default;
            float distancia2 = (point - Current.target).sqrMagnitude;
            if (PassageiroAtivo && !Current.paymentPending &&
                (!float.IsFinite(distancia2) || !taxiDriver || !inCar || veiculo == null || !veiculo.Disponivel ||
                !float.IsFinite(speed) || acesso != null && acesso != veiculo))
            {
                Cancel();
                return (Notice.LeftTaxi, 0);
            }
            acesso = veiculo;
            taxi = veiculo as CostaVehicle;
            speed = Mathf.Abs(speed);
            if (pagamento != null)
                return ConferirPagamento(float.IsFinite(distancia2) ? point : Current.target);

            if (PassageiroAtivo && !Current.boarded)
            {
                if (!Current.historia)
                {
                    Current.seconds = Mathf.Max(0f, Current.seconds - dt);
                    if (Current.seconds <= 0f)
                    {
                        Cancel();
                        return (Notice.TimedOut, 0);
                    }
                }
                bool afastou = aproximando && (point - referenciaVeiculo).sqrMagnitude > .4f * .4f;
                if (afastou || distancia2 > 4.2f * 4.2f || speed >= .45f ||
                    !CaminhoAtePorta(point, out int lado, out Vector3 porta, out Vector3 passo))
                {
                    InterromperPasso();
                    return default;
                }
                if (!aproximando) referenciaVeiculo = point;
                aproximando = true;
                if (lado != Current.lado || (porta - Current.porta).sqrMagnitude > .04f ||
                    (Current.passageiro - porta).sqrMagnitude > .06f * .06f)
                    Current.transicao = 0;
                Current.lado = lado;
                Current.porta = porta;
                Current.passo = passo;
                if (Current.transicao <= 0)
                {
                    Current.passageiro = Vector3.MoveTowards(Current.passageiro, passo, 1.8f * Mathf.Min(dt,.15f));
                    Current.andando = (Current.passageiro - porta).sqrMagnitude > .0025f;
                    if (!Current.andando) Current.transicao = CostaVehicleMotion.EnterTime;
                    return default;
                }
                Current.transicao = Mathf.Max(0, Current.transicao - dt);
                if (Current.transicao > 0) return default;
                Current.boarded = true;
                aproximando = false;
                if (Current.historia)
                {
                    Current.target = destinoHistoria;
                    Current.seconds = CostaConducao.PrazoDeEscolta(Vector3.Distance(point, destinoHistoria));
                }
                else SetTimedStop(point);
                return (Notice.Boarded, 0);
            }

            bool parado = speed < .45f && distancia2 <= 4.5f * 4.5f;
            if (avaliarTaxi && Current.job == JobType.Taxi && !Current.historia && Current.boarded)
                avaliacaoTaxi.Observar(speed, dt);
            if (Current.job == JobType.PrivateDriver && !AjustarConforto(dt, speed))
            {
                Cancel();
                return (Notice.PassengerCancelled, 0);
            }
            if (Current.boarded && Current.transicao > 0)
            {
                // Chegar no prazo basta: o jogador não controla a duração da animação.
                // Se mover o carro ou bloquear a porta, a manobra interrompida volta
                // a contar. Abrir e fechar a porta não pode congelar o cronômetro.
                if (parado && (point - referenciaVeiculo).sqrMagnitude <= .04f &&
                    acesso.Saida(point, Current.lado, out var saida) && (saida - Current.porta).sqrMagnitude <= .04f)
                {
                    Current.transicao = Mathf.Max(0, Current.transicao - dt);
                    if (Current.transicao > 0) return default;
                    if (Current.historia)
                    {
                        Cancel();
                        return (Notice.Paid, 0);
                    }
                    return PagarServico(ledger, account, point);
                }
                dt += CostaVehicleMotion.ExitTime - Current.transicao;
                InterromperPasso();
                parado = false;
            }

            // O quadro de chegada também consome prazo, antes de abrir qualquer porta.
            Current.seconds = Mathf.Max(0f, Current.seconds - dt);
            if (Current.seconds <= 0f)
            {
                Cancel();
                return (Notice.TimedOut, 0);
            }
            if (Current.boarded)
            {
                if (parado && (acesso.Saida(point, 1, out Current.porta) ||
                    acesso.Saida(point, -1, out Current.porta)))
                {
                    Current.lado = Vector3.Dot(Current.porta - point, acesso.Direita) < 0 ? -1 : 1;
                    referenciaVeiculo = point;
                    Current.transicao = CostaVehicleMotion.ExitTime;
                }
                return default;
            }

            // A encomenda só sai da mochila após uma parada real de entrega;
            // tocar o marcador em movimento ou como passageiro não conclui.
            if (podeEntregar && distancia2 <= 4.5f * 4.5f && (!inCar || speed < .45f))
            {
                esperaDeEntrega += Mathf.Min(dt, .2f);
                if (esperaDeEntrega >= .55f)
                    return PagarServico(ledger, account, point);
            }
            else esperaDeEntrega = 0f;
            return default;
        }

        private bool AjustarConforto(float dt, float speed)
        {
            // Ler velocidade da física validada, não de comandos enviados pelo
            // cliente. O tempo corrido continua inteiro; só a amostra do
            // conforto é limitada contra travadas grandes de um quadro.
            float passo = Mathf.Min(dt, .20f);
            float aceleracao = mediuVelocidade ?
                Mathf.Abs(speed - velocidadeAnterior) / Mathf.Max(.08f, passo) : 0f;
            mediuVelocidade = true;
            velocidadeAnterior = speed;
            confortoExato = Mathf.Max(0f, confortoExato
                - Mathf.Max(0f, speed - 20f) * .57f * passo
                - Mathf.Min(10f, Mathf.Max(0f, aceleracao - 7.5f)) * .95f * passo);
            Current.conforto = Mathf.Clamp(Mathf.CeilToInt(confortoExato * .2f) * 5, 0, 100);
            return confortoExato > 0f;
        }

        private (Notice notice, int pay) PagarServico(CostaLedger ledger, CostaLedger.Account account, Vector3 point)
        {
            int bonus = Current.job == JobType.PrivateDriver
                ? Mathf.RoundToInt(confortoExato * 3.8f)
                : Mathf.RoundToInt(Current.seconds / totalTime * 220f);
            int valor = basePay + bonus + Mathf.Min(Current.streak, 5) * 90;
            pagamento = ledger.RegistrarServico(account, valor, Time.unscaledTime);
            if (pagamento == null)
                return (Notice.SaveFailed, 0);
            return ConferirPagamento(point);
        }

        private (Notice notice, int pay) ConferirPagamento(Vector3 point)
        {
            if (!pagamento.Pago)
            {
                Current.paymentPending = true;
                if (!pagamento.Falhou || falhaAvisada)
                    return default;
                falhaAvisada = true;
                return (Notice.SaveFailed, 0);
            }

            int pay = pagamento.Valor;
            notaTaxiConfirmada = Current.job == JobType.Taxi && !Current.historia ? avaliacaoTaxi.Nota : 0;
            pagamento = null;
            falhaAvisada = false;
            Current.paymentPending = false;
            Current.streak++;
            if (PassageiroAtivo)
                PrepararEmbarque(point);
            else
                SetTimedStop(point);
            return (Notice.Paid, pay);
        }

        private void SetTimedStop(Vector3 point, bool entregaLocal = false)
        {
            bool particular = Current.job == JobType.PrivateDriver;
            bool taxi = Current.job == JobType.Taxi;
            Current.target = particular ? PickStop(point, 130f, 380f)
                : taxi ? PickStop(point, 85f, 260f) : entregaLocal
                    ? PickStop(point, CostaEntregaLocal.IdaMinima, CostaEntregaLocal.IdaMaxima)
                    : PickStop(point, 70f, 220f);
            float distance = Vector3.Distance(point, Current.target);
            totalTime = particular ? Mathf.Clamp(distance * .47f + 29f, 57f, 160f)
                : taxi ? Mathf.Clamp(distance * .40f + 20f, 32f, 95f)
                    : Mathf.Clamp(distance * .42f + 18f, 30f, 85f);
            basePay = particular ? Mathf.RoundToInt(Mathf.Clamp(620f + distance * 2.7f, 620f, 1320f))
                : taxi ? Mathf.RoundToInt(Mathf.Clamp(450f + distance * 2.4f, 450f, 980f))
                    : Mathf.RoundToInt(Mathf.Clamp(350f + distance * 2.2f, 350f, 750f));
            esperaDeEntrega = 0f;
            Current.seconds = totalTime;
        }

        // Só a simulação local conhece o recibo. Não extrair motivo de réplicas,
        // nem dizer que nada foi pago se uma tentativa pode ter sido publicada.
        internal static string AvisoPagamentoPendente(CostaLedger.PagamentoServico recibo, bool gravacaoEmCurso = false)
        {
            if (recibo is { Pago: false })
            {
                var ultima = recibo.UltimaTentativa;
                if (recibo.JaHouvePublicacaoIncerta || ultima.Escrita == EscritaPagamento.PublicacaoIndeterminada)
                    return L("Save uncertain · Pending", "Gravação incerta · Pendente");
                if (ultima.Escrita == EscritaPagamento.ConflitoDeBase)
                    return L("Save changed · Pending", "Save alterado · Pendente");
                if (ultima.Estado == EstadoPagamento.LivroIndisponivel ||
                    ultima.Escrita is EscritaPagamento.LeituraAnteriorInsegura or EscritaPagamento.BaseInacessivel)
                    return L("Save inaccessible · Pending", "Save inacessível · Pendente");
                if (ultima.Estado == EstadoPagamento.LimiteEconomico)
                    return L("Wallet limit · Pending", "Limite da carteira · Pendente");
                if (ultima.Estado is EstadoPagamento.RegraInvalida or EstadoPagamento.SerializacaoFalhou ||
                    ultima.Escrita is EscritaPagamento.DadosInvalidos or EscritaPagamento.LimiteDeRevisao or EscritaPagamento.FalhaAntesDaPublicacao)
                    return L("Save unconfirmed · Pending", "Gravação não confirmada · Pendente");
                gravacaoEmCurso |= ultima.Estado == EstadoPagamento.BancoOcupado;
            }
            return gravacaoEmCurso
                ? L("Another save in progress", "Aguardando outra gravação")
                : L("Confirming payment…", "Confirmando pagamento…");
        }

        internal string AvisoNoSolo(Notice notice, int pay)
        {
            if (notice == Notice.SaveFailed && pagamento != null)
                return AvisoPagamentoPendente(pagamento);
            string aviso = FormatNotice(notice, pay, Current.streak);
            if (notice == Notice.Paid && notaTaxiConfirmada > 0)
                aviso += L($" · Comfort {notaTaxiConfirmada}/5", $" · Conforto {notaTaxiConfirmada}/5");
            return aviso;
        }

        internal static string FormatNotice(Notice notice, int pay = 0, int streak = 0) => notice switch
        {
            Notice.TaxiStarted => L("Taxi ride started! Pick up the passenger.", "Corrida iniciada! Busque o passageiro."),
            Notice.DeliveryStarted => L("Package collected! Stop at the marker before time runs out.",
                "Encomenda coletada! Pare no ponto antes do tempo acabar."),
            Notice.PrivateStarted => L("Private shift started! Pick up the client and drive smoothly.",
                "Serviço particular iniciado! Busque o cliente e dirija com suavidade."),
            Notice.InterruptedConnection => L("Transport job cancelled: connection lost.",
                "Serviço de transporte cancelado: conexão perdida."),
            Notice.PassengerCancelled => L("The client ended the ride: not comfortable enough.",
                "O cliente encerrou a corrida: condução desconfortável."),
            Notice.Boarded => L("Passenger aboard! Drive to the destination.", "Passageiro embarcou! Siga para o destino."),
            Notice.LeftTaxi => L("Left the car. Ride cancelled.", "Saiu do carro. Corrida cancelada."),
            Notice.TimedOut => L("Time's up! Job failed.", "Tempo esgotado! Serviço cancelado."),
            Notice.Paid => L($"Completed! +${pay} (combo x{streak})", $"Concluído! +${pay} (combo x{streak})"),
            Notice.SaveFailed => L("Payment not confirmed.", "Pagamento não confirmado."),
            _ => ""
        };

        private Vector3 PickStop(Vector3 origin, float minDist, float maxDist)
        {
            // Rotas vêm dos pontos autorados; evita os últimos dois sem excluir
            // o único destino possível da faixa. A seleção roda só entre etapas.
            int n = 0, melhor = -1;
            float custo = float.PositiveInfinity;
            for (int i = 0; i < CityStops.Length; i++)
            {
                float distancia = Vector3.Distance(origin, CityStops[i]);
                if (distancia >= minDist && distancia <= maxDist && i != ultimoDestino && i != penultimoDestino)
                    candidatosDeRota[n++] = i;
                if (distancia <= 12f) continue;
                float erro = Mathf.Max(0f, Mathf.Max(minDist - distancia, distancia - maxDist));
                if (i == ultimoDestino) erro += .2f;
                if (i == penultimoDestino) erro += .1f;
                if (erro < custo) { custo = erro; melhor = i; }
            }
            if (n > 0) melhor = candidatosDeRota[Random.Range(0, n)];
            if (melhor < 0) melhor = (Mathf.Max(0, ultimoDestino) + 1) % CityStops.Length;
            penultimoDestino = ultimoDestino;
            ultimoDestino = melhor;
            return CityStops[melhor];
        }
    }
}
