using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaSideJobs
    {
        internal enum JobType { None, Taxi, Delivery }
        internal enum Notice { None, TaxiStarted, DeliveryStarted, Boarded, LeftTaxi, TimedOut, Paid, SaveFailed }

        [Serializable]
        internal sealed class View
        {
            public JobType job;
            public bool boarded, paymentPending, historia;
            public Vector3 passageiro, porta;
            public float transicao;
            public int lado;
            public bool andando;
            public Vector3 target;
            public float seconds = -1f;
            public int streak;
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
            new(-110f, 0f, 64f)
        };

        internal static readonly Vector3 TaxiStand = new(-24f, 0f, 44f);
        internal static readonly Vector3 DeliveryHub = new(-48f, 0f, 56f);

        private readonly GameObject beacon;
        private readonly HarborCharacter passageira;
        private readonly CostaVehicleMotion embarque = new();
        private CostaVehicle taxi;
        internal void Liberar() => passageira?.Release();
        private readonly View idle = new();
        private float totalTime;
        private int basePay;
        private int ultimoDestino = -1, penultimoDestino = -1;
        private readonly int[] candidatosDeRota = new int[CityStops.Length];
        private CostaLedger.PagamentoServico pagamento;
        private bool falhaAvisada;
        private string cachedHud = "";
        private JobType cachedHudJob;
        private bool cachedHudBoarded;
        private bool cachedHudPending;
        private bool cachedHudPortuguese;
        private int cachedHudStreak;

        internal View Current { get; private set; }
        internal bool Active => Current.job != JobType.None;
        internal Vector3? Destination => Active ? Current.target : null;
        internal float Timer => Current.paymentPending ? -1f : Current.seconds;

        internal string HudStatus
        {
            get
            {
                bool pt = CostaText.Portuguese;
                if (cachedHudJob == Current.job && cachedHudBoarded == Current.boarded &&
                    cachedHudPending == Current.paymentPending && cachedHudStreak == Current.streak &&
                    cachedHudPortuguese == pt)
                    return cachedHud;
                cachedHudJob = Current.job;
                cachedHudBoarded = Current.boarded;
                cachedHudPending = Current.paymentPending;
                cachedHudStreak = Current.streak;
                cachedHudPortuguese = pt;
                cachedHud = Current.paymentPending
                    ? L("Confirming payment…", "Confirmando pagamento…")
                    : Current.job switch
                    {
                        JobType.Taxi when Current.boarded =>
                            L($"Taxi · Drop off passenger (x{Current.streak + 1})", $"Táxi · Leve o passageiro (x{Current.streak + 1})"),
                        JobType.Taxi => L("Taxi · Pick up passenger", "Táxi · Busque o passageiro"),
                        JobType.Delivery =>
                            L($"Delivery · Drop package (x{Current.streak + 1})", $"Entrega · Entregue a encomenda (x{Current.streak + 1})"),
                        _ => ""
                    };
                return cachedHud;
            }
        }

        internal CostaSideJobs() => Current = idle;

        internal CostaSideJobs(HarborBlockout art, Transform parent, bool replica = false) : this()
        {
            passageira = art.Person("Passageira", parent, Vector3.zero, new Color(.95f, .78f, .22f));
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
            return JobType.None;
        }

        internal string Prompt(Vector3 point, bool taxiDriver, string useKey)
        {
            if (Active)
                return "";
            return AtStand(point) switch
            {
                JobType.Taxi when taxiDriver =>
                    L($"{useKey} Start taxi ride", $"{useKey} Iniciar corrida de táxi"),
                JobType.Taxi => L("Drive a car to start a taxi ride", "Dirija um carro para iniciar uma corrida"),
                JobType.Delivery => L($"{useKey} Start Fast Delivery", $"{useKey} Iniciar Entrega Rápida"),
                _ => ""
            };
        }

        internal Notice TryStart(Vector3 point, bool taxiDriver)
        {
            if (Active)
                return Notice.None;
            switch (AtStand(point))
            {
                case JobType.Taxi when taxiDriver:
                    Current = new View { job = JobType.Taxi, target = PickStop(point, 28f, 80f) };
                    Current.passageiro = Current.target;
                return Notice.TaxiStarted;
                case JobType.Delivery:
                    Current = new View { job = JobType.Delivery };
                    SetTimedStop(point);
                    return Notice.DeliveryStarted;
                default:
                    return Notice.None;
            }
        }

        private Vector3 destinoHistoria;

        internal static bool EmbarqueDaHistoria(string id, out Vector3 ponto)
        {
            ponto = id switch
            {
                "cl2_01" => new Vector3(20.8f, 0, 44),
                "cl2_03" => new Vector3(-27, 0, 153),
                "cl2_12" => new Vector3(-3, 0, 5.5f),
                _ => default
            };
            return ponto != default;
        }

        internal bool Escoltar(Vector3 partida, Vector3 destino, CostaVehicle carro,
            Vector3 posicao, float velocidade, float dt)
        {
            if (!Active)
            {
                destinoHistoria = destino;
                Current = new View { job = JobType.Taxi, historia = true, target = partida, passageiro = partida };
            }
            // O pagamento pertence à missão. Não abrir um serviço na carteira.
            return Update(dt, posicao, true, true, velocidade, null, null, carro).notice == Notice.Paid;
        }

        internal void Cancel()
        {
            Current = idle;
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
            if (passageira == null)
                return;
            beacon?.SetActive(Active);
            bool visivel = Current.job == JobType.Taxi && !Current.paymentPending;
            passageira.Root.gameObject.SetActive(visivel);
            if (Active && beacon != null)
            {
                beacon.transform.position = Current.target + Vector3.up * 1.4f;
                beacon.transform.Rotate(Vector3.up, 90f * Time.deltaTime);
            }
            if (!visivel || Current.transicao <= 0 || embarque.Vehicle != taxi ||
                embarque.Entering == Current.boarded) embarque.Clear();
            if (!visivel) return;
            if (Current.transicao > 0 && taxi != null)
            {
                if (!embarque.Active)
                    embarque.Begin(taxi, !Current.boarded, Current.lado, Current.porta, Current.porta,
                        taxi.Root.position, taxi.Root.eulerAngles.y, Current.transicao, 1);
                embarque.Sample(passageira, tempoRestante: Current.transicao);
            }
            else if (Current.boarded && taxi != null)
            {
                passageira.Root.SetPositionAndRotation(taxi.RaizOcupante(1), taxi.RotacaoCabine);
                passageira.Passageiro(taxi);
            }
            else
            {
                Vector3 rumo = Current.porta - Current.passageiro;
                rumo.y = 0;
                passageira.Root.position = Current.passageiro;
                if (Current.andando && rumo.sqrMagnitude > .001f)
                    passageira.Root.rotation = Quaternion.LookRotation(rumo);
                passageira.Animate(Current.andando ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
            }
        }

        private static bool Livre(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a;
            return d.sqrMagnitude < .0001f || !Physics.CapsuleCast(a + Vector3.up * .39f,
                a + Vector3.up * 1.42f, .28f, d.normalized, d.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool CaminhoAtePorta(Vector3 centro, out int lado, out Vector3 porta, out Vector3 passo)
        {
            var rumo = taxi.Root.rotation;
            Vector3 de = Current.passageiro;
            lado = Vector3.Dot(de - centro, rumo * Vector3.right) < 0 ? -1 : 1;
            porta = passo = de;
            for (int tentativa = 0; tentativa < 2; tentativa++, lado = -lado)
            {
                if (!taxi.TryExit(centro, rumo, lado, out porta)) continue;
                passo = porta;
                if (Livre(de, porta)) return true;
                float melhor = float.PositiveInfinity;
                for (int i = 0; i < 8; i++)
                {
                    var ponto = porta + rumo * Quaternion.Euler(0, 45f * i, 0) * Vector3.forward * 2.8f;
                    float custo = (de - ponto).sqrMagnitude;
                    if (custo >= melhor || !Physics.Raycast(ponto + Vector3.up, Vector3.down, out var piso,
                        1.45f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .65f)
                        continue;
                    ponto.y = piso.point.y + .03f;
                    if (!Livre(de, ponto) || !Livre(ponto, porta)) continue;
                    melhor = custo;
                    passo = ponto;
                }
                if (melhor < float.PositiveInfinity) return true;
            }
            return false;
        }

        internal (Notice notice, int pay) Update(float dt, Vector3 point, bool inCar, bool taxiDriver, float speed,
            CostaLedger ledger, CostaLedger.Account account, CostaVehicle veiculo = null)
        {
            taxi = veiculo;
            if (!Active)
                return default;
            if (pagamento != null)
                return ConferirPagamento(point);

            if (Current.job == JobType.Taxi)
            {
                if (!taxiDriver)
                {
                    Cancel();
                    return (Notice.LeftTaxi, 0);
                }

                if (!Current.boarded)
                {
                    Current.andando = false;
                    if (taxi == null || (point - Current.target).sqrMagnitude > 4.2f * 4.2f ||
                        speed >= .45f || !CaminhoAtePorta(point,
                            out int lado, out Vector3 porta, out Vector3 passo))
                    {
                        Current.transicao = 0;
                        return default;
                    }
                    if (lado != Current.lado || (porta - Current.porta).sqrMagnitude > .04f)
                        Current.transicao = 0;
                    Current.lado = lado;
                    Current.porta = porta;
                    if (Current.transicao <= 0)
                    {
                        Current.passageiro = Vector3.MoveTowards(Current.passageiro, passo, 1.8f * dt);
                        Current.andando = (Current.passageiro - porta).sqrMagnitude > .0025f;
                        if (!Current.andando) Current.transicao = CostaVehicleMotion.EnterTime;
                        return default;
                    }
                    Current.transicao = Mathf.Max(0, Current.transicao - dt);
                    if (Current.transicao > 0) return default;
                    Current.boarded = true;
                    if (Current.historia)
                    {
                        Current.target = destinoHistoria;
                        Current.seconds = -1;
                    }
                    else SetTimedStop(point);
                    return (Notice.Boarded, 0);
                }
            }

            if (Current.boarded)
            {
                if (taxi == null || speed >= .45f || (point - Current.target).sqrMagnitude > 4.5f * 4.5f)
                    Current.transicao = 0;
                else if (Current.transicao <= 0 && taxi.TryBestExit(1, out Current.lado, out Current.porta))
                {
                    Current.transicao = CostaVehicleMotion.ExitTime;
                    return default;
                }
                if (Current.transicao > 0)
                {
                    Current.transicao = Mathf.Max(0, Current.transicao - dt);
                    if (Current.transicao > 0) return default;
                    if (Current.historia)
                    {
                        Cancel();
                        return (Notice.Paid, 0);
                    }
                }
                else
                {
                    if (Current.historia) return default;
                    Current.seconds = Mathf.Max(0, Current.seconds - dt);
                    if (Current.seconds > 0) return default;
                    Cancel();
                    return (Notice.TimedOut, 0);
                }
            }
            Current.seconds = Mathf.Max(0f, Current.seconds - dt);
            if (Current.seconds <= 0f)
            {
                Cancel();
                return (Notice.TimedOut, 0);
            }

            if ((point - Current.target).sqrMagnitude > 4.5f * 4.5f || (inCar && speed >= 4.5f))
                return default;

            int speedBonus = Mathf.RoundToInt(Current.seconds / totalTime * 220f);
            int valor = basePay + speedBonus + Mathf.Min(Current.streak, 5) * 90;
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
            pagamento = null;
            falhaAvisada = false;
            Current.paymentPending = false;
            Current.streak++;
            if (Current.job == JobType.Taxi)
            {
                Current.boarded = false;
                Current.target = PickStop(point, 35f, 95f);
                Current.passageiro = Current.target;
                Current.seconds = -1f;
            }
            else
            {
                SetTimedStop(point);
            }
            return (Notice.Paid, pay);
        }

        private void SetTimedStop(Vector3 point)
        {
            bool taxi = Current.job == JobType.Taxi;
            Current.target = taxi ? PickStop(point, 85f, 260f) : PickStop(point, 70f, 220f);
            float distance = Vector3.Distance(point, Current.target);
            totalTime = taxi ? Mathf.Clamp(distance * 0.40f + 20f, 32f, 95f)
                : Mathf.Clamp(distance * 0.42f + 18f, 30f, 85f);
            basePay = taxi ? Mathf.RoundToInt(Mathf.Clamp(450f + distance * 2.4f, 450f, 980f))
                : Mathf.RoundToInt(Mathf.Clamp(350f + distance * 2.2f, 350f, 750f));
            Current.seconds = totalTime;
        }

        internal static string FormatNotice(Notice notice, int pay = 0, int streak = 0) => notice switch
        {
            Notice.TaxiStarted => L("Taxi ride started! Pick up the passenger.", "Corrida iniciada! Busque o passageiro."),
            Notice.DeliveryStarted => L("Fast Delivery! Reach the marker before time runs out.",
                "Entrega Rápida! Chegue ao ponto antes do tempo acabar."),
            Notice.Boarded => L("Passenger aboard! Drive to the destination.", "Passageiro embarcou! Siga para o destino."),
            Notice.LeftTaxi => L("Left the car — Taxi ride cancelled.", "Saiu do carro — corrida de táxi cancelada."),
            Notice.TimedOut => L("Time's up! Job failed.", "Tempo esgotado! Serviço cancelado."),
            Notice.Paid => L($"Completed! +${pay} (combo x{streak})", $"Concluído! +${pay} (combo x{streak})"),
            Notice.SaveFailed => L("Couldn't save payment. Retrying…", "Não foi possível salvar o pagamento. Tentando de novo…"),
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
            if (n > 0) melhor = candidatosDeRota[UnityEngine.Random.Range(0, n)];
            if (melhor < 0) melhor = (Mathf.Max(0, ultimoDestino) + 1) % CityStops.Length;
            penultimoDestino = ultimoDestino;
            ultimoDestino = melhor;
            return CityStops[melhor];
        }
    }
}
