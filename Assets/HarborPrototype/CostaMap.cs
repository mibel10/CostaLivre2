using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed class CostaMap
    {
        private enum Kind { Landmark, Shop, Robbery, Home, Safehouse, Vendor, Parkour, Police, Travessia }
        private enum Filtro { Todos, Servicos, Provas, Travessias }
        private const string ChaveFiltro = "CostaMapaFiltro";
        private Filtro filtro = (Filtro)Mathf.Clamp(PlayerPrefs.GetInt(ChaveFiltro, 0), 0, (int)Filtro.Travessias);

        private readonly struct Pin
        {
            internal readonly Vector3 Position;
            internal readonly Kind Type;
            private readonly string en;
            private readonly string pt;

            internal string Title => L(en, pt);

            internal Pin(CostaParkourCourses.Course course)
                : this(course.Start, Kind.Parkour, course.English, course.Portuguese) { }

            internal Pin(Vector3 position, Kind kind, string en, string pt)
            {
                Position = position;
                Type = kind;
                this.en = en;
                this.pt = pt;
            }
        }

        private readonly struct Projection
        {
            private readonly Vector2 center;
            private readonly Vector2 origin;
            private readonly float scale;

            internal Projection(Vector2 center, Vector2 size, float scale)
            {
                this.center = center;
                origin = size * 0.5f;
                this.scale = scale;
            }

            internal Vector2 Point(float x, float z) => origin + new Vector2(x - center.x, center.y - z) * scale;
            internal Vector2 Point(Vector3 point) => Point(point.x, point.z);
            internal Vector3 World(Vector2 point)
            {
                Vector2 relative = (point - origin) / scale;
                return new Vector3(center.x + relative.x, 0, center.y - relative.y);
            }

            internal Rect Area(Rect world)
            {
                Vector2 corner = Point(world.xMin, world.yMax);
                return new Rect(corner.x, corner.y, world.width * scale, world.height * scale);
            }
        }

        private static readonly Color Water = new(0.09f, 0.15f, 0.19f);
        private static readonly Color Land = new(0.16f, 0.21f, 0.23f);
        private static readonly Color Grid = new(0.23f, 0.30f, 0.32f, 0.55f);
        private static readonly Color Street = new(0.31f, 0.37f, 0.38f);
        private static readonly Color Buildings = new(0.23f, 0.28f, 0.28f);
        private static readonly Color Text = new(0.89f, 0.91f, 0.87f);
        private static readonly Color Muted = new(0.67f, 0.73f, 0.72f);
        private static readonly Color Frame = new(0.055f, 0.077f, 0.088f, 0.95f);
        private static readonly Color Accent = new(0.92f, 0.66f, 0.39f);
        private static readonly Color Route = new(0.40f, 0.86f, 0.86f);
        private static readonly Vector2 Overview = new(-37f, 361f);
        private static readonly Pin[] Points =
        {
            new(CostaRobberies.Sites[0].Point, Kind.Robbery, "Grand Hotel", "Grand Hotel"),
            new(CostaRobberies.Sites[2].Point, Kind.Robbery, "Áurea Jeweler", "Joalheria Áurea"),
            new(CostaRobberies.Sites[1].Point, Kind.Robbery, "Santa Luz Museum", "Museu de Santa Luz"),
            new(CostaRobberies.Sites[3].Point, Kind.Robbery, "Electronics store", "Loja de informática"),
            new(CostaRobberies.Sites[4].Point, Kind.Robbery, "Praça Café", "Café da Praça"),
            new(CostaRobberies.Sites[5].Point, Kind.Robbery, "North Coast Gas Station", "Posto Costa Norte"),
            new(CostaRobberies.Sites[6].Point, Kind.Robbery, "Central Pharmacy", "Farmácia Central"),
            new(CostaRobberies.Sites[7].Point, Kind.Robbery, "Calado Lottery", "Lotérica Calado"),
            new(CostaRobberies.Sites[8].Point, Kind.Robbery, "Vice Restaurant", "Restaurante Vice"),
            new(CostaCity.GunCounter, Kind.Shop, "Gun shop", "Loja de armas"),
            new(CostaCity.Station, Kind.Police, "Police station", "Delegacia"),
            new(CostaCity.ParkGate, Kind.Landmark, "Mirante Park", "Parque Mirante"),
            new(HarborBlockout.Safehouse, Kind.Safehouse, "Safehouse", "Esconderijo"),
            new(CostaCity.Estate[0], Kind.Home, "Vila 01", "Vila 01"),
            new(CostaCity.Estate[1], Kind.Home, "Vila 02", "Vila 02"),
            new(CostaCity.Estate[2], Kind.Home, "Vila 03", "Vila 03"),
            new(CostaStealthHeist.NewHouseCenters[0], Kind.Home, "Mirante Residence", "Casa Mirante"),
            new(CostaStealthHeist.NewHouseCenters[1], Kind.Home, "Coral Residence", "Residência Coral"),
            new(CostaStealthHeist.NewHouseCenters[2], Kind.Home, "Calado Mansion", "Mansão Calado"),
            new(CostaCity.Vendors[0], Kind.Vendor, "Loot exchange 01", "Posto de venda 01"),
            new(CostaCity.Vendors[1], Kind.Vendor, "Loot exchange 02", "Posto de venda 02"),
            new(CostaInteriorPlan.Cafe + Vector3.back*2, Kind.Landmark, "Praça Café", "Café da Praça"),
            new(CostaInteriorPlan.Hospital.Entrance, Kind.Landmark, "Coastal Hospital", "Hospital Costeiro"),
            new(CostaInteriorPlan.Office.Entrance, Kind.Landmark, "Technology Centre", "Centro Tecnológico"),
            new(CostaInteriorPlan.Apartment.Entrance, Kind.Home, "Mirante Apartments", "Apartamentos Mirante"),
            new(CostaInteriorPlan.Garage.Entrance, Kind.Landmark, "Quay Garage", "Garagem do Cais"),
            new(new Vector3(CostaCity.HighwayX, 0, CostaCity.Districts[0].Center), Kind.Landmark, "Calado City", "Calado City"),
            new(new Vector3(CostaCity.HighwayX, 0, CostaCity.Districts[1].Center), Kind.Landmark, "Antutu City", "Antutu City"),
            new(new Vector3(CostaCity.HighwayX, 0, CostaCity.Districts[2].Center), Kind.Landmark, "Vice City", "Vice City"),
            new(new Vector3(-42f, 0f, 35.4f), Kind.Shop, "Santa Luz Market", "Empório Santa Luz"),
            new(new Vector3(-69f, 0f, CostaCity.Districts[0].Center - 17.6f), Kind.Shop, "Calado Diner", "Restaurante Calado"),
            new(new Vector3(31f, 0f, 102f), Kind.Landmark, "Iron & Sea Gym", "Academia Ferro & Mar"),
            new(new Vector3(60f, 0f, 108f), Kind.Landmark, "Basketball Court", "Quadra de Basquete"),
            new(new Vector3(24.2f, 0f, 16f), Kind.Landmark, "Quay Fishing", "Pesca no Cais"),
            new(new Vector3(-20f, 0f, CostaCity.Districts[0].Center - 8.2f), Kind.Landmark, "Drift Trial", "Desafio de Drift"),
            new(new Vector3(-42f, 0f, CostaCity.Districts[1].Center - 8.2f), Kind.Landmark, "Street Race", "Corrida de Rua"),
            new(new Vector3(18f, 0f, CostaCity.Districts[1].Center + 13f), Kind.Shop, "Antutu Tuners", "Tunagem Antutu"),
            new(CostaBuildTuning.CityWorkshop, Kind.Shop, "Coastal Workshop", "Oficina Costeira"),
            new(CostaSideJobs.TaxiStand, Kind.Landmark, "Taxi / App Stand", "Ponto de Táxi / App"),
            new(CostaSideJobs.DeliveryHub, Kind.Landmark, "Fast Delivery Hub", "Central de Entregas"),
            new(CostaDealership.SantaLuzShowroom, Kind.Shop, "Costa Motors", "Concessionária Costa Motors"),
            new(new Vector3(14f, 0f, CostaCity.Districts[2].Center + 12f), Kind.Shop, "Neon Arcade", "Arcade Neon"),
            new(new Vector3(-72f, 0f, CostaCity.Districts[2].Center - 14f), Kind.Landmark, "Vice Nights Club", "Boate Vice Nights"),
            new(CostaParkourCourses.All[0]), new(CostaParkourCourses.All[1]),
            new(CostaParkourCourses.All[2]), new(CostaParkourCourses.All[3]),
            new(CostaParkourCourses.All[4]), new(CostaParkourCourses.All[5]),
            new(CostaArquipelago.Porto, Kind.Travessia, "Santa Luz marina", "Marina de Santa Luz"),
            new(CostaArquipelago.Atracadouro, Kind.Travessia, "Heron Island dock", "Atracadouro da Ilha das Garças"),
            new(CostaArquipelago.Vila, Kind.Travessia, "Heron Island village", "Vila da Ilha das Garças"),
            new(CostaSede.Clube, Kind.Landmark, "Waterfront clubhouse", "Sede do Clube da Orla"),
            new(CostaSede.Boteco, Kind.Landmark, "Waterfront bar", "Boteco da Orla"),
            new(CostaComercio.Pontos[0], Kind.Shop, "Waterfront snack bar", "Lanchonete da Orla"),
            new(CostaComercio.Pontos[1], Kind.Shop, "Lookout market", "Mercado do Mirante"),
            new(CostaComercio.Pontos[2], Kind.Shop, "Heron Island stall", "Banca das Garças"),
            new(CostaInvestigacao.Arquivo, Kind.Landmark, "Waterfront archive", "Arquivo da Orla"),
            new(CostaBanda.Locais[1], Kind.Landmark, "Waterfront square", "Praça da Orla"),
            new(CostaBanda.Locais[2], Kind.Landmark, "Lookout stage", "Palco do Mirante")
        };

        private readonly IReadOnlyList<Rect> buildings;
        private Texture2D mapBase;
        private Texture2D pinTexture, ringTexture, arrowTexture, objectiveTexture;
        private Texture2D[] kindIcons;
        private Vector2 mapCenter = Overview;
        private float zoom = 1f;
        private readonly NavMeshPath path = new();
        private readonly Vector3[] route = new Vector3[96];
        private Vector3 routeFrom, routeTo;
        private float routeCheckAt;
        private int routeCount;
        private int panFinger = -1;
        private Vector2 panStart, panLast;
        private bool panning;

        internal void ResetPan() => panFinger = -1;
        private int selected = -1;
        private GUIStyle title;
        private GUIStyle small;
        private GUIStyle markerText;
        private GUIStyle button;
        private int miniDistance = -1;
        private string miniDistanceText;

        internal Vector3? Waypoint { get; private set; }
        internal void Marcar(Vector3 ponto)
        {
            selected = -1;
            Waypoint = ponto;
        }
        internal string WaypointTitle => selected >= 0 ? Points[selected].Title : L("Waypoint", "Marcador");
        internal void MarcarBoteco()
        {
            selected = System.Array.FindIndex(Points, pin => pin.Position == CostaSede.Boteco);
            Waypoint = CostaSede.Boteco;
        }

        internal CostaMap(IReadOnlyList<Rect> buildings)
        {
            this.buildings = buildings;
        }

        private static readonly Rect MapBounds = Rect.MinMaxRect(-154, -68, CostaArquipelago.Ilha.xMax + 4, CostaCity.HighwayEnd + 4);

        internal void Prepare()
        {
            const int width = 512, height = 1536;
            var pixels = new Color32[width * height];
            System.Array.Fill(pixels, (Color32)Water);
            DrawMapGeometry((area, color) =>
            {
                int x0 = Mathf.Clamp(Mathf.RoundToInt((area.xMin - MapBounds.xMin) / MapBounds.width * width), 0, width);
                int x1 = Mathf.Clamp(Mathf.RoundToInt((area.xMax - MapBounds.xMin) / MapBounds.width * width), 0, width);
                int y0 = Mathf.Clamp(Mathf.RoundToInt((area.yMin - MapBounds.yMin) / MapBounds.height * height), 0, height);
                int y1 = Mathf.Clamp(Mathf.RoundToInt((area.yMax - MapBounds.yMin) / MapBounds.height * height), 0, height);
                if (x0 == x1 || y0 == y1)
                    return;
                Color32 paint = color;
                for (int y = y0; y < y1; y++)
                {
                    int index = y * width + x0;
                    if (paint.a == 255)
                        System.Array.Fill(pixels, paint, index, x1 - x0);
                    else
                        for (int x = x0; x < x1; x++, index++)
                            pixels[index] = Color32.Lerp(pixels[index], new Color32(paint.r, paint.g, paint.b, 255), color.a);
                }
            });
            mapBase = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Costa Livre minimap geometry", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            mapBase.SetPixels32(pixels);
            mapBase.Apply(false, true);

            pinTexture = BuildPinTexture(false);
            ringTexture = BuildPinTexture(true);
            arrowTexture = BuildArrowTexture();
            objectiveTexture = BuildObjectiveTexture();
            kindIcons = BuildKindIcons();

        }

        internal void Release()
        {
            Object.Destroy(mapBase);
            Object.Destroy(pinTexture);
            Object.Destroy(ringTexture);
            Object.Destroy(arrowTexture);
            Object.Destroy(objectiveTexture);
            foreach (Texture2D icon in kindIcons ?? System.Array.Empty<Texture2D>())
                if (icon != null)
                    Object.Destroy(icon);
        }

        internal void CheckWaypoint(Vector3 position)
        {
            if (Waypoint is Vector3 point && CostaJobs.Near(position, point, 3.0f)
                && !Physics.Linecast(position + Vector3.up, point + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                ClearWaypoint();
        }

        internal bool[] Alarms { get; set; }
        internal Vector3? EventPoint { get; set; }
        internal string EventTitle { get; set; }
        internal Vector3? PoliceSearchCenter { get; set; }
        internal Vector3? RefugioDaBusca { get; set; }
        internal CostaTerritorySystem Territories { get; set; }
        private static readonly Color EventColor = new(.80f, .55f, 1f);
        private static readonly Color AlarmColor = new(1f, .28f, .22f);

        private static readonly string[] CompassLabels = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private static readonly string[] CompassLabelsPt = { "N", "NE", "L", "SE", "S", "SO", "O", "NO" };
        private const int CompassSlots = 11;

        internal void DrawCompass(Rect area, Camera view, float fallbackYaw, Vector3 observer, Vector3? objective)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 32f)
                return;

            EnsureStyles();
            Vector3 forward = view.transform.forward;
            float yaw = forward.x * forward.x + forward.z * forward.z > .00001f
                ? Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg : fallbackYaw;
            float halfWidth = area.width * .5f - 12f;
            float halfFov = Mathf.Atan(Mathf.Tan(view.fieldOfView * .5f * Mathf.Deg2Rad) * view.aspect) * Mathf.Rad2Deg;
            float middle = area.center.x;
            Fill(area, new Color(.06f, .08f, .08f, .7f));
            Fill(new Rect(middle - 1f, area.y, 2f, 3f), Text);
            string[] labels = Portuguese ? CompassLabelsPt : CompassLabels;
            for (int index = 0; index < labels.Length; index++)
            {
                float offset = Mathf.DeltaAngle(yaw, index * 45f);
                if (Mathf.Abs(offset) > halfFov)
                    continue;
                float x = middle + offset / halfFov * halfWidth;
                Label(new Rect(x - (labels[index].Length == 1 ? 4f : 8f), area.y, 20f, 14f), labels[index], markerText, Text);
            }

            System.Span<float> distances = stackalloc float[CompassSlots];
            System.Span<float> positions = stackalloc float[CompassSlots];
            System.Span<Color> inks = stackalloc Color[CompassSlots];
            distances.Fill(float.PositiveInfinity);
            foreach (Pin pin in Points)
                TrackCompassPoint(view, observer, pin.Position, ColorFor(pin.Type), false, distances, positions, inks);
            if (EventPoint is Vector3 eventPoint)
                TrackCompassPoint(view, observer, eventPoint, EventColor, false, distances, positions, inks);
            if ((Waypoint ?? objective) is Vector3 target)
                TrackCompassPoint(view, observer, target, Route, true, distances, positions, inks);

            for (int index = 0; index < CompassSlots; index++)
            {
                if (float.IsPositiveInfinity(distances[index]))
                    continue;
                float x = middle + positions[index] * halfWidth;
                PinDot(new Vector2(x, area.yMax - 4f), inks[index], distances[index] < 0f ? 7 : 5);
            }
        }

        private static void TrackCompassPoint(Camera view, Vector3 observer, Vector3 point, Color ink, bool priority,
            System.Span<float> distances, System.Span<float> positions, System.Span<Color> inks)
        {
            float distance = (point - observer).sqrMagnitude;
            if (distance < 4f || (!priority && distance > 155f * 155f))
                return;
            Vector3 projected = view.WorldToViewportPoint(point + Vector3.up);
            if (projected.z <= view.nearClipPlane || projected.z >= view.farClipPlane ||
                projected.x is < 0f or > 1f || projected.y is < 0f or > 1f)
                return;

            int index = Mathf.RoundToInt(projected.x * (CompassSlots - 1));
            if (!priority && distance >= distances[index])
                return;
            distances[index] = priority ? -1f : distance;
            positions[index] = projected.x * 2f - 1f;
            inks[index] = ink;
        }

        internal void DrawMini(Rect rect, Vector3 player, float heading, Vector3? objective, int wantedLevel = 0)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            EnsureStyles();
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.2f);
            Color frame = wantedLevel > 0
                ? Color.Lerp(Frame, new Color(0.72f, 0.16f, 0.14f, 1f), 0.38f + pulse * 0.42f)
                : Frame;
            Fill(new Rect(rect.x - 1, rect.y - 19, rect.width + 2, rect.height + 20), frame);
            Fill(new Rect(rect.x - 1, rect.y - 19, rect.width + 2, 2), wantedLevel > 0
                ? Color.Lerp(AlarmColor, Color.white, pulse * 0.35f) : Accent);
            Label(new Rect(rect.x + 5, rect.y - 18, rect.width - 10, 17), CostaCity.RegionName(player), markerText, Text);

            GUI.BeginGroup(rect);
            Vector2 size = rect.size;
            Vector2 center = size * .5f;
            float radians = heading * Mathf.Deg2Rad;
            float sine = Mathf.Sin(radians);
            float cosine = Mathf.Cos(radians);
            float scale = Mathf.Min(size.x, size.y) / 82f;
            var projection = new Projection(new Vector2(player.x, player.z), size, scale);
            DrawMiniatureMap(size, player, scale, cosine, sine);
            DesenharTravessia(projection, size, center, sine, cosine);

            DrawTerritories(projection, center, sine, cosine);

            Vector3? goal = Waypoint ?? objective;
            if (goal is Vector3 location)
                DrawRoute(player, location, projection, Waypoint.HasValue ? Route : Accent, size, center, sine, cosine);

            for (int i = 0; i < Points.Length; i++)
            {
                Pin pin = Points[i];
                Vector2 point = Rotated(projection.Point(pin.Position), center, sine, cosine);
                if (Inside(point, size, 7) && InsideMask(point, size))
                {
                    PinIcon(point, pin.Type, 8);
                    DrawAltitude(point, pin.Position.y - player.y, ColorFor(pin.Type));
                }
            }
            if (goal is Vector3 target)
            {
                Vector2 destination = Constrain(Rotated(projection.Point(target), center, sine, cosine), size, 9);
                Color color = Waypoint.HasValue ? Route : Accent;
                DrawObjective(destination, color, 10);
                DrawAltitude(destination, target.y - player.y, color);
                int distance = Mathf.RoundToInt(Vector3.Distance(player, target));
                if (distance != miniDistance)
                {
                    miniDistance = distance;
                    miniDistanceText = distance.ToString() + " m";
                }
                Label(new Rect(rect.width - 52, rect.height - 15, 47, 14), miniDistanceText, markerText, color);
            }
            if (EventPoint is Vector3 eventPoint)
            {
                Vector2 mark = Rotated(projection.Point(eventPoint), center, sine, cosine);
                PinDot(Constrain(mark, size, 10), EventColor, 10);
            }
            if (PoliceSearchCenter is Vector3 searchCenter)
            {
                Vector2 searchPt = Rotated(projection.Point(searchCenter), center, sine, cosine);
                PinDot(Constrain(searchPt, size, 11), new Color(0.28f, 0.56f, 0.98f, 0.45f), 24, ring: true);
            }
            if (RefugioDaBusca is Vector3 refugio && (!goal.HasValue || (refugio - goal.Value).sqrMagnitude > 9f))
            {
                Vector2 mark = Rotated(projection.Point(refugio), center, sine, cosine);
                PinIcon(Constrain(mark, size, 9), Kind.Safehouse, 10);
            }
            for (int i = 0; Alarms != null && i < Mathf.Min(Alarms.Length, CostaRobberies.Sites.Length); i++)
            {
                if (!Alarms[i])
                    continue;
                Vector2 alarm = Rotated(projection.Point(CostaRobberies.Sites[i].Point), center, sine, cosine);
                DrawAlarm(Constrain(alarm, size, 10));
            }

            Vector2 northDirection = Rotated(new Vector2(0, -1), Vector2.zero, sine, cosine);
            Vector2 north = center + northDirection * (Mathf.Min(size.x, size.y) * .5f - 10f);
            Label(new Rect(north.x - 6, north.y - 8, 14, 16), "N", markerText, Text);
            DrawSquad(projection, size, sine, cosine);
            PlayerArrow(center, 0f);
            GUI.EndGroup();
        }

        internal CostaSession Session { get; set; }

        private void DrawSquad(Projection projection, Vector2 size, float sine = 0f, float cosine = 1f)
        {
            if (Session?.Online != true || Session.Local == null || Session.Local.squad <= 0)
                return;
            foreach (var member in Session.SquadRoster)
            {
                if (member == null || !member.playing || member.id == Session.Local.id || member.squad != Session.Local.squad)
                    continue;
                Vector2 mark = Rotated(projection.Point(member.position), size * .5f, sine, cosine);
                Vector2 point = Constrain(mark, size, 9);
                PinDot(point, new Color(.37f, .90f, .48f), 10, ring: true);
                PinDot(point, new Color(.96f, .78f, .32f), 5);
            }
        }

        private void DrawMiniatureMap(Vector2 size, Vector3 player, float scale, float cosine, float sine)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Fill(new Rect(Vector2.zero, size), Water);
            var fallback = new Projection(new Vector2(player.x, player.z), size, scale);
            Matrix4x4 fallbackMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(sine, cosine) * Mathf.Rad2Deg, size * .5f);
            GUI.DrawTexture(fallback.Area(MapBounds), mapBase);
            GUI.matrix = fallbackMatrix;
        }

        private void DrawTerritories(Projection projection) => DrawTerritories(projection, default, 0f, 1f);

        private void DrawTerritories(Projection projection, Vector2 center, float sine, float cosine)
        {
            if (Territories == null || Event.current.type != EventType.Repaint)
                return;
            int contested = Territories.ContestedZone;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7f);
            var zones = Territories.Zones;
            bool rotated = Mathf.Abs(sine) > 0.0001f || Mathf.Abs(cosine - 1f) > 0.0001f;
            for (int i = 0; i < zones.Length; i++)
            {
                Rect r = projection.Area(zones[i].Bounds);
                if (rotated)
                {
                    Vector2 pivot = Rotated(r.center, center, sine, cosine);
                    Matrix4x4 matrix = GUI.matrix;
                    GUIUtility.RotateAroundPivot(Mathf.Atan2(sine, cosine) * Mathf.Rad2Deg, pivot);
                    r = new Rect(pivot.x - r.width * .5f, pivot.y - r.height * .5f, r.width, r.height);
                    DrawTerritory(r, zones[i], i == contested, pulse);
                    GUI.matrix = matrix;
                }
                else
                    DrawTerritory(r, zones[i], i == contested, pulse);
            }
        }

        private static void DrawTerritory(Rect r, CostaTerritorySystem.Zone zone, bool contested, float pulse)
        {
            Color fill = CostaTerritorySystem.FactionMapColor(zone.Owner);
            if (contested)
                fill = Color.Lerp(fill, new Color(0.98f, 0.20f, 0.18f, 0.48f), pulse);
            Fill(r, fill);
            Color border = contested
                ? Color.Lerp(Color.white, AlarmColor, pulse)
                : CostaTerritorySystem.FactionSolidColor(zone.Owner);
            border.a = contested ? 0.95f : 0.55f;
            Fill(new Rect(r.x, r.y, r.width, 1.5f), border);
            Fill(new Rect(r.x, r.yMax - 1.5f, r.width, 1.5f), border);
            Fill(new Rect(r.x, r.y, 1.5f, r.height), border);
            Fill(new Rect(r.xMax - 1.5f, r.y, 1.5f, r.height), border);
        }

        private void DrawAlarm(Vector2 position)
        {
            PinDot(position, AlarmColor, 14);
            Label(new Rect(position.x - 3, position.y - 8, 9, 16), "!", markerText, Frame);
        }

        private void DrawAltitude(Vector2 p, float relative, Color color)
        {
            if (Mathf.Abs(relative) < 1.35f)
                return;
            Label(new Rect(p.x + 4, p.y - 11, 15, 15), relative > 0 ? "↑" : "↓", markerText, color);
        }

        private void PanTouch(Rect bounds, float pixelsPerMeter)
        {
            foreach (var finger in Touchscreen.current.touches)
            {
                int id = finger.touchId.ReadValue();
                Vector2 point = GUIUtility.ScreenToGUIPoint(CostaTouch.ScreenPoint(finger.position.ReadValue()));
                if (panFinger < 0 && finger.press.wasPressedThisFrame && bounds.Contains(point))
                {
                    panFinger = id;
                    panStart = panLast = point;
                    panning = false;
                }
                if (panFinger != id || !finger.press.isPressed)
                    continue;
                panning |= (panStart - point).sqrMagnitude > 49f;
                if (panning)
                {
                    Vector2 delta = point - panLast;
                    mapCenter += new Vector2(-delta.x, delta.y) / pixelsPerMeter;
                    ClampCenter();
                    panLast = point;
                }
                return;
            }
            if (panFinger >= 0 && !panning && bounds.Contains(panStart))
            {
                var projection = new Projection(mapCenter, bounds.size, pixelsPerMeter);
                PickDestination(projection, panStart, bounds.size);
            }
            ResetPan();
        }

        internal void DrawFull(Vector3 player, float heading, Vector3? objective, System.Action close,
            System.Action journal = null, System.Action provas = null)
        {
            EnsureStyles();
            Matrix4x4 previous = GUI.matrix;
            Rect safe = SafeAreaFitter.AreaDaTela;
            if (safe.width <= 0f || safe.height <= 0f)
                safe = new Rect(0f, 0f, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            float scale = Mathf.Min(safe.width / 900f, safe.height / 540f, 1.7f);
            float width = safe.width / scale;
            float height = safe.height / scale;
            GUI.matrix = Matrix4x4.TRS(new Vector3(safe.x, Screen.height - safe.yMax, 0), Quaternion.identity, new Vector3(scale, scale, 1));
            Fill(new Rect(0, 0, width, height), new Color(0.035f, 0.054f, 0.061f, 0.98f));
            Fill(new Rect(0, 0, width, 3), Accent);
            Label(new Rect(28, 13, 490, 36), L("Coastal Region  /  Map", "Região Costeira  /  Mapa"), title, Text);
            if (Button(new Rect(width - 132, 18, 105, 29), L("Close", "Fechar"), false))
                close();

            if (journal != null && Button(new Rect(width-250,18,105,29),L("Journal","Diário"),false))
                journal();
            if (provas != null && Button(new Rect(width - 368, 18, 105, 29), L("Courses", "Provas"), false))
                provas();

            DesenharFiltros(width);
            Rect board = new(27, 94, width - 299, height - 136);
            float legendW = 254f;
            float legendX = board.xMax + 17;
            if (legendX + legendW > width - 10f) legendX = Mathf.Max(10f, width - legendW - 10f);
            Rect legend = new(legendX, 94, legendW, board.height);
            Fill(legend, Frame);
            GUI.BeginGroup(board);
            Vector2 size = board.size;
            float pixelsPerMeter = Mathf.Min(size.x / 245f, size.y / 900f) * zoom;
            var projection = new Projection(mapCenter, size, pixelsPerMeter);
            Event input = Event.current;
            bool onMap = new Rect(Vector2.zero, size).Contains(input.mousePosition);
            if (onMap && input.type == EventType.ScrollWheel)
            {
                Vector3 before = projection.World(input.mousePosition);
                zoom = Mathf.Clamp(zoom * Mathf.Exp(-input.delta.y * 0.08f), 0.90f, 12f);
                pixelsPerMeter = Mathf.Min(size.x / 245f, size.y / 900f) * zoom;
                var updated = new Projection(mapCenter, size, pixelsPerMeter);
                Vector3 after = updated.World(input.mousePosition);
                mapCenter += new Vector2(before.x - after.x, before.z - after.z);
                ClampCenter();
                input.Use();
            }
            else if (onMap && input.type == EventType.MouseDrag && input.button == 1)
            {
                mapCenter += new Vector2(-input.delta.x, input.delta.y) / pixelsPerMeter;
                ClampCenter();
                input.Use();
            }
            Gamepad pad = CostaUi.MenuPad;
            if (pad != null && input.type == EventType.Repaint)
            {
                Vector2 stick = pad.rightStick.ReadValue();
                if (stick.sqrMagnitude > 0.05f)
                {
                    mapCenter += new Vector2(-stick.x, stick.y) * 180f * Time.unscaledDeltaTime / pixelsPerMeter;
                    ClampCenter();
                }
                float zoomInput = pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                if (Mathf.Abs(zoomInput) > 0.05f)
                {
                    zoom = Mathf.Clamp(zoom * (1f + zoomInput * Time.unscaledDeltaTime * 2f), 0.90f, 12f);
                    pixelsPerMeter = Mathf.Min(size.x / 245f, size.y / 900f) * zoom;
                }
                if (pad.buttonWest.wasPressedThisFrame)
                    PickDestination(new Projection(mapCenter, size, pixelsPerMeter), size * .5f, size);
            }
            projection = new Projection(mapCenter, size, pixelsPerMeter);
            if (!CostaUi.TouchPointer && onMap && input.type == EventType.MouseDown && input.button == 0)
            {
                PickDestination(projection, input.mousePosition, size);
                input.Use();
            }
            Rect mapArea = new(Vector2.zero, size);
            if (CostaTouch.Available && input.type == EventType.Layout)
            {
                PanTouch(mapArea, pixelsPerMeter);
                projection = new Projection(mapCenter, size, pixelsPerMeter);
            }
            DrawBase(size, projection);
            DesenharTravessia(projection, size, size * .5f, 0, 1);
            DrawTerritories(projection);
            if (objective is Vector3 tracked)
                PinDot(projection.Point(tracked), Accent, 9);
            if (Waypoint is Vector3 pinned)
            {
                DrawRoute(player, pinned, projection, Route, size, size * .5f, 0f, 1f);
                PinDot(projection.Point(pinned), Route, 11);
            }
            for (int i = 0; i < Points.Length; i++)
            {
                Pin pin = Points[i];
                if (!VisivelNoFiltro(pin.Type))
                    continue;
                Vector2 center = projection.Point(pin.Position);
                if (!Inside(center, size, 7))
                    continue;
                Rect hit = new(center.x - 10, center.y - 10, 20, 20);
                PinIcon(center, pin.Type, selected == i || hit.Contains(input.mousePosition) ? 13 : 10);
                bool isDistrict = pin.Title is "Calado City" or "Antutu City" or "Vice City";
                if (isDistrict || filtro == Filtro.Travessias || zoom > 4.7f || hit.Contains(input.mousePosition) || selected == i)
                {
                    float altura = pin.Type != Kind.Travessia ? -8f :
                        pin.Position == CostaArquipelago.Porto ? -27f :
                        pin.Position == CostaArquipelago.Atracadouro ? 2f : 18f;
                    Label(new Rect(center.x + 8, center.y + altura, 168, 16), pin.Title, markerText, Text);
                }
            }
            if (EventPoint is Vector3 eventPoint)
            {
                Vector2 mark = projection.Point(eventPoint);
                if (Inside(mark, size, 9))
                {
                    PinDot(mark, EventColor, 10);
                    Label(new Rect(mark.x + 9, mark.y - 20, 180, 16), EventTitle, markerText, EventColor);
                }
            }
            for (int i = 0; Alarms != null && i < Mathf.Min(Alarms.Length, CostaRobberies.Sites.Length); i++)
            {
                if (!Alarms[i])
                    continue;
                Vector2 alarm = projection.Point(CostaRobberies.Sites[i].Point);
                if (!Inside(alarm, size, 9))
                    continue;
                DrawAlarm(alarm);
                Label(new Rect(alarm.x + 11, alarm.y - 25, 185, 16), CostaRobberies.Sites[i].Name, markerText, AlarmColor);
            }
            if (PoliceSearchCenter is Vector3 search)
            {
                Vector2 mark = projection.Point(search);
                if (Inside(mark, size, 9))
                {
                    var police = new Color(.32f, .65f, 1f);
                    PinDot(mark, police, 17, ring: true);
                    Label(new Rect(mark.x + 12f, mark.y - 12f, 180f, 19f), L("Last seen", "Último avistamento"), markerText, police);
                }
            }
            if (RefugioDaBusca is Vector3 pontoDeRefugio)
            {
                Vector2 mark = projection.Point(pontoDeRefugio);
                if (Inside(mark, size, 10))
                {
                    PinIcon(mark, Kind.Safehouse, 12);
                    Label(new Rect(mark.x + 12f, mark.y - 16f, 150f, 19f), L("Pursuit refuge", "Refúgio da busca"),
                        markerText, ColorFor(Kind.Safehouse));
                }
            }
            PlayerArrow(projection.Point(player), heading);
            if (pad != null && input.type == EventType.Repaint && (CostaUi.NavigatingWithPad ||
                pad.rightStick.ReadValue().sqrMagnitude > .05f || pad.buttonWest.wasPressedThisFrame))
            {
                PinDot(size * .5f, new Color(.06f, .08f, .10f), 13, ring: true);
                PinDot(size * .5f, Route, 9, ring: true);
            }
            Label(new Rect(11, 8, 54, 24), "N ↑", small, Text);
            DrawSquad(projection, size);
            GUI.EndGroup();

            float lx = legend.x + 15;
            float ly = legend.y + 8;
            Label(new Rect(lx, ly, 222, 22), L("LEGEND", "LEGENDA"), small, Accent);
            DrawLegend(lx, ly + 24, ColorFor(Kind.Shop), L("Shop / Workshop", "Loja / Oficina"), Kind.Shop);
            DrawLegend(lx, ly + 44, ColorFor(Kind.Robbery), L("Robbery location", "Local de roubo"), Kind.Robbery);
            DrawLegend(lx, ly + 64, ColorFor(Kind.Home), L("Property", "Imóvel"), Kind.Home);
            DrawLegend(lx, ly + 84, ColorFor(Kind.Landmark), L("Landmark / Jobs", "Ponto / Serviços"), Kind.Landmark);
            DrawLegend(lx, ly + 104, ColorFor(Kind.Safehouse), L("Safehouse", "Esconderijo"), Kind.Safehouse);
            DrawLegend(lx, ly + 124, Route, L("Your waypoint", "Seu marcador"));
            DrawLegend(lx, ly + 144, ColorFor(Kind.Vendor), L("Loot exchange", "Posto de venda"), Kind.Vendor);
            DrawLegend(lx, ly + 164, AlarmColor, L("Robbery in progress", "Roubo em andamento"));
            DrawLegend(lx, ly + 184, ColorFor(Kind.Parkour), L("Rooftop route", "Percurso de parkour"), Kind.Parkour);
            if (Territories == null)
                DrawLegend(lx, ly + 204, CostaArquipelago.Azul, L("Boat crossing", "Travessia de lancha"), Kind.Travessia);
            if (Territories != null)
            {
                Label(new Rect(lx, ly + 207, legend.width - 30, 18),
                    L($"TERRITORIES ({Territories.OwnedCount()}/{CostaTerritorySystem.TerritoryCount})",
                      $"TERRITÓRIOS ({Territories.OwnedCount()}/{CostaTerritorySystem.TerritoryCount})"), small, Accent);
                DrawLegend(lx, ly + 225, CostaTerritorySystem.FactionSolidColor(0), CostaTerritorySystem.FactionName(0));
                DrawLegend(lx, ly + 245, CostaTerritorySystem.FactionSolidColor(1), CostaTerritorySystem.FactionName(1));
                DrawLegend(lx, ly + 265, CostaTerritorySystem.FactionSolidColor(2), CostaTerritorySystem.FactionName(2));
                DrawLegend(lx, ly + 285, CostaTerritorySystem.FactionSolidColor(3), CostaTerritorySystem.FactionName(3));
            }
            if (Waypoint.HasValue)
            {
                int distM = Mathf.RoundToInt(Vector3.Distance(player, Waypoint.Value));
                Label(new Rect(lx, legend.yMax - 100, legend.width - 30, 23), $"{WaypointTitle} ({distM} m)", small, Route);
            }
            else
                Label(new Rect(lx, legend.yMax - 100, legend.width - 30, 23), CostaUi.NavigatingWithPad
                    ? L("X: mark map center", "X: marcar centro do mapa")
                    : L("Click to set a waypoint", "Clique para marcar"), small, Muted);
            if (Button(new Rect(lx, legend.yMax - 73, 41, 31), "−", false))
                zoom = Mathf.Max(0.90f, zoom / 1.25f);
            if (Button(new Rect(lx + 48, legend.yMax - 73, 41, 31), "+", false))
                zoom = Mathf.Min(12f, zoom * 1.25f);
            if (Button(new Rect(lx + 96, legend.yMax - 73, 123, 31), L("Center player", "Centralizar"), false))
            {
                mapCenter = new Vector2(player.x, player.z);
                ClampCenter();
            }
            if (Waypoint.HasValue && Button(new Rect(lx, legend.yMax - 37, 219, 31), L("Clear waypoint", "Limpar marcador"), false))
                ClearWaypoint();

            if (pad != null)
                Label(new Rect(27, height - 36, width - 54, 24),
                    L("Right stick: pan   LT/RT: zoom   X: mark center", "Analógico direito: mover   LT/RT: zoom   X: marcar centro"), small, Muted);
            else if (!CostaTouch.Available)
                Label(new Rect(27, height - 36, width - 54, 24),
                    L("Right-drag to pan · Scroll to zoom", "Arraste com o botão direito para mover · Role para aproximar"), small, Muted);
            GUI.matrix = previous;
        }

        private static bool OnLand(Vector3 position)
        {
            return CostaArquipelago.Terra(position) || CostaCity.OnRegionalLand(position) || (position.x >= -152 && position.z >= -64 && position.z <= 168
                && position.x <= (position.z >= 22 ? 78 : 25));
        }

        private void DrawBase(Vector2 size, Projection p)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Fill(new Rect(Vector2.zero, size), Water);
            GUI.DrawTexture(p.Area(MapBounds), mapBase);
        }

        private void DrawMapGeometry(System.Action<Rect, Color> paint)
        {
            paint(new Rect(-152, 22, 230, 146), Land);
            paint(new Rect(-152, -64, 177, 86), Land);
            paint(CostaArquipelago.Ilha, Land);
            paint(CostaArquipelago.PierDaMarina, Street);
            paint(CostaArquipelago.Passarela, Street);
            paint(new Rect(26, 97, 40, 47), new Color(0.21f, 0.28f, 0.24f));
            for (int x = -150; x <= 70; x += 20)
                paint(new Rect(x, 22, 0.46f, 146), Grid);
            for (int z = -60; z < 168; z += 20)
                paint(new Rect(-151, z, z < 22 ? 176 : 228, 0.55f), Grid);

            foreach (float x in CostaCity.Avenues)
                paint(new Rect(x - 2.65f, 21, 5.3f, 145), Street);
            foreach (float z in CostaCity.CrossStreets)
                paint(new Rect(-151, z - 2.35f, 228, 4.7f), Street);
            paint(new Rect(-1.55f, -21, 3.1f, 45), Street);
            paint(new Rect(-28, -1.55f, 51, 3.1f), Street);

            foreach (CostaCity.District district in CostaCity.Districts)
            {
                paint(district.Area, Land);
                paint(new Rect(district.Area.xMin, district.Center - 4, district.Area.width, 8), Street);
            }
            paint(CostaCity.HighwayArea, Street);

            foreach (Rect building in buildings)
                paint(building, Buildings);
            foreach (Vector2 center in HarborBlockout.WarehouseCenters)
                paint(new Rect(center.x - 5.25f, center.y - 4.25f, 10.5f, 8.5f), Buildings);
        }

        private static Color ColorFor(Kind kind)
        {
            switch (kind)
            {
                case Kind.Parkour: return new Color(0.43f, 0.90f, 0.94f);
                case Kind.Vendor: return new Color(0.96f, 0.75f, 0.30f);
                case Kind.Shop: return new Color(0.76f, 0.68f, 0.94f);
                case Kind.Robbery: return new Color(0.92f, 0.44f, 0.34f);
                case Kind.Home: return new Color(0.59f, 0.76f, 0.92f);
                case Kind.Safehouse: return new Color(0.60f, 0.82f, 0.56f);
                case Kind.Police: return new Color(0.38f, 0.62f, 1f);
                case Kind.Travessia: return CostaArquipelago.Azul;
                default: return new Color(0.78f, 0.81f, 0.72f);
            }
        }

        private void DrawRoute(Vector3 from, Vector3 to, Projection projection, Color color,
            Vector2 size, Vector2 center, float sine, float cosine)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            bool moved = (from - routeFrom).sqrMagnitude > 25f;
            bool destinationChanged = (to - routeTo).sqrMagnitude > 4f;
            if (routeCheckAt == 0 || destinationChanged || moved && Time.unscaledTime >= routeCheckAt)
            {
                routeFrom = from;
                routeTo = to;
                routeCheckAt = Time.unscaledTime + .55f;
                routeCount = 0;
                if (NavMesh.SamplePosition(from, out NavMeshHit start, 4f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(to, out NavMeshHit end, 7f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                    routeCount = path.GetCornersNonAlloc(route);
            }
            Rect clip = new(2f, 2f, Mathf.Max(1f, size.x - 4f), Mathf.Max(1f, size.y - 4f));
            for (int i = 1; i < routeCount; i++)
            {
                Vector2 start = Rotated(projection.Point(route[i - 1]), center, sine, cosine);
                Vector2 end = Rotated(projection.Point(route[i]), center, sine, cosine);
                if (!ClipSegment(clip, ref start, ref end))
                    continue;
                RoadLine(start, end, 5, new Color(.05f,.12f,.15f,.9f));
                RoadLine(start, end, 2.6f, color);
            }
        }

        private static bool ClipSegment(Rect bounds, ref Vector2 from, ref Vector2 to)
        {
            // Liang-Barsky: mantém a rota inteiramente dentro da moldura do minimapa.
            Vector2 delta = to - from;
            float t0 = 0f, t1 = 1f;
            for (int i = 0; i < 4; i++)
            {
                float p, q;
                switch (i)
                {
                    case 0: p = -delta.x; q = from.x - bounds.xMin; break;
                    case 1: p = delta.x; q = bounds.xMax - from.x; break;
                    case 2: p = -delta.y; q = from.y - bounds.yMin; break;
                    default: p = delta.y; q = bounds.yMax - from.y; break;
                }
                if (Mathf.Abs(p) < 0.00001f)
                {
                    if (q < 0f)
                        return false;
                    continue;
                }
                float r = q / p;
                if (p < 0f)
                    t0 = Mathf.Max(t0, r);
                else
                    t1 = Mathf.Min(t1, r);
                if (t0 > t1)
                    return false;
            }
            Vector2 original = from;
            from = original + delta * t0;
            to = original + delta * t1;
            return true;
        }

        private static void RoadLine(Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 delta = to - from;
            if (delta.sqrMagnitude < 1f)
                return;
            Matrix4x4 matrix = GUI.matrix;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GUIUtility.RotateAroundPivot(angle, from);
            Fill(new Rect(from.x, from.y - width * .5f, delta.magnitude + .35f, width), color);
            GUI.matrix = matrix;
        }

        private void DrawLegend(float x, float y, Color color, string text, Kind? kind = null)
        {
            if (kind is Kind icon) PinIcon(new Vector2(x + 7, y + 9), icon, 11); else PinDot(new Vector2(x + 7, y + 9), color, 8);
            Label(new Rect(x + 22, y - 1, 219, 22), text, small, Text);
        }

        private void PickDestination(Projection projection, Vector2 mouse, Vector2 size)
        {
            int pinIndex = -1;
            float closest = 13 * 13;
            for (int i = 0; i < Points.Length; i++)
            {
                if (!VisivelNoFiltro(Points[i].Type))
                    continue;
                Vector2 pin = projection.Point(Points[i].Position);
                float distance = (pin - mouse).sqrMagnitude;
                if (distance < closest && Inside(pin, size, 7))
                {
                    closest = distance;
                    pinIndex = i;
                }
            }

            if (pinIndex >= 0)
            {
                selected = pinIndex;
                Waypoint = Points[pinIndex].Position;
                return;
            }

            Vector3 destination = projection.World(mouse);
            if (OnLand(destination) && !Physics.CheckCapsule(destination + Vector3.up * 0.4f,
                destination + Vector3.up * 1.4f, 0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                selected = -1;
                Waypoint = destination;
            }
        }

        private void PinDot(Vector2 position, Color color, float size, bool ring = false)
        {
            Texture2D texture = ring ? ringTexture : pinTexture;
            if (texture == null)
                return;
            Color previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(new Rect(position.x - size * .5f, position.y - size * .5f, size, size),
                texture, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private void PinIcon(Vector2 position, Kind kind, float size)
        {
            Texture2D icon = kindIcons?[(int)kind];
            if (icon == null)
            {
                PinDot(position, ColorFor(kind), size);
                return;
            }
            Color previous = GUI.color;
            GUI.color = previous * ColorFor(kind);
            GUI.DrawTexture(new Rect(position.x - size * .5f, position.y - size * .5f, size, size),
                icon, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private static Texture2D[] BuildKindIcons()
        {
            var icons = new Texture2D[System.Enum.GetValues(typeof(Kind)).Length];
            icons[(int)Kind.Shop] = BuildShape("shop", p => Box(p, new Vector2(.36f, .36f), .08f));
            icons[(int)Kind.Robbery] = BuildShape("robbery",
                p => Mathf.Max(-p.y - .30f, Mathf.Abs(p.x) * .873f + p.y * .488f - .185f));
            icons[(int)Kind.Home] = BuildShape("home", p => Mathf.Min(
                Box(p - new Vector2(0f, -.1f), new Vector2(.27f, .2f), 0f),
                Mathf.Max(.1f - p.y, Mathf.Abs(p.x) * .6f + p.y * .8f - .32f)));
            icons[(int)Kind.Safehouse] = BuildShape("safehouse", p => Mathf.Min(
                Box(p, new Vector2(.38f, .12f), .03f), Box(p, new Vector2(.12f, .38f), .03f)));
            icons[(int)Kind.Vendor] = BuildShape("vendor", p => (Mathf.Abs(p.x) + Mathf.Abs(p.y) - .4f) * .7071f);
            icons[(int)Kind.Police] = BuildShape("police", p => Mathf.Max(
                Mathf.Abs(p.x) - (.34f - .9f * Mathf.Max(0f, -.05f - p.y)), Mathf.Abs(p.y) - .4f));
            return icons;
        }

        private static float Box(Vector2 p, Vector2 half, float round)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - half + Vector2.one * round;
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude
                + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - round;
        }

        private static Texture2D BuildShape(string name, System.Func<Vector2, float> distance)
        {
            const int size = 16;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float alpha = Mathf.Clamp01(.5f - distance(new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f)) * size);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Costa minimap icon " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
        private void DrawObjective(Vector2 position, Color color, float size)
        {
            if (objectiveTexture == null)
            {
                PinDot(position, color, size);
                return;
            }
            Color previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(new Rect(position.x - size * .5f, position.y - size * .5f, size, size),
                objectiveTexture, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        private void PlayerArrow(Vector2 position, float angle)
        {
            if (arrowTexture == null)
                return;
            Matrix4x4 matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, position);
            Color previous = GUI.color;
            GUI.color = previous * Text;
            GUI.DrawTexture(new Rect(position.x - 6f, position.y - 6f, 12f, 12f), arrowTexture,
                ScaleMode.StretchToFill, true);
            GUI.color = previous;
            GUI.matrix = matrix;
        }

        private static Vector2 Rotated(Vector2 point, Vector2 center, float sine, float cosine)
        {
            Vector2 delta = point - center;
            return center + new Vector2(delta.x * cosine + delta.y * sine,
                -delta.x * sine + delta.y * cosine);
        }

        private static Texture2D BuildPinTexture(bool ring)
        {
            const int size = 16;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 center = new((x + .5f) / size - .5f, (y + .5f) / size - .5f);
                    float distance = center.magnitude * 2f;
                    float alpha = ring
                        ? Mathf.Clamp01(1f - Mathf.Abs(distance - .76f) / .16f)
                        : Mathf.Clamp01((1f - distance) / .14f);
                    if (ring)
                        alpha *= .82f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = ring ? "Costa minimap ring" : "Costa minimap pin",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D BuildArrowTexture()
        {
            const int size = 16;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + .5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + .5f) / size;
                    float halfWidth = Mathf.Lerp(.03f, .34f, Mathf.Clamp01(v));
                    float alpha = Mathf.Abs(u - .5f) <= halfWidth && v > .10f && v < .92f
                        ? Mathf.Clamp01((halfWidth - Mathf.Abs(u - .5f)) / .06f) : 0f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Costa minimap arrow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D BuildObjectiveTexture()
        {
            const int size = 16;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 point = new(Mathf.Abs((x + .5f) / size - .5f), Mathf.Abs((y + .5f) / size - .5f));
                    float diamond = point.x + point.y;
                    float ring = Mathf.Abs(diamond - .36f);
                    float alpha = Mathf.Clamp01(1f - ring / .055f);
                    if (diamond < .19f)
                        alpha = 1f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Costa minimap objective", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static bool Inside(Vector2 p, Vector2 size, float padding)
        {
            return p.x > padding && p.y > padding && p.x < size.x - padding && p.y < size.y - padding;
        }

        private static bool InsideMask(Vector2 p, Vector2 size, float radius = 0.16f)
        {
            // Aplica a máscara arredondada do minimapa (cantos) aos ícones.
            Vector2 centered = new Vector2(p.x / Mathf.Max(0.001f, size.x) - 0.5f,
                p.y / Mathf.Max(0.001f, size.y) - 0.5f);
            Vector2 corner = new Vector2(Mathf.Abs(centered.x) - (0.5f - radius),
                Mathf.Abs(centered.y) - (0.5f - radius));
            if (corner.x <= 0f || corner.y <= 0f)
                return true;
            return new Vector2(corner.x, corner.y).magnitude <= radius;
        }

        private static Vector2 Constrain(Vector2 point, Vector2 size, float padding)
        {
            Vector2 local = point - size / 2;
            float ratio = Mathf.Max(Mathf.Abs(local.x) / Mathf.Max(0.001f, size.x / 2 - padding),
                Mathf.Abs(local.y) / Mathf.Max(0.001f, size.y / 2 - padding));
            return size / 2 + local / Mathf.Max(1, ratio);
        }

        private void ClampCenter()
        {
            mapCenter.x = Mathf.Clamp(mapCenter.x, -151, CostaArquipelago.Ilha.xMax);
            mapCenter.y = Mathf.Clamp(mapCenter.y, -64, CostaCity.HighwayEnd);
        }

        private bool VisivelNoFiltro(Kind tipo) => filtro switch
        {
            Filtro.Servicos => tipo is Kind.Shop or Kind.Vendor or Kind.Home or Kind.Police or Kind.Safehouse,
            Filtro.Provas => tipo == Kind.Parkour,
            Filtro.Travessias => tipo == Kind.Travessia,
            _ => true
        };

        private void DesenharFiltros(float largura)
        {
            float botoes = Mathf.Min(125f, (largura - 60f) / 4f);
            for (int i = 0; i <= (int)Filtro.Travessias; i++)
            {
                var escolha = (Filtro)i;
                string nome = escolha switch
                {
                    Filtro.Servicos => L("Services", "Serviços"),
                    Filtro.Provas => L("Races", "Provas"),
                    Filtro.Travessias => L("Crossings", "Travessias"),
                    _ => L("All", "Todos")
                };
                if (!Button(new Rect(27 + i * botoes, 57, botoes - 5f, 28), nome, filtro == escolha) || filtro == escolha)
                    continue;
                filtro = escolha;
                PlayerPrefs.SetInt(ChaveFiltro, i);
                PlayerPrefs.Save();
                if (escolha == Filtro.Travessias)
                {
                    Vector3 meio = (CostaArquipelago.Porto + CostaArquipelago.Atracadouro) * .5f;
                    mapCenter = new Vector2(meio.x, meio.z);
                    zoom = Mathf.Max(4f, zoom);
                }
            }
        }

        private static void DesenharTravessia(Projection projecao, Vector2 tamanho, Vector2 centro, float seno, float cosseno)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Vector2 de = Rotated(projecao.Point(CostaArquipelago.Porto), centro, seno, cosseno);
            Vector2 ate = Rotated(projecao.Point(CostaArquipelago.Atracadouro), centro, seno, cosseno);
            Rect limites = new(Vector2.one, tamanho - Vector2.one * 2f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 inicio = Vector2.Lerp(de, ate, i / 9f);
                Vector2 fim = Vector2.Lerp(de, ate, (i + .67f) / 9f);
                if (ClipSegment(limites, ref inicio, ref fim))
                    RoadLine(inicio, fim, 2.6f, CostaArquipelago.Azul);
            }
        }

        internal void ClearWaypoint()
        {
            Waypoint = null;
            selected = -1;
        }

        private void EnsureStyles()
        {
            if (title != null)
                return;
            title = Style(24, FontStyle.Bold);
            small = Style(13, FontStyle.Bold);
            markerText = Style(11, FontStyle.Normal);
            button = Style(13, FontStyle.Bold);
            button.alignment = TextAnchor.MiddleCenter;
        }

        private static GUIStyle Style(int size, FontStyle weight)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size, fontStyle = weight, alignment = TextAnchor.MiddleLeft,
                wordWrap = false, clipping = TextClipping.Clip, padding = new RectOffset()
            };
        }

        private bool Button(Rect area, string text, bool selected)
        {
            Fill(area, selected ? Accent : new Color(0.18f, 0.24f, 0.26f));
            button.normal.textColor = selected ? Frame : Text;
            return CostaUi.Button(area, text, button);
        }

        private static void Label(Rect area, string value, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(area, value, style);
        }

        private static void Fill(Rect area, Color color)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Color previous = GUI.color;
            GUI.color = previous * color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}
