using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class Dispatch
        {
            public bool active;
            public int site;
            public bool guard;
        }

        [Serializable]
        internal sealed class CityOpportunity
        {
            public bool active;
            public float remaining;
            public int site;
            public bool falseAlarm;
        }

        private CityOpportunity opportunity;
        private float opportunityEnds;
        private float nextOpportunity;
        private bool nextFalseAlarm = true;
        internal CityOpportunity Opportunity { get; private set; }

        internal bool TryMapOpportunity(out Vector3 point, out string title)
        {
            point = default;
            title = "";
            if (!Online || Opportunity == null || Local.police != Opportunity.falseAlarm)
                return false;
            point = Entrance(Opportunity.site);
            title = Opportunity.falseAlarm ? L("Alarm report", "Alarme reportado")
                : L("Vulnerable store", "Loja vulnerável");
            return true;
        }

        private void TickOpportunity(float now)
        {
            if (opportunity != null && (now >= opportunityEnds || opportunity.falseAlarm && RobberyAlarm(opportunity.site, now)))
                EndOpportunity(now);
            if (opportunity == null && CountPlayers() > 0)
            {
                if (nextOpportunity == 0)
                    nextOpportunity = now + 45;
                else if (now >= nextOpportunity)
                {
                    int first = UnityEngine.Random.Range(0, CostaRobberies.LegacySites);
                    for (int offset = 0; offset < CostaRobberies.LegacySites; offset++)
                    {
                        int site = (first + offset) % CostaRobberies.LegacySites;
                        if (robbers[site] != null || !nextFalseAlarm && now < restock[site])
                            continue;
                        opportunity = new CityOpportunity { active = true, site = site, falseAlarm = nextFalseAlarm };
                        Opportunity = opportunity;
                        opportunityEnds = now + 75;
                        nextFalseAlarm = !nextFalseAlarm;
                        break;
                    }
                    nextOpportunity = now + 8;
                }
            }
            if (opportunity != null)
                opportunity.remaining = Mathf.Max(0, opportunityEnds - now);
            if (opportunity?.falseAlarm != true)
                return;
            foreach (Peer officer in peers)
            {
                if (!officer.Ready || !officer.Pose.police || !officer.Pose.playing || officer.Pose.vehicle >= 0
                    || !Near(officer.Pose.pos, Entrance(opportunity.site), 4))
                    continue;
                if (!Reward(officer,325))
                    continue;
                SetNotice(officer, 17);
                EndOpportunity(now);
                break;
            }
        }

        private void EndOpportunity(float now)
        {
            opportunity = null;
            Opportunity = null;
            nextOpportunity = now + 90;
        }

        private bool Vulnerable(int site) => opportunity != null && !opportunity.falseAlarm && opportunity.site == site;

        [Serializable]
        internal sealed class CrewOrder
        {
            public int site;
            public int role;
            public bool preparing;
            public bool getaway;
            public bool handoff;
            public float remaining;
        }

        private sealed class Crew
        {
            internal string Run, CollectorKey, LookoutKey, DriverKey, CarrierKey;
            internal float PauseSince;
            internal Peer Collector;
            internal Peer Lookout;
            internal Peer Driver;
            internal Peer Carrier;
            internal float Ends;
            internal float AlarmAt, TentarGravacaoEm;
            internal bool AlarmSent;
        }

        private readonly Crew[] crews = new Crew[CostaRobberies.Sites.Length];
        internal CrewOrder CrewTask { get; private set; }
        private int[] availableCrewSlots;

        private static Vector3 DriverSpot(int site) => Entrance(site) + new Vector3(7, 0, -7);

        private bool CrewAvailable(Peer peer, float now) => peer != null && peers.Contains(peer) && peer.Ready
            && peer.Pose.playing && !peer.Pose.police && now >= peer.HeldUntil;

        private int CrewIndex(Peer peer)
        {
            for (int i = 0; i < crews.Length; i++)
                if (crews[i] != null && CrewRole(crews[i], peer) != 0)
                    return i;
            return -1;
        }

        private static int CrewRole(Crew crew, Peer peer) => peer?.ResumeKey == null ? 0 : crew.CollectorKey == peer.ResumeKey ? 1
            : crew.LookoutKey == peer.ResumeKey ? 2 : crew.DriverKey == peer.ResumeKey ? 3 : 0;

        private void ReatarEquipesDeRoubo(float now)
        {
            for (int i = 0; i < crews.Length; i++)
            {
                var crew = crews[i];
                if (crew == null) continue;
                var coletor = EncontrarMembroDoGolpe(crew.CollectorKey);
                var vigia = EncontrarMembroDoGolpe(crew.LookoutKey);
                var motorista = EncontrarMembroDoGolpe(crew.DriverKey);
                var portador = EncontrarMembroDoGolpe(crew.CarrierKey);
                bool falta = coletor == null || !coletor.Pose.playing ||
                    crew.LookoutKey != null && (vigia == null || !vigia.Pose.playing) ||
                    crew.DriverKey != null && (motorista == null || !motorista.Pose.playing) ||
                    crew.CarrierKey != null && (portador == null || !portador.Pose.playing);
                if (falta)
                {
                    if (crew.PauseSince == 0f) crew.PauseSince = now;
                    if (now - crew.PauseSince >= 60f) { crews[i] = null; robbers[i] = null; }
                    continue;
                }
                crew.Collector = coletor; crew.Lookout = vigia; crew.Driver = motorista; crew.Carrier = portador;
                if (robbers[i] != null) robbers[i] = coletor;
                if (crew.PauseSince > 0f)
                {
                    float pausa = now - crew.PauseSince;
                    crew.AlarmAt += pausa; crew.Ends += pausa; robberyEnds[i] += pausa;
                    crew.PauseSince = 0f;
                }
            }
        }

        private CrewOrder CrewState(Peer peer, float now)
        {
            int site = CrewIndex(peer);
            if (site < 0)
                return null;
            Crew crew = crews[site];
            bool getaway = crew.Carrier != null;
            bool preparing = !getaway && now < crew.AlarmAt;
            return new CrewOrder
            {
                site = site, role = CrewRole(crew, peer), getaway = getaway, preparing = preparing,
                handoff = getaway && crew.Driver != null && crew.Carrier == crew.Collector,
                remaining = Mathf.Max(0, (getaway ? crew.Ends : preparing ? crew.AlarmAt
                    : robberyEnds[site] - (LookoutInPlace(crew, site, now) ? 2 : 0)) - now)
            };
        }

        internal int CrewInteraction(Vector3 position, bool driving)
        {
            if (!Online || Local.police)
                return -1;
            if (CrewTask is { getaway: true, handoff: true, role: 1 } task)
                return !driving && Near(position, DriverSpot(task.site), 11) ? task.site : -1;
            if (CrewTask != null || availableCrewSlots == null)
                return -1;
            for (int i = 0; i < availableCrewSlots.Length; i++)
                if ((availableCrewSlots[i] & (driving ? 2 : 1)) != 0 && Near(position, driving ? DriverSpot(i) : Entrance(i), driving ? 7 : 3))
                    return i;
            return -1;
        }

        private void UseCrew(Peer peer, int site, float now)
        {
            if (site < 0 || site >= crews.Length || site >= CostaRobberies.LegacySites && !peer.TemLojasExtras || crews[site] is not Crew crew || crew.PauseSince > 0f || !CrewAvailable(peer, now)
                || now < peer.DoorUntil)
                return;
            if (crew.Carrier != null)
            {
                if (crew.Carrier == peer && crew.Collector == peer && CrewAvailable(crew.Driver, now) && now >= crew.Driver.DoorUntil
                    && peer.Pose.vehicle < 0 && crew.Driver.Pose.vehicle >= 0
                    && Near(crew.Driver.Pose.pos, DriverSpot(site), 8)
                    && Near(peer.Pose.pos, crew.Driver.Pose.pos, 4)
                    && CanHandOff(peer, crew.Driver)
                    && TransferirSaqueDaEquipe(peer, crew.Driver, site))
                {
                    crew.Carrier = crew.Driver;
                    crew.CarrierKey = crew.DriverKey;
                    RaiseHeat(crew.Driver, now, false);
                    SetNotice(peer, 20);
                    SetNotice(crew.Driver, 20);
                }
                return;
            }
            if (CrewIndex(peer) >= 0 || TemGolpeAtivo(peer.ResumeKey))
                return;
            if (site < CostaRobberies.LegacySites && peer.Pose.vehicle >= 0 && crew.Driver == null && Near(peer.Pose.pos, DriverSpot(site), 7))
            {
                crew.Driver = peer;
                crew.DriverKey = peer.ResumeKey;
                SetNotice(peer, 19);
            }
            else if (peer.Pose.vehicle < 0 && crew.Lookout == null && Near(peer.Pose.pos, Entrance(site), 3))
            {
                crew.Lookout = peer;
                crew.LookoutKey = peer.ResumeKey;
                SetNotice(peer, 18);
            }
        }

        private bool CanHandOff(Peer collector, Peer driver)
        {
            Vector3 from = collector.Pose.pos + Vector3.up * .87f;
            Vector3 to = driver.Pose.pos + Vector3.up * .87f;
            return !Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || sceneVehicles[driver.Pose.vehicle].OwnsCollider(hit.collider);
        }

        private bool TransferirSaqueDaEquipe(Peer origem, Peer destino, int site)
        {
            if (!ledger.TransferirSaque(origem.Account, destino.Account, site)) return false;
            origem.Bag.Replace(origem.Account.networkBag);
            destino.Bag.Replace(destino.Account.networkBag);
            return true;
        }

        private bool LookoutInPlace(Crew crew, int site, float now) =>
            CrewAvailable(crew.Lookout, now) && crew.Lookout.Pose.vehicle < 0 && Near(crew.Lookout.Pose.pos, Entrance(site), 4);

        private void StartGetaway(int site, float now)
        {
            Crew crew = crews[site];
            if (!LookoutInPlace(crew, site, now))
            {
                crew.Lookout = null;
                crew.LookoutKey = null;
            }
            if (!CrewAvailable(crew.Driver, now) || crew.Driver.Pose.vehicle < 0
                || !Near(crew.Driver.Pose.pos, DriverSpot(site), 8))
            {
                crew.Driver = null;
                crew.DriverKey = null;
            }
            if (crew.Lookout == null && crew.Driver == null)
            {
                crews[site] = null;
                return;
            }
            crew.Carrier = crew.Collector;
            crew.CarrierKey = crew.CollectorKey;
            crew.Ends = now + 90;
        }

        private void TickGetaways(float now)
        {
            for (int i = 0; i < crews.Length; i++)
            {
                Crew crew = crews[i];
                if (crew?.Carrier == null)
                    continue;
                if (crew.PauseSince > 0f) continue;
                if (now >= crew.Ends || !CrewAvailable(crew.Carrier, now))
                {
                    crews[i] = null;
                    continue;
                }
                if (crew.Carrier != crew.Driver && crew.Driver != null && !CrewAvailable(crew.Driver, now))
                    crew.Driver = null;
            }
        }

        private void FinishGetaway(Peer seller, int item, float now)
        {
            for (int i = 0; i < crews.Length; i++)
            {
                Crew crew = crews[i];
                if (crew?.Carrier != seller || !CostaBag.FromSite(i, item))
                    continue;
                // VenderSaque já registrou todos os direitos na mesma gravação da venda.
                crews[i] = null;
                return;
            }
        }

        private CostaHeistReceipt[] BonusDaFuga(Peer vendedor, int item)
        {
            for (int i = 0; i < crews.Length; i++)
            {
                var crew = crews[i];
                if (crew?.CarrierKey != vendedor.ResumeKey || !CostaBag.FromSite(i, item)) continue;
                var bonus = new System.Collections.Generic.List<CostaHeistReceipt>(3);
                foreach (string chave in new[] { crew.CollectorKey, crew.LookoutKey, crew.DriverKey })
                    if (chave != null && !bonus.Exists(r => r.beneficiario == chave))
                        bonus.Add(new CostaHeistReceipt { run = "vitrine-" + crew.Run, beneficiario = chave, valor = 400 });
                return bonus.ToArray();
            }
            return Array.Empty<CostaHeistReceipt>();
        }

        private bool CrewActivity(out Vector3 point, out string title)
        {
            CrewOrder task = CrewTask;
            point = default;
            title = "";
            if (task == null)
            {
                if (availableCrewSlots == null)
                    return false;
                bool driving = Local.vehicle >= 0;
                float nearest = 38 * 38;
                for (int i = 0; i < availableCrewSlots.Length; i++)
                {
                    if ((availableCrewSlots[i] & (driving ? 2 : 1)) == 0)
                        continue;
                    Vector3 spot = driving ? DriverSpot(i) : Entrance(i);
                    float distance = (Local.pos - spot).sqrMagnitude;
                    if (distance >= nearest)
                        continue;
                    nearest = distance;
                    point = spot;
                    title = driving ? L("Help as getaway driver", "Ajude como motorista de fuga")
                        : L("Help as lookout at the entrance", "Ajude como vigia na entrada");
                }
                return title.Length > 0;
            }
            if (!task.getaway)
            {
                point = task.role == 1 ? CostaRobberies.Sites[task.site].Point
                    : task.role == 2 ? Entrance(task.site) : DriverSpot(task.site);
                title = task.role == 1 ? (task.preparing
                    ? L("Collector: preparing the robbery", "Coletor: preparando o roubo")
                    : L("Collector: stay at the display", "Coletor: fique na vitrine"))
                    : task.role == 2 ? L("Lookout: cover the entrance", "Vigia: cubra a entrada")
                    : L("Driver: keep the vehicle in position", "Motorista: mantenha o veículo no ponto");
            }
            else if (task.handoff && task.role != 2)
            {
                point = DriverSpot(task.site);
                title = task.role == 1 ? L("Bring loot to the getaway driver", "Leve o saque até o motorista")
                    : L("Wait for the collector in your vehicle", "Espere o coletor no veículo");
            }
            else
            {
                Vector3 first = CostaCity.Vendors[0];
                Vector3 second = CostaCity.Vendors[1];
                point = (Local.pos - first).sqrMagnitude < (Local.pos - second).sqrMagnitude ? first : second;
                title = Local.carryingLoot ? L("Sell the crew loot", "Venda o saque da equipe")
                    : L("Crew getaway in progress", "A equipe está em fuga");
            }
            return true;
        }

        internal float ActivityTime
        {
            get
            {
                if (!Online || Local == null)
                    return 0f;
                return CrewTask?.remaining
                    ?? (Opportunity != null && (Local.police
                        ? Opportunity.falseAlarm && Evidence == 0 && (Alarms == null || Array.IndexOf(Alarms, true) < 0)
                        : !Opportunity.falseAlarm && Bag.Count == 0) ? Opportunity.remaining : -1);
            }
        }
        private Dispatch dispatch;
        private float dispatchEnds;
        private float nextDispatch;

        internal Dispatch PoliceDispatch { get; private set; }
        internal int Evidence { get; private set; }

        internal static Vector3 Entrance(int site) => site >= CostaRobberies.LegacySites && site < CostaRobberies.Sites.Length
            ? CostaRobberies.Sites[site].Point : (site switch
        {
            0 => CostaCity.Hotel,
            1 => CostaCity.Museum,
            2 => CostaCity.Jeweler,
            3 => CostaCity.Electronics,
            4 => CostaRobberies.Sites[4].Point - new Vector3(0, 0, 1.8f),
            5 or 6 or 7 or 8 => CostaRobberies.Sites[site].Point + new Vector3(0, 0, 1.65f),
            _ => Vector3.positiveInfinity
        }) + Vector3.back * 4.5f;

        private void TickDispatch(float now)
        {
            if (dispatch != null && now >= dispatchEnds)
            {
                dispatch = null;
                PoliceDispatch = null;
                nextDispatch = now + 22;
            }
            if (dispatch == null && now >= nextDispatch && CountPolice() > 0)
            {
                dispatch = new Dispatch { active = true, site = UnityEngine.Random.Range(0, CostaRobberies.LegacySites), guard = UnityEngine.Random.value < .5f };
                PoliceDispatch = dispatch;
                dispatchEnds = now + 90;
            }
            foreach (Peer officer in peers)
            {
                if (!officer.Ready || !officer.Pose.playing || !officer.Pose.police)
                    continue;
                if (officer.Evidence > 0 && officer.Pose.vehicle < 0 && Near(officer.Pose.pos, PoliceSpawn, 5))
                {
                    if (Reward(officer,600 + officer.Evidence * 125))
                    {
                        officer.Evidence = 0;
                        SetNotice(officer,16);
                    }
                }
                if (dispatch == null || officer.Evidence > 0 || officer.Pose.vehicle >= 0
                    || (dispatch.guard && robbers[dispatch.site] != null)
                    || !Near(officer.Pose.pos, Entrance(dispatch.site), 6))
                {
                    officer.DispatchSince = -1;
                    continue;
                }
                if (officer.DispatchSince < 0)
                    officer.DispatchSince = now;
                if (now < officer.DispatchSince + (dispatch.guard ? 14 : 2))
                    continue;
                if (!Reward(officer,dispatch.guard ? 850 : 450))
                    continue;
                SetNotice(officer, 15);
                dispatch = null;
                PoliceDispatch = null;
                nextDispatch = now + 22;
                foreach (Peer peer in peers)
                    peer.DispatchSince = -1;
                break;
            }
        }

        internal bool TryActivity(out Vector3 point, out string title)
        {
            point = default;
            title = "";
            if (!Online)
                return false;
            if (!Local.police)
            {
                if (CrewActivity(out point, out title))
                    return true;
                if (Opportunity == null || Opportunity.falseAlarm || Bag.Count > 0)
                    return false;
                point = Entrance(Opportunity.site);
                title = L("Vulnerable store: faster collection · ", "Loja vulnerável: coleta mais rápida · ")
                    + CostaRobberies.Sites[Opportunity.site].Name;
                return true;
            }
            if (Evidence > 0)
            {
                point = PoliceSpawn;
                title = L("Deliver recovered items to the station", "Entregue os itens recuperados na delegacia");
                return true;
            }
            int alarm = Alarms == null ? -1 : Array.IndexOf(Alarms, true);
            if (alarm >= 0)
            {
                point = Entrance(alarm);
                title = L("Respond to alarm · ", "Atenda ao alarme · ") + CostaRobberies.Sites[alarm].Name;
                return true;
            }
            if (Opportunity?.falseAlarm == true)
            {
                point = Entrance(Opportunity.site);
                title = L("Check the reported alarm · ", "Verifique o alarme reportado · ") + CostaRobberies.Sites[Opportunity.site].Name;
                return true;
            }
            if (PoliceDispatch == null)
                return false;
            point = Entrance(PoliceDispatch.site);
            title = (PoliceDispatch.guard
                ? L("Protect the entrance for 14 s · ", "Proteja a entrada por 14 s · ")
                : L("Investigate the report · ", "Investigue a ocorrência · ")) + CostaRobberies.Sites[PoliceDispatch.site].Name;
            return true;
        }

        private Peer patrol;
        private int patrolRevision;
        private int patrulhaSuspeito;
        private float patrulhaConfirmarEm, patrulhaObservarEm;
        private Vector3 patrulhaDesvio;
        private CostaVigiaDeslocamento patrulhaVigia;

        private void TickPatrol(float now, float delta)
        {
            Peer suspect = null;
            int playing = 0;
            bool humanOfficer = false;
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || !peer.Pose.playing)
                    continue;
                playing++;
                humanOfficer |= peer.Pose.police;
                // Human officers can respond to the alarm during collection. The NPC pursues wanted players.
                if (!peer.Pose.police && now >= peer.HeldUntil && peer.Pose.wantedLevel > 0 && peer.Rastro.Ativo &&
                    peer.Rastro.Fase(now) != FaseProcura.Aviso
                    && (suspect == null || peer.Pose.wantedLevel > suspect.Pose.wantedLevel))
                    suspect = peer;
            }
            if (humanOfficer || playing == 0)
            {
                patrol = null;
                patrulhaSuspeito = 0;
                patrulhaConfirmarEm = patrulhaObservarEm = 0f;
                patrulhaVigia = default;
                patrulhaDesvio = Vector3.zero;
                return;
            }

            Vector3 rastro = suspect == null ? PoliceSpawn : suspect.Rastro.Ponto;
            int site = -1;
            if (suspect != null)
            {
                float closest = 30 * 30;
                for (int i = 0; i < robbers.Length; i++)
                {
                    float distance = (rastro - Entrance(i)).sqrMagnitude;
                    if (distance < closest)
                    {
                        closest = distance;
                        site = i;
                    }
                }
            }

            Vector3 response = site >= 0 ? Entrance(site) + Vector3.back * 12 : PoliceSpawn;
            if (patrol == null)
            {
                patrol = new Peer
                {
                    Pose = new Avatar
                    {
                        id = -1, name = "Patrulha NPC", police = true, playing = true, equipped = 0,
                        pos = PoliceSpawn, revision = ++patrolRevision
                    }
                };
            }
            Avatar avatar = patrol.Pose;

            int identidade = suspect?.Pose.id ?? 0;
            if (patrulhaSuspeito != identidade)
            {
                patrulhaSuspeito = identidade;
                patrulhaConfirmarEm = 0f;
                patrulhaVigia = default;
                patrulhaDesvio = Vector3.zero;
                if (suspect != null && site >= 0 && (avatar.pos - response).sqrMagnitude > 40f * 40f)
                    ReposicionarPatrulha(avatar, response);
            }
            if (suspect != null && now >= patrulhaObservarEm)
            {
                patrulhaObservarEm = now + .22f;
                bool sinal = TemSinalDeBusca(avatar, suspect.Pose);
                if (!sinal)
                    patrulhaConfirmarEm = 0f;
                else if (patrulhaConfirmarEm == 0f)
                    patrulhaConfirmarEm = now + PerfilProcurado.Para(suspect.Pose.wantedLevel).Reacao;
                else if (now >= patrulhaConfirmarEm)
                {
                    suspect.Rastro.Observar(suspect.Pose.pos, suspect.Pose.wantedLevel, now);
                    rastro = suspect.Rastro.Ponto;
                    patrulhaDesvio = Vector3.zero;
                }
            }

            if (suspect != null && patrulhaConfirmarEm > 0f && now >= patrulhaConfirmarEm &&
                ArrestTarget(patrol, suspect.Pose.id, now) != null)
            {
                patrulhaVigia = default;
                avatar.moving = avatar.running = false;
                BeginArrest(patrol, suspect.Pose.id, now);
                AdvanceArrest(patrol, now);
                return;
            }
            patrol.ArrestTarget = 0;
            avatar.arrestProgress = 0;

            Vector3 desired = rastro + patrulhaDesvio - avatar.pos;
            desired.y = 0;
            avatar.moving = avatar.running = false;
            var acao = patrulhaVigia.Atualizar(avatar.pos, desired.sqrMagnitude >= .25f, now);
            if (acao == AcaoDeNavegacao.Reposicionar && (avatar.pos - response).sqrMagnitude > 12f * 12f &&
                ReposicionarPatrulha(avatar, response))
            {
                patrulhaVigia = default;
                patrulhaDesvio = Vector3.zero;
                return;
            }
            if (acao != AcaoDeNavegacao.Nenhuma || suspect != null && desired.sqrMagnitude < .25f &&
                (suspect.Rastro.Fase(now) is FaseProcura.Busca or FaseProcura.Refugio))
            {
                patrulhaDesvio = patrulhaDesvio.x > 0 ? new Vector3(-4f, 0, 2f) : new Vector3(4f, 0, -2f);
                desired = rastro + patrulhaDesvio - avatar.pos;
                desired.y = 0;
            }
            if (desired.sqrMagnitude < .25f || delta <= 0)
                return;
            float angle = Mathf.Atan2(desired.x, desired.z) * Mathf.Rad2Deg;
            float travel = Mathf.Min(desired.magnitude, Mathf.Min(delta, .1f) * (suspect == null ? 2.1f : 4.3f));
            for (int i = 0; i < 5; i++)
            {
                float offset = i == 0 ? 0 : ((i + 1) / 2) * 34 * (i % 2 == 0 ? -1 : 1);
                Vector3 direction = Quaternion.Euler(0, angle + offset, 0) * Vector3.forward;
                Vector3 next = avatar.pos + direction * travel;
                if (!Supported(next) || Physics.SphereCast(avatar.pos + Vector3.up * .86f, .34f,
                    direction, out _, Mathf.Max(travel, .6f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                avatar.pos = next;
                avatar.yaw = angle + offset;
                avatar.moving = true;
                avatar.running = suspect != null;
                break;
            }
        }

        private bool ReposicionarPatrulha(Avatar avatar, Vector3 ponto)
        {
            if (!Supported(ponto))
                return false;
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing &&
                    (Near(peer.Pose.pos, ponto, 22f) || Near(peer.Pose.pos, avatar.pos, 24f) ||
                    Near(peer.Pose.pos, ponto, 52f) && ClearArrestLine(peer.Pose.pos, ponto) ||
                    Near(peer.Pose.pos, avatar.pos, 52f) && ClearArrestLine(peer.Pose.pos, avatar.pos)))
                    return false;
            avatar.pos = ponto;
            avatar.revision = ++patrolRevision;
            return true;
        }

        private void ResetActivities()
        {
            dispatch = PoliceDispatch = null;
            patrol = null;
            patrolRevision = 0;
            patrulhaSuspeito = 0;
            patrulhaConfirmarEm = patrulhaObservarEm = 0f;
            patrulhaVigia = default;
            patrulhaDesvio = Vector3.zero;
            nextDispatch = dispatchEnds = 0;
            Evidence = 0;
            Array.Clear(crews, 0, crews.Length);
            CrewTask = null;
            availableCrewSlots = null;
            opportunity = Opportunity = null;
            nextOpportunity = opportunityEnds = 0;
            nextFalseAlarm = true;
        }
    }
}
