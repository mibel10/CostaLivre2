using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaVenueLife
    {
        private sealed class Venue
        {
            internal string En, Pt;
            internal Vector3 Kiosk;
            internal CostaInteriorPlan Plan;
            internal HarborCharacter Clerk;
            internal CostaNpcReactions Reactions;
            internal float ReplaceAfter;
            internal Light Lamp;
            internal Vector3 WorkStart, WorkEnd, Threshold, JuntoDaPorta, AlvoDaMao;
            internal Vector3 FrenteDoTerminal, AlvoDoRaio;
            internal GameObject StreetSign, Crate;
        }

        private readonly Venue[] venues = new Venue[6];
        private float updateAt;
        private float venueHour = HarborDaylight.StartHour;
        private float noticeUntil;
        private string notice = "";
        private readonly Transform root;
        private readonly HarborBlockout art;
        private readonly CostaCitizenVisibility visibility = new();
        private Camera viewerCamera;
        private bool replicated;
        // As únicas orientações da rotina são constantes. Inicializadas na
        // montagem do mundo, não durante a atualização de cada atendente.
        private readonly Quaternion rumoDireita = Quaternion.Euler(0, 90f, 0);
        private readonly Quaternion rumoEsquerda = Quaternion.Euler(0, -90f, 0);
        private readonly Quaternion rumoBalcao = Quaternion.Euler(0, 180f, 0);

        internal void SetReplicated(bool replica)
        {
            if (replicated == replica) return;
            replicated = replica;
            foreach (Venue venue in venues)
            {
                venue.Reactions.SetReplica(replica);
                venue.Clerk.Root.gameObject.SetActive(false);
                if (!replica) venue.Reactions.ResetForSpawn(65);
            }
        }
        private static readonly Color Wood = new(.43f, .29f, .20f);
        private static readonly Color Linen = new(.74f, .70f, .61f);
        private static readonly Color Bronze = new(.63f, .46f, .24f);
        private static readonly Color Screen = new(.22f, .37f, .41f);
        private static readonly Color Green = new(.21f, .37f, .30f);

        internal CostaVenueLife(HarborBlockout art, Transform root)
        {
            this.root = root;
            this.art = art;
            Add(0, CostaCity.Hotel, "Hotel directory", "Guia do hotel", -.9f, 2.9f);
            Add(1, CostaCity.Jeweler, "Jewellery catalogue", "Catálogo da joalheria", .9f, 2.5f);
            Add(2, CostaCity.Museum, "Exhibition guide", "Guia da exposição", -.85f, 3.5f);
            Add(3, CostaCity.Electronics, "Stock terminal", "Terminal de estoque", -.9f, 2.8f);
            Add(4, CostaCity.Station, "Public information", "Informações ao público", -.9f, 2.65f);
            Add(5, new Vector3(-113, 0, 67), "Café menu", "Cardápio do café", .85f, 1.9f);
        }

        private void Add(int index, Vector3 entry, string en, string pt, float side, float depth)
        {
            Vector3 kiosk = entry + new Vector3(side * 2.45f, 0, depth);
            art.Box("Visitor counter", kiosk + Vector3.up * .48f, new(1.17f, .96f, .57f),
                Wood, true);
            art.Box("Counter stone top", kiosk + Vector3.up * .99f, new(1.29f, .095f, .67f), Linen);
            var display = art.Box("Public information terminal", kiosk + new Vector3(0, 1.16f, -.075f),
                new(.32f, .27f, .07f), Screen, finish: HarborBlockout.Finish.Glass);
            display.transform.rotation = Quaternion.Euler(-17, 0, 0);

            Vector3 fixture = kiosk + new Vector3(0, 2.62f, -.12f);
            art.Box("Pendant housing", fixture + Vector3.up * .08f, new(.49f, .14f, .47f), Bronze);
            var lamp = new GameObject("Venue pendant").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.transform.position = fixture;
            lamp.transform.rotation = Quaternion.Euler(90, 0, 0);
            lamp.type = LightType.Spot;
            lamp.range = 7f;
            lamp.spotAngle = 91;
            lamp.innerSpotAngle = 65;
            lamp.color = new Color(1f, .80f, .60f);
            lamp.shadows = LightShadows.None;

            Vector3 clerkStart = kiosk + new Vector3(-.46f, .03f, .90f);
            HarborCharacter clerk = art.Person("Venue attendant", root, clerkStart, Color.white);
            clerk.WearTexture(Resources.Load<Texture2D>($"Harbor/Wardrobe/look-{index + 6}"));
            var reactions = CostaNpcReactions.Attach(clerk.Root.gameObject, clerk, 65f, 0.55f, canDropCash: true);
            reactions.OwnsDespawn = true;
            clerk.Root.gameObject.SetActive(false);
            Vector3 limite = entry + new Vector3(side * 1.01f, .04f, -.62f);
            var sign = art.Part(root, PrimitiveType.Cube, "Street opening sign", limite + Vector3.up * .35f,
                new(.49f, .63f, .074f), index == 5 ? Wood : Green);
            var crate = art.Part(root, PrimitiveType.Cube, "Morning stock", limite + new Vector3(side * .62f,.16f,.12f),
                new(.44f,.32f,.38f), Wood);
            sign.SetActive(false); crate.SetActive(false);
            venues[index] = new Venue
            {
                En = en, Pt = pt, Kiosk = kiosk, Plan = CostaInteriorPlan.Find(entry), Clerk = clerk, Lamp = lamp, Reactions = reactions,
                WorkStart = clerkStart, WorkEnd = clerkStart + Vector3.right * 1.13f,
                Threshold = limite, StreetSign = sign, Crate = crate,
                JuntoDaPorta = Vector3.Lerp(clerkStart, limite, .75f),
                AlvoDaMao = limite + Vector3.up * .62f,
                FrenteDoTerminal = kiosk + Vector3.back * .6f,
                AlvoDoRaio = kiosk + Vector3.up * 1.20f
            };

            Vector3 nook = entry + new Vector3(side * (index == 5 ? -3.7f : -5.3f), 0, depth + .65f);
            switch (index)
            {
                case 0:
                    Seating(nook, Green);
                    art.MarkFootFloor(art.Box("Reception rug", nook + new Vector3(0,.048f,.78f), new(3.2f,.014f,2.5f),
                        new Color(.48f,.27f,.23f)), CostaAcousticScene.Floor.Carpet);
                    break;
                case 1:
                    Shelf(nook, Bronze, true);
                    break;
                case 2:
                    art.Box("Exhibit plinth", nook + Vector3.up * .44f, new(.91f,.88f,.88f), Linen, true);
                    art.Part(root, PrimitiveType.Capsule, "Ceramic vessel", nook + Vector3.up * 1.10f, new(.40f,.30f,.40f), Bronze);
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 pos = nook + new Vector3(i * .85f, 1.37f, 1.8f);
                        art.Box("Exhibition divider panel", pos, new(.72f,1.45f,.11f), Wood, true);
                        art.Box("Mounted canvas", pos + Vector3.back * .067f, new(.57f,.73f,.018f),
                            Color.Lerp(Linen, Green, i * .31f));
                    }
                    break;
                case 3:
                    Shelf(nook, Screen, false);
                    break;
                case 4:
                    Seating(nook, Screen);
                    break;
                case 5:
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 table = nook + Vector3.forward * (i * 1.64f);
                        art.Box("Cafe table", table + Vector3.up * .67f, new(.95f,.12f,.79f), Wood, true);
                        art.Box("Cafe table pedestal", table + Vector3.up * .33f, new(.20f,.65f,.2f), Bronze);
                        art.Part(root, PrimitiveType.Cylinder, "Cup", table + new Vector3(.19f,.80f,.08f),
                            new(.12f,.068f,.12f), Linen);
                        art.Box("Cafe chair", table + new Vector3(-.68f,.23f,0), new(.39f,.46f,.41f), Green, true);
                    }
                    break;
            }
        }

        private void Seating(Vector3 at, Color upholstery)
        {
            art.Box("Upholstered bench", at + Vector3.up * .28f, new(1.70f, .55f, .67f), upholstery, true);
            art.Box("Bench back", at + new Vector3(0, .62f, .29f), new(1.70f, .55f, .16f), upholstery);
            art.Box("Low visitor table", at + new Vector3(0,.27f,-.84f), new(.94f,.54f,.58f), Wood, true);
            art.Box("Visitor brochures", at + new Vector3(.15f,.565f,-.84f), new(.27f,.052f,.18f), Linen);
        }

        private void Shelf(Vector3 at, Color display, bool jewels)
        {
            art.Box("Display cabinet", at + Vector3.up * .46f, new(1.81f,.92f,.57f), Wood, true);
            art.Box("Display shelf", at + new Vector3(0,1.48f,.25f), new(1.79f,1.13f,.08f), Wood);
            for (int level = 0; level < 2; level++)
            {
                float y = 1.03f + level * .48f;
                art.Box("Shelf rail", at + Vector3.up * y, new(1.81f,.08f,.58f), Linen);
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 stock = at + new Vector3(i * .52f, y + .16f, .01f);
                    if (jewels)
                        art.Part(root, PrimitiveType.Sphere, "Jewellery display", stock, new(.16f,.12f,.15f), display,
                            finish: HarborBlockout.Finish.Metal);
                    else
                    {
                        art.Box("Computer display", stock, new(.30f,.22f,.065f), display,
                            finish: HarborBlockout.Finish.Glass);
                        art.Box("Device stand", stock + Vector3.down * .13f, new(.16f,.04f,.12f), Bronze);
                    }
                }
            }
        }

        internal bool DestinoDeCliente(int id, Vector3 origem, float hour, out Vector3 destino)
        {
            destino = default;
            float melhor = 45f * 45f;
            Vector3 deslocamento = new(((id % 5) - 2) * .65f, 0f, -1.2f);
            for (int i = 0; i < venues.Length; i++)
            {
                Venue local = venues[i];
                if (local.Plan?.IsOpen(hour) == false)
                    continue;
                Vector3 ponto = local.Threshold + deslocamento;
                float d = (origem - ponto).sqrMagnitude;
                if (d >= melhor) continue;
                melhor = d;
                destino = ponto;
            }
            return melhor < 45f * 45f;
        }

        internal void Update(float hour, Vector3 viewer)
        {
            venueHour = hour;
            if (viewerCamera == null) viewerCamera = Camera.main;
            if (!replicated) visibility.Solo(viewer, viewerCamera);
            float agora = Time.unscaledTime;
            bool rethink = agora >= updateAt;
            // Em rede só existem os terminais e a apresentação dos estabelecimentos.
            // A hora dos prompts continua atual mesmo entre duas amostras de luz.
            if (replicated && !rethink) return;
            if (rethink) updateAt = agora + .13f;
            float night = rethink ? HarborDaylight.CityNight(hour) : 0f;
            for (int i = 0; i < venues.Length; i++)
            {
                Venue venue = venues[i];
                CostaNpcReactions reaction = venue.Reactions;
                float distSqr = (viewer - venue.Kiosk).sqrMagnitude;
                bool nearby = distSqr < 42 * 42;
                var plan = venue.Plan;
                float open = plan?.IsOpen(hour) != false ? 1 : 0;
                float afterOpen = 24f;
                if (rethink)
                {
                    float activity = plan == null || open == 0f ? 1f : CostaVenueLighting.OpeningLight(hour, plan.Opens, plan.Closes);
                    if (plan != null) afterOpen = Mathf.Repeat(hour - plan.Opens, 24f);
                    bool abertaPerto = nearby && open > .5f;
                    bool iluminar = nearby && (open > .5f || night > .26f);
                    if (venue.Lamp.enabled != iluminar) venue.Lamp.enabled = iluminar;
                    float intensidade = open > .5f ? Mathf.Lerp(.55f, Mathf.Lerp(1.4f, 2.6f, night), activity)
                        : night * .32f;
                    if (venue.Lamp.intensity != intensidade) venue.Lamp.intensity = intensidade;
                    if (venue.StreetSign.activeSelf != abertaPerto) venue.StreetSign.SetActive(abertaPerto);
                    bool caixaVisivel = abertaPerto && afterOpen < .72f;
                    if (venue.Crate.activeSelf != caixaVisivel) venue.Crate.SetActive(caixaVisivel);
                }
                // Atendentes de balcão ainda não fazem parte do snapshot de rua.
                // O integrador os desliga online em TODOS os peers, preservando apenas luzes/terminais.
                if (replicated) continue;
                if (!reaction.Alive)
                {
                    if (venue.ReplaceAfter == 0) venue.ReplaceAfter = Time.time + 120f;
                    if (reaction.DespawnReady && venue.Clerk.Root.gameObject.activeSelf &&
                        visibility.CanChange(venue.Clerk.Root.position, venue.Clerk.Root, 12))
                        venue.Clerk.Root.gameObject.SetActive(false);
                    // Outra vida só pode aparecer após reset explícito e fora da vista.
                    if (Time.time >= venue.ReplaceAfter && !venue.Clerk.Root.gameObject.activeSelf &&
                        visibility.CanChange(venue.WorkStart, venue.Clerk.Root, 18))
                    {
                        reaction.ResetForSpawn(65);
                        venue.Clerk.Root.position = venue.WorkStart;
                        venue.ReplaceAfter = 0;
                    }
                    continue;
                }
                bool visible = nearby && open > .06f;
                GameObject atendente = venue.Clerk.Root.gameObject;
                bool ativo = atendente.activeSelf;
                if (ativo != visible && visibility.CanChange(venue.Clerk.Root.position, venue.Clerk.Root, 12))
                {
                    atendente.SetActive(visible);
                    ativo = atendente.activeSelf; // OnEnable/OnDisable pode mudar o estado.
                }
                if (!ativo || reaction.IsLaunched || reaction.IsRecovering ||
                    reaction.IsIntimidated || reaction.Surrender != CostaNpcReactions.SurrenderState.None)
                    continue;

                // O turno e a caminhada dependem da hora absoluta, não de passos acumulados.
                float phase = Mathf.Repeat(hour * 3.75f + i * .71f, 4);
                float walk = phase < 1 ? Mathf.SmoothStep(0, 1, phase)
                    : phase < 2 ? 1 : phase < 3 ? 1 - Mathf.SmoothStep(0, 1, phase - 2) : 0;
                if (!rethink && plan != null) afterOpen = Mathf.Repeat(hour - plan.Opens, 24f);
                float beforeClose = plan == null ? 24f : Mathf.Repeat(plan.Closes - hour, 24f);
                float turno = Mathf.Max(1f - Mathf.Clamp01(afterOpen / .48f),
                    1f - Mathf.Clamp01(beforeClose / .36f)) * open;
                Vector3 position = Vector3.Lerp(Vector3.Lerp(venue.WorkStart, venue.WorkEnd, walk * open), venue.JuntoDaPorta, turno);
                Transform raiz = venue.Clerk.Root;
                Vector3 travel = position - raiz.position;
                float deslocamento2 = travel.sqrMagnitude;
                // Reach atua no esqueleto, não move a raiz do atendente.
                if (turno > .7f && deslocamento2 < .51f && distSqr < 18f * 18f)
                    venue.Clerk.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.PingPong(Time.time * .64f, 1f),
                        venue.AlvoDaMao);
                bool caminhar = deslocamento2 is > .000002f and < .3025f;
                Quaternion alvo = caminhar ? (travel.x > 0 ? rumoDireita : rumoEsquerda) : rumoBalcao;
                Quaternion anterior = raiz.rotation;
                Quaternion novo = Quaternion.RotateTowards(anterior, alvo, Time.unscaledDeltaTime * (caminhar ? 230f : 185f));
                if (!novo.Equals(anterior)) raiz.rotation = novo;
                if (caminhar)
                    venue.Clerk.AnimateDistance(HarborCharacter.Motion.Walk, distSqr, .62f);
                else
                    venue.Clerk.AnimateDistance(HarborCharacter.Motion.Idle, distSqr);
                // Amostre depois da animação. A varredura síncrona não move a
                // raiz; use exatamente a mesma origem na validação e aplicação.
                Vector3 origem = raiz.position;
                Vector3 step = Vector3.ClampMagnitude(position - origem, Time.deltaTime * .65f);
                if (step.sqrMagnitude > .000001f &&
                    !Physics.SphereCast(origem + Vector3.up * .9f, .28f, step.normalized,
                        out _, step.magnitude + .05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    raiz.position = origem + step;
            }
        }

        internal Transform NearestSpeaker(Vector3 listener)
        {
            Transform speaker = null;
            float range = 22 * 22;
            foreach (Venue venue in venues)
            {
                Transform clerk = venue.Clerk.Root;
                if (!clerk.gameObject.activeInHierarchy) continue;
                float distance = (clerk.position - listener).sqrMagnitude;
                if (distance < range)
                {
                    speaker = clerk;
                    range = distance;
                }
            }
            return speaker;
        }

        internal bool Use(Vector3 player)
        {
            int index = Find(player);
            if (index < 0 || venues[index].Plan?.IsOpen(venueHour) == false)
                return false;
            notice = index switch
            {
                0 => L("Atlântico: reception, guest lounge and sea view.", "Atlântico: recepção, sala de hóspedes e vista para o mar."),
                1 => L("Áurea: coastal gems and handcrafted pieces.", "Áurea: gemas da costa e peças artesanais."),
                2 => L("Museum: maritime trade and the Old Quay collection.", "Museu: comércio marítimo e coleção do Cais Velho."),
                3 => L("Showroom: compact computers and graphics workstations.", "Mostruário: computadores compactos e estações gráficas."),
                4 => L("Santa Luz station: public service and lost property.", "Delegacia de Santa Luz: atendimento e achados e perdidos."),
                _ => L("Café da Praça: espresso, fresh bread and orange cake.", "Café da Praça: espresso, pão fresco e bolo de laranja.")
            };
            noticeUntil = Time.unscaledTime + 4;
            return true;
        }

        internal string Prompt(Vector3 player)
        {
            int index = Find(player);
            return index < 0 || venues[index].Plan?.IsOpen(venueHour) == false ? "" : L(venues[index].En, venues[index].Pt);
        }

        internal string Notice => Time.unscaledTime < noticeUntil ? notice : "";

        private int Find(Vector3 player)
        {
            for (int i = 0; i < venues.Length; i++)
            {
                Venue venue = venues[i];
                if ((player - venue.FrenteDoTerminal).sqrMagnitude < 1.2f * 1.2f &&
                    !Physics.Linecast(player + Vector3.up * 1.18f, venue.AlvoDoRaio,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    return i;
            }
            return -1;
        }

        internal void Release()
        {
            foreach (Venue venue in venues)
                venue?.Clerk.Release();
        }
    }
}
