using System.Collections.Generic;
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
            internal StreetWalk Path;
            internal Vector3 Target;
            internal float PauseUntil;
            internal float PauseStarted;
            internal int IdleVariation;
            internal int Number;
            internal float Speed;
            internal float PanicUntil;
            internal float NextObstacleCheck;
            internal float ReusableAt;
            internal bool Active;
        }

        private readonly struct StreetWalk
        {
            internal readonly Vector3 A, B;

            internal StreetWalk(Vector3 a, Vector3 b)
            {
                A = a;
                B = b;
            }

            internal Vector3 Point(float t) => Vector3.Lerp(A, B, t);
        }

        internal enum EventType { StreetFair, CarMeet, LostPackage, MysteryMerchant, NightParty }

        private const float SpawnMin = 18f, SpawnRadius = 50f, RetireRadius = 65f;
        private readonly Citizen[] citizens;
        private readonly bool constrained;
        private int spawnCursor;
        private float framePressure;
        private readonly Transform root;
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

        private const int SpawnSamples = 4, SpawnCellSize = 32;
        private static readonly StreetWalk[] Paths = BuildPaths();
        private static readonly Dictionary<Vector2Int,List<int>> SpawnGrid = BuildSpawnGrid();
        private readonly List<int> samplesNearViewer = new(160);
        private Vector2Int spawnViewerCell = new(int.MinValue, int.MinValue);

        private static Vector2Int SpawnCell(Vector3 p) =>
            new(Mathf.FloorToInt(p.x / SpawnCellSize), Mathf.FloorToInt(p.z / SpawnCellSize));

        private static Dictionary<Vector2Int,List<int>> BuildSpawnGrid()
        {
            var cells = new Dictionary<Vector2Int,List<int>>();
            for (int i = 0; i < Paths.Length * SpawnSamples; i++)
            {
                Vector2Int key = SpawnCell(Paths[i / SpawnSamples].Point(.13f + (i % SpawnSamples) * .245f));
                if (!cells.TryGetValue(key, out List<int> samples))
                    cells.Add(key, samples = new List<int>());
                samples.Add(i);
            }
            return cells;
        }

        private void AtualizarAmostrasDePedestres(Vector3 viewer)
        {
            Vector2Int cell = SpawnCell(viewer);
            if (cell == spawnViewerCell) return;
            spawnViewerCell = cell;
            samplesNearViewer.Clear();
            int span = Mathf.CeilToInt(SpawnRadius / SpawnCellSize);
            for (int y = -span; y <= span; y++)
                for (int x = -span; x <= span; x++)
                    if (SpawnGrid.TryGetValue(new Vector2Int(cell.x + x, cell.y + y), out List<int> samples))
                        samplesNearViewer.AddRange(samples);
            spawnCursor = samplesNearViewer.Count > 0 ? spawnCursor % samplesNearViewer.Count : 0;
        }

        private static StreetWalk[] BuildPaths()
        {
            // Match the actual sidewalk geometry in CostaCity, including the breaks around
            // intersections/highway. Each pedestrian stays within one continuous sidewalk.
            var result = new System.Collections.Generic.List<StreetWalk>(78);
            float[] starts = { -147f, -118f, -74f, -25f, 23f };
            float[] ends = { -128f, -84f, -35f, 13f, 71f };
            foreach (float z in CostaCity.CrossStreets)
                for (int s = 0; s < starts.Length; s++)
                    for (int side = -1; side <= 1; side += 2)
                        result.Add(new StreetWalk(new Vector3(starts[s] + 1.25f, .10f, z + side * 5.6f),
                            new Vector3(ends[s] - 1.25f, .10f, z + side * 5.6f)));

            foreach (float x in CostaCity.Avenues)
            {
                if (Mathf.Abs(x - CostaCity.HighwayX) <= 1f)
                    continue;
                for (int block = 0; block < 3; block++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float center = 52.5f + block * 47f;
                        result.Add(new StreetWalk(new Vector3(x + side * 5.8f, .10f, center - 15f),
                            new Vector3(x + side * 5.8f, .10f, center + 15f)));
                    }
            }

            foreach (CostaCity.District city in CostaCity.Districts)
                for (int side = -1; side <= 1; side += 2)
                {
                    float z = city.Center + side * 7.4f;
                    result.Add(new StreetWalk(new Vector3(city.Area.xMin + 3.25f, .08f, z),
                        new Vector3(CostaCity.HighwayArea.xMin - 2f, .08f, z)));
                    result.Add(new StreetWalk(new Vector3(CostaCity.HighwayArea.xMax + 2f, .08f, z),
                        new Vector3(city.Area.xMax - 3.25f, .08f, z)));
                }
            return result.ToArray();
        }

        internal CostaLivingWorld(HarborBlockout art, Transform parent)
        {
            bool mobile = Application.isMobilePlatform;
            bool xbox = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            constrained = mobile || xbox;
            citizens = new Citizen[mobile ? 12 : xbox ? 16 : 22];
            root = new GameObject("Living urban population").transform;
            root.SetParent(parent, false);

            for (int i = 0; i < citizens.Length; i++)
            {
                HarborCharacter body = art.Person($"Citizen {i + 1}", root, Vector3.zero, Color.white);
                var lookTexture = Resources.Load<Texture2D>($"Harbor/Wardrobe/look-{(i % 20) + 1}");
                if (lookTexture != null) body.WearTexture(lookTexture);
                CostaNpcReactions reactions = CostaNpcReactions.Attach(body.Root.gameObject, body, 55f,
                    Random.Range(0.15f, 0.75f), canDropCash: true);
                body.Root.gameObject.SetActive(false);
                citizens[i] = new Citizen
                {
                    Body = body,
                    Reactions = reactions,
                    Number = i,
                    Speed = Random.Range(1.35f, 1.95f)
                };
            }

            eventProp = art.Box("Dynamic event crate", Vector3.zero, new Vector3(1.1f, 0.7f, 1.1f),
                new Color(0.84f, 0.56f, 0.96f), solid: false, bake: false);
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
                    c.Target = (c.Path.A - origin).sqrMagnitude > (c.Path.B - origin).sqrMagnitude
                        ? c.Path.A : c.Path.B;
                    c.NextObstacleCheck = 0f;
                }
            }
        }

        internal void Update(Vector3 viewer, float hour, bool dangerActive)
        {
            using var profiling = PedestriansMarker.Auto();
            float dt = Time.deltaTime;
            float now = Time.time;
            framePressure = CostaPressaoDeQuadro.Atualizar(framePressure, Time.unscaledDeltaTime, dt);
            if (now >= nextPoolCheck)
            {
                nextPoolCheck = now + (constrained ? .42f : .3f);
                RefreshPopulation(viewer, hour, now);
            }

            for (int i = 0; i < citizens.Length; i++)
            {
                Citizen c = citizens[i];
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
                    c.Target = NextOnSidewalk(c, pos);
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
                            c.Target = NextOnSidewalk(c, pos);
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

        private void RefreshPopulation(Vector3 viewer, float hour, float now)
        {
            int target = citizens.Length - (hour >= 20f || hour < 6f ? (constrained ? 4 : 7) : 0)
                - (framePressure > .8f ? 3 : 0);
            int active = 0;
            foreach (Citizen c in citizens)
                if (c.Active)
                    active++;
            foreach (Citizen c in citizens)
            {
                if (!c.Active)
                    continue;
                if (!c.Body.Root.gameObject.activeSelf)
                {
                    c.Active = false;
                    c.ReusableAt = now + 10f;
                    active--;
                    continue;
                }
                float d = (c.Body.Root.position - viewer).sqrMagnitude;
                if (d > RetireRadius * RetireRadius || (active > target && d > SpawnRadius * SpawnRadius))
                {
                    c.Active = false;
                    c.Body.Root.gameObject.SetActive(false);
                    active--;
                }
            }

            // At most one entrant per update, small batches of checks, and distance hysteresis.
            for (int i = 0; i < citizens.Length && active < target; i++)
                if (!citizens[i].Active && now >= citizens[i].ReusableAt)
                {
                    TrySpawnCitizen(citizens[i], viewer, now);
                    break;
                }
        }

        private static int PassoDeAmostra(int quantidade)
        {
            // When it divides the sample space, step 17 would loop through 1/17 of it.
            return quantidade % 17 == 0 ? 1 : 17;
        }

        private bool TrySpawnCitizen(Citizen c, Vector3 viewer, float now)
        {
            AtualizarAmostrasDePedestres(viewer);
            int total = samplesNearViewer.Count;
            if (total == 0) return false;
            int stride = PassoDeAmostra(total);
            for (int attempt = 0; attempt < Mathf.Min(80, total); attempt++)
            {
                int sample = samplesNearViewer[spawnCursor];
                spawnCursor = (spawnCursor + stride) % total;
                StreetWalk path = Paths[sample / SpawnSamples];
                Vector3 spot = path.Point(.13f + (sample % SpawnSamples) * .245f);
                float distance = (spot - viewer).sqrMagnitude;
                if (distance < SpawnMin * SpawnMin || distance > SpawnRadius * SpawnRadius)
                    continue;
                bool spaced = true;
                foreach (Citizen other in citizens)
                    if (other.Active && (other.Body.Root.position - spot).sqrMagnitude < 3f * 3f)
                    {
                        spaced = false;
                        break;
                    }
                if (!spaced || !Physics.Raycast(spot + Vector3.up * .5f, Vector3.down, .95f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || Physics.CheckCapsule(spot + Vector3.up * .45f, spot + Vector3.up * 1.45f, .32f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                c.Path = path;
                c.Target = NextOnSidewalk(c, spot);
                Vector3 heading = c.Target - spot;
                c.Reactions?.ResetState();
                c.Body.Root.SetPositionAndRotation(spot, Quaternion.LookRotation(heading));
                c.NextObstacleCheck = now;
                c.PauseStarted = now;
                c.PauseUntil = now + (c.Number % 7) * .19f;
                c.PanicUntil = 0;
                c.Active = true;
                c.Body.Root.gameObject.SetActive(true);
                return true;
            }
            return false;
        }

        private static Vector3 NextOnSidewalk(Citizen citizen, Vector3 from)
        {
            float t = Random.Range(.07f, .93f);
            Vector3 point = citizen.Path.Point(t);
            if ((point - from).sqrMagnitude > 2f * 2f)
                return point;
            return (citizen.Path.A - from).sqrMagnitude > (citizen.Path.B - from).sqrMagnitude
                ? citizen.Path.A : citizen.Path.B;
        }

        internal void HidePopulation()
        {
            // These pedestrians only exist in the solo simulation and must not
            // leave local-only colliders behind when joining a synchronized world.
            foreach (Citizen c in citizens)
            {
                if (!c.Active)
                    continue;
                c.Active = false;
                c.Body.Root.gameObject.SetActive(false);
            }
            nextPoolCheck = 0f;
            framePressure = 0f;
            if (ActiveEventPoint.HasValue)
                ClearEvent(Time.time);
        }

        internal static float ObstacleInterval(float distanceSquared, bool urgent)
            => urgent || distanceSquared < 30f * 30f ? .22f :
                distanceSquared < 45f * 45f ? .40f : .62f;

        private void UpdateDynamicEvents(Vector3 viewer, float hour, float now)
        {
            if (ActiveEventPoint.HasValue && now >= eventEndsAt)
                ClearEvent(now);

            if (!ActiveEventPoint.HasValue && now >= nextEventAt && !SpawnOrganicEvent(viewer, hour, now))
                nextEventAt = now + 8f;
        }

        private bool SpawnOrganicEvent(Vector3 viewer, float hour, float now)
        {
            Vector3 chosen = default;
            int nearby = 0;
            foreach (Vector3 site in EventSites)
            {
                float distance = (site - viewer).sqrMagnitude;
                if (distance < 35f * 35f || distance > 175f * 175f)
                    continue;
                if (!Physics.Raycast(site + Vector3.up * .8f, Vector3.down, out RaycastHit ground,
                    1.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || ground.normal.y < .67f)
                    continue;
                if (Physics.CheckBox(ground.point + Vector3.up * .45f, new Vector3(.57f, .38f, .57f),
                    Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                if (Random.Range(0, ++nearby) == 0)
                    chosen = ground.point;
            }
            if (nearby == 0)
                return false;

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
            return true;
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
            ClearEvent(Time.time);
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

        private void ClearEvent(float now)
        {
            ActiveEventPoint = null;
            ActiveEventTitle = "";
            eventEndsAt = 0f;
            nextEventAt = now + 55f;
            eventProp.SetActive(false);
        }
    }
}
