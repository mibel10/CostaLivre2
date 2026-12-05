using Unity.Profiling;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    /// <summary>
    /// Proximity-pooled living urban pedestrians and organic dynamic world events.
    /// </summary>
    internal sealed class CostaLivingWorld
    {
        private static readonly ProfilerMarker PedestriansMarker = new("Costa.City.Pedestrians");
        private sealed class Citizen
        {
            internal HarborCharacter Body;
            internal CostaNpcReactions Reactions;
            internal Vector3 Home;
            internal Vector3 Target;
            internal float PauseUntil;
            internal float PauseStarted;
            internal int IdleVariation;
            internal int Number;
            internal float Speed;
            internal float PanicUntil;
            internal float NextObstacleCheck;
            internal bool Active;
        }

        internal enum EventType { StreetFair, CarMeet, LostPackage, MysteryMerchant, NightParty }

        private readonly Citizen[] citizens = new Citizen[24];
        private readonly Transform root;
        private readonly HarborBlockout art;
        private float nextPoolCheck;
        private float nextEventAt = 18f;
        private float eventEndsAt;
        private GameObject eventProp;
        private static readonly Vector3[] EventSites =
        {
            new(-56f, 0f, 41f), new(42f, 0f, 106f), new(-25f, 0f, 145f),
            new(14f, 0f, CostaCity.Districts[0].Center - 14f),
            new(14f, 0f, CostaCity.Districts[1].Center - 14f),
            new(14f, 0f, CostaCity.Districts[2].Center - 14f)
        };

        internal Vector3? ActiveEventPoint { get; private set; }
        internal string ActiveEventTitle { get; private set; } = "";
        internal EventType CurrentEvent { get; private set; }
        internal bool EventClaimed { get; private set; }

        private static readonly Vector3[] Anchors =
        {
            new(-52f, 0f, 44f), new(-34f, 0f, 52f), new(-14f, 0f, 44f), new(8f, 0f, 46f),
            new(40f, 0f, 96f), new(46f, 0f, 114f), new(-94f, 0f, 82f), new(-58f, 0f, 88f),
            new(-66f, 0f, CostaCity.Districts[0].Center - 12f), new(10f, 0f, CostaCity.Districts[0].Center + 12f),
            new(-66f, 0f, CostaCity.Districts[1].Center - 12f), new(12f, 0f, CostaCity.Districts[1].Center + 12f),
            new(-66f, 0f, CostaCity.Districts[2].Center - 12f), new(12f, 0f, CostaCity.Districts[2].Center + 12f),
            new(-24f, 0f, 34f), new(-74f, 0f, 36f), new(-110f, 0f, 64f), new(22f, 0f, 86f),
            new(-42f, 0f, 118f), new(14f, 0f, 134f), new(-84f, 0f, 128f), new(-16f, 0f, 128f),
            new(-34f, 0f, CostaCity.Districts[0].Center + 12f), new(-34f, 0f, CostaCity.Districts[2].Center - 12f)
        };

        internal CostaLivingWorld(HarborBlockout art, Transform parent)
        {
            this.art = art;
            root = new GameObject("Living urban population").transform;
            root.SetParent(parent, false);

            for (int i = 0; i < citizens.Length; i++)
            {
                Vector3 home = Anchors[i % Anchors.Length];
                HarborCharacter body = art.Person($"Citizen {i + 1}", root, home, Color.white);
                var lookTexture = Resources.Load<Texture2D>($"Harbor/Wardrobe/look-{(i % 20) + 1}");
        if (lookTexture != null) body.WearTexture(lookTexture);
                CostaNpcReactions reactions = CostaNpcReactions.Attach(body.Root.gameObject, body, 55f,
                    Random.Range(0.15f, 0.75f), canDropCash: true);
                body.Root.gameObject.SetActive(false);
                citizens[i] = new Citizen
                {
                    Body = body,
                    Reactions = reactions,
                    Home = home,
                    Number = i,
                    Target = home + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f)),
                    Speed = Random.Range(1.35f, 1.95f)
                };
            }

            eventProp = art.Box("Dynamic event crate", Vector3.zero, new Vector3(1.1f, 0.7f, 1.1f),
                new Color(0.84f, 0.56f, 0.96f), true);
            eventProp.SetActive(false);
        }

        internal void BindCallbacks(System.Func<int, bool> onCashDropped, System.Action onPoliceCalled)
        {
            for (int i = 0; i < citizens.Length; i++)
            {
                if (citizens[i].Reactions == null)
                    continue;
                citizens[i].Reactions.OnCashDropped = onCashDropped;
                citizens[i].Reactions.OnPoliceCalled = onPoliceCalled;
            }
        }

        internal void AlertDanger(Vector3 origin, float radius)
        {
            float rSq = radius * radius;
            for (int i = 0; i < citizens.Length; i++)
            {
                Citizen c = citizens[i];
                if (!c.Active)
                    continue;
                Vector3 delta = c.Body.Root.position - origin;
                if (delta.sqrMagnitude <= rSq)
                {
                    c.PanicUntil = Time.time + 7f;
                    Vector3 away = delta.sqrMagnitude > 0.1f ? delta.normalized : Vector3.forward;
                    c.Target = c.Body.Root.position + away * 22f;
                    c.NextObstacleCheck = 0f;
                }
            }
        }

        internal void Update(Vector3 viewer, float hour, bool dangerActive)
        {
            using var profiling = PedestriansMarker.Auto();
            float dt = Time.deltaTime;
            float now = Time.time;
            bool checkPool = now >= nextPoolCheck;
            if (checkPool)
                nextPoolCheck = now + 0.45f;

            bool night = hour >= 20f || hour < 6f;

            for (int i = 0; i < citizens.Length; i++)
            {
                Citizen c = citizens[i];
                if (checkPool)
                {
                    float distSq = (viewer - c.Home).sqrMagnitude;
                    bool shouldShow = distSq < 54f * 54f && (!night || i % 2 == 0);
                    if (c.Active != shouldShow)
                    {
                        c.Active = shouldShow;
                        c.Body.Root.gameObject.SetActive(shouldShow);
                        if (shouldShow)
                        {
                            c.Body.Root.position = c.Home;
                            c.NextObstacleCheck = now;
                            c.Reactions?.ResetState();
                            c.PauseStarted = now;
                            c.PauseUntil = now + (c.Number % 7) * .23f;
                        }
                    }
                }
                if (!c.Active || (c.Reactions != null && (!c.Reactions.Alive || c.Reactions.IsLaunched)))
                    continue;
                if (c.Reactions != null && c.Reactions.IsIntimidated)
                {
                    c.Body.AnimateDistance(HarborCharacter.Motion.Idle, (c.Body.Root.position - viewer).sqrMagnitude);
                    continue;
                }

                Vector3 pos = c.Body.Root.position;
                float viewerDistSq = (pos - viewer).sqrMagnitude;
                if (dangerActive && viewerDistSq < 24f * 24f)
                    c.PanicUntil = Mathf.Max(c.PanicUntil, now + 3.5f);

                bool panicking = now < c.PanicUntil;
                if (!panicking && now < c.PauseUntil)
                {
                    c.Body.AnimateDistance(HarborCharacter.Motion.Idle, viewerDistSq);
                    if (viewerDistSq < 18f * 18f)
                        c.Body.PausaDePedestre(c.IdleVariation, now - c.PauseStarted, c.PauseUntil - c.PauseStarted);
                    continue;
                }

                Vector3 toTarget = c.Target - pos;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude < 0.4f)
                {
                    c.PauseStarted = now;
                    // Some people stop briefly, others look around. Each rotates its choices
                    // without sharing a scene-wide gesture timer.
                    c.IdleVariation = (c.IdleVariation + 1 + c.Number % 3) % 5;
                    c.PauseUntil = now + (c.IdleVariation == 0 ? Random.Range(.55f, 1.25f) :
                        c.IdleVariation == 4 ? Random.Range(3.7f, 6.3f) : Random.Range(1.5f, 3.8f));
                    c.Target = c.Home + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
                    c.NextObstacleCheck = 0f;
                    c.Body.AnimateDistance(HarborCharacter.Motion.Idle, viewerDistSq);
                }
                else
                {
                    float spd = panicking ? 4.8f : c.Speed;
                    float distanciaAoDestino = toTarget.magnitude;
                    Vector3 dir = toTarget / distanciaAoDestino;
                    float travel = Mathf.Min(spd * dt, distanciaAoDestino);
                    float intervalo = ObstacleInterval(viewerDistSq, panicking);
                    // Switching from far to near or entering panic immediately restores
                    // the short sampling cadence, even if a long interval was pending.
                    if (now >= c.NextObstacleCheck || c.NextObstacleCheck - now > intervalo)
                    {
                        c.NextObstacleCheck = now + intervalo;
                        float alcance = Mathf.Max(travel + .14f, .85f);
                        if (intervalo > .22f)
                            alcance = Mathf.Max(alcance, Mathf.Min(distanciaAoDestino, spd * intervalo) + .22f);
                        if (Physics.SphereCast(pos + Vector3.up * .8f, .24f, dir, out _, alcance,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        {
                            c.Target = c.Home + new Vector3(Random.Range(-10f, 10f), 0f, Random.Range(-10f, 10f));
                            c.PauseStarted = now;
                            c.PauseUntil = now + .4f;
                            c.Body.AnimateDistance(HarborCharacter.Motion.Idle, viewerDistSq);
                            continue;
                        }
                    }
                    c.Body.Root.position = pos + dir * travel;
                    c.Body.Root.rotation = Quaternion.RotateTowards(
                        c.Body.Root.rotation, Quaternion.LookRotation(dir), dt * 320f);
                    c.Body.AnimateDistance(panicking ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Walk,
                        viewerDistSq, panicking ? 1.1f : 0.72f);
                }
            }

            UpdateDynamicEvents(viewer, hour, now);
        }

        internal static float ObstacleInterval(float distanceSquared, bool urgent)
            => urgent || distanceSquared < 30f * 30f ? .22f :
                distanceSquared < 45f * 45f ? .40f : .62f;

        private void UpdateDynamicEvents(Vector3 viewer, float hour, float now)
        {
            if (ActiveEventPoint.HasValue && now >= eventEndsAt)
                ClearEvent();

            if (!ActiveEventPoint.HasValue && now >= nextEventAt)
            {
                SpawnOrganicEvent(viewer, hour, now);
                nextEventAt = now + 55f;
            }
        }

        private void SpawnOrganicEvent(Vector3 viewer, float hour, float now)
        {
            Vector3 chosen = EventSites[0];
            int nearby = 0;
            float nearest = float.PositiveInfinity;
            foreach (Vector3 site in EventSites)
            {
                float distance = (site - viewer).sqrMagnitude;
                if (nearby == 0 && distance < nearest)
                {
                    nearest = distance;
                    chosen = site;
                }
                if (distance >= 35f * 35f && distance <= 175f * 175f && Random.Range(0, ++nearby) == 0)
                    chosen = site;
            }

            bool night = hour >= 20f || hour < 5f;
            CurrentEvent = night ? EventType.NightParty : (EventType)Random.Range(0, 4);
            ActiveEventPoint = chosen;
            EventClaimed = false;
            eventEndsAt = now + 75f;
            ActiveEventTitle = CurrentEvent switch
            {
                EventType.StreetFair => L("Street Market Pop-up", "Feira Relâmpago"),
                EventType.CarMeet => L("Underground Car Meet", "Encontro Automotivo"),
                EventType.LostPackage => L("Lost Courier Crate", "Caixa de Carga Perdida"),
                EventType.MysteryMerchant => L("Mystery Merchant", "Comerciante Misterioso"),
                _ => L("Late Night Block Party", "Festa de Rua Noturna")
            };

            eventProp.transform.position = chosen + Vector3.up * 0.35f;
            eventProp.SetActive(true);
        }

        internal bool TryClaimEvent(Vector3 playerPos, System.Func<int, string, bool> claim)
        {
            if (!ActiveEventPoint.HasValue || EventClaimed)
                return false;
            if ((playerPos - ActiveEventPoint.Value).sqrMagnitude > 2.8f * 2.8f)
                return false;

            int cashReward = CurrentEvent switch
            {
                EventType.LostPackage => 450,
                EventType.MysteryMerchant => 320,
                EventType.CarMeet => 400,
                _ => 280
            };
            if (!claim(cashReward, $"{ActiveEventTitle}: +${cashReward}"))
                return true;
            EventClaimed = true;
            ClearEvent();
            return true;
        }

        internal void Release()
        {
            foreach (Citizen citizen in citizens)
                citizen.Body?.Release();
        }

        internal string EventPrompt(Vector3 playerPos, string useKey)
        {
            if (!ActiveEventPoint.HasValue || EventClaimed)
                return "";
            if ((playerPos - ActiveEventPoint.Value).sqrMagnitude > 2.8f * 2.8f)
                return "";
            return $"{useKey} {ActiveEventTitle}";
        }

        private void ClearEvent()
        {
            ActiveEventPoint = null;
            ActiveEventTitle = "";
            eventProp.SetActive(false);
        }
    }
}
