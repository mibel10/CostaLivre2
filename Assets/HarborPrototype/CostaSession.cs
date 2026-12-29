using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Unity.Services.Multiplayer;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession : IDisposable
    {
        internal const int DefaultPort = 7777;
        internal const int MaxPlayers = 16;
        private const int MaxPendingPeers = 8;
        private const float AuthTimeout = 6f;
        private const int MaxCommandsPerWindow = 40;
        private const float CommandWindowSeconds = 1f;
        internal const int Protocol = 63; // Protocolo 63: contratos emergentes (fugitivo/exportação) e encontros de rua 2.0 autoritativos.
        internal enum ResultadoDisparo { Legado, Acerto, Baixa, Bloqueio }
        // Campo opcional do snapshot. Um cliente anterior exibe o impacto de
        // antes; quando ausente, não inventar a origem nem a quantidade de HP.
        internal enum FonteDanoSala { Desconhecida, Queda, Ejecao, Campanha, Evacuacao, Combate }
        internal CostaComercio.Conta ComercioRecebido { get; private set; }
        internal CostaInvestigacao.Caderno CadernoRecebido { get; private set; }
        internal CostaInvestigacao.Noticia[] NoticiasRecebidas { get; private set; }
        internal long InicioDaAusencia { get; private set; }
        private readonly List<CostaInvestigacao.Noticia> noticiasDaSala = new(5);
        private bool noticiasMudaram;
        private byte[] bufferDoMundo = Array.Empty<byte>();

        private void RegistrarNoticia(int tipo, string nome)
        {
            if (noticiasDaSala.Count == 5)
                noticiasDaSala.RemoveAt(4);
            noticiasDaSala.Insert(0, new CostaInvestigacao.Noticia { tipo = tipo, nome = nome,
                momento = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() });
            noticiasMudaram = true;
        }
        private const float Interval = 0.083f;
        private readonly CostaQuadrosDaSessao quadrosRecebidos = new();
        internal const int PoliceArmor = 50;
        internal const int MaxWanted = PerfilProcurado.MaxSala;
        internal const int VehiclePurchasedNotice = 44;
        internal const int SideJobPaidNotice = 46;
        internal const int EscapedHeatNotice = 47;
        internal const int SurvivedSiegeNotice = 48;
        private const float ArrestTime = 1.25f;
        private const int PoliceKit = (1 << 0) | (1 << 3);
        internal static readonly Vector3 CriminalSpawn = CostaCity.CitySpawn + Vector3.left * 2.8f;
        internal static readonly Vector3 PoliceSpawn = CostaCity.Station + new Vector3(0, 0, -4.1f);
        private static readonly Vector3 Holding = CostaPrisonEscape.Cela;

        [Serializable]
        internal sealed class Avatar
        {
            public int id;
            public int visualSlot; // Atribuído pelo anfitrião; 0 mantém snapshots antigos.
            public string name;
            public Vector3 pos;
            public float yaw;
            public bool police;
            public int squad;
            public bool crouched;
            public bool standing = true;
            public bool playing;
            public bool moving;
            public bool running;
            public bool aiming;
            public float aimPitch;
            public float jumpPose = -1;
            public float rollPose = -1;
            public bool sliding;
            public float slideProgress;
            public float landingCompression;
            public int gesture;
            public float gestureProgress;
            public float impactStrength;
            public float reloadProgress = -1;
            public int reloadNumber;
            public int reloadedWeapon = -1;
            public Vector3 gestureTarget;
            public int equipped = 0;
            public int shotNumber;
            public int shotWeapon = -1;
            public int health = CostaEncounter.VidaPadrao;
            public int armor;
            public int wantedLevel;
            public FaseProcura procuraFase;
            public int procuraSegundos;
            public bool carryingLoot;
            public int posturaTatica;
            public bool inclinadoJanela;
            public float anguloTiro360;
            public float bolsaPreenchimento;
            public int statusDisfarce;
            public float arrestProgress;
            public float arrestThreat;
            public int outfit;
            public long fashion;
            public int vehicle = -1;
            public int seatIndex;
            public int seat = -1;
            public int lift = -1;
            public int doorCar = -1;
            public int doorSide;
            public float doorTime;
            public Vector3 doorStart;
            public Vector3 doorStep;
            public Vector3 doorCenter;
            public float doorYaw;
            public int revision;
            public int held;
            public float bikeLean;
            public bool pedirGrau, pedirDesvirar, ejetado;
            public bool boosting;
            public bool braking;
            public CostaParkour.Move parkour;
            public Vector3 parkourStart, parkourDirection, parkourPoint, ganchoEncaixe;
            public int ganchoVeiculo = -1;
            public bool parkourAssisted;
            public float parkourProgress;
            public int parkourRace;
            public bool arrestProtected;
            public bool mergulhando;
        }

        [Serializable]
        internal sealed class Vehicle
        {
            // DTO da frota no protocolo 52: JsonUtility serializa os campos,
            // não as propriedades. Mantém precisão e estado integral com chaves
            // curtas, para os carros adicionais caberem no mesmo quadro de 32 KiB.
            public Vector3 pos;
            public float y, s, l, a, c, g, df, dr;
            public int d, pm, vm, ex;
            public long t;
            public bool f, w, na;
            public float nc = 1f;
            public float sj, bf, bk, fi = 1f;
            public CostaSideJobs.View j;

            internal float yaw { get => y; set => y = value; }
            internal float speed { get => s; set => s = value; }
            internal int driver { get => d; set => d = value; }
            internal CostaSideJobs.View corrida { get => j; set => j = value; }
            internal long tune { get => t; set => t = value; }
            internal float lean { get => l; set => l = value; }
            internal float arfagem { get => a; set => a = value; }
            internal float capotamento { get => c; set => c = value; }
            internal float grau { get => g; set => g = value; }
            internal float frontDamage { get => df; set => df = value; }
            internal float rearDamage { get => dr; set => dr = value; }
            internal int tireMask { get => pm; set => pm = value; }
            internal int glassMask { get => vm; set => vm = value; }
            internal bool fuelBurning { get => f; set => f = value; }
            internal bool wrecked { get => w; set => w = value; }
            internal float nitroCharge { get => nc; set => nc = value; }
            internal bool nitroActive { get => na; set => na = value; }
            internal int extrasMask { get => ex; set => ex = value; }
            internal float sujeira { get => sj; set => sj = value; }
            internal float brilhoDiscoFreio { get => bf; set => bf = value; }
            internal float pulsoBackfire { get => bk; set => bk = value; }
            internal float intensidadeFaroisIgnicao { get => fi; set => fi = value; }

            [NonSerialized] internal int GeracaoDeUso;
            [NonSerialized] internal float abandonadoDesde, proximoImpacto, verificarEncaixe;
            [NonSerialized] internal CostaRampas.Voo voo;
            [NonSerialized] internal float sentidoTombo, tempoCapotado, impactoEjecao;
            [NonSerialized] internal bool pediuGrau;
            [NonSerialized] internal float chaosVerticalSpeed, chaosNextHop;
            [NonSerialized] internal bool chaosRebounded, chaosBraking;
            [NonSerialized] internal bool TuneChosen;
            [NonSerialized] internal CostaCondicaoVeicular.Estado CondicaoVeicular;
            [NonSerialized] internal string DonoDaCondicao;
        }

        [Serializable]
        internal sealed class ImpactEvent
        {
            public string type = "surface";
            public int protocol = Protocol;
            public int material;
            public Vector3 point;
            public Vector3 normal;
            public bool broken;
        }

        [Serializable]
        private sealed class Frame
        {
            public string type;
            public int protocol;
            public string frota;
            public bool estadoCompactoKcp;
            public int cv; // state: condição quantizada do carro para o piloto.
            public int index;
            public int pong;
            public int staminaRefill;
            public int amount;
            public long option;
            public int id;
            public ConviteEsquadrao conviteEsquadrao;
            public VistaEncontro encontro;
            public int sinalEvento;
            public int credits;
            public int bankPersonal, bankBusiness, transaction;
            public int dirtyCash;
            public int trunkMask, motelsMask;
            public CostaEmpireSave empireState;
            public CostaCrewSave crewState;
            public CostaOrlaGramSave orlaGramState;
            public int ownedVehicles, territoryVault;
            public int fashionOwned, fashionHomes;
            public CostaLedger.Entry[] bankHistory;
            public CostaCampaign.Progress campaign;
            public string roomLabel, voiceSession;
            public bool roomPublic;
            public int evidence;
            public CrewOrder crew;
            public int weapons;
            public int notice;
            public bool encontroDisponivel;
            public bool chatIdentificado;
            public bool habilitaConvitesEsquadrao;
            public long quadroDaSessao;
            public bool hasWorldHour;
            public float worldHour;
            public int temporalDaOrla;
            public CostaInvestigacao.Noticia[] noticias;
            public CostaBanda.Vista banda;
            public CostaArquipelago.Barco barco;
            public CostaSede.Configuracao clube;
            public CostaLigaDaOrla.Tabela liga;
            public string name;
            public string password;
            public string chatText;
            public string heistAuthority;
            public int hostId;
            public string challenge;
            public string instanciaDaSala;
            public bool atividadesDaSala, rondasUrbanas, encontroDoConvite, temLojasExtras, suporteMareAlta;
            public string publicKey;
            public string signature;
            public Avatar pose;
            public Avatar[] players;
            public Vehicle[] vehicles;
            public int[] vehicleIds;
            public int humans, policeCount;
            public RosterEntry[] roster;
            public string vagas;
            public int[] bag;
            public int equipSequence;
            public int[] loaded;
            public bool[] reloading;
            public bool[] sites;
            public CostaInteriors.State[] interiors;
            public bool[] alarms;
            public int[] crewSlots;
            public bool[] lojas, alarmesLojas;
            public int[] equipesLojas;
            public Dispatch dispatch;
            public CityOpportunity opportunity;
            public CargoEventView cargoEvent;
            public ProjetoVista projeto;
            public bool atividadesDisponiveis;
            public Vector3 direction;
            public Vector3 point;
            public int[] scenery;
            public CostaTraffic.Car[] traffic;
            public int[] territoryOwners;
            public int territoryContested;
            public CostaTraffic.CityEvent cityEvent;
            public CostaCitizenFrame citizens;
            public CostaPoliceFrame police;
            public CostaEventoCidadeFrame eventoCidade;
            public CostaMundoVivoNet mundoVivo;
            public CostaCampaignExecution.State campaignAuthority;
            public int grupoHistoria, cenaHistoria, votoHistoria, atorHistoria;
            public int harmSequence;
            public int harmAmount;
            public int harmLifeLost;
            public FonteDanoSala harmKind;
            public Vector3 harmSource;
            public int pressureSequence;
            public int hitMarkerSequence;
            public bool hitMarkerKill;
            public ResultadoDisparo hitMarkerOutcome;
            public int blockMarkerSequence;
            public Vector3 pressureSource;
            public CostaFootballMatch.View football;
            public int footballSide, footballInviteFrom, footballInvited;
            public ParkourRaceView parkourRace;
            public ChaosView chaos;
            public CostaSideJobs.View sideJob;
            public VistaFugaCoop fugaPrisao;
            public bool suportaFugaPrisao, suportaFugaSolo;
            public VistaFugaSolo fugaSolo;
            public bool temGolpe;
            public GolpeVista golpe;
            public SaqueAutorizado[] cashTokens;
            public EntregaOrlaVista entregaOrla;
            public CostaDupla.Vista vistaDupla;
            public CostaMareAltaVista mareAlta;
            public bool mareAltaPodeEntrar;
            public bool caixaFesta;
            public int naufragio;
            public float arMergulho;
            public int estiloCasa, estiloGaragem;
            public CostaJogosDeBairro.Vista mesaBairro;
            public CostaComercio.Conta comercio;
            public CostaInvestigacao.Caderno investigacao;
            public CostaProvas.Vista provaCriada;
            public CostaTemporada.Vista temporada;
            public CostaRacha.Vista racha;
            public CostaCargas21.Vista c21;
            public CostaGuinchoReal.Vista gr21;
            public CostaServicos21.Vista servico21;
            public bool rachaDisponivel;
            public bool ac21, agr21;
        }

        // O receptor continua lendo Frame. Uma pose não precisa carregar todos
        // os campos vazios das demais mensagens em cada atualização.
        [Serializable]
        private sealed class QuadroDePose
        {
            public string type = "pose";
            public int protocol = Protocol;
            public Avatar pose;
        }

        private readonly QuadroDePose quadroDePose = new();

        // O mesmo leitor Frame aceita estes subconjuntos do JSON do protocolo 46.
        // A serialização é síncrona no Tick; a fila guarda bytes, não os objetos.
        [Serializable]
        private sealed class PedidoCurto
        {
            public string type;
            public int protocol = Protocol;
            public int index;
        }

        [Serializable]
        private sealed class EntradaCurta
        {
            public string type;
            public int protocol = Protocol;
            public int index, amount;
            public long option;
            public Vector3 direction;
        }

        [Serializable]
        private sealed class TextoDaSala
        {
            public string type = "chat";
            public int protocol = Protocol;
            public int id;
            public string name, chatText;
        }

        private readonly PedidoCurto pedidoCurto = new();
        private readonly EntradaCurta entradaCurta = new();

        [Serializable]
        private sealed class WorldSnapshot
        {
            public string type = "state";
            public int protocol = Protocol;
            public bool encontroDisponivel = true;
            public bool rachaDisponivel = true;
            public bool ac21, agr21;
            public bool chatIdentificado = true;
            public bool habilitaConvitesEsquadrao = true;
            public long quadroDaSessao;
            public bool hasWorldHour = true;
            public float worldHour;
            public int temporalDaOrla;
            public CostaInvestigacao.Noticia[] noticias;
            public CostaBanda.Vista banda;
            public CostaArquipelago.Barco barco;
            public CostaSede.Configuracao clube;
            public CostaLigaDaOrla.Tabela liga;
            public int hostId;
            public int humans, policeCount;
            public RosterEntry[] roster;
            public string vagas;
            public bool[] sites;
            public CostaInteriors.State[] interiors;
            public bool[] alarms;
            public int[] crewSlots;
            public bool[] lojas, alarmesLojas;
            public int[] equipesLojas;
            public Dispatch dispatch;
            public CityOpportunity opportunity;
            public CargoEventView cargoEvent;
            public ProjetoVista projeto;
            public bool atividadesDisponiveis;
            public int[] scenery;
            public CostaTraffic.Car[] traffic;
            public int[] territoryOwners;
            public int territoryContested;
            public CostaTraffic.CityEvent cityEvent;
            public CostaCitizenFrame citizens;
            public CostaPoliceFrame police;
            public CostaMundoVivoNet mundoVivo;
            public ChaosView chaos;
        }

        [Serializable]
        private sealed class PlayerSnapshot
        {
            public int id;
            public int cv;
            public ConviteEsquadrao conviteEsquadrao;
            public VistaEncontro encontro;
            public int pong;
            public int staminaRefill;
            public Avatar[] players;
            public Vehicle[] vehicles;
            public int[] vehicleIds;
            public CostaEventoCidadeFrame eventoCidade;
            public int sinalEvento;
            public int credits;
            public int bankPersonal, bankBusiness, transaction;
            public int dirtyCash;
            public int trunkMask, motelsMask;
            public CostaEmpireSave empireState;
            public CostaCrewSave crewState;
            public CostaOrlaGramSave orlaGramState;
            public int ownedVehicles, territoryVault;
            public int fashionOwned, fashionHomes;
            public int evidence;
            public CrewOrder crew;
            public int weapons;
            public int[] bag;
            public int equipSequence;
            public int harmSequence;
            public int harmAmount;
            public int harmLifeLost;
            public FonteDanoSala harmKind;
            public Vector3 harmSource;
            public int pressureSequence;
            public Vector3 pressureSource;
            public int hitMarkerSequence;
            public bool hitMarkerKill;
            public ResultadoDisparo hitMarkerOutcome;
            public int blockMarkerSequence;
            public CostaFootballMatch.View football;
            public int footballSide, footballInviteFrom, footballInvited;
            public ParkourRaceView parkourRace;
            public CostaSideJobs.View sideJob;
            public VistaFugaCoop fugaPrisao;
            public bool suportaFugaPrisao, suportaFugaSolo;
            public VistaFugaSolo fugaSolo;
            public bool temGolpe;
            public GolpeVista golpe;
            public SaqueAutorizado[] cashTokens;
            public CostaCampaignExecution.State campaignAuthority;
            public int grupoHistoria, cenaHistoria, votoHistoria, atorHistoria;
            public EntregaOrlaVista entregaOrla;
            public CostaDupla.Vista vistaDupla;
            public CostaMareAltaVista mareAlta;
            public bool mareAltaPodeEntrar;
            public bool caixaFesta;
            public int naufragio;
            public float arMergulho;
            public int estiloCasa, estiloGaragem;
            public CostaJogosDeBairro.Vista mesaBairro;
            public int[] loaded = new int[HarborArsenal.WeaponNames.Length];
            public CostaComercio.Conta comercio;
            public CostaInvestigacao.Caderno investigacao;
            public CostaProvas.Vista provaCriada;
            public CostaTemporada.Vista temporada;
            public CostaRacha.Vista racha;
            public CostaCargas21.Vista c21;
            public CostaGuinchoReal.Vista gr21;
            public CostaServicos21.Vista servico21;
            public bool[] reloading = new bool[HarborArsenal.WeaponNames.Length];
        }

        private sealed class Peer
        {
            internal float InicioContrarrelogio;
            internal CostaRacha.Tentativa Racha;
            internal CostaServicos21.Trabalho Servico21;
            internal float ProximoServico21;
            internal float ProximoRacha;
            internal CostaCargas21.Contrato Carga21;
            internal float ProximoComandoCarga21, ProximoDepositoCarga21, ProximoComandoReboque21;
            internal Vector3 LargadaContrarrelogio;
            internal CostaWire Wire;
            internal Peer ConviteEquipeDe;
            internal int EquipeConvidada;
            internal uint RevisaoDosConvites, RevisaoDoAutorDoConvite;
            internal bool UltimoMembroPublicoAoCair;
            internal float ConviteEquipeAte, ProximoConviteEquipe;
            internal readonly RosterEntry Roster=new();
            internal Avatar Pose;
            internal bool Ready;
            internal int UltimoComandoHistoria;
            internal float ProximoAvisoHistoria;
            internal string ResumeKey;
            internal float PedidoEventoAte;
            internal (int CarroMaisUm, int Banco, int Geracao, float Ate, Vector3 Saida) BancoAoCair;
            internal bool CaixaFesta, AtividadesDaSala, RondasUrbanas, TemLojasExtras, MareAlta;
            internal float ProximaMareAlta;
            internal float PrazoCaixa;
            internal bool ConviteDaLiga;
            internal MesaBairro MesaDoBairro;
            internal float NadoAte, ArAte;
            internal Vector3 ComandoMergulho;
            internal byte[] Challenge;
            internal CostaLedger.Account Account;
            internal CostaLedger.Entry[] SentHistory;
            internal CostaCampaign.Progress SentCampaign;
            internal int StaminaRefill;
            internal int Credits => Account?.cash ?? 4500;
            internal int Evidence;
            internal float DispatchSince = -1;
            internal int Weapons;
            internal float LastPacket;
            internal float LastPose;
            internal int CommandCount;
            internal float CommandWindowStart;
            internal float EsquivaAte;
            internal TravessiaAPe Travessia = new() { AirborneSince = -1f };
            internal float AirborneSince => Travessia.AirborneSince;
            internal float LandedAt = -1;
            internal float LandingSeverity;
            internal float GestureStarted;
            internal float GestureEnds;
            internal float Stamina = HarborRun.FullStamina;
            internal float RecoverAfter;
            internal float RollUntil;
            internal float NextRoll;
            internal CostaPulsoDisparo PulsoDisparo;
            internal bool ReportedRoll;
            internal Vector3 SprintVelocity, SlideDirection;
            internal float SlideStarted;
            internal bool SprintExhausted;
            internal float TravelSlack = 1.6f;
            internal float PitRestante, PitGiro;
            internal int ViolationStreak;
            internal float NextVehicleImpact;
            internal float NextSquadPing;
            internal float HeldUntil, fimDaEjecao;
            internal float ProximaAcaoFugaPrisao;
            internal VistaFugaCoop VistaDaPrisao;
            internal FugaSoloEmCurso FugaSolo;
            internal VistaFugaSolo VistaSolo;
            internal Vector3 impulsoDaEjecao;
            internal float DoorUntil;
            internal CostaRastroPolicial Rastro;
            internal float ProximaLeituraPolicial;
            internal int PursuitPeak;
            internal float SiegeStarted = -1f;
            internal float NextCrime;
 internal float NextCashPickup;
            internal float NextCitizenCommand;
            internal float NextInteriorUse;
            internal CostaSideJobs SideJob;
            internal float NextChat;
            internal float NextPayroll;
            internal float NextTreatment;
            internal FootballGame Football;
            internal Peer FootballOffer;
            internal int FootballSide;
            internal float FootballOfferUntil, NextFootballInvite, FootballInputAt;
            internal Vector2 FootballMove;
            internal bool FootballSprint;
            internal CostaFootballMatch.Action FootballActions;
            internal CostaChaosRule ChaosVote;
            internal bool ChaosEntered;
            internal bool ChaosCompeting;
            internal int ChaosCar = -1, ChaosPedals;
            internal int ChaosGridSlot;
            internal float ChaosDriveAt;
            internal Vector2 ChaosDrive;
            internal Vector3 ChaosPush;
            internal readonly ChaosScore ChaosScore = new();
            internal int ArrestTarget;
            internal float ArrestStarted;
            internal float ArrestAfter;
            internal float NextShot;
            internal float NextPressure;
            internal float LastHarm;
            internal float RespawnProtection;
            internal readonly int[] UsedRounds = new int[HarborArsenal.WeaponNames.Length];
            internal readonly float[] ReloadEnds = new float[HarborArsenal.WeaponNames.Length];
            internal readonly float[] ReloadDurations = new float[HarborArsenal.WeaponNames.Length];
            internal readonly CostaBag Bag = new();
            internal readonly PlayerSnapshot Snapshot = new();
            internal (ReservaDeVetor<Avatar> jogadores, ReservaDeVetor<Vehicle> carros, ReservaDeVetor<int> ids) ReservaFatia;
        }

        private readonly List<Peer> peers = new();
        private readonly List<Avatar> active = new(MaxPlayers);
        private readonly WorldSnapshot world = new() { sites = new bool[CostaRobberies.LegacySites], alarms = new bool[CostaRobberies.LegacySites], crewSlots = new int[CostaRobberies.LegacySites],
            lojas = new bool[CostaRobberies.Sites.Length - CostaRobberies.LegacySites],
            alarmesLojas = new bool[CostaRobberies.Sites.Length - CostaRobberies.LegacySites],
            equipesLojas = new int[CostaRobberies.Sites.Length - CostaRobberies.LegacySites] };
        private const float ResumeLifetime = 300f;
        private const int ResumeLimit = MaxPlayers * 4;
        private int ReservarVisual(Peer chegando, int preferido)
        {
            int ocupados = 0, reservas = 0;
            foreach (Peer peer in peers)
                if (peer != chegando && peer.Ready && peer.Pose != null && peer.Pose.visualSlot is >= 1 and <= MaxPlayers)
                    ocupados |= 1 << (peer.Pose.visualSlot - 1);
            foreach (var salvo in disconnected.Values)
                if (salvo.State?.Pose is { } pose && pose.visualSlot is >= 1 and <= MaxPlayers)
                    reservas |= 1 << (pose.visualSlot - 1);
            return CostaVagasVisuais.Proxima(ocupados, reservas, preferido);
        }

        private readonly Dictionary<string, (Peer State, float Expires)> disconnected = new();
        private readonly List<string> expiredResumes = new();
        private const float JanelaLimitesSessao = 60f;
        private const int MaxFalhasSenhaSala = 10;
        private const int MaxNovasContasSala = 30;
        private readonly List<double> falhasSenhaSala = new();
        private readonly List<double> criacoesContaSala = new();
        private readonly HashSet<string> contasVistasNaSessao = new();
        private RSA clientIdentity;
        private bool identitySent, encontroDoConvite;
        private readonly CostaVehicle[] sceneVehicles;
        private readonly CostaWorldDamage scenery;
        private readonly CostaTraffic traffic;
        private readonly CostaInteriors interiors;
        internal Vector3 InteriorListener { get; set; }
        internal CostaEffects InteriorEffects { get; set; }
        private readonly Queue<ImpactEvent> surfaceEvents = new();
        private readonly ImpactEvent impactFrame = new();
        private int lastHarm;
        private int lastPressure;
        private const float RobberyDuration = 8f;
        private const float PreparationTime = 5f;
        private readonly Peer[] robbers = new Peer[CostaRobberies.Sites.Length];
        private readonly float[] robberyEnds = new float[CostaRobberies.Sites.Length];
        private readonly float[] restock = new float[CostaRobberies.Sites.Length];
        private readonly int[] initialHomes;
        private TcpListener listener;
        private Vehicle[] hostCars;
        private float[] doorBusyUntil;
        private CostaWire connection;
        private Task<CostaWire> connecting;
        private CancellationTokenSource connectionCancellation;
        private CostaInternetRoom internetRoom;
        private CostaNorayRoom norayRoom;
        private ISession mpsSession;
        private IHostSession mpsAnuncioDoHost;
        private Task pulsoDoHostMps;
        private float proximoPulsoDoHostMps;
        private Task<IHostSession> creatingMpsSession;
        private CancellationTokenSource mpsCancellation;
        private bool mpsHostAttempted;
        private float connectDeadline;
        private int identity;
        private int nextIdentity;
        private float nextPose;
        private float nextSnapshot;
        private float nextWatchdog;
        private float lastClock;
        private double worldStart;
        private double worldHourReceivedAt;
        private float receivedWorldHour;
        private bool hasWorldHour;
        private float temporalDaOrlaHost;
        internal float TemporalDaOrla { get; private set; }
        // Limita a fila de efeitos de apresentação em pausa/carregamento,
        // sem perder avisos que disparam progressão ou a tela de derrota.
        private const int MaxAvisosLevesPendentes = 32;
        private readonly Queue<int> noticeEvents = new(MaxAvisosLevesPendentes);
        private int avisosLevesPendentes;

        private static bool AvisoComEfeitoDeJogo(int codigo) =>
            codigo is 5 or 11 or 39 or VehiclePurchasedNotice or EscapedHeatNotice or SurvivedSiegeNotice or SideJobPaidNotice;

        private void GuardarAvisoVisual(int codigo)
        {
            if (codigo <= 0) return;
            if (!AvisoComEfeitoDeJogo(codigo))
            {
                if (avisosLevesPendentes >= MaxAvisosLevesPendentes) return;
                avisosLevesPendentes++;
            }
            noticeEvents.Enqueue(codigo);
        }

        private bool requestedHost;
        private float noticeUntil;
        internal readonly struct ChatMessage
        {
            internal readonly string Sender;
            internal readonly string Text;
            internal readonly float Time;
            internal readonly bool System;
            internal readonly int IdDaSala;

            internal ChatMessage(string sender, string text, float time, bool system = false, int idDaSala = 0)
            {
                Sender = sender;
                Text = text;
                Time = time;
                System = system;
                IdDaSala = idDaSala;
            }
        }

        private readonly List<ChatMessage> chatLog = new();
        private readonly HashSet<int> chatSilenciado = new();
        internal bool PodeSilenciarChat { get; private set; }
        internal bool ChatSilenciado(int id) => chatSilenciado.Contains(id);
        internal void AlternarSilencioChat(int id)
        {
            if (!Online || !PodeSilenciarChat || id <= 0 || id == Local.id)
                return;
            if (chatSilenciado.Remove(id))
                return;
            if (chatSilenciado.Count >= MaxPlayers * 4)
                return;
            chatSilenciado.Add(id);
            chatLog.RemoveAll(mensagem => mensagem.IdDaSala == id);
        }

        internal IReadOnlyList<ChatMessage> ChatMessages => chatLog;

        private string playerName = "";
        private string status = "";
        private string hostedRoomName = "";
        private bool hostedPublicRoom = true;
        private string hostedPassword = "";
        private string clientPassword = "";
        private int hostedTcpPort;
        private float nextRoomBroadcast;
        private int lastListedPlayers = -1;
        private int sessionHostId;
        private string joinedRelayAddress = "";
        private string joinedRoomCode = "";
        private const int MaxJoinRetries = 3;
        private int joinRetryAttempt;
        private float joinRetryAt = -1f;
        private (string Name, string Address, int Port, string Relay, string Room, bool Listed, string Password,
            (string Relay, string Code)? Rota) joinRetryTarget;
        internal Action<string, string> SalaFechadaNaRede;
        private bool explicitLeave;
        private float migrationAt = -1f;
        private bool migrationWillHost;
        private CostaPosseDaSala possePendente;
        private float migrationRetryUntil;
        internal bool Migrating => migrationAt >= 0f || migrationRetryUntil > 0f;
        private (string Name, string Address, int Port, string Relay, string Password, string Room, bool Listed,
            (string Relay, string Code)? Rota)? destinoRetomada, ultimaSala;
        private string ultimaInstancia;
        private int ultimoPerfil;
        private bool voltarSemReserva;
        internal bool PodeVoltarMesmaSala => ultimaSala.HasValue && !Online && !Hosting && !Connecting && !EmRetomada;
        internal bool EmRetomada => Migrating || retomandoConexao;
        internal string VoiceSession { get; private set; } = "";
        internal int GeracaoDaSala { get; private set; }
        internal Action<ChaosView> ResultadoDaCorrida;
        // O endereço e a porta podem ser reutilizados por outro host. Esta marca
        // pública identifica a partida, não substitui a autenticação do jogador.
        private string idInstancia;
        private int perfilRetomada;
        private const int MaxRetomadas = 4;
        private static float JanelaDeRetomada(bool internet) => internet ? 24f : 18f;
        internal static float ProximaTentativa(float agora, float limite, int tentativa) =>
            Math.Min(agora + (tentativa == 2 ? 2f : tentativa == 3 ? 4f : 6f), Math.Max(agora, limite - 3f));
        private bool suspendeuConectado, retomandoConexao;
        internal bool AnuncioSuspenso { get; private set; }
        private float janelaRetomada, proximaRetomada;
        private int tentativasRetomada;
        internal bool ReconectandoPorSuspensao => retomandoConexao;
        internal bool ConfirmouRetomada { get; private set; }

        private static bool InstanciaValida(string instancia) =>
            Guid.TryParseExact(instancia, "N", out var id) && id != Guid.Empty;

        private static bool InstanciaDaRetomadaValida(string instancia, int perfil) =>
            perfil > 0 && InstanciaValida(instancia);

        internal static bool PermiteRetomadaAutomatica(string rota) =>
            rota == null || rota == CostaNorayRoom.Service || rota == CostaMpsRooms.Service;

        internal void SuspenderConexao(bool suspenso)
        {
            if (Hosting)
            {
                if (AnuncioSuspenso == suspenso) return;
                AnuncioSuspenso = suspenso;
                lastListedPlayers = -1;
                nextRoomBroadcast = 0f;
                if (hostedPublicRoom && internetRoom != null && internetRoom.Code.Length > 0)
                {
                    internetRoom.UpdateListing(hostedRoomName, playerName, !suspenso,
                        Math.Max(1, CountPlayers()), MaxPlayers, hostedPassword.Length > 0, Protocol, ModoAnunciado);
                    if (suspenso) lastListedPlayers = -2;
                }
                if (suspenso) CostaFriends.SetFriendsRoom(null, null, 0, 0);
                if (hostedPublicRoom && mpsAnuncioDoHost != null)
                    pulsoDoHostMps = CostaMpsRooms.PulsoApos(pulsoDoHostMps, mpsAnuncioDoHost, !suspenso);
                proximoPulsoDoHostMps = Time.realtimeSinceStartup + CostaMpsRooms.HostPulseIntervalSeconds;
                return;
            }
            if (suspenso)
            {
                if (suspendeuConectado || retomandoConexao) return;
                suspendeuConectado = !explicitLeave && !Hosting && destinoRetomada.HasValue &&
                    InstanciaDaRetomadaValida(idInstancia, Local?.id ?? 0);
                if (suspendeuConectado)
                    InicioDaAusencia = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
            else if (suspendeuConectado)
            {
                suspendeuConectado = false;
                if (janelaRetomada <= 0f && !explicitLeave && !Hosting)
                    janelaRetomada = Time.realtimeSinceStartup + JanelaDeRetomada(destinoRetomada?.Relay != null);
            }
        }

        private void PrepararRetomadaDeConexao(float now)
        {
            // LAN, Noray e sala MPS procuram a mesma instância. O relay
            // legado mantém o fluxo próprio de eleição do novo anfitrião.
            if (janelaRetomada > 0f || explicitLeave || Hosting ||
                !InstanciaDaRetomadaValida(idInstancia, Local?.id ?? 0) ||
                destinoRetomada is not { } destino || !PermiteRetomadaAutomatica(destino.Relay))
                return;
            janelaRetomada = now + JanelaDeRetomada(destino.Relay != null);
            InicioDaAusencia = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        }

        internal bool VoltarMesmaSala()
        {
            if (!PodeVoltarMesmaSala || ultimaSala is not { } sala) return false;
            StartInternal(sala.Name, sala.Address, sala.Port, false, sala.Relay,
                sala.Room, sala.Listed, sala.Password, null, rotaMps: sala.Rota);
            if (!Connecting) return false;
            destinoRetomada = sala;
            idInstancia = ultimaInstancia;
            perfilRetomada = ultimoPerfil;
            voltarSemReserva = ultimoPerfil == 0;
            retomandoConexao = true;
            tentativasRetomada = 1;
            janelaRetomada = Time.realtimeSinceStartup + JanelaDeRetomada(sala.Relay != null);
            status = L("Returning to the same room…", "Voltando pra mesma sala…");
            return true;
        }

        private void EsquecerSalaAnterior()
        {
            ultimaSala = null;
            ultimaInstancia = null;
            ultimoPerfil = 0;
        }

        private bool TentarReconectarDaSuspensao(float now)
        {
            if (janelaRetomada <= now || tentativasRetomada >= MaxRetomadas || explicitLeave || Hosting || voltarSemReserva ||
                destinoRetomada is not { } destino)
                return false;
            float limite = janelaRetomada;
            int tentativa = tentativasRetomada + 1;
            long ausencia = InicioDaAusencia;
            string instancia = idInstancia;
            int perfil = Local?.id ?? perfilRetomada;
            if (!InstanciaDaRetomadaValida(instancia, perfil)) return false;
            // Dispose limpa dados da sessão. Carregar a preferência de chat só
            // durante a retomada da mesma instância, não em uma nova partida.
            int[] silenciados = null;
            if (!string.IsNullOrEmpty(instancia) && chatSilenciado.Count > 0)
            {
                silenciados = new int[chatSilenciado.Count];
                chatSilenciado.CopyTo(silenciados);
            }
            bool esperar = retomandoConexao && proximaRetomada <= 0f;
            if (esperar)
                Dispose();
            else
            {
                StartInternal(destino.Name, destino.Address, destino.Port, false, destino.Relay,
                    destino.Room, destino.Listed, destino.Password, null, rotaMps: destino.Rota);
                if (!Connecting) return false;
            }
            idInstancia = instancia;
            perfilRetomada = perfil;
            if (silenciados != null) chatSilenciado.UnionWith(silenciados);
            destinoRetomada = destino;
            retomandoConexao = true;
            InicioDaAusencia = ausencia;
            janelaRetomada = limite;
            if (esperar)
            {
                tentativasRetomada = tentativa - 1;
                proximaRetomada = ProximaTentativa(now, limite, tentativa);
                status = L($"Waiting to retry ({tentativa}/{MaxRetomadas})…",
                    $"Aguardando nova tentativa ({tentativa}/{MaxRetomadas})…");
                return true;
            }
            tentativasRetomada = tentativa;
            connectDeadline = Mathf.Min(limite, now + (destino.Relay == null ? 5f : 8f));
            status = L($"Reconnecting to your room ({tentativa}/{MaxRetomadas})…",
                $"Reconectando à sua sala ({tentativa}/{MaxRetomadas})…");
            return true;
        }

        internal Avatar[] Players { get; private set; } = Array.Empty<Avatar>();
        internal Vehicle[] Cars { get; private set; }
        internal Avatar Local { get; private set; }
        internal CostaSideJobs.View SideJob { get; private set; }
        private bool[] sitesDaSala, alarmesDaSala;
        private int[] equipesDaSala;
        internal bool[] Sites { get; private set; }

        private static T[] JuntarLojas<T>(T[] anteriores, T[] lojas, ref T[] buffer)
        {
            if (lojas is not { Length: > 0 }) return anteriores;
            int n = anteriores.Length + lojas.Length;
            if (buffer?.Length != n) buffer = new T[n];
            Array.Copy(anteriores, buffer, anteriores.Length);
            Array.Copy(lojas, 0, buffer, anteriores.Length, lojas.Length);
            return buffer;
        }
        internal CostaBag Bag { get; } = new();
        internal int Cash { get; private set; }
        internal int FashionOwned { get; private set; }
        internal int FashionHomes { get; private set; }
        internal int WeaponMask { get; private set; }
        internal int EquipAcknowledged { get; private set; }
        internal int[] Loaded { get; private set; }
        internal bool[] Reloading { get; private set; }
        internal bool Online => Local != null && connection != null && !connection.Closed;
        internal bool Connecting => connecting != null || joinRetryAt >= 0f || (connection != null && !connection.Closed && Local == null);
        internal bool[] Alarms { get; private set; }
        internal bool Hosting => listener != null;
        internal string RelayAddress { get; private set; } = "";
        internal string RoomCode => mpsSession?.Code ?? norayRoom?.Code ?? internetRoom?.Code ?? "";
        internal string RoomName => hostedRoomName;
        internal string RoomInvite => mpsSession != null ? CostaMpsRooms.InvitePrefix + mpsSession.Code
            : norayRoom?.Code ?? (RoomCode.Length > 0 ? RelayAddress + "/join/" + RoomCode : "");
        internal float WorldHour
        {
            get
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (Hosting)
                {
                    // Uma só iluminação para a sala. O primeiro prazo tem prioridade.
                    CostaHeistRun carga = null;
                    foreach (var plano in golpes.Values)
                        if (plano.CargaNoturna && (carga == null || plano.prazo < carga.prazo))
                            carga = plano;
                    if (carga != null) return carga.HoraDaCarga(AgoraDoGolpe);
                }
                return !Hosting && hasWorldHour
                    ? HarborDaylight.Advance(receivedWorldHour, now - worldHourReceivedAt)
                    : HarborDaylight.Advance(HarborDaylight.StartHour, now - worldStart);
            }
        }
        internal Func<int[]> TerritoryOwnersSource;
        internal Func<int> TerritoryContestedSource;
        internal int[] TerritoryOwners { get; private set; }
        internal int TerritoryContested { get; private set; } = -1;
        private CostaTraffic.Car[] trafficTarget;
        private CostaTraffic.CityEvent cityEventTarget;
        internal string Status => status;
        internal bool PasswordRejected { get; private set; }
        internal bool SalaDeEntradaFechada { get; private set; }
        internal string Notice { get; private set; } = "";
        internal bool ReadImpact(out ImpactEvent impact) => surfaceEvents.TryDequeue(out impact);
        internal (int Amount,Vector3 Source,FonteDanoSala Fonte,int VidaPerdida) Harm {get;private set;}
        internal Vector3? Pressure { get; private set; }
        internal int LastHitMarker { get; private set; }
        internal bool HitMarkerKill { get; private set; }
        internal bool HitMarkerPending { get; set; }
        internal ResultadoDisparo HitMarkerOutcome { get; private set; }
        private int lastBlockMarker;
        internal bool BlockMarkerPending { get; set; }

        internal int NoticeEvent
        {
            get
            {
                if (!noticeEvents.TryDequeue(out int code)) return 0;
                if (!AvisoComEfeitoDeJogo(code)) avisosLevesPendentes--;
                return code;
            }
        }
        internal string CurrentNotice => Time.realtimeSinceStartup < noticeUntil ? Notice : "";
        internal int PoliceCount => networkPolice;
        internal int HumanCount => networkHumans;
        internal int PoliceLimit => AllowedPolice(HumanCount);
        internal static int AllowedPolice(int players) => players < 1 ? 0 : Mathf.Max(1, Mathf.CeilToInt(players * 0.5f));

        private bool EmCirculacao(int indice) =>
            traffic?.Cars != null && (uint)(indice - CostaVehicle.NetworkGarageSize) < (uint)traffic.Cars.Length &&
            !sceneVehicles[indice].RetiradoDoFluxo;

        private readonly string assinaturaDaFrota;

        private static string AssinarFrota(CostaVehicle[] veiculos, bool comTransito)
        {
            // A assinatura descreve a ordem efetiva dos slots, sem depender
            // de idioma, fase da sessão ou da posição atual dos veículos.
            using var dados = new MemoryStream();
            using (var escritor = new BinaryWriter(dados, Encoding.UTF8, leaveOpen: true))
            {
                escritor.Write(CostaVehicle.NetworkGarageSize);
                escritor.Write(comTransito);
                escritor.Write(veiculos.Length);
                for (int i = 0; i < veiculos.Length; ++i)
                {
                    var carro = veiculos[i];
                    escritor.Write(carro == null ? -1 : (int)carro.VisualStyle);
                    escritor.Write(carro?.IsBike ?? false);
                    if (i < CostaVehicle.NetworkGarageSize && CostaDealership.FindListing(i, out var item))
                    {
                        escritor.Write(item.En);
                        escritor.Write(item.Price);
                    }
                    else
                    {
                        escritor.Write("");
                        escritor.Write(0);
                    }
                }
            }
            using var sha = SHA256.Create();
            dados.Position = 0;
            return Convert.ToBase64String(sha.ComputeHash(dados));
        }

        // A impressão é do catálogo público de modelos, não do perfil,
        // da chave RSA ou de qualquer dado do jogador. Nunca ecoar texto cru.
        internal static string RotuloDaFrota(string assinatura)
        {
            if (assinatura?.Length != 44) return "?";
            try
            {
                byte[] bytes = Convert.FromBase64String(assinatura);
                if (bytes.Length != 32 || Convert.ToBase64String(bytes) != assinatura) return "?";
                return BitConverter.ToString(bytes, 0, 4).Replace("-", "");
            }
            catch (FormatException) { return "?"; }
        }

        private bool FrotaCompativel(Frame frame) =>
            string.Equals(frame.frota, assinaturaDaFrota, StringComparison.Ordinal);

        // O envelope já possui index: reservar 1/2 para o motivo da
        // recusa de hello mantém o mesmo protocolo, inclusive clientes antigos.
        private int IncompatibilidadeDeEntrada(Frame frame)
        {
            if (frame==null) return 0;
            if (frame.type=="challenge")
                return frame.protocol!=Protocol ? 2 : FrotaCompativel(frame) ? 0 : 1;
            if (frame.type=="incompatible")
                return frame.protocol!=Protocol ? 2 : frame.index is 1 or 2 ? frame.index : 3;
            if (frame.type=="full" && frame.protocol!=Protocol) return 2;
            return 0;
        }

        internal CostaSession(CostaVehicle[] vehicles, CostaWorldDamage scenery = null, CostaTraffic traffic = null, CostaInteriors interiors = null)
        {
            this.traffic = traffic;
            this.interiors = interiors;
            this.scenery = scenery;
            sceneVehicles = vehicles ?? Array.Empty<CostaVehicle>();
            assinaturaDaFrota = AssinarFrota(sceneVehicles, traffic != null);
            initialHomes = new int[sceneVehicles.Length];
            for (int i = 0; i < sceneVehicles.Length; i++)
                initialHomes[i] = sceneVehicles[i] != null ? Mathf.RoundToInt(sceneVehicles[i].Root.eulerAngles.y) : 0;
        }

        internal void Start(string name, string address, int port, bool host, string relayAddress = null,
            string roomName = "", bool publicRoom = true, string password = "", CostaChaosMode chaosMode = CostaChaosMode.Normal,
            (string Relay, string Code)? rotaMps = null, bool encontro = false)
        {
            EsquecerSalaAnterior();
            StartInternal(name, address, port, host, relayAddress, roomName, publicRoom, password,
                claimCode: null, chaosMode: chaosMode, rotaMps: rotaMps);
            encontroDoConvite = !host && encontro && relayAddress == CostaMpsRooms.Service;
            if (!host && Connecting)
                destinoRetomada = (name, address, port, relayAddress, password, roomName, publicRoom, rotaMps);
        }

        internal bool ConsumirEntradaDoConvite()
        {
            bool entrar = encontroDoConvite && Online && !UsesChaosRounds && !ConfirmouRetomada;
            encontroDoConvite = false;
            return entrar;
        }

        internal void Leave()
        {
            PrepararSaidaDaSala();
            explicitLeave = true;
            if (!Online || Hosting) EsquecerSalaAnterior();
            migrationAt = -1f;
            Dispose();
            status = L("Left session.", "Você saiu da sessão.");
        }

        internal void SendChat(string raw)
        {
            if (!Online || string.IsNullOrWhiteSpace(raw))
                return;
            string clean = raw.Replace('\r', ' ').Replace('\n', ' ').Trim();
            if (clean.Length == 0)
                return;
            if (clean.Length > 110)
                clean = clean.Substring(0, 110);
            connection.Send(JsonUtility.ToJson(new TextoDaSala { chatText = clean }));
        }

        internal void PushExternalChat(string sender, string text, bool system = false)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;
            string cleanSender = string.IsNullOrWhiteSpace(sender) ? "Player" : sender.Trim();
            PushChat(cleanSender, text.Trim(), system);
        }

        private void PushChat(string sender, string text, bool system = false, int idDaSala = 0)
        {
            chatLog.Add(new ChatMessage(sender, text, Time.unscaledTime, system, idDaSala));
            if (chatLog.Count > 12)
                chatLog.RemoveAt(0);
        }

        private void StartInternal(string name, string address, int port, bool host, string relayAddress,
            string roomName, bool publicRoom, string password, string claimCode,
            CostaChaosMode chaosMode = CostaChaosMode.Normal, CostaChaosRule chaosRule = CostaChaosRule.None,
            CostaPosseDaSala posse = null, (string Relay, string Code)? rotaMps = null)
        {
            Dispose();
            explicitLeave = false;
            migrationAt = -1f;
            hostedRoomName = string.IsNullOrWhiteSpace(roomName) ? SafeName(name) + " · Santa Luz" : roomName.Trim();
            // Um convite não comprova que a sala pode ser anunciada publicamente.
            // A confirmação chega só na mensagem de conta enviada pelo anfitrião.
            hostedPublicRoom = host && publicRoom;
            AnuncioSuspenso = false;
            VoiceSession = host ? Guid.NewGuid().ToString("N") : "";
            idInstancia = host ? Guid.NewGuid().ToString("N") : null;
            GeracaoDaSala++;
            hostedPassword = (password ?? "").Trim();
            if (hostedPassword.Length > 16) hostedPassword = hostedPassword.Substring(0, 16);
            clientPassword = hostedPassword;
            hostedTcpPort = 0;
            lastListedPlayers = -1;
            nextRoomBroadcast = 0f;
            sessionHostId = 0;
            joinedRelayAddress = relayAddress ?? "";
            joinedRoomCode = !host && !string.IsNullOrEmpty(address) ? address.Trim().ToUpperInvariant() : claimCode ?? "";
            Uri relay = null;
            IPAddress ip = null;
            bool useNoray = relayAddress == CostaNorayRoom.Service;
            bool useMps = relayAddress == CostaMpsRooms.Service;
            bool mpsByCode = CostaMpsRooms.TryCode(address, out string mpsCode);
            if (!host && !string.IsNullOrWhiteSpace(address) && (relayAddress != null || port > 0))
                joinRetryTarget = (name, address, port, relayAddress, roomName, publicRoom, password, rotaMps);
            else
                joinRetryTarget = default;
            if (useMps)
                RelayAddress = CostaMpsRooms.Service;
            if (useNoray)
            {
                if (!host && !CostaNorayRoom.TryCode(address, out address))
                {
                    status = L("Paste a valid room invitation.", "Cole um convite de sala válido.");
                    return;
                }
            }
            else if (useMps)
            {
                if (host || string.IsNullOrWhiteSpace(address) && !mpsByCode)
                {
                    status = L("Enter a valid MPS room invite.", "Informe um convite de sala MPS válido.");
                    return;
                }
            }
            else if (relayAddress != null)
            {
                if (!CostaInternetRoom.TryEndpoint(relayAddress, out relay))
                {
                    status = L("Enter a valid HTTPS relay address.", "Informe um endereço HTTPS válido para o servidor.");
                    return;
                }

                address = address.Trim().ToUpperInvariant();
                if (!host && !CostaInternetRoom.ValidCode(address, 10, CostaInternetRoom.UpperHex))
                {
                    status = L("Enter the room code from the host.", "Informe o código da sala do anfitrião.");
                    return;
                }
            }
            else if (port < 1 || port > 65535 || (!host && (!IPAddress.TryParse(address, out ip)
                || ip.AddressFamily != AddressFamily.InterNetwork)))
            {
                status = L("Enter a valid IPv4 address and port.", "Informe um IPv4 e uma porta válidos.");
                return;
            }

            try
            {
                LoadIdentity();
            }
            catch (Exception error) when (error is CryptographicException or FormatException or ArgumentException or
                NotSupportedException or System.Xml.XmlException)
            {
                Dispose();
                status=error is NotSupportedException
                    ? L("Local identity provider unavailable [CL2-07]. Save kept.",
                        "Provedor de identidade indisponível [CL2-07]. Save preservado.")
                    : L("Local player identity is invalid [CL2-06]. Existing identity kept.",
                        "Identidade local inválida [CL2-06]. Identidade anterior preservada.");
                return;
            }

            playerName = SafeName(name);
            requestedHost = host;
            worldStart = Time.realtimeSinceStartupAsDouble;
            try
            {
                if (host)
                {
                    ConcluirBancoDaSalaEncerrada();
                    if (bancoEncerrando != null)
                    {
                        Dispose();
                        status = L("Online progress is still saving. Try again shortly.",
                            "O progresso online ainda está sendo salvo. Tente novamente em instantes.");
                        return;
                    }
                    ledger = new CostaLedger(System.IO.Path.Combine(Application.persistentDataPath,"CostaLanBank-v1.json"));
                    if (!ledger.Disponivel)
                    {
                        Dispose();
                        status = L("Online progress could not be read. Your save was kept. Try hosting again.",
                            "Não foi possível ler o progresso online. Save preservado. Tente criar a sala novamente.");
                        return;
                    }
                    StartChaos(chaosMode, chaosRule);
                    interiors?.UseLocalWorld(true);
                    RecuperarAssaltosDaAutoridade();
                    bool relayed = useNoray || relay != null;
                    listener = new TcpListener(relayed ? IPAddress.Loopback : IPAddress.Any, relayed ? 0 : port);
                    listener.Start(MaxPlayers);
                    port = ((IPEndPoint)listener.LocalEndpoint).Port;
                    hostedTcpPort = port;
                    if (traffic != null)
                    {
                        traffic.Reset();
                        traffic.ContatoDaFrota = ContatoDoFluxo;
                    }
                    if (policiaDaSessao != null) policiaDaSessao.ContatoDeViatura = ContatoDaPolicia;
                    hostCars = new Vehicle[sceneVehicles.Length];
                    doorBusyUntil = new float[hostCars.Length];
                    for (int i = 0; i < hostCars.Length; i++)
                    {
                        hostCars[i] = new Vehicle { pos = sceneVehicles[i].Home, yaw = initialHomes[i] };
                        if (EmCirculacao(i)) continue;
                        sceneVehicles[i].ApplyBuild(0);
                        sceneVehicles[i].SetAuthoritativePose(hostCars[i].pos, hostCars[i].yaw);
                    }
                    Physics.SyncTransforms();
                }

                connectionCancellation = new CancellationTokenSource();
                var token = connectionCancellation.Token;
                if (useNoray)
                {
                    norayRoom = new CostaNorayRoom();
                    connecting = norayRoom.Connect(host, address, port, token);
                }
                else if (useMps)
                    connecting = ConnectMpsRoom(mpsByCode ? mpsCode : address.Trim(), mpsByCode, token, rotaMps);
                else if (relay == null)
                    connecting = CostaWire.ConnectTcp(host ? IPAddress.Loopback : ip, port, token);
                else
                {
                    RelayAddress = relay.GetLeftPart(UriPartial.Authority);
                    if (host)
                        internetRoom = new CostaInternetRoom(relay);
                    bool locked = hostedPassword.Length > 0;
                    if (!host)
                        connecting = CostaInternetRoom.Join(relay, address, token);
                    else if (string.IsNullOrEmpty(claimCode))
                        connecting = internetRoom.Host(port, hostedRoomName, playerName, hostedPublicRoom, locked, token, Protocol, ModoAnunciado);
                    else
                        connecting = internetRoom.Claim(port, claimCode, posse, token);
                }
                float connectTimeout = host && relay != null && string.IsNullOrEmpty(claimCode)
                    ? CostaInternetRoom.HostConnectTimeout : useMps ? 60f : useNoray || relay != null ? 18f : 8f;
                connectDeadline = Time.realtimeSinceStartup + connectTimeout;
                status = L("Connecting…", "Conectando…");
                lastClock = Time.realtimeSinceStartup;
            }
            catch (SocketException)
            {
                Dispose();
                status = L("Could not open that connection.", "Não foi possível abrir essa conexão.");
            }
        }

        internal void Tick(Avatar localPose)
        {
            ConfirmouRetomada = false;
            Harm = default;
            Pressure = null;
            float now = Time.realtimeSinceStartup;
            float elapsed = Mathf.Max(0, now - lastClock);
            float delta = Mathf.Min(elapsed, .10f);
            lastClock = now;

            if (retomandoConexao && now >= janelaRetomada)
            {
                Dispose();
                status = L("Room reconnect timed out.", "Tempo de reconexão esgotado.");
                return;
            }
            if (retomandoConexao && proximaRetomada > 0f)
            {
                if (now >= proximaRetomada && !TentarReconectarDaSuspensao(now))
                {
                    Dispose();
                    status = L("Could not reconnect to the room.", "Não foi possível reconectar à sala.");
                }
                return;
            }

            if (migrationAt >= 0f)
            {
                if (now >= migrationAt)
                {
                    bool claim = migrationWillHost;
                    float retryUntil = claim ? now + 8f : migrationRetryUntil;
                    migrationAt = -1f;
                    if (claim)
                        StartInternal(playerName, "", 7777, true, joinedRelayAddress, hostedRoomName, hostedPublicRoom,
                            clientPassword, joinedRoomCode, migrationChaosMode, migrationChaosRule, possePendente);
                    else
                        StartInternal(playerName, joinedRoomCode, 0, false, joinedRelayAddress, hostedRoomName, hostedPublicRoom, clientPassword, null);

                    if (connecting != null)
                    {
                        migrationRetryUntil = retryUntil;
                        connectDeadline = Mathf.Min(retryUntil, now + 3f);
                        status = L("Reconnecting to room…", "Reconectando à sala…");
                    }
                    else
                        status = L("Room migration could not start.", "Não foi possível iniciar a migração da sala.");
                }
                return;
            }

            if ((internetRoom?.Ended == true || norayRoom?.Ended == true) && connecting == null)
            {
                PrepararRetomadaDeConexao(now);
                if (TentarReconectarDaSuspensao(now))
                    return;
                DisposeAfterConnectionLoss();
                status = L("The relay disconnected.", "O servidor intermediário desconectou.");
                return;
            }
            if (listener != null)
            {
                ledger.FinishBank();
                ledger.ProcessarServicos(Time.unscaledTime);
                TickHost(now, delta, elapsed);
            }
            TickClient(now, localPose);
            if (Online && !Hosting)
            {
                ModoCidadaos(CostaCitizenSimulationMode.Replica, epocaDosCidadaos);
                cidadaosDaSessao?.PresentReplicas(delta);
            }
            TickMpsRoom();
            if (Online && !Hosting)
                traffic?.Present(trafficTarget, cityEventTarget, WorldHour);
            if (Online && traffic != null) traffic.AnimarRetiradas(Hosting ? traffic.Cars : trafficTarget);
        }

        // 0 é reservado a clientes anteriores sem um modo anunciado.
        private int ModoAnunciado => 1 + (int)(hostChaos?.mode ?? CostaChaosMode.Normal);

        private void TickMpsRoom()
        {
            if (mpsAnuncioDoHost != null && Hosting && connection?.Closed == false &&
                (norayRoom?.Ended == false || internetRoom?.Ended == false) && hostedPublicRoom && !AnuncioSuspenso &&
                (pulsoDoHostMps == null || pulsoDoHostMps.IsCompleted) &&
                Time.realtimeSinceStartup >= proximoPulsoDoHostMps)
            {
                proximoPulsoDoHostMps = Time.realtimeSinceStartup + CostaMpsRooms.HostPulseIntervalSeconds;
                pulsoDoHostMps = CostaMpsRooms.AtualizarPulso(mpsAnuncioDoHost);
            }
            if (requestedHost && !AnuncioSuspenso && internetRoom != null && connection != null && !mpsHostAttempted)
            {
                mpsHostAttempted = true;
                mpsCancellation = new CancellationTokenSource();
                creatingMpsSession = CostaMpsRooms.Create(hostedRoomName, hostedPublicRoom,
                    hostedPassword.Length > 0, RelayAddress, internetRoom.Code, mpsCancellation.Token, ModoAnunciado);
            }

            if (creatingMpsSession == null || !creatingMpsSession.IsCompleted)
                return;
            if (creatingMpsSession.Status == TaskStatus.RanToCompletion)
            {
                mpsSession = mpsAnuncioDoHost = creatingMpsSession.Result;
                if (AnuncioSuspenso && hostedPublicRoom)
                    pulsoDoHostMps = CostaMpsRooms.PulsoApos(pulsoDoHostMps, mpsAnuncioDoHost, false);
                proximoPulsoDoHostMps = Time.realtimeSinceStartup + CostaMpsRooms.HostPulseIntervalSeconds;
            }
            else if (mpsCancellation == null || !mpsCancellation.IsCancellationRequested)
            {
                _ = creatingMpsSession.Exception;
                status = L("Room is playable, but MPS listing is unavailable.", "A sala está jogável, mas não foi possível publicá-la no MPS.");
            }
            creatingMpsSession = null;
            mpsCancellation?.Dispose();
            mpsCancellation = null;
        }

        private async Task<CostaWire> ConnectMpsRoom(string target, bool byCode, CancellationToken token,
            (string Relay, string Code)? rotaMps)
        {
            ISession joined = await CostaMpsRooms.Join(target, byCode, token);
            CostaWire wire = null;
            try
            {
                token.ThrowIfCancellationRequested();
                if (!CostaMpsRooms.TryGetLegacyTransport(joined, out string endpoint, out string code)
                    || !CostaInternetRoom.TryEndpoint(endpoint, out Uri relay))
                    throw new InvalidOperationException("This MPS session does not yet have a Costa Livre relay room.");

                if (rotaMps is { } rota && (code != rota.Code ||
                    !CostaInternetRoom.TryEndpoint(rota.Relay, out var anunciado) || !relay.Equals(anunciado)))
                    throw new InvalidOperationException("A sala mudou desde a seleção.");

                wire = await CostaInternetRoom.Join(relay, code, token);
                token.ThrowIfCancellationRequested();
                joinedRelayAddress = relay.GetLeftPart(UriPartial.Authority);
                joinedRoomCode = code;
                RelayAddress = joinedRelayAddress;
                mpsSession = joined;
                return wire;
            }
            catch
            {
                wire?.Dispose();
                await CostaMpsRooms.Leave(joined);
                throw;
            }
        }

        private enum MotivoSalaMps { Outro, Fechada, Lotada }

        private static MotivoSalaMps ErroDaSalaMps(Exception causa)
        {
            for (int nivel = 0; nivel < 4 && causa != null; nivel++, causa = causa.InnerException)
            {
                if (causa is Unity.Services.Multiplayer.SessionException
                    { Error: Unity.Services.Multiplayer.SessionError.SessionNotFound or Unity.Services.Multiplayer.SessionError.SessionDeleted })
                    return MotivoSalaMps.Fechada;
                if (causa is Unity.Services.Lobbies.LobbyServiceException lobby)
                {
                    if (lobby.Reason == Unity.Services.Lobbies.LobbyExceptionReason.LobbyFull)
                        return MotivoSalaMps.Lotada;
                    if (lobby.Reason is Unity.Services.Lobbies.LobbyExceptionReason.LobbyNotFound or
                        Unity.Services.Lobbies.LobbyExceptionReason.InvalidJoinCode)
                        return MotivoSalaMps.Fechada;
                }
            }
            return MotivoSalaMps.Outro;
        }

        private void TickClient(float now, Avatar localPose)
        {
            if (connecting == null && connection == null && joinRetryAt >= 0f && now >= joinRetryAt)
            {
                if (explicitLeave || joinRetryTarget.Address == null)
                {
                    joinRetryAt = -1f;
                    joinRetryAttempt = 0;
                    joinRetryTarget = default;
                    return;
                }
                int tentativa = joinRetryAttempt;
                var alvo = joinRetryTarget;
                joinRetryAt = -1f;
                StartInternal(alvo.Name, alvo.Address, alvo.Port, false, alvo.Relay,
                    alvo.Room, alvo.Listed, alvo.Password, null, rotaMps: alvo.Rota);
                joinRetryAttempt = tentativa;
                joinRetryTarget = alvo;
                return;
            }
            if (connecting != null)
            {
                if (connecting.Status == TaskStatus.RanToCompletion)
                {
                    connection = connecting.Result;
                    connecting = null;
                    connectionCancellation?.Dispose();
                    connectionCancellation = null;
                    if (connection == null)
                    {
                        if (TentarReconectarDaSuspensao(now))
                            return;
                        if (TentarRepetirEntrada(now, CostaInternetRoom.JoinFailureKind.Transient))
                            return;
                        Dispose();
                        status = L("Connection failed.", "A conexão falhou.");
                        return;
                    }
                    joinRetryAttempt = 0;
                    joinRetryAt = -1f;
                    joinRetryTarget = default;
                    migrationRetryUntil = 0f;
                    nextWatchdog = retomandoConexao ? Mathf.Min(janelaRetomada, now + 5f) : now + 10f;
                    if (requestedHost && internetRoom != null && !mpsHostAttempted)
                        TickMpsRoom();
                }
                else if (connecting.IsFaulted || connecting.IsCanceled || now >= connectDeadline)
                {
                    if (!explicitLeave && now + .65f < migrationRetryUntil)
                    {
                        float limite = migrationRetryUntil;
                        Dispose();
                        // If another member won the relay claim, reconnect as a guest.
                        migrationRetryUntil = limite;
                        migrationWillHost = false;
                        migrationAt = now + .65f;
                        status = L("Waiting for the new host…", "Aguardando o novo anfitrião…");
                        return;
                    }
                    Exception causa = connecting.Exception?.GetBaseException();
                    var recusada = ErroDaSalaMps(causa);
                    var tipoFalha = CostaInternetRoom.ClassifyJoinError(causa);
                    bool expirou = now >= connectDeadline;
                    bool semRede = (RelayAddress.Length > 0 || norayRoom != null) &&
                        Application.internetReachability == NetworkReachability.NotReachable;
                    if (recusada == MotivoSalaMps.Fechada || tipoFalha == CostaInternetRoom.JoinFailureKind.Closed)
                    {
                        string codigoFechado = joinedRoomCode;
                        string relayFechado = joinedRelayAddress;
                        EsquecerSalaAnterior();
                        joinRetryAttempt = 0;
                        joinRetryAt = -1f;
                        joinRetryTarget = default;
                        Dispose();
                        SalaDeEntradaFechada = true;
                        SalaFechadaNaRede?.Invoke(codigoFechado, relayFechado);
                        status = L("The room has closed or its code expired.", "A sala fechou ou o código expirou.");
                        return;
                    }
                    if (TentarReconectarDaSuspensao(now))
                        return;
                    if (!semRede && recusada != MotivoSalaMps.Lotada && tipoFalha != CostaInternetRoom.JoinFailureKind.Full &&
                        (expirou || tipoFalha is CostaInternetRoom.JoinFailureKind.Transient or CostaInternetRoom.JoinFailureKind.Migrating) &&
                        TentarRepetirEntrada(now, tipoFalha))
                        return;
                    bool internet = RelayAddress.Length > 0 || norayRoom != null;
                    bool creatingRoom = requestedHost;
                    bool indisponivel = causa is SocketException socket &&
                        (socket.SocketErrorCode == SocketError.NetworkUnreachable ||
                         socket.SocketErrorCode == SocketError.HostUnreachable ||
                         socket.SocketErrorCode == SocketError.NetworkDown);
                    string codigoFinal = joinedRoomCode;
                    string relayFinal = joinedRelayAddress;
                    bool esgotouRetries = !requestedHost && joinRetryAttempt >= MaxJoinRetries && internet;
                    joinRetryAttempt = 0;
                    joinRetryAt = -1f;
                    joinRetryTarget = default;
                    Dispose();
                    SalaDeEntradaFechada = esgotouRetries;
                    if (esgotouRetries)
                        SalaFechadaNaRede?.Invoke(codigoFinal, relayFinal);
                    status = recusada == MotivoSalaMps.Fechada
                        ? L("The room has closed or its code expired.", "A sala fechou ou o código expirou.")
                        : recusada == MotivoSalaMps.Lotada || tipoFalha == CostaInternetRoom.JoinFailureKind.Full
                            ? L("Room full [CL2-28]. Wait for a slot.","Sala cheia [CL2-28]. Aguarde uma vaga.")
                        : semRede || indisponivel
                        ? L("No network route. Check Wi-Fi or mobile data.", "Sem acesso à rede. Confira o Wi-Fi ou os dados móveis.")
                        : esgotouRetries
                        ? L("Could not reach the room after retries. It was removed from the list.",
                            "Não foi possível entrar após novas tentativas. A sala foi removida da lista.")
                        : expirou ? L("The room did not answer in time. Try again.", "A sala demorou para responder. Tente de novo.")
                        : !internet ? L("Could not reach the host. Check the address.", "Não deu pra achar o anfitrião. Confira o endereço.")
                        : creatingRoom ? L("Room server unavailable.", "Servidor de salas indisponível.")
                        : L("Could not join this invite. Ask the host for a new one.",
                            "Não foi possível entrar pelo convite. Peça um novo ao anfitrião.");
                    return;
                }
            }

            if (connection == null)
                return;

            Frame presentation = null;
            for (int messages = 0; messages < 24 && connection.Receive(out string text, out int bytesRecebidos); messages++)
            {
                TrackNetwork(bytesRecebidos,now);
                Frame frame = Parse(text);
                int incompatibilidade=Local==null ? IncompatibilidadeDeEntrada(frame) : 0;
                if (incompatibilidade!=0)
                {
                    Dispose();
                    status = incompatibilidade switch {
                        1 => L($"Vehicle catalog differs [CL2-01] · Yours {RotuloDaFrota(assinaturaDaFrota)} · Host {RotuloDaFrota(frame.frota)}",
                            $"Frota diferente [CL2-01] · Sua {RotuloDaFrota(assinaturaDaFrota)} · Host {RotuloDaFrota(frame.frota)}"),
                        2 => L($"Game version differs [CL2-02] · Yours {Protocol} · Host {frame.protocol}",
                            $"Versão diferente [CL2-02] · Seu jogo {Protocol} · Host {frame.protocol}"),
                        _ => L("Room rejected the handshake [CL2-03]. Create a fresh room.", "Sala recusou a entrada [CL2-03]. Crie uma sala nova.")
                    };
                    return;
                }
                if (Local==null && frame?.protocol==Protocol && frame.type is "auth_failed" or "identity_active")
                {
                    bool outroDispositivo=frame.type=="identity_active";
                    if (outroDispositivo && retomandoConexao && TentarReconectarDaSuspensao(now))
                        return;
                    Dispose();
                    status=outroDispositivo
                        ? L("This profile is already connected [CL2-05]. Close the previous session.",
                            "Este perfil já está conectado [CL2-05]. Feche a sessão anterior.")
                        : L("The host could not verify the profile [CL2-04]. Restart the game and try again.",
                            "O host não conseguiu verificar o perfil [CL2-04]. Reinicie o jogo e tente novamente.");
                    return;
                }
                if (retomandoConexao && frame?.type == "resume_expired" && frame.protocol == Protocol)
                {
                    if (ultimaInstancia == idInstancia) ultimoPerfil = 0;
                    Dispose();
                    status = L("Your seat expired. Return to the same room to start from its spawn.",
                        "Sua vaga expirou. Volte pra mesma sala para entrar pelo ponto inicial.");
                    return;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "full")
                {
                    if (retomandoConexao && TentarReconectarDaSuspensao(now))
                        return;
                    Dispose();
                    status = L("Room full [CL2-28]. Wait for a slot.","Sala cheia [CL2-28]. Aguarde uma vaga.");
                    return;
                }
                if (Local == null && frame != null && frame.protocol == Protocol && frame.type == "challenge")
                {
                    // Antes do hello (inclusive a senha), distinguir um novo
                    // anfitrião de uma indisponibilidade momentânea do original.
                    string instancia = frame.instanciaDaSala ?? "";
                    if (instancia.Length != 0 && (!Guid.TryParseExact(instancia, "N", out Guid valor) || valor == Guid.Empty) ||
                        retomandoConexao && !string.Equals(instancia, idInstancia ?? "", StringComparison.Ordinal))
                    {
                        EsquecerSalaAnterior();
                        Dispose();
                        status = L("Room changed. Select a room again.", "A sala mudou. Escolha uma sala novamente.");
                        return;
                    }
                    idInstancia = instancia;
                    if (!SendIdentity(frame.challenge))
                    {
                        Dispose();
                        status = L("Could not sign the local challenge [CL2-08]. Identity kept.",
                            "Não foi possível assinar o desafio [CL2-08]. Identidade preservada.");
                        return;
                    }
                    // A primeira réplica KCP pode depender de retransmissões. Depois
                    // de reconhecer a sala, respeite os 8 s já reservados à tentativa
                    // de internet, sem reiniciar o prazo global nem aumentar o de LAN.
                    if (retomandoConexao && norayRoom != null)
                        nextWatchdog = Mathf.Max(nextWatchdog, connectDeadline);
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "wrong_password")
                {
                    explicitLeave = true;
                    Dispose();
                    PasswordRejected = true;
                    status = L("Incorrect password [CL2-29]. Check with the host.","Senha incorreta [CL2-29]. Confira com o anfitrião.");
                    return;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "squad_ping")
                {
                    ReceberSinal(frame);
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "chat" && !string.IsNullOrEmpty(frame.chatText))
                {
                    if (!ChatSilenciado(frame.id))
                        PushChat(string.IsNullOrEmpty(frame.name) ? "?" : frame.name, frame.chatText, idDaSala: frame.id);
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "garage_workshop")
                {
                    ReceberResultadoDaOficina(frame);
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "notice")
                {
                    GuardarAvisoVisual(frame.notice);
                    bool golpe = frame.notice is GolpePago or GolpeEncerrado or GolpeEmEspera;
                    Notice = golpe ? ResumoGolpe(frame) : FormatNotice(frame.notice);
                    if (golpe)
                        PushChat("", Notice, system: true);
                    noticeUntil = now + 4.2f;
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "side_job_notice")
                {
                    if ((CostaSideJobs.Notice)frame.index == CostaSideJobs.Notice.Paid)
                        GuardarAvisoVisual(SideJobPaidNotice);
                    Notice = CostaSideJobs.FormatNotice((CostaSideJobs.Notice)frame.index, frame.amount, frame.notice);
                    noticeUntil = now + 4.2f;
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "account")
                {
                    if (!Hosting)
                    {
                        if (Guid.TryParseExact(frame.voiceSession, "N", out var voz) && voz != Guid.Empty)
                        {
                            VoiceSession = frame.voiceSession;
                            hostedPublicRoom = frame.roomPublic;
                            if (!string.IsNullOrWhiteSpace(frame.roomLabel) && frame.roomLabel.Length <= 80)
                                hostedRoomName = frame.roomLabel;
                            if (destinoRetomada is { } destino)
                            {
                                destino.Room = hostedRoomName;
                                destino.Listed = hostedPublicRoom;
                                destinoRetomada = destino;
                            }
                        }
                        else if (VoiceSession.Length == 0)
                        {
                            // Host antigo: não inventar canal a partir de nome ou IP.
                            string codigo = RoomCode;
                            if (codigo.Length == 0 && joinedRelayAddress.Length > 0 &&
                                CostaInternetRoom.ValidCode(joinedRoomCode, 10, CostaInternetRoom.UpperHex))
                                codigo = joinedRoomCode;
                            VoiceSession = codigo;
                        }
                    }
                    BankHistory = frame.bankHistory;
                    Narrative = Campaign?.PrepararProgresso(frame.campaign) ?? frame.campaign;
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && frame.type == "surface")
                {
                    ImpactEvent surface = JsonUtility.FromJson<ImpactEvent>(text);
                    if (surfaceEvents.Count < 24 && surface.material >= 0 && surface.material <= (int)CostaWorldDamage.Surface.Earth
                        && Finite(surface.point.x) && Finite(surface.point.y) && Finite(surface.point.z)
                        && Finite(surface.normal.x) && Finite(surface.normal.y) && Finite(surface.normal.z))
                        surfaceEvents.Enqueue(surface);
                    continue;
                }
                if (frame != null && frame.protocol == Protocol && ReceberComandoPitCliente(frame))
                    continue;
                FalhaDeEntrada falha = !identitySent ? FalhaDeEntrada.Identificacao : ValidarDadosDaSala(frame);
                if (falha == FalhaDeEntrada.Nenhuma && retomandoConexao && !voltarSemReserva && frame.id != perfilRetomada)
                    falha = FalhaDeEntrada.Retomada;
                if(falha!=FalhaDeEntrada.Nenhuma)
                {
                    // Capture somente contagens e índice público, antes de
                    // Dispose limpar a cena/recorte. Não exponha o pacote.
                    string detalhe=falha==FalhaDeEntrada.Trafego?DiagnosticoTrafego(frame):MensagemDeEntrada(falha);
                    Dispose();
                    status=detalhe;
                    return;
                }

                if (!quadrosRecebidos.Aceitar(frame.quadroDaSessao, now))
                    continue;
                identity = frame.id;
                if (frame.hostId > 0)
                    sessionHostId = frame.hostId;
                Players = frame.players;
                ReceiveVehicleSlice(frame);
                latencia.Receber(frame.pong, now);
                Sites = JuntarLojas(frame.sites, frame.lojas, ref sitesDaSala);
                Alarms = JuntarLojas(frame.alarms, frame.alarmesLojas, ref alarmesDaSala);
                PoliceDispatch = frame.dispatch?.active == true ? frame.dispatch : null;
                Opportunity = frame.opportunity?.active == true ? frame.opportunity : null;
                CargoEvent = frame.cargoEvent;
                AtividadesDisponiveis = frame.atividadesDisponiveis;
                ProjetoAtual = frame.projeto;
                // JsonUtility pode preencher referências nulas com um objeto vazio.
                GolpeAtual = frame.temGolpe ? frame.golpe : null;
                ApplyCampaignAuthoritySnapshot(frame.campaignAuthority);
                LerHistoriaEmGrupo(frame);
                SaquesRecebidos = frame.cashTokens ?? Array.Empty<SaqueAutorizado>();
                if (Hosting) CitizensReceived = frame.citizens;
                if (Hosting) EventoCidadeRecebido = frame.eventoCidade;
                SinalEventoRecebido = frame.eventoCidade != null && CostaRondaUrbana.Suporta((TipoEventoCidade)frame.eventoCidade.tipo)
                    && frame.sinalEvento is >= 0 and <= CostaRondaUrbana.Entregue or CostaRondaUrbana.Recebido
                    ? frame.sinalEvento : 0;
                EntregaNaOrla = frame.entregaOrla is { id: > 0 } ? frame.entregaOrla : null;
                DuplaNaSala = VistaDaDuplaValida(frame.vistaDupla) ? frame.vistaDupla : null;
                MareAltaNaSala = CostaMareAltaVista.Valida(frame.mareAlta) ? frame.mareAlta : null;
                MareAltaPodeEntrar = frame.mareAltaPodeEntrar;
                TemporalDaOrla = Mathf.Clamp(frame.temporalDaOrla, 0, 32) / 32f;
                BarcoDaSessao = frame.barco;
                ClubeDaSessao = frame.clube;
                EstiloCasa = Mathf.Clamp(frame.estiloCasa, 0, 3);
                ComercioRecebido = frame.comercio;
                CadernoRecebido = CostaInvestigacao.Validar(frame.investigacao);
                NoticiasRecebidas = frame.noticias;
                BandaRecebida = CostaBanda.Valida(frame.banda) && Finite(frame.banda.tempo) ? frame.banda : null;
                EstiloGaragem = Mathf.Clamp(frame.estiloGaragem, 0, 3);
                JogoDoBairro = frame.mesaBairro is { id: > 0, lado: >= 0 and <= 1 } ? frame.mesaBairro : null;
                NaufragioRecebido = (CostaNaufragio.Etapa)Mathf.Clamp(frame.naufragio, 0, 3);
                ArDoMergulho = Finite(frame.arMergulho) ? Mathf.Clamp(frame.arMergulho, 0f, CostaNaufragio.Folego) : 0f;
                LevandoCaixa = frame.caixaFesta;
                Evidence = frame.evidence;
                CrewTask = frame.crew?.role > 0 ? frame.crew : null;
                availableCrewSlots = JuntarLojas(frame.crewSlots, frame.equipesLojas, ref equipesDaSala);
                int equipeAnterior = Local?.squad ?? 0;
                Local = null;
                foreach (Avatar avatar in Players)
                    if (avatar != null && avatar.id == identity)
                        Local = avatar;
                if (Local == null)
                    continue;
                if (Local.squad != equipeAnterior)
                    UltimoSinal = default;
                ConfirmouRetomada |= retomandoConexao && !voltarSemReserva;
                if (!requestedHost && destinoRetomada.HasValue && InstanciaDaRetomadaValida(idInstancia, Local.id) &&
                    (ultimaSala == null || ultimaInstancia != idInstancia || ultimoPerfil != Local.id))
                {
                    ultimaSala = destinoRetomada;
                    ultimaInstancia = idInstancia;
                    ultimoPerfil = Local.id;
                }
                perfilRetomada = 0;
                retomandoConexao = voltarSemReserva = false;
                janelaRetomada = proximaRetomada = 0f;
                tentativasRetomada = 0;
                PodeSilenciarChat = frame.chatIdentificado;
                ConvitesDeEsquadraoDisponiveis = frame.habilitaConvitesEsquadrao;
                LerConviteEsquadrao(frame.conviteEsquadrao);
                EncontroDisponivel = frame.encontroDisponivel;
                LerEncontro(frame.encontro);
                ReadFootball(frame);
                ProvaRecebida = frame.provaCriada;
                TemporadaRecebida = frame.temporada;
                RachaRecebido = frame.racha;
                Servico21Recebido = frame.servico21;
                RachaDisponivel = frame.rachaDisponivel;
                Carga21Disponivel = frame.ac21;
                Carga21Recebida = frame.c21;
                GuinchoRealDisponivel = frame.agr21;
                GuinchoRealRecebido = frame.gr21;
                ReadParkourRace(frame.parkourRace);
                ReadChaos(frame.chaos);
                if (receivedChaos?.phase == CostaChaosPhase.Results &&
                    receivedChaos.challenge == CostaChaosChallenge.Race)
                    ResultadoDaCorrida?.Invoke(receivedChaos);
                SideJob = frame.sideJob;
                SalaTemFugaPrisao = frame.suportaFugaPrisao;
                FugaPrisao = SalaTemFugaPrisao && FugaRecebivel(frame.fugaPrisao) ? frame.fugaPrisao : null;
                SalaTemFugaSolo = SalaTemFugaPrisao && frame.suportaFugaSolo;
                FugaSolo = SalaTemFugaSolo && SoloRecebivel(frame.fugaSolo) ? frame.fugaSolo : null;

                if (!Hosting)
                    presentation = frame;
                if (frame.harmSequence != lastHarm)
                {
                    lastHarm = frame.harmSequence;
                    if(frame.harmAmount>0)
                        Harm=(Mathf.Clamp(frame.harmAmount,1,120),frame.harmSource,
                            (uint)frame.harmKind<=(uint)FonteDanoSala.Combate?frame.harmKind:FonteDanoSala.Desconhecida,
                            Mathf.Clamp(frame.harmLifeLost,0,120));
                }
                if (frame.pressureSequence != lastPressure)
                {
                    lastPressure = frame.pressureSequence;
                    Pressure = frame.pressureSource;
                }
                if (frame.hitMarkerSequence != LastHitMarker)
                {
                    LastHitMarker = frame.hitMarkerSequence;
                    HitMarkerKill = frame.hitMarkerKill;
                    HitMarkerOutcome = frame.hitMarkerOutcome;
                    HitMarkerPending = true;
                }
                if (frame.blockMarkerSequence != lastBlockMarker)
                {
                    lastBlockMarker = frame.blockMarkerSequence;
                    BlockMarkerPending = frame.blockMarkerSequence != 0;
                }

                if (frame.hasWorldHour && frame.worldHour >= 0f && frame.worldHour < 24f)
                {
                    hasWorldHour = true;
                    receivedWorldHour = frame.worldHour;
                    worldHourReceivedAt = Time.realtimeSinceStartupAsDouble;
                }
                if (frame.territoryOwners != null
                    && frame.territoryOwners.Length == CostaTerritorySystem.TerritoryCount
                    && frame.territoryContested >= -1
                    && frame.territoryContested < CostaTerritorySystem.TerritoryCount)
                {
                    // A desserialização já entregou um vetor independente, e
                    // ApplyNetworkOwners o lê sem modificar. Não clone a cada quadro.
                    if (!frame.territoryOwners.AsSpan().SequenceEqual(TerritoryOwners))
                        TerritoryOwners = frame.territoryOwners;
                    TerritoryContested = frame.territoryContested;
                }
                Cash = frame.credits;
                FashionOwned = frame.fashionOwned & CostaFashion.InventoryMask;
                FashionHomes = frame.fashionHomes;
                BankPersonal = frame.bankPersonal;
                BankBusiness = frame.bankBusiness;
                DirtyCash = frame.dirtyCash;
                TrunkMask = frame.trunkMask;
                MotelsMask = frame.motelsMask;
                EmpireState = frame.empireState;
                CrewRosterState = frame.crewState;
                OrlaGramState = frame.orlaGramState;
                OwnedVehicles = frame.ownedVehicles;
                CondicaoVeicularDoPiloto = frame.cv > 0 && CostaCondicaoVeicular.NivelValido(frame.cv - 1) ? frame.cv : 0;
                TerritoryVault = frame.territoryVault;
                StaminaRefill = frame.staminaRefill;
                nextTransaction = Mathf.Max(nextTransaction,frame.transaction);
                WeaponMask = frame.weapons;
                EquipAcknowledged = frame.equipSequence;
                Loaded = frame.loaded;
                Reloading = frame.reloading;
                Bag.Replace(frame.bag);
                nextWatchdog = now + 9f;
                status = requestedHost ? L("Hosting", "Hospedando") : L("Connected", "Conectado");
            }

            if (connection.Closed || now >= nextWatchdog)
            {
                bool transporteFechado=connection.Closed;
                PrepararRetomadaDeConexao(now);
                if (TentarReconectarDaSuspensao(now))
                    return;
                if (!explicitLeave && !Hosting && GolpeAtual?.plano is { Encerrado: false })
                {
                    DisposeAfterConnectionLoss();
                    MigracaoDeGolpeInterrompida = true;
                    status = L("Heist interrupted: no confirmed host checkpoint. Rejoin the original host; no client-side payout.",
                        "Golpe interrompido: sem checkpoint confirmado do anfitrião. Retorne ao host original; não haverá pagamento pelo cliente.");
                    return;
                }
                if (!explicitLeave && !Hosting && Local != null
                    && !string.IsNullOrEmpty(joinedRelayAddress)
                    && joinedRelayAddress != CostaNorayRoom.Service
                    && CostaInternetRoom.ValidCode(joinedRoomCode, 10, CostaInternetRoom.UpperHex))
                {
                    int localId = Local.id;
                    // Give each successor a bounded claim window. The relay accepts only one host.
                    int rank = 0;
                    foreach (var entry in SquadRoster)
                        if (entry != null && entry.id > 0 && entry.id != sessionHostId && entry.id < localId)
                            rank++;
                    rank = Mathf.Min(rank, MaxPlayers - 1);
                    string savedRelay = joinedRelayAddress;
                    string savedCode = joinedRoomCode;
                    var posse = connection?.Posse;
                    var savedChaos = receivedChaos;
                    string nomeDoAnfitriao = null;
                    foreach (var entry in SquadRoster)
                        if (entry?.id == sessionHostId && !string.IsNullOrWhiteSpace(entry.name))
                        {
                            nomeDoAnfitriao = SafeName(entry.name);
                            break;
                        }
                    DisposeAfterConnectionLoss();
                    migrationChaosMode = savedChaos?.mode ?? CostaChaosMode.Normal;
                    migrationChaosRule = savedChaos?.rule ?? CostaChaosRule.None;
                    joinedRelayAddress = savedRelay;
                    joinedRoomCode = savedCode;
                    possePendente = posse;
                    migrationWillHost = true;
                    migrationAt = now + .25f + rank * .55f;
                    status = nomeDoAnfitriao == null
                        ? L("Lost the connection to the host. Migrating room…", "Conexão com o anfitrião perdida. Migrando sala…")
                        : L($"Lost the connection to {nomeDoAnfitriao}. Migrating room…",
                            $"Conexão com {nomeDoAnfitriao} perdida. Migrando sala…");
                    PushChat("", status, system: true);
                    return;
                }
                DisposeAfterConnectionLoss();
                status=transporteFechado
                    ? L("Connection closed [CL2-25]. Rejoin the room or create another.","Conexão encerrada [CL2-25]. Volte à sala ou crie outra.")
                    : L("No valid room update [CL2-26]. Check the connection and rejoin.","Sem atualização válida da sala [CL2-26]. Confira a conexão e volte.");
                return;
            }

            if (presentation != null)
            {
                ApplyCitizens(presentation.citizens);
                ApplyPolice(presentation.police);
                ApplyEventoCidade(presentation.eventoCidade);
                ApplyMundoVivo(presentation.mundoVivo);
                interiors?.Read(presentation.interiors);
                scenery?.Apply(presentation.scenery);
                trafficTarget = presentation.traffic;
                cityEventTarget = presentation.cityEvent;
            }

            if (Online && !Hosting && latencia.Preparar(now, out int sonda))
                Request("ping", sonda);

            if (Online && Football == null && localPose != null && now >= nextPose)
            {
                nextPose = now + Interval;
                if (connection.PodeEnviarPose)
                {
                    quadroDePose.pose = localPose;
                    connection.EnviarPose(JsonUtility.ToJson(quadroDePose));
                    quadroDePose.pose = null;
                }
            }
        }

        private enum FalhaDeEntrada
        {
            Nenhuma = 0, Identificacao = 10, Formato = 11, Jogadores = 12, JogadorLocal = 13,
            Veiculos = 14, Ocupacao = 15, Embarcacao = 16, Interiores = 17, Lojas = 18,
            Equipamento = 19, Pedestres = 20, Policia = 21, Evento = 22, Atividade = 23, Retomada = 24, Trafego = 27
        }

        private static string MensagemDeEntrada(FalhaDeEntrada falha) => falha switch
        {
            FalhaDeEntrada.Identificacao => L("Room identification incomplete [CL2-10].", "Identificação da sala incompleta [CL2-10]."),
            FalhaDeEntrada.Formato => L("Unrecognized room data [CL2-11].", "Dados da sala não reconhecidos [CL2-11]."),
            FalhaDeEntrada.Jogadores => L("Invalid player list [CL2-12].", "Lista de jogadores inválida [CL2-12]."),
            FalhaDeEntrada.JogadorLocal => L("Your player data is missing [CL2-13].", "Faltam os dados do teu jogador [CL2-13]."),
            FalhaDeEntrada.Veiculos => L("Invalid vehicle data [CL2-14].", "Dados dos veículos inválidos [CL2-14]."),
            FalhaDeEntrada.Ocupacao => L("Invalid seat or movement data [CL2-15].", "Assentos ou movimento inválidos [CL2-15]."),
            FalhaDeEntrada.Embarcacao => L("Invalid boat data [CL2-16].", "Dados da lancha inválidos [CL2-16]."),
            FalhaDeEntrada.Interiores => L("Invalid interior data [CL2-17].", "Dados dos interiores inválidos [CL2-17]."),
            FalhaDeEntrada.Lojas => L("Invalid store data [CL2-18].", "Dados das lojas inválidos [CL2-18]."),
            FalhaDeEntrada.Equipamento => L("Invalid equipment data [CL2-19].", "Dados do equipamento inválidos [CL2-19]."),
            FalhaDeEntrada.Pedestres => L("Invalid pedestrian data [CL2-20].", "Dados dos pedestres inválidos [CL2-20]."),
            FalhaDeEntrada.Policia => L("Invalid police data [CL2-21].", "Dados da polícia inválidos [CL2-21]."),
            FalhaDeEntrada.Evento => L("Invalid city event data [CL2-22].", "Evento da cidade inválido [CL2-22]."),
            FalhaDeEntrada.Atividade => L("Invalid co-op activity data [CL2-23].", "Atividade cooperativa inválida [CL2-23]."),
            FalhaDeEntrada.Retomada => L("The room did not restore your player slot [CL2-24].", "A sala não recuperou tua vaga [CL2-24]."),
            FalhaDeEntrada.Trafego=>L("Invalid shared traffic data [CL2-27].","Dados do trânsito compartilhado inválidos [CL2-27]."),
            _ => ""
        };

        private bool InvalidStateFrame(Frame frame) => ValidarDadosDaSala(frame) != FalhaDeEntrada.Nenhuma;

        private FalhaDeEntrada ValidarDadosDaSala(Frame frame)
        {
            if (frame?.citizens != null && !CostaCitizenRules.Valid(frame.citizens)) return FalhaDeEntrada.Pedestres;
            if (frame?.police != null && !CostaPerseguicaoRegras.ValidarQuadroPolicial(frame.police)) return FalhaDeEntrada.Policia;
            if (frame?.eventoCidade != null && !CostaEventosCidadeRegras.ValidarQuadro(frame.eventoCidade)) return FalhaDeEntrada.Evento;
            if (frame?.temGolpe == true && (frame.golpe == null || !frame.golpe.participante ||
                frame.golpe.plano?.VistaValida(frame.golpe.membro, frame.golpe.equipe) != true ||
                !PosicaoFinita(frame.golpe.ponto))) return FalhaDeEntrada.Atividade;
            if (frame?.cashTokens?.Length > 32) return FalhaDeEntrada.Atividade;
            if (frame == null || frame.type != "state" || frame.protocol != Protocol)
                return FalhaDeEntrada.Formato;
            if (frame.players == null || frame.players.Length > MaxPlayers + 1)
                return FalhaDeEntrada.Jogadores;
            if (!ValidVehicleSlice(frame))
                return FalhaDeEntrada.Veiculos;
            if (frame.roster?.Length != frame.humans)
                return FalhaDeEntrada.Jogadores;
            if (!ValidarBarco(frame.barco))
                return FalhaDeEntrada.Embarcacao;
            if (frame.id <= 0 || !ListaDaSalaValida(frame))
                return FalhaDeEntrada.Jogadores;
            bool temAvatarLocal = false;
            for (int i = 0; i < frame.players.Length; i++)
            {
                Avatar avatar = frame.players[i];
                if (avatar == null || avatar.id == 0 || avatar.id < -1 || !PosicaoFinita(avatar.pos) || !Finite(avatar.yaw)
                    || !CostaQuadrosDaSessao.VeiculoNaFatia(idsRecebidos, avatar.vehicle)
                    || !CostaQuadrosDaSessao.VeiculoNaFatia(idsRecebidos, avatar.doorCar)
                    || avatar.vehicle >= 0 && (sceneVehicles[avatar.vehicle] == null ||
                        !CostaQuadrosDaSessao.BancoValido(avatar.seatIndex, sceneVehicles[avatar.vehicle].SeatCount))
                    || !Finite(avatar.aimPitch) || !CostaQuadrosDaSessao.PoseValida(avatar.jumpPose, avatar.rollPose,
                        avatar.parkourProgress, avatar.slideProgress, avatar.gestureProgress, avatar.landingCompression)
                    || !ManobraConhecida(avatar.parkour) || !PosicaoFinita(avatar.parkourPoint) || !PosicaoFinita(avatar.gestureTarget)
                    || !Finite(avatar.doorTime) || !Finite(avatar.doorYaw)
                    || !PosicaoFinita(avatar.doorStart) || !PosicaoFinita(avatar.doorCenter)
                    || !PosicaoFinita(avatar.doorStep)
                    || avatar.parkourRace < 0 || avatar.parkourRace > parkourRaces.Length
                    || avatar.visualSlot is < 0 or > MaxPlayers
                    || !CostaFashion.Valid(avatar.fashion)
                    || avatar.procuraFase is < FaseProcura.Nenhuma or > FaseProcura.Refugio || avatar.procuraSegundos is < 0 or > 40
                    || avatar.wantedLevel < 0 || avatar.wantedLevel > MaxWanted || !CostaInteriors.ValidRider(avatar.lift, avatar.seat))
                    return FalhaDeEntrada.Jogadores;
                for (int anterior = 0; anterior < i; anterior++)
                    if (frame.players[anterior].id == avatar.id ||
                        CostaQuadrosDaSessao.OcupacaoConflita(avatar.vehicle, avatar.seatIndex,
                            frame.players[anterior].vehicle, frame.players[anterior].seatIndex))
                        return FalhaDeEntrada.Ocupacao;
                temAvatarLocal |= avatar.id == frame.id;
            }
            if (!temAvatarLocal)
                return FalhaDeEntrada.JogadorLocal;
            if (frame.vehicles != null)
            {
                for (int i = 0; i < frame.vehicles.Length; i++)
                {
                    Vehicle vehicle = frame.vehicles[i];
                    if (vehicle == null || !PosicaoFinita(vehicle.pos) || !CostaQuadrosDaSessao.MovimentoRepresentavel(vehicle.yaw, vehicle.speed)
                        || !Finite(vehicle.arfagem) || Mathf.Abs(vehicle.arfagem) > 25f
                        || !Finite(vehicle.capotamento) || Mathf.Abs(vehicle.capotamento) > 180f
                        || !Finite(vehicle.grau) || vehicle.grau is < 0f or > 30f
                        || !CostaQuadrosDaSessao.EstadoVisualValido(vehicle.lean, vehicle.frontDamage,
                            vehicle.rearDamage, vehicle.nitroCharge))
                        return FalhaDeEntrada.Veiculos;
                }
            }
            if(!MovimentosDosAssentosValidos(frame)||!OcupacaoDaSalaCoerente(frame))
                return FalhaDeEntrada.Ocupacao;
            if(!TrafegoValido(frame))return FalhaDeEntrada.Trafego;
            if (interiors != null && !CostaInteriors.Valid(frame.interiors))
                return FalhaDeEntrada.Interiores;
            int siteCount = CostaRobberies.LegacySites;
            if (frame.sites?.Length != siteCount || frame.alarms?.Length != siteCount || frame.crewSlots?.Length != siteCount)
                return FalhaDeEntrada.Lojas;
            if (frame.dispatch?.active == true && (frame.dispatch.site < 0 || frame.dispatch.site >= siteCount))
                return FalhaDeEntrada.Lojas;
            if (frame.opportunity?.active == true && (frame.opportunity.site < 0 || frame.opportunity.site >= siteCount))
                return FalhaDeEntrada.Lojas;
            int extras = frame.lojas?.Length ?? 0;
            if ((frame.alarmesLojas?.Length ?? 0) != extras || (frame.equipesLojas?.Length ?? 0) != extras ||
                extras != 0 && extras != restock.Length - siteCount)
                return FalhaDeEntrada.Lojas;
            if (frame.crew?.role > 0 && (frame.crew.role > 3 || frame.crew.site < 0 || frame.crew.site >= siteCount + extras))
                return FalhaDeEntrada.Lojas;
            if (frame.loaded?.Length != HarborArsenal.WeaponNames.Length
                || frame.reloading?.Length != HarborArsenal.WeaponNames.Length)
                return FalhaDeEntrada.Equipamento;
            return FalhaDeEntrada.Nenhuma;
        }

        private static bool PassageiroValido(CostaSideJobs.View v)
        {
            if (v == null || v.job == CostaSideJobs.JobType.None) return true;
            return (v.job == CostaSideJobs.JobType.Delivery || CostaSideJobs.IsPassengerJob(v.job)) &&
                (uint)v.conforto <= 100 && (v.job == CostaSideJobs.JobType.PrivateDriver || v.conforto == 0) &&
                PosicaoFinita(v.passageiro) && PosicaoFinita(v.porta) && PosicaoFinita(v.passo) &&
                PosicaoFinita(v.target) && Finite(v.seconds) && v.seconds >= -1f && Finite(v.transicao) &&
                v.transicao >= 0f && v.transicao <= (v.boarded ? CostaVehicleMotion.ExitTime : CostaVehicleMotion.EnterTime) &&
                (v.transicao == 0f || v.lado is -1 or 1);
        }

        private bool MovimentosDosAssentosValidos(Frame frame)
        {
            if (!PassageiroValido(frame.sideJob)) return false;
            for (int j = 0; j < frame.vehicles.Length; j++)
            {
                var carro = frame.vehicles[j];
                if (!PassageiroValido(carro.corrida) || (uint)carro.tireMask > 15 || (uint)carro.glassMask > 15 ||
                    !Finite(carro.sj) || carro.sj < 0f || carro.sj > 1f ||
                    !Finite(carro.bf) || carro.bf < 0f || carro.bf > 1f ||
                    !Finite(carro.bk) || carro.bk < 0f || carro.bk > 1f ||
                    !Finite(carro.fi) || carro.fi < 0f || carro.fi > 1f)
                    return false;
                if (carro.corrida == null || !CostaSideJobs.IsPassengerJob(carro.corrida.job)) continue;
                foreach (var pessoa in frame.players)
                    if (pessoa.vehicle == frame.vehicleIds[j] && pessoa.seatIndex == 1) return false;
            }
            return true;
        }

        private enum FalhaTrafego { Nenhuma, Capacidade, Movimento, Duplicado }

        private bool TrafegoValido(Frame frame)=>EstadoDoTrafego(frame,out _)==FalhaTrafego.Nenhuma;

        private FalhaTrafego EstadoDoTrafego(Frame frame,out int indice)
        {
            indice=-1;
            if(frame.traffic==null||frame.traffic.Length==0)return FalhaTrafego.Nenhuma;
            // Cars só existe quando esta instância simulou o tráfego.
            // Valide o contrato fixo da frota, não o estado do simulador.
            if(traffic==null||frame.traffic.Length!=traffic.CapacidadeCompartilhada||
                frame.traffic.Length>sceneVehicles.Length-CostaVehicle.NetworkGarageSize)return FalhaTrafego.Capacidade;
            for(int i=0;i<frame.traffic.Length;i++)
            {
                var npc=frame.traffic[i];
                if(npc==null||!PosicaoFinita(npc.position)||!CostaQuadrosDaSessao.MovimentoRepresentavel(npc.yaw,npc.speed)||
                    !Finite(npc.tempoRetirada)||npc.tempoRetirada<0||npc.tempoRetirada>6f||
                    !CostaQuadrosDaSessao.EstadoVisualValido(0,npc.frente,npc.tras,1f))
                {indice=i;return FalhaTrafego.Movimento;}
                if(!npc.retirado&&idsRecebidos[i+CostaVehicle.NetworkGarageSize])
                {indice=i;return FalhaTrafego.Duplicado;}
            }
            return FalhaTrafego.Nenhuma;
        }

        private string DiagnosticoTrafego(Frame frame)
        {
            var falha=EstadoDoTrafego(frame,out int i);
            return falha switch
            {
                FalhaTrafego.Capacidade=>L($"Traffic catalog [CL2-27] · Expected {traffic?.CapacidadeCompartilhada??0}, received {frame.traffic?.Length??0}",
                    $"Catálogo de trânsito [CL2-27] · Esperado {traffic?.CapacidadeCompartilhada??0}, recebido {frame.traffic?.Length??0}"),
                FalhaTrafego.Movimento=>L($"Invalid traffic snapshot [CL2-27] · Slot {i+1}",
                    $"Estado do trânsito inválido [CL2-27] · Veículo {i+1}"),
                FalhaTrafego.Duplicado=>L($"Conflicting vehicle state [CL2-27] · Slot {i+1}",
                    $"Estado de veículo conflitante [CL2-27] · Veículo {i+1}"),
                _=>MensagemDeEntrada(FalhaDeEntrada.Trafego)
            };
        }

        private bool TryAcceptPeer(out CostaWire wire)
        {
            if (listener.Pending())
            {
                int prontos = CountPlayers();
                // Se ainda há vaga, deixe o TCP no backlog já limitado do SO
                // até abrir espaço para o desafio. Não há outra fila, retentativa
                // ou novo prazo. Com a sala realmente cheia, responda como antes.
                if (prontos >= MaxPlayers || !LimiteDeAutenticacao(prontos))
                {
                    wire = new CostaWire(listener.AcceptTcpClient());
                    return true;
                }
            }
            wire = null;
            return norayRoom != null && norayRoom.TryAccept(out wire)
                || internetRoom != null && internetRoom.TryAccept(out wire);
        }

        private void LimparLimitesDaSessao(float now)
        {
            double limite = now - JanelaLimitesSessao;
            falhasSenhaSala.RemoveAll(momento => momento < limite);
            criacoesContaSala.RemoveAll(momento => momento < limite);
        }

        private bool RetirarConexoesEncerradas(float now,bool permitirLeituraPendente,out bool adiou)
        {
            adiou=false;
            expiredResumes.Clear();
            foreach (var entry in disconnected)
                if (now >= entry.Value.Expires)
                    expiredResumes.Add(entry.Key);
            foreach (string key in expiredResumes)
                disconnected.Remove(key);

            bool left = false;
            for (int index = peers.Count - 1; index >= 0; index--)
            {
                Peer peer = peers[index];
                float packetTimeout = peer.Ready ? 10f : AuthTimeout;
                if (peer.Wire.Closed || now - peer.LastPacket > packetTimeout)
                {
                    // O host pode estar voltando de um quadro longo. Se havia
                    // um pacote COMPLETO na fila de um par já autenticado,
                    // dê apenas a leitura normal deste tick antes de expulsar.
                    // Desafios sem autenticar, sockets fechados e spam inválido
                    // mantêm o mesmo prazo. A segunda passada não adia nada.
                    if(permitirLeituraPendente&&peer.Ready&&!peer.Wire.Closed&&peer.Wire.TemEntradaCompleta)
                    {
                        adiou=true;
                        continue;
                    }
                    LeaveFootball(peer, now);
                    LeaveChaosRound(peer, now);
                    if (peer.Ready)
                    {
                        WithdrawParkourRace(peer);
                        RetirarDoBarco(peer, CostaArquipelago.CaisMaisProximo(barcoHost.pos));
                        SairDoMergulho(peer);
                        SairDaMesa(peer, now);
                        if (!string.IsNullOrEmpty(peer.ResumeKey))
                            temporadaHost.Cancelar(peer.ResumeKey);
                    }
                    LargarEntregaOrla(peer);
                    bool interrompeuPorta = now < peer.DoorUntil;
                    DesembarcarNaQueda(peer, now);
                    if (interrompeuPorta) peer.BancoAoCair = default;
                    ForgetGarageSummon(peer);
                    if (interiors != null && peer.Ready && peer.Pose.lift >= 0)
                        peer.Pose.pos = interiors.Landing(peer.Pose.lift,peer.Pose.pos);
                    if (peer.Ready)
                        peer.Pose.seat = peer.Pose.lift = -1;
                    peer.Wire.Dispose();
                    peers.RemoveAt(index);
                    left |= peer.Ready;
                    if (peer.Ready)
                        RememberDisconnected(peer, now);
                }
            }
            return left;
        }

        private void RecusarEntrada(Peer peer, string motivo, int detalhe = 0)
        {
            CostaWire canal = peer.Wire;
            peers.Remove(peer);
            // O host já anuncia este hash no challenge. Repeti-lo só na
            // recusa de catálogo facilita investigar APKs supostamente iguais.
            _ = canal.Reject(JsonUtility.ToJson(new Frame {
                type = motivo, protocol = Protocol, index = detalhe,
                frota = motivo == "incompatible" && detalhe == 1 ? assinaturaDaFrota : null
            }));
        }

        private void TickHost(float now, float delta, float elapsed)
        {
            // Antes de contar vagas ou validar retomadas, retire também as conexões
            // encerradas que estavam no começo da lista (processada de trás para frente).
            bool left = RetirarConexoesEncerradas(now,true,out bool adiouExpiracao);
            for (int i = 0; i < 3 && TryAcceptPeer(out var wire); i++)
            {
                if (!CabeConexaoPendente())
                    _ = wire.Reject(JsonUtility.ToJson(new Frame { type = "full", protocol = Protocol }));
                else
                {
                    byte[] challenge = new byte[32];
                    using (var random = RandomNumberGenerator.Create())
                        random.GetBytes(challenge);
                    var peer = new Peer { Wire = wire, LastPacket = now, Challenge = challenge };
                    peers.Add(peer);
                    peer.Wire.Send(JsonUtility.ToJson(new Frame
                    {
                        type = "challenge", protocol = Protocol, challenge = Convert.ToBase64String(challenge),
                        instanciaDaSala = idInstancia, frota = assinaturaDaFrota
                    }));
                }
            }

            var leitura = PrepararLeituraDoHost();
            try
            {
                for (int vez = 0; vez < leitura.total; vez++)
                    LerEntradasDoPar(paresDesteQuadro[IndiceDaVez(leitura.primeiro, vez, leitura.total)], now);
            }
            finally { EncerrarLeituraDoHost(leitura.total); }

            if(adiouExpiracao)left|=RetirarConexoesEncerradas(now,false,out _);
            if (left)
                Rebalance();
            AvancarFugaPrisao(now);
            foreach (Peer peer in peers)
                if (peer.FugaSolo != null) AvancarFugaSolo(peer, now);
            TickEncontro(now);
            TickFootball(now, elapsed);
            TickParkourRaces(now);
            AtualizarBarco(now, delta);
            AtualizarProvas(now);
            AtualizarRachas(now);
            AtualizarCargas21(now);
            AtualizarServicos21(now);
            AtualizarGuinchos21(now);
            AtualizarBandaHost(now);
            AtualizarMergulho(now, delta);
            AtualizarMesas(now, delta);
            TickChaos(now, delta);
            if (hostedPublicRoom && AnuncioSuspenso)
            {
                // A abertura do controle pode ter terminado depois do pause.
                // Não deixe o anúncio inicial reaparecer enquanto suspenso.
                if (internetRoom != null && internetRoom.Code.Length != 0 && lastListedPlayers != -2)
                {
                    internetRoom.UpdateListing(hostedRoomName, playerName, false, Math.Max(1, CountPlayers()),
                        MaxPlayers, hostedPassword.Length > 0, Protocol, ModoAnunciado);
                    lastListedPlayers = -2;
                }
            }
            else if (hostedPublicRoom)
            {
                int count = Mathf.Max(1, CountPlayers());
                bool locked = hostedPassword.Length > 0;
                if (internetRoom != null)
                {
                    if (internetRoom.Code.Length != 0 && (count != lastListedPlayers || now >= nextRoomBroadcast))
                    {
                        internetRoom.UpdateListing(hostedRoomName, playerName, hostedPublicRoom, count, MaxPlayers, locked, Protocol, ModoAnunciado);
                        lastListedPlayers = count;
                        nextRoomBroadcast = now + 12f;
                    }
                }
                else if (norayRoom == null && hostedTcpPort > 0 && now >= nextRoomBroadcast)
                {
                    nextRoomBroadcast = now + 1.5f;
                    CostaRoomBrowser.BroadcastHost(hostedRoomName,playerName,hostedTcpPort,count,MaxPlayers,Protocol,
                        locked,ModoAnunciado,idInstancia);
                }
            }
            TickInteriors(now, delta);
            TickPayroll(now);
            TickSideJobs(elapsed, now);
            RecuperarFrotaDeServico21(now);
            GravarFrotaDaSala(now);
            TickCampaignAuthorityHost(delta);
            ReatarEquipesDeRoubo(now);
            TickGetaways(now);
            TickRobberies(now);

            for (int i = 0; i < hostCars.Length; i++)
            {
                Vehicle vehicle = hostCars[i];
                if (EmCirculacao(i)) continue;
                TickChaosVehicle(i, vehicle, delta);
                if (!HostUsesChaosRounds) AtualizarAcrobaciasDoCarro(i, vehicle, delta, now);
                if (!HostUsesChaosRounds && now >= vehicle.verificarEncaixe && now >= doorBusyUntil[i] &&
                    Mathf.Abs(vehicle.speed) < .65f && vehicle.pos.y < .15f)
                {
                    vehicle.verificarEncaixe = now + .85f + .015f * (i % 9);
                    if (sceneVehicles[i].CorrigirEncaixe(vehicle.pos, Quaternion.Euler(0, vehicle.yaw, 0), out var posicao))
                    {
                        vehicle.pos = posicao;
                        if (sceneVehicles[i].SetAuthoritativePose(posicao, vehicle.yaw)) Physics.SyncTransforms();
                        ReconciliarOcupantes(i, now);
                    }
                }
                if (vehicle.driver == 0)
                {
                    vehicle.nitroCharge = CostaVehicle.StepNitro(vehicle.nitroCharge, false, delta);
                    vehicle.nitroActive = false;
                }
                if (sceneVehicles[i].TickCombat(delta, null, out bool exploded))
                {
                    vehicle.fuelBurning = sceneVehicles[i].FuelBurning;
                    vehicle.wrecked = sceneVehicles[i].Wrecked;
                    if (exploded)
                    {
                        vehicle.frontDamage = vehicle.rearDamage = 1f;
                        DesembarcarAposIncendio(i, now);
                    }
                }
                vehicle.sujeira = Mathf.Clamp01(sceneVehicles[i].SujeiraAtual);
                vehicle.brilhoDiscoFreio = Mathf.Clamp01(sceneVehicles[i].BrilhoDiscoFreio);
                vehicle.pulsoBackfire = Mathf.Clamp01(sceneVehicles[i].PulsoBackfire);
                vehicle.intensidadeFaroisIgnicao = Mathf.Clamp01(sceneVehicles[i].IntensidadeFaroisIgnicao);
                if (vehicle.driver != 0 || Mathf.Abs(vehicle.speed) < 0.05f || EstaRebocado21(i))
                    continue;

                Quaternion rotation = Quaternion.Euler(0, vehicle.yaw, 0);
                Vector3 direction = rotation * Vector3.forward * Mathf.Sign(vehicle.speed);
                float travel = Mathf.Abs(vehicle.speed) * delta;
                Vector3 previous = vehicle.pos;
                float safeTravel = sceneVehicles[i].SimulatedTravel(previous, rotation, direction, travel, out var contatoLivre);
                vehicle.pos += direction * safeTravel;
                if (sceneVehicles[i].SetAuthoritativePose(vehicle.pos, vehicle.yaw))
                    Physics.SyncTransforms();
                ResolvePedestrianImpacts(sceneVehicles[i], previous, vehicle, Mathf.Abs(vehicle.speed), now);
                vehicle.lean = Mathf.MoveTowards(vehicle.lean, 0, 80 * delta);
                if (safeTravel + .001f < travel && contatoLivre.collider != null)
                    ContatoFisico(i, direction * Mathf.Abs(vehicle.speed), contatoLivre, now);
                vehicle.speed = safeTravel < travel ? 0 : Mathf.MoveTowards(vehicle.speed, 0, 4.5f * delta);
            }

            foreach (Peer peer in peers)
                if (peer.Ready)
                    peer.Pose.arrestThreat = 0;
            foreach (Peer peer in peers)
                if (peer.Ready && peer.ArrestTarget != 0)
                    AdvanceArrest(peer, now);

            TickPatrol(now, delta);
            TickOpportunity(now);
            TickDispatch(now);

            Vector3? chase = SelecionarProcurado(now, minimo: 2, anterior: ultimoAlvoDasViaturas)?.Rastro.Ponto;
            TickCitizensHost(now, delta);
            TickPoliceHost(now, delta);
            TickEventosHost(now, delta);
            TickContratosHost(now, delta);
            TickEmpireHost(delta);
            if (traffic != null)
            {
                float hour = WorldHour;
                traffic.Simulate(delta, hour, chase, elapsed);
                var fluxo = traffic.Cars;
                for (int i = 0; fluxo != null && i < fluxo.Length; i++)
                {
                    var npc = fluxo[i];
                    if (!npc.retirado) continue;
                    int indice = CostaVehicle.NetworkGarageSize + i;
                    if (npc.tempoRetirada >= 6f)
                    {
                        var carro = hostCars[indice];
                        bool livre = carro.driver == 0 && carro.corrida == null &&
                            now >= doorBusyUntil[indice] && Mathf.Abs(carro.speed) < .1f;
                        foreach (var presente in peers)
                        {
                            if (!livre) break;
                            if (!presente.Ready || presente.Pose == null) continue;
                            if (presente.Pose.vehicle == indice || presente.Pose.doorCar == indice)
                            {
                                livre = false;
                                break;
                            }
                            if (!presente.Pose.playing) continue;
                            var pos = presente.Pose.pos;
                            if ((pos - carro.pos).sqrMagnitude < 180f * 180f ||
                                (pos - npc.position).sqrMagnitude < 180f * 180f) livre = false;
                        }
                        if (!livre) carro.abandonadoDesde = 0;
                        else if (carro.abandonadoDesde == 0) carro.abandonadoDesde = now;
                        else if (now - carro.abandonadoDesde >= 30f && traffic.Devolver(i))
                        {
                            hostCars[indice] = new Vehicle { pos = npc.position, yaw = npc.yaw,
                                GeracaoDeUso = carro.GeracaoDeUso + 1 };
                            Physics.SyncTransforms();
                        }
                        continue;
                    }
                    Vehicle reservado = hostCars[indice];
                    float anterior = npc.tempoRetirada;
                    if (reservado.driver == 0 && anterior < CostaVehicleMotion.Quebra)
                    {
                        // Ainda não houve contato com a janela. Devolva o mesmo
                        // veículo, no mesmo lugar, sem punir ou recriar o condutor.
                        traffic.CancelarTransferencia(i);
                        reservado.GeracaoDeUso++;
                        doorBusyUntil[indice] = 0;
                        Physics.SyncTransforms();
                        continue;
                    }
                    npc.tempoRetirada = Mathf.Min(6f, anterior + elapsed);
                    if (anterior < CostaVehicleMotion.Quebra && npc.tempoRetirada >= CostaVehicleMotion.Quebra)
                    {
                        reservado.glassMask |= 2;
                        traffic.Testemunhar(i);
                        foreach (var presente in peers)
                            if (presente.Ready && presente.Pose?.id == reservado.driver)
                            {
                                RaiseHeat(presente, now, false);
                                break;
                            }
                    }
                }
                traffic.UpdateSignals(hour);
            }
            TickCargoEvent(now);
            if (!HostUsesChaosRounds)
            {
                AtualizarGolpes(now);
                AtualizarProjeto(now);
                AtualizarEntregaOrla(now);
                AtualizarDuplaDaSala(now, elapsed);
                AtualizarMareAltaDaSala(now, elapsed);
            }
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.ejetado) AvancarEjecao(peer, delta, now);
            float entregaOrlaVal = !HostUsesChaosRounds &&
                entregaOrlaHost?.Fase is CostaEntregaOrla.Fase.Coleta or CostaEntregaOrla.Fase.Transporte ? 1f : 0f;
            float intensidadeDaOrla = Mathf.Max(entregaOrlaVal, intensidadeTemporalEventoHost);
            temporalDaOrlaHost = Mathf.MoveTowards(temporalDaOrlaHost, intensidadeDaOrla,
                delta * (intensidadeDaOrla > 0 ? .24f : .075f));
            if (now < nextSnapshot)
                return;
            nextSnapshot = now + Interval;
            active.Clear();
            foreach (Peer peer in peers)
            {
                if (!peer.Ready)
                    continue;
                peer.Pose.doorTime = Mathf.Max(0, peer.DoorUntil - now);
                if (peer.Pose.doorTime == 0)
                    peer.Pose.doorCar = -1;
                DecayHeat(peer, now);
                peer.Pose.carryingLoot = peer.Bag.Count > 0;
                peer.Pose.held = Mathf.CeilToInt(Mathf.Max(0, peer.HeldUntil - now));
                peer.Pose.arrestProtected = now < peer.ArrestAfter;
                int heldWeapon = peer.Pose.equipped;
                if (PodeRecarregar(heldWeapon))
                {
                    ConcluirRecarga(peer, heldWeapon, now);
                    float duracaoRecarga = peer.ReloadDurations[heldWeapon] > 0f
                        ? peer.ReloadDurations[heldWeapon] : HarborArsenal.ShotRules(heldWeapon).reload;
                    peer.Pose.reloadProgress = CostaTempoRecarga.Progresso(
                        peer.ReloadEnds[heldWeapon], now, duracaoRecarga);
                }
                else
                    peer.Pose.reloadProgress = -1f;
                float landProgress = peer.LandedAt >= 0
                    ? (now - peer.LandedAt) / CostaTravessia.DuracaoPouso(peer.LandingSeverity) : 1;
                peer.Pose.landingCompression = CostaTravessia.Compressao(landProgress, peer.LandingSeverity);
                if (peer.Pose.sliding)
                {
                    float elapsedSlide = now - peer.SlideStarted;
                    peer.Pose.sliding = elapsedSlide < CostaSlide.Duration + CostaSlide.PacketGrace;
                    peer.Pose.slideProgress = peer.Pose.sliding ? Mathf.Clamp01(elapsedSlide / CostaSlide.Duration) : 0f;
                }
                if (now >= peer.GestureEnds)
                    peer.Pose.gesture = 0;
                else
                    peer.Pose.gestureProgress = Mathf.InverseLerp(peer.GestureStarted, peer.GestureEnds, now);
                active.Add(peer.Pose);
            }
            if (patrol != null)
                active.Add(patrol.Pose);
            if (active.Count == 0)
                return;
            IndexEntities();
            world.quadroDaSessao++;
            world.worldHour = WorldHour;
            world.temporalDaOrla = Mathf.RoundToInt(32f * temporalDaOrlaHost);
            if (noticiasMudaram)
            {
                Copy(noticiasDaSala, ref world.noticias);
                noticiasMudaram = false;
            }
            world.banda = bandaHost.Para(now);
            world.barco = barcoHost;
            world.clube = clubeHost;
            world.liga = ligaHost.Vista;
            world.hostId = identity;
            world.interiors = interiors?.States;
            world.dispatch = dispatch;
            world.opportunity = opportunity;
            world.cargoEvent = hostCargo;
            world.projeto = projetoHost;
            world.atividadesDisponiveis = !HostUsesChaosRounds;
            world.scenery = scenery?.Capture();
            world.traffic = traffic?.Cars;
            if (TerritoryOwnersSource != null)
            {
                world.territoryOwners = TerritoryOwnersSource();
                world.territoryContested = TerritoryContestedSource?.Invoke() ?? -1;
            }
            world.cityEvent = traffic?.Incident;
            world.citizens = CaptureCitizens(now);
            world.police = CapturePolice(now);
            world.mundoVivo = CaptureMundoVivo();
            // Clientes anteriores rejeitam tipos desconhecidos e encerram a sessão.
            // Mantenha a chave no JSON final, mas filtre-a antes do envio a cada jogador.
            var evento = CaptureEventoCidade();
            bool exigeRondas = CostaRondaUrbana.Suporta(diretorEventosHost.Tipo);
            world.chaos = hostChaos;
            for (int i = 0; i < world.sites.Length; i++)
                {
                world.sites[i] = now >= restock[i];
                world.alarms[i] = RobberyAlarm(i, now);
                world.crewSlots[i] = robbers[i] == null ? 0
                    : (crews[i].Lookout == null ? 1 : 0) | (crews[i].Driver == null ? 2 : 0);
            }
            for (int j = 0; j < world.lojas.Length; j++)
            {
                int i = CostaRobberies.LegacySites + j;
                world.lojas[j] = now >= restock[i] && CostaRobberies.Sites[i].Aberta(world.worldHour);
                world.alarmesLojas[j] = RobberyAlarm(i, now);
                world.equipesLojas[j] = robbers[i] != null && crews[i].Lookout == null ? 1 : 0;
            }
            UpdateRoster();
            world.humans = CountPlayers();
            world.policeCount = CountPolice();
            world.ac21 = !HostUsesChaosRounds;
            world.agr21 = world.ac21 && hostCars.Length > CostaGuinchoReal.SlotGuincho(true);
            string estadoComum = JsonUtility.ToJson(world);
            int limiteUtf8 = Encoding.UTF8.GetMaxByteCount(estadoComum.Length);
            if (limiteUtf8 > bufferDoMundo.Length)
                Array.Resize(ref bufferDoMundo, Math.Max(limiteUtf8, Math.Min(CostaWire.Limit * 3, bufferDoMundo.Length * 2)));
            int tamanhoComum = Encoding.UTF8.GetBytes(estadoComum, 0, estadoComum.Length, bufferDoMundo, 0);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready)
                    continue;
                var snapshot = peer.Snapshot;
                snapshot.id = peer.Pose.id;
                snapshot.encontro = SnapshotEncontro(peer, now);
                snapshot.conviteEsquadrao = VistaConviteEsquadrao(peer, now);
                snapshot.credits = peer.Credits;
                snapshot.eventoCidade = exigeRondas && !peer.RondasUrbanas ? null : evento;
                snapshot.sinalEvento = exigeRondas && peer.RondasUrbanas ? SinalDoEvento(peer) : 0;
                snapshot.bankPersonal = peer.Account.personal;
                snapshot.bankBusiness = peer.Account.business;
                snapshot.dirtyCash = peer.Account.dirtyCash;
                snapshot.trunkMask = peer.Account.trunkMask;
                snapshot.motelsMask = peer.Account.motelsMask;
                snapshot.empireState = peer.Account.empire;
                snapshot.crewState = peer.Account.crew;
                snapshot.orlaGramState = peer.Account.orlaGram;
                snapshot.ownedVehicles = peer.Account.ownedVehicles;
                snapshot.cv = NivelParaPiloto(peer);
                snapshot.fashionOwned = peer.Account.fashionOwned;
                snapshot.fashionHomes = peer.Account.properties;
                snapshot.territoryVault = peer.Account.territoryVault;
                if (peer.SentHistory != peer.Account.history || peer.SentCampaign != peer.Account.campaign)
                {
                    peer.SentHistory = peer.Account.history;
                    peer.SentCampaign = peer.Account.campaign;
                    peer.Wire.Send(JsonUtility.ToJson(new AccountUpdate
                    {
                        bankHistory = peer.SentHistory, campaign = peer.SentCampaign,
                        roomLabel = hostedRoomName, roomPublic = hostedPublicRoom, voiceSession = VoiceSession
                    }));
                }
                snapshot.staminaRefill = peer.StaminaRefill;
                snapshot.transaction = peer.Account.serial;
                snapshot.evidence = peer.Evidence;
                snapshot.crew = CrewState(peer, now);
                if (!peer.TemLojasExtras && snapshot.crew?.site >= CostaRobberies.LegacySites) snapshot.crew = null;
                snapshot.weapons = WeaponInventory(peer);
                snapshot.bag = peer.Bag.Amounts;
                WriteFootball(peer, snapshot, now);
                WriteParkourRace(peer, snapshot, now);
                snapshot.sideJob = peer.SideJob?.Current;
                snapshot.suportaFugaPrisao = !HostUsesChaosRounds;
                snapshot.fugaPrisao = VistaFugaPrisao(peer, now);
                snapshot.suportaFugaSolo = snapshot.suportaFugaPrisao;
                snapshot.fugaSolo = VistaSoloPrisao(peer, now);
                snapshot.golpe = VistaGolpe(peer, now);
                snapshot.temGolpe = snapshot.golpe != null;
                snapshot.campaignAuthority = CampaignAuthoritySnapshot(peer);
                EnviarHistoriaEmGrupo(peer, snapshot, now);
                snapshot.cashTokens = SaquesPara(peer);
                snapshot.entregaOrla = VistaEntregaOrla(peer, now);
                snapshot.vistaDupla = VistaDaDupla(peer);
                snapshot.mareAlta = VistaMareAlta(peer);
                snapshot.mareAltaPodeEntrar = peer.MareAlta && !HostUsesChaosRounds && MareAltaEntradaLivre;
                snapshot.caixaFesta = peer.CaixaFesta;
                SnapshotNaufragio(peer, snapshot, now);
                snapshot.estiloCasa = peer.Account.estiloCasa;
                snapshot.comercio = peer.Account.comercio;
                snapshot.investigacao = peer.Account.investigacao;
                EscreverProvas(peer, now);
                EscreverRacha(peer, now);
                EscreverCarga21(peer, now);
                EscreverGuinchoReal21(peer, now);
                EscreverServico21(peer, now);
                snapshot.estiloGaragem = peer.Account.estiloGaragem;
                snapshot.mesaBairro = VistaDaMesa(peer, now);
                for (int i = 0; i < snapshot.loaded.Length; i++)
                {
                    snapshot.loaded[i] = HarborArsenal.ShotRules(i).magazine - peer.UsedRounds[i];
                    snapshot.reloading[i] = peer.ReloadEnds[i] > 0;
                }
                EnviarFatia(peer, bufferDoMundo, tamanhoComum);
            }
        }

        // Só o host converte pedidos em ações. Uma pose pode substituir
        // outra na fila, mas nunca cruza um comando discreto já recebido.
        private void LerEntradasDoPar(Peer peer, float now)
        {
            if (peer.Ready && peer.Pose.rollPose >= 0f && !CostaRoll.AuthorizedWindow(now, peer.RollUntil))
                peer.Pose.rollPose = -1f;
            Frame pendingPose = null;
            for (int n = 0; n < 12 && peer.Wire.Receive(out string text); n++)
            {
                // Limita custo de desserialização, não apenas a execução de comandos.
                if (peer.Ready)
                {
                    if (now - peer.CommandWindowStart >= CommandWindowSeconds)
                    {
                        peer.CommandWindowStart = now;
                        peer.CommandCount = 0;
                    }
                    if (peer.CommandCount >= MaxCommandsPerWindow)
                        continue;
                    peer.CommandCount++;
                }
                Frame message = Parse(text);
                if (!peer.Ready && message?.type == "hello" &&
                    (message.protocol != Protocol || !FrotaCompativel(message)))
                {
                    RecusarEntrada(peer, "incompatible", message.protocol!=Protocol ? 2 : 1);
                    break;
                }
                if (message == null || message.protocol != Protocol ||
                    string.IsNullOrEmpty(message.type) || message.type.Length > 48)
                {
                    peer.Wire.Dispose();
                    break;
                }
                peer.LastPacket = now;
                if (!peer.Ready)
                {
                    if (!VerifyIdentity(peer.Challenge, message, out string resumeKey))
                    {
                        // Não informar qual campo/assinatura falhou nem copiar identidade.
                        RecusarEntrada(peer,"auth_failed");
                        break;
                    }
                    // Vários desafios em andamento podem disputar a última vaga.
                    // Esta decisão ocorre na mesma thread que atribui Ready.
                    var entrada = ConferirEntrada(resumeKey);
                    if (entrada != EntradaDaSala.Livre)
                    {
                        if (entrada == EntradaDaSala.Cheia) RecusarEntrada(peer, "full");
                        else RecusarEntrada(peer,"identity_active");
                        break;
                    }
                    LimparLimitesDaSessao(now);
                    // Orçamento global de falhas: após 10 erros/min, novos hellos são
                    // recusados sem testar a senha, até a janela esvaziar. Sucessos não contam.
                    if (hostedPassword.Length > 0 && falhasSenhaSala.Count >= MaxFalhasSenhaSala)
                    {
                        RecusarEntrada(peer, "wrong_password");
                        break;
                    }
                    if (hostedPassword.Length > 0
                        && !string.Equals(message.password ?? "", hostedPassword, StringComparison.Ordinal))
                    {
                        falhasSenhaSala.Add(now);
                        RecusarEntrada(peer, "wrong_password");
                        break;
                    }
                    // Um pedido de retomada nunca abre uma nova conta ou
                    // consome uma vaga nova se o estado do perfil expirou.
                    if (!string.IsNullOrEmpty(message.instanciaDaSala) && message.instanciaDaSala != idInstancia ||
                        message.id != 0 && (message.instanciaDaSala != idInstancia ||
                        !disconnected.TryGetValue(resumeKey, out var anterior) || anterior.State.Pose.id != message.id))
                    {
                        RecusarEntrada(peer, "resume_expired");
                        break;
                    }
                    peer.ResumeKey = resumeKey;
                    peer.AtividadesDaSala = message.atividadesDaSala;
                    peer.MareAlta = message.suporteMareAlta;
                    peer.RondasUrbanas = message.rondasUrbanas;
                    peer.TemLojasExtras = message.temLojasExtras;
                    // Contas já existentes no ledger não contam como criação; teto generoso
                    // (30/min) só barra rajadas de identidades novas.
                    if (!contasVistasNaSessao.Contains(resumeKey) && !ledger.ContaExiste(resumeKey))
                    {
                        if (criacoesContaSala.Count >= MaxNovasContasSala)
                        {
                            RecusarEntrada(peer, "full");
                            break;
                        }
                        contasVistasNaSessao.Add(resumeKey);
                        criacoesContaSala.Add(now);
                    }
                    peer.Account = ledger.Get(resumeKey);
                    if (Campaign != null)
                        peer.Account.campaign = Campaign.PrepararProgresso(peer.Account.campaign);
                    peer.Bag.Replace(peer.Account.networkBag);
                    peer.Weapons = peer.Account.weapons;
                    peer.Challenge = null;
                    peer.Wire.PermitirEnvioCompacto(message.estadoCompactoKcp);
                    if (disconnected.TryGetValue(peer.ResumeKey, out var resume))
                    {
                        disconnected.Remove(peer.ResumeKey);
                        Peer saved = resume.State;
                        peer.Carga21 = saved.Carga21;
                        // Não retome um racha interrompido. Restaure o resultado já
                        // concluído, inclusive o recibo se a gravação ainda falhou.
                        if (saved.Racha is { Id: >= 0, Ativa: false })
                        {
                            peer.Racha = saved.Racha;
                            peer.ProximoRacha = saved.ProximoRacha;
                        }
                        peer.Pose = saved.Pose;
                        peer.Pose.visualSlot = ReservarVisual(peer, peer.Pose.visualSlot);
                        peer.Pose.name = SafeName(message.name);
                        peer.Pose.fashion = peer.Account.fashionEquipped;
                        peer.Pose.playing = false;
                        peer.Pose.revision++;
                        RestaurarEquipeDepoisDaQueda(peer, saved.UltimoMembroPublicoAoCair);
                        RestaurarConviteDepoisDaQueda(peer, saved, now);
                        RestaurarChegadaDoParkour(peer, saved, now);
                        ResetMotion(peer);
                        peer.BancoAoCair = saved.BancoAoCair;
                        peer.NextRoll = saved.NextRoll;
                        peer.Servico21 = saved.Servico21;
                        peer.ProximoServico21 = saved.ProximoServico21;
                        peer.ProximoConviteEquipe = saved.ProximoConviteEquipe;
                        peer.NextSquadPing = saved.NextSquadPing;
                        peer.NextChat = saved.NextChat;
                        peer.Travessia.ParkourReady = saved.Travessia.ParkourReady;
                        peer.RecoverAfter = saved.RecoverAfter;
                        peer.Stamina = saved.Stamina;
                        peer.SprintExhausted = saved.SprintExhausted;
                        peer.NextVehicleImpact = saved.NextVehicleImpact;
                        peer.Evidence = saved.Evidence;
                        peer.Weapons = saved.Weapons;
                        // A mochila já veio do livro do host: o espelho da conexão antiga
                        // pode ser anterior à última venda, entrega ou apreensão confirmada.
                        peer.HeldUntil = saved.HeldUntil;
                        RetomarPisoDaDupla(peer, now);
                        peer.ArrestAfter = saved.ArrestAfter;
                        peer.NextShot = saved.NextShot;
                        peer.Rastro = saved.Rastro;
                        peer.PursuitPeak = saved.PursuitPeak;
                        peer.SiegeStarted = saved.SiegeStarted;
                        peer.NextCrime = saved.NextCrime;
                        peer.NextCashPickup = saved.NextCashPickup;
                        peer.DoorUntil = 0;
                        peer.NextTreatment = saved.NextTreatment;
                        peer.NextPayroll = saved.NextPayroll;
                        peer.Pose.arrestProgress = 0;
                        peer.RespawnProtection = saved.RespawnProtection;
                        Array.Copy(saved.UsedRounds, peer.UsedRounds, peer.UsedRounds.Length);
                        Array.Copy(saved.ReloadEnds, peer.ReloadEnds, peer.ReloadEnds.Length);
                        peer.Ready = true;
                        peer.LastPose = now;
                        if (peer.Pose.police && CountPolice() > AllowedPolice(CountPlayers()))
                            SetRole(peer, false);
                        if (saved.SideJob?.Active == true)
                            SendSideJobNotice(peer, CostaSideJobs.Notice.InterruptedConnection, 0);
                        continue;
                    }

                    peer.Ready = true;
                    var id = ++nextIdentity;
                    Vector3 pontoDoConvite = default;
                    bool pediuEncontro = message.encontroDoConvite && mpsSession != null && !HostUsesChaosRounds;
                    bool encontrou = pediuEncontro && TentarEncontroComAnfitriao(out pontoDoConvite);
                    Vector3 position = encontrou ? pontoDoConvite : FindCriminalSpawn();
                    peer.Pose = new Avatar { id = id, visualSlot = ReservarVisual(peer, 0), name = SafeName(message.name), pos = position, yaw = 350,
                        revision = 1, fashion = peer.Account.fashionEquipped };
                    peer.LastPose = now;
                    if (pediuEncontro) SetNotice(peer, encontrou ? 86 : 87);
                }
                else
                {
                    if (message.type == "pose")
                    {
                        if (message.pose != null && message.pose.revision == peer.Pose.revision)
                            pendingPose = message;
                        continue;
                    }
                    if (pendingPose != null)
                    {
                        Handle(peer, pendingPose, now);
                        pendingPose = null;
                    }
                    Handle(peer, message, now);
                }
            }
            if (pendingPose != null && !peer.Wire.Closed)
                Handle(peer, pendingPose, now);
        }

        private void RememberDisconnected(Peer peer, float now)
        {
            FecharFugaSolo(peer, now);
            peer.Carga21?.Cancelar();
            RemoverGuinchos21(peer);
            if (fugaEmCurso is { } fuga && (fuga.Preso == peer || fuga.Parceiro == peer))
                FecharFugaPrisao(sucesso: false, avisar: true);
            InterromperRonda(peer.ResumeKey);
            if (peer.ResumeKey != null && campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var pendente))
                pendente.PedidoGrupo = 0;
            peer.UltimoMembroPublicoAoCair = UltimoMembroDeEquipePublica(peer);
            peer.ReservaFatia = default;
            peer.Wire = null;
            if (disconnected.Count >= ResumeLimit)
            {
                string oldest = null;
                float expires = float.PositiveInfinity;
                foreach (var entry in disconnected)
                    if (entry.Value.Expires < expires)
                    {
                        oldest = entry.Key;
                        expires = entry.Value.Expires;
                    }
                if (oldest != null)
                    disconnected.Remove(oldest);
            }
            disconnected[peer.ResumeKey] = (peer, now + ResumeLifetime);
        }

        private void Handle(Peer peer, Frame msg, float now)
        {
            if (msg == null || string.IsNullOrEmpty(msg.type)) return;
            Avatar avatar = peer.Pose;
            if (HandleCitizenCommand(peer, msg, now)) return;
            if (ComandoDePit(peer, msg, now)) return;
            if (ComandoDeEvento(peer, msg, now)) return;
            if (ComandoDeContrato(peer, msg, now)) return;
            if (msg.type == "ping")
            {
                peer.Snapshot.pong = msg.index;
                return;
            }
            if (ComandoGuinchoReal21(peer, msg, now) || ComandoCarga21(peer, msg, now) || ComandoServico21(peer, msg, now) ||
                ComandoDeRacha(peer, msg, now) || ComandoDeProva(peer, msg, now))
                return;
            if (ComandoDeBanda(peer, msg, now))
                return;
            if (ComandoMareAlta(peer, msg, now)) return;
            if (ProcessarBarco(peer, msg, now))
                return;
            if (ComandoNaufragio(peer, msg, now))
                return;
            if (ComandoSede(peer, msg, now))
                return;
            if (ComandoJogosBairro(peer, msg, now))
                return;
            if (msg.type is "comercio_3" or "comercio_4")
            {
                int acao = msg.type == "comercio_3" ? CostaComercio.Pastel : CostaComercio.Suco;
                // O índice é o saldo visto na compra, não um preço definido pelo cliente.
                // Valide local, pose e necessidade antes de gravar; só depois aplique o benefício.
                if (HostUsesChaosRounds || !PodeCompetir(peer, now) || avatar.vehicle >= 0 ||
                    avatar.rollPose >= 0 || avatar.sliding || now < peer.DoorUntil || now < peer.NextInteriorUse ||
                    CostaComercio.Perto(avatar.pos) != 0 || !Supported(avatar.pos) ||
                    !CostaComercio.PrecisaLanche(avatar.health, CostaEncounter.VidaPadrao, peer.Stamina, HarborRun.FullStamina) ||
                    !ledger.OperarComercio(peer.Account, 0, acao, msg.index, msg.comercio.proximoLanche))
                {
                    SetNotice(peer, 35);
                    return;
                }
                avatar.health = Mathf.Min(CostaEncounter.VidaPadrao, avatar.health + CostaComercio.VidaLanche(acao));
                peer.Stamina = HarborRun.FullStamina;
                peer.SprintExhausted = false;
                peer.StaminaRefill++;
                SetNotice(peer, 34);
                return;
            }
            if (msg.type is "comercio_0" or "comercio_1" or "comercio_2")
            {
                int local = CostaComercio.Perto(avatar.pos);
                if (!HostUsesChaosRounds && PodeCompetir(peer, now) && avatar.vehicle < 0 &&
                    now >= peer.DoorUntil && local >= 0 && local == msg.index && Supported(avatar.pos) &&
                    ledger.OperarComercio(peer.Account, local, msg.type[^1] - '0') && msg.type == "comercio_0")
                    RegistrarNoticia(2, avatar.name);
                return;
            }
            if (msg.type == "investigar")
            {
                if (!HostUsesChaosRounds && PodeCompetir(peer, now) && avatar.vehicle < 0 &&
                    now >= peer.DoorUntil && peer.Account != null && Supported(avatar.pos))
                {
                    var c = peer.Account.investigacao;
                    if (msg.index is >= 0 and < 16 && msg.index / 2 == c.caso * 4 + c.etapa &&
                        ledger.AvancarInvestigacao(peer.Account, msg.index & 1, avatar.pos) && c.etapa == 3)
                        RegistrarNoticia(3, avatar.name);
                }
                return;
            }
            if (!HostUsesChaosRounds && (HandleFootball(peer, msg, now) || peer.Football != null))
                return;
            if (HandleParkourRace(peer, msg, now) || HandleChaos(peer, msg, now))
                return;
            if (msg.type == "pose")
            {
                if (msg.pose != null && msg.pose.revision == avatar.revision &&
                    (avatar.playing || PoseRecebivel(msg.pose)))
                {
                    bool entrou = !avatar.playing && msg.pose.playing;
                    avatar.playing |= msg.pose.playing;
                    if (entrou && peer.BancoAoCair.CarroMaisUm != 0 && ConsumirRetomadaVeicular(peer, now))
                        return; // A primeira pose ainda é do lado de fora do carro.
                    if (!HostUsesChaosRounds && UpdatePose(peer, msg.pose, now) &&
                        peer.BancoAoCair.CarroMaisUm != 0 && !entrou && msg.pose.playing)
                        ConsumirRetomadaVeicular(peer, now);
                }
                return;
            }
            if (HostUsesChaosRounds && msg.type is not ("chat" or "outfit"))
                return;
            if (ReceberFugaSolo(peer, msg, now) || ReceberFugaPrisao(peer, msg, now)) return;
            if (msg.type == "golpe_iniciar")
            {
                IniciarGolpe(peer, msg.index, now);
                return;
            }
            if (msg.type == "golpe_acao")
            {
                ReceberAcaoDeGolpe(peer, msg, now);
                return;
            }
            if (msg.type == "squad_ping")
            {
                DistribuirSinal(peer, msg.index, now);
                return;
            }
            if (ComandoEncontro(peer, msg, now))
                return;
            if (ComandoPoliticaEsquadrao(peer, msg) || ComandoConviteEsquadrao(peer, msg, now))
                return;
            if (msg.type == "squad")
            {
                ChangeSquad(peer, msg.index);
                return;
            }
            if (msg.type == "side_job_cancel")
            {
                peer.SideJob?.Cancel();
                return;
            }
            if (msg.type == "equip")
            {
                if (msg.equipSequence <= peer.Snapshot.equipSequence)
                    return;
                if (now >= peer.HeldUntil && now >= peer.DoorUntil && avatar.equipped != msg.index &&
                    (msg.index == -1 ? avatar.playing : CanEquip(peer, msg.index)))
                {
                    int anterior = avatar.equipped;
                    if (PodeRecarregar(anterior))
                        ConcluirRecarga(peer, anterior, now);
                    CancelarRecarga(peer);
                    avatar.equipped = msg.index;
                }
                peer.Snapshot.equipSequence = msg.equipSequence;
                return;
            }

            if ((now < peer.HeldUntil || now < peer.DoorUntil || avatar.ejetado) && msg.type != "outfit")
                return;

            if (!avatar.playing && msg.type != "police" && msg.type != "outfit")
                return;

            if ((avatar.lift >= 0 && msg.type is not ("outfit" or "police")) ||
                (avatar.seat >= 0 && msg.type is not ("interior" or "outfit" or "police")))
                return;

            switch (msg.type)
            {
                case "fashion_buy":
                case "fashion_equip":
                    HandleFashion(peer, msg);
                    break;
                case "interior":
                    UseInterior(peer, msg.index, now);
                    break;
                case "police":
                    if (avatar.police)
                    {
                        SetRole(peer, false);
                    }
                    else if (avatar.wantedLevel > 0 || peer.Bag.Count > 0)
                    {
                        SetNotice(peer, 12);
                    }
                    else if (CountPolice() >= AllowedPolice(CountPlayers()))
                    {
                        SetNotice(peer, 1);
                    }
                    else
                    {
                        SetRole(peer, true);
                    }
                    break;
                case "outfit":
                    avatar.outfit = Mathf.Clamp(msg.index, 0, 242);
                    break;
                case "campaign":
                    ReceiveCampaign(peer,msg);
                    break;
                case "campaign_authority":
                    ReceiveCampaignAuthority(peer, msg);
                    break;
                case "reparar_fluxo":
                    RepararCarroDoFluxo(peer, msg);
                    break;
                case "workshop":
                    ReceiveWorkshop(peer,msg);
                    break;
                case "pay_n_spray":
                    ReceivePayNSpray(peer, msg);
                    break;
                case "workshop_extra":
                    ReceiveWorkshopExtra(peer, msg);
                    break;
                case "chop_deliver":
                    ReceiveChopDeliver(peer, msg);
                    break;
                case "empire_action":
                    ReceiveEmpireAction(peer, msg);
                    break;
                case "phone_service":
                    ReceivePhoneService(peer, msg, now);
                    break;
                case "trunk_swap":
                    ReceiveTrunkSwap(peer, msg);
                    break;
                case "motel_rest":
                    ReceiveMotelRest(peer, msg);
                    break;
                case "surrender":
                    ReceiveSurrender(peer, msg);
                    break;
                case "armored_loot":
                    ReceiveArmoredLoot(peer, msg);
                    break;
                case "cash_pickup":
                    // Legado carregava apenas valor escolhido pelo cliente, nunca prova de saque.
                    SetNotice(peer, 37);
                    break;
                case "cash_token":
                    ReceberTokenDeDinheiro(peer, msg, now);
                    break;
                case "side_job_start":
                    StartSideJob(peer, now);
                    break;
                case "bank":
                    ReceiveBank(peer,msg);
                    break;
                case "dealer":
                    ReceiveDealer(peer, msg);
                    break;
                case "garage":
                    ReceiveGarageSummon(peer, msg, now);
                    break;
                case "servico_veicular":
                    ReceberServicoVeicular(peer, msg, now);
                    break;
                case "vault":
                    ReceiveCollectVault(peer, msg);
                    break;
                case "chat":
                    if (now >= peer.NextChat && !string.IsNullOrWhiteSpace(msg.chatText))
                    {
                        peer.NextChat = now + 0.55f;
                        string clean = msg.chatText.Replace('\r', ' ').Replace('\n', ' ').Trim();
                        if (clean.Length > 110) clean = clean.Substring(0, 110);
                        if (clean.Length > 0)
                        {
                            string packet = JsonUtility.ToJson(new TextoDaSala
                            {
                                name = peer.Pose.name, id = peer.Pose.id, chatText = clean
                            });
                            foreach (Peer recipient in peers)
                                if (recipient.Ready && (recipient.Pose.pos - peer.Pose.pos).sqrMagnitude <= 60f * 60f)
                                    recipient.Wire?.Send(packet);
                        }
                    }
                    break;
                case "crew":
                    UseCrew(peer, msg.index, now);
                    break;
                case "golpe_usar":
                    InteragirGolpe(peer, now);
                    break;
                case "projeto_usar":
                    InteragirProjeto(peer, now);
                    break;
                case "dupla_entrar":
                    InscreverNaDupla(peer, msg.index, now);
                    break;
                case "dupla_acao":
                    AcaoDaDupla(peer, msg, now);
                    break;
                case "entrega_orla":
                    InteragirEntregaOrla(peer, msg, now);
                    break;
                case "loot":
                    StartRobbery(peer, msg.index, now);
                    break;
                case "sell":
                    if (!avatar.police && avatar.vehicle < 0 && AtVendor(avatar.pos) &&
                        peer.Account != null && msg.transaction > peer.Account.serial &&
                        msg.index >= -1 && msg.index < CostaBag.Catalog.Length)
                    {
                        if (!ledger.VenderSaque(peer.Account, msg.index, msg.transaction,
                            ParceiroNaVenda(peer), BonusDaFuga(peer, msg.index)))
                        {
                            SetNotice(peer, ledger.BankWritePending ? 41 : 37);
                            break;
                        }
                        peer.Bag.Replace(peer.Account.networkBag);
                        BeginGesture(peer, HarborCharacter.Gesture.Reach, now);
                        SetNotice(peer, 7);
                        FinishGetaway(peer, msg.index, now);
                    }
                    break;
                case "buy":
                    if (!avatar.police && avatar.vehicle < 0 && Near(avatar.pos, CostaCity.GunCounter, 2.35f)
                        && msg.index >= 0 && msg.index < CostaJobs.WeaponPrices.Length
                        && (peer.Weapons & (1 << msg.index)) == 0 && Purchase(peer,CostaJobs.WeaponPrices[msg.index],msg.index))
                    {
                        peer.Weapons |= 1 << msg.index;
                        SetNotice(peer, 8);
                    }
                    break;
                case "fire":
                    if (CanEquip(peer, msg.index) && avatar.equipped == msg.index
                        && now + 0.025f >= peer.NextShot && UpdatePose(peer, msg.pose, now, forShot: true))
                        Fire(peer, msg.index, msg.direction, now, msg.option);
                    break;
                case "reload":
                    if (!avatar.sliding && avatar.rollPose < 0f && PodeRecarregar(msg.index) &&
                        CanEquip(peer, msg.index) && avatar.equipped == msg.index)
                    {
                        ConcluirRecarga(peer, msg.index, now);
                        if (peer.UsedRounds[msg.index] > 0)
                        {
                            var rules = HarborArsenal.ShotRules(msg.index);
                            float duracao = rules.reload * (peer.UsedRounds[msg.index] < rules.magazine ? 0.72f : 1f);
                            if (CostaTempoRecarga.Iniciar(ref peer.ReloadEnds[msg.index], now, duracao))
                                peer.ReloadDurations[msg.index] = duracao;
                        }
                    }
                    break;
                case "arrest":
                    BeginArrest(peer, msg.index, now);
                    break;
                case "tomar":
                case "enter":
                case "garagem_carona":
                    peer.BancoAoCair = default; // Uma entrada manual substitui a retomada pendente.
                    if (avatar.vehicle < 0 && msg.index >= 0 && msg.index < hostCars.Length && !EstaRebocado21(msg.index))
                    {
                        Vehicle car = hostCars[msg.index];
                        CostaVehicle vehicle = sceneVehicles[msg.index];
                        bool tomar = msg.type == "tomar";
                        if (tomar != EmCirculacao(msg.index)) break;
                        if (tomar)
                        {
                            var fluxo = traffic.Cars?[msg.index - CostaVehicle.NetworkGarageSize];
                            if (HostUsesChaosRounds || avatar.police || avatar.mergulhando || avatar.health <= 0 ||
                                avatar.sliding || avatar.parkour != CostaParkour.Move.None || car.driver != 0 ||
                                car.corrida != null || vehicle.Wrecked || vehicle.FuelBurning || fluxo == null ||
                                fluxo.retirado || fluxo.oculto || !vehicle.Root.gameObject.activeSelf ||
                                !Finite(fluxo.speed) || Mathf.Abs(fluxo.speed) >= 2.2f ||
                                !Near(fluxo.position, avatar.pos, 3.25f) || OcupadoPorPessoa(msg.index))
                                break;
                            car.pos = fluxo.position;
                            car.yaw = fluxo.yaw;
                            car.speed = fluxo.speed;
                        }
                        bool carona = msg.type == "garagem_carona";
                        if (carona && (!avatar.playing || car.driver == 0 || car.driver != msg.amount || car.driver == avatar.id))
                            break;
                        int freeSeat = car.driver == 0 ? 0 : FindFreePassengerSeat(msg.index, vehicle.SeatCount);
                        if (freeSeat >= (carona ? 1 : 0) && !car.wrecked && !car.fuelBurning &&
                            car.corrida?.transicao is not > 0f &&
                            now >= doorBusyUntil[msg.index] && Mathf.Abs(car.speed) < 3f
                            && Mathf.Abs(car.chaosVerticalSpeed) < .01f && car.pos.y < .15f
                            && !avatar.crouched && avatar.rollPose < 0 && Supported(avatar.pos)
                            && Near(car.pos, avatar.pos, 4f)
                            && vehicle.TryBoard(avatar.pos, car.pos, Quaternion.Euler(0, car.yaw, 0), out int side, out Vector3 step))
                        {
                            if (tomar)
                            {
                                if (side != -1 || Vector3.Dot(avatar.pos - car.pos,
                                    Quaternion.Euler(0, car.yaw, 0) * Vector3.right) >= 0) break;
                                int slot = msg.index - CostaVehicle.NetworkGarageSize;
                                var fluxo = traffic.Cars[slot];
                                car.frontDamage = fluxo.frente;
                                car.rearDamage = fluxo.tras;
                                traffic.Transferir(slot);
                                if (vehicle.SetAuthoritativePose(car.pos, car.yaw)) Physics.SyncTransforms();
                            }
                            if (freeSeat == 0)
                            {
                                car.driver = avatar.id;
                                car.GeracaoDeUso++;
                                if (msg.index < CostaVehicle.NetworkGarageSize && !car.TuneChosen && sceneVehicles[msg.index].Customizable && peer.Account.mods[msg.index] != 0)
                                {
                                    car.tune = peer.Account.mods[msg.index];
                                    car.TuneChosen = true;
                                    sceneVehicles[msg.index].ApplyBuild(car.tune);
                                }
                                if (msg.index < CostaVehicle.NetworkGarageSize && peer.Account.vehicleExtras != null &&
                                    msg.index < peer.Account.vehicleExtras.Length && peer.Account.vehicleExtras[msg.index] != 0)
                                {
                                    car.extrasMask = peer.Account.vehicleExtras[msg.index];
                                    sceneVehicles[msg.index].ApplyExtras(car.extrasMask);
                                }
                                car.speed = 0;
                            }
                            avatar.vehicle = msg.index;
                            avatar.seatIndex = freeSeat;
                            StartDoorMotion(peer, msg.index, side, avatar.pos, step, car, now, CostaVehicleMotion.EnterTime + (tomar ? CostaVehicleMotion.Retirada : 0f));
                            avatar.pos = car.pos;
                        }
                    }
                    break;
                case "seat":
                    if (avatar.vehicle >= 0 && avatar.vehicle < hostCars.Length)
                    {
                        int vIdx = avatar.vehicle;
                        Vehicle car = hostCars[vIdx];
                        int seatCount = sceneVehicles[vIdx].SeatCount;
                        for (int step = 1; step < seatCount; step++)
                        {
                            int candidate = (avatar.seatIndex + step) % seatCount;
                            if (!SeatOccupied(vIdx, candidate))
                            {
                                if (avatar.seatIndex == 0 && car.driver == avatar.id)
                                    car.driver = 0;
                                avatar.seatIndex = candidate;
                                if (candidate == 0)
                                {
                                    car.driver = avatar.id;
                                    car.GeracaoDeUso++;
                                }
                                avatar.revision++;
                                break;
                            }
                        }
                    }
                    break;
                case "exit":
                    peer.BancoAoCair = default;
                    if (avatar.vehicle >= 0)
                    {
                        Vehicle car = hostCars[avatar.vehicle];
                        CostaVehicle vehicle = sceneVehicles[avatar.vehicle];
                        if (car.corrida?.transicao is not > 0f && Mathf.Abs(car.chaosVerticalSpeed) < .01f && car.pos.y < .15f &&
                            vehicle.TryExit(car.pos, Quaternion.Euler(0, car.yaw, 0), msg.index, out Vector3 exit)
                            && ValidPoint(exit))
                        {
                            int index = avatar.vehicle;
                            ReleaseVehicle(peer);
                            StartDoorMotion(peer, index, msg.index, exit, exit, car, now, CostaVehicleMotion.ExitTime);
                            avatar.pos = exit;
                            avatar.yaw = car.yaw;
                        }
                    }
                    break;
            }
        }

        private void StartRobbery(Peer peer, int site, float now)
        {
            if (site < 0 || site >= robbers.Length || site >= CostaRobberies.LegacySites && !peer.TemLojasExtras || now < restock[site]
                || robbers[site] != null || crews[site] != null || CrewIndex(peer) >= 0 || TemGolpeAtivo(peer.ResumeKey) || !CanCollect(peer, site, now))
                return;
            var local = CostaRobberies.Sites[site];
            if (local.Casual && local.DoJogador(peer.Account.comercio)) return;
            if (local.Casual && !local.Aberta(WorldHour))
            {
                SetNotice(peer, 1067);
                return;
            }
            if (!peer.Bag.CanLoot(site))
            {
                SetNotice(peer, 6);
                return;
            }
            robbers[site] = peer;
            crews[site] = new Crew { Collector = peer, CollectorKey = peer.ResumeKey,
                Run = Guid.NewGuid().ToString("N"), AlarmAt = now + PreparationTime };
            robberyEnds[site] = now + PreparationTime + (local.Casual ? local.SegundosDeColeta : Vulnerable(site) ? 4.5f : RobberyDuration);
            SetNotice(peer, 22);
        }

        private static bool CanCollect(Peer peer, int site, float now) =>
            !peer.Pose.police && peer.Pose.playing && peer.Pose.health > 0 && peer.Pose.vehicle < 0
            && peer.Pose.seat < 0 && peer.Pose.lift < 0 && !peer.Pose.ejetado
            && peer.Pose.rollPose < 0 && !peer.Pose.sliding && now >= peer.HeldUntil && now >= peer.DoorUntil
            && Near(peer.Pose.pos, CostaRobberies.Sites[site].Point, 2.55f);

        private bool RobberyAlarm(int site, float now) => robbers[site] != null && now >= crews[site].AlarmAt;

        private void TickRobberies(float now)
        {
            for (int i = 0; i < robbers.Length; i++)
            {
                Peer collector = robbers[i];
                if (collector == null)
                    continue;
                if (crews[i]?.PauseSince > 0f) continue;
                if (!peers.Contains(collector) || !CanCollect(collector, i, now))
                {
                    robbers[i] = null;
                    crews[i] = null;
                    if (peers.Contains(collector))
                        SetNotice(collector, 14);
                    continue;
                }
                Crew crew = crews[i];
                if (!CrewAvailable(crew.Lookout, now))
                    crew.Lookout = null;
                if (!CrewAvailable(crew.Driver, now))
                    crew.Driver = null;
                if (now < crew.AlarmAt)
                    continue;
                if (!crew.AlarmSent)
                {
                    crew.AlarmSent = true;
                    SetNotice(collector, 13);
                }
                float assist = LookoutInPlace(crew, i, now) ? 2 : 0;
                if (now < robberyEnds[i] - assist || now < crew.TentarGravacaoEm || ledger.BankWritePending)
                    continue;
                robbers[i] = null;
                if (!collector.Bag.CanLoot(i))
                {
                    crews[i] = null;
                    SetNotice(collector, 6);
                    continue;
                }
                if (!ledger.RecolherSaque(collector.Account, i))
                {
                    // Disco indisponível: não serializar o livro inteiro a cada quadro.
                    crew.TentarGravacaoEm = now + 1f;
                    robbers[i] = collector;
                    continue;
                }
                collector.Bag.Replace(collector.Account.networkBag);
                StartGetaway(i, now);
                restock[i] = now + (CostaRobberies.Sites[i].Casual ? CostaRobberies.Sites[i].Reposicao : 90f);
                if (Vulnerable(i))
                    EndOpportunity(now);
                RaiseHeat(collector, now, false);
                BeginGesture(collector, HarborCharacter.Gesture.PickUp, now, CostaRobberies.PickupTarget(i));
                SetNotice(collector, 5);
            }
        }

        private void TickInteriors(float now, float delta)
        {
            if (interiors == null)
                return;
            float hour = WorldHour;
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing)
                    interiors.ObserveDoor(peer.Pose.pos, now, hour);
            interiors.Step(now, delta);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Pose.lift < 0)
                    continue;
                Avatar avatar = peer.Pose;
                avatar.pos.y = interiors.Height(avatar.lift);
                if (interiors.Moving(avatar.lift))
                    continue;
                avatar.lift = -1;
                ResetMotion(peer);
                peer.LastPose = now;
                avatar.revision++;
            }
            interiors.Present(delta,true,InteriorEffects,InteriorListener);
        }

        private void UseInterior(Peer peer, int key, float now)
        {
            Avatar avatar = peer.Pose;
            if (interiors == null || avatar.vehicle >= 0 || avatar.rollPose >= 0 || avatar.sliding
                || avatar.lift >= 0 || now < peer.NextInteriorUse || avatar.seat < 0 && !Supported(avatar.pos))
                return;
            if (avatar.ejetado) return;
            if (CostaInteriors.ElevadorDoEscritorio(key) &&
                CostaInteriors.SemEnergiaNaExtracao(Campaign?.Current(peer.Account?.campaign), GetCampaignAuthority(peer)?.Execution.Data.stage ?? -1))
            {
                SetNotice(peer, 83);
                return;
            }
            if (avatar.seat < 0 && (key & 7) == (int)CostaInteriors.Action.Sit)
                foreach (Peer occupant in peers)
                    if (occupant != peer && occupant.Ready && occupant.Pose.seat == key)
                        return;
            peer.NextInteriorUse = now + .32f;
            int previousSeat = avatar.seat;
            bool accepted = interiors.Use(key,now,WorldHour,ref avatar.pos,ref avatar.seat,out var action,out int notice);
            if (notice > 0)
                SetNotice(peer, notice);
            if (!accepted)
                return;

            if (action == CostaInteriors.Action.Sit && avatar.seat != previousSeat)
            {
                ResetMotion(peer);
                avatar.standing = avatar.seat < 0;
                if (avatar.seat >= 0)
                    avatar.yaw = 180;
                avatar.revision++;
            }
            else if (action is CostaInteriors.Action.Travel or CostaInteriors.Action.Call)
            {
                int building = CostaInteriors.BuildingOf(key);
                foreach (Peer rider in peers)
                {
                    if (!rider.Ready || !rider.Pose.playing || rider.Pose.vehicle >= 0
                        || rider.Pose.seat >= 0 || !interiors.Boarded(building,rider.Pose.pos))
                        continue;
                    ResetMotion(rider);
                    rider.Pose.lift = building;
                    rider.Pose.revision++;
                }
            }
            else if (action == CostaInteriors.Action.Service)
            {
                if (now < peer.NextTreatment)
                {
                    SetNotice(peer,35);
                    return;
                }
                peer.NextTreatment = now + 35;
                bool hospital = CostaInteriorPlan.All[CostaInteriors.BuildingOf(key)].Purpose == CostaInteriorPlan.Use.Hospital;
                avatar.health = Mathf.Min(CostaEncounter.VidaPadrao, avatar.health+(hospital ? 65 : 12));
                peer.Stamina = HarborRun.FullStamina;
                peer.SprintExhausted = false;
                peer.StaminaRefill++;
                SetNotice(peer,34);
            }
        }

        private bool OcupadoPorPessoa(int indice)
        {
            foreach (var presente in peers)
                if (presente.Ready && presente.Pose != null && (presente.Pose.vehicle == indice ||
                    presente.Pose.doorCar == indice && presente.DoorUntil > Time.realtimeSinceStartup)) return true;
            return false;
        }

        private void StartDoorMotion(Peer peer, int index, int side, Vector3 start, Vector3 step,
            Vehicle car, float now, float duration)
        {
            ResetMotion(peer);
            peer.DoorUntil = doorBusyUntil[index] = now + duration;
            peer.LastPose = peer.DoorUntil;
            Avatar avatar = peer.Pose;
            avatar.doorCar = index;
            avatar.doorSide = side;
            avatar.doorStart = start;
            avatar.doorStep = step;
            avatar.doorCenter = car.pos;
            avatar.doorYaw = car.yaw;
            avatar.standing = false;
            avatar.revision++;
        }

        private static bool ManobraConhecida(CostaParkour.Move tipo) =>
            tipo is CostaParkour.Move.None or CostaParkour.Move.Mantle or CostaParkour.Move.WallRun or
                CostaParkour.Move.WallKick or CostaParkour.Move.WallClimb || CostaParkour.Impulso(tipo);

        // A primeira amostra pode ativar a presença e consumir uma retomada. Filtre
        // antes dessa transição, inclusive os campos usados só em alguns movimentos.
        private static bool PoseRecebivel(Avatar pose) =>
            pose != null && PosicaoFinita(pose.pos) && Finite(pose.yaw) && Finite(pose.aimPitch) &&
            Finite(pose.bikeLean) && pose.jumpPose is >= -1f and <= 1f && pose.rollPose is >= -1f and <= 1f &&
            (pose.parkour == CostaParkour.Move.None ||
                (ManobraConhecida(pose.parkour) &&
                 (pose.parkour != CostaParkour.Move.Grapple || pose.ganchoVeiculo >= -1 &&
                    FiniteDirection(pose.ganchoEncaixe, 4f)) &&
                 pose.parkourProgress is >= 0f and <= 1f && PosicaoFinita(pose.parkourPoint) &&
                 PosicaoFinita(pose.parkourStart) && FiniteDirection(pose.parkourDirection)));

        // O movimento anexado a uma ação compartilha a mesma porta do host;
        // só a cadência nominal de envio pode ser menor para a ação imediata.
        private static bool PodeAplicarPose(Peer peer, float now) =>
            Finite(now) && now >= peer.LastPose && now >= peer.DoorUntil && PodeCompetir(peer, now);

        private bool UpdatePose(Peer peer, Avatar pose, float now, bool forShot = false)
        {
            if (peer.Pose.ejetado || !PodeAplicarPose(peer, now) || !PoseRecebivel(pose) || pose.revision != peer.Pose.revision ||
                !ValidPoint(pose.pos) || (!forShot && now - peer.LastPose < 0.035f))
                return false;

            Avatar avatar = peer.Pose;
            float previousAt = peer.LastPose;
            Vector3 previous = avatar.pos;
            float acceptedYaw = CostaQuadrosDaSessao.NormalizarRumo(pose.yaw);
            float elapsed = Mathf.Clamp(now - previousAt, 0f, 0.65f);
            // O piso de 0,05 fica só no divisor de velocidade; folgas de
            // distância/velocidade usam o tempo real entre as poses.
            float elapsedClamped = Mathf.Clamp(Mathf.Max(0.05f, now - previousAt), 0.05f, 0.65f);
            Vector3 movement = pose.pos - previous;
            float distance = movement.magnitude;
            bool moving = distance > 0.002f;
            float acceptedSpeed = 0;
            int fallDamage = 0;
            bool supported = false;
            Vector3 acceptedPoint = pose.pos;
            if (avatar.vehicle < 0)
            {
                float planar = new Vector2(movement.x, movement.z).magnitude;
                if (RacerBlocked(peer, pose.pos))
                {
                    CorrectPose(peer, now);
                    return false;
                }
                supported = Supported(pose.pos);
                bool reportsRoll = pose.rollPose >= 0f && !pose.crouched && !pose.sliding
                    && pose.parkour == CostaParkour.Move.None;
                bool startsRoll = reportsRoll && !peer.ReportedRoll && now >= peer.NextRoll
                    && !avatar.sliding && peer.Stamina >= CostaRoll.Cost - .05f &&
                    (Supported(avatar.pos) || supported && peer.AirborneSince >= 0);
                bool rolling = reportsRoll && (startsRoll || CostaRoll.AuthorizedWindow(now, peer.RollUntil));
                if (!rolling)
                    pose.rollPose = -1;
                float sprintSpeed = HarborArsenal.SprintSpeed(avatar.equipped);
                Vector3 slideDirection = avatar.sliding ? peer.SlideDirection
                    : pose.sliding ? peer.SprintVelocity.normalized : Vector3.zero;
                bool followsSlide = planar < .06f || Vector3.Dot(movement, slideDirection) >= planar * .52f;
                float slideAge = now - peer.SlideStarted;
                bool requestsSlide = pose.sliding && pose.crouched && !reportsRoll && !pose.aiming &&
                    !pose.running && pose.parkour == CostaParkour.Move.None && followsSlide;
                bool startsSlide = requestsSlide && !avatar.sliding && avatar.running && !avatar.aiming && supported &&
                    peer.AirborneSince < 0f && now >= peer.NextRoll && now >= peer.RollUntil &&
                    peer.Stamina >= CostaSlide.Cost && peer.SprintVelocity.sqrMagnitude >= sprintSpeed * sprintSpeed * .55f * .55f;
                bool slideWindow = avatar.sliding && slideAge < CostaSlide.Duration + CostaSlide.PacketGrace;
                pose.sliding = startsSlide || requestsSlide && slideWindow && (supported || peer.AirborneSince < 0f);
                // O deslocamento aceito é a evidência de movimento. Uma ação no
                // mesmo tick não deve apagar a passada que o host acabou de aceitar.
                bool emPasso = planar > .30f * elapsedClamped || rolling ||
                    (elapsed < .035f && avatar.moving);
                bool allowedSprint = pose.running && emPasso && !pose.aiming && !rolling &&
                    !pose.crouched && !pose.sliding && pose.parkour == CostaParkour.Move.None &&
                    !peer.SprintExhausted && peer.Stamina > 0;
                float speed = Mathf.Max(FootSpeed(avatar, avatar.running && !peer.SprintExhausted, avatar.equipped),
                    FootSpeed(pose, allowedSprint, avatar.equipped));
                if (rolling || avatar.rollPose >= 0f && now - elapsed < peer.RollUntil)
                {
                    // Only approved rolls use the faster speed. Account for the part of a packet
                    // that covers earlier frames, using the authoritative window as the clock.
                    float age = now - (peer.RollUntil - CostaRoll.Duration - CostaRoll.PacketGrace);
                    float phase = startsRoll ? 0f : (age - elapsed - CostaRoll.PacketGrace) / CostaRoll.Duration;
                    speed = Mathf.Max(speed, CostaRoll.Speed(phase, online: true));
                }
                if (startsSlide || slideWindow && followsSlide)
                {
                    // The displacement can include frames from before this packet arrived.
                    float progress = startsSlide ? 0f : (slideAge - elapsed - .08f) / CostaSlide.Duration;
                    speed = Mathf.Max(speed, CostaSlide.Speed(CostaSlide.EntrySpeed(sprintSpeed), progress));
                }
                var travessia = peer.Travessia;
                if (!ValidateParkour(peer, pose, now, elapsed, supported, ref travessia, out float traversalSpeed))
                {
                    CorrectPose(peer, now);
                    return false;
                }
                speed = Mathf.Max(speed, traversalSpeed);
                float slack = Mathf.Min(1.6f, peer.TravelSlack + elapsed * speed - planar);
                if (slack < 0 || traversalSpeed == 0 &&
                    (!ValidFootHeight(in travessia, previous.y, pose.pos.y, now, elapsed, supported)
                    || MovementBlocked(avatar, pose, movement, distance)))
                {
                    if (distance > 8f || ++peer.ViolationStreak >= 3)
                        CorrectPose(peer, now);
                    return false;
                }
                peer.ViolationStreak = 0;

                if (CostaParkour.Impulso(pose.parkour) && peer.Travessia.ParkourLast != pose.parkour)
                {
                    peer.Stamina = Mathf.Max(0, peer.Stamina - CostaParkour.Custo(pose.parkour));
                    peer.RecoverAfter = now + .75f;
                }
                peer.Travessia = travessia;
                peer.TravelSlack = slack;
                peer.ReportedRoll = reportsRoll;
                peer.SprintVelocity = allowedSprint && supported ? new Vector3(movement.x, 0f, movement.z) / elapsedClamped : Vector3.zero;
                if (startsSlide)
                {
                    peer.SlideStarted = now;
                    peer.SlideDirection = slideDirection;
                    peer.NextRoll = now + CostaSlide.Cooldown;
                    peer.Stamina = Mathf.Max(0, peer.Stamina - CostaSlide.Cost);
                    peer.RecoverAfter = now + .75f;
                }
                if (startsRoll)
                {
                    peer.RollUntil = now + CostaRoll.Duration + CostaRoll.PacketGrace;
                    peer.NextRoll = now + CostaRoll.Cooldown;
                    peer.Stamina = Mathf.Max(0f, peer.Stamina - CostaRoll.Cost);
                    peer.RecoverAfter = now + 0.75f;
                }
                if (!pose.running)
                    peer.SprintExhausted = false;
                if (supported)
                {
                    if (peer.AirborneSince >= 0)
                    {
                        float fall = peer.Travessia.FallPeak - pose.pos.y;
                        peer.LandingSeverity = HarborCharacter.FallSeverity(fall) * (rolling ? .4f : 1f);
                        peer.LandedAt = now;
                        fallDamage = CostaParkour.FallDamage(fall, rolling);
                    }
                    peer.Travessia.AirborneSince = -1;
                }
                else if (peer.AirborneSince < 0)
                {
                    peer.Travessia.AirborneSince = now - elapsed;
                    peer.Travessia.TakeoffHeight = avatar.pos.y;
                    peer.Travessia.FallPeak = Mathf.Max(avatar.pos.y, pose.pos.y);
                }
                else
                    peer.Travessia.FallPeak = Mathf.Max(peer.Travessia.FallPeak, pose.pos.y);
                // Um quadro de frenagem ainda pode incluir corrida do intervalo
                // anterior. Cobrar só o trecho acima do passo, sem cobrar rolamentos.
                float corrida = TempoDeCorrida(avatar, pose, allowedSprint, supported,
                    rolling || startsSlide || slideWindow || traversalSpeed > 0f, planar, elapsed);
                if (corrida > 0f)
                {
                    peer.Stamina = Mathf.Max(0, peer.Stamina - corrida);
                    peer.SprintExhausted = peer.Stamina == 0;
                    peer.RecoverAfter = now + 0.75f;
                }
                else if (now >= peer.RecoverAfter)
                    peer.Stamina = Mathf.Min(HarborRun.FullStamina, peer.Stamina + elapsed * 0.85f);

                avatar.moving = emPasso;
                avatar.running = allowedSprint;
                avatar.standing = supported && !pose.crouched && pose.rollPose < 0;
            }
            else
            {
                Vehicle car = hostCars[avatar.vehicle];
                if (avatar.seatIndex > 0 || car.driver != avatar.id)
                {
                    peer.LastPose = now;
                    avatar.pos = car.pos;
                    avatar.yaw = acceptedYaw;
                    avatar.aiming = pose.aiming;
                    avatar.aimPitch = Finite(pose.aimPitch) ? Mathf.Clamp(pose.aimPitch, -25f, 55f) : 0;
                    avatar.running = avatar.standing = avatar.crouched = avatar.moving = false;
                    return true;
                }
                CostaVehicle rules = sceneVehicles[avatar.vehicle];
                AtualizarDonoDaCondicao(peer, avatar.vehicle, car);
                var condicao = UsaCondicaoVeicular(peer, avatar.vehicle) ? car.CondicaoVeicular : default;
                float speed = CostaVehicle.DecodeSpeed(pose.held);
                bool unlimited = HostChaosRule == CostaChaosRule.InfiniteNitro;
                bool bouncing = HostChaosRule == CostaChaosRule.BouncyCars;
                bool boosting = pose.boosting && condicao.TemNitro && car.tireMask == 0 && !car.wrecked && speed > 0 && (unlimited ||
                    rules.HasNitro && car.nitroCharge > (car.nitroActive ? 0 : CostaVehicle.NitroThreshold));
                if (bouncing || !HostUsesChaosRounds)
                    acceptedPoint.y = car.pos.y;
                if (!HostUsesChaosRounds && Mathf.Abs(car.capotamento) >= 120f)
                {
                    if (pose.pedirDesvirar && !car.fuelBurning && !car.wrecked && Mathf.Abs(car.speed) < 1f)
                        car.capotamento = car.sentidoTombo = car.tempoCapotado = 0f;
                    else
                    {
                        peer.LastPose = now;
                        avatar.pos = car.pos;
                        return true;
                    }
                }
                float maximum = rules.LimiteDosPneus(car.tireMask) * condicao.Velocidade * (boosting ? CostaVehicle.NitroSpeedMultiplier : 1f);
                float acceleration = Mathf.Sign(speed) != Mathf.Sign(car.speed) ? rules.BrakePower
                    : rules.Acceleration * CostaVehicle.TracaoDanificada(car.tireMask) * condicao.Motor * (boosting ? CostaVehicle.NitroAccelerationMultiplier : 1f);
                float speedLimit = car.tireMask == 0 && !boosting && car.speed > maximum
                    ? Mathf.Max(maximum, car.speed - 3.5f * elapsed)
                    : Mathf.Min(maximum, Mathf.Abs(car.speed) + acceleration * elapsed + 0.45f);
                float turn = Mathf.Abs(Mathf.DeltaAngle(car.yaw, acceptedYaw));
                float travel = Mathf.Max(Mathf.Abs(car.speed), Mathf.Abs(speed)) * elapsed;
                Vector3 displacement = acceptedPoint - car.pos;
                distance = displacement.magnitude;
                moving = distance > 0.002f;
                if (CostaVehicle.PlanarVehicleDistance(displacement) <= .002f)
                    acceptedYaw = car.yaw;
                float slack = Mathf.Min(2.2f, peer.TravelSlack + travel - distance);
                int encodedLimit = CostaVehicle.EncodeSpeed(speedLimit);
                float folgaPit = CostaPerseguicaoRegras.FolgaDeGiroRede(peer.PitRestante, peer.PitGiro, elapsed);
                bool yawValido = rules.ValidTravelYaw(Mathf.Max(0f, turn - folgaPit), displacement, elapsed);
                if (HostUsesChaosRounds && !bouncing && Mathf.Abs(pose.pos.y) > 0.45f || pose.held < -CostaVehicle.EncodeSpeed(rules.ReverseSpeed)
                    || pose.held < -encodedLimit || pose.held > encodedLimit || !yawValido || slack < 0)
                {
                    if (distance > 12f || ++peer.ViolationStreak >= 3)
                        CorrectPose(peer, now);
                    return false;
                }
                if ((moving || turn > .02f) && !rules.ValidNetworkTravel(car.pos, car.yaw, acceptedPoint,
                    acceptedYaw, car.speed, speed, allowLateralSlide: peer.PitRestante > 0f))
                {
                    // Mantenha a última pose segura. Um salto de rede não deve
                    // deixar o condutor prevendo movimento através da parede.
                    var q = Quaternion.Euler(0, car.yaw, 0);
                    Vector3 rumo = q * Vector3.forward * Mathf.Sign(car.speed);
                    float alcance = Mathf.Min(distance, Mathf.Abs(car.speed) * elapsed);
                    if (alcance > 0f && Vector3.Dot(displacement, rumo) > 0 &&
                        rules.SimulatedTravel(car.pos, q, rumo, alcance, out var hit) < alcance && hit.collider != null)
                        ContatoFisico(avatar.vehicle, rumo * Mathf.Abs(car.speed), hit, now);
                    CorrectPose(peer, now);
                    return false;
                }
                if (peer.PitRestante > 0f)
                    peer.PitRestante = Mathf.Max(0f, peer.PitRestante - elapsed);
                peer.ViolationStreak = 0;
                peer.TravelSlack = slack;
                acceptedSpeed = Mathf.Clamp(speed, -rules.ReverseSpeed, speedLimit);
                if (!unlimited)
                    car.nitroCharge = CostaVehicle.StepNitro(car.nitroCharge, boosting, elapsed);
                car.nitroActive = boosting;
                car.chaosBraking = pose.braking;
                car.pediuGrau = pose.pedirGrau && !pose.braking && acceptedSpeed > 3f;
                if (!HostUsesChaosRounds && !rules.IsBike && Mathf.Abs(acceptedSpeed) > 29f && turn > 52f * elapsed)
                    ComecarTombo(car, Mathf.Sign(Mathf.DeltaAngle(car.yaw, acceptedYaw)));
                if (moving)
                    scenery?.BreakGlassAtBumper(acceptedPoint, acceptedYaw, acceptedSpeed, rules.BodyLength);
                avatar.running = avatar.standing = false;
            }

            peer.LastPose = now;
            avatar.pos = acceptedPoint;
            avatar.yaw = Mathf.Repeat(acceptedYaw, 360);
            avatar.crouched = pose.crouched && avatar.vehicle < 0;
            avatar.posturaTatica = avatar.vehicle < 0 ? Mathf.Clamp(pose.posturaTatica, 0, 2) : 0;
            avatar.inclinadoJanela = avatar.vehicle >= 0 && pose.inclinadoJanela;
            avatar.anguloTiro360 = avatar.inclinadoJanela && Finite(pose.anguloTiro360)
                ? Mathf.Repeat(pose.anguloTiro360, 360f) : 0f;
            avatar.bolsaPreenchimento = Finite(pose.bolsaPreenchimento) ? Mathf.Clamp01(pose.bolsaPreenchimento) : 0f;
            avatar.statusDisfarce = Mathf.Clamp(pose.statusDisfarce, 0, 3);
            if (avatar.vehicle >= 0)
                avatar.moving = pose.moving;
            avatar.aiming = pose.aiming;
            avatar.aimPitch = Finite(pose.aimPitch) ? Mathf.Clamp(pose.aimPitch, -25f, 55f) : 0;
            // A pose que chega depois da porta não reativa o rolamento no banco.
            avatar.jumpPose = avatar.vehicle < 0 && pose.rollPose < 0f && Finite(pose.jumpPose)
                ? Mathf.Clamp(pose.jumpPose, -1f, 1f) : -1f;
            avatar.rollPose = avatar.vehicle < 0 && Finite(pose.rollPose) ? Mathf.Clamp(pose.rollPose, -1, 1) : -1;
            avatar.sliding = avatar.vehicle < 0 && pose.sliding;
            if (!avatar.sliding)
                avatar.slideProgress = 0f;
            if (avatar.vehicle < 0 && pose.parkour == CostaParkour.Move.Dash && avatar.parkour != CostaParkour.Move.Dash)
                peer.EsquivaAte = now + Mathf.Max(0f, CostaParkour.JanelaDeEsquiva -
                    pose.parkourProgress * CostaParkour.Duracao(CostaParkour.Move.Dash));
            avatar.parkour = avatar.vehicle < 0 ? pose.parkour : CostaParkour.Move.None;
            avatar.parkourPoint = avatar.parkour != CostaParkour.Move.None ? pose.parkourPoint : default;
            avatar.parkourProgress = avatar.parkour != CostaParkour.Move.None ? pose.parkourProgress : 0;
            if (avatar.vehicle >= 0)
            {
                Vehicle car = hostCars[avatar.vehicle];
                float oldSpeed = car.speed;
                if (Mathf.Abs(oldSpeed) - Mathf.Abs(acceptedSpeed) > 3.2f)
                {
                    Quaternion facing = Quaternion.Euler(0, acceptedYaw, 0);
                    float reach = .14f + Mathf.Min(elapsed * Mathf.Abs(oldSpeed) * .2f, .23f);
                    Vector3 approach = facing * Vector3.forward * Mathf.Sign(oldSpeed);
                    if (sceneVehicles[avatar.vehicle].SimulatedTravel(acceptedPoint, facing, approach, reach,
                        out var contato) + .025f < reach && contato.collider != null)
                    {
                        ContatoFisico(avatar.vehicle, approach * Mathf.Abs(oldSpeed), contato, now);
                    }
                }
                Vector3 previousCarPosition = car.pos;
                car.pos = acceptedPoint;
                if (HostUsesChaosRounds && HostChaosRule != CostaChaosRule.BouncyCars)
                    car.pos.y = 0;
                car.yaw = avatar.yaw;
                if (sceneVehicles[avatar.vehicle].SetAuthoritativePose(car.pos, car.yaw))
                    Physics.SyncTransforms();
                ResolvePedestrianImpacts(sceneVehicles[avatar.vehicle], previousCarPosition, car,
                    Mathf.Max(Mathf.Abs(oldSpeed), Mathf.Abs(acceptedSpeed)), now);
                car.speed = acceptedSpeed;
                RegistrarRodagemDaSala(peer, avatar.vehicle, car, car.pos - previousCarPosition, acceptedSpeed, car.nitroActive, car.yaw);
                car.lean = sceneVehicles[avatar.vehicle].IsBike && Finite(pose.bikeLean)
                    ? Mathf.Clamp(pose.bikeLean, -24, 24) : 0;
                sceneVehicles[avatar.vehicle].AtualizarDetalhesMecanicos(elapsed, pose.braking ? 1f : 0f,
                    acceptedSpeed > oldSpeed + 0.1f ? 1f : 0f);
                car.sujeira = Mathf.Clamp01(sceneVehicles[avatar.vehicle].SujeiraAtual);
                car.brilhoDiscoFreio = Mathf.Clamp01(sceneVehicles[avatar.vehicle].BrilhoDiscoFreio);
                car.pulsoBackfire = Mathf.Clamp01(sceneVehicles[avatar.vehicle].PulsoBackfire);
                car.intensidadeFaroisIgnicao = Mathf.Clamp01(sceneVehicles[avatar.vehicle].IntensidadeFaroisIgnicao);
            }
            if (fallDamage > 0)
            {
                if (fallDamage >= avatar.health)
                    WithdrawParkourRace(peer);
                ApplyFallDamage(peer, fallDamage, now);
            }
            if (avatar.parkourRace > 0)
                AdvanceParkourRace(peer, previous, previousAt, now, supported);
            return true;
        }

        private void ResolvePedestrianImpacts(CostaVehicle sceneVehicle, Vector3 previous, Vehicle car, float speed, float now)
        {
            if (speed < 4f || car.wrecked)
                return;
            Vector3 direction = CostaParkour.Planar(car.pos - previous);
            if (direction == Vector3.zero)
                return;

            Quaternion heading = Quaternion.Euler(0f, car.yaw, 0f);
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer.Football != null || now < peer.NextVehicleImpact || now < peer.RespawnProtection)
                    continue;
                Avatar body = peer.Pose;
                if (!body.playing || body.vehicle >= 0 || body.seat >= 0 || body.lift >= 0 || now < peer.DoorUntil || now < peer.HeldUntil)
                    continue;
                float height = body.rollPose >= 0f ? CostaRoll.Height : body.crouched ? 1.16f : 1.8f;
                if (!sceneVehicle.SweepsPedestrian(previous, car.pos, heading, body.pos, height, .30f))
                    continue;

                peer.NextVehicleImpact = now + 1.25f;
                Vector3 pushed = body.pos + direction * Mathf.Clamp(speed * .08f, .45f, 1.7f);
                if (CostaParkour.Fits(pushed) && CostaParkour.Sweep(body.pos, pushed))
                {
                    body.pos = pushed;
                    peer.LastPose = now;
                    ResetMotion(peer);
                    body.revision++;
                }
                BeginGesture(peer, HarborCharacter.Gesture.Impact, now, previous);
                body.impactStrength = Mathf.InverseLerp(4f, 26f, speed);
            }
        }

        private void ContatoDoFluxo(int slot, Vector3 velocidade, RaycastHit contato) =>
            ContatoFisico(CostaVehicle.NetworkGarageSize + slot, velocidade, contato, Time.realtimeSinceStartup);

        private void ContatoDaPolicia(Vector3 velocidade, RaycastHit contato) =>
            ContatoFisico(-1, velocidade, contato, Time.realtimeSinceStartup);

        // A entidade que conduz reporta apenas movimento. Objeto atingido, normal,
        // velocidade de fechamento e avarias vêm da simulação física do anfitrião.
        private void ContatoFisico(int origem, Vector3 velocidade, RaycastHit contato, float agora)
        {
            if (!Hosting || contato.collider == null || !PosicaoFinita(contato.point) ||
                !PosicaoFinita(contato.normal) || contato.normal.sqrMagnitude < .5f ||
                !CostaDanoVeicular.ContatoConfirmado(contato.distance, contato.point.sqrMagnitude)) return;
            int destino = -1;
            Vector3 velocidadeAlvo = default;
            for (int i = 0; i < sceneVehicles.Length; ++i)
            {
                if (i == origem || !sceneVehicles[i].OwnsCollider(contato.collider)) continue;
                destino = i;
                if (EmCirculacao(i))
                {
                    var npc = traffic.Cars?[i - CostaVehicle.NetworkGarageSize];
                    if (npc == null || npc.oculto) return;
                    velocidadeAlvo = Quaternion.Euler(0, npc.yaw, 0) * Vector3.forward * npc.speed;
                }
                else velocidadeAlvo = Quaternion.Euler(0, hostCars[i].yaw, 0) * Vector3.forward * hostCars[i].speed;
                break;
            }
            bool viatura = destino < 0 && policiaDaSessao != null &&
                policiaDaSessao.IdentificarViatura(contato.collider, out velocidadeAlvo, false);
            float intensidade = CostaConducao.VelocidadeDeContato(Vector3.Dot(velocidade, contato.normal),
                Vector3.Dot(velocidadeAlvo, contato.normal));
            if (intensidade < 3.5f || origem >= 0 && agora < hostCars[origem].proximoImpacto ||
                destino >= 0 && agora < hostCars[destino].proximoImpacto) return;
            if (!HostUsesChaosRounds)
            {
                if (origem >= 0) MarcarImpactoAcrobatico(origem, contato.normal, intensidade);
                if (destino >= 0) MarcarImpactoAcrobatico(destino, -contato.normal, intensidade);
            }
            if (viatura) policiaDaSessao.IdentificarViatura(contato.collider, out _, true);
            if (origem >= 0)
                AvariarFrota(origem, contato.point, intensidade * (destino >= 0 || viatura ? .6f : 1f), agora, false);
            if (destino >= 0) AvariarFrota(destino, contato.point, intensidade * .6f, agora, true);
            if (scenery != null && intensidade >= 5f) BroadcastImpact(contato, false);
        }

        private void AvariarFrota(int indice, Vector3 ponto, float intensidade, float agora, bool atingido)
        {
            var carro = hostCars[indice];
            carro.proximoImpacto = agora + .24f;
            if (EmCirculacao(indice))
            {
                int slot = indice - CostaVehicle.NetworkGarageSize;
                var npc = traffic.Cars[slot];
                carro.pos = npc.position;
                carro.yaw = npc.yaw;
                carro.frontDamage = npc.frente;
                carro.rearDamage = npc.tras;
            }
            Vector3 frente = Quaternion.Euler(0, carro.yaw, 0) * Vector3.forward;
            DamageCar(carro, Vector3.Dot(ponto - carro.pos, frente) >= 0 ? intensidade : -intensidade);
            if (!EmCirculacao(indice) && !carro.wrecked)
            {
                // Mostre a chama com base no dano recém-confirmado pelo host,
                // não na avaria que o último quadro desenhou no modelo.
                sceneVehicles[indice].AvaliarIncendioPorImpacto(intensidade, carro.frontDamage,
                    carro.rearDamage, CostaBuildExtras.GetArmor(carro.extrasMask));
                carro.fuelBurning = sceneVehicles[indice].FuelBurning;
            }
            if (EmCirculacao(indice))
            {
                int slot = indice - CostaVehicle.NetworkGarageSize;
                var npc = traffic.Cars[slot];
                npc.frente = carro.frontDamage;
                npc.tras = carro.rearDamage;
                traffic.FrearAposContato(slot);
            }
            else if (atingido && intensidade > 4f) ReconciliarOcupantes(indice, agora);
        }

        private void ReconciliarOcupantes(int indice, float agora)
        {
            Vehicle carro = hostCars[indice];
            carro.speed = 0f;
            carro.nitroActive = false;
            foreach (var ocupante in peers)
            {
                if (!ocupante.Ready || ocupante.Pose?.vehicle != indice) continue;
                ocupante.Pose.pos = carro.pos;
                ocupante.Pose.yaw = carro.yaw;
                if (agora >= ocupante.DoorUntil) CorrectPose(ocupante, agora);
            }
        }

        private static void DamageCar(Vehicle car, float speed)
        {
            float amount = CostaDanoVeicular.Incremento(Mathf.Abs(speed),
                CostaBuildExtras.DamageMultiplier(car.extrasMask));
            if (amount <= 0f) return;
            if (speed > 0)
                car.frontDamage = Mathf.Min(1, car.frontDamage + amount);
            else
                car.rearDamage = Mathf.Min(1, car.rearDamage + amount);
        }

        private static void BeginGesture(Peer peer, HarborCharacter.Gesture gesture, float now, Vector3 target = default)
        {
            peer.Pose.gesture = (int)gesture;
            peer.Pose.gestureProgress = 0;
            peer.Pose.gestureTarget = target;
            peer.GestureStarted = now;
            peer.GestureEnds = now + HarborCharacter.GestureDuration(gesture);
        }

        private static void ResetMotion(Peer peer)
        {
            peer.DoorUntil = 0;
            peer.Pose.doorCar = -1;
            peer.Pose.doorTime = 0;
            peer.Travessia = new TravessiaAPe { AirborneSince = -1f };
            peer.LandedAt = -1;
            peer.Pose.landingCompression = 0;
            peer.Pose.jumpPose = -1f;
            peer.Pose.parkourProgress = 0f;
            peer.Pose.parkourPoint = default;
            peer.EsquivaAte = 0f;
            peer.Travessia.VeiculoDoGancho = -1;
            peer.GestureEnds = 0;
            peer.Pose.gesture = 0;
            peer.RollUntil = 0;
            peer.ReportedRoll = false;
            peer.Pose.rollPose = -1f;
            peer.Pose.sliding = false;
            peer.Pose.slideProgress = 0f;
            peer.SprintVelocity = Vector3.zero;
            peer.TravelSlack = 0.55f;
            peer.Travessia.ParkourLast = peer.Pose.parkour = CostaParkour.Move.None;
            peer.Travessia.ParkourUntil = peer.Travessia.ParkourReady = 0;
            peer.Pose.ejetado = false;
            peer.fimDaEjecao = 0f;
            peer.impulsoDaEjecao = Vector3.zero;
            peer.ViolationStreak = 0;
        }

        private void CorrectPose(Peer peer, float now)
        {
            peer.RollUntil = 0f;
            peer.ReportedRoll = false;
            peer.Pose.rollPose = -1f;
            peer.Travessia.ParkourLast = peer.Pose.parkour = CostaParkour.Move.None;
            peer.Pose.parkourProgress = 0f;
            peer.Pose.parkourPoint = default;
            peer.Pose.running = peer.Pose.moving = false;
            peer.Pose.sliding = false;
            peer.Pose.slideProgress = 0f;
            peer.SprintVelocity = Vector3.zero;
            peer.Pose.revision++;
            peer.LastPose = now;
            // Uma correção a pé não concede metros novos. A tolerância volta
            // naturalmente com o tempo decorrido a partir da revisão confirmada.
            peer.TravelSlack = peer.Pose.vehicle < 0 ? Mathf.Clamp(peer.TravelSlack, 0f, 1.6f) : 1.6f;
            peer.ViolationStreak = 0;
            if (peer.Pose.vehicle >= 0)
                hostCars[peer.Pose.vehicle].speed = 0;
        }

        private static bool Supported(Vector3 feet) =>
            Physics.Raycast(feet + Vector3.up * 0.16f, Vector3.down, out RaycastHit floor, 0.27f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && floor.normal.y > 0.65f;

        private bool ValidFootHeight(in TravessiaAPe voo, float anterior, float altura,
            float now, float elapsed, bool supported)
        {
            float rise = altura - anterior;
            if (rise > 7.5f * elapsed + .45f)
                return false;
            bool baixa = HostChaosRule == CostaChaosRule.LowGravity;
            float teto = baixa ? 2.5f : 1.45f;
            // Mesmo perdendo a decolagem, a primeira amostra sem piso deve
            // respeitar o teto. Escadas apoiadas e bordas verificadas têm outra regra.
            if (voo.AirborneSince < 0f)
                return supported || rise <= teto;
            if (altura > voo.TakeoffHeight + teto)
                return false;
            return supported || now - voo.AirborneSince < (baixa ? 1.75f : 1.05f) || rise < -elapsed * 1.1f;
        }

        private static float TempoDeCorrida(Avatar anterior, Avatar pedido, bool corre,
            bool noChao, bool especial, float distancia, float dt)
        {
            if (!noChao || especial || distancia <= .002f || dt <= 0f) return 0f;
            if (corre) return dt;
            if (!anterior.running) return 0f;
            float passo = FootSpeed(pedido, false, anterior.equipped);
            float diferenca = HarborArsenal.SprintSpeed(anterior.equipped) - passo;
            return diferenca > 0f ? Mathf.Clamp((distancia - passo * dt) / diferenca, 0f, dt) : 0f;
        }

        private static float FootSpeed(Avatar pose, bool running, int equipped) =>
            pose.crouched ? 2f : running
                ? HarborArsenal.SprintSpeed(equipped)
                : HarborArsenal.WalkSpeed(equipped, pose.aiming);

        private static int WeaponInventory(Peer peer) =>
            HarborArsenal.KnifeMask | (peer.Pose.police ? PoliceKit : peer.Weapons | 1);

        private static bool CanEquip(Peer peer, int index)
        {
            bool vehicleAllowed = peer.Pose.vehicle < 0 || index == 0 || index == 2;
            return peer.Pose.playing && vehicleAllowed && index >= 0 && index < HarborArsenal.WeaponNames.Length
                && (WeaponInventory(peer) & (1 << index)) != 0;
        }

        private static bool PodeRecarregar(int arma) => arma >= 0 && arma < HarborArsenal.Knife;

        private static void ConcluirRecarga(Peer peer, int arma, float now)
        {
            if (!CostaTempoRecarga.Completar(ref peer.ReloadEnds[arma], now))
                return;
            peer.UsedRounds[arma] = 0;
            peer.Pose.reloadedWeapon = arma;
            peer.Pose.reloadNumber++;
        }

        private static void CancelarRecarga(Peer peer)
        {
            int arma = peer.Pose.equipped;
            if (PodeRecarregar(arma))
                peer.ReloadEnds[arma] = 0f;
            peer.Pose.reloadProgress = -1f;
        }

        private readonly Collider[] contatosDaEspiada = new Collider[12];
        private readonly RaycastHit[] trajetoriaDaEspiada = new RaycastHit[12];

        private void Fire(Peer shooter, int weapon, Vector3 direction, float now, long lado)
        {
            if (shooter.Pose.ejetado || !CanEquip(shooter, weapon) || shooter.Pose.equipped != weapon
                || shooter.Pose.rollPose >= 0 || shooter.Pose.sliding ||
                shooter.Pose.parkour is CostaParkour.Move.Mantle or CostaParkour.Move.WallRun or
                    CostaParkour.Move.WallClimb or CostaParkour.Move.Dash or CostaParkour.Move.Grapple
                || now + 0.025f < shooter.NextShot
                || !Finite(direction.x) || !Finite(direction.y) || !Finite(direction.z)
                || direction.sqrMagnitude < 0.85f || direction.sqrMagnitude > 1.15f)
                return;
            var rules = HarborArsenal.ShotRules(weapon);
            bool melee = weapon == HarborArsenal.Knife;
            Vector3 deslocamento = Vector3.zero;
            if (lado != 0)
            {
                // O pacote escolhe só o lado. Posição, postura, direção e volume vêm do host.
                if (!CostaIntencaoDeEspiada.PodeConsultar(lado, melee, shooter.Pose.vehicle >= 0,
                        shooter.Pose.crouched, shooter.Pose.aiming, shooter.Pose.jumpPose >= 0f) ||
                    !Supported(shooter.Pose.pos))
                    return;
                Vector3 frente = Quaternion.Euler(0f, shooter.Pose.yaw, 0f) * Vector3.forward;
                if (Vector3.Dot(direction.normalized, frente) < .18f ||
                    !CostaEspiada.Sondar(shooter.Pose.pos + Vector3.up * .75f, frente, out Vector3 normal) ||
                    Vector3.Dot(frente, -normal) <= .1f ||
                    !CostaEspiada.Tentar(shooter.Pose.pos + Vector3.up * .90f, normal, (int)lado,
                        trajetoriaDaEspiada, contatosDaEspiada, null, out deslocamento))
                    return;
            }
            if (melee)
            {
                if (shooter.Pose.crouched
                    || Mathf.Abs(direction.y) > 0.05f)
                    return;
            }
            else
            {
                ConcluirRecarga(shooter, weapon, now);
                if (shooter.UsedRounds[weapon] >= rules.magazine || shooter.ReloadEnds[weapon] > 0)
                    return;
                shooter.UsedRounds[weapon]++;
            }
            shooter.NextShot = now + rules.interval;
            shooter.Pose.shotWeapon = weapon;
            shooter.Pose.shotNumber++;
            direction.Normalize();

            float heightAboveFeet = melee ? HarborArsenal.KnifeHitHeight : shooter.Pose.crouched ? 0.90f : 1.22f;
            Vector3 origin = shooter.Pose.pos + Vector3.up * heightAboveFeet + deslocamento;
            Vector3 right = Vector3.Cross(Vector3.up, direction).normalized;
            if (right == Vector3.zero)
                right = Vector3.right;
            Vector3 up = Vector3.Cross(direction, right);
            float cone = melee ? 0f : shooter.PulsoDisparo.Disparar(weapon, now, rules.spread,
                shooter.Pose.moving, shooter.Pose.running, shooter.Pose.crouched);
            int sequenciaAnterior = shooter.Snapshot.hitMarkerSequence;
            var retorno = (surface: false, bloqueio: false, acerto: false, baixa: false);
            for (int i = 0; i < rules.pellets; i++)
            {
                Vector2 scatter = HarborArsenal.Scatter(i, rules.pellets, cone, shooter.Pose.aiming);
                Vector3 ray = (direction + right * scatter.x + up * scatter.y).normalized;
                DamageAlongRay(shooter, origin, ray, rules.range, rules.damage, now, melee, ref retorno);
            }
            if(shooter.Snapshot.hitMarkerSequence!=sequenciaAnterior)
            {
                // Uma única decisão por ação: um acerto que ainda deixa vida
                // não dá baixa/XP, nem um acerto posterior apaga baixa real.
                shooter.Snapshot.hitMarkerKill=retorno.baixa;
                shooter.Snapshot.hitMarkerOutcome=retorno.baixa?ResultadoDisparo.Baixa:
                    retorno.acerto?ResultadoDisparo.Acerto:ResultadoDisparo.Bloqueio;
            }
            else if (retorno.bloqueio)
                shooter.Snapshot.blockMarkerSequence++;
        }

        private void DamageAlongRay(Peer shooter, Vector3 origin, Vector3 direction, float range, int damage, float now,
            bool melee, ref (bool surface, bool bloqueio, bool acerto, bool baixa) retorno)
        {
            bool atingiuCenario = Physics.Raycast(origin, direction, out RaycastHit cover, range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float closest = atingiuCenario ? cover.distance : range;
            Collider colisor = atingiuCenario ? cover.collider : null;
            // O corpo sólido do próprio cidadão não é cobertura contra a cápsula
            // autoritativa. Ainda respeitar toda a geometria atrás/à frente dele.
            if (colisor != null && ColisorDeCidadaoDaSessao(colisor))
            {
                closest = range;
                colisor = null;
                foreach (var hit in Physics.RaycastAll(origin, direction, range,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (hit.distance >= closest) continue;
                    var candidato = hit.collider;
                    if (ColisorDeCidadaoDaSessao(candidato)) continue;
                    closest = hit.distance;
                    cover = hit;
                    colisor = candidato;
                }
            }
            Peer victim = null;
            foreach (Peer candidate in peers)
            {
                Avatar avatar = candidate.Pose;
                if (!candidate.Ready || candidate == shooter || !avatar.playing
                    || now < candidate.HeldUntil || now < candidate.RespawnProtection)
                    continue;
                if (avatar.vehicle >= 0)
                {
                    CostaVehicle vehicle = sceneVehicles[avatar.vehicle];
                    if (!(vehicle != null && (vehicle.IsBike || hostCars[avatar.vehicle].glassMask != 0)))
                        continue;
                }
                Vector3 center = avatar.pos + Vector3.up * (avatar.crouched ? 0.59f : 0.91f);
                float height = avatar.crouched ? 0.24f : 0.56f;
                float distance = CapsuleEntry(origin - center, direction, height, 0.32f);
                if (distance < closest)
                {
                    victim = candidate;
                    closest = distance;
                }
            }

            if (!melee)
                NearMiss(shooter, victim, origin, direction, closest, now);

            float distanciaDoCidadao = closest;
            CidadaoNoRaio(origin, direction, ref distanciaDoCidadao);
            if (TryDamageCampaignAlongRay(shooter, origin, direction, distanciaDoCidadao, damage, out bool guardaMorto))
            {
                retorno.acerto = true;
                retorno.baixa |= guardaMorto;
                return;
            }
            if (AtingirCidadaoNoHost(shooter, origin, direction, closest, damage, now, ref retorno)) return;

            if (victim == null)
            {
                bool acertouVeiculo = false;
                if (colisor != null && sceneVehicles != null)
                {
                    for (int v = 0; v < sceneVehicles.Length; v++)
                    {
                        if (EmCirculacao(v) || !sceneVehicles[v].OwnsCollider(colisor))
                            continue;
                        if (sceneVehicles[v].TryHitLocalized(cover.point, damage, null, out _))
                        {
                            acertouVeiculo = true;
                            hostCars[v].tireMask = sceneVehicles[v].TireMask;
                            hostCars[v].glassMask = sceneVehicles[v].GlassMask;
                            hostCars[v].fuelBurning = sceneVehicles[v].FuelBurning;
                            hostCars[v].wrecked = sceneVehicles[v].Wrecked;
                        }
                        break;
                    }
                }
                bool rompeu = false;
                if (scenery != null && colisor != null)
                {
                    int force = scenery.Resolve(colisor) == CostaWorldDamage.Surface.Glass ? int.MaxValue : damage;
                    rompeu = scenery.Hit(colisor, force);
                    if (!retorno.surface || rompeu)
                    {
                        BroadcastImpact(cover, rompeu);
                        retorno.surface = true;
                    }
                }
                retorno.bloqueio |= colisor != null && !rompeu && !acertouVeiculo;
                return;
            }
            if (victim.Pose.parkour == CostaParkour.Move.Dash && now < victim.EsquivaAte)
            {
                retorno.bloqueio = true;
                return;
            }
            if (SquadMates(shooter, victim))
                return;
            int absorbed = Mathf.Min(victim.Pose.armor, (damage + 1) / 2);
            victim.Pose.armor -= absorbed;
            int danoEfetivo=damage-absorbed;
            int perdaReal=Math.Min(Math.Max(0,victim.Pose.health),Math.Max(0,danoEfetivo));
            victim.Pose.health-=danoEfetivo;
            if (!shooter.Pose.police)
                RaiseHeat(shooter, now, true);
            shooter.Snapshot.hitMarkerSequence++;
            shooter.Snapshot.hitMarkerKill = victim.Pose.health <= 0;
            retorno.acerto |= danoEfetivo > 0;
            retorno.baixa |= victim.Pose.health <= 0;
            var feedback = victim.Snapshot;
            RegistrarDanoNaSala(victim,perdaReal,damage-absorbed/2,origin,FonteDanoSala.Combate,now,agrupar:true);
            BeginGesture(victim, HarborCharacter.Gesture.Impact, now, origin);
            victim.Pose.impactStrength = Mathf.Clamp01(feedback.harmAmount / 55f);
            if (victim.Pose.health <= 0)
            {
                FailCampaignAuthority(victim);
                FalharGolpesDoMembro(victim, "Participante morto");
                CancelarRecarga(victim);
                WithdrawParkourRace(victim);
                RetirarDoBarco(victim);
                SairDoMergulho(victim, false);
                victim.Pose.wantedLevel = 0;
                LimparProcura(victim);
                if (victim.Bag.Count > 0 && ledger.ApreenderMochila(victim.Account))
                    victim.Bag.Clear();
                victim.Pose.carryingLoot = victim.Bag.Count > 0;
                ReleaseVehicle(victim);
                victim.Pose.health = CostaEncounter.VidaPadrao;
                victim.Pose.seat = victim.Pose.lift = -1;
                victim.Pose.armor = victim.Pose.police ? PoliceArmor : 0;
                victim.Pose.pos = victim.Pose.police ? PoliceSpawn : FindCriminalSpawn();
                ResetMotion(victim);
                victim.Pose.revision++;
                victim.RespawnProtection = now + 3;
                SetNotice(victim, 11);
            }
        }

        private void NearMiss(Peer shooter, Peer victim, Vector3 origin, Vector3 direction, float distance, float now)
        {
            foreach (Peer peer in peers)
            {
                if (!peer.Ready || peer == shooter || peer == victim || now < peer.NextPressure ||
                    !peer.Pose.playing || peer.Pose.vehicle >= 0 || now < peer.HeldUntil)
                    continue;
                Vector3 center = peer.Pose.pos + Vector3.up * (peer.Pose.crouched ? .71f : 1.18f);
                float t = Vector3.Dot(center - origin, direction);
                if (t < .8f || t > distance)
                    continue;
                Vector3 closest = origin + direction * t;
                if ((center - closest).sqrMagnitude > 1.35f * 1.35f ||
                    Physics.Linecast(closest, center, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                peer.NextPressure = now + .46f;
                peer.Snapshot.pressureSequence++;
                peer.Snapshot.pressureSource = closest;
            }
        }

        private static void RegistrarDanoNaSala(Peer peer,int vida,int impacto,Vector3 origem,
            FonteDanoSala fonte,float agora,bool agrupar=false)
        {
            if(impacto<=0)return;
            var f=peer.Snapshot;
            bool junto=agrupar&&f.harmKind==fonte&&agora>=peer.LastHarm&&agora-peer.LastHarm<.08f;
            f.harmAmount=Math.Min(120,Math.Clamp(impacto,0,120)+(junto?f.harmAmount:0));
            f.harmLifeLost=Math.Min(120,Math.Clamp(vida,0,120)+(junto?f.harmLifeLost:0));
            f.harmKind=fonte;
            f.harmSource=origem;
            peer.LastHarm=agora;
            f.harmSequence++;
        }

        private void BroadcastImpact(RaycastHit hit, bool broken)
        {
            impactFrame.point = hit.point;
            impactFrame.normal = hit.normal;
            impactFrame.material = (int)scenery.Resolve(hit.collider);
            impactFrame.broken = broken;
            string json = JsonUtility.ToJson(impactFrame);
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.playing && (peer.Pose.pos - hit.point).sqrMagnitude < 62 * 62)
                    peer.Wire.Send(json);
        }

        internal static float CapsuleEntry(Vector3 origin, Vector3 direction, float halfSegment, float radius)
        {
            float radiusSquared = radius * radius;
            float endpoint = Mathf.Clamp(origin.y, -halfSegment, halfSegment);
            if ((origin - Vector3.up * endpoint).sqrMagnitude <= radiusSquared)
                return 0;

            float closest = Mathf.Min(
                SphereEntry(origin - Vector3.up * halfSegment, direction, radiusSquared),
                SphereEntry(origin + Vector3.up * halfSegment, direction, radiusSquared));
            Vector2 horizontal = new Vector2(direction.x, direction.z);
            Vector2 flatOrigin = new Vector2(origin.x, origin.z);
            float a = horizontal.sqrMagnitude;
            float b = Vector2.Dot(flatOrigin, horizontal);
            float discriminant = b * b - a * (flatOrigin.sqrMagnitude - radiusSquared);
            if (a > 0.000001f && discriminant >= 0)
            {
                float entry = (-b - Mathf.Sqrt(discriminant)) / a;
                if (entry >= 0 && Mathf.Abs(origin.y + entry * direction.y) <= halfSegment)
                    closest = Mathf.Min(closest, entry);
            }
            return closest;
        }

        private static float SphereEntry(Vector3 offset, Vector3 direction, float radiusSquared)
        {
            float projection = Vector3.Dot(offset, direction);
            float discriminant = projection * projection - offset.sqrMagnitude + radiusSquared;
            if (discriminant < 0)
                return float.PositiveInfinity;
            float entry = -projection - Mathf.Sqrt(discriminant);
            return entry >= 0 ? entry : float.PositiveInfinity;
        }

        private bool MovementBlocked(Avatar avatar, Avatar pose, Vector3 movement, float distance)
        {
            float height = pose.rollPose >= 0f ? CostaRoll.Height : pose.crouched ? 1.16f : 1.8f;
            bool deslocou = distance > .002f;
            // Levantar sem andar também precisa de espaço livre no destino.
            float anterior = avatar.rollPose >= 0f ? CostaRoll.Height : avatar.crouched ? 1.16f : 1.8f;
            if (!deslocou && height <= anterior) return false;
            const float radius = 0.25f;
            Vector3 lower = avatar.pos + Vector3.up * 0.58f;
            // Exit packets can include the last short-capsule frames. The destination
            // still has to fit the new stance, including standing clearance.
            float sweepHeight = avatar.rollPose >= 0f ? CostaRoll.Height : height;
            Vector3 upper = avatar.pos + Vector3.up * (sweepHeight - radius - 0.08f);
            return (deslocou && Physics.CapsuleCast(lower, upper, radius, movement / distance, out RaycastHit hit, distance,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.distance + .035f < distance)
                || Physics.CheckCapsule(pose.pos + Vector3.up * 0.58f,
                    pose.pos + Vector3.up * (height - radius - 0.08f), radius,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private static void RaiseHeat(Peer peer, float now, bool combat)
        {
            if (combat && now < peer.NextCrime && peer.Pose.wantedLevel > 0)
                return;
            peer.NextCrime = now + 6f;
            if (peer.Pose.wantedLevel == 0)
            {
                peer.PursuitPeak = 0;
                peer.SiegeStarted = -1f;
            }
            peer.Pose.wantedLevel = Mathf.Min(MaxWanted, peer.Pose.wantedLevel + 1);
            int nivel = peer.Pose.wantedLevel;
            peer.Rastro.Registrar(peer.Pose.pos, nivel, now, PerfilProcurado.Para(nivel).Resposta);
            peer.PursuitPeak = Mathf.Max(peer.PursuitPeak, peer.Pose.wantedLevel);
            if (peer.Pose.wantedLevel >= 5 && peer.SiegeStarted < 0f)
                peer.SiegeStarted = now;
        }

        private void DecayHeat(Peer peer, float now)
        {
            Avatar avatar = peer.Pose;
            if (avatar.wantedLevel <= 0 || avatar.police)
            {
                LimparProcura(peer);
                return;
            }
            if (!avatar.playing)
                return;
            int floor = peer.Bag.Count > 0 ? 1 : 0;
            int anterior = avatar.wantedLevel;
            if (!peer.Rastro.Ativo)
                peer.Rastro.Registrar(avatar.pos, anterior, now, PerfilProcurado.Para(anterior).Resposta);
            if (peer.Rastro.Fase(now) != FaseProcura.Aviso && now >= peer.ProximaLeituraPolicial)
            {
                peer.ProximaLeituraPolicial = now + .32f;
                foreach (Peer other in peers)
                    if (other.Ready && other.Pose.playing && other.Pose.police && TemSinalDeBusca(other.Pose, avatar))
                    {
                        peer.Rastro.Observar(avatar.pos, anterior, now);
                        break;
                    }
            }
            bool refugio = avatar.vehicle < 0 && avatar.seat < 0 && avatar.lift < 0 && !avatar.mergulhando &&
                !barcoHost.ABordo(avatar.id) &&
                now >= peer.HeldUntil && now >= peer.DoorUntil && CostaRefugios.Dentro(avatar.pos);
            bool caiu = peer.Rastro.Atualizar(ref avatar.wantedLevel, floor, now, refugio);
            avatar.procuraFase = peer.Rastro.Fase(now);
            avatar.procuraSegundos = peer.Rastro.Segundos(now, avatar.wantedLevel, floor);
            if (!caiu)
                return;
            if (peer.SiegeStarted >= 0f && now - peer.SiegeStarted >= 60f && avatar.wantedLevel == 4)
                SetNotice(peer, SurvivedSiegeNotice);
            if (avatar.wantedLevel == 0)
            {
                if (peer.PursuitPeak >= 3)
                    SetNotice(peer, EscapedHeatNotice);
                LimparProcura(peer);
            }
        }

        private static void LimparProcura(Peer peer)
        {
            peer.Rastro = default;
            peer.ProximaLeituraPolicial = 0f;
            peer.PursuitPeak = 0;
            peer.SiegeStarted = -1f;
            peer.Pose.procuraFase = FaseProcura.Nenhuma;
            peer.Pose.procuraSegundos = 0;
        }

        private bool TemSinalDeBusca(Avatar observador, Avatar alvo)
        {
            if (alvo.mergulhando || !Near(observador.pos, alvo.pos, 22f))
                return false;
            Vector3 origem = observador.pos + Vector3.up * (observador.vehicle >= 0 ? 1.64f : 1.24f);
            Vector3 ponto = alvo.pos + Vector3.up * (alvo.vehicle >= 0 ? 1.5f : 1.15f);
            return !Physics.Linecast(origem, ponto, out RaycastHit obstaculo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                || alvo.vehicle >= 0 && alvo.vehicle < sceneVehicles.Length && sceneVehicles[alvo.vehicle].OwnsCollider(obstaculo.collider);
        }

        private static bool ClearArrestLine(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from + Vector3.up * 0.87f, to + Vector3.up * 0.87f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private Peer ArrestTarget(Peer officer, int id, float now)
        {
            if (!officer.Pose.police || !officer.Pose.playing || officer.Pose.vehicle >= 0 ||
                officer.Pose.sliding || now < officer.DoorUntil)
                return null;
            foreach (Peer target in peers)
            {
                if (target.Ready && target.Pose.id == id && target.Pose.playing && !target.Pose.police
                    && target.Pose.vehicle < 0 && target.Pose.rollPose < 0 && now >= target.DoorUntil && now >= target.HeldUntil
                    && now >= target.ArrestAfter && Near(target.Pose.pos, officer.Pose.pos, 2.65f)
                    && ClearArrestLine(officer.Pose.pos, target.Pose.pos))
                    return target;
            }
            return null;
        }

        private void BeginArrest(Peer officer, int id, float now)
        {
            if (officer.ArrestTarget == id || ArrestTarget(officer, id, now) == null)
                return;
            officer.ArrestTarget = id;
            officer.ArrestStarted = now;
        }

        private void AdvanceArrest(Peer officer, float now)
        {
            Peer target = ArrestTarget(officer, officer.ArrestTarget, now);
            if (target == null)
            {
                officer.ArrestTarget = 0;
                officer.Pose.arrestProgress = 0;
                return;
            }

            float elapsed = now - officer.ArrestStarted;
            officer.Pose.arrestProgress = Mathf.Clamp01(elapsed / ArrestTime);
            // Manter o aviso enquanto a apreensão espera o banco. A prisão
            // e o confisco só aparecem depois da confirmação da gravação.
            target.Pose.arrestThreat = Mathf.Max(target.Pose.arrestThreat, officer.Pose.arrestProgress);
            if (elapsed < ArrestTime || !ledger.ApreenderMochila(target.Account))
                return;
            officer.ArrestTarget = 0;
            officer.Pose.arrestProgress = 0;
            FailCampaignAuthority(target);
            FalharGolpesDoMembro(target, "Participante preso");
            if (officer.Wire != null)
                officer.Evidence += target.Bag.Count;
            target.Bag.Clear();
            RetirarDoBarco(target);
            SairDoMergulho(target, false);
            target.Pose.seat = target.Pose.lift = -1;
            target.Pose.wantedLevel = 0;
            LimparProcura(target);
            target.Pose.arrestThreat = 0;
            target.Pose.pos = Holding;
            target.Pose.yaw = 180;
            target.Pose.standing = true;
            target.Pose.jumpPose = target.Pose.rollPose = -1;
            target.Pose.crouched = target.Pose.moving = target.Pose.running = false;
            ResetMotion(target);
            target.Pose.revision++;
            target.HeldUntil = now + 7;
            target.ArrestAfter = now + 18;
            SetNotice(target, 3);
            SetNotice(officer, 4);
        }

        private void SetRole(Peer peer, bool police)
        {
            peer.BancoAoCair = default;
            ReleaseVehicle(peer);
            RetirarDoBarco(peer);
            SairDoMergulho(peer, false);
            peer.Pose.police = police;
            if (police)
                DefinirEsquadrao(peer, 0);
            if (police && peer.NextPayroll == 0) peer.NextPayroll = Time.realtimeSinceStartup+300;
            peer.Pose.seat = peer.Pose.lift = -1;
            peer.DispatchSince = -1;
            peer.Pose.equipped = 0;
            peer.Pose.health = CostaEncounter.VidaPadrao;
            peer.Pose.armor = police ? PoliceArmor : 0;
            Array.Clear(peer.UsedRounds, 0, peer.UsedRounds.Length);
            Array.Clear(peer.ReloadEnds, 0, peer.ReloadEnds.Length);
            peer.Pose.standing = true;
            peer.Pose.jumpPose = peer.Pose.rollPose = -1;
            peer.Pose.crouched = peer.Pose.moving = peer.Pose.running = false;
            peer.Pose.wantedLevel = !police && peer.Bag.Count > 0 ? 1 : 0;
            LimparProcura(peer);
            peer.ArrestTarget = 0;
            peer.Pose.arrestProgress = 0;
            peer.Pose.pos = police ? PoliceSpawn + Vector3.right * (peer.Pose.id % 4) : FindCriminalSpawn();
            peer.Pose.yaw = police ? 180 : 350;
            ResetMotion(peer);
            peer.Pose.revision++;
            SetNotice(peer, police ? 2 : 9);
        }

        // A admissão já passou por identidade, senha e vagas. O convidado não envia
        // posição, assento nem identidade do anfitrião: tudo vem desta instância.
        private bool TentarEncontroComAnfitriao(out Vector3 ponto)
        {
            ponto = default;
            if (mpsSession == null || HostUsesChaosRounds || identity <= 0) return false;
            Peer anfitriao = null;
            foreach (Peer p in peers)
                if (p.Ready && p.Wire is { Closed: false } && p.Pose?.id == identity)
                {
                    anfitriao = p;
                    break;
                }
            if (anfitriao?.Pose is not { playing: true, standing: true, moving: false, police: false, wantedLevel: 0,
                    vehicle: < 0, seat: < 0, lift: < 0, parkourRace: 0, mergulhando: false, ejetado: false, sliding: false,
                    health: > 0 } a || anfitriao.SideJob?.Active == true || anfitriao.Football != null ||
                TemGolpeAtivo(anfitriao.ResumeKey) || GetCampaignAuthority(anfitriao) != null ||
                !Finite(a.pos.x) || !Finite(a.pos.y) || !Finite(a.pos.z) || !Finite(a.yaw))
                return false;
            const int layers = Physics.DefaultRaycastLayers;
            const QueryTriggerInteraction triggers = QueryTriggerInteraction.Ignore;
            for (int i = 0; i < 8; ++i)
            {
                Vector3 d = Quaternion.Euler(0f, a.yaw + i * 45f, 0f) * Vector3.forward;
                Vector3 x = a.pos + d * 3.4f;
                if (!Physics.Raycast(x + Vector3.up * .75f, Vector3.down, out var piso, 1.30f, layers, triggers) ||
                    piso.collider == null || piso.collider is CharacterController || piso.collider.attachedRigidbody != null ||
                    piso.normal.y < .80f || Mathf.Abs(piso.point.y - a.pos.y) > .50f)
                    continue;
                x = piso.point + Vector3.up * .06f;
                Vector3 lado = Vector3.Cross(Vector3.up, d) * .26f;
                if (!ApoioDeEncontro(x + lado) || !ApoioDeEncontro(x - lado)) continue;
                if (Physics.CheckCapsule(x + Vector3.up * .47f, x + Vector3.up * 1.37f, .37f, layers, triggers) ||
                    Physics.Linecast(a.pos + Vector3.up * .85f, x + Vector3.up * .85f, layers, triggers))
                    continue;
                bool ocupado = false;
                foreach (Peer p in peers)
                    if (p.Ready && p.Pose != null && (p.Pose.pos - x).sqrMagnitude < 2.56f)
                    {
                        ocupado = true;
                        break;
                    }
                if (!ocupado) { ponto = x; return true; }
            }
            return false;
        }

        private static bool ApoioDeEncontro(Vector3 p) =>
            Physics.Raycast(p + Vector3.up * .18f, Vector3.down, out var hit, .42f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
            hit.collider != null && hit.collider is not CharacterController && hit.collider.attachedRigidbody == null &&
            hit.normal.y >= .80f && Mathf.Abs(hit.point.y - p.y) <= .18f;

        private Vector3 FindCriminalSpawn()
        {
            Vector3 best = CriminalSpawn;
            float bestClearance = -1f;
            for (int lane = 0; lane < 5; lane++)
            {
                for (int row = 0; row < 6; row++)
                {
                    Vector3 point = CriminalSpawn + new Vector3(-4 - lane * 1.7f, 0, 9 + row * 1.7f);
                    if (Physics.CheckCapsule(point + Vector3.up * 0.42f, point + Vector3.up * 1.35f, 0.39f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        continue;
                    float clearance = float.PositiveInfinity;
                    foreach (Peer peer in peers)
                        if (peer.Ready && peer.Pose != null)
                            clearance = Mathf.Min(clearance, (peer.Pose.pos - point).sqrMagnitude);
                    if (clearance <= bestClearance)
                        continue;
                    bestClearance = clearance;
                    best = point;
                }
            }
            return best;
        }

        private void Rebalance()
        {
            int total = CountPolice();
            int limit = AllowedPolice(CountPlayers());
            for (int i = peers.Count - 1; i >= 0 && total > limit; i--)
            {
                Peer peer = peers[i];
                if (peer.Ready && peer.Pose.police)
                {
                    SetRole(peer, false);
                    total--;
                }
            }
        }

        private int CountPolice()
        {
            int total = 0;
            foreach (Peer peer in peers)
                if (peer.Ready && peer.Pose.police) total++;
            return total;
        }

        private static bool PosicaoFinita(Vector3 posicao) =>
            CostaQuadrosDaSessao.PontoRepresentavel(posicao.x, posicao.y, posicao.z);

        private static bool ListaDaSalaValida(Frame frame)
        {
            bool temLocal = false;
            for (int i = 0; i < frame.roster.Length; i++)
            {
                RosterEntry entrada = frame.roster[i];
                if (entrada == null || entrada.id <= 0 || !PosicaoFinita(entrada.position))
                    return false;
                for (int anterior = 0; anterior < i; anterior++)
                    if (frame.roster[anterior].id == entrada.id)
                        return false;
                temLocal |= entrada.id == frame.id;
            }
            return temLocal;
        }

        private static bool ValidPoint(Vector3 point) => Finite(point.x) && Finite(point.y) && Finite(point.z)
            && point.y >= -0.9f && point.y <= 38
            && (point.x >= -153 && point.x <= 79 && point.z >= -65 && point.z <= 169 ||
                CostaCity.OnRegionalLand(point) || CostaCity.NoAltoDaMare(point) || CostaArquipelago.Terra(point));

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool Near(Vector3 a, Vector3 b, float radius) =>
            Mathf.Abs(a.y - b.y) < 1.5f && (a - b).sqrMagnitude <= radius * radius;

        internal static bool AtVendor(Vector3 point)
        {
            foreach (Vector3 vendor in CostaCity.Vendors)
                if (Near(point, vendor, 2.45f)) return true;
            return false;
        }

        private static void SetNotice(Peer peer, int code)
        {
            peer.Wire?.Send(JsonUtility.ToJson(new Frame { type = "notice", protocol = Protocol, notice = code }));
        }

        private static string FormatNotice(int code)
        {
            switch (code)
            {
                case 1: return L("All police slots are filled.", "Limite de policiais atingido.");
                case 2: return L("Police kit equipped.", "Equipamento policial liberado.");
                case 3: return L("Arrested. Items confiscated.", "Você foi preso. Itens confiscados.");
                case 4: return L("Suspect arrested.", "Suspeito preso.");
                case 5: return L("Loot added to backpack.", "Saque colocado na mochila.");
                case 6: return L("Not enough space.", "Espaço insuficiente na mochila.");
                case 7: return L("Items sold.", "Itens vendidos.");
                case 8: return L("Weapon purchased.", "Arma comprada.");
                case 9: return L("Criminal role assigned.", "Função de criminoso atribuída.");
                case 10: return L("You were hit.", "Você foi atingido.");
                case 11: return L("You respawned.", "Você voltou à cidade.");
                case 12: return L("Clear your wanted status before joining police.", "Deixe de ser procurado antes de entrar na polícia.");
                case 13: return L("Alarm triggered. Stay at the display to collect the loot.", "Alarme disparado. Fique na vitrine para pegar o saque.");
                case 14: return L("Robbery interrupted.", "Roubo interrompido.");
                case 15: return L("Police assignment complete. Reward paid.", "Ocorrência concluída. Recompensa recebida.");
                case 16: return L("Recovered items delivered. Reward paid.", "Itens recuperados entregues. Recompensa recebida.");
                case 17: return L("False alarm confirmed. Reward paid.", "Alarme falso verificado. Recompensa recebida.");
                case 18: return L("Lookout assigned. Hold the entrance.", "Você é vigia. Cubra a entrada.");
                case 19: return L("Driver assigned. Wait at the marked point.", "Você é motorista. Aguarde no ponto marcado.");
                case 20: return L("Loot handed to getaway driver.", "Saque entregue ao motorista.");
                case 21: return L("Crew sale complete. Bonus paid.", "Venda da equipe concluída. Bônus recebido.");
                case 1067: return L("The shop is closed.", "A loja está fechada.");
                case 22: return L("Preparing the robbery. Stay near the display.", "Preparando o roubo. Fique perto da vitrine.");
                case 36: return L("Transaction complete.", "Transação concluída.");
                case 37: return L("Transaction declined.", "Transação recusada.");
                case 1090:return L("Vehicle on fire. Wait before recovery.","Veículo em chamas. Aguarde a recuperação.");
                case 1091:return L("Wreck recovered at your garage.","Veículo destruído recuperado na garagem.");
                case 38: return L("Bank transfer received.", "Transferência bancária recebida.");
                case 41: return L("Bank is saving another operation. Try again.", "O banco está salvando outra operação. Tente novamente.");
                case 40: return L("Police salary deposited.","Salário policial depositado.");
                case AcaoDeOutro: return L("A squadmate is handling this objective.", "Este objetivo é de outro integrante da equipe.");
                case ConviteDaHistoria: return L("Squad campaign: join in your journal within 45 s.", "Campanha em equipe: entre pelo diário em até 45 s.");
                case PedidoHistoriaRecusado: return L("Check squad, stage, contacts and pending saves.", "Confira esquadrão, etapa, contatos e salvamentos pendentes.");
                case EtapaHistoriaSalva: return L("Stage saved.", "Etapa salva.");
                case 39: return L("Campaign checkpoint saved.","Progresso da campanha salvo.");
                case 82: return L("The witness was hit.", "A testemunha foi ferida.");
                case 83: return L("The office lift has lost power. Take the stairs.", "O elevador ficou sem energia. Use as escadas.");
                case 84: return L("The terminal triggered the alarm.", "O terminal disparou o alarme.");
                case 85: return L("A mission ally was hit.", "Um aliado da missão foi ferido.");
                case 86: return L("You arrived near the room host.", "Você chegou perto do anfitrião da sala.");
                case AvisoFugaDispensada:
                case AvisoFugaConcluida:
                case AvisoFugaLiberada:
                case AvisoFugaOcupada:
                case AvisoFugaSoloGanha:
                case AvisoFugaSoloCela:
                case AvisoFugaSoloPatio: return AvisoDaFuga(code);
                case 87: return L("No safe meeting spot; using the regular spawn.", "Sem ponto seguro para encontro; você entrou no ponto inicial.");
                case 42: return L("Beach football invite is unavailable.", "Convite para o futebol indisponível.");
                case 43: return L("Wardrobe update was declined.", "A alteração no guarda-roupa foi recusada.");
                case EscapedHeatNotice: return L("Police evaded.", "Polícia despistada.");
                case SurvivedSiegeNotice: return L("Siege survived.", "Cerco sobrevivido.");
                case GolpeEquipeInsuficiente: return L("Heists need 2–4 squad members on a supported version.", "Golpes exigem 2–4 pessoas no esquadrão com suporte a golpes.");
                case FestaConcluida: return L("The waterfront festival is open!", "A festa da orla está aberta!");
                case EntregaOrlaPaga: return L("Delivery complete. Both players were paid.", "Entrega concluída. A dupla recebeu a recompensa.");
                case EntregaOrlaPagamentoPendente: return L("Payment unavailable. Try delivering again.", "Pagamento indisponível. Tente entregar de novo.");
                case CargoDeliveredNotice: return L("Valuable cargo delivered. Reward paid.", "Carga valiosa entregue. Recompensa recebida.");
                case TemporadaReiniciada: return L("New championship season started.", "Nova temporada do campeonato iniciada.");
                case TemporadaReinicioRecusado: return L("Cannot start a new season right now.", "Não foi possível iniciar uma nova temporada agora.");
                case AvisoAbastecido: return L("Tank filled.", "Tanque abastecido.");
                case AvisoRevisado: return L("Vehicle serviced.", "Revisão concluída.");
                case AvisoServicoRecusado: return L("Service declined. Check the bay and cash.",
                    "Serviço recusado. Confira a vaga e o dinheiro.");
                case VehiclePurchasedNotice: return L("Vehicle sent to your garage.", "Veículo entregue na sua garagem.");
                default: return CostaInteriors.Notice(code);
            }
        }

        private static Frame Parse(string text)
        {
            try { return JsonUtility.FromJson<Frame>(text); }
            catch (ArgumentException) { return null; }
        }

        private void LoadIdentity()
        {
            clientIdentity = new RSACryptoServiceProvider(2048);
            const string key = "CostaResumeIdentity";
            string saved = PlayerPrefs.GetString(key, "");
            if(saved.Length!=0)clientIdentity.FromXmlString(saved);
            var publica=clientIdentity.ExportParameters(false);
            // O protocolo aceita exatamente RSA 2048, e expoente 65537.
            // Arquivo incompatível NÃO deve ser trocado silenciosamente:
            // saldos/saves online dependem da identidade original.
            if(publica.Modulus?.Length!=256||publica.Exponent?.Length!=3||
                publica.Exponent[0]!=1||publica.Exponent[1]!=0||publica.Exponent[2]!=1)
                throw new CryptographicException("Invalid local identity format.");
            // PublicOnly não é confiável em todos os provedores. Confirmar
            // que a chave privada pode ser exportada, sem guardar outra cópia.
            var privada=clientIdentity.ExportParameters(true);
            try
            {
                if(privada.D is not {Length:>0}||privada.P is not {Length:>0}||privada.Q is not {Length:>0})
                    throw new CryptographicException("Missing local private key.");
            }
            finally
            {
                Limpar(privada.D);Limpar(privada.P);Limpar(privada.Q);
                Limpar(privada.DP);Limpar(privada.DQ);Limpar(privada.InverseQ);
            }
            static void Limpar(byte[] dados){if(dados!=null)Array.Clear(dados,0,dados.Length);}
            if(saved.Length==0)
            {
                PlayerPrefs.SetString(key, clientIdentity.ToXmlString(true));
                PlayerPrefs.DeleteKey("CostaResumeKey");
                PlayerPrefs.Save();
            }
        }

        private bool SendIdentity(string challenge)
        {
            if (identitySent || clientIdentity == null || challenge == null || challenge.Length != 44 ||
                retomandoConexao && (!InstanciaValida(idInstancia) || !voltarSemReserva && perfilRetomada <= 0))
                return false;
            try
            {
                byte[] nonce = Convert.FromBase64String(challenge);
                if (nonce.Length != 32)
                    return false;
                identitySent = true;
                RSAParameters identityKey = clientIdentity.ExportParameters(false);
                Send(new Frame
                {
                    type = "hello", protocol = Protocol, frota = assinaturaDaFrota, name = playerName, password = clientPassword,
                    atividadesDaSala=true,rondasUrbanas=true,temLojasExtras=true,suporteMareAlta=true,
                    estadoCompactoKcp=connection?.PermitirRecepcaoCompacta()==true,
                    encontroDoConvite = this.encontroDoConvite && !retomandoConexao,
                    id = retomandoConexao && !voltarSemReserva ? perfilRetomada : 0,
                    instanciaDaSala = retomandoConexao ? idInstancia : null,
                    publicKey = Convert.ToBase64String(identityKey.Modulus),
                    signature = Convert.ToBase64String(clientIdentity.SignData(nonce, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                });
                return true;
            }
            catch (Exception error) when (error is FormatException or CryptographicException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }

        private static bool VerifyIdentity(byte[] nonce, Frame frame, out string key)
        {
            key = null;
            if (frame.type != "hello" || frame.protocol != Protocol || nonce == null
                || frame.publicKey?.Length != 344 || frame.signature?.Length != 344)
                return false;

            try
            {
                byte[] modulus = Convert.FromBase64String(frame.publicKey);
                byte[] signature = Convert.FromBase64String(frame.signature);
                byte[] exponent = { 1, 0, 1 };
                if (modulus.Length != 256 || signature.Length != 256)
                    return false;
                using var verifier = new RSACryptoServiceProvider();
                verifier.ImportParameters(new RSAParameters { Modulus = modulus, Exponent = exponent });
                if (!verifier.VerifyData(nonce, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                    return false;
                key = Convert.ToBase64String(modulus);
                return true;
            }
            catch (Exception error) when (error is FormatException or CryptographicException or ArgumentException or NotSupportedException)
            {
                return false;
            }
        }

        private static string SafeName(string value)
        {
            if (value == null)
                return "Santa Luz";
            char[] buffer = new char[20];
            int count = 0;
            for (int i = 0; i < value.Length && count < 20; i++)
            {
                char ch = value[i];
                if (char.IsLetterOrDigit(ch) || ch == ' ' || ch == '-' || ch == '_')
                    buffer[count++] = ch;
            }
            int start = 0;
            while (start < count && buffer[start] == ' ') start++;
            while (count > start && buffer[count - 1] == ' ') count--;
            return count > start ? new string(buffer, start, count - start) : "Santa Luz";
        }

        private void Send(Frame frame)
        {
            // Só comandos cujos consumidores usam estes cinco campos. Não projetar
            // transações, autenticação ou outros pedidos com estado adicional.
            if (frame.type is "chaos_drive" or "football_input" or "ilha_nadar" or
                "barco_pilotar" or "banda_nota" or "citizen_threat")
            {
                entradaCurta.type = frame.type;
                entradaCurta.index = frame.index;
                entradaCurta.amount = frame.amount;
                entradaCurta.option = frame.option;
                entradaCurta.direction = frame.direction;
                connection?.Send(JsonUtility.ToJson(entradaCurta));
                return;
            }
            frame.protocol = Protocol;
            connection?.Send(JsonUtility.ToJson(frame));
        }

        internal void PedirLanche(int acao, int saldo, long ultimoPedido) => Send(new Frame
        {
            type = "comercio_" + acao, index = saldo,
            comercio = new CostaComercio.Conta { proximoLanche = ultimoPedido }
        });

        internal void Request(string type, int index = 0)
        {
            if (type == "sell")
            {
                Send(new Frame { type = type, index = index, transaction = NextTransaction() });
                return;
            }
            pedidoCurto.type = type;
            pedidoCurto.index = index;
            connection?.Send(JsonUtility.ToJson(pedidoCurto));
        }

        internal void Equip(int weapon, int sequence) =>
            Send(new Frame { type = "equip", index = weapon, equipSequence = sequence });

        internal void Fire(int weapon, Vector3 direction, Avatar pose, int lado = 0) =>
            Send(new Frame { type = "fire", index = weapon, direction = direction, pose = pose, option = lado });

        internal void ExitVehicle(int side) => Request("exit", side);

        private static Task DiscardConnection(Task<CostaWire> task) =>
            CostaPosseDaSala.LiberarPendente(task, wire =>
            {
                wire.Dispose();
                return Task.CompletedTask;
            });

        private CostaLedger bancoEncerrando;
        private float tentarPagamentosAte;

        internal void ConcluirBancoDaSalaEncerrada()
        {
            var banco = bancoEncerrando;
            if (banco == null) return;
            banco.FinishBank();
            if (banco.BankWritePending) return;
            float agora = Time.unscaledTime;
            if (agora < tentarPagamentosAte && banco.TemServicoVolatil)
            {
                banco.ProcessarServicos(agora);
                if (banco.TemServicoVolatil) return;
            }
            if (!banco.GravarCondicaoVeicular() && agora < tentarPagamentosAte) return;
            bancoEncerrando = null;
        }

        // O fim definitivo também pode vir por descarte direto (troca de
        // partida, erro de cena), não apenas pelo botão Sair do menu.
        private string instanciaLanEncerrada;
        private void EncerrarAnuncioLan()
        {
            if(!Hosting||!hostedPublicRoom||internetRoom!=null||norayRoom!=null||hostedTcpPort<=0||
                string.IsNullOrEmpty(idInstancia)||instanciaLanEncerrada==idInstancia)return;
            instanciaLanEncerrada=idInstancia;
            CostaRoomBrowser.BroadcastClosedLan(hostedTcpPort,Protocol,idInstancia);
        }

        public void Dispose()
        {
            joinRetryAt = -1f;
            joinRetryAttempt = 0;
            joinRetryTarget = default;
            try{EncerrarAnuncioLan();}
            finally{DisposeInternal(terminando:false);}
        }

        internal void PrepararSaidaDaSala()
        {
            EncerrarAnuncioLan();
            internetRoom?.PrepararSaidaVoluntaria();
            EncerrarAnuncioMps();
        }

        private bool TentarRepetirEntrada(float now, CostaInternetRoom.JoinFailureKind kind)
        {
            if (requestedHost || explicitLeave || retomandoConexao ||
                joinRetryTarget.Address == null || joinRetryAttempt >= MaxJoinRetries)
                return false;
            var alvo = joinRetryTarget;
            int tentativa = joinRetryAttempt + 1;
            float espera = tentativa == 1 ? 1.0f : tentativa == 2 ? 2.0f : 3.5f;
            Dispose();
            joinRetryTarget = alvo;
            joinRetryAttempt = tentativa;
            joinRetryAt = now + espera;
            status = kind == CostaInternetRoom.JoinFailureKind.Migrating
                ? L($"Room transitioning… retrying ({tentativa}/{MaxJoinRetries})",
                    $"Sala em transição… tentando novamente ({tentativa}/{MaxJoinRetries})")
                : L($"Server waking up… retrying ({tentativa}/{MaxJoinRetries})",
                    $"Servidor acordando… tentando novamente ({tentativa}/{MaxJoinRetries})");
            return true;
        }

        internal void DisposeForShutdown()
        {
            var relay = internetRoom;
            var mpsHost = mpsAnuncioDoHost;
            var ultimoPulso = pulsoDoHostMps;
            try
            {
                EncerrarAnuncioLan();
                relay?.PrepararSaidaVoluntaria();
                if (mpsHost != null)
                {
                    mpsAnuncioDoHost = null;
                    pulsoDoHostMps = null;
                    if (ReferenceEquals(mpsSession, mpsHost)) mpsSession = null;
                    CostaFriends.SetFriendsRoom(null, null, 0, 0);
                    CostaFriends.RetirarConvitesDaSala(CostaMpsRooms.InvitePrefix + mpsHost.Code);
                }
            }
            finally
            {
                EsquecerSalaAnterior();
                DisposeInternal(terminando: true);
                relay?.FlushShutdown(800);
                if (mpsHost != null)
                    CostaMpsRooms.EncerrarAnfitriaoComEspera(mpsHost, ultimoPulso, 800);
            }
        }

        internal void EncerrarAnuncioMps()
        {
            var host=mpsAnuncioDoHost;
            var ultimoPulso=pulsoDoHostMps;
            mpsAnuncioDoHost=null;
            pulsoDoHostMps=null;
            if (host == null) return;
            if (ReferenceEquals(mpsSession, host)) mpsSession = null;
            CostaFriends.SetFriendsRoom(null, null, 0, 0);
            CostaFriends.RetirarConvitesDaSala(CostaMpsRooms.InvitePrefix + host.Code);
            _=CostaMpsRooms.EncerrarAnfitriao(host,ultimoPulso);
        }

        private void DisposeInternal(bool terminando)
        {
            EncerrarAnuncioMps();
            AnuncioSuspenso = false;
            migrationAt = -1f;
            migrationRetryUntil = 0f;
            possePendente = null;
            MigracaoDeGolpeInterrompida = false;
            LimparPlanosDeGolpe();
            LimparTokensDeDinheiro();
            LimparConvocacoesDaGaragem();
            ClearCampaignAuthority();
            ResetCitizensBridge();
            if (traffic != null) traffic.ContatoDaFrota = null;
            if (policiaDaSessao != null) policiaDaSessao.ContatoDeViatura = null;
            ResetPoliceBridge();
            ResetEventosBridge();
            ResetContratosBridge();
            UltimoSinal = default;
            ResetCargoEvent();
            LimparAtividadesDaSala();
            LimparEntregaOrla();
            LimparDuplaDaSala();
            DuplaNaSala = null;
            LimparMareAltaHost();
            MareAltaNaSala = null;
            MareAltaPodeEntrar = false;
            ResetTravessia();
            clubeHost = new CostaSede.Configuracao();
            ClubeDaSessao = null;
            EstiloCasa = EstiloGaragem = 0;
            ComercioRecebido = default;
            CadernoRecebido = default;
            NoticiasRecebidas = null;
            InicioDaAusencia = 0;
            noticiasDaSala.Clear();
            world.noticias = null;
            noticiasMudaram = false;
            bufferDoMundo = Array.Empty<byte>();
            criadorHost = new CostaProvas.Criador();
            ProvaRecebida = null;
            temporadaHost = new CostaTemporada();
            TemporadaRecebida = null;
            RachaRecebido = null;
            Servico21Recebido = null;
            RachaDisponivel = false;
            Carga21Disponivel = false;
            Carga21Recebida = null;
            GuinchoRealRecebido = null;
            GuinchoRealDisponivel = false;
            reboques21.Clear();
            BandaRecebida = null;
            bandaHost = new CostaBanda();
            System.Array.Clear(mesasDoBairro, 0, mesasDoBairro.Length);
            JogoDoBairro = null;
            idDaMesa = 0;
            equipeNaufragio.Clear();
            NaufragioRecebido = etapaNaufragio = CostaNaufragio.Etapa.Pedido;
            ArDoMergulho = 0f;
            TemporalDaOrla = temporalDaOrlaHost = 0f;
            destinoRetomada = null;
            idInstancia = null;
            perfilRetomada = 0;
            VoiceSession = "";
            suspendeuConectado = retomandoConexao = voltarSemReserva = false;
            janelaRetomada = proximaRetomada = 0f;
            tentativasRetomada = 0;
            PasswordRejected = false;
            SalaDeEntradaFechada = false;
            var anunciando = creatingMpsSession;
            creatingMpsSession = null;
            mpsCancellation?.Cancel();
            mpsCancellation?.Dispose();
            mpsCancellation = null;
            if (anunciando != null)
                _ = CostaPosseDaSala.LiberarPendente(anunciando, CostaMpsRooms.EncerrarAnfitriao);
            mpsHostAttempted = false;
            if (mpsSession != null)
            {
                _ = CostaMpsRooms.Leave(mpsSession);
                mpsSession = null;
            }
            interiors?.UseLocalWorld(false);
            clientIdentity?.Dispose();
            clientIdentity = null;
            identitySent = encontroDoConvite = false;
            if (listener != null)
            {
                listener.Stop();
                listener = null;
                foreach (CostaVehicle vehicle in sceneVehicles)
                    vehicle.FollowPresentation();
            }
            connection?.Dispose();
            connection = null;
            connectionCancellation?.Cancel();
            connectionCancellation?.Dispose();
            connectionCancellation = null;
            if (connecting != null)
                _ = DiscardConnection(connecting);
            connecting = null;
            internetRoom?.Dispose();
            internetRoom = null;
            norayRoom?.Dispose();
            norayRoom = null;
            RelayAddress = "";
            foreach (Peer peer in peers)
                peer.Wire.Dispose();
            FecharFugaPrisao(sucesso: false, avisar: false);
            peers.Clear();
            primeiroParNoProximoQuadro = 0;
            ResetFootball();
            ResetChaos();
            active.Clear();
            disconnected.Clear();
            expiredResumes.Clear();
            falhasSenhaSala.Clear();
            criacoesContaSala.Clear();
            contasVistasNaSessao.Clear();
            Array.Clear(restock, 0, restock.Length);
            Array.Clear(robbers, 0, robbers.Length);
            Alarms = null;
            ResetActivities();
            scenery?.Reset();
            traffic?.Reset();
            trafficTarget = null;
            cityEventTarget = null;
            world.traffic = null;
            proximoRetornoDaFrota21 = 0f;
            world.cityEvent = null;
            world.territoryOwners = null;
            world.territoryContested = -1;
            surfaceEvents.Clear();
            lastHarm = lastPressure = 0;
            HitMarkerOutcome = ResultadoDisparo.Legado;
            LastHitMarker = lastBlockMarker = 0;
            HitMarkerPending = BlockMarkerPending = HitMarkerKill = false;
            Harm = default;
            Pressure = null;
            Players = Array.Empty<Avatar>();
            Cars = null;
            ResetInterest();
            ConviteDeEsquadrao = null;
            ConvitesDeEsquadraoDisponiveis = false;
            politicasEsquadrao.Clear();
            EncontroAtual = null;
            encontroHost = null;
            EncontroDisponivel = GuiaDoEncontro = false;
            idEncontro = 0;
            PodeSilenciarChat = false;
            chatSilenciado.Clear();
            chatLog.Clear();
            world.quadroDaSessao = 0;
            quadrosRecebidos.Limpar();
            Sites = null;
            Local = null;
            SideJob = null;
            FugaPrisao = null;
            SalaTemFugaPrisao = SalaTemFugaSolo = false;
            FugaSolo = null;
            Bag.Clear();
            FashionOwned = FashionHomes = 0;
            nextIdentity = 0;
            identity = 0;
            if (terminando)
            {
                var ultimoLivro = ledger ?? bancoEncerrando;
                ultimoLivro?.FinalizarGravacoesNaInterrupcao(80);
                ultimoLivro?.GravarCondicaoVeicular();
                bancoEncerrando = null;
            }
            else
            {
                ledger?.FinishBank();
                if (ledger != null && (ledger.BankWritePending || ledger.TemServicoVolatil || !ledger.GravarCondicaoVeicular()))
                {
                    bancoEncerrando = ledger;
                    tentarPagamentosAte = Time.unscaledTime + 2.5f;
                }
            }
            ResetParkourRaces();
            CondicaoVeicularDoPiloto = 0;
            proximaGravacaoDaFrotaOnline = 0f;
            ledger = null;
            nextTransaction = BankPersonal = BankBusiness = 0;
            StaminaRefill = 0;
            BankHistory = null;
            Narrative = null;
            nextPose = 0;
            nextSnapshot = 0;
            hasWorldHour = false;
            TerritoryOwners = null;
            TerritoryContested = -1;
            noticeEvents.Clear();
            avisosLevesPendentes = 0;
            noticeUntil = 0;
            status = "";
        }
    }
}
