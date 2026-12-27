using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class CostaMap
    {
        // Não reordenar: o número da categoria faz parte do histórico de visitas.
        private enum Kind
        {
            Landmark, Shop, Robbery, Home, Safehouse, Vendor, Parkour, Police, Travessia, Golpe,
            Corrida, Manutencao, Encontro, Profissao
        }
        private enum Filtro { Todos, Servicos, Provas, Travessias }
        private const string ChaveFiltro = "CostaMapaFiltro";
        private Filtro filtro = (Filtro)Mathf.Clamp(PlayerPrefs.GetInt(ChaveFiltro, 0), 0, (int)Filtro.Travessias);

        private readonly struct Pin
        {
            internal readonly Vector3 Position;
            internal readonly Kind Type;
            internal readonly string IdHistorico;
            private readonly string en;
            private readonly string pt;

            internal string Title => L(en, pt);

            internal Pin(CostaParkourCourses.Course course)
                : this(course.Start, Kind.Parkour, course.English, course.Portuguese) { }

            internal Pin(Vector3 position, Kind kind, string en, string pt, string idHistorico = null)
            {
                Position = position;
                Type = kind;
                IdHistorico = idHistorico;
                this.en = en;
                this.pt = pt;
            }
        }

        private readonly struct Projection
        {
            private readonly CostaRadar.Planta planta;

            internal Projection(Vector2 center, Vector2 size, float scale) :
                this(new CostaRadar.Planta(center.x, center.y, size.x, size.y, scale)) { }

            internal Projection(CostaRadar.Planta planta) => this.planta = planta;

            internal Vector2 Point(float x, float z)
            {
                var p = planta.Tela(x, z);
                return new Vector2(p.X, p.Y);
            }

            internal Vector2 Point(Vector3 point) => Point(point.x, point.z);

            internal Vector3 World(Vector2 point)
            {
                var p = planta.Mundo(point.x, point.y);
                return new Vector3(p.X, 0, p.Z);
            }

            internal Rect Area(Rect world)
            {
                Vector2 corner = Point(world.xMin, world.yMax);
                return new Rect(corner.x, corner.y, world.width * planta.Escala, world.height * planta.Escala);
            }
        }

        private static readonly Color Water = new(.035f, .145f, .21f);
        private static readonly Color Land = new(.13f, .225f, .245f);
        private static readonly Color Grid = new(.25f, .34f, .36f, .39f);
        private static readonly Color Street = new(.42f, .535f, .53f);
        private static readonly Color Buildings = new(.085f, .15f, .185f);
        private static readonly Color Text = new(0.89f, 0.91f, 0.87f);
        private static readonly Color Muted = new(0.67f, 0.73f, 0.72f);
        private static readonly Color Frame = new(0.055f, 0.077f, 0.088f, 0.95f);
        private static readonly Color Accent = new(0.92f, 0.66f, 0.39f);
        private static readonly Color Route = new(0.40f, 0.86f, 0.86f);
        private static readonly Vector2 Overview = new(-37f, 361f);

        private static Pin ProvaAutomotiva(Vector3 ponto, string ingles, string portugues,
            Vector3? marcoAntigo = null) => new(ponto, Kind.Corrida, ingles, portugues,
                marcoAntigo is Vector3 legado ? IdDeVisita(Kind.Landmark, legado) : null);

        private static Pin MarcoDoPasseio(int indice)
        {
            var marco = CostaCity.MarcosRemakeLigacoes[indice];
            return new Pin(marco.Ponto, Kind.Landmark, marco.Ingles, marco.Nome);
        }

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
            new(CostaRobberies.Sites[8].Point, Kind.Robbery, "Costa Rosa Restaurant", "Restaurante Costa Rosa"),
            new(CostaCity.GunCounter, Kind.Shop, "Gun shop", "Loja de armas"),
            new(CostaCity.Station, Kind.Police, "Police station", "Delegacia"),
            new(new Vector3(42,0,18), Kind.Landmark, "Sails Beach", "Praia das Velas"),
            new(CostaCity.EntradaDoParque(1), Kind.Landmark, "Breeze Grove", "Bosque da Brisa"),
            new(CostaCity.EntradaDoParque(2), Kind.Landmark, "Ribbon Park", "Parque das Fitas"),
            new(CostaCity.VisitaFarol, Kind.Landmark, "Copper Lighthouse", "Farol do Cobre"),
            new(CostaCity.EntradaMorroDaMare, Kind.Landmark, "Maré hill community", "Morro da Maré"),
            new(CostaCity.QuadraDoMorroDaMare, Kind.Landmark, "Maré hill court", "Quadra da Maré"),
            new(HarborRun.EntradaDaCopa, Kind.Landmark, "Maré Cup · 2v2", "Copa da Maré · 2x2", idHistorico: "copa_mare"),
            new(HarborRun.PontoInicialDoMototaxi, Kind.Profissao, "Motorcycle taxi", "Mototáxi da Maré", idHistorico: "mototaxi_mare"),
            new(HarborRun.PatioDomingoDaMare, Kind.Landmark, "Sunday car meet", "Encontro de Domingo", idHistorico: "domingo_mare"),
            new(CostaCity.MiranteDasLajes, Kind.Landmark, "Rooftops Lookout", "Mirante das Lajes", idHistorico: "mirante_lajes"),
            new(CostaCity.EntradaBoliche22, Kind.Landmark, "Coastal Bowling", "Boliche da Costa"),
            new(HarborRun.EntradaFutebol22, Kind.Landmark, "Beach football", "Futebol de areia"),
            new(HarborRun.EntradaJet, Kind.Landmark, "Marina Jet Ski", "Jet ski da Marina"),
            new(HarborRun.PontoDoParaquedismo22, Kind.Landmark, "Parachute flight", "Salto de paraquedas"),
            new(CostaRampas.PrimeiraRampa, Kind.Landmark, "Stunt ramp", "Rampa de acrobacias"),
            new(CostaSede.Boteco, Kind.Landmark, "Billiards at the bar", "Sinuca no Boteco", idHistorico: "sinuca22"),
            new(CostaCity.EntradaTerminalCalado, Kind.Landmark, "Calado freight terminal", "Entreposto Calado"),
            new(CostaCity.MarcoDoEixoCorporativoVertice, Kind.Landmark, "Vértice business district", "Eixo Corporativo Vértice"),
            new(CostaCity.EntradaResortVice, Kind.Landmark, "Costa Rosa coastal resort", "Resort Costa Rosa"),
            MarcoDoPasseio(0), MarcoDoPasseio(2), MarcoDoPasseio(4), MarcoDoPasseio(6), MarcoDoPasseio(8),
            new(CostaCity.VisitaDaAlameda(1), Kind.Landmark, "Salt Astrolabe", "Astrolábio do Sal"),
            new(CostaCity.VisitaDaAlameda(2), Kind.Landmark, "Sunset Sails", "Velas do Poente"),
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
            new(CostaEnderecos.Guiche(0), Kind.Shop, "Calado garage", "Garagem Calado"),
            new(CostaEnderecos.Guiche(1), Kind.Shop, "Vértice garage", "Garagem Vértice"),
            new(CostaEnderecos.Guiche(2), Kind.Shop, "Costa Rosa garage", "Garagem Costa Rosa"),
            new(CostaPostosVeiculares.Ponto(0, false), Kind.Manutencao, "Calado fuel and service", "Combustível e manutenção · Calado"),
            new(CostaPostosVeiculares.Ponto(1, false), Kind.Manutencao, "Vértice fuel and service", "Combustível e manutenção · Vértice"),
            new(CostaPostosVeiculares.Ponto(2, false), Kind.Manutencao, "Costa Rosa fuel and service", "Combustível e manutenção · Costa Rosa"),
            new(CostaEncontros.Ponto, Kind.Encontro, "Coastal Car Meet", "Encontro de carros · Pátio Costeiro"),
            new(new Vector3(CostaCity.HighwayX, 0, CostaCity.Districts[0].Center), Kind.Landmark, "Calado City", "Calado City"),
            new(new Vector3(CostaCity.HighwayX, 0, CostaCity.Districts[1].Center), Kind.Landmark, "Vértice City", "Vértice City"),
            new(new Vector3(CostaCity.HighwayX, 0, CostaCity.Districts[2].Center), Kind.Landmark, "Costa Rosa", "Costa Rosa"),
            new(CostaEnderecos.Balcao(CostaEnderecos.Emporio), Kind.Shop, "Santa Luz Market", "Empório Santa Luz", idHistorico: "1:-420:0:354"),
            new(CostaEnderecos.Balcao(CostaEnderecos.Restaurante), Kind.Shop, "Calado Diner", "Restaurante Calado", idHistorico: "1:-690:0:2474"),
            new(new Vector3(31f, 0f, 102f), Kind.Landmark, "Iron & Sea Gym", "Academia Ferro & Mar"),
            new(new Vector3(60f, 0f, 108f), Kind.Landmark, "Basketball Court", "Quadra de Basquete"),
            new(new Vector3(24.2f, 0f, 16f), Kind.Landmark, "Quay Fishing", "Pesca no Cais"),
            ProvaAutomotiva(CostaRacha.Pistas[1].Quiosque, "Calado Drift", "Drift de Calado",
                new Vector3(-20f, 0f, CostaCity.Districts[0].Center - 8.2f)),
            ProvaAutomotiva(CostaRacha.Pistas[0].Quiosque, "Vértice Night Run", "Corrida Noturna de Vértice",
                new Vector3(-42f, 0f, CostaCity.Districts[1].Center - 8.2f)),
            ProvaAutomotiva(CostaRacha.Pistas[2].Quiosque, "Coastal Drag Strip", "Arrancada da Rodovia Costeira"),
            ProvaAutomotiva(CostaRacha.Pistas[3].Quiosque, "Costa Rosa Sprint", "Sprint Costa Rosa"),
            new(new Vector3(18f, 0f, CostaCity.Districts[1].Center + 13f), Kind.Shop, "Vértice Tuners", "Tunagem Vértice"),
            new(CostaBuildTuning.CityWorkshop, Kind.Shop, "Coastal Workshop", "Oficina Costeira"),
            new(CostaSideJobs.TaxiStand, Kind.Profissao, "Taxi stand", "Ponto de Táxi", IdDeVisita(Kind.Landmark, CostaSideJobs.TaxiStand)),
            new(CostaSideJobs.DeliveryHub, Kind.Profissao, "Fast Delivery Hub", "Central de Entregas", idHistorico: "0:-480:0:560"),
            new(CostaSideJobs.PrivateStand, Kind.Profissao, "Private driver", "Motorista particular"),
            new(CostaCargas21.Rotas[CostaCargas21.Frete].Base, Kind.Profissao, "Freight depot", "Pátio de carga"),
            new(CostaCargas21.Rotas[CostaCargas21.Guincho].Base, Kind.Profissao, "Tow yard", "Pátio de guincho"),
            new(CostaServicos21.Base(CostaServicos21.Mecanica, 0), Kind.Profissao, "Mechanic · Calado", "Mecânico · Calado"),
            new(CostaServicos21.Base(CostaServicos21.Mecanica, 1), Kind.Profissao, "Mechanic · Vértice", "Mecânico · Vértice"),
            new(CostaServicos21.Base(CostaServicos21.Mecanica, 2), Kind.Profissao, "Mechanic · Costa Rosa", "Mecânico · Costa Rosa"),
            new(CostaServicos21.Base(CostaServicos21.Emergencia), Kind.Profissao, "Emergency base", "Base de emergência"),
            new(CostaDealership.SantaLuzShowroom, Kind.Shop, "Costa Motors", "Concessionária Costa Motors"),
            new(CostaEnderecos.Balcao(CostaEnderecos.Fliperama), Kind.Shop, "Neon Arcade", "Arcade Neon", idHistorico: "1:140:0:7330"),
            new(new Vector3(-72f, 0f, CostaCity.Districts[2].Center - 14f), Kind.Landmark, "Rosa Nights Club", "Boate Rosa Nights"),
            new(CostaChopShop.BayPosition, Kind.Vendor, "Chop Shop", "Desmanche Clandestino"),
            new(CostaEmpireSystem.Schemes[3].Position, Kind.Shop, "Clandestine Press", "Gráfica Clandestina"),
            new(CostaMotels.All[0].Position, Kind.Home, "Calm Tide Motel", "Motel Maré Mansa"),
            new(CostaMotels.All[1].Position, Kind.Home, "Rosa Palms Inn", "Pousada Rosa"),
            new(CostaMotels.All[2].Position, Kind.Home, "North Highway Motel", "Motel Rodovia Norte"),
            new(CostaParkourCourses.All[0]), new(CostaParkourCourses.All[1]),
            new(CostaParkourCourses.All[2]), new(CostaParkourCourses.All[3]),
            new(CostaParkourCourses.All[4]), new(CostaParkourCourses.All[5]),
            new(CostaArquipelago.Porto, Kind.Travessia, "Santa Luz marina", "Marina de Santa Luz"),
            new(CostaArquipelago.Atracadouro, Kind.Travessia, "Heron Island dock", "Atracadouro da Ilha das Garças"),
            new(CostaArquipelago.Vila, Kind.Travessia, "Heron Island village", "Vila da Ilha das Garças"),
            new(CostaSede.Clube, Kind.Landmark, "Clubhouse · Route 02", "Sede do clube · Linha 02"),
            new(CostaSede.Boteco, Kind.Landmark, "Waterfront bar", "Boteco da Orla"),
            new(new Vector3(CostaOrlaPorto.BalcaoFrio.X, 0f, CostaOrlaPorto.BalcaoFrio.Z),
                Kind.Landmark, "Cold store · Port", "Câmara fria · Porto"),
            new(CostaComercio.Pontos[0], Kind.Shop, "Waterfront snack bar", "Lanchonete da Orla"),
            new(CostaComercio.Pontos[1], Kind.Shop, "Lookout market", "Mercado do Mirante"),
            new(CostaComercio.Pontos[2], Kind.Shop, "Heron Island stall", "Banca das Garças"),
            new(CostaInvestigacao.Arquivo, Kind.Landmark, "Waterfront archive", "Arquivo da Orla"),
            new(CostaBanda.Locais[1], Kind.Landmark, "Waterfront square", "Praça da Orla"),
            new(CostaCity.Largos[0].Chegada, Kind.Landmark, CostaCity.Largos[0].Ingles, CostaCity.Largos[0].Nome),
            new(CostaCity.Largos[1].Chegada, Kind.Landmark, CostaCity.Largos[1].Ingles, CostaCity.Largos[1].Nome),
            new(CostaCity.Largos[2].Chegada, Kind.Landmark, CostaCity.Largos[2].Ingles, CostaCity.Largos[2].Nome),
            new(CostaSession.Contratante(2), Kind.Golpe, "Lookout Casino", "Cassino do Mirante"),
            new(CostaSession.Contratante(3), Kind.Golpe, "Operation Black Sea", "Operação Mar Negro"),
            new(CostaInteriorPlan.Bancos[0].Entrance, Kind.Shop, "Tide Bank · Calado", "Banco das Marés · Calado"),
            new(CostaInteriorPlan.Bancos[1].Entrance, Kind.Shop, "Tide Bank · Mirante", "Banco das Marés · Mirante")
        };

        private readonly IReadOnlyList<Rect> buildings;
        private Texture2D mapBase;
        private Texture2D pinTexture, ringTexture, arrowTexture, olharTexture, objectiveTexture;
        private Texture2D[] kindIcons;
        private Vector2 mapCenter = Overview;
        private float zoom = 1f;
        private const float ZoomMinimo = .90f, ZoomMaximo = 12f;
        private (int Decimos, int Limite, bool Pt, bool Compacta) leituraDoZoom;
        private string legendaDoZoom;
        private GUIStyle estiloDoZoom;
        private struct GeometriaDaCurva
        {
            internal bool Pronta, Vertical, AnguloPronto;
            internal Vector3 Antes, Depois;
            internal float Comprimento, Angulo;
        }

        private sealed class CanalMini
        {
            internal GeometriaDaCurva[] Curvas;
            internal readonly NavMeshPath Caminho = new();
            internal readonly Vector3[] Pontos = new Vector3[96];
            internal CostaRadar.Lente Lente;
            internal Vector3 De, Ate;
            internal double UltimaBusca = -1;
            internal int Quantidade, MetrosRegua, Distancia = -1, Altura;
            internal string TextoDistancia, TextoRegua;
        }

        private readonly CanalMini ocupadoP1 = new();
        private CanalMini ocupadoP2;
        private GUIStyle centroDoMapa, fimDoMapa;
        private CostaEntradaMapa entrada;

        internal void ResetPan() => entrada.Abrir();
        private const float RaioDeVisita = 14f;
        private bool legendaAberta = true;
        private bool legendaDeSinais;
        private readonly string chaveVisitas = CostaSlots.ChaveProgresso("CostaMapVisits-v1");
        private readonly bool[] visitado = new bool[Points.Length];
        private Vector3 ancoraDeVisita;
        private float raioSeguroDeVisita2;
        private bool buscaDeVisitaValida;
        private int revisaoDasVisitas;
        private struct RecomendacaoTuristica
        {
            internal bool Valida;
            internal Vector3 Jogador;
            internal int Revisao, Proximo, Vistos, Total, Faltam;
        }
        private RecomendacaoTuristica ultimaRecomendacaoTuristica;
        private static readonly string[] TeclasDeToque = { "←", "→", "↑", "↓" };
        private string tituloDoMarcador;
        private int selected = -1;
        private GUIStyle title;
        private GUIStyle small;
        private GUIStyle markerText;
        private GUIStyle button;
        private Vector3? destinoDaFaixa;
        private string tituloDaFaixa, rumoDaFaixa, faixaDestinoCache;
        private Vector3 deltaDoRumoCache;
        private bool idiomaDoRumoCache;
        private string textoDoRumoCache;
        private int distanciaDaFaixa = -1;
        private bool idiomaDaFaixa;
        private int alarmesAgrupadosCache = -1;
        private string alarmesAgrupadosTexto;
        private readonly GUIContent medidaDistancia = new();

        internal Vector3? Waypoint { get; private set; }
        // A baliza pessoal não assume o papel das missões ou eventos.
        internal Vector3? PontoDaBalizaPessoal=>!marcadorDaEtapaSolo&&!marcacaoEvento31.Marcado?Waypoint:null;
        private bool marcadorDoPontoDeVolta;
        internal bool GpsDoPontoDeVolta => marcadorDoPontoDeVolta;

        internal void MarcarPontoDeVolta(Vector3 ponto)
        {
            if (Marcar(ponto)) marcadorDoPontoDeVolta = true;
        }

        internal void LimparGpsDoPontoDeVolta()
        {
            if (marcadorDoPontoDeVolta) ClearWaypoint();
        }
        private bool marcadorDaEtapaSolo;
        private float avisoDestinoInvalidoAte;
        internal bool Marcar(Vector3 ponto, string titulo = null, bool etapaSolo = false)
        {
            // Um dado de evento/GPS inválido nunca apaga uma rota boa nem
            // contamina as projeções da bússola ou o NavMesh com NaN.
            if (!CostaRadar.DestinoRepresentavel(ponto.x,ponto.y,ponto.z))
            {
                avisoDestinoInvalidoAte = Time.unscaledTime + 2.5f;
                return false;
            }
            avisoDestinoInvalidoAte = 0f;
            marcacaoEvento31.LimparMarcacao();
            selected = System.Array.FindIndex(Points, pin => (pin.Position - ponto).sqrMagnitude < .25f);
            InvalidarCaminho();
            Waypoint = ponto;
            marcadorDoPontoDeVolta = false;
            tituloDoMarcador = titulo;
            marcadorDaEtapaSolo = etapaSolo;
            return true;
        }

        private void MarcarPin(int indice)
        {
            if ((uint)indice < (uint)Points.Length && Marcar(Points[indice].Position))
                selected = indice; // preserva título do pin específico, inclusive se outro ocupa o mesmo ponto
        }

        internal void LimparMarcadorDaEtapaSolo()
        {
            if (marcadorDaEtapaSolo) ClearWaypoint();
        }

        internal string WaypointTitle => marcadorDoPontoDeVolta ? L("Return point","Ponto de volta") :
            marcacaoEvento31.Marcado ? EventoTitulo31 : tituloDoMarcador ??
            (selected >= 0 ? Points[selected].Title : Waypoint is Vector3 ponto ? CostaCity.RegionName(ponto) : "");
        internal void MarcarBoteco() => Marcar(CostaSede.Boteco);

        internal CostaMap(IReadOnlyList<Rect> buildings)
        {
            this.buildings = buildings;
            var salvos = new HashSet<string>(PlayerPrefs.GetString(chaveVisitas, "").Split(';'));
            for (int i = 0; i < visitado.Length; i++)
            {
                Pin pin = Points[i];
                // Aceita tanto o save antigo quanto o registrado já no endereço novo.
                visitado[i] = salvos.Contains(IdDeVisita(pin)) ||
                    (pin.IdHistorico != null && salvos.Contains(pin.IdHistorico));
            }
        }

        internal bool MarcoVisitado(Vector3 ponto)
        {
            for(int i=0;i<Points.Length;i++)
                if(Points[i].Type==Kind.Landmark&&(Points[i].Position-ponto).sqrMagnitude<.04f)
                    return visitado[i];
            return false;
        }

        private static string IdDeVisita(Pin pin) => IdDeVisita(pin.Type, pin.Position);

        private static string IdDeVisita(Kind tipo, Vector3 ponto) => $"{(int)tipo}:{Mathf.RoundToInt(ponto.x * 10f)}:" +
            $"{Mathf.RoundToInt(ponto.y * 10f)}:{Mathf.RoundToInt(ponto.z * 10f)}";

        private void VisitarPontos(Vector3 local)
        {
            if (Session?.Online == true || !CostaRadar.DestinoRepresentavel(local.x,local.y,local.z))
                return;
            if (buscaDeVisitaValida && (local-ancoraDeVisita).sqrMagnitude < raioSeguroDeVisita2)
                return;
            bool mudou = false;
            float menor = float.PositiveInfinity;
            for (int i = 0; i < visitado.Length; i++)
            {
                if (visitado[i]) continue;
                float d = (Points[i].Position-local).sqrMagnitude;
                if (d <= RaioDeVisita*RaioDeVisita)
                {
                    visitado[i] = true;
                    mudou = true;
                }
                else if (d < menor) menor = d;
            }
            ancoraDeVisita = local;
            raioSeguroDeVisita2 = CostaRadar.RaioSeguroDeVisita2(menor);
            buscaDeVisitaValida = true;
            if (!mudou)
                return;
            unchecked { revisaoDasVisitas++; }
            var ids = new List<string>();
            for (int i = 0; i < visitado.Length; i++)
                if (visitado[i])
                    // Preserve o ID original dos comércios para funcionar também em versões anteriores.
                    ids.Add(Points[i].IdHistorico ?? IdDeVisita(Points[i]));
            PlayerPrefs.SetString(chaveVisitas, string.Join(";", ids));
            PlayerPrefs.Save();
        }

        // Recomenda só um ponto real do mapa, ainda não descoberto, na
        // mesma massa de terra. Nunca substitui destino atual nem missão.
        private int ProximoMarcoTuristico(Vector3 jogador, out int vistos, out int total, out int faltamNaMargem)
        {
            if (ultimaRecomendacaoTuristica.Valida && ultimaRecomendacaoTuristica.Revisao == revisaoDasVisitas &&
                ultimaRecomendacaoTuristica.Jogador.Equals(jogador))
            {
                vistos=ultimaRecomendacaoTuristica.Vistos;
                total=ultimaRecomendacaoTuristica.Total;
                faltamNaMargem=ultimaRecomendacaoTuristica.Faltam;
                return ultimaRecomendacaoTuristica.Proximo;
            }
            vistos = total = faltamNaMargem = 0;
            bool ilha = CostaArquipelago.Ilha.Contains(new Vector2(jogador.x,jogador.z));
            int melhor = -1;
            float distancia = float.PositiveInfinity;
            for (int i=0;i<Points.Length;i++)
            {
                var pin = Points[i];
                if (pin.Type != Kind.Landmark) continue;
                total++;
                if (visitado[i]) vistos++;
                bool mesmaMargem = ilha == CostaArquipelago.Ilha.Contains(new Vector2(pin.Position.x,pin.Position.z));
                if (mesmaMargem && !visitado[i]) faltamNaMargem++;
                Vector3 d = pin.Position-jogador;
                float custo = CostaRadar.DistanciaNovoMarco(d.x,d.y,d.z,visitado[i],mesmaMargem);
                if (custo >= distancia) continue;
                distancia = custo;
                melhor = i;
            }
            ultimaRecomendacaoTuristica = new RecomendacaoTuristica {
                Valida = true, Jogador = jogador, Revisao = revisaoDasVisitas, Proximo = melhor,
                Vistos = vistos, Total = total, Faltam = faltamNaMargem
            };
            return melhor;
        }

        private static readonly Rect MapBounds = Rect.MinMaxRect(-154, -79, CostaArquipelago.Ilha.xMax + 4, CostaCity.HighwayEnd + 4);

        private void CriarBaseDoMapa()
        {
            const int width=512,height=1536;
            mapBase=new Texture2D(width,height,TextureFormat.RGBA32,false)
            {
                name="Costa Livre minimap geometry",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear
            };
            mapBase.GetRawTextureData<Color32>().AsSpan().Fill(Water);
        }

        private static (int X0,int X1,int Y0,int Y1) LimitesDaBase(Rect area)
        {
            const int width=512,height=1536;
            int x0 = Mathf.Clamp(Mathf.RoundToInt((area.xMin - MapBounds.xMin) / MapBounds.width * width), 0, width);
            int x1 = Mathf.Clamp(Mathf.RoundToInt((area.xMax - MapBounds.xMin) / MapBounds.width * width), 0, width);
            int y0 = Mathf.Clamp(Mathf.RoundToInt((area.yMin - MapBounds.yMin) / MapBounds.height * height), 0, height);
            int y1 = Mathf.Clamp(Mathf.RoundToInt((area.yMax - MapBounds.yMin) / MapBounds.height * height), 0, height);
            return (x0,x1,y0,y1);
        }

        private void PintarBase(int x0,int x1,int y0,int y1,Color color)
        {
            const int width=512;
            if(x0>=x1||y0>=y1)return;
            Color32 paint=color;
            Color32 destino=new(paint.r,paint.g,paint.b,255);
            var pixels=mapBase.GetRawTextureData<Color32>().AsSpan();
            for (int y = y0; y < y1; y++)
            {
                int index = y * width + x0;
                if (paint.a == 255)
                    pixels.Slice(index, x1 - x0).Fill(paint);
                else
                    for (int x = x0; x < x1; x++, index++)
                        pixels[index]=Color32.Lerp(pixels[index],destino,color.a);
            }
        }

        internal IEnumerable<float> Prepare(CostaWorldBuildSlice fatia,System.Action<string> marcar=null)
        {
            if(mapBase!=null)throw new System.InvalidOperationException("Mapa já em preparação.");
            bool terminou=false;
            try
            {
                CriarBaseDoMapa();
                // Preserve a ordem dos retângulos e o mesmo buffer RGBA32.
                // Só guardamos descrição pequena, nunca duplicamos pixels.
                var operacoes=new List<(Rect Area,Color Cor)>(buildings.Count+100);
                DrawMapGeometry(buildings,(area,cor)=>operacoes.Add((area,cor)));
                long piorTrecho=0;
                bool diagnosticar=marcar!=null;
                for(int i=0;i<operacoes.Count;i++)
                {
                    var op=operacoes[i];
                    var limites=LimitesDaBase(op.Area);
                    int linha=limites.Y0;
                    // Uma operação grande não monopoliza o quadro inteiro.
                    // Ordem por operação e por linha é rigorosamente a mesma.
                    while(linha<limites.Y1)
                    {
                        int fim=Mathf.Min(linha+32,limites.Y1);
                        long inicio=diagnosticar?System.Diagnostics.Stopwatch.GetTimestamp():0L;
                        PintarBase(limites.X0,limites.X1,linha,fim,op.Cor);
                        if(diagnosticar)piorTrecho=System.Math.Max(piorTrecho,
                            System.Diagnostics.Stopwatch.GetTimestamp()-inicio);
                        linha=fim;
                        // Nenhum NativeArray/Span atravessa um yield.
                        if(fatia.Exhausted)
                        {
                            float parte=(linha-limites.Y0)/(float)(limites.Y1-limites.Y0);
                            yield return .83f*(i+parte)/operacoes.Count;
                            fatia.BeginFrame();
                        }
                    }
                }
                operacoes=null; // a descrição já não é necessária durante upload/ícones.
                if(diagnosticar)marcar($"Mapa costeiro: CPU pronta; maior bloco de raster {piorTrecho*1000d/System.Diagnostics.Stopwatch.Frequency:F2}ms; upload");
                mapBase.Apply(false,true);
                marcar?.Invoke("Mapa costeiro: textura pronta; ícones");
                yield return .85f;fatia.BeginFrame();

                pinTexture=BuildPinTexture(false);
                ringTexture=BuildPinTexture(true);
                if(fatia.Exhausted){yield return .90f;fatia.BeginFrame();}
                arrowTexture=BuildArrowTexture(false);
                olharTexture=BuildArrowTexture(true);
                objectiveTexture=BuildObjectiveTexture();
                if(fatia.Exhausted){yield return .94f;fatia.BeginFrame();}
                kindIcons=new Texture2D[System.Enum.GetValues(typeof(Kind)).Length];
                foreach(float f in BuildKindIcons(kindIcons,fatia))
                    yield return Mathf.Lerp(.94f,1f,f);
                terminou=true;
                yield return 1f;
                fatia.BeginFrame();
            }
            finally
            {
                // Cancelamento/erro de textura não conserva atlas e ícones
                // parciais até uma segunda tentativa de carregar a cidade.
                if(!terminou)Release();
            }
        }

        internal void Release()
        {
            Object.Destroy(mapBase);
            Object.Destroy(pinTexture);
            Object.Destroy(ringTexture);
            Object.Destroy(arrowTexture);
            Object.Destroy(olharTexture);
            Object.Destroy(objectiveTexture);
            foreach(Texture2D icon in kindIcons??System.Array.Empty<Texture2D>())
                if(icon!=null)Object.Destroy(icon);
            mapBase=pinTexture=ringTexture=arrowTexture=olharTexture=objectiveTexture=null;
            kindIcons=null;
        }

        internal void CheckWaypoint(Vector3 position)
        {
            VisitarPontos(position);
            if (Waypoint is Vector3 point && (marcadorDoPontoDeVolta
                ? CostaPontoDeVolta.JaChegou(position.x - point.x, position.y - point.y, position.z - point.z)
                : CostaJobs.Near(position, point, 3.0f) && Mathf.Abs(position.y - point.y) <= 2f)
                && !Physics.Linecast(position + Vector3.up, point + Vector3.up, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                ClearWaypoint();
        }

        internal bool[] Alarms { get; set; }
        internal Vector3? EventPoint { get; set; }
        internal string EventTitle { get; set; }
        private CostaMarcacaoEvento31 marcacaoEvento31;
        private Vector3? EventoPonto31 => marcacaoEvento31.Atual is { } e ? new Vector3(e.X, e.Y, e.Z) : null;
        private string EventoTitulo31 => marcacaoEvento31.Atual is { } e
            ? CostaEventosMundo.TituloDoEvento((TipoEventoCidade)e.Tipo) : "";

        internal void AtualizarEventoGps31(CostaEventoCidadeFrame quadro, bool sala)
        {
            if (marcacaoEvento31.Atualizar(quadro, sala))
                ClearWaypoint();
        }

        private void MarcarEvento31()
        {
            if (EventoPonto31 is not Vector3 destino)
                return;
            if (Marcar(destino)) marcacaoEvento31.Marcar();
        }

        internal Vector3? PoliceSearchCenter { get; set; }
        internal Vector3? EmpireRaidPoint { get; set; }
        internal Vector3? ArmoredTruckPoint { get; set; }
        internal Vector3? BountyTargetPoint { get; set; }
        internal Vector3? ExportVehiclePoint { get; set; }
        internal Vector3? ExportDockPoint { get; set; }
        internal Vector3? StreetEncounterPoint { get; set; }
        internal Vector3? RefugioDaBusca { get; set; }
        internal CostaTerritorySystem Territories { get; set; }
        private static readonly Color EventColor = new(.80f, .55f, 1f);
        private static readonly Color AlarmColor = new(1f, .28f, .22f);

        private static readonly string[] CompassLabels = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
        private static readonly string[] CompassLabelsPt = { "N", "NE", "L", "SE", "S", "SO", "O", "NO" };
        private const int CompassSlots = 11;
        private bool lenteBussolaValida, catalogoBussolaValido;
        private float fovBussola, aspectoBussola, meioCampoBussola;
        private (float yaw, float meioCampo, Vector3 observador) chaveCatalogoBussola;
        private readonly float[] distanciasCatalogoBussola = new float[CompassSlots];
        private readonly float[] posicoesCatalogoBussola = new float[CompassSlots];
        private readonly Color[] coresCatalogoBussola = new Color[CompassSlots];


        internal void DrawCompass(Rect area, Camera view, float yaw, Vector3 observer,
            Vector3? objective, bool gps)
        {
            if (Event.current.type != EventType.Repaint || area.width <= 32f)
                return;

            EnsureStyles();
            float halfWidth = area.width * .5f - 12f;
            float cameraFov = view.fieldOfView, aspect = view.aspect;
            if (!lenteBussolaValida || fovBussola != cameraFov || aspectoBussola != aspect)
            {
                lenteBussolaValida = true;
                fovBussola = cameraFov;
                aspectoBussola = aspect;
                meioCampoBussola = Mathf.Clamp(Mathf.Atan(Mathf.Tan(cameraFov * .5f * Mathf.Deg2Rad) *
                    aspect) * Mathf.Rad2Deg, 1f, 89.9f);
            }
            float halfFov = meioCampoBussola;
            float middle = area.center.x;
            Fill(area, CostaTvSettings.ContrasteNaTv ? Color.black : new Color(.035f, .085f, .12f, .83f));
            Fill(new Rect(middle - 5f, area.y, 10f, 2f), HarborHud.Foam);
            string[] labels = Portuguese ? CompassLabelsPt : CompassLabels;
            for (int index = 0; index < labels.Length; index++)
            {
                float offset = Mathf.DeltaAngle(yaw, index * 45f);
                if (Mathf.Abs(offset) > halfFov)
                    continue;
                float x = middle + offset / halfFov * halfWidth;
                Label(new Rect(x - 11f, area.y, 22f, area.height - 4f), labels[index], centroDoMapa,
                    index == 0 ? HarborHud.Foam : Text);
            }

            var chave = (yaw, halfFov, observer);
            // Equals no ValueTuple usa Vector3.Equals (exato), diferente de
            // Vector3 == (aproximado). Nunca reaproveitar projeção em outro ponto.
            if (!catalogoBussolaValido || !chaveCatalogoBussola.Equals(chave))
            {
                catalogoBussolaValido = true;
                chaveCatalogoBussola = chave;
                System.Array.Fill(distanciasCatalogoBussola, float.PositiveInfinity);
                foreach (Pin pin in Points)
                    TrackCompassPoint(yaw, halfFov, observer, pin.Position, ColorFor(pin.Type), false,
                        distanciasCatalogoBussola, posicoesCatalogoBussola, coresCatalogoBussola);
            }
            // Objetivos/eventos podem mudar mesmo com câmera imóvel; nunca
            // guardar estes marcadores no catálogo estático.
            System.Span<float> distances = stackalloc float[CompassSlots];
            System.Span<float> positions = stackalloc float[CompassSlots];
            System.Span<Color> inks = stackalloc Color[CompassSlots];
            new System.ReadOnlySpan<float>(distanciasCatalogoBussola).CopyTo(distances);
            new System.ReadOnlySpan<float>(posicoesCatalogoBussola).CopyTo(positions);
            new System.ReadOnlySpan<Color>(coresCatalogoBussola).CopyTo(inks);
            if (EventPoint is Vector3 eventPoint)
                TrackCompassPoint(yaw, halfFov, observer, eventPoint, EventColor, false, distances, positions, inks);
            if (EventoPonto31 is Vector3 urbano)
                TrackCompassPoint(yaw, halfFov, observer, urbano, EventColor, false, distances, positions, inks);
            if (BountyTargetPoint is Vector3 bPt)
                TrackCompassPoint(yaw, halfFov, observer, bPt, AlarmColor, false, distances, positions, inks);
            if (ExportDockPoint is Vector3 dPt)
                TrackCompassPoint(yaw, halfFov, observer, dPt, HarborHud.Foam, false, distances, positions, inks);
            if (StreetEncounterPoint is Vector3 sePt)
                TrackCompassPoint(yaw, halfFov, observer, sePt, new Color(.35f, .72f, 1f), false, distances, positions, inks);
            if (objective is Vector3 target)
                TrackCompassPoint(yaw, halfFov, observer, target, gps ? Route : Accent, true, distances, positions, inks);

            for (int index = 0; index < CompassSlots; index++)
            {
                if (float.IsPositiveInfinity(distances[index]))
                    continue;
                float x = middle + positions[index] * halfWidth;
                if (distances[index] < 0f)
                    DesenharSimbolo(new Vector2(x, area.yMax - 2f), inks[index], 9f, gps);
                else
                    PinDot(new Vector2(x, area.yMax - 2f), inks[index], 4f);
            }
        }

        private static void TrackCompassPoint(float yaw, float halfFov, Vector3 observer, Vector3 point, Color ink, bool priority,
            System.Span<float> distances, System.Span<float> positions, System.Span<Color> inks)
        {
            Vector3 delta = point - observer;
            if (!CostaRumo.Projetar(delta.x, delta.z, yaw, halfFov, priority, out float x))
                return;
            int index = Mathf.RoundToInt((x + 1f) * .5f * (CompassSlots - 1));
            float distance = delta.sqrMagnitude;
            if (!priority && (!float.IsFinite(distance) || distance >= distances[index])) return;
            distances[index] = priority ? -1f : distance;
            positions[index] = x;
            inks[index] = ink;
        }

        internal void DrawMini(Rect rect, Vector3 player, float heading, float olhar,
            (Vector3? Principal, Vector3? Secundario, bool Gps) navegacao, int wantedLevel, float escalaHud,
            bool veiculo, bool reduzirMovimento, bool segundo = false, Vector3? parceiro = null,
            float inclinacao3D = 0f)
        {
            if (Event.current.type != EventType.Repaint || rect.width < 92f || rect.height < 65f ||
                !float.IsFinite(rect.width)||!float.IsFinite(rect.height)||
                !CostaRadar.DestinoRepresentavel(player.x,player.y,player.z))
                return;
            EnsureStyles();
            var leitura = segundo ? ocupadoP2 ??= new CanalMini() : ocupadoP1;
            bool alerta = wantedLevel > 0;
            float pulse = !alerta || CostaTvSettings.ReduzirClaroes || reduzirMovimento ? 0f :
                .5f + .5f * Mathf.Sin(Time.unscaledTime * 4f);
            Color prioridade = navegacao.Gps ? Route : Accent;
            Color tinta = alerta ? Color.Lerp(AlarmColor, Color.white, pulse * .35f) :
                navegacao.Principal.HasValue ? prioridade : Route;
            Color fundo = CostaTvSettings.ContrasteNaTv ? Color.black : Frame;
            Fill(new Rect(rect.x - 1f, rect.y - 19f, rect.width + 2f, rect.height + 20f), fundo);
            Fill(new Rect(rect.x - 1f, rect.y - 19f, rect.width + 2f, 2f), tinta);
            int alarmesAgrupados = 0;
            bool refugioAgrupado = false;

            // A régua e a distância têm faixa própria; um destino ao sul não
            // some mais embaixo do texto. O norte permanece no cabeçalho.
            float rodape = CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? 19f : 16f;
            Vector2 size = new(rect.width, rect.height - rodape);
            float fator3D = !reduzirMovimento && inclinacao3D > 0.5f ? Mathf.Clamp01(inclinacao3D / 25f) : 0f;
            Vector3 focoRadar = fator3D > 0f
                ? player + Quaternion.Euler(0f, heading, 0f) * Vector3.forward * (14f * fator3D)
                : player;
            var planta = leitura.Lente.Amostrar(focoRadar.x, focoRadar.z, Time.unscaledTimeAsDouble,
                veiculo, reduzirMovimento, size.x, size.y,CostaTvSettings.LenteDoRadar);
            var projection = new Projection(planta);
            Vector2 centro = projection.Point(player);
            Vector3? goal = navegacao.Principal;
            float diametro = CostaMarcadorJogador.Tamanho(escalaHud);
            GUI.BeginGroup(new Rect(rect.position, size));
            try
            {
                DrawBase(size, projection);
                DesenharTravessia(projection, size);
                DrawTerritories(projection, size);
                if (PoliceSearchCenter is Vector3 busca)
                    PinDot(Limitar(projection.Point(busca), centro, size, 12f),
                        new Color(.28f, .56f, .98f, .55f), 24, ring: true);
                if (EmpireRaidPoint is Vector3 raid)
                {
                    float pulso = .55f + .4f * Mathf.PingPong(Time.unscaledTime * 3f, 1f);
                    PinDot(Limitar(projection.Point(raid), centro, size, 12f),
                        new Color(.95f, .24f, .24f, pulso), 22, ring: true);
                }
                if (ArmoredTruckPoint is Vector3 truckPt)
                    PinDot(Limitar(projection.Point(truckPt), centro, size, 12f),
                        new Color(0.26f, 0.84f, 0.44f, 0.9f), 9);
                if (BountyTargetPoint is Vector3 bountyPt)
                {
                    float pulsoB = reduzirMovimento ? 0.9f : 0.65f + 0.35f * Mathf.PingPong(Time.unscaledTime * 2.5f, 1f);
                    Vector2 bp = Limitar(projection.Point(bountyPt), centro, size, 12f);
                    PinDot(bp, new Color(0.96f, 0.28f, 0.26f, pulsoB), 16, ring: true);
                    PinDot(bp, new Color(1f, 0.68f, 0.24f, 0.95f), 6);
                }
                if (ExportVehiclePoint is Vector3 expVehPt)
                    PinDot(Limitar(projection.Point(expVehPt), centro, size, 12f),
                        new Color(0.22f, 0.88f, 0.90f, 0.95f), 10);
                if (ExportDockPoint is Vector3 expDockPt)
                {
                    Vector2 dp = Limitar(projection.Point(expDockPt), centro, size, 12f);
                    PinDot(dp, new Color(0.98f, 0.78f, 0.26f, 0.95f), 15, ring: true);
                    PinDot(dp, new Color(0.22f, 0.88f, 0.90f, 0.95f), 6);
                }
                if (StreetEncounterPoint is Vector3 encPt)
                {
                    float pulsoE = reduzirMovimento ? 0.9f : 0.60f + 0.40f * Mathf.PingPong(Time.unscaledTime * 2f, 1f);
                    Vector2 ep = Limitar(projection.Point(encPt), centro, size, 12f);
                    PinDot(ep, new Color(0.32f, 0.70f, 1f, pulsoE), 14, ring: true);
                    PinDot(ep, new Color(0.98f, 0.82f, 0.32f, 0.95f), 5);
                }
                if (goal is Vector3 alvo)
                    DrawRoute(player, alvo, projection, prioridade, size, leitura);

                // Ordem de reserva diferente da ordem de pintura. O jogador
                // ganha o centro, mas é pintado por último até com passageiros.
                System.Span<Vector2> slots = stackalloc Vector2[28];
                int ocupados = 0;
                slots[ocupados++] = centro;
                Vector2 ponto = default;
                Vector2 andar = default;
                bool chegada = false;
                int nivel = 0;
                if (goal is Vector3 destino)
                {
                    Vector2 projetado = projection.Point(destino);
                    Vector2 delta = projetado - centro;
                    float metros = new Vector2(destino.x - player.x, destino.z - player.z).magnitude;
                    float raio = Mathf.Max(22f, diametro * .5f + 9f);
                    float separar = CostaControlesHud.SepararDestino(delta.magnitude, metros, raio);
                    chegada = separar == 0f;
                    ponto = chegada ? centro : Limitar(centro + delta.normalized * separar, centro, size, 9f);
                    if (!chegada) slots[ocupados++] = ponto;
                    nivel = CostaHudTexto.NivelRelativo(destino.y - player.y);
                    if (nivel != 0)
                    {
                        var selo = CostaControlesHud.SeloDeAndar(ponto.x, ponto.y,
                            size.x, size.y, diametro, chegada, centro.x, centro.y);
                        andar = new Vector2(selo.X, selo.Y);
                        slots[ocupados++] = andar;
                    }
                }

                if (navegacao.Secundario is Vector3 outro && goal is Vector3 principal &&
                    (outro - principal).sqrMagnitude > 1f)
                {
                    Vector2 pos = Limitar(projection.Point(outro), centro, size, 10f);
                    // Dois destinos no mesmo rumo: deslocar tangencialmente
                    // apenas o secundário. O principal mantém o azimute exato.
                    if (ReserveMiniAlert(ref pos, centro, size, slots, ref ocupados))
                        DesenharSimbolo(pos, navegacao.Gps ? Accent : Route, 11f, !navegacao.Gps);
                }
                if (parceiro is Vector3 amigo)
                {
                    Vector2 p = Limitar(projection.Point(amigo), centro, size, 10f);
                    if (ReserveMiniAlert(ref p, centro, size, slots, ref ocupados))
                    {
                        PinDot(p, fundo, 18f);
                        Label(new Rect(p.x - 8f, p.y - 8f, 16f, 16f), segundo ? "1" : "2",
                            centroDoMapa, segundo ? HarborHud.Foam : HarborBlockout.Amber);
                    }
                }
                for (int i = 0; Alarms != null && i < Mathf.Min(Alarms.Length, CostaRobberies.Sites.Length); i++)
                {
                    if (!Alarms[i]) continue;
                    Vector2 alarme = Limitar(projection.Point(CostaRobberies.Sites[i].Point), centro, size, 11f);
                    if (ReserveMiniAlert(ref alarme, centro, size, slots, ref ocupados))
                        DrawAlarm(alarme);
                    else alarmesAgrupados++;
                }
                if (RefugioDaBusca is Vector3 refugio)
                {
                    Vector2 abrigo = Limitar(projection.Point(refugio), centro, size, 11f);
                    if (ReserveMiniAlert(ref abrigo, centro, size, slots, ref ocupados))
                        PinIcon(abrigo, Kind.Safehouse, 11);
                    else refugioAgrupado = true;
                }
                DrawMiniSquad(projection, centro, size, slots, ref ocupados);
                if (EventPoint is Vector3 evento)
                {
                    Vector2 e = Limitar(projection.Point(evento), centro, size, 10f);
                    if (ReserveMiniIcon(e, 14f, slots, ref ocupados)) PinDot(e, EventColor, 11);
                }
                if (EventoPonto31 is Vector3 urbano)
                {
                    Vector2 e = Limitar(projection.Point(urbano), centro, size, 10f);
                    if (ReserveMiniIcon(e, 14f, slots, ref ocupados)) PinDot(e, EventColor, 11, ring: true);
                }
                DesenharPontosProximos(projection, centro, size, slots, ref ocupados);
                if (goal.HasValue)
                {
                    if (!chegada)
                    {
                        PinDot(ponto, fundo, 16f);
                        DesenharSimbolo(ponto, prioridade, 13f, navegacao.Gps);
                    }
                    else if (nivel == 0)
                        PinDot(centro, prioridade, diametro + 13f, ring: true);
                    if (nivel != 0) DrawAltitude(andar, nivel, prioridade);
                }
                PlayerArrow(centro, heading, escalaHud);
                IndicadorDaCamera(centro, olhar, heading, escalaHud);
                if (fator3D > 0f)
                    Fill(new Rect(0f, 0f, size.x, 12f * fator3D), new Color(0.01f, 0.03f, 0.06f, 0.34f * fator3D));
            }
            finally { GUI.EndGroup(); }

            float direita = rect.xMax - 3f;
            Label(new Rect(direita - 15f, rect.y - 17f, 15f, 16f), "N", centroDoMapa, Text);
            direita -= 17f;
            if (alarmesAgrupados > 0)
            {
                direita -= 28f;
                DrawAlarm(new Vector2(direita + 7f, rect.y - 9f));
                if (alarmesAgrupados != alarmesAgrupadosCache)
                {
                    alarmesAgrupadosCache = alarmesAgrupados;
                    alarmesAgrupadosTexto = alarmesAgrupados.ToString();
                }
                Label(new Rect(direita + 14f, rect.y - 17f, 14f, 16f), alarmesAgrupadosTexto, markerText, AlarmColor);
            }
            if (refugioAgrupado)
            {
                direita -= 17f;
                PinIcon(new Vector2(direita + 8f, rect.y - 9f), Kind.Safehouse, 12);
            }
            Label(new Rect(rect.x + 4f, rect.y - 17f, Mathf.Max(0f, direita - rect.x - 5f), 16f),
                CostaCity.RegionName(player), markerText, Text);

            float y = rect.yMax - rodape;
            Fill(new Rect(rect.x, y, rect.width, 1f), HarborHud.Edge);
            var regua = CostaRadar.Regua(planta.Escala, Mathf.Min(35f, rect.width * .24f));
            if (leitura.MetrosRegua != regua.Metros)
            {
                leitura.MetrosRegua = regua.Metros;
                leitura.TextoRegua = CostaHudTexto.Distancia(regua.Metros);
            }
            float baseY = rect.yMax - 4f;
            Fill(new Rect(rect.x + 5f, baseY, regua.Pixels, 1.5f), Text);
            Fill(new Rect(rect.x + 5f, baseY - 4f, 1.5f, 4f), Text);
            Fill(new Rect(rect.x + 3.5f + regua.Pixels, baseY - 4f, 1.5f, 4f), Text);
            float inicioRegua = rect.x + 9f + regua.Pixels;
            Label(new Rect(inicioRegua, y + 1f, 38f, rodape - 1f), leitura.TextoRegua, markerText, Muted);
            if (goal is Vector3 alvoDaDistancia)
            {
                int distancia = Mathf.CeilToInt(Vector3.Distance(player, alvoDaDistancia));
                int nivel = CostaHudTexto.NivelRelativo(alvoDaDistancia.y - player.y);
                if (distancia != leitura.Distancia || nivel != leitura.Altura)
                {
                    leitura.Distancia = distancia;
                    leitura.Altura = nivel;
                    leitura.TextoDistancia = CostaHudTexto.DistanciaComNivel(distancia, nivel);
                }
                Label(new Rect(inicioRegua + 30f, y + 1f, rect.xMax - inicioRegua - 34f, rodape - 1f),
                    leitura.TextoDistancia, fimDoMapa, prioridade);
            }
            else
            {
                string[] rumos = Portuguese ? CompassLabelsPt : CompassLabels;
                Label(new Rect(rect.xMax - 42f, y + 1f, 38f, rodape - 1f),
                    rumos[CostaRumo.Indice(heading, rumos.Length)], fimDoMapa, Text);
            }
        }

        private static Vector2 Limitar(Vector2 ponto, Vector2 origem, Vector2 tamanho, float margem)
        {
            var p = CostaRadar.Borda(ponto.x, ponto.y, origem.x, origem.y, tamanho.x, tamanho.y, margem);
            return new Vector2(p.X, p.Y);
        }

        private void DesenharPontosProximos(Projection projection, Vector2 centro, Vector2 size,
            System.Span<Vector2> slots, ref int ocupados)
        {
            // Não privilegiar os primeiros itens do catálogo. Seleção parcial
            // em pilha: não ordenar nem alocar uma lista por pessoa/quadro.
            const int candidatos = 16;
            System.Span<int> ids = stackalloc int[candidatos];
            System.Span<Vector2> projetados = stackalloc Vector2[candidatos];
            System.Span<float> distancias = stackalloc float[candidatos];
            int n = 0;
            for (int i = 0; i < Points.Length; i++)
            {
                Vector2 p = projection.Point(Points[i].Position);
                if (!Inside(p, size, 8f) || !InsideMask(p, size)) continue;
                float d = (p - centro).sqrMagnitude;
                if (d < 17f * 17f || n == candidatos && d >= distancias[candidatos - 1]) continue;
                int j = Mathf.Min(n, candidatos - 1);
                while (j > 0 && d < distancias[j - 1])
                {
                    distancias[j] = distancias[j - 1];
                    ids[j] = ids[j - 1];
                    projetados[j] = projetados[j - 1];
                    j--;
                }
                distancias[j] = d;
                ids[j] = i;
                projetados[j] = p;
                if (n < candidatos) n++;
            }
            int maximo = size.x <= 145f ? 5 : 8;
            for (int i = 0, exibidos = 0; i < n && exibidos < maximo; i++)
            {
                Pin pin = Points[ids[i]];
                Vector2 p = projetados[i];
                if (!ReserveMiniIcon(p, 14f, slots, ref ocupados)) continue;
                PinIcon(p, pin.Type, 10f);
                exibidos++;
            }
        }

        private static bool ReserveMiniAlert(ref Vector2 point, Vector2 center, Vector2 size, System.Span<Vector2> slots, ref int occupied)
        {
            const float reserva = 21f;
            if ((point - center).sqrMagnitude >= reserva * reserva &&
                ReserveMiniIcon(point, 15f, slots, ref occupied))
                return true;
            // Com um parceiro na mesma posição, reservar o raio da seta.
            // Na borda mantenha o lado original do marcador.
            Vector2 radial = (point - center).normalized;
            if (radial.sqrMagnitude < .01f)
                radial = Vector2.up;
            Vector2 tangent = new(-radial.y, radial.x);
            for (int i = 0; i < 4; i++)
            {
                Vector2 offset = i switch { 0 => tangent, 1 => -tangent, 2 => -radial, _ => radial };
                Vector2 candidate = Limitar(point + offset * (i < 2 ? 22f : 17f), center, size, 10f);
                if ((candidate - center).sqrMagnitude < reserva * reserva ||
                    !ReserveMiniIcon(candidate, 15f, slots, ref occupied))
                    continue;
                point = candidate;
                return true;
            }
            return false;
        }

        internal static bool ReserveMiniIcon(Vector2 point, float minimum, System.Span<Vector2> slots, ref int occupied)
        {
            if (occupied >= slots.Length)
                return false;
            float squared = minimum * minimum;
            for (int i = 0; i < occupied; i++)
                if ((point - slots[i]).sqrMagnitude < squared)
                    return false;
            slots[occupied++] = point;
            return true;
        }

        private void DrawMiniSquad(Projection projection, Vector2 centro, Vector2 size, System.Span<Vector2> slots, ref int occupied)
        {
            if (Session?.Online != true || Session.Local == null || Session.Local.squad <= 0)
                return;
            foreach (var member in Session.SquadRoster)
            {
                if (member == null || !member.playing || member.id == Session.Local.id || member.squad != Session.Local.squad)
                    continue;
                Vector2 point = Limitar(projection.Point(member.position), centro, size, 12f);
                if (!ReserveMiniAlert(ref point, centro, size, slots, ref occupied))
                    continue;
                PinDot(point, new Color(.37f, .90f, .48f), 10, ring: true);
                PinDot(point, new Color(.96f, .78f, .32f), 5);
            }
        }

        internal CostaSession Session { get; set; }

        private void DrawSquad(Projection projection, Vector2 size)
        {
            if (Session?.Online != true || Session.Local == null || Session.Local.squad <= 0)
                return;
            foreach (var member in Session.SquadRoster)
            {
                if (member == null || !member.playing || member.id == Session.Local.id || member.squad != Session.Local.squad)
                    continue;
                Vector2 mark = projection.Point(member.position);
                Vector2 point = Constrain(mark, size, 9);
                PinDot(point, new Color(.37f, .90f, .48f), 10, ring: true);
                PinDot(point, new Color(.96f, .78f, .32f), 5);
            }
        }

        private void DrawTerritories(Projection projection, Vector2 size)
        {
            if (Territories == null || Event.current.type != EventType.Repaint)
                return;
            int contested = Territories.ContestedZone;
            float pulse = CostaTvSettings.ReduzirClaroes ? .5f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 5f);
            var zones = Territories.Zones;
            var limites = new Rect(Vector2.zero, size);
            for (int i = 0; i < zones.Length; i++)
            {
                var retangulo = projection.Area(zones[i].Bounds);
                if (limites.Overlaps(retangulo)) DrawTerritory(retangulo, zones[i], i == contested, pulse);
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
            Label(new Rect(position.x - 7, position.y - 8, 14, 16), "!", centroDoMapa, Frame);
        }

        private void DrawAltitude(Vector2 p, int level, Color color)
        {
            Rect badge = new(p.x - 6f, p.y - 6f, 12f, 12f);
            Fill(badge, Frame);
            Label(badge, CostaHudTexto.NivelIcone(level), centroDoMapa, color);
        }

        internal void DrawFull(Vector3 player, float heading, Vector3? obrigatorio, Vector3? objective, System.Action close,
            System.Action journal = null, System.Action provas = null, string tituloObjetivo = null,
            System.Action achados = null, bool mostrarGps = true,
            (System.Action guardar,System.Action voltar,System.Action apagar,Vector3? salvo,string aviso) pontoDeVoltaLivre = default,
            float velocidadeDaCaminhada = 0f, (System.Action acao,bool manutencao) rotaDePosto = default,
            (System.Action acao, bool confirmar) encerrarLazer = default, bool explorarLivre = false,
            (System.Action acao,bool confirmar,string aviso,bool sugerir) linhaDosAbrigos=default)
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
            Label(new Rect(28, 13, achados == null ? 490 : Mathf.Min(490, width - 520), 36), L("Coastal Region  /  Map", "Região Costeira  /  Mapa"), title, Text);
            if (Button(new Rect(width - 132, 18, 105, 29), L("Close", "Fechar"), false))
                close();

            if (journal != null && Button(new Rect(width-250,18,105,29),L("Journal","Diário"),false))
                journal();
            if (provas != null && Button(new Rect(width - 368, 18, 105, 29), L("Courses", "Provas"), false))
                provas();
            if (achados != null && Button(new Rect(width - 486, 18, 105, 29), L("Discoveries", "Achados"), false))
                achados();
            DesenharFiltros(width);
            int botoesDaVolta = pontoDeVoltaLivre.guardar == null ? 0 : pontoDeVoltaLivre.apagar != null ? 3 :
                pontoDeVoltaLivre.voltar == null ? 1 : 2;
            bool tresBotoes = botoesDaVolta == 3;
            if (pontoDeVoltaLivre.guardar != null &&
                Button(new Rect(width - (tresBotoes ? 354f : botoesDaVolta == 2 ? 264f : 142f), 57, tresBotoes ? 102f : 115f, 28),
                    L("Save this spot", "Guardar ponto"), false))
                pontoDeVoltaLivre.guardar();
            if (pontoDeVoltaLivre.voltar != null &&
                Button(new Rect(width - (tresBotoes ? 245f : 142f), 57, tresBotoes ? 102f : 115f, 28),
                    tresBotoes ? L("Route back", "Voltar") : L("Route back", "Voltar ao ponto"), marcadorDoPontoDeVolta))
                pontoDeVoltaLivre.voltar();
            if (pontoDeVoltaLivre.apagar != null &&
                Button(new Rect(width - 136f, 57, 109f, 28), L("Clear saved", "Apagar ponto"), false))
                pontoDeVoltaLivre.apagar();
            if (encerrarLazer.acao != null && botoesDaVolta == 0)
            {
                if (Button(new Rect(width - 142f, 57f, 115f, 28f), encerrarLazer.confirmar
                    ? L("Confirm end", "Confirmar saída") : L("End activity", "Encerrar lazer"), encerrarLazer.confirmar))
                    encerrarLazer.acao();
                botoesDaVolta = 1;
            }
            else if (rotaDePosto.acao != null && botoesDaVolta == 0)
            {
                if (Button(new Rect(width - 142f, 57, 115, 28), rotaDePosto.manutencao ? L("Route to service", "GPS revisão") :
                    L("Route to fuel", "GPS do posto"), false))
                    rotaDePosto.acao();
                botoesDaVolta = 1; // Reserve the same header space used by a single return button.
            }
            bool toque = CostaUi.DicasDeToque;
            float footer = height - 52f;
            Rect board = new(27, 127, width - (legendaAberta ? 299 : 54), footer - 131f);
            Rect legend = new(board.xMax + 17, 127, 254, board.height);
            if (legendaAberta)
                Fill(legend, Frame);
            var navegacao = CostaRadar.Destinos(obrigatorio, mostrarGps ? Waypoint : null, objective);
            Vector3? destino = navegacao.Principal;
            string tituloDestino = navegacao.Gps ? WaypointTitle : tituloObjetivo ?? L("Current objective", "Objetivo atual");
            string faixaDestino;
            if (destino is Vector3 alvo)
            {
                int distancia = Mathf.RoundToInt(Vector3.Distance(player, alvo));
                string rumo = obrigatorio.HasValue && mostrarGps && Waypoint.HasValue
                    ? L("GPS saved · objective first", "GPS guardado · objetivo primeiro") : RumoDaFaixa(alvo - player);
                if (faixaDestinoCache == null || destinoDaFaixa != destino || tituloDaFaixa != tituloDestino ||
                    distanciaDaFaixa != distancia || rumoDaFaixa != rumo || idiomaDaFaixa != Portuguese)
                {
                    destinoDaFaixa = destino;
                    tituloDaFaixa = tituloDestino;
                    distanciaDaFaixa = distancia;
                    rumoDaFaixa = rumo;
                    idiomaDaFaixa = Portuguese;
                    faixaDestinoCache = $"{tituloDestino}  ·  {CostaHudTexto.Distancia(distancia)}  ·  {rumo}";
                }
                faixaDestino = faixaDestinoCache;
            }
            else
                faixaDestino = L("No destination marked", "Sem destino marcado");
            bool temEvento31 = EventoPonto31.HasValue;
            bool podeEstimar = velocidadeDaCaminhada > 0f && navegacao.Gps && destino.HasValue;
            if (!podeEstimar)
                medindoCaminhada = false;
            if (podeEstimar && Button(new Rect(width - (temEvento31 ? 471 : 297), 90, 101, 34),
                L("On foot", "A pé"), medindoCaminhada))
            {
                medindoCaminhada = !medindoCaminhada;
                if (medindoCaminhada)
                    ocupadoP1.UltimaBusca = -1; // Uma nova leitura pelo fluxo normal do mapa.
            }
            bool temLinha=linhaDosAbrigos.acao!=null;
            if(temLinha&&Button(new Rect(width-(temEvento31?(podeEstimar?579:471):(podeEstimar?405:297)),90,101,34),
                linhaDosAbrigos.confirmar?L("Confirm","Confirmar"):linhaDosAbrigos.sugerir?
                    L("Shelter","Abrigo"):L("Shuttle","Transporte"),linhaDosAbrigos.confirmar))
                linhaDosAbrigos.acao();
            if (medindoCaminhada && destino is Vector3 alvoAPe)
            {
                if (Event.current.type == EventType.Repaint)
                    RefreshRoute(player, alvoAPe, ocupadoP1, paraEstimarCaminhada: true);
                faixaDestino = MedirCaminhada(player, alvoAPe, velocidadeDaCaminhada);
            }
            Label(new Rect(27,91,width-(temEvento31?397:230)-(podeEstimar?104:0)-(temLinha?108:0),33),
                encerrarLazer.confirmar ? L("Press again to discard unclaimed activity progress.",
                    "Pressione novamente para perder o progresso não recebido.") :
                linhaDosAbrigos.aviso ?? pontoDeVoltaLivre.aviso ?? (Time.unscaledTime < avisoDestinoInvalidoAte
                    ? L("Can't mark here. Try another spot.", "Não dá para marcar aqui. Tente outro ponto.") : faixaDestino),
                small,encerrarLazer.confirmar||linhaDosAbrigos.confirmar?Accent:Text);
            if (temEvento31 && Button(new Rect(width - 357, 90, 156, 34),
                L("Track city event", "Marcar evento"), marcacaoEvento31.Marcado))
                MarcarEvento31();
            if (Button(new Rect(width - 183, 90, 156, 34), legendaAberta ?
                L("Hide legend", "Recolher legenda") : L("Show legend", "Abrir legenda"), false))
                legendaAberta = !legendaAberta;

            GUI.BeginGroup(board);
            Vector2 size = board.size;
            float pixelsPerMeter = Mathf.Min(size.x / 245f, size.y / 900f) * zoom;
            var projection = new Projection(mapCenter, size, pixelsPerMeter);
            Event input = Event.current;
            Rect mapArea = new(Vector2.zero, size);
            bool onMap = entrada.PodeInteragir && !CostaUi.TouchPointer && mapArea.Contains(input.mousePosition);
            if (onMap && input.type == EventType.ScrollWheel)
            {
                Vector3 before = projection.World(input.mousePosition);
                zoom = Mathf.Clamp(zoom * Mathf.Exp(-input.delta.y * 0.08f), ZoomMinimo, ZoomMaximo);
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
            bool cursorDoControle = false;
            if (input.type == EventType.Repaint)
            {
                Gamepad pad = CostaUi.MenuPad;
                var comando = entrada.LerControle(pad);
                cursorDoControle = pad != null && entrada.PodeInteragir && !CostaUi.TouchPointer &&
                    (CostaUi.NavigatingWithPad || comando.Passo != Vector2.zero || comando.Zoom != 0 || comando.Marcar);
                if (comando.Passo != Vector2.zero)
                {
                    // Mover o centro do mapa para leste/norte, como nas setas de toque.
                    mapCenter += comando.Passo / pixelsPerMeter;
                    ClampCenter();
                }
                if (comando.Zoom != 0)
                {
                    zoom = Mathf.Clamp(zoom * (1f + comando.Zoom), ZoomMinimo, ZoomMaximo);
                    pixelsPerMeter = Mathf.Min(size.x / 245f, size.y / 900f) * zoom;
                }
                if (comando.Marcar)
                    PickDestination(new Projection(mapCenter, size, pixelsPerMeter), size * .5f, size);
            }
            projection = new Projection(mapCenter, size, pixelsPerMeter);
            if (onMap && input.type == EventType.MouseDown && input.button == 0)
            {
                PickDestination(projection, input.mousePosition, size);
                input.Use();
            }
            if (input.type == EventType.Layout)
            {
                var gesto = entrada.LerToque(mapArea, safe);
                if (gesto.Marcar is Vector2 alvoDoToque)
                    PickDestination(projection, alvoDoToque, size);
                else if (gesto.Delta != Vector2.zero)
                {
                    mapCenter += new Vector2(-gesto.Delta.x, gesto.Delta.y) / pixelsPerMeter;
                    ClampCenter();
                    projection = new Projection(mapCenter, size, pixelsPerMeter);
                }
            }
            DrawBase(size, projection);
            DesenharTravessia(projection, size);
            DrawTerritories(projection, size);
            if (destino is Vector3 pinned)
                DrawRoute(player, pinned, projection, navegacao.Gps ? Route : Accent, size, ocupadoP1);
            // Somente decoração, sem controles interativos: não reprojetar
            // o catálogo inteiro durante Layout, ScrollWheel ou MouseDown.
            for (int i = 0; input.type == EventType.Repaint && i < Points.Length; i++)
            {
                Pin pin = Points[i];
                if (i != selected && !VisivelNoFiltro(pin.Type))
                    continue;
                Vector2 center = projection.Point(pin.Position);
                if (!Inside(center, size, 7))
                    continue;
                Rect hit = new(center.x - 10, center.y - 10, 20, 20);
                if (selected == i && Inside(center, size, 11f))
                    PinDot(center, Route, 21f, ring: true);
                PinIcon(center, pin.Type, selected == i || hit.Contains(input.mousePosition) ? 13 : 10);
                if (selected == i || zoom > 4.7f || pin.Type == Kind.Golpe)
                    Label(new Rect(center.x - 21, center.y - 16, 15, 16), visitado[i] ? "✓" : "◇", markerText, Text);
                string nome = pin.Title;
                bool isDistrict = nome is "Calado City" or "Vértice City" or "Costa Rosa";
                if (pin.Type == Kind.Golpe)
                {
                    medidaDistancia.text = nome;
                    float largura = Mathf.Ceil(markerText.CalcSize(medidaDistancia).x + 10f);
                    float x = center.x + 9f + largura <= size.x - 2f ? center.x + 9f : center.x - largura - 9f;
                    Rect rotulo = new(Mathf.Clamp(x, 2f, Mathf.Max(2f, size.x - largura - 2f)), center.y - 8f, largura, 17f);
                    Fill(rotulo, Frame);
                    rotulo.xMin += 4f;
                    Label(rotulo, nome, markerText, ColorFor(Kind.Golpe));
                }
                else if (isDistrict || filtro == Filtro.Travessias || zoom > 4.7f || hit.Contains(input.mousePosition) || selected == i)
                {
                    float altura = pin.Type != Kind.Travessia ? -8f :
                        pin.Position == CostaArquipelago.Porto ? -27f :
                        pin.Position == CostaArquipelago.Atracadouro ? 2f : 18f;
                    float x = center.x + 8f + 168f <= size.x ? center.x + 8f : Mathf.Max(2f, center.x - 176f);
                    Label(new Rect(x, center.y + altura, 168f, 16f), nome, markerText, Text);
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
                if (EventoPonto31 is Vector3 urbano)
            {
                Vector2 marca = projection.Point(urbano);
                if (Inside(marca, size, 9))
                {
                    PinDot(marca, EventColor, 15, ring: true);
                    PinDot(marca, EventColor, 5);
                    float x = marca.x + 12f + 156f <= size.x ? marca.x + 12f : Mathf.Max(2f, marca.x - 166f);
                    Label(new Rect(x, Mathf.Max(2f, marca.y - 19f), 156f, 16f), EventoTitulo31, markerText, EventColor);
                }
            }
            if (BountyTargetPoint is Vector3 bountyFull)
            {
                Vector2 mark = projection.Point(bountyFull);
                if (Inside(mark, size, 9))
                {
                    PinDot(mark, AlarmColor, 14, ring: true);
                    PinDot(mark, new Color(1f, 0.68f, 0.24f), 6);
                    Label(new Rect(mark.x + 10, mark.y - 18, 160, 16), L("Bounty target", "Fugitivo"), markerText, AlarmColor);
                }
            }
            if (ExportVehiclePoint is Vector3 expVehFull)
            {
                Vector2 mark = projection.Point(expVehFull);
                if (Inside(mark, size, 9))
                {
                    PinDot(mark, HarborHud.Foam, 10);
                    Label(new Rect(mark.x + 10, mark.y - 18, 160, 16), L("Export car", "Carro de exportação"), markerText, HarborHud.Foam);
                }
            }
            if (ExportDockPoint is Vector3 expDockFull)
            {
                Vector2 mark = projection.Point(expDockFull);
                if (Inside(mark, size, 9))
                {
                    Color dourado = new(0.98f, 0.78f, 0.26f);
                    PinDot(mark, dourado, 14, ring: true);
                    PinDot(mark, HarborHud.Foam, 5);
                    Label(new Rect(mark.x + 10, mark.y - 18, 160, 16), L("Port dock", "Cais do Porto"), markerText, dourado);
                }
            }
            if (StreetEncounterPoint is Vector3 encFull)
            {
                Vector2 mark = projection.Point(encFull);
                if (Inside(mark, size, 9))
                {
                    Color azulEnc = new(0.35f, 0.72f, 1f);
                    PinDot(mark, azulEnc, 13, ring: true);
                    PinDot(mark, new Color(0.98f, 0.82f, 0.32f), 5);
                    Label(new Rect(mark.x + 10, mark.y - 18, 160, 16), L("Street event", "Encontro de rua"), markerText, azulEnc);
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
            Vector2 jogadorNaTela = projection.Point(player);
            DrawSquad(projection, size);
            if ((obrigatorio ?? objective) is Vector3 etapa)
                DesenharSimbolo(projection.Point(etapa), Accent, 16f, false);
            if (mostrarGps && pontoDeVoltaLivre.salvo is Vector3 salvo && !marcadorDoPontoDeVolta)
            {
                Vector2 marca = projection.Point(salvo);
                if (Inside(marca, size, 9f))
                {
                    PinDot(marca, Accent, 12f, ring: true);
                    Label(new Rect(marca.x + 10f, marca.y - 9f, 140f, 18f), L("Saved spot", "Ponto salvo"), markerText, Accent);
                }
            }
            if (mostrarGps && Waypoint is Vector3 marcado)
                DesenharSimbolo(projection.Point(marcado), Route, 16f, true);
            if (cursorDoControle)
            {
                float cursor = Vector2.Distance(jogadorNaTela, size * .5f) < 16f
                    ? CostaMarcadorJogador.Tamanho(scale) + 11f : 9f;
                PinDot(size * .5f, new Color(.06f, .08f, .10f), cursor + 4f, ring: true);
                PinDot(size * .5f, Route, cursor, ring: true);
            }
            // Mesmo que a panorâmica retire o jogador da tela, não perder a
            // referência. O rótulo distingue a seta de retorno da seta corporal.
            float raio = CostaMarcadorJogador.Tamanho(scale) * .5f;
            var sinal = CostaRumo.Localizar(jogadorNaTela.x, jogadorNaTela.y, size.x, size.y, heading, raio);
            float norte = sinal.X < 110f && sinal.Y < 54f ? size.x - 60f : 11f;
            Label(new Rect(norte, 8, 54, 24), "N ↑", small, Text);
            if (sinal.Fora)
            {
                float placar = sinal.X < size.x * .5f ? sinal.X + raio + 3f : sinal.X - raio - 53f;
                var placa = new Rect(placar, sinal.Y - 10f, 50f, 20f);
                Fill(placa, Frame);
                Label(placa, L("You", "Você"), centroDoMapa, Text);
            }
            PlayerArrow(new Vector2(sinal.X, sinal.Y), sinal.Rumo, scale);
            GUI.EndGroup();

            if (legendaAberta)
                DesenharLegenda(legend);
            bool explorar = explorarLivre && mostrarGps && !obrigatorio.HasValue && !objective.HasValue &&
                !Waypoint.HasValue && Session?.Online != true;
            int vistos = 0, total = 0, faltamNaMargem = 0;
            int proximo = explorar ? ProximoMarcoTuristico(player,out vistos,out total,out faltamNaMargem) : -1;
            DesenharControlesDoMapa(player, destino, width, footer, toque, pixelsPerMeter, explorar, proximo, vistos, total, faltamNaMargem);
            DesenharDicaDoMapa(width, footer, toque, explorar);
            DesenharIndicadorDoZoom(width, botoesDaVolta);
            GUI.matrix = previous;
        }

        private void DesenharControlesDoMapa(Vector3 jogador, Vector3? destino, float largura, float y, bool toque, float pixelsPorMetro, bool explorar, int proximo, int vistos, int total, int faltamNaMargem)
        {
            float x = 27f;
            if (toque)
            {
                for (int i = 0; i < TeclasDeToque.Length; i++)
                {
                    if (Button(new Rect(x + i * 49, y, 45, 43), TeclasDeToque[i], false))
                    {
                        float passo = 62f / pixelsPorMetro;
                        mapCenter += i switch { 0 => Vector2.left * passo, 1 => Vector2.right * passo,
                            2 => Vector2.up * passo, _ => Vector2.down * passo };
                        ClampCenter();
                    }
                }
                x += 204f;
            }
            if (Button(new Rect(x, y, 45, 43), "−", false))
                zoom = Mathf.Max(ZoomMinimo, zoom / 1.25f);
            if (Button(new Rect(x + 49, y, 45, 43), "+", false))
                zoom = Mathf.Min(ZoomMaximo, zoom * 1.25f);
            bool focarDestino = CostaRadar.FocarDestino(mapCenter.x, mapCenter.y, jogador.x, jogador.z,
                destino?.x, destino?.z, -151f, CostaArquipelago.Ilha.xMax, -64f, CostaCity.HighwayEnd);
            if (Button(new Rect(x + 101, y, 140, 43), focarDestino
                ? L("Center destination", "Ver destino") : L("Center player", "Centralizar"), false))
            {
                Vector3 alvo = focarDestino ? destino.Value : jogador;
                mapCenter = new Vector2(alvo.x, alvo.z);
                ClampCenter();
            }
            if (Waypoint.HasValue)
            {
                if (Button(new Rect(largura - 192f, y, 165, 43), L("Clear waypoint", "Limpar marcador"), false))
                    ClearWaypoint();
            }
            else if (explorar)
            {
                Rect area = new(largura - 192f,y,165,43);
                if (proximo >= 0)
                {
                    if (Button(area,L($"Explore · {vistos}/{total}", $"Explorar · {vistos}/{total}"),false))
                        MarcarPin(proximo);
                }
                else
                    Label(area, CostaRadar.StatusSemNovoMarco(vistos,total,faltamNaMargem) switch
                    {
                        CostaRadar.FimDaExploracao.Completa => L("All explored ✓", "Tudo explorado ✓"),
                        CostaRadar.FimDaExploracao.OutraMargem => L("Other shore", "Outra margem"),
                        _ => L("Visit nearby", "Visite este local")
                    },small,Muted);
            }
        }

        private void DesenharDicaDoMapa(float largura, float y, bool toque, bool explorar)
        {
            float esquerda = toque ? 484f : 285f;
            float direita = largura - (Waypoint.HasValue || explorar ? 201f : 27f);
            string dica;
            if (toque)
                dica = L("Tap to mark · Drag to pan", "Toque: marcar · Arraste: mover");
            else if (CostaUi.DicasDeControle)
            {
                string controle = CostaUi.MenuPad?.layout;
                bool playStation = controle != null &&
                    (controle.Contains("DualShock") || controle.Contains("DualSense"));
                dica = playStation
                    ? L("Right stick: pan · L2/R2: zoom · □: mark", "Analógico dir.: mover · L2/R2: zoom · □: marcar")
                    : L("Right stick: pan · LT/RT: zoom · X: mark", "Analógico dir.: mover · LT/RT: zoom · X: marcar");
            }
            else
                dica = L("Click: mark · Right-drag: pan · Scroll: zoom", "Clique: marcar · Arraste (dir.): mover · Roda: zoom");
            Label(new Rect(esquerda, y, direita - esquerda, 42), dica, small, Muted);
        }

        private void DesenharIndicadorDoZoom(float largura, int botoesDaVolta)
        {
            if (Event.current.type != EventType.Repaint) return;
            float fim = largura - (botoesDaVolta == 3 ? 362f : botoesDaVolta == 2 ? 272f : botoesDaVolta == 1 ? 150f : 27f);
            if (fim - 537f < 48f) return;
            var leitura = (Decimos: Mathf.RoundToInt(zoom * 10f),
                Limite: zoom <= ZoomMinimo ? -1 : zoom >= ZoomMaximo ? 1 : 0, Pt: Portuguese,
                Compacta: fim - 537f < 170f);
            if (legendaDoZoom == null || leitura != leituraDoZoom)
            {
                leituraDoZoom = leitura;
                string valor = (leitura.Decimos / 10f).ToString("0.0",
                    System.Globalization.CultureInfo.GetCultureInfo(leitura.Pt ? "pt-BR" : "en-US"));
                string limite = leitura.Limite < 0 ? L(" · Min", " · Mín.") :
                    leitura.Limite > 0 ? L(" · Max", " · Máx.") : "";
                legendaDoZoom = (leitura.Compacta ? "" : L("Map zoom ", "Zoom do mapa ")) + valor + "×" + limite;
            }
            estiloDoZoom ??= new GUIStyle(small) { alignment = TextAnchor.MiddleRight };
            Label(new Rect(537f, 57f, fim - 537f, 28f), legendaDoZoom, estiloDoZoom,
                leitura.Limite == 0 ? Muted : Text);
        }

        private static (float Y, float Altura) FaixaDaLegenda(float alturaPainel, int linha, int linhas)
        {
            const float inicio = 73f, margem = 9f;
            float passo = Mathf.Min(25f, (alturaPainel - inicio - margem) / linhas);
            return (inicio + linha * passo, passo);
        }

        private void DesenharLegenda(Rect legend)
        {
            float x = legend.x + 15f;
            if (Button(new Rect(x, legend.y + 11f, 109f, 29f),
                L("Places", "Lugares"), !legendaDeSinais)) legendaDeSinais = false;
            if (Button(new Rect(x + 115f, legend.y + 11f, 109f, 29f),
                L("Symbols", "Sinais"), legendaDeSinais)) legendaDeSinais = true;
            int linha = 0;
            int linhas = legendaDeSinais ? Territories != null ? 10 : 6 : 14;
            (float Y, float Altura) Proxima()
            {
                var (y, altura) = FaixaDaLegenda(legend.height, linha++, linhas);
                return (legend.y + y, altura);
            }
            void Item(Kind tipo, string ingles, string portugues)
            {
                var (y, altura) = Proxima();
                DrawLegend(x, y, altura, ColorFor(tipo), L(ingles, portugues), tipo);
            }
            if (!legendaDeSinais)
            {
                Label(new Rect(x, legend.y + 45f, 222f, 22f), L("✓ Visited   ◇ New", "✓ Visitado   ◇ Novo"), small, Muted);
                Item(Kind.Shop, "Shop / Workshop", "Loja / Oficina");
                Item(Kind.Manutencao, "Fuel and maintenance", "Combustível e manutenção");
                Item(Kind.Home, "Property", "Imóvel");
                Item(Kind.Safehouse, "Safehouse", "Esconderijo");
                Item(Kind.Police, "Police station", "Delegacia");
                Item(Kind.Landmark, "Landmark / Jobs", "Ponto / Serviços");
                Item(Kind.Profissao, "Professions", "Profissões");
                Item(Kind.Vendor, "Loot exchange", "Posto de venda");
                Item(Kind.Robbery, "Robbery location", "Local de roubo");
                Item(Kind.Golpe, "Heist / Operation", "Golpe / Operação");
                Item(Kind.Parkour, "Rooftop route", "Percurso de parkour");
                Item(Kind.Travessia, "Boat crossing", "Travessia de lancha");
                Item(Kind.Corrida, "Street race / Driving trials", "Corrida / Provas de direção");
                Item(Kind.Encontro, "Car meet", "Encontro de carros");
                return;
            }

            Label(new Rect(x, legend.y + 45f, 222f, 22f),
                L("ON YOUR MAP", "NO SEU MAPA"), small, Muted);
            void Sinal(string ingles, string portugues, int simbolo)
            {
                var (y, altura) = Proxima();
                var ponto = new Vector2(x + 7f, y + altura * .5f);
                switch (simbolo)
                {
                    case 0: DesenharSimbolo(ponto, Route, 13f, true); break;
                    case 1: DesenharSimbolo(ponto, Accent, 13f, false); break;
                    case 2: DrawAlarm(ponto); break;
                    case 3: PinDot(ponto, new Color(.32f, .65f, 1f), 15f, ring: true); break;
                    case 4:
                        PinDot(ponto, EventColor, 15f, ring: true);
                        PinDot(ponto, EventColor, 5f);
                        break;
                    case 5:
                        PinDot(ponto, new Color(.37f, .90f, .48f), 10f, ring: true);
                        PinDot(ponto, new Color(.96f, .78f, .32f), 5f);
                        break;
                }
                Label(new Rect(x + 22f, y, 200f, altura), L(ingles, portugues), small, Text);
            }
            Sinal("Your GPS waypoint", "Seu marcador GPS", 0);
            Sinal("Current objective", "Objetivo atual", 1);
            Sinal("Robbery in progress", "Roubo em andamento", 2);
            Sinal("Police: last seen", "Polícia: último avistamento", 3);
            Sinal("City event", "Evento na cidade", 4);
            Sinal("Squad member", "Membro do esquadrão", 5);
            if (Territories != null)
                for (int i = 0; i < 4; i++)
                {
                    var (y, altura) = Proxima();
                    DrawLegend(x, y, altura, CostaTerritorySystem.FactionSolidColor(i),
                        CostaTerritorySystem.FactionName(i));
                }
        }

        private string RumoDaFaixa(Vector3 delta)
        {
            bool pt = Portuguese;
            if (textoDoRumoCache == null || pt != idiomaDoRumoCache ||
                delta.x != deltaDoRumoCache.x || delta.y != deltaDoRumoCache.y || delta.z != deltaDoRumoCache.z)
            {
                textoDoRumoCache = Rumo(delta);
                deltaDoRumoCache = delta;
                idiomaDoRumoCache = pt;
            }
            return textoDoRumoCache;
        }

        private static string Rumo(Vector3 delta)
        {
            if (delta.x * delta.x + delta.z * delta.z < 1f)
            {
                int altura = CostaHudTexto.NivelRelativo(delta.y);
                return altura == 0 ? "—" : CostaHudTexto.NivelIcone(altura);
            }
            string[] rumos = Portuguese ? CompassLabelsPt : CompassLabels;
            return rumos[CostaRumo.Indice(CostaRumo.Angulo(delta.x, delta.z), rumos.Length)];
        }

        private static bool OnLand(Vector3 position)
        {
            return CostaCity.NaPraia(position) || CostaArquipelago.Terra(position) || CostaCity.OnRegionalLand(position) || (position.x >= -152 && position.z >= -64 && position.z <= 168
                && position.x <= (position.z >= 22 ? 78 : 25));
        }

        private void DrawBase(Vector2 size, Projection p)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Fill(new Rect(Vector2.zero, size), Water);
            if (mapBase == null) return;
            Rect atlas = p.Area(MapBounds);
            Rect tela = Rect.MinMaxRect(Mathf.Max(0f, atlas.xMin), Mathf.Max(0f, atlas.yMin),
                Mathf.Min(size.x, atlas.xMax), Mathf.Min(size.y, atlas.yMax));
            if (tela.width <= 0f || tela.height <= 0f) return;
            Rect uv = new((tela.x - atlas.x) / atlas.width, (atlas.yMax - tela.yMax) / atlas.height,
                tela.width / atlas.width, tela.height / atlas.height);
            GUI.DrawTextureWithTexCoords(tela, mapBase, uv);
        }

        internal static int DesenharCostaInicial(Rect area)
        {
            GUI.BeginGroup(area);
            int escolhido = -1;
            bool pintar = Event.current.type == EventType.Repaint;
            var projecao = new Projection(new Vector2(-20f, 361f), area.size, area.height / 875f);
            if (pintar)
            {
                Fill(new Rect(Vector2.zero, area.size), Water);
                DrawMapGeometry(System.Array.Empty<Rect>(), (retangulo, cor) => Fill(projecao.Area(retangulo), cor));
            }
            for (int i = 0; i <= CostaCity.Districts.Length; i++)
            {
                Vector2 p = projecao.Point(PontoInicial(i));
                Rect alvo = new(p.x - 17, p.y - 17, 34, 34);
                bool selecionado = CostaUi.TouchPointer ? CostaUi.Pick(alvo) :
                    GUI.Button(alvo, GUIContent.none, GUIStyle.none);
                if (selecionado)
                    escolhido = i;
                if (pintar)
                {
                    Fill(new Rect(p.x - 7, p.y - 7, 14, 14), i == 0 ? Accent : CostaCity.Districts[i - 1].Accent);
                    Fill(new Rect(p.x - 2, p.y - 2, 4, 4), Color.white);
                }
            }
            GUI.EndGroup();
            return escolhido;
        }

        internal static Vector3 PontoInicial(int bairro) => bairro == 0 ? new Vector3(-36, 0, 35) :
            new Vector3(-49f, 0, CostaCity.Districts[bairro - 1].Center - 7.4f);

        private static void DrawMapGeometry(IReadOnlyList<Rect> buildings, System.Action<Rect, Color> paint)
        {
            // Distinga águas rasas do atlas sem alterar a geografia. As
            // superfícies terrestres/píer abaixo ainda cobrem seus limites.
            var aguaDaBeira=new Color(.055f,.185f,.235f);
            paint(new Rect(78f,22f,6f,146f),aguaDaBeira);
            Rect ilhaRasa=CostaArquipelago.Ilha;
            paint(new Rect(ilhaRasa.xMin-2f,ilhaRasa.yMin-2f,ilhaRasa.width+4f,ilhaRasa.height+4f),aguaDaBeira);
            paint(new Rect(-152, 22, 230, 146), Land);
            paint(new Rect(-152, -64, 177, 86), Land);
            paint(CostaArquipelago.Ilha, Land);
            // A faixa de praia oriental existe no bloco da ilha. A indicação
            // permanece dentro do solo real, sem acrescentar área caminhável.
            Rect ilha=CostaArquipelago.Ilha;
            paint(new Rect(ilha.xMax-2f,ilha.yMin,2f,ilha.height),new Color(.46f,.40f,.30f));
            paint(new Rect(ilha.xMax-.9f,ilha.yMin,.9f,ilha.height),new Color(.35f,.32f,.27f));
            paint(CostaArquipelago.PierDaMarina, Street);
            paint(CostaArquipelago.Passarela, Street);
            paint(new Rect(26, 97, 40, 47), new Color(0.21f, 0.28f, 0.24f));
            // 1,4 m ≈ 2 texels: 0,46 m arredondava para zero e a linha sumia.
            for (int x = -150; x <= 70; x += 20)
                paint(new Rect(x, 22, 1.4f, 146), Grid);
            for (int z = -60; z < 168; z += 20)
                paint(new Rect(-151, z, z < 22 ? 176 : 228, 0.55f), Grid);

            foreach (var praca in CostaCity.Largos)
                paint(praca.Planta, new Color(.26f,.36f,.32f));
            foreach (float x in CostaCity.Avenues)
                paint(new Rect(x - 2.65f, 21, 5.3f, CostaCity.FimDaAvenida(x) - 21), Street);
            foreach (float z in CostaCity.CrossStreets)
                for (int trecho = 0; trecho <= CostaCity.Avenues.Length; trecho++)
                    if (CostaCity.TrechoDaTravessa(z, trecho, out float inicio, out float fim))
                        paint(new Rect(inicio,z - 2.35f,fim - inicio,4.7f),Street);
            paint(new Rect(-1.55f, -21, 3.1f, 45), Street);
            paint(new Rect(-28, -1.55f, 51, 3.1f), Street);

            foreach (CostaCity.District district in CostaCity.Districts)
            {
                paint(district.Area, Land);
                paint(new Rect(district.Area.xMin, district.Center - 4, district.Area.width, 8), Street);
            }
            for (int indice = 1; indice <= 2; indice++)
                paint(CostaCity.ParqueRegional(indice), new Color(.21f,.36f,.24f));
            paint(CostaCity.HighwayArea, Land);
            paint(new Rect(CostaCity.HighwayX - CostaCity.MeiaPista, CostaCity.HighwayStart,
                CostaCity.MeiaPista * 2, CostaCity.HighwayEnd - CostaCity.HighwayStart), Street);
            foreach (Rect areia in CostaCity.Areais)
            {
                paint(areia,new Color(.47f,.39f,.28f));
                // Mesmo limite da areia úmida em CostaCity.Praias: a borda
                // aparece no atlas sem sombrear rua, rota ou marcadores.
                paint(new Rect(areia.xMin,areia.yMin,areia.width,2.04f),new Color(.36f,.31f,.25f));
            }

            // O atlas e a paisagem usam a mesma planta dos novos acessos.
            var espacoPublico = new Color(.26f, .40f, .37f);
            paint(CostaCity.AreaMorroDaMare, new Color(.23f, .31f, .24f));
            paint(CostaCity.AltoDaMare, new Color(.29f, .35f, .27f));
            paint(CostaCity.AreaDaQuadraDoMorro, new Color(.18f, .40f, .37f));
            paint(CostaCity.AcessoOesteTerminalCalado, espacoPublico);
            paint(CostaCity.AcessoLesteTerminalCalado, espacoPublico);
            paint(CostaCity.PatioTerminalCalado, espacoPublico);
            paint(CostaCity.FaixaTerminalCalado, espacoPublico);
            float vertice = CostaCity.Districts[1].Center;
            paint(new Rect(1.92f, vertice - 52f, 4.16f, 30.2f), espacoPublico);
            paint(new Rect(-8f, vertice - 58.9f, 40f, 10.8f), espacoPublico);
            paint(CostaCity.AreaResortVice, new Color(.23f, .34f, .37f));
            paint(CostaCity.ConexaoParqueResortVice, espacoPublico);
            for (int lado = -1; lado <= 1; lado += 2)
                paint(new Rect(CostaCity.EixoPasseioRemake(lado) - CostaCity.MeiaLarguraPasseioRemake,
                    CostaCity.InicioPasseioRemake, 2 * CostaCity.MeiaLarguraPasseioRemake,
                    CostaCity.FimPasseioRemake - CostaCity.InicioPasseioRemake), espacoPublico);

            foreach (Rect building in buildings)
                paint(building, Buildings);
            foreach (Vector2 center in HarborBlockout.WarehouseCenters)
                paint(new Rect(center.x - 5.25f, center.y - 4.25f, 10.5f, 8.5f), Buildings);
            Acessos(CostaOrlaPorto.Camara);
            Acessos(CostaOrlaPorto.Clube);

            void Acessos(CostaOrlaPorto.Sala sala)
            {
                paint(new Rect(sala.Sul.X - sala.LarguraPorta * .5f, sala.Frente - .75f,
                    sala.LarguraPorta, 2.1f), Street);
                paint(new Rect(sala.Norte.X - sala.LarguraPorta * .5f, sala.Fundo - 1.35f,
                    sala.LarguraPorta, 2.1f), Street);
            }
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
                case Kind.Golpe: return new Color(.98f, .76f, .45f);
                case Kind.Corrida: return new Color(1f, .64f, .25f);
                case Kind.Manutencao: return new Color(.71f, .94f, .44f);
                case Kind.Encontro: return new Color(.99f, .57f, .83f);
                case Kind.Profissao: return new Color(.84f, .75f, 1f);
                default: return new Color(0.78f, 0.81f, 0.72f);
            }
        }

        private static void RefreshRoute(Vector3 from, Vector3 to, CanalMini canal, bool paraEstimarCaminhada = false)
        {
            double agora = Time.unscaledTimeAsDouble;
            float afastamento = (from - canal.De).sqrMagnitude;
            float mudanca = (to - canal.Ate).sqrMagnitude;
            bool estimativaDesatualizada = paraEstimarCaminhada && agora - canal.UltimaBusca >= .55 &&
                (afastamento > 4f || canal.Ate != to);
            if (!estimativaDesatualizada && !CostaRadar.Recalcular(agora, canal.UltimaBusca, afastamento, mudanca, canal.Quantidade >= 2))
                return;
            canal.De = from;
            canal.Ate = to;
            canal.UltimaBusca = agora;
            canal.Quantidade = 0;
            if (canal.Curvas != null)
                System.Array.Clear(canal.Curvas, 0, canal.Curvas.Length);
            if (NavMesh.SamplePosition(from, out NavMeshHit start, 4f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(to, out NavMeshHit end, 7f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, canal.Caminho) &&
                canal.Caminho.status == NavMeshPathStatus.PathComplete)
                canal.Quantidade = canal.Caminho.GetCornersNonAlloc(canal.Pontos);
        }

        // Reutiliza a rota do minimapa. Sem rota válida, o HUD só informa a distância ao destino.
        internal bool ProximaCurva(Vector3 from, Vector3 to, out int curva, out int metros)
        {
            curva = 0;
            metros = 0;
            if (Event.current.type == EventType.Repaint)
                RefreshRoute(from, to, ocupadoP1);
            if (!CostaRadar.RotaUtilizavel(ocupadoP1.Quantidade,
                (from - ocupadoP1.De).sqrMagnitude, (to - ocupadoP1.Ate).sqrMagnitude))
                return false;
            var route = ocupadoP1.Pontos;
            int routeCount = ocupadoP1.Quantidade;
            float distancia = 0f;
            GeometriaDaCurva dinamica = default;
            for (int i = 1; i + 1 < routeCount; i++)
            {
                // A primeira perna acompanha o jogador; as demais só mudam quando a rota muda.
                ref GeometriaDaCurva g = ref (i == 1 ? ref dinamica :
                    ref (ocupadoP1.Curvas ??= new GeometriaDaCurva[route.Length])[i]);
                if (!g.Pronta)
                {
                    Vector3 antes = route[i] - (i == 1 ? from : route[i - 1]);
                    Vector3 depois = route[i + 1] - route[i];
                    // Uma dobra da rota em outro andar não é uma curva desta rua.
                    g.Vertical = CostaRadar.MudancaVertical(antes.y, antes.x * antes.x + antes.z * antes.z) ||
                        CostaRadar.MudancaVertical(depois.y, depois.x * depois.x + depois.z * depois.z);
                    if (!g.Vertical)
                    {
                        antes.y = depois.y = 0f;
                        g.Antes = antes;
                        g.Depois = depois;
                        g.Comprimento = antes.magnitude;
                    }
                    g.Pronta = true;
                }
                if (g.Vertical) break;
                distancia += g.Comprimento;
                if (distancia > 110f)
                    break;
                if (distancia < 2.5f || g.Antes.sqrMagnitude < 4f || g.Depois.sqrMagnitude < 4f)
                    continue;
                if (!g.AnguloPronto)
                {
                    g.Angulo = Vector3.SignedAngle(g.Antes, g.Depois, Vector3.up);
                    g.AnguloPronto = true;
                }
                float angulo = g.Angulo;
                // Nas bifurcações suaves e nas voltas fechadas demais, não chute uma instrução.
                if (Mathf.Abs(angulo) < 36f || Mathf.Abs(angulo) >= 145f)
                    continue;
                curva = angulo > 0f ? 1 : -1;
                metros = Mathf.CeilToInt(distancia / 5f) * 5;
                return true;
            }
            return false;
        }

        private void DrawRoute(Vector3 from, Vector3 to, Projection projection, Color color,
            Vector2 size, CanalMini canal)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            RefreshRoute(from, to, canal);
            if (!CostaRadar.RotaUtilizavel(canal.Quantidade, (from - canal.De).sqrMagnitude,
                (to - canal.Ate).sqrMagnitude))
                return;
            var route = canal.Pontos;
            int routeCount = canal.Quantidade;
            Rect clip = new(2f, 2f, Mathf.Max(1f, size.x - 4f), Mathf.Max(1f, size.y - 4f));
            int setas = 0;
            Vector2 anterior = projection.Point(from);
            for (int i = 1; i < routeCount; i++)
            {
                Vector2 start = anterior;
                Vector2 end = projection.Point(route[i]);
                // Guarde o vértice original mesmo quando o trecho for cortado.
                anterior = end;
                if (!ClipSegment(clip, ref start, ref end))
                    continue;
                RoadLine(start, end, 5, new Color(.05f,.12f,.15f,.9f));
                RoadLine(start, end, 3f, color);
                Vector2 delta = end - start;
                if (delta.sqrMagnitude < 36f * 36f || setas >= 16)
                    continue;
                Vector2 rumo = delta.normalized * 6f;
                Vector2 lado = new(-rumo.y, rumo.x);
                Vector2 meio = (start + end) * .5f;
                RoadLine(meio - rumo + lado * .7f, meio, 2.5f, Color.white);
                RoadLine(meio - rumo - lado * .7f, meio, 2.5f, Color.white);
                setas++;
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

        private void DrawLegend(float x, float y, float altura, Color color, string text, Kind? kind = null)
        {
            Vector2 centro = new(x + 7f, y + altura * .5f);
            if (kind is Kind icon) PinIcon(centro, icon, 13f);
            else Fill(new Rect(centro.x - 5f, centro.y - 5f, 10f, 10f), color);
            Label(new Rect(x + 22f, y, 200f, altura), text, small, Text);
        }

        private void PickDestination(Projection projection, Vector2 mouse, Vector2 size)
        {
            int pinIndex = -1;
            float closest = 13 * 13;
            for (int i = 0; i < Points.Length; i++)
            {
                if (i != selected && !VisivelNoFiltro(Points[i].Type))
                    continue;
                Vector2 pin = projection.Point(Points[i].Position);
                float distance = (pin - mouse).sqrMagnitude;
                if (distance < closest && Inside(pin, size, 7))
                {
                    closest = distance;
                    pinIndex = i;
                }
            }

            if (EventoPonto31 is Vector3 urbano)
            {
                Vector2 marca = projection.Point(urbano);
                if (Inside(marca, size, 9) && (marca - mouse).sqrMagnitude < closest)
                {
                    MarcarEvento31();
                    return;
                }
            }

            if (pinIndex >= 0)
            {
                // Sem título: WaypointTitle relê Points[selected].Title, sempre no idioma atual.
                MarcarPin(pinIndex);
                return;
            }

            Vector3 destination = projection.World(mouse);
            // O mapa é plano, mas o Alto tem piso até 7,25 m acima da rua.
            // Use o NavMesh já ativo para evitar marcar abaixo de terraplenos
            // ou sobre uma cobertura que o jogador não consegue alcançar.
            if (CostaCity.AltoDaMare.Contains(new Vector2(destination.x, destination.z)))
            {
                if (Physics.Raycast(destination + Vector3.up * 16f, Vector3.down, out var piso,
                    17f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    NavMesh.SamplePosition(piso.point, out var acesso, 1.4f, NavMesh.AllAreas) &&
                    CostaCity.AltoDaMare.Contains(new Vector2(acesso.position.x, acesso.position.z)))
                    Marcar(acesso.position);
                else avisoDestinoInvalidoAte = Time.unscaledTime + 2.5f;
                return;
            }
            if (OnLand(destination) && !Physics.CheckCapsule(destination + Vector3.up * 0.4f,
                destination + Vector3.up * 1.4f, 0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                Marcar(destination);
            }
            else avisoDestinoInvalidoAte = Time.unscaledTime + 2.5f;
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

        private static IEnumerable<float> BuildKindIcons(Texture2D[] icons,CostaWorldBuildSlice fatia)
        {
            int concluidos=0;
            icons[(int)Kind.Landmark] = BuildShape("place", p =>
                Mathf.Abs(p.magnitude - .27f) - .087f);
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Parkour] = BuildShape("gate", p =>
                Mathf.Max(Mathf.Abs(Mathf.Abs(p.x) - .23f) - .075f, Mathf.Abs(p.y) - .36f));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Travessia] = BuildShape("ferry", p => Mathf.Min(
                Box(p - new Vector2(0f, -.16f), new Vector2(.35f, .09f), .04f),
                Box(p - new Vector2(-.07f, .13f), new Vector2(.17f, .12f), .03f)));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Shop] = BuildShape("shop", p => Box(p, new Vector2(.36f, .36f), .08f));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Robbery] = BuildShape("robbery",
                p => Mathf.Max(-p.y - .30f, Mathf.Abs(p.x) * .873f + p.y * .488f - .185f));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Home] = BuildShape("home", p => Mathf.Min(
                Box(p - new Vector2(0f, -.1f), new Vector2(.27f, .2f), 0f),
                Mathf.Max(.1f - p.y, Mathf.Abs(p.x) * .6f + p.y * .8f - .32f)));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Safehouse] = BuildShape("safehouse", p => Mathf.Min(
                Box(p, new Vector2(.38f, .12f), .03f), Box(p, new Vector2(.12f, .38f), .03f)));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Vendor] = BuildShape("vendor", p => (Mathf.Abs(p.x) + Mathf.Abs(p.y) - .4f) * .7071f);
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Golpe] = BuildShape("golpe", p => Mathf.Min(
                Box(p - new Vector2(-.16f, -.02f), new Vector2(.055f, .23f), .025f),
                Mathf.Min(Box(p, new Vector2(.055f, .34f), .025f),
                    Box(p - new Vector2(.16f, -.02f), new Vector2(.055f, .23f), .025f))));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Police] = BuildShape("police", p => Mathf.Max(
                Mathf.Abs(p.x) - (.34f - .9f * Mathf.Max(0f, -.05f - p.y)), Mathf.Abs(p.y) - .4f));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Corrida] = BuildShape("finish flag", p => Mathf.Min(
                Box(p - new Vector2(-.26f, 0f), new Vector2(.053f, .39f), .025f),
                Mathf.Min(Box(p - new Vector2(-.09f, .26f), new Vector2(.11f, .11f), .02f),
                    Mathf.Min(Box(p - new Vector2(.12f, .06f), new Vector2(.12f, .11f), .02f),
                        Box(p - new Vector2(.31f, .26f), new Vector2(.10f, .11f), .02f)))));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Manutencao] = BuildShape("fuel pump", p => Mathf.Min(
                Mathf.Max(Box(p - new Vector2(-.09f, -.02f), new Vector2(.26f, .35f), .055f),
                    -Box(p - new Vector2(-.09f, .12f), new Vector2(.14f, .10f), .03f)),
                Mathf.Min(Box(p - new Vector2(.29f, -.11f), new Vector2(.06f, .19f), .035f),
                    Box(p - new Vector2(.32f, .09f), new Vector2(.10f, .054f), .025f))));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Profissao] = BuildShape("work briefcase", p => Mathf.Min(
                Box(p - new Vector2(0f, -.07f), new Vector2(.38f, .25f), .045f),
                Mathf.Max(Box(p - new Vector2(0f, .2f), new Vector2(.185f, .15f), .035f),
                    -Box(p - new Vector2(0f, .21f), new Vector2(.11f, .095f), .02f))));
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            icons[(int)Kind.Encontro] = BuildShape("two parked cars", p =>
            {
                var a = p - new Vector2(-.11f, .15f);
                var b = p - new Vector2(.10f, -.18f);
                return Mathf.Min(
                    Mathf.Min(Box(a, new Vector2(.29f, .095f), .046f),
                        Box(a - new Vector2(-.025f, .107f), new Vector2(.16f, .067f), .028f)),
                    Mathf.Min(Box(b, new Vector2(.29f, .095f), .046f),
                        Box(b - new Vector2(.025f, .107f), new Vector2(.16f, .067f), .028f)));
            });
            if(fatia.Exhausted){yield return ++concluidos/(float)icons.Length;fatia.BeginFrame();}else concluidos++;
            yield return 1f;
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
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Costa minimap icon " + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = texture.GetRawTextureData<Color32>().AsSpan();
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float alpha = Mathf.Clamp01(.5f - distance(new Vector2((x + .5f) / size - .5f, (y + .5f) / size - .5f)) * size);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            texture.Apply(false, true);
            return texture;
        }
        // Círculo com miolo = ponto escolhido pelo jogador; losango = missão.
        // A diferença é geométrica, não apenas de cor.
        internal void DesenharSimbolo(Vector2 posicao, Color cor, float tamanho, bool gps)
        {
            if (!gps)
                DrawObjective(posicao, cor, tamanho);
            else
            {
                PinDot(posicao, cor, tamanho + 2f, ring: true);
                PinDot(posicao, cor, tamanho * .36f);
            }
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

        private void IndicadorDaCamera(Vector2 centro, float olhar, float rumo, float escala)
        {
            // A ponta clara acompanha o veículo/corpo. O arco azul responde à
            // câmera livre sem girar ruas, texto ou a matriz do grupo IMGUI.
            var sinal = CostaMarcadorJogador.DirecaoDaCamera(olhar, rumo, CostaMarcadorJogador.Tamanho(escala));
            if (sinal.Opacidade <= 0f || olharTexture == null) return;
            float raio = sinal.Ponta.magnitude + 1.5f;
            Color cor = GUI.color;
            GUI.color = cor * new Color(1f, 1f, 1f, sinal.Opacidade);
            GUI.DrawTextureWithTexCoords(new Rect(centro.x - raio, centro.y - raio, raio * 2f, raio * 2f),
                olharTexture, CostaMarcadorJogador.Recorte(olhar, true));
            GUI.color = cor;
        }

        private void PlayerArrow(Vector2 position, float angle, float escalaHud)
        {
            if (Event.current.type != EventType.Repaint) return;
            float tamanho = CostaMarcadorJogador.Tamanho(escalaHud);
            PinDot(position, new Color(.015f, .035f, .05f, .97f), tamanho + 3f);
            Rect area = new(position.x - tamanho * .5f, position.y - tamanho * .5f, tamanho, tamanho);
            if (arrowTexture != null)
                GUI.DrawTextureWithTexCoords(area, arrowTexture, CostaMarcadorJogador.Recorte(angle));
            else
            {
                string[] rumos = Portuguese ? CompassLabelsPt : CompassLabels;
                Label(area, rumos[CostaRumo.Indice(angle, rumos.Length)], centroDoMapa, Text);
            }
        }

        private static Texture2D BuildPinTexture(bool ring)
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = ring ? "Costa minimap ring" : "Costa minimap pin",
                wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = texture.GetRawTextureData<Color32>().AsSpan();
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
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D BuildArrowTexture(bool camera)
        {
            int tile = camera ? CostaMarcadorJogador.TexturaOlhar : CostaMarcadorJogador.Textura;
            int size = tile * CostaMarcadorJogador.LadoAtlas;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = camera ? "Costa minimap gaze" : "Costa minimap arrow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = texture.GetRawTextureData<Color32>().AsSpan();
            for (int frame = 0; frame < CostaMarcadorJogador.Quadros; frame++)
            {
                int ax = frame % CostaMarcadorJogador.LadoAtlas * tile;
                int ay = frame / CostaMarcadorJogador.LadoAtlas * tile;
                float angle = frame * 2f * Mathf.PI / CostaMarcadorJogador.Quadros;
                float sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                for (int y = 0; y < tile; y++)
                    for (int x = 0; x < tile; x++)
                        pixels[(ay + y) * size + ax + x] = CostaMarcadorJogador.Pixel(x, y, sin, cos, camera);
            }
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D BuildObjectiveTexture()
        {
            const int size = 16;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Costa minimap objective", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
            };
            var pixels = texture.GetRawTextureData<Color32>().AsSpan();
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
            Filtro.Servicos => tipo is Kind.Shop or Kind.Vendor or Kind.Home or Kind.Police or Kind.Safehouse or Kind.Manutencao or Kind.Profissao,
            Filtro.Provas => tipo is Kind.Parkour or Kind.Golpe or Kind.Corrida or Kind.Encontro,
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

        private static void DesenharTravessia(Projection projecao, Vector2 tamanho)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            Vector2 de = projecao.Point(CostaArquipelago.Porto);
            Vector2 ate = projecao.Point(CostaArquipelago.Atracadouro);
            Rect limites = new(Vector2.one, tamanho - Vector2.one * 2f);
            for (int i = 0; i < 9; i++)
            {
                Vector2 inicio = Vector2.Lerp(de, ate, i / 9f);
                Vector2 fim = Vector2.Lerp(de, ate, (i + .67f) / 9f);
                if (ClipSegment(limites, ref inicio, ref fim))
                    RoadLine(inicio, fim, 2.6f, CostaArquipelago.Azul);
            }
        }

        private void InvalidarCaminho()
        {
            ocupadoP1.UltimaBusca = -1;
            if (ocupadoP2 != null) ocupadoP2.UltimaBusca = -1;
        }

        internal void ClearWaypoint()
        {
            avisoDestinoInvalidoAte = 0f;
            InvalidarCaminho();
            Waypoint = null;
            marcadorDoPontoDeVolta = false;
            marcacaoEvento31.LimparMarcacao();
            tituloDoMarcador = null;
            marcadorDaEtapaSolo = false;
            selected = -1;
        }

        private void EnsureStyles()
        {
            if (title != null)
                return;
            title = Style(24, FontStyle.Bold);
            small = Style(13, FontStyle.Bold);
            markerText = Style(CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? 13 : 11, FontStyle.Bold);
            centroDoMapa = new GUIStyle(markerText) { alignment = TextAnchor.MiddleCenter };
            fimDoMapa = new GUIStyle(markerText) { alignment = TextAnchor.MiddleRight };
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
