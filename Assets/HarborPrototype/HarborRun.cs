using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;
using TouchControl = CostaLivre.CostaTouch.Control;
using Cue = CostaLivre.CostaEffects.Cue;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    public sealed partial class HarborRun : MonoBehaviour
    {
        private enum FieldOverlay { None, Map, Shop, Bag, Vendor, Elevator, Bank, Workshop, Campaign, Dealership, Garage, Football, Fashion, PlacarDaOrla, Sede, Decoracao, JogosBairro, Comercio, Investigacao, Provas, Temporada, Banda, Frete, BancoDasMares, Heists, Encontros, Profissoes, Criadores23, Missoes23, Corridas23, Achados24, Especiais }
        private enum RunState { FindCargo, Escape, Delivered, Caught }

        [SerializeField] private Camera followCamera;
        [SerializeField] private Light sun;
        [SerializeField] private Volume volume;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private Shader blockoutShader;

        private static readonly Vector3[] GuardPosts = { new(18, 0, 18), new(7, 0, 0), new(-47, 0, 96), new(-63, 0, 95), new(-30, 0, 73), new(-81, 0, 94) };
        private const float InteractionRadius = 1.8f;
        internal const float FullStamina = 3.8f;
        private const float DefaultFov = 66f;
        private float FovBaseAtual => menu != null ? menu.FovBase : DefaultFov;
        private const float CameraWallCushion = .45f;
        [Header("Aceleração a pé")]
        [SerializeField] private AnimationCurve footAcceleration = new(
            new Keyframe(0f, 32f, 0f, 0f),
            new Keyframe(.35f, 39f, 0f, 0f),
            new Keyframe(1f, 24f, -14f, 0f));
        [SerializeField] private AnimationCurve footBraking = new(
            new Keyframe(0f, 32f, 0f, 14f),
            new Keyframe(.55f, 41f, 16f, 16f),
            new Keyframe(1f, 48f, 10f, 0f));

        private const float FootInputBuffer = .20f;
        private static readonly Vector3 MenuActorPosition = new(0, 0, -1200f);

        private readonly InputAction[] weaponSlots = new InputAction[3];
        private HarborBlockout harbor;
        private CostaPlanarRoadReflection planarRoadReflection;
        private CostaTraffic traffic;
        private CostaVenueLife venues;
        private CostaWorldInteractive worldInteractive;
        private CostaPoliceSystem policeSystem;
        private CostaTerritorySystem territories;
        private CostaEmpireSystem empireSystem;
        private CostaCrewSystem crewSystem;
        private readonly CostaDuoSystem duoSystem = new();
        private readonly CostaWitnessPhone witnessPhone = new();
        private readonly CostaOrlaGram orlaGram = new();
        private CostaSpikeStrips spikeStrips;
        private CostaRadio radio;
        private CostaArmoredTruck armoredTruck;
        private readonly CostaStreetEncounters streetEncounters = new();
        private CostaWildlife wildlife;
        private int CurrentDirtyCash => session?.Online == true ? session.DirtyCash : jobs?.Account?.dirtyCash ?? 0;
        // Delegados em cache (atribuídos uma vez no Awake) para não alocar lambdas por frame.
        private System.Action<string> avisoMundial;
        private System.Action<int, string> alarmeSilencioso;
        private System.Action<Vector3, int> danoSeguranca;
        private System.Action alertaFurtivo;
        private System.Func<int, int, string, bool> territorioMudou;
        private System.Func<int, string, bool> rendaTerritorio;
        private System.Func<int, bool> gravarEncontroDeRua, gravarSaqueDoBlindado;
        private System.Func<CostaEmpireSave, int, bool> gravarCicloDoImperio;
        private CostaLivingWorld livingWorld;
        private readonly CostaDiretorEventos diretorEventos = new CostaDiretorEventos();
        private CostaEventosMundo eventosMundo;
        private CostaEventoCidadeFrame eventoCidadeAtual;
        private CostaSideJobs sideJobs;
        private CostaMinigames minigames;
        private CostaBeachFootball football;
        private HarborWeather atmosphere;
        private readonly CostaOpticaTela opticaDaCena = new();
        private CostaCity city;
        private CostaJobs jobs;
        private CostaEncounter encounter;
        private CostaRobberies robberies;
        private CostaHostageSystem hostages;
        private CostaStealthHeist stealthHeist;
        private int soloLootSite = -1;
        private float soloLootProgress;
        private CostaMap cityMap;
        private CostaGunShop gunShop;
        private FieldOverlay overlay;
        private CostaTouch touch;
        private CostaPadBindings padBindings;
        private InputAction mapKey;
        private InputAction bagKey;
        private InputAction crouchKey;
        private CostaSession session;
        private int soloSeat = -1;
        private int soloLift = -1;
        private int liftPicker = -1;
        private float nextSoloTreatment;
        private string interiorNotice = "";
        private float interiorNoticeUntil;
        private int CurrentSeat => session.Online ? session.Local.seat : soloSeat;
        private int CurrentLift => session.Online ? session.Local.lift : soloLift;
        private GUIStyle elevatorButton;
        private GUIStyle floatingIconStyle;
        private GUIStyle floatingItemStyle;
        private CostaOnlinePanel onlinePanel;
        private CostaRemoteView remotes;
        private CostaBagPanel bagPanel;
        private CostaLook localLook;
        private CostaLook menuLook;
        private bool wasOnline;
        private bool cancelarRetomada;
        private bool enteredOnlineWorld;
        private int equipSequence;
        private int queuedEquip = -1;
        private bool soloResumable;
        private bool soloHarborJob;
        private RunState soloState;
        private Vector3 soloPosition;
        private float soloYaw;
        private float soloPitch;
        private float soloEscapeElapsed;
        private int soloWantedLevel;
        private CostaRastroPolicial soloRastro;
        private float soloRastroEm, soloCerco;
        private int soloPico;
        private float soloCrimeRemaining;
        private CostaVehicle soloContractCar;
        private Vector3 soloContractCarPosition;
        private float soloContractCarYaw;
        private CostaVehicle soloDrivenCar;
        private Vector3 soloDrivenPosition;
        private float soloDrivenYaw;
        private bool pausedForFocus;
        private CostaDesconexaoControle desconexaoControle;
        private float escalaAntesDesconexao = 1f;
        private GUIStyle estiloDesconexao;
        private bool wasPolice;
        private bool crouching;
        private bool walking;
        private bool runningPose;
        private bool aimingPose;
        private int netRevision = -1;
        private int staminaRefill;
        private int pendingBuy = -1;
        private const int LimiteDeConfirmacaoDeCompra = 1500;
        private enum CompraImportante { Imovel, Veiculo, Oficina, Loja }
        private (CompraImportante tipo, int item, long variante, bool banco, int valor) compraPedida;
        private float confirmacaoCompraAte;

        private bool CompraAguardando(CompraImportante tipo, int item, long variante, bool banco, int valor) =>
            valor >= LimiteDeConfirmacaoDeCompra && Time.unscaledTime < confirmacaoCompraAte &&
            compraPedida == (tipo, item, variante, banco, valor);

        private bool ConfirmarCompraImportante(CompraImportante tipo, int item, long variante, bool banco, int valor)
        {
            if (valor < LimiteDeConfirmacaoDeCompra || CompraAguardando(tipo, item, variante, banco, valor))
            {
                CancelarConfirmacaoCompra();
                return true;
            }

            compraPedida = (tipo, item, variante, banco, valor);
            confirmacaoCompraAte = Time.unscaledTime + 4f;
            return false;
        }

        private void CancelarConfirmacaoCompra()
        {
            compraPedida = default;
            confirmacaoCompraAte = 0f;
        }
        private float nextReloadRequest;
        private int appliedSelection;
        private CostaBag CurrentBag => session.Online ? session.Bag : jobs.Bag;
        private int CurrentCash => session.Online ? session.Cash : jobs.Credits;
        private bool IsPolice => session?.Online == true && session.Local.police;
        private System.Action closeOverlay;
        private CostaVehicle[] cars, soloFleet, networkFleet;
        private readonly CostaSideJobs[] corridasVisiveis = new CostaSideJobs[CostaVehicle.FrotaOnlineSize];
        private CostaVehicle car;
        private readonly CostaVehicleMotion vehicleMotion = new();
        private CostaBindings bindings;
        private InputAction jobsBoard;
        private System.Action<int> selectJob;
        private bool harborJob;
        private HarborArsenal arsenal;
        private CostaEffects effects;
        private CostaUrbanAudio urbanAudio;
        private CostaAudioDirector audioDirector;
        private CostaTireTracks tireTracks;
        private CostaVivoxVoice vivoxVoice;
        private InputAction pushToTalkKey;
        private int pushToTalkBindingIndex = -1;
        private readonly CostaAchievements achievements = new();
        private readonly CostaProgression progression = new();
        private bool HasSoloPerk(CostaProgression.Perk perk) => session?.Online != true && progression.Has(perk);
        private float StaminaMultiplier => HasSoloPerk(CostaProgression.Perk.Stamina) ? 1.35f : 1f;
        private float MaxStamina => FullStamina * StaminaMultiplier;
        private int ShopPrice(int price) => HasSoloPerk(CostaProgression.Perk.Influence)
            ? Mathf.RoundToInt(price * .85f) : price;
        private string socialToastText = "";
        private float socialToastUntil;
        private bool saidaDaSalaNoToast;
        private GUIStyle socialToastStyle;
        private float hurtPulse;
        private float ladoDoImpulso;
        private readonly CostaIndicadorDeDano indicadorDeDano = new();
        private HarborWeather.Conditions worldWeather;
        private CostaCitizenWeather climaDosMoradores;
        private CostaMotofreteDaOrla motofreteDaOrla;
        private float cityNight;
        private float lastCarNight = -1f;
        private float lastCarGrip = -1f;
        private bool pisoRegional;
        private float proximaAderencia;
        private float nextStreetLightUpdate;
        private Vector3 lastStreetLightViewer;
        private Vector3? lastStreetLightViewerP2;
        private int lastStreetLightBudget = -1;
        private CostaScore score;
        private readonly CostaTransitions transitions = new();
        private readonly CostaDeathScreen deathScreen = new();
        private int shownCompletion;
        private Light menuKey, menuFill;
        private CostaEffects.Footfalls footfalls;
        private readonly CostaHaptics haptics = new();
        private float engineThrottle;
        private bool vehicleBraking;
        private GameObject cargo;
        private GameObject cargoPack;
        private CharacterController player;
        private Transform playerModel;
        private HarborCharacter playerBody;
        private HarborCharacter menuBody;
        private Transform menuStage;
        private Quaternion offsetDaMaoDaPrevia;
        private bool previaImovelDoMenu;
        private double soloDaySeconds;
        private CostaCinematics cinematics;
        private readonly CostaTitleBackdrop titleBackdrop = new();
        private float titleShownAt;
        private bool cityTitleVisible;
        private bool soloConnectionPending;
        private HarborMenu menu;
        private Transform menuWeaponMount;
        private Transform[] menuWeapons;
        private System.Action deploy;
        private System.Action resume;
        private System.Action quit;
        private System.Action returnHome;
        private bool inMenu;
        private bool pauseMenu;
        private bool enteredRun;
        private NavMeshData navMesh;
        private AsyncOperation navigationBuild;
        private NavMeshDataInstance navMeshInstance;
        private InputActionAsset controls;
        private readonly CostaRodaRadial rodaRadial = new();
        private readonly CostaCartaoMissao cartaoMissao = new();
        private float lbSeguradoPor;
        private bool lbAbriuRoda;
        private bool rodaAbertaPorControle;
        private InputAction move, dashKey, grappleKey, switchKey, cameraModeKey, radioNextKey, radioPrevKey;
        private InputAction sprint;
        private InputAction interact, buzina;
        private float buzinaEm;
        private InputAction look;
        private InputAction shoot;
        private InputAction aim;
        private InputAction accelerate;
        private InputAction reverse;
        private InputAction reload;
        private InputAction nextWeapon;
        private InputAction previousWeapon;
        private InputAction restart;
        private InputAction openMenu;
        private InputAction jump;
        private InputAction roll;
        private InputAction vehicleKey;
        private InputAction threatenKey;
        private InputAction holsterKey;
        private HarborHud hud;
        private RunState state;
        private float yaw;
        private float verticalSpeed;
        private Vector3 knockbackVelocity;
        private float knockbackTimer;
        private CostaQueda quedaDoJogador;
        private Vector3 eixoDeQueda;
        private float jumpClock;
        private float jumpBufferedUntil, rollBufferedUntil, attackBufferedUntil;
        private int bufferedAttackSlot = -1;
        private CostaJanelaDeAcao janelaDeAcao;
        private float landing;
        private float landingDuration = 0.14f;
        private float landingSeverity;
        private float nextMovementDust;
        private float airbornePeak;
        private Vector3 groundVelocity;
        private float wallReaction;
        private float cameraImpulse;
        private HarborCharacter.Gesture gesture;
        private Vector3 gestureTarget;
        private float gestureEnds;
        private float impactStrength;
        private float pesoDaEspiada;
        private Vector3 ultimaEspiada;
        private float hitstopUntil;
        private float lastHitStopAt = -10f;
        private float lastGroundedAt = -1f;
        private float lastInputTime;
        private bool afkActive;
        private bool wasHitVisible;
        private bool wasKillVisible;
        private int pursuitPeak;
        private float siegeSeconds;
        private CostaJanelaDeLimpeza janelaDeLimpeza;
        private AsyncOperation limpezaDeAssets;
        private static readonly ProfilerMarker PerfilLimpeza25 = new("CL2.Memoria.InicioDaLimpeza");
        private static readonly ProfilerMarker PerfilNavColisoes = new("CL2.Carga.NavColisoesFatia");
        private static readonly ProfilerMarker PerfilNavSolicitacao = new("CL2.Carga.NavSolicitacao");
        private static readonly ProfilerMarker PerfilNavVinculo = new("CL2.Carga.NavVinculo");
        private CostaCampaignRunner campaignRunner;
        private CostaWorldBeacon worldBeacon;
        private CostaWorldBeacon balizaGpsPessoal;
        private Vector3 destinoDaBaliza,pisoDaBaliza;
        private bool destinoDaBalizaValido, pisoDaBalizaValido;
        private float proximaSondaDaBaliza;

        private bool PisoDaBalizaPessoal(Vector3 destino)
        {
            float agora=Time.unscaledTime;
            if(!destinoDaBalizaValido||!destino.Equals(destinoDaBaliza)||agora>=proximaSondaDaBaliza)
            {
                destinoDaBaliza=destino;
                destinoDaBalizaValido=true;
                proximaSondaDaBaliza=agora+1f;
                pisoDaBalizaValido=NavMesh.SamplePosition(destino,out var hit,1.2f,NavMesh.AllAreas);
                if(pisoDaBalizaValido)
                {
                    var d=hit.position-destino;
                    pisoDaBalizaValido=CostaCaminhadaNoMapa.BalizaPisoValido(d.x*d.x+d.z*d.z,d.y);
                    pisoDaBaliza=hit.position;
                }
            }
            return pisoDaBalizaValido;
        }
        private void AtualizarBalizaGpsPessoal()
        {
            if(menu!=null&&cityMap?.PontoDaBalizaPessoal is Vector3 destino&&player!=null&&
                Lazer22Livre&&Application.isFocused&&!photoActive&&!trocandoSlot&&!blockingWorldLoad&&!worldLoading&&!worldLoadFailed&&
                !UsandoPlanoSolo&&!AberturaAtiva&&!pursuit&&wantedLevel==0&&LazerExclusivoDisponivel()&&
                !BecoAtivo&&!EventoSantaLuzAtivo&&menu.HudMode!=HarborHud.Mode.Minimal)
            {
                var delta=destino-player.transform.position;
                if(CostaCaminhadaNoMapa.BalizaPerto(delta.x*delta.x+delta.z*delta.z,delta.y))
                {
                    var rota=RotaVisualDaPartida(null);
                    if(!rota.Obrigatorio.HasValue&&!rota.Missao.HasValue&&PisoDaBalizaPessoal(destino))
                    {
                        balizaGpsPessoal??=new CostaWorldBeacon(transform,new Color(.22f,.88f,.80f));
                        balizaGpsPessoal.Set(pisoDaBaliza);
                        balizaGpsPessoal.Update(Time.unscaledTime);
                        return;
                    }
                }
            }
            balizaGpsPessoal?.Set(null);
            if(!worldReady||trocandoSlot||worldLoading||blockingWorldLoad||cityMap?.PontoDaBalizaPessoal==null)
                destinoDaBalizaValido=pisoDaBalizaValido=false;
        }
        private readonly CostaJuicePerseguicao juicePerseguicao = new CostaJuicePerseguicao();
        private float displayedReload = -1;
        private int armaDaRecargaExibida = -1;
        private float rollClock;
        private float rollGroundLost;
        private float rollCooldown;
        private bool grounded;
        private Vector3 rollDirection;
        private float pitch;
        private float boomDistance;
        private float shoulder = 1;
        private float shoulderSide = 1;
        private float cameraAim;
        private float cameraHeight;
        private float perspectiveExposure;
        private float vehicleCameraBlend;
        private float reverseCameraBlend;
        private float vehicleLookUntil, olharCabineAte;
        private Vector2 olharCabine;
        private CostaVehicle ultimoVeiculoDaCamera;
        private float vehicleFrameSpeed, vehicleCameraRoll, vehicleCurveLook;
        private Vector3 cameraLead;
        private Vector3 cameraLeadVelocity;
        private readonly RaycastHit[] cameraHits = new RaycastHit[12];
        private InputAction shoulderSwap;
        private float stamina;
        private float sprintRecoveryDelay;
        private float escapeStartedAt;
        private float nextPortSave;
        private float escapeSeconds;
        private bool sprintToggled;
        private bool crouchToggled;
        private bool gamepad;
        private Gamepad promptGamepad;
        private bool pursuit;
        private float blockedExitUntil;
        private int wantedLevel;
        private bool recoveryMissionStar;
        private bool soloRecoveryMissionStar;
        private float nextCrime;
        private float arrestProgress;
        private bool bootReady;
        private CostaUiClickAudio uiClickAudio;

        private void Awake()
        {
            if (CostaLauncherSocial.IsCompanion || CostaLauncherSocial.ProfileUnavailable)
            {
                enabled = false;
                return;
            }
            // Registre antes de ler saves, criar UI ou compilar materiais.
            // Se a execução parar antes disso, não invente uma fase Unity.
            MarcaCargaXbox("INÍCIO: componente Unity");
            CostaSlots.AtivarSelecionado();
            achievements.Load();
            progression.Load();
            if(!ValidateSceneBindings())
            {
                MarcaCargaXbox("Falha: referências necessárias da cena");
                enabled=false;
                return;
            }

            Application.runInBackground = true;
            touch = new CostaTouch();
            BindControls();
#if UNITY_WSA
            followCamera.nearClipPlane = 0.18f;
            followCamera.useOcclusionCulling = false;
#else
            followCamera.nearClipPlane = 0.07f;
#endif
            followCamera.cullingMask &= ~CostaItemPreview.Mask;
            sun.cullingMask &= ~CostaItemPreview.Mask;
            menu = new HarborMenu(bindings, padBindings, followCamera, sun, volume, achievements, progression);
            if(XboxDevMode)menu.UltimaEtapaXbox=rastroDeCargaXbox?.UltimaEtapaAnterior??"";
            uiClickAudio = new CostaUiClickAudio(transform);
            jobs = new CostaJobs();
            menu.ConfigurarInicio(TrocarSlot, AbrirCampanhaDoMenu, AbrirModoLivreDoMenu, ContinueFromTitle, () => PodeTrocarSlot, AbrirTutorialDaBalsa);
            harbor = new HarborBlockout(transform, blockoutShader)
            {
                CapricharFigurino = DetalhesDoElencoAprovados
            };
            harbor.Mirrors = new CostaMirrors(followCamera);
            planarRoadReflection = new CostaPlanarRoadReflection();
            atmosphere = new HarborWeather(transform);
            onlinePanel = new CostaOnlinePanel(Connect)
            {
                AoVoltarMesmaSala = () =>
                {
                    CaptureSoloVehicles();
                    soloConnectionPending = true;
                }
            };
            CostaLauncherSocial.BindPanel(onlinePanel, () => isActiveAndEnabled && inMenu && menu.OnlinePage &&
                !blockingWorldLoad && !worldLoadFailed && !pausedForFocus);
            vivoxVoice = gameObject.AddComponent<CostaVivoxVoice>();
            onlinePanel.AttachVivox(vivoxVoice);
            onlinePanel.PrepararVitrine(harbor, transform);
            score = new CostaScore(transform);
            StartCoroutine(score.Load());
            closeOverlay = VoltarPainel;
            avisoMundial = ShowWorldNotice;
            alarmeSilencioso = (_, alarmMsg) =>
            {
                ShowWorldNotice(alarmMsg);
                if (!session.Online)
                    StartPursuit(0.35f, combat: true);
            };
            danoSeguranca = (origem, dmg) =>
            {
                if (!session.Online && rollClock <= 0f && !EsquivaProtegida)
                {
                    encounter.TakeDamage(dmg,FonteDanoSolo.Seguranca);
                    effects.CombatFeedback(origem, dmg);
                }
                else
                    effects.CombatFeedback(origem, 0);
            };
            alertaFurtivo = () => StartPursuit(0.4f, combat: true);
            territorioMudou = (mask, bonus, message) =>
            {
                if (!jobs.Ledger.SaveTerritoryState(jobs.Account, mask, bonus: bonus))
                    return false;
                worldInteractive?.AddReputation(player.transform.position, 45);
                effects.Play(bonus > 0 ? Cue.Reward : Cue.Alert);
                ShowWorldNotice(message);
                return true;
            };
            rendaTerritorio = (income, message) =>
            {
                if (!jobs.Ledger.SaveTerritoryState(jobs.Account, territories.PlayerMask(), income))
                    return false;
                ShowWorldNotice(message);
                return true;
            };
            gravarEncontroDeRua = valor => jobs.Ledger.ApplyCoastalState(jobs.Account, valor, 0, CostaLedger.Operation.Reward);
            gravarSaqueDoBlindado = valor => jobs.Ledger.ApplyCoastalState(jobs.Account, valor, 0, CostaLedger.Operation.ArmoredLoot);
            gravarCicloDoImperio = (estado, valor) =>
                jobs.Ledger.ApplyEmpire(jobs.Account, estado, valor, 0, CostaLedger.Operation.Launder, toBank: true);
            deploy = () => WithWorld(StartRun);
            resume = ResumeRun;
            continueTitle = ContinueFromTitle;
            restartTitle = RestartFromTitle;
            quit = Application.Quit;
            returnHome = ReturnToMainMenu;
            selectJob = index => WithWorld(() => SelectJob(index));
            // O cenário de prévia é opcional durante a primeira entrada no Dev Mode.
            if (XboxDevMode) CriarRaizDaPrevia();
            else CreateMenuPreview();
            ShowMenu();
            bootReady = true;
            MarcaCargaXbox("Menu inicial pronto");
            if (onlinePanel.LerConviteDoLauncher())
                menu.ShowOnline();
#if UNITY_STANDALONE_LINUX
            AtivarTesteDoDia21();
#endif
        }

        private bool ValidateSceneBindings()
        {
            if (followCamera == null || sun == null || inputActions == null || blockoutShader == null)
            {
                Debug.LogError("HarborRun requires a camera, sun, input actions and blockout shader.", this);
                return false;
            }

            InputActionMap map = inputActions.FindActionMap("Player");
            if (map == null || map.FindAction("Move") == null || map.FindAction("Sprint") == null ||
                map.FindAction("Interact") == null || map.FindAction("Look") == null || map.FindAction("Jump") == null ||
                map.FindAction("Crouch") == null)
            {
                Debug.LogError("HarborRun input actions must include the Player map with Move, Sprint, Interact, Look, Jump and Crouch.", this);
                return false;
            }
            return true;
        }

        private void Connect(string name, string address, int port, bool host, string relay = null,
            string roomName = "", bool publicRoom = true, string password = "", CostaChaosMode chaosMode = CostaChaosMode.Normal,
            (string Relay, string Code)? rotaMps = null)
        {
            bool encontro = !host && onlinePanel.EncontroDoConvite;
            bool expor = host && onlinePanel.CompartilharSalaAoHospedar;
            WithWorld(() =>
            {
                EndPhotoMode();
                CaptureSoloVehicles();
                soloConnectionPending = true;
                SetChaosCourse(host && chaosMode == CostaChaosMode.Rounds);
                CostaFriends.SetFriendsRoom(null, null, 0, 0);
                exporSalaAosAmigos = expor;
                salaVisivelExigeSenha = !string.IsNullOrWhiteSpace(password);
                session.Start(name, address, port, host, relay, roomName, publicRoom, password, chaosMode, rotaMps, encontro);
            });
        }

        private void CaptureSoloVehicles()
        {
            soloContractCar = encounter.Active && jobs.Current.Mode is CostaJobs.Action.Seize or CostaJobs.Action.DeliverVehicle
                ? cars[jobs.Current.Vehicle] : null;
            soloDrivenCar = car?.RetiradoDoFluxo == true ? null : car;
            if (soloDrivenCar != null)
            {
                soloDrivenPosition = soloDrivenCar.Root.position;
                soloDrivenYaw = soloDrivenCar.Root.eulerAngles.y;
            }
            if (soloContractCar != null)
            {
                soloContractCarPosition = soloContractCar.Root.position;
                soloContractCarYaw = soloContractCar.Root.eulerAngles.y;
            }
        }

        private void VerificarPrazoDaNavegacaoXbox()
        {
            if (XboxDevMode && Application.isFocused && navigationBuild != null && !navigationBuild.isDone &&
                prazoDaNavegacao.Excedeu(navigationBuild, navigationBuild.progress,
                    Time.realtimeSinceStartupAsDouble, 75d))
                throw new System.TimeoutException("Xbox: 75 s sem avanço ao preparar a navegação.");
        }

        private IEnumerable<float> BuildWorld()
        {
            MarcaCargaXbox("Montando o porto e a orla");
            loadingPhase = L("Building the port and the coast", "Montando o porto e a orla");
            var slice = new CostaWorldBuildSlice(Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox);
            foreach (float part in harbor.MontarPorto(slice))
                yield return .08f * part;
            if (slice.Exhausted) { yield return .08f; slice.BeginFrame(); }
            MontarOrlaNoturna();
            if (slice.Exhausted) { yield return .11f; slice.BeginFrame(); }
            CostaDealership.BuildShowroomKiosk(harbor);
            ConstruirPatioDoEncontro();
            MarcaCargaXbox("Montando Santa Luz e rodovia");
            loadingPhase = L("Building Santa Luz and the coastal highway", "Montando Santa Luz e a rodovia costeira");
            yield return 0.14f;

            city = new CostaCity(harbor, transform);
            MontarEntradaFutebol22();
            MontarPlacaDasPipas();
            MontarPlacaDasAves();
            MontarMarcaDoAviao();
            MontarPlacaDaRegata();
            MontarPontosDaBandeja();
            MontarPetecaDosOficios();
            MontarPlacaDoCarrilhao();
            MontarPlacaDoDespacho();
            MontarLunetaDoCobre();
            MontarParaquedismo22();
            foreach (float part in city.Build())
                yield return Mathf.Lerp(0.14f, 0.61f, part);
            MontarFaixasDoTreinoDeFreada();
            slice.BeginFrame();
            MarcaCargaXbox("Preparando fachadas e orla");
            loadingPhase = L("Dressing the coast and storefronts", "Preparando a orla e as fachadas");
            modeloDaLancha = CostaArquipelago.Construir(harbor, transform, aderecosVivos);
            MontarSinaisDaTravessiaGuiada();
            ConstruirJetSki();
            caixaDoNaufragio = CostaNaufragio.Montar(harbor);
            donaLuzia = harbor.Person("Dona Luzia", transform,
                CostaNaufragio.Morador + new Vector3(.25f, 0, 1.95f), HarborBlockout.Mint);
            donaLuzia.Root.rotation = Quaternion.Euler(0, 180, 0);
            donaLuzia.Animate(HarborCharacter.Motion.Idle, snap: true);
            if (slice.Exhausted) { yield return .63f; slice.BeginFrame(); }
            clubeSolo.nome = Mathf.Clamp(PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaNomeDoClube"), 0), 0, 3);
            clubeSolo.cor = Mathf.Clamp(PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaCorDoClube"), 0), 0, 3);
            clubeSolo.agenda = Mathf.Clamp(PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaAgendaDoClube"), 0), 0, 2);
            sedeDaOrla = new CostaSede(harbor, transform);
            if (slice.Exhausted) { yield return .64f; slice.BeginFrame(); }
            MontarComercio();
            testemunhasDaOrla = CostaInvestigacao.Montar(harbor, transform);
            if (slice.Exhausted) { yield return .65f; slice.BeginFrame(); }
            MontarPalcos();
            if (slice.Exhausted) { yield return .66f; slice.BeginFrame(); }
            MontarBoteco();
            if (slice.Exhausted) { yield return .67f; slice.BeginFrame(); }
            naufragioSolo = PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaNaufragioConcluido"), 0) == 1
                ? CostaNaufragio.Etapa.Concluida : CostaNaufragio.Etapa.Pedido;
            MostrarLancha(direto: true);
            BuildFashionStands();
            if (slice.Exhausted) { yield return .675f; slice.BeginFrame(); }
            CostaParkourCourses.Build(harbor, transform);
            if (slice.Exhausted) { yield return .68f; slice.BeginFrame(); }
            CostaEntregaOrla.MontarRota(harbor, transform);

            MarcaCargaXbox("Preparando veículos e missões");
            loadingPhase = L("Preparing vehicles and contracts", "Preparando veículos e missões");
            yield return 0.69f;
            traffic = new CostaTraffic(harbor, transform);
            foreach (float progresso in traffic.PrepararFluxo())
            {
                loadingPhase=L("Preparing city traffic", "Preparando o trânsito da cidade");
                yield return .69f+.019f*progresso;
            }
            loadingPhase=L("Preparing vehicles and contracts", "Preparando veículos e missões");
            traffic.EventoDeRuaAtivo = () => livingWorld?.ActiveEventPoint.HasValue == true;
            traffic.AoColidir = ponto =>
            {
                livingWorld?.ReagirABatida(ponto, 23f);
                traffic.ReagirNaOrla(ponto, urbanAudio);
                policeSystem?.RegistrarVistoria(ponto);
                effects?.PlayAt(Cue.MetalHit, ponto + Vector3.up * .7f, .65f);
            };
            yield return .71f;
            slice.BeginFrame();
            venues = new CostaVenueLife(harbor, transform);
            loadingPhase=L("Preparing local establishments","Preparando os estabelecimentos");
            foreach (float progresso in venues.PrepararEmFatias())
                yield return .71f+.004f*progresso;
            slice.BeginFrame();
            if (slice.Exhausted) { yield return .715f; slice.BeginFrame(); }
            minigames = new CostaMinigames();
            worldInteractive = new CostaWorldInteractive(harbor, transform);
            worldInteractive.BuildEstablishments(
                BuyWorldFood,
                () =>
                {
                    bool treino = IsSinglePlayer && crouching;
                    StartMinigame(() => minigames.StartGym(CapturarPremioDeMinijogo(), treino ?
                        repeticoes => ShowWorldNotice(L($"Practice complete · {repeticoes}/5 reps", $"Treino concluído · {repeticoes}/5 repetições")) : null));
                },
                () =>
                {
                    if (!TrySpendSolo(20)) return;
                    StartMinigame(() => minigames.StartArcade(CapturarPremioDeMinijogo()));
                },
                EscolherBasqueteSolo,
                EscolherPescaSolo,
                IniciarRacha,
                jobs.Account.relics,
                idx =>
                {
                    if (!jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Reward, 500, relic: idx))
                    {
                        ShowWorldNotice(L("Could not save the relic. Try again.", "Não foi possível salvar a relíquia. Tente de novo."));
                        return false;
                    }
                    effects.Play(Cue.Loot);
                    int found = worldInteractive.CollectiblesFound + 1;
                    RewardWorldActivity(0, L($"Relic {found}/{worldInteractive.CollectiblesTotal} found! (+$500)",
                        $"Relíquia {found}/{worldInteractive.CollectiblesTotal} encontrada! (+$500)"));
                    return true;
                },
                benchPos =>
                {
                    stamina = MaxStamina;
                    encounter.RestoreHealth(15);
                    ShowWorldNotice(L("Rested on bench (+15 HP & stamina)", "Descansou no banco (+15 Vida e fôlego)"));
                },
                () =>
                {
                    if (!TrySpendSolo(CotarNaCidade(45, 0))) return;
                    RegistrarCompraDaCidade(0);
                    encounter.RestoreHealth(40);
                    worldInteractive.AddReputation(player.transform.position, 25);
                    ShowWorldNotice(L("Rosa Nights drink (+40 HP · +Rep)", "Drink na Rosa Nights (+40 Vida · +Rep)"));
                },
                () =>
                {
                        if (car != null && (car.RetiradoDoFluxo || car == prisao?.Carro) && car.Speed <= .52f)
                {
                    if ((car.GlassMask != 0 || car.TireMask != 0 || car.Damage != Vector2.zero) &&
                        TrySpendSolo(CotarNaCidade(120, 1)))
                    {
                        car.SetDamage(Vector2.zero);
                        car.ResetCombat();
                        ShowWorldNotice(L("Vehicle repaired", "Veículo reparado"));
                    }
                    return;
                }
                if (car == null || !car.Customizable || car.Speed > .52f)
                    {
                        ShowWorldNotice(L("Stop a customizable vehicle here.", "Estacione aqui um veículo que possa ser tunado."));
                        return;
                    }
                    long tuned = CostaBuildTuning.Change(car.Build, CostaBuildTuning.Part.Grip,
                        Mathf.Min(3, CostaBuildTuning.Option(car.Build, CostaBuildTuning.Part.Grip) + 1));
                    if (tuned == car.Build && car.Damage == Vector2.zero && car.TireMask == 0 &&
                        car.GlassMask == 0 && !car.FuelBurning && !car.Wrecked)
                        return;
                    int vehicle = System.Array.IndexOf(cars, car);
                    if (vehicle < 0 || vehicle >= CostaVehicle.GarageSize ||
                        !jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Workshop, CotarNaCidade(120, 1), vehicle: vehicle, build: tuned))
                    {
                        ShowWorldNotice(L("Repair could not be purchased.", "Não foi possível comprar o reparo."));
                        return;
                    }
                    RegistrarCompraDaCidade(1);
                    effects.Play(Cue.Purchase, .28f);
                    car.ApplyBuild(tuned);
                    car.SetDamage(Vector2.zero);
                    car.ResetCombat();
                    worldInteractive.AddReputation(player.transform.position, 35);
                    ShowWorldNotice(L("Vehicle tuned & repaired! (+Rep)", "Veículo ajustado e reparado! (+Rep)"));
                });
            if (slice.Exhausted) { yield return .72f; slice.BeginFrame(); }
            bool moradoresEmFatias = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            livingWorld = new CostaLivingWorld(harbor, transform, adiarPreparacao: moradoresEmFatias);
            if (moradoresEmFatias)
            {
                loadingPhase = L("Preparing residents", "Preparando os moradores");
                MarcaCargaXbox("Preparando moradores em fatias");
                foreach (float parte in livingWorld.PrepararPopulacaoInicial())
                    yield return Mathf.Lerp(.72f, .728f, parte);
                slice.BeginFrame();
            }
            livingWorld.ConectarEstabelecimentos(venues);
            livingWorld.AoRelatarOcorrencia = ponto => policeSystem?.RegistrarRelato(ponto);
            if (slice.Exhausted) { yield return .728f; slice.BeginFrame(); }
            sideJobs = new CostaSideJobs(harbor, transform);
            livingWorld.BindCallbacks(
                drop =>
                {
                    if (session?.Online == true)
                        return false; // Só token de fonte autoritativa pode dar crédito online.
                    else if (!jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Reward, drop))
                        return false;
                    ShowWorldNotice(L($"+${drop} intimidated", $"+${drop} intimidação"));
                    return true;
                },
                () => StartPursuit(0.20f, combat: true));
            jobs.AttachDoors(city.HouseDoors);
            city.UpdateHouseDoors(jobs, false, snap: true);
            if (slice.Exhausted) { yield return .733f; slice.BeginFrame(); }
            robberies = new CostaRobberies(harbor);
            hostages = new CostaHostageSystem(harbor, transform);
            stealthHeist = new CostaStealthHeist(harbor, transform);
            cityMap = new CostaMap(city.Footprints);
            loadingPhase=L("Preparing the coastal map","Preparando o mapa costeiro");
            MarcaCargaXbox("INÍCIO: mapa costeiro e ícones");
            double inicioMapa= XboxDevMode?Time.realtimeSinceStartupAsDouble:0d;
            foreach(float parte in cityMap.Prepare(slice,XboxDevMode?MarcaCargaXbox:null))
                yield return Mathf.Lerp(.733f,.737f,parte);
            if(XboxDevMode)MarcaCargaXbox($"Mapa costeiro pronto em {Time.realtimeSinceStartupAsDouble-inicioMapa:F2}s");
            gunShop = new CostaGunShop();
            BuildAtms();
            hud = new HarborHud(cityMap, gameObject.scene);
            cinematics = new CostaCinematics(followCamera, transform,
                (origem, direcao, alcance) => CameraClearance(origem, direcao, alcance, null, RaioDaCamera),
                () => menu != null && menu.ReduzirMovimento,
                DetalhesDoElencoAprovados);
            bagPanel = new CostaBagPanel(harbor, transform);
            yield return 0.74f;

            foreach (float progress in CreateWorldActors())
                yield return progress;
            urbanAudio = new CostaUrbanAudio(transform, effects, traffic.VehiclesForAudio, cars, venues);
            loadingPhase = L("Preparing city audio", "Preparando os sons da cidade");
            for (int floor = 0; floor < CostaFootstepBank.Floors; floor++)
            {
                effects.WarmSteps(floor);
                yield return Mathf.Lerp(.79f, .81f, (floor + 1f) / CostaFootstepBank.Floors);
            }
            MarcaCargaXbox("Preparando colisões");
            loadingPhase = L("Preparing city navigation", "Preparando a navegação da cidade");
            yield return 0.82f;

            double inicioColisoes = XboxDevMode ? Time.realtimeSinceStartupAsDouble : 0d;
            using (var preparacao = harbor.PrepararColisoes(slice).GetEnumerator())
            {
                while (true)
                {
                    bool temFatia;
                    using (PerfilNavColisoes.Auto()) temFatia = preparacao.MoveNext();
                    if (!temFatia) break;
                    yield return Mathf.Lerp(.82f, .84f, preparacao.Current);
                }
            }
            navMesh = new NavMeshData();
            if (XboxDevMode)
                MarcaCargaXbox($"Colisões concluídas em {Time.realtimeSinceStartupAsDouble - inicioColisoes:F2}s");
            MarcaCargaXbox("INÍCIO: solicitar navegação Unity");
            double inicioNav = XboxDevMode ? Time.realtimeSinceStartupAsDouble : 0d;
            using (PerfilNavSolicitacao.Auto()) navigationBuild = harbor.BuildNavigation(navMesh);
            if (XboxDevMode)
                MarcaCargaXbox($"Solicitação de navegação retornou em {(Time.realtimeSinceStartupAsDouble - inicioNav) * 1000d:F1}ms");
            if (navigationBuild == null)
                throw new System.InvalidOperationException("A Unity não iniciou a navegação da cidade.");
            // Reaproveitar a espera da navegação para abrir o setor de retorno. Nunca mova
            // o jogador nem aplique o save aqui: o modo escolhido continua dono da retomada.
            var salvo = CostaSlots.Continuacao(jobs.Account).Ponto;
            var origem = salvo == null ? HarborBlockout.Spawn :
                salvo.vehicle >= 0 ? salvo.vehiclePosition : salvo.position;
            VerificarPrazoDaNavegacaoXbox();
            foreach (float parte in harbor.AnteciparVizinhanca(origem))
            {
                VerificarPrazoDaNavegacaoXbox();
                yield return Mathf.Lerp(.84f, .86f, parte);
            }
            while (!navigationBuild.isDone)
            {
                VerificarPrazoDaNavegacaoXbox();
                yield return Mathf.Lerp(.86f, .95f, navigationBuild.progress);
            }
            prazoDaNavegacao.Reiniciar();

            navigationBuild = null;
            double inicioVinculo = XboxDevMode ? Time.realtimeSinceStartupAsDouble : 0d;
            using (PerfilNavVinculo.Auto())
            {
                harbor.ReleaseNavigationSources();
                navMeshInstance = NavMesh.AddNavMeshData(navMesh);
            }
            if (!navMeshInstance.valid)
                throw new System.InvalidOperationException("A malha de navegação não foi vinculada à cena.");
            if (XboxDevMode)
                MarcaCargaXbox($"Navegação concluída em {Time.realtimeSinceStartupAsDouble - inicioNav:F2}s; vínculo {(Time.realtimeSinceStartupAsDouble - inicioVinculo) * 1000d:F1}ms");
            loadingPhase = L("Preparing the city shaders", "Preparando os shaders da cidade");
            foreach (float part in CostaWorldShaderWarmup.Prepare(blockoutShader))
                yield return Mathf.Lerp(.95f, .99f, part);
            loadingPhase=L("Preparing residents and city services","Preparando moradores e serviços da cidade");
            MarcaCargaXbox("Preparando moradores e serviços da cidade");
            slice.BeginFrame();
            policeSystem = new CostaPoliceSystem(harbor, transform, effects, GuardPosts);
            session.AttachPoliceSystem(policeSystem);
            if(moradoresEmFatias||slice.Exhausted){yield return .9902f;slice.BeginFrame();}
            eventosMundo = new CostaEventosMundo(transform, harbor);
            cenografiaSantaLuz = new CostaSantaLuzEventos(transform, harbor);
            if(moradoresEmFatias||slice.Exhausted){yield return .9906f;slice.BeginFrame();}
            // Pré-crie um conjunto compacto por fatia do carregamento. Nunca
            // monte bancas ou placas no frame em que o jogador as descobre.
            cenografiaSantaLuz.Aquecer(TipoSantaLuzEvento.Feira);
            yield return .991f;
            cenografiaSantaLuz.Aquecer(TipoSantaLuzEvento.Volta);
            yield return .992f;
            cenografiaSantaLuz.Aquecer(TipoSantaLuzEvento.Vigilia);
            yield return .993f;
            loadingPhase=L("Preparing districts and activities","Preparando bairros e atividades");
            MarcaCargaXbox("Preparando bairros e atividades");
            slice.BeginFrame();
            territories=new CostaTerritorySystem(harbor,transform,jobs.Account.territoryMask);
            if(moradoresEmFatias||slice.Exhausted){yield return .994f;slice.BeginFrame();}
            empireSystem=new CostaEmpireSystem(harbor,transform);
            crewSystem=new CostaCrewSystem(harbor,transform);
            if(moradoresEmFatias||slice.Exhausted){yield return .995f;slice.BeginFrame();}
            radio=new CostaRadio(transform);
            menu.ConsultarEstacaoFM=EstacaoFMNaPausa;
            menu.SintonizarFM=SintonizarFMNaPausa;
            spikeStrips=new CostaSpikeStrips(harbor,transform);
            if(moradoresEmFatias||slice.Exhausted){yield return .996f;slice.BeginFrame();}
            armoredTruck=new CostaArmoredTruck(harbor,transform);
            if(moradoresEmFatias||slice.Exhausted){yield return .997f;slice.BeginFrame();}
            wildlife=new CostaWildlife(harbor,transform);
            session.TerritoryOwnersSource = () => territories.OwnersSnapshot();
            session.TerritoryContestedSource = () => territories.ContestedZone;
            cityMap.Territories=territories;
            // A última inicialização é indivisível: deixamos pelo menos um
            // quadro de respiro antes dela, sem intercalar a alteração do save.
            loadingPhase=L("Opening your save and preparing the first frame","Abrindo o save e preparando o primeiro quadro");
            MarcaCargaXbox("Preparando o primeiro quadro");
            if(moradoresEmFatias||slice.Exhausted)yield return .998f;
            ResetRun();
            SetCursor(false);
            loadingPhase = L("Santa Luz is ready", "Santa Luz está pronta");
            yield return 1f;
        }

        private bool ViDesvioDaOrla(Vector3 ponto)
        {
            // Uma única projeção e, no máximo, uma consulta de oclusão por incidente.
            Vector3 alvo = ponto + Vector3.up * 2.1f;
            return CostaOrlaGram.NoCampoDeVisao((player.transform.position - ponto).sqrMagnitude,
                followCamera.WorldToViewportPoint(alvo)) &&
                !Physics.Linecast(followCamera.transform.position, alvo, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool AplicarPerfilProtagonistaAtual(CostaDuoSave troca)
        {
            if (troca?.profiles == null) return false;
            var p = troca.profiles[troca.activeIndex];
            var ponto = new CostaCheckpoint { position = new Vector3(p.x, p.y, p.z) };
            if (!EncontrarVagaSalva(ponto, out Vector3 destino))
            {
                ShowWorldNotice(L("No safe spot for this character.", "Não há um local seguro para este personagem."));
                return false;
            }
            p.x = destino.x;
            p.y = destino.y;
            p.z = destino.z;
            if (!jobs.Ledger.SalvarTrocaDeProtagonista(jobs.Account, troca))
            {
                ShowWorldNotice(L("Could not save the switch. Try again.", "Não foi possível salvar a troca. Tente de novo."));
                return false;
            }
            player.enabled = false;
            player.transform.position = destino;
            grounded = true;
            verticalSpeed = -2.3f;
            ResetFootMotion();
            LimparCobertura();
            player.enabled = true;
            yaw = p.yaw;
            playerModel.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();

            localLook?.Apply(p.outfit, false, p.fashion);
            encounter?.SetHealth(p.health);
            if (p.equippedWeapon == -1 || p.equippedWeapon >= 0 &&
                p.equippedWeapon < HarborArsenal.WeaponNames.Length && OwnsWeapon(p.equippedWeapon))
                arsenal?.Select(p.equippedWeapon);
            ShowWorldNotice(L($"Switched to {p.name}", $"Trocou para {p.name}"));
            return true;
        }

        private void DescansarNoMotel(int motelIdx)
        {
            var acc = jobs?.Account;
            if (acc == null) return;
            if (acc.cash < CostaMotels.StayPrice)
            {
                ShowWorldNotice(L("Insufficient funds for Motel.", "Saldo insuficiente para o Motel."));
                return;
            }
            bool escolherHora = CotarHorarioDaEstadia(out double horario, out int horaDeRetorno);
            if (!escolherHora)
            {
                float horaAtual = HarborDaylight.Advance(HarborDaylight.StartHour, soloDaySeconds);
                double salto = HarborDaylight.CycleSecondsFromHour(horaAtual + 6f) -
                    HarborDaylight.CycleSecondsFromHour(horaAtual);
                horario = soloDaySeconds + (salto > 0d ? salto : salto + HarborDaylight.CycleSeconds);
            }
            if (!jobs.Ledger.RegistrarEstadia(acc, motelIdx, CostaMotels.StayPrice, encounter.MaximumHealth, MaxStamina, horario))
            {
                ShowWorldNotice(L("Could not save the stay. Try again.", "Não foi possível salvar a estadia. Tente de novo."));
                return;
            }
            encounter.RestoreHealth(encounter.MaximumHealth);
            stamina = MaxStamina;
            soloDaySeconds = horario;
            if (wantedLevel > 0 && policeSystem != null && !policeSystem.AlgumPolicialVendo())
            {
                policeSystem.ReduzirEstrelasPorFuga(ref wantedLevel, 1);
                pursuit = wantedLevel > 0;
            }
            effects.Play(Cue.Reward, 0.35f);
            ShowWorldNotice(escolherHora
                ? L($"Rested to {horaDeRetorno:00}:00 · Full HP", $"Descansou até {horaDeRetorno:00}:00 · Vida cheia")
                : L($"Rested at {CostaMotels.All[motelIdx].Name} (Full HP)",
                    $"Descansou em {CostaMotels.All[motelIdx].Name} (Vida cheia)"));
        }

        private void AtualizarImperioSolo()
        {
            if (empireSystem == null || jobs?.Account?.empire == null) return;
            bool hasHacker = crewSystem?.TemHackerAtivo == true;
            Vector3 posicao = player.transform.position;
            Vector3 mira = posicao + Vector3.up * (crouching ? .85f : 1.2f);
            bool protegido = EsquivaProtegida || rollClock > 0f || vehicleMotion.Active ||
                deathScreen.BlocksGameplay || pausedForFocus || FalhaDaCampanhaAtiva || prisao?.Ativa == true;
            if(empireSystem.TickRuntime(Time.deltaTime,posicao,mira,player,car,effects,protegido,
                jobs.Account.empire, hasHacker, gravarCicloDoImperio, out int cleanGain, out int raidStarted, out int raidEnded,
                out bool raidDefended, out int raidBonus, out int dmg))
            {
                if (cleanGain > 0)
                    ShowWorldNotice(L($"Laundered +${cleanGain:N0} to bank!", $"Lavagem concluiu +${cleanGain:N0} no banco!"));
                if (raidStarted >= 0)
                {
                    effects.Play(Cue.Alert, .45f);
                    ShowWorldNotice(L($"RAID at {CostaEmpireSystem.Schemes[raidStarted].Name}! Defend it!",
                        $"INVASÃO em {CostaEmpireSystem.Schemes[raidStarted].Name}! Defenda o local!"));
                }
                if (raidEnded >= 0)
                {
                    ShowWorldNotice(raidDefended
                        ? L($"Raid defeated! +${raidBonus:N0} bonus.", $"Invasão repelida! +${raidBonus:N0} bônus.")
                        : L("Enterprise raided! Stock lost.", "Esquema saqueado! Parte do estoque perdida."));
                }
            }
            if (empireSystem.AvisoDeMira is Vector3 aviso)
            {
                effects.CombatFeedback(aviso, 0);
                ShowWorldNotice(empireSystem.VidroProtegeu?L("Your window absorbed the hit.","O vidro absorveu o impacto."):
                    L("Raiders spotted you! Get behind cover.","Invasores te avistaram! Procure cobertura."));
            }
            if (dmg > 0 && empireSystem.OrigemDoDano is Vector3 fonte)
            {
                encounter.TakeDamage(dmg,FonteDanoSolo.Invasao);
                effects.CombatFeedback(fonte, dmg);
                if (encounter.Health <= 0)
                    TriggerSoloDeath(fromContract: false);
            }
            if (cityMap != null)
                cityMap.EmpireRaidPoint = empireSystem.ActiveRaidPoint;
        }

        private bool CanDeliverChopShop() => car != null && car.RetiradoDoFluxo && !car.Wrecked &&
            car.Speed <= 1.5f && CostaChopShop.IsAtBay(car.Root.position) &&
            (!session.Online || session.Local?.seatIndex == 0);

        private void TryDeliverChopShop()
        {
            if (!CanDeliverChopShop()) return;
            if (session.Online)
            {
                int idx = System.Array.IndexOf(cars, car);
                if (CostaVehicle.IndiceDeTransito(idx))
                    session.ChopDeliverRequest(idx);
                return;
            }
            int day = CostaChopShop.CurrentDay();
            int mask = jobs.Account.chopShopDay == day ? jobs.Account.chopShopMask : 0;
            int slot = CostaChopShop.FindOrderSlot(day, mask, car.VisualStyle);
            if (slot < 0)
            {
                ShowWorldNotice(L("Chop Shop is not buying this model today.", "O Desmanche não está pedindo este modelo hoje."));
                return;
            }
            var orders = new CostaChopShop.Order[3];
            CostaChopShop.GetDailyOrders(day, orders);
            bool hasChopEmpire = (jobs.Account.empire?.ownedMask & 1) != 0;
            int payout = CostaChopShop.EvaluatePayout(orders[slot].BasePayout, car.Damage, hasChopEmpire);
            if (!jobs.Ledger.ApplyDirty(jobs.Account, payout, CostaLedger.Operation.DirtyGain,
                chopDay: day, chopMask: mask | (1 << slot)))
                return;
            CostaVehicle entregue = car;
            Vector3 saida = entregue.SaidaDeEmergencia(CostaChopShop.BayPosition + new Vector3(4f, 0f, 0f));
            car = null;
            vehicleMotion.Clear();
            player.enabled = false;
            player.transform.position = saida;
            player.enabled = true;
            playerModel.gameObject.SetActive(true);
            arsenal.SetVisible(true);
            entregue.Root.gameObject.SetActive(false);
            effects.Play(Cue.Purchase, .36f);
            ShowWorldNotice(L($"Chop Shop paid +${payout:N0} dirty cash!",
                $"Desmanche pagou +${payout:N0} em dinheiro sujo!"));
            if (wantedLevel == 0)
                StartPursuit(2.5f);
        }

        private void AplicarBuildsDaGaragem(bool reativarCarros = false)
        {
            if (cars == null) return;
            long[] mods = jobs?.Account?.mods;
            int[] extras = jobs?.Account?.vehicleExtras;
            int limiteGaragem = mods != null
                ? Mathf.Min(cars.Length, Mathf.Min(CostaVehicle.GarageSize, mods.Length))
                : 0;
            for (int i = 0; i < cars.Length; i++)
            {
                if (cars[i] == null) continue;
                if (reativarCarros && cars[i] != prisao?.Carro)
                    cars[i].Root.gameObject.SetActive(true);
                if (i < limiteGaragem)
                {
                    cars[i].ApplyBuild(mods[i]);
                    if (extras != null && i < extras.Length)
                        cars[i].ApplyExtras(extras[i]);
                }
            }
        }

        private IEnumerable<float> CreateWorldActors()
        {
            GameObject runner = new GameObject("Runner");
            runner.layer = LayerMask.NameToLayer("Ignore Raycast");
            runner.transform.SetParent(transform, false);
            runner.transform.position = HarborBlockout.Spawn;
            player = runner.AddComponent<CharacterController>();
            player.height = CostaEscalaHumana.Altura;
            player.radius = 0.36f;
            player.center = Vector3.up * (player.height * .5f);
            player.stepOffset = 0.2f;
            playerBody = harbor.Person("Runner model", runner.transform, HarborBlockout.Spawn, new Color(0.89f, 0.90f, 0.86f), usarProtagonista: true);
            playerBody.EnableDirectionalBlendTree();
            playerModel = playerBody.Root;
            cargoPack = harbor.Pack(playerModel, playerBody.Chest);
            playerBody.RegisterAttachment(cargoPack.transform, 1f);
            localLook = new CostaLook(harbor, playerBody);
            localLook.Apply(onlinePanel.Outfit, false, jobs.Account.fashionEquipped);

            effects = new CostaEffects(transform, followCamera.transform, harbor);
            sideJobs.Efeitos = effects;
            arsenal = new HarborArsenal(harbor, playerModel, blockoutShader, jobs);
            cargo = harbor.Case();

            yield return .75f;
            cars = new CostaVehicle[CostaVehicle.FrotaSoloSize];
            // Um construtor ainda pode ser indivisível; em consoles e celulares,
            // não acumular dezenas deles entre dois quadros de carregamento.
            bool veiculosEmFatias = XboxDevMode || Application.isMobilePlatform;
            if (veiculosEmFatias) loadingPhase = L("Preparing vehicles 0/28", "Preparando veículos 0/28");
            cars[0] = new(harbor, transform, new Vector3(-30, 0, 27.5f), 0, new Color(0.34f, 0.36f, 0.39f));
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 1/{CostaVehicle.GarageSize}", $"Preparando veículos 1/{CostaVehicle.GarageSize}");
                yield return 0.752500f;
            }
            cars[1] = new(harbor, transform, new Vector3(-77, 0, 43), 3.5f, new Color(.20f, .44f, .35f));
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 2/{CostaVehicle.GarageSize}", $"Preparando veículos 2/{CostaVehicle.GarageSize}");
                yield return 0.755000f;
            }
            cars[2] = new(harbor, transform, new Vector3(18, 0, 44), 177f, new Color(.67f, .24f, .15f));
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 3/{CostaVehicle.GarageSize}", $"Preparando veículos 3/{CostaVehicle.GarageSize}");
                yield return 0.757500f;
            }
            cars[3] = new(harbor, transform, new Vector3(-61, 0, 93), 90, new Color(0.24f, 0.31f, 0.39f), true);
            if (veiculosEmFatias) loadingPhase = L($"Preparing vehicles 4/{CostaVehicle.GarageSize}", $"Preparando veículos 4/{CostaVehicle.GarageSize}");
            yield return .76f;
            cars[4] = new(harbor, transform, new Vector3(-13, 0, -18), 90, new Color(0.34f, 0.41f, 0.47f));
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 5/{CostaVehicle.GarageSize}", $"Preparando veículos 5/{CostaVehicle.GarageSize}");
                yield return 0.762500f;
            }
            cars[5] = new(harbor, transform, new Vector3(65, 0, 104), 0,
                new Color(.24f, .39f, .42f), entregaOrla: true);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 6/{CostaVehicle.GarageSize}", $"Preparando veículos 6/{CostaVehicle.GarageSize}");
                yield return 0.765000f;
            }
            cars[6] = new(harbor, transform, new Vector3(-40, 0, 51), 270, new Color(0.68f, 0.095f, 0.18f), style: CostaVehicle.Style.Voluta);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 7/{CostaVehicle.GarageSize}", $"Preparando veículos 7/{CostaVehicle.GarageSize}");
                yield return 0.767500f;
            }
            cars[7] = new(harbor, transform, new Vector3(59, 0, 87), 90, new Color(0.68f, 0.48f, 0.11f), style: CostaVehicle.Style.Vertice);
            if (veiculosEmFatias) loadingPhase = L($"Preparing vehicles 8/{CostaVehicle.GarageSize}", $"Preparando veículos 8/{CostaVehicle.GarageSize}");
            yield return .77f;
            cars[8] = new(harbor, transform, new Vector3(-39, 0, 34), 90, new Color(0.64f, 0.64f, 0.58f), style: CostaVehicle.Style.Compact);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 9/{CostaVehicle.GarageSize}", $"Preparando veículos 9/{CostaVehicle.GarageSize}");
                yield return 0.772500f;
            }
            cars[9] = new(harbor, transform, new Vector3(-88, 0, 85), 85f, new Color(0.18f, 0.23f, 0.25f), style: CostaVehicle.Style.Executive);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 10/{CostaVehicle.GarageSize}", $"Preparando veículos 10/{CostaVehicle.GarageSize}");
                yield return 0.775000f;
            }
            cars[10] = new(harbor, transform, new Vector3(-9, 0, 71), 92f, new Color(.82f, .72f, .50f));
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 11/{CostaVehicle.GarageSize}", $"Preparando veículos 11/{CostaVehicle.GarageSize}");
                yield return 0.777500f;
            }
            cars[11] = new(harbor, transform, new Vector3(-35, 0, 25.5f), 0, new Color(0.61f, 0.32f, 0.11f), style: CostaVehicle.Style.StreetBike);
            if (veiculosEmFatias) loadingPhase = L($"Preparing vehicles 12/{CostaVehicle.GarageSize}", $"Preparando veículos 12/{CostaVehicle.GarageSize}");
            yield return .78f;
            motofreteDaOrla = new CostaMotofreteDaOrla(harbor, transform);
            yield return .781f;
            cars[12] = new(harbor, transform, new Vector3(-78, 0, 115), 180, new Color(0.25f, 0.27f, 0.28f), style: CostaVehicle.Style.Cruiser);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 13/{CostaVehicle.GarageSize}", $"Preparando veículos 13/{CostaVehicle.GarageSize}");
                yield return 0.781438f;
            }
            cars[13] = new(harbor, transform, new Vector3(-45, 0, CostaCity.Districts[0].Center - 3.25f), 94f, new Color(0.36f, 0.52f, 0.57f));
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 14/{CostaVehicle.GarageSize}", $"Preparando veículos 14/{CostaVehicle.GarageSize}");
                yield return 0.781875f;
            }
            cars[14] = new(harbor, transform, new Vector3(-45, 0, CostaCity.Districts[1].Center - 3), 90, new Color(0.34f, 0.39f, 0.53f), style: CostaVehicle.Style.Executive);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 15/{CostaVehicle.GarageSize}", $"Preparando veículos 15/{CostaVehicle.GarageSize}");
                yield return 0.782313f;
            }
            cars[15] = new(harbor, transform, new Vector3(-45, 0, CostaCity.Districts[2].Center - 3), 90, new Color(0.65f, 0.22f, 0.35f), style: CostaVehicle.Style.Super);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 16/{CostaVehicle.GarageSize}", $"Preparando veículos 16/{CostaVehicle.GarageSize}");
                yield return 0.782750f;
            }
            cars[CostaVehicle.ArraiaIndex] = new(harbor, transform, new Vector3(-47.0f, 0, CostaCity.Districts[0].Center - 9),
                90, new Color(.70f, .77f, .12f), style: CostaVehicle.Style.Arraia);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 17/{CostaVehicle.GarageSize}", $"Preparando veículos 17/{CostaVehicle.GarageSize}");
                yield return 0.783188f;
            }
            cars[CostaVehicle.VentoIndex] = new(harbor, transform, new Vector3(-52, 0, CostaCity.Districts[2].Center - 2.72f),
                86f, new Color(.65f, .94f, .12f), style: CostaVehicle.Style.Vento);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 18/{CostaVehicle.GarageSize}", $"Preparando veículos 18/{CostaVehicle.GarageSize}");
                yield return 0.783625f;
            }
            cars[CostaVehicle.DunaIndex] = new(harbor, transform, new Vector3(-52, 0, CostaCity.Districts[0].Center - 3),
                90, new Color(.94f, .49f, .20f), style: CostaVehicle.Style.Duna);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 19/{CostaVehicle.GarageSize}", $"Preparando veículos 19/{CostaVehicle.GarageSize}");
                yield return 0.784062f;
            }
            cars[CostaVehicle.SambaIndex] = new(harbor, transform, new Vector3(-52, 0, CostaCity.Districts[1].Center - 3),
                90, new Color(.50f, .19f, .40f), style: CostaVehicle.Style.Samba);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 20/{CostaVehicle.GarageSize}", $"Preparando veículos 20/{CostaVehicle.GarageSize}");
                yield return 0.784500f;
            }
            cars[CostaVehicle.FuriaIndex] = new(harbor, transform, new Vector3(-58, 0, 51), 270,
                new Color(.93f, .30f, .12f), style: CostaVehicle.Style.Furia);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 21/{CostaVehicle.GarageSize}", $"Preparando veículos 21/{CostaVehicle.GarageSize}");
                yield return 0.784938f;
            }
            cars[CostaVehicle.CorvoIndex] = new(harbor, transform, new Vector3(-58, 0, 34), 90,
                new Color(.16f, .17f, .20f), style: CostaVehicle.Style.Corvo);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 22/{CostaVehicle.GarageSize}", $"Preparando veículos 22/{CostaVehicle.GarageSize}");
                yield return 0.785375f;
            }
            cars[CostaVehicle.FalcaoIndex] = new(harbor, transform, new Vector3(65, 0, 87), 90,
                new Color(.12f, .46f, .86f), style: CostaVehicle.Style.Falcao);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 23/{CostaVehicle.GarageSize}", $"Preparando veículos 23/{CostaVehicle.GarageSize}");
                yield return 0.785813f;
            }
            cars[CostaVehicle.LinceIndex] = new(harbor, transform, new Vector3(71, 0, 87), 90,
                new Color(.90f, .86f, .72f), style: CostaVehicle.Style.Lince);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 24/{CostaVehicle.GarageSize}", $"Preparando veículos 24/{CostaVehicle.GarageSize}");
                yield return 0.786250f;
            }
            cars[CostaVehicle.BrasaIndex] = new(harbor, transform, new Vector3(-45, 0, CostaCity.Districts[0].Center + 8), 90,
                new Color(.86f, .22f, .18f), style: CostaVehicle.Style.Brasa);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 25/{CostaVehicle.GarageSize}", $"Preparando veículos 25/{CostaVehicle.GarageSize}");
                yield return 0.786687f;
            }
            cars[CostaVehicle.VilaIndex] = new(harbor, transform, new Vector3(-45, 0, CostaCity.Districts[1].Center + 8), 90,
                new Color(.72f, .78f, .82f), style: CostaVehicle.Style.Vila);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 26/{CostaVehicle.GarageSize}", $"Preparando veículos 26/{CostaVehicle.GarageSize}");
                yield return 0.787125f;
            }
            cars[CostaVehicle.SerraIndex] = new(harbor, transform, new Vector3(-45, 0, CostaCity.Districts[2].Center + 8), 90,
                new Color(.28f, .52f, .34f), style: CostaVehicle.Style.Serra);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 27/{CostaVehicle.GarageSize}", $"Preparando veículos 27/{CostaVehicle.GarageSize}");
                yield return 0.787563f;
            }
            cars[CostaVehicle.FlechaIndex] = new(harbor, transform, new Vector3(-35, 0, 31.5f), 0,
                new Color(.92f, .18f, .22f), style: CostaVehicle.Style.Flecha);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles 28/{CostaVehicle.GarageSize}", $"Preparando veículos 28/{CostaVehicle.GarageSize}");
                yield return 0.788000f;
            }
            // Novos modelos locais (slots 28..33) fora de NetworkGarageSize para manter o protocolo de rede intacto.
            cars[CostaVehicle.ScooterIndex] = new(harbor, transform, new Vector3(-38.5f, 0, 31.5f), 0,
                new Color(.18f, .82f, .78f), style: CostaVehicle.Style.Scooter);
            cars[CostaVehicle.CrossIndex] = new(harbor, transform, new Vector3(-42f, 0, 31.5f), 0,
                new Color(.96f, .48f, .16f), style: CostaVehicle.Style.Cross);
            cars[CostaVehicle.SuperbikeIndex] = new(harbor, transform, new Vector3(-45.5f, 0, 31.5f), 0,
                new Color(.14f, .52f, .96f), style: CostaVehicle.Style.Superbike);
            cars[CostaVehicle.PicapeIndex] = new(harbor, transform, new Vector3(-52f, 0, CostaCity.Districts[0].Center + 14), 90,
                new Color(.18f, .44f, .62f), style: CostaVehicle.Style.Picape);
            cars[CostaVehicle.ConversivelIndex] = new(harbor, transform, new Vector3(-52f, 0, CostaCity.Districts[1].Center + 14), 90,
                new Color(.94f, .32f, .58f), style: CostaVehicle.Style.Conversivel);
            cars[CostaVehicle.MuscleIndex] = new(harbor, transform, new Vector3(-52f, 0, CostaCity.Districts[2].Center + 14), 90,
                new Color(.88f, .68f, .14f), style: CostaVehicle.Style.Muscle);
            if (veiculosEmFatias)
            {
                loadingPhase = L($"Preparing vehicles {CostaVehicle.GarageSize}/{CostaVehicle.GarageSize}",
                    $"Preparando veículos {CostaVehicle.GarageSize}/{CostaVehicle.GarageSize}");
                yield return 0.7882f;
            }
            prisao = new CostaPrisonEscape(harbor, transform);
            cars[CostaVehicle.GarageSize] = prisao.Carro;
            if (veiculosEmFatias) { loadingPhase = L("Preparing service vehicles", "Preparando veículos de serviço"); yield return .7885f; }
            MontarVeiculosDeServico21(cars);
            foreach (CostaVehicle carro in cars)
            {
                harbor.ContatoNoCarro(carro);
                if (veiculosEmFatias) yield return .7888f;
            }
            soloFleet = cars;
            // Copia os 28 slots da garagem (inclui viatura); o carro da missão de fuga é só do modo local.
            networkFleet = new CostaVehicle[CostaVehicle.FrotaOnlineSize];
            System.Array.Copy(soloFleet, networkFleet, CostaVehicle.NetworkGarageSize);
            System.Array.Copy(traffic.VehiclesForAudio, 0, networkFleet, CostaVehicle.NetworkGarageSize, CostaTraffic.SharedCars);
            System.Array.Copy(soloFleet, CostaVehicle.PrimeiroServicoSolo, networkFleet, CostaVehicle.PrimeiroServicoOnline,
                CostaVehicle.ModeloServicoCount);
            MontarUltimoFrete();
            MontarPostosCarga21();
            yield return .79f;

            AplicarBuildsDaGaragem();
            encounter = new CostaEncounter(harbor, transform, jobs, cars, effects);
            session = new CostaSession(networkFleet, harbor.Damage, traffic, city.Interiors)
            {
                InteriorEffects = effects,
                Campaign = CostaCampaign.Load(),
                DuracaoDaAbertura = MedirAberturaDaHistoria,
                ResultadoDaCorrida = RegistrarResultadoDaCorrida
            };
            session.AttachLivingWorld(livingWorld);
            campanhaMare = CostaCampaign.Load(mareDeVirada: true);
            jobs.Account.campaign = campanhaMare.PrepararProgresso(jobs.Account.campaign);
            jobs.Account.campanhaArquivada = campanhaMare.PrepararProgresso(jobs.Account.campanhaArquivada);
            campaignRunner = new CostaCampaignRunner(harbor, transform, effects, campanhaMare,
                () => session.Online ? session.Narrative : jobs.Account.campaign,
                stars =>
                {
                    if (session.Online)
                        return;
                    StartPursuit(.45f, nivelDaMissao: stars);
                },
                message => ShowWorldNotice(message));
            campaignRunner.CorridaDaSala = i => session.CarRelevant(i) ? session.Cars[i]?.corrida : null;
            campaignRunner.ServicoAtivo = () => sideJobs?.Active == true;
            campaignRunner.TocarRecado = recado => VozFrete.Tocar(recado);
            LigarAtividadesMare(campaignRunner);
            campaignRunner.Showcase += StartCampaignShowcase;
            campaignRunner.ChegouNaMareBaixa += SalvarChegadaDaMareBaixa;
            PrepararCampanhaPorto();
            worldBeacon = new CostaWorldBeacon(transform);
            onlinePanel.AttachSession(session);
            cityMap.Session = session;
            remotes = new CostaRemoteView(harbor, transform, effects);
        }

        private void CriarRaizDaPrevia()
        {
            if (menuStage != null) return;
            menuStage = new GameObject("Menu preview set").transform;
            menuStage.SetParent(transform);
            menuStage.position = MenuActorPosition;
        }

        private void CreateMenuPreview()
        {
            if (menuBody != null) return;
            CriarRaizDaPrevia();
            Color deck = new(0.84f, 0.78f, 0.68f);
            Color stucco = new(0.90f, 0.63f, 0.52f);
            Color cream = new(0.94f, 0.89f, 0.80f);
            Color teal = new(0.14f, 0.62f, 0.66f);
            harbor.Part(menuStage, PrimitiveType.Cube, "Preview floor", new(0, -0.16f, 0), new(28, 0.3f, 20), deck);
            harbor.Part(menuStage, PrimitiveType.Cube, "Preview terrace wall", new(0, 3.1f, 5), new(27, 6.2f, 0.33f), stucco);
            for(int i=-6;i<=6;i++)
            {
                Color moldura=i%2==0?cream:new Color(.89f,.81f,.70f);
                harbor.Part(menuStage,PrimitiveType.Cube,"Art Deco pilaster",new(i*1.65f,3.1f,4.78f),
                    new(.22f,6.1f,.18f),moldura);
            }
            harbor.Part(menuStage, PrimitiveType.Cube, "Terrace dado band", new(0, 0.62f, 4.74f),
                new(24, 0.22f, 0.20f), teal);
            harbor.Part(menuStage, PrimitiveType.Cube, "Neon accent coral", new(0, 4.55f, 4.72f),
                new(16, 0.12f, 0.10f), new Color(0.98f, 0.44f, 0.56f), finish: HarborBlockout.Finish.Paint);
            harbor.Part(menuStage, PrimitiveType.Cube, "Neon accent cyan", new(0, 4.28f, 4.72f),
                new(12, 0.09f, 0.10f), new Color(0.20f, 0.86f, 0.86f), finish: HarborBlockout.Finish.Paint);

            harbor.ExporAtelie(menuStage, "Arquivoltas", "Arquivoltas", cream);
            menuKey = MenuLight("Warm tropical key", new(-3, 3.2f, -2.2f), new Color(1f, 0.80f, 0.56f), 6.8f, true);
            menuFill = MenuLight("Turquoise sea rim", new(2.9f, 2.7f, 3.4f), new Color(0.26f, 0.82f, 0.92f), 4.0f, false);

            // Stylized coastal planter + mini tropical palm beside the protagonist
            harbor.Part(menuStage, PrimitiveType.Cube, "Terrace planter", new(2.35f, 0.36f, 2.65f), new(1.25f, 0.72f, 1.25f), cream);
            var palmTrunk = harbor.Part(menuStage, PrimitiveType.Cylinder, "Preview palm trunk", new(2.35f, 1.95f, 2.65f),
                new(0.18f, 1.55f, 0.18f), new Color(0.45f, 0.34f, 0.23f)).transform;
            palmTrunk.localRotation = Quaternion.Euler(0, 0, -6f);
            Vector3 copa = palmTrunk.localPosition + palmTrunk.localRotation * Vector3.up * 1.53f;
            for (int i = 0; i < 5; i++)
            {
                float a = i * (Mathf.PI * 2f / 5f);
                Vector3 dir = new(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var frond = harbor.Part(menuStage, PrimitiveType.Cube, "Preview palm frond",
                    copa + Quaternion.LookRotation(dir) * Quaternion.Euler(22f, 0f, 0f) * Vector3.forward * .925f,
                    new Vector3(.76f, .518f, 1.85f), i % 2 == 0 ? new Color(0.16f, 0.52f, 0.26f) : new Color(0.24f, 0.62f, 0.31f)).transform;
                frond.localRotation=Quaternion.LookRotation(dir)*Quaternion.Euler(22f,0f,0f);
                // Preserve a palma autoral de menu. Se o ateliê não carregou
                // e restou o cubo básico, reuse a malha de folha costeira.
                if(frond.GetComponent<MeshFilter>()?.sharedMesh is { vertexCount:<=24 })
                    harbor.CurvarFronde(frond.gameObject);
            }

            menuBody = harbor.Person("Loadout preview", menuStage, MenuActorPosition, new Color(0.95f, 0.93f, 0.88f), usarProtagonista: true);
            menuLook = new CostaLook(harbor, menuBody);
            menuBody.Root.rotation = Quaternion.Euler(0, 212f, 0);
            menuWeaponMount = new GameObject("Preview weapons").transform;
            menuWeaponMount.SetParent(menuBody.Root, false);
            menuWeapons = new Transform[HarborArsenal.WeaponNames.Length];
            offsetDaMaoDaPrevia=Quaternion.Euler(15f,-9f,0f);
        }

        private Light MenuLight(string name, Vector3 position, Color color, float intensity, bool focused)
        {
            Light lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(menuStage, false);
            lamp.transform.localPosition = position;
            lamp.type = focused ? LightType.Spot : LightType.Point;
            lamp.range = focused ? 12 : 9;
            lamp.color = color;
            lamp.intensity = intensity;
            if (focused)
            {
                lamp.spotAngle = 69;
                lamp.innerSpotAngle = 44;
            }
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        private bool OwnsWeapon(int slot) => arsenal?.Owned(slot) ?? (slot == HarborArsenal.Knife || jobs.OwnsWeapon(slot));

        private void UpdateMenuPreview()
        {
            menu.CapaInicialLeveNoXbox = XboxDevMode && !mundoJaExibidoNoXbox;
            if (menu.CapaInicialLeveNoXbox)
                return;
            if (menu.DeployPage)
                PrepareTitleCheckpoint();
            bool savedLocation = menu.DeployPage && menu.SavedLocationTitle && CanContinueTitle && worldReady;
            bool live = worldReady && (menu.LiveTitle || savedLocation) && !pauseMenu && !menu.OnlinePage && !menu.LoadoutPage
                && session?.Online != true;
            bool garagem = live && menu.GaragemNaCapa;
            bool saiuDaGaragem = menu.ModeloDaCapa != null && !garagem;
            MostrarGaragemDaCapa(garagem);
            bool becameLive = live && (!cityTitleVisible || saiuDaGaragem);
            bool wasSavedLocation = titleCheckpointVisible;
            titleCheckpointVisible = live && savedLocation && !garagem;
            if (live != cityTitleVisible)
            {
                cityTitleVisible = live;
                menuStage.gameObject.SetActive(!live);
            }
            if (live && !titleCheckpointVisible && (becameLive || wasSavedLocation))
                titleBackdrop.Begin(CapituloDoFundo, CostaSlots.Continuacao(jobs.Account).Ponto);
            if (live)
            {
                if (titleCheckpointVisible)
                    PositionSavedTitleCamera();
                else if (!garagem)
                    titleBackdrop.Position(followCamera,menu.ReduzirMovimento,CostaTvSettings.ReduzirClaroes);
                city.Animate(followCamera.transform.position, menu.AlcanceDosDetalhes, title: true);
                return;
            }

            CreateMenuPreview();
            float time=menu.ReduzirMovimento?0f:Time.unscaledTime;
            float arc = -37 + Mathf.Sin(time * .23f) * 8f;
            Vector3 dolly = Quaternion.Euler(0, arc, 0) * Vector3.back * (4.66f + Mathf.Sin(time * .17f) * .24f);
            dolly.x *= -1;
            Vector3 cameraPosition = MenuActorPosition + dolly + Vector3.up * (1.58f + .1f * Mathf.Sin(time * .21f));
            float fieldOfView = 34.8f + .65f * Mathf.Sin(time * .22f);
            menuKey.intensity = 5.9f + Mathf.Sin(time * .49f) * .38f;
            menuKey.transform.localPosition = new Vector3(-3 + .58f * Mathf.Sin(time * .28f), 3.1f, -2);
            menuKey.transform.rotation = Quaternion.LookRotation(menuBody.Chest.position - menuKey.transform.position);
            menuFill.intensity = 3.4f + Mathf.Sin(time * .31f + 1.1f) * .56f;
            Vector3 center = MenuActorPosition + Vector3.up * 1.05f;
            Vector3 forward = center - cameraPosition;
            Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 up = Vector3.Cross(forward.normalized, right);
            float halfHeight = forward.magnitude * Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2f);
            Vector2 offset = (menu.PreviewViewport - Vector2.one * 0.5f) * 2f;
            Vector3 focus = center - right * (offset.x * halfHeight * followCamera.aspect)
                - up * (offset.y * halfHeight);
            followCamera.transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(focus - cameraPosition));
            followCamera.fieldOfView = fieldOfView;
            bool mostrarModelo = !menu.OnlinePage || session?.Online == true && !onlinePanel.VitrineVisivel;
            if (menuBody.Root.gameObject.activeSelf != mostrarModelo)
                menuBody.Root.gameObject.SetActive(mostrarModelo);
            if(!mostrarModelo){previaImovelDoMenu=false;return;}
            if(menu.ReduzirMovimento)
            {
                menuBody.Animate(HarborCharacter.Motion.Idle,progress:0f,snap:!previaImovelDoMenu,tempoAmostrado:0f);
                previaImovelDoMenu=true;
            }
            else
            {
                previaImovelDoMenu=false;
                menuBody.Animate(HarborCharacter.Motion.Idle);
            }
            if (session?.Online == true && session.Local is { } avatar)
                menuLook.AplicarOnline(avatar.visualSlot, avatar.id, avatar.outfit, avatar.police, avatar.fashion);
            else
            {
                menuLook.DefinirPerfil(0);
                menuLook.Apply(onlinePanel.Outfit, false, menu.OnlinePage ? 0 : jobs.Account.fashionEquipped);
            }
            int previewSlot = OwnsWeapon(menu.SelectedWeapon) ? menu.SelectedWeapon : arsenal?.Slot ?? HarborArsenal.Knife;
            if (previewSlot >= 0)
            {
                if (menuWeapons[previewSlot] == null)
                {
                    Transform model = new GameObject(HarborArsenal.WeaponNames[previewSlot]).transform;
                    model.SetParent(menuWeaponMount, false);
                    HarborArsenal.BuildModel(harbor, model, previewSlot);
                    menuWeapons[previewSlot] = model;
                }
                menuBody.PoseDeAcao(previewSlot, false, 12f, false, -1f);
                menuWeaponMount.SetPositionAndRotation(menuBody.WeaponHand,
                    menuBody.Root.rotation*offsetDaMaoDaPrevia);
            }
            for(int i=0;i<menuWeapons.Length;i++)
            {
                var objeto=menuWeapons[i];
                if(objeto==null)continue;
                bool visivel=previewSlot==i;
                if(objeto.gameObject.activeSelf!=visivel)objeto.gameObject.SetActive(visivel);
            }
        }

        private bool pauseViewStored;
        private float pauseViewYaw, pauseViewPitch, pauseViewFov;
        private CostaHudObjetivoCache objetivoHud25;

        private void ShowMenu(bool pause = false)
        {
            previaImovelDoMenu=false;
            if (!pause) CancelarAtividadesCriadas23();
            duoSystem.Close();
            InterromperPtt();
            FinalizarRolamentoParaMenuOnline();
            if (!pause)
                pauseViewStored = false;
            else if (!inMenu && followCamera != null)
            {
                pauseViewStored = true;
                pauseViewYaw = yaw;
                pauseViewPitch = pitch;
                pauseViewFov = followCamera.fieldOfView;
            }
            deathScreen.Cancel();
            if (!pause)
                sideJobs?.Cancel();
            // Entrar e sair no mesmo quadro não passa pelo fade do mundo.
            if (!inMenu) urbanAudio?.PararSireneDaRua();
            inMenu = true;
            hud?.HideMeters();
            pauseMenu = pause;
            cityTitleVisible = false;
            titleCheckpointChecked = titleCheckpointReady = titleCheckpointVisible = false;
            titleContinueAt = -1f;
            titleShownAt = Time.unscaledTime;
            menuStage.gameObject.SetActive(!pause && !(XboxDevMode && !mundoJaExibidoNoXbox));
            AtualizarCameraDoTituloXbox();
            Time.timeScale = session?.Online == true ? 1 : 0;
            janelaDeLimpeza.AoAbrir(!pause && worldReady);
            SetCursor(false);
            if (!pause)
                UpdateMenuPreview();
            ApplyWorldHour();
        }

        private void AtualizarLimpezaDeAssets()
        {
            if (limpezaDeAssets?.isDone == true) limpezaDeAssets = null;
            if (!janelaDeLimpeza.Pendente) return;
            if (!inMenu || pauseMenu || enteredRun)
            {
                janelaDeLimpeza.AoAbrir(false);
                return;
            }
            bool capaSegura = worldReady && !worldLoading &&
                !blockingWorldLoad && !aplicativoSuspenso && !trocandoSlot && !pausedForFocus &&
                Application.isFocused && session != null && !session.Online && !session.Hosting &&
                !session.Connecting && !TransicaoDaSala && !menu.OnlinePage && !menu.CapturingKey;
            if (!janelaDeLimpeza.Passo(Time.unscaledTimeAsDouble, capaSegura, limpezaDeAssets != null)) return;
            using (PerfilLimpeza25.Auto()) limpezaDeAssets = Resources.UnloadUnusedAssets();
        }

        private bool skipCheckpointOnStart;

        private void ReturnToMainMenu()
        {
            EncerrarBoliche22();
            CancelarCeu22();
            EncerrarProfissoes21();
            enteredRun = false;
            skipCheckpointOnStart = true;
            if (!session.Online)
            {
                // O replay é temporário. Seu executor bloqueia o checkpoint
                // da capa enquanto a campanha principal estiver suspensa.
                FinishCampaignReplay();
                ResetRun(capturarCursor: false);
            }
            else
            {
                car = null;
                playerModel.gameObject.SetActive(true);
                arsenal.SetVisible(true);
                player.enabled = false;
                player.transform.position = CostaCity.CitySpawn + Vector3.left * 2.8f;
                player.enabled = true;
                Physics.SyncTransforms();
            }
            menu.ShowDeploy();
            ShowMenu();
        }

        private bool CanStartSoloFootball => !CostaSlots.SelecaoInsegura && jobs.PodeAbrirSlot && !worldLoading &&
            (session == null || !session.Online && !session.Hosting && !session.Connecting);

        private void StartSoloFootball() => StartSoloFootball(false);

        private void StartSoloFootball(bool treinoDeChutes)
        {
            if (football != null || !CanStartSoloFootball)
                return;
            SetCursor(false);
            footballRewarded = false;
            football = new CostaBeachFootball(harbor, followCamera, treinoDeChutes: treinoDeChutes);
            AtualizarCameraDoTituloXbox();
        }

        private void ExitFootball()
        {
            if (football.Networked)
            {
                if (!leavingFootball)
                    session.Request("football_leave", football.MatchId);
                leavingFootball = true;
                return;
            }
            bool recoveredMatch = football.BotContinuation;
            football.Release();
            football = null;
            if (futebolDaSedeSolo)
            {
                futebolDaSedeSolo = false;
                ResumeRun(restored: true);
                return;
            }
            if (recoveredMatch && session.Online)
            {
                ResumeRun(restored: true);
                return;
            }
            returnToFootballRoom = recoveredMatch && (session.Migrating || session.Connecting || session.Hosting);
            ShowMenu(pause: recoveredMatch && pauseMenu);
        }

        private bool futebolDaSedeSolo;

        private void StartRun()
        {
            if (!session.Online && !PodeAbrirSlot())
                return;
            bool restored = !session.Online && !harborJob && !skipCheckpointOnStart &&
                (RestaurarUltimoFrete(retomarSalvo: true) || RestoreAutoCheckpoint());
            skipCheckpointOnStart = false;
            if (!session.Online)
            {
                if (!restored) ResetRun();
                // Tentar de novo usa a câmera do checkpoint ou da chegada, não a da pausa.
                pauseViewStored = false;
            }
            enteredRun = true;
            ResumeRun(restored);
        }

        private void ResumeRun() => ResumeRun(false);

        private void ResumeRun(bool restored, bool apresentarCampanha = false)
        {
            bool deployFromMenu = !pauseMenu;
            if (session.Online)
            {
                bool entrouNaPartida = !enteredOnlineWorld;
                enteredRun = enteredOnlineWorld = true;
                if (entrouNaPartida)
                {
                    proximaPresenca = 0f;
                    AtualizarPresencaDaSala();
                }
            }
            if (deployFromMenu && !restored)
                transitions.Begin(session.Online ? L("Entering session", "Entrando na partida") : "Santa Luz", 1.5f, .98f);
            if (menu.SelectionVersion != appliedSelection)
            {
                appliedSelection = menu.SelectionVersion;
                EquipWeapon(menu.SelectedWeapon);
            }
            MostrarGaragemDaCapa(false);
            inMenu = false;
            AtualizarCameraDoTituloXbox();
            lastInputTime = Time.unscaledTime;
            cityTitleVisible = false;
            menuStage.gameObject.SetActive(false);
            Time.timeScale = 1;
            bool restoreView = !deployFromMenu && pauseViewStored;
            if (restoreView)
            {
                yaw = pauseViewYaw;
                pitch = pauseViewPitch;
                // Update boom safety without resetting the displayed framing to default FOV.
                PositionCamera(false);
                followCamera.fieldOfView = pauseViewFov;
            }
            else
            {
                PositionCamera(false, true);
                if (deployFromMenu) IniciarTransicaoAerea();
            }
            pauseViewStored = false;
            ApplyWorldHour();
            SetCursor(true);
            if (apresentarCampanha && !restored && !IniciarTutorialDaBalsa(avulso: false)) MostrarAberturaDaCosta();
        }

        private HarborCharacter contatoDaHistoria;
        private CostaCampaign.Node cenaPendente;

        private void MostrarAberturaDaCosta()
        {
            if (!session.Online) cenaPendente = CampanhaAtual.Current(CampaignProgress);
        }

        private void LiberarContatoDaHistoria()
        {
            if (contatoDaHistoria == null) return;
            contatoDaHistoria.Release();
            if (contatoDaHistoria.Root != null) Destroy(contatoDaHistoria.Root.gameObject);
            contatoDaHistoria = null;
        }

        private bool ApresentarHistoria()
        {
            // A abertura é do capítulo principal. Adie a cena sem consumi-la
            // e deixe StepCampaign conduzir as transições próprias do replay.
            if (CampanhaPrincipalPausada || suspendedCampaign != null) return false;
            var no = cenaPendente;
            if (no == null) return false;
            // Uma conversa não toma o volante nem interrompe um salto. Se
            // o capítulo mudou, descarte o briefing anterior sem tocar no save.
            if (!IsSinglePlayer || secondPlayer != null || !CostaPlanos.BriefingAindaPertenceAoCapitulo(
                no.id, CampanhaAtual?.Current(CampaignProgress)?.id, campaignRunner?.NoEmExecucao,
                campaignRunner?.CompletedStages ?? 0, no.id == "cl2_05" ? 1 : 0, no.ending != 0))
            {
                cenaPendente = null;
                return false;
            }
            if (car != null || vehicleMotion.Active || pursuit || wantedLevel > 0 || encounter.Active ||
                deathScreen.BlocksGameplay || UsandoPlanoSolo || !grounded || ParkourActive ||
                Sliding || rollClock > 0f || overlay != FieldOverlay.None)
                return false;
            if (no.id == "cl2_05" && CostaCampaign.TryPoint("calado", out var chegada) &&
                !CostaJobs.Near(player.transform.position, chegada, 70f)) return false;
            cenaPendente = null;
            var cena = Resources.Load<CostaCinematic>("Harbor/Cinematics/" + no.id);
            bool inicio = no.id == CostaCampaignDefinition.InicioLiberdade;
            string objetivo = inicio ? L("Enter the marked cab and pick up the passenger.",
                "Entre no táxi marcado e busque a passageira.") :
                no.ending != 0 ? CostaCampaignConsequences.ConsequenciaFinal(CampaignProgress) :
                no.stages is { Length: > 0 } ? L(no.stages[0].en, no.stages[0].pt) : "";
            string titulo = inicio ? L("Chapter 1 · Last Fare", "Capítulo 1 · Última Corrida") : no.Title;
            string fala = CostaCampaign.Dialogue(no, CampaignProgress);
            if (cena?.lines == null || cena.lines.Length == 0)
            {
                ShowWorldNotice(fala);
                if (inicio) CartaoDaPrimeiraCorrida(titulo, objetivo);
                return false;
            }

            bool iniciou = EncenaContato(cena, no.speaker, titulo, fala, objetivo);
            if (!iniciou && inicio) CartaoDaPrimeiraCorrida(titulo, objetivo);
            return iniciou;
        }

        private void CartaoDaPrimeiraCorrida(string titulo, string objetivo) =>
            transitions.Begin(titulo, 3.6f, 0f, objetivo);

        // Close do terceiro plano. A peça acompanha a respiração pelo osso,
        // sem colisores e sem sobrar na rua quando a abertura é pulada.
        private void MontarCrachaDaCorrida(HarborCharacter corpo)
        {
            var suporte = new GameObject("Crachá do porto · Última Corrida").transform;
            corpo.Rig.Fixar(suporte, corpo.Chest, new Vector3(.103f, 1.306f, .203f));
            suporte.gameObject.layer = corpo.Chest.gameObject.layer;
            Color azul = new Color(.036f, .16f, .23f);
            void Placa(string nome, float x, float y, float z, float w, float h, Color cor)
            {
                var go = harbor.Part(suporte, PrimitiveType.Cube, nome,
                    new Vector3(x,y,z), new Vector3(w,h,.003f), cor);
                go.layer = suporte.gameObject.layer;
                var malha = go.GetComponent<Renderer>();
                malha.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                malha.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            Placa("Credencial", 0, 0, 0, .081f, .104f, new Color(.91f,.89f,.74f));
            Placa("Faixa de acesso", 0, .035f, .003f, .081f, .031f, azul);
            Placa("Presilha", 0, .054f, .006f, .022f, .020f, HarborBlockout.Amber);
            Placa("Identidade", -.020f, -.002f, .003f, .028f, .032f, HarborBlockout.Mint);
            Placa("Matrícula", .016f, .006f, .003f, .032f, .006f, azul);
            Placa("Área", .011f, -.007f, .003f, .022f, .005f, azul);
            for (int i = 0; i < 7; i++)
                Placa("Leitura", (i-3)*.010f, -.035f, .003f, i%3 == 0 ? .007f : .003f, .019f, azul);
        }

        // O sedã citado pela Duda compõe o fundo dos planos gerais. Não é
        // uma vaga da frota nem entra na simulação. Se não couber, o diálogo
        // continua sem bloquear o jogador ou projetar um carro dentro da parede.
        private void EstacionarVigiaDaCorrida(Transform ancora)
        {
            var rumo = ancora.rotation * Quaternion.Euler(0f, 14f, 0f);
            for (int i = 0; i < 2; i++)
            {
                var local = ancora.position + ancora.rotation * new Vector3(-3.8f - i * 2.4f, 0f, 1.08f);
                if (!Physics.Raycast(local + Vector3.up, Vector3.down, out var piso, 1.4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || piso.normal.y < .995f ||
                    Mathf.Abs(piso.point.y - local.y) > .2f ||
                    Physics.CheckBox(piso.point + Vector3.up * .95f, new Vector3(1.15f, .88f, 2.65f), rumo,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    Physics.Linecast(ancora.position + Vector3.up * 1.5f, piso.point + Vector3.up * 1.1f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                var vigia = new CostaVehicle(harbor, transform, piso.point, rumo.eulerAngles.y,
                    new Color(.055f,.064f,.085f), style: CostaVehicle.Style.Sedan, traffic: true, preview: true);
                vigia.Root.SetParent(ancora, true);
                vigia.SetRunningLights(1f);
                return;
            }
        }

        private bool EncenaContato(CostaCinematic cena, string pessoa, string titulo, string fala, string objetivo)
        {
            if (cena.name == "cl2_02" && pessoa == "Rui") campaignRunner?.RetirarRuiDaCorrida();
            Vector3 origem = playerBody.Root.position;
            bool primeiraCorridaSolo = !session.Online && cena.name == CostaCampaignDefinition.InicioLiberdade;
            for (int i = 0; i < (primeiraCorridaSolo ? 16 : 8); i++)
            {
                Vector3 frente = Quaternion.Euler(0, yaw + CostaPlanos.RumoDoContato(i), 0) * Vector3.forward;
                Vector3 ponto = origem + frente * 1.95f;
                if (!Physics.Raycast(ponto + Vector3.up, Vector3.down, out var chao, 1.45f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || chao.normal.y < .75f ||
                    Mathf.Abs(chao.point.y - origem.y) > .38f ||
                    Physics.CheckCapsule(chao.point + Vector3.up * .4f, chao.point + Vector3.up * 1.5f,
                        .32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    Physics.Linecast(origem + Vector3.up * 1.4f, ponto + Vector3.up * 1.4f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                Color roupa = pessoa switch
                {
                    "Rui" => new Color(.16f,.29f,.55f), "Lia" => HarborBlockout.Mint,
                    "Nélio" => new Color(.28f,.35f,.54f),
                    "Nando" => new Color(.55f,.16f,.19f), _ => HarborBlockout.Amber
                };
                contatoDaHistoria = harbor.Person(pessoa, transform, chao.point, roupa);
                contatoDaHistoria.Root.rotation = Quaternion.LookRotation(-frente);
                if (cena.name == CostaCampaignDefinition.InicioLiberdade && pessoa == "Duda")
                {
                    MontarCrachaDaCorrida(contatoDaHistoria);
                    EstacionarVigiaDaCorrida(contatoDaHistoria.Root);
                }
                else if (pessoa == "Nélio")
                    harbor.VestirCena(contatoDaHistoria, "Marujo", roupa);
                else if (pessoa == "Tomé")
                    harbor.VestirCena(contatoDaHistoria, "Faroleiro", roupa);
                Quaternion anterior = playerBody.Root.rotation;
                playerBody.Root.rotation = Quaternion.LookRotation(frente);
                if (cinematics.Play(cena, contatoDaHistoria, player, () =>
                {
                    playerBody.Root.rotation = anterior;
                    LiberarContatoDaHistoria();
                    touch?.ResetInput();
                    SetCursor(Application.isFocused && !inMenu && !pausedForFocus && !aplicativoSuspenso);
                    if (primeiraCorridaSolo) CartaoDaPrimeiraCorrida(titulo, objetivo);
                    else transitions.Begin(titulo, 2.6f, .15f, objetivo);
                }, resposta: playerBody))
                {
                    SetCursor(false);
                    return true;
                }
                playerBody.Root.rotation = anterior;
                LiberarContatoDaHistoria();
                break;
            }
            ShowWorldNotice(fala);
            return false;
        }

        private bool DetalhesDoElencoAprovados() => menu != null && menu.GraphicsPreset >= 2 &&
            !menu.MemoriaPressionada && menu.PressaoGrafica < 2 && !HarborGraphics.PerfilLeveDoLauncher;

        private void BindControls()
        {
            controls = Instantiate(inputActions);
            InputActionMap map = controls.FindActionMap("Player", true);
            move = map.FindAction("Move", true);
            sprint = map.FindAction("Sprint", true);
            interact = map.FindAction("Interact", true);
            buzina = AddButton(map, "Vehicle horn", "<Gamepad>/leftStickPress");
            look = map.FindAction("Look", true);
            jump = map.FindAction("Jump", true);
            roll = map.FindAction("Crouch", true);
            shoot = AddButton(map, "Fire weapon", "<Mouse>/leftButton", "<Gamepad>/rightTrigger");
            aim = AddButton(map, "Aim weapon", "<Mouse>/rightButton", "<Gamepad>/leftTrigger");
            accelerate = map.AddAction("Accelerate vehicle", InputActionType.Value, "<Gamepad>/rightTrigger");
            reverse = map.AddAction("Reverse vehicle", InputActionType.Value, "<Gamepad>/leftTrigger");
            reload = AddButton(map, "Reload weapon", "<Keyboard>/r", "<Gamepad>/buttonWest");
            nextWeapon = AddButton(map, "Next weapon", "<Gamepad>/rightShoulder");
            previousWeapon = AddButton(map, "Previous weapon", "<Gamepad>/leftShoulder");
            restart = AddButton(map, "Restart run", "<Keyboard>/f5", "<Gamepad>/start");
            openMenu = AddButton(map, "Open menu", "<Keyboard>/escape", "<Gamepad>/select");
            jobsBoard = AddButton(map, "Jobs board", "<Keyboard>/tab", "<Gamepad>/rightStickPress");
            mapKey = AddButton(map, "City map", "<Keyboard>/m", "<Gamepad>/dpad/right");
            bagKey = AddButton(map, "Backpack", "<Keyboard>/i", "<Gamepad>/dpad/up");
            crouchKey = AddButton(map, "Crouch stance", "<Keyboard>/leftCtrl", "<Gamepad>/dpad/down");
            shoulderSwap = AddButton(map, "Swap shoulder", "<Keyboard>/v", "<Gamepad>/dpad/left");
            // No controle, entrar/sair compartilha a ação Interagir configurada pelo jogador.
            vehicleKey = AddButton(map, "Enter or exit vehicle", "<Keyboard>/f");
            threatenKey = AddButton(map, "Threaten NPC", "<Keyboard>/t");
            holsterKey = AddButton(map, "Holster weapon", "<Keyboard>/h");
            pushToTalkKey = AddButton(map, "Push to talk", "<Keyboard>/b");
            dashKey = AddButton(map, "Directional dash", "<Keyboard>/q");
            grappleKey = AddButton(map, "Grapple", "<Keyboard>/y");
            switchKey = AddButton(map, "Switch protagonist", "<Keyboard>/k");
            cameraModeKey = AddButton(map, "Car camera mode", "<Keyboard>/c");
            radioNextKey = AddButton(map, "Radio next", "<Keyboard>/rightBracket");
            radioPrevKey = AddButton(map, "Radio prev", "<Keyboard>/leftBracket");
            for (int i = 0; i < weaponSlots.Length; i++)
                weaponSlots[i] = AddButton(map, $"Weapon slot {i + 1}", $"<Keyboard>/{i + 1}");

            bindings = new CostaBindings();
            // Keep indices 0..4 compatible with existing labels/padBindings order
            bindings.Add(sprint, "Sprint", "Sprint", "Correr", 0);
            bindings.Add(jump, "Jump", "Jump / brake", "Pular / frear", 0);
            bindings.Add(roll, "Roll", "Roll", "Rolar", 0);
            bindings.Add(interact, "Interact", "Interact", "Interagir", 2);
            bindings.Add(reload, "Reload", "Reload", "Recarregar", 1);
            bindings.Add(vehicleKey, "Vehicle", "Enter / exit car", "Entrar / sair do carro", 2);
            bindings.AddCompositePart(move, "up", "MoveUp", "Move forward", "Mover frente", 0);
            bindings.AddCompositePart(move, "down", "MoveDown", "Move backward", "Mover trás", 0);
            bindings.AddCompositePart(move, "left", "MoveLeft", "Move left", "Mover esquerda", 0);
            bindings.AddCompositePart(move, "right", "MoveRight", "Move right", "Mover direita", 0);
            bindings.Add(crouchKey, "Crouch", "Crouch", "Agachar", 0);
            bindings.Add(shoot, "Shoot", "Fire", "Atirar", 1);
            bindings.Add(aim, "Aim", "Aim", "Mirar", 1);
            bindings.Add(threatenKey, "Threaten", "Threaten NPC", "Ameaçar NPC", 1);
            bindings.Add(holsterKey, "Holster", "Holster weapon", "Guardar arma", 1);
            bindings.Add(weaponSlots[0], "Slot1", "Pistol slot", "Slot Pistola", 1);
            bindings.Add(weaponSlots[1], "Slot2", "Heavy slot", "Slot Pesada", 1);
            bindings.Add(weaponSlots[2], "Slot3", "Knife slot", "Slot Faca", 1);
            bindings.Add(mapKey, "Map", "City map", "Mapa", 2);
            bindings.Add(bagKey, "Bag", "Backpack", "Mochila", 2);
            bindings.Add(jobsBoard, "Jobs", "Jobs board", "Missões", 2);
            bindings.Add(shoulderSwap, "Shoulder", "Swap shoulder", "Trocar ombro", 2);
            bindings.Add(openMenu, "Menu", "Open menu", "Abrir menu", 2);
            bindings.Add(restart, "Restart", "Restart run", "Reiniciar", 2);
            bindings.Add(pushToTalkKey, "PushToTalk", "Push to talk", "Falar (PTT)", 2);
            pushToTalkBindingIndex = bindings.Count - 1;
            bindings.Add(dashKey, "Dash", "Directional dash", "Esquiva direcional", 0);
            bindings.Add(grappleKey, "Grapple", "Grapple", "Gancho", 0);
            bindings.Add(switchKey, "Switch", "Switch protagonist", "Trocar protagonista", 2);
            bindings.Add(cameraModeKey, "CarCamera", "Car 1st person", "Câmera interna", 2);

            padBindings = new CostaPadBindings(sprint, jump, roll, interact, reload, shoot, aim,
                nextWeapon, previousWeapon, crouchKey, mapKey, bagKey, openMenu, jobsBoard, shoulderSwap);
        }

        private static InputAction AddButton(InputActionMap map, string name, string binding, string secondary = null)
        {
            InputAction action = map.AddAction(name, InputActionType.Button, binding);
            if (secondary != null)
                action.AddBinding(secondary);
            return action;
        }

        private void OnEnable()
        {
            if (!bootReady)
                return;
            InputSystem.onActionChange += TrackPromptDevice;
            InputSystem.onDeviceChange += HandleHudDeviceChange;
            CostaUi.Clicked += uiClickAudio.Play;
            CostaUi.FocusMoved += uiClickAudio.PlayFocus;
            move.actionMap.Enable();
        }

        private Gamepad padDoGestoDeAtalho;
        private bool gestoDeMovimento, gestoDeCamera;
        private float ultimoComandoDigitalDeAtalho = -1f;
        private float ultimaSelecaoDeControle = -1f;
        private float ultimaAmostraDeMouse = -1f;
        private int amostrasIntencionaisDeMouse;

        private void AtualizarGestoDeAtalho(Gamepad pad, bool camera, float magnitudeQuadrada)
        {
            if (padDoGestoDeAtalho != pad)
            {
                padDoGestoDeAtalho = pad;
                gestoDeMovimento = gestoDeCamera = false;
            }
            ref bool gesto = ref (camera ? ref gestoDeCamera : ref gestoDeMovimento);
            if (magnitudeQuadrada <= .27f * .27f)
                gesto = false;
            else if (!gesto && magnitudeQuadrada >= .57f * .57f)
            {
                gesto = true;
                if (!EvitarQueConviteRoubeP1(pad) && Time.unscaledTime - ultimoComandoDigitalDeAtalho >= .18f)
                    SelecionarControleParaDicas(pad);
            }
        }

        private void TrackPromptDevice(object source, InputActionChange change)
        {
            if (!Application.isFocused || source is not InputAction action || action.actionMap?.asset != controls)
                return;
            if (change == InputActionChange.ActionCanceled)
            {
                if (action == move)
                    gestoDeMovimento = false;
                else if (action == look)
                    gestoDeCamera = false;
                return;
            }
            if (change != InputActionChange.ActionPerformed)
                return;
            if (action == move && action.activeControl is UnityEngine.InputSystem.Controls.KeyControl tecla &&
                tecla.wasPressedThisFrame && !inMenu && overlay == FieldOverlay.None && car == null && !pausedForFocus)
            {
                Vector2 eixoTeclado = move.ReadValue<Vector2>();
                pulsoAPe.Registrar(Time.frameCount, eixoTeclado.x, eixoTeclado.y);
            }
            if (action.activeControl is UnityEngine.InputSystem.Controls.ButtonControl botao &&
                botao.device is Gamepad pad && botao.wasPressedThisFrame)
            {
                if (EvitarQueConviteRoubeP1(pad)) return;
                SelecionarControleParaDicas(pad);
            }
            else if (action.activeControl is UnityEngine.InputSystem.Controls.Vector2Control eixo &&
                eixo.device is Gamepad controle && (action == move || action == look))
                AtualizarGestoDeAtalho(controle, action == look, eixo.ReadValue().sqrMagnitude);
        }

        private void SelecionarControleParaDicas(Gamepad pad)
        {
            if (P1VinculadoLocal && (VinculoLocalUsaTeclado || pad != ControleVinculadoLocal))
                return;
            ultimaSelecaoDeControle = Time.unscaledTime;
            amostrasIntencionaisDeMouse = 0;
            CostaUi.RegistrarEntrada(CostaUi.Origem.Controle);
            CostaUi.PadDosAtalhos = pad;
            gamepad = true;
            if (promptGamepad == pad)
                return;
            promptGamepad = pad;
            padBindings.SetDevice(pad);
        }

        private void AtualizarOrigemDosAtalhos()
        {
            if (!Application.isFocused)
                return;
            if (P1VinculadoLocal)
            {
                // No 2P, mexer o mouse sobre o menu não muda o dispositivo
                // de gameplay, a navegação por controle nem o P1 da retomada.
                if (VinculoLocalUsaTeclado)
                {
                    CostaUi.RegistrarEntrada(CostaUi.Origem.TecladoMouse);
                    if (gamepad) haptics.Stop();
                    gamepad = false;
                }
                else if (ControleVinculadoLocal is { } dono && CostaUi.PadValido(dono) &&
                    (!gamepad || promptGamepad != dono || !CostaUi.DicasDeControle))
                    SelecionarControleParaDicas(dono);
                return;
            }
            var mouse = Mouse.current;
            if (CostaTouch.Available && Touchscreen.current is { } tela &&
                (tela.primaryTouch.press.wasPressedThisFrame ||
                 tela.primaryTouch.press.isPressed && tela.primaryTouch.delta.ReadValue().sqrMagnitude >= 9f))
            {
                ultimoComandoDigitalDeAtalho = Time.unscaledTime;
                CostaUi.RegistrarEntrada(CostaUi.Origem.Toque);
            }
            else if (CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
                (Keyboard.current?.anyKey.wasPressedThisFrame == true || mouse?.leftButton.wasPressedThisFrame == true ||
                 mouse?.rightButton.wasPressedThisFrame == true || mouse?.scroll.ReadValue().sqrMagnitude > 0f))
            {
                ultimoComandoDigitalDeAtalho = Time.unscaledTime;
                CostaUi.RegistrarEntrada(CostaUi.Origem.TecladoMouse);
            }
            else if (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Padrao &&
                mouse?.delta.ReadValue().sqrMagnitude >= 81f && Time.unscaledTime - ultimaSelecaoDeControle >= .36f)
            {
                // Recentrar o cursor produz um salto isolado; só troca dicas com gesto contínuo.
                float agora = Time.unscaledTime;
                amostrasIntencionaisDeMouse = agora - ultimaAmostraDeMouse < .18f ? amostrasIntencionaisDeMouse + 1 : 1;
                ultimaAmostraDeMouse = agora;
                if (amostrasIntencionaisDeMouse >= 2)
                {
                    CostaUi.RegistrarEntrada(CostaUi.Origem.TecladoMouse);
                    amostrasIntencionaisDeMouse = 0;
                }
            }
            else if ((inMenu || overlay != FieldOverlay.None) && CostaUi.MenuPad is { } pad)
            {
                if (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame ||
                    pad.dpad.up.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame ||
                    pad.dpad.left.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame)
                    SelecionarControleParaDicas(pad);
                else
                    AtualizarGestoDeAtalho(pad, false, pad.leftStick.ReadValue().sqrMagnitude);
            }
            if (gamepad && !CostaUi.DicasDeControle)
            {
                gamepad = false;
                haptics.Stop();
            }
        }

        private void OnDisable()
        {
            LimparEsteirasDaMarina();
            CancelarQuadroDaFoto();
            if(estiloFoto!=CostaFotografia.Estilo.Natural)ReporEstiloFoto();
            ResetBypassVeicular();
            EncerrarAviaoDasFitas();
            ApagarLanternaDeBolso();
            EncerrarAcenoDaRua();
            EncerrarChaveLocalizadora();
            EncerrarSinalDeParada();
            RecolherAncoraDaMarina();
            EncerrarTreinoDeFreada();
            EncerrarPeteca();
            EncerrarAvisoDaFaixa();
            EncerrarBoletimDaRua();
            LevantarDoBancoDasVelas();
            EncerrarAlameda();
            EncerrarJatosDaPraca();
            EncerrarMototaxi();
            EncerrarPipas();
            EncerrarRegata();
            EncerrarBandeja();
            EncerrarCarrilhao();
            EncerrarDespacho();
            RecolherGuardaChuva();
            EncerrarTravessiaGuiada();
            EncerrarPassarela();
            EncerrarCopaDaMare();
            CancelarAtividadesCriadas23();
            EncerrarBoliche22();
            CancelarMinigameDoMundo(capturar:false);
            if (ceu22.Ativo && player != null) VoltarDaAtividadeCeu22();
            CancelarCeu22();
            EncerrarTutorialDaBalsa(concluiu: false, seguir: false, restaurar: false);
            FecharDeposito(restaurar: false, apurar: false);
            FecharConviteLocal();
            farolLocal.Suspender();
            SuspenderLanterna();
            sombrasContato.Ocultar();
            sombrasContatoP2.Ocultar();
            opticaDaCena.Liberar();
            menu?.SuspenderDiagnostico();
            harbor?.LotesDePostes?.Suspender();
            InterromperPtt();
            policeSystem?.DefinirSirenesSuspensas(true);
            effects?.PararVeiculo();
            radio?.AjustarVolume(0f);
            vozFrete?.Parar();
            if (CostaLauncherSocial.ProfileUnavailable) return;
            OcultarNoiteDoMirante();
            if (somDaAbertura != null) somDaAbertura.volume = 0f;
            urbanAudio?.Silenciar(imediato: true);
            city?.Interiors?.SilenciarAmbiencia(imediato: true);
            InputSystem.onActionChange -= TrackPromptDevice;
            InputSystem.onDeviceChange -= HandleHudDeviceChange;
            if (uiClickAudio != null)
            {
                CostaUi.Clicked -= uiClickAudio.Play;
                CostaUi.FocusMoved -= uiClickAudio.PlayFocus;
            }
            if (!bootReady)
                return;
            haptics.Stop();
            hud?.HideMeters();
            EndPhotoMode();
            move?.actionMap.Disable();
            SetCursor(false);
        }

        private void OnDestroy()=>CostaCicloDeCena.EncerrarComSessao(
            ()=>session?.PrepararSaidaDaSala(),LimparCenaAoDestruir,()=>session?.DisposeForShutdown());

        private void LimparCenaAoDestruir(System.Action encerrarSessao)
        {
            esteiraLancha.Dispose();esteiraJet.Dispose();
            fotoPendente.Abandonar();
            if (malhaDoAviao != null) Destroy(malhaDoAviao);
            ApagarLanternaDeBolso();
            EncerrarAcenoDaRua();
            EncerrarChaveLocalizadora();
            EncerrarSinalDeParada();
            RecolherAncoraDaMarina();
            EncerrarTreinoDeFreada();
            EncerrarPeteca();
            EncerrarAvisoDaFaixa();
            EncerrarBoletimDaRua();
            LevantarDoBancoDasVelas();
            EncerrarAlameda();
            EncerrarJatosDaPraca();
            EncerrarMototaxi();
            EncerrarPipas();
            EncerrarRegata();
            EncerrarBandeja();
            EncerrarCarrilhao();
            EncerrarDespacho();
            RecolherGuardaChuva();
            EncerrarTravessiaGuiada();
            EncerrarPassarela();
            EncerrarCopaDaMare();
            LiberarVitrineUltra();
            LiberarEspecial();
            CancelarAtividadesCriadas23();
            LiberarCorridasCriadas23();
            LiberarMissaoCriada23();
            EncerrarBoliche22();
            rodaRadial.Liberar();
            cartaoMissao.Liberar();
            LiberarPolimentoAaaa();
            LiberarGameplayGta6();
            LiberarContratosEmergentes();
            CancelarMinigameDoMundo(capturar:false);
            if (CostaLauncherSocial.IsCompanion || CostaLauncherSocial.ProfileUnavailable) return;
            sombrasContato.Liberar();
            sombrasContatoP2.Liberar();
            planarRoadReflection?.Dispose();
            planarRoadReflection = null;
            cicloDaCena.Dispose();
            haptics.Release();
            hapticsP2.Release();
            deathScreen.Release();
            LiberarNotasDaBanda();
            sideJobs?.Liberar();
            civilDoChamado?.Release();
            LiberarMoradoresDaOrla();
            football?.Release();
            if (inMenu || overlay != FieldOverlay.None || minigames?.BlocksWorld == true || FalhaDaCampanhaAtiva || desconexaoControle.PausaAutomatica)
                Time.timeScale = 1;
            cinematics?.Release();
            LiberarContatoDaHistoria();
            if (planoDaAbertura != null) Destroy(planoDaAbertura);
            if (cenaDoBanco != null)
                Destroy(cenaDoBanco);
            harbor?.Mirrors?.Release();
            encerrarSessao();
            CostaLauncherSocial.UnbindPanel(onlinePanel);
            onlinePanel?.Release();
            jobs?.Ledger.FinalizarGravacoesNaInterrupcao(80);
            remotes?.Dispose();
            menu?.Release();
            CostaPreferencias.Encerrar();
            CostaAudioMix.DefinirSilencioSegundoPlano(false);
            uiClickAudio?.Release();
            loadingScreen?.Release();
            touch?.Release();
            menuBody?.Release();
            playerBody?.Release();
            if (navMeshInstance.valid)
                navMeshInstance.Remove();
            if (navigationBuild != null)
                NavMeshBuilder.Cancel(navMesh);
            Destroy(navMesh);
            Destroy(controls);
            arsenal?.Dispose();
            radio?.Dispose();
            score?.Release();
            urbanAudio?.Release();
            effects?.Release();
            bagPanel?.Release();
            hud?.Release();
            cityMap?.Release();
            encounter?.Dispose();
            StopSplitScreen();
            FinishCampaignReplay(restaurarJogador: false);
            campaignRunner?.Dispose();
            cenarioMareAlta?.Dispose();
            worldBeacon?.Dispose();
            balizaGpsPessoal?.Dispose();
            farolDaProva?.Dispose();
            LiberarCarga21();
            opticaDaCena.Liberar();
            motofreteDaOrla?.Liberar();
            atmosphere?.Release();
            venues?.Release();
            livingWorld?.Release();
            policeSystem?.Release();
            eventosMundo?.Release();
            cenografiaSantaLuz?.Release();
            feiraCena?.Liberar();
            feiraCena = null;
            LimparDomingoDaMare();
            territories?.Release();
            ReleaseWorkshop();
            city?.Interiors.Release();
            motoristaRetirado?.Release();
            donaLuzia?.Release();
            foreach (var corrida in corridasVisiveis) corrida?.Liberar();
            traffic?.Release();
            dudaDaAbertura?.Release();
            liaDaAbertura?.Release();
            rafaAguardando?.Release();
            aliadoPorto?.Release();
            city?.LiberarBairrosUltra();
            city?.LiberarOrlaCinematica();
            LiberarLuzAssadaCosta();
            harbor?.ReleaseMaterials();
        }

        private bool aplicativoSuspenso;
        private float escalaAntesDaSuspensao = 1f;

        private void OnApplicationFocus(bool focused)
        {
            if (!Application.isMobilePlatform && CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox)
                CostaAudioMix.DefinirSilencioSegundoPlano(!focused && menu?.SilenciarSegundoPlano == true);
            if(!focused)
            {
                LimparSensorDeRe();LimparPedidoDosAbrigos();
                CancelarQuadroDaFoto();
                if(secondPlayer!=null){vinculoP1.AguardarRepouso();vinculoP2.AguardarRepouso();}
            }
            if (!focused && CostaTouch.Available) CostaUi.CancelarGestoDeToque();
            // Trocar o foco pode não disparar OnApplicationPause.
            prazoDaTextura.Reiniciar();
            prazoDaNavegacao.Reiniciar();
            if (focused) CostaPressaoDeQuadro.InvalidarRefresh();
            if (!focused && (lunetaAtiva || passeioNaRoda)) EndPhotoMode();
            if (!focused) ApagarLanternaDeBolso();
            if (!focused) portaDoEntreposto.PedirFechar();
            if (!focused) EncerrarAcenoDaRua();
            if (!focused) { EncerrarChaveLocalizadora(); EncerrarSinalDeParada(); }
            if (!focused) RecolherAncoraDaMarina();
            if (!focused) { EncerrarBoletimDaRua(); EncerrarAvisoDaFaixa(); EncerrarPeteca(); EncerrarTreinoDeFreada(); }
            if (!focused) { DobrarGuardaChuva(); EncerrarAlameda(); EncerrarJatosDaPraca(); LevantarDoBancoDasVelas(); }
            if (!focused) { EncerrarCopaDaMare(); EncerrarBoliche22(); EncerrarRegata(); }
            if (!focused)
            {
                if (!photoActive) SuspenderLanterna();
                policeSystem?.DefinirSirenesSuspensas(true);
                urbanAudio?.PararSireneDaRua();
                radio?.AjustarVolume(0f);
                InterromperPtt();
                vozFrete?.Pausar(true);
                menu?.CancelarMedicaoInterrompida();
            }
            if (!bootReady)
                return;
            if (!focused)
            {
                haptics.Stop();
                hapticsP2.Stop();
                SalvarNaInterrupcao();
            }
            if (photoActive)
            {
                if(!focused){LiberarToqueFoto23();ReporEstiloFoto();}
                bool travar = focused && !cursorDiretor23;
                Cursor.lockState = travar ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !travar;
                return;
            }
            cinematics?.SetFocused(focused);
            if (!focused)
            {
                menu?.FlushGraphics();
                if (Application.isMobilePlatform && PauseForInterruption())
                    return;
                SetCursor(false);
                if (session?.Online != true && !inMenu && overlay == FieldOverlay.None)
                    PausarPorFoco();
            }
            else
                RestaurarDoFoco();
        }

        private void PausarPorFoco()
        {
            // O modo foto já congela o jogo e controla seu próprio retorno.
            // No Android, Pause(false) pode chegar antes de Focus(true).
            if (pausedForFocus || photoActive)
                return;
            escalaAntesDaSuspensao = Time.timeScale;
            pausedForFocus = true;
            Time.timeScale = 0f;
        }

        private void RestaurarDoFoco()
        {
            if (!pausedForFocus || aplicativoSuspenso || !Application.isFocused)
                return;
            pausedForFocus = false;
            if (!inMenu && overlay == FieldOverlay.None && minigames?.BlocksWorld != true && !desconexaoControle.PausaAutomatica)
                Time.timeScale = escalaAntesDaSuspensao;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused){LimparSensorDeRe();LimparPedidoDosAbrigos();CancelarQuadroDaFoto();}
            if (paused && CostaTouch.Available) CostaUi.CancelarGestoDeToque();
            if (!paused) CostaPressaoDeQuadro.InvalidarRefresh();
            if (paused && (lunetaAtiva || passeioNaRoda)) EndPhotoMode();
            if (paused) ApagarLanternaDeBolso();
            if (paused) portaDoEntreposto.PedirFechar();
            if (paused) EncerrarAcenoDaRua();
            if (paused) { EncerrarChaveLocalizadora(); EncerrarSinalDeParada(); }
            if (paused) RecolherAncoraDaMarina();
            if (paused) { EncerrarBoletimDaRua(); EncerrarAvisoDaFaixa(); EncerrarPeteca(); EncerrarTreinoDeFreada(); }
            if (paused) { DobrarGuardaChuva(); EncerrarAlameda(); EncerrarJatosDaPraca(); LevantarDoBancoDasVelas(); }
            if(paused&&photoActive){LiberarToqueFoto23();ReporEstiloFoto();}
            if (paused) { EncerrarCopaDaMare(); EncerrarBoliche22(); EncerrarRegata(); }
            if (paused)
            {
                farolLocal.Suspender();
                if (!photoActive) SuspenderLanterna();
                InterromperPtt();
                policeSystem?.DefinirSirenesSuspensas(true);
                effects?.PararVeiculo();
                radio?.AjustarVolume(0f);
                score?.PausarStems();
                audioDirector?.CancelarPttPendente();
                sedeDaOrla?.PararVentoDaVila();
                urbanAudio?.Silenciar(imediato: true);
                city?.Interiors?.SilenciarAmbiencia(imediato: true);
                vozFrete?.Pausar(true);
                menu?.CancelarMedicaoInterrompida();
            }
            if (!bootReady || aplicativoSuspenso == paused)
                return;
            aplicativoSuspenso = paused;
            prazoDaTextura.Reiniciar();
            prazoDaNavegacao.Reiniciar();
            session?.SuspenderConexao(paused);
            proximaPresenca = 0f;
            presencaDaSala = null;
            if (paused) CostaFriends.LimparPresencaDaSala(ausente: true);
            else if (session?.Online == true) AtualizarPresencaDaSala();
            else if (session?.EmRetomada != true && session?.Connecting != true)
            {
                CostaFriends.LimparPresencaDaSala(ausente: false);
                presencaDaSala = "Menu";
            }
            cinematics?.SetFocused(!paused);
            if (!paused)
            {
                RestaurarDoFoco();
                return;
            }

            haptics.Stop();
            menu?.FlushGraphics();
            SalvarNaInterrupcao(permitirEsperaCurta: true);
            ClearFootInput();
            if (!PauseForInterruption() && session?.Online != true && !inMenu && overlay == FieldOverlay.None)
                PausarPorFoco();
        }

        private void SalvarNaInterrupcao(bool permitirEsperaCurta = false)
        {
            CostaPreferencias.Atualizar(interrompendo: true);
            jobs?.Ledger.FinishBank();
            jobs?.Ledger.GravarCondicaoVeicular();
            TentarAutosave(interrompendo: true);
            if (permitirEsperaCurta)
                jobs?.Ledger.FinalizarGravacoesNaInterrupcao(200);
        }

        private void OnApplicationQuit()
        {
            if(rastroDeCargaXbox!=null)MarcaCargaXbox("Encerramento solicitado pelo sistema");
            // Inicia a remoção do anúncio antes de sair; a expiração cobre encerramento abrupto.
            session?.PrepararSaidaDaSala();
            // Se ainda houver conectividade, limpar também o estado Em partida.
            // Encerramento abrupto continua coberto pela expiração do anúncio.
            CostaFriends.LimparPresencaDaSala(ausente: true);
            if (bootReady)
                SalvarNaInterrupcao(permitirEsperaCurta: true);
        }

        private void HandleHudDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (change is InputDeviceChange.Disconnected or InputDeviceChange.Removed or InputDeviceChange.Disabled or
                InputDeviceChange.SoftReset or InputDeviceChange.HardReset)
                InterromperPtt();
            if (device != promptGamepad ||
                change is not (InputDeviceChange.Disconnected or InputDeviceChange.Removed or InputDeviceChange.Disabled))
                return;

            promptGamepad = null;
            gamepad = false;
            CostaUi.PadDosAtalhos = null;
            if (CostaUi.DicasDeControle)
                CostaUi.LimparOrigem();
            padBindings.SetDevice(null);
            haptics.Stop();
            ClearFootInput();
            if (secondPlayer == null && (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox || IsSinglePlayer) &&
                worldReady && enteredRun && !inMenu && overlay == FieldOverlay.None && !photoActive &&
                cinematics?.Active != true && !deathScreen.BlocksGameplay && !FalhaDaCampanhaAtiva &&
                football == null && minigames?.BlocksWorld != true && state is not (RunState.Delivered or RunState.Caught))
            {
                desconexaoControle.AoDesconectar(session?.Online == true);
                if (desconexaoControle.PausaAutomatica)
                {
                    rodaRadial.Cancelar();
                    rodaAbertaPorControle = false;
                    lbSeguradoPor = 0f;
                    lbAbriuRoda = false;
                    escalaTempoRoda = 1f;
                    escalaAntesDesconexao = 1f;
                    Time.timeScale = 0f;
                    SilenciarAmbiencia();
                }
                return;
            }
            if (secondPlayer == null)
                PauseForInterruption();
        }

        private bool PauseForInterruption()
        {
            if (!worldReady || !IsSinglePlayer || !enteredRun || inMenu || overlay != FieldOverlay.None ||
                photoActive || cinematics?.Active == true || deathScreen.BlocksGameplay || FalhaDaCampanhaAtiva ||
                football != null || minigames?.BlocksWorld == true || state is RunState.Delivered or RunState.Caught)
                return false;

            pausedForFocus = false;
            ShowMenu(pause: true);
            return true;
        }

        private readonly CostaSession.Avatar networkPose = new();

        private CostaSession.Avatar CaptureNetworkPose()
        {
            CostaSession.Avatar pose = networkPose;
            pose.pos = player.transform.position;
            pose.yaw = car != null ? car.Root.eulerAngles.y : playerModel.eulerAngles.y;
            pose.revision = netRevision;
            pose.playing = enteredOnlineWorld;
            pose.aiming = aimingPose;
            pose.aimPitch = pitch;
            pose.standing = grounded && !crouching && rollClock <= 0 && car == null;
            pose.crouched = crouching;
            pose.jumpPose = car == null && rollClock <= 0f && (!grounded || landing > 0)
                    ? grounded ? CostaTravessia.Pouso(1f - landing / landingDuration) : CostaTravessia.Voo(verticalSpeed)
                    : -1;
            pose.rollPose = car == null && rollClock > 0f ? CostaRoll.Progress(rollClock) : -1f;
            pose.sliding = car == null && Sliding;
            pose.moving = !inMenu && overlay == FieldOverlay.None && walking;
            pose.running = !inMenu && overlay == FieldOverlay.None && runningPose;
            pose.bikeLean = car != null ? car.RiderLean : 0;
            bool podeManobrar = CanUseDrivingControls && !inMenu && overlay == FieldOverlay.None && !vehicleMotion.Active;
            pose.pedirGrau = podeManobrar && car.IsBike && Held(roll, TouchControl.Roll) && engineThrottle > .25f;
            pose.pedirDesvirar = podeManobrar && !car.IsBike && Mathf.Abs(MovementInput().x) > .65f;
            pose.boosting = car != null && car.NitroActive && !inMenu && overlay == FieldOverlay.None && !vehicleMotion.Active;
            pose.braking = car != null && vehicleBraking;
            pose.held = car != null ? CostaVehicle.EncodeSpeed(car.SignedSpeed) : 0;
            AplicarCamposGta6NaPose(pose);
            CaptureParkour(pose);
            return pose;
        }

        private float proximaPresenca;
        private string presencaDaSala;
        private bool exporSalaAosAmigos, salaVisivelExigeSenha;

        private void AtualizarPresencaDaSala()
        {
            if (Time.unscaledTime < proximaPresenca) return;
            proximaPresenca = Time.unscaledTime + 6f;
            if (!aplicativoSuspenso && exporSalaAosAmigos && session?.Online == true && session.Hosting &&
                CostaMpsRooms.TryCode(session.RoomInvite, out _))
                CostaFriends.SetFriendsRoom(session.RoomInvite, session.RoomName, session.HumanCount,
                    CostaSession.MaxPlayers, salaVisivelExigeSenha);
            else CostaFriends.SetFriendsRoom(null, null, 0, 0);
            if (!enteredOnlineWorld)
            {
                const string menuDaSala = "Menu";
                if (presencaDaSala != menuDaSala)
                {
                    presencaDaSala = menuDaSala;
                    CostaFriends.SetPresence(Unity.Services.Friends.Models.Availability.Online, menuDaSala);
                }
                return;
            }
            string atividade = session.UsesChaosRounds ? L("Chaos", "Caos") :
                football != null ? L("Football", "Futebol") :
                CheckpointDaProva.HasValue || CheckpointDaTemporada.HasValue ? L("Racing", "Em prova") :
                EstouNaLancha ? L("Boating", "De lancha") :
                car != null ? L("Driving", "Dirigindo") : L("Exploring", "Explorando");
            int livres = CostaSession.MaxPlayers - session.HumanCount;
            string vagas = livres <= 0 ? L("Full", "Lotada") : livres == 1 ? L("1 slot", "1 vaga") :
                L($"{livres} slots", $"{livres} vagas");
            string atual = $"{atividade} · {vagas}";
            if (presencaDaSala == atual) return;
            presencaDaSala = atual;
            CostaFriends.SetPresence(Unity.Services.Friends.Models.Availability.Busy, atual, livres);
        }

        // Enquanto o transporte troca de anfitrião ou retoma uma suspensão, Online
        // pode ficar falso sem que o estado local do solo tenha sido restaurado.
        private bool TransicaoDaSala => session != null && !session.Online &&
            (session.EmRetomada || wasOnline && (session.Connecting || session.Hosting));

        private void TickNetwork()
        {
            if (!session.Online && !session.Connecting && !session.Hosting && !session.EmRetomada && !wasOnline
                && !soloConnectionPending)
                return;

            int priorHeat = session.Local?.wantedLevel ?? 0;
            session.InteriorListener = followCamera.transform.position;
            session.Tick(CaptureNetworkPose());
            if (!session.Online && wasOnline)
            {
                LimparDanoOnline();
                if (chatOpen || chatKeyboard != null) CloseChat(capturarCursor: false);
                CostaFriends.LimparPresencaDaSala(ausente: true);
                // Nova presença quando a sala realmente voltar, mesmo se a
                // atividade anterior era idêntica.
                presencaDaSala = null;
                proximaPresenca = 0f;
            }
            if (session.Online && wasOnline)
                AtualizarPresencaDaSala();
            SetChaosCourse(session.NeedsChaosCourse);
            int impactBudget = 16;
            while (impactBudget-- > 0 && session.ReadImpact(out var impact))
                effects.SurfaceHit((CostaWorldDamage.Surface)impact.material, impact.point, impact.normal, impact.broken,
                    followCamera.transform.position);
            var harm = session.Harm;
            if(harm.Amount>0)
            {
                fonteDoDanoOnline=harm.Fonte;
                vidaPerdidaOnline=harm.VidaPerdida;
                danoOnlineAte=Time.unscaledTimeAsDouble+3d;
                effects.CombatFeedback(harm.Source,harm.Amount);
                // Uma queda ou saída de emergência não inicia trilha de
                // combate. Hosts antigos mantêm a resposta anterior.
                if(harm.Fonte is CostaSession.FonteDanoSala.Desconhecida or CostaSession.FonteDanoSala.Combate or CostaSession.FonteDanoSala.Campanha)
                    score.Combat();
                CameraKickDe(harm.Source, Mathf.Lerp(.15f, .68f, Mathf.Clamp01(harm.Amount / 60f)));
                RegistrarDanoDirecional(harm.Source);
                hurtPulse = Mathf.Clamp01(hurtPulse + Mathf.Lerp(0.28f, 0.72f, harm.Amount / 55f));
                haptics.Play(CostaHaptics.Cue.Impact, Mathf.Lerp(0.3f, 0.85f, harm.Amount / 55f));
            }
            if (session.HitMarkerPending)
            {
                session.HitMarkerPending = false;
                RegisterCombatHit(session.HitMarkerKill, session.HitMarkerOutcome);
            }
            else if (session.BlockMarkerPending)
                arsenal.ShowBlock();
            session.BlockMarkerPending = false;
            if (session.Pressure.HasValue && harm.Amount == 0)
            {
                effects.CombatFeedback(session.Pressure.Value, 0);
                score.Combat(2.8f);
            }
            // NoticeEvent consome a fila. Leia uma única vez e só confirme
            // a operação após a resposta autoritativa, nunca ao apertar Usar.
            int avisoDaSala = session.NoticeEvent;
            switch (avisoDaSala)
            {
                case 3: case 4: effects.Play(Cue.Cuffs); break;
                case 5: achievements.OnRobbery(); progression.Award(150); effects.Play(Cue.Loot); haptics.Play(CostaHaptics.Cue.HeavyStep, 0.35f); break;
                case 7: effects.Play(Cue.Sale); haptics.Play(CostaHaptics.Cue.HeavyStep, 0.35f); break;
                case CostaSession.VehiclePurchasedNotice: achievements.OnCarPurchase(); effects.Play(Cue.Purchase); break;
                case CostaSession.EscapedHeatNotice:
                    achievements.Unlock("escape_3star");
                    progression.Award(90);
                    break;
                case CostaSession.SurvivedSiegeNotice:
                    achievements.Unlock("survive_siege");
                    break;
                case CostaSession.SideJobPaidNotice:
                    progression.Award(120);
                    effects.Play(Cue.Reward);
                    break;
                case 39: progression.Award(225); break;
                case 8: effects.Play(Cue.Purchase); haptics.Play(CostaHaptics.Cue.HeavyStep, 0.35f); break;
                case 11:
                    effects.Play(Cue.Wasted,0.72f);
                    deathScreen.BeginMultiplayer(TextoUltimoDanoOnline());
                    break;
                default:
                    if (avisoDaSala > 0) effects.RespostaDeInteracao(avisoDaSala);
                    break;
            }
            if (session.Online && priorHeat == 0 && session.Local.wantedLevel > 0)
                effects.Play(Cue.Alert, 0.32f);

            if (!session.Online)
            {
                if (TransicaoDaSala)
                {
                    if (vivoxVoice != null && !string.IsNullOrEmpty(vivoxVoice.DesiredRoom))
                        vivoxVoice.Leave();
                    InterromperPtt();
                    return;
                }
                if (soloConnectionPending && !session.Connecting && !session.Hosting)
                {
                    soloConnectionPending = false;
                    if (!wasOnline)
                    {
                        AplicarBuildsDaGaragem();
                        soloContractCar = soloDrivenCar = null;
                    }
                }
                if (wasOnline)
                {
                    // A cena devolve o controle da câmera e pode travar o cursor.
                    // Encerrá-la antes de recompor o solo e exibir o menu.
                    if (cinematics?.Active == true) cinematics.Finish();
                    onlinePanel.LimparErroAnterior();
                    deathScreen.Cancel();
                    CancelarConfirmacaoCompra();
            sideJobs?.Cancel();
                    foreach (var corrida in corridasVisiveis) corrida?.Cancel();
                    cars = soloFleet;
                    wasOnline = false;
                    if (vivoxVoice != null) vivoxVoice.Leave();
                    InterromperPtt();
                    CostaFriends.SetPresence(Unity.Services.Friends.Models.Availability.Online, "Menu");
                    AplicarBuildsDaGaragem(reativarCarros: true);
                    enteredOnlineWorld = false;
                    equipSequence = 0;
                    queuedEquip = -1;
                    netRevision = -1;
                    staminaRefill = 0;
                    pendingBuy = -1;
                    remotes.Clear();
                    arsenal.SetOnlineWeapons(null);
                    localLook.Apply(onlinePanel.Outfit, false, jobs.Account.fashionEquipped);
                    localLook.DefinirPerfil(0);
                    jobs.SetOnlineDoors(false);
                    city.UpdateHouseDoors(jobs, false, snap: true);
                    jobs.ResumeAfterSession();
                    CloseOverlay();
                    policeSystem?.SetActiveForOnline(false);
                    ResetRun(resetJob: false);
                    if (soloContractCar != null)
                        soloContractCar.ApplyNetwork(soloContractCarPosition, soloContractCarYaw, 0, true);
                    encounter.SetOnline(false);
                    hostages?.SetOnline(false);
                    UpdateContractWeapon();
                    if (soloResumable)
                    {
                        player.enabled = false;
                        player.transform.position = soloPosition;
                        player.enabled = true;
                        yaw = soloYaw;
                        pitch = soloPitch;
                        playerModel.rotation = Quaternion.Euler(0, yaw, 0);
                        if (segundaFrentePorto && jobs.Account.checkpoint?.segundaFrente == true)
                            AplicarAtorPorto(true, jobs.Account.checkpoint.node);
                        if (soloDrivenCar != null)
                        {
                            soloDrivenCar.ApplyNetwork(soloDrivenPosition, soloDrivenYaw, 0, true);
                            player.transform.position = soloDrivenPosition;
                            EnterVehicle(soloDrivenCar);
                        }
                        Physics.SyncTransforms();
                    }
                    soloContractCar = soloDrivenCar = null;
                    harborJob = soloHarborJob;
                    enteredRun = soloResumable;
                    state = soloState;
                    escapeStartedAt = Time.time - soloEscapeElapsed;
                    cargo.SetActive(harborJob && state == RunState.FindCargo);
                    wantedLevel = soloWantedLevel;
                    recoveryMissionStar = soloRecoveryMissionStar;
                    nextCrime = Time.time + soloCrimeRemaining;
                    if (wantedLevel > 0)
                    {
                        pursuit = true;
                        pursuitPeak = soloPico;
                        siegeSeconds = soloCerco;
                        policeSystem?.Retomar(soloRastro, Time.time - soloRastroEm, wantedLevel, player.transform.position, car);
                    }
                    menu.ShowOnline();
                    ShowMenu(pause: soloResumable);
                }
                return;
            }

            if (session.ConfirmouRetomada)
            {
                netRevision = -1;
                remotes.Clear();
            }
            bool joined = !wasOnline;
            if (joined)
            {
                StopSplitScreen();
                FinishCampaignReplay();
            }
            if (joined)
            {
                deathScreen.Cancel();
            sideJobs?.Cancel();
                soloConnectionPending = false;
                soloResumable = CanResume();
                soloHarborJob = harborJob;
                soloState = state;
                soloPosition = ceu22.Ativo ? partidaCeu22 : mergulhoSolo ? CostaNaufragio.Cais :
                    (usandoJet ? jetSolo : barcoSolo).ABordo(1)
                        ? CostaArquipelago.CaisMaisProximo((usandoJet ? jetSolo : barcoSolo).pos) : player.transform.position;
                mergulhoSolo = false;
                CancelarCeu22();
                EncerrarJet();
                barcoSolo = new CostaArquipelago.Barco();
                soloYaw = yaw;
                soloPitch = pitch;
                soloEscapeElapsed = state == RunState.Escape ? Time.time - escapeStartedAt : 0;
                soloWantedLevel = wantedLevel;
                soloRecoveryMissionStar = recoveryMissionStar;
                soloRastro = policeSystem != null ? policeSystem.Rastro : default;
                soloRastroEm = Time.time;
                soloPico = pursuitPeak;
                soloCerco = siegeSeconds;
                soloCrimeRemaining = Mathf.Max(0, nextCrime - Time.time);
                jobs.PauseForSession();
                encounter.SetOnline(true);
                hostages?.SetOnline(true);
                arsenal.SetLoanerPistol(false);

                // Mantém a frota local até a entrada confirmada. Oculta apenas veículos de missão exclusivos do solo.
                soloFleet[CostaVehicle.GarageSize].Root.gameObject.SetActive(false);
                cars = networkFleet;
                wasOnline = true;
                // A ponte da sessão alterna Host/Replica e aplica snapshots, sem população local paralela.
                proximaPresenca = 0;
                presencaDaSala = null;
                if (CostaMpsRooms.TryCode(session.RoomInvite, out _))
                    CostaFriends.BeginInitialize();
                AtualizarPresencaDaSala();
                if (vivoxVoice != null)
                {
                    vivoxVoice.Begin(session.Local?.name ?? PlayerPrefs.GetString("CostaMultiplayerName", "Player"), followCamera != null ? followCamera.transform : null);
                }
                soloSeat = soloLift = -1;
                jobs.SetOnlineDoors(true);
                city.UpdateHouseDoors(jobs, true, snap: true);
                pursuit = false;
                harborJob = false;
                cargo.SetActive(false);
                policeSystem?.SetActiveForOnline(true);
                audioDirector?.ResetDespacho();
                ResetBypassVeicular();
                session.Request("outfit", onlinePanel.Outfit);
                // A connection can finish while a solo session is active.
                CloseOverlay();
                if ((session.ConsumirEntradaDoConvite() || session.ConfirmouRetomada) && Application.isFocused && !pausedForFocus)
                {
                    pauseMenu = false;
                    ResumeRun(restored: true);
                }
                else
                {
                    menu.ShowOnline();
                    ShowMenu();
                }
            }

            if (vivoxVoice != null)
            {
                if (session.VoiceSession.Length > 0 && vivoxVoice.DesiredRoom != session.VoiceSession)
                    vivoxVoice.JoinRoom(session.VoiceSession);

                while (vivoxVoice.TryDequeueTextMessage(out var vivoxMsg))
                {
                    string sender = vivoxMsg.IsDirect ? "[DM] " + vivoxMsg.SenderName : vivoxMsg.SenderName;
                    session.PushExternalChat(sender, vivoxMsg.Text, vivoxMsg.SystemNotice);
                }

            }

            CostaSession.Avatar avatar = session.Local;

            if (staminaRefill != session.StaminaRefill)
            {
                staminaRefill = session.StaminaRefill;
                stamina = MaxStamina;
            }
            if (avatar.held > 0 && overlay != FieldOverlay.None)
                CloseOverlay();
            bool syncCars = joined;
            bool chaosRound = session.UsesChaosRounds;
            bool authorityDrives = session.Hosting && chaosRound;
            for (int i = 0; !authorityDrives && i < cars.Length; i++)
            {
                if (CostaVehicle.IndiceDeTransito(i) && !cars[i].RetiradoDoFluxo) continue;
                bool relevant = session.CarRelevant(i);
                bool reapareceu = !session.Hosting && relevant && !cars[i].Root.gameObject.activeSelf;
                if (!session.Hosting && cars[i].Root.gameObject.activeSelf != relevant)
                {
                    cars[i].Root.gameObject.SetActive(relevant);
                    syncCars = true;
                }
                if (!relevant) continue;
                CostaSession.Vehicle vehicle = session.Cars[i];
                cars[i].ApplyBuild(vehicle.tune);
                bool isPassengerHere = i == avatar.vehicle && avatar.seatIndex > 0;
                bool predictingNitro = !chaosRound && !joined && i == avatar.vehicle &&
                    avatar.seatIndex == 0 && netRevision == avatar.revision;
                cars[i].ApplyNitro(vehicle.nitroCharge, vehicle.nitroActive, predictingNitro);
                // Ao voltar à área de interesse, a última posição conhecida pode
                // estar a quarteirões de distância. Não atravesse a rua interpolando.
                // Passageiros veem a mesma curva do carro que os observadores.
                // Durante o embarque vale o ponto de porta confirmado pelo host.
                if ((i != avatar.vehicle || isPassengerHere && netRevision == avatar.revision) &&
                    i != avatar.doorCar && session.PoseRemotaDoCarro(i, out var amostra, out bool corte))
                    syncCars |= cars[i].ApplyNetwork(new Vector3(amostra.X, amostra.Y, amostra.Z),
                        amostra.Rumo, amostra.Velocidade, corte || joined || reapareceu,
                        amostra.Inclinacao, interpolado: true);
                else if (reapareceu || chaosRound || i != avatar.vehicle || netRevision != avatar.revision || isPassengerHere ||
                    Mathf.Abs(vehicle.capotamento) >= 120f)
                    syncCars |= cars[i].ApplyNetwork(vehicle.pos, vehicle.yaw, vehicle.speed,
                        joined || reapareceu || i == avatar.vehicle && !isPassengerHere && (!chaosRound || netRevision != avatar.revision)
                        || !session.Hosting && CostaCurvaDaFrota.CortarReposicao(
                            (vehicle.pos - cars[i].Root.position).sqrMagnitude, vehicle.speed),
                        vehicle.lean);
                else if (!session.Hosting && (session.ChaosRule == CostaChaosRule.BouncyCars ||
                    vehicle.pos.y > .001f || cars[i].Root.position.y > .001f))
                    syncCars |= cars[i].FollowChaosHeight(vehicle.pos.y);
                if (!chaosRound)
                    cars[i].ApresentarAcrobacias(vehicle.arfagem, vehicle.capotamento, vehicle.grau);
                cars[i].ApplyExtras(vehicle.extrasMask);
                cars[i].SetDamage(new Vector2(vehicle.frontDamage, vehicle.rearDamage));
                cars[i].ApplyCombatState(vehicle.tireMask,vehicle.glassMask,vehicle.fuelBurning,vehicle.wrecked,effects,
                    estadoHistorico:!session.Hosting&&(joined||reapareceu));
                cars[i].AplicarCosmeticoRemoto(vehicle.sujeira, vehicle.brilhoDiscoFreio,
                    vehicle.pulsoBackfire, vehicle.intensidadeFaroisIgnicao, effects);
            }

            if (syncCars)
                Physics.SyncTransforms();

            sideJobs?.Present(session.SideJob, avatar.vehicle >= 0 && avatar.vehicle < cars.Length ? cars[avatar.vehicle] : null);
            for (int i = 0; i < corridasVisiveis.Length; i++)
            {
                var veiculo = session.CarRelevant(i) ? session.Cars[i] : null;
                if (veiculo?.corrida == null || !CostaSideJobs.IsPassengerJob(veiculo.corrida.job) ||
                    !veiculo.corrida.historia && veiculo.driver == avatar.id)
                {
                    if (corridasVisiveis[i]?.Active == true) corridasVisiveis[i].Cancel();
                    continue;
                }
                corridasVisiveis[i] ??= new CostaSideJobs(harbor, transform, replica: true) { Efeitos = effects };
                corridasVisiveis[i].Present(veiculo.corrida, cars[i]);
            }

            if (!session.Hosting && session.PoliciaRecebida != null)
                policeSystem?.ApplyOnlineSnapshot(session.PoliciaRecebida, Time.deltaTime, player.transform.position);

            if (session.TryConsumirPitRecebido(out Vector3 dirPit, out PitImpulso impPit, out Vector3 ptPit))
            {
                car?.ReceberPit(dirPit, impPit);
                bool pausadoOnline = inMenu || overlay != FieldOverlay.None || Time.timeScale == 0f;
                juicePerseguicao.AoPit(
                    new PitEvento(ptPit, Mathf.Clamp01(Mathf.Abs(impPit.Giro) / 320f), false, false),
                    true, pausadoOnline, menu.ReduzirMovimento,
                    menu.VibracaoColisao ? menu.GanhoVibracaoChoque : 0f, CameraKick, haptics);
            }

            if (session.TryConsumirPitFxRecebido(out Vector3 fxPt, out float fxInt))
            {
                float distSq = (fxPt - player.transform.position).sqrMagnitude;
                if (distSq < 62f * 62f)
                {
                    float ganho = Mathf.Clamp01(fxInt) * Mathf.InverseLerp(62f, 8f, Mathf.Sqrt(distSq));
                    if (!menu.ReduzirMovimento && ganho > 0.05f)
                        CameraKick(0.32f * ganho);
                    if (menu.VibracaoColisao && ganho > 0.1f)
                        haptics.Colisao(10f, 5f * ganho, menu.GanhoVibracaoChoque * ganho);
                }
            }

            if (avatar.ejetado)
            {
                player.enabled = false;
                player.transform.position = Vector3.Lerp(player.transform.position, avatar.pos,
                    1f - Mathf.Exp(-24f * Time.unscaledDeltaTime));
                player.enabled = true;
            }

            if (netRevision != avatar.revision)
            {
                bool keepSlideCrouch = Sliding && avatar.crouched && avatar.vehicle < 0;
                netRevision = avatar.revision;
                vehicleMotion.Begin(avatar, cars);
                state = RunState.FindCargo;
                car = avatar.vehicle >= 0 ? cars[avatar.vehicle] : null;
                player.enabled = false;
                player.transform.position = car != null ? car.Root.position : avatar.pos;
                playerModel.localPosition = Vector3.zero;
                playerModel.rotation = Quaternion.Euler(0, avatar.yaw, 0);
                playerModel.gameObject.SetActive(car == null || car.IsBike);
                arsenal.SetVisible(car == null);
                ResizeController(1.8f);
                ApplyVehiclePresentation();
                crouching = walking = runningPose = false;
                grounded = true;
                verticalSpeed = -2.3f;
                rollClock = 0;
                ResetFootMotion();
                if (keepSlideCrouch)
                {
                    crouching = crouchToggled = true;
                    ResizeController(CostaSlide.Height);
                }
                yaw = avatar.yaw;
                if (!inMenu && football == null && !vehicleMotion.Active)
                    PositionCamera(false, true);
            }

            arsenal.SetOnlineWeapons(session.WeaponMask);
            if (joined || wasPolice != avatar.police)
            {
                wasPolice = avatar.police;
                pendingBuy = -1;
                arsenal.Reset();
                arsenal.Select(avatar.equipped);
            }
            if (avatar.playing && queuedEquip >= 0)
            {
                session.Equip(queuedEquip, ++equipSequence);
                queuedEquip = -1;
            }
            else if (queuedEquip < 0 && session.EquipAcknowledged == equipSequence && arsenal.Slot != avatar.equipped)
            {
                arsenal.Select(avatar.equipped);
            }
            arsenal.SyncAmmo(session.Loaded, session.Reloading);
            arsenal.ConfirmarRecargaOnline(avatar.reloadNumber, avatar.reloadedWeapon, joined,
                avatar.playing && !inMenu && !deathScreen.BlocksGameplay && !pausedForFocus, effects);
            if (pendingBuy >= 0 && arsenal.Owned(pendingBuy))
            {
                EquipWeapon(pendingBuy);
                pendingBuy = -1;
            }
            localLook.AplicarOnline(avatar.visualSlot, avatar.id, avatar.outfit, avatar.police, avatar.fashion);
            remotes.Refresh(session, cars, followCamera);
            robberies.Refresh(session.Sites, LojasNoModoLivre, InteriorHour);
        }

        private bool Pressed(InputAction action, TouchControl control) =>
            !entradaP1Suspensa && (action.WasPressedThisFrame() || touch.Pressed(control));
        private bool Held(InputAction action, TouchControl control) =>
            !entradaP1Suspensa && (action.IsPressed() || touch.Down(control));
        private bool CanUseDrivingControls => car != null && (!session.Online || session.Local?.seatIndex == 0);
        private int LimiteDoPasseioP1=>CostaTvSettings.LimitePasseio!=0&&car!=null&&CanUseDrivingControls&&
            Lazer22Livre&&LazerExclusivoDisponivel()&&!pursuit&&wantedLevel==0&&!BecoAtivo&&!EventoSantaLuzAtivo&&
            !car.IsBike&&!car.Wrecked&&!car.FuelBurning&&!car.AcrobaciaPendente&&!photoActive&&!AberturaAtiva&&!UsandoPlanoSolo
            ?CostaTvSettings.LimitePasseio:0;
        private bool DensidadeDaCidadeAtiva=>menu!=null&&CostaDensidadeDaCidade.ExtrasPermitidos(
            CostaTvSettings.DensidadeSolo,menu.GraphicsPreset,HarborGraphics.PerfilLeveDoLauncher,menu.MemoriaPressionada);
        private bool TouchNitro => CanUseDrivingControls && (car.HasNitro || session.ChaosRule == CostaChaosRule.InfiniteNitro);
        private bool TouchVehicleHop => CanUseDrivingControls &&
            (session.ChaosRule == CostaChaosRule.BouncyCars || car.IsBike && !session.UsesChaosRounds);
        private bool PassageiroNoHudTouch => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android &&
            car != null && !CanUseDrivingControls;
        private bool DisparoNoHudTouch => CostaHudLayout.Atual != CostaHudLayout.Plataforma.Android ||
            car == null || (arsenal != null && (arsenal.Owned(0) || arsenal.Owned(2)));
        private Vector2 MovementInput()
        {
            Vector2 entrada = touch.Down(TouchControl.Move) ? touch.Move : move.ReadValue<Vector2>();
            if (CanUseDrivingControls && touch.PedalAtivo)
                entrada.y = touch.EixoDosPedais;
            return EntradaFinita(entrada);
        }

        private Vector2 MoldarCaminhadaDoControle(Vector2 input)
        {
            var eixo = CostaControlesHud.CurvaAPe(input.x, input.y, .125f, menu.CurvaControleAPe);
            return new Vector2(eixo.X, eixo.Y);
        }

        private void AplicarDirecaoControle(ref Vector2 entrada)
        {
            if (touch.Down(TouchControl.Move) || touch.PedalAtivo || move.activeControl?.device is Keyboard ||
                P1VinculadoLocal && VinculoLocalUsaTeclado)
                return;
            var stick = move.activeControl as UnityEngine.InputSystem.Controls.StickControl;
            if (stick == null && entrada == Vector2.zero && gamepad)
                stick = P1VinculadoLocal ? ControleVinculadoLocal?.leftStick :
                    promptGamepad?.leftStick ?? Gamepad.current?.leftStick;
            if (stick != null)
            {
                float eixo = stick.ReadUnprocessedValue().x;
                entrada.x = Mathf.Sign(eixo) * Mathf.Clamp01(
                    Mathf.InverseLerp(menu.ZonaDirecao, .98f, Mathf.Abs(eixo)) * menu.GanhoDirecao);
            }
            if (P1VinculadoLocal ? CostaUi.PadValido(ControleVinculadoLocal) : Gamepad.current != null)
                entrada.y = accelerate.ReadValue<float>() - reverse.ReadValue<float>();
        }

        private void ApplyWorldHour()
        {
            bool online = session?.Online == true;
            float? hour = null;
            if (cinematics?.CartaoInicialVisivel == true)
                hour = CostaTitleBackdrop.HoraDoCartaoDeCalado;
            else if (!inMenu || pauseMenu || titleCheckpointVisible || TitleContinuing)
                hour = InteriorHour;
            else if (cityTitleVisible)
                hour = menu.ModeloDaCapa != null ? menu.HoraDaGaragem : titleBackdrop.Hour;
            var weather = hour.HasValue ? HarborWeather.Conditions.At(hour.Value) : default;
            float naturalWet = weather.Wet;
            Vector3 observador = player != null ? player.transform.position : followCamera.transform.position;
            float temporal = Mathf.Max(online ? session.TemporalDaOrla : 0f, eventosMundo != null ? eventosMundo.IntensidadeTemporal : 0f);
            AtualizarCenarioMare(online);
            float temporalBalsa = TemporalDaBalsa ? .86f : 0f;
            float temporalRoteiro = Mathf.Max(temporalCampanhaMare, temporalBalsa);
            if (TemporalDaMareAlta) temporalRoteiro = Mathf.Max(temporalRoteiro, .78f);
            if (temporalRoteiro > .01f)
                weather = weather.ComTemporalDaCampanha(temporalRoteiro);
            // No multiplayer preservamos a aderência comum definida pelo relógio
            // da sala; chuva local e de roteiro não alteram a simulação da rede.
            bool rede = online || session?.Hosting == true || session?.Connecting == true;
#if UNITY_ANDROID && COSTA_ENSAIO_ANDROID && !UNITY_EDITOR
            if (!rede && !inMenu && roteiroAndroid is { } roteiro)
            {
                hour = roteiro.Hora;
                weather = HarborWeather.Conditions.At(roteiro.Hora);
                if (roteiro.Chove) weather = weather.ComTemporalDaCampanha(1f);
                temporal = 0f;
            }
#endif
            if (!rede && TryObterOverrideBenchmarkVisual(out float horaBench, out bool chuvaBench))
            {
                hour = horaBench;
                weather = HarborWeather.Conditions.At(horaBench);
                if (chuvaBench) weather = weather.ComTemporalDaCampanha(1f);
                temporal = 0f;
            }
            float pista = rede ? naturalWet : weather.Wet;
            float temporalLocal = rede ? 0f : temporal;
            // Preservar a chuva de fundo antes de recortá-la pela posição da câmera.
            climaDosMoradores = new CostaCitizenWeather(weather.Rain, weather.Mist, temporalDaOrla: temporalLocal);
            motofreteDaOrla?.Atualizar(worldReady && !rede && (!inMenu || pauseMenu), observador,
                secondPlayer != null ? secondPlayer.transform : null, climaDosMoradores);
            if (temporal > 0f)
                weather = weather.ComTemporalDaOrla(temporal, observador);
            worldWeather = weather;
            atmosphere.TickThunder(hour, weather, effects, haptics);
            menu.SetWorldHour(hour, CostaTvSettings.ReduzirClaroes ? weather.SemClarao() : weather);
            bool jogoOptico = hour.HasValue && !inMenu && !pausedForFocus && !aplicativoSuspenso &&
                !worldLoading && secondCamera == null;
            bool carroComVidro = car != null && !car.IsBike;
            bool calorNaRua = false;
            if (jogoOptico && menu.GraphicsPreset >= 4 && menu.PressaoGrafica == 0 &&
                hour >= 10f && hour <= 16.5f && weather.Rain < .14f && weather.Clouds < .58f)
            {
                Transform vista = followCamera.transform;
                Vector3 frente = vista.forward;
                frente.y = 0;
                Vector3 asfalto = vista.position + frente.normalized * 22f;
                calorNaRua = vista.position.y < 6f && (carroComVidro || vista.position.y < 5f &&
                    Mathf.Abs(asfalto.x) < 19f && Mathf.Abs(asfalto.z) < 18f);
            }
            opticaDaCena.Atualizar(followCamera, jogoOptico, menu.GraphicsPreset, menu.PressaoGrafica,
                HarborWeather.FilmeDaRua(weather.Rain, weather.Wet), carroComVidro, calorNaRua, menu.SsrPisoPedido);
            harbor.FiltrarTexturasDaPista(3 - QualitySettings.globalTextureMipmapLimit, menu.PressaoGrafica);
            atmosphere.Apply(hour, weather, followCamera, menu.GraphicsPreset, harbor, menu.MobileParticleTier,
                observador, car, cars, traffic?.VehiclesForAudio, !inMenu || pauseMenu, menu.PressaoGrafica, secondCamera,
                secondPlayer != null ? secondPlayer.transform.position : (Vector3?)null, menu.ReduzirMovimento);
            harbor.SetWaterDaylight(hour ?? HarborDaylight.StartHour, weather.Rain, menu.GraphicsPreset,
                CostaClimaVisual.CenaDoMar(inMenu, pauseMenu, rede, suspendedCampaign != null));
            float exposure = city?.VenueLighting.Update(followCamera.transform.position, observador, menu.GraphicsPreset, hour) ?? 0f;
            exposure = ExposicaoDoPortal(observador, exposure);
            // Suavize a referência durante a passagem. A adaptação dos olhos e o
            // limite final continuam em HarborGraphics, inclusive no perfil leve.
            exposicaoDeReferencia = inMenu ? 0f : CostaCameraViaria.Adaptar(exposicaoDeReferencia,
                exposure, perspectiveExposure, Time.unscaledDeltaTime);
            if (!photoActive)
                menu.AdaptarExposicao(exposicaoDeReferencia, cinematics?.Active == true || EmCenaDoCais);
            float night = hour.HasValue ? HarborDaylight.CityNight(hour.Value) : 0;
            cityNight = night;
            farolLocal.Atualizar(transform,
                inMenu || vehicleMotion.Active ? null : car, night, weather.Rain,
                menu.GraphicsPreset, Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox,
                menu.PressaoGrafica < 2 && (CostaCity.RegionAt(observador) == 3 || menu.StreetLightBudget < 6),
                Time.unscaledTime, Time.unscaledDeltaTime);
            harbor.SetWaterOptica(opticaDaCena.AguaAtiva);
            atmosphere.AtualizarOpticaDoClima(hour, weather, followCamera, car, menu.GraphicsPreset,
                menu.PressaoGrafica, !inMenu && worldReady, opticaDaCena.MiragemAtiva);
            Vector3 viewerPos = followCamera.transform.position;
            Vector3? viewerPosP2 = secondCamera != null && secondCamera.isActiveAndEnabled
                ? secondCamera.transform.position : (Vector3?)null;
            AtualizarLuzAssadaCosta(hour.HasValue && worldReady,viewerPos,viewerPosP2,night,weather.Clouds);
            if (cars != null)
                foreach (var veiculo in cars)
                {
                    if (veiculo == null || !veiculo.TemPainelMontado) continue;
                    Vector3 posicao = veiculo.Root.position;
                    if ((posicao - viewerPos).sqrMagnitude < 35f * 35f ||
                        viewerPosP2.HasValue && (posicao - viewerPosP2.Value).sqrMagnitude < 35f * 35f)
                        veiculo.AtualizarPainel(weather.Rain);
                }
            int lightBudget = menu.StreetLightBudget;
            if (Time.unscaledTime >= nextStreetLightUpdate || lightBudget != lastStreetLightBudget
                || (viewerPos - lastStreetLightViewer).sqrMagnitude > 6.25f
                || viewerPosP2.HasValue != lastStreetLightViewerP2.HasValue
                || viewerPosP2.HasValue && (viewerPosP2.Value - lastStreetLightViewerP2.GetValueOrDefault()).sqrMagnitude > 6.25f)
            {
                nextStreetLightUpdate = Time.unscaledTime + 0.16f;
                lastStreetLightViewer = viewerPos;
                lastStreetLightViewerP2 = viewerPosP2;
                lastStreetLightBudget = lightBudget;
                float noiteDasRuas = LuzDaRuaDuranteApagao(night, viewerPos);
                harbor.UpdateStreetLights(noiteDasRuas, viewerPos, lightBudget, menu.SombrasDePoste, viewerPosP2);
                IluminarOrla(noiteDasRuas, viewerPos, menu.GraphicsPreset);
                harbor.IluminarHorizonte(night);
            }
            float grip = CostaClimaVisual.Aderencia(pista, 0f, 0f, 0f);
            bool regional = temporalLocal > .001f;
            bool luzMudou = Mathf.Abs(night - lastCarNight) > .005f;
            bool pisoMudou = regional != pisoRegional || Mathf.Abs(grip - lastCarGrip) > .005f ||
                regional && Time.unscaledTime >= proximaAderencia;
            if (cars != null && (luzMudou || pisoMudou))
            {
                if (luzMudou) lastCarNight = night;
                int nivelLuzCarros=luzMudou?CostaVehicle.NivelDasLuzes(night):0;
                if (pisoMudou)
                {
                    lastCarGrip = grip;
                    pisoRegional = regional;
                    proximaAderencia = Time.unscaledTime + .08f;
                }
                foreach (CostaVehicle vehicle in cars)
                {
                    if (vehicle?.Root == null) continue;
                    if (pisoMudou && regional)
                    {
                        Vector3 ponto = vehicle.Root.position;
                        vehicle.Grip = CostaClimaVisual.Aderencia(pista, temporalLocal, ponto.x, ponto.z);
                    }
                    else if (pisoMudou) vehicle.Grip = grip;
                    if(luzMudou)vehicle.SetRunningLightsLevel(nivelLuzCarros);
                }
            }
            if (hour.HasValue && venues != null)
            {
                venues.Update(hour.Value, followCamera.transform.position, followCamera, viewerPosP2, secondCamera);
                traffic.PresentCrew(followCamera.transform.position, secondCamera);
                if (!online && session?.Hosting != true)
                {
                    traffic.ClimaDoTrafego(Mathf.Max(weather.Rain, temporal));
                    if (!inMenu && overlay == FieldOverlay.None && !pausedForFocus)
                        traffic.Simulate(Time.deltaTime, hour.Value,
                            policeSystem?.Fase == FaseProcura.Contato ? policeSystem.LastKnownPosition : null,
                            Time.unscaledDeltaTime, player.transform.position,
                            secondPlayer != null ? secondPlayer.transform.position : (Vector3?)null, secondCamera, menu.AdaptiveWorldTier,
                            maisTrafego: DensidadeDaCidadeAtiva);
                    traffic.UpdateSignals(hour.Value);
                }
            }
        }

        private void UpdatePlayFeedback()
        {
            int heat = session.Online ? session.Local.wantedLevel : wantedLevel;
            encounter.SetMaximumHealth(HasSoloPerk(CostaProgression.Perk.Vitality)
                ? CostaEncounter.VidaComVitalidade : CostaEncounter.VidaPadrao);
            arsenal.ReloadSpeed = HasSoloPerk(CostaProgression.Perk.FastHands) ? 1.3f : 1f;
            if (audioDirector == null)
                audioDirector = gameObject.AddComponent<CostaAudioDirector>();
            FaseProcura faseAtual = session.Online ? session.Local.procuraFase : policeSystem?.Fase ?? FaseProcura.Nenhuma;
            if (!session.Online)
            {
                CategoriaVeiculoDespacho catDesp = car != null
                    ? CostaPoliceSystem.CategoriaDeEstilo(car.VisualStyle)
                    : CategoriaVeiculoDespacho.APe;
                bool armadoDesp = arsenal?.Armed == true;
                bool permitirSomDesp = !inMenu && !pausedForFocus && !aplicativoSuspenso && overlay == FieldOverlay.None;
                bool presoOuMortoDesp = deathScreen.BlocksGameplay || state == RunState.Caught || prisao?.Ativa == true;
                audioDirector.TickDespachoSolo(
                    heat,
                    faseAtual,
                    RegiaoParaDespacho(player.transform.position),
                    catDesp,
                    armadoDesp,
                    policeSystem?.SwatAtiva == true,
                    policeSystem?.HelicopteroAtivo == true,
                    permitirSomDesp,
                    presoOuMortoDesp);
            }
            else
            {
                bool permitirSomDesp = !inMenu && !pausedForFocus && !aplicativoSuspenso && overlay == FieldOverlay.None;
                audioDirector.AplicarDespachoRemoto(session.DespachoPolicialAtual, permitirSomDesp);
            }
            achievements.OnCash(CurrentCash);
            achievements.OnWanted(heat, session.Online ? CostaSession.MaxWanted : PerfilProcurado.MaxSolo);
            if (CampanhaAtual?.Current(CampaignProgress)?.ending > 0)
                achievements.OnCampaignEnd();
            if (car?.NitroActive == true && CanUseDrivingControls)
                achievements.OnNitro();
            if (arsenal.HitVisible && !wasHitVisible)
                effects.Play(Cue.Alert, 0.25f);
            if (arsenal.ReacaoDeBaixaAtiva && !wasKillVisible)
                effects.Play(Cue.Reward, 0.35f);
            wasHitVisible = arsenal.HitVisible;
            wasKillVisible = arsenal.ReacaoDeBaixaAtiva;

            if (car == null)
            {
                carroEmSaltoAntes = false;
                return;
            }
            bool noArAgora = car.AcrobaciaPendente;
            if (carroEmSaltoAntes && !noArAgora && car.Speed > 6f)
            {
                // Faíscas no chassi e nuvem de poeira ao pousar forte de salto.
                Vector3 baseCarro = car.Root.position + Vector3.up * .18f;
                effects.FaiscasDeContato(baseCarro, -car.Root.forward, .85f);
                effects.FumacaDePneu(baseCarro, car.Root.forward, CostaAcousticScene.Floor.Asphalt, .9f);
                if (!menu.ReduzirMovimento && menu.GanhoVibracaoMotor > 0f)
                    haptics?.Play(CostaHaptics.Cue.VehicleImpact, .28f * menu.GanhoVibracaoMotor);
            }
            carroEmSaltoAntes = noArAgora;
            bool querFumacaPneu = car.Drifting || car.RiscandoAoFrear ||
                (car.NitroActive && car.Speed > 2f && car.Speed < 24f) ||
                (car.Setup == CostaBuildExtras.SetupProfile.Arrancada && engineThrottle > .85f && car.Speed > .5f && car.Speed < 12f);
            if (querFumacaPneu && Time.time >= proximaFumacaPneu)
            {
                proximaFumacaPneu = Time.time + (Application.isMobilePlatform ? .085f : .048f);
                int inicioRoda = car.IsBike ? 0 : 2;
                var pisoAtual = CostaAcousticScene.Floor.Asphalt;
                int sonda = inicioRoda;
                if (car.ContatoSonoro(ref sonda, out _, out var pisoLido))
                    pisoAtual = pisoLido;
                float forcaFumaca = car.Drifting ? 1f : car.RiscandoAoFrear ? .85f : car.NitroActive ? .75f : .65f;
                if (car.IsBike && car.LerPegada(0, out var rodaMoto, out _))
                    effects.FumacaDePneu(rodaMoto, car.Root.forward, pisoAtual, forcaFumaca);
                else
                {
                    for (int r = 0; r < 4; r++)
                        if ((r & 1) == 0 && car.LerPegada(r, out var pontoRoda, out _))
                            effects.FumacaDePneu(pontoRoda, car.Root.forward, pisoAtual, forcaFumaca);
                }
            }
            if (car.Speed <= 5f)
                return;
            if (tireTracks == null)
            {
                var tracks = new GameObject("TireTracks");
                tracks.transform.SetParent(transform);
                tireTracks = tracks.AddComponent<CostaTireTracks>();
            }
            if (car.Drifting || car.NitroActive || car.RiscandoAoFrear || car.Slip > 2.5f || car.Speed > 18f)
                tireTracks.Emit(car);
            if (!session.Online && harbor.Damage.BreakGlassAtBumper(car.Root.position, car.Root.eulerAngles.y, car.SignedSpeed, car.BodyLength))
                RegistrarCacoVidroMundo(car.Root.position + car.Root.forward * (Mathf.Sign(car.SignedSpeed) * car.BodyLength * 0.5f));
        }

        private Light reflexoDaLanterna;
        private readonly CostaFarolLocal farolLocal = new();
        private readonly CostaSombrasContato sombrasContato = new(), sombrasContatoP2 = new();

        private CostaVehicle condutorDoQuadro, lanternaAnterior;
        private bool pediuFreio;
        private float nivelDaLanterna;

        // Só o motorista local produz este sinal, não inferir o pedal de um
        // passageiro ou de correções de velocidade da rede. Consumido no LateUpdate.
        private void RegistrarFreioDaLanterna(bool botao, float eixo)
        {
            condutorDoQuadro = car;
            pediuFreio = CostaLuzDetalhe.PedidoDeFreio(botao, eixo, car.SignedSpeed);
        }

        // A plataforma pode interromper a execução antes do próximo LateUpdate.
        private void SuspenderLanterna()
        {
            condutorDoQuadro = null;
            TrocarPilotoDaLanterna(null);
            if (reflexoDaLanterna != null) reflexoDaLanterna.enabled = false;
        }

        private void TrocarPilotoDaLanterna(CostaVehicle piloto)
        {
            if (piloto == lanternaAnterior) return;
            // O emprestado do tutorial pode já ter sido destruído.
            if (lanternaAnterior?.Root != null) lanternaAnterior.IluminarFreio(0f);
            lanternaAnterior = piloto;
            nivelDaLanterna = 0f;
        }

        private void AtualizarReflexoDaLanterna(float noite, float molhado)
        {
            bool visivel = worldReady && !inMenu && !aplicativoSuspenso && !trocandoSlot &&
                !vehicleMotion.Active && car?.Root != null && !car.Wrecked &&
                !pausedForFocus && Application.isFocused && !TransicaoDaSala;
            CostaVehicle piloto = visivel && condutorDoQuadro == car && CanUseDrivingControls ? car : null;
            condutorDoQuadro = null;
            TrocarPilotoDaLanterna(piloto);
            if (piloto != null)
            {
                nivelDaLanterna = CostaLuzDetalhe.FreioDaLanterna(nivelDaLanterna, pediuFreio,
                    CostaTvSettings.ReduzirClaroes, Time.deltaTime);
                piloto.IluminarFreio(nivelDaLanterna);
            }

            // O perfil leve conserva as lentes, sem adicionar um projetor.
            bool enabled = visivel && noite > .2f
                && menu.StreetLightBudget >= (Application.isMobilePlatform ? 4 : 1);
            if (!enabled)
            {
                if (reflexoDaLanterna != null && reflexoDaLanterna.enabled)
                    reflexoDaLanterna.enabled = false;
                return;
            }
            if (reflexoDaLanterna == null)
            {
                var source = new GameObject("Reflexo local das lanternas");
                source.transform.SetParent(transform, false);
                reflexoDaLanterna = source.AddComponent<Light>();
                reflexoDaLanterna.type = LightType.Spot;
                reflexoDaLanterna.color = new Color(1f, .135f, .085f);
                reflexoDaLanterna.shadows = LightShadows.None;
                reflexoDaLanterna.range = 3.8f;
                reflexoDaLanterna.spotAngle = 87f;
                reflexoDaLanterna.innerSpotAngle = 31f;
            }
            Vector3 origem = car.Root.TransformPoint(new Vector3(0f, car.IsBike ? .69f : .55f, -.49f * car.BodyLength));
            Quaternion rumo = Quaternion.LookRotation(-car.Root.forward - Vector3.up * .75f);
            reflexoDaLanterna.transform.SetPositionAndRotation(origem, rumo);
            reflexoDaLanterna.intensity = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .95f, noite))
                * Mathf.Lerp(1.25f, 2.05f, molhado) * (1f + .36f * nivelDaLanterna);
            reflexoDaLanterna.enabled = true;
        }

        // O empréstimo e a sala elevada usam posições temporárias. Não as grave
        // em perfis nem deixe eventos da rua avançarem nessas duas cenas.
        private bool CenaLocalIsolada => tutorialDaBalsaAtivo || deposito != null || overlay == FieldOverlay.Especiais;

        private static readonly ProfilerMarker PerfilUpdate22 = new("CL2.Gameplay.Update");
        private static readonly ProfilerMarker PerfilLateUpdate22 = new("CL2.Gameplay.LateUpdate");
        private static readonly ProfilerMarker PerfilExterior22 = new("CL2.Mundo.Exterior");
        private static readonly ProfilerMarker PerfilObservadores22 = new("CL2.Mundo.Observadores");
        private static readonly ProfilerMarker PerfilMoradores22 = new("CL2.Mundo.Moradores");

        private void Update()
        {
            using var perfil = PerfilUpdate22.Auto();
            ConcluirGravacaoDaFoto();
            TentarGuardarPostais();
            if (overlay != FieldOverlay.Map && contaDoCancelamentoLazer != null) LimparConfirmacaoDeLazer();
            AtualizarAlameda();
            AtualizarJatosDaPraca();
            ConferirBancoDasVelas();
            AtualizarBoletimDaRua();
            AtualizarAvisoDaFaixa();
            AtualizarPetecaDosOficios();
            ConferirTreinoDeFreada();
            AtualizarPortaDoEntreposto();
            if (pontoDeVolta.HasValue && !DonoDoPontoDeVolta) LimparPontoDeVolta();
            if (carroSinalizado != null) AtualizarChaveLocalizadora();
            if (carroComSinalDeParada != null) AtualizarSinalDeParada();
            if (AtualizarCopaDaMare() || AtualizarRegata()) return;
            if (lunetaAtiva && !SessaoDaLunetaValida) EndPhotoMode();
            if (travessiaGuiada.Ativa && !ContextoGuiadaNaAgua) EncerrarTravessiaGuiada();
            if (ancoraDaMarina.Baixada) ConferirAncoraDaMarina();
            if (overlay != FieldOverlay.Especiais && audioEspecial != null)
                LiberarEspecial();
            float agoraDosEfeitos = Time.unscaledTime;
            arsenal?.AtualizarEfeitosDeDisparo(agoraDosEfeitos);
            secondArsenal?.AtualizarEfeitosDeDisparo(agoraDosEfeitos);
            if ((MissaoCriada23Ativa || CorridaCriada23Ativa) && !ContextoCriativo23)
                CancelarAtividadesCriadas23();
            AtualizarCircuito31();
            AtualizarMototaxi();
            AtualizarPipas();
            AtualizarAviaoDasFitas();
            AtualizarBandejaDoMorro();
            AtualizarCarrilhao();
            AtualizarDespacho();
            AtualizarPassarela();
            AtualizarEventosSantaLuz();
            AtualizarDomingoDaMare();
            AtualizarFeiraDoBeco();
            using (PerfilObservadores22.Auto())
                harbor?.ObservarAtores(followCamera, secondCamera);
            AtualizarOrigemDosAtalhos();
            if (!Application.isMobilePlatform && CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
                !chatOpen && menu != null && !menu.CapturingKey && Keyboard.current is { } kbAtalho &&
                (kbAtalho.leftAltKey.isPressed || kbAtalho.rightAltKey.isPressed) && kbAtalho.enterKey.wasPressedThisFrame)
                menu.AlternarTelaCheiaAtalho();
            CostaAudioMix.Aplicar();
            AtualizarNoiteDoMirante();
            if (aplicativoSuspenso || trocandoSlot)
                return;
            session?.ConcluirBancoDaSalaEncerrada();
            jobs?.Ledger.FinishBank();
            jobs?.Ledger.ProcessarServicos(Time.unscaledTime);
            CostaPreferencias.Atualizar();
            menu?.ReverMemoriaDoXbox();
            if (AvancarCidade())
                return;
            if (worldLoadFailed)
            {
                CostaUi.Update(false, confirmTouchOnRelease: true, scope: 730, permitirTeclado: true);
                return;
            }
            if (FalhaDaCampanhaAtiva)
            {
                AtualizarFalhaDaCampanha();
                return;
            }
            if (desconexaoControle.Ativo)
            {
                Gamepad reconectado = CostaUi.PadValido(Gamepad.current) ? Gamepad.current : null;
                if (reconectado == null)
                {
                    foreach (Gamepad g in Gamepad.all)
                        if (CostaUi.PadValido(g)) { reconectado = g; break; }
                }
                bool neutro = false;
                bool confirmou = false;
                if (reconectado != null)
                {
                    bool botoes = reconectado.buttonSouth.isPressed || reconectado.buttonEast.isPressed ||
                        reconectado.buttonWest.isPressed || reconectado.buttonNorth.isPressed ||
                        reconectado.leftShoulder.isPressed || reconectado.rightShoulder.isPressed ||
                        reconectado.startButton.isPressed || reconectado.selectButton.isPressed;
                    bool gatilhos = reconectado.leftTrigger.ReadValue() > 0.1f || reconectado.rightTrigger.ReadValue() > 0.1f;
                    neutro = CostaControlesHud.ControleNeutro(botoes, gatilhos,
                        reconectado.leftStick.ReadValue().sqrMagnitude, reconectado.rightStick.ReadValue().sqrMagnitude);
                    confirmou = reconectado.buttonSouth.wasPressedThisFrame;
                }
                bool estavaPausado = desconexaoControle.PausaAutomatica;
                if (desconexaoControle.AtualizarReconexao(reconectado != null, neutro, confirmou, session?.Online == true))
                {
                    if (reconectado != null) SelecionarControleParaDicas(reconectado);
                    if (estavaPausado)
                    {
                        if (!inMenu && overlay == FieldOverlay.None && !pausedForFocus)
                        {
                            Time.timeScale = escalaAntesDesconexao;
                            AtualizarEscalaTempoSolo();
                        }
                        return;
                    }
                }
                else if (desconexaoControle.PausaAutomatica)
                {
                    return;
                }
            }
            if (XboxDevMode && blockingWorldLoad)
                return;
            MedirFpsDoHud();
            if (!XboxDevMode || worldReady)
                harbor.AtualizarPacoteHd(menu, inMenu && !blockingWorldLoad);
            AtualizarGeometriaVeicularHd();
            AtualizarAcabamentoVeicular();
            AtualizarShowroomUltra();
            if (TickTitleContinue())
                return;
            if (UpdatePhotoMode())
                return;
            menu.SaveGraphicsIfDue();
            harbor.SetUltraVisuals(menu.Ultra, menu.FullTextures);
            AtualizarBairrosUltra();
            if (city != null && followCamera != null)
            {
                if (worldReady && !blockingWorldLoad && harbor.PacoteHdAtivo)
                    city.AtualizarOrlaCinematica(true, followCamera.transform.position,
                        secondCamera != null && secondCamera.isActiveAndEnabled ? secondCamera.transform.position : (Vector3?)null,
                        cityNight, menu.MemoriaPressionada || menu.PressaoGrafica >= 2);
                else
                    city.LiberarOrlaCinematica();
            }
            if (blockingWorldLoad)
                return;
            onlinePanel?.AtualizarBusca(inMenu && menu.OnlinePage && !pausedForFocus && Application.isFocused);
            if (blockingWorldLoad) return;
            if (inMenu && menu.OnlinePage && !pausedForFocus)
            {
                onlinePanel.TentarConviteDoLauncher();
                if (blockingWorldLoad)
                    return;
            }
            AtualizarControlesLocais();
            if (TentarConviteLocal())
                return;
            if (wasOnline && session?.ReconectandoPorSuspensao == true)
            {
                CostaUi.Update(false, confirmTouchOnRelease: true, scope: 737, permitirTeclado: true);
                if (cancelarRetomada || !pausedForFocus && (openMenu.WasPressedThisFrame() ||
                    Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                    CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true))
                {
                    cancelarRetomada = false;
                    session.Leave();
                    // Não deixar o mesmo Esc/B fechar também o menu restaurado.
                    TickNetwork();
                    return;
                }
            }
            cancelarRetomada = false;
            UpdateSocialAndFeel();
            if (football?.Networked == false)
            {
                if (football.BotContinuation)
                    TickNetwork();
                if (Application.isFocused)
                    UpdateFootballControls();
                return;
            }
            if (cinematics?.Active == true)
            {
                // Online fica falso já no fechamento do socket, antes do Tick
                // que cria a tentativa. Não abandonar a cena nem a votação aqui.
                if (session?.Online == true || wasOnline || session?.EmRetomada == true) TickNetwork();
                if (TransicaoDaSala)
                {
                    touch?.ResetInput();
                    return;
                }
                if (cinematics?.Active != true) return;
                if (cinematics.VotarParaPular == VotarAberturaColetiva) AtualizarAberturaColetiva();
                else if (cinematics.VotarParaPular != null) AtualizarVotacaoDaCena();
                CostaUi.Update(false, confirmTouchOnRelease: true, scope: 714);
                if (!pausedForFocus)
                {
                    bool cartao = cinematics.CartaoInicialVisivel;
                    cinematics.Tick(openMenu.WasPressedThisFrame());
                    if (cartao && cinematics.Active && !cinematics.CartaoInicialVisivel)
                        ApplyWorldHour();
                }
                return;
            }

            if (worldReady)
            {
                deathScreen.Tick(pausedForFocus || inMenu);
                TickNetwork();
                CompletePendingWorkshopEntry();
                if (TransicaoDaSala)
                {
                    touch?.ResetInput();
                    return;
                }
            }
            if (worldReady && !CenaLocalIsolada)
            {
                AtualizarPlanoSolo();
                if (ConfirmarConversaDaIlha() || IniciarCenaDoGolpe() || IniciarAberturaColetiva()) return;
                if (!deathScreen.BlocksGameplay)
                    arsenal.CompletarRecargaSolo(effects, !inMenu && !pausedForFocus);
                AtualizarSede();
                AnimarComercio();
                AtualizarProvaLocal();
                AtualizarCorridaCriada23();
                AtualizarMissaoCriada23();
                AtualizarVisuaisDosAchados24();
                AtualizarTemporadaSolo();
                MostrarCheckpointDaProva();
                AtualizarPalcos();
                bool segundaVista = secondCamera != null && secondCamera.isActiveAndEnabled;
                aderecosVivos.Atualizar(player.transform.position, followCamera.transform.position,
                    TemporalDaBalsa ? .86f : session.TemporalDaOrla,
                    segundaVista && secondPlayer != null ? secondPlayer.transform.position : (Vector3?)null,
                    segundaVista ? secondCamera.transform.position : (Vector3?)null);
                MostrarLancha();
                bool mostrarCaixa = MissaoDaIlha == CostaNaufragio.Etapa.Busca;
                if (caixaDoNaufragio.activeSelf != mostrarCaixa)
                    caixaDoNaufragio.SetActive(mostrarCaixa);
                AtualizarPlacarDaOrla();
                ApresentarAtividadesDaSala();
                ApresentarDuplaNoMundo();
                AtualizarCenarioMareAltaCoop();
                if (returnToFootballRoom)
                {
                    if (session.Online)
                    {
                        returnToFootballRoom = false;
                        ResumeRun(restored: true);
                    }
                    else if (!session.Migrating && !session.Connecting && !session.Hosting)
                        returnToFootballRoom = false;
                }
                if (SyncFootballArena())
                {
                    if (football != null)
                        UpdateFootballControls();
                    return;
                }
                UpdatePropertyBilling();
                AtualizarPreviaDoSlot();
                if (!session.Online && !inMenu && overlay == FieldOverlay.None)
                {
                    soloDaySeconds += Time.deltaTime;
                    AtualizarImperioSolo();
                    crewSystem?.Tick(Time.deltaTime, player.transform.position, yaw, car,
                        jobs?.Account?.crew, session.Online, effects);
                    if (car == null && !pausedForFocus && !deathScreen.BlocksGameplay)
                    {
                        if (duoSystem.WheelOpen)
                            duoSystem.HandleWheelInput(move.ReadValue<Vector2>());
                        if (switchKey.WasReleasedThisFrame() && duoSystem.WheelOpen)
                            duoSystem.CloseWheel(grounded && prisao?.Ativa != true, jobs.Account.duo, player.transform.position, yaw,
                                encounter.Health, arsenal.Slot, effects, AplicarPerfilProtagonistaAtual);
                    }
                }
            }
            if (worldReady)
            {
                if (!inMenu && overlay == FieldOverlay.None && !pausedForFocus && !deathScreen.BlocksGameplay)
                {
                    if (car != null)
                    {
                        if (radioNextKey.WasPressedThisFrame())
                        {
                            radio?.CycleStation(1);
                            ShowWorldNotice(radio?.CurrentTicker ?? "");
                        }
                        else if (radioPrevKey.WasPressedThisFrame())
                        {
                            radio?.CycleStation(-1);
                            ShowWorldNotice(radio?.CurrentTicker ?? "");
                        }
                    }
                    AtualizarRodaRadialECartao();
                    AtualizarGameplayGta6(Time.deltaTime);
                    AtualizarPolimentoAaaa(Time.deltaTime);
                    bool emSolo = IsSinglePlayer && !CenaLocalIsolada;
                    bool noticiaSolo = emSolo && secondPlayer == null;
                    Vector3 pontoDesvio = default;
                    bool desvio = emSolo && traffic.DesvioNaOrla(out pontoDesvio);
                    bool presenciou = desvio && noticiaSolo && ViDesvioDaOrla(pontoDesvio);
                    // Notícia da volta à orla: só o final confirmado no perfil solo, nunca uma decisão de replay.
                    string desfechoNaOrla = noticiaSolo && car != null && replayRecord == null &&
                        CostaCampaign.TryPoint("praia", out var praiaDoEpilogo) &&
                        CostaJobs.Near(car.Root.position, praiaDoEpilogo, 85f)
                        ? CostaCampaignConsequences.FinalConfirmado(jobs?.Account?.campaign) : null;
                    string setorRadio = car != null
                        ? CostaDespachoPolicial.NomeRegiao(RegiaoParaDespacho(car.Root.position), Portuguese)
                        : null;
                    radio?.Tick(car != null, session.Online ? session.Local.wantedLevel : wantedLevel,
                        worldWeather.Rain > 0.6f, 0,
                        noticiaSolo && desvio, presenciou, desfechoNaOrla, setorRadio);
                    if (!session.Online && !CenaLocalIsolada)
                    {
                        if (witnessPhone.Tick(Time.deltaTime, player.transform.position,
                            Held(threatenKey, TouchControl.Threaten), out string witnessNotice))
                        {
                            StartPursuit(0.3f, combat: true);
                            ShowWorldNotice(witnessNotice);
                        }
                        else if (!string.IsNullOrEmpty(witnessNotice))
                            ShowWorldNotice(witnessNotice);

                        spikeStrips?.SetActive(wantedLevel >= 3);
                        if (car != null && spikeStrips != null &&
                            spikeStrips.CheckVehicle(car, effects, out string spikeNotice))
                            ShowWorldNotice(spikeNotice);

                        if (car == null && policeSystem != null &&
                            policeSystem.PodeRenderSe(player.transform.position, wantedLevel, true) &&
                            Held(holsterKey, TouchControl.Holster))
                        {
                            int bail = wantedLevel * 200;
                            if (jobs.Ledger.ApplyPhoneService(jobs.Account, bail))
                            {
                                policeSystem.ReduzirEstrelasPorFuga(ref wantedLevel, wantedLevel);
                                pursuit = false;
                                effects.Play(Cue.Cuffs, 0.4f);
                                ShowWorldNotice(L($"Surrendered · Paid ${bail} bail (kept weapons)",
                                    $"Rendeu-se · Fiança de ${bail} (armas mantidas)"));
                            }
                        }

                        armoredTruck?.Tick(Time.deltaTime);
                        AtualizarSaqueDoBlindado();
                        if (cityMap != null)
                            cityMap.ArmoredTruckPoint = armoredTruck is { Active: true } ? armoredTruck.Position : null;

                        AtualizarContratosEmergentes(Time.deltaTime);

                        if (wildlife != null)
                        {
                            int bite = wildlife.Tick(Time.deltaTime, Time.time, player.transform.position,
                                car == null && !EstouNaLancha && !Mergulhando, out string gatorWarn,
                                aproximacaoSilenciosa: PassoSilenciosoParaAves(player.transform.position));
                            if (bite > 0 && !EsquivaProtegida)
                            {
                                encounter.TakeDamage(bite,FonteDanoSolo.Animal);
                                ShowWorldNotice(gatorWarn);
                                if (encounter.Health <= 0)
                                    TriggerSoloDeath(fromContract: false);
                            }
                        }
                    }
                }
                ApplyWorldHour();
                AtualizarCenarioFrete();
                UpdateInteriors();
            }
            touch.ZonaAPe = menu.ZonaToqueAPe;
            touch.Update(!entradaP1Suspensa && !inMenu && overlay == FieldOverlay.None && !pausedForFocus && !deathScreen.BlocksGameplay,
                car != null || EstouNaLancha, worldReady && !session.Online && (state == RunState.Caught || state == RunState.Delivered),
                TouchNitro, TouchVehicleHop, navegando: EstouNaLancha, reinicioMissao: MostrarReinicioFrete,
                passageiro: PassageiroNoHudTouch, disparoNoVeiculo: DisparoNoHudTouch,
                armaGuardada: CostaHudContexto.Adaptativo(menu.HudMode) && arsenal?.Armed == false,
                recargaNecessaria: car != null
                    ? arsenal != null && arsenal.Slot is 0 or 2 && arsenal.Owned(arsenal.Slot) &&
                        !arsenal.Reloading && arsenal.Loaded < arsenal.Capacity
                    : !CostaHudContexto.Adaptativo(menu.HudMode) || arsenal?.HasFirearm == true ||
                        (!session.Online && stealthHeist?.ContextoDeEntrada == true),
                chatOnline: session.Online);
            bool onlineText = inMenu && menu.OnlinePage && onlinePanel.TextEntryOpen;
            bool menuBack = (inMenu || overlay != FieldOverlay.None) &&
                (CostaUi.MenuPad?.buttonEast.wasPressedThisFrame == true || Pressed(openMenu, TouchControl.Menu));
            if (onlineText && menuBack && !pausedForFocus)
                onlinePanel.CancelControllerText();
            // Voltar de uma subpágina antes de registrar os alvos do quadro.
            // B/Esc ganha de A/Enter se forem pressionados juntos.
            if (menuBack && !inMenu && overlay == FieldOverlay.Campaign && !pausedForFocus &&
                Application.isFocused && VoltarPaginaDoDiario())
                menuBack = false;
            if (inMenu || overlay != FieldOverlay.None)
            {
                if (inMenu && !onlineText && !menuBack && !pausedForFocus && Application.isFocused)
                    menu.AtalhosDasGuias();
                // A seleção do mapa ocupa o índice 64: a pausa precisa de outro intervalo.
                int scope = inMenu ? 100 + menu.NavigationPage + (pauseMenu ? 128 : 0) :
                    overlay == FieldOverlay.Campaign ? EscopoDoDiario : (int)overlay;
                if (onlineText)
                    scope += 256;
                // A mochila usa início e fim do mesmo dedo. Não emprestar
                // o analógico direito (inspeção de itens) ao percurso da TV.
                bool mochilaAberta = overlay is FieldOverlay.Bag or FieldOverlay.Vendor;
                // Teclado e percurso da TV alcançam também os serviços da cidade.
                // Ritmo e jogos de precisão continuam registrando o início do toque.
                bool imediato = overlay is FieldOverlay.Banda or FieldOverlay.JogosBairro;
                bool painelNavegavel = imediato || overlay is FieldOverlay.Heists or FieldOverlay.Comercio or
                    FieldOverlay.Frete or FieldOverlay.Campaign or FieldOverlay.Bank or FieldOverlay.Workshop or
                    FieldOverlay.Dealership or FieldOverlay.Garage or FieldOverlay.Sede or FieldOverlay.Decoracao or
                    FieldOverlay.Investigacao or FieldOverlay.Provas or FieldOverlay.Temporada or FieldOverlay.BancoDasMares or FieldOverlay.Encontros or FieldOverlay.Profissoes or
                    FieldOverlay.Criadores23 or FieldOverlay.Missoes23 or FieldOverlay.Corridas23 or FieldOverlay.Achados24 or FieldOverlay.Especiais or
                    FieldOverlay.Shop or FieldOverlay.Fashion or FieldOverlay.Elevator;
                // No mapa, Tab e setas percorrem os botões sem mudar o gesto de GPS.
                CostaUi.Update(menu.CapturingKey || onlineText && onlinePanel.NativeKeyboardOpen,
                    confirmTouchOnRelease: inMenu || mochilaAberta || painelNavegavel && !imediato, scope: scope,
                    permitirTeclado: (inMenu || mochilaAberta || painelNavegavel || overlay == FieldOverlay.Map) &&
                        !onlineText && !menu.CapturingKey,
                    lembrarFoco: menu.LembrarFoco,
                    permitirPercurso: inMenu ? menu.PercursoXbox : painelNavegavel);
                if (inMenu && menuBack) CostaUi.BloquearConfirmacao();
            }
            if (menuBack && !onlineText && CostaUi.VoltarDoSlider())
                return;
            if (pausedForFocus)
                return;
            if (inMenu)
            {
                if (cicloDaCena.PodeAnteciparNoTitulo(CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox,
                    HasTitleCheckpoint || menu.LiveTitle, Time.unscaledTime - titleShownAt))
                    WithWorld(null);
                if (menu.CapturingKey)
                {
                    menu.ReadBinding();
                    if (!pauseMenu)
                        UpdateMenuPreview();
                    return;
                }
                if (onlineText)
                    return;
                if (CostaPainelDaOrla.AtalhoPrincipal(menuBack, CostaUi.ConfirmacaoDeTeclado, menu.DeployPage,
                    restart.WasPressedThisFrame() ||
                    !Application.isMobilePlatform && Keyboard.current?.enterKey.wasPressedThisFrame == true))
                {
                    if (!pauseMenu && PodeTrocarSlot)
                    {
                        if (!jobs.Ledger.Disponivel)
                            menu.AvisarNoInicio(L("Select another slot to play.", "Escolha outro slot para jogar."));
                        else if (CostaSlots.Continuacao(jobs.Account).Modo != CostaSlots.Retomada.Nenhuma)
                            ContinueFromTitle();
                        else
                            AbrirCampanhaDoMenu();
                    }
                    else if (!pauseMenu && CanContinueTitle)
                        ContinueFromTitle();
                    else if (CanResume())
                        ResumeRun();
                    else
                        deploy();
                }
                else if (menuBack || jobsBoard.WasPressedThisFrame() && !CostaUi.TabDeMenu)
                {
                    if (menu.VoltarEditorTouch(touch) || menu.VoltarDoMapaInicial() || menu.VoltarDasPartidasSalvas() ||
                        menu.VoltarDoConflitoDeAtalho() || menu.VoltarDoHudFixo() || menu.VoltarDosGraficos() ||
                        menu.OnlinePage && onlinePanel.VoltarVitrine())
                        return;
                    if (!menu.DeployPage)
                        menu.ShowDeploy();
                    else if (CanResume())
                        ResumeRun();
                }
                else if (!pauseMenu)
                    UpdateMenuPreview();
                return;
            }

            AtualizarSinucaSolo22();
            if (overlay != FieldOverlay.None)
            {
                if (overlay == FieldOverlay.Especiais)
                {
                    if (menuBack) VoltarPainel();
                    else AtualizarEspecial();
                    return;
                }
                if (overlay == FieldOverlay.Provas) AtualizarCameraDaProva();
                else if (overlay == FieldOverlay.Workshop) UpdateWorkshopCamera();
                else if (overlay is FieldOverlay.Dealership or FieldOverlay.Garage) UpdateShowroomCamera();
                else if (overlay == FieldOverlay.Encontros) AtualizarCameraDoEncontro();
                else if (overlay == FieldOverlay.Fashion) UpdateFashionPreview();
                // O direcional navega pelo painel. O controle fecha com B.
                if (menuBack || overlay == FieldOverlay.Map && PainelAtalhoSemControle(mapKey, TouchControl.Map) ||
                    overlay == FieldOverlay.Bag && PainelAtalhoSemControle(bagKey, TouchControl.Bag))
                    VoltarPainel();
                return;
            }

            if (AtualizarBoliche22()) return;
            if (AtualizarMinigameDoMundo()) return;
            if (deathScreen.BlocksGameplay)
            {
                if (ceu22.Ativo) CancelarCeu22();
                if (chamado.Ativo) CancelarChamado();
                if (!session.Online)
                {
                    if (Carga21Ativa) CancelarCarga21();
                    if (Servico21Ativo) CancelarServico21();
                }
                AtualizarAcessoriosCarga21(null);
                if (RebocadoGuinchoRealSolo != null) SoltarGuinchoRealSolo();
                ApresentarServico21(null);
                deathScreen.UpdateCameraAndBody(followCamera, player.transform, playerBody, yaw, pitch, car != null, menu.ReduzirMovimento);
                if (deathScreen.PulsarBatimento()) effects.Play(Cue.Batimento, .38f);
                if (!session.Online)
                    CoastIdleVehicles();
                return;
            }
            if (AtualizarTutorialDaBalsa()) return;
            if (ApresentarHistoria()) return;
            if (AtualizarRetirada())
            {
                PositionCamera(false);
                return;
            }
            if (!chatOpen && TecladoDeJogoP1?.f6Key.wasPressedThisFrame == true && !bindings.EmUso("<Keyboard>/f6"))
            {
                AbrirPlanejadorDeGolpe();
                if (overlay == FieldOverlay.Heists) return;
            }
            UpdatePlayFeedback();
            if (AtualizarUltimoDeposito()) return;
            UpdateSplitScreen();
            AtualizarDuplaLocal();
            AtualizarMareAltaLocal();
            AtualizarRachaLocal();
            AtualizarCarga21();
            AtualizarGuinchoReal();
            AtualizarServico21();
            RecuperarFrotaDeServicoSolo21();
            if (AtualizarUltimoFrete())
                return;
            if (HandleChatInput())
                return;
            if (session.UsesChaosRounds)
            {
                UpdateChaosControls();
                return;
            }
            if (!session.Online)
            {
                using (PerfilMoradores22.Auto())
                {
                    livingWorld?.Update(player.transform.position, InteriorHour, pursuit, menu.AdaptiveWorldTier,
                        secondPlayer != null ? secondPlayer.transform.position : (Vector3?)null, secondCamera,
                        climaDosMoradores, soloDaySeconds, maisMoradores: DensidadeDaCidadeAtiva);
                    CostaDailyRoutines.Tick(CostaNpcReactions.Active, InteriorHour);
                }
                minigames?.AtualizarRecompensas();
                diretorEventos.Atualizar(Time.deltaTime, inMenu || Time.timeScale <= 0f, Mathf.RoundToInt(Time.realtimeSinceStartup * 100f));
            }
            eventoCidadeAtual = session.Online ? session.EventoCidadeRecebido : diretorEventos.CapturarQuadro();
            if (eventosMundo != null && player != null)
            {
                eventosMundo.Atualizar(eventoCidadeAtual, player.transform.position, car,
                    session.Online ? session.Local.wantedLevel : wantedLevel, Time.deltaTime,
                    out bool disparouBlitz, out bool concluiuObjetivo, session.Online ? session.SinalEventoRecebido : -1,
                    !session.Online && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando &&
                    !deathScreen.BlocksGameplay && (car != null || (grounded && soloSeat < 0 && soloLift < 0)));
                if (!session.Online)
                {
                    if (disparouBlitz)
                    {
                        if (wantedLevel == 0)
                            wantedLevel = 1;
                        policeSystem?.RegistrarOcorrencia(player.transform.position, wantedLevel,
                            PerfilProcurado.Para(wantedLevel).Resposta, car);
                    }
                    if (concluiuObjetivo && eventoCidadeAtual != null)
                    {
                        int bonus = CostaEventosCidadeRegras.BonusPorEvento((TipoEventoCidade)eventoCidadeAtual.tipo);
                        if (bonus > 0)
                        {
                            bool gravou = TryRewardWorldActivity(bonus, L($"City event bonus: +{bonus}", $"Bônus de evento na cidade: +{bonus}"));
                            eventosMundo.ResultadoDoPremioSolo(gravou);
                            if (gravou) effects?.Play(Cue.Lock, 0.5f);
                        }
                    }
                }
                else if (concluiuObjetivo && eventoCidadeAtual != null)
                {
                    session.PedirRecompensaEvento(eventoCidadeAtual.sequence);
                }
            }
            UpdateTerritories();
            // O dano pode iniciar a morte neste quadro, depois da guarda inicial.
            // Menu e F5 cancelariam a cena antes de exibir a escolha da missão.
            if (deathScreen.BlocksGameplay)
                return;
            if (vehicleMotion.Active)
            {
                if (!session.Online && vehicleMotion.Entering && vehicleMotion.Progress < .40f &&
                    (vehicleKey.WasPressedThisFrame() || Pressed(interact, TouchControl.Use)))
                {
                    Vector3 inicio = vehicleMotion.Start;
                    if (TemEspacoDeRetomada(inicio))
                    {
                        vehicleMotion.Clear();
                        car = null;
                        player.enabled = false;
                        player.transform.position = inicio;
                        ResetFootMotion();
                        ApplyVehiclePresentation();
                    }
                }
                if (vehicleMotion.Sample(playerBody, effects, exibirCorpo: false))
                {
                    PositionCamera(false);
                    if (!session.Online)
                        CoastIdleVehicles();
                    return;
                }
                ApplyVehiclePresentation();
            }

            if (session.Online && !EstouNaLancha && jobsBoard.WasPressedThisFrame())
            {
                OpenFootballLobby();
                return;
            }

            if (Pressed(openMenu, TouchControl.Menu) || (!session.Online && jobsBoard.WasPressedThisFrame()) ||
                entradaP1Suspensa && !entradaP2Suspensa && secondPad?.startButton.wasPressedThisFrame == true)
            {
                if (jobsBoard.WasPressedThisFrame() && !session.Online)
                    menu.ShowJobs();
                else
                    menu.ShowDeploy();
                ShowMenu(pause: true);
                return;
            }

            if (!session.Online && Pressed(restart, TouchControl.Retry))
            {
                if (RestaurarUltimoFrete() || ReiniciarReplayEmCurso())
                    return;
                bool restaurou = !harborJob && (modoLivreEscolhido
                    ? jobs.Account.retomadaLivre?.modoLivreEscolhido == true && RestoreCheckpoint(livre: true)
                    : RestoreCheckpoint());
                if (!restaurou)
                {
                    ResetRun();
                    transitions.Begin(L("Back in Santa Luz", "De volta a Santa Luz"), 1.45f, .91f);
                }
                return;
            }

            if (state == RunState.Delivered || state == RunState.Caught)
                return;

            if(car?.FuelBurning==true)
            {
                bool usarSaida=Pressed(interact,TouchControl.Use)&&(touch.Pressed(TouchControl.Use)||
                    interact.activeControl?.device is Gamepad||interact.activeControl==null&&CostaUi.DicasDeControle);
                if(CostaDanoVeicular.PriorizarSaidaDeIncendio(true,!entradaP1Suspensa,vehicleMotion.Active,
                    vehicleKey.WasPressedThisFrame(),usarSaida))
                {
                    // A mesma tecla não abre painel, inicia serviço ou
                    // consome compra. O caminho de saída já valida geometria
                    // local/autoridade; sem espaço, aguarda a próxima tentativa.
                    lastInputTime=Time.unscaledTime;
                    TryUseVehicle();
                    return;
                }
            }

            bool alterouSinalMareAlta = AtualizarSeletorMareAlta(0);
            if (!alterouSinalMareAlta && Pressed(mapKey, TouchControl.Map))
            {
                OpenOverlay(FieldOverlay.Map);
                return;
            }

            if (Pressed(bagKey, TouchControl.Bag))
            {
                OpenOverlay(FieldOverlay.Bag);
                return;
            }
            bool travaDeAcaoAPe = CostaRoll.BlocksFootActions(rollClock, Sliding);
            if (car == null && !travaDeAcaoAPe && ApertouAtalhoFixoP1(Key.G))
            {
                SummonOwnedVehicle(FindFirstOwnedVehicle());
            }
            if (!travaDeAcaoAPe && InteragirFugaDaSala()) return;
            if (session.Online && session.Local.held > 0)
                return;
            bool interagirLancha = !travaDeAcaoAPe && (Pressed(interact, TouchControl.Use) || vehicleKey.WasPressedThisFrame());
            if (Mergulhando)
            {
                if (interagirLancha)
                    UsarNaufragio();
                if (Mergulhando)
                    AtualizarNado();
                return;
            }
            if (!travaDeAcaoAPe && Pressed(interact, TouchControl.Use) && UsarMareAlta(0))
            {
                lastInputTime = Time.unscaledTime;
                return;
            }
            // A intenção explícita do passeio no ponto comum vence apenas
            // a interação concorrente. Em pé, mergulho e lancha mantêm a ordem antiga.
            if (interagirLancha && crouching && !EstouNaLancha &&
                EntradaDoJet(player.transform.position) is (CostaJetPasseio.Entrada.Passeio or CostaJetPasseio.Entrada.Retomar) &&
                UsarJet())
                return;
            if (interagirLancha && UsarNaufragio())
                return;
            if (EstouNaLancha)
            {
                if (interagirLancha)
                    UsarLancha();
                if (EstouNaLancha)
                    AtualizarNavegacao(alterouSinalMareAlta);
                return;
            }
            if (interagirLancha && UsarTravessiaGuiada())
                return;
            if (interagirLancha && UsarJet())
                return;
            if (interagirLancha && UsarLancha())
                return;

            bool recapturing = !duoSystem.WheelOpen && hackDaCampanha == null && prisao?.HackAtivo != true &&
                Cursor.lockState != CursorLockMode.Locked && Mouse.current?.leftButton.wasPressedThisFrame == true;
            if (recapturing)
                SetCursor(true);

            if (duoSystem.IsSwitching)
            {
                PositionCamera(false);
                return;
            }
            if (session.Online && session.Local?.ejetado == true)
            {
                playerBody.Animate(HarborCharacter.Motion.Jump, progress: session.Local.jumpPose);
                playerModel.rotation = Quaternion.Euler(180f * session.Local.jumpPose, yaw, 28f * session.Local.jumpPose);
                PositionCamera(false);
                return;
            }
            if (!session.Online && prisao?.HackAtivo == true)
            {
                if (prisao.AtualizarFechadura(out string avisoDaCela))
                {
                    SetCursor(true);
                    ShowWorldNotice(avisoDaCela);
                }
                return;
            }
            if (AtualizarHackDaCampanha()) return;
            AtualizarVeiculoDaCamera();
            // Movimento de câmera também é atividade: sem isto o AFK giraria a câmera em jogo ativo.
            float yawAntesDaMira = yaw;
            float pitchAntesDaMira = pitch;
            ReadGameplayLook(recapturing);
            if (Mathf.Abs(Mathf.DeltaAngle(yawAntesDaMira, yaw)) > .001f ||
                Mathf.Abs(pitch - pitchAntesDaMira) > .001f)
                lastInputTime = Time.unscaledTime;

            ProcessarAtalhosDeCamera(alterouSinalMareAlta);
            AtualizarPorto();
            city.Animate(followCamera.transform.position, menu.AlcanceDosDetalhes,
                segundo: secondCamera != null && secondCamera.isActiveAndEnabled ? secondCamera.transform.position : (Vector3?)null);
            city.UpdateHouseDoors(jobs, session.Online);
            if (AtualizarCeu22()) return;
            bool interaction = !travaDeAcaoAPe && Pressed(interact, TouchControl.Use);
            if (!session.Online && AtualizarFugaDaPrisao(interaction)) interaction = false;
            if (deathScreen.BlocksGameplay)
                return;
            if (interaction && TentarHackDaCampanha()) return;
            if (AtualizarAberturaDaOrla(interaction)) interaction = false;
            if (AtualizarChamado(interaction, player.transform.position)) interaction = false;
            if (interaction || Pressed(shoulderSwap, TouchControl.Shoulder) || Pressed(jump, TouchControl.Jump))
                lastInputTime = Time.unscaledTime;

            if (car == null && (CurrentSeat >= 0 || CurrentLift >= 0))
            {
                if (interaction && CurrentSeat >= 0)
                    UseInterior(CurrentSeat);
                PositionCamera(false);
                return;
            }
            // Objetivos específicos têm precedência sobre oficina/loja no mesmo marco.
            if (interaction && UsarObjetivoDoPlano()) return;
            if (interaction && UsarServico21()) return;
            if (interaction && UsarServicoDoVeiculo()) return;
            if (interaction && !CampanhaPrincipalPausada && car == null && campaignRunner?.ContatoAtivoPerto(player.transform.position) == true &&
                StepCampaign(true))
                return;
            if (interaction && !CampanhaPrincipalPausada && !UsandoPlanoSolo && CanOpenCampaign() &&
                (campaignRunner?.NoEmExecucao?.StartsWith("cl2_", System.StringComparison.Ordinal) == true ||
                 !session.Online && CostaMareDeVirada.Pertence(campaignRunner?.NoEmExecucao)))
            {
                OpenOverlay(FieldOverlay.Campaign);
                return;
            }
            if (interaction && OferecerFrete && !FreteEmReplay && CostaComercio.Perto(player.transform.position) == 0 &&
                UsarComercio()) return;
            if (!travaDeAcaoAPe && (interaction || vehicleKey.WasPressedThisFrame()) && UsarUltimoFrete())
                return;
            if (interaction && UsarDupla(0))
                interaction = false;
            if (interaction && UsarEntregaOrla())
                interaction = false;
            if (interaction && TentarComprarImovelDaSala())
                return;
            if (interaction && UsarSede())
                return;
            if (interaction && UsarBoteco())
                return;
            if (interaction && UsarComercio())
                return;
            if (interaction && UsarInvestigacao())
                return;
            int contratoLocal = interaction ? ContratoProximo() : -1;
            if (contratoLocal >= 0)
            {
                alvoDoPlano = contratoLocal;
                AbrirPlanejadorDeGolpe();
                return;
            }
            if (interaction && UsarPalco())
                return;
            if (interaction && UsarBancoDasMares())
                return;
            if (interaction && arsenal.KnifeEquipped)
            {
                if (session.Online)
                {
                    if (session.PedirExecucaoCidadao(player.transform.position)) interaction = false;
                }
                else
                foreach (CostaNpcReactions npc in CostaNpcReactions.Active)
                {
                    if (npc != null && npc.CanExecute && (npc.transform.position - player.transform.position).sqrMagnitude < 4f)
                    {
                        interaction = !npc.TryExecute((npc.transform.position - player.transform.position).normalized * 4f);
                        break;
                    }
                }
            }
            if (interaction && !UsingContractObjective()
                && session.CrewInteraction(player.transform.position, car != null) < 0
                && TryLoot())
                interaction = false;

            if (interaction && car == null && CostaSession.AtBank(player.transform.position))
            {
                bankingMessage = "";
                OpenOverlay(FieldOverlay.Bank);
                return;
            }
            if (interaction && PodeRepararFluxo())
            {
                session.PedirReparoFluxo();
                return;
            }
            if (interaction && CanDeliverChopShop())
            {
                TryDeliverChopShop();
                return;
            }
            if (!session.Online && interaction && car == null && CostaMotels.FindNearby(player.transform.position) is int motelIdx && motelIdx >= 0)
            {
                DescansarNoMotel(motelIdx);
                return;
            }
            CostaVehicle trunkCar = !session.Online && interaction && car == null ? NearbyVehicle() : null;
            if (trunkCar != null && CostaTrunkSystem.IsAtTrunk(player.transform.position, trunkCar))
            {
                int mascara = jobs.Account.trunkMask;
                int nextWeapon = CostaTrunkSystem.SwapNextHeavy(jobs.Account.weapons, ref mascara, arsenal.Slot);
                if (nextWeapon >= 0)
                {
                    if (!jobs.Ledger.AplicarPortaMalas(jobs.Account, mascara))
                    {
                        ShowWorldNotice(L("Could not save the trunk. Try again.", "Não foi possível salvar o porta-malas. Tente de novo."));
                        return;
                    }
                    arsenal.Select(nextWeapon);
                    effects.Play(Cue.Equip, 0.35f);
                    ShowWorldNotice(L($"Equipped {HarborArsenal.WeaponNames[nextWeapon]} from trunk",
                        $"Equipou {HarborArsenal.WeaponNames[nextWeapon]} do porta-malas"));
                }
                return;
            }
            if (AbrirSaltoDoCeu22(interaction)) return;
            if (interaction && IniciarFutebolDaPraia22()) return;
            if (interaction && EntrarNaCopaDaMare()) return;
            if (interaction && TentarBoliche22()) return;
            if (interaction && TentarRegata()) return;
            if (interaction && UsarCarrilhao()) return;
            if (interaction && UsarDespacho()) return;
            if (interaction && UsarLuneta()) return;
            if (interaction && UsarGuardaChuva()) return;
            if (interaction && UsarPassarela()) return;
            if (interaction && UsarAlameda()) return;
            if (interaction && UsarMonumento()) return;
            if (interaction && UsarRodaDoMirante()) return;
            if (interaction && UsarJatosDaPraca()) return;
            if (interaction && UsarBancoDasVelas()) return;
            if (interaction && UsarBoletimDaRua()) return;
            if (interaction && UsarAvisoDeFaixa()) return;
            if (interaction && UsarPeteca()) return;
            if (interaction && UsarTreinoDeFreada()) return;
            if (interaction && UsarPortaDoEntreposto()) return;
            if (interaction && UsarEventoSantaLuz()) return;
            if (interaction && UsarFeiraDoBeco()) return;
            if (interaction && UsarBandeja()) return;
            if (interaction && UsarCircuito31()) return;
            if (interaction && UsarMototaxi()) return;
            if (interaction && UsarPipas()) return;
            if (interaction && UsarObservacaoDasAves()) return;
            if (interaction && UsarAviaoDasFitas()) return;
            if (interaction && TentarColetarAchado24()) return;
            if (interaction && UsarEncontroAutomotivo()) return;
            if (interaction && UsarShowroomUltra()) return;
            if (interaction && UsarVistoria()) return;
            if (interaction && CanOpenWorkshop())
            {
                OpenWorkshop();
                return;
            }
            if (interaction && CanOpenDealership())
            {
                OpenDealership();
                return;
            }
            if (interaction && CanOpenGarage())
            {
                OpenGarage();
                return;
            }
            if (interaction && FashionAvailable(player.transform.position, out int clothesShop))
            {
                OpenFashion(clothesShop);
                return;
            }
            if (interaction && EncerrarTreinoDeTelhadosNaLargada()) return;
            if (interaction && NearbyParkourStart() is int parkourCity && parkourCity >= 0)
            {
                EnterParkourRoute(parkourCity);
                return;
            }
            if (interaction && UsarAtividadeDaSala())
                interaction = false;
            if (interaction && car == null && ServicoPorto(true).Length > 0)
                return;
            TrySaveStage();
            TentarAutosave();
            if (interaction && (CanOpenCampaign() || PodeAbrirInicioDoPorto()))
            {
                OpenOverlay(FieldOverlay.Campaign);
                return;
            }
            bool interiorAction = car == null && interaction && rollClock <= 0 && !UsingContractObjective()
                && TryInteriorInteraction();
            if (interiorAction)
            {
                interaction = false;
                if (overlay == FieldOverlay.Elevator || soloLift >= 0)
                    return;
            }
            bool pendingVehicleSync = false;
            bool evacuouVeiculoSolo = false;
            incendioVizinho=null;
            if (!session.Online)
            {
                robberies.AplicarSaquePersistido(jobs);
                robberies.Refresh(lojasCasual: LojasNoModoLivre, hora: InteriorHour);
                pendingVehicleSync = CoastIdleVehicles(defer: car != null && !interaction, checkPedestrians: true);
                // A garagem solo não contém os veículos tomados do trânsito.
                // A frota da sessão já os inclui: nunca avance o relógio duas vezes.
                var trafegoDoSolo = cars == soloFleet && !session.Hosting ? traffic?.VehiclesForAudio : null;
                int carrosEmRisco = cars.Length + (trafegoDoSolo?.Length ?? 0);
                bool expostoNoInicioDoTick = CostaDanoVeicular.ExpostoNoInicioDoTick(car != null, car?.IsBike == true);
                bool avisarVizinho=expostoNoInicioDoTick&&secondPlayer==null;
                float menorDistanciaIncendio=float.PositiveInfinity;
                int danoColateral=0;Vector3 origemColateral=default;
                Vector3 posicaoAntesDaAvaria=avisarVizinho?player.transform.position:default;
                for (int i = 0; i < carrosEmRisco; i++)
                {
                    var veiculo = i < cars.Length ? cars[i] : trafegoDoSolo[i - cars.Length];
                    if (veiculo == null || !veiculo.FuelBurning || (i >= cars.Length && !veiculo.RetiradoDoFluxo))
                        continue;
                    if(avisarVizinho&&veiculo!=car&&veiculo.Root!=null&&veiculo.Root.gameObject.activeInHierarchy)
                    {
                        Vector3 d=veiculo.Root.position-posicaoAntesDaAvaria;
                        float d2=d.sqrMagnitude;
                        if(d2<menorDistanciaIncendio&&CostaDanoVeicular.IncendioVizinhoAvisavel(d2,d.y))
                        {
                            menorDistanciaIncendio=d2;
                            incendioVizinho=veiculo;
                            avisoVizinhoAte=Time.unscaledTime+.25f;
                        }
                    }
                    if (veiculo.TickCombat(Time.deltaTime, effects, out bool exploded) && exploded)
                    {
                        if (veiculo == car)
                        {
                            CostaVehicle wreckedCar = car;
                            car = null;
                            Vector3 safeExit = wreckedCar.SaidaDeEmergencia(harborJob
                                ? HarborBlockout.Spawn : CostaCity.CitySpawn + Vector3.left * 2.8f);
                            player.enabled = false;
                            player.transform.position = safeExit;
                            vehicleMotion.Clear();
                            playerModel.gameObject.SetActive(true);
                            arsenal.SetVisible(true);
                            ResetFootMotion();
                            ApplyVehiclePresentation();
                            evacuouVeiculoSolo = true;
                            aimingPose = false;
                            grounded = true;
                            verticalSpeed = -2.3f;
                            encounter.TakeDamage(CostaDanoVeicular.DanoAoEvacuar(encounter.Health),FonteDanoSolo.Evacuacao);
                            ShowWorldNotice(L("Vehicle exploded · Move away!",
                                "Veículo explodiu · Afaste-se!"));
                        }
                        else if (expostoNoInicioDoTick && !evacuouVeiculoSolo)
                        {
                            Vector3 centro = veiculo.Root.position + Vector3.up * 1.16f;
                            Vector3 alvo = player.transform.position + Vector3.up * .95f;
                            float distancia2 = (centro - alvo).sqrMagnitude;
                            if (distancia2 < 36f && !Physics.Linecast(centro, alvo,
                                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                            {
                                int dano=CostaDanoVeicular.DanoExpostoAoRedor(distancia2,linhaLivre:true);
                                if(dano>danoColateral)
                                {
                                    danoColateral=CostaDanoVeicular.MaiorDanoColateral(danoColateral,dano);
                                    origemColateral=centro;
                                }
                            }
                        }
                    }
                }
                int danoDoTick=CostaDanoVeicular.DanoColateralFinal(evacuouVeiculoSolo,danoColateral);
                if(danoDoTick>0)
                {
                    encounter.TakeDamage(danoDoTick,FonteDanoSolo.ExplosaoVizinha);
                    effects.CombatFeedback(origemColateral,danoDoTick);
                }
            }
            // O atropelamento e a explosão podem zerar a vida sem contrato ativo.
            // Resolva antes do pagamento de serviços e das interações deste quadro.
            if (InterromperPorDanoSolo(pendingVehicleSync || evacuouVeiculoSolo))
                return;
            if (evacuouVeiculoSolo)
            {
                // A ação que freava/atirava dentro do carro não vira comando a pé.
                Physics.SyncTransforms();
                PositionCamera(false, true);
                return;
            }
            bool mochila = (car == null || car.IsBike) && (CurrentBag.Count > 0 || state == RunState.Escape
                || !session.Online && encounter.CarryingLoot || session.Online && session.LevandoCaixa ||
                sideJobs?.LevandoEncomenda == true);
            if (cargoPack.activeSelf != mochila) cargoPack.SetActive(mochila);
            cityMap.CheckWaypoint(player.transform.position);
            bool taxiDriver = CanUseDrivingControls && !car.IsBike && !car.Wrecked && !car.FuelBurning;
            bool aptoParaServico = !EstouNaLancha && !Mergulhando && CurrentSeat < 0 &&
                CurrentLift < 0 && !vehicleMotion.Active && (car == null ? grounded && !ParkourActive : CanUseDrivingControls);
            Vector3 jobPosition = player.transform.position;
            if (session.Online)
            {
                var stand = CostaSideJobs.AtStand(jobPosition);
                if (interaction && aptoParaServico && LivreParaTransporte21 && !sideJobs.Active &&
                    CostaSideJobs.PodeIniciar(stand, stand == CostaSideJobs.JobType.Delivery
                        ? CanUseDrivingControls : taxiDriver, car != null, car?.Speed ?? 0f))
                {
                    session.Request("side_job_start");
                    interaction = false;
                }
            }
            else
            {
                if (interaction && TentarDevolverEncomenda(jobPosition))
                    interaction = false;
                var (jobNotice, pay) = sideJobs.Update(Time.deltaTime, jobPosition, car != null, taxiDriver,
                    car?.Speed ?? 0f, jobs.Ledger, jobs.Account, car, podeEntregar: aptoParaServico,
                    avaliarTaxi: CampanhaPrincipalPausada && secondPlayer == null);
                if (jobNotice == CostaSideJobs.Notice.Paid)
                {
                    progression.Award(120);
                    if (pay > 0) effects.Play(Cue.Reward);
                }
                if (jobNotice != CostaSideJobs.Notice.None)
                    ShowWorldNotice(sideJobs.AvisoNoSolo(jobNotice, pay));
                if (interaction && aptoParaServico && LivreParaTransporte21 && !chamado.Ativo && !jobs.Ledger.TemPagamentoServico(jobs.Account) &&
                    sideJobs.TryStart(jobPosition, taxiDriver, car != null, car?.Speed ?? 0f,
                        motoristaDaEntrega: CanUseDrivingControls, entregaLocal: PodePedirEntregaLocal(jobPosition))
                        is var started && started != CostaSideJobs.Notice.None)
                {
                    ShowWorldNotice(started == CostaSideJobs.Notice.DeliveryStarted && PodePracaEntrega(jobPosition) && crouching
                        ? L("Local delivery · Nearby drop-off", "Entrega local · Destino no bairro") :
                            CostaSideJobs.FormatNotice(started));
                    interaction = false;
                }
                sideJobs.Present();
            }
            if (interaction && car == null && !UsingContractObjective())
            {
                if (IsPolice)
                {
                    CostaSession.Avatar suspect = remotes.ArrestCandidate(player.transform.position);
                    if (suspect != null)
                    {
                        session.Request("arrest", suspect.id);
                        interaction = false;
                    }
                }
                else if (CostaSession.AtVendor(player.transform.position))
                {
                    OpenOverlay(FieldOverlay.Vendor);
                    return;
                }
                else if (IsNear(CostaCity.GunCounter, 2f))
                {
                    OpenOverlay(FieldOverlay.Shop);
                    return;
                }
            }
            if (interaction && session.CrewInteraction(player.transform.position, car != null) is int support && support >= 0)
            {
                session.Request("crew", support);
                interaction = false;
            }
            if (interaction && (UsarGuinchoReal() || car != null && (UsarCarga21() || UsarRacha())))
                interaction = false;
            if (interaction && car != null && !session.Online && TryWorldInteraction())
                interaction = false;
            bool vehiclePressed = !travaDeAcaoAPe && vehicleKey.WasPressedThisFrame();
            bool usarVeiculo = interaction && (touch.Pressed(TouchControl.Use) ||
                interact.activeControl?.device is Gamepad || interact.activeControl == null && CostaUi.DicasDeControle);
            if ((vehiclePressed || usarVeiculo) && TryUseVehicle())
                interaction = false;
            if (interaction && car == null && grounded && !UsingContractObjective()
                && robberies.Nearby(player.transform.position) < 0 && venues.Use(player.transform.position))
            {
                GestureAt(HarborCharacter.Gesture.Reach);
                effects.Play(Cue.PanelOpen, .25f);
                interaction = false;
            }
            if (interaction && !session.Online)
            {
                if (livingWorld != null && car == null && grounded && !Sliding && rollClock <= 0f &&
                    crouching && livingWorld.TentarLerEvento(player.transform.position, out string detalhesDoEvento))
                {
                    ShowWorldNotice(detalhesDoEvento);
                    interaction = false;
                }
                else if (livingWorld != null && car == null && grounded && !Sliding && rollClock <= 0f &&
                    !crouching && livingWorld.TryClaimEvent(player.transform.position, TryRewardWorldActivity))
                {
                    GestureAt(HarborCharacter.Gesture.PickUp);
                    interaction = false;
                }
                else if (TryWorldInteraction())
                    interaction = false;
            }
            if (vehicleMotion.Active)
                return;
            if (interaction && !recapturing && trunkCar != null && UsarSinalDeParada(trunkCar)) return;
            if (interaction && !recapturing && UsarAcenoDaRua()) return;

            if (car == null || session.Online && session.Local?.seatIndex != 0) LimparSensorDeRe();
            if (car == null && carroDaManobra22 != null)
                ObservarManobra22(null, 0f);
            if (car != null)
            {
                sprintToggled = crouchToggled = false;
                ClearFootInput(preservarMira: !entradaP1Suspensa);
                bool isPassenger = session.Online && session.Local.seatIndex > 0;
                if (session.Online && Keyboard.current is { } tecladoDoBanco &&
                    bindings.AtalhoDaSala("<Keyboard>/h", tecladoDoBanco.hKey.wasPressedThisFrame,
                        tecladoDoBanco.enterKey.wasPressedThisFrame))
                    session.Request("seat", 0);

                if (!isPassenger)
                {
                    Vector2 steering = MovementInput();
                    AplicarDirecaoControle(ref steering);
#if UNITY_ANDROID && COSTA_ENSAIO_ANDROID && !UNITY_EDITOR
                    if (roteiroAndroid is { } roteiro && !roteiro.Combate && IsSinglePlayer && car == cars[0])
                        steering = new Vector2(0f, roteiro.Pedal(menu.MedidorDoPercurso.Estado ==
                            CostaBenchmark.Etapa.Gravando, car.TopSpeed));
#endif
                    engineThrottle = steering.y;
                    float previousSpeed = car.Speed;
                    if (!session.Online && !car.IsBike && Time.unscaledTime >= buzinaEm &&
                        (Pressed(buzina, TouchControl.Use) || ApertouAtalhoFixoP1(Key.J)))
                    {
                        buzinaEm = Time.unscaledTime + .65f;
                        effects.PlayAt(Cue.Buzina, car.Root.position, .72f);
                        traffic?.OuvirBuzina(car.Root.position, car.Root.forward);
                    }
                    bool braking = Held(jump, TouchControl.Jump);
                    vehicleBraking = braking;
                    RegistrarFreioDaLanterna(braking, steering.y);
                    bool nitro = Held(sprint, TouchControl.Sprint);
                    if (steering.sqrMagnitude > .01f || braking || nitro)
                        lastInputTime = Time.unscaledTime;
                    bool infiniteNitro = session.ChaosRule == CostaChaosRule.InfiniteNitro;
                    if (session.ChaosRule == CostaChaosRule.BouncyCars && Pressed(roll, TouchControl.Roll))
                        session.Request("chaos_hop");
                    // Atrito de piso só reduz força/aderência; o host ainda valida
                    // velocidade, trajetória, obstrução e distância da pose recebida.
                    car.AjustarAtritoDePiso(effects, Time.unscaledTime, Time.deltaTime);
                    if (session.Online && session.Local is { vehicle: >= 0 } motorista &&
                        Mathf.Abs(session.Cars[motorista.vehicle].capotamento) >= 120f)
                    {
                        steering = Vector2.zero;
                        braking = true;
                        nitro = false;
                    }
                    car.AtualizarGrau(!session.Online && steering.y > .25f && !braking && Held(roll, TouchControl.Roll), Time.deltaTime);
                    var condicaoDoCarro = CondicaoAtualDoVeiculo();
                    bool cobraRodagem = !session.Online && CondicaoVeicularAtiva;
                    bool medeFreada = TreinoVeicularAtivo;
                    float velocidadeAntesDaFreada = medeFreada ? car.SignedSpeed : 0f;
                    Vector3 inicioDaRodagem = cobraRodagem || medeFreada ? car.Root.position : default;
                    // O jogador escolhe o limitador apenas para passeios livres:
                    // nenhuma missão, fuga, prova, emergência ou tela dividida é alterada.
                    int limitePasseio=LimiteDoPasseioP1;
                    if (car.Drive(steering, braking, nitro, infiniteNitro,
                            nitroMultiplier: HasSoloPerk(CostaProgression.Perk.Nitro) ? 1.35f : 1f,
                            predicaoDeRede: session.Online && !session.UsesChaosRounds,
                            acrobacias: !session.Online && !session.Hosting, condicao: condicaoDoCarro,
                            limitePasseio:limitePasseio) || pendingVehicleSync)
                        Physics.SyncTransforms();
                    AtualizarSensorDeRe(car, steering.y, braking);
                    if (cobraRodagem) RegistrarRodagemSolo(condicaoDoCarro, inicioDaRodagem);
                    ObservarManobra22(car, Time.deltaTime);
                    if (medeFreada) ObservarTreinoDeFreada(inicioDaRodagem, velocidadeAntesDaFreada, braking, nitro);
                    // A predição recalcula o chassi e as rodas depois do snapshot.
                    // Reaplicar os ângulos da sala antes de posar piloto e câmera.
                    if (session.Online && !session.UsesChaosRounds && session.Local is { vehicle: >= 0 } piloto)
                    {
                        var manobra = session.Cars[piloto.vehicle];
                        car.ApresentarAcrobacias(manobra.arfagem, manobra.capotamento, manobra.grau);
                    }
                    float speedLoss = previousSpeed - car.Speed;
                    if (!session.Online && car.DriveObstacle != null)
                    {
                        float velocidade = car.ImpactNormalSpeed;
                        car.AvaliarIncendioPorImpacto(velocidade);
                        if (car.IsBike && velocidade >= 15f && EjetarDaMoto(car, velocidade))
                            return;
                    }
                    if (car.RiscandoAoFrear && car.Speed > 7f && !car.IsBike && menu.GanhoVibracaoPiso > 0f &&
                        Time.unscaledTime >= absPulsoEm)
                    {
                        haptics.Play(CostaHaptics.Cue.Abs, .55f * menu.GanhoVibracaoPiso);
                        absPulsoEm = Time.unscaledTime + .11f;
                    }
                    if (motorPulsoEm <= Time.unscaledTime)
                    {
                        float acelerando = Mathf.InverseLerp(1.8f, 11f, -speedLoss / Mathf.Max(.016f, Time.deltaTime));
                        if (acelerando > .2f && engineThrottle > .35f && menu.GanhoVibracaoMotor > 0f)
                        {
                            haptics.Play(CostaHaptics.Cue.DriveKick, acelerando * menu.GanhoVibracaoMotor * .66f);
                            motorPulsoEm = Time.unscaledTime + .54f;
                        }
                        else if (car.TremorDoPiso > .28f && menu.GanhoVibracaoPiso > 0f && car.Speed > 5f)
                        {
                            haptics.Play(CostaHaptics.Cue.RoughRoad, car.TremorDoPiso * menu.GanhoVibracaoPiso * .68f);
                            motorPulsoEm = Time.unscaledTime + .47f;
                        }
                    }
                    if (!session.Online)
                        livingWorld?.ReagirAVeiculo(car);
                    if (!session.Online && speedLoss > 7.5f && car.DriveObstacle != null)
                    {
                        livingWorld?.ReagirABatida(car.ImpactPoint, 21f);
                        traffic?.ReagirNaOrla(car.ImpactPoint, urbanAudio);
                        if (speedLoss >= 13f)
                        {
                            traffic?.ReportarAcidente(car.ImpactPoint);
                            policeSystem?.RegistrarVistoria(car.ImpactPoint);
                        }
                    }
                    var assinatura = AssinaturaDaCamera(car);
                    float impactoDoContato = car.ImpactNormalSpeed;
                    if (menu.VibracaoColisao && car.DriveObstacle != null && impactoDoContato > 2.5f)
                        haptics.Colisao(impactoDoContato, impactoDoContato, assinatura.Impacto * menu.GanhoVibracaoChoque,
                            lado: -Vector3.Dot(followCamera.transform.right, car.ImpactNormal));
                    if (car.DriveObstacle != null && impactoDoContato > 2.6f)
                    {
                        effects.VehicleContact(car, impactoDoContato);
                        manobra.Colisao(impactoDoContato, Vector3.Dot(followCamera.transform.right, car.ImpactNormal),
                            assinatura.Impacto);
                    }
                    if (session.Online && session.Local.police && car.DriveObstacle != null && session.Players != null)
                    {
                        foreach (CostaSession.Avatar outro in session.Players)
                        {
                            if (outro.id == session.Local.id || !outro.playing || outro.wantedLevel < 1
                                || outro.vehicle < 0 || outro.vehicle >= cars.Length)
                                continue;
                            if (car.DriveObstacle.transform.IsChildOf(cars[outro.vehicle].Root))
                            {
                                session.PedirPit(outro.id);
                                break;
                            }
                        }
                    }
                    bool brakeStarted = braking && Pressed(jump, TouchControl.Jump) && previousSpeed > 5f;
                    if (brakeStarted)
                        CameraKick(Mathf.InverseLerp(5f, 23f, previousSpeed) * .20f * assinatura.Freio);
                    effects.Brake(car, previousSpeed, brakeStarted ? 0 : car.Speed);
                    effects.Skid(car, car.Slip, car.Speed);
                }
                else
                {
                    engineThrottle = 0f;
                    vehicleBraking = false;
                }

                int localSeat = session.Online ? session.Local.seatIndex : 0;
                player.transform.position = car.Root.position;
                if (car.IsBike)
                    PositionBikeRider(localSeat);

                // Drive-by free aim & shooting (Pistol = 0, SMG = 2)
                bool canDriveBy = (arsenal.Slot == 0 || arsenal.Slot == 2) && arsenal.Owned(arsenal.Slot);
                if (!canDriveBy && (EntradaDeMira() || Pressed(shoot, TouchControl.Fire)))
                {
                    if (arsenal.Owned(0)) EquipWeapon(0);
                    else if (arsenal.Owned(2)) EquipWeapon(2);
                    canDriveBy = (arsenal.Slot == 0 || arsenal.Slot == 2) && arsenal.Owned(arsenal.Slot);
                }
                bool driveByAiming = canDriveBy && !arsenal.Reloading && EntradaDeMira()
                    && (CostaTvSettings.AlternarMira || touch.Down(TouchControl.Aim) || Cursor.lockState == CursorLockMode.Locked || aim.activeControl?.device is Gamepad);
                aimingPose = driveByAiming;

                AcompanharVeiculo(driveByAiming || isPassenger);
                PositionCamera(driveByAiming);
                if (!car.IsBike && !vehicleMotion.Active)
                    MostrarOcupante(localSeat);

                // Touch Reload has its own button. Do not require a second
                // finger holding Aim just to refill the magazine.
                bool recarregarNoToque = !entradaP1Suspensa && touch.Pressed(TouchControl.Reload);
                if (canDriveBy && (driveByAiming || arsenal.Reloading || recarregarNoToque))
                {
                    bool dbFireEnabled = driveByAiming && !recapturing &&
                        (touch.Down(TouchControl.Fire) || Cursor.lockState == CursorLockMode.Locked || shoot.activeControl?.device is Gamepad);
                    bool dbFirePressed = dbFireEnabled && Pressed(shoot, TouchControl.Fire);
                    bool dbFireHeld = dbFireEnabled && Held(shoot, TouchControl.Fire);
                    if (dbFirePressed || dbFireHeld)
                        lastInputTime = Time.unscaledTime;
                    if (Pressed(reload, TouchControl.Reload) || (arsenal.Loaded == 0 && (dbFirePressed || dbFireHeld)))
                    {
                        if (!session.Online) arsenal.Reload();
                        else if (!arsenal.Reloading && arsenal.Loaded < arsenal.Capacity && Time.unscaledTime >= nextReloadRequest)
                        {
                            nextReloadRequest = Time.unscaledTime + 0.25f;
                            session.Request("reload", arsenal.Slot);
                        }
                    }
                    if (arsenal.Update(followCamera, playerBody, pitch, dbFirePressed, dbFireHeld, driveByAiming, false,
                        ResolveSoloHit, effects, ProgressoDeRecargaOnline(), true))
                    {
                        score.Combat();
                        livingWorld?.PerceberDisparo(player.transform.position, 36f);
                        PulsarDisparo();
                        if (session.Online)
                        {
                            ResolveOnlineCampaignShot();
                            session.Fire(arsenal.Slot, arsenal.ShotDirection, CaptureNetworkPose());
                        }
                        else
                            StartPursuit(0.25f, combat: true);
                    }
                }

                StepCampaign(false);
                if (!FalhaDaCampanhaAtiva)
                    UpdateCityJobs(false);
                return;
            }

            CycleWeapons();

            bool trocouEquipamento = bufferedAttackSlot != arsenal.Slot;
            bufferedAttackSlot = arsenal.Slot;
            bool transicaoAnterior = ParkourActive && parkourMove != CostaParkour.Move.Dive || CostaRoll.BlocksFootActions(rollClock, Sliding) ||
                knockbackTimer > 0f;
            bool attackInput = !recapturing && (touch.Down(TouchControl.Fire) || touch.Pressed(TouchControl.Fire) ||
                Cursor.lockState == CursorLockMode.Locked || shoot.activeControl?.device is Gamepad);
            if (trocouEquipamento) attackBufferedUntil = 0f;
            bool solicitouAcao = attackInput && arsenal.Armed && Pressed(shoot, TouchControl.Fire);
            if (solicitouAcao)
            {
                attackBufferedUntil = Time.unscaledTime + FootInputBuffer;
                lastInputTime = Time.unscaledTime;
            }

            bool aiming = (!ParkourActive || parkourMove == CostaParkour.Move.Dive) && !Sliding && arsenal.Armed && !arsenal.Reloading && rollClock <= 0 && EntradaDeMira()
                && (CostaTvSettings.AlternarMira || touch.Down(TouchControl.Aim) || Cursor.lockState == CursorLockMode.Locked || aim.activeControl?.device is Gamepad);
            aimingPose = aiming;
            MovePlayer(aiming);
            travaDeAcaoAPe = CostaRoll.BlocksFootActions(rollClock, Sliding);
            aiming &= !travaDeAcaoAPe && (!ParkourActive || parkourMove == CostaParkour.Move.Dive);
            AtualizarEspiada(aiming);
            aimingPose = aiming;
            bool transicaoDeAcao = transicaoAnterior || travaDeAcaoAPe ||
                ParkourActive && parkourMove != CostaParkour.Move.Dive || knockbackTimer > 0f;
            if (!transicaoDeAcao && !ParkourActive && !deathScreen.BlocksGameplay)
                UpdateThreaten(aiming);
            PositionCamera(aiming);
            if (!deathScreen.BlocksGameplay)
                UpdateSoloParkour();
            var restricao = CostaJanelaDeAcao.Classificar(
                arsenal.Armed && !recapturing && !deathScreen.BlocksGameplay && Time.deltaTime > 0f,
                transicaoDeAcao, arsenal.KnifeEquipped && crouching,
                normalCobertura != Vector3.zero, espiada != Vector3.zero);
            bool toqueDeRecarga = Pressed(reload, TouchControl.Reload);
            bool tentouLoja = !transicaoDeAcao && !aiming && !solicitouAcao && !deathScreen.BlocksGameplay &&
                TentarRouboDeLojaP1(toqueDeRecarga);
            var comando = janelaDeAcao.Resolver(ref attackBufferedUntil, Time.unscaledTime, restricao,
                solicitouAcao, Held(shoot, TouchControl.Fire), trocouEquipamento, arsenal.Reloading,
                arsenal.HasFirearm && arsenal.Loaded < arsenal.Capacity,
                !ParkourActive && toqueDeRecarga && !tentouLoja, !ParkourActive && arsenal.Loaded == 0);
            if (comando.Recusado != CostaJanelaDeAcao.Restricao.Livre)
                arsenal.MostrarRecusa(comando.Recusado);
            if (ParkourActive && parkourMove != CostaParkour.Move.Dive || deathScreen.BlocksGameplay)
                return;

            interaction &= !travaDeAcaoAPe && !ParkourActive;
            bool firePressed = comando.Toque;
            bool fireHeld = attackInput && comando.Mantido;
            if (fireHeld)
                lastInputTime = Time.unscaledTime;
            if (comando.Recarga)
            {
                if (!session.Online)
                    arsenal.Reload();
                else if (arsenal.HasFirearm && !arsenal.Reloading && arsenal.Loaded < arsenal.Capacity
                    && Time.unscaledTime >= nextReloadRequest)
                {
                    nextReloadRequest = Time.unscaledTime + 0.25f;
                    session.Request("reload", arsenal.Slot);
                }
            }
            bool contractCombat = !session.Online && encounter.Combat;
            bool shotFiredThisFrame = false;
            arsenal.EstabilidadeMira = car == null ? posturaTatica.EstabilidadeMira : 1f;
            if (arsenal.Update(followCamera, playerBody, pitch, firePressed,
                fireHeld || firePressed, aiming, crouching, ResolveSoloHit, effects, ProgressoDeRecargaOnline(),
                !travaDeAcaoAPe, espiada, moving: walking, running: runningPose))
            {
                attackBufferedUntil = 0f;
                shotFiredThisFrame = true;
                if (arsenal.HasFirearm) playerBody.BatidaDaAcao(arsenal.Slot);
                PulsarDisparo();
                // Só RegisterCombatHit decide a pausa, respeitando redução
                // de movimento. A marca visual de um evento anterior não pausa o próximo.
                if (session.Online)
                    ResolveOnlineCampaignShot();
                if (arsenal.HasFirearm)
                {
                    score.Combat();
                    livingWorld?.PerceberDisparo(player.transform.position, 32f);
                }
                if (session.Online)
                    session.Fire(arsenal.Slot, arsenal.ShotDirection, CaptureNetworkPose(), ladoDeEspiada);
                else if (!contractCombat)
                    StartPursuit(0.25f, combat: true);
            }

            // Atingir um aliado pode falhar a missão sem zerar a vida do jogador.
            // Não processe segurança, saques ou outra interação depois disso.
            if (FalhaDaCampanhaAtiva)
            {
                AbrirFalhaDaCampanha();
                return;
            }

            hostages?.Update(player.transform.position, followCamera, aiming, arsenal.HasFirearm, pitch,
                shotFiredThisFrame, Time.deltaTime,
                alarmeSilencioso,
                danoSeguranca);

            if (InterromperPorDanoSolo())
                return;
            if (!session.Online && soloLootSite >= 0)
            {
                bool casual = CostaRobberies.Sites[soloLootSite].Casual;
                if (car != null || travaDeAcaoAPe || soloLootSite == lojaP2 ||
                    (casual ? !PodeTentarLojaP1 || !NaFrenteDoSaque(player.transform.position, soloLootSite) :
                        robberies.Nearby(player.transform.position) != soloLootSite) ||
                    !robberies.Ready(soloLootSite))
                {
                    soloLootSite = -1;
                    soloLootProgress = 0f;
                }
                else
                {
                    float mult = hostages != null ? hostages.GetLootSpeedMultiplier(soloLootSite) : 1f;
                    float tempoColeta = casual ? CostaRobberies.Sites[soloLootSite].SegundosDeColeta : 4.2f;
                    soloLootProgress += (Mathf.Min(Time.deltaTime, .10f) / tempoColeta) * mult;
                    if (soloLootProgress >= 1f)
                    {
                        int completed = soloLootSite;
                        soloLootSite = -1;
                        soloLootProgress = 0f;
                        if (robberies.Take(completed, jobs))
                        {
                            achievements.OnRobbery();
                            progression.Award(150);
                            GestureAt(HarborCharacter.Gesture.PickUp, CostaRobberies.PickupTarget(completed));
                            cargoPack.SetActive(true);
                            RegistrarSaqueBolsaTatica(0.45f);
                            RegistrarCrimeMemoriaCidade(completed, CostaCity.RegionName(player.transform.position),
                                car != null ? car.VisualStyle.ToString() : L("on foot", "a pé"),
                                lojaAssaltada: true, pontoOcorrencia: CostaRobberies.Sites[completed].Point);
                            effects.Play(Cue.Loot);
                            StartPursuit(0.45f);
                        }
                    }
                }
            }

            if (!session.Online && stealthHeist != null)
            {
                bool kickPressed = !travaDeAcaoAPe && Pressed(reload, TouchControl.Reload);
                bool stealthUsed = stealthHeist.Update(
                    player.transform.position,
                    new Vector2(groundVelocity.x, groundVelocity.z).magnitude,
                    crouching,
                    runningPose,
                    interaction,
                    kickPressed,
                    NomeDoAtalho(3, "Use", "Usar"),
                    NomeDoAtalho(4, "Reload", "Recarregar"),
                    shotFiredThisFrame && arsenal.HasFirearm,
                    jobs,
                    effects,
                    Time.deltaTime,
                    avisoMundial,
                    alertaFurtivo);
                if (stealthUsed)
                    interaction = false;
            }

            bool originalInteraction = harborJob && state == RunState.FindCargo
                && IsNear(HarborBlockout.Cargo, InteractionRadius) && interaction;
            if (originalInteraction)
            {
                GestureAt(HarborCharacter.Gesture.PickUp, cargo.transform.position);
                state = RunState.Escape;
                escapeStartedAt = Time.time;
                cargo.SetActive(false);
                cargoPack.SetActive(true);
                StartPursuit(0.65f);
            }

            bool campaignUse = StepCampaign(interaction && !originalInteraction);
            if (!FalhaDaCampanhaAtiva)
                UpdateCityJobs(interaction && !originalInteraction && !campaignUse);
        }

        private bool TryWorldInteraction()
        {
            var node = worldInteractive?.FindNearby(player.transform.position, car != null);
            if (node == null || !CostaWorldInteractive.IsOpen(node, InteriorHour))
                return false;
            node.OnInteract?.Invoke();
            GestureAt(HarborCharacter.Gesture.Reach);
            effects.Play(Cue.PanelOpen, .25f);
            return true;
        }

        private bool CoastIdleVehicles(bool defer = false, bool checkPedestrians = false)
        {
            bool moved = false;
            // No solo a frota da garagem não contém os carros tomados do trânsito.
            // Se o motorista saltar em movimento, estes também devem desacelerar.
            // A velocidade horizontal pode zerar no ar ou durante o capotamento.
            // Conclua a manobra sem simular a frota parada ou substituir o host.
            bool acrobacias = !session.Online && !session.Hosting;
            var fluxo = traffic?.VehiclesForAudio;
            int total = cars.Length + (cars == soloFleet ? fluxo?.Length ?? 0 : 0);
            for (int indice = 0; indice < total; indice++)
            {
                bool extra = indice >= cars.Length;
                var vehicle = extra ? fluxo[indice - cars.Length] : cars[indice];
                if (vehicle == null || extra && !vehicle.RetiradoDoFluxo || vehicle == car || vehicle == RebocadoGuinchoRealSolo ||
                    VeiculoOcupadoPelaDupla(vehicle))
                    continue;
                float speed = vehicle.Speed;
                if (speed <= .05f && !(acrobacias && vehicle.AcrobaciaPendente))
                    continue;

                Vector3 before = vehicle.Root.position;
                if (!vehicle.Drive(Vector2.zero, false, acrobacias: acrobacias))
                    continue;
                moved = true;
                if (checkPedestrians && car == null && knockbackTimer <= 0f && speed >= 4f && vehicle.PercorreuNoDrive &&
                    vehicle.SweepsPedestrian(before,
                        vehicle.Root.position, vehicle.Root.rotation, player.transform.position, player.height, player.radius))
                {
                    Vector3 direction = CostaParkour.Planar(vehicle.Root.position - before);
                    Vector3 launch = direction * speed * 1.1f + Vector3.up * Mathf.Clamp(speed * 0.45f, 4f, 9f);
                    LaunchPlayer(launch, Mathf.RoundToInt(speed * 2.5f));
                }
                if (defer)
                {
                    // Include both collider extents, the driven car sweep and the idle car displacement.
                    float reach = 6f + car.TopSpeed * Time.deltaTime + Vector3.Distance(before, vehicle.Root.position);
                    if ((before - car.Root.position).sqrMagnitude <= reach * reach)
                        defer = false;
                }
            }
            if (moved && !defer)
                Physics.SyncTransforms();
            return moved && defer;
        }

        private readonly Stack<FieldOverlay> paineisAnteriores = new();

        private void VoltarPainel()
        {
            if (overlay == FieldOverlay.Campaign && VoltarPaginaDoDiario()) return;
            if (paineisAnteriores.TryPop(out FieldOverlay anterior))
            {
                FecharPainelAtual();
                overlay = anterior;
                return;
            }
            CloseOverlay();
        }

        private void OpenOverlay(FieldOverlay screen)
        {
            InterromperPtt();
            FinalizarRolamentoParaMenuOnline();
            effects.Play(Cue.PanelOpen, 0.32f);
            if (overlay != FieldOverlay.None && overlay != screen)
                paineisAnteriores.Push(overlay);
            overlay = screen;
            if (screen == FieldOverlay.Frete && soloFrete)
                VozFrete.Tocar(CostaVozFrete.Convite);
            hud?.HideMeters();
            if (screen == FieldOverlay.Map)
                cityMap.ResetPan();
            if (screen is FieldOverlay.Bag or FieldOverlay.Vendor)
                bagPanel?.Open();
            Time.timeScale = session.Online || session.Hosting ? 1 : 0;
            SetCursor(false);
        }

        private void CloseOverlay()
        {
            bool fechandoMapa = overlay == FieldOverlay.Map;
            paineisAnteriores.Clear();
            FecharPainelAtual();
            overlay = FieldOverlay.None;
            Time.timeScale = 1;
            SetCursor(true);
            if (fechandoMapa && !inMenu && !pauseMenu && !blockingWorldLoad)
                IniciarTransicaoAerea(1.05f);
        }

        private void AtualizarRodaRadialECartao()
        {
            cartaoMissao.Atualizar(Time.unscaledDeltaTime);
            bool podeAbrir = !inMenu && !pauseMenu && overlay == FieldOverlay.None && !chatOpen &&
                !deathScreen.BlocksGameplay && !blockingWorldLoad && !photoActive &&
                minigames?.BlocksWorld != true && !CostaTouch.Available;
            if (!podeAbrir)
            {
                lbSeguradoPor = 0f;
                lbAbriuRoda = false;
                if (rodaRadial.Aberta)
                {
                    rodaRadial.Cancelar();
                    rodaAbertaPorControle = false;
                    escalaTempoRoda = 1f;
                    AtualizarEscalaTempoSolo();
                }
                return;
            }
            Gamepad pad = P1VinculadoLocal
                ? (VinculoLocalUsaTeclado ? null : ControleVinculadoLocal)
                : promptGamepad ?? Gamepad.current;
            bool altPressionado = Keyboard.current != null && Keyboard.current.leftAltKey.isPressed;
            bool lbPressionado = pad != null && pad.leftShoulder.isPressed;
            if (lbPressionado)
            {
                lbSeguradoPor += Time.unscaledDeltaTime;
                if (!lbAbriuRoda && lbSeguradoPor > 0.22f)
                {
                    lbAbriuRoda = true;
                    rodaAbertaPorControle = true;
                }
            }
            else if (lbSeguradoPor > 0f)
            {
                bool foiToqueCurto = !lbAbriuRoda;
                lbSeguradoPor = 0f;
                lbAbriuRoda = false;
                if (foiToqueCurto && !rodaRadial.Aberta && !entradaP1Suspensa)
                {
                    int anterior = arsenal.Slot;
                    arsenal.Cycle(-1);
                    if (anterior != arsenal.Slot)
                    {
                        effects.Play(Cue.Equip, 0.27f);
                        if (session.Online) QueueOnlineEquip();
                    }
                }
            }
            bool manterAberta = altPressionado || lbAbriuRoda;
            if (manterAberta)
            {
                if (!rodaRadial.Aberta)
                {
                    rodaAbertaPorControle = lbAbriuRoda && !altPressionado;
                    rodaRadial.Abrir();
                    effects?.Play(Cue.PanelOpen, .2f);
                }
                else if (altPressionado && !lbAbriuRoda)
                    rodaAbertaPorControle = false;
                Vector2 delta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
                Vector2 eixo = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
                if (rodaRadial.Atualizar(Time.unscaledDeltaTime, delta, arsenal.Slot, eixo, rodaAbertaPorControle))
                    effects?.Play(Cue.PanelOpen, .14f);
                escalaTempoRoda = PodeSlowMoSolo ? rodaRadial.EscalaDesejada : 1f;
                AtualizarEscalaTempoSolo();
            }
            else if (rodaRadial.Aberta)
            {
                bool confirmou = rodaRadial.Fechar(out CostaRodaRadial.Fatia escolhida);
                rodaAbertaPorControle = false;
                escalaTempoRoda = 1f;
                AtualizarEscalaTempoSolo();
                if (confirmou)
                {
                    if (escolhida == CostaRodaRadial.Fatia.Radio)
                    {
                        radio?.CycleStation(1);
                        ShowWorldNotice(radio?.CurrentTicker ?? "");
                    }
                    else
                    {
                        int slot = escolhida == CostaRodaRadial.Fatia.Pistola ? 0
                            : escolhida == CostaRodaRadial.Fatia.Pesada ? arsenal.Heavy
                            : HarborArsenal.Knife;
                        if (slot >= 0 && arsenal.Owned(slot))
                        {
                            EquipWeapon(slot);
                            effects?.Play(Cue.PanelOpen, .2f);
                        }
                    }
                }
            }
            else
            {
                if (rodaRadial.Visivel)
                    rodaRadial.Atualizar(Time.unscaledDeltaTime, Vector2.zero, arsenal.Slot);
                if (escalaTempoRoda != 1f)
                {
                    escalaTempoRoda = 1f;
                    AtualizarEscalaTempoSolo();
                }
            }
        }

        internal void ExibirCartaoMissaoConcluida(string titulo, string subtitulo)
        {
            cartaoMissao.Exibir(titulo, subtitulo);
            score?.DispararStinger(TipoStingerMusical.MissaoConcluida);
        }

        private void FecharPainelAtual()
        {
            if (overlay == FieldOverlay.Map){LimparConfirmacaoDeLazer();LimparPedidoDosAbrigos();}
            if (overlay == FieldOverlay.Especiais) LiberarEspecial();
            if (overlay == FieldOverlay.Campaign) diario.Abrir(CostaInterfaceNativa.PaginaDiario.Inicio);
            if (overlay == FieldOverlay.Corridas23) slotConfirmarLimpeza23 = -1;
            if (overlay == FieldOverlay.Frete) vozFrete?.Parar();
            if (overlay == FieldOverlay.Garage) pendingWorkshopVehicle = -1;
            CancelarConfirmacaoCompra();
            if (overlay == FieldOverlay.JogosBairro)
            {
                LimparMesaSolo22();
                if (session?.Online == true) session.Request("bairro_sair");
            }
            if (overlay == FieldOverlay.Provas) SairDaTransmissao();
            if (overlay is FieldOverlay.Workshop or FieldOverlay.Dealership or FieldOverlay.Garage or FieldOverlay.Encontros) ReleaseWorkshop();
            if (overlay == FieldOverlay.Fashion) ReleaseFashion();
            if (overlay != FieldOverlay.None)
                effects.Play(Cue.PanelClose, 0.27f);
            bagPanel?.Hide();
        }

        private bool PainelAtalhoSemControle(InputAction action, TouchControl control) =>
            touch.Pressed(control) || action.WasPressedThisFrame() && action.activeControl?.device is Keyboard;

        private float InteriorHour => session?.Online == true ? session.WorldHour
            : planoSolo?.CargaNoturna == true ? planoSolo.HoraDaCarga(CostaSession.AgoraDoGolpe)
            : FreteAtivo ? HoraDoFrete
            : HarborDaylight.Advance(HarborDaylight.StartHour,soloDaySeconds);

        private void UpdateInteriors()
        {
            CostaInteriors interiors = city.Interiors;
            float delta = Mathf.Min(Time.unscaledDeltaTime,.1f);
            float hour = InteriorHour;
            bool running = !inMenu && !pausedForFocus;
            city.AtualizarExposicoesDoBanco(IsSinglePlayer ? EstadoBanco.pagos : 0);
            interiors.ApresentarNucleoDoBanco(PodeUsarBanco && EstadoBanco.fase == CostaBancoCampanha.Fase.Coleta
                ? EstadoBanco.capitulo : -1);
            if (!session.Online && !session.Hosting && !session.Connecting && running && overlay != FieldOverlay.Elevator)
            {
                float agora = Time.unscaledTime;
                interiors.ObserveDoor(player.transform.position, agora, hour);
                if (secondPlayer != null)
                    interiors.ObserveDoor(secondPlayer.transform.position, agora, hour);
                interiors.Step(agora, delta);
            }
            if (!session.Hosting)
                interiors.Present(delta,!session.Online,effects,followCamera.transform.position);
            if (CurrentLift >= 0)
            {
                int lift = CurrentLift;
                player.enabled = false;
                Vector3 position = player.transform.position;
                position.y = interiors.VisualHeight(lift);
                player.transform.position = position;
                if (!session.Online && !interiors.Moving(lift))
                {
                    soloLift = -1;
                    player.enabled = true;
                }
            }
            if (CurrentSeat >= 0)
            {
                player.enabled = false;
                playerBody.Sit();
                arsenal.SetVisible(false);
            }
            interiors.ObservarPassagem(player.transform.position, running && overlay == FieldOverlay.None &&
                !deathScreen.BlocksGameplay && !photoActive && cinematics?.Active != true && !EstouNaLancha, delta);
            interiors.Stream(player.transform.position,hour,running || pauseMenu || titleCheckpointVisible,
                menu.GraphicsPreset <= 1 || menu.AdaptiveWorldTier >= 2,
                running && overlay == FieldOverlay.None ? AudioDePrimeiroPlano ? .22f : 1f : 0f,
                worldWeather, menu.MemoriaPressionada, secondPlayer != null ? secondPlayer.transform.position : (Vector3?)null);
        }

        private bool ContextoElevadorExpresso(int cabine) =>
            (uint)cabine < (uint)CostaInteriorPlan.All.Length &&
            CostaInteriorPlan.All[cabine] == CostaInteriorPlan.Office &&
            CostaInteriorPlan.Office.IsOpen(InteriorHour) && grounded && crouching == crouchToggled &&
            !Sliding && rollClock <= 0f && knockbackTimer <= 0f && !pursuit && wantedLevel == 0 &&
            !photoActive && !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && Lazer22Livre;

        private bool PodeAlternarLuzesDoAndar(int chave) => CostaInteriors.AcaoDeLuz(chave) &&
            Lazer22Livre && grounded && !Sliding && rollClock <= 0f && !pursuit && wantedLevel == 0;

        private bool TryInteriorInteraction()
        {
            Vector3 position = player.transform.position;
            int key = city.Interiors.FindAction(position,CurrentSeat,CurrentLift,InteriorHour,out _,out int picker);
            if (key < 0)
                return false;
            if (picker >= 0)
            {
                if (crouching && ContextoElevadorExpresso(picker) &&
                    CostaInteriors.DestinoExpresso(key,picker,CostaInteriorPlan.Office.Levels) is int andarExpresso && andarExpresso >= 0)
                {
                    UseInterior(CostaInteriors.Encode(picker,CostaInteriors.Action.Travel,andarExpresso));
                    return true;
                }
                liftPicker = picker;
                OpenOverlay(FieldOverlay.Elevator);
                return true;
            }
            UseInterior(key);
            return true;
        }

        private void UseInterior(int key)
        {
            if (session.Online)
            {
                session.Request("interior",key);
                return;
            }

            CostaInteriors interiors = city.Interiors;
            if (CostaInteriors.ElevadorDoEscritorio(key) && CostaInteriors.SemEnergiaNaExtracao(
                    CampanhaAtual?.Current(CampaignProgress), campaignRunner.EtapaEmExecucao))
            {
                ShowWorldNotice(CostaInteriors.Notice(83));
                return;
            }
            Vector3 position = player.transform.position;
            int prior = soloSeat;
            bool accepted = interiors.Use(key,Time.unscaledTime,InteriorHour,ref position,ref soloSeat,out var action,out int notice,
                ambasLuzes: crouching && PodeAlternarLuzesDoAndar(key));
            if (accepted && action == CostaInteriors.Action.Sit && prior != soloSeat)
            {
                player.enabled = false;
                player.transform.position = position;
                if (soloSeat >= 0)
                    playerModel.rotation = Quaternion.Euler(0,180,0);
                ApplyVehiclePresentation();
                player.enabled = soloSeat < 0;
            }
            if (accepted && action is CostaInteriors.Action.Call or CostaInteriors.Action.Travel)
            {
                int lift = CostaInteriors.BuildingOf(key);
                if (interiors.Boarded(lift,position))
                    soloLift = lift;
            }
            if (accepted && action == CostaInteriors.Action.Service)
            {
                if (Time.unscaledTime < nextSoloTreatment)
                    notice = 35;
                else
                {
                    nextSoloTreatment = Time.unscaledTime + 35;
                    bool hospital = CostaInteriorPlan.All[CostaInteriors.BuildingOf(key)].Purpose == CostaInteriorPlan.Use.Hospital;
                    encounter.RestoreHealth(hospital ? 65 : 12);
                    stamina = MaxStamina;
                    notice = 34;
                }
            }
            if (notice > 0)
                effects.RespostaDeInteracao(notice);
            else if (accepted)
            {
                // A porta já tem emissor na dobradiça e o elevador tem
                // campainha na chegada; evite um clique de menu duplicado.
                switch (action)
                {
                    case CostaInteriors.Action.LightLeft: case CostaInteriors.Action.LightRight:
                        effects.PlayWithPitch(Cue.Lock, .14f, 1.28f);
                        break;
                    case CostaInteriors.Action.Sit:
                        effects.PlayWithPitch(Cue.Equip, .15f, soloSeat >= 0 ? .83f : 1.05f);
                        break;
                    case CostaInteriors.Action.Call: case CostaInteriors.Action.Travel:
                        effects.PlayWithPitch(Cue.PanelOpen, .14f, 1.17f);
                        break;
                }
            }
            if (notice > 0)
            {
                interiorNotice = CostaInteriors.Notice(notice);
                interiorNoticeUntil = Time.unscaledTime + 4;
            }
        }

        private void DrawElevator()
        {
            if (liftPicker < 0)
                return;
            float scale = Mathf.Min(Screen.width/430f,Screen.height/480f,1.5f);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale,scale,1));
            float width = Screen.width/scale;
            float height = Screen.height/scale;
            var plan = CostaInteriorPlan.All[liftPicker];
            float panelHeight = 114 + 38 * Mathf.CeilToInt((plan.Levels+1)/2f);
            Rect panel = new((width-310)/2,(height-panelHeight)/2,310,panelHeight);
            Color old = GUI.color;
            GUI.color = new Color(.055f,.09f,.10f,.98f);
            GUI.DrawTexture(panel,Texture2D.whiteTexture);
            GUI.color = old;
            elevatorButton ??= new GUIStyle(GUI.skin.button) { fontSize = 15 };
            GUI.Label(new Rect(panel.x+16,panel.y+11,265,30), L("ELEVATOR · SELECT A FLOOR","ELEVADOR · SELECIONE UM ANDAR"));
            for (int level = 0; level <= plan.Levels; level++)
            {
                Rect cell = new(panel.x+15+(level%2)*140,panel.y+48+(level/2)*38,134,32);
                string label = level == 0 ? L("Ground floor","Térreo")
                    : level == plan.Levels ? L("Roof terrace","Cobertura") : L($"Floor {level}",$"{level}º andar");
                if (!CostaUi.Button(cell,label,elevatorButton))
                    continue;
                UseInterior(CostaInteriors.Encode(liftPicker,CostaInteriors.Action.Travel,level));
                CloseOverlay();
                break;
            }
            if (overlay == FieldOverlay.Elevator && CostaUi.Button(new Rect(panel.x+15,panel.yMax-42,274,30),
                L("Close","Fechar"),elevatorButton))
                CloseOverlay();
            GUI.matrix = previous;
        }

        private void SelectJob(int index)
        {
            if (navigationBuild != null || !session.Online && !PodeAbrirSlot())
                return;
            if (jobs.PremioPendente(index))
            {
                ShowWorldNotice(L("This contract already awaits reward saving.", "Este contrato já tem recompensa aguardando gravação."));
                return;
            }
            if (CanResume() && (index >= 0 && jobs.Active == index || index == -2 && harborJob))
            {
                ResumeRun();
                return;
            }

            bool start = !enteredRun || state == RunState.Caught || state == RunState.Delivered;
            harborJob = index == -2;
            if (start)
                ResetRun();

            enteredRun = true;
            jobs.Select(index >= 0 ? index : -1);
            encounter.Reset();
            UpdateContractWeapon();
            state = RunState.FindCargo;
            cargo.SetActive(harborJob);
            cargoPack.SetActive(CurrentBag.Count > 0);
            ResumeRun();
        }

        private bool StepCampaign(bool use)
        {
            AtualizarAlertaBanco();
            if (UsandoPlanoSolo)
            {
                var vista = PlanoVisivel;
                worldBeacon?.Set(vista?.concluido == false ? vista.ponto : (Vector3?)null);
                worldBeacon?.Update(Time.unscaledTime);
                return false;
            }
            if (campaignRunner == null || CampanhaPrincipalPausada)
            {
                worldBeacon?.Set(null);
                return false;
            }
            worldBeacon?.Set(session.Online
                ? DestinoFugaDaSala ?? RooftopCheckpoint(session.RooftopRace) ?? ObjetivoDaSala(player.transform.position) ??
                    session.CargoEvent?.point ?? campaignRunner.Objective
                // O frete tem farol próprio, inclusive para a Kombi e o guindaste.
                : FreteAtivo ? null : DestinoBanco ?? campaignRunner.Objective);
            worldBeacon?.Update(Time.unscaledTime);
            int wanted = session.Online ? session.Local.wantedLevel : wantedLevel;
            if (AberturaAtiva) return false;
            int anterior = campaignRunner.CompletedStages;
            int resgateAnterior = campaignRunner.PessoaResgatada;
            // Uma repetição tem objetivo próprio. O capítulo 14 suspenso não
            // pode disparar a reunião durante outra missão do diário.
            var capitulo = campaignRunner.Current;
            bool reuniao = capitulo?.id == "cl2_14" && anterior == capitulo.stages.Length - 2;
            bool consumed = campaignRunner.Step(player.transform.position, car != null, car?.Speed ?? 0,
                use, deathScreen.BlocksGameplay || EsquivaProtegida, wanted, Time.deltaTime, normalCobertura != Vector3.zero, espiada,
                vidaSolo: session.Online ? null : encounter.Health, agachado: crouching);
            // Antes de a perseguição nascer no tick seguinte, guarde a entrega já terminada.
            // A captura continua exigindo chão e velocidade seguros, sem procurado ou replay.
            if (!session.Online && capitulo?.id?.StartsWith("cl2_", System.StringComparison.Ordinal) == true &&
                (campaignRunner.CompletedStages > anterior || resgateAnterior == 0 && campaignRunner.PessoaResgatada > 0) &&
                campaignRunner.Active)
                TrySaveStage(fronteira: true);
            // A entrega já foi registrada. Pular a cena ou falhar ao montar
            // a câmera não reaplica o contato, não paga e não trava a decisão.
            if (capitulo?.id == CostaCampaignDefinition.OndaCurta && anterior == capitulo.stages.Length - 2 &&
                campaignRunner.CompletedStages == anterior + 1 && consumed && IsSinglePlayer && secondPlayer == null &&
                !session.Online && car == null && grounded && !vehicleMotion.Active && !deathScreen.BlocksGameplay &&
                !pursuit && wanted == 0 && !encounter.Active && overlay == FieldOverlay.None)
            {
                var entrega = Resources.Load<CostaCinematic>("Harbor/Cinematics/onda_curta_entrega");
                if (entrega != null && entrega.lines?.Length > 0 && EncenaContato(entrega, capitulo.speaker, capitulo.Title,
                    L(entrega.lines[0].english, entrega.lines[0].portuguese), campaignRunner.Status)) return true;
            }
            if (reuniao && campaignRunner.CompletedStages == anterior + 1 && car == null && !deathScreen.BlocksGameplay &&
                !pursuit && wanted == 0 && !vehicleMotion.Active && !session.Online)
            {
                var encontro = Resources.Load<CostaCinematic>("Harbor/Cinematics/alianca");
                if (encontro != null && EncenaContato(encontro, "Duda", L("Last Alliance", "Última Aliança"),
                    L(encontro.lines[0].english, encontro.lines[0].portuguese), campaignRunner.Status)) return true;
            }
            if (campaignRunner.DamageTaken > 0)
            {
                if (replayRecord != null)
                    replayDamage = Mathf.Min(10000, replayDamage + campaignRunner.DamageTaken);
                Vector3 source = campaignRunner.DamageSource ?? player.transform.position;
                effects.CombatFeedback(source, campaignRunner.DamageTaken);
                GestureAt(HarborCharacter.Gesture.Impact, source);
                impactStrength = Mathf.Clamp01(campaignRunner.DamageTaken / 24f);
                CameraKickDe(source, Mathf.Lerp(.15f, .58f, impactStrength));
                RegistrarDanoDirecional(source);
                if (!session.Online)
                    encounter.TakeDamage(campaignRunner.DamageTaken,FonteDanoSolo.Campanha);
            }
            if (suspendedCampaign != null && campaignRunner.Complete)
            {
                RecordReplay();
                FinishCampaignReplay();
                ShowWorldNotice(L("Replay ended", "Replay encerrado"));
            }
            if (FalhaDaCampanhaAtiva)
            {
                AbrirFalhaDaCampanha();
                // O mesmo toque não pode abrir uma loja ou embarcar depois da falha.
                return true;
            }
            if (!session.Online && capitulo?.avancoAutomatico == true && campaignRunner.ReadyForChoice)
                ConcluirCapituloAutomatico(capitulo);
            return consumed;
        }

        private void UpdateCityJobs(bool takeAction)
        {
            if (session.Online)
                return;

            if (harborJob && state == RunState.Escape)
            {
                escapeSeconds = Time.time - escapeStartedAt;
                if (IsNear(HarborBlockout.Safehouse, InteractionRadius))
                {
                    if (Time.unscaledTime < nextPortSave)
                        return;
                    nextPortSave = Time.unscaledTime + 1f;
                    if (!jobs.FinishPort())
                        return;
                    effects.Play(Cue.Reward);
                    EndRun(RunState.Delivered);
                    return;
                }
            }

            int cashBefore = jobs.Credits;
            jobs.CheckClock();
            bool missionInteraction;
            if (encounter.Active)
            {
                bool canUse = car == null && grounded && !crouching && rollClock <= 0;
                missionInteraction = takeAction && UsingContractObjective();
                if (missionInteraction && canUse && jobs.Current.Mode != CostaJobs.Action.Seize)
                    GestureAt(jobs.Current.Mode == CostaJobs.Action.Collect ? HarborCharacter.Gesture.PickUp
                        : jobs.Current.Mode == CostaJobs.Action.Breach ? HarborCharacter.Gesture.OpenDoor
                        : HarborCharacter.Gesture.Reach, encounter.Location(player.transform.position));
                CostaVehicle seized = encounter.Advance(player.transform.position, car, takeAction && canUse,
                    canUse && Held(interact, TouchControl.Use), rollClock > 0 || EsquivaProtegida, Time.deltaTime);
                if (encounter.CombatSource.HasValue)
                {
                    Vector3 source = encounter.CombatSource.Value;
                    effects.CombatFeedback(source, encounter.DamageTaken);
                    if (encounter.DamageTaken > 0)
                    {
                        GestureAt(HarborCharacter.Gesture.Impact, source);
                        impactStrength = Mathf.Clamp01(encounter.DamageTaken / 24f);
                        CameraKickDe(source, Mathf.Lerp(.15f, .60f, impactStrength));
                        RegistrarDanoDirecional(source);
                    }
                }
                if (encounter.BreachFlash.HasValue)
                    effects.Explosion(encounter.BreachFlash.Value + Vector3.up);
                if (seized != null && !BeginSoloBoarding(seized))
                    EnterVehicle(seized);
                if (encounter.Health <= 0)
                {
                    TriggerSoloDeath(fromContract: true);
                    return;
                }
            }
            else
            {
                bool finishingEscape = jobs.Active == 4 && jobs.StepNumber == 2;
                missionInteraction = jobs.InProgress && takeAction
                    && CostaJobs.Near(player.transform.position, jobs.Current.Point, jobs.Current.Radius);
                if (missionInteraction && car == null && jobs.Current.Mode is CostaJobs.Action.Alert or CostaJobs.Action.Inspect)
                    GestureAt(jobs.Current.Mode == CostaJobs.Action.Alert ? HarborCharacter.Gesture.PickUp
                        : HarborCharacter.Gesture.Reach, jobs.Current.Point);
                if (jobs.Advance(player.transform.position, car != null, takeAction))
                {
                    int previousHeat = wantedLevel;
                    StartPursuit(0.50f);
                    recoveryMissionStar |= wantedLevel > previousHeat;
                }
                if (finishingEscape && !jobs.InProgress && recoveryMissionStar)
                {
                    recoveryMissionStar = false;
                    wantedLevel = Mathf.Max(jobs.Bag.Count > 0 ? 1 : 0, wantedLevel - 1);
                    if (wantedLevel == 0)
                        StopPursuit();
                }
            }
            UpdateContractWeapon();
            if (jobs.Credits > cashBefore)
                effects.Play(Cue.Reward);

            if (takeAction && !missionInteraction)
            {
                int property = jobs.NearbyProperty(player.transform.position);
                if (property >= 0 && !jobs.Owned(property))
                {
                    int preco = CostaJobs.Prices[property];
                    if (jobs.Credits >= preco && !ConfirmarCompraImportante(CompraImportante.Imovel, property, 0, false, preco))
                        ShowWorldNotice(L($"Vila {property + 1:00} · interact again to confirm ${preco:N0}.",
                            $"Vila {property + 1:00} · interaja de novo para confirmar ${preco:N0}."));
                    else
                        jobs.Buy(property, () =>
                        {
                            if (this == null || !worldReady || session.Online) return;
                            Vector3 porta = city.HouseDoors[property].transform.position;
                            if (!inMenu && (player.transform.position - porta).sqrMagnitude < 25f)
                                GestureAt(HarborCharacter.Gesture.OpenDoor, porta + new Vector3(0.95f, -0.19f, -0.13f));
                            effects.Play(Cue.Purchase);
                        });
                }
            }
        }

        private bool UsingContractObjective() => !session.Online && encounter.Active
            && encounter.ClaimsUse(player.transform.position);

        private void UpdateContractWeapon() =>
            arsenal.SetLoanerPistol(!session.Online && encounter.Combat && !jobs.OwnsWeapon(0));

        private bool CanReachRobbery() => !IsPolice && car == null && state != RunState.Escape && rollClock <= 0;

        private bool TryLoot()
        {
            if (!CanReachRobbery())
                return false;
            int site = robberies.Nearby(player.transform.position);
            if (site < 0)
                return false;
            if (site == lojaP2) return true;
            if (!robberies.Ready(site, session.Online ? session.Sites : null) || !CurrentBag.CanLoot(site))
                return true;

            if (session.Online)
            {
                if (session.Alarms?[site] == true || session.CrewTask != null)
                    return true;
                session.Request("loot", site);
                hostages?.NotifyRobberyStarted(site);
            }
            else if (soloLootSite != site)
            {
                soloLootSite = site;
                soloLootProgress = 0.01f;
                hostages?.NotifyRobberyStarted(site);
                GestureAt(HarborCharacter.Gesture.Reach, CostaRobberies.PickupTarget(site));
                ShowWorldNotice(L("Stay near the display until the loot is collected.",
                    "Fique perto da vitrine até concluir a coleta."));
            }
            return true;
        }

        private void SellLoot(int item)
        {
            if (session.Online)
                session.Request("sell", item);
            else
            {
                int previousCash = jobs.Credits;
                jobs.SellLoot(item);
                if (jobs.Credits > previousCash)
                {
                    GestureAt(HarborCharacter.Gesture.Reach);
                    effects.Play(Cue.Sale);
                }
            }
        }

        private int PrecoDaArmaria(int precoBase) => session.Online ? precoBase : ShopPrice(precoBase);
        private bool ConfirmacaoDaArmaria(int index) =>
            CompraAguardando(CompraImportante.Loja, index, 0, false, PrecoDaArmaria(CostaJobs.WeaponPrices[index]));

        private bool BuyWeapon(int index)
        {
            if (index < 0 || index >= CostaJobs.WeaponPrices.Length || arsenal.Owned(index) || session.Online && IsPolice)
                return false;
            int preco = PrecoDaArmaria(CostaJobs.WeaponPrices[index]);
            if (CurrentCash >= preco && !ConfirmarCompraImportante(CompraImportante.Loja, index, 0, false, preco))
            {
                ShowWorldNotice(L($"Select Buy again to confirm ${preco:N0}.", $"Selecione Comprar de novo para confirmar ${preco:N0}."));
                return false;
            }
            if (!session.Online)
            {
                if (!jobs.BuyWeapon(index, ShopPrice))
                    return false;
                effects.Play(Cue.Purchase);
                return true;
            }
            if (!IsPolice && !arsenal.Owned(index) && session.Cash >= CostaJobs.WeaponPrices[index])
            {
                pendingBuy = index;
                session.Request("buy", index);
            }
            return false;
        }

        private int EstacaoFMNaPausa() => radio != null && worldReady && enteredRun &&
            inMenu && pauseMenu && !trocandoSlot && !pausedForFocus && !aplicativoSuspenso && IsSinglePlayer &&
            CampanhaPrincipalPausada && car != null && !vehicleMotion.Active && secondPlayer == null &&
            !FreteAtivo && !tutorialDaBalsaAtivo && !CenaLocalIsolada ? radio.Station : -1;

        private void SintonizarFMNaPausa(int direcao)
        {
            if (EstacaoFMNaPausa() < 0 || direcao is not (-1 or 0 or 1)) return;
            if(direcao==0)radio.AlternarEnergia(tocarAgora:false);
            else radio.CycleStation(direcao,tocarAgora:false);
        }

        private void StopPursuit()
        {
            LimparCobertura();
            if (cityMap != null)
                cityMap.PoliceSearchCenter = null;
            wantedLevel = 0;
            recoveryMissionStar = false;
            arrestProgress = 0;
            pursuit = false;
            policeSystem?.ResetAll();
        }

        private bool TryUseVehicle()
        {
            if (vehicleMotion.Active)
                return false;
            if (car != null)
            {
                if (session.ChaosRule == CostaChaosRule.BouncyCars && car.Root.position.y > .14f)
                    return true;
                int preferredSide = session.Online && session.Local?.seatIndex == 1 ? 1 : -1;
                if (EscolherSaidaDoCarro(preferredSide, out int side, out Vector3 exit))
                {
                    if (session.Online)
                    {
                        session.ExitVehicle(side);
                        return true;
                    }

                    CostaVehicle leaving = car;
                    if (leaving == kombiDoFrete)
                        leaving.StopForBoarding();
                    car = null;
                    player.enabled = false;
                    player.transform.position = exit;
                    ResetFootMotion();
                    grounded = true;
                    verticalSpeed = -2.3f;
                    vehicleMotion.Begin(leaving, false, side, exit, exit, leaving.Root.position,
                        leaving.Root.eulerAngles.y, CostaVehicleMotion.ExitTime);
                    ApplyVehiclePresentation();
                    return true;
                }
                blockedExitUntil = Time.unscaledTime + 2;
                return true;
            }

            if (!grounded || crouching || rollClock > 0
                || (!session.Online && jobs.NearbyProperty(player.transform.position) is int property
                    && property >= 0 && !jobs.Owned(property))
                || (!IsPolice && state != RunState.Escape && robberies.Nearby(player.transform.position) >= 0)
                || (harborJob && state == RunState.FindCargo && IsNear(HarborBlockout.Cargo, InteractionRadius))
                || UsingContractObjective()
                || (!session.Online && jobs.InProgress && !encounter.Active && jobs.Current.Mode != CostaJobs.Action.Drive
                    && CostaJobs.Near(player.transform.position, jobs.Current.Point, jobs.Current.Radius)))
            {
                return false;
            }

            CostaVehicle nearby = NearbyVehicle();
            if (nearby == null)
                return false;

            if (session.Online)
            {
                int indice = System.Array.IndexOf(cars, nearby);
                session.Request(CostaVehicle.IndiceDeTransito(indice) && !nearby.RetiradoDoFluxo ? "tomar" : "enter", indice);
                return true;
            }

            if (!nearby.RetiradoDoFluxo && traffic.ReservarCondutor(nearby))
            {
                carrosDestravadosSessao.Add(nearby);
                carroEmRetirada = nearby;
                inicioDaRetirada = player.transform.position;
                tempoDaRetirada = 0;
                motoristaRetirado ??= harbor.Person("Motorista", transform, nearby.Root.position, HarborBlockout.Mint);
                motoristaRetirado.Root.gameObject.SetActive(true);
                arsenal.SetVisible(false);
                return true;
            }
            if (PrecisaBypassVeicular(nearby, out int idxBypass, out bool luxoBypass))
            {
                if (!bypassVeicular.Ativo || carroEmBypass != nearby)
                {
                    carroEmBypass = nearby;
                    bypassVeicular.Iniciar(idxBypass, luxoBypass, carroDoJogador: false);
                }
                return true;
            }
            carrosDestravadosSessao.Add(nearby);
            return BeginSoloBoarding(nearby);
        }

        private CostaVehicle carroEmRetirada;
        private HarborCharacter motoristaRetirado;
        private Vector3 inicioDaRetirada, quedaDoMotorista;
        private float tempoDaRetirada;

        private void EncerrarRetirada()
        {
            carroEmRetirada?.PoseDoor(-1, 0);
            carroEmRetirada = null;
            motoristaRetirado?.Root.gameObject.SetActive(false);
        }

        private bool AtualizarRetirada()
        {
            var alvo = carroEmRetirada;
            if (alvo == null) return false;
            if (session.Online || session.Hosting || session.Connecting || !alvo.RetiradoDoFluxo ||
                !alvo.Root.gameObject.activeSelf || alvo.Wrecked)
            {
                EncerrarRetirada();
                ApplyVehiclePresentation();
                return false;
            }

            float anterior = tempoDaRetirada;
            float t = tempoDaRetirada += Mathf.Min(.1f, Time.deltaTime);
            Transform corpo = motoristaRetirado.Root;
            if (anterior < 1.7f)
            {
                Transform raiz = alvo.Root;
                Vector3 janela = raiz.TransformPoint(-.93f, 1.13f, 0);
                Vector3 pe = raiz.position - raiz.right * 1.54f;
                playerModel.position = Vector3.Lerp(inicioDaRetirada, pe, Mathf.Clamp01(t / .4f));
                playerModel.rotation = Quaternion.LookRotation(raiz.right);
                playerBody.Animate(t < .4f ? HarborCharacter.Motion.Walk : HarborCharacter.Motion.Idle);
                if (t < .82f)
                    playerBody.PlayGesture(HarborCharacter.Gesture.Reach, Mathf.InverseLerp(.35f, .82f, t), janela);
                else
                    playerBody.PlayGesture(HarborCharacter.Gesture.OpenDoor, Mathf.InverseLerp(.82f, 1.65f, t),
                        alvo.DoorHandle(-1) ?? janela);
                if (anterior < CostaVehicleMotion.Quebra && t >= CostaVehicleMotion.Quebra)
                {
                    alvo.QuebrarJanelaDoCondutor(effects);
                    foreach (var pessoa in CostaNpcReactions.Active)
                        if (pessoa != null && (pessoa.transform.position - pe).sqrMagnitude < 144f)
                            pessoa.ApplyThreat(.48f, false, pe);
                }
                if (anterior < .9f && t >= .9f) effects.PlayAt(Cue.DoorOpen, pe, .55f);
                alvo.PoseDoor(-1, Mathf.InverseLerp(.87f, 1.21f, t));
                float puxao = Mathf.InverseLerp(1.16f, 1.68f, t);
                quedaDoMotorista = pe - raiz.right * .86f - raiz.forward * 1.1f;
                corpo.SetPositionAndRotation(Vector3.Lerp(alvo.RaizOcupante(0), quedaDoMotorista, puxao),
                    raiz.rotation * Quaternion.Euler(0, -90f * puxao, 0));
                if (puxao == 0) motoristaRetirado.PosaAoVolante(alvo);
                else motoristaRetirado.Animate(HarborCharacter.Motion.Roll, 1f, puxao * .55f);
                if (t < 1.7f) return true;
                effects.PlayAt(Cue.Land, quedaDoMotorista, .4f);
                StartPursuit(.8f);
                playerModel.localPosition = Vector3.zero;
                if (!BeginSoloBoarding(alvo, portaAberta: true))
                {
                    alvo.PoseDoor(-1, 0);
                    ApplyVehiclePresentation();
                }
                return true;
            }

            float levantar = Mathf.InverseLerp(1.7f, 2.45f, t);
            if (levantar < 1f)
                motoristaRetirado.Animate(HarborCharacter.Motion.Roll, 1f, .55f + .45f * levantar);
            else
            {
                Vector3 passo = corpo.forward * (3.6f * (t - anterior));
                bool livre = !Physics.SphereCast(corpo.position + Vector3.up, .28f, corpo.forward, out _,
                    passo.magnitude + .1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                if (livre) corpo.position += passo;
                else corpo.Rotate(0, 90, 0);
                motoristaRetirado.Animate(HarborCharacter.Motion.Run);
            }
            if (t >= 6f) EncerrarRetirada();
            return false;
        }

        private bool BeginSoloBoarding(CostaVehicle vehicle, bool portaAberta = false)
        {
            if (VeiculoOcupadoPelaDupla(vehicle) || vehicle.Wrecked || vehicle.FuelBurning) return false;
            Vector3 start = player.transform.position;
            if (!vehicle.TryBoard(start, vehicle.Root.position, vehicle.Root.rotation, out int side, out Vector3 step))
                return false;

            vehicle.StopForBoarding();
            EnterVehicle(vehicle);
            player.transform.position = vehicle.Root.position;
            vehicleMotion.Begin(vehicle, true, side, start, step, vehicle.Root.position,
                vehicle.Root.eulerAngles.y, CostaVehicleMotion.EnterTime, portaAberta: portaAberta && side == -1);
            ApplyVehiclePresentation();
            return true;
        }

        private void ApplyVehiclePresentation()
        {
            player.enabled = car == null && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando;
            playerModel.localPosition = Vector3.zero;
            playerModel.gameObject.SetActive(vehicleMotion.Active ? !OcultarOcupante : car == null || car.IsBike);
            arsenal.SetVisible(car == null && !vehicleMotion.Active && !EstouNaLancha && !Mergulhando && session?.UsesChaosRounds != true);
            if (vehicleMotion.Active) vehicleMotion.Sample(playerBody, exibirCorpo: false);
        }

        private void LateUpdate()
        {
            if(!EstouNaLancha||aplicativoSuspenso||trocandoSlot||worldLoading||!worldReady)
                vistaDaMarina.Limpar();
            AtualizarEsteirasDaMarina();
            if(treinoDoCanal.Ativo&&!ContextoDoCanal)EncerrarCanal();
            AtualizarBalizaGpsPessoal();
            if (lanternaDeBolsoLigada) AtualizarLanternaDeBolso();
            PosicionarPassageiroDoMototaxi();
            AtualizarAvariasDoHud();
            if (bandejaDoMorro.Ativa) ApresentarBandeja();
            if (guardaChuvaComunitario.Emprestado) AtualizarGuardaChuva();
            AtualizarSuportesDosGuardaChuvas();
            AtualizarCameraDoTituloXbox();
            AtualizarLimpezaDeAssets();
            using var perfil = PerfilLateUpdate22.Auto();
            if (copaDaMare != null) return;
            if (photoActive) condutorDoQuadro = null;
            else AtualizarReflexoDaLanterna(cityNight, worldWeather.Wet);
            var vista = followCamera != null ? followCamera.transform : null;
            var vista2 = secondCamera != null && secondCamera.isActiveAndEnabled ? secondCamera.transform : null;
            bool contato = menu != null && worldReady && !inMenu && !aplicativoSuspenso && !trocandoSlot &&
                !worldLoadFailed && !blockingWorldLoad && !TransicaoDaSala;
            bool contatoLeve = menu == null || menu.GraphicsPreset < 2 || menu.PressaoGrafica != 0 ||
                menu.MemoriaPressionada || vista2 != null;
            sombrasContato.Atualizar(transform, car == null && grounded && !EstouNaLancha && !Mergulhando ? playerBody : null,
                car, contato && !vehicleMotion.Active, contatoLeve, vista, vista2);
            sombrasContatoP2.Atualizar(transform,
                carroP2 == null && secondPlayer != null && secondPlayer.isGrounded ? secondBody : null,
                carroP2 != car ? carroP2 : null, contato && vista2 != null, true, vista2, vista);
            if (worldReady)
            {
                AtualizarApresentacaoDosImpulsos();
                city.MostrarRampasDeSalto(session?.UsesChaosRounds != true);
                prisao?.ModoDaSala(session?.Online == true);
            }
            harbor?.LotesDePostes?.Desenhar(worldReady && !worldLoadFailed && !aplicativoSuspenso);
            AtualizarPtt();
            AtualizarVozFrete();
            if (TransicaoDaSala)
            {
                SilenciarAmbiencia();
                menu?.SuspenderFotografia(secondPlayer != null);
                menu?.InterromperMedicaoEmAndamento();
                return;
            }
            if (worldLoadFailed || trocandoSlot)
            {
                SilenciarAmbiencia();
                menu?.SuspenderFotografia(secondPlayer != null);
                return;
            }
            if (worldReady && !blockingWorldLoad && !aplicativoSuspenso && !trocandoSlot)
            {
                using var perfilExterior = PerfilExterior22.Auto();
                harbor.AtualizarExterior(followCamera, secondCamera, menu.AdaptiveWorldTier, menu.MemoriaPressionada, menu.AlcanceDosDetalhes);
            }
            if (FalhaDaCampanhaAtiva)
            {
                menu?.SuspenderFotografia(secondPlayer != null);
                menu?.InterromperMedicaoEmAndamento();
                SilenciarAmbiencia();
                return;
            }
            if (worldReady && CampaignShowcaseActive && cinematics?.Active != true && !photoActive && !aimingPose && car == null)
                TickCampaignShowcase();
            onlinePanel?.AtualizarVitrine(inMenu && menu.OnlinePage && !blockingWorldLoad,
                menu.MemoriaPressionada, menu.ReduzirMovimento);
            if (photoActive)
            {
                menu?.InterromperMedicaoEmAndamento();
                SilenciarAmbiencia();
                haptics.Stop();
                hapticsP2.Stop();
                hud?.HideMeters();
                effects?.UpdateCriticalHealth(-1);
                urbanAudio?.SetCriticalHealth(0f);
                menu.PrepararFotografia(2, false);
                menu.UpdateMotionBlur(false);
                menu.UpdateFocus(photoDepthOfField, photoPivot, photoAperture);
                return;
            }
            if (worldReady && !inMenu && shownCompletion != jobs.CompletionSerial)
            {
                shownCompletion = jobs.CompletionSerial;
                if (!session.Online)
                    progression.Award(160);
                var (titulo, etapas, segundos, premio) = jobs.UltimoContrato;
                transitions.Begin(L("Mission complete", "Missão concluída"), 4.2f, .19f,
                    L($"{titulo}\n{etapas} stages  ·  {segundos}s  ·  +{Money(premio)}",
                        $"{titulo}\n{etapas} etapas  ·  {segundos}s  ·  +{Money(premio)}"));
            }
            bool quiet = !worldReady || inMenu || worldLoading || pausedForFocus || deathScreen.BlocksGameplay ||
                overlay != FieldOverlay.None || state == RunState.Delivered || state == RunState.Caught;
            bool closeShot = cinematics?.Active == true || EmCenaDoCais;
            bool online = session?.Online == true;
            bool suspenderSirenes = aplicativoSuspenso || pausedForFocus || inMenu || !Application.isFocused;
            // A réplica aplica as viaturas antes de LateUpdate. Não abrir a
            // sirene distante no quadro em que o áudio ainda se rearma.
            bool retomandoSirenes = policeSystem?.DefinirSirenesSuspensas(suspenderSirenes) == true;
            if (!CenaLocalIsolada && !quiet && !closeShot && !online && football == null && minigames?.BlocksWorld != true)
            {
                UpdatePursuit();
                if (FalhaDaCampanhaAtiva)
                {
                    radio?.AjustarVolume(0f);
                    menu?.SuspenderFotografia(secondPlayer != null);
                    menu?.InterromperMedicaoEmAndamento();
                    return;
                }
                quiet = deathScreen.BlocksGameplay || state is RunState.Delivered or RunState.Caught;
            }
            else if (!online && pursuit && Time.deltaTime > 0f)
                policeSystem?.PausarBusca(Time.deltaTime);
            CostaNpcReactions.ApresentarRespostas();
            if (idAcenoAtivo != 0) ApresentarAcenoDaRua();
            int heat = session?.Online == true ? session.Local.wantedLevel : wantedLevel;
            if (cityMap != null)
            {
                var fase = online ? session.Local.procuraFase : policeSystem?.Fase ?? FaseProcura.Nenhuma;
                cityMap.RefugioDaBusca = heat > 0 && (fase is FaseProcura.Busca or FaseProcura.Refugio) &&
                    (!online || heat > (session.Bag.Count > 0 ? 1 : 0))
                    ? CostaRefugios.MaisProximo(player.transform.position) : null;
                if (online)
                    cityMap.PoliceSearchCenter = null;
            }
            float danger = session?.Online == true ? Mathf.Max(session.Local.arrestProgress, session.Local.arrestThreat)
                : Mathf.Max(arrestProgress, pursuit ? .30f : 0);
            if (AberturaAtiva) AtualizarSomDaAbertura(!quiet);
            bool fala = closeShot || overlay == FieldOverlay.Campaign || AudioDePrimeiroPlano;
            AtualizarPerseguicaoDaHistoria(!quiet && !closeShot && !aplicativoSuspenso &&
                football == null && minigames?.BlocksWorld != true && !session.UsesChaosRounds, heat, fala);
            ganhoDeFundo = CostaAudioMix.PriorizarFala(fala, Time.unscaledDeltaTime,
                closeShot || overlay == FieldOverlay.Campaign || vozFrete?.Falando == true ||
                vivoxVoice?.FalandoAgora == true);
            bool gameplay = !quiet && !aplicativoSuspenso;
            bool radioEmUso = gameplay && Application.isFocused && !closeShot && car != null &&
                football == null && minigames?.BlocksWorld != true;
            FaseProcura faseTrilha = online ? session.Local.procuraFase : policeSystem?.Fase ?? FaseProcura.Nenhuma;
            bool furtivoTrilha = car == null && (crouching || posturaTatica.Estado == EstadoPosturaTatica.DeitadoProne ||
                !online && stealthHeist?.ContextoDeEntrada == true);
            bool combateTrilha = encounter?.Combat == true || score.CombatBlend > 0.15f;
            bool assaltoTrilha = UsandoPlanoSolo || empireSystem?.ActiveRaidScheme >= 0 || (TemContratoEmergenteAtivo && heat > 0);
            bool velocidadeTrilha = (car != null && car.Speed >= 37.5f) || RachaEmCurso || CorridaCriada23Ativa;
            bool trilhaAtiva = menu.TrilhaDinamica;
            bool radioTocando = radioEmUso && radio?.Station > 0;
            score.AtualizarDinamica(
                new EntradaTrilhaDinamica(
                    trilhaAtiva,
                    gameplay && !fala && football == null && minigames?.BlocksWorld != true,
                    furtivoTrilha,
                    heat,
                    faseTrilha,
                    combateTrilha,
                    assaltoTrilha,
                    velocidadeTrilha,
                    radioTocando,
                    deathScreen.BlocksGameplay || state == RunState.Caught,
                    Application.isMobilePlatform,
                    Time.unscaledDeltaTime),
                CostaAudioMix.GanhoLocalDaMusica);
            radio?.AjustarVolume(radioEmUso ? ganhoDeFundo : 0f, score.FatorAbafamentoRadio);
            score.Update(CostaAudioMix.GanhoLocalDaMusica,
                inMenu && !pauseMenu && !worldLoading && !aplicativoSuspenso && !pausedForFocus && Application.isFocused,
                gameplay, encounter?.Combat == true);
            bool medirGameplay = gameplay && !closeShot && !blockingWorldLoad && !worldLoadFailed && !trocandoSlot &&
                Time.timeScale > 0f && football == null && minigames?.BlocksWorld != true &&
                !entradaP1Suspensa && !entradaP2Suspensa;
            menu.UpdateAdaptiveResolution(gameplay, session, medirGameplay, player, worldWeather.Rain, cityNight, heat,
                car, city?.Interiors, secondPlayer, carroP2);
            if (!quiet && !closeShot && secondPlayer == null && football == null && minigames?.BlocksWorld != true &&
                !session.UsesChaosRounds && (!online || session.Local.playing))
            {
                bool combat = heat > 0 || danger > 0 || aimingPose || !online && encounter.Combat;
                bool dirige = car != null && (!online || session.Local.seatIndex == 0);
                float velocidade = EstouNaLancha ? Mathf.Abs(Lancha.velocidade) : dirige ? car.Speed : -1f;
                hud.UpdateMeters(velocidade, stamina / MaxStamina,
                    online ? CostaEncounter.VidaNoHud(session.Local.health, CostaEncounter.VidaPadrao)
                        : CostaEncounter.VidaNoHud(encounter.Health, encounter.MaximumHealth), IsPolice ? session.Local.armor : -1,
                    menu.HudMode, combat, CostaTouch.Available, menu.Velocimetro,
                    dirige&&!car.NitroActive?CostaControlesHud.LimiteDePasseioKmh(LimiteDoPasseioP1):0);
            }
            else
                hud?.HideMeters();
            bool gameplayHaptics = !quiet && !closeShot && Application.isFocused && Time.timeScale > 0 &&
                football == null && minigames?.BlocksWorld != true && (!online || session.Local.playing);
            menu.PrepararFotografia(!Application.isFocused || aplicativoSuspenso ? 3 : closeShot ? 1 :
                quiet ? 3 : 0, secondPlayer != null, cinematics?.CorteFotografico == true);
            menu.UpdateMotionBlur(gameplayHaptics && secondPlayer == null && !menu.ReduzirMovimento);
            if (gameplayHaptics)
            {
                float motor = EstouNaLancha ? Mathf.InverseLerp(.4f, 8f, Mathf.Abs(Lancha.velocidade)) :
                    CanUseDrivingControls ? Mathf.Clamp01(.28f * Mathf.Abs(engineThrottle) + .72f * car.Speed / car.TopSpeed) : 0f;
                haptics.Update(gamepad ? promptGamepad : null, online ? session.Local.health : encounter.Health,
                    menu.IntensidadeVibracao, motor * menu.GanhoVibracaoMotor, EstouNaLancha,
                    menu.VibracaoAderencia && CanUseDrivingControls
                        ? Mathf.InverseLerp(2f, 13f, Mathf.Abs(car.Slip)) * Mathf.InverseLerp(4f, 13f, car.Speed)
                            * menu.GanhoVibracaoPiso : 0f,
                    allowMobile: CostaTouch.Available, ganhoDeImpacto: menu.GanhoVibracaoChoque);
            }
            else
            {
                haptics.Stop();
                hapticsP2.Stop();
            }
            menu.UpdateFocus(cinematics?.FocusActive == true, cinematics?.FocoDoPlano ?? Vector3.zero);
            if (!worldReady)
                return;
            if (menu.MemoriaPressionada) remotes?.ReduzirReserva();
            bool showCriticalHealth = !quiet && !closeShot && football == null &&
                minigames?.BlocksWorld != true && !session.UsesChaosRounds && (!online || session.Local.playing);
            effects.UpdateCriticalHealth(showCriticalHealth ? (online ? session.Local.health : encounter.Health) : -1);
            urbanAudio.SetCriticalHealth(effects.CriticalHealth);
            if (Application.isMobilePlatform)
                effects.SetMobileParticleTier(menu.MobileParticleTier);
            if (inMenu || closeShot || deathScreen.BlocksGameplay || football != null)
                transitions.ResetDiscovery(player.transform.position);
            else if (!quiet && !session.UsesChaosRounds && minigames?.BlocksWorld != true &&
                (!session.Online || session.Local.playing) && transitions.ObserveRegion(player.transform.position))
                effects.Play(Cue.Discovery, .34f);
            foreach (CostaVehicle vehicle in cars)
                vehicle.CloseIdleDoors();
            bool driving = !inMenu && overlay == FieldOverlay.None && !pausedForFocus && !vehicleMotion.Active && !deathScreen.BlocksGameplay
                && state != RunState.Caught && state != RunState.Delivered;
            Vector3 listenerArea = car != null ? car.Root.position : player.transform.position;
            float alturaOuvido = car != null ? 1.28f : crouching ? .96f : 1.55f;
            effects?.DefinirAudioEspacialReduzido(menu.MemoriaPressionada || secondCamera != null);
            effects.UpdateWorldAudio((!inMenu || pauseMenu) && !pausedForFocus, listenerArea + Vector3.up * alturaOuvido);
            CostaVehicle veiculoSonoro = driving && !aplicativoSuspenso && !worldLoading ? car : null;
            if(driving&&!aplicativoSuspenso&&!worldLoading&&EstouNaLancha)
                effects.DriveBoat(usandoJet?modeloDoJet:modeloDaLancha,Lancha.velocidade,usandoJet);
            else effects.Drive(veiculoSonoro,veiculoSonoro!=null?engineThrottle:0f,
                veiculoSonoro!=null?urbanAudio.AmostraDeMotor(veiculoSonoro):null,
                veiculoSonoro?.NitroActive==true,veiculoSonoro?.Drifting==true);
            if (veiculoSonoro != null && effects.EngateNoQuadro && menu.GanhoVibracaoMotor > 0f)
                haptics.Play(CostaHaptics.Cue.DriveKick, .45f * menu.GanhoVibracaoMotor);
            float ambience = aplicativoSuspenso || inMenu && !pauseMenu || pausedForFocus ? 0 : quiet ? .31f : 1;
            bool palcoOcupado = NoiteDoMiranteAtiva || BandaAtual?.fase == CostaBanda.Fase.Tocando;
            sedeDaOrla?.AtualizarAmbiente(listenerArea, ambience > .65f && !fala && !palcoOcupado && heat < 3, ambience > 0f);
            urbanAudio.Update(listenerArea, ambience, cityNight, worldWeather.Rain, atmosphere.AbrigoDaChuva, heat, car,
                ambience > .05f && heat > 0 ? NearbyPoliceVehicle(listenerArea) : null,
                score.CombatBlend, fala, palcoOcupado,
                suspenderSirenes || retomandoSirenes || policeSystem?.TemSireneAtiva == true);
            harbor.Damage.Animate();
            // A captura e a sua projeção no material só pertencem a uma vista.
            // Na dupla mantenha o reflexo estático, sem mostrar a perspectiva do P1 ao P2.
            harbor.Mirrors.Tick(menu.GraphicsPreset, menu.MirrorQualityEfetiva,
                !quiet && cinematics?.Active != true && secondCamera == null, car,
                sobPressao: menu.AdiarPreviaDoSave);
            planarRoadReflection?.Tick(followCamera, Mathf.Max(worldWeather.Wet, worldWeather.Rain),
                menu.GraphicsPreset, quiet || inMenu || cinematics?.Active == true || secondCamera != null ||
                menu.PressaoGrafica >= 2 || menu.AdiarPreviaDoSave);
        }

        private float ganhoDeFundo = 1f;
        private bool AudioDePrimeiroPlano => cinematics?.Active == true || effects?.AlertaSonoroAtivo == true ||
            vozFrete?.Falando == true || vivoxVoice?.FalandoAgora == true;

        private void SilenciarAmbiencia()
        {
            radio?.AjustarVolume(0f);
            score?.PausarStems();
            audioDirector?.CancelarPttPendente();
            policeSystem?.DefinirSirenesSuspensas(true);
            effects?.PararVeiculo();
            sedeDaOrla?.AtualizarAmbiente(Vector3.zero, false, false);
            urbanAudio?.Silenciar();
            city?.Interiors?.SilenciarAmbiencia();
            effects?.UpdateWorldAudio(false, Vector3.zero);
        }

        private Vector3? NearbyPoliceVehicle(Vector3 observer)
        {
            if (!session.Online)
                return null;
            Vector3? result = null;
            float range = 130 * 130;
            foreach (CostaSession.Avatar avatar in session.Players)
            {
                if (avatar.id == session.Local.id || !avatar.playing || !avatar.police
                    || avatar.vehicle < 0 || avatar.vehicle >= cars.Length)
                    continue;
                Vector3 position = cars[avatar.vehicle].Root.position + Vector3.up * 1.37f;
                float distance = (position - observer).sqrMagnitude;
                if (distance < range)
                {
                    range = distance;
                    result = position;
                }
            }
            return result;
        }

        private void EnterVehicle(CostaVehicle vehicle)
        {
            if (sentadoNoLargo) LevantarDoBancoDasVelas();
            LimparCobertura();
            miraAlternada = false;
            soloParkourCity = -1;
            aimingPose = false;
            car = vehicle;
            ResetFootMotion();
            player.enabled = false;
            playerModel.gameObject.SetActive(car.IsBike);
            arsenal.SetVisible(false);
        }

        private void MostrarOcupante(int lugar)
        {
            bool dentro = OcultarOcupante;
            if (playerModel.gameObject.activeSelf == dentro)
                playerModel.gameObject.SetActive(!dentro);
            if (dentro) return;
            // Apenas a raiz visual, nunca o controller nem o estado enviado à rede.
            playerModel.SetPositionAndRotation(car.RaizOcupante(lugar), lugar >= 2 ? car.Root.rotation : car.RotacaoCabine);
            if (lugar == 0) playerBody.PosaAoVolante(car);
            else if (lugar == 1) playerBody.Passageiro(car);
            else playerBody.Animate(HarborCharacter.Motion.Idle);
        }

        private float proximaFaiscaDoGrau, proximaFumacaPneu;
        private bool carroEmSaltoAntes;

        private void PositionBikeRider(int lugar)
        {
            if (lugar == 0 && car.GrauVisual >= 19f && car.Speed >= 6f && Time.unscaledTime >= proximaFaiscaDoGrau)
            {
                proximaFaiscaDoGrau = Time.unscaledTime + (Application.isMobilePlatform ? .09f : .055f);
                float intensidade = Mathf.InverseLerp(19f, 30f, car.GrauVisual);
                Vector3 rabeta = car.Root.position - car.Root.forward * 1.02f + Vector3.up * .12f;
                effects.FaiscasDeContato(rabeta, -car.Root.forward, Mathf.Max(.35f, intensidade));
                if (!menu.ReduzirMovimento && menu.GanhoVibracaoMotor > 0f)
                    haptics?.Play(CostaHaptics.Cue.VehicleImpact, .14f * menu.GanhoVibracaoMotor);
            }
            var poseDaMoto=car.PoseOcupanteDaMoto(lugar);
            playerModel.SetPositionAndRotation(poseDaMoto.Posicao,poseDaMoto.Rotacao);
            if (lugar > 0) playerBody.Ride(); else playerBody.PosaAoVolante(car);
        }

        private CostaVehicle NearbyVehicle()
        {
            CostaVehicle result = null;
            Vector3? posicaoDoJogador = null;
            float distance = 3.25f * 3.25f;
            for (int i = 0; i < cars.Length; i++)
            {
                CostaVehicle candidate = cars[i];
                if (VeiculoOcupadoPelaDupla(candidate) || candidate == RebocadoGuinchoRealSolo) continue;
                bool fluxoOnline = session.Online && CostaVehicle.IndiceDeTransito(i) && !candidate.RetiradoDoFluxo;
                if (fluxoOnline)
                {
                    if (!candidate.Root.gameObject.activeSelf || session.UsesChaosRounds || session.Local.police ||
                        candidate.Speed >= 2.2f) continue;
                }
                else if (session.Online && !session.CarRelevant(i))
                    continue;
                if (candidate.Wrecked || candidate.FuelBurning || candidate == RebocadoGuinchoRealSolo ||
                    session.GuinchoRealRecebido is { f: 2 } reboque && reboque.t == i)
                    continue;
                if (!session.Online && encounter.Active && encounter.ReservesVehicle(i))
                    continue;
                if (candidate.Speed >= 3f)
                    continue;
                Vector3 origem = posicaoDoJogador ??= player.transform.position;
                Transform raiz = candidate.Root;
                Vector3 ponto = raiz.position;
                float separation = (ponto - origem).sqrMagnitude;
                if (!(separation <= distance) || fluxoOnline && Vector3.Dot(origem - ponto, raiz.right) >= 0f)
                    continue;
                if (!Physics.Linecast(origem + Vector3.up * 0.8f, ponto + Vector3.up * 0.8f,
                    out RaycastHit obstruction, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                    candidate.OwnsCollider(obstruction.collider))
                {
                    distance = separation;
                    result = candidate;
                }
            }
            if (IsSinglePlayer && !session.Hosting && !session.Connecting && secondPlayer == null && carroEmRetirada == null)
                result = traffic?.ProximoParaEmbarque(posicaoDoJogador ??= player.transform.position, distance) ?? result;
            return result;
        }

        private bool CanResume() => enteredRun && (state == RunState.FindCargo || state == RunState.Escape);

        private float ProgressoDeRecargaOnline()
        {
            if (armaDaRecargaExibida != arsenal.Slot)
                displayedReload = -1f;
            armaDaRecargaExibida = arsenal.Slot;
            float confirmado = session.Online && arsenal.HasFirearm && session.Local.equipped == arsenal.Slot
                ? session.Local.reloadProgress : -1f;
            displayedReload = confirmado < 0f || displayedReload < 0f ? confirmado : Mathf.Min(confirmado + .075f,
                Mathf.Max(confirmado, displayedReload + Time.unscaledDeltaTime / HarborArsenal.ShotRules(arsenal.Slot).reload));
            return displayedReload;
        }

        private void EquipWeapon(int index)
        {
            int previous = arsenal.Slot;
            arsenal.Select(index);
            if (previous != arsenal.Slot)
            {
                effects.Play(Cue.Equip, 0.27f);
                if (session.Online)
                    QueueOnlineEquip();
            }
        }

        private void QueueOnlineEquip()
        {
            if (session.Local.playing)
                session.Equip(arsenal.Slot, ++equipSequence);
            else
                queuedEquip = arsenal.Slot;
        }

        private void CycleWeapons()
        {
            int previous = arsenal.Slot;
            if (weaponSlots[0].WasPressedThisFrame())
            {
                arsenal.Select(arsenal.Slot == 0 ? -1 : 0);
            }
            else if (weaponSlots[1].WasPressedThisFrame())
            {
                if (arsenal.Heavy >= 1)
                    arsenal.Select(arsenal.Slot == arsenal.Heavy ? -1 : arsenal.Heavy);
            }
            else if (weaponSlots[2].WasPressedThisFrame())
            {
                arsenal.Select(arsenal.Slot == HarborArsenal.Knife ? -1 : HarborArsenal.Knife);
            }
            else if (holsterKey.WasPressedThisFrame() || touch.Pressed(TouchControl.Holster) ||
                ApertouAtalhoFixoP1(Key.Digit0))
            {
                arsenal.Select(-1);
            }
            else if (Pressed(nextWeapon, TouchControl.Swap))
            {
                arsenal.Cycle(1);
            }
            else if (previousWeapon.WasPressedThisFrame() && Gamepad.current?.leftShoulder.wasPressedThisFrame != true)
            {
                arsenal.Cycle(-1);
            }
            if (previous != arsenal.Slot)
            {
                effects.Play(Cue.Equip, 0.27f);
                if (session.Online)
                    QueueOnlineEquip();
            }
        }

        private void AtualizarVeiculoDaCamera()
        {
            if (ultimoVeiculoDaCamera == car)
                return;
            ultimoVeiculoDaCamera = car;
            ultimoQuadroViario = -1;
            viaria = default;
            vehicleLookUntil = olharCabineAte = 0f;
            olharCabine = Vector2.zero;
            manobra = default;
            reverseCameraBlend = vehicleLookUntil = 0f;
        }

        private void AcompanharVeiculo(bool controleManual)
        {
            AtualizarVeiculoDaCamera();
            float dt = Mathf.Min(Time.deltaTime, .10f);
            bool olharLivre = controleManual || Time.unscaledTime < vehicleLookUntil;
            manobra.LerMarcha(dt, car.SignedSpeed, olharLivre, menu.ReduzirMovimento);
            reverseCameraBlend = manobra.PesoDeRe;
            float curva = olharLivre ? 0f : AnteciparCurva(car.DirecaoAtual, car.SignedSpeed, reverseCameraBlend,
                1f, car.Slip);
            LerTrajetoria(dt, olharLivre, curva);
            if (secondPlayer == null)
                vehicleCurveLook = viaria.Curva;
            else
                vehicleCurveLook = Mathf.Lerp(vehicleCurveLook, curva * ConfortoViario, 1f - Mathf.Exp(-dt * 4.2f));
            if (olharLivre)
                return;

            // LerTrajetoria registra o rumo deste quadro mesmo nos cortes da câmera.
            float rumo = rumoViario + (manobra.Re ? 180f : 0f) + vehicleCurveLook;
            float inclinacao = Mathf.Lerp((car.IsBike ? 13f : 16f) - viaria.Horizonte, 23f, reverseCameraBlend);
            float erro = manobra.Arco(Mathf.DeltaAngle(yaw, rumo));
            float inercia = Mathf.InverseLerp(.6f, 6.5f, Mathf.Abs(erro));
            float passo = 1f - Mathf.Exp(-dt * 4.8f);
            // Cap angular speed when returning from manual look or changing direction.
            // Traction and speed cannot swing the user's camera by a large angle in one frame.
            yaw = Mathf.Repeat(yaw + Mathf.Clamp(erro * passo * inercia, -100f * dt, 100f * dt), 360f);
            pitch = Mathf.Lerp(pitch, inclinacao, 1f - Mathf.Exp(-dt * 3.8f));
        }

        private static float AnteciparCurva(float direcao, float velocidade, float re, float conforto, float derrapagem) =>
            Mathf.Sign(direcao) * Mathf.InverseLerp(.065f, 1f, Mathf.Abs(direcao)) *
                Mathf.SmoothStep(0f, 13f, Mathf.InverseLerp(3.5f, 20f, velocidade)) *
                Mathf.Lerp(1f, .50f, Mathf.InverseLerp(4f, 12f, derrapagem)) * (1f - re) * conforto;

        private static float AberturaDoVeiculo(float velocidade, float maxima) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.5f, Mathf.Max(18f, maxima * .85f), velocidade));

        private float aberturaDePerseguicao;
        private float motorPulsoEm;
        private float absPulsoEm;

        private void PulsarDisparo()
        {
            if (replayRecord != null && arsenal.HasFirearm)
            {
                replayShots++;
                if (replayHitThisShot) replayHits++;
                replayHitThisShot = false;
            }
            if (!Application.isMobilePlatform && arsenal.HasFirearm && arsenal.Slot != HarborArsenal.Knife &&
                followCamera != null && effects != null)
            {
                Transform cam = followCamera.transform;
                Vector3 direita = cam.right;
                Vector3 frente = cam.forward;
                Vector3 origemCapsula = cam.position + frente * 0.65f + direita * 0.18f - cam.up * 0.10f;
                Vector3 bocaCano = cam.position + frente * 0.95f + direita * 0.14f - cam.up * 0.08f;
                effects.EjetarCapsulaEFumaca(origemCapsula, direita, bocaCano, frente);
            }
            if (!arsenal.HasFirearm || menu.GanhoVibracaoDisparo <= 0f)
                return;
            float peso = arsenal.Slot switch { 1 => .92f, 4 => .85f, 3 => .66f, 2 => .37f, _ => .49f };
            haptics.Play(CostaHaptics.Cue.Shot, peso * menu.GanhoVibracaoDisparo);
        }

        private void PositionCamera(bool aiming, bool snap = false)
        {
            if (duoSystem.IsSwitching)
            {
                duoSystem.TickTransition(Time.unscaledDeltaTime, followCamera, jobs?.Account?.duo, effects);
                return;
            }
            if (Time.unscaledTime < hitstopUntil)
                Time.timeScale = CostaFeelConfig.HitStopEscala;
            else if (Time.timeScale != 1f && !inMenu && !juicePerseguicao.CamaraLentaAtiva)
                Time.timeScale = Time.unscaledTime < fimLentidaoDoMergulho &&
                    !session.Online && secondPlayer == null && !menu.ReduzirMovimento &&
                    overlay == FieldOverlay.None && !pausedForFocus && !deathScreen.BlocksGameplay &&
                    (Mathf.Approximately(Time.timeScale, .55f) ||
                     Mathf.Approximately(Time.timeScale, CostaFeelConfig.HitStopEscala))
                    ? .55f : 1f;
            afkActive = !session.Online && !inMenu && overlay == FieldOverlay.None && !deathScreen.BlocksGameplay
                && Time.unscaledTime - lastInputTime > 45f;
            float dt = Mathf.Min(Time.deltaTime, 0.10f);
            float quick = 1f - Mathf.Exp(-dt * 16f);
            bool driving = car != null && !vehicleMotion.Active;
            if (snap || !driving)
            {
                ultimoQuadroViario = -1;
                viaria = default;
                manobra = default;
                reverseCameraBlend = 0f;
            }
            bool cabine = UsaCameraDaCabine && !aiming && !manobra.Re && car.SignedSpeed >= -.6f;
            bool cameraLivre = driving && (aiming || Time.unscaledTime < vehicleLookUntil ||
                session.Online && session.Local?.seatIndex > 0);
            float velocidade = driving && !cameraLivre && car.SignedSpeed > 0f ? car.Speed : 0f;
            vehicleFrameSpeed = snap || !driving ? velocidade : Mathf.Lerp(vehicleFrameSpeed, velocidade, 1f - Mathf.Exp(-dt * 3.8f));
            float abertura = driving ? AberturaDoVeiculo(vehicleFrameSpeed, car.TopSpeed) : 0f;
            int nivelDaBusca = session.Online ? session.Local?.wantedLevel ?? 0 : wantedLevel;
            bool emprestarLente = driving && !cameraLivre && CanUseDrivingControls && !cabine &&
                !CabineEmUso && car.SignedSpeed > 0f && secondPlayer == null && !photoActive;
            float cinema = emprestarLente ? CostaPerseguicaoCinema.AlvoDaLente(velocidade, menu.LenteDePerseguicao,
                nivelDaBusca > 0, tomDaPerseguicao) : 0f;
            aberturaDePerseguicao = snap || !emprestarLente || menu.LenteDePerseguicao <= 0f ? 0f :
                Mathf.Lerp(aberturaDePerseguicao, cinema, 1f - Mathf.Exp(-dt * (cinema > aberturaDePerseguicao ? 3f : 7f)));
            CostaVehicle cameraVehicle = car ?? vehicleMotion.Vehicle;
            var assinatura = AssinaturaDaCamera(cameraVehicle);
            float giro = driving && !cameraLivre
                ? Mathf.Clamp(-car.DirecaoAtual * car.Slip * assinatura.Inclinacao, -.76f, .76f) * ConfortoViario : 0f;
            vehicleCameraRoll = snap || !driving || menu.ReduzirMovimento ? 0f :
                Mathf.Lerp(vehicleCameraRoll, giro, 1f - Mathf.Exp(-dt * 5f));
            float recuo = snap || driving && !aiming ? 0f : arsenal.RecuoDeCamera;
            float pitchDaMira = Mathf.Clamp(pitch - recuo, -25f, 55f);
            Quaternion rotation = Quaternion.Euler(pitchDaMira, yaw, vehicleCameraRoll);
            if (!snap && aiming && menu.MetaPraticaDeQuadros <= 33)
            {
                Quaternion anterior = followCamera.transform.rotation;
                if (Quaternion.Angle(anterior, rotation) <= 12f)
                    rotation = Quaternion.Slerp(anterior, rotation, 1f - Mathf.Exp(-55f * dt));
            }
            float drivingBlend = vehicleMotion.Active
                ? CostaCameraViaria.Travessia(vehicleMotion.Entering, vehicleMotion.Progress)
                : driving ? 1f : 0f;
            Vector3 focus = FocoDaPassagem(snap, cabine, aiming, dt, drivingBlend, ref rotation);
            vehicleCameraBlend = snap || vehicleMotion.Active ? drivingBlend : Mathf.Lerp(vehicleCameraBlend,
                drivingBlend, 1f - Mathf.Exp(-dt * 8f));
            bool rolling = !driving && rollClock > 0;
            bool sliding = !driving && Sliding;
            bool emProne = !driving && !rolling && !sliding && posturaTatica.Estado == EstadoPosturaTatica.DeitadoProne;
            float height = sliding ? .72f : rolling ? 1.03f : emProne ? 0.58f : crouching ? 0.97f : AlturaEmPe;
            height = Mathf.Lerp(height, assinatura.Altura, vehicleCameraBlend);
            float air = driving && (session?.ChaosRule == CostaChaosRule.BouncyCars || session?.UsesChaosRounds == true)
                ? Mathf.Clamp01(car.Root.position.y / 1.5f) : 0f;
            height += air * .46f;
            if (!driving && !rolling && !sliding && !vehicleMotion.Active && !menu.ReduzirMovimento)
                height += grounded ? -0.12f * landingSeverity * Mathf.Clamp01(landing / landingDuration)
                    : Mathf.Clamp(verticalSpeed * 0.034f, -0.30f, session?.ChaosRule == CostaChaosRule.LowGravity ? .27f : .17f);
            cameraHeight = snap ? height : Mathf.Lerp(cameraHeight, height, quick);
            float perspectiveBlend = 1f - Mathf.Exp(-dt * (aiming ? 17f : 13f));
            cameraAim = snap ? (aiming ? 1f : 0f) : Mathf.Lerp(cameraAim, aiming ? 1f : 0f, perspectiveBlend);
            float transition = Mathf.Max(4f * cameraAim * (1f - cameraAim),
                4f * vehicleCameraBlend * (1f - vehicleCameraBlend));
            perspectiveExposure = snap ? 0f : Mathf.Max(transition, 4f * imersaoCabine * (1f - imersaoCabine));
            shoulder = snap ? shoulderSide : Mathf.Lerp(shoulder, shoulderSide, 1f - Mathf.Exp(-dt * 19f));
            float nivel = cameraAPe.Nivelar(focus.y, !driving && !vehicleMotion.Active && grounded,
                dt, snap || aiming || ParkourActive || rolling || sliding);
            Vector3 pivot = focus + Vector3.up * (cameraHeight + nivel);
            bool espiando = !driving && normalCobertura != Vector3.zero && aiming;
            float alvoEspiada = espiando ? 1f : 0f;
            pesoDaEspiada = snap ? alvoEspiada : CostaCameraAPe.Aproximar(pesoDaEspiada, alvoEspiada, 12f, dt);
            if (espiando)
                ultimaEspiada = EspiadaDaCamera(pivot);
            else if (snap || pesoDaEspiada <= .001f || normalCobertura == Vector3.zero)
                ultimaEspiada = Vector3.zero;
            if (pesoDaEspiada > .001f && ultimaEspiada != Vector3.zero)
                pivot += ultimaEspiada * pesoDaEspiada;
            EnquadrarAPe(pivot, rotation, driving || vehicleMotion.Active || aiming ||
                normalCobertura != Vector3.zero || rolling || sliding || ParkourActive || menu.ReduzirMovimento);
            Vector3 lead = driving ? car.Root.right * (cameraLivre ? 0f : vehicleCurveLook * .021f)
                : vehicleMotion.Active ? Vector3.zero : groundVelocity * (aiming ? 0.023f : 0.10f);
            lead += UpdateParkourCamera(dt, snap) * menu.BalancoCamera;
            if (!driving && !vehicleMotion.Active)
                lead = menu.ReduzirMovimento ? Vector3.zero : Vector3.ClampMagnitude(lead, aiming ? .18f : .84f);
            if (snap)
                cameraLead = cameraLeadVelocity = Vector3.zero;
            if (dt > 0)
                cameraLead = Vector3.SmoothDamp(cameraLead, lead, ref cameraLeadVelocity, 0.115f, 14f, dt);
            Vector3 footOffset = Vector3.Lerp(rolling ? new Vector3(.80f * shoulder, .32f, -3.95f) : OmbroEmPe,
                new Vector3(0.54f * shoulder, 0.10f, -2.05f), cameraAim);
            float vehicleDistance = assinatura.Distancia;
            float distanciaPorVelocidade = cameraVehicle != null ? Mathf.Lerp(-.9f, 1.5f, abertura) * ConfortoViario : 0f;
            float margemDeCurva = driving ? Mathf.Clamp(viaria.Lado + car.DirecaoAtual * .35f *
                aberturaDePerseguicao, -.64f, .64f) : 0f;
            // Revele o piso à frente ao frear. O limite de colisão do braço é aplicado depois.
            float freio = driving ? viaria.Frenagem : 0f;
            Vector3 chaseOffset = new(margemDeCurva, .68f + viaria.Elevacao + freio * .16f +
                abertura * .26f * ConfortoViario + aberturaDePerseguicao * .24f,
                -vehicleDistance - distanciaPorVelocidade - freio * .24f - air * .55f -
                aberturaDePerseguicao * .80f);
            bool externa = driving && !snap && !cameraLivre && !cabine && !CabineEmUso &&
                secondPlayer == null && !menu.ReduzirMovimento;
            var batida = manobra.Impacto(dt, externa ? menu.CameraShake : 0f);
            chaseOffset += new Vector3(batida.lado, batida.altura, batida.recuo);
            Vector3 cameraOffset = Vector3.Lerp(footOffset, chaseOffset, vehicleCameraBlend);

            float blastImpulse = effects?.ConsumeExplosionImpulse() ?? 0f;
            cameraImpulse = snap ? 0f : Mathf.Max(blastImpulse, Mathf.MoveTowards(cameraImpulse, 0f, dt * 2.4f));
            if (snap || cameraImpulse <= 0f)
                ladoDoImpulso = 0f;
            float amplitude = menu.ReduzirMovimento ? 0f :
                cameraImpulse * cameraImpulse * menu.CameraShake * (aiming ? .027f : driving ? .046f : .105f);
            float clock = Time.unscaledTime;
            cameraOffset += new Vector3(Mathf.Sin(clock * 59f), Mathf.Sin(clock * 43f + 1f), 0) * amplitude;
            cameraOffset.x += -ladoDoImpulso * amplitude * 1.6f;
            Vector3 offset = rotation * cameraOffset + cameraLead;
            float distance = offset.magnitude;
            Vector3 direction = offset / Mathf.Max(distance, 0.001f);
            float surveyedDistance = imersaoCabine >= 1f ? distance + CameraWallCushion :
                CameraClearance(pivot, direction, distance + CameraWallCushion, cameraVehicle, RaioDaCamera);
            if (vehicleMotion.Active && !vehicleMotion.Entering && limiteNaCalcada < surveyedDistance)
                surveyedDistance = Mathf.Lerp(limiteNaCalcada, surveyedDistance, drivingBlend);
            float vistaAlta = ProcurarVistaAlta(dt, pivot, cameraVehicle, externa,
                ref distance, ref surveyedDistance, ref direction);
            boomDistance = SmoothCameraBoom(boomDistance, distance, surveyedDistance, dt, aiming, snap);
            if (afkActive)
                yaw = Mathf.Repeat(yaw + 4f * dt, 360f);
            if (state == RunState.Caught)
                yaw = Mathf.Repeat(yaw + 6f * dt, 360f);
            Vector3 posicao = pivot + direction * boomDistance;
            if (vistaAlta > 0f)
            {
                Vector3 frente = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
                Vector3 alvo = pivot + frente * 2.25f;
                rotation = Quaternion.Slerp(rotation, Quaternion.LookRotation(alvo - posicao, Vector3.up), vistaAlta);
            }
            float walkingFov = menu.ReduzirMovimento ? 0f : FootSpeedFov(groundVelocity.magnitude, verticalSpeed, grounded);
            float fovExtraPc = PerfilPcXboxAlto ? viaria.FovExtra : 0f;
            float speedFov = Mathf.Lerp(walkingFov, abertura * 8f * ConfortoViario + viaria.Lente + fovExtraPc +
                aberturaDePerseguicao * 6f * CostaCameraViaria.FolgaDaLente(boomDistance, distance),
                vehicleCameraBlend);
            float fov = Mathf.Lerp(FovBaseAtual + speedFov, arsenal.AimFov, Mathf.SmoothStep(0f, 1f, cameraAim));
            // Não realimente o filtro da câmera externa com a lente já misturada da cabine.
            if (!snap) fov = Mathf.Lerp(fovDaRua > 0f ? fovDaRua : followCamera.fieldOfView, fov, quick);
            fovDaRua = CabineEmUso ? fov : 0f;
            if (externa && Mathf.Abs(viaria.Inclinacao) > .01f)
                rotation *= Quaternion.Euler(0f, 0f, -viaria.Inclinacao);
            if (externa && viaria.Vibracao > .01f && !menu.ReduzirMovimento)
            {
                // Micro-vibração orgânica acima de ~130 km/h (zero quando Reduzir movimento está ativo).
                float tVib = Time.unscaledTime;
                float vib = viaria.Vibracao;
                posicao += rotation * new Vector3(
                    Mathf.Sin(tVib * 43f) * .018f * vib,
                    Mathf.Cos(tVib * 37f) * .014f * vib, 0f);
                rotation *= Quaternion.Euler(
                    Mathf.Sin(tVib * 39f) * .18f * vib,
                    Mathf.Cos(tVib * 41f) * .16f * vib, 0f);
            }
            if (CabineEmUso && cameraVehicle != null)
                EnquadrarCabine(cameraVehicle, cameraLivre, ref posicao, ref rotation, ref fov);
            else
                AvancarCameraStuntETransicao(dt, driving, cameraVehicle, pivot, ref posicao, ref rotation, ref fov);
            if (cameraCinemaAaaa.ModoCinemaAtivo && !aiming && !CabineEmUso && !menu.ReduzirMovimento)
            {
                float rad = anguloOrbitaCinema * Mathf.Deg2Rad;
                float distOrbita = driving ? 6.4f : 4.2f;
                Vector3 dirOrbita = new Vector3(Mathf.Sin(rad), driving ? 0.14f : 0.10f, Mathf.Cos(rad)).normalized;
                float distSegura = CameraClearance(pivot, dirOrbita, distOrbita + CameraWallCushion, cameraVehicle, RaioDaCamera);
                posicao = pivot + dirOrbita * distSegura;
                Vector3 alvoCinema = pivot + Vector3.up * 0.2f;
                if ((alvoCinema - posicao).sqrMagnitude > 0.04f)
                    rotation = Quaternion.LookRotation(alvoCinema - posicao, Vector3.up);
                fov = Mathf.Lerp(fov, 54f, 0.35f);
            }
            else if (cameraCinemaAaaa.PesoOverShoulder > 0.01f && !driving && !aiming && !menu.ReduzirMovimento)
            {
                Vector3 offsetSocial = rotation * new Vector3(0.55f * shoulder, 0.08f, -1.95f);
                float distSocial = offsetSocial.magnitude;
                Vector3 dirSocial = offsetSocial / Mathf.Max(distSocial, 0.001f);
                float distSegura = CameraClearance(pivot, dirSocial, distSocial + CameraWallCushion, cameraVehicle, RaioDaCamera);
                posicao = Vector3.Lerp(posicao, pivot + dirSocial * distSegura, cameraCinemaAaaa.PesoOverShoulder * 0.45f);
            }
            followCamera.transform.SetPositionAndRotation(posicao, rotation);
            followCamera.fieldOfView = fov;
        }

        private static (float Altura, float Distancia, float Inclinacao, float Freio, float Impacto)
            AssinaturaDaCamera(CostaVehicle veiculo) => veiculo?.VisualStyle switch
            {
                CostaVehicle.Style.Compact => (1.95f, 6.0f, .040f, .83f, .90f),
                CostaVehicle.Style.Kombi => (2.24f, 6.8f, .048f, 1.23f, 1.14f),
                CostaVehicle.Style.Executive => (2.09f, 6.55f, .023f, .92f, .86f),
                CostaVehicle.Style.Voluta => (1.93f, 6.42f, .033f, 1.03f, .93f),
                CostaVehicle.Style.Arraia => (1.79f, 6.74f, .018f, 1.22f, 1.05f),
                CostaVehicle.Style.Vertice => (1.88f, 6.65f, .023f, 1.18f, 1.03f),
                CostaVehicle.Style.Furia => (1.84f, 6.72f, .020f, 1.20f, 1.04f),
                CostaVehicle.Style.Corvo => (1.80f, 6.84f, .018f, 1.24f, 1.05f),
                CostaVehicle.Style.Falcao => (1.90f, 6.46f, .030f, 1.08f, .96f),
                CostaVehicle.Style.Lince => (1.92f, 6.18f, .034f, .96f, .92f),
                CostaVehicle.Style.Brasa => (1.96f, 6.02f, .040f, .84f, .90f),
                CostaVehicle.Style.Vila => (2.00f, 6.28f, .032f, .90f, .90f),
                CostaVehicle.Style.Serra => (2.18f, 6.72f, .042f, 1.14f, 1.02f),
                CostaVehicle.Style.StreetBike or CostaVehicle.Style.Cruiser or CostaVehicle.Style.Flecha or
                    CostaVehicle.Style.Scooter or CostaVehicle.Style.Cross or CostaVehicle.Style.Superbike => (1.78f, 5.35f, .035f, 1f, .95f),
                _ => (2.05f, 6.45f, .035f, 1f, 1f)
            };

        private static float FootSpeedFov(float planarSpeed, float verticalSpeed, bool grounded)
        {
            float sprint = Mathf.InverseLerp(2.6f, 7.3f, planarSpeed) * 6.5f;
            float fall = grounded ? 0f : Mathf.InverseLerp(6f, 19f, -verticalSpeed) * 8f;
            return Mathf.Max(sprint, fall);
        }

        private static float SmoothCameraBoom(float current, float desired, float surveyedDistance, float dt, bool aiming, bool snap)
        {
            return CostaCameraAPe.Braco(current, desired, surveyedDistance, dt, aiming, snap, CameraWallCushion);
        }

        private float CameraClearance(Vector3 pivot, Vector3 direction, float distance, CostaVehicle cameraVehicle, float raio = .17f)
        {
            if (cameraVehicle == null)
                return AlcanceAPe(pivot, direction, distance, raio);
            var hits = contatosDaCameraViaria ?? cameraHits;
            int hitCount = Physics.SphereCastNonAlloc(pivot, raio, direction, hits, distance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            // Uma lista cheia pode omitir justamente a parede mais próxima.
            // Amplie uma vez; se saturar de novo, recue no primeiro sólido,
            // mesmo que seja o próprio veículo, em vez de atravessar o cenário.
            if (hitCount == hits.Length && contatosDaCameraViaria == null)
            {
                hits = contatosDaCameraViaria = new RaycastHit[48];
                hitCount = Physics.SphereCastNonAlloc(pivot, raio, direction, hits, distance,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            }
            if (hitCount == hits.Length)
                return AlcanceAPe(pivot, direction, distance, raio);
            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit obstacle = hits[i];
                float margem = obstacle.distance - .07f;
                // Um contato mais distante não encurta o braço; não resolva o colisor.
                if (margem > distance) continue;
                var colisor = obstacle.collider;
                if (colisor != player && !cameraVehicle.OwnsCollider(colisor))
                    distance = Mathf.Min(distance, Mathf.Max(.02f, margem));
            }
            return distance;
        }

        private void MovePlayer(bool aiming)
        {
            float step = Time.deltaTime;
            if (!(step > 0f)) return;
            Vector2 amostra = MovementInput();
            if (!touch.Down(TouchControl.Move) && move.activeControl is UnityEngine.InputSystem.Controls.StickControl stick
                && stick.device is Gamepad)
                amostra = MoldarCaminhadaDoControle(stick.ReadUnprocessedValue());
            var pulso = pulsoAPe.Ler(Time.frameCount, amostra.x, amostra.y, touch.Down(TouchControl.Move));
            Vector2 input = Vector2.ClampMagnitude(new Vector2(pulso.X, pulso.Z), 1f);
            if (sentadoNoLargo) ConferirComandoDoBancoDasVelas(input);
            if (input.sqrMagnitude > .01f)
                lastInputTime = Time.unscaledTime;
            Quaternion heading = Quaternion.Euler(0, yaw, 0);
            Vector3 direction = heading * new Vector3(input.x, 0, input.y);

            if (!Sliding)
            {
                bool agachar = Pressed(crouchKey, TouchControl.Crouch);
                bool correr = Pressed(sprint, TouchControl.Sprint);
                if (agachar || correr)
                    lastInputTime = Time.unscaledTime;
                if (agachar)
                {
                    TryStartSlide(aiming);
                    crouchToggled = Sliding || !CostaTvSettings.AlternarAgachar || !crouchToggled;
                    sprintToggled = false;
                }
                else if (!CostaTvSettings.AlternarAgachar)
                    crouchToggled = Held(crouchKey, TouchControl.Crouch);
                if (!agachar && correr && CostaTvSettings.AlternarCorrida)
                    sprintToggled = !sprintToggled;
                else if (!CostaTvSettings.AlternarCorrida)
                    sprintToggled = Held(sprint, TouchControl.Sprint);
                if (sprintToggled && correr && !agachar)
                    crouchToggled = false;
            }

            float now = Time.unscaledTime;
            if (Pressed(jump, TouchControl.Jump))
            {
                jumpBufferedUntil = now + Mathf.Max(FootInputBuffer, CostaFeelConfig.JumpBufferSegundos);
                lastInputTime = Time.unscaledTime;
            }
            if (Pressed(roll, TouchControl.Roll))
            {
                rollBufferedUntil = now + FootInputBuffer;
                lastInputTime = Time.unscaledTime;
            }

            rollCooldown = Mathf.Max(0, rollCooldown - step);
            bool sliding = Sliding;
            bool movePorToque = touch.Down(TouchControl.Move);
            bool candidatoAnalogico = movePorToque ? CostaTvSettings.CorridaAutomaticaTouch :
                move.activeControl is UnityEngine.InputSystem.Controls.StickControl && move.activeControl.device is Gamepad;
            // O joystick a fundo ainda permite caminhar com a bandeja nas mãos.
            bool passoLeve = CostaTvSettings.PassoLeve && !aiming && !pursuit && wantedLevel == 0 &&
                grounded && knockbackTimer <= 0f && Lazer22Livre;
            bool querCorrer = corridaAPe.Ler(sprintToggled,
                CostaPassoLeve.CorridaAnalogica(candidatoAnalogico, passoLeve, BandejaNasMaos), input.sqrMagnitude, stamina);
            if (!sliding && TraverseParkour(direction, querCorrer && !crouching && !crouchToggled && stamina > 0,
                now < jumpBufferedUntil, aiming, step))
                return;

            if (rollClock <= 0 && !sliding)
            {
                if (grounded && crouchToggled)
                    crouching = true;
                else if (!crouchToggled && (crouching || player.height < 1.8f))
                {
                    // Uma cobertura pode entrar sobre a cápsula durante a subida.
                    // Confirme todo o volume antes de cada expansão.
                    crouching = !CanStand();
                }

                bool emProne = posturaTatica.Estado == EstadoPosturaTatica.DeitadoProne;
                float alturaAlvo = emProne ? CostaPosturaTatica.AlturaDeitado : crouching ? CostaSlide.Height : 1.8f;
                float height = Mathf.MoveTowards(player.height, alturaAlvo, step * 6f);
                if (height != player.height)
                    ResizeController(height);
            }

            bool deitadoProne = posturaTatica.Estado == EstadoPosturaTatica.DeitadoProne;
            direction = LinhaDaCobertura(direction, heading * Vector3.forward, aiming);
            if (grounded && !crouching && !deitadoProne && !sliding && knockbackTimer <= 0f && rollClock <= 0f &&
                rollCooldown <= 0f && stamina >= CostaRoll.Cost && now < rollBufferedUntil)
                BeginFootRoll(direction.sqrMagnitude > 0.01f ? direction.normalized : heading * Vector3.forward);

            bool rolling = rollClock > 0;
            bool running = !rolling && !sliding && !crouching && !aiming && querCorrer
                && direction.sqrMagnitude > 0.01f && stamina > 0;
            bool sprintando = running && sprintToggled;
            if ((sprintando || session.Online && running) && grounded)
            {
                stamina = Mathf.Max(0, stamina - step);
                sprintRecoveryDelay = 0.75f;
                if (stamina <= 0f)
                    sprintToggled = false;
            }
            else
            {
                sprintRecoveryDelay -= step;
                if (sprintRecoveryDelay <= 0)
                    stamina = Mathf.Min(MaxStamina, stamina + step * 0.85f * StaminaMultiplier);
            }

            if (grounded)
            {
                verticalSpeed = -2.3f;
                airbornePeak = player.transform.position.y;
                lastGroundedAt = now;
            }
            if (CostaLocomocao.PodePular(now, jumpBufferedUntil, lastGroundedAt, grounded,
                rolling || crouching || deitadoProne || sliding || knockbackTimer > 0f))
            {
                jumpBufferedUntil = 0;
                lastGroundedAt = -1f;
                effects.PlayAt(Cue.Jump, player.transform.position + Vector3.up * .3f, .24f);
                verticalSpeed = 5.8f;
                playerBody.ClearFootContacts();
                grounded = false;
                jumpClock = 0;
                landing = 0;
            }
            float gravidade = session.ChaosRule == CostaChaosRule.LowGravity ? CostaSession.LowGravity : 19f;
            float vertical = grounded ? verticalSpeed * step : CostaLocomocao.Queda(ref verticalSpeed, gravidade, step);

            float limiteDegrau = grounded && verticalSpeed <= 0f && !sliding && !rolling && knockbackTimer <= 0f
                ? crouching ? .15f : .25f : 0f;
            if (Mathf.Abs(player.stepOffset - limiteDegrau) > .001f)
                player.stepOffset = limiteDegrau;
            float caminhada = HarborArsenal.WalkSpeed(arsenal.Slot, aiming);
            float sprintSpeed = HarborArsenal.SprintSpeed(arsenal.Slot);
            float speed = deitadoProne ? caminhada * CostaPosturaTatica.VelocidadeRastejo : crouching ? 2f : sprintando ? sprintSpeed :
                running ? Mathf.Lerp(caminhada, sprintSpeed, .56f * Mathf.InverseLerp(.90f, 1f, input.magnitude)) : caminhada;
            speed = CostaPassoLeve.Velocidade(speed, passoLeve, grounded, running || sprintToggled, crouching,
                aiming, rolling, sliding, knockbackTimer > 0f);
            float ritmoDoAliado = !aiming && !crouching ? RitmoDoAliadoPorto : 1f;
            speed *= ritmoDoAliado;
            float landingRecovery = landing > 0 ? landingSeverity * (landing / landingDuration) : 0;
            Vector3 desired = direction * (speed * Mathf.Lerp(1f, 0.69f, landingRecovery));
            Vector3 previousVelocity = groundVelocity;
            float turnAngle = 0;
            float brakeWeight = 0;
            Vector3 velocity;
            Vector3 velocidadeFinal = Vector3.zero;
            if (sliding)
            {
                velocity = slideDirection * CostaSlide.Speed(slideEntrySpeed, SlideProgress);
                playerModel.rotation = Quaternion.LookRotation(slideDirection);
            }
            else if (rolling)
            {
                float distance = CostaRoll.Distance(rollClock, step, session.Online);
                velocity = rollDirection * (step > 0f ? distance / step : 0f);
                playerModel.rotation = Quaternion.LookRotation(rollDirection);
            }
            else
            {
                // O anfitrião valida um teto rígido de postura. Apenas no
                // solo a desaceleração pode carregar parte da corrida anterior.
                float tetoMarcha = CostaLocomocao.TetoDaTransicao(speed, sprintSpeed * ritmoDoAliado,
                    groundVelocity.magnitude, !session.Online && !aiming && !crouching && knockbackTimer <= 0f);
                groundVelocity = Vector3.ClampMagnitude(groundVelocity, tetoMarcha);
                float alignment = Vector3.Dot(groundVelocity.normalized, desired.normalized);
                bool braking = desired.sqrMagnitude < groundVelocity.sqrMagnitude
                    || groundVelocity.sqrMagnitude > 0.04f && alignment < 0.40f;
                float velocidadeAposLimite = groundVelocity.magnitude;
                float velocityRatio = Mathf.Clamp01(velocidadeAposLimite / Mathf.Max(speed, .01f));
                brakeWeight = Mathf.Clamp01(velocityRatio * (braking ? 1.15f - .32f * alignment : 0));
                float acceleration = GroundAcceleration(grounded, braking, aiming, crouching, velocityRatio);
                var passo = CostaLocomocao.Integrar(groundVelocity.x, groundVelocity.z, desired.x, desired.z,
                    tetoMarcha, acceleration, step, grounded, braking, aiming);
                velocity = new Vector3(passo.X, 0f, passo.Z) / step;
                velocidadeFinal = new Vector3(passo.Vx, 0f, passo.Vz);
                float turnRate = aiming ? 1350f : running ? HarborCharacter.SprintTurnRate : HarborCharacter.WalkTurnRate;
                Quaternion facing = aiming ? heading : direction.sqrMagnitude > 0.015f
                    ? Quaternion.LookRotation(direction) : playerModel.rotation;
                if (!aiming && direction.sqrMagnitude <= 0.015f)
                {
                    Vector3 target = session.Online && session.Local.gesture is > 0 and < (int)HarborCharacter.Gesture.Impact
                        ? session.Local.gestureTarget : Time.unscaledTime < gestureEnds ? gestureTarget : default;
                    if (target != default)
                    {
                        Vector3 toward = Vector3.ProjectOnPlane(target - playerModel.position, Vector3.up);
                        if (toward.sqrMagnitude > 0.12f)
                            facing = Quaternion.LookRotation(toward);
                    }
                }
                turnAngle = Mathf.DeltaAngle(playerModel.eulerAngles.y, facing.eulerAngles.y);
                if (grounded && !aiming && direction.sqrMagnitude > .015f)
                {
                    float reversao = Mathf.InverseLerp(70f, 155f, Mathf.Abs(turnAngle));
                    float apoioRapido = Mathf.InverseLerp(1.8f, 4.8f, velocidadeAposLimite);
                    turnRate = Mathf.Lerp(1300f, turnRate, apoioRapido);
                    turnRate = Mathf.Lerp(turnRate, 1000f, reversao * apoioRapido);
                }
                playerModel.rotation = Quaternion.RotateTowards(playerModel.rotation, facing, turnRate * step);
            }

            bool wasGrounded = grounded;
            Vector3 from = player.transform.position;
            Vector3 footStep = velocity * step + Vector3.up * vertical;
            bool knockbackWasActive = knockbackTimer > 0f;
            if (knockbackWasActive)
            {
                knockbackTimer = Mathf.Max(0f, knockbackTimer - step);
                footStep = knockbackVelocity * step + Vector3.up * vertical;
                knockbackVelocity = Vector3.Lerp(knockbackVelocity, Vector3.zero, step * 1.4f);
            }
            // Mantenha o cast nativo do controlador e subdivida deslocamentos
            // longos (quadros lentos, impulso e rolamento) sem repetir o input.
            Vector3 percurso = session.LimitRacerMotion(from, footStep);
            CollisionFlags hit = AvancarCapsula(player, percurso, limiteDegrau);
            grounded = (hit & CollisionFlags.Below) != 0;
            if ((hit & CollisionFlags.Above) != 0 && verticalSpeed > 0)
            {
                verticalSpeed = 0;
                wallReaction = Mathf.Max(wallReaction, 0.35f);
                CameraKick(0.12f);
            }

            Vector3 moved = player.transform.position - from;
            Vector3 planarMoved = new Vector3(moved.x, 0, moved.z);
            Vector3 actualVelocity = step > 0.0001f ? planarMoved / step : Vector3.zero;
            if (bandejaDoMorro.Ativa)
                PassoComBandeja(step, actualVelocity, sliding || rolling || knockbackWasActive);
            bool livre = !sliding && !knockbackWasActive && (hit & CollisionFlags.Sides) == 0 &&
                CostaLocomocao.Livre(footStep.x, footStep.z, planarMoved.x, planarMoved.z);
            groundVelocity = rolling ? Vector3.zero : livre ? velocidadeFinal : Vector3.ClampMagnitude(actualVelocity, speed);
            if (!grounded)
            {
                if (wasGrounded)
                    jumpClock = 0;
                airbornePeak = Mathf.Max(airbornePeak, player.transform.position.y);
            }
            if (!wasGrounded && grounded && !rolling)
            {
                ResolveParkourLanding(direction, now);
                if (rollClock > 0f)
                {
                    walking = true;
                    runningPose = false;
                    playerModel.rotation = Quaternion.LookRotation(rollDirection);
                    playerBody.Animate(HarborCharacter.Motion.Roll, progress: 0f);
                    return;
                }
            }
            else if (grounded && !rolling && !sliding && !crouching && now >= nextMovementDust)
            {
                float previousSpeed = previousVelocity.magnitude, currentSpeed = groundVelocity.magnitude;
                float dustStrength = MovementDustStrength(previousSpeed, currentSpeed, running, turnAngle, brakeWeight, step);
                if (dustStrength > 0f)
                {
                    effects.KickMovementDust(player.transform.position,
                        (currentSpeed > previousSpeed ? groundVelocity : previousVelocity).normalized, dustStrength);
                    nextMovementDust = now + .40f;
                }
            }
            if ((hit & CollisionFlags.Sides) != 0 && velocity.sqrMagnitude > 8 &&
                Vector3.Dot(actualVelocity, velocity.normalized) < velocity.magnitude * 0.52f)
            {
                float loss = Mathf.Clamp01((velocity - actualVelocity).magnitude / 6);
                if (loss > 0.24f)
                {
                    wallReaction = Mathf.Max(wallReaction, loss);
                    CameraKick(loss * 0.35f);
                }
            }
            walking = actualVelocity.sqrMagnitude > 0.10f || rolling;
            runningPose = running && walking;
            float velocidadeDaPassada = actualVelocity.magnitude;
            bool passadaRapida = playerBody.PassoDeCorrida(velocidadeDaPassada, runningPose);
            if (footfalls.Update(effects, playerModel, planarMoved.magnitude,
                grounded && wasGrounded && !rolling && !sliding && !knockbackWasActive && landing <= 0f,
                passadaRapida, crouching, velocidadeDaPassada, out var pisoDaPassada)
                && runningPose)
                // A vibração usa a pegada que já produziu áudio/partícula.
                // Se o som estava fora do alcance, mantém a consulta antiga.
                haptics.Play((pisoDaPassada ?? effects.SuperficieDePasso(player.transform.position)) switch
                {
                    CostaAcousticScene.Floor.Water => CostaHaptics.Cue.WaterStep,
                    CostaAcousticScene.Floor.Wood => CostaHaptics.Cue.WoodStep,
                    CostaAcousticScene.Floor.Earth or CostaAcousticScene.Floor.Sand => CostaHaptics.Cue.SandStep,
                    _ => CostaHaptics.Cue.HeavyStep
                }, .58f);

            if (sliding)
            {
                bool stopped = Vector3.Dot(actualVelocity, slideDirection) < velocity.magnitude * .48f;
                UpdateSlide(now, step, stopped || knockbackTimer > 0f);
                return;
            }

            if (rolling)
            {
                rollGroundLost = grounded ? 0f : rollGroundLost + step;
                bool blocked = CostaRoll.Blocked((hit & CollisionFlags.Sides) != 0,
                    velocity.magnitude * step, Vector3.Dot(planarMoved, rollDirection));
                bool interrupted = blocked || rollGroundLost >= CostaRoll.GroundGrace || knockbackWasActive;
                rollClock = interrupted ? 0f : Mathf.Max(0f, rollClock - step);
                if (interrupted)
                {
                    // Leave an obstructed roll now; do not keep tumbling into a wall or off a ledge.
                    if (grounded) playerBody.Animate(HarborCharacter.Motion.Idle);
                    else playerBody.PoseSalto(CostaTravessia.Voo(verticalSpeed), velocidadeDaPassada);
                }
                else
                {
                    playerBody.Animate(HarborCharacter.Motion.Roll, progress: CostaRoll.Progress(rollClock, session.Online));
                }

                if (rollClock <= 0f)
                {
                    crouching = crouchToggled || !CanStand();
                    ResizeController(crouching ? CostaSlide.Height : 1.8f);
                    if (crouching && interrupted && grounded)
                        playerBody.CrouchPose();
                    if (!interrupted && grounded && !crouching && Vector3.Dot(direction, rollDirection) > .25f)
                    {
                        // Preserve the end of the stride only if the player is still steering that way.
                        float carry = Mathf.Clamp(Vector3.Dot(actualVelocity, rollDirection), 0f, CostaRoll.ExitSpeed);
                        groundVelocity = rollDirection * carry;
                    }
                }
                return;
            }

            if (!grounded || landing > 0)
            {
                if (wasGrounded && !grounded)
                    playerBody.ClearFootContacts();
                jumpClock += step;
                landing = Mathf.Max(0f, landing - step);
                float pose = grounded ? CostaTravessia.Pouso(1f - landing / landingDuration) : CostaTravessia.Voo(verticalSpeed);
                playerBody.PoseSalto(pose, velocidadeDaPassada);
                if (!grounded && now < wallKickUntil)
                    playerBody.ImpulsoDaParede(parkourWallNormal, CostaTravessia.FaseImpulso(wallKickUntil - now));
            }
            else
            {
                float gait = HarborArsenal.GaitSpeed(arsenal.Slot, running, aiming, crouching);
                if (sentadoNoLargo) MostrarBancoDasVelas();
                else playerBody.AnimarPassadaLocal(velocidadeDaPassada, speed, gait, passadaRapida, footfalls.Ciclo);
            }

            wallReaction = Mathf.MoveTowards(wallReaction, 0, step * 3.4f);
            float compression = grounded && landing > 0
                ? CostaTravessia.Compressao(1f - landing / landingDuration, landingSeverity) : 0;
            playerBody.BodyMotion(groundVelocity, (groundVelocity - previousVelocity) / Mathf.Max(step, 0.001f),
                grounded, crouching, compression, wallReaction, pesoLocal: true);
            if (grounded && landing <= 0)
                playerBody.DirectionalGait(groundVelocity, HarborArsenal.SprintSpeed(arsenal.Slot), turnAngle, brakeWeight);
            playerBody.AplicarPosturaBaixa(grounded);
            if (grounded && !knockbackWasActive)
                playerBody.PlantFeet(player);

            playerBody.PoseDeAcao(arsenal.Slot, aiming, pitch, runningPose && grounded, arsenal.KnifeSwing);

            playerBody.PoseDeSetor(player, groundVelocity, grounded && !aiming && !knockbackWasActive && landing <= 0f,
                !arsenal.HasFirearm && !arsenal.KnifeEquipped);
            playerBody.BraceLanding(compression, !arsenal.KnifeEquipped && !arsenal.HasFirearm);
            if (!knockbackWasActive)
                playerBody.AplicarIkProcedural(ikProtagonista.InclinacaoTroncoGraus,
                    ikProtagonista.OlharYawGraus, ikProtagonista.OlharPitchGraus,
                    posturaTatica.Estado == EstadoPosturaTatica.DeitadoProne ? 1f : 0f);
            bool freeToReach = !aiming && grounded && groundVelocity.sqrMagnitude < 10;
            if (session.Online)
            {
                var avatar = session.Local;
                var currentGesture = (HarborCharacter.Gesture)avatar.gesture;
                if (freeToReach || currentGesture == HarborCharacter.Gesture.Impact)
                    playerBody.PlayGesture(currentGesture, avatar.gestureProgress, avatar.gestureTarget, avatar.impactStrength);
            }
            else if ((freeToReach || gesture == HarborCharacter.Gesture.Impact) && Time.unscaledTime < gestureEnds)
                playerBody.PlayGesture(gesture, 1 - (gestureEnds - Time.unscaledTime)
                    / HarborCharacter.GestureDuration(gesture), gestureTarget, impactStrength);
            if (knockbackWasActive)
            {
                quedaDoJogador.Avancar(step, !grounded, knockbackTimer);
                playerBody.AplicarQueda(eixoDeQueda, quedaDoJogador);
            }
        }

        internal static float MovementDustStrength(float previousSpeed, float speed, bool running,
            float turnAngle, float braking, float dt)
        {
            const float dustSpeed = 4.6f;
            if (running && previousSpeed < dustSpeed && speed >= dustSpeed)
                return .38f;
            float deceleration = (previousSpeed - speed) / Mathf.Max(.001f, dt);
            if (previousSpeed < dustSpeed || braking < .65f || deceleration < 13f && Mathf.Abs(turnAngle) < 75f)
                return 0f;
            return Mathf.Lerp(.30f, .80f, Mathf.InverseLerp(dustSpeed, 9f, previousSpeed));
        }

        private float GroundAcceleration(bool onGround, bool braking, bool aiming, bool crouched, float speedRatio)
        {
            if (!onGround)
                return 13f;
            if (aiming)
                return 46f;

            AnimationCurve curve = braking ? footBraking : footAcceleration;
            float acceleration = curve != null && curve.length > 0 ? curve.Evaluate(speedRatio) : 32f;
            if (crouched && !braking)
                acceleration *= .78f;
            return Mathf.Clamp(acceleration * ApoioDoAliadoPorto(braking), 8f, 52f);
        }

        private void GestureAt(HarborCharacter.Gesture kind, Vector3 target = default)
        {
            if (car != null || !grounded || rollClock > 0 || Sliding)
                return;
            gesture = kind;
            gestureTarget = target;
            gestureEnds = Time.unscaledTime + HarborCharacter.GestureDuration(kind);
        }

        private void FinalizarRolamentoParaMenuOnline()
        {
            // No solo o menu congela a jogada; online o relógio do host não para.
            if (session?.Online != true || rollClock <= 0f)
                return;
            ResetFootMotion();
            if (grounded) playerBody?.Animate(HarborCharacter.Motion.Idle, snap: true);
            else playerBody?.PoseSalto(CostaTravessia.Voo(verticalSpeed), groundVelocity.magnitude, snap: true);
            if (crouching && grounded)
                playerBody?.CrouchPose();
        }

        private void ResetFootMotion()
        {
            playerBody?.RetirarQueda();
            quedaDoJogador = default;
            knockbackTimer = 0f;
            knockbackVelocity = Vector3.zero;
            bool posturaBaixaTemporaria = CostaRoll.BlocksFootActions(rollClock, Sliding);
            rollClock = 0f;
            rollDirection = Vector3.zero;
            sprintToggled = crouchToggled = false;
            if (posturaBaixaTemporaria)
            {
                // Teleportar, abandonar um veículo ou retomar uma missão não
                // deve levar uma cambalhota pendente para o ponto de chegada.
                crouching = car == null && !EstouNaLancha && !Mergulhando && !CanStand();
                ResizeController(crouching ? CostaSlide.Height : 1.8f);
            }
            playerBody?.ClearFootContacts();
            footfalls = default;
            groundVelocity = Vector3.zero;
            airbornePeak = player.transform.position.y;
            jumpClock = 0f;
            rollGroundLost = 0f;
            ClearFootInput();
            parkourMove = CostaParkour.Move.None;
            wallKickUntil = nextParkour = 0;
            parkourCameraLead = Vector3.zero;
            corridaAPe = default;
            reverseCameraBlend = vehicleLookUntil = 0;
            vehicleFrameSpeed = vehicleCameraRoll = vehicleCurveLook = 0f;
            vehicleBraking = false;
            landing = landingSeverity = wallReaction = cameraImpulse = gestureEnds = 0;
            nextMovementDust = 0f;
        }

        private bool CanStand()
        {
            Vector3 feet = player.transform.position;
            float raio = player.radius - .015f;
            return !Physics.CheckCapsule(feet + Vector3.up * (CostaSlide.Height - raio),
                feet + Vector3.up * (1.8f - raio), raio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void CameraKick(float strength) => cameraImpulse = Mathf.Max(cameraImpulse, Mathf.Clamp01(strength));

        private void CameraKickDe(Vector3 origem, float forca)
        {
            CameraKick(forca);
            if (followCamera == null) return;
            Transform cam = followCamera.transform;
            Vector3 delta = origem - cam.position;
            if (delta.sqrMagnitude > 1e-6f)
                ladoDoImpulso = Mathf.Clamp(Vector3.Dot(cam.right, delta.normalized), -1f, 1f);
        }

        private void RegistrarDanoDirecional(Vector3 origem)
        {
            if (followCamera == null) return;
            Transform cam = followCamera.transform;
            Vector3 pos = cam.position;
            Vector3 fwd = cam.forward;
            indicadorDeDano.Registrar(origem.x, origem.z, pos.x, pos.z, fwd.x, fwd.z, Time.unscaledTime);
        }

        private void ResizeController(float height)
        {
            float raioAlvo = height < 0.90f ? 0.26f : 0.36f;
            float alturaSegura = Mathf.Max(raioAlvo * 2f + 0.02f, height);
            if (!Mathf.Approximately(player.radius, raioAlvo))
                player.radius = raioAlvo;
            player.height = alturaSegura;
            player.center = Vector3.up * (alturaSegura * 0.5f);
        }

        private void UpdateThreaten(bool aiming)
        {
            bool shout = (threatenKey != null && threatenKey.WasPressedThisFrame()) || touch.Pressed(TouchControl.Threaten);
            if (session.Online)
            {
                if (shout || aiming && arsenal.Armed) session.PedirAmeacaCidadaos(shout, aiming, followCamera.transform.forward);
                return;
            }
            if (!arsenal.Armed && !shout)
                return;
            if (!aiming && !shout)
                return;

            Vector3 origin = player.transform.position;
            Vector3 eye = origin + Vector3.up * (player.height - 0.2f);

            if (shout)
            {
                effects.Play(Cue.Equip, 0.35f);
                hostages?.ThreatenShout(origin);
            }

            float maxDist = shout ? 9f : 12f;
            float maxDistSq = maxDist * maxDist;
            var list = CostaNpcReactions.Active;
            for (int i = 0; i < list.Count; i++)
            {
                CostaNpcReactions npc = list[i];
                if (!npc.Alive || npc.ImmuneToIntimidation)
                    continue;
                float distSq = (npc.transform.position - origin).sqrMagnitude;
                if (distSq > maxDistSq || distSq < 0.01f)
                    continue;
                if (shout)
                {
                    npc.ApplyThreat(0.45f, false);
                    continue;
                }

                Vector3 target = npc.Hitbox != null && npc.Hitbox.enabled
                    ? npc.Hitbox.bounds.center : npc.transform.position + Vector3.up;
                Vector3 aimDirection = (target - followCamera.transform.position).normalized;
                if (Vector3.Dot(aimDirection, followCamera.transform.forward) <= 0.9f)
                    continue;
                if (Physics.Linecast(eye, target, out RaycastHit obstruction,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) &&
                    !obstruction.collider.transform.IsChildOf(npc.transform))
                    continue;
                npc.ApplyThreat((arsenal.KnifeEquipped ? 0.42f : 0.65f) * Time.deltaTime, true);
            }
        }

        private void DrawIntimidationHud()
        {
            if (followCamera == null || CostaNpcReactions.Active.Count == 0)
                return;
            Vector3 viewer = player.transform.position;
            var list = CostaNpcReactions.Active;
            for (int i = 0; i < list.Count; i++)
            {
                CostaNpcReactions npc = list[i];
                if (!npc.Alive || (npc.Intimidation < 0.06f && npc.PoliceCallProgress < 0.06f))
                    continue;
                if ((npc.transform.position - viewer).sqrMagnitude > 225f)
                    continue;
                Vector3 screen = followCamera.WorldToScreenPoint(npc.transform.position + Vector3.up * 2.08f);
                if (screen.z <= 0.1f)
                    continue;
                float x = screen.x - 42f;
                float y = Screen.height - screen.y - 12f;
                bool calling = npc.Surrender == CostaNpcReactions.SurrenderState.CallingPolice;
                float fill = calling ? npc.PoliceCallProgress : npc.Intimidation;
                Color old = GUI.color;
                GUI.color = new Color(0.08f, 0.10f, 0.14f, 0.85f);
                GUI.DrawTexture(new Rect(x, y, 84f, 10f), Texture2D.whiteTexture);
                GUI.color = calling ? new Color(0.95f, 0.22f, 0.22f, 0.95f)
                    : npc.Intimidation >= 0.85f ? new Color(0.32f, 0.88f, 0.48f, 0.95f)
                    : new Color(0.96f, 0.72f, 0.22f, 0.95f);
                GUI.DrawTexture(new Rect(x + 1.5f, y + 1.5f, 81f * Mathf.Clamp01(fill), 7f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                string label = calling ? L("Calling police!", "Chamando polícia!")
                    : npc.Intimidation >= 0.85f ? L("Surrendered", "Rendido")
                    : L("Intimidating", "Intimidando");
                GUI.Label(new Rect(x - 16f, y - 16f, 116f, 16f), label);
                GUI.color = old;
            }
        }

        private void ResolveOnlineCampaignShot()
        {
            if (campaignRunner == null || arsenal.Slot < 0 || arsenal.AcertoCentral is not RaycastHit hit)
                return;
            if (campaignRunner.TryHit(hit.collider, HarborArsenal.ShotRules(arsenal.Slot).damage, out bool kill))
                RegisterCombatHit(kill);
        }

        private void AtualizarSaqueDoBlindado()
        {
            if (armoredTruck == null || !armoredTruck.ConfirmarSaque(jobs.Account.bodyStats?.respect ?? 10,
                effects, gravarSaqueDoBlindado, out string truckNotice))
                return;
            RegistrarSaqueBolsaTatica(0.45f);
            RegistrarCrimeMemoriaCidade(0, "Santa Luz", "carro-forte blindado", lojaAssaltada: false, armoredTruck.Position);
            StartPursuit(0.2f, combat: true, nivelDaMissao: 3);
            ShowWorldNotice(truckNotice);
        }

        private void ResolveSoloHit(RaycastHit hit, int damage, bool primary)
        {
            if (session.Online) return; // Acertos e reações online são decididos uma vez no host.
            if (territories != null && territories.TryDamageCollider(hit.collider, damage, player.transform.position,
                ShowWorldNotice, out bool territorialKill))
            {
                arsenal.ShowHit(territorialKill, comReacao: false);
                return;
            }
            if (armoredTruck?.TryDamageRear(hit.point, damage, effects) == true)
                return;
            if (HitGuard(hit.collider, damage, hit.point))
                return;
            CostaNpcReactions npc = hit.collider != null ? hit.collider.GetComponentInParent<CostaNpcReactions>() : null;
            if (npc != null && npc.Alive)
            {
                var (multZona, reacaoZona) = AvaliarZonaPorHit(hit.point, npc.transform.position, comColete: false);
                int danoFinal = Mathf.Max(1, Mathf.RoundToInt(damage * multZona));
                float forcaImpulso = arsenal.KnifeEquipped ? 4.5f : reacaoZona == ReacaoAcerto.Mancar ? 9.5f : 7.5f;
                Vector3 impulse = (hit.point - player.transform.position).normalized * forcaImpulso;
                bool wasAlive = npc.Alive;

                npc.TakeHit(danoFinal, hit.point, hit.normal, impulse);
                if (reacaoZona == ReacaoAcerto.Fatal)
                    haptics?.Play(CostaHaptics.Cue.CaliberHeavy, 0.35f);
                CostaBodyStats.AddShooting(jobs?.Account?.bodyStats, 1);
                RegisterCombatHit(wasAlive && !npc.Alive);
                livingWorld?.AlertDanger(hit.point, 18f);
                if (!npc.Alive)
                    StartPursuit(0.25f, combat: true);
                return;
            }
            if (cars != null)
            {
                for (int i = 0; i < cars.Length; i++)
                {
                    if (cars[i] != car && cars[i].OwnsCollider(hit.collider))
                    {
                        if (cars[i].TryHitLocalized(hit.point, damage, effects, out string partHit))
                        {
                            arsenal.ShowHit();
                            if (!string.IsNullOrEmpty(partHit))
                                ShowWorldNotice(partHit);
                            return;
                        }
                        break;
                    }
                }
            }

            var surface = harbor.Damage.Resolve(hit.collider);
            bool broken = harbor.Damage.Hit(hit.collider, surface == CostaWorldDamage.Surface.Glass ? int.MaxValue : damage);
            if (broken && surface == CostaWorldDamage.Surface.Glass)
                RegistrarCacoVidroMundo(hit.point);
            if (primary || broken)
                effects.SurfaceHit(surface, hit.point, hit.normal, broken,
                    followCamera.transform.position);
            if (primary && !broken && hit.collider != null && !hit.collider.isTrigger && !session.Online)
                arsenal.ShowBlock();
        }

        private void RegisterCombatHit(bool kill, CostaSession.ResultadoDisparo visual = CostaSession.ResultadoDisparo.Legado)
        {
            if (visual == CostaSession.ResultadoDisparo.Bloqueio)
                arsenal.ShowBlock();
            else
                arsenal.ShowHit(visual == CostaSession.ResultadoDisparo.Legado ? kill : visual == CostaSession.ResultadoDisparo.Baixa);
            if (!session.Online && secondPlayer == null && CostaFeelConfig.HitStopAtivo && !menu.ReduzirMovimento &&
                visual != CostaSession.ResultadoDisparo.Bloqueio &&
                (kill || arsenal.Slot == HarborArsenal.Knife) &&
                Time.unscaledTime - lastHitStopAt >= CostaFeelConfig.HitStopIntervaloMin)
            {
                lastHitStopAt = Time.unscaledTime;
                hitstopUntil = Mathf.Max(hitstopUntil, Time.unscaledTime +
                    (kill ? CostaFeelConfig.HitStopKillSegundos : CostaFeelConfig.HitStopLeveSegundos));
            }
            if (replayRecord != null && arsenal.HasFirearm && visual != CostaSession.ResultadoDisparo.Bloqueio)
                replayHitThisShot = true;
            if (kill && suspendedCampaign == null)
            {
                achievements.OnKill();
                progression.Award(25);
            }
        }

        private bool HitGuard(Collider hit, int damage, Vector3 hitPoint)
        {
            if (hit == null) return false;
            bool comColete = policeSystem?.EhElite(hit) == true;
            var (multZona, reacaoZona) = AvaliarZonaPorHit(hitPoint, hit.transform.position, comColete);
            int danoFinal = Mathf.Max(1, Mathf.RoundToInt(damage * multZona));
            if (reacaoZona == ReacaoAcerto.RecuoColete)
                effects?.PlayAt(Cue.MetalHit, hitPoint, 0.28f);
            else if (reacaoZona == ReacaoAcerto.Fatal)
                haptics?.Play(CostaHaptics.Cue.CaliberHeavy, 0.35f);
            if (!session.Online && encounter.Hit(hit, danoFinal, out bool contractKill))
            {
                RegisterCombatHit(contractKill);
                return true;
            }
            if (campaignRunner != null && campaignRunner.TryHit(hit, danoFinal, out bool campaignKill))
            {
                RegisterCombatHit(campaignKill);
                return true;
            }
            if (policeSystem != null && policeSystem.TryHit(hit, danoFinal, player.transform.position, out bool policeKill))
            {
                arsenal.ShowHit(policeKill, comReacao: false);
                return true;
            }
            if (hostages != null && hostages.TryHit(hit, danoFinal, player.transform.position, ShowWorldNotice, () => StartPursuit(0.25f, combat: true),
                out bool hostageKill))
            {
                arsenal.ShowHit(hostageKill, comReacao: false);
                return true;
            }
            return false;
        }

        private void StartPursuit(float delay, bool combat = false, int nivelDaMissao = 0, Vector3? origemDoCrime = null,
            bool crimeP2 = false)
        {
            if (session.Online || state == RunState.Delivered || state == RunState.Caught)
                return;
            if (combat && Time.time < nextCrime && pursuit)
                return;
            int anterior = wantedLevel;
            wantedLevel = Mathf.Min(PerfilProcurado.MaxSolo, nivelDaMissao > 0
                ? Mathf.Max(wantedLevel, nivelDaMissao) : Mathf.Max(combat ? 2 : 1, wantedLevel + 1));
            if (!origemDoCrime.HasValue && wantedLevel >= 2 && car != null && !car.RetiradoDoFluxo && car != prisao?.Carro)
            {
                int carIdx = System.Array.IndexOf(cars, car);
                if (carIdx >= 0 && carIdx < CostaVehicle.GarageSize && car.PlateHeat < CostaBuildExtras.MaxPlateHeat)
                {
                    int nextExtras = CostaBuildExtras.SetPlateHeat(car.ExtrasMask, Mathf.Min(CostaBuildExtras.MaxPlateHeat, car.PlateHeat + 1));
                    car.ApplyExtras(nextExtras);
                    jobs.Ledger.ApplyExtraWorkshop(jobs.Account, carIdx, nextExtras, 0);
                }
            }
            alvoPolicialP2 = crimeP2 ? secondPlayer : null;
            Vector3 localDoCrime = origemDoCrime ?? player.transform.position;
            policeSystem?.RegistrarOcorrencia(localDoCrime, wantedLevel, delay,
                alvoPolicialP2 != null ? carroP2 : origemDoCrime.HasValue ? null : car);
            witnessPhone.OnCrimeCommitted(localDoCrime);
            nextCrime = Time.time + 6f;
            if (wantedLevel > anterior)
                effects.Play(Cue.Alert, pursuit ? .31f : .42f);
            if (pursuit)
                return;

            pursuit = true;
            pursuitPeak = 0;
            siegeSeconds = 0f;
        }

        private void UpdatePursuit()
        {
            if (policeSystem == null)
                return;

            pursuitPeak = Mathf.Max(pursuitPeak, wantedLevel);
            if (wantedLevel >= 5)
                siegeSeconds += Time.deltaTime;
            // O alerta é compartilhado, mas a patrulha persegue quem provocou
            // a ocorrência. O P1 não herda dano nem prisão com a dupla ativa.
            bool perseguirP2 = wantedLevel > 0 && secondPlayer != null && alvoPolicialP2 == secondPlayer;
            Vector3 posicaoDaBusca = perseguirP2 ? secondPlayer.transform.position : player.transform.position;
            float fatorDeteccao = perseguirP2 ? 1f : FatorDeteccaoPolicial;
            bool active = policeSystem.Update(posicaoDaBusca, perseguirP2 ? carroP2 : car,
                !perseguirP2 && (rollClock > 0 || vehicleMotion.Active || EstouNaLancha || Mergulhando),
                !perseguirP2 && car == null && crouching,
                perseguirP2 ? secondCamera : followCamera, ref wantedLevel, out bool arrested, fatorDeteccao);
            if (!active && !session.Online && car != null &&
                policeSystem.VerificarPlacaProcurada(car, player.transform.position, car == null && crouching,
                    ref wantedLevel, out string avisoPlaca, FatorDeteccaoPolicial))
            {
                pursuit = true;
                ShowWorldNotice(avisoPlaca);
            }
            bool pausado = inMenu || overlay != FieldOverlay.None || Time.timeScale == 0f;
            if (policeSystem.TryConsumirPit(out PitEvento pit))
                juicePerseguicao.AoPit(pit, session.Online, pausado, menu.ReduzirMovimento,
                    menu.VibracaoColisao ? menu.GanhoVibracaoChoque : 0f, CameraKick, haptics);
            juicePerseguicao.Atualizar(wantedLevel, session.Online, pausado, effects);
            arrestProgress = policeSystem.ArrestProgress;
            cityMap.PoliceSearchCenter = active && (policeSystem.Fase is FaseProcura.Busca or FaseProcura.Refugio)
                ? policeSystem.LastKnownPosition : null;

            if (perseguirP2)
            {
                if (policeSystem.DamageThisFrame > 0)
                {
                    secondHealth = Mathf.Max(0, secondHealth - policeSystem.DamageThisFrame);
                    effects.PlayAt(Cue.Hurt, posicaoDaBusca, .48f);
                }
                if (arrested || secondHealth == 0)
                {
                    EncerrarCapturaDoP2(arrested);
                    return;
                }
            }
            else if (policeSystem.DamageThisFrame > 0 && !EsquivaProtegida)
            {
                encounter.TakeDamage(policeSystem.DamageThisFrame,FonteDanoSolo.Patrulha);
                Vector3 origemPolicia = policeSystem.DamageSource ?? player.transform.position;
                effects.CombatFeedback(origemPolicia, policeSystem.DamageThisFrame);
                CameraKickDe(origemPolicia, Mathf.Clamp01(policeSystem.DamageThisFrame / 22f) * 0.45f);
                RegistrarDanoDirecional(origemPolicia);
                GestureAt(HarborCharacter.Gesture.Impact, policeSystem.DamageSource ?? default);
                impactStrength = Mathf.Clamp01(policeSystem.DamageThisFrame / 24f);
                if (encounter.Health <= 0)
                {
                    TriggerSoloDeath(fromContract: false);
                    return;
                }
            }

            if (arrested)
            {
                effects.Play(Cue.Cuffs);
                IniciarFugaDaPrisao();
                return;
            }

            if (pursuit && !active && wantedLevel == 0)
            {
                pursuit = false;
                alvoPolicialP2 = null;
                if (jobs.Bag.Count == 0)
                    worldInteractive?.AddReputation(posicaoDaBusca, 20);
                progression.Award(45 + pursuitPeak * 15);
                if (pursuitPeak >= 3) achievements.Unlock("escape_3star");
                if (siegeSeconds >= 60f) achievements.Unlock("survive_siege");
                ShowWorldNotice(L("Police evaded!", "Polícia despistada!"));
            }
        }

        private void UpdateTerritories()
        {
            if (territories == null)
                return;
            if (session.Online && !session.Hosting && session.TerritoryOwners != null)
                territories.ApplyNetworkOwners(session.TerritoryOwners, session.TerritoryContested);
            territories.Update(
                player.transform.position,
                rollClock>0||EsquivaProtegida||vehicleMotion.Active||deathScreen.BlocksGameplay,
                session.Online,player,car,effects,
                territorioMudou,
                rendaTerritorio,
                avisoMundial);

            if(territories.AvisoDeMira is Vector3 perigo)
            {
                effects.CombatFeedback(perigo,0);
                ShowWorldNotice(territories.VidroProtegeu?
                    L("Your window absorbed the hit.","O vidro absorveu o impacto."):
                    L("Rivals spotted you! Find cover.","Rivais te avistaram! Procure cobertura."));
            }
            if (territories.DamageThisFrame > 0 && !EsquivaProtegida)
            {
                encounter.TakeDamage(territories.DamageThisFrame,FonteDanoSolo.Bairro);
                Vector3 origemBairro = territories.DamageSource ?? player.transform.position;
                effects.CombatFeedback(origemBairro, territories.DamageThisFrame);
                CameraKickDe(origemBairro, Mathf.Clamp01(territories.DamageThisFrame / 22f) * 0.4f);
                RegistrarDanoDirecional(origemBairro);
                GestureAt(HarborCharacter.Gesture.Impact, territories.DamageSource ?? default);
                impactStrength = Mathf.Clamp01(territories.DamageThisFrame / 24f);
                if (encounter.Health <= 0)
                    TriggerSoloDeath(fromContract: false);
            }
        }

        private CostaSession.FonteDanoSala fonteDoDanoOnline;
        private int vidaPerdidaOnline;
        private double danoOnlineAte;
        private (CostaSession.FonteDanoSala Fonte,int Pontos,bool Pt) chaveDoDanoSala;
        private string textoDoDanoSala;
        private void LimparDanoOnline()
        {
            fonteDoDanoOnline=CostaSession.FonteDanoSala.Desconhecida;
            vidaPerdidaOnline=0;danoOnlineAte=0d;
        }
        private string TextoUltimoDanoOnline()
        {
            if(session?.Online!=true||vidaPerdidaOnline<=0||Time.unscaledTimeAsDouble>=danoOnlineAte||
                fonteDoDanoOnline==CostaSession.FonteDanoSala.Desconhecida)return "";
            var chave=(fonteDoDanoOnline,vidaPerdidaOnline,Portuguese);
            if(textoDoDanoSala!=null&&chaveDoDanoSala==chave)return textoDoDanoSala;
            string fonte=fonteDoDanoOnline switch
            {
                CostaSession.FonteDanoSala.Queda=>L("Fall","Queda"),
                CostaSession.FonteDanoSala.Ejecao=>L("Bike fall","Queda de moto"),
                CostaSession.FonteDanoSala.Campanha=>L("Campaign","Campanha"),
                CostaSession.FonteDanoSala.Evacuacao=>L("Vehicle evacuation","Saída de emergência"),
                CostaSession.FonteDanoSala.Combate=>L("Combat","Combate"),
                _=>""
            };
            if(fonte.Length==0)return "";
            chaveDoDanoSala=chave;
            return textoDoDanoSala=L($"{fonte} · -{vidaPerdidaOnline} HP",$"{fonte} · -{vidaPerdidaOnline} vida");
        }

        private (FonteDanoSolo Fonte,int Pontos,bool Pt) chaveDoDanoRecente;
        private string textoDoDanoRecente;
        private string TextoUltimoDanoSolo(bool fatal=false)
        {
            if(session?.Online!=false||encounter==null)return "";
            var dano=encounter.UltimoDano;
            if(!dano.Recente(Time.unscaledTimeAsDouble,fatal?5d:3d)||
                dano.Fonte==FonteDanoSolo.Desconhecida||fatal&&encounter.Health>0)return "";
            var chave=(dano.Fonte,dano.Pontos,Portuguese);
            if(textoDoDanoRecente!=null&&chaveDoDanoRecente==chave)return textoDoDanoRecente;
            string fonte=dano.Fonte switch
            {
                FonteDanoSolo.Seguranca=>L("Security","Segurança"),
                FonteDanoSolo.Invasao=>L("Raid","Invasão"),
                FonteDanoSolo.Animal=>L("Animal","Animal"),
                FonteDanoSolo.Evacuacao=>L("Vehicle evacuation","Saída de emergência"),
                FonteDanoSolo.ExplosaoVizinha=>L("Nearby explosion","Explosão próxima"),
                FonteDanoSolo.Campanha=>L("Campaign","Campanha"),
                FonteDanoSolo.Patrulha=>L("Police","Polícia"),
                FonteDanoSolo.Bairro=>L("Rival crew","Rivais do bairro"),
                FonteDanoSolo.Atropelamento=>L("Vehicle impact","Atropelamento"),
                FonteDanoSolo.Moto=>L("Bike fall","Queda de moto"),
                FonteDanoSolo.Queda=>L("Fall","Queda"),
                FonteDanoSolo.Prisao=>L("Prison guard","Guarda da prisão"),
                FonteDanoSolo.Contrato=>L("Contract","Contrato"),
                _=>""
            };
            chaveDoDanoRecente=chave;
            return textoDoDanoRecente=L($"{fonte} · -{dano.Pontos} HP",$"{fonte} · -{dano.Pontos} vida");
        }

        private void TriggerSoloDeath(bool fromContract)
        {
            if (session.Online || deathScreen.BlocksGameplay || FalhaDaCampanhaAtiva)
                return;
            // O retorno ao hospital libera o controle antes de o fade terminar.
            // Não descarte uma nova morte, mas nunca reinicie uma morte pendente.
            if (deathScreen.Active)
                deathScreen.Cancel();
            if (!fromContract && campaignRunner?.FalharAoMorrer(player.transform.position, FreteAtivo) == true)
            {
                effects.Play(Cue.Wasted, .78f);
                string causa=TextoUltimoDanoSolo(fatal:true);
                deathScreen.BeginSolo(L("Mission failed","Missão falhou")+(causa.Length>0?" · "+causa:""),null);
                AbrirFalhaDaCampanha();
                return;
            }
            RegistrarFalhaBanco();
            soloParkourCity = -1;
            territories?.ResetActiveWar();
            ResetarEventosSantaLuz();
            diretorEventos.Reset();
            eventosMundo?.Reset();
            eventoCidadeAtual = null;
            aimingPose = false;
            EncerrarRetirada();
            vehicleMotion.Clear();
            arsenal.HideEffects();
            arsenal.SetVisible(false);
            effects.Play(Cue.Wasted, 0.78f);
            string detail = fromContract
                ? L("Contract interrupted", "Contrato interrompido")
                : FreteAtivo || segundaFrentePorto
                    ? L("Mission in progress", "Missão em andamento")
                    : L("Returning to Santa Luz", "Retornando a Santa Luz");
            arsenal.CancelarRecarga();
            string regiao = CostaCity.RegionName(player.transform.position);
            string situacao = L($"{regiao}  ·  Wanted level {wantedLevel}", $"{regiao}  ·  Procurado nível {wantedLevel}");
            string causaFatal=TextoUltimoDanoSolo(fatal:true);
            deathScreen.BeginSolo(detail+(causaFatal.Length>0?" · "+causaFatal:"")+"\n"+situacao,
                () => RespawnAtHospital(fromContract),
                quedaDoJogador, eixoDeQueda);
        }

        private bool InterromperPorDanoSolo(bool sincronizarVeiculos = false)
        {
            if (session.Online || encounter.Health > 0)
                return false;
            if (sincronizarVeiculos)
                Physics.SyncTransforms();
            // Uma falha de missão no mesmo quadro tem precedência sobre o hospital.
            if (FalhaDaCampanhaAtiva)
                AbrirFalhaDaCampanha();
            else
                TriggerSoloDeath(fromContract: encounter.Active);
            return true;
        }

        private void RespawnAtHospital(bool fromContract)
        {
            knockbackVelocity = Vector3.zero;
            knockbackTimer = 0f;
            lastInputTime = Time.unscaledTime;
            if (RestaurarUltimoFrete())
                return;
            if (segundaFrentePorto && suspendedCampaign == null && RestoreCheckpoint(notify: false))
            {
                ShowWorldNotice(L("Both fronts restored", "As duas frentes voltaram ao checkpoint"));
                return;
            }
            if (segundaFrentePorto)
                AplicarAtorPorto(false, null);
            wantedLevel = 0;
            pursuit = false;
            arrestProgress = 0;
            recoveryMissionStar = false;
            prisao?.Encerrar();
            policeSystem?.ResetAll();
            encounter.Reset();
            if (fromContract && jobs.InProgress)
                jobs.Select(-1);
            effects.ResetCombat();
            soloSeat = soloLift = -1;
            car = null;
            crouching = walking = runningPose = aimingPose = false;
            rollClock = rollCooldown = 0;
            grounded = true;
            verticalSpeed = -2.3f;
            stamina = MaxStamina;
            sprintRecoveryDelay = 0;
            ResetFootMotion();

            player.enabled = false;
            ResizeController(1.8f);
            player.transform.position = CostaInteriorPlan.Hospital.Entrance + Vector3.back * 2f;
            player.enabled = true;
            yaw = 180f;
            pitch = 4f;
            playerModel.gameObject.SetActive(true);
            playerModel.localPosition = Vector3.zero;
            playerModel.rotation = Quaternion.Euler(0, yaw, 0);
            arsenal.SetVisible(true);
            playerBody.Animate(HarborCharacter.Motion.Idle, progress: 0, snap: true);
            PositionCamera(false, true);
            Physics.SyncTransforms();

            bool paid = jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Purchase, 150);
            ShowWorldNotice(paid
                ? L("Treated at Coastal Hospital (-$150)", "Atendido no Hospital Costeiro (-$150)")
                : L("Emergency care at Coastal Hospital", "Atendimento de emergência no Hospital Costeiro"));
        }

        private void ResetRun(bool resetJob = true, bool capturarCursor = true)
        {
            ResetBypassVeicular();
            EncerrarAviaoDasFitas();
            LimparPontoDeVolta();
            ApagarLanternaDeBolso();
            portaDoEntreposto.PedirFechar();
            EncerrarAcenoDaRua();
            EncerrarChaveLocalizadora();
            EncerrarSinalDeParada();
            RecolherAncoraDaMarina();
            EncerrarTreinoDeFreada();
            EncerrarPeteca();
            EncerrarAvisoDaFaixa();
            EncerrarBoletimDaRua();
            LevantarDoBancoDasVelas();
            EncerrarAlameda();
            EncerrarJatosDaPraca();
            hud?.LimparAvisos();
            if (lunetaAtiva || passeioNaRoda) EndPhotoMode();
            EncerrarBandeja();
            EncerrarCarrilhao();
            EncerrarDespacho();
            RecolherGuardaChuva();
            EncerrarTravessiaGuiada();
            EncerrarPassarela();
            circuitoDoMorro31.Cancelar();
            EncerrarDuplaLocal();
            EncerrarMareAltaLocal();
            interiorNotice = "";
            interiorNoticeUntil = 0;
            CancelarAtividadesCriadas23();
            EncerrarBoliche22();
            CancelarMinigameDoMundo(capturar:false);
            CancelarCeu22();
            manobra22.Reset();
            carroDaManobra22 = null;
            EncerrarTutorialDaBalsa(concluiu: false, seguir: false, restaurar: false);
            FecharDeposito(restaurar: true, apurar: false);
            prisao?.Encerrar();
            hackDaCampanha = null;
            vozFrete?.Parar();
            EncerrarAberturaDaOrla(false);
            CancelarChamado();
            radio?.LimparAviso();
            mergulhoSolo = false;
            EncerrarJet();
            if (!session.Online)
                barcoSolo = new CostaArquipelago.Barco();
            LimparCobertura();
            if (cityMap != null)
                cityMap.PoliceSearchCenter = null;
            soloLootSite = -1;
            soloLootProgress = 0f;
            EncerrarRouboLojaP2();
            ReiniciarProfissoesP2();
            soloParkourCity = -1;
            deathScreen.Cancel();
            sideJobs?.Cancel();
            CancelarConfirmacaoCompra();
            ocorrenciaBanco = -1;
            contaDaOcorrenciaBanco = null;
            tentarSalvarAlertaBanco = 0f;
            knockbackVelocity = Vector3.zero;
            knockbackTimer = 0f;
            lastInputTime = Time.unscaledTime;
            territories?.ResetActiveWar();
            ResetarEventosSantaLuz();
            diretorEventos.Reset();
            eventosMundo?.Reset();
            eventoCidadeAtual = null;
            if (!session.Online)
                harbor.Damage.Reset();
            effects.ResetCombat();
            juicePerseguicao.Reset();
            score.Reset();
            audioDirector?.ResetDespacho();
            EncerrarRetirada();
            vehicleMotion.Clear();
            soloSeat = soloLift = -1;
            footfalls = default;
            engineThrottle = 0;
            wantedLevel = 0;
            alvoPolicialP2 = null;
            recoveryMissionStar = false;
            nextCrime = 0;
            arrestProgress = 0;
            state = RunState.FindCargo;
            pursuit = false;
            if (resetJob)
                jobs.Select(jobs.Active);
            crouching = walking = runningPose = false;
            car = null;
            foreach (CostaVehicle vehicle in cars)
                vehicle.Reset();
            if (resetJob)
                encounter.Reset();
            playerModel.gameObject.SetActive(true);
            playerModel.localPosition = Vector3.zero;
            arsenal.SetVisible(true);
            player.enabled = false;
            ResizeController(1.8f);
            verticalSpeed = -2.3f;
            grounded = true;
            ResetFootMotion();
            rollClock = 0;
            rollCooldown = 0;
            player.transform.position = harborJob ? HarborBlockout.Spawn : CostaCity.CitySpawn + Vector3.left * 2.8f;
            airbornePeak = player.transform.position.y;
            player.enabled = true;
            yaw = harborJob ? 78f : 350f;
            pitch = 5f;
            playerModel.rotation = Quaternion.Euler(0, yaw, 0);
            cargo.SetActive(harborJob);
            cargoPack.SetActive(jobs.Bag.Count > 0);
            stamina = MaxStamina;
            sprintRecoveryDelay = 0;
            escapeSeconds = 0;
            arsenal.Reset();
            if (menu != null)
                EquipWeapon(menu.SelectedWeapon);
            UpdateContractWeapon();
            playerBody.Animate(HarborCharacter.Motion.Idle, progress: 0, snap: true);
            PositionCamera(false, true);
            if (capturarCursor && Application.isFocused)
                SetCursor(true);

            Physics.SyncTransforms();
            ResetGuards();
        }

        private bool EjetarDaMoto(CostaVehicle moto, float velocidade)
        {
            if (!moto.TryBestExit(-1, out _, out Vector3 saida)) return false;
            Vector3 rumo = moto.ImpactDirection;
            moto.StopForBoarding();
            car = null;
            vehicleMotion.Clear();
            player.enabled = false;
            player.transform.position = saida + Vector3.up * .12f;
            ResetFootMotion();
            player.enabled = true;
            ApplyVehiclePresentation();
            int dano = CostaVehicle.DanoDaEjecao(velocidade);
            LaunchPlayer(rumo*Mathf.Min(12f,velocidade*.55f)+Vector3.up*5.4f,dano,FonteDanoSolo.Moto);
            effects.CombatFeedback(moto.ImpactPoint, dano);
            CameraKick(.78f);
            if (encounter.Health <= 0) TriggerSoloDeath(fromContract: false);
            return true;
        }

        internal void LaunchPlayer(Vector3 impulse,int damage,FonteDanoSolo fonte=FonteDanoSolo.Atropelamento)
        {
            if (car != null || knockbackTimer > 0.4f || !CostaCitizenNavigation.Finite(impulse))
                return;
            CancelSlide();
            knockbackVelocity = new Vector3(impulse.x, 0f, impulse.z);
            verticalSpeed = Mathf.Max(verticalSpeed, impulse.y);
            knockbackTimer = 1.25f;
            playerBody?.ClearFootContacts();
            eixoDeQueda = knockbackVelocity.sqrMagnitude > .01f
                ? Vector3.Cross(Vector3.up, knockbackVelocity.normalized) : playerModel.right;
            quedaDoJogador.Iniciar(impulse.magnitude / 18f);
            grounded = false;
            effects?.Play(Cue.Land, 0.45f);
            if (!session.Online && damage > 0)
                encounter?.TakeDamage(damage,fonte);
        }

        private void ResetGuards()
        {
            policeSystem?.ResetAll();
        }

        private void EndRun(RunState result)
        {
            state = result;
            touch.ResetInput();
            aimingPose = walking = runningPose = false;
            groundVelocity = knockbackVelocity = Vector3.zero;
            knockbackTimer = engineThrottle = 0f;
            vehicleBraking = false;
            haptics.Stop();
            arsenal.CancelarRecarga();
            transitions.Begin("", .59f, .76f);
            if (result == RunState.Caught)
                RegistrarFalhaBanco();
            if (result == RunState.Caught && jobs.Bag.Count > 0)
                jobs.ConfiscateLoot();
            SetCursor(false);
            arsenal.HideEffects();
        }

        private readonly CostaMercadoDaCidade mercadoLocal = new();

        private void RegistrarCompraDaCidade(int categoria)
        {
            if (session?.Online != true && player != null)
                mercadoLocal.VendaConfirmada(CostaCity.RegionAt(player.transform.position), categoria);
        }

        private int CotarNaCidade(int basePrice, int category)
        {
            if (session?.Online == true || player == null) return basePrice;
            Vector3 pos = player.transform.position;
            bool evento = livingWorld?.ActiveEventPoint is Vector3 local && (local - pos).sqrMagnitude < 75f * 75f;
            int regiao = CostaCity.RegionAt(pos);
            float fator = CostaCitizenRules.FatorDePreco(regiao, InteriorHour, worldWeather.Rain, evento, category);
            fator = Mathf.Clamp(fator * mercadoLocal.Fator(regiao, category), .88f, 1.24f);
            float reputacao = category == 0 ? worldInteractive?.PriceMultiplier(pos) ?? 1f : 1f;
            reputacao *= CostaCampaignConsequences.FatorDeReputacao(jobs?.Account?.campaign, regiao,
                worldInteractive?.ApoioDeBairro(pos) ?? 0);
            return Mathf.Max(1, Mathf.RoundToInt(basePrice * fator * reputacao));
        }

        private void BuyWorldFood(string item, int basePrice, int healAmount, float staminaBoost)
        {
            if (ComprarPorcao(basePrice)) return;
            int price = CotarNaCidade(basePrice, 0);
            if (!TrySpendSolo(price))
                return;
            RegistrarCompraDaCidade(0);
            encounter.RestoreHealth(healAmount);
            stamina = Mathf.Min(MaxStamina, stamina + MaxStamina * staminaBoost);
            worldInteractive?.AddReputation(player.transform.position, 10);
            ShowWorldNotice(L($"{item} (-${price} · +{healAmount} HP)", $"{item} (-${price} · +{healAmount} Vida)"));
        }

        private bool TrySpendSolo(int amount)
        {
            if (amount <= 0)
                return true;
            if (jobs.Credits < amount)
            {
                ShowWorldNotice(L("Not enough cash!", "Dinheiro insuficiente!"));
                return false;
            }
            if (jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Purchase, amount))
            {
                effects.Play(Cue.Purchase, .28f);
                return true;
            }
            ShowWorldNotice(L("Payment could not be saved. Try again.", "Não foi possível salvar o pagamento. Tente de novo."));
            return false;
        }

        private bool RewardWorldActivity(int cash, string message)
        {
            return TryRewardWorldActivity(cash, message);
        }

        private System.Func<int,string,bool> CapturarPremioDeMinijogo(CostaFashion.Source? moda=null)
        {
            var conta=jobs.Account;
            int slot=CostaSlots.Atual;
            Vector3 local=player.transform.position;
            return (cash,mensagem)=>
            {
                // O contrato pertence à conta que completou a atividade.
                // Nunca creditar outra partida ou região depois de um erro de disco.
                if (!ReferenceEquals(conta,jobs?.Account) || slot!=CostaSlots.Atual) return true;
                if (!IsSinglePlayer) return false;
                return moda.HasValue ? RewardFashionActivity(cash,mensagem,moda.Value,local) :
                    TryRewardWorldActivity(cash,mensagem,local);
            };
        }

        private bool TryRewardWorldActivity(int cash,string message) =>
            TryRewardWorldActivity(cash,message,null);

        private bool TryRewardWorldActivity(int cash, string message, Vector3? localDaAtividade)
        {
            if (cash > 0 && !jobs.Ledger.Apply(jobs.Account, CostaLedger.Operation.Reward, cash))
            {
                ShowWorldNotice(L("Reward could not be saved.", "Não foi possível salvar a recompensa."));
                return false;
            }
            worldInteractive?.AddReputation(localDaAtividade??player.transform.position, 20);
            ShowWorldNotice(message);
            return true;
        }

        private void UpdateFootballControls()
        {
            bool focused = Application.isFocused && !leavingFootball;
            touch.Update(focused, false, football.Finished && !football.Networked, chatOnline: session.Online);
            if (focused && Pressed(openMenu, TouchControl.Menu))
            {
                ExitFootball();
                return;
            }
            if (focused && !football.Networked && football.Finished &&
                (Pressed(restart, TouchControl.Retry) || Pressed(jump, TouchControl.Jump)))
            {
                RestartSoloFootball();
                return;
            }
            CostaFootballMatch.Action actions = CostaFootballMatch.Action.None;
            if (focused && Pressed(jump, TouchControl.Jump))
                actions |= CostaFootballMatch.Action.Shoot;
            if (focused && Pressed(interact, TouchControl.Use))
                actions |= CostaFootballMatch.Action.Tap;
            if (focused && Pressed(roll, TouchControl.Roll))
                actions |= CostaFootballMatch.Action.Tackle;
            Vector2 movement = focused ? MovementInput() : Vector2.zero;
            bool sprinting = focused && Held(sprint, TouchControl.Sprint);
            if (football.Networked)
                UpdateNetworkFootball(movement, sprinting, actions);
            else
            {
                football.Tick(movement, sprinting, actions, Time.unscaledDeltaTime);
                if (!footballRewarded && football.WonSolo)
                    footballRewarded = jobs.Ledger.GrantFashion(jobs.Account, CostaFashion.Source.Football);
            }
        }

        private void RestartSoloFootball()
        {
            footballRewarded = false;
            football.Restart();
        }

        private CostaControlesHud.PausaDeAtividade pausaDoMinigame;

        private void RestaurarPausaDoMinigame(bool capturar)
        {
            if (!pausaDoMinigame.Ativa) return;
            Time.timeScale=pausaDoMinigame.Soltar(Time.timeScale);
            if (capturar) SetCursor(true);
        }

        private void CancelarMinigameDoMundo(bool capturar)
        {
            try { minigames?.CancelarSessaoVisual(); }
            catch (System.Exception erro) { Debug.LogException(erro); }
            finally { RestaurarPausaDoMinigame(capturar); }
        }

        private bool AtualizarMinigameDoMundo()
        {
            if (minigames?.BlocksWorld != true) return false;
            try { minigames.UpdateUiActivity(); }
            catch (System.Exception erro)
            {
                Debug.LogException(erro);
                CancelarMinigameDoMundo(capturar:true);
                ShowWorldNotice(L("Activity could not continue. Try again.", "A atividade foi interrompida. Tente novamente."));
                return true;
            }
            if (!minigames.BlocksWorld) RestaurarPausaDoMinigame(capturar:true);
            return true;
        }

        private void StartMinigame(System.Action startAction)
        {
            if (minigames==null || startAction==null || minigames.BlocksWorld ||
                !pausaDoMinigame.Tomar(Time.timeScale)) return;
            bool iniciou=false;
            try
            {
                Time.timeScale=0f;
                SetCursor(false);
                startAction();
                iniciou=minigames.BlocksWorld;
            }
            catch (System.Exception erro)
            {
                Debug.LogException(erro);
                ShowWorldNotice(L("Activity unavailable. Try again.", "Atividade indisponível. Tente novamente."));
            }
            finally
            {
                if (!iniciou) CancelarMinigameDoMundo(capturar:true);
            }
        }

        private struct AvisoAvariaDeCarro
        {
            private CostaVehicle carro;
            private CostaDanoVeicular.AvariaObservada amostra;
            private (CostaDanoVeicular.TipoDeAvaria Tipo,int Frente,int Tras) ultima;
            private float ate;
            private bool pt;
            private string texto;
            internal void Atualizar(CostaVehicle veiculo,bool ativo,float agora)
            {
                if(!ativo||veiculo==null||!float.IsFinite(agora)){this=default;return;}
                if(carro!=veiculo){this=default;carro=veiculo;}
                var dano=veiculo.AvariaAtual;
                var novo=amostra.Ler(dano.x,dano.y,veiculo.TireMask,veiculo.GlassMask);
                if(novo.Tipo==CostaDanoVeicular.TipoDeAvaria.Nenhuma)return;
                ultima=novo;ate=agora+2.5f;texto=null;
            }
            internal string Texto(float agora,bool portugues)
            {
                if(carro==null||agora>=ate||!float.IsFinite(agora))return "";
                if(texto!=null&&pt==portugues)return texto;
                pt=portugues;
                texto=ultima.Tipo switch{
                    CostaDanoVeicular.TipoDeAvaria.Pneu=>pt?"Avaria · Pneu furado":"Damage · Flat tire",
                    CostaDanoVeicular.TipoDeAvaria.Vidro=>pt?"Avaria · Vidro quebrado":"Damage · Broken glass",
                    CostaDanoVeicular.TipoDeAvaria.Frente=>pt?$"Frente · +{ultima.Frente}% de avaria":$"Front · +{ultima.Frente}% damage",
                    CostaDanoVeicular.TipoDeAvaria.Tras=>pt?$"Trás · +{ultima.Tras}% de avaria":$"Rear · +{ultima.Tras}% damage",
                    CostaDanoVeicular.TipoDeAvaria.Ambas=>pt?$"Avaria · Frente +{ultima.Frente}% · Trás +{ultima.Tras}%":
                        $"Damage · Front +{ultima.Frente}% · Rear +{ultima.Tras}%",
                    _=>""
                };
                return texto;
            }
        }
        private AvisoAvariaDeCarro avariaDoHudP1,avariaDoHudP2;
        private void AtualizarAvariasDoHud()
        {
            bool ativo=worldReady&&!worldLoadFailed&&!inMenu&&overlay==FieldOverlay.None&&
                !aplicativoSuspenso&&!pausedForFocus&&!trocandoSlot&&!deathScreen.BlocksGameplay;
            float agora=Time.unscaledTime;
            avariaDoHudP1.Atualizar(car,ativo,agora);
            avariaDoHudP2.Atualizar(carroP2,ativo&&secondPlayer!=null,agora);
        }
        private string AvisoDeAvariaRecente(bool segundo=false)=>segundo?
            avariaDoHudP2.Texto(Time.unscaledTime,Portuguese):avariaDoHudP1.Texto(Time.unscaledTime,Portuguese);
        private string DicaSaqueOuAvariaP1()
        {
            string original=DicaRouboDeLojaP1();
            return original.Length!=0?original:AvisoDeAvariaRecente();
        }

        private CostaVehicle incendioVizinho;
        private float avisoVizinhoAte;
        private (int Metros,int Segundos,bool Pt) chaveDoIncendioVizinho;
        private string textoDoIncendioVizinho;
        private string TextoIncendioVizinho(Vector3 posicao)
        {
            int metros=Mathf.CeilToInt(Vector3.Distance(posicao,incendioVizinho.Root.position));
            int segundos=CostaDanoVeicular.SegundosDeAviso(incendioVizinho.FuelBurnTimer,true);
            var chave=(metros,segundos,Portuguese);
            if(textoDoIncendioVizinho==null||chaveDoIncendioVizinho!=chave)
            {
                chaveDoIncendioVizinho=chave;
                textoDoIncendioVizinho=segundos>0?L($"Fire {metros} m · Move away · {segundos}s",
                    $"Incêndio a {metros} m · Afaste-se · {segundos}s"):
                    L($"Vehicle fire {metros} m away · Keep clear.",$"Incêndio a {metros} m · Afaste-se.");
            }
            return textoDoIncendioVizinho;
        }
        private bool TemAvisoIncendioVizinho(Vector3 posicao)
        {
            if(session?.Online!=false||secondPlayer!=null||inMenu||overlay!=FieldOverlay.None||pausedForFocus||aplicativoSuspenso||
                !CostaDanoVeicular.ExpostoNoInicioDoTick(car!=null,car?.IsBike==true)||
                incendioVizinho?.FuelBurning!=true||incendioVizinho==car||incendioVizinho.Root==null||!incendioVizinho.Root.gameObject.activeInHierarchy||
                Time.unscaledTime>=avisoVizinhoAte)return false;
            Vector3 d=incendioVizinho.Root.position-posicao;
            return CostaDanoVeicular.IncendioVizinhoAvisavel(d.sqrMagnitude,d.y);
        }

        private (int Segundos, bool Pt,string Botao) chaveAvisoIncendioP1, chaveAvisoIncendioP2;
        private string textoAvisoIncendioP1, textoAvisoIncendioP2;
        private string AvisoDeIncendio(CostaVehicle veiculo, bool segundo = false)
        {
            if (veiculo?.FuelBurning != true) return "";
            int segundos = CostaDanoVeicular.SegundosDeAviso(veiculo.FuelBurnTimer, session?.Online != true);
            ref var chave = ref (segundo ? ref chaveAvisoIncendioP2 : ref chaveAvisoIncendioP1);
            ref string texto = ref (segundo ? ref textoAvisoIncendioP2 : ref textoAvisoIncendioP1);
            string botao;
            if(segundo)
            {
                string layout=secondPad?.layout??"";
                bool ps=layout.IndexOf("DualShock",System.StringComparison.OrdinalIgnoreCase)>=0||
                    layout.IndexOf("DualSense",System.StringComparison.OrdinalIgnoreCase)>=0;
                botao=ps?"□":"X"; // P2 usa a face oeste, não a configuração do P1.
            }
            else
                botao=CostaUi.DicasDeToque?L("Use","Usar"):CostaUi.DicasDeControle?padBindings.Name(3):bindings.NameByKey("Vehicle");
            var atual=(segundos,Portuguese,botao);
            if(texto==null||chave!=atual)
            {
                chave=atual;
                string sair=L($"[{botao}] Exit", $"[{botao}] Sair");
                texto=segundos>0?L($"Car on fire! {sair} · {segundos}s",$"Incêndio! {sair} · {segundos}s"):
                    L($"Car on fire! {sair} now.",$"Incêndio! {sair} agora.");
            }
            return texto;
        }

        private void ShowWorldNotice(string text)
        {
            if (string.IsNullOrEmpty(text) || Time.unscaledTime < interiorNoticeUntil &&
                string.Equals(interiorNotice, text, System.StringComparison.Ordinal))
                return;
            interiorNotice = text;
            interiorNoticeUntil = Time.unscaledTime + 4.2f;
        }

        private void ClearFootInput(bool preservarMira = false)
        {
            jumpBufferedUntil = rollBufferedUntil = attackBufferedUntil = 0f;
            lastGroundedAt = -1f;
            pulsoAPe = default;
            if (!preservarMira) miraAlternada = false;
            LimparCobertura();
            CancelSlide();
        }

        private void SetCursor(bool locked)
        {
            // Result screens keep the cursor available even on return from pause or focus.
            locked = locked && !FalhaDaCampanhaAtiva && state is not (RunState.Delivered or RunState.Caught);
            if (!locked)
            {
                ClearFootInput();
                if (ParkourActive)
                    FinishParkour();
            }
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private bool IsNear(Vector3 target, float radius)
        {
            Vector3 offset = target - player.transform.position;
            return offset.x * offset.x + offset.z * offset.z <= radius * radius;
        }

        private int quadroDosEventosDoMapa = -1;

        private void AtualizarEventosDoMapa()
        {
            if (quadroDosEventosDoMapa == Time.frameCount || cityMap == null)
                return;
            quadroDosEventosDoMapa = Time.frameCount;
            if (cityMap != null)
            {
                cityMap.Alarms = session?.Alarms;
                bool sala = session?.Online == true;
                cityMap.AtualizarEventoGps31(enteredRun && !CenaLocalIsolada && !TransicaoDaSala &&
                    session?.UsesChaosRounds == false && (sala || IsSinglePlayer) ? eventoCidadeAtual : null, sala);
                Vector3? agenda = session == null ? null : ObjetivoDaSala(player != null ? player.transform.position : Vector3.zero, mapa: true);
                if (session?.RooftopRace is { } prova && RooftopCheckpoint(prova) is Vector3 portao)
                {
                    cityMap.EventPoint = portao;
                    cityMap.EventTitle = CostaParkourCourses.All[prova.city].Name;
                }
                else if (agenda.HasValue)
                {
                    cityMap.EventPoint = agenda;
                    cityMap.EventTitle = ObjetivoEntregaOrla().HasValue ? CostaEntregaOrla.Nome :
                        session.GolpeAtual?.participante == true ? CostaSession.NomeGolpe(session.GolpeAtual.id) :
                        L("Waterfront festival", "Festa da orla");
                }
                else if (session != null && session.TryMapOpportunity(out Vector3 point, out string title))
                {
                    cityMap.EventPoint = point;
                    cityMap.EventTitle = title;
                }
                else
                {
                    cityMap.EventPoint = session?.Online == true ? session.CargoEvent?.point : livingWorld?.ActiveEventPoint;
                    cityMap.EventTitle = session?.Online == true && session.CargoEvent != null
                        ? L("Valuable cargo", "Carga valiosa") : livingWorld?.ActiveEventTitle;
                }
            }
        }

        private void OnGUI()
        {
            GUISkin anterior = GUI.skin;
            GUISkin skin = CostaFonteDaInterface.SkinDeCompatibilidade(anterior);
            if (skin == null)
            {
                DesenharInterfaceDaCena();
                return;
            }
            GUI.skin = skin;
            try { DesenharInterfaceDaCena(); }
            finally { GUI.skin = anterior; }
        }

        private void DesenharInterfaceDaCena()
        {
            if (DesenharTransicaoDaCena())
                return;
            if (desconexaoControle.Ativo)
            {
                DesenharAvisoDesconexaoControle();
                if (desconexaoControle.PausaAutomatica)
                    return;
            }
            DesenharHudGta6();
            DesenharPainelContratos();
            if (TransicaoDaSala)
            {
                if (Event.current.type == EventType.Repaint)
                    DesenharCartaoDeEstado(session.Status, 1f);
                if (wasOnline && session.ReconectandoPorSuspensao && !pausedForFocus)
                {
                    var tela = SafeAreaFitter.AreaDaTela;
                    float largura = Mathf.Min(256f, tela.width * .85f);
                    if (CostaUi.Button(new Rect(tela.center.x - largura * .5f, Screen.height - tela.yMin - 72f,
                        largura, 52f), L("Cancel reconnect", "Cancelar reconexão"), GUI.skin.button))
                        cancelarRetomada = true;
                }
                return;
            }
            if (FalhaDaCampanhaAtiva)
            {
                DesenharFalhaDaCampanha();
                return;
            }
            if (prisao?.HackAtivo == true)
            {
                prisao.DesenharHack();
                return;
            }
            if (hackDaCampanha != null)
            {
                hackDaCampanha.Desenhar();
                return;
            }
            if (photoActive)
            {
                DrawPhotoMode();
                return;
            }
            if (copaDaMare != null) { DesenharCopaDaMare(); return; }
            if (mostrandoRegata) { DesenharRegata(); return; }
            if (football != null)
            {
                bool mobile = CostaUi.DicasDeToque;
                var arena = football;
                arena.Draw(gamepad,
                    mobile ? L("Jump", "Pular") : gamepad ? padBindings.Name(1) : bindings.Name(1),
                    mobile ? L("Use", "Usar") : gamepad ? padBindings.Badge(3) : bindings.Name(3),
                    mobile ? L("Roll", "Rolar") : gamepad ? padBindings.Name(2) : bindings.Name(2),
                    mobile ? L("Menu", "Menu") : gamepad ? padBindings.Name(12) : "ESC", ExitFootball, arena.Networked ? null : RestartSoloFootball);
                if (mobile && football != null)
                    touch.Draw(false, arena.Finished && !arena.Networked);
                DrawSocialToast();
                return;
            }

            if (EmCenaDoCais && !deathScreen.BlocksGameplay)
            {
                DesenharRevelacaoDoCais();
                return;
            }
            AtualizarEventosDoMapa();
            if (cinematics?.Active == true)
            {
                cinematics.Draw();
                CostaUi.DrawPointer();
                return;
            }
            if (cityTitleVisible && !titleCheckpointVisible && !TitleContinuing)
                titleBackdrop.DrawTransition();
            PintarAguaDoNaufragio();
            if (!deathScreen.BlocksGameplay)
                DesenharInterfaceComDiagnostico();
            DrawSocialToast();
            DesenharEstadoDaGravacao();
            if (!inMenu && overlay == FieldOverlay.None)
            {
                if (atmosphere != null)
                {
                    float intensidade = worldWeather.Rain * (1f - atmosphere.AbrigoDaChuva);
                    if (secondCamera == null)
                    {
                        float guardaChuva = ProtecaoDaLenteP1;
                        if (guardaChuva > 0f)
                            intensidade = CostaGuardaChuvaComunitario.ChuvaNaLente(worldWeather.Rain, atmosphere.AbrigoDaChuva, guardaChuva);
                        atmosphere.DrawLens(intensidade, menu.GraphicsPreset);
                    }
                    else
                    {
                        static Rect AreaDaLente(Camera camera)
                        {
                            Rect p = camera.pixelRect;
                            return new Rect(p.x, Screen.height - p.yMax, p.width, p.height);
                        }
                        atmosphere.DrawLens(intensidade, menu.GraphicsPreset, AreaDaLente(followCamera));
                        atmosphere.DrawLens(atmosphere.IntensidadeNaLenteP2, menu.GraphicsPreset, AreaDaLente(secondCamera));
                    }
                }
                DrawHurtVignette();
                DesenharIndicadorDeDano();
                if (policeSystem != null && CostaJuicePerseguicao.DeveDesenharOverlay(wantedLevel))
                    juicePerseguicao.DesenharOverlay(wantedLevel,
                        policeSystem.DistanciaViaturaMaisProxima(player.transform.position));
                eventosMundo?.DesenharHud(eventoCidadeAtual, followCamera);
                if (secondPlayer == null) DesenharMareAlta(0, followCamera);
                else
                {
                    DesenharMareAlta(0, followCamera);
                    DesenharMareAlta(1, secondCamera);
                }
                DrawOnlineChat();
                DrawFootballInvitation();
                transitions.DrawDiscovery();
                city?.Interiors?.DesenharPassagem();
                if (!inMenu && overlay == FieldOverlay.None)
                {
                    int pesadaSlot = arsenal.Heavy;
                    bool temPesada = pesadaSlot >= 0 && arsenal.Owned(pesadaSlot);
                    string nomePesada = temPesada ? CostaText.Weapon(pesadaSlot) : null;
                    string municaoPistola = arsenal.Slot == 0 ? $"{arsenal.Loaded}/{arsenal.Capacity}" : null;
                    string municaoPesada = temPesada && arsenal.Slot == pesadaSlot ? $"{arsenal.Loaded}/{arsenal.Capacity}" : null;
                    rodaRadial.Desenhar(Screen.width, Screen.height, radio?.CurrentTicker, temPesada, PodeSlowMoSolo,
                        nomePesada, municaoPistola, municaoPesada, rodaAbertaPorControle,
                        padBindings.PlayStation ? "L1" : "LB", CostaTvSettings.ContrasteNaTv);
                    cartaoMissao.Desenhar(Screen.width, Screen.height);
                }
                transitions.Draw();
                deathScreen.Draw();
            }
            if (TitleContinuing)
                return;
            if (inMenu || overlay != FieldOverlay.None)
                CostaUi.DrawPointer();
            else if (CostaTouch.Available && minigames?.BlocksWorld != true && !deathScreen.BlocksGameplay)
                touch.Draw(car != null || EstouNaLancha, !session.Online && (state == RunState.Caught || state == RunState.Delivered),
                    TouchNitro, TouchVehicleHop, navegando: EstouNaLancha, reinicioMissao: MostrarReinicioFrete,
                    passageiro: PassageiroNoHudTouch, disparoNoVeiculo: DisparoNoHudTouch,
                    conversar: PodeChamarDudaDaBalsa);
        }

        private float proximoLogHudMobile;

        private void DesenharInterfaceComDiagnostico()
        {
            if (!Application.isMobilePlatform)
            {
                DrawInterface();
                return;
            }
            Matrix4x4 matriz = GUI.matrix;
            Color cor = GUI.color, conteudo = GUI.contentColor, fundo = GUI.backgroundColor;
            bool habilitado = GUI.enabled;
            try
            {
                DrawInterface();
            }
            catch (System.Exception erro) when (erro is not ExitGUIException && !inMenu && overlay == FieldOverlay.None)
            {
                if (Time.unscaledTime >= proximoLogHudMobile)
                {
                    proximoLogHudMobile = Time.unscaledTime + 5f;
                    Debug.LogWarning($"HUD mobile interrompido ({Screen.width}x{Screen.height}, área {Screen.safeArea}, " +
                        $"foco {Application.isFocused}, online {session?.Online == true}): {erro}", this);
                }
            }
            finally
            {
                GUI.matrix = matriz;
                GUI.color = cor;
                GUI.contentColor = conteudo;
                GUI.backgroundColor = fundo;
                GUI.enabled = habilitado;
            }
        }

        private void UpdateSocialAndFeel()
        {
            hurtPulse = Mathf.MoveTowards(hurtPulse, 0f, Time.unscaledDeltaTime * 2.4f);
            bool online = session?.Online == true;
            if (saidaDaSalaNoToast && !online)
            {
                socialToastUntil = 0f;
                saidaDaSalaNoToast = false;
            }
            if (Time.unscaledTime < socialToastUntil)
                return;
            if (online && session.TryDequeueSaidaDaSala(out string nome))
            {
                socialToastText = L($"{nome} left the session.", $"{nome} saiu da sessão.");
                saidaDaSalaNoToast = true;
            }
            else if (CostaFriends.TryDequeueToast(out string toast))
            {
                if (!saidaDaSalaNoToast && Time.unscaledTime < socialToastUntil + 1.5f &&
                    string.Equals(socialToastText, toast, System.StringComparison.Ordinal))
                    return;
                socialToastText = toast;
                saidaDaSalaNoToast = false;
            }
            else
                return;
            socialToastUntil = Time.unscaledTime + 4.5f;
            effects?.Play(Cue.Alert, 0.2f);
        }

        private void DrawHurtVignette()
        {
            if (hurtPulse <= 0.01f || Event.current.type != EventType.Repaint)
                return;
            Color old = GUI.color;
            float alpha = hurtPulse * (CostaTvSettings.ReduzirClaroes ? .12f : .34f);
            GUI.color = new Color(0.86f, 0.12f, 0.10f, alpha);
            float w = Screen.width;
            float h = Screen.height;
            float border = Mathf.Min(w, h) * 0.045f;
            GUI.DrawTexture(new Rect(0, 0, w, border), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, h - border, w, border), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(0, border, border, h - border * 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(w - border, border, border, h - border * 2f), Texture2D.whiteTexture);
            GUI.color = old;
        }

        private void DesenharIndicadorDeDano()
        {
            if (followCamera == null || Event.current.type != EventType.Repaint)
                return;
            float agora = Time.unscaledTime;
            Rect px = followCamera.pixelRect;
            Rect area = new Rect(px.x, Screen.height - px.yMax, px.width, px.height);
            Vector2 centro = area.center;
            float menor = Mathf.Min(area.width, area.height);
            float largura = menor * 0.06f;
            float altura = menor * 0.008f;
            float raio = menor * 0.22f;
            float ganho = CostaTvSettings.ReduzirClaroes ? .45f : .8f;
            Matrix4x4 matrizAnterior = GUI.matrix;
            Color corAnterior = GUI.color;
            for (int i = 0; i < CostaIndicadorDeDano.Capacidade; i++)
            {
                float alfa = indicadorDeDano.Alfa(i, agora);
                if (alfa <= .005f) continue;
                GUI.matrix = matrizAnterior;
                GUIUtility.RotateAroundPivot(indicadorDeDano.Angulo(i), centro);
                GUI.color = new Color(0.95f, 0.25f, 0.2f, alfa * ganho);
                GUI.DrawTexture(new Rect(centro.x - largura * .5f, centro.y - raio - altura * .5f, largura, altura),
                    Texture2D.whiteTexture);
            }
            GUI.matrix = matrizAnterior;
            GUI.color = corAnterior;
        }

        private void DrawSocialToast()
        {
            if (inMenu && Time.unscaledTime < avisoDeEntradaDuplaAte)
            {
                DesenharCartaoDeEstado(L("Move to an open spot to add player 2.", "Vá para um local aberto para adicionar o jogador 2."), 1f);
                return;
            }
            if (string.IsNullOrEmpty(socialToastText) || Time.unscaledTime >= socialToastUntil
                || Event.current.type != EventType.Repaint)
                return;
            float remaining = socialToastUntil - Time.unscaledTime;
            float alpha = Mathf.Clamp01(remaining * 2f) * Mathf.Clamp01((4.5f - remaining) * 5f);
            DesenharCartaoDeEstado(socialToastText, alpha);
        }

        private readonly GUIContent cartaoEstadoConteudo = new();
        private string cacheHopTecla, cacheHopTexto, cacheVilaUse, cacheVilaTexto, cacheDetidoTexto;
        private string cacheRouboUse, cacheRouboTitulo, cacheRouboTexto, cacheReparoUse, cacheReparoTexto;
        private string cacheRenderTecla, cacheRenderTexto;
        private int cacheVilaIdx = -1, cacheDetidoSeg = -1, cacheRenderNivel = -1;
        private bool cacheHopPt, cacheVilaPt, cacheDetidoPt, cacheRouboPt, cacheReparoPt, cacheRenderPt;

        private void DesenharCartaoDeEstado(string mensagem, float alpha, bool rodape = false)
        {
            socialToastStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            Rect tela = SafeAreaFitter.AreaDaTela;
            cartaoEstadoConteudo.text = mensagem;
            float width = Mathf.Min(tela.width * .8f, Mathf.Max(205f, socialToastStyle.CalcSize(cartaoEstadoConteudo).x + 36f));
            float height = Mathf.Max(34f, socialToastStyle.CalcHeight(cartaoEstadoConteudo, width - 24f) + 14f);
            float x = tela.center.x - width * .5f;
            float y = rodape ? Screen.height - tela.yMin - height - 16f : Screen.height - tela.yMax + 18f;
            Color old = GUI.color;
            GUI.color = new Color(0.04f, 0.07f, 0.10f, 0.90f * alpha);
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture);
            GUI.color = new Color(0.18f, 0.82f, 0.80f, alpha);
            GUI.DrawTexture(new Rect(x, y, width, 3f), Texture2D.whiteTexture);
            socialToastStyle.normal.textColor = new Color(0.96f, 0.95f, 0.90f, alpha);
            GUI.color = Color.white;
            GUI.Label(new Rect(x + 12f, y + 3f, width - 24f, height - 4f), cartaoEstadoConteudo, socialToastStyle);
            GUI.color = old;
        }

        private float ultimoRumoDoMapa;
        private Transform corpoDoMarcador;
        private int quadroDoRumo = -1;

        private float MapHeading
        {
            get
            {
                // O jet tem rumo próprio. Usar a lancha estacionada aqui
                // deixava o marcador congelado/apontando para outro rumo.
                Transform entidade=EstouNaLancha?(usandoJet?modeloDoJet:modeloDaLancha):
                    car!=null?car.Root:playerModel;
                if(entidade==null)entidade=playerModel;
                if (entidade != corpoDoMarcador)
                {
                    corpoDoMarcador = entidade;
                    ultimoRumoDoMapa = entidade != null ? CostaMarcadorJogador.Angulo(entidade.forward, yaw) : yaw;
                    quadroDoRumo = -1;
                }
                if (quadroDoRumo != Time.frameCount)
                {
                    quadroDoRumo = Time.frameCount;
                    // O HUD e o mapa grande recebem a mesma amostra. Em uma
                    // cambalhota de impacto, manter o rumo físico tem prioridade.
                    if (entidade != null && (entidade != playerModel || knockbackTimer <= 0f))
                        ultimoRumoDoMapa = CostaMarcadorJogador.Angulo(entidade.forward, ultimoRumoDoMapa);
                }
                return ultimoRumoDoMapa;
            }
        }

        private void DrawFloatingIcons()
        {
            if (Event.current.type != EventType.Repaint || followCamera == null)
                return;
            Color previous = GUI.color;
            floatingIconStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 11, fontStyle = FontStyle.Bold };
            Vector3 camPos = followCamera.transform.position;
            bool recortar=GUI.matrix==Matrix4x4.identity;
            int larguraTela=Screen.width,alturaTela=Screen.height;
            for (int i = 0; i < city.HouseDoors.Length; i++)
            {
                GameObject door = city.HouseDoors[i];
                if (door == null || !door.activeInHierarchy)
                    continue;
                Vector3 point = door.transform.position + Vector3.up * 0.6f;
                float sqrDistance = (camPos - point).sqrMagnitude;
                if (sqrDistance > 784f)
                    continue;
                Vector3 screen=followCamera.WorldToScreenPoint(point);
                if(screen.z<0f||recortar&&
                    !CostaControlesHud.RotuloPodeTocarTela(screen.x,screen.y,larguraTela,alturaTela,48f,24f))
                    continue;
                // Sem raycast de elementos inteiramente atrás/fora da tela.
                // A margem conservadora inclui todos os pixels do rótulo.
                if(Physics.Linecast(camPos,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    continue;
                float distance = Mathf.Sqrt(sqrDistance);
                float alpha = Mathf.Clamp01(1f - (distance - 6f) / 22f);
                float bob = Mathf.Sin(Time.unscaledTime * 2.4f + i) * 3f;
                GUI.color = new Color(0.95f, 0.88f, 0.62f, alpha);
                GUI.Label(new Rect(screen.x - 40f, Screen.height - screen.y - 12f + bob, 80f, 16f), L("Door", "Porta"), floatingIconStyle);
            }
            GUI.color = previous;
        }

        private void DrawFloatingItemIcons()
        {
            if (Event.current.type != EventType.Repaint || followCamera == null)
                return;
            floatingItemStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 10, fontStyle = FontStyle.Bold };
            Color previous = GUI.color;
            Vector3 camPos = followCamera.transform.position;
            bool recortar=GUI.matrix==Matrix4x4.identity;
            int larguraTela=Screen.width,alturaTela=Screen.height;
            var candidatos = CostaRobberies.IconesProximos(camPos);
            for (int n = 0; n < candidatos.Total; n++)
            {
                int i = candidatos[n];
                var local = CostaRobberies.Sites[i];
                Vector3 point = local.Point + Vector3.up * 0.8f;
                float sqrDistance = (camPos - point).sqrMagnitude;
                if (sqrDistance > 400f)
                    continue;
                if (local.Casual && (!LojasNoModoLivre || !local.Aberta(InteriorHour) ||
                    local.DoJogador(session.Online ? session.ComercioRecebido : jobs.Account.comercio))) continue;
                if (!robberies.Ready(i, session.Online ? session.Sites : null)) continue;
                Vector3 screen=followCamera.WorldToScreenPoint(point);
                if(screen.z<0f||recortar&&
                    !CostaControlesHud.RotuloPodeTocarTela(screen.x,screen.y,larguraTela,alturaTela,38f,20f))
                    continue;
                // Sem raycast de elementos inteiramente atrás/fora da tela.
                // A margem conservadora inclui todos os pixels do rótulo.
                if(Physics.Linecast(camPos,point,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    continue;
                float distance = Mathf.Sqrt(sqrDistance);
                float alpha = Mathf.Clamp01(1f - (distance - 4f) / 16f);
                float bob = Mathf.Sin(Time.unscaledTime * 2f + i * 0.7f) * 2.5f;
                GUI.color = new Color(0.9f, 0.5f, 0.3f, alpha);
                GUI.Label(new Rect(screen.x - 30f, Screen.height - screen.y - 8f + bob, 60f, 14f), L("Loot", "Saque"), floatingItemStyle);
            }
            GUI.color = previous;
        }

        private void DrawInterface()
        {
            if (trocandoSlot)
                return;
            if (overlay == FieldOverlay.Heists)
            {
                DesenharPlanejadorDeGolpe();
                return;
            }
            if (overlay == FieldOverlay.Criadores23) { DesenharEstudioCriativo23(); return; }
            if (overlay == FieldOverlay.Missoes23) { DesenharEditorMissoes23(); return; }
            if (overlay == FieldOverlay.Corridas23) { DesenharCriadorDeCorridas23(); return; }
            if (overlay == FieldOverlay.Achados24) { DesenharCadernoDosAchados24(); return; }
            if (overlay == FieldOverlay.Profissoes)
            {
                DesenharGuiaDeProfissoes();
                return;
            }
            if (!CenaLocalIsolada) DesenharEntradaDoPlanejador();
            if (inMenu)
            {
                bool online = session?.Online == true;
                if (pauseMenu)
                    menu.DrawPause(CanResume(), online, deploy, resume, returnHome, session?.UsesChaosRounds == true ? null : OpenFootballLobby,
                        jobs, selectJob, onlinePanel, OwnsWeapon, touch, CanSplitScreen || secondPlayer != null ? ToggleSplitScreen : null, secondPlayer != null,
                        TemProfissaoAtiva,
                        !online && player != null ? CostaCity.RegionName(player.transform.position) : "",
                        CanResume() && PodePlanejarGolpe ? AbrirPlanejadorDeGolpe : null,
                        !CenaLocalIsolada && CanResume() && !session.UsesChaosRounds ? CampanhaAtual : null,
                        ProgressoDaPausa(), tutorialDaBalsaAtivo ? PularTutorialDaBalsa : null,
                        PodeConsultarProfissoes ? AbrirGuiaDeProfissoes : null,
                        ContextoCriativo23 && CanResume() ? AbrirEstudioCriativo23 : null,
                        tutorialDaBalsaAtivo ? ObjetivoTutorialDaBalsa() : null, tutorialDaBalsaAvulso,
                        ContratosPermitidosAgora && CanResume() ? AbrirContratosEmergentes : null);
                else
                {
                    if (TitleContinuing && Event.current.type != EventType.Repaint)
                        return;
                    Color original = GUI.color;
                    bool input = GUI.enabled;
                    if (TitleContinuing)
                    {
                        GUI.color = new Color(original.r, original.g, original.b, original.a * (1f - TitleContinueProgress));
                        GUI.enabled = false;
                    }
                    menu.Draw(CanResume() || CanContinueTitle, restartTitle, continueTitle, CanStartSoloFootball ? StartSoloFootball : null,
                        quit, jobs, selectJob, onlinePanel, OwnsWeapon, online, touch);
                    GUI.enabled = input;
                    GUI.color = original;
                }
                return;
            }
            if (overlay == FieldOverlay.Football)
            {
                DrawFootballLobby();
                return;
            }
            if (overlay == FieldOverlay.PlacarDaOrla)
            {
                DesenharPlacarDaOrla();
                return;
            }
            if (overlay == FieldOverlay.Sede)
            {
                DesenharSede();
                return;
            }
            if (overlay == FieldOverlay.Decoracao)
            {
                DesenharDecoracao();
                return;
            }
            if (overlay == FieldOverlay.JogosBairro)
            {
                DesenharJogosBairro();
                return;
            }
            if (overlay == FieldOverlay.Comercio)
            {
                DesenharComercio();
                return;
            }
            if (overlay == FieldOverlay.Investigacao)
            {
                DesenharInvestigacao();
                return;
            }
            if (overlay == FieldOverlay.Fashion)
            {
                DrawFashion();
                return;
            }
            if (overlay == FieldOverlay.Map)
            {
                bool prioridadeCriativa = AlvoCriativo23.HasValue;
                string tituloCriativo = !prioridadeCriativa ? null : MissaoCriada23Ativa
                    ? L("Created mission · next objective", "Missão criada · próximo objetivo")
                    : L("Custom race · next gate", "Corrida criada · próximo ponto");
                var rotaNoMapa = RotaVisualDaPartida(RooftopCheckpoint(session.RooftopRace));
                var encerrarLazer = ControleEncerrarLazer();
                cityMap.DrawFull(player.transform.position, MapHeading, rotaNoMapa.Obrigatorio, rotaNoMapa.Missao, closeOverlay,
                    !CenaLocalIsolada && CampanhaAtual != null ? () => OpenOverlay(FieldOverlay.Campaign) : null,
                    CenaLocalIsolada || session.UsesChaosRounds ? null : () => OpenOverlay(FieldOverlay.Provas),
                    tituloObjetivo: tituloCriativo, mostrarGps: !tutorialDaBalsaAtivo,
                    achados: PodeConsultarAchados24 ? AbrirCadernoDosAchados24 : null,
                    pontoDeVoltaLivre: encerrarLazer.acao == null ? ControlesPontoDeVolta(rotaNoMapa.Obrigatorio.HasValue) : default,
                    encerrarLazer: encerrarLazer,
                    rotaDePosto: ControlesRotaDePosto(rotaNoMapa.Obrigatorio.HasValue || rotaNoMapa.Missao.HasValue),
                    velocidadeDaCaminhada: ContextoPontoDeVolta && arsenal != null
                        ? HarborArsenal.WalkSpeed(arsenal.Slot, false) : 0f,
                    explorarLivre: ContextoPontoDeVolta && encerrarLazer.acao == null,
                    linhaDosAbrigos:ControlesDosAbrigos(rotaNoMapa.Obrigatorio.HasValue||rotaNoMapa.Missao.HasValue));
                return;
            }
            if (overlay == FieldOverlay.Especiais)
            {
                DesenharEspecial();
                return;
            }
            if (overlay == FieldOverlay.Frete)
            {
                DesenharUltimoFrete();
                return;
            }
            if (overlay == FieldOverlay.Provas)
            {
                DesenharProvas();
                return;
            }
            if (overlay == FieldOverlay.Temporada)
            {
                DesenharTemporada();
                return;
            }
            if (overlay == FieldOverlay.Banda)
            {
                DesenharBanda();
                return;
            }
            if (overlay == FieldOverlay.Campaign)
            {
                DrawCampaign();
                return;
            }
            if (overlay == FieldOverlay.Workshop)
            {
                DrawWorkshop();
                return;
            }
            if (overlay == FieldOverlay.Encontros)
            {
                DesenharEncontroAutomotivo();
                return;
            }
            if (overlay == FieldOverlay.Dealership)
            {
                DrawDealership();
                return;
            }
            if (overlay == FieldOverlay.Garage)
            {
                DrawGarage();
                return;
            }
            if (overlay == FieldOverlay.Bank)
            {
                DrawBank();
                return;
            }
            if (overlay == FieldOverlay.BancoDasMares)
            {
                DesenharBancoDasMares();
                return;
            }
            if (overlay == FieldOverlay.Elevator)
            {
                DrawElevator();
                return;
            }
            if (overlay == FieldOverlay.Shop)
            {
                gunShop.Draw(CurrentCash, arsenal, BuyWeapon, EquipWeapon, closeOverlay, PrecoDaArmaria, ConfirmacaoDaArmaria);
                return;
            }
            if (overlay == FieldOverlay.Bag || overlay == FieldOverlay.Vendor)
            {
                var lanternaDaMochila = LanternaNoPainelDaMochila();
                bagPanel.Draw(CurrentBag, CurrentCash, overlay == FieldOverlay.Vendor, SellLoot, closeOverlay,
                    lanternaDaMochila.acao, lanternaDaMochila.ligada, lanternaDaMochila.economica);
                return;
            }
            if (boliche22.Ativo)
            {
                boliche22.Desenhar();
                return;
            }
            if (minigames != null && minigames.BlocksWorld)
            {
                minigames.DrawUi();
                return;
            }
            if (Event.current.type == EventType.Repaint && menu.Diagnostico is { Visivel: true } diagnostico)
                hud.DesenharDiagnostico(diagnostico, secondPlayer != null);
            if (secondPlayer != null)
            {
                DrawSplitHud();
                return;
            }
            if (session.UsesChaosRounds)
            {
                DrawChaosRound();
                return;
            }
            if (CampaignShowcaseActive)
            {
                DrawCampaignShowcase();
            }
            if (state != RunState.Delivered && state != RunState.Caught && hud.MiniMapPressed())
            {
                OpenOverlay(FieldOverlay.Map);
                return;
            }
            if (Event.current.type != EventType.Repaint)
                return;

            DesenharConviteLocal();
            DesenharPipas();
            if (!CampanhaPrincipalPausada && campaignRunner?.BossHealth > 0)
                hud.DrawBossHealth(campaignRunner.BossHealth, CostaCampaignRunner.BossMaxHealth);
            effects.DrawCombat(followCamera, player.transform.position);
            DrawFloatingIcons();
            DrawFloatingItemIcons();
            achievements.Draw();
            hostages?.DrawHud(followCamera, soloLootSite, soloLootProgress,
                soloLootSite >= 0 ? hostages.GetLootSpeedMultiplier(soloLootSite) : 1f);
            DrawIntimidationHud();
            if (!session.Online)
                stealthHeist?.DrawHud(followCamera, NomeDoAtalho(3, "Use", "Usar"));
            if (session.Online)
                remotes.DrawNames(followCamera);

            bool escaping = state == RunState.Escape;
            if (state == RunState.Delivered || state == RunState.Caught)
            {
                bool delivered = state == RunState.Delivered;
                hud.DrawResult(delivered ? L("Cargo secure", "Carga entregue") : L("Caught", "Você foi detido"),
                    delivered
                        ? L($"Safehouse reached in {escapeSeconds:0.0} seconds.", $"Você chegou ao esconderijo em {escapeSeconds:0.0} s.")
                        : L("The police intercepted you.", "A polícia interceptou você."),
                    CostaUi.DicasDeToque ? L("Tap Retry or Menu", "Toque em Repetir ou Menu")
                        : CostaUi.DicasDeControle
                            ? L($"{NomeDoBotaoDeReinicio()}   Retry     {padBindings.Name(12)}   Pause",
                                $"{NomeDoBotaoDeReinicio()}   Reiniciar     {padBindings.Name(12)}   Pausar")
                            : L($"F5   Retry     {bindings.NameByKey("Menu")}   Pause", $"F5   Reiniciar     {bindings.NameByKey("Menu")}   Pausar"),
                    delivered ? HarborBlockout.Mint : HarborBlockout.Amber);
                return;
            }

            CostaSession.ParkourRaceView rooftopRace = session.RooftopRace;
            Vector3? parkourCheckpoint = RooftopCheckpoint(rooftopRace);
            var rotaVisual = RotaVisualDaPartida(parkourCheckpoint);
            Vector3? missionLocation = rotaVisual.Interacao;
            var navegacao = CostaRadar.Destinos(rotaVisual.Obrigatorio,
                tutorialDaBalsaAtivo ? null : cityMap.Waypoint, rotaVisual.Missao);
            Vector3? destination = navegacao.Principal;
            string objective = "";
            string fugaCoop = ObjetivoFugaDaSala();
            string entregaOrla = StatusEntregaOrla();
            string sala = StatusDaSala();
            string prova = StatusDaProva();
            string temporada = StatusTemporada();
            VistaDuplaNoHud(out string dicaDupla, out bool objetivoDupla);
            if (fugaCoop.Length > 0) objective = fugaCoop;
            else if (objetivoDupla) objective = dicaDupla;
            else if (tutorialDaBalsaAtivo)
                objective = ObjetivoTutorialDaBalsa();
            else if (AberturaAtiva)
                objective = ObjetivoDaAbertura();
            else if (temporada.Length > 0)
                objective = temporada;
            else if (chamado.Ativo)
                objective = ObjetivoChamado();
            else if (FreteAtivo)
                objective = StatusUltimoFrete();
            else if (prova.Length > 0)
                objective = prova;
            else if (Servico21Ativo)
                objective = StatusServico21();
            else if (RachaEmCurso)
                objective = StatusDoRacha();
            else if (Carga21Ativa)
                objective = StatusCarga21();
            else if (MissaoCriada23Ativa) objective = StatusMissaoCriada23;
            else if (CorridaCriada23Ativa) objective = StatusCorridaCriada23;
            else if (circuitoDoMorro31.Ativo) objective = StatusCircuito31();
            else if(mototaxiDaMare.Ativo)objective=StatusMototaxi();
            else if(treinoNaVaga.Ativo)objective=L("Parking practice · R1","Treino de estacionamento · R1");
            else if (bandejaDoMorro.Ativa) objective = StatusDaBandeja();
            else if (carrilhaoDaBrisa.Ativo) objective = StatusDoCarrilhao();
            else if (despachoDeCalado.Ativo) objective = StatusDoDespacho();
            else if (EventoSantaLuzAtivo) objective = StatusEventoSantaLuz();
            else if (BecoAtivo) objective = StatusDoBeco;
            else if (usandoJet)
                objective = StatusDoJet;
            else if (travessiaGuiada.Ativa)
                objective = StatusTravessiaGuiada();
            else if (EstouNaLancha)
                objective = Lancha.destinoIlha ? L("Sail to Heron Island", "Navegue até a Ilha das Garças")
                    : L("Return to Santa Luz", "Volte à marina de Santa Luz");
            else if (ObjetivoDoNaufragio.HasValue)
                objective = Mergulhando
                    ? objetivoHud25.Texto(CostaHudObjetivoCache.Modo.Ar,
                        Mathf.CeilToInt(session.Online ? session.ArDoMergulho : arSolo), Portuguese)
                    : MissaoDaIlha == CostaNaufragio.Etapa.Busca ? L("Dive from the island dock", "Mergulhe a partir do atracadouro")
                    : L("Return to Dona Luzia", "Volte até Dona Luzia");
            else if (rooftopRace != null)
                objective = RooftopRaceObjective(rooftopRace);
            else if (entregaOrla.Length > 0)
                objective = entregaOrla;
            else if (session.Online && session.GolpeAtual?.participante == true)
                objective = sala;
            else if (session.Online && session.CargoEvent is { } cargoEvent)
                objective = objetivoHud25.Texto(CostaHudObjetivoCache.Modo.Carga, cargoEvent.seconds, Portuguese,
                    cargoEvent.carrier > 0 ? cargoEvent.carrierName ?? "" : null);
            else if (parkourCheckpoint.HasValue)
            {
                var route = CostaParkourCourses.All[soloParkourCity];
                objective = objetivoHud25.Texto(CostaHudObjetivoCache.Modo.Parkour, soloParkourGate + 1,
                    Portuguese, TreinandoTelhados ? L("Untimed practice","Treino sem tempo") : route.Name, route.Count);
            }
            else if (session.Chaos is { } chaos)
                objective = chaos.rule == CostaChaosRule.None
                    ? objetivoHud25.Texto(CostaHudObjetivoCache.Modo.Votacao, chaos.voteSeconds, Portuguese)
                    : L("Chaos · ", "Caos · ") + CostaSession.ChaosRuleName(chaos.rule);
            else if (sideJobs != null && sideJobs.Active)
                objective = sideJobs.HudStatus;
            else if (navegacao.Gps)
                objective = cityMap.WaypointTitle;
            else if (DestinoLinha02.HasValue)
                objective = ObjetivoLinha02();
            else if (harborJob)
                objective = escaping ? L("Reach the safehouse", "Vá ao esconderijo") : L("Retrieve the case", "Recolha a maleta");
            else if (!session.Online && jobs.InProgress)
                objective = encounter.Active ? encounter.Status : jobs.Current.Title;
            else if (DestinoBanco.HasValue)
                objective = StatusBanco(EstadoBanco);
            else if (sala.Length > 0)
                objective = sala;
            else if (session.TryActivity(out _, out string activity))
                objective = activity;
            else if (!CampanhaPrincipalPausada && CurrentBag.Count == 0 && campaignRunner != null && campaignRunner.Status.Length > 0)
                objective = ObjetivoDaCampanha();
            else if (CurrentBag.Count > 0)
                objective = L("Sell loot at a fence", "Venda o saque num receptador");
            else if (OferecerFrete)
                objective = StatusUltimoFrete();

            Vector3 position = player.transform.position;
            string prompt = !objetivoDupla && dicaDupla.Length > 0 ? dicaDupla : tutorialDaBalsaAtivo ? L("Pause · Skip tutorial", "Pausa · Pular tutorial") : InteractionPrompt(position, missionLocation ?? position);
            string dicaLoja = DicaRouboDeLojaP1();
            if (dicaLoja.Length > 0)
                prompt = prompt.Length == 0 || soloLootSite >= CostaRobberies.LegacySites ? dicaLoja : $"{prompt} · {dicaLoja}";
            if (prompt.Length == 0 && car == null)
                prompt = ServicoPorto(false);
            if (prompt.Length == 0 && car == null && normalCobertura != Vector3.zero)
                prompt = espiada != Vector3.zero ? L("Peeking", "Espiando") :
                    aimingPose ? L("In cover · No opening", "Em cobertura · Sem abertura") :
                    L("In cover · Aim to peek", "Em cobertura · Mire para espiar");
            if (prompt.Length == 0 && car == null)
                prompt = venues.Prompt(position);
            if (prompt.Length == 0 && car != null && session.ChaosRule == CostaChaosRule.BouncyCars &&
                (!session.Online || session.Local.seatIndex == 0))
            {
                string hop = CostaUi.DicasDeToque ? L("Roll", "Rolar") :
                    CostaUi.DicasDeControle ? padBindings.Name(2) : bindings.Name(2);
                if (cacheHopTexto == null || cacheHopTecla != hop || cacheHopPt != Portuguese)
                {
                    cacheHopTecla = hop;
                    cacheHopPt = Portuguese;
                    cacheHopTexto = L($"{hop}  Hop", $"{hop}  Quicar");
                }
                prompt = cacheHopTexto;
            }
            // Sem destino o HUD não desenha o selo; não projetar o próprio jogador.
            Vector3 viewport = default;
            float side = 0f;
            if (destination is Vector3 target)
            {
                viewport = followCamera.WorldToViewportPoint(target + Vector3.up * 2.45f);
                side = Vector3.Dot(target - position, followCamera.transform.right);
            }
            string notice = session.Online ? session.CurrentNotice
                : robberies.Notice.Length > 0 ? robberies.Notice : jobs.Notice;
            if (Time.unscaledTime < interiorNoticeUntil && (notice.Length == 0 ||
                CostaHudTexto.ClassificarAviso(interiorNotice) == CostaHudTexto.TipoAviso.Erro &&
                CostaHudTexto.ClassificarAviso(notice) != CostaHudTexto.TipoAviso.Erro))
                notice = interiorNotice;
            bool perigoVizinho=TemAvisoIncendioVizinho(position);
            if (car?.FuelBurning == true)
                notice = AvisoDeIncendio(car);
            else if(perigoVizinho)
                notice=TextoIncendioVizinho(position);
            if(notice.Length==0)notice=session.Online?TextoUltimoDanoOnline():TextoUltimoDanoSolo();
            if (notice.Length == 0)
                notice = venues.Notice;
            if (notice.Length == 0 && traffic.NearbyEvent(position, out int incident))
                notice = incident switch
                {
                    0 => L("Temporary roadworks", "Obras temporárias na via"),
                    1 => L("Stranded vehicle ahead", "Veículo avariado à frente"),
                    _ => L("Street delivery in progress", "Entrega em andamento na via")
                };
            if (notice.Length == 0)
                notice = session.Online ? AvisoDaProcuraOnline() : pursuit ? policeSystem?.StatusBanner ?? "" : "";
            if (notice.Length == 0 && !session.Online && territories != null && territories.Banner.Length > 0)
                notice = territories.Banner;
            // Alerta muito próximo ganha do boletim de rádio, nunca do
            // incêndio, objetivo, serviço, polícia ou outro aviso já presente.
            string manobraProxima = "";
            if (notice.Length == 0)
            {
                manobraProxima = AvisoSensorDeRe(out bool urgente);
                if (urgente) notice = manobraProxima;
            }
            if(notice.Length==0)notice=AvisoDeAvariaRecente();
            if (notice.Length == 0 && car != null && IsSinglePlayer && radio != null)
            {
                notice = radio.AvisoDeTransito;
                if (notice.Length == 0 && secondPlayer == null)
                    notice = radio.AvisoDaCampanha;
            }
            if (notice.Length == 0) notice = manobraProxima;
            if (notice.Length == 0 && car?.NitroActive != true) notice = ResumoCondicaoVeicular();
            if (notice.Length == 0 && car != null && session.ChaosRule == CostaChaosRule.InfiniteNitro)
                notice = car.NitroActive ? L("NITRO BOOST", "NITRO ATIVO") : L("Infinite nitro", "Nitro infinito");
            else if (notice.Length == 0 && car != null && car.HasNitro)
            {
                bool ativo = car.NitroActive;
                string atalho = ativo ? null : CostaUi.Entrada switch
                {
                    CostaUi.Origem.Toque => "≫",
                    CostaUi.Origem.Controle => padBindings.Name(0),
                    _ => bindings.Name(0)
                };
                notice = textoConducao.Nitro(ativo, car.NitroCharge, atalho);
            }
            float clock = objetivoDupla ? VistaDupla().segundos : tutorialDaBalsaAtivo ? (treinoDaBalsa.Atrasado ? -1f : treinoDaBalsa.Restante) : rooftopRace?.seconds ?? (parkourCheckpoint.HasValue ? Mathf.Max(0, CostaParkourCourses.Duration - (Time.time - soloParkourStarted))
                : EventoSantaLuzAtivo ? provaSantaLuz.Pagamento ? -1f : provaSantaLuz.Restante
                : chamado.Ativo ? chamado.Pagar ? -1f : chamado.Segundos
                : sideJobs?.Active == true ? sideJobs.Timer
                : session.Online ? session.ActivityTime : jobs.Remaining);
            hud.DrawRun(followCamera, position, MapHeading, navegacao, viewport, side, objective, clock,
                session.Online ? session.Local.wantedLevel : wantedLevel, notice, prompt,
                session.Online ? Mathf.Max(session.Local.arrestProgress, session.Local.arrestThreat) : arrestProgress,
                car != null || EstouNaLancha, arsenal, CostaTouch.Available, gamepad, menu.HudMode, aimingPose, CurrentCash, AtalhosHudXbox(), menu.MostrarFps ? textoFpsHud : null, InteriorHour,
                menu.ReduzirMovimento, CurrentDirtyCash, session.Online,
                session.Online ? session.Local.procuraFase : policeSystem?.Fase ?? FaseProcura.Nenhuma,
                overlay == FieldOverlay.None && !inMenu && !pausedForFocus && !photoActive ? batidaDaHistoria.Visivel : default,
                avisoUrgente: car?.FuelBurning == true||perigoVizinho,
                velocidadeVeiculo: car != null ? Mathf.Abs(car.SignedSpeed) : 0f,
                despachoPolicial: audioDirector?.TextoDespachoAtual,
                faixaContrato: faixaContratoHud,
                progressoContrato: progressoContratoHud,
                destaqueContrato: destaqueContratoHud);
            if (!duoSystem.WheelOpen)
            {
                Rect segura = SafeAreaFitter.AreaDaTela;
                MostrarGuiaDeControles(new Rect(segura.x, Screen.height - segura.yMax, segura.width, segura.height));
            }
            if (!inMenu && overlay == FieldOverlay.None && duoSystem.WheelOpen)
                duoSystem.DrawWheel(jobs?.Account?.duo);
        }

        // Painel do mapa e HUD usam a mesma prioridade, sem alterar a
        // posição de interação nem o estado da missão/GPS.
        private (Vector3? Interacao, Vector3? Obrigatorio, Vector3? Missao) RotaVisualDaPartida(Vector3? parkourCheckpoint)
        {
            Vector3? missionLocation = AlvoCriativo23 ?? ObjetivoCarga21 ?? PontoServico21 ?? PontoDoRacha ?? CheckpointDaTemporada ?? CheckpointDaProva ?? parkourCheckpoint ??
                DestinoChamado ?? sideJobs?.Destination ?? AlvoDoTreinoNaVaga ?? AlvoDoCircuito31 ?? AlvoDoMototaxi ?? AlvoDaBandeja ?? PontoEventoSantaLuz ?? AlvoDoBeco ?? MissionLocation();
            Vector3? obrigatorio = DestinoFugaDaSala ?? DestinoMareAlta(0) ?? DestinoDaDupla(0) ?? DestinoDaBalsaTutorial ?? DestinoDaAbertura ?? (FreteAtivo ? DestinoFrete ?? missionLocation :
                AlvoCriativo23 ?? ObjetivoCarga21 ?? PontoServico21 ?? PontoDoRacha ?? parkourCheckpoint ?? DestinoChamado);
            // MissionLocation omite a campanha com GPS manual para não interferir
            // na interação. Repor seu ponto apenas como informação visual.
            Vector3? pontoDaMissao = missionLocation ??
                (!CampanhaPrincipalPausada && CurrentBag.Count == 0 && cityMap.Waypoint.HasValue ? campaignRunner?.Objective : null);
            return (missionLocation, obrigatorio, tutorialDaBalsaAtivo ? null : pontoDaMissao);
        }

        private CostaHudConducao textoConducao;
        private int quadrosHud, ultimosFps;
        private float segundosHud;
        private string textoFpsHud;

        private void MedirFpsDoHud()
        {
            if (!menu.MostrarFps || !worldReady || inMenu || pausedForFocus || blockingWorldLoad)
            {
                quadrosHud = 0;
                segundosHud = 0;
                textoFpsHud = null;
                return;
            }

            quadrosHud++;
            segundosHud += Time.unscaledDeltaTime;
            if (segundosHud < .5f)
                return;
            int fps = Mathf.RoundToInt(quadrosHud / segundosHud);
            if (fps != ultimosFps || textoFpsHud == null)
            {
                ultimosFps = fps;
                textoFpsHud = $"{fps} FPS";
            }
            quadrosHud = 0;
            segundosHud = 0;
        }

        private (string mapa, string mochila, string pausa) AtalhosHudXbox() =>
            CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox
                ? (padBindings.Name(10), padBindings.Name(11), padBindings.Name(12)) : default;

        private FaseProcura ultimaFaseDeBusca;
        private int segundosDeBusca = -1;
        private bool idiomaDaBusca, saqueNoAvisoDaBusca;
        private string avisoDaBusca = "";

        private void DesenharAvisoDesconexaoControle()
        {
            if (Event.current.type != EventType.Repaint) return;
            estiloDesconexao ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true,
                fontStyle = FontStyle.Bold,
                fontSize = 18
            };
            Rect tela = SafeAreaFitter.AreaDaTela;
            float cx = tela.center.x;
            float topY = Screen.height - tela.yMax;
            if (desconexaoControle.PausaAutomatica)
            {
                Color oldCol = GUI.color;
                GUI.color = new Color(0f, 0f, 0f, 0.72f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                float w = Mathf.Min(560f, tela.width * 0.86f);
                float h = 152f;
                Rect card = new(cx - w * 0.5f, topY + tela.height * 0.5f - h * 0.5f, w, h);
                GUI.color = CostaTvSettings.ContrasteNaTv ? Color.black : new Color(0.05f, 0.09f, 0.14f, 0.96f);
                GUI.DrawTexture(card, Texture2D.whiteTexture);
                GUI.color = new Color(0.95f, 0.65f, 0.25f, 1f);
                GUI.DrawTexture(new Rect(card.x, card.y, card.width, 4f), Texture2D.whiteTexture);
                GUI.color = Color.white;
                estiloDesconexao.normal.textColor = Color.white;
                string texto = desconexaoControle.AguardandoNeutro
                    ? L("Controller disconnected\nReconnect your controller to resume.",
                        "Controle desconectado\nReconecte o controle para continuar.")
                    : L("Controller reconnected\nPress A to resume.",
                        "Controle reconectado\nPressione A para continuar.");
                GUI.Label(new Rect(card.x + 24f, card.y + 18f, card.width - 48f, 76f), texto, estiloDesconexao);
                if (!desconexaoControle.AguardandoNeutro)
                {
                    CostaPadBindings.DesenharIcone(new Rect(cx - 16f, card.yMax - 46f, 32f, 30f), "A", estiloDesconexao);
                }
                GUI.color = oldCol;
            }
            else
            {
                float w = Mathf.Min(460f, tela.width * 0.75f);
                Rect bar = new(cx - w * 0.5f, topY + 14f, w, 40f);
                Color oldCol = GUI.color;
                GUI.color = new Color(0.05f, 0.09f, 0.14f, 0.92f);
                GUI.DrawTexture(bar, Texture2D.whiteTexture);
                GUI.color = new Color(1f, 0.52f, 0.34f, 1f);
                GUI.DrawTexture(new Rect(bar.x, bar.y, 4f, bar.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                estiloDesconexao.fontSize = 15;
                estiloDesconexao.normal.textColor = Color.white;
                GUI.Label(new Rect(bar.x + 12f, bar.y, bar.width - 24f, bar.height),
                    L("Controller disconnected · Reconnect to resume control",
                      "Controle desconectado · Reconecte para retomar o comando"),
                    estiloDesconexao);
                estiloDesconexao.fontSize = 18;
                GUI.color = oldCol;
            }
        }

        private static int RegiaoParaDespacho(Vector3 pos)
        {
            Vector2 plano = new(pos.x, pos.z);
            if (CostaArquipelago.Ilha.Contains(plano) || CostaArquipelago.Passarela.Contains(plano))
                return 5;
            return CostaCity.RegionAt(pos);
        }

        private string AvisoDaProcuraOnline()
        {
            var fase = session.Local.procuraFase;
            int segundos = session.Local.procuraSegundos;
            bool comSaque = session.Bag.Count > 0;
            if (fase == ultimaFaseDeBusca && segundos == segundosDeBusca && idiomaDaBusca == Portuguese &&
                saqueNoAvisoDaBusca == comSaque)
                return avisoDaBusca;
            ultimaFaseDeBusca = fase;
            segundosDeBusca = segundos;
            idiomaDaBusca = Portuguese;
            saqueNoAvisoDaBusca = comSaque;
            avisoDaBusca = fase switch
            {
                FaseProcura.Aviso => L($"PATROL RESPONDING · {segundos}s", $"PATRULHA A CAMINHO · {segundos}s"),
                FaseProcura.Contato => L("PATROL IN CONTACT", "PATRULHA EM CONTATO"),
                FaseProcura.Busca => segundos > 0 ? L($"SEARCH · {segundos}s", $"BUSCA · {segundos}s")
                    : CostaHudProcura.BuscaSemPrazo(comSaque, Portuguese),
                FaseProcura.Refugio => L("REFUGE · Hold your position", "REFÚGIO · Permaneça no ponto"),
                _ => ""
            };
            return avisoDaBusca;
        }

        private Vector3? MissionLocation()
        {
            if (DestinoFugaDaSala.HasValue) return DestinoFugaDaSala;
            if (tutorialDaBalsaAtivo) return DestinoDaBalsaTutorial;
            if (DestinoDaLancha is Vector3 cais)
                return cais;
            if (ObjetivoDoNaufragio is Vector3 naufragio)
                return naufragio;
            if (CheckpointDaTemporada is Vector3 checkpointDaTemporada)
                return checkpointDaTemporada;
            if (CheckpointDaProva is Vector3 checkpointDaProva)
                return checkpointDaProva;
            if (DestinoFrete is Vector3 frete && FreteAtivo)
                return frete;
            if (AlvoInvestigacao is Vector3 pista)
                return pista;
            if (DestinoLinha02 is Vector3 pontoDaLinha)
                return pontoDaLinha;
            if (harborJob)
                return state == RunState.Escape ? HarborBlockout.Safehouse : HarborBlockout.Cargo;
            if (!session.Online && jobs.InProgress)
                return encounter.Active ? encounter.Location(player.transform.position) : jobs.Current.Point;
            if (DestinoBanco is Vector3 banco)
                return banco;
            if (session.Online && ObjetivoDaSala(player.transform.position) is Vector3 sala)
                return sala;
            if (session.Online && session.CargoEvent is { } cargoEvent)
                return cargoEvent.point;
            if (!session.Online && !CampanhaPrincipalPausada && CampanhaAtual?.PodeIniciarPorto(CampaignProgress) == true && !harborJob)
                return CostaCampaign.EntradaPorto;
            if (session.TryActivity(out Vector3 activity, out _))
                return activity;
            if (!CampanhaPrincipalPausada && CurrentBag.Count == 0 && campaignRunner != null && !cityMap.Waypoint.HasValue
                && campaignRunner.Objective is Vector3 campaign)
                return campaign;
            if (CurrentBag.Count == 0 || cityMap.Waypoint.HasValue)
                return DestinoFrete;
            Vector3 point = player.transform.position;
            Vector3 first = CostaCity.Vendors[0];
            Vector3 second = CostaCity.Vendors[1];
            return (first - point).sqrMagnitude < (second - point).sqrMagnitude ? first : second;
        }

        private static string NomeDoBotaoDeReinicio() =>
            CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ? "Menu" : "Start";

        private string NomeDoAtalho(int slot, string toqueEn, string toquePt) =>
            CostaUi.DicasDeToque ? L(toqueEn, toquePt) : CostaUi.DicasDeControle ? padBindings.Name(slot) : bindings.Name(slot);

        private string InteractionPrompt(Vector3 position, Vector3 target)
        {
            var origem = CostaUi.Entrada;
            bool toque = origem == CostaUi.Origem.Toque, controle = origem == CostaUi.Origem.Controle;
            string use = toque ? L("Use", "Usar") : controle ? padBindings.Badge(3) : bindings.Name(3);
            string copa = DicaCopaDaMare(position, use);
            if (copa.Length > 0) return copa;
            string fugaDaSala = DicaFugaDaSala(use);
            if (fugaDaSala.Length != 0) return fugaDaSala;
            string promptChamado = PromptChamado(position, use);
            if (promptChamado.Length > 0) return promptChamado;
            string abertura = PromptDaAbertura(position, use);
            if (abertura.Length != 0) return abertura;
            if (car == null && CurrentSeat < 0 && CurrentLift < 0)
            {
                if (!CampanhaPrincipalPausada && campaignRunner?.ContatoAtivoPerto(position) == true)
                    return campaignRunner.Prompt(position, use);
                // O botão de ação abre o diário antes do palco, da loja ou da oficina.
                if (!session.Online && !CampanhaPrincipalPausada && CostaMareDeVirada.Pertence(campaignRunner?.NoEmExecucao) && CanOpenCampaign())
                    return textoConducao.Acao(use, L("Campaign", "Campanha"));
            }
            int contrato = ContratoProximo();
            if (contrato >= 0) return textoConducao.Acao(use, CostaSession.NomeGolpe(contrato));
            string ceu = DicaDoCeu22(position, use);
            if (ceu.Length > 0) return ceu;
            string jet = AvisoDoJet(use, position);
            if (jet.Length > 0) return jet;
            if (PodeJogarFutebolDaPraia22(position))
                return textoConducao.Acao(use, crouching ? L("Shooting practice", "Treino de chutes") :
                    L("Beach football · Crouch for practice", "Futebol de areia · Agache para treinar"));
            string boliche = DicaBoliche22(position, use);
            if (boliche.Length > 0) return boliche;
            string regata = DicaRegata(position, use);
            if (regata.Length > 0) return regata;
            string carrilhao = DicaCarrilhao(position, use);
            if (carrilhao.Length > 0) return carrilhao;
            string despacho = DicaDespacho(position, use);
            if (despacho.Length > 0) return despacho;
            string santaLuzViva = DicaEventoSantaLuz(use);
            if (santaLuzViva.Length != 0) return santaLuzViva;
            string aviao = DicaDoAviao(position, use);
            if (aviao.Length > 0) return aviao;
            string aves = DicaDasAves(position, use);
            if (aves.Length > 0) return aves;
            string pipa = DicaPipas(position, use);
            if (pipa.Length != 0) return pipa;
            string bandeja = DicaBandeja(position, use);
            if (bandeja.Length > 0) return bandeja;
            string mototaxi = DicaMototaxi(use);
            if (mototaxi.Length > 0) return mototaxi;
            string circuito31 = DicaCircuito31(position, use);
            if (circuito31.Length > 0) return circuito31;
            string feira = DicaDaFeiraDoBeco(position, use);
            if (feira.Length > 0) return feira;
            string achado24 = DicaDoAchado24(position, use);
            if (achado24.Length != 0) return achado24;
            string passarela = DicaPassarela(position, use);
            if (passarela.Length > 0) return passarela;
            string vistoria = DicaVistoria(position, use);
            if (vistoria.Length > 0) return vistoria;
            string portaDoPatio = DicaPortaDoEntreposto(position,use);
            if (portaDoPatio.Length > 0) return portaDoPatio;
            string freada = DicaTreinoDeFreada(use);
            if (freada.Length > 0) return freada;
            string peteca = DicaPeteca(position, use);
            if (peteca.Length > 0) return peteca;
            string avisoDeFaixa = DicaAvisoDeFaixa(position, use);
            if (avisoDeFaixa.Length > 0) return avisoDeFaixa;
            string boletim = DicaBoletim(position, use);
            if (boletim.Length > 0) return boletim;
            string bancoDasVelas = DicaBancoDasVelas(position, use);
            if (bancoDasVelas.Length > 0) return bancoDasVelas;
            string jatosDaPraca = DicaJatosDaPraca(position, use);
            if (jatosDaPraca.Length > 0) return jatosDaPraca;
            string roda = DicaDaRoda(position, use);
            if (roda.Length > 0) return roda;
            string alameda = DicaAlameda(position, use);
            if (alameda.Length > 0) return alameda;
            string monumento = DicaDoMonumento(position, use);
            if (monumento.Length > 0) return monumento;
            string guardaChuva = DicaGuardaChuva(position, use);
            if (guardaChuva.Length > 0) return guardaChuva;
            string luneta = DicaLuneta(position, use);
            if (luneta.Length > 0) return luneta;
            if (crouching && EntradaDoJet(position) is (CostaJetPasseio.Entrada.Passeio or CostaJetPasseio.Entrada.Retomar))
            {
                string passeioJet = AvisoDoJet(use, position);
                if (passeioJet.Length > 0) return passeioJet;
            }
            string naufragio = AlvoNaufragio(use);
            if (naufragio.Length > 0)
                return naufragio;
            if (Mergulhando)
                return DicaDeFolegoLivre();
            if (car == null && OferecerFrete && !FreteEmReplay && CostaComercio.Perto(position) == 0)
                return DicaDoAtendimentoNaRua(0, use, L("Snack bar / Last Delivery", "Lanchonete / Último Frete")) ??
                    textoConducao.Acao(use, L("Snack bar / Last Delivery", "Lanchonete / Último Frete"));
            string frete = PromptUltimoFrete(use);
            if (frete.Length > 0)
                return frete;
            string banco = AvisoBanco(use);
            if (banco.Length > 0)
                return banco;
            int imovelDaSala = ImovelDaSalaDisponivel(position);
            if (imovelDaSala >= 0)
            {
                if (cacheVilaTexto == null || cacheVilaIdx != imovelDaSala || cacheVilaUse != use || cacheVilaPt != Portuguese)
                {
                    cacheVilaIdx = imovelDaSala;
                    cacheVilaUse = use;
                    cacheVilaPt = Portuguese;
                    cacheVilaTexto = textoConducao.Acao(use, L($"Buy Vila {imovelDaSala + 1:00}", $"Comprar Vila {imovelDaSala + 1:00}") +
                        "  ·  " + Money(CostaJobs.Prices[imovelDaSala]));
                }
                return cacheVilaTexto;
            }
            int sede = TelaDaSede(position);
            if (sede == 1)
                return textoConducao.Acao(use, L("Clubhouse", "Sede do clube"));
            if (sede > 1 && (session.Online ? (session.FashionHomes & 1) != 0 : jobs.Owned(0)))
                return textoConducao.Acao(use, sede == 2 ? L("Decorate home", "Decorar casa") : L("Decorate garage", "Decorar garagem"));
            if (car == null && CostaSede.Perto(position, CostaSede.Boteco))
                return textoConducao.Acao(use, L("Neighborhood games", "Jogos de bairro"));
            int comercio = car == null && !session.UsesChaosRounds ? CostaComercio.Perto(position) : -1;
            if (comercio >= 0)
                return DicaDoAtendimentoNaRua(comercio, use) ?? textoConducao.Acao(use, CostaComercio.Nome(comercio));
            if (PertoDaInvestigacao())
                return CostaSede.Perto(position, CostaInvestigacao.Arquivo)
                    ? textoConducao.Acao(use, L("Waterfront archive", "Arquivo da Orla"))
                    : textoConducao.Acao(use, L("Investigate", "Investigar"));
            if (PertoDoShow())
            {
                int palco = CostaBanda.Perto(position);
                return textoConducao.Acao(use, CostaBanda.Local(palco));
            }
            string travessia = DicaDaTravessiaGuiada(position, use);
            if (travessia.Length > 0) return travessia;
            string lancha = AvisoDaLancha(use, position);
            if (lancha.Length > 0)
                return lancha;
            if (PodeAbrirInicioDoPorto())
                return textoConducao.Acao(use, L("Begin Dock Shift", "Iniciar Turno do Cais"));
            string entrega = PromptEntregaOrla(use, position);
            if (entrega.Length > 0)
                return entrega;
            string promptDaSala = PromptDaSala(use, position);
            if (promptDaSala.Length > 0)
                return promptDaSala;
            if (session.Online && session.Local.held > 0)
            {
                int held = session.Local.held;
                if (cacheDetidoTexto == null || cacheDetidoSeg != held || cacheDetidoPt != Portuguese)
                {
                    cacheDetidoSeg = held;
                    cacheDetidoPt = Portuguese;
                    cacheDetidoTexto = $"{L("Detained", "Detido")} · {held}s";
                }
                return cacheDetidoTexto;
            }
            if (vehicleMotion.Active)
                return vehicleMotion.Entering ? L("Getting in", "Entrando no veículo") : L("Getting out", "Saindo do veículo");
            string servicoVeicular = PromptServicoVeicular(use);
            if (servicoVeicular.Length > 0) return servicoVeicular;
            if (car != null && Time.unscaledTime < blockedExitUntil)
                return L("Both sides are blocked", "Saída bloqueada dos dois lados");
            if (car != null && !session.Online && encounter.Active && jobs.Current.Mode == CostaJobs.Action.DeliverVehicle
                && car == cars[jobs.Current.Vehicle] && IsNear(target, jobs.Current.Radius))
                return L("Slow down to deliver the vehicle", "Reduza a velocidade para entregar o veículo");
            if (arsenal.KnifeEquipped)
            {
                foreach (CostaNpcReactions npc in CostaNpcReactions.Active)
                {
                    if (npc != null && npc.CanExecute && (npc.transform.position - position).sqrMagnitude < 4f)
                        return textoConducao.Acao(use, L("Execute", "Executar"));
                }
            }
            if (session.CrewInteraction(position, car != null) >= 0)
            {
                if (session.CrewTask?.getaway == true)
                    return textoConducao.Acao(use, L("Hand loot to driver", "Entregar saque ao motorista"));
                return textoConducao.Acao(use, car != null ? L("Join as driver", "Entrar como motorista")
                    : L("Join as lookout", "Entrar como vigia"));
            }

            int robbery = CanReachRobbery() && !UsingContractObjective()
                ? robberies.Nearby(position) : -1;
            if (robbery >= 0)
            {
                if (!robberies.Ready(robbery, session.Online ? session.Sites : null))
                    return L("This location is restocking", "Local repondo os itens");
                if (!CurrentBag.CanLoot(robbery))
                    return L("Not enough room in the backpack", "Mochila sem espaço para o saque");
                if (session.Online && session.CrewTask is { preparing: true } order && order.site == robbery)
                    return L("Robbery preparation", "Preparação do roubo");
                if (session.Online && session.Alarms?[robbery] == true)
                    return L("Robbery in progress", "Roubo em andamento");
                if (soloLootSite == robbery && !session.Online)
                    return L("Collecting loot…", "Coletando saque…");
                string title = CostaRobberies.Sites[robbery].Name;
                if (cacheRouboTexto == null || cacheRouboUse != use || cacheRouboTitulo != title || cacheRouboPt != Portuguese)
                {
                    cacheRouboUse = use;
                    cacheRouboTitulo = title;
                    cacheRouboPt = Portuguese;
                    cacheRouboTexto = use + L(" Start robbery · ", " Iniciar roubo · ") + title;
                }
                return cacheRouboTexto;
            }

            if (CanOpenCampaign())
                return textoConducao.Acao(use, L("Campaign", "Campanha"));
            if (PodeRepararFluxo())
            {
                if (cacheReparoTexto == null || cacheReparoUse != use || cacheReparoPt != Portuguese)
                {
                    cacheReparoUse = use;
                    cacheReparoPt = Portuguese;
                    cacheReparoTexto = $"{use} {L("Repair", "Reparar")} · ${CostaSession.PrecoReparoFluxo}";
                }
                return cacheReparoTexto;
            }
            if (!session.Online && car == null && policeSystem != null &&
                policeSystem.PodeRenderSe(position, wantedLevel, true))
            {
                string holster = bindings.NameByKey("Holster");
                if (cacheRenderTexto == null || cacheRenderTecla != holster || cacheRenderNivel != wantedLevel || cacheRenderPt != Portuguese)
                {
                    cacheRenderTecla = holster;
                    cacheRenderNivel = wantedLevel;
                    cacheRenderPt = Portuguese;
                    cacheRenderTexto = Portuguese ? $"Segure {holster} Render-se (${wantedLevel * 200})" :
                        $"Hold {holster} Surrender (${wantedLevel * 200})";
                }
                return cacheRenderTexto;
            }
            if (CanDeliverChopShop())
                return textoConducao.Acao(use, L("Deliver to Chop Shop", "Entregar no Desmanche"));
            if (!session.Online && car == null && CostaMotels.FindNearby(position) >= 0)
                return DicaDaEstadia(use);
            // Só neste desenho: a consulta do porta-malas já percorreu a frota e
            // o trânsito, mesmo se não encontrou nada. A interação real consulta de novo.
            bool consultouVeiculo = !session.Online && car == null;
            CostaVehicle proximoCarro = consultouVeiculo ? NearbyVehicle() : null;
            if (proximoCarro != null && CostaTrunkSystem.IsAtTrunk(position, proximoCarro))
                return CostaTrunkSystem.PromptText(use, arsenal.Slot);
            if (PromptDomingoDaMare(use) is string domingo) return domingo;
            if (PodeAbrirEncontro(position))
                return textoConducao.Acao(use, L("Car meet", "Encontro automotivo"));
            if (car == null && PromptShowroomUltra(position,use) is string lojaUltra) return lojaUltra;
            if (CanOpenWorkshop())
                return textoConducao.Acao(use, L("Workshop", "Oficina"));
            if (CanOpenDealership())
                return textoConducao.Acao(use, L("Costa Motors Dealership", "Concessionária Costa Motors"));
            if (CanOpenGarage())
                return textoConducao.Acao(use, L("Personal Garage", "Garagem Própria"));
            if (FashionAvailable(position, out int clothesShop))
                return textoConducao.Acao(use, clothesShop >= 0 ? L("Fitting room", "Provador")
                    : L("Wardrobe", "Guarda-roupa"));
            if (PodeEncerrarTreinoDeTelhados())
                return textoConducao.Acao(use,L("End rooftop practice","Encerrar treino dos telhados"));
            int largada = NearbyParkourStart();
            if (largada >= 0)
            {
                if (session.Online)
                    return session.RooftopRace?.city == largada
                        ? textoConducao.Acao(use, L("Leave the lineup", "Sair da fila"))
                        : textoConducao.Acao(use, CostaParkourCourses.All[largada].Name);
                return textoConducao.Acao(use, EscolheuTreinoDeTelhados(largada)
                    ? L("Untimed practice","Treinar sem cronômetro")
                    : ContextoTreinoDeTelhados ? L("Start rooftop route · Crouch to practice",
                        "Percurso dos telhados · Agache para treinar")
                    : L("Start rooftop route","Iniciar percurso pelos telhados"));
            }
            if (!session.Online && car == null && grounded && !Sliding && rollClock <= 0f && livingWorld != null)
            {
                string evPrompt = livingWorld.EventPrompt(position, use, crouching);
                if (evPrompt.Length > 0)
                    return evPrompt;
            }
            string reboque21 = PromptGuinchoReal(use);
            if (reboque21.Length > 0) return reboque21;
            string carga21 = PromptCarga21(use);
            if (carga21.Length > 0) return carga21;
            string servico21 = PromptServico21(use);
            if (servico21.Length > 0) return servico21;
            string racha = PromptDeRacha(use);
            if (racha.Length > 0) return racha;
            // O comando de serviço é consumido antes da interação genérica e da
            // saída do carro. No toque/controle ambos usam o mesmo botão.
            if (car != null && sideJobs != null && (session.Online || !chamado.Ativo) && !vehicleMotion.Active)
            {
                string servico = sideJobs.Prompt(position, CanUseDrivingControls && !car.IsBike && !car.Wrecked && !car.FuelBurning,
                    use, emVeiculo: true, motoristaDaEntrega: CanUseDrivingControls, velocidade: car.Speed);
                if (servico.Length > 0)
                    return servico;
            }
            if (!session.Online && worldInteractive != null)
            {
                var node = worldInteractive.FindNearby(position, car != null);
                if (node != null)
                    return DicaTresPosicoes(node, use) ?? DicaPesqueESolte(node, use) ?? PromptPorcao(node, use) ?? worldInteractive.Prompt(node, use, InteriorHour,
                        node.PrecoBase > 0 ? CotarNaCidade(node.PrecoBase, node.CategoriaPreco) : 0);
            }
            if (car != null)
            {
                string sair = toque || controle ? use : bindings.NameByKey("Vehicle");
                return DicaDeSairDoCarro(sair);
            }
            if (!session.Online && encounter.Active)
            {
                string contractPrompt = encounter.Prompt(position, use);
                if (contractPrompt.Length > 0)
                    return contractPrompt;
            }
            if (!CampanhaPrincipalPausada && campaignRunner != null)
            {
                string campaignPrompt = campaignRunner.Prompt(position, use);
                if (campaignPrompt.Length > 0)
                    return campaignPrompt;
            }
            if (IsPolice && remotes.ArrestCandidate(position) != null)
                return textoConducao.Acao(use, L("Arrest", "Prender"));
            if (!IsPolice && CostaSession.AtVendor(position))
                return textoConducao.Acao(use, L("Sell loot", "Vender saque"));
            if (!IsPolice && IsNear(CostaCity.GunCounter, 2f))
                return textoConducao.Acao(use, L("Open gun shop", "Abrir armaria"));
            if (harborJob && state == RunState.FindCargo && IsNear(target, InteractionRadius))
                return textoConducao.Acao(use, L("Take the case", "Pegar a maleta"));
            if (!session.Online && jobs.InProgress && !encounter.Active && IsNear(target, jobs.Current.Radius))
            {
                if (jobs.Current.Mode == CostaJobs.Action.Drive)
                    return L("Cross this checkpoint in a car", "Passe por este ponto em um carro");
                if (jobs.Current.Mode != CostaJobs.Action.Checkpoint)
                    return textoConducao.Acao(use, jobs.Current.Title);
            }

            if (CostaSession.AtBank(position))
                return textoConducao.Acao(use, L("Bank ATM", "Caixa eletrônico"));
            int acaoInterior = city.Interiors.FindAction(position, CurrentSeat, CurrentLift, InteriorHour,
                out string interior, out int cabine);
            if (interior.Length > 0)
            {
                if (ContextoElevadorExpresso(cabine) &&
                    CostaInteriors.DestinoExpresso(acaoInterior,cabine,CostaInteriorPlan.Office.Levels) is int expresso && expresso >= 0)
                {
                    string destino = expresso == 0 ? L("Express to ground","Expresso ao térreo")
                        : L("Express to terrace","Expresso à cobertura");
                    return textoConducao.Acao(use,crouching ? destino :
                        L("Choose floors · Crouch for express","Escolher andar · Agache para expresso"));
                }
                if (PodeAlternarLuzesDoAndar(acaoInterior))
                    return textoConducao.Acao(use, crouching ? L("Toggle both lights", "Alternar luzes do andar") :
                        L($"{interior} · Crouch for both", $"{interior} · Agache para ambas"));
                return CurrentLift >= 0 ? interior : textoConducao.Acao(use, interior);
            }

            if (!session.Online && stealthHeist != null && stealthHeist.Prompt.Length > 0)
                return stealthHeist.Prompt;
            int property = session.Online ? -1 : jobs.NearbyProperty(position);
            if (property >= 0 && !jobs.Owned(property))
                return Portuguese ? $"{use} Comprar Vila {property + 1:00}  ·  {Money(CostaJobs.Prices[property])}" :
                    $"{use} Buy Vila {property + 1:00}  ·  {Money(CostaJobs.Prices[property])}";
            if (sideJobs != null && !EstouNaLancha && !Mergulhando && CurrentLift < 0 && CurrentSeat < 0 &&
                grounded && !ParkourActive && (session.Online || !chamado.Ativo))
            {
                string balcao = DicaBalcaoDaEntrega(position, use);
                if (balcao.Length > 0) return balcao;
                string sidePrompt = sideJobs.Prompt(position, false, use);
                if (sidePrompt.Length > 0)
                    return sidePrompt;
            }
            if (!consultouVeiculo)
                proximoCarro = NearbyVehicle();
            if (proximoCarro != null)
            {
                string vehKey = toque || controle ? use : bindings.NameByKey("Vehicle");
                if (!proximoCarro.RetiradoDoFluxo && (session.Online
                        ? CostaVehicle.IndiceDeTransito(System.Array.IndexOf(cars, proximoCarro))
                        : System.Array.IndexOf(cars, proximoCarro) < 0))
                    return textoConducao.Acao(vehKey, L("Take vehicle", "Tomar veículo"));
                if (DoLadoParaSinalizar(proximoCarro, position))
                    return crouching ? textoConducao.Acao(use, proximoCarro == carroComSinalDeParada
                        ? L("Turn parking warning off", "Apagar sinal de parada") : L("Turn parking warning on", "Ligar sinal de parada")) :
                        textoConducao.Acao(vehKey, L("Enter · Crouch for warning lights", "Entrar · Agache para sinalizar"));
                return textoConducao.Acao(vehKey, L("Enter vehicle", "Entrar no veículo"));
            }
            if (!toque && !controle && Cursor.lockState != CursorLockMode.Locked)
                return L("Click to capture the mouse", "Clique para capturar o mouse");
            string acenoDaRua=DicaAcenoDaRua(position,use);
            return acenoDaRua.Length>0?acenoDaRua:DicaLinhaDosAbrigos(position);
        }
    }
}
