using System.Collections;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // A primeira peça nova já passou por Part, que conserva o cubo original.
        internal Mesh FormaDoInterior(string nome, Vector3 escala) =>
            Talha(nome, PrimitiveType.Cube, escala) ?? cubeMesh;
    }

    internal sealed partial class CostaInteriors
    {
        private readonly CostaLuzDoPiso luzDoPiso = new();
        private readonly CostaReboteInterior reboteInterior = new();
        private static readonly ProfilerMarker Sondagem = new("Costa.City.Interior.Survey");
        private static readonly ProfilerMarker Montagem = new("Costa.City.Interior.Dress");
        internal int LoadedFloors { get; private set; }
        private int nucleoEmExposicao = -1;
        private int proximaZonaSonora = -1;
        private float proximaConversaInterior;
        private Vector3 ultimoObservadorStreaming, ultimoSegundoStreaming;
        private float ultimaSondagem;
        private bool observadorStreamingValido, segundoStreamingValido;

        private readonly struct PecaDeSala
        {
            internal readonly Renderer Desenho;
            internal readonly MeshFilter Filtro;
            internal PecaDeSala(GameObject objeto) =>
                (Desenho, Filtro) = (objeto.GetComponent<Renderer>(), objeto.GetComponent<MeshFilter>());
            internal bool Integra => Desenho != null && Filtro != null;
            internal void Descartar()
            {
                if (Desenho != null) Object.Destroy(Desenho.gameObject);
                else if (Filtro != null) Object.Destroy(Filtro.gameObject);
            }
        }

        // Um ou dois andares de objetos vazios, separados dos andares quentes
        // (que mantêm seu conteúdo intacto). Sem portas, NPCs, espelhos ou colisores.
        private readonly CostaReservaInterior<PecaDeSala> mobilia = new(48, p => p.Descartar());
        private readonly CostaReservaInterior<Light> lampadas = new(4,
            l => { if (l != null) Object.Destroy(l.gameObject); });

        private void LimitarReserva(bool low, bool memoria)
        {
            int andares = memoria ? 0 : low || Application.isMobilePlatform ? 1 : 2;
            mobilia.Limitar(24 * andares);
            lampadas.Limitar(2 * andares);
        }

        // A câmera não precisa de outro NPC. Enquanto o interior termina
        // de vestir a sala, a guia pode falar fora de quadro.
        internal HarborCharacter GuiaDaExposicao(int capitulo)
        {
            if ((uint)capitulo >= (uint)CostaInteriorPlan.Bancos.Length) return null;
            var guia = buildings[CostaInteriorPlan.All.Length + capitulo].Rooms[0].Visitor?.Body;
            return guia?.Root != null && guia.Root.gameObject.activeInHierarchy ? guia : null;
        }

        internal void ApresentarNucleoDoBanco(int capitulo)
        {
            if (nucleoEmExposicao == capitulo)
                return;
            nucleoEmExposicao = capitulo;
            for (int i = 0; i < CostaInteriorPlan.Bancos.Length; i++)
            {
                Transform nucleo = buildings[CostaInteriorPlan.All.Length + i].Rooms[0].NucleoBanco;
                if (nucleo != null)
                    nucleo.gameObject.SetActive(i == capitulo);
            }
        }

        internal void Stream(Vector3 viewer, float hour, bool running, bool low, float audioVolume, HarborWeather.Conditions clima,
            bool pressaoMemoria = false,
            Vector3? segundo = null)
        {
            LimitarReserva(low, pressaoMemoria);
            float now = Time.unscaledTime;
            if (running || stream != null)
            {
                if (running && now >= nextSurvey)
                {
                    nextSurvey = now + .18f;
                    float dt = now - ultimaSondagem;
                    bool leve = low || Application.isMobilePlatform;
                    Vector3 Prever(Vector3 posicao, Vector3 ultima, bool valido)
                    {
                        if (!valido) return posicao;
                        Vector3 trecho = posicao - ultima;
                        trecho.y = 0f;
                        float fator = CostaOrcamentoExterior.FatorDeAntecipacao(trecho.sqrMagnitude, dt, leve, pressaoMemoria);
                        return fator > 0f ? posicao + trecho * fator : posicao;
                    }
                    Vector3 frente = Prever(viewer, ultimoObservadorStreaming, observadorStreamingValido);
                    Vector3 frente2 = segundo.HasValue
                        ? Prever(segundo.Value, ultimoSegundoStreaming, segundoStreamingValido) : default;
                    ultimaSondagem = now;
                    ultimoObservadorStreaming = viewer;
                    ultimoSegundoStreaming = segundo.GetValueOrDefault();
                    observadorStreamingValido = true;
                    segundoStreamingValido = segundo.HasValue;
                    using (Sondagem.Auto())
                        Survey(viewer, frente, low, now, segundo, frente2);
                }
                if (stream != null)
                {
                    bool continua;
                    using (Montagem.Auto())
                        continua = stream.MoveNext();
                    if (!continua)
                    {
                        MarcarCarregado(loading);
                        EncerrarConstrucao(false);
                    }
                }
            }

            if (!running)
                observadorStreamingValido = segundoStreamingValido = false;
            else if (!segundo.HasValue)
                segundoStreamingValido = false;
            if (now >= nextEviction)
            {
                nextEviction = now + .32f;
                int limiteQuente = pressaoMemoria ? 0 : low || Application.isMobilePlatform ? 1 : 2;
                for (int i = quentes.Count - 1; i >= 0; i--)
                    if (now >= quentes[i].GuardadoAte || i < quentes.Count - limiteQuente)
                    {
                        DestruirDecoracao(quentes[i]);
                        quentes.RemoveAt(i);
                    }
                // Vários por tick (limitado): após teleporte o restante sai nas próximas revisões.
                int limiteDespejo = pressaoMemoria ? 8 : 4;
                int despejados = 0;
                for (int i = 0; i < andaresCarregados.Count && despejados < limiteDespejo;)
                {
                    RoomSet room = andaresCarregados[i];
                    if (now - room.LastNeeded <= (pressaoMemoria ? 2.5f : low ? 5f : 12f))
                    {
                        i++;
                        continue;
                    }
                    Evict(room, now, limiteQuente);
                    despejados++;
                }
            }

            bool rethink = now >= nextNpc;
            if (rethink)
                nextNpc = now + .28f;
            bool luzEconomica = rethink && (low || Application.isMobilePlatform);
            float noite = rethink ? HarborDaylight.CityNight(hour) : 0f;
            float altura = rethink ? HarborDaylight.SolarHeight(hour) : 0f;
            float entradaDiurna = rethink ? CostaLuzDetalhe.EntradaDiurna(altura, clima.Clouds, clima.Rain) : 0f;
            Color corDaFachada = rethink ? CostaLuzDetalhe.CorDaFachada(altura, clima.Clouds) : default;
            bool reboteAtivo = running && !low && !pressaoMemoria && !Application.isMobilePlatform &&
                CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox;
            bool reposicionarRebote = rethink && reboteAtivo;
            for (int i = 0; i < andaresCarregados.Count; i++)
            {
                RoomSet room = andaresCarregados[i];
                if (!rethink && (!running || room.Visitor == null))
                    continue;
                int b = room.Predio, level = room.Andar;
                Building building = buildings[b];
                Vector3 centro = room.CentroDeAtendimento, maisProximo = viewer;
                float alcance2 = low ? 14 * 14 : 22 * 22;
                float distance = running && Mathf.Abs(viewer.y - centro.y) < 2.2f
                    ? (viewer - centro).sqrMagnitude : float.PositiveInfinity;
                bool active = distance < alcance2;
                if (running && segundo is Vector3 outro && Mathf.Abs(outro.y - centro.y) < 2.2f)
                {
                    float d2 = (outro - centro).sqrMagnitude;
                    if (d2 < alcance2 && (!active || d2 < distance))
                    {
                        maisProximo = outro;
                        distance = d2;
                        active = true;
                    }
                }
                if (rethink)
                {
                    State state = b < States.Length ? States[b] : null;
                    AtualizarLuzes(room, building.Plan, ((state?.lights ?? 3) >> (level * 2)) & 3,
                        maisProximo, active, luzEconomica, hour, noite, level, entradaDiurna, corDaFachada);
                    bool assadaAtiva = active && !luzEconomica && !pressaoMemoria && level > 0 && room.Visuals != null;
                    if (assadaAtiva && !room.TentouLuzAssada)
                    {
                        room.TentouLuzAssada = true;
                        room.LuzAssada = luzDoPiso.Montar(room.Visuals, building.Plan, level);
                    }
                    luzDoPiso.Aplicar(room.LuzAssada, room.Lights, assadaAtiva, building.Plan,
                        entradaDiurna, corDaFachada, ref room.MemoriaLuzAssada);
                    if (reposicionarRebote && active && room.Lights != null && building.Plan.Contains(viewer) &&
                        Mathf.Abs(viewer.y - building.Plan.Y(level)) <= 1.45f)
                    {
                        reboteInterior.Amostrar(building.Plan, level, room.Lights, viewer);
                        reposicionarRebote = false;
                    }
                    if (room.Screen != null)
                    {
                        bool ligada = ((state?.computers ?? 0) & (1 << level)) != 0;
                        if (room.Screen.enabled != ligada) room.Screen.enabled = ligada;
                    }
                    if (active && building.Plan.IsOpen(hour) && level == RoutineFloor(building.Plan, hour))
                        UpdateVisitor(room, building.Plan, level, hour);
                    else
                        ReturnVisitor(room);
                }
                if (active && room.Visitor != null)
                {
                    // Exhibition guides intentionally have no active NavMesh agent.
                    Visitor visitor = room.Visitor;
                    if (visitor.Agent.isActiveAndEnabled && visitor.Agent.isOnNavMesh &&
                        visitor.Agent.velocity.sqrMagnitude > .01f)
                        visitor.Body.AnimateDistance(HarborCharacter.Motion.Walk, distance, .75f);
                    else
                        visitor.Body.AnimateDistance(HarborCharacter.Motion.Idle, distance);
                }
            }
            if (reposicionarRebote)
                reboteInterior.Amostrar(null, 0, null, default);
            reboteInterior.Atualizar(root, reboteAtivo, Time.unscaledDeltaTime);
            UpdateAmbience(viewer, running ? audioVolume : 0, rethink);
        }

        private static (Color Cor, float Dia, float Noite, float Abertura, float Alcance, float Fechado)
            PerfilDoLocal(CostaInteriorPlan.Use use) => use switch
            {
                CostaInteriorPlan.Use.Hospital => (new Color(.81f, .94f, 1f), 4.05f, 4.45f, 158f, 9.2f, .86f),
                CostaInteriorPlan.Use.Station => (new Color(.68f, .85f, 1f), 3.15f, 4.12f, 145f, 8.7f, .52f),
                CostaInteriorPlan.Use.Office => (new Color(.79f, .91f, 1f), 3.65f, 4.3f, 151f, 8.8f, .27f),
                CostaInteriorPlan.Use.Garage => (new Color(.74f, .86f, .88f), 4.0f, 4.55f, 142f, 8.9f, .38f),
                CostaInteriorPlan.Use.Museum => (new Color(1f, .86f, .63f), 3.25f, 4.1f, 132f, 8.2f, .24f),
                CostaInteriorPlan.Use.Hotel => (new Color(1f, .79f, .55f), 2.65f, 3.85f, 139f, 8f, .53f),
                CostaInteriorPlan.Use.Apartment => (new Color(1f, .78f, .51f), 2.0f, 3.2f, 122f, 7.4f, .48f),
                CostaInteriorPlan.Use.Restaurant => (new Color(1f, .62f, .34f), 2.45f, 3.85f, 126f, 7.2f, .23f),
                CostaInteriorPlan.Use.Banco => (new Color(.72f, .93f, .95f), 3.35f, 4.2f, 149f, 8.7f, .29f),
                _ => (new Color(1f, .9f, .73f), 3.25f, 4.1f, 148f, 8.4f, .29f)
            };

        private static void AtualizarLuzes(RoomSet room, CostaInteriorPlan plan, int switches, Vector3 viewer,
            bool active, bool economico, float hour, float noite, int level, float entradaDiurna, Color corDaFachada)
        {
            if (active && economico && Mathf.Abs(viewer.y - plan.Y(level) - .05f) > CostaInteriorPlan.Rise * .5f)
                active = false;
            if (!active || switches == 0)
            {
                foreach (Light luz in room.Lights)
                    if (luz.enabled) luz.enabled = false;
                return;
            }
            if (economico && switches == 3)
            {
                float primeira = (room.Lights[0].transform.position - viewer).sqrMagnitude;
                float segunda = (room.Lights[1].transform.position - viewer).sqrMagnitude;
                switches = primeira <= segunda ? 1 : 2;
            }

            var perfil = PerfilDoLocal(plan.Purpose);
            Color branca = Color.Lerp(new Color(.93f, .96f, 1f), perfil.Cor,
                plan.Purpose is CostaInteriorPlan.Use.Restaurant or CostaInteriorPlan.Use.Apartment ? .70f : .42f);
            Color noturna = Color.Lerp(perfil.Cor, plan.Accent,
                plan.Purpose is CostaInteriorPlan.Use.Hospital or CostaInteriorPlan.Use.Office ? .05f : .17f);
            float atividade = CostaVenueLighting.OpeningLight(hour, plan.Opens, plan.Closes);
            float intensidade = Mathf.Lerp(perfil.Dia, perfil.Noite, noite) *
                Mathf.Lerp(perfil.Fechado, 1f, atividade);
            Color preenchimento = plan.Purpose switch
            {
                CostaInteriorPlan.Use.Restaurant => new Color(1f, .48f, .25f),
                CostaInteriorPlan.Use.Hotel or CostaInteriorPlan.Use.Apartment => new Color(1f, .70f, .47f),
                CostaInteriorPlan.Use.Museum => new Color(1f, .90f, .66f),
                CostaInteriorPlan.Use.Garage or CostaInteriorPlan.Use.Station => new Color(.55f, .79f, 1f),
                CostaInteriorPlan.Use.Office or CostaInteriorPlan.Use.Hospital => new Color(.81f, .91f, 1f),
                _ => Color.Lerp(perfil.Cor, plan.Accent, .22f)
            };
            float luzDaFrente = entradaDiurna * plan.AberturaDaFachada;
            for (int zone = 0; zone < room.Lights.Length; zone++)
            {
                Light lamp = room.Lights[zone];
                bool ligada = (switches & (1 << zone)) != 0;
                if (lamp.enabled != ligada) lamp.enabled = ligada;
                if (!ligada)
                    continue;
                Color baseZone = Color.Lerp(branca, noturna, noite * (zone == 0 ? .7f : 1f));
                bool acolhedor = plan.Purpose is CostaInteriorPlan.Use.Restaurant or CostaInteriorPlan.Use.Apartment;
                Color cor = zone == 0 ? baseZone : Color.Lerp(baseZone, preenchimento,
                    acolhedor ? Mathf.Lerp(.25f, .52f, noite) : Mathf.Lerp(.18f, .46f, noite));
                if (zone == 0 && level == 0 && noite > .15f && atividade > 0f)
                {
                    var vitrine = plan.Entry == CostaInteriorPlan.Cafe ? CostaLuzDetalhe.Vitrine.Cafe :
                        plan.Entry == CostaCity.Jeweler ? CostaLuzDetalhe.Vitrine.Joalheria :
                        plan.Entry == CostaCity.Electronics ? CostaLuzDetalhe.Vitrine.Informatica :
                        CostaLuzDetalhe.Vitrine.Padrao;
                    cor = CostaLuzDetalhe.TomDaVitrine(cor, vitrine, noite, atividade);
                }
                // Reusar a iluminação direta que já existe, inclusive no
                // perfil leve. Não ligar uma luminária que o jogador apagou.
                Color novaCor = Color.Lerp(cor, corDaFachada, luzDaFrente * (zone == 0 ? .26f : .07f));
                float novaIntensidade = intensidade * (economico || zone == 0 ? 1f : .67f);
                ref var ultima = ref (zone == 0 ? ref room.Luz0 : ref room.Luz1);
                if (!ultima.Valida || !novaCor.Equals(ultima.Cor)) lamp.color = novaCor;
                if (!ultima.Valida || novaIntensidade != ultima.Intensidade) lamp.intensity = novaIntensidade;
                ultima = new LuzDaSalaAplicada { Valida = true, Cor = novaCor, Intensidade = novaIntensidade };
            }
        }

        // Faixas conservadoras das plantas imutáveis, sem alocar por consulta.
        // 1 m de folga evita alterar comparações estritas nas bordas. A planta
        // e as distâncias originais ainda decidem toda a proximidade em 3D.
        private static readonly ulong[][] faixasInteriores = CriarFaixasInteriores();
        private const int TamanhoFaixaInterior = 16;
        private const int InicioFaixasInteriores = -16;
        private const int FimFaixasInteriores = 64;
        private const int NumeroFaixasInteriores = FimFaixasInteriores - InicioFaixasInteriores;
        private static ulong[][] CriarFaixasInteriores()
        {
            int quantidade = CostaInteriorPlan.All.Length + CostaInteriorPlan.Bancos.Length;
            if (quantidade > 64) return null;
            var resultado = new ulong[3][];
            for (int modo = 0; modo < resultado.Length; modo++)
            {
                ulong[] faixa = resultado[modo] = new ulong[NumeroFaixasInteriores];
                float margem = modo == 0 ? 7f : modo == 1 ? 40f : 19f;
                for (int i = 0; i < quantidade; i++)
                {
                    var p = i < CostaInteriorPlan.All.Length ? CostaInteriorPlan.All[i] :
                        CostaInteriorPlan.Bancos[i - CostaInteriorPlan.All.Length];
                    // A soleira também pode acionar a passagem por proximidade,
                    // mesmo quando se está fora da caixa de Contains.
                    float min = (modo == 0 ? Mathf.Min(p.Front, p.Entrance.z) : p.Front) - margem;
                    float max = (modo == 0 ? Mathf.Max(p.Back, p.Entrance.z) : p.Back) + margem;
                    if (!(min >= InicioFaixasInteriores * TamanhoFaixaInterior &&
                        max < FimFaixasInteriores * TamanhoFaixaInterior && max >= min)) return null;
                    int primeiro = Mathf.FloorToInt(min / TamanhoFaixaInterior) - InicioFaixasInteriores;
                    int ultimo = Mathf.FloorToInt(max / TamanhoFaixaInterior) - InicioFaixasInteriores;
                    for (int j = primeiro; j <= ultimo; j++) faixa[j] |= 1UL << i;
                }
            }
            return resultado;
        }

        private ulong FaixaInterior(float z, int modo)
        {
            if (faixasInteriores == null || float.IsNaN(z) || float.IsInfinity(z))
                return buildings.Length < 64 ? (1UL << buildings.Length) - 1UL : ulong.MaxValue;
            if (z < InicioFaixasInteriores * TamanhoFaixaInterior ||
                z >= FimFaixasInteriores * TamanhoFaixaInterior) return 0UL;
            return faixasInteriores[modo][Mathf.FloorToInt(z / TamanhoFaixaInterior) - InicioFaixasInteriores];
        }

        private void Survey(Vector3 principal, Vector3 previsto, bool low, float now, Vector3? segundo, Vector3 previsto2)
        {
            float best = float.PositiveInfinity;
            Building candidate = null;
            int floor = 0;
            // As duas vistas aquecem os andares, mas compartilham uma fila e um orçamento.
            for (int vista = 0; vista < (segundo.HasValue ? 2 : 1); vista++)
            {
                Vector3 viewer = vista == 0 ? principal : segundo.Value;
                Vector3 frente = vista == 0 ? previsto : previsto2;
                ulong candidatos = FaixaInterior(viewer.z, 1) | FaixaInterior(frente.z, 2);
                if (passagemPredio >= 0 && passagemPredio < 64) candidatos |= 1UL << passagemPredio;
                // Percorre ids na mesma ordem para preservar desempates.
                for (int i = 0; i < buildings.Length && (candidatos != 0 || buildings.Length > 64); i++, candidatos >>= 1)
                {
                    if (buildings.Length <= 64 && (candidatos & 1UL) == 0) continue;
                    Building building = buildings[i];
                    State state = i < States.Length ? States[i] : null;
                    CostaInteriorPlan p = building.Plan;
                    float dx = viewer.x - Mathf.Clamp(viewer.x, p.Left, p.Right);
                    float dz = viewer.z - Mathf.Clamp(viewer.z, p.Front, p.Back);
                    float horizontal = dx*dx + dz*dz;
                    bool inside = p.Contains(viewer, .5f);
                    float px = frente.x - Mathf.Clamp(frente.x, p.Left, p.Right);
                    float pz = frente.z - Mathf.Clamp(frente.z, p.Front, p.Back);
                    float adiantado = px * px + pz * pz;
                    // Fora do prédio só o térreo é candidato, exceto a passagem
                    // real do outro jogador. Nunca descarte o destino do elevador.
                    int passagem = i == passagemPredio ? passagemAndar : -1;
                    bool terreo = !inside && viewer.y < 5f && horizontal < (low ? 26 * 26 : 39 * 39);
                    bool preCarregar = !inside && viewer.y < 5f && adiantado < 18f * 18f &&
                        adiantado + 64f < horizontal;
                    if (!inside && !terreo && !preCarregar && passagem < 0)
                        continue;
                    int nearest = Mathf.Clamp(Mathf.FloorToInt((viewer.y - CostaInteriorPlan.Base + .16f) /
                        CostaInteriorPlan.Rise), 0, p.Levels - 1);
                    int destination = inside && state?.moving == true && p.InCabin(viewer, state.height)
                        ? state.target : -1;
                    float doorDistance = inside ? 0f : (viewer - p.Entrance).sqrMagnitude;
                    bool atDoor = !inside && doorDistance < 13f*13f &&
                        (state?.open == true || p.Contains(viewer, 3.5f));
                    int fim = inside || passagem > 0 ? building.Rooms.Length : 1;
                    for (int level = 0; level < fim; level++)
                    {
                        int above = Mathf.Abs(nearest - level);
                        bool portaDeAgora = level == passagem;
                        bool arriving = level == destination;
                        bool want = inside ? above <= 1 : level == 0 && (terreo || preCarregar);
                        if (!want && !arriving && !portaDeAgora)
                            continue;
                        RoomSet room = building.Rooms[level];
                        room.LastNeeded = now;
                        float weight = portaDeAgora ? -300f : arriving ? -240f : inside && above == 0 ? -190f :
                            atDoor ? -160f + doorDistance * .20f :
                            Mathf.Min(horizontal, preCarregar ? adiantado + 64f : horizontal) + above * 90f;
                        if (room.Ready || weight >= best)
                            continue;
                        candidate = building;
                        floor = level;
                        best = weight;
                    }
                }
            }
            // Survey just refreshed LastNeeded for every relevant floor.
            // Do not cancel a build that still matters, even if another floor scored higher.
            if (stream != null)
            {
                if (loading.LastNeeded == now)
                    return;
                EncerrarConstrucao(true);
            }
            if (candidate == null)
                return;
            RoomSet selected = candidate.Rooms[floor];
            if (selected.Visuals != null && quentes.Remove(selected))
            {
                selected.Visuals.gameObject.SetActive(true);
                MarcarCarregado(selected);
                nextNpc = 0f; // Reapply current switches, lights and visitors this frame.
                return;
            }
            loading = selected;
            stream = Dress(candidate, floor, low || Application.isMobilePlatform);
        }

        private void EncerrarConstrucao(bool descartar)
        {
            (stream as System.IDisposable)?.Dispose();
            stream = null;
            if (descartar && loading != null)
                DestruirDecoracao(loading);
            loading = null;
        }

        private IEnumerator Dress(Building building, int level, bool economico)
        {
            CostaInteriorPlan p = building.Plan;
            RoomSet room = building.Rooms[level];
            room.Visuals = new GameObject("Interior " + p.Purpose + " " + (level + 1)).transform;
            room.Visuals.SetParent(root, false);
            room.Lights ??= new Light[2];
            room.Luz0 = room.Luz1 = default;
            var perfil = PerfilDoLocal(p.Purpose);
            float y = p.Y(level);
            for (int zone = 0; zone < 2; zone++)
            {
                Vector3 control = p.Service(level, zone);
                if (p.Purpose != CostaInteriorPlan.Use.Banco)
                    Decor(room, "Light switch", control + new Vector3(0,1.16f,.20f), new(.13f,.21f,.075f), Linen);
                Vector3 lampPoint = new(p.Entry.x + (zone == 0 ? -1 : 1) * p.Width * .23f, y+2.95f,
                    p.Front + p.Depth * (zone == 0 ? .34f : .67f));
                Vector3 tamanho = p.Purpose switch
                {
                    CostaInteriorPlan.Use.Hospital or CostaInteriorPlan.Use.Garage or CostaInteriorPlan.Use.Office => new(1.28f, .07f, .23f),
                    CostaInteriorPlan.Use.Museum => new(.52f, .17f, .38f),
                    CostaInteriorPlan.Use.Restaurant or CostaInteriorPlan.Use.Apartment => new(.44f, .17f, .44f),
                    _ => new(.96f, .09f, .33f)
                };
                Decor(room, "Ceiling luminaire", lampPoint, tamanho, Color.Lerp(Linen, perfil.Cor, .38f));
                Light lamp = ObterLampada(room.Visuals);
                lamp.transform.position = lampPoint + Vector3.down * .10f;
                lamp.transform.rotation = Quaternion.Euler(90,0,0);
                lamp.type = LightType.Spot;
                lamp.range = perfil.Alcance;
                lamp.spotAngle = perfil.Abertura - (zone == 0 ? 0f : 12f);
                lamp.innerSpotAngle = lamp.spotAngle - (p.Purpose == CostaInteriorPlan.Use.Museum ? 48f : 28f);
                lamp.shadows = LightShadows.None;
                room.Lights[zone] = lamp;
                yield return null;
            }

            if (p.Purpose == CostaInteriorPlan.Use.Banco)
            {
                for (int lote = 0; lote < 3; ++lote)
                {
                    if (lote > 0) yield return null;
                    MontarExposicaoDoBanco(room, p, lote);
                }
                yield break;
            }

            if (building.Cab != null)
            {
                room.FloorNumber = Indicator(room.Visuals, p, level);
                building.IndicatorFloor = -2;
            }

            Vector3 chair = p.Chair(level);
            Decor(room, "Upholstered back", chair + new Vector3(0,.56f,.27f), new(.64f,.64f,.12f), p.Accent);
            Decor(room, "Chair frame", chair + Vector3.up * .09f, new(.56f,.18f,.53f), Metal);
            yield return null;
            Vector3 screen = p.Computer(level) + new Vector3(.54f,1.28f,.61f);
            Decor(room, "Base do monitor", screen + new Vector3(0,-.25f,0), new(.254f,.185f,.169f), Metal);
            Decor(room, "Computer panel", screen, new(.48f,.33f,.09f), Metal);
            room.Screen = Decor(room, "Powered display", screen + Vector3.back * .055f, new(.42f,.26f,.022f), Glass);
            room.Screen.enabled = false;
            Decor(room, "Keyboard", screen + new Vector3(0,-.3275f,-.20f), new(.30f,.025f,.10f), Metal);
            if (p.Purpose is CostaInteriorPlan.Use.Hotel or CostaInteriorPlan.Use.Apartment or CostaInteriorPlan.Use.Hospital)
            {
                yield return null;
                Vector3 mirror = new(p.Right - .188f, p.Y(level) + 1.53f, p.Front + p.Depth * .30f);
                Decor(room, "Mirror frame", mirror, new Vector3(.06f, 1.15f, 1.24f), Metal);
                room.Mirror = art.Mirrors?.Install(room.Visuals, room.Visuals.InverseTransformPoint(mirror + Vector3.left * .042f),
                    Vector3.left, new Vector2(1.12f, 1.03f));
            }
            if (level != 0 || !p.HasOriginalLobby)
            {
                yield return null;
                Furnish(room, p, level, false);
                yield return null;
                Furnish(room, p, level, true);
                // Acessórios só na sala detalhada; Decor usa a raiz descartável
                // do andar. No celular/perfil leve não cria renderers extras.
                if (!economico && (p.Purpose is CostaInteriorPlan.Use.Hotel or CostaInteriorPlan.Use.Apartment))
                {
                    Vector3 cama = FurnitureAt(p, level, true);
                    for (int lado = -1; lado <= 1; lado += 2)
                        Decor(room, "Pillow", cama + new Vector3(lado * .276f, .694f, .576f),
                            new(.519f, .108f, .332f), Linen);
                }
            }
        }

        private void MontarExposicaoDoBanco(RoomSet sala, CostaInteriorPlan plano, int lote)
        {
            int capitulo = plano == CostaInteriorPlan.Bancos[0] ? 0 : 1;
            Vector3 vitrine = plano.NucleoBanco + new Vector3(0, 1.3f, .66f);
            Vector3 mesa = plano.MesaBanco + new Vector3(0, 1f, .68f);
            if (lote == 0)
            {
                Decor(sala, "Visor do caixa", plano.BalcaoBanco + new Vector3(0, 1.34f, .43f),
                    new(.48f, .27f, .05f), plano.Accent);
                art.Sign("CAIXA", plano.BalcaoBanco + new Vector3(0, 1.87f, .44f), .088f, Linen)
                    ?.transform.SetParent(sala.Visuals, true);
                Decor(sala, "Painel do mosaico", mesa + new Vector3(0, .29f, .19f), new(1.45f, .55f, .09f), Metal);
                return;
            }
            if (lote == 1)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3 ficha = mesa + new Vector3((i - 1.5f) * .32f, .14f, -.12f);
                    art.Part(sala.Visuals, i % 2 == 0 ? PrimitiveType.Sphere : PrimitiveType.Cube,
                        "Peça prismática", ficha, new(.2f, .19f, .2f), Color.Lerp(plano.Accent, Linen, i * .18f));
                }
                return;
            }
            Decor(sala, "Aro da exposição", vitrine + Vector3.down * .38f, new(.81f, .12f, .59f), plano.Accent);
            sala.NucleoBanco = art.Part(sala.Visuals, PrimitiveType.Sphere, "Núcleo Cintilante",
                vitrine, new(.51f, .58f, .51f), plano.Accent).transform;
            Decor(sala, "Faixa de luz do núcleo", vitrine, new(.57f, .08f, .56f), Linen)
                .transform.SetParent(sala.NucleoBanco, true);
            sala.NucleoBanco.gameObject.SetActive(nucleoEmExposicao == capitulo);
            art.Sign(capitulo == 0 ? "CÂMARA DA MARÉ" : "CÂMARA DO CREPÚSCULO",
                mesa + new Vector3(0, .88f, .1f), .078f, Linen)?.transform.SetParent(sala.Visuals, true);
            art.Sign("GALERIA DE PRISMAS", new Vector3(plano.Entry.x, 2.1f, plano.Back - .45f),
                .10f, Linen)?.transform.SetParent(sala.Visuals, true);
        }

        private Light ObterLampada(Transform pai)
        {
            Light lamp;
            while (lampadas.Retirar(out lamp) && lamp == null) { }
            if (lamp == null) lamp = new GameObject("Room lighting").AddComponent<Light>();
            lamp.enabled = false;
            lamp.transform.SetParent(pai, false);
            lamp.color = Color.white;
            lamp.intensity = 0f;
            lamp.gameObject.SetActive(true);
            return lamp;
        }

        private Renderer Decor(RoomSet room, string name, Vector3 point, Vector3 size, Color color)
        {
            room.Mobilia ??= new(24);
            while (mobilia.Retirar(out PecaDeSala peca))
            {
                if (!peca.Integra)
                {
                    peca.Descartar();
                    continue;
                }
                Renderer desenho = peca.Desenho;
                Transform t = desenho.transform;
                t.SetParent(room.Visuals, false);
                t.SetLocalPositionAndRotation(point, Quaternion.identity);
                t.localScale = size;
                desenho.gameObject.name = name;
                peca.Filtro.sharedMesh = art.FormaDoInterior(name, size);
                desenho.sharedMaterial = art.MaterialDeCena(color);
                desenho.shadowCastingMode = ShadowCastingMode.Off;
                desenho.enabled = true; // Inclusive se antes era uma tela desligada.
                room.Mobilia.Add(peca);
                desenho.gameObject.SetActive(true);
                return desenho;
            }
            var nova = new PecaDeSala(art.Part(room.Visuals, PrimitiveType.Cube, name, point, size, color));
            nova.Desenho.shadowCastingMode = ShadowCastingMode.Off;
            room.Mobilia.Add(nova);
            return nova.Desenho;
        }

        private void DevolverPecas(RoomSet room)
        {
            if (room.Mobilia != null)
            {
                foreach (PecaDeSala p in room.Mobilia)
                {
                    if (!p.Integra || p.Desenho.transform.childCount != 0 || !mobilia.Guardar(p)) continue;
                    p.Desenho.gameObject.SetActive(false);
                    p.Desenho.SetPropertyBlock(null);
                    p.Desenho.sharedMaterial = null;
                    p.Filtro.sharedMesh = null;
                    p.Desenho.transform.SetParent(root, false);
                }
                room.Mobilia.Clear();
            }
            if (room.Lights == null) return;
            for (int i = 0; i < room.Lights.Length; i++)
            {
                Light lamp = room.Lights[i];
                room.Lights[i] = null;
                if (lamp == null || !lampadas.Guardar(lamp)) continue;
                lamp.enabled = false;
                lamp.gameObject.SetActive(false);
                lamp.transform.SetParent(root, false);
            }
        }

        private void Furnish(RoomSet room, CostaInteriorPlan p, int floor, bool far)
        {
            Vector3 at = FurnitureAt(p,floor,far);
            Color accent = Color.Lerp(p.Accent, Plaster, (floor%3)*.15f);
            switch (p.Purpose)
            {
                case CostaInteriorPlan.Use.Hospital:
                    Decor(room,"Rodízios da cama hospitalar",at+new Vector3(0,.174f,0),new(.86f,.354f,1.74f),Metal);
                    Decor(room,"Bed base",at+new Vector3(0,.43f,0),new(.93f,.18f,1.92f),Metal);
                    Decor(room,"Medical mattress",at+new Vector3(0,.60f,0),new(.92f,.17f,1.87f),Linen);
                    Decor(room,"Pillow",at+new Vector3(0,.73f,.63f),new(.67f,.11f,.39f),Linen);
                    Decor(room,"Bedside cabinet",at+new Vector3(.67f,.44f,.52f),new(.40f,.86f,.42f),accent);
                    Decor(room,"Patient monitor",at+new Vector3(.67f,1.04f,.52f),new(.34f,.29f,.095f),Glass);
                    break;
                case CostaInteriorPlan.Use.Hotel:
                case CostaInteriorPlan.Use.Apartment:
                    Decor(room,far?"Platform bed":"Low sofa",at+Vector3.up*.30f, far ? new(1.29f,.51f,1.88f) : new(1.45f,.59f,.70f),Oak);
                    Decor(room,"Fabric cushion",at+Vector3.up*.57f,far?new(1.25f,.15f,1.82f):new(1.19f,.14f,.60f),Linen);
                    Decor(room,far?"Headboard":"Sofa back",at+new Vector3(0,.70f,far?.89f:.25f),new(1.29f,.70f,.13f),accent);
                    Decor(room,"Oak side cabinet",at+new Vector3(.96f,.41f,.35f),new(.46f,.81f,.48f),Oak);
                    Decor(room,"Reading lamp",at+new Vector3(.96f,.97f,.35f),new(.27f,.29f,.27f),Linen);
                    break;
                case CostaInteriorPlan.Use.Garage:
                    Decor(room,far?"Tool drawers":"Work bench",at+Vector3.up*.43f,new(1.28f,.84f,.59f),accent);
                    Decor(room,"Workbench steel top",at+Vector3.up*.87f,new(1.36f,.08f,.66f),Metal);
                    for(int i=0;i<3;i++)
                        Decor(room,"Spare parts bins",at+new Vector3(-.43f+i*.40f,1.04f,0),new(.27f,.23f,.29f),Metal);
                    break;
                case CostaInteriorPlan.Use.Museum:
                    Decor(room,"Exhibition cabinet",at+Vector3.up*.45f,new(1.28f,.90f,.71f),Oak);
                    Decor(room,"Artifact mount",at+Vector3.up*.99f,new(.37f,.17f,.34f),Linen);
                    Decor(room,"Exhibit frame",at+new Vector3(0,1.44f,.40f),new(.89f,.85f,.10f),accent);
                    Decor(room,"Exhibit panel",at+new Vector3(0,1.44f,.33f),new(.73f,.71f,.03f),Linen);
                    break;
                default:
                    Decor(room,far?"Records and stock shelving":"Service desk",at+Vector3.up*.46f,
                        new(1.37f,.9f,.61f),far?Oak:accent);
                    for (int i=0;i<3;i++)
                        Decor(room, "Storage trays",at+new Vector3(-.46f+i*.43f,.98f,.04f),
                            new(.29f,.13f,.31f),i == 1 ? accent : Linen);
                    // Painel do próprio armário dos 90 cm até a primeira prateleira.
                    // Mantém o topo em 1,915 m e o fundo das bandejas livre.
                    Decor(room,"Upper cabinet",at+new Vector3(0,1.4075f,.26f),new(1.37f,1.015f,.36f),Oak);
                    break;
            }
        }

        private static int RoutineFloor(CostaInteriorPlan p, float hour)
        {
            if (p.Levels == 1)
                return 0;
            if (p.Purpose == CostaInteriorPlan.Use.Apartment)
                return hour < 8 || hour >= 18 ? p.Levels - 1 : 0;
            return hour >= 11 && hour < 15 ? Mathf.Min(1, p.Levels - 1) : 0;
        }

        private void UpdateVisitor(RoomSet room, CostaInteriorPlan p, int level, float hour)
        {
            bool guia = p.Purpose == CostaInteriorPlan.Use.Banco;
            Vector3 entry = guia
                ? p.GuiaBanco + new Vector3(.35f, p.Y(level), .72f)
                : new(p.Entry.x+.20f,p.Y(level),p.Front+p.Depth*.31f);
            int phase = Mathf.FloorToInt(hour * 7 + p.Entry.x * .02f) & 3;
            if (room.Visitor == null)
            {
                if (visitorWardrobe != null)
                {
                    if (!visitorWardrobe.isDone)
                        return;
                    visitorTexture = visitorWardrobe.asset as Texture2D;
                    visitorWardrobe = null;
                }
                if (!guia)
                {
                    if (!NavMesh.SamplePosition(entry, out NavMeshHit point, .9f, NavMesh.AllAreas))
                        return;
                    entry = point.position;
                }
                Visitor visitor = visitors.Count > 0 ? visitors.Pop() : CreateVisitor();
                visitor.Agent.enabled = !guia;
                visitor.Body.Root.SetPositionAndRotation(entry, Quaternion.Euler(0, 180f, 0));
                visitor.Body.Root.gameObject.name = p.Purpose switch
                {
                    CostaInteriorPlan.Use.Apartment => "Morador",
                    CostaInteriorPlan.Use.Hotel => "Hóspede",
                    CostaInteriorPlan.Use.Hospital => "Equipe de atendimento",
                    CostaInteriorPlan.Use.Station => "Policial de plantão",
                    CostaInteriorPlan.Use.Banco => "Guia da exposição",
                    _ => "Funcionário"
                };
                visitor.Body.Root.gameObject.SetActive(true);
                if (!guia && !visitor.Agent.Warp(entry))
                {
                    visitor.Body.Root.gameObject.SetActive(false);
                    visitors.Push(visitor);
                    return;
                }
                visitor.Destination = -1;
                bool uniform = p.Purpose == CostaInteriorPlan.Use.Station;
                foreach (GameObject part in visitor.Uniform)
                    part.SetActive(uniform);
                room.Visitor = visitor;
            }
            Visitor npc = room.Visitor;
            if (guia || phase == npc.Destination || !npc.Agent.isOnNavMesh)
                return;
            float z = p.Front + p.Depth * (phase < 2 ? .31f : .71f);
            Vector3 goal = new(p.Entry.x+(phase%2==0?-.78f:1.78f),p.Y(level),z);
            if (NavMesh.SamplePosition(goal, out NavMeshHit hit, .9f, NavMesh.AllAreas) && npc.Agent.SetDestination(hit.position))
                npc.Destination = phase;
        }

        private Visitor CreateVisitor()
        {
            HarborCharacter body = art.Person("Visitante", root, Vector3.zero, Color.white);
            body.WearTexture(visitorTexture);
            body.Root.gameObject.SetActive(false);
            NavMeshAgent agent = body.Root.gameObject.AddComponent<NavMeshAgent>();
            agent.radius = .30f;
            agent.speed = 1.36f;
            agent.acceleration = 3.6f;
            agent.angularSpeed = 270;
            agent.autoTraverseOffMeshLink = false;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            // Não vincular a farda na pose do visitante anterior ao reciclar a vaga.
            var visitor = new Visitor { Body = body, Agent = agent, Uniform = art.PoliceUniform(body) };
            foreach (GameObject part in visitor.Uniform) part.SetActive(false);
            allVisitors.Add(visitor);
            return visitor;
        }

        private void ReturnVisitor(RoomSet room)
        {
            if (room.Visitor == null)
                return;
            room.Visitor.Body.Root.gameObject.SetActive(false);
            visitors.Push(room.Visitor);
            room.Visitor = null;
        }

        private void MarcarCarregado(RoomSet room)
        {
            if (room.Ready) return;
            room.Ready = true;
            andaresCarregados.Add(room);
            LoadedFloors = andaresCarregados.Count;
        }

        private void Evict(RoomSet room, float now, int capacity)
        {
            ReturnVisitor(room);
            room.Ready = false;
            andaresCarregados.Remove(room);
            LoadedFloors = andaresCarregados.Count;
            if (room.Visuals == null || capacity == 0)
            {
                DestruirDecoracao(room);
                return;
            }
            if (quentes.Count >= capacity)
            {
                DestruirDecoracao(quentes[0]);
                quentes.RemoveAt(0);
            }
            room.Visuals.gameObject.SetActive(false);
            room.GuardadoAte = now + (capacity == 1 ? 6f : 10f);
            quentes.Add(room);
        }

        private void RetirarEspelho(RoomSet room)
        {
            if (ReferenceEquals(room.Mirror, null)) return;
            art.Mirrors?.Uninstall(room.Mirror);
            room.Mirror = null;
        }

        private void DestruirDecoracao(RoomSet room)
        {
            RetirarEspelho(room);
            if (room.Visuals != null) room.Visuals.gameObject.SetActive(false);
            DevolverPecas(room);
            if (room.Visuals != null) Object.Destroy(room.Visuals.gameObject);
            room.Visuals = null;
            room.NucleoBanco = null;
            CostaLuzDoPiso.LiberarPiso(room.LuzAssada);
            room.LuzAssada = null;
            room.MemoriaLuzAssada = default;
            room.TentouLuzAssada = false;
            room.Screen = null;
            room.FloorNumber = null;
        }

        private void UpdateAmbience(Vector3 viewer, float volume, bool localizar)
        {
            if (volume <= 0f)
                proximaZonaSonora = -1;
            else if (localizar)
            {
                proximaZonaSonora = -1;
                ulong candidatos = FaixaInterior(viewer.z, 0);
                for (int i = 0; i < buildings.Length && (candidatos != 0 || buildings.Length > 64); i++, candidatos >>= 1)
                {
                    if (buildings.Length <= 64 && (candidatos & 1UL) == 0) continue;
                    if (buildings[i].Plan.Contains(viewer) && viewer.y < buildings[i].Plan.Height)
                    {
                        proximaZonaSonora = i;
                        break;
                    }
                }
            }

            if (proximaZonaSonora >= 0 && ambience == null)
            {
                ambience = new GameObject("Acústica interior").AddComponent<AudioSource>();
                ambience.transform.SetParent(root, false);
                CostaAudioMix.Roteiar(ambience, CostaAudioMix.Canal.Ambiente);
                ambience.reverbZoneMix = 0f;
                ambience.priority = 159;
                ambience.loop = true;
                ambience.playOnAwake = false;
                ambience.volume = 0f;
            }
            if (ambience == null)
                return;

            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            if (proximaZonaSonora != ambienceZone)
            {
                ambience.volume = Mathf.MoveTowards(ambience.volume, 0f, dt * .55f);
                if (ambience.volume > 0f)
                    return;
                ambienceZone = proximaZonaSonora;
                ambience.Stop();
                ambience.clip = null;
                proximaConversaInterior = 0f;
            }
            if (ambienceZone < 0)
                return;
            if (ambience.clip == null)
            {
                int clip = buildings[ambienceZone].Plan.Purpose switch
                {
                    CostaInteriorPlan.Use.Garage => 2,
                    CostaInteriorPlan.Use.Hotel or CostaInteriorPlan.Use.Restaurant or CostaInteriorPlan.Use.Shop => 1,
                    _ => 0
                };
                if (ambienceRequests[clip].isDone && ambienceRequests[clip].asset is AudioClip asset &&
                    asset.loadState == AudioDataLoadState.Loaded)
                {
                    ambience.clip = asset;
                    ambience.loop = clip != 1;
                }
            }
            if (ambience.clip == null)
                return;
            float agora = Time.unscaledTime;
            if (!ambience.isPlaying && (ambience.loop || volume > .55f && agora >= proximaConversaInterior &&
                CostaAudioMix.TentarConversa(2, ambience.clip)))
            {
                ambience.Play();
                if (!ambience.loop)
                    proximaConversaInterior = agora + 11f;
            }
            float nivel = ambience.loop ? volume * .055f : volume > .55f ? volume * .09f : 0f;
            ambience.volume = Mathf.MoveTowards(ambience.volume, nivel * CostaAudioMix.GanhoLocalDoAmbiente, dt * (nivel > ambience.volume ? .19f : .42f));
        }

        internal void SilenciarAmbiencia(bool imediato = false)
        {
            if (!imediato)
            {
                UpdateAmbience(Vector3.zero, 0f, localizar: false);
                return;
            }
            if (ambience != null)
            {
                ambience.Stop();
                ambience.clip = null;
                ambience.volume = 0f;
            }
            proximaZonaSonora = ambienceZone = -1;
            proximaConversaInterior = 0f;
        }

        internal void Release()
        {
            LimitarReserva(true, true);
            EncerrarConstrucao(true);
            foreach (RoomSet room in quentes) { RetirarEspelho(room); CostaLuzDoPiso.LiberarPiso(room.LuzAssada); }
            foreach (RoomSet room in andaresCarregados) { RetirarEspelho(room); CostaLuzDoPiso.LiberarPiso(room.LuzAssada); }
            luzDoPiso.Liberar();
            reboteInterior.Liberar();
            foreach (Visitor visitor in allVisitors)
                visitor.Body.Release();
            if (ambience != null)
                ambience.Stop();
        }
    }
}
