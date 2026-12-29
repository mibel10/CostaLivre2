using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;
using Cue = CostaLivre.CostaEffects.Cue;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaParkour.Move parkourMove;
        private CostaParkour.Ledge parkourLedge;
        private Vector3 parkourStart, parkourDirection, parkourWallNormal;
        private float parkourProgress, nextParkour, wallKickUntil;
        private Vector3 parkourCameraLead;
        private bool parkourAssisted;
        private float proximaSondaAutomatica;
        private bool penduradoNaBorda, soltouSaltoNaBorda;
        private Vector3 apoioDoCofre, maosDoCofre;
        private bool cruzandoCofre;
        private float ateSoltarBorda;
        private float impulsoDaTravessia, duracaoDaSubida, bloqueioNaParede;
        private bool aguardarSoltarParede;
        private int soloParkourCity = -1, soloParkourGate;
        private float soloParkourStarted;
        private bool treinoDeTelhados;
        private CostaLedger.Account contaDoTreinoDeTelhados;
        private int slotDoTreinoDeTelhados;
        private bool TreinandoTelhados => treinoDeTelhados && soloParkourCity >= 0;
        private bool ContextoTreinoDeTelhados => Lazer22Livre && !UsandoPlanoSolo && !AberturaAtiva &&
            !photoActive && !pursuit && wantedLevel == 0 && !trocandoSlot && !worldLoadFailed;

        private bool EscolheuTreinoDeTelhados(int cidade) => CostaTreinoDeTelhados.Escolher(ContextoTreinoDeTelhados,
            crouching || crouchToggled, (uint)cidade < CostaParkourCourses.All.Length && !CostaParkourCourses.All[cidade].NaOrla);

        private bool PodeEncerrarTreinoDeTelhados() => TreinandoTelhados &&
            (uint)soloParkourCity < CostaParkourCourses.All.Length && ContextoTreinoDeTelhados && grounded &&
            !Sliding && rollClock <= 0f && (CostaParkourCourses.All[soloParkourCity].Start - player.transform.position).sqrMagnitude <=
            CostaParkourCourses.StartRadius * CostaParkourCourses.StartRadius;

        private bool EncerrarTreinoDeTelhadosNaLargada()
        {
            if (!PodeEncerrarTreinoDeTelhados()) return false;
            treinoDeTelhados = false;
            soloParkourCity = -1;
            ShowWorldNotice(L("Rooftop practice ended.","Treino dos telhados encerrado."));
            return true;
        }
        private int pendingParkourRewards;
        private bool carregouPremiosParkour;
        private float proximaTentativaPremioParkour;
        private static string ChavePremiosParkour => CostaSlots.ChaveProgresso("CostaParkourPremiosPendentes-v1");
        private string chaveRecordeParkour;
        private float[] recordeParkour, parciaisParkour;

        private bool ParkourActive => parkourMove is CostaParkour.Move.Mantle or CostaParkour.Move.WallRun or CostaParkour.Move.WallClimb
            || CostaParkour.Impulso(parkourMove);
        private Vector3 alvoDoGancho, encaixeDoGancho;
        private int veiculoDoGancho = -1;
        private float esquivaAte, recargaDoImpulsoAte;
        private TrailRenderer rastroDoDash;
        private bool EsquivaProtegida => !session.Online && Time.unscaledTime < esquivaAte &&
            parkourMove == CostaParkour.Move.Dash;
        private LineRenderer caboDoGancho;
        private float fimLentidaoDoMergulho;

        private int NearbyParkourStart()
        {
            if (!session.Online && (!IsSinglePlayer || soloParkourCity >= 0))
                return -1;
            if (session.Online && (!session.CanJoinRooftopRace ||
                session.RooftopRace?.phase is CostaSession.ParkourRacePhase.Running or CostaSession.ParkourRacePhase.Results))
                return -1;
            if (car != null)
            {
                if (!session.Online || session.Local.seatIndex != 0 || vehicleMotion.Active || car.IsBike || car.Speed > 1f)
                    return -1;
                foreach (var prova in CostaParkourCourses.All)
                    if (prova.Mista && prova.AtStartingLine(car.Root.position))
                        return prova.City;
                return -1;
            }
            if (!grounded || ParkourActive || rollClock > 0 || Sliding)
                return -1;
            return CostaParkourCourses.NearbyStart(player.transform.position, session.Online);
        }

        private void EnterParkourRoute(int city)
        {
            if (session.Online)
                session.Request("parkour_join", city);
            else
                StartSoloParkour(city,EscolheuTreinoDeTelhados(city));
        }

        private void StartSoloParkour(int city,bool treino)
        {
            if (!IsSinglePlayer || city < 0 || city >= CostaParkourCourses.All.Length)
                return;
            soloParkourCity = city;
            soloParkourGate = 0;
            soloParkourStarted = Time.time;
            var prova = CostaParkourCourses.All[city];
            treinoDeTelhados = treino;
            if (treino)
            {
                parciaisParkour = recordeParkour = null;
                chaveRecordeParkour = null;
                contaDoTreinoDeTelhados = jobs.Account;
                slotDoTreinoDeTelhados = CostaSlots.Atual;
                ShowWorldNotice(L("Untimed practice · Stand up to jump.", "Treino sem cronômetro · Levante para pular."));
                return;
            }
            parciaisParkour = new float[prova.Count];
            chaveRecordeParkour = ChaveRecordeParkour(prova);
            recordeParkour = LerRecordeParkour(chaveRecordeParkour, prova.Count);
            var recorde = recordeParkour;
            if (recorde == null)
                ShowWorldNotice(prova.Name);
            else
                ShowWorldNotice(L($"{prova.Name} · Personal best: {recorde[^1]:0.00}s",
                    $"{prova.Name} · Recorde pessoal: {recorde[^1]:0.00} s"));
        }

        private void UpdateSoloParkour()
        {
            if (session.Online)
            {
                soloParkourCity = -1;
                parciaisParkour = recordeParkour = null;
                return;
            }
            if (!carregouPremiosParkour)
            {
                carregouPremiosParkour = true;
                int mascara = (1 << CostaParkourCourses.All.Length) - 1;
                pendingParkourRewards = CostaPreferencias.GetInt(ChavePremiosParkour) & mascara;
            }
            if (pendingParkourRewards != 0 && Time.unscaledTime >= proximaTentativaPremioParkour)
            {
                proximaTentativaPremioParkour = Time.unscaledTime + 3f;
                for (int city = 0; city < CostaParkourCourses.All.Length; city++)
                    if ((pendingParkourRewards & (1 << city)) != 0)
                    {
                        if (jobs.Ledger.GrantFashion(jobs.Account, CostaFashion.Source.Parkour, city))
                        {
                            pendingParkourRewards &= ~(1 << city);
                            CostaPreferencias.SetInt(ChavePremiosParkour, pendingParkourRewards);
                            CostaPreferencias.Save();
                        }
                        break; // Uma única tentativa de disco por rodada de retry.
                    }
            }
            if (soloParkourCity < 0)
                return;

            if (!IsSinglePlayer || soloParkourCity >= CostaParkourCourses.All.Length ||
                treinoDeTelhados && (!CampanhaPrincipalPausada || secondPlayer != null || trocandoSlot ||
                !ReferenceEquals(contaDoTreinoDeTelhados,jobs?.Account) || slotDoTreinoDeTelhados != CostaSlots.Atual))
            {
                soloParkourCity = -1;
                parciaisParkour = recordeParkour = null;
                return;
            }
            CostaParkourCourses.Course course = CostaParkourCourses.All[soloParkourCity];
            float elapsed = Time.time - soloParkourStarted;
            Vector3 point = player.transform.position;
            bool dentroDoPercurso = course.InCourse(point);
            if (!CostaTreinoDeTelhados.PodeContinuar(treinoDeTelhados, dentroDoPercurso, elapsed, CostaParkourCourses.Duration))
            {
                soloParkourCity = -1;
                ShowWorldNotice(!dentroDoPercurso
                    ? L("Off course · Return to the start", "Saiu do percurso · Volte à largada")
                    : float.IsFinite(elapsed) && elapsed >= CostaParkourCourses.Duration
                        ? L("Time up · Return to the start", "Tempo esgotado · Volte à largada")
                        : L("Route ended · Return to the start", "Percurso encerrado · Volte à largada"));
                return;
            }
            if (!grounded || !course.Reached(soloParkourGate, point))
                return;
            int gate = soloParkourGate++;
            if (parciaisParkour != null)
                parciaisParkour[gate] = elapsed;
            var recorde = recordeParkour;
            effects.Play(Cue.Reward, .24f);
            if (soloParkourGate < course.Count)
            {
                if (recorde != null)
                {
                    float diferenca = elapsed - recorde[gate];
                    string parcial = Mathf.Abs(diferenca) < .05f
                        ? L("On pace", "No mesmo ritmo")
                        : diferenca < 0f
                            ? L($"{-diferenca:0.00}s ahead", $"{-diferenca:0.00} s à frente")
                            : L($"{diferenca:0.00}s behind", $"{diferenca:0.00} s atrás");
                    ShowWorldNotice(L($"Checkpoint {soloParkourGate}/{course.Count} · {parcial}",
                        $"Parcial {soloParkourGate}/{course.Count} · {parcial}"));
                }
                return;
            }
            if (!CostaTreinoDeTelhados.ContaParaRecorde(treinoDeTelhados,soloParkourGate >= course.Count))
            {
                treinoDeTelhados = false;
                soloParkourCity = -1;
                ShowWorldNotice(L("Rooftop practice complete · All gates cleared.", "Treino dos telhados concluído · Todos os portões."));
                return;
            }
            bool melhor = parciaisParkour != null && (recorde == null || elapsed < recorde[^1] - .05f);
            if (melhor && chaveRecordeParkour == ChaveRecordeParkour(course))
            {
                GravarRecordeParkour(chaveRecordeParkour, parciaisParkour);
                recordeParkour = parciaisParkour;
            }
            parciaisParkour = null;
            int mask = CostaFashion.Rewards(CostaFashion.Source.Parkour, course.City);
            bool newReward = (jobs.Account.fashionOwned & mask) != mask;
            if (newReward && !jobs.Ledger.GrantFashion(jobs.Account, CostaFashion.Source.Parkour, course.City))
            {
                pendingParkourRewards |= 1 << course.City;
                proximaTentativaPremioParkour = Time.unscaledTime + 3f;
                CostaPreferencias.SetInt(ChavePremiosParkour, pendingParkourRewards);
                CostaPreferencias.Atualizar(interrompendo: true);
            }
            soloParkourCity = -1;
            bool recompensa = newReward && (pendingParkourRewards & (1 << course.City)) == 0;
            string resultado = melhor
                ? L($"Personal best in this session · {elapsed:0.00}s", $"Recorde pessoal nesta sessão · {elapsed:0.00} s")
                : L($"Route finished in {elapsed:0.00}s", $"Percurso em {elapsed:0.00} s");
            if (recompensa)
                resultado += L(" · Wardrobe reward", " · Recompensa no guarda-roupa");
            else if (newReward)
                resultado += L(" · Wardrobe reward pending", " · Recompensa do guarda-roupa pendente");
            ShowWorldNotice(resultado);
        }

        private static string ChaveRecordeParkour(CostaParkourCourses.Course prova)
        {
            // Um percurso editado não reutiliza parciais de outra ordem ou traçado.
            uint tracado = 2166136261;
            for (int i = -1; i < prova.Count; i++)
            {
                Vector3 ponto = i < 0 ? prova.Start : prova.Checkpoint(i);
                unchecked
                {
                    tracado = (tracado ^ (uint)Mathf.RoundToInt(ponto.x * 100f)) * 16777619u;
                    tracado = (tracado ^ (uint)Mathf.RoundToInt(ponto.y * 100f)) * 16777619u;
                    tracado = (tracado ^ (uint)Mathf.RoundToInt(ponto.z * 100f)) * 16777619u;
                }
            }
            return CostaSlots.ChaveProgresso($"CostaParkourRecord-v1-{prova.City}-{tracado:x8}");
        }

        private static float[] LerRecordeParkour(string chave, int contagem)
        {
            string gravado = CostaPreferencias.GetString(chave, "");
            if (contagem <= 0 || gravado.Length == 0 || gravado.Length > contagem * 7)
                return null;
            string[] entradas = gravado.Split(';');
            if (entradas.Length != contagem)
                return null;
            var valores = new float[contagem];
            int anterior = 0;
            for (int i = 0; i < entradas.Length; i++)
            {
                if (!int.TryParse(entradas[i], NumberStyles.None, CultureInfo.InvariantCulture, out int tempo) ||
                    tempo <= 0 || tempo < anterior || tempo > CostaParkourCourses.Duration * 1000f)
                    return null;
                anterior = tempo;
                valores[i] = tempo / 1000f;
            }
            return valores;
        }

        private static void GravarRecordeParkour(string chave, float[] tempos)
        {
            var partes = new string[tempos.Length];
            for (int i = 0; i < partes.Length; i++)
                partes[i] = Mathf.Max(1, Mathf.RoundToInt(tempos[i] * 1000f)).ToString(CultureInfo.InvariantCulture);
            CostaPreferencias.SetString(chave, string.Join(";", partes));
            CostaPreferencias.Save();
        }

        private Vector3? SoloParkourCheckpoint => soloParkourCity < 0 ? null :
            CostaParkourCourses.All[soloParkourCity].Checkpoint(soloParkourGate);

        private Vector3? RooftopCheckpoint(CostaSession.ParkourRaceView race)
        {
            if (race == null)
                return SoloParkourCheckpoint;
            var route = CostaParkourCourses.All[race.city];
            if (race.phase is CostaSession.ParkourRacePhase.Waiting or CostaSession.ParkourRacePhase.Countdown)
                return route.Start;
            if (route.Mista && race.phase == CostaSession.ParkourRacePhase.Running &&
                !race.withdrawn && race.gate > CostaParkourCourses.PortaoTroca && !race.aPe)
                return route.Checkpoint(CostaParkourCourses.PortaoTroca);
            return race.phase == CostaSession.ParkourRacePhase.Running && !race.withdrawn && race.gate < route.Count
                ? route.Checkpoint(race.gate) : null;
        }

        private static string RooftopRaceObjective(CostaSession.ParkourRaceView race)
        {
            var route = CostaParkourCourses.All[race.city];
            if (race.withdrawn)
            {
                if (race.tiedWinner)
                    return L("Race ended · Tied for first", "Corrida encerrada · Empate na liderança");
                return string.IsNullOrEmpty(race.winner)
                    ? L("Rooftop race ended", "Corrida de parkour encerrada")
                    : L($"Winner · {race.winner}", $"Vitória · {race.winner}");
            }
            if (race.place > 0)
            {
                string place = race.sharedPlace ? L($"Tied for #{race.place}", $"Empate em {race.place}º")
                    : L($"Place #{race.place}", $"{race.place}º lugar");
                return L($"{place} · {race.finish:0.00}s", $"{place} · {race.finish:0.00} s");
            }
            if (race.finish >= 0)
                return L($"Finished in {race.finish:0.00}s · Confirming place",
                    $"Chegada em {race.finish:0.00} s · Confirmando posição");
            if (route.NaOrla)
            {
                if (race.phase == CostaSession.ParkourRacePhase.Waiting && race.voltando)
                    return route.Mista ? L("Rematch · Return to the grid driving", "Revanche · Voltem de carro à largada")
                        : L("Rematch · Return to the start", "Revanche · Voltem à largada");
                if (race.phase == CostaSession.ParkourRacePhase.Countdown)
                    return L($"Hold at the line · Start in {Mathf.CeilToInt(race.seconds)}",
                        $"Fique na largada · Saída em {Mathf.CeilToInt(race.seconds)}");
                if (route.Mista && race.phase == CostaSession.ParkourRacePhase.Running)
                {
                    if (race.gate == CostaParkourCourses.PortaoTroca)
                        return L("Stop the car in the changeover area", "Pare o carro na área de troca");
                    if (race.gate > CostaParkourCourses.PortaoTroca && !race.aPe)
                        return L("Get out and continue over the rooftops", "Saia do carro e siga pelos telhados");
                }
            }
            return race.phase switch
            {
                CostaSession.ParkourRacePhase.Waiting => L($"{route.Name} · Waiting for friends",
                    $"{route.Name} · Aguardando amigos"),
                CostaSession.ParkourRacePhase.Countdown => L($"Start in {Mathf.CeilToInt(race.seconds)} · {race.racers} runners",
                    $"Largada em {Mathf.CeilToInt(race.seconds)} · {race.racers} corredores"),
                _ => $"{route.Name} · {race.gate + 1}/{route.Count}"
            };
        }

        private void CaptureParkour(CostaSession.Avatar pose)
        {
            float restante = wallKickUntil - Time.unscaledTime;
            pose.parkour = ParkourActive ? parkourMove : !grounded && car == null && restante > 0f
                ? CostaParkour.Move.WallKick : CostaParkour.Move.None;
            pose.parkourStart = parkourStart;
            pose.parkourDirection = parkourDirection;
            pose.parkourPoint = parkourMove switch
            {
                CostaParkour.Move.Mantle => parkourLedge.End,
                CostaParkour.Move.Grapple => alvoDoGancho,
                _ => parkourWallNormal
            };
            pose.parkourAssisted = parkourAssisted;
            pose.ganchoVeiculo = parkourMove == CostaParkour.Move.Grapple ? veiculoDoGancho : -1;
            pose.ganchoEncaixe = pose.ganchoVeiculo >= 0 ? encaixeDoGancho : default;
            pose.parkourProgress = pose.parkour == CostaParkour.Move.WallKick
                ? CostaTravessia.FaseImpulso(restante) : parkourProgress;
        }

        private bool TraverseParkour(Vector3 direction, bool sprinting, bool jumpPressed, bool aiming, float step)
        {
            if (step <= 0)
                return ParkourActive;
            if (parkourMove == CostaParkour.Move.Mantle && parkourProgress >= 1f)
            {
                FinishParkour();
                if (!session.Online && impulsoDaTravessia > 0f && !aiming && direction.sqrMagnitude > .1f &&
                    Vector3.Dot(CostaParkour.Planar(direction), parkourLedge.Direction) > .50f)
                    groundVelocity = parkourLedge.Direction * impulsoDaTravessia;
                impulsoDaTravessia = 0f;
                return false;
            }
            Vector3 feet = player.transform.position;
            float now = Time.unscaledTime;
            bool ganchoPressionado = grappleKey.WasPressedThisFrame() || aiming && Pressed(sprint, TouchControl.Sprint);
            bool esquivar = direction.sqrMagnitude > .10f && !aiming &&
                (dashKey.WasPressedThisFrame() ||
                 grounded && Pressed(roll, TouchControl.Roll) && Held(sprint, TouchControl.Sprint) ||
                 !grounded && Pressed(crouchKey, TouchControl.Crouch));
            if (!ParkourActive && !crouching && rollClock <= 0 && now >= nextParkour)
            {
                CostaParkour.Move impulso = ganchoPressionado ? CostaParkour.Move.Grapple :
                    aiming && jumpPressed ? CostaParkour.Move.Dive :
                    esquivar ? CostaParkour.Move.Dash : CostaParkour.Move.None;
                if (impulso != CostaParkour.Move.None && stamina >= CostaParkour.Custo(impulso) &&
                    (impulso != CostaParkour.Move.Grapple ||
                        CostaGrapple.Mirar(feet, followCamera.transform.forward, IdentificarVeiculoDoGancho,
                            out alvoDoGancho, out veiculoDoGancho)))
                {
                    parkourStart = feet;
                    parkourDirection = CostaParkour.Planar(direction);
                    if (parkourDirection == Vector3.zero)
                        parkourDirection = CostaParkour.Planar(followCamera.transform.forward);
                    stamina -= CostaParkour.Custo(impulso);
                    BeginParkour(impulso);
                    recargaDoImpulsoAte = now + CostaParkour.Duracao(impulso) + .46f;
                    if (impulso == CostaParkour.Move.Dash)
                    {
                        esquivaAte = now + CostaParkour.JanelaDeEsquiva;
                        rollBufferedUntil = 0f;
                        crouchToggled = false;
                    }
                    if (impulso == CostaParkour.Move.Grapple && veiculoDoGancho >= 0)
                        encaixeDoGancho = cars[veiculoDoGancho].Root.InverseTransformPoint(alvoDoGancho);
                    if (impulso == CostaParkour.Move.Dive && !session.Online && secondPlayer == null &&
                        !menu.ReduzirMovimento && Mathf.Approximately(Time.timeScale, 1f))
                    {
                        Time.timeScale = .55f;
                        fimLentidaoDoMergulho = now + .38f;
                    }
                    ganchoPressionado = false;
                }
            }
            if (CostaParkour.Impulso(parkourMove))
                return MoverComImpulso(feet, step, ganchoPressionado);

            if (aguardarSoltarParede && (grounded || !Held(jump, TouchControl.Jump)))
                aguardarSoltarParede = false;
            if (!ParkourActive && now >= nextParkour && direction.sqrMagnitude > .10f &&
                CostaPassagemReborn.Entrada(rollClock <= 0f, now < rollBufferedUntil,
                    crouching || crouchToggled, knockbackTimer > 0f, aiming, arsenal.Reloading))
            {
                bool fogo = Held(shoot, TouchControl.Fire) || now < attackBufferedUntil ||
                    (!session.Online && encounter.Combat);
                bool assisted = grounded && sprinting && !jumpPressed && !fogo && now >= proximaSondaAutomatica &&
                    groundVelocity.sqrMagnitude >= 6.25f &&
                    Vector3.Dot(groundVelocity.normalized, CostaParkour.Planar(direction)) > .68f;
                if (assisted)
                    proximaSondaAutomatica = now + CostaPassagemReborn.IntervaloDeSonda(
                        groundVelocity.magnitude, Application.isMobilePlatform);
                if ((assisted || jumpPressed) && CostaParkour.TryLedge(feet, direction, assisted, out var ledge, bancoEstreito: grounded && !session.Online))
                {
                    cruzandoCofre = false;
                    if (!session.Online && grounded && CostaParkour.TryVault(ledge, player, out var cofre))
                    {
                        apoioDoCofre = cofre.End;
                        maosDoCofre = ledge.End;
                        parkourLedge = cofre;
                        cruzandoCofre = true;
                    }
                    else parkourLedge = ledge;
                    penduradoNaBorda = !session.Online && secondPlayer == null && !grounded && jumpPressed &&
                        verticalSpeed <= 0f && ledge.End.y - feet.y >= .82f && ledge.End.y - feet.y <= 1.60f &&
                        CostaParkour.DistanciaBorda(feet, ledge) <= 1.12f;
                    soltouSaltoNaBorda = false;
                    ateSoltarBorda = now + 2.6f;
                    parkourStart = feet;
                    parkourDirection = CostaParkour.Planar(direction);
                    parkourAssisted = assisted;
                    duracaoDaSubida = CostaPassagemReborn.Duracao(CostaParkour.ClimbTime,
                        session.Online, assisted, ledge.End.y - feet.y, groundVelocity.magnitude);
                    impulsoDaTravessia = assisted ? Mathf.Min(4.2f, groundVelocity.magnitude * .62f) : 0f;
                    jumpBufferedUntil = 0f;
                    BeginParkour(CostaParkour.Move.Mantle);
                }
                else if (!grounded && !aguardarSoltarParede && !fogo && sprinting && jumpClock < .64f && Held(jump, TouchControl.Jump) &&
                    CostaParkour.TryWallClimb(feet, direction, out parkourWallNormal))
                {
                    parkourStart = feet;
                    parkourDirection = -parkourWallNormal;
                    BeginParkour(CostaParkour.Move.WallClimb);
                }
                else if (!grounded && !aguardarSoltarParede && sprinting && jumpClock < .64f &&
                    !fogo && Held(jump, TouchControl.Jump) &&
                    CostaParkour.TryWall(feet, direction, out parkourWallNormal, out parkourDirection))
                {
                    parkourStart = feet;
                    aguardarSoltarParede = true;
                    parkourAssisted = false;
                    bloqueioNaParede = 0f;
                    jumpBufferedUntil = 0f;
                    BeginParkour(CostaParkour.Move.WallRun);
                }
            }

            if (parkourMove == CostaParkour.Move.Mantle)
            {
                if (penduradoNaBorda)
                    return MoverPendurado(direction, jumpPressed, now, step);
                // O cancelamento abandona a trajetória, não teleporta de volta ao início.
                bool desistiu = Pressed(crouchKey, TouchControl.Crouch) ||
                    (parkourProgress < .72f && direction.sqrMagnitude > .25f &&
                        Vector3.Dot(CostaParkour.Planar(direction), parkourLedge.Direction) < -.66f);
                float seguinte = Mathf.Clamp01(parkourProgress + step / duracaoDaSubida);
                bool cruzaTopo = CostaPassagemReborn.CruzaTopo(parkourProgress, seguinte);
                // A quina não vira uma diagonal a 15 FPS. Resolver a última
                // fração vertical antes de iniciar a passada horizontal.
                if (desistiu || knockbackTimer > 0f ||
                    ((cruzaTopo || seguinte >= 1f) && !(cruzandoCofre
                        ? CostaParkour.ApoioAbaixoDoCofre(apoioDoCofre, player)
                        : CostaParkour.ApoioNaBorda(parkourLedge.End, player))) ||
                    (cruzaTopo && !PassoDaEscalada(parkourLedge.Point(CostaPassagemReborn.FimDaSubida))) ||
                    !PassoDaEscalada(parkourLedge.Point(seguinte)))
                {
                    impulsoDaTravessia = 0f;
                    FinishParkour();
                    return true;
                }
                parkourProgress = seguinte;
                playerModel.rotation = Quaternion.LookRotation(parkourLedge.Direction);
                playerBody.PoseParkour(parkourMove, cruzandoCofre ? maosDoCofre : parkourLedge.End, parkourProgress);
                if (parkourProgress >= 1f)
                {
                    // Keep the last traversal pose until the next foot tick, then reacquire the floor.
                    airbornePeak = player.transform.position.y;
                }
                return true;
            }

            bool escalando = parkourMove == CostaParkour.Move.WallClimb;
            if (!escalando && parkourMove != CostaParkour.Move.WallRun)
                return false;
            if (knockbackTimer > 0f || crouchToggled)
            {
                FinishParkour();
                return true;
            }
            if (jumpPressed && parkourProgress > .07f)
            {
                jumpBufferedUntil = 0f;
                groundVelocity = (escalando ? parkourWallNormal : (parkourDirection + parkourWallNormal * .82f).normalized) * CostaParkour.WallSpeed;
                jumpClock = 0;
                FinishParkour();
                verticalSpeed = 5.25f;
                wallKickUntil = now + CostaTravessia.DuracaoImpulso;
                if (session.Online) nextParkour = Mathf.Max(nextParkour, now + .70f);
                playerBody.PoseSalto(CostaTravessia.Voo(verticalSpeed), groundVelocity.magnitude);
                playerBody.ImpulsoDaParede(parkourWallNormal, 0f);
                effects.PlayAt(Cue.Jump, feet + Vector3.up * .38f, .32f);
                return true;
            }
            float distancia = 0f;
            Vector3 contact;
            bool apoio = escalando ? CostaParkour.TryWallClimb(feet, parkourDirection, out contact)
                : CostaParkour.TryWall(feet, parkourDirection, out contact, out _, out distancia);
            if (!sprinting || parkourProgress >= 1f || !apoio || Vector3.Dot(contact, parkourWallNormal) < .85f)
            {
                FinishParkour();
                return true;
            }
            if (escalando)
            {
                parkourProgress = Mathf.Clamp01(parkourProgress + step / CostaParkour.WallClimbTime);
                Vector3 subida = Vector3.up * CostaParkour.WallClimbSpeed - parkourWallNormal * .28f;
                CollisionFlags colisao = player.Move(session.LimitRacerMotion(feet, subida * step));
                groundVelocity = Vector3.zero;
                verticalSpeed = 0f;
                airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
                playerBody.PoseParkour(parkourMove, parkourWallNormal, parkourProgress);
                if ((colisao & CollisionFlags.Above) != 0) FinishParkour();
                return true;
            }
            var passada = new CostaPassagemReborn.PassoNaParede(parkourProgress, step, CostaParkour.WallTime);
            parkourProgress = passada.Fase;
            Vector3 drift = (parkourDirection * CostaParkour.WallSpeed - parkourWallNormal * .48f) *
                passada.Tempo + Vector3.up * passada.Subida;
            CollisionFlags hits = player.Move(session.LimitRacerMotion(feet, drift));
            bloqueioNaParede = CostaPassagemReborn.AcumularBloqueio(bloqueioNaParede,
                CostaParkour.WallSpeed * passada.Tempo,
                Vector3.Dot(player.transform.position - feet, parkourDirection), passada.Tempo);
            groundVelocity = parkourDirection * CostaParkour.WallSpeed;
            playerModel.rotation = Quaternion.LookRotation(parkourDirection);
            // O raio já necessário à física mede a distância antes do passo.
            // Corrija pelo movimento que o controlador realmente autorizou.
            distancia += Vector3.Dot(player.transform.position - feet, contact);
            playerBody.PoseParkour(parkourMove, parkourWallNormal, parkourProgress, distanciaParede: distancia);
            airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            if ((hits & CollisionFlags.Below) != 0)
            {
                FinishParkour();
                grounded = true;
                ResolveParkourLanding(parkourDirection, now);
            }
            else if ((hits & CollisionFlags.Above) != 0 || bloqueioNaParede >= .10f)
            {
                if (bloqueioNaParede >= .10f) groundVelocity = Vector3.zero;
                FinishParkour();
            }
            return true;
        }

        private int IdentificarVeiculoDoGancho(Collider colisor)
        {
            for (int indice = 0; indice < cars.Length; indice++)
            {
                var alvo = cars[indice];
                if (alvo == null || alvo.Wrecked || !alvo.OwnsCollider(colisor)) continue;
                if (session.Online && (!session.CarRelevant(indice) ||
                    CostaVehicle.IndiceDeTransito(indice) && !alvo.RetiradoDoFluxo))
                    return -1;
                return indice;
            }
            return -1;
        }

        private bool MoverComImpulso(Vector3 pes, float dt, bool soltarGancho)
        {
            var movimento = parkourMove;
            float duracao = CostaParkour.Duracao(movimento);
            float restante = Mathf.Min(dt, (1f - parkourProgress) * duracao);
            parkourProgress = Mathf.Clamp01(parkourProgress + restante / duracao);
            bool gancho = movimento == CostaParkour.Move.Grapple;
            bool mergulho = movimento == CostaParkour.Move.Dive;
            if (gancho && veiculoDoGancho >= 0)
            {
                var alvo = cars[veiculoDoGancho];
                if (alvo.Wrecked || !alvo.Root.gameObject.activeInHierarchy)
                    soltarGancho = true;
                else
                    alvoDoGancho = alvo.Root.TransformPoint(encaixeDoGancho);
            }
            Vector3 rumo = parkourDirection;
            if (gancho)
            {
                Vector3 cabo = alvoDoGancho - (pes + Vector3.up * CostaGrapple.Altura);
                rumo = cabo.normalized;
                float distancia2 = cabo.sqrMagnitude;
                if (soltarGancho || distancia2 < 2.25f || distancia2 > 30f * 30f)
                {
                    FinishParkour();
                    verticalSpeed = 3.2f;
                    groundVelocity = CostaParkour.Planar(rumo) * 7f;
                    return true;
                }
            }
            float velocidade = CostaParkour.Velocidade(movimento);
            Vector3 passo = rumo * velocidade * restante;
            if (mergulho)
                passo.y = Mathf.Lerp(2.6f, -4.8f, parkourProgress) * restante;
            CollisionFlags contato = player.Move(session.LimitRacerMotion(pes, passo));
            // A projeção horizontal é a mesma para o movimento e o modelo.
            // No mergulho o modelo continua seguindo a câmera, não o impulso.
            Vector3 horizontal = CostaParkour.Planar(rumo);
            groundVelocity = horizontal * velocidade;
            airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            Vector3 frente = mergulho ? CostaParkour.Planar(followCamera.transform.forward) : horizontal;
            if (frente != Vector3.zero)
                playerModel.rotation = Quaternion.LookRotation(frente) *
                    Quaternion.Euler(mergulho ? 58f * Mathf.Sin(Mathf.PI * parkourProgress) : 0f, 0f, 0f);
            playerBody.Animate(HarborCharacter.Motion.Jump, progress: parkourProgress);
            if (parkourProgress >= 1f || (contato & (CollisionFlags.Above | CollisionFlags.Sides)) != 0 ||
                mergulho && parkourProgress > .4f && (contato & CollisionFlags.Below) != 0)
            {
                FinishParkour();
                if (mergulho) crouchToggled = true;
            }
            return true;
        }

        private bool MoverPendurado(Vector3 direction, bool jumpPressed, float now, float step)
        {
            Vector3 feet = player.transform.position;
            float longitudinal = Vector3.Dot(direction, parkourLedge.Direction);
            if (session.Online || knockbackTimer > 0f || now >= ateSoltarBorda || longitudinal < -.48f ||
                Pressed(crouchKey, TouchControl.Crouch) || !CostaParkour.ApoioNaBorda(parkourLedge.End, player))
            {
                FinishParkour();
                return true;
            }
            if (!Held(jump, TouchControl.Jump)) soltouSaltoNaBorda = true;
            if (soltouSaltoNaBorda && jumpPressed)
            {
                penduradoNaBorda = false;
                jumpBufferedUntil = 0f;
                return true;
            }

            Vector3 tangent = Vector3.Cross(Vector3.up, parkourLedge.Direction);
            float lateral = Vector3.Dot(direction, tangent);
            if (Mathf.Abs(lateral) > .18f)
            {
                Vector3 target = feet + tangent * (1.35f * lateral * step);
                if (CostaParkour.TryLedge(target, parkourLedge.Direction, false, out var next) &&
                    Vector3.Dot(parkourLedge.Direction, next.Direction) > .95f &&
                    Mathf.Abs(next.End.y - parkourLedge.End.y) < .12f &&
                    CostaParkour.Sweep(feet, target) && PassoDaEscalada(target))
                    parkourLedge = next;
            }
            playerModel.rotation = Quaternion.LookRotation(parkourLedge.Direction);
            playerBody.PosePendurado(parkourLedge.End);
            return true;
        }

        private bool PassoDaEscalada(Vector3 destino)
        {
            Vector3 inicio = player.transform.position;
            Vector3 delta = destino - inicio;
            if (delta.sqrMagnitude <= .000001f)
                return true;
            CollisionFlags contatos = player.Move(session.LimitRacerMotion(inicio, delta));
            airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            return ((contatos & CollisionFlags.Above) == 0 || delta.y <= 0f) &&
                (player.transform.position - destino).sqrMagnitude <= .16f * .16f;
        }

        private void BeginParkour(CostaParkour.Move motion)
        {
            parkourMove = motion;
            if (session.Online)
                nextParkour = Time.unscaledTime + (motion == CostaParkour.Move.WallRun
                    ? CostaParkour.WallTime + .18f : .67f);
            lastGroundedAt = -1f;
            wallKickUntil = 0f;
            playerBody.ClearFootContacts();
            parkourProgress = 0;
            grounded = walking = runningPose = false;
            landing = jumpBufferedUntil = 0;
            verticalSpeed = 0;
            if (motion == CostaParkour.Move.Mantle)
                groundVelocity = Vector3.zero;
            airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            arsenal.SetVisible(motion == CostaParkour.Move.Dive);
        }

        private void AtualizarApresentacaoDosImpulsos()
        {
            bool dash = parkourMove == CostaParkour.Move.Dash && !inMenu && car == null;
            CostaGrapple.MostrarRastro(ref rastroDoDash, transform, player.transform.position + Vector3.up * .8f, dash);
            bool gancho = parkourMove == CostaParkour.Move.Grapple && !inMenu && car == null &&
                player != null && player.enabled && !deathScreen.BlocksGameplay;
            if (gancho)
                CostaGrapple.MostrarCabo(ref caboDoGancho, transform, player.transform.position + Vector3.up * CostaGrapple.Altura, alvoDoGancho);
            else if (caboDoGancho != null)
                caboDoGancho.enabled = false;

            if (fimLentidaoDoMergulho > 0f && (Time.unscaledTime >= fimLentidaoDoMergulho ||
                inMenu || overlay != FieldOverlay.None || session.Online || deathScreen.BlocksGameplay))
            {
                if (Mathf.Approximately(Time.timeScale, .55f)) Time.timeScale = 1f;
                fimLentidaoDoMergulho = 0f;
            }
        }

        private void FinishParkour()
        {
            // Após a saída a pose volta ao chão/voo. Não reutilizar o mesmo
            // salto mantido nem entrar antes do término da janela da sala.
            parkourMove = CostaParkour.Move.None;
            penduradoNaBorda = cruzandoCofre = false;
            veiculoDoGancho = -1;
            esquivaAte = 0f;
            nextParkour = Mathf.Max(nextParkour, Mathf.Max(Time.unscaledTime + .22f, recargaDoImpulsoAte));
            verticalSpeed = -2.3f;
            if (car == null)
                arsenal.SetVisible(true);
        }

        private void ResolveParkourLanding(Vector3 direction, float now)
        {
            wallKickUntil = 0f;
            float fall = Mathf.Max(0, airbornePeak - player.transform.position.y);
            var recovery = CostaRoll.Landing(fall, verticalSpeed, now < rollBufferedUntil);
            bool rolled = recovery == CostaRoll.LandingKind.Roll && !crouching && !crouchToggled &&
                !Sliding && knockbackTimer <= 0f && rollClock <= 0f && rollCooldown <= 0f &&
                stamina >= CostaRoll.Cost;
            if (rolled)
                BeginFootRoll(direction.sqrMagnitude > .01f ? direction.normalized : playerModel.forward);
            if (!rolled && recovery == CostaRoll.LandingKind.Roll)
                recovery = CostaRoll.Landing(fall, verticalSpeed, false);
            landingSeverity = recovery switch
            {
                CostaRoll.LandingKind.Stride => 0f,
                CostaRoll.LandingKind.Knee => Mathf.Clamp(HarborCharacter.FallSeverity(fall), .16f, .52f),
                CostaRoll.LandingKind.Roll => .24f,
                _ => Mathf.Max(.66f, HarborCharacter.FallSeverity(fall))
            };
            landingDuration = CostaTravessia.DuracaoPouso(landingSeverity);
            landing = recovery is CostaRoll.LandingKind.Stride or CostaRoll.LandingKind.Roll ? 0f : landingDuration;
            effects.PlayAt(Cue.Land, player.transform.position + Vector3.up * .2f, Mathf.Lerp(.28f, .68f, landingSeverity));
            if (recovery != CostaRoll.LandingKind.Stride)
            {
                haptics.Play(CostaHaptics.Cue.Land, Mathf.Lerp(.22f, .84f, landingSeverity));
                CameraKick(Mathf.Lerp(.075f, .56f, landingSeverity));
            }
            if (fall > .55f && now >= nextMovementDust)
            {
                effects.KickMovementDust(player.transform.position, Vector3.zero, Mathf.Lerp(.28f, .83f, landingSeverity));
                nextMovementDust = now + .28f;
            }
            if (session.Online)
                return;
            bool rolouFisico = playerBody != null && playerBody.AvaliarRolamentoQueda(fall);
            int damage = CostaParkour.FallDamage(fall, rolled || rolouFisico);
            if (damage > 0 && playerBody != null)
                damage = Mathf.RoundToInt(damage * playerBody.FatorAmortecimentoQueda);
            if (damage == 0)
                return;
            encounter.TakeDamage(damage,FonteDanoSolo.Queda);
            ShowWorldNotice(L($"Fall damage · {damage}", $"Dano de queda · {damage}"));
            if (encounter.Health <= 0)
                TriggerSoloDeath(fromContract: encounter.Active);
        }

        private void BeginFootRoll(Vector3 direction)
        {
            rollBufferedUntil = 0f;
            rollDirection = CostaParkour.Planar(direction);
            if (rollDirection == Vector3.zero)
                rollDirection = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            rollClock = CostaRoll.Clock(session.Online);
            rollCooldown = CostaRoll.Cooldown;
            rollGroundLost = 0f;
            jumpBufferedUntil = attackBufferedUntil = 0f;
            landing = 0f;
            stamina -= CostaRoll.Cost;
            sprintRecoveryDelay = .75f;
            aimingPose = false;
            playerBody.ClearFootContacts();
            ResizeController(CostaRoll.Height);
            effects.PlayAt(Cue.Roll, player.transform.position + Vector3.up * .25f, .45f);
            haptics.Play(CostaHaptics.Cue.Roll, .55f);
        }

        private Vector3 UpdateParkourCamera(float delta, bool snap)
        {
            Vector3 target = parkourMove switch
            {
                CostaParkour.Move.Mantle => Vector3.ClampMagnitude((parkourLedge.End - player.transform.position) * .54f, .87f),
                CostaParkour.Move.WallRun => parkourDirection * .96f + parkourWallNormal * .35f,
                _ when car == null && !grounded => groundVelocity * .12f + Vector3.up * Mathf.Clamp(verticalSpeed * .04f, -.40f, .20f),
                _ => Vector3.zero
            };
            parkourCameraLead = snap ? target : Vector3.Lerp(parkourCameraLead, target, 1f - Mathf.Exp(-delta * 10f));
            return parkourCameraLead;
        }
    }
}
