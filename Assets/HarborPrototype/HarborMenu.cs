using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Profiling;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed partial class HarborMenu
    {
        private enum ScreenPage { Deploy, Loadout, Options, Jobs, Online, Achievements, Saves, Campaign, MapaInicial, ConfirmExit, Historia, ConfirmSplitExit, AjustesDupla }
        private static bool duplaLadoALado = PlayerPrefs.GetInt("CostaDuplaLadoALado", 0) == 1;
        internal static bool DuplaLadoALado => duplaLadoALado;

        internal static void DefinirOrientacaoDaDupla(bool ladoALado)
        {
            duplaLadoALado = ladoALado;
            PlayerPrefs.SetInt("CostaDuplaLadoALado", ladoALado ? 1 : 0);
            PlayerPrefs.Save();
        }

        private enum SettingsPage { Controls, Graphics, Display, Language, Accessibility, Audio }
        private static bool MenuAndroid => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android;
        private static bool MenuXbox => CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
        private static bool MenuSimplificado => MenuAndroid || MenuXbox;
        // Páginas internas não herdam o foco ou um slider de outra tela.
        // 96–102 ficam fora dos escopos normais e abaixo do deslocamento da pausa (128).
        internal int NavigationPage => page != ScreenPage.Options ? (int)page * 8 :
            ConflitoDeAtalho ? 22 : testMode ? 23 :
            settings == SettingsPage.Graphics && graphicsPage is (GraphicsPage.PacoteHd or GraphicsPage.PacoteUltra) ? 114 :
            settings == SettingsPage.Graphics && graphicsPage != GraphicsPage.Presets ? 95 + (int)graphicsPage :
            settings == SettingsPage.Display && editarHudFixo ? 98 :
            settings == SettingsPage.Controls ? (showPadBindings ? 99 : 100 + keyCategory) :
            (int)page * 8 + (int)settings;
        internal bool CameraInterna { get; private set; } = PlayerPrefs.GetInt("CostaCameraInterna", 0) == 1;
        internal bool OnlinePage => page == ScreenPage.Online;

        private static readonly Color Paper = new(0.99f, 0.96f, 0.91f);
        private static readonly Color Grey = new(0.76f, 0.84f, 0.85f);
        private static readonly Color Copper = new(0.98f, 0.66f, 0.34f);
        private static readonly Color Coral = new(0.95f, 0.42f, 0.44f);
        private static readonly Color Turquoise = new(0.57f, 0.85f, 0.76f);
        private static readonly Color Carbon = new(0.047f, 0.083f, 0.116f, 0.93f);
        private static readonly Color Line = new(0.20f, 0.34f, 0.39f, 0.64f);
        private static readonly Color Hover = new(0.11f, 0.24f, 0.32f, 0.96f);
        private static readonly Color Rail = new(0.038f, 0.058f, 0.100f, 0.86f);
        private static readonly GUIContent MeasureContent = new();

        private readonly struct MenuFrame
        {
            internal readonly Rect Safe;
            internal readonly float Scale, Width, Height;
            internal readonly bool Compact, Portrait;

            internal MenuFrame(Rect safe)
            {
                Safe = safe;
                float aspect = safe.width / safe.height;
                Compact = Application.isMobilePlatform || aspect < 1.5f;
                Portrait = aspect < 1.15f;
                Scale = Compact ? Mathf.Min(safe.width / 650f, safe.height / (MenuAndroid ? 558f : 482f), 3f)
                    : Mathf.Min(safe.width / 1010f, safe.height / 570f, 2.25f);
                Width = safe.width / Scale;
                Height = safe.height / Scale;
            }

            internal static MenuFrame Current
            {
                get
                {
                    Rect safe = SafeAreaFitter.AreaDaTela;
                    if (safe.width <= 0 || safe.height <= 0)
                        safe = new Rect(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
                    return new MenuFrame(safe);
                }
            }
        }

        internal Vector2 PreviewViewport
        {
            get
            {
                MenuFrame frame = MenuFrame.Current;
                bool stacked = frame.Portrait && page == ScreenPage.Deploy;
                float x = stacked ? 0.53f : 0.76f;
                float y = stacked ? 0.72f : 0.50f;
                return new Vector2((frame.Safe.x + frame.Safe.width * x) / Mathf.Max(1, Screen.width),
                    (frame.Safe.y + frame.Safe.height * y) / Mathf.Max(1, Screen.height));
            }
        }

        private readonly Texture2D gradient;
        private readonly Texture2D accentBar;
        private ScreenPage page;
        private float pageChanged = -2f;
        private float direcaoDaPagina = 1f;
        private float configuracaoMudouEm = -2f;
        private float direcaoConfiguracao = 1f;
        private SettingsPage settings;
        private bool editTouch;
        private enum GraphicsPage { Presets, Advanced, Diagnostics, PacoteHd, PacoteUltra }
        private GraphicsPage graphicsPage;

        internal bool VoltarEditorTouch(CostaTouch touch)
        {
            if (!editTouch)
                return false;
            editTouch = false;
            touch.CancelarEdicao();
            return true;
        }
        private readonly HarborGraphics graphics;
        private int frameCap = FrameCapValido(PlayerPrefs.GetInt("CostaFrameCap", 60));
        private bool vsync = PlayerPrefs.GetInt("CostaVSync", 0) != 0;
        private int modoTela = CostaControlesHud.ModoTelaDesktopValido(
            PlayerPrefs.GetInt("CostaModoTela", PlayerPrefs.GetInt("CostaFullscreen", 1) > 0 ? 1 : 0));
        private int ultimoModoTelaCheia = 1;
        internal bool SilenciarSegundoPlano { get; private set; } = PlayerPrefs.GetInt("CostaSilenciarSegundoPlano", 1) != 0;
        private List<(int Width, int Height)> resolucoesDisponiveis;
        private readonly CostaBindings bindings;

        private readonly CostaPadBindings padBindings;
        private bool showPadBindings;
        private bool testMode;
        private Gamepad testVibrationPad;
        private float testVibrationEnd;
        private bool testVibrationSent;
        private int keyCategory;
        private int padPage;
        private int jobPage;
        private const int JobsPerPage = 6;

        internal void SaveGraphicsIfDue() => graphics.SaveIfDue();
        internal void VincularVistaSecundaria(Camera vista) => graphics?.VincularVistaSecundaria(vista);
        internal bool MemoriaPressionada => graphics?.MemoriaPressionada == true;
        internal int AdaptiveWorldTier => graphics.WorldTier;
        internal int PressaoGrafica => graphics.PressaoGrafica;
        internal bool AdiarPreviaDoSave => graphics.AdiarPreviaDoSave;
        internal int MobileParticleTier => graphics.MobileParticleTier;
        private readonly CostaBenchmark benchmark = new();
        private bool falhouCompartilhar;
        private bool mostrarDiagnostico = PlayerPrefs.GetInt("CostaHudDiagnostico", 0) != 0;
        private bool coletandoDiagnostico;
        private ProfilerRecorder desenhosHud;
        internal CostaDiagnosticoHud Diagnostico { get; private set; }

        internal void UpdateAdaptiveResolution(bool inGameplay, CostaSession sessao, bool medirGameplay, CharacterController jogador,
            float chuva, float noite, int procurado, CostaVehicle veiculo, CostaInteriors interiores,
            CharacterController jogador2, CostaVehicle veiculo2)
        {
            int anterior = graphics.JanelaMedida;
            bool medindo = benchmark.Estado is CostaBenchmark.Etapa.NaFila or CostaBenchmark.Etapa.Aquecendo or CostaBenchmark.Etapa.Gravando;
            bool coletar = CostaDiagnosticoHud.DeveColetar(mostrarDiagnostico, medirGameplay, medindo);
            graphics.UpdateAdaptiveResolution(inGameplay, coletar || medindo);
            bool amostrar = coletar && graphics.JanelaMedida != anterior;
            // O benchmark acompanha a conexão por quadro; o HUD só a usa na virada de janela.
            bool online = (medindo || amostrar) && sessao?.Online == true;
            if (medindo)
                benchmark.Passo(medirGameplay, online, graphics, medirGameplay && jogador != null ? jogador.transform : null,
                    chuva, noite, procurado, veiculo, interiores, jogador2 != null,
                    jogador2 != null ? jogador2.transform : null, veiculo2, DuplaLadoALado);

            if (!coletar)
            {
                SuspenderDiagnostico();
                return;
            }
            if (!coletandoDiagnostico)
            {
                Diagnostico ??= new CostaDiagnosticoHud();
                desenhosHud = CostaBenchmark.AbrirContador(ProfilerCategory.Render, "Draw Calls Count");
                // Se o contador não existir, não tentar abri-lo a cada quadro.
                coletandoDiagnostico = true;
            }
            if (!amostrar) return;
            long desenhos = desenhosHud.Valid && (desenhosHud.Count > 0 || desenhosHud.WrappedAround) ? desenhosHud.LastValue : -1;
            Diagnostico.Amostrar(graphics.JanelaMedida, Portuguese, graphics.MeanFrame, graphics.Frame95, graphics.Frame99,
                graphics.CpuMs, graphics.GpuMs, graphics.EscalaDoDiagnostico, graphics.AllocatedMiB, graphics.ManagedCollections,
                desenhos, online, online && sessao.Hosting, online ? sessao.NetworkRoundTrip : null,
                online ? sessao.NetworkBytesPerSecond : 0);
        }

        internal void SuspenderDiagnostico()
        {
            if (!coletandoDiagnostico) return;
            coletandoDiagnostico = false;
            Diagnostico.Ocultar();
            desenhosHud.Dispose();
            desenhosHud = default;
        }

        internal void CancelarMedicaoInterrompida()
        {
            SuspenderDiagnostico();
            benchmark.Cancelar();
        }

        internal void InterromperMedicaoEmAndamento()
        {
            SuspenderDiagnostico();
            benchmark.InterromperEmAndamento();
        }
        internal void FlushGraphics() => graphics.Flush();
        internal void AdaptarExposicao(float exposure, bool cena) => graphics.AdaptarExposicao(exposure, cena);
        internal void PrepararFotografia(int contexto, bool telaDividida, bool corteExplicito = false) =>
            graphics.PrepararQuadro(contexto, telaDividida, corteExplicito);
        internal void SuspenderFotografia(bool telaDividida)
        {
            graphics.PrepararQuadro(3, telaDividida);
            graphics.UpdateMotionBlur(false);
            graphics.UpdateFocus(false, Vector3.zero);
        }
        internal void SetWorldHour(float? hour, HarborWeather.Conditions weather) => graphics.SetWorldHour(hour, weather);
        internal bool PodeEstiloDaFoto=>graphics.PodeEstiloDaFoto;
        internal bool MudarEstiloDaFoto(CostaFotografia.Estilo estilo)=>graphics.MudarEstiloDaFoto(estilo);
        internal float AlcanceDosDetalhes => graphics.AlcanceDosDetalhes;
        internal int MetaPraticaDeQuadros => graphics.PracticalTarget;

        internal void AlternarCameraInterna()
        {
            CameraInterna = !CameraInterna;
            PlayerPrefs.SetInt("CostaCameraInterna", CameraInterna ? 1 : 0);
        }

        internal void UpdateFocus(bool closeShot, Vector3 subject, float? aperture = null) =>
            graphics.UpdateFocus(closeShot, subject, aperture);
        internal void UpdateMotionBlur(bool inGameplay) => graphics.UpdateMotionBlur(inGameplay);
        internal int GraphicsPreset => graphics.VisualTier;
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX)
        internal Action PerfilDaCaptura(int preset) => graphics.PerfilDeCaptura(preset);
        internal int EscalaDoParFsr => graphics.FsrSupported
            ? HarborGraphics.EscalaDoPar(graphics.ActualPercent, HarborGraphics.MinActualPercent) : 0;
        internal Action PerfilDoParFsr(int escala, bool ligado) => graphics.PrepararParFsr(escala, ligado);
        internal bool ParFsrConfigurado(int escala, bool ligado) => graphics.ParFsrConfigurado(escala, ligado);
#endif
        internal bool PerfilCinematicoDisponivel => graphics.PerfilCinematicoDisponivel;
        internal int PerfilCinematico => graphics.PerfilCinematico;
        internal Action PerfilCinematicoDaFoto(int perfil) => graphics.PerfilCinematicoDaFoto(perfil);
        private bool editarHudFixo;
        internal HarborHud.Mode HudMode { get; private set; } =
            (HarborHud.Mode)Mathf.Clamp(PlayerPrefs.GetInt("CostaHudMode",
                CostaHudContexto.PlataformaAdaptada ? (int)HarborHud.Mode.Contextual : (int)HarborHud.Mode.Full), 0, 2);
        private int titleBackground = Mathf.Clamp(PlayerPrefs.GetInt("CostaCityTitle", -1), -1, 1);
        internal bool CapaInicialLeveNoXbox { get; set; }
        internal bool LiveTitle => !CapaInicialLeveNoXbox &&
            (titleBackground < 0 ? !Application.isMobilePlatform && GraphicsPreset >= 2 : titleBackground == 1);
        internal bool SavedLocationTitle => !CapaInicialLeveNoXbox && titleBackground != 0;
        internal bool LoadoutPage => page == ScreenPage.Loadout;
        internal int MirrorQualityEfetiva => CostaPerfisVisuais.OrcamentoDeEspelho(graphics.PerfilCelular, MirrorQuality);
        internal int MirrorQuality { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt("CostaMirrorQuality", 0), 0, MenuAndroid ? 3 : 4);

        internal int StreetLightBudget => graphics.StreetLightBudget;
        internal bool SombrasDePoste => graphics.SombrasDePoste;
        internal bool Ultra => graphics.UltraWorldDetail;
        internal bool FullTextures => graphics.TextureQuality == 3;
        private bool ConflitoDeAtalho => bindings.Conflict >= 0 || padBindings.Conflict >= 0;
        internal bool VoltarDoConflitoDeAtalho()
        {
            if (!ConflitoDeAtalho) return false;
            bindings.Cancel();
            padBindings.Cancel();
            return true;
        }
        internal bool CapturingKey => !ConflitoDeAtalho && (bindings.Waiting || padBindings.Waiting);
        private Rect botaoCancelarTeclaNaTela;
        private int quadroBotaoCancelarTecla = -2;

        internal void ReadBinding()
        {
            if (padBindings.Waiting)
                padBindings.Tick();
            else
            {
                // Update lê o remapeamento antes do OnGUI. Mouse 1 sobre
                // Cancelar pertence ao botão, não é um novo atalho.
                bool cancelarComMouse = quadroBotaoCancelarTecla == Time.frameCount - 1 &&
                    Mouse.current is { } mouse && mouse.leftButton.wasPressedThisFrame &&
                    botaoCancelarTeclaNaTela.Contains(CostaTouch.ScreenPoint(mouse.position.ReadValue()));
                bindings.Tick(reservarCliqueDeCancelamento: cancelarComMouse);
            }
        }
        internal void ShowDeploy() => OpenPage(ScreenPage.Deploy);
        internal void ShowJobs() => OpenPage(ScreenPage.Jobs);
        internal void ShowOnline() => OpenPage(ScreenPage.Online);
        internal bool DeployPage => page == ScreenPage.Deploy;
        internal bool LembrarFoco => !ConflitoDeAtalho && page is not (ScreenPage.ConfirmExit or ScreenPage.ConfirmSplitExit);
        private int quadroDaSaida2P = -1;
        internal bool VoltarDoHudFixo()
        {
            if (!editarHudFixo || page != ScreenPage.Options || settings != SettingsPage.Display)
                return false;
            editarHudFixo = false;
            return true;
        }
        private GUIStyle headline;
        private GUIStyle pauseHeadline;
        private GUIStyle hero;
        private GUIStyle subhead;
        private GUIStyle label;
        private GUIStyle button;
        private GUIStyle centeredButton;
        internal int SelectedWeapon { get; private set; }
        internal int SelectionVersion { get; private set; }
        private float zonaToqueAPe = Mathf.Clamp(PlayerPrefs.GetFloat("CostaToqueZonaAPe", .12f), .03f, .35f);
        private static float LerGanhoDeToque(string chave)
        {
            float anterior=CostaControlesHud.GanhoDeCameraValido(PlayerPrefs.GetFloat("HarborSensitivity",1f));
            return CostaControlesHud.GanhoDeCameraValido(PlayerPrefs.GetFloat(chave,anterior),anterior);
        }
        private float cameraToqueHorizontal=LerGanhoDeToque("CostaToqueCameraH");
        private float cameraToqueVertical=LerGanhoDeToque("CostaToqueCameraV");
        internal Vector2 GanhoCameraToque=>new(cameraToqueHorizontal,cameraToqueVertical);
        private float curvaControleAPe = Mathf.Clamp01(PlayerPrefs.GetFloat("CostaControleCurvaAPe", .35f));
        internal float ZonaToqueAPe => zonaToqueAPe;
        internal float CurvaControleAPe => curvaControleAPe;
        private float direcaoZona = Mathf.Clamp(PlayerPrefs.GetFloat("CostaDirecaoZona", .125f), .03f, .35f);
        private float direcaoGanho = Mathf.Clamp(PlayerPrefs.GetFloat("CostaDirecaoGanho", 1f), .45f, 1.8f);
        private float cameraZona = Mathf.Clamp(PlayerPrefs.GetFloat("CostaCameraZona", .16f), .03f, .35f);
        private float cameraHorizontal = GanhoLegado("CostaCameraHorizontal");
        private float cameraVertical = GanhoLegado("CostaCameraVertical");
        private float assistenciaMira = Mathf.Clamp01(PlayerPrefs.GetFloat("CostaAssistenciaMira", .55f));
        internal bool InverterY { get; private set; } = PlayerPrefs.GetInt("CostaInverterY", 0) != 0;
        internal bool TrilhaDinamica { get; private set; } = PlayerPrefs.GetInt("CostaTrilhaDinamica", 1) != 0;
        internal CurvaCameraControle CurvaCamera { get; private set; } = CostaControleXbox.CurvaValida(PlayerPrefs.GetInt("CostaCameraCurva", (int)CurvaCameraControle.Precisa));
        internal bool TravaMiraSolo { get; private set; } = PlayerPrefs.GetInt("CostaTravaMiraSolo", 1) != 0;
        private float sensibilidadeMira = CostaControlesHud.MultiplicadorMiraValido(PlayerPrefs.GetFloat("CostaSensibilidadeMira", .78f));
        internal float SensibilidadeMira => sensibilidadeMira;
        internal float FovBase { get; private set; } = CostaControlesHud.FovBaseValido(PlayerPrefs.GetFloat("CostaFovBase", CostaControlesHud.FovBasePadrao));

        private static float GanhoLegado(string chave) =>
            Mathf.Clamp(PlayerPrefs.GetFloat(chave, PlayerPrefs.GetFloat("CostaCameraGanho", 1f)), .35f, 2.1f);
        private float balancoCamera = Mathf.Clamp01(PlayerPrefs.GetFloat("CostaBalancoCamera", .65f));
        internal float ZonaDirecao => direcaoZona;
        internal float GanhoDirecao => direcaoGanho;
        internal float ZonaCamera => cameraZona;
        internal Vector2 GanhoCamera => new(cameraHorizontal, cameraVertical);
        private const string ChaveCameraHorizontalP2 = "CostaCameraHorizontalP2";
        private const string ChaveCameraVerticalP2 = "CostaCameraVerticalP2";
        private const string ChaveZonaCameraP2 = "CostaCameraZonaP2";
        private const string ChaveDirecaoP2 = "CostaDirecaoGanhoP2";
        private const string ChaveEscalaHudP2 = "CostaEscalaHudP2";
        private float cameraHorizontalP2 = Mathf.Clamp(PlayerPrefs.GetFloat(ChaveCameraHorizontalP2, GanhoLegado("CostaCameraHorizontal")), .35f, 2.1f);
        private float cameraVerticalP2 = Mathf.Clamp(PlayerPrefs.GetFloat(ChaveCameraVerticalP2, GanhoLegado("CostaCameraVertical")), .35f, 2.1f);
        private float zonaCameraP2 = Mathf.Clamp(PlayerPrefs.GetFloat(ChaveZonaCameraP2, PlayerPrefs.GetFloat("CostaCameraZona", .125f)), .03f, .35f);
        private float ganhoDirecaoP2 = Mathf.Clamp(PlayerPrefs.GetFloat(ChaveDirecaoP2, 1f), .45f, 1.8f);
        private float escalaHudP2 = Mathf.Clamp(PlayerPrefs.GetFloat(ChaveEscalaHudP2, CostaTvSettings.EscalaHud), .7f, 1.3f);
        internal float ZonaCameraP2 => zonaCameraP2;
        internal Vector2 GanhoCameraP2 => new(cameraHorizontalP2, cameraVerticalP2);
        internal float GanhoDirecaoP2 => ganhoDirecaoP2;
        internal float EscalaHudP2 => escalaHudP2;
        internal float AssistenciaMira => assistenciaMira;
        internal float BalancoCamera => CostaTvSettings.ConfortoVisual ? 0f : balancoCamera;
        internal bool AvisoSonoroEstacionamento { get; private set; } = PlayerPrefs.GetInt("CostaSomEstacionamento",1)!=0;

        internal bool VibracaoAderencia { get; private set; } = PlayerPrefs.GetInt("CostaVibracaoAderencia", 1) == 1;

        internal bool VibracaoColisao { get; private set; } = PlayerPrefs.GetInt("CostaVibracaoColisao",
            PlayerPrefs.GetInt("CostaVibracaoAderencia", 1)) == 1;

        internal float Sensitivity { get; private set; } =
            CostaControlesHud.GanhoDeCameraValido(PlayerPrefs.GetFloat("HarborSensitivity",1f));
        private int chaseLens = Mathf.Clamp(PlayerPrefs.GetInt("CostaChaseLens", 0), 0, 4);
        internal float LenteDePerseguicao => ReduzirMovimento ? 0f : chaseLens * .25f;
        internal bool ReduzirMovimento => CostaTvSettings.MovimentoReduzido(reduzirMovimentoMenu);
        internal float CameraShake { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat("CostaCameraShake", 0.65f));
        private int vibracaoDisparo = LerVibracao("Disparo");
        private int vibracaoMotor = LerVibracao("Motor");
        private int vibracaoPiso = LerVibracao("Piso");
        private int vibracaoChoque = LerVibracao("Choque");
        internal float GanhoVibracaoDisparo => vibracaoDisparo * .25f;
        internal float GanhoVibracaoMotor => vibracaoMotor * .25f;
        internal float GanhoVibracaoPiso => vibracaoPiso * .25f;
        internal float GanhoVibracaoChoque => vibracaoChoque * .25f;
        private static int LerVibracao(string grupo) => Mathf.Clamp(PlayerPrefs.GetInt("CostaPulso" + grupo, 4), 0, 4);
        internal float IntensidadeVibracao { get; private set; } = Mathf.Clamp01(PlayerPrefs.GetFloat("CostaVibracao", .75f));
        internal bool MostrarFps { get; private set; } = PlayerPrefs.GetInt("CostaMostrarFps", 0) != 0;
        internal int Velocimetro { get; private set; } = Mathf.Clamp(PlayerPrefs.GetInt("CostaVelocimetro", 0), 0, 2);

        private readonly CostaAchievements achievements;
        private readonly CostaProgression progression;
        private bool showSkills;

        internal HarborMenu(CostaBindings bindings, CostaPadBindings padBindings, Camera camera, Light sun, Volume volume, CostaAchievements achievements, CostaProgression progression)
        {
            this.bindings = bindings;
            this.padBindings = padBindings;
            this.achievements = achievements;
            this.progression = progression;
            graphics = new HarborGraphics(camera, sun, volume);
            if (MenuXbox)
            {
                // O painel Xbox só oferece os perfis de 30/60 FPS. Não reaproveite
                // opções de vídeo antigas que a interface atual não deixa editar.
                frameCap = HarborGraphics.MetaConsole(graphics.Preset == HarborGraphics.MaxPreset);
                vsync = false;
            }
            ApplyFrameSettings();
            if (HarborGraphics.PerfilLeveDoLauncher)
            {
                MirrorQuality = 1; // Explicitly off; do not override the saved mirror preference.
                Screen.SetResolution(960, 540, FullScreenMode.Windowed);
            }
            else if (!Application.isMobilePlatform && !MenuXbox)
            {
                if (modoTela > 0) ultimoModoTelaCheia = modoTela;
                int resL = PlayerPrefs.GetInt("CostaResolucaoL", 0);
                int resA = PlayerPrefs.GetInt("CostaResolucaoA", 0);
                if (resL >= 960 && resA >= 540)
                    Screen.SetResolution(resL, resA, ModoTelaParaUnity(modoTela));
                else if (PlayerPrefs.HasKey("CostaModoTela") || PlayerPrefs.GetInt("CostaFullscreen", -1) >= 0)
                    Screen.fullScreenMode = ModoTelaParaUnity(modoTela);
            }
            gradient = new Texture2D(64, 32, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var colors = new Color32[gradient.width * gradient.height];
            for (int y = 0; y < gradient.height; y++)
            {
                float vertical = y / (gradient.height - 1f);
                float edge = Mathf.Pow(Mathf.Abs(vertical * 2f - 1f), 3f) * 0.45f;
                float warmBottom = Mathf.Clamp01(1f - vertical * 2.1f);
                for (int x = 0; x < gradient.width; x++)
                {
                    float horizontal = x / (gradient.width - 1f);
                    float shade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.27f, .78f, horizontal));
                    Color baseTint = Color.Lerp(new Color(.021f, .044f, .058f),
                        new Color(.055f, .032f, .043f), warmBottom * .64f);
                    baseTint.a = Mathf.Lerp(edge, .95f, shade);
                    colors[y * gradient.width + x] = baseTint;
                }
            }
            gradient.SetPixels32(colors);
            gradient.Apply(false, true);

            accentBar = new Texture2D(64, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var barPixels = new Color32[accentBar.width];
            for (int x = 0; x < accentBar.width; x++)
            {
                float t = x / (accentBar.width - 1f);
                Color c = Color.Lerp(new Color(.46f, .77f, .69f), Turquoise, t);
                barPixels[x] = c;
            }
            accentBar.SetPixels32(barPixels);
            accentBar.Apply(false, true);
        }

        internal void Draw(bool resume, Action deploy, Action continueRun, Action football, Action quit, CostaJobs jobs, Action<int> selectJob,
            CostaOnlinePanel online, Func<int, bool> ownsWeapon, bool sessionActive, CostaTouch touch)
        {
            if (editTouch)
            {
                if (touch.DrawEditor())
                    editTouch = false;
                return;
            }

            if (headline == null)
                CreateStyles();

            Matrix4x4 original = GUI.matrix;
            MenuFrame frame = MenuFrame.Current;
            float width = frame.Width;
            float height = frame.Height - (MenuAndroid ? 61f : 0f);
            float left = frame.Safe.x;
            float topInset = Screen.height - frame.Safe.yMax;
            bool stacked = frame.Portrait && page == ScreenPage.Deploy;
            bool capa = !sessionActive && abrirCampanha != null && (DeployPage || page is ScreenPage.Campaign or ScreenPage.MapaInicial);
            float x = frame.Compact ? 24 : 242;
            float top = MenuAndroid ? 31 : frame.Compact ? 88 : Mathf.Max(105, height * 0.18f);
            if (stacked)
                top = Mathf.Max(134, height * .51f);
            if (capa)
                DesenharHorizonte(LiveTitle || SavedLocationTitle && CostaSlots.Continuacao(jobs.Account).Ponto != null);
            else if (stacked)
            {
                Matrix4x4 rotate = Matrix4x4.TRS(new Vector3(0, Screen.height, 0),
                    Quaternion.Euler(0, 0, -90), Vector3.one);
                GUI.matrix = original * rotate;
                GUI.DrawTexture(new Rect(0, 0, Screen.height, Screen.width), gradient);
                GUI.matrix = original;
            }
            else
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), gradient);

            GUI.matrix = original * Matrix4x4.TRS(new Vector3(left, topInset, 0),
                Quaternion.identity, new Vector3(frame.Scale, frame.Scale, 1));
            bool inputEnabled = GUI.enabled;
            GUI.enabled = inputEnabled && !(OnlinePage && online.TextEntryOpen) &&
                !(page == ScreenPage.Options && (CapturingKey || ConflitoDeAtalho));
            if (!capa)
                DrawNavigation(frame, sessionActive, quit);
            GUI.enabled = inputEnabled;

            float offset = capa ? 0f : PageOffset();
            top += offset;
            CostaUi.FocusOffsetY = offset;
            if (!capa && page != ScreenPage.Options)
                DecorarTransicao(new Rect(x, top - offset - 5f, Mathf.Min(width - x - 24, 586), 2),
                    pageChanged, direcaoDaPagina);
            if (capa && page == ScreenPage.MapaInicial)
                DesenharMapaInicial(frame, jobs);
            else if (capa)
            {
                DesenharInicio(frame, frame.Height, jobs, football, quit, online);
            }
            else if (page == ScreenPage.Options)
                DrawOptions(frame, false);
            else if (DeployPage)
                DrawDeploy(x, Mathf.Min(stacked ? top : top + (height - top) * .21f, height - 257f),
                    resume, sessionActive, deploy, continueRun, football);
            else
                DrawPage(x, top, height, jobs, selectJob, online, ownsWeapon, sessionActive, continueRun);

            CostaUi.FocusOffsetY = 0;
            if (MenuXbox && !DeployPage && !(capa && page == ScreenPage.Campaign))
                DesenharVoltarXbox(frame);
            GUI.matrix = original;
        }

        internal void DrawPause(bool resume, bool sessionActive, Action deploy, Action continueRun,
            Action home, Action football, CostaJobs jobs, Action<int> selectJob, CostaOnlinePanel online,
            Func<int, bool> ownsWeapon, CostaTouch touch, Action splitScreen, bool splitActive, bool servicoAtivo, string regiao, Action planejarGolpe,
            CostaCampaign historia, CostaCampaign.Progress progresso, Action pularTutorial = null, Action profissoes = null, Action estudioCriativo = null,
            string objetivoTutorial = null, bool tutorialAvulso = false, Action contratos = null)
        {
            if (editTouch)
            {
                if (touch.DrawEditor())
                    editTouch = false;
                return;
            }

            // A capa não tem conteúdo de pausa: página Campaign herdada volta ao Deploy.
            if (page == ScreenPage.Campaign)
                ShowDeploy();

            if (headline == null)
                CreateStyles();

            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(0.015f, 0.032f, 0.045f, 0.64f));
            MenuFrame frame = MenuFrame.Current;
            Matrix4x4 original = GUI.matrix;
            GUI.matrix = original * Matrix4x4.TRS(new Vector3(frame.Safe.x, Screen.height - frame.Safe.yMax, 0),
                Quaternion.identity, new Vector3(frame.Scale, frame.Scale, 1));

            if (page == ScreenPage.Options)
            {
                DrawOptions(frame, true);
                if (MenuXbox)
                    DesenharVoltarXbox(frame);
                GUI.matrix = original;
                return;
            }

            if (pularTutorial != null && DeployPage)
            {
                float tx = (frame.Width - 410f) * .5f, ty = (frame.Height - 272f) * .5f;
                Cartao(new Rect(tx, ty, 410, 272), Enseada, 14);
                Text(new Rect(tx + 22, ty + 16, 366, 40), L("Last ferry", "Última balsa"), subhead, Paper);
                textoHistoria ??= Style(MenuXbox ? 18 : 16, FontStyle.Normal, true);
                Text(new Rect(tx + 22, ty + 57, 366, 42),
                    objetivoTutorial ?? L("Learn at your own pace.", "Aprenda no seu ritmo."), textoHistoria, Grey);
                if (MenuButton(new Rect(tx + 22, ty + 105, 366, 48), L("Resume", "Continuar"), true, true, 2484))
                    continueRun();
                string sairDoTreino = tutorialAvulso ? L("End practice", "Encerrar treino") :
                    L("Skip to the campaign", "Pular para a campanha");
                if (MenuButton(new Rect(tx + 22, ty + 161, 366, 44), sairDoTreino, false, true, 2485))
                    pularTutorial();
                if (MenuButton(new Rect(tx + 22, ty + 214, 172, 39), L("Options", "Opções"), false, true, 2486))
                    OpenPage(ScreenPage.Options);
                if (MenuButton(new Rect(tx + 216, ty + 214, 172, 39), L("Main menu", "Menu principal"), false, true, 2487))
                    home();
                GUI.matrix = original;
                return;
            }

            if (page == ScreenPage.AjustesDupla)
            {
                if (splitActive) DesenharAjustesDaDupla(frame);
                else ShowDeploy();
                GUI.matrix = original;
                return;
            }

            if (page == ScreenPage.ConfirmSplitExit)
            {
                DesenharSaidaDaDupla(frame, splitActive, splitScreen);
                GUI.matrix = original;
                return;
            }

            if (page == ScreenPage.ConfirmExit)
            {
                // Manter o foco inicial na opção segura e deixar B/Esc voltar à pausa.
                float x0 = (frame.Width - 494f) * .5f, y0 = (frame.Height - 166f) * .5f;
                Cartao(new Rect(x0, y0, 494, 166), Enseada, 12);
                Text(new Rect(x0 + 18, y0 + 15, 458, 34), L("Leave this job?", "Sair do serviço?"), subhead, Paper);
                Text(new Rect(x0 + 18, y0 + 54, 458, 34), L("The current job will end.", "O serviço em andamento será encerrado."), label, Grey);
                if (MenuButton(new Rect(x0 + 18, y0 + 102, 224, 46), L("Back to pause", "Voltar à pausa"), true, true, 7860))
                    ShowDeploy();
                else if (MenuButton(new Rect(x0 + 252, y0 + 102, 224, 46), L("End job and exit", "Encerrar e sair"), false, true, 7861))
                {
                    ShowDeploy();
                    home();
                }
                GUI.matrix = original;
                return;
            }

            folhaAtiva = DeployPage;
            var folha = new CostaControlesHud.FolhaDePausa(frame.Width, frame.Height, MenuAndroid, MenuXbox,
                DeployPage, splitScreen != null, profissoes != null || estudioCriativo != null || contratos != null);
            float lateral = CostaPainelDaOrla.ColunaDePausa(folha, frame.Width, DeployPage);
            var matrizDaTela = GUI.matrix;
            GUI.matrix = matrizDaTela * Matrix4x4.TRS(new Vector3(folha.X - lateral * folha.Escala * .5f, folha.Y + PageOffset(), 0),
                Quaternion.identity, new Vector3(folha.Escala, folha.Escala, 1));
            float cardWidth = folha.Largura, cardHeight = folha.Altura;
            const float top = 0;
            float x = lateral + 16;
            CostaUi.FocusOffsetY = 0;
            Cartao(new Rect(0, top, cardWidth + lateral, cardHeight), Enseada, 14);
            Fill(new Rect(0, top, cardWidth + lateral, 1), Line);
            Fill(new Rect(x, top, 48f, 2), VerdeDaCapa);
            DecorarTransicao(new Rect(0, top, cardWidth + lateral, 2), pageChanged, direcaoDaPagina);

            if (DeployPage)
            {
                float largura = cardWidth - 32;
                float coluna = (largura - 10) * .5f;
                float direita = x + coluna + 10;
                float linha = folha.Linha, passo = folha.Passo, alturaBotao = passo - 7;
                DesenharContextoDaPausa(folha, lateral, sessionActive, servicoAtivo, splitActive, regiao,
                    jobs, historia, progresso);
                Rect primary = new(x, folha.Primario, largura, MenuAndroid ? 57 : 51);
                if (MenuButton(primary, resume ? L("Resume", "Continuar") : L("Try again", "Tentar de novo"), true, foco: 2470))
                    (resume ? continueRun : deploy)();

                if (MenuButton(new Rect(x, linha, coluna, alturaBotao), L("Options", "Opções"), false, foco: 2471))
                    OpenPage(ScreenPage.Options);
                if (MenuButton(new Rect(direita, linha, coluna, alturaBotao), L("Loadout", "Equipamento"), false, foco: 2472))
                    OpenPage(ScreenPage.Loadout);
                Rect activity = new(x, linha + passo, coluna, alturaBotao);
                bool duasAcoes = !sessionActive || football != null;
                if (sessionActive && football != null && MenuButton(activity, L("Beach football", "Futebol de areia"), false, foco: 2473))
                    football();
                else if (!sessionActive && MenuButton(activity, L("Jobs", "Missões"), false, foco: 2474))
                    ShowJobs();
                if (MenuButton(new Rect(duasAcoes ? direita : x, linha + passo,
                        duasAcoes ? coluna : largura, alturaBotao), "Multiplayer", false, foco: 2475))
                    ShowOnline();
                if (MenuButton(new Rect(x, linha + 2 * passo, planejarGolpe == null ? largura : coluna, alturaBotao), L("Achievements", "Conquistas"), false, foco: 2476))
                    OpenPage(ScreenPage.Achievements);
                if (planejarGolpe != null && MenuButton(new Rect(direita, linha + 2 * passo, coluna, alturaBotao),
                        L("Plan heist", "Planejar golpe"), false, foco: 2477))
                    planejarGolpe();
                if (splitScreen != null && MenuButton(new Rect(x, linha + 3 * passo, coluna, alturaBotao),
                        CostaInterfaceNativa.ConfirmacaoDaDupla.Acao(splitActive), false, foco: 7862))
                {
                    if (splitActive)
                    {
                        quadroDaSaida2P = Time.frameCount;
                        OpenPage(ScreenPage.ConfirmSplitExit);
                    }
                    else
                        splitScreen();
                }
                if (splitScreen != null && MenuButton(new Rect(direita, linha + 3 * passo, coluna, alturaBotao),
                        splitActive ? L("Split screen settings", "Ajustes da tela dividida") :
                        duplaLadoALado ? L("Split: side by side", "Tela: lado a lado") :
                            L("Split: stacked", "Tela: uma em cima"), false, foco: 7865))
                {
                    if (splitActive) OpenPage(ScreenPage.AjustesDupla);
                    else DefinirOrientacaoDaDupla(!duplaLadoALado);
                }
                float ultima = linha + (splitScreen != null ? 4 : 3) * passo;
                if (profissoes != null || estudioCriativo != null || contratos != null)
                {
                    int qtdLinha = (profissoes != null ? 1 : 0) + (estudioCriativo != null ? 1 : 0) + (contratos != null ? 1 : 0);
                    float esp = 8f;
                    float lItem = qtdLinha == 1 ? largura : (largura - esp * (qtdLinha - 1)) / qtdLinha;
                    float cx = x;
                    if (profissoes != null)
                    {
                        if (MenuButton(new Rect(cx, ultima, lItem, alturaBotao),
                            L("Professions", "Profissões"), false, true, 7852)) profissoes();
                        cx += lItem + esp;
                    }
                    if (estudioCriativo != null)
                    {
                        if (MenuButton(new Rect(cx, ultima, lItem, alturaBotao),
                            L("Creator Studio", "Estúdio de criação"), false, true, 7853)) estudioCriativo();
                        cx += lItem + esp;
                    }
                    if (contratos != null && MenuButton(new Rect(cx, ultima, lItem, alturaBotao),
                        L("Contracts", "Contratos"), false, true, 7854)) contratos();
                    ultima += passo;
                }
                bool separarHistoria = lateral > 0 && historia != null;
                Rect campanha = separarHistoria ? new Rect(16, ultima, lateral - 32, alturaBotao)
                    : new Rect(x, ultima, coluna, alturaBotao);
                if (historia != null && MenuButton(campanha, L("Campaign", "Campanha"), false, true, 7850))
                {
                    abaHistoria = 0;
                    fichas = new CostaFichas(historia);
                    missaoHistoria = fichas.Atual(progresso);
                    OpenPage(ScreenPage.Historia);
                }
                bool saidaInteira = historia == null || separarHistoria;
                Rect saida = new(saidaInteira ? x : direita, ultima, saidaInteira ? largura : coluna, alturaBotao);
                if (servicoAtivo)
                    Fill(new Rect(saida.x + 4, saida.y - 3, saida.width - 8, 2), Coral);
                if (MenuButton(saida, L("Main menu", "Menu principal"), false, true, 7851))
                {
                    if (servicoAtivo)
                        OpenPage(ScreenPage.ConfirmExit);
                    else
                        home();
                }
            }
            else
            {
                if (!(OnlinePage && online.TextEntryOpen) &&
                    MenuButton(new Rect(x, top + 12, 150, 35), L("Back to pause", "Voltar à pausa"), false))
                    ShowDeploy();
                else if (page == ScreenPage.Historia && historia != null)
                    DesenharHistoria(historia, progresso, continueRun, planejarGolpe);
                else
                    DrawPage(x, top + 50, cardHeight, jobs, selectJob, online, ownsWeapon, sessionActive, continueRun);
            }

            folhaAtiva = false;
            CostaUi.FocusOffsetY = 0;
            GUI.matrix = matrizDaTela;
            if (MenuXbox)
                DesenharVoltarXbox(frame);
            GUI.matrix = original;
        }

        private void DesenharAjustesDaDupla(MenuFrame frame)
        {
            const float w = 536f, h = 318f;
            float x = (frame.Width - w) * .5f, y = (frame.Height - h) * .5f;
            Cartao(new Rect(x, y, w, h), Enseada, 12);
            x += 18f;
            if (MenuButton(new Rect(x, y + 16, w - 36f, 40),
                    duplaLadoALado ? L("Split: side by side", "Tela: lado a lado") :
                        L("Split: stacked", "Tela: uma em cima"), false, foco: 7865))
                DefinirOrientacaoDaDupla(!duplaLadoALado);
            AjusteControle(x, y + 72, L("P2 horizontal look", "P2 · Câmera horizontal"),
                ChaveCameraHorizontalP2, ref cameraHorizontalP2, .35f, 2.1f);
            AjusteControle(x + 256, y + 72, L("P2 vertical look", "P2 · Câmera vertical"),
                ChaveCameraVerticalP2, ref cameraVerticalP2, .35f, 2.1f);
            AjusteControle(x, y + 130, L("P2 camera deadzone", "P2 · Zona morta da câmera"),
                ChaveZonaCameraP2, ref zonaCameraP2, .03f, .35f);
            AjusteControle(x + 256, y + 130, L("P2 steering sensitivity", "P2 · Sensibilidade da direção"),
                ChaveDirecaoP2, ref ganhoDirecaoP2, .45f, 1.8f);
            AjusteControle(x, y + 188, L("P2 HUD size", "P2 · Tamanho do HUD"),
                ChaveEscalaHudP2, ref escalaHudP2, .7f, 1.3f);
            if (MenuButton(new Rect(x, y + 260, 228, 39), L("Back to pause", "Voltar à pausa"), true, foco: 7866))
                ShowDeploy();
            if (MenuButton(new Rect(x + 256, y + 260, 228, 39), L("P1 options", "Opções do P1"), false, foco: 7867))
                OpenPage(ScreenPage.Options);
            if (MenuXbox) DesenharVoltarXbox(frame);
        }

        private void DesenharSaidaDaDupla(MenuFrame frame, bool splitActive, Action splitScreen)
        {
            var estado = CostaInterfaceNativa.ConfirmacaoDaDupla.Avaliar(splitActive, splitScreen != null,
                quadroDaSaida2P, Time.frameCount);
            if (estado == CostaInterfaceNativa.ConfirmacaoDaDupla.Estado.Invalidada)
            {
                // Outra tela pode ter encerrado a dupla durante uma reconexão.
                // Não interprete a confirmação antiga como pedido de um novo P2.
                ShowDeploy();
                return;
            }
            var card = new CostaInterfaceNativa.ConfirmacaoDaDupla(frame.Width, frame.Height, MenuXbox);
            const float largura = CostaInterfaceNativa.ConfirmacaoDaDupla.Largura;
            const float botao = CostaInterfaceNativa.ConfirmacaoDaDupla.LarguraBotao;
            const float altura = CostaInterfaceNativa.ConfirmacaoDaDupla.AlturaBotao;
            const float margem = CostaInterfaceNativa.ConfirmacaoDaDupla.Margem;
            const float linha = CostaInterfaceNativa.ConfirmacaoDaDupla.Linha;
            const float intervalo = CostaInterfaceNativa.ConfirmacaoDaDupla.Intervalo;
            float x = card.X + margem, y = card.Y;
            Cartao(new Rect(card.X, y, largura, CostaInterfaceNativa.ConfirmacaoDaDupla.Altura), Enseada, 12);
            Text(new Rect(x, y + 16, largura - 2 * margem, 34), CostaInterfaceNativa.ConfirmacaoDaDupla.Pergunta, subhead, Paper);
            Text(new Rect(x, y + 55, largura - 2 * margem, 46), CostaInterfaceNativa.ConfirmacaoDaDupla.Aviso, label, Grey);
            bool habilitado = GUI.enabled;
            GUI.enabled = habilitado && estado == CostaInterfaceNativa.ConfirmacaoDaDupla.Estado.Pronta;
            bool cancelar = MenuButton(new Rect(x, y + linha, botao, altura),
                CostaInterfaceNativa.ConfirmacaoDaDupla.Cancelar, true, true, 7863);
            bool sair = !cancelar && MenuButton(new Rect(x + botao + intervalo, y + linha, botao, altura),
                CostaInterfaceNativa.ConfirmacaoDaDupla.Confirmar, false, true, 7864);
            GUI.enabled = habilitado;
            if (cancelar || sair)
                ShowDeploy();
            if (sair)
                splitScreen();
            if (MenuXbox)
                DesenharVoltarXbox(frame);
        }

        private GUIStyle detalhePausa, detalhePausaCompacta;
        private string etapaDaPausa;
        private (int etapa, int total, bool pt) dadosDaPausa;

        private void DesenharContextoDaPausa(CostaControlesHud.FolhaDePausa folha, float lateral, bool online,
            bool servico, bool dividido, string regiao, CostaJobs jobs, CostaCampaign historia, CostaCampaign.Progress progresso)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool contrato = jobs.InProgress && jobs.Active < CostaJobs.List.Length && !jobs.RegistroDePremioPendente;
            var contexto = CostaPainelDaOrla.Pausa(servico, online, contrato, historia != null && progresso?.node != null);
            string titulo, detalhe;
            int etapa = -1, total = 0;
            switch (contexto)
            {
                case CostaPainelDaOrla.Contexto.Servico:
                    titulo = L("Job in progress", "Serviço em curso");
                    detalhe = L("Leaving ends this job.", "Sair encerra o serviço.");
                    break;
                case CostaPainelDaOrla.Contexto.Online:
                    titulo = L("Multiplayer", "Multijogador");
                    detalhe = L("The world keeps moving while you use this menu.",
                        "A partida continua enquanto você usa o menu.");
                    break;
                case CostaPainelDaOrla.Contexto.Contrato:
                    var trabalho = CostaJobs.List[jobs.Active];
                    titulo = trabalho.Title;
                    etapa = jobs.StepNumber - 1;
                    total = trabalho.Steps.Length;
                    detalhe = jobs.Current.Title ?? L("Job board", "Quadro de missões");
                    break;
                case CostaPainelDaOrla.Contexto.Campanha:
                    var no = historia.Current(progresso);
                    titulo = no.Title;
                    if (progresso.node == no.id)
                    {
                        // A cópia da pausa traz o índice real do runner (-1 se está fora de missão).
                        etapa = progresso.stage;
                        total = no.stages?.Length ?? 0;
                    }
                    detalhe = etapa >= 0 && etapa < total ? no.stages[etapa]?.Title : null;
                    detalhe ??= L("Campaign", "Campanha");
                    break;
                default:
                    titulo = L("Free roam", "Modo livre");
                    detalhe = regiao;
                    break;
            }

            float x = lateral + 16, w = folha.Largura - 32, y = folha.Primario - 97;
            string situacao = online ? L("Online session is still running", "Sessão multiplayer em andamento") :
                servico ? detalhe : lateral > 0 || contexto == CostaPainelDaOrla.Contexto.Livre ? regiao : titulo;
            Text(new Rect(x + 2, y, w - 4, 55), online ? L("Match menu", "Menu da partida") :
                L("Paused", "Pausa"), pauseHeadline, Paper);
            Color destaque = online || servico ? Copper : Grey;
            bool etapaValida = etapa >= 0 && etapa < total;
            bool contextoCompacto = lateral <= 0f && (servico || contexto is
                CostaPainelDaOrla.Contexto.Campanha or CostaPainelDaOrla.Contexto.Contrato);
            if (contextoCompacto)
            {
                // Na pausa sem coluna lateral, mantenha a etapa/aviso acima de Continuar.
                string tituloCurto = online ? situacao : titulo;
                if (etapaValida && dadosDaPausa != (etapa, total, Portuguese))
                {
                    dadosDaPausa = (etapa, total, Portuguese);
                    etapaDaPausa = Portuguese ? $"Etapa {etapa + 1} de {total}" : $"Stage {etapa + 1} of {total}";
                }
                detalhePausaCompacta ??= Style(MenuXbox ? 15 : 14, FontStyle.Normal);
                float larguraTexto = w - 18f;
                Fill(new Rect(x + 3, y + 61f, 6, 6), destaque);
                Text(new Rect(x + 16, y + 55f, larguraTexto, 19f),
                    AjustarLinha(tituloCurto, label, larguraTexto), label, Paper);
                Text(new Rect(x + 16, y + 75f, larguraTexto, 18f),
                    AjustarLinha(etapaValida ? etapaDaPausa + " · " + detalhe : detalhe, detalhePausaCompacta, larguraTexto),
                    detalhePausaCompacta, destaque);
                return;
            }
            Fill(new Rect(x + 3, y + 65, 6, 6), destaque);
            Text(new Rect(x + 16, y + 54, w - 18, 28), AjustarLinha(situacao, label, w - 18), label, destaque);
            if (lateral <= 0f) return;

            float util = lateral - 36;
            Cartao(new Rect(7, 8, lateral - 9, folha.Altura - 16), Rail, 10);
            Fill(new Rect(lateral, 14, 1, folha.Altura - 28), Line);
            Text(new Rect(18, 16, util, 28), dividido ? L("SPLIT SCREEN", "TELA DIVIDIDA") :
                online ? "ONLINE" : "COSTA LIVRE 2", label, CostaTvSettings.ContrasteNaTv ? Color.white : VerdeDaCapa);
            Fill(new Rect(18, 53, util, 1), Line);
            Fill(new Rect(18, 53, 40, 2), Copper);
            detalhePausa ??= Style(MenuXbox ? 20 : 18, FontStyle.Bold, true);
            Text(new Rect(18, 62, util, 96), titulo, detalhePausa, Paper);
            textoHistoria ??= Style(16, FontStyle.Normal, true);
            Text(new Rect(18, 163, util, 100), detalhe, textoHistoria, servico ? Copper : Grey);
            if (etapa < 0 || etapa >= total) return;
            // Só etapas efetivamente ultrapassadas contam como concluídas.
            if (dadosDaPausa != (etapa, total, Portuguese))
            {
                dadosDaPausa = (etapa, total, Portuguese);
                etapaDaPausa = Portuguese ? $"Etapa {etapa + 1} de {total}" : $"Stage {etapa + 1} of {total}";
            }
            Text(new Rect(18, 264, util, 24), etapaDaPausa, label, Paper);
            Fill(new Rect(18, 299, util, 4), Marinho);
            Fill(new Rect(18, 299, util * etapa / total, 4), Espuma);
            Fill(new Rect(18 + (util - 4) * etapa / total, 295, 4, 12), Copper);
        }

        private int abaHistoria, missaoHistoria;
        private CostaFichas fichas;
        private GUIStyle textoHistoria;

        private void DesenharHistoria(CostaCampaign historia, CostaCampaign.Progress progresso, Action continuar, Action golpes)
        {
            folhaAtiva = true;
            textoHistoria ??= Style(16, FontStyle.Normal, true);
            Text(new Rect(189, 11, 418, 36), L("THE PRICE OF FREEDOM", "O PREÇO DA LIBERDADE"), subhead, Espuma);
            for (int i = 0; i < 5; i++)
            {
                string nome = i switch
                {
                    0 => L("Continue campaign", "Continuar campanha"),
                    1 => L("Chapters & missions", "Capítulos e missões"),
                    2 => L("Contacts", "Contatos"),
                    3 => L("Heists", "Golpes"),
                    _ => L("Progress & choices", "Progresso e decisões")
                };
                if (!MenuButton(new Rect(16, 72 + 59 * i, 216, 50), nome, i == abaHistoria, false, 8250 + i)) continue;
                if (i == 0) { ShowDeploy(); continuar(); return; }
                if (i == 3 && golpes != null) { ShowDeploy(); golpes(); return; }
                abaHistoria = i;
            }
            if (fichas == null || fichas.Campanha != historia) fichas = new CostaFichas(historia);
            int total = fichas.Concluidas(progresso);
            missaoHistoria = Math.Clamp(missaoHistoria, 1, fichas.Total);
            Fill(new Rect(16, 400, 216, 5), Marinho);
            Fill(new Rect(16, 400, 216 * total / 16f, 5), Espuma);
            Text(new Rect(16, 414, 216, 40), L($"{total}/16 completed", $"{total}/16 concluídas"), label, Paper);
            const float x = 252;
            if (abaHistoria == 2)
            {
                Text(new Rect(x, 70, 352, 45), L("Crew trust", "Confiança da equipe"), subhead, Paper);
                void Contato(int linha, int capitulo, bool presente, string nome, string funcao)
                {
                    bool conhecido = total >= capitulo;
                    string papel = !conhecido ? L("Pending", "A definir") : presente ? funcao : L("Unavailable", "Indisponível");
                    Text(new Rect(x, 116 + linha * 40, 352, 39), nome + " · " + papel,
                        textoHistoria, conhecido && presente ? Espuma : Grey);
                }
                Contato(0, 3, CostaCampaignConsequences.Decided(progresso, "cl2_03_equipe"), "Nando", L("Informant", "Informante"));
                Contato(1, 7, CostaCampaignConsequences.Decided(progresso, "cl2_07_equipe"),
                    L("Crew", "Tripulação"), L("Pier support", "Apoio no píer"));
                Contato(2, 12, CostaCampaignConsequences.LiaDisponivel(progresso), "Lia", L("Guard schedules", "Escala da guarda"));
                Contato(3, 12, CostaCampaignConsequences.RuiDisponivel(progresso), "Rui", L("Getaway route", "Rota de fuga"));
                Contato(4, 14, CostaCampaignConsequences.Decided(progresso, "cl2_14_equipe"),
                    L("Witnesses", "Testemunhas"), L("Evidence", "Provas"));
                Text(new Rect(x, 328, 352, 128), historia.ResumoDoCapitulo(progresso), textoHistoria, Paper);
                return;
            }
            if (abaHistoria == 3)
            {
                Text(new Rect(x, 70, 352, 85), L("Planning is unavailable during this activity.",
                    "O planejamento está indisponível durante esta atividade."), textoHistoria, Grey);
                return;
            }
            if (abaHistoria == 4)
            {
                Text(new Rect(x, 70, 352, 108), historia.ResumoDoCapitulo(progresso), textoHistoria, Paper);
                int linha = 0;
                // As seis decisões mais recentes, incluindo as dos extras. Não
                // ocultar o final quando houver mais de seis bifurcações.
                var decisoes = progresso?.decisions ?? Array.Empty<string>();
                for (int i = decisoes.Length - 1; i >= 0 && linha < 6; i--)
                {
                    if (historia.DecisaoDeHistoria(decisoes[i], out string texto))
                        Text(new Rect(x, 190 + 44 * linha++, 352, 42), texto, textoHistoria, Espuma);
                }
                if (linha == 0)
                    Text(new Rect(x, 190, 352, 48), L("No choices yet.", "Você ainda não fez escolhas."), textoHistoria, Grey);
                return;
            }
            int numero = abaHistoria == 1 ? missaoHistoria : fichas.Atual(progresso);
            var dados = fichas.Ler(numero, progresso);
            var no = dados.Missao;
            IlustrarMissao(x, 72, numero, no.act);
            int origem = fichas.AposCapitulo(numero);
            bool perdida = origem > 0 && historia.DesvioOmitido(progresso, no);
            bool soSolo = origem > 0 && historia.Desvios[numero - CostaFichas.Quantidade - 1].Acesso.somenteLocal;
            string estado = dados.Concluida ? L("Completed", "Concluída") :
                dados.EmCurso ? L("In progress", "Em curso") : perdida ? L("Skipped", "Não jogada") :
                origem > 0 && fichas.Atual(progresso) == origem ? L("Choice", "Escolha") : L("Locked", "Bloqueada");
            string indice = soSolo ? L($"Solo after {origem:00}", $"Solo após {origem:00}") :
                origem > 0 ? L($"Extra after {origem:00}", $"Extra após {origem:00}") :
                L($"Act {no.act}   /   {numero:00}", $"Ato {no.act}   /   {numero:00}");
            Text(new Rect(x, 201, 352, 29), $"{indice}    ·    {estado}", label, Espuma);
            string titulo = abaHistoria == 0 && historia.Current(progresso).ending != 0
                ? L("Ending · ", "Final · ") + historia.Current(progresso).Title : no.Title;
            Text(new Rect(x, 231, 352, 35), titulo, subhead, Paper);
            string descricao = perdida ? L("In solo play, open Journal → Replays & extras to try this alternate route.",
                "No solo, abra Diário → Replays e extras para jogar essa rota.") : dados.Descricao;
            Text(new Rect(x, 270, 352, 89), descricao, textoHistoria, Paper);
            Text(new Rect(x, 361, 352, 30), perdida ? L("Replay · no payout", "Replay · sem prêmio") : dados.Recompensa, label, Copper);
            if (abaHistoria == 1)
            {
                if (!CostaUi.DicasDeToque)
                    Text(new Rect(x, 390, 352, 24), CostaUi.DicasDeControle ? "LB  /  RB" : "PgUp  /  PgDn", textoHistoria, Grey);
                if (MenuButton(new Rect(x, 418, 166, 46), L("Previous", "Anterior"), false, true, 8260))
                    missaoHistoria = missaoHistoria <= 1 ? fichas.Total : missaoHistoria - 1;
                if (MenuButton(new Rect(x + 178, 418, 166, 46), L("Next", "Próxima"), false, true, 8261))
                    missaoHistoria = missaoHistoria % fichas.Total + 1;
            }
        }

        private static void IlustrarMissao(float x, float y, int numero, int ato)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color ceu = ato switch
            {
                1 => new Color(.74f,.34f,.21f), 2 => new Color(.11f,.44f,.52f),
                3 => new Color(.32f,.16f,.32f), _ => new Color(.12f,.23f,.38f)
            };
            Fill(new Rect(x, y, 352, 124), ceu);
            Fill(new Rect(x + 18 + numero * 17, y + 22, 36, 36), new Color(1,.82f,.48f));
            for (int j = 0; j < 16; j++)
            {
                float altura = 16 + (j * 23 + numero * 41 + j * numero) % 50;
                Fill(new Rect(x + j * 22, y + 88 - altura, 21, altura), Marinho);
                Fill(new Rect(x + j * 22 + 4, y + 95 - altura, 9, 2), Copper);
            }
            Fill(new Rect(x, y + 88, 352, 36), Enseada);
            for (int i = 0; i < 8; i++)
                Fill(new Rect(x + 10 + 43 * i, y + 106, 24, 2), Grey);

            void Bloco(float esquerda, float topo, float largura, float altura, Color cor) =>
                Fill(new Rect(x + esquerda, y + topo, largura, altura), cor);
            void Carro(int centro, Color cor, bool taxi = false)
            {
                Bloco(centro - 38, 82, 76, 13, cor);
                Bloco(centro - 22, 70, 43, 12, cor);
                Bloco(centro - 18, 73, 15, 9, Marinho);
                Bloco(centro + 1, 73, 16, 9, Marinho);
                Bloco(centro + 32, 84, 6, 4, Paper);
                for (int lado = -1; lado <= 1; lado += 2)
                    Bloco(centro + lado * 23 - 6, 91, 12, 10, Marinho);
                if (taxi) Bloco(centro - 7, 64, 14, 5, Paper);
            }
            if (numero is 1 or 4 or 6 or 10 or 13 or 15)
            {
                Carro(228, numero == 6 ? Espuma : Copper, numero == 1);
                if (numero == 10) Carro(136, Grey);
                if (numero != 6)
                {
                    Carro(50, Paper);
                    Bloco(40, 65, 10, 5, numero == 10 ? Grey : Color.red);
                    Bloco(50, 65, 10, 5, Espuma);
                }
            }
            else if (numero is 2 or 7 or 8)
            {
                Bloco(0, 88, 352, 36, Marinho);
                for (int i = 0; i < 12; i++) Bloco(12 + 28 * i, 99 + i % 3 * 7, 15, 2, ceu);
                Bloco(104, 81, 138, 14, Copper);
                Bloco(114, 95, 115, 6, Copper);
                Bloco(118, 56, 28, 25, Paper);
                Bloco(121, 61, 22, 7, Enseada);
                for (int i = 0; i < (numero == 7 ? 1 : 3); i++)
                    Bloco(152 + i * 26, 64, 24, 17, i == 1 ? Copper : Espuma);
            }
            else if (numero is 3 or 9 or 12 or 14 or 16)
            {
                int pessoas = numero == 14 ? 5 : numero == 12 ? 3 : numero == 16 ? 1 : 2;
                for (int i = 0; i < pessoas; i++)
                {
                    float px = 176 + (i - (pessoas - 1) * .5f) * 47;
                    Bloco(px - 9, 47, 18, 21, Marinho);
                    Bloco(px - 17, 68, 34, 42, i == 0 ? Copper : Marinho);
                    Bloco(px - 5, 68, 10, 12, Paper);
                }
            }
            else
            {
                Bloco(112, 34, 128, 62, Paper);
                Bloco(106, 31, 140, 8, Copper);
                for (int i = 0; i < 6; i++) Bloco(119 + 20 * i, 46, 14, 17, Marinho);
                Bloco(154, 69, 44, 27, Marinho);
                Bloco(146, 65, 60, 6, numero == 5 ? Espuma : Copper);
            }

            // Símbolo narrativo próprio sobre cada vista, sem texturas externas.
            // Silhuetas diferentes mesmo para capítulos no mesmo bairro.
            void Poste(int px, int py, int altura, Color cor) => Bloco(px, py, 5, altura, cor);
            switch (numero)
            {
                case 1: // Táxi com faixa quadriculada.
                    for (int i=0; i<11; i++) Bloco(199+5*i, 83+3*(i%2), 5, 3, Marinho);
                    break;
                case 2: // Guindaste com um contêiner suspenso.
                    Poste(59, 16, 75, Grey); Bloco(44, 14, 104, 5, Paper);
                    Poste(108, 18, 13, Grey); Bloco(91, 31, 38, 19, Copper);
                    for (int i=0; i<4; i++) Bloco(95+9*i, 34, 2, 13, Enseada);
                    break;
                case 3: // Relógio da estação.
                    Bloco(50, 15, 45, 45, Paper); Poste(71, 21, 19, Marinho);
                    Bloco(72, 36, 16, 4, Marinho); Poste(70, 60, 28, Paper);
                    break;
                case 4: // Pedágio.
                    Poste(114, 47, 44, Paper); Poste(157, 47, 44, Paper);
                    Bloco(108, 41, 59, 7, Copper); Bloco(119, 53, 38, 14, Espuma);
                    break;
                case 5: // Bandeirolas na orla.
                    for (int i=0; i<12; ++i)
                    {
                        int h = 8 + i * (11 - i) / 3;
                        Bloco(8+28*i, h, 28, 2, Paper);
                        Bloco(10+28*i, h+2, 12, 8, i%2==0 ? Copper : Espuma);
                    }
                    break;
                case 6: // Estilhaços.
                    for (int i=0; i<7; ++i)
                        Bloco(235+i*7, 74-i*5, 3+i%3, 5, Paper);
                    break;
                case 7: // Boia de salvamento.
                    Bloco(182, 70, 24, 24, Paper); Bloco(187, 75, 14, 14, Copper);
                    Bloco(192, 70, 5, 5, Copper); Bloco(192, 89, 5, 5, Copper);
                    break;
                case 8: // Apagão: cidade sem luz, farol ao fundo.
                    Bloco(0, 0, 352, 124, new Color(.01f,.035f,.085f,.68f));
                    Poste(282, 30, 57, Paper); Bloco(277, 23, 15, 9, Copper);
                    for (int i=0; i<6; i++) Bloco(260-i*16, 26-i, 16, 3+i*2, new Color(1f,.86f,.52f,.48f-i*.06f));
                    break;
                case 9: // Gravação recuperada.
                    Bloco(247, 47, 75, 38, Enseada);
                    for (int i=0; i<13; ++i)
                    {
                        int a = 2 + (i*19)%14;
                        Bloco(253+i*5, 66-a, 3, 2*a, Espuma);
                    }
                    break;
                case 10: // Caminhão de escolta.
                    Bloco(101, 54, 49, 31, Grey); Bloco(104, 57, 43, 24, Enseada);
                    Bloco(107, 64, 37, 4, Copper);
                    break;
                case 11: // Hotel com terraço e quatro andares.
                    Bloco(122, 5, 108, 30, Paper);
                    for (int a=0; a<2; a++)
                        for (int j=0; j<5; j++) Bloco(128+j*20, 10+a*11, 12, 7, Marinho);
                    Bloco(110, 31, 132, 3, Copper);
                    break;
                case 12: // Sinal de socorro.
                    Bloco(245, 74, 33, 11, Paper); Bloco(256, 63, 11, 33, Paper);
                    break;
                case 13: // Viaduto entre cidades.
                    Bloco(0, 36, 352, 8, Grey); Poste(116, 44, 44, Grey); Poste(300, 44, 44, Grey);
                    Bloco(105, 22, 112, 16, Enseada); Bloco(114, 28, 59, 4, Paper);
                    break;
                case 14: // Mesa de negociação.
                    Bloco(56, 89, 240, 10, Paper); Poste(62, 99, 16, Paper); Poste(282, 99, 16, Paper);
                    break;
                case 15: // Cofre do cais.
                    Bloco(108, 42, 61, 52, Grey); Bloco(113, 47, 51, 42, Marinho);
                    Bloco(125, 66, 26, 4, Copper); Poste(136, 55, 26, Copper);
                    break;
                case 16: // Arquivos e rádio da cidade.
                    Poste(82, 16, 72, Paper); Bloco(70, 22, 29, 3, Copper);
                    Bloco(204, 51, 36, 44, Paper);
                    for (int i=0; i<4; i++) Bloco(209, 58+8*i, 26, 3, Enseada);
                    break;
            }
        }

        private void DesenharVoltarXbox(MenuFrame frame)
        {
            if (CapturingKey)
                return;
            float x = frame.Width - 135f;
            float y = frame.Height - 34f;
            if (!testMode && !OnlinePage && !CostaUi.EditandoSlider)
                DicaDePercursoXbox(x - 308, y - 4);
            CostaPadBindings.DesenharIcone(new Rect(x, y, 24f, 24f), "B", centeredButton);
            Text(new Rect(x + 30f, y, 104f, 24f), L("Back", "Voltar"), label, Paper);
        }

        private void DicaDePercursoXbox(float x, float y)
        {
            // RS como botão significa pressionar. Aqui é o eixo vertical.
            Rect area = new(x, y + 4f, 296f, 27f);
            Fill(new Rect(area.x, area.y + 5f, 2f, 17f), VerdeDaCapa);
            area.xMin += 8f;
            Text(area, L("Right stick ↑↓ · Browse", "Analógico dir. ↑↓ · Percorrer"), label, Paper);
        }

        private void DrawPage(float x, float top, float height, CostaJobs jobs, Action<int> selectJob,
            CostaOnlinePanel online, Func<int, bool> ownsWeapon, bool sessionActive, Action continueRun)
        {
            switch (page)
            {
                case ScreenPage.Loadout:
                    Text(new Rect(x, top, 465, 63), L("Loadout", "Equipamento"), headline, Paper);
                    int owned = 0;
                    for (int i = 0; i < HarborArsenal.WeaponNames.Length; i++)
                    {
                        if (!ownsWeapon(i))
                            continue;
                        if (MenuButton(new Rect(x, top + 77 + owned * 43, 248, 38), Weapon(i), i == SelectedWeapon))
                        {
                            SelectedWeapon = i;
                            SelectionVersion++;
                        }
                        owned++;
                    }
                    if (owned == 0)
                        Text(new Rect(x, top + 75, 372, 32), L("Buy equipment at the gun shop.", "Compre equipamento na armaria."), label, Grey);
                    break;
                case ScreenPage.Jobs:
                    if (!sessionActive)
                        DrawJobs(x, top, jobs, selectJob);
                    break;
                case ScreenPage.Achievements:
                    Text(new Rect(x, top, 465, 63), L("Achievements", "Conquistas"), headline, Paper);
                    if (MenuButton(new Rect(x + 357, top + 19, 226, 34),
                            showSkills ? L("Achievements", "Conquistas") : L("Skills", "Habilidades"), false))
                        showSkills = !showSkills;
                    if (showSkills)
                        progression.Draw(x, top + 76, button);
                    else
                        achievements.DrawPanel(x, top + 76);
                    break;
                case ScreenPage.Saves:
                    DesenharSlots(x, top, height);
                    break;
                case ScreenPage.Online:
                    online.Draw(x, top, height, continueRun);
                    break;
                case ScreenPage.Campaign:
                    ShowDeploy();
                    break;
            }
        }

        private void DrawNavigation(MenuFrame frame, bool sessionActive, Action quit)
        {
            float end = frame.Width - 24;
            if (frame.Compact)
            {
                float y = MenuAndroid ? frame.Height - 55 : 43;
                float altura = MenuAndroid ? 47 : 34;
                Fill(new Rect(0, 0, frame.Width, MenuAndroid ? 28 : 78), Rail);
                if (MenuAndroid)
                    Fill(new Rect(0, y - 6, frame.Width, 61), Rail);
                Fill(new Rect(24f, 0f, 46f, 2f), VerdeDaCapa);
                Fill(new Rect(24, y - 5, end - 24, 1), Line);
                Text(new Rect(24, MenuAndroid ? 2 : 7, 290, 27), "COSTA LIVRE 2", subhead, Paper);
                float gap = 6;
                int count = sessionActive ? 5 : 6;
                float width = Mathf.Min(152, (end - 24 - (count - 1) * gap) / count);
                float x = 24;
                Tab(new Rect(x, y, width, altura), ScreenPage.Deploy, L("Play", "Jogar"));
                x += width + gap;
                Tab(new Rect(x, y, width, altura), ScreenPage.Loadout, L("Loadout", "Equipamento"));
                x += width + gap;
                Tab(new Rect(x, y, width, altura), ScreenPage.Options, L("Options", "Opções"));
                x += width + gap;
                if (!sessionActive)
                {
                    Tab(new Rect(x, y, width, altura), ScreenPage.Jobs, L("Jobs", "Missões"));
                    x += width + gap;
                }
                Tab(new Rect(x, y, width, altura), ScreenPage.Online, L("Multiplayer", "Multijogador"));
                Tab(new Rect(x + width + gap, y, width, altura), ScreenPage.Achievements, L("Achievements", "Conquistas"));
                if (MenuButton(new Rect(end - 82, 5, 82, 30), L("Quit", "Sair"), false))
                    quit();
                return;
            }

            Fill(new Rect(24, 24, 194, frame.Height - 48), new Color(.024f, .049f, .074f, .72f));
            Fill(new Rect(40, 28, 42, 2), VerdeDaCapa);
            Fill(new Rect(217, 24, 1, frame.Height - 48), Line);
            Text(new Rect(40, 42, 166, 30), "COSTA LIVRE 2", subhead, Paper);
            float rail = Mathf.Max(118, frame.Height * 0.22f);
            Tab(new Rect(38, rail, 162, 43), ScreenPage.Deploy, L("Play", "Jogar"));
            Tab(new Rect(38, rail + 50, 162, 43), ScreenPage.Loadout, L("Loadout", "Equipamento"));
            Tab(new Rect(38, rail + 100, 162, 43), ScreenPage.Options, L("Options", "Opções"));
            if (!sessionActive)
                Tab(new Rect(38, rail + 150, 162, 43), ScreenPage.Jobs, L("Jobs", "Missões"));
            Tab(new Rect(38, rail + (sessionActive ? 150 : 200), 162, 43), ScreenPage.Online, L("Multiplayer", "Multijogador"));
            Tab(new Rect(38, rail + (sessionActive ? 200 : 250), 162, 43), ScreenPage.Achievements, L("Achievements", "Conquistas"));
            if (MenuButton(new Rect(38, frame.Height - 84, 162, 42), L("Quit", "Sair"), false))
                quit();
        }

        private void DrawDeploy(float x, float y, bool resume, bool sessionActive,
            Action deploy, Action continueRun, Action football)
        {
            GUI.DrawTexture(new Rect(x, y - 8, 92, 4), accentBar);
            string tag = sessionActive
                ? L("ONLINE SESSION · SANTA LUZ", "SESSÃO ONLINE · SANTA LUZ")
                : L("BRAZILIAN COAST · OPEN WORLD", "LITORAL BRASILEIRO · MUNDO ABERTO");
            Text(new Rect(x, y + 4, 460, 22), tag, label, Turquoise);

            string title = sessionActive ? "Multiplayer" : "Santa Luz";
            Text(new Rect(x, y + 29, 520, 88), title, hero, new Color(0f, 0f, 0f, 0.55f));
            Text(new Rect(x - 2, y + 26, 520, 88), title, hero, Paper);

            string action = resume ? L("Resume", "Continuar") : L("Enter the city", "Entrar na cidade");
            Rect enter = new(x, y + 124, 280, 58);
            if (MenuButton(enter, action, true))
                (resume ? continueRun : deploy)();
            Text(new Rect(enter.xMax - 32, enter.y, 28, enter.height), "›", subhead, Rail);
            if (football != null)
            {
                float left = x;
                if (resume)
                {
                    if (MenuButton(new Rect(x, enter.yMax + 10, 114, 42), L("Restart", "Recomeçar"), false))
                        deploy();
                    left += 122;
                }
                if (MenuButton(new Rect(left, enter.yMax + 10, enter.xMax - left, 42),
                    L("Beach football", "Futebol de areia"), false))
                    football();
            }
            else if (resume && !sessionActive &&
                MenuButton(new Rect(x, enter.yMax + 10, 280, 42), L("Restart", "Recomeçar"), false))
                deploy();

            float hintY = football != null || resume && !sessionActive ? enter.yMax + 57 : enter.yMax + 16;
            string pausar = bindings.NameByKey("Menu"), mapa = bindings.NameByKey("Map");
            string hint = CostaUi.DicasDeToque
                ? L("Tap to explore Santa Luz", "Toque para explorar Santa Luz")
                : CostaUi.DicasDeControle ? L("Choose how to play", "Escolha como jogar")
                : L($"ENTER  Play   ·   {pausar}  Pause   ·   {mapa}  Map", $"ENTER  Jogar   ·   {pausar}  Pausar   ·   {mapa}  Mapa");
            Text(new Rect(x, hintY, 440, 22), hint, label, Grey);
        }

        private void DrawJobs(float x, float top, CostaJobs jobs, Action<int> select)
        {
            Text(new Rect(x, top - 6, 415, 66), L("Jobs board", "Missões"), headline, Paper);
            Text(new Rect(x, top + 52, 355, 24), Money(jobs.Credits), label, Copper);
            float y = top + 78;
            if (MenuButton(new Rect(x, y, 349, 30), L("Harbor cargo", "Carga do porto"), false))
                select(-2);
            int first = jobPage * JobsPerPage;
            int last = Mathf.Min(first + JobsPerPage, CostaJobs.List.Length);
            for (int i = first; i < last; i++)
            {
                var job = CostaJobs.List[i];
                float row = y + (i - first + 1) * 35;
                string status = jobs.Completed(i) ? L("Done", "Concluída") : Money(job.Reward);
                if (MenuButton(new Rect(x, row, 274, 30), job.Title, jobs.Active == i))
                    select(i);
                Text(new Rect(x + 282, row, 109, 30), status, label, Grey);
            }

            if (MenuButton(new Rect(x, y + 7 * 35, 274, 29), L("Explore freely", "Explorar livremente"), false))
                select(-1);

            float nav = y + 8 * 35;
            int pages = (CostaJobs.List.Length + JobsPerPage - 1) / JobsPerPage;
            if (jobPage > 0 && MenuButton(new Rect(x, nav, 105, 29), L("Previous", "Anterior"), false))
                jobPage--;
            Text(new Rect(x + 122, nav, 42, 29), $"{jobPage + 1} / {pages}", label, Grey);
            if (jobPage < pages - 1 && MenuButton(new Rect(x + 169, nav, 105, 29), L("Next", "Próxima"), false))
                jobPage++;
        }

        // Mesma folha nas opções da capa e da pausa. A matriz engloba texto, foco e toque;
        // a navegação externa já está na área segura e não deve receber a segunda escala.
        private static readonly SettingsPage[] Guias = { SettingsPage.Controls, SettingsPage.Graphics,
            SettingsPage.Display, SettingsPage.Audio, SettingsPage.Language, SettingsPage.Accessibility };

        private static string NomeGuia(SettingsPage guia) => guia switch
        {
            SettingsPage.Controls => L("Controls", "Controles"),
            SettingsPage.Graphics => L("Graphics", "Gráficos"),
            SettingsPage.Display => L("Display", "Tela"),
            SettingsPage.Audio => L("Audio", "Áudio"),
            SettingsPage.Language => L("Language", "Idioma"),
            _ => L("Accessibility", "Acessibilidade")
        };

        private static readonly Color Espuma = new(.38f, .94f, .80f);
        private static readonly Color Enseada = new(.023f, .072f, .116f, .98f);
        private static readonly Color Marinho = new(.070f, .145f, .205f, .99f);
        private bool folhaAtiva;

        private static void Cartao(Rect r, Color cor, float raio = 6f)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (CostaTvSettings.ContrasteNaTv) { Fill(r, Color.black); return; }
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, cor, 0f, raio);
        }

        private bool GuiasPeloPad => page == ScreenPage.Options && !editTouch && !CapturingKey &&
            !ConflitoDeAtalho && !testMode && !CostaUi.EditandoSlider;

        // O Update chama antes de obter o escopo. Ler em OnGUI poderia saltar
        // duas guias no mesmo quadro ou reaproveitar o foco da guia anterior.
        internal void AtalhosDasGuias()
        {
            if (page == ScreenPage.Historia && abaHistoria == 1)
            {
                var controle = CostaUi.MenuPad;
                bool voltar = controle?.leftShoulder.wasPressedThisFrame == true || Keyboard.current?.pageUpKey.wasPressedThisFrame == true;
                bool avancar = controle?.rightShoulder.wasPressedThisFrame == true || Keyboard.current?.pageDownKey.wasPressedThisFrame == true;
                if (voltar != avancar && controle?.buttonSouth.wasPressedThisFrame != true)
                    missaoHistoria = CostaControlesHud.MudarGuia(missaoHistoria - 1, fichas?.Total ?? CostaFichas.Quantidade, voltar, avancar) + 1;
                return;
            }
            if (!GuiasPeloPad || CostaUi.MenuPad is not { } pad || pad.buttonSouth.wasPressedThisFrame)
                return;
            bool anterior = pad.leftShoulder.wasPressedThisFrame;
            bool proxima = pad.rightShoulder.wasPressedThisFrame;
            if (anterior == proxima) return;
            int atual = Array.IndexOf(Guias, settings);
            int destino = CostaControlesHud.MudarGuia(atual, Guias.Length, anterior, proxima);
            if (destino < 0 || destino == atual) return;
            CostaUi.RegistrarEntrada(CostaUi.Origem.Controle);
            MudarConfiguracao(Guias[destino]);
            direcaoConfiguracao = anterior ? -1 : 1;
        }

        private void DrawOptions(MenuFrame frame, bool pause)
        {
            var area = new FolhaDaOrla(frame.Width, frame.Height, frame.Compact, MenuAndroid, MenuXbox, pause,
                settings==SettingsPage.Audio?40f:settings==SettingsPage.Display&&!editarHudFixo?42f:0f);
            var matriz = GUI.matrix;
            bool enabled = GUI.enabled;
            CostaUi.FocusOffsetY = 0;
            GUI.matrix = matriz * Matrix4x4.TRS(new Vector3(area.X, area.Y, 0), Quaternion.identity,
                new Vector3(area.Scale, area.Scale, 1));
            folhaAtiva = true;
            try
            {
                float x = area.BodyX, y = area.BodyY;
                Cartao(new Rect(0, 0, area.Width, area.Height), Enseada, 14f);
                Cartao(new Rect(8, 7, area.Width - 16, 48), Rail, 9);
                Fill(new Rect(18, 0, 54, 3), Espuma);
                Fill(new Rect(16, 60, area.Width - 32, 1), Line);
                GUI.enabled = enabled && !CapturingKey && !ConflitoDeAtalho;
                if (pause)
                {
                    if (MenuButton(new Rect(16, 11, 148, 38), L("Back to pause", "Voltar à pausa"), false, true))
                    {
                        ShowDeploy();
                        return;
                    }
                }
                else
                    Text(new Rect(18, 12, 143, 34), L("SETTINGS", "OPÇÕES"), subhead, Paper);
                if (GuiasPeloPad && CostaUi.DicasDeControle && CostaUi.MenuPad != null)
                {
                    CostaPadBindings.DesenharIcone(new Rect(178, 17, 36, 24), padBindings.PlayStation ? "L1" : "LB", centeredButton);
                    CostaPadBindings.DesenharIcone(new Rect(area.Width - 323, 17, 36, 24), padBindings.PlayStation ? "R1" : "RB", centeredButton);
                    var faixa = new Rect(221, 12, area.Width - 550, 34);
                    Text(faixa, area.Sidebar ? NomeGuia(settings) : L("Tabs", "Guias"), centeredButton,
                        CostaTvSettings.ContrasteNaTv ? Color.white : Espuma);
                }
                else
                    Text(new Rect(178, 12, area.Width - 465, 34), NomeGuia(settings), subhead,
                        CostaTvSettings.ContrasteNaTv ? Color.white : Espuma);
                if (MenuButton(new Rect(area.Width - 277, 11, 261, 38), CameraInterna ?
                    L("Car view · Cockpit", "Câmera do carro · Interna") : L("Car view · Chase", "Câmera do carro · Externa"),
                    CameraInterna, true, 7810))
                {
                    AlternarCameraInterna();
                }
                if (area.Sidebar)
                {
                    Cartao(new Rect(10, 70, 175, 353), Rail, 10);
                    Fill(new Rect(x - 10, 76, 1, area.Height - 94), Line);
                }
                else
                    Fill(new Rect(16, y - 7, 588, 1), Line);
                for (int i = 0; i < Guias.Length; i++)
                {
                    var guia = Guias[i];
                    var alvo = area.Guia(i);
                    var r = new Rect(alvo.X, alvo.Y, alvo.Largura, alvo.Altura);
                    if (MenuButton(r, NomeGuia(guia), settings == guia, !area.Sidebar, 7800 + i))
                        MudarConfiguracao(guia);
                    if (settings == guia && area.Sidebar)
                        Fill(new Rect(r.x - 5, r.y + 8, 3, r.height - 16),
                            CostaTvSettings.ContrasteNaTv ? Color.white : Copper);
                }
                GUI.enabled = enabled;
                DecorarTransicao(new Rect(x, y - 6, 588, 2), configuracaoMudouEm, direcaoConfiguracao);
                if (ConflitoDeAtalho)
                    DesenharConflitoDeAtalho(x, y);
                else
                    DrawOptionsBody(x, y);
                if (CostaPreferencias.SomenteNestaSessao)
                    Text(new Rect(x, area.Height - 24, 588, 22),
                        L("Session only · Your backup is safe.", "Só nesta sessão · Cópia das preferências preservada."), label, Copper);
                else if (MenuXbox && !CapturingKey && !testMode)
                {
                    float fy = area.Height - 28f;
                    CostaPadBindings.DesenharIcone(new Rect(x, fy, 24f, 22f), "A", centeredButton);
                    Text(new Rect(x + 28f, fy, 110f, 22f), L("Select", "Selecionar"), label, Grey);
                    CostaPadBindings.DesenharIcone(new Rect(x + 144f, fy, 24f, 22f), "B", centeredButton);
                    Text(new Rect(x + 172f, fy, 92f, 22f), L("Back", "Voltar"), label, Grey);
                    CostaPadBindings.DesenharIcone(new Rect(x + 272f, fy, 36f, 22f), padBindings.PlayStation ? "L1" : "LB", centeredButton);
                    CostaPadBindings.DesenharIcone(new Rect(x + 312f, fy, 36f, 22f), padBindings.PlayStation ? "R1" : "RB", centeredButton);
                    Text(new Rect(x + 354f, fy, 110f, 22f), L("Tabs", "Abas"), label, Grey);
                }
            }
            finally
            {
                GUI.enabled = enabled;
                GUI.matrix = matriz;
                folhaAtiva = false;
            }
        }

        private void DrawOptionsBody(float x, float y)
        {
            if (settings != SettingsPage.Controls && testMode)
            {
                testMode = false;
                PararTesteVibracao();
            }
            if (settings == SettingsPage.Controls && !CapturingKey &&
                MenuButton(new Rect(x + 352, y, 231, 39),
                    testMode ? L("Back to controls", "Voltar aos controles") : L("Controller test", "Testar controle"),
                    testMode))
            {
                testMode = !testMode;
                testVibrationSent = false;
                PararTesteVibracao();
            }
            if (settings == SettingsPage.Controls && testMode)
            {
                DesenharTesteControle(x, y + 51);
                return;
            }
            switch (settings)
            {
                case SettingsPage.Controls:
                    if (MenuXbox)
                    {
                        if (!CapturingKey && MenuButton(new Rect(x, y, 242, 40),
                            showPadBindings ? L("Sensitivity", "Sensibilidade") : L("Remap buttons", "Remapear botões"), false))
                            showPadBindings = !showPadBindings;
                        if (showPadBindings)
                            DrawPadBindings(x, y + 32, somenteBotoes: true);
                        else
                        {
                            AjusteControle(x, y + 57, L("Horizontal look", "Câmera horizontal"),
                                "CostaCameraHorizontal", ref cameraHorizontal, .35f, 2.1f);
                            AjusteControle(x + 262, y + 57, L("Vertical look", "Câmera vertical"),
                                "CostaCameraVertical", ref cameraVertical, .35f, 2.1f);
                            AjusteControle(x, y + 117, L("Steering sensitivity", "Sensibilidade da direção"),
                                "CostaDirecaoGanho", ref direcaoGanho, .45f, 1.8f);
                            AjusteControle(x + 262, y + 117, L("Camera sway", "Balanço da câmera"),
                                "CostaBalancoCamera", ref balancoCamera, 0f, 1f);
                            AjusteControle(x, y + 177, L("Camera deadzone", "Zona morta da câmera"),
                                "CostaCameraZona", ref cameraZona, .03f, .35f);
                            AjusteControle(x + 262, y + 177, L("Steering deadzone", "Zona morta da direção"),
                                "CostaDirecaoZona", ref direcaoZona, .03f, .35f);
                            AjusteControle(x, y + 237, L("Aim assist", "Assistência de mira"),
                                "CostaAssistenciaMira", ref assistenciaMira, 0f, 1f);
                            DesenharVibracao(x + 250, y + 240);
                            AjusteControle(x, y + 297, L("Movement curve", "Curva do movimento"),
                                "CostaControleCurvaAPe", ref curvaControleAPe, 0f, 1f);
                            AjusteControle(x + 262, y + 297, L("Aim sensitivity (ADS)", "Sensibilidade ao mirar"),
                                "CostaSensibilidadeMira", ref sensibilidadeMira, .35f, 1.50f);
                            if (MenuButton(new Rect(x, y + 346, 188, 34),
                                InverterY ? L("Invert Y · On", "Inverter Y · Ligado") : L("Invert Y · Off", "Inverter Y · Desligado"),
                                InverterY, true))
                            {
                                InverterY = !InverterY;
                                PlayerPrefs.SetInt("CostaInverterY", InverterY ? 1 : 0);
                                PlayerPrefs.Save();
                            }
                            if (MenuButton(new Rect(x + 197, y + 346, 194, 34),
                                L("Curve · ", "Curva · ") + CostaControleXbox.NomeCurva(CurvaCamera, Portuguese),
                                false, true))
                            {
                                CurvaCamera = CostaControleXbox.CurvaValida(((int)CurvaCamera + 1) % 3);
                                PlayerPrefs.SetInt("CostaCameraCurva", (int)CurvaCamera);
                                PlayerPrefs.Save();
                            }
                            if (MenuButton(new Rect(x + 399, y + 346, 188, 34),
                                TravaMiraSolo ? L("LT snap (Solo) · On", "Trava LT (Solo) · Lig.") : L("LT snap (Solo) · Off", "Trava LT (Solo) · Desl."),
                                TravaMiraSolo, true))
                            {
                                TravaMiraSolo = !TravaMiraSolo;
                                PlayerPrefs.SetInt("CostaTravaMiraSolo", TravaMiraSolo ? 1 : 0);
                                PlayerPrefs.Save();
                            }
                        }
                        break;
                    }
                    if (MenuAndroid)
                    {
                        if (MenuButton(new Rect(x, y, 230, 44), L("Touch layout", "Layout de toque"), false))
                            editTouch = true;
                        if (MenuButton(new Rect(x + 240, y, 104, 44), L("Gamepad", "Controle"), showPadBindings))
                            showPadBindings = !showPadBindings;
                        if (showPadBindings)
                            DrawPadBindings(x, y + 34);
                        else
                        {
                            AjusteControle(x, y + 62, L("Walking stick deadzone", "Zona morta do analógico a pé"),
                                "CostaToqueZonaAPe", ref zonaToqueAPe, .03f, .35f);
                            AjusteControle(x,y+120,L("Touch look horizontal","Toque · Câmera horizontal"),
                                "CostaToqueCameraH",ref cameraToqueHorizontal,.35f,2.1f);
                            AjusteControle(x+262,y+120,L("Touch look vertical","Toque · Câmera vertical"),
                                "CostaToqueCameraV",ref cameraToqueVertical,.35f,2.1f);
                            Text(new Rect(x,y+180,560,58),
                                L("Select the stick in Touch layout to change its size.",
                                    "Selecione o analógico no Layout de toque para mudar o tamanho."),label,Grey);
                            if(MenuButton(new Rect(x,y+246,228,38),L("Reset touch look","Restaurar câmera"),false,true))
                            {
                                cameraToqueHorizontal=cameraToqueVertical=1f;
                                PlayerPrefs.SetFloat("CostaToqueCameraH",1f);
                                PlayerPrefs.SetFloat("CostaToqueCameraV",1f);
                                PlayerPrefs.Save();
                            }
                            Text(new Rect(x+262,y+246,322,38),
                                L("Double-tap free area to center car view.","Duplo toque livre: centraliza a câmera do carro."),label,Grey);
                        }
                        break;
                    }
                    DrawControls(x, y);
                    break;
                case SettingsPage.Graphics:
                    DrawGraphics(x, y);
                    break;
                case SettingsPage.Display:
                    DrawDisplay(x, y);
                    break;
                case SettingsPage.Audio:
                    DrawAudio(x, y);
                    break;
                case SettingsPage.Accessibility:
                    DrawAccessibility(x, y);
                    break;
                case SettingsPage.Language:
                    if (MenuButton(new Rect(x, y, 286, 58), "English", !Portuguese))
                        Language(false);
                    if (MenuButton(new Rect(x + 302, y, 286, 58), "Português (Brasil)", Portuguese))
                        Language(true);
                    break;
            }
        }

        private void DrawAccessibility(float x, float y)
        {
            DrawTvStep(x, y, L("HUD size", "Tamanho do HUD"), $"{CostaTvSettings.EscalaHud:P0}",
                CostaTvSettings.Hud, 3, CostaTvSettings.MudarHud);
            DrawTvStep(x, y + 42, L("Subtitle size", "Tamanho das legendas"), $"{CostaTvSettings.EscalaLegendas:P0}",
                CostaTvSettings.Legendas, 3, CostaTvSettings.MudarLegendas);
            if (!MenuAndroid)
            {
                float margem = MenuXbox ? CostaTvSettings.MargemXbox(CostaTvSettings.AreaSegura) * 100f : CostaTvSettings.AreaSegura * 1.5f;
                DrawTvStep(x, y + 84, MenuXbox ? L("Safe area margin", "Margem da área segura")
                    : L("TV safe area margin", "Margem da área segura da TV"), $"{margem:0.##}%",
                    CostaTvSettings.AreaSegura, 4, CostaTvSettings.MudarArea);
            }
            if (MenuAndroid && MenuButton(new Rect(x, y + 84, 382, 34),
                L("Auto run with touch stick", "Trote automático no analógico de toque"), CostaTvSettings.CorridaAutomaticaTouch))
                CostaTvSettings.MudarCorridaTouch();
            bool conforto = CostaTvSettings.ConfortoVisual;
            if (MenuButton(new Rect(x, y + 269, 299, 40), conforto ?
                L("Visual comfort · On", "Conforto visual · Ligado") :
                L("Visual comfort · Off", "Conforto visual · Desligado"), conforto, true, 7890))
            {
                CostaTvSettings.AlternarConforto();
                conforto = CostaTvSettings.ConfortoVisual;
            }
            if (MenuXbox && MenuButton(new Rect(x + 308, y + 269, 137, 40), L("High contrast", "Alto contraste"), CostaTvSettings.AltoContraste))
                CostaTvSettings.AlternarContraste();
            bool antes = GUI.enabled;
            GUI.enabled = antes && !conforto;
            if (MenuButton(new Rect(x + 478f, y + 136f, 109f, 34f),
                conforto || chaseLens == 0 ? L("Chase: off", "Perseg.: não") : L($"Chase: {chaseLens * 25}%", $"Perseg.: {chaseLens * 25}%"),
                !conforto && chaseLens > 0, true))
            {
                chaseLens = (chaseLens + 1) % 5;
                PlayerPrefs.SetInt("CostaChaseLens", chaseLens);
                PlayerPrefs.Save();
            }
            GUI.enabled = antes;
            DrawActionMode(x, y + 136, L("Aim", "Mira"), CostaTvSettings.AlternarMira, 1);
            DrawActionMode(x, y + 178, L("Sprint", "Corrida"), CostaTvSettings.AlternarCorrida, 2);
            DrawActionMode(x, y + 220, L("Crouch", "Agachar"), CostaTvSettings.AlternarAgachar, 4);
            if (MenuButton(new Rect(x + 478f, y + 220f, 109f, 34f),
                L("Slow walk*", "Passo leve*"), CostaTvSettings.PassoLeve))
                CostaTvSettings.MudarPassoLeve();
            if (CostaTvSettings.PassoLeve)
                Text(new Rect(x + 205f, y + 259f, 384f, 21f),
                    L("* Solo Free Roam · Sprint still works", "* Modo Livre solo · Corrida continua normal"), label, Paper);
            DesenharEfeitosAcessiveis(x, y + 311f);
            ControleDePulso(x + 478f, y, L("Shot", "Tiro"), "Disparo", ref vibracaoDisparo);
            ControleDePulso(x + 478f, y + 42f, L("Engine", "Motor"), "Motor", ref vibracaoMotor);
            ControleDePulso(x + 478f, y + 84f, L("Ground", "Piso"), "Piso", ref vibracaoPiso);
            ControleDePulso(x + 478f, y + 178f, L("Impact", "Impacto"), "Choque", ref vibracaoChoque);
            GUI.enabled = antes && !conforto;
            if (MenuButton(new Rect(x + (MenuXbox ? 451f : 399f), y + 269f, MenuXbox ? 135f : 187f, 40f),
                    L("Reduce menu motion", "Reduzir animações"), ReduzirMovimento, true))
            {
                reduzirMovimentoMenu = !reduzirMovimentoMenu;
                PlayerPrefs.SetInt("CostaReduzirMovimentoMenu", reduzirMovimentoMenu ? 1 : 0);
                PlayerPrefs.Save();
            }
            GUI.enabled = antes;
            DesenharPreviasAcessiveis(x, y + 348);
        }

        private GUIStyle previaDeLegenda, previaDeHud;

        private static (int FonteHud, int FonteLegenda, float Medidor) MedidasDaPrevia(
            bool tv, float escalaHud, float escalaLegenda) =>
            ((int)Math.Round((tv ? 16f : 13f) * escalaHud),
             (int)Math.Round(16f * escalaLegenda), 86f * escalaHud);

        private void DesenharPreviasAcessiveis(float x, float y)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            previaDeHud ??= new GUIStyle(label) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
            previaDeLegenda ??= new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
            var amostra = MedidasDaPrevia(MenuXbox, CostaTvSettings.EscalaHud, CostaTvSettings.EscalaLegendas);
            previaDeHud.fontSize = amostra.FonteHud;
            previaDeLegenda.fontSize = amostra.FonteLegenda;
            bool contraste = CostaTvSettings.ContrasteNaTv;
            Rect hud = new(x, y, 250f, 29f);
            Rect legendas = new(x + 258f, y, 330f, 29f);
            Fill(hud, contraste ? Color.black : Rail);
            Fill(legendas, Color.black);
            Text(new Rect(x + 9f, y, 120f, hud.height), L("HP 75%", "Vida 75%"),
                previaDeHud, contraste ? Color.white : Paper);
            float barra = x + 129f;
            Fill(new Rect(barra, y + 13f, amostra.Medidor, 3f), contraste ? Grey : Line);
            Fill(new Rect(barra, y + 13f, amostra.Medidor * .75f, 3f), contraste ? Color.white : Espuma);
            Text(legendas, L("“The ferry is here.”", "“A balsa chegou.”"), previaDeLegenda, Color.white);
        }

        private void ControleDePulso(float x, float y, string rotulo, string grupo, ref int nivel)
        {
            if (!MenuButton(new Rect(x, y, 109, 34), $"{rotulo}: {nivel * 25}%", nivel > 0, true, unchecked(7900 + grupo.GetHashCode())))
                return;
            nivel = (nivel + 1) % 5;
            PlayerPrefs.SetInt("CostaPulso" + grupo, nivel);
            PlayerPrefs.Save();
        }

        private void DesenharEfeitosAcessiveis(float x, float y)
        {
            bool habilitado = GUI.enabled;
            int desfoque = graphics.DesfoqueDoPerfil;
            bool conforto = CostaTvSettings.ConfortoVisual;
            GUI.enabled &= graphics.MotionBlurSupported && !conforto;
            string textoDesfoque = !graphics.MotionBlurSupported ? L("Blur: unavailable", "Desfoque: indisponível") :
                desfoque > 0 ? L($"Motion blur: {desfoque}%", $"Desfoque: {desfoque}%") : L("Motion blur: off", "Desfoque: não");
            if (MenuButton(new Rect(x, y, 202, 34), textoDesfoque, desfoque > 0, true))
            {
                if (desfoque > 0)
                    PlayerPrefs.SetInt("CostaUltimoDesfoque", desfoque);
                graphics.SetMotionBlur(desfoque > 0 ? 0 : Mathf.Clamp(PlayerPrefs.GetInt("CostaUltimoDesfoque", 25), 1, 100));
            }
            GUI.enabled = habilitado && !conforto;
            string textoTremor = !conforto && CameraShake > 0 ? L($"Camera shake: {CameraShake:P0}", $"Tremor: {CameraShake:P0}") :
                L("Camera shake: off", "Tremor: não");
            if (MenuButton(new Rect(x + 207, y, 187, 34), textoTremor, !conforto && CameraShake > 0, true))
            {
                if (CameraShake > 0)
                    PlayerPrefs.SetFloat("CostaUltimoTremor", CameraShake);
                CameraShake = CameraShake > 0 ? 0f : Mathf.Clamp(PlayerPrefs.GetFloat("CostaUltimoTremor", .65f), .01f, 1f);
                PlayerPrefs.SetFloat("CostaCameraShake", CameraShake);
                PlayerPrefs.Save();
            }
            if (MenuButton(new Rect(x + 399, y, 188, 34),
                    CostaTvSettings.ReduzirClaroes ? L("Flashes: reduced", "Clarões: reduzidos") : L("Flashes: default", "Clarões: padrão"),
                    CostaTvSettings.ReduzirClaroes, true))
                CostaTvSettings.AlternarClaroes();
            GUI.enabled = habilitado;
        }

        private void DrawTvStep(float x, float y, string name, string value, int index, int max, Action<int> change)
        {
            Text(new Rect(x, y, 270, 34), name, label, Paper);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && index > 0;
            if (MenuButton(new Rect(x + 270, y, 58, 34), "−", false, true))
                change(-1);
            GUI.enabled = enabled;
            Text(new Rect(x + 343, y, 65, 34), value, label, Paper);
            GUI.enabled = enabled && index < max;
            if (MenuButton(new Rect(x + 414, y, 58, 34), "+", false, true))
                change(1);
            GUI.enabled = enabled;
        }

        private void DrawActionMode(float x, float y, string name, bool alternate, int bit)
        {
            Text(new Rect(x, y, 245, 34), name, label, Paper);
            string mode = alternate ? L("Toggle", "Alternar") : L("Hold", "Segurar");
            if (MenuButton(new Rect(x + 270, y, 202, 34), mode, alternate))
                CostaTvSettings.MudarAcao(bit);
        }

        private void DrawControls(float x, float y)
        {
            if (MenuXbox)
            {
                DrawPadBindings(x, y);
                return;
            }
            bool old = GUI.enabled;
            GUI.enabled = old && !CapturingKey;
            if (MenuButton(new Rect(x, y, 165, 35), L("Keyboard", "Teclado"), !showPadBindings, true, 7890))
                showPadBindings = false;
            if (MenuButton(new Rect(x + 174, y, 165, 35), L("Gamepad", "Controle"), showPadBindings, true, 7891))
                showPadBindings = true;
            GUI.enabled = old;
            if (showPadBindings)
            {
                DrawPadBindings(x, y + 8);
                return;
            }

            const float direita = 352f;
            string[] cats = Portuguese ? CategoriasControlePt : CategoriasControleEn;
            GUI.enabled = old && !bindings.Waiting;
            for (int c = 0; c < cats.Length; c++)
            {
                if (MenuButton(new Rect(x + c * 114, y + 42, 108, 31), cats[c], keyCategory == c, true, 7892 + c))
                    keyCategory = c;
            }
            int quantas = 0;
            for (int i = 0; i < bindings.Count; i++)
                if (bindings.GetEntry(i).Category == keyCategory) quantas++;
            int indice = 0;
            for (int i = 0; i < bindings.Count; i++)
            {
                if (bindings.GetEntry(i).Category != keyCategory) continue;
                var linha = CostaPainelDaOrla.Tecla(indice++, quantas);
                Text(new Rect(x, y + linha.Y, 208, linha.Altura), bindings.Label(i), label, Grey);
                if (MenuButton(new Rect(x + 211, y + linha.Y, 128, linha.Altura), bindings.Name(i), false, true, 8300 + i))
                    bindings.Begin(i);
            }
            GUI.enabled = old;
            Fill(new Rect(x + 345, y, 1, 363), Line);
            if (bindings.Waiting)
            {
                textoHistoria ??= Style(16, FontStyle.Normal, true);
                Text(new Rect(x + direita, y + 56, 230, 132), bindings.Error.Length > 0 ? bindings.Error :
                    L("Press a key/mouse button or Esc.", "Pressione tecla/mouse ou Esc."), textoHistoria, Copper);
                Rect cancelar = new(x + direita, y + 201, 231, 41);
                if (GUI.enabled && Event.current.type == EventType.Repaint)
                {
                    Vector2 inicio = GUIUtility.GUIToScreenPoint(cancelar.min);
                    Vector2 fim = GUIUtility.GUIToScreenPoint(cancelar.max);
                    botaoCancelarTeclaNaTela = Rect.MinMaxRect(inicio.x, inicio.y, fim.x, fim.y);
                    quadroBotaoCancelarTecla = Time.frameCount;
                }
                if (MenuButton(cancelar, L("Cancel", "Cancelar"), false, true))
                    bindings.Cancel();
                return;
            }
            if (MenuButton(new Rect(x + direita, y + 44, 231, 30),
                    L("Show touch controls", "Mostrar controles de toque"), CostaTouch.ForceEnabled))
                CostaTouch.ForceEnabled = !CostaTouch.ForceEnabled;
            if (MenuButton(new Rect(x + direita, y + 78, 231, 30),
                    InverterY ? L("Invert Y · On", "Inverter Y · Ligado") : L("Invert Y · Off", "Inverter Y · Desligado"),
                    InverterY, true))
            {
                InverterY = !InverterY;
                PlayerPrefs.SetInt("CostaInverterY", InverterY ? 1 : 0);
                PlayerPrefs.Save();
            }
            AjusteControle(x + direita, y + 112, L("Aim sensitivity (ADS)", "Sensibilidade ao mirar"),
                "CostaSensibilidadeMira", ref sensibilidadeMira, .35f, 1.50f);
            Text(new Rect(x + direita, y + 158, 231, 20),
                L($"Mouse   {Sensitivity:0.00}", $"Sensibilidade   {Sensitivity:0.00}"), label, Paper);
            float sensitivity = GraphicsSlider(new Rect(x + direita, y + 178, 231, 22), Sensitivity, 0.35f, 2.1f);
            if (!Mathf.Approximately(Sensitivity, sensitivity))
            {
                Sensitivity = sensitivity;
                PlayerPrefs.SetFloat("HarborSensitivity", sensitivity);
            }
            if (CostaTouch.Available && MenuButton(new Rect(x + direita, y + 204, 231, 28),
                    L("Touch layout", "Layout de toque"), false))
                editTouch = true;
            Text(new Rect(x + direita, y + 238, 231, 24), bindings.DicaDaSala(doChat: true), label, Grey);
            Text(new Rect(x + direita, y + 264, 231, 24), bindings.DicaDaSala(doChat: false), label, Grey);
            if (MenuButton(new Rect(x + direita, y + 314, 231, 43), L("Reset keys", "Restaurar teclas"), false, true, 7895))
                bindings.Reset();
        }

        private static readonly string[] CategoriasControleEn = { "Movement", "Combat", "General" };
        private static readonly string[] CategoriasControlePt = { "Movimento", "Combate", "Geral" };
        private static string[] rotulosDoControle;
        private static bool rotulosEmPortugues;

        private static string[] RotulosDoControle()
        {
            if (rotulosDoControle != null && rotulosEmPortugues == Portuguese)
                return rotulosDoControle;
            rotulosEmPortugues = Portuguese;
            rotulosDoControle = new[] { L("Run", "Correr"), L("Jump / brake", "Pular / frear"), L("Roll", "Rolar"),
                L("Interact / vehicle", "Interagir / veículo"), L("Reload", "Recarregar"), L("Fire", "Atirar"),
                L("Aim", "Mirar"), L("Next weapon", "Próxima arma"), L("Previous weapon", "Arma anterior"),
                L("Crouch", "Agachar"), L("Map", "Mapa"), L("Backpack", "Mochila"),
                "Menu", L("Jobs", "Missões"), L("Swap shoulder", "Trocar ombro") };
            return rotulosDoControle;
        }

        private void DesenharConflitoDeAtalho(float x, float y)
        {
            bool controle = padBindings.Conflict >= 0;
            string[] actions = controle ? RotulosDoControle() : null;
            int owner = controle ? padBindings.Conflict : bindings.Conflict;
            int target = controle ? padBindings.Pending : bindings.Pending;
            string atual = controle ? actions[owner] : bindings.Label(owner);
            string novo = controle ? actions[target] : bindings.Label(target);
            string atalho = controle ? padBindings.Name(owner) : bindings.Name(owner);
            Text(new Rect(x, y, 580, 32), L($"Shortcut already used: {atalho}", $"Atalho já em uso: {atalho}"), subhead, Copper);
            Text(new Rect(x, y + 37, 580, 32), L($"Current: {atual}", $"Atual: {atual}"), label, Paper);
            Text(new Rect(x, y + 70, 580, 32), L($"Requested: {novo}", $"Solicitado: {novo}"), label, Paper);
            Text(new Rect(x, y + 108, 580, 25),
                L("Keep the current mapping or swap the two shortcuts.", "Mantenha o mapeamento atual ou troque os dois atalhos."),
                label, Grey);
            // The first focus target keeps the existing configuration; it never changes shortcuts.
            if (MenuButton(new Rect(x, y + 144, 248, 44), L("Keep current", "Manter atuais"), false))
            {
                VoltarDoConflitoDeAtalho();
            }
            else if (MenuButton(new Rect(x + 260, y + 144, 248, 44), L("Swap shortcuts", "Trocar atalhos"), false))
            {
                if (controle) padBindings.SwapConflict();
                else bindings.SwapConflict();
            }
        }

        private void DrawPadBindings(float x, float y, bool somenteBotoes = false)
        {
            if (padBindings.Waiting)
            {
                Text(new Rect(x, y + 36, 570, 33), padBindings.Error.Length > 0 ? padBindings.Error :
                    MenuXbox ? L("Press the new button. Menu cancels.", "Pressione o novo botão. Menu cancela.") :
                    L("Press a gamepad button.", "Pressione um botão do controle."), label, Copper);
                if (MenuButton(new Rect(x, y + 78, 184, 42), L("Cancel", "Cancelar"), false))
                    padBindings.Cancel();
                return;
            }
            string[] actions = RotulosDoControle();
            bool old = GUI.enabled;
            GUI.enabled = old && !padBindings.Waiting;
            const int pageSize = 5;
            for (int i = padPage * pageSize; i < Mathf.Min((padPage + 1) * pageSize, padBindings.Count); i++)
            {
                float rowHeight = MenuXbox ? 32f : 24f;
                float row = y + 34 + (i % pageSize) * (MenuXbox ? 37f : 28f);
                Text(new Rect(x, row, MenuXbox ? 272 : 205, rowHeight), actions[i], label, Grey);
                string mapeado = padBindings.Name(i);
                bool comIcone = MenuXbox || CostaUi.MenuPad != null;
                Rect alvo = new(x + (MenuXbox ? 278 : 211), row, MenuXbox ? 168 : 128, rowHeight);
                if (MenuButton(alvo, comIcone ? "" : mapeado, false))
                    padBindings.Begin(i);
                if (comIcone)
                {
                    float alturaIcone = MenuXbox ? 24f : 20f;
                    float largura = CostaPadBindings.LarguraIcone(mapeado) * (MenuXbox ? 1f : .85f);
                    CostaPadBindings.DesenharIcone(new Rect(alvo.center.x - largura * .5f, alvo.center.y - alturaIcone * .5f, largura, alturaIcone),
                        mapeado, centeredButton);
                }
            }
            float paginacao = y + (MenuXbox ? 226 : 204);
            float alturaPagina = MenuXbox ? 36f : 26f;
            if (padPage > 0 && MenuButton(new Rect(x, paginacao, MenuXbox ? 62 : 42, alturaPagina), "‹", false, true))
                padPage--;
            if ((padPage + 1) * pageSize < padBindings.Count &&
                MenuButton(new Rect(x + (MenuXbox ? 74 : 53), paginacao, MenuXbox ? 62 : 42, alturaPagina), "›", false, true))
                padPage++;
            if (MenuButton(new Rect(x + (MenuXbox ? 278 : 213), paginacao, MenuXbox ? 168 : 127, alturaPagina),
                    L("Reset gamepad", "Restaurar"), false))
                padBindings.Reset();
            if (!somenteBotoes)
            {
                float coluna = x + 353;
                AjusteControle(coluna, y + 60, L("Steering deadzone", "Zona morta da direção"), "CostaDirecaoZona", ref direcaoZona, .03f, .35f);
                AjusteControle(coluna, y + 101, L("Steering sensitivity", "Sensibilidade da direção"), "CostaDirecaoGanho", ref direcaoGanho, .45f, 1.8f);
                AjusteControle(coluna, y + 142, L("Camera deadzone", "Zona morta da câmera"), "CostaCameraZona", ref cameraZona, .03f, .35f);
                AjusteControle(coluna, y + 183, L("Horizontal look", "Câmera horizontal"), "CostaCameraHorizontal", ref cameraHorizontal, .35f, 2.1f);
                AjusteControle(coluna, y + 224, L("Vertical look", "Câmera vertical"), "CostaCameraVertical", ref cameraVertical, .35f, 2.1f);
                AjusteControle(x, y + 231, L("Aim assist · 0 = off", "Assistência de mira · 0 = desligada"),
                    "CostaAssistenciaMira", ref assistenciaMira, 0f, 1f);
                AjusteControle(coluna, y + 265, L("Camera sway", "Balanço da câmera"), "CostaBalancoCamera", ref balancoCamera, 0f, 1f);
                DesenharVibracao(x, y + 273);
                if (MenuButton(new Rect(x, y + 308, 164, 32),
                    InverterY ? L("Invert Y · On", "Inverter Y · Ligado") : L("Invert Y · Off", "Inverter Y · Desligado"),
                    InverterY, true))
                {
                    InverterY = !InverterY;
                    PlayerPrefs.SetInt("CostaInverterY", InverterY ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (MenuButton(new Rect(x + 172, y + 308, 172, 32),
                    L("Curve · ", "Curva · ") + CostaControleXbox.NomeCurva(CurvaCamera, Portuguese),
                    false, true))
                {
                    CurvaCamera = CostaControleXbox.CurvaValida(((int)CurvaCamera + 1) % 3);
                    PlayerPrefs.SetInt("CostaCameraCurva", (int)CurvaCamera);
                    PlayerPrefs.Save();
                }
                if (MenuButton(new Rect(x, y + 344, 164, 32),
                    TravaMiraSolo ? L("LT snap · Solo", "Trava LT · Solo") : L("LT snap · Off", "Trava LT · Desl."),
                    TravaMiraSolo, true))
                {
                    TravaMiraSolo = !TravaMiraSolo;
                    PlayerPrefs.SetInt("CostaTravaMiraSolo", TravaMiraSolo ? 1 : 0);
                    PlayerPrefs.Save();
                }
                AjusteControle(coluna, y + 306, L("Aim sensitivity (ADS)", "Sensibilidade ao mirar"),
                    "CostaSensibilidadeMira", ref sensibilidadeMira, .35f, 1.50f);
            }
            GUI.enabled = old;
        }

        private void DesenharTesteControle(float x, float y)
        {
            Gamepad pad = CostaUi.MenuPad;
            if (pad?.added != true || !pad.enabled)
            {
                Text(new Rect(x, y, 550, 34),
                    L("Connect a controller to see its input.", "Conecte um controle para ver as entradas."), label, Paper);
                return;
            }
            Text(new Rect(x, y, 570, 27), MenuXbox ? L("Xbox controller", "Controle Xbox") : pad.displayName,
                label, Paper);
            Vector2 direcao = pad.leftStick.ReadUnprocessedValue();
            Vector2 camera = pad.rightStick.ReadUnprocessedValue();
            DesenharAnalogico(new Rect(x + 58, y + 57, 96, 96), direcao, direcaoZona,
                L("Steering", "Direção"), Mathf.Abs(direcao.x) <= direcaoZona);
            DesenharAnalogico(new Rect(x + 283, y + 57, 96, 96), camera, cameraZona,
                L("Camera", "Câmera"), camera.sqrMagnitude <= cameraZona * cameraZona);

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && IntensidadeVibracao > 0f && testVibrationPad == null;
            if (MenuButton(new Rect(x, y + 196, 210, 40), L("Test vibration", "Testar vibração"), false))
            {
                pad.SetMotorSpeeds(.29f * IntensidadeVibracao, .42f * IntensidadeVibracao);
                testVibrationSent = true;
                testVibrationPad = pad;
                testVibrationEnd = Time.realtimeSinceStartup + .35f;
                InputSystem.onAfterUpdate += AtualizarTesteVibracao;
            }
            GUI.enabled = enabled;
            if (IntensidadeVibracao <= 0f || testVibrationSent)
                Text(new Rect(x + 228, y + 198, 340, 35), IntensidadeVibracao <= 0f
                    ? L("Vibration is off in Display.", "A vibração está desligada em Tela.")
                    : L("Pulse sent; hardware support varies.", "Pulso enviado; depende do controle."), label, Grey);
        }

        private void DesenharAnalogico(Rect area, Vector2 eixo, float zona, string nome, bool neutro)
        {
            Text(new Rect(area.x - 55f, area.y - 29f, 205, 24), $"{nome} · {zona:P0}", label, Paper);
            Fill(area, Carbon);
            Vector2 c = area.center;
            Fill(new Rect(area.x, c.y, area.width, 1f), Line);
            Fill(new Rect(c.x, area.y, 1f, area.height), Line);
            float d = area.width * zona;
            Fill(new Rect(c.x - d * .5f, c.y - d * .5f, d, d), Line);
            Vector2 deslocamento = new Vector2(Mathf.Clamp(eixo.x, -1f, 1f), -Mathf.Clamp(eixo.y, -1f, 1f)) * (area.width * .46f);
            Fill(new Rect(c.x + deslocamento.x - 3f, c.y + deslocamento.y - 3f, 6f, 6f), neutro ? Paper : Turquoise);
            Text(new Rect(area.x - 55f, area.yMax + 6f, 205f, 26f),
                $"{eixo.x:+0.00;-0.00;0.00} / {eixo.y:+0.00;-0.00;0.00}  ·  " +
                (neutro ? L("Idle", "Neutro") : L("Active", "Ativo")), label, Grey);
        }

        private void AtualizarTesteVibracao()
        {
            if (testVibrationPad?.added != true || !Application.isFocused ||
                Time.realtimeSinceStartup >= testVibrationEnd)
                PararTesteVibracao();
        }

        private void PararTesteVibracao()
        {
            InputSystem.onAfterUpdate -= AtualizarTesteVibracao;
            if (testVibrationPad?.added == true)
                testVibrationPad.SetMotorSpeeds(0f, 0f);
            testVibrationPad = null;
        }

        private void DesenharVibracao(float x, float y)
        {
            if (MenuButton(new Rect(x, y, 164, 27), L("Grip vibration", "Vibração de aderência"), VibracaoAderencia))
            {
                VibracaoAderencia = !VibracaoAderencia;
                PlayerPrefs.SetInt("CostaVibracaoAderencia", VibracaoAderencia ? 1 : 0);
            }
            if (MenuButton(new Rect(x + 172, y, 164, 27), L("Collision vibration", "Vibração de impacto"), VibracaoColisao))
            {
                VibracaoColisao = !VibracaoColisao;
                PlayerPrefs.SetInt("CostaVibracaoColisao", VibracaoColisao ? 1 : 0);
            }
        }

        private void AjusteControle(float x, float y, string nome, string chave, ref float valor, float min, float max)
        {
            Text(new Rect(x, y, 234, 19), $"{nome}  {valor:0.00}", label, Paper);
            float ajuste = GraphicsSlider(new Rect(x, y + 19, 228, 19), valor, min, max);
            if (!Mathf.Approximately(ajuste, valor))
            {
                valor = ajuste;
                PlayerPrefs.SetFloat(chave, valor);
            }
        }

        internal bool VoltarDosGraficos()
        {
            if (page != ScreenPage.Options || settings != SettingsPage.Graphics || graphicsPage == GraphicsPage.Presets)
                return false;
            graphicsPage = graphicsPage is (GraphicsPage.PacoteHd or GraphicsPage.PacoteUltra) ? GraphicsPage.Advanced : GraphicsPage.Presets;
            return true;
        }

        private void DrawGraphics(float x, float y)
        {
            if (graphicsPage != GraphicsPage.Presets)
            {
                bool pacote = graphicsPage is (GraphicsPage.PacoteHd or GraphicsPage.PacoteUltra);
                if (MenuButton(new Rect(x, y, 150, 40), pacote ? L("‹ Advanced", "‹ Avançados") :
                    L("‹ Presets", "‹ Predefinições"), false, true, 7821))
                    graphicsPage = pacote ? GraphicsPage.Advanced : GraphicsPage.Presets;
                else if (graphicsPage == GraphicsPage.Advanced)
                    DrawAdvancedGraphics(x, y);
                else if (graphicsPage == GraphicsPage.PacoteUltra)
                    DesenharPacoteUltra(x, y);
                else if (graphicsPage == GraphicsPage.PacoteHd)
                    DesenharPacoteHd(x, y);
                else
                    DrawGraphicsDiagnostics(x, y);
                return;
            }

            if (MenuXbox)
            {
                bool quality = graphics.Preset == HarborGraphics.MaxPreset;
                if (MenuButton(new Rect(x, y + 25, 285, 44), L("Performance", "Desempenho"), !quality))
                    SetConsoleGraphicsMode(quality: false);
                if (MenuButton(new Rect(x + 302, y + 25, 285, 44), L("Quality", "Qualidade"), quality))
                    SetConsoleGraphicsMode(quality: true);
                Text(new Rect(x, y + 72, 285, 24), L("60 FPS target · Lightweight", "Meta de 60 FPS · Leve"), label, Grey);
                Text(new Rect(x + 302, y + 72, 285, 24), L("30 FPS target · Volumetrics + HD Shadows", "Meta de 30 FPS · Volumetria + Sombras HD"), label, Grey);
                if (!graphics.MatchesConsoleProfile(quality) || frameCap != HarborGraphics.MetaConsole(quality))
                    Text(new Rect(x, y + 100, 588, 25), L("Custom settings active", "Ajustes personalizados ativos"), label, Copper);
            }
            else
            {
                int recomendado = graphics.PerfilRecomendado;
                Text(new Rect(x, y, 588, 23), graphics.IsCustom || graphics.Extreme
                    ? L("Custom settings active", "Ajustes personalizados ativos")
                    : L("Graphics quality", "Qualidade gráfica"), label, Grey);
                for (int i = 0; i <= HarborGraphics.MaxPreset; i++)
                {
                    string preset = NomeDoPreset(i);
                    var area = new Rect(x + i * 119, y + 28, 112, 44);
                    if (MenuButton(area, preset, graphics.Preset == i && !graphics.IsCustom && !graphics.Extreme && !graphics.PerfilCelular, true))
                        SetGraphicsPreset(i);
                }
                if (!MenuAndroid && MenuButton(new Rect(x, y + 79, 588, 33),
                    L("Use recommended", "Usar recomendado") + " · " + NomeDoPreset(recomendado),
                    graphics.RecomendadoEmUso(recomendado), true, 7833))
                {
                    graphics.UsarPerfilRecomendado();
                    ApplyFrameSettings();
                }
            }
            if (MenuAndroid && MenuButton(new Rect(x, y + 78, 587, 43),
                L("Coastal Mobile · 60 FPS target", "Costa Mobile · meta de 60 FPS"),
                graphics.PerfilCelular, true, 7832))
            {
                graphics.AplicarPerfilCelular();
                if (graphics.PerfilCelular)
                {
                    frameCap = CostaPerfisVisuais.MetaCelular;
                    ApplyFrameSettings();
                }
            }
            float inicio = y + (MenuXbox ? 132 : MenuAndroid ? 127 : 121);
            Fill(new Rect(x, inicio, 588, 1), Line);
            Text(new Rect(x, inicio + 8, 285, 28), L("3D resolution", "Resolução 3D"), label, Grey);
            Text(new Rect(x + 302, inicio + 8, 285, 28), L("View distance", "Distância de visão"), label, Grey);
            var imagem = ValoresDaImagem();
            Text(new Rect(x, inicio + 35, 285, 32), imagem.Escala, subhead, Paper);
            Text(new Rect(x + 302, inicio + 35, 285, 32), imagem.Distancia, subhead, Paper);
            BotaoFsr(new Rect(x, inicio + 77, 285, 48), 7886);
            BotaoAdaptativo(new Rect(x + 302, inicio + 77, 285, 48), 7887, true);
            BotaoRayTracing(new Rect(x, inicio + 135, 285, 48), 7888);
            BotaoPathTracing(new Rect(x + 302, inicio + 135, 285, 48), 7889);
            if (MenuButton(new Rect(x, inicio + 193, 285, 48), L("Advanced settings", "Ajustes avançados"), false, true, 7822))
                graphicsPage = GraphicsPage.Advanced;
            if (MenuButton(new Rect(x + 302, inicio + 193, 285, 48), L("Diagnostics", "Diagnóstico"), false, true, 7823))
                graphicsPage = GraphicsPage.Diagnostics;
        }

        private (int pedido, int efetivo, int metros) ultimaImagem;
        private (string Escala, string Distancia, string Fsr) valoresDaImagem;

        private (string Escala, string Distancia, string Fsr) ValoresDaImagem()
        {
            int pedido = graphics.ResolutionPercent, efetivo = graphics.ActualPercent, metros = graphics.Distance;
            if (ultimaImagem != (pedido, efetivo, metros) || valoresDaImagem.Escala == null)
            {
                ultimaImagem = (pedido, efetivo, metros);
                valoresDaImagem = (efetivo == pedido ? $"{pedido}%" : $"{pedido}% → {efetivo}%", $"{metros} m", $"FSR 1.0 · {efetivo}%");
            }
            return valoresDaImagem;
        }

        private void BotaoFsr(Rect area, int foco)
        {
            if (graphics.HdrpAtivo)
            {
                var mode = graphics.HdrpUpscaler;
                string labelUpscaler = mode switch
                {
                    CostaHdrpRayTracing.HdrpUpscalerMode.STP => L("Upscaler · STP", "Upscaler · STP"),
                    CostaHdrpRayTracing.HdrpUpscalerMode.FSR2 => L("Upscaler · FSR 2", "Upscaler · FSR 2"),
                    CostaHdrpRayTracing.HdrpUpscalerMode.FSR3External => L("Upscaler · FSR 3", "Upscaler · FSR 3"),
                    _ => L("Upscaler · Off", "Upscaler · Desligado"),
                };
                if (MenuButton(area, labelUpscaler, mode != CostaHdrpRayTracing.HdrpUpscalerMode.Off, true, foco))
                    graphics.CycleHdrpUpscaler();
                return;
            }
            bool compatible = graphics.FsrSupported;
            string fsr = !compatible ? L("FSR 1.0 · Unavailable", "FSR 1.0 · Indisponível") :
                !graphics.FsrEnabled ? L("FSR 1.0 · Off", "FSR 1.0 · Desligado") :
                graphics.ActualPercent >= 100 ? L("FSR · Native", "FSR · Nativo") :
                graphics.FsrAplicado ? ValoresDaImagem().Fsr : L("FSR · Idle", "FSR · Inativo");
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && compatible;
            if (MenuButton(area, fsr, graphics.FsrEnabled && compatible, true, foco))
                graphics.ToggleFsr();
            GUI.enabled = enabled;
        }

        private void BotaoRayTracing(Rect area, int foco)
        {
            bool compatible = graphics.RayTracingSupported;
            string labelRt = !compatible ? L("Ray Tracing · Unavailable", "Ray Tracing · Indisponível") :
                graphics.RayTracingEnabled ? L("Ray Tracing · On", "Ray Tracing · Ligado") :
                L("Ray Tracing · Off", "Ray Tracing · Desligado");
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && compatible;
            if (MenuButton(area, labelRt, graphics.RayTracingEnabled && compatible, true, foco))
                graphics.ToggleRayTracing();
            GUI.enabled = enabled;
        }

        private void BotaoPathTracing(Rect area, int foco)
        {
            bool compatible = graphics.RayTracingSupported;
            string labelPt = !compatible ? L("Path Tracing · Unavailable", "Path Tracing · Indisponível") :
                graphics.PathTracingEnabled ? L("Path Tracing · On", "Path Tracing · Ligado") :
                L("Path Tracing · Off", "Path Tracing · Desligado");
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && compatible;
            if (MenuButton(area, labelPt, graphics.PathTracingEnabled && compatible, true, foco))
                graphics.TogglePathTracing();
            GUI.enabled = enabled;
        }

        private void BotaoAdaptativo(Rect area, int foco, bool completo)
        {
            bool enabled = GUI.enabled;
            string estado = !graphics.AdaptiveSupported ? L("Unavailable", "Indisponível") :
                graphics.AdaptiveResolution ? L("On", "Ligada") : L("Off", "Desligada");
            if (completo)
                estado = !graphics.AdaptiveSupported ? L("Adaptive · Unavailable", "Adaptativa · Indisponível") :
                    graphics.AdaptiveResolution ? L("Adaptive · On", "Adaptativa · Ligada") : L("Adaptive · Off", "Adaptativa · Desligada");
            GUI.enabled = enabled && graphics.AdaptiveSupported;
            if (MenuButton(area, estado, graphics.AdaptiveResolution && graphics.AdaptiveSupported, true, foco))
                graphics.ToggleAdaptiveResolution();
            GUI.enabled = enabled;
        }

        private void DrawAdvancedGraphics(float x, float y)
        {
            Text(new Rect(x + 165, y, 245, 40), L("Advanced settings", "Ajustes avançados"), subhead, Paper);
            if (CostaPacoteHd.Plataforma && MenuButton(new Rect(x + 423, y, 165, 40),
                L("HD Texture Pack", "Pacote HD"), false, true, 7875))
                graphicsPage = GraphicsPage.PacoteHd;
            if (MenuXbox && MenuButton(new Rect(x + 423, y, 165, 40),
                L("Ultra Pack · 4K", "Pacote Ultra · 4K"), false, true, 7875))
                graphicsPage = GraphicsPage.PacoteUltra;
            float right = x + 302;
            Fill(new Rect(x, y + 68, 286, 183), Rail);
            Fill(new Rect(right, y + 68, 286, 183), Rail);
            float inset = x + 12;
            float options = right + 12;

            Text(new Rect(inset, y + 78, 262, 23),
                L($"3D resolution   {graphics.ResolutionPercent}%", $"Resolução 3D   {graphics.ResolutionPercent}%"), label, Paper);
            graphics.SetScale(GraphicsSlider(new Rect(inset, y + 104, 262, 31), graphics.ResolutionPercent, 0, 100));
            int percent = graphics.ActualPercent;
            string scaleNote;
            if (graphics.AdaptiveResolution && graphics.AdaptiveSupported)
                scaleNote = L($"Rendering at {percent}%", $"Renderizando a {percent}%");
            else if (percent != graphics.ResolutionPercent)
                scaleNote = L($"Engine minimum   {percent}%", $"Mínimo da Unity   {percent}%");
            else
                scaleNote = null;
            if (scaleNote != null)
                Text(new Rect(inset, y + 136, 262, 22), scaleNote, label, Grey);
            Fill(new Rect(inset, y + 164, 262, 1), Line);
            Text(new Rect(inset, y + 174, 262, 23), L($"View distance   {graphics.Distance} m",
                $"Distância de visão   {graphics.Distance} m"), label, Paper);
            graphics.SetDistance(GraphicsSlider(new Rect(inset, y + 202, 262, 32), graphics.Distance,
                HarborGraphics.MinDistance, HarborGraphics.MaxDistance));

            Text(new Rect(options, y + 78, 262, 23), L("Shadows", "Sombras"), label, Paper);
            for (int i = 0; i <= HarborGraphics.MaxPreset; i++)
            {
                string name = i == 0 ? L("Off", "Sem") : i == 4 ? "Ultra" : QualityLabel(i);
                if (MenuButton(new Rect(options + i * 53, y + 105, 50, 32), name, graphics.ShadowQuality == i, true))
                    graphics.SetShadows(i);
            }

            Text(new Rect(options, y + 144, 262, 22), L("Textures", "Texturas"), label, Paper);
            for (int i = 0; i < 4; i++)
            {
                if (MenuButton(new Rect(options + i * 66, y + 169, 63, 32), QualityLabel(i),
                        graphics.TextureQuality == i, true))
                    graphics.SetTextures(i);
            }

            bool enabled = GUI.enabled;
            BotaoFsr(new Rect(options, y + 211, MenuSimplificado ? 200 : 146, 32), 7871);
            if (!MenuSimplificado && MenuButton(new Rect(options + 152, y + 211, 110, 32), L("Extreme potato", "Batata extremo"), graphics.Extreme, true))
            {
                graphics.SetExtreme();
                frameCap = 60;
                vsync = false;
                ApplyFrameSettings();
            }
            Text(new Rect(inset, y + 252, 147, 32), L("Adaptive resolution", "Resolução adaptativa"), label, Paper);
            BotaoAdaptativo(new Rect(inset + 147, y + 252, 115, 32), 7872, false);
            int blur = graphics.DesfoqueDoPerfil;
            string blurAmount = !graphics.MotionBlurSupported ? L("Unavailable", "Indisponível") :
                blur == 0 ? L("Off", "Desligado") : $"{blur}%";
            GUI.enabled = enabled && graphics.MotionBlurSupported && !CostaTvSettings.ConfortoVisual;
            if (MenuButton(new Rect(options, y + 252, 200, 32), (Application.isMobilePlatform || MenuXbox
                ? L("Camera blur", "Desfoque de câmera") : L("Object blur", "Desfoque de objetos")) + " · " + blurAmount, false, true, 7873))
                graphics.SetMotionBlur(blur >= 100 ? 0 : (blur / 25 + 1) * 25);
            GUI.enabled = enabled && graphics.MotionBlurSupported && blur > 0 && !CostaTvSettings.ConfortoVisual;
            if (MenuButton(new Rect(options + 206, y + 252, 56, 32), L("Off", "Desligar"), false, true))
                graphics.SetMotionBlur(0);
            GUI.enabled = enabled;
            if (MenuButton(new Rect(inset,y+289,124,29),L("Lock scale","Travar escala"),graphics.ScaleLocked,true))
                graphics.ToggleScaleLock();
            if (MenuButton(new Rect(inset+135,y+289,135,29),L("Lock world","Travar mundo"),graphics.WorldLocked,true))
                graphics.ToggleWorldLock();
            if (MenuSimplificado)
                DesenharEspelhos(new Rect(options, y + 289, 240, 33));
            else if (graphics.OclusaoDisponivel)
            {
                int pedido = graphics.OclusaoPedida;
                string oclusao = pedido switch
                {
                    1 => L("Soft", "Suave"),
                    2 => L("Strong", "Forte"),
                    _ => L("Off", "Desligada")
                };
                int ativa = graphics.OclusaoAtiva;
                if (pedido > 0 && ativa == 0)
                    oclusao = L("Paused", "Pausada");
                else if (pedido == 2 && ativa == 1)
                    oclusao = L("Soft (limited)", "Suave (limite)");
                if (MenuButton(new Rect(options, y + 289, CostaPacoteHd.Plataforma ? 125 : 240, 29),
                    L("Occlusion", "Oclusão") + " · " + oclusao, pedido > 0, true, 7874))
                    graphics.AlterarOclusao();
            }
            if (!MenuSimplificado && CostaPacoteHd.Plataforma)
                BotaoSsrPiso(new Rect(options + 128, y + 289, 134, 29));
            int densidade=CostaTvSettings.DensidadeSolo;
            string modo=densidade switch {1=>L("Base","Base"),2=>L("Full when safe","Cheia com folga"),_=>L("Automatic","Automática")};
            if(MenuButton(new Rect(x,y+325,285,34),L("Population · ","População · ")+modo,densidade!=0,true,7918))
                CostaTvSettings.MudarDensidadeSolo();
            int agoraDensidade=CostaTvSettings.DensidadeSolo;
            bool limitado=HarborGraphics.PerfilLeveDoLauncher||MemoriaPressionada;
            string detalhe=agoraDensidade!=1&&limitado?
                L("Solo · Device/memory limit","Solo · Limite do aparelho/memória"):
                CostaDensidadeDaCidade.ExtrasPermitidos(agoraDensidade,GraphicsPreset,false,false)?
                    L("Solo · Extra when safe","Solo · Extras quando há folga"):
                    L("Solo · Base, graphics unchanged","Solo · Base, gráficos intactos");
            Text(new Rect(x+298,y+325,288,34),detalhe,label,Grey);
        }

        internal string UltimaEtapaXbox{get;set;}="";
        private void DrawGraphicsDiagnostics(float x, float y)
        {
            Text(new Rect(x + 165, y, 420, 40), L("Diagnostics", "Diagnóstico"), subhead, Paper);
            DesenharBenchmark(x, y + 64);
            string textoHud = mostrarDiagnostico ? L("Performance HUD · On", "HUD de diagnóstico · Ligado")
                : L("Performance HUD · Off", "HUD de diagnóstico · Desligado");
            if (MenuButton(new Rect(x, y + (MenuAndroid ? 112 : 278), 285, 42), textoHud, mostrarDiagnostico, true, 7824))
            {
                mostrarDiagnostico = !mostrarDiagnostico;
                if (!mostrarDiagnostico) SuspenderDiagnostico();
                PlayerPrefs.SetInt("CostaHudDiagnostico", mostrarDiagnostico ? 1 : 0);
                PlayerPrefs.Save();
            }
            if (mostrarDiagnostico)
                Text(new Rect(x + 296, y + (MenuAndroid ? 112 : 278), 292, 42),
                    L("Unity MiB · DC: draw calls", "MiB da Unity · DC: draw calls"), label, Grey);
            string rotBenchVis = benchmarkVisual.Ativo
                ? L("Visual Benchmark · Stop", "Benchmark visual · Parar")
                : L("Visual Benchmark", "Benchmark visual");
            if (MenuButton(new Rect(x + 296, y + (MenuAndroid ? 112 : 326), 285, 34), rotBenchVis, benchmarkVisual.Ativo))
            {
                if (benchmarkVisual.Ativo) benchmarkVisual.Cancelar();
                else
                {
                    benchmarkVisual.Iniciar();
                    AoIniciarBenchmarkVisual?.Invoke();
                }
            }
            string comparacao=benchmark.ComparacaoDasMedicoes(Portuguese);
            if (MenuAndroid)
            {
                if(comparacao.Length>0)
                    Text(new Rect(x,y+160f,588,24),comparacao,label,Grey);
                return;
            }

            Fill(new Rect(x, y + 112, 588, 159), Rail);
            string desempenho = graphics.DiagnosticoDisponivel
                ? $"{1000f / graphics.MeanFrame:0} FPS · P95 {graphics.Frame95:0.#} / P99 {graphics.Frame99:0.#} ms"
                : MenuXbox&&UltimaEtapaXbox.Length>0?AjustarLinha(
                    L("Previous boot · ","Arranque anterior · ")+UltimaEtapaXbox,label,560f):
                    L("Play to sample performance","Jogue para medir o desempenho");
            string memoria = graphics.ReservedMiB > 0
                ? $"Unity {graphics.AllocatedMiB:0}/{graphics.ReservedMiB:0} MiB" : L("Memory N/A", "Memória N/D");
            string cpu = graphics.CpuMs > 0 ? $"{graphics.CpuMs:0.0} ms" : "—";
            string gpu = graphics.GpuMs > 0 ? $"{graphics.GpuMs:0.0} ms" : "—";
            Text(new Rect(x + 12, y + 120, 560, 32), desempenho, label, Paper);
            Text(new Rect(x + 12, y + 155, 560, 29), $"CPU {cpu}  ·  GPU {gpu}", label, Grey);
            Text(new Rect(x + 12, y + 186, 560, 29), $"{memoria} · GC {graphics.ManagedCollections}", label, Grey);
            string travas = !graphics.AdaptiveResolution ? "" :
                (graphics.ScaleLocked ? L(" · Fixed scale", " · Escala fixa") : L(" · Auto scale", " · Escala auto")) +
                (graphics.WorldLocked ? L(" · Fixed world", " · Mundo fixo") : L(" · Auto world", " · Mundo auto"));
            Text(new Rect(x + 12, y + 217, 560, 29), graphics.AdaptiveStatus + travas, label, Grey);
            if(comparacao.Length>0)
                Text(new Rect(x+12,y+247,564,20),comparacao,label,Grey);
        }

        private CostaBenchmarkVisual benchmarkVisual;
        internal System.Action AoIniciarBenchmarkVisual { get; set; }
        internal bool HudSempreVisivel => PlayerPrefs.GetInt("CostaHudSempreVisivel", 0) != 0;

        private string caminhoBenchmarkCopiado, caminhoBenchmarkFalha;
        private bool? resumoBenchmarkCopiado;
        private void DesenharBenchmark(float x, float y)
        {
            _ = benchmark.UltimoArquivo; // Recolhe a escrita concluída antes de habilitar Exportar.
            bool ativo = benchmark.Estado is CostaBenchmark.Etapa.NaFila or CostaBenchmark.Etapa.Aquecendo or CostaBenchmark.Etapa.Gravando;
            if (MenuButton(new Rect(x, y, 181, 28), ativo ? L("Cancel benchmark", "Cancelar medição") :
                L("Benchmark · 30s", "Medição · 30 s"), ativo, true))
            {
                falhouCompartilhar = false;
                caminhoBenchmarkCopiado = caminhoBenchmarkFalha = null;
                resumoBenchmarkCopiado=null;
                if (ativo) benchmark.Cancelar(); else benchmark.Armar();
            }
            if (benchmark.PodeExportar && MenuButton(new Rect(x + 186, y, 133, 28), L("Export JSON", "Exportar JSON"), false, true))
            {
                falhouCompartilhar = false;
                caminhoBenchmarkCopiado = caminhoBenchmarkFalha = null;
                benchmark.Exportar();
            }
            string arquivo = benchmark.UltimoArquivo;
            string texto = arquivo != null ? (arquivo.Length == 0 ? L("Export failed", "Falha ao exportar") :
                L("Saved in Benchmarks", "Salvo em Benchmarks")) : benchmark.Estado switch
            {
                CostaBenchmark.Etapa.NaFila => L("Resume gameplay to measure", "Volte ao jogo para medir"),
                CostaBenchmark.Etapa.Interrompido => L("Benchmark interrupted", "Medição interrompida"),
                CostaBenchmark.Etapa.Resultado => benchmark.ResultadoCurto,
                _ => ""
            };
            bool resumoDisponivel=!MenuXbox&&benchmark.PodeCopiarResumo;
            if (MenuAndroid && benchmark.PodeExportar)
            {
                // Compartilhar o diagnóstico não requer exportar primeiro nem
                // procurar Android/data no gerenciador de arquivos.
                if (MenuButton(new Rect(x+325,y,137,28),falhouCompartilhar?L("Retry share","Tentar compartilhar"):
                    L("Share JSON","Compartilhar"),false,true))
                    falhouCompartilhar = !benchmark.Compartilhar();
                if(!resumoDisponivel)Text(new Rect(x + 466, y, 126, 28), falhouCompartilhar ? L("Cannot share", "Sem destino") :
                    arquivo == null ? "" : arquivo.Length == 0 ? L("Failed", "Falhou") : L("Saved", "Salvo"), label, Grey);
            }
            else if (!MenuSimplificado && arquivo != null && arquivo.Length > 0)
            {
                string caminho = benchmark.CaminhoUltimoArquivo;
                string rotuloCaminho=caminhoBenchmarkCopiado==caminho?L("Path copied","Caminho copiado"):
                    caminhoBenchmarkFalha==caminho?L("Retry copy path","Tentar caminho"):L("Copy path","Copiar caminho");
                if (MenuButton(new Rect(x+325,y,137,28),rotuloCaminho,false,true))
                {
                    bool ok = CostaOnlinePanel.CopiarTextoLocal(caminho);
                    caminhoBenchmarkCopiado = ok ? caminho : null;
                    caminhoBenchmarkFalha = ok ? null : caminho;
                }
                if(!resumoDisponivel)Text(new Rect(x + 466, y, 126, 28), !string.IsNullOrEmpty(caminho) && caminhoBenchmarkCopiado == caminho ?
                    L("Copied", "Copiado") : !string.IsNullOrEmpty(caminho) && caminhoBenchmarkFalha == caminho ?
                    L("Copy failed", "Falha na cópia") : L("Saved", "Salvo"), label, Grey);
            }
            else
                Text(new Rect(x+325,y,resumoDisponivel?137:267,28),resumoDisponivel?
                    (arquivo!=null&&arquivo.Length==0?L("Export failed","Falha ao exportar"):
                    benchmark.Estado==CostaBenchmark.Etapa.Interrompido?L("Partial","Parcial"):L("Result","Resultado")):texto,label,Grey);
            string rotuloResumo=resumoBenchmarkCopiado==true?L("Stats copied","Dados copiados"):
                resumoBenchmarkCopiado==false?L("Retry copy","Tentar cópia"):L("Copy stats","Copiar dados");
            if(resumoDisponivel&&MenuButton(new Rect(x+466,y,126,28),rotuloResumo,false,true))
            {
                string dados=benchmark.ResumoCompartilhavel(Portuguese);
                resumoBenchmarkCopiado=!string.IsNullOrEmpty(dados)&&CostaOnlinePanel.CopiarTextoLocal(dados);
            }
            string detalhe = benchmark.DetalheDaMedicao(Portuguese);
            if (detalhe.Length > 0)
                Text(new Rect(x, y + 29f, 588, 19), detalhe, label, Grey);
        }

        private void SetGraphicsPreset(int preset)
        {
            graphics.SetPreset(preset);
            ApplyFrameSettings();
        }

        private void SetConsoleGraphicsMode(bool quality)
        {
            graphics.SetConsoleProfile(quality);
            frameCap = HarborGraphics.MetaConsole(quality);
            vsync = false;
            ApplyFrameSettings();
            graphics.Flush();
        }

        private static string NomeDoPreset(int perfil) =>
            perfil == 0 ? L("Super Low", "Super baixa") : perfil == 4 ? "Ultra" : QualityLabel(perfil);

        private static string QualityLabel(int quality) => quality switch
        {
            0 => L("Min", "Mínima"),
            1 => L("Low", "Baixa"),
            2 => L("Medium", "Média"),
            _ => L("High", "Alta")
        };

        private static float GraphicsSlider(Rect bounds, float value, float min, float max)
        {
            Color old = GUI.color;
            GUI.color = Color.white;
            float result = CostaUi.Slider(bounds, value, min, max, orla: true);
            GUI.color = old;
            return result;
        }

        private static readonly int[] LimitesDeQuadros = { 30, 45, 60, 90, 120 };
        private double hzDasLegendas = -1d;
        private string[] legendasDeLimite;
        private int hzMostradoNoVSync = -1;
        private string legendaVSync;

        private string LegendaDoLimite(int pedido, double displayHz)
        {
            if (legendasDeLimite == null || hzDasLegendas != displayHz)
            {
                hzDasLegendas = displayHz;
                legendasDeLimite = new string[LimitesDeQuadros.Length];
                for (int i = 0; i < LimitesDeQuadros.Length; i++)
                {
                    int limite = LimitesDeQuadros[i];
                    int efetivo = MenuAndroid ? CostaCadenciaMobile.Efetiva(limite, displayHz) : limite;
                    legendasDeLimite[i] = efetivo == limite ? limite.ToString() : $"{limite} → ~{efetivo}";
                }
            }
            int indice = Array.IndexOf(LimitesDeQuadros, pedido);
            return indice >= 0 ? legendasDeLimite[indice] : pedido.ToString();
        }

        private void LimitesDaTela(float x, float y)
        {
            double hz = Screen.currentResolution.refreshRateRatio.value;
            if (!(hz >= 1 && hz <= 1000)) hz = 0;
            bool livre = !MenuSimplificado && !Application.isMobilePlatform;
            int total = livre ? 1 : 0, indice = 0;
            int atual = frameCap;
            foreach (int limite in LimitesDeQuadros)
                if (CostaPainelDaOrla.ExibirLimite(limite, MenuAndroid, hz, atual)) total++;
            bool limiteEmEspera = vsync && livre;
            Text(new Rect(x, y, 120, 42), limiteEmEspera ? L("Without VSync", "Sem VSync") :
                L("Frame limit", "Limite de FPS"), label, limiteEmEspera ? Grey : Paper);
            for (int i = 0; i < LimitesDeQuadros.Length; i++)
            {
                int limite = LimitesDeQuadros[i];
                if (!CostaPainelDaOrla.ExibirLimite(limite, MenuAndroid, hz, atual)) continue;
                var alvo = CostaPainelDaOrla.BotaoDoLimite(indice++, total);
                if (MenuButton(new Rect(x + alvo.X, y, alvo.Largura, 42), LegendaDoLimite(limite, hz),
                        atual == limite, true, 7880 + i))
                {
                    frameCap = limite;
                    ApplyFrameSettings();
                }
            }
            if (!livre) return;
            var fim = CostaPainelDaOrla.BotaoDoLimite(indice, total);
            if (MenuButton(new Rect(x + fim.X, y, fim.Largura, 42), L("Unlimited", "Ilimitado"), atual == -1, true, 7885))
            {
                frameCap = -1;
                ApplyFrameSettings();
            }
        }

        private void DrawDisplay(float x, float y)
        {
            if (editarHudFixo && CostaHudContexto.PlataformaAdaptada)
            {
                DesenharHudFixo(x, y);
                return;
            }
            if (!MenuSimplificado && !Application.isMobilePlatform)
            {
                string rotuloModo = modoTela switch
                {
                    0 => L("Windowed", "Janela"),
                    2 => L("Exclusive FS", "Tela cheia"),
                    _ => L("Borderless", "Sem bordas")
                };
                if (MenuButton(new Rect(x, y, 198, 34), L("Mode · ", "Modo · ") + rotuloModo, modoTela > 0))
                    AplicarModoTela((modoTela + 1) % 3);
                var listaRes = ObterResolucoes();
                int atualRes = IndiceResolucaoAtual(listaRes);
                string rotuloRes = atualRes >= 0
                    ? $"{listaRes[atualRes].Width}×{listaRes[atualRes].Height}"
                    : $"{Screen.width}×{Screen.height}";
                if (MenuButton(new Rect(x + 204, y, 156, 34), rotuloRes, false, true))
                {
                    int proximo = CostaControlesHud.ProximoIndiceResolucao(atualRes, listaRes.Count, 1);
                    if (proximo >= 0)
                        AplicarResolucao(listaRes[proximo].Width, listaRes[proximo].Height);
                }
            }

            float frame = y + (MenuSimplificado || Application.isMobilePlatform ? 0 : 48);
            if (!MenuXbox)
            {
                LimitesDaTela(x, frame);
                if (!MenuSimplificado && !Application.isMobilePlatform &&
                    MenuButton(new Rect(x + 366, y, 81, 34), "VSync", vsync))
                {
                    vsync = !vsync;
                    ApplyFrameSettings();
                }
                if (!MenuSimplificado && !Application.isMobilePlatform && vsync)
                {
                    int hz = CostaPressaoDeQuadro.FrequenciaVSync(QualitySettings.vSyncCount,
                        Screen.currentResolution.refreshRateRatio.value);
                    if (hz != hzMostradoNoVSync)
                    {
                        hzMostradoNoVSync = hz;
                        legendaVSync = hz > 0 ? $"{hz} Hz" : null;
                    }
                    Text(new Rect(x + 454, y, 133, 34),
                        legendaVSync ?? L("Display rate", "Taxa da tela"), label, Grey);
                }
            }

            Fill(new Rect(x, frame + 47, 588, 1), Line);
            bool habilitado = GUI.enabled;
            bool conforto = CostaTvSettings.ConfortoVisual;
            Text(new Rect(x, frame + 53, 282, 24), conforto ?
                L("Shake off · Visual comfort", "Tremor desligado · Conforto visual") :
                L($"Camera shake {CameraShake:P0}", $"Tremor da câmera {CameraShake:P0}"), label, Paper);
            GUI.enabled = habilitado && !conforto;
            float shake = GraphicsSlider(new Rect(x, frame + 80, 276, 27), conforto ? 0f : CameraShake, 0f, 1f);
            GUI.enabled = habilitado;
            if (!conforto && !Mathf.Approximately(CameraShake, shake))
            {
                CameraShake = shake;
                PlayerPrefs.SetFloat("CostaCameraShake", shake);
            }

            Text(new Rect(x + 302, frame + 53, 282, 24),
                L($"Vibration {IntensidadeVibracao:P0}", $"Vibração {IntensidadeVibracao:P0}"), label, Paper);
            float vibracao = GraphicsSlider(new Rect(x + 302, frame + 80, 276, 27), IntensidadeVibracao, 0f, 1f);
            if (!Mathf.Approximately(IntensidadeVibracao, vibracao))
            {
                IntensidadeVibracao = vibracao;
                PlayerPrefs.SetFloat("CostaVibracao", vibracao);
            }

            if (MenuButton(new Rect(x, frame + 115, 285, 41), L("FPS counter", "Contador de FPS"), MostrarFps))
            {
                MostrarFps = !MostrarFps;
                PlayerPrefs.SetInt("CostaMostrarFps", MostrarFps ? 1 : 0);
                PlayerPrefs.Save();
            }
            string unidade = Velocimetro switch { 1 => "mph", 2 => L("Off", "Desligado"), _ => "km/h" };
            if (MenuButton(new Rect(x + 302, frame + 115, 285, 41),
                L("Speedometer · ", "Velocímetro · ") + unidade, Velocimetro != 2))
            {
                Velocimetro = (Velocimetro + 1) % 3;
                PlayerPrefs.SetInt("CostaVelocimetro", Velocimetro);
                PlayerPrefs.Save();
            }

            Fill(new Rect(x, frame + 165, 588, 1), Line);
            float hudY = frame + 175;
            Text(new Rect(x, hudY, 108, 32), "HUD", label, Paper);
            SetHud(new Rect(x + 113, hudY, 103, 32), L("Full", "Completo"), HarborHud.Mode.Full);
            SetHud(new Rect(x + 223, hudY, 112, 32), L("Contextual", "Contextual"), HarborHud.Mode.Contextual);
            SetHud(new Rect(x + 342, hudY, 105, 32), L("Minimal", "Mínimo"), HarborHud.Mode.Minimal);
            if (CostaHudContexto.PlataformaAdaptada && MenuButton(new Rect(x + 453, hudY, 134, 32),
                    L("Pin HUD items", "Fixar no HUD"), false, foco: 7874))
                editarHudFixo = true;

            if (!MenuSimplificado)
                DesenharEspelhos(new Rect(x + 367, hudY + 40, 128, 32));

            float titleY = hudY + 40;
            Text(new Rect(x, titleY, 110, 32), L("Title scene", "Fundo do menu"), label, Paper);
            if (CapaInicialLeveNoXbox)
                Text(new Rect(x + 113, titleY, 378, 32), L("Lightweight until first play", "Leve até entrar na cidade"), label, Grey);
            else
            {
                if (MenuButton(new Rect(x + 113, titleY, 120, 32), L("Live city", "Cidade ao vivo"), LiveTitle))
                {
                    titleBackground = 1;
                    PlayerPrefs.SetInt("CostaCityTitle", titleBackground);
                }
                if (MenuButton(new Rect(x + 240, titleY, 118, 32), L("Lightweight", "Leve"), !LiveTitle))
                {
                    titleBackground = 0;
                    PlayerPrefs.SetInt("CostaCityTitle", titleBackground);
                }
            }

            DrawTvStep(x, hudY + 81, L("Vehicle camera return", "Retorno da câmera do veículo"),
                CostaTvSettings.RetornoCameraIndice == CostaTvSettings.MaximoRetornoCamera
                    ? L("Manual", "Manual")
                    : $"{CostaTvSettings.RetornoCameraSegundos:0.##} s",
                CostaTvSettings.RetornoCameraIndice, CostaTvSettings.MaximoRetornoCamera, CostaTvSettings.MudarRetornoCamera);
            int limitePasseio=CostaControlesHud.LimiteDePasseioKmh(CostaTvSettings.LimitePasseio);
            DrawTvStep(x,hudY+123,L("Car limit · Free Roam solo","Limite do carro · Livre solo"),
                limitePasseio==0?L("Off","Não"):$"{limitePasseio} km/h",
                CostaTvSettings.LimitePasseio,3,CostaTvSettings.MudarLimitePasseio);
            if(limitePasseio>0)
                Text(new Rect(x+481,hudY+123,107,34),L("Nitro bypass","Nitro libera"),label,Grey);
            int radar=CostaTvSettings.LenteDoRadar;
            DrawTvStep(x,hudY+165,L("Minimap view","Visão do minimapa"),
                radar==1?L("Near","Perto"):radar==2?L("Wide","Amplo"):L("Auto","Auto"),
                radar,2,CostaTvSettings.MudarLenteDoRadar);
            // A régua continua indicando metros reais em todas as lentes.
            Text(new Rect(x+481,hudY+165,107,34),
                radar==1?L("Details","Detalhes"):radar==2?L("More area","Mais área"):L("By speed","Por velocidade"),
                label,Grey);
            bool sempre = HudSempreVisivel;
            if (MenuButton(new Rect(x, hudY + 207, 290, 34),
                sempre ? L("Dynamic HUD · Always On", "HUD dinâmico · Sempre visível")
                       : L("Dynamic HUD · Auto-hide", "HUD dinâmico · Recolher"),
                sempre))
            {
                PlayerPrefs.SetInt("CostaHudSempreVisivel", sempre ? 0 : 1);
                PlayerPrefs.Save();
            }
            Text(new Rect(x + 298, hudY + 207, 74, 34), "FOV", label, Paper);
            bool fovHabilitado = GUI.enabled;
            GUI.enabled = fovHabilitado && FovBase > CostaControlesHud.FovBaseMinimo;
            if (MenuButton(new Rect(x + 372, hudY + 207, 50, 34), "−", false, true))
            {
                FovBase = CostaControlesHud.FovBaseValido(FovBase - 2f);
                PlayerPrefs.SetFloat("CostaFovBase", FovBase);
                PlayerPrefs.Save();
            }
            GUI.enabled = fovHabilitado;
            Text(new Rect(x + 428, hudY + 207, 98, 34), $"{FovBase:0}°", centeredButton, Paper);
            GUI.enabled = fovHabilitado && FovBase < CostaControlesHud.FovBaseMaximo;
            if (MenuButton(new Rect(x + 532, hudY + 207, 56, 34), "+", false, true))
            {
                FovBase = CostaControlesHud.FovBaseValido(FovBase + 2f);
                PlayerPrefs.SetFloat("CostaFovBase", FovBase);
                PlayerPrefs.Save();
            }
            GUI.enabled = fovHabilitado;
        }

        private void DesenharHudFixo(float x, float y)
        {
            Text(new Rect(x, y, 410, 34), L("Always show in the HUD", "Mostrar sempre no HUD"), label, Paper);
            Text(new Rect(x, y + 41, 535, 28),
                L("Applies to the Contextual and Minimal HUDs.", "Vale para os modos Contextual e Mínimo."), label, Grey);
            DesenharItemFixo(x, y + 82, HudFixo.Mapa, L("Minimap", "Minimapa"));
            DesenharItemFixo(x + 205, y + 82, HudFixo.Bussola, L("Compass", "Bússola"));
            DesenharItemFixo(x, y + 126, HudFixo.Medidores, L("Health and stamina", "Vida, colete e fôlego"));
            DesenharItemFixo(x + 205, y + 126, HudFixo.Dinheiro, L("Money", "Dinheiro"));
            DesenharItemFixo(x, y + 170, HudFixo.Equipamento, L("Loadout", "Equipamento"));
            if (MenuXbox)
                DesenharItemFixo(x + 205, y + 170, HudFixo.Atalhos, L("Button guide", "Guia do controle"));
            else if (MenuAndroid)
                DesenharItemFixo(x + 205, y + 170, HudFixo.ControlesDeCombate, L("Combat buttons", "Botões de combate"));
            if (MenuButton(new Rect(x, y + 232, 202, 38), L("Back to Display", "Voltar à Tela"), false))
                editarHudFixo = false;
        }

        private void DesenharItemFixo(float x, float y, HudFixo item, string nome)
        {
            bool fixado = CostaHudContexto.Fixado(item);
            if (MenuButton(new Rect(x, y, 199, 36), fixado ? "✓  " + nome : nome, fixado, foco: 8100 + (int)item))
                CostaHudContexto.Alternar(item);
        }

        private void DesenharEspelhos(Rect area)
        {
            if (graphics.PerfilCelular)
            {
                Text(area, L("Mirrors off · Coastal Mobile", "Espelhos desligados · Costa Mobile"), label, Grey);
                return;
            }
            int maximo = MenuAndroid ? 3 : 4;
            int qualidade = Mathf.Min(MirrorQuality, maximo);
            string espelhos = qualidade switch
            {
                0 when MenuAndroid => L("Off (default)", "Desligados (padrão)"),
                1 => L("Off", "Desligados"),
                2 => "128 px",
                3 => "256 px",
                4 => "512 px",
                _ => L("Auto", "Automático")
            };
            if (MenuButton(area, L("Mirrors  ", "Espelhos  ") + espelhos, false))
            {
                MirrorQuality = (qualidade + 1) % (maximo + 1);
                if (!HarborGraphics.PerfilLeveDoLauncher)
                    PlayerPrefs.SetInt("CostaMirrorQuality", MirrorQuality);
            }
        }

        private void DrawAudio(float x, float y)
        {
            DrawAudioLevel(x, y, CostaAudioMix.Canal.Geral, L("Master", "Geral"));
            DrawAudioLevel(x + 300, y, CostaAudioMix.Canal.Musica, L("Music", "Música"));
            DrawAudioLevel(x, y + 75, CostaAudioMix.Canal.Veiculos, L("Vehicles", "Veículos"));
            DrawAudioLevel(x + 300, y + 75, CostaAudioMix.Canal.Personagem, L("Character", "Personagem"));
            DrawAudioLevel(x, y + 150, CostaAudioMix.Canal.Efeitos, L("Effects", "Efeitos"));
            DrawAudioLevel(x + 300, y + 150, CostaAudioMix.Canal.Ambiente, L("Ambience", "Ambiente"));
            DrawAudioLevel(x, y + 225, CostaAudioMix.Canal.Interface, L("Interface", "Interface"));
            DrawAudioLevel(x + 300, y + 225, CostaAudioMix.Canal.Dialogo, L("Dialogue", "Diálogo"));
            DrawAudioLevel(x, y + 300, CostaAudioMix.Canal.Radio, L("Radio", "Rádio"));
            if (ConsultarEstacaoFM?.Invoke() is int estacao && (uint)estacao < (uint)CostaRadio.StationNames.Length)
                DesenharSintoniaFM(x + 300f, y + 300f, estacao);
            else
                DesenharResumoDoAudio(x + 300f, y + 300f);
            if (!MenuSimplificado && !Application.isMobilePlatform)
            {
                if (MenuButton(new Rect(x, y + 375f, 190f, 36f), AvisoSonoroEstacionamento ?
                    L("Parking beep · On", "Sensor sonoro · Lig.") :
                    L("Parking beep · Off", "Sensor sonoro · Desl."), AvisoSonoroEstacionamento, true))
                {
                    AvisoSonoroEstacionamento = !AvisoSonoroEstacionamento;
                    PlayerPrefs.SetInt("CostaSomEstacionamento", AvisoSonoroEstacionamento ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (MenuButton(new Rect(x + 199f, y + 375f, 190f, 36f),
                    TrilhaDinamica ? L("Dynamic score · On", "Trilha dinâmica · Lig.")
                        : L("Dynamic score · Off", "Trilha dinâmica · Desl."),
                    TrilhaDinamica, true))
                {
                    TrilhaDinamica = !TrilhaDinamica;
                    PlayerPrefs.SetInt("CostaTrilhaDinamica", TrilhaDinamica ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (MenuButton(new Rect(x + 398f, y + 375f, 190f, 36f),
                    SilenciarSegundoPlano ? L("Mute BG · On", "Silenciar 2º pl. · Lig.")
                        : L("Mute BG · Off", "Silenciar 2º pl. · Desl."),
                    SilenciarSegundoPlano, true))
                {
                    SilenciarSegundoPlano = !SilenciarSegundoPlano;
                    PlayerPrefs.SetInt("CostaSilenciarSegundoPlano", SilenciarSegundoPlano ? 1 : 0);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                if (MenuButton(new Rect(x, y + 375f, 288f, 36f), AvisoSonoroEstacionamento ?
                    L("Parking beep · On", "Sensor sonoro · Ligado") :
                    L("Parking beep · Off", "Sensor sonoro · Desligado"), AvisoSonoroEstacionamento, true))
                {
                    AvisoSonoroEstacionamento = !AvisoSonoroEstacionamento;
                    PlayerPrefs.SetInt("CostaSomEstacionamento", AvisoSonoroEstacionamento ? 1 : 0);
                    PlayerPrefs.Save();
                }
                if (MenuButton(new Rect(x + 300f, y + 375f, 288f, 36f),
                    TrilhaDinamica ? L("Dynamic score · On", "Trilha dinâmica · Ligada")
                        : L("Dynamic score · Off", "Trilha dinâmica · Desligada"),
                    TrilhaDinamica, true))
                {
                    TrilhaDinamica = !TrilhaDinamica;
                    PlayerPrefs.SetInt("CostaTrilhaDinamica", TrilhaDinamica ? 1 : 0);
                    PlayerPrefs.Save();
                }
            }
        }

        internal Func<int> ConsultarEstacaoFM;
        internal Action<int> SintonizarFM;

        private void DesenharSintoniaFM(float x, float y, int estacao)
        {
            Cartao(new Rect(x, y, 288, 71), Rail);
            Text(new Rect(x+12,y+1,264,26),estacao==0?L("Vehicle FM · Off","Rádio FM · Desligado"):
                L("FM · center toggles power","FM · centro liga/desliga"),label,Paper);
            string atual=estacao==0?L("Turn on last FM","Ligar última FM"):CostaRadio.StationNames[estacao];
            // A estação desligada deve continuar legível, sem sugerir que está tocando.
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(x + 51, y + 36, 3, 23), estacao == 0 ? Grey : Espuma);
            if (MenuButton(new Rect(x + 8, y + 28, 40, 38), "‹", false, centered: true))
                SintonizarFM?.Invoke(-1);
            if(MenuButton(new Rect(x+58,y+28,177,38),atual,estacao>0,centered:true))
                SintonizarFM?.Invoke(0);
            if (MenuButton(new Rect(x + 240, y + 28, 40, 38), "›", false, centered: true))
                SintonizarFM?.Invoke(1);
        }

        private GUIStyle detalheDoResumoDoAudio;

        private void DesenharResumoDoAudio(float x, float y)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool mudo = CostaAudioMix.Nivel(CostaAudioMix.Canal.Geral) <= 0f;
            detalheDoResumoDoAudio ??= Style(MenuXbox ? 15 : 14, FontStyle.Normal, true);
            Cartao(new Rect(x, y, 288, 71), Rail);
            Text(new Rect(x + 12, y + 1, 264, 26),
                mudo ? L("Master volume is muted", "Volume geral no mudo") :
                    L("Dialogue and alerts", "Falas e avisos"), label, mudo ? Copper : Paper);
            Text(new Rect(x + 12, y + 28, 264, 36),
                mudo ? L("Raise Master to hear the game. Channel levels stay the same.",
                    "Aumente Geral para ouvir. Os níveis dos canais não mudam.") :
                    L("Music and ambience can quiet down for dialogue and alerts.",
                    "Música e ambiente podem baixar durante falas e avisos."),
                detalheDoResumoDoAudio, Grey);
        }

        private void DrawAudioLevel(float x, float y, CostaAudioMix.Canal canal, string nome)
        {
            float nivel = CostaAudioMix.Nivel(canal);
            Cartao(new Rect(x, y, 288, 71), new Color(.04f, .105f, .153f));
            Text(new Rect(x + 12, y + 1, 190, 26), nome, label, Paper);
            Text(new Rect(x + 218, y + 1, 67, 26), $"{nivel:P0}", label, Espuma);
            nivel = GraphicsSlider(new Rect(x + 56, y + 28, 176, 38), nivel, 0, 1);
            if (MenuButton(new Rect(x + 8, y + 28, 40, 38), "−", false, centered: true))
                nivel -= .10f;
            if (MenuButton(new Rect(x + 240, y + 28, 40, 38), "+", false, centered: true))
                nivel += .10f;
            CostaAudioMix.Ajustar(canal, nivel);
        }

        private void SetHud(Rect rect, string label, HarborHud.Mode mode)
        {
            if (MenuButton(rect, label, HudMode == mode))
            {
                HudMode = mode;
                PlayerPrefs.SetInt("CostaHudMode", (int)mode);
                PlayerPrefs.Save();
            }
        }

        private static int FrameCapValido(int valor) =>
            valor == -1 && !MenuSimplificado && !Application.isMobilePlatform ? -1 :
            valor is 30 or 45 or 60 or 90 or 120 ? valor : 60;

        private void ApplyFrameSettings()
        {
            QualitySettings.vSyncCount = vsync ? 1 : 0;
            Application.targetFrameRate = frameCap;
            if (!HarborGraphics.PerfilLeveDoLauncher)
            {
                PlayerPrefs.SetInt("CostaFrameCap", frameCap);
                PlayerPrefs.SetInt("CostaVSync", vsync ? 1 : 0);
            }
        }

        private static FullScreenMode ModoTelaParaUnity(int modo) => modo switch
        {
            0 => FullScreenMode.Windowed,
            2 => FullScreenMode.ExclusiveFullScreen,
            _ => FullScreenMode.FullScreenWindow
        };

        private void AplicarModoTela(int modo)
        {
            modoTela = CostaControlesHud.ModoTelaDesktopValido(modo);
            if (modoTela > 0) ultimoModoTelaCheia = modoTela;
            Screen.fullScreenMode = ModoTelaParaUnity(modoTela);
            CostaPressaoDeQuadro.InvalidarRefresh();
            if (!HarborGraphics.PerfilLeveDoLauncher)
            {
                PlayerPrefs.SetInt("CostaModoTela", modoTela);
                PlayerPrefs.SetInt("CostaFullscreen", modoTela > 0 ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal void AlternarTelaCheiaAtalho()
        {
            if (MenuSimplificado || Application.isMobilePlatform) return;
            AplicarModoTela(modoTela == 0 ? ultimoModoTelaCheia : 0);
        }

        private List<(int Width, int Height)> ObterResolucoes()
        {
            if (resolucoesDisponiveis != null) return resolucoesDisponiveis;
            var lista = new List<(int Width, int Height)>();
            foreach (var res in Screen.resolutions)
            {
                if (res.width < 960 || res.height < 540) continue;
                var par = (res.width, res.height);
                if (!lista.Contains(par)) lista.Add(par);
            }
            if (lista.Count == 0 && Screen.width > 0 && Screen.height > 0)
                lista.Add((Screen.width, Screen.height));
            lista.Sort((a, b) => a.Width != b.Width ? a.Width.CompareTo(b.Width) : a.Height.CompareTo(b.Height));
            resolucoesDisponiveis = lista;
            return lista;
        }

        private static int IndiceResolucaoAtual(List<(int Width, int Height)> lista)
        {
            for (int i = 0; i < lista.Count; i++)
                if (lista[i].Width == Screen.width && lista[i].Height == Screen.height)
                    return i;
            return lista.Count > 0 ? lista.Count - 1 : -1;
        }

        private void AplicarResolucao(int largura, int altura)
        {
            Screen.SetResolution(largura, altura, ModoTelaParaUnity(modoTela));
            CostaPressaoDeQuadro.InvalidarRefresh();
            if (!HarborGraphics.PerfilLeveDoLauncher)
            {
                PlayerPrefs.SetInt("CostaResolucaoL", largura);
                PlayerPrefs.SetInt("CostaResolucaoA", altura);
                PlayerPrefs.Save();
            }
        }

        internal void Release()
        {
            PararTesteVibracao();
            SuspenderDiagnostico();
            benchmark.Cancelar();
            LiberarPrevias();
            graphics.Release();
            PlayerPrefs.Save();
            UnityEngine.Object.Destroy(gradient);
            UnityEngine.Object.Destroy(accentBar);
        }

        private void Tab(Rect bounds, ScreenPage id, string name)
        {
            if (CostaTvSettings.ContrasteNaTv)
            {
                if (MenuButton(bounds, name, page == id, foco: 2400 + (int)id))
                    OpenPage(id);
                return;
            }

            bool active = page == id;
            bool hover = GUI.enabled && PonteiroDoMenu(bounds);
            if (active || hover)
            {
                Fill(bounds, hover ? Hover : Carbon);
                if (active)
                    Fill(new Rect(bounds.x + 7f, bounds.yMax - 2f, bounds.width - 14f, 2f), VerdeDaCapa);
            }

            Color antes = GUI.contentColor;
            GUI.contentColor = active ? VerdeDaCapa : Paper;
            string texto = AjustarLinha(name, centeredButton, bounds.width - 8f);
            bool pressionou = CostaUi.Button(bounds, texto, centeredButton, focusId: 2400 + (int)id, animarEscala: false);
            GUI.contentColor = antes;
            if (pressionou)
                OpenPage(id);
        }

        private void OpenPage(ScreenPage target)
        {
            if (page == target)
                return;
            testMode = false;
            PararTesteVibracao();
            bindings.Cancel();
            padBindings.Cancel();
            // Voltar recolhe para a origem; só o acabamento se move na horizontal, não a área de toque.
            editarHudFixo = false;
            graphicsPage = GraphicsPage.Presets;
            direcaoDaPagina = target == ScreenPage.Deploy ? -1f : 1f;
            page = target;
            pageChanged = Time.unscaledTime;
        }

        private float PageOffset() =>
            AnimarMenu ? 4f * (1f - Mathf.SmoothStep(0, 1, (Time.unscaledTime - pageChanged) / .18f)) : 0f;

        private void MudarConfiguracao(SettingsPage destino)
        {
            if (settings == destino)
                return;
            editarHudFixo = false;
            graphicsPage = GraphicsPage.Presets;
            direcaoConfiguracao = Array.IndexOf(Guias, destino) >= Array.IndexOf(Guias, settings) ? 1 : -1;
            settings = destino;
            configuracaoMudouEm = Time.unscaledTime;
        }

        private void DecorarTransicao(Rect faixa, float inicio, float direcao)
        {
            if (!AnimarMenu || Event.current.type != EventType.Repaint)
                return;
            float tempo = (Time.unscaledTime - inicio) / .20f;
            if (tempo < 0f || tempo >= 1f || faixa.width <= 0)
                return;
            float t = Mathf.SmoothStep(0f, 1f, tempo);
            float largura = Mathf.Min(80f, faixa.width * .25f);
            faixa.x += (direcao >= 0 ? t : 1f - t) * (faixa.width - largura);
            faixa.width = largura;
            Fill(faixa, new Color(Turquoise.r, Turquoise.g, Turquoise.b, (1f - t) * .75f));
        }

        private static bool PonteiroDoMenu(Rect area) => CostaUi.Hovering(area) ||
            !MenuSimplificado && !CostaUi.NavigatingWithPad && !CostaUi.TouchPointer &&
            area.Contains(Event.current.mousePosition);

        internal void GaragemCartao(Rect area, bool painelPrincipal = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            Color cor = painelPrincipal ? Enseada : Marinho;
            if (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android)
                Fill(area, cor);
            else Cartao(area, cor, painelPrincipal ? 14f : 8f);
        }

        internal void GaragemTexto(Rect area,string texto,bool destaque=false,bool alerta=false)
        {
            if(headline==null)CreateStyles();
            var estilo=destaque?subhead:label;
            Text(area,AjustarLinha(texto,estilo,area.width),estilo,
                alerta?new Color(1f,.79f,.52f):destaque?Paper:Grey);
        }

        internal bool GaragemBotao(Rect area, string texto, int foco, bool destaque = false, bool centralizar = false)
        {
            if (headline == null) CreateStyles();
            bool anterior = folhaAtiva;
            folhaAtiva = true;
            try { return MenuButton(area, texto, destaque, centralizar, foco); }
            finally { folhaAtiva = anterior; }
        }

        private bool MenuButton(Rect bounds, string name, bool selected, bool centered = false, int? foco = null)
        {
            bool hover = GUI.enabled && PonteiroDoMenu(bounds);
            bool pressionado = hover && (CostaUi.PointerHeld ||
                Event.current.type == EventType.Repaint && Mouse.current?.leftButton.isPressed == true);
            if (CostaTvSettings.ContrasteNaTv)
            {
                Fill(bounds, selected ? Color.white : Color.black);
                if (hover)
                    Fill(new Rect(bounds.x, bounds.y, bounds.width, 3), selected ? Color.black : Color.white);
            }
            else if (folhaAtiva)
            {
                Color tint = selected ? (hover ? new Color(.60f, 1f, .88f) : Espuma)
                    : hover ? new Color(.11f, .25f, .32f) : Marinho;
                Color cor = pressionado ? Color.Lerp(tint, Color.black, .17f) : tint;
                // A placa simples usa a mesma rota de cor do HUD, sem a
                // variante de bordas arredondadas que pode saturar no Android.
                if (CostaHudLayout.Atual == CostaHudLayout.Plataforma.Android)
                    Fill(bounds, cor);
                else Cartao(bounds, cor);
                if (hover && !selected)
                    Fill(new Rect(bounds.x + 2, bounds.y + 6, 2, bounds.height - 12), Espuma);
            }
            else if (selected)
            {
                GUI.DrawTexture(bounds, accentBar);
                if (hover)
                    Fill(bounds, pressionado ? new Color(0f, 0f, 0f, .14f) : new Color(1f, 1f, 1f, .13f));
            }
            else
            {
                Fill(bounds, hover ? (pressionado ? Rail : Hover) : Carbon);
                Fill(new Rect(bounds.x, bounds.yMax - 1, bounds.width, 1), hover ? Turquoise : Line);
                if (hover)
                    Fill(new Rect(bounds.x, bounds.y, 3, bounds.height), Turquoise);
            }
            // Uma marca independente da cor, inclusive em alto contraste. Não depende de fonte.
            if (selected && folhaAtiva)
            {
                var marca = new Color(.04f, .06f, .09f);
                Fill(new Rect(bounds.center.x - 8, bounds.yMax - 5, 16, 2), marca);
            }
            Color before = GUI.contentColor;
            GUI.contentColor = selected ? new Color(0.04f, 0.06f, 0.09f) : Paper;
            GUIStyle style = centered ? centeredButton : button;
            int fontSize = style.fontSize;
            float available = Mathf.Max(1f, bounds.width - style.padding.horizontal - 2f);
            MeasureContent.text = name;
            float required = style.CalcSize(MeasureContent).x;
            // A medida já obtida continua válida se o tamanho não mudou.
            // No caminho comum não escrever GUIStyle nem cruzar o limite
            // managed/nativo para medir exatamente o mesmo rótulo outra vez.
            int ajustado=required>available
                ? Mathf.Max(MenuXbox ? 13 : 11,Mathf.FloorToInt(fontSize*available/required)):fontSize;
            bool tamanhoMudou=ajustado!=fontSize;
            if(tamanhoMudou)
            {
                style.fontSize=ajustado;
                required=style.CalcSize(MeasureContent).x;
            }
            // A identidade da ação não muda quando seu rótulo passa de ligado a desligado.
            if (folhaAtiva && !foco.HasValue)
                foco = unchecked(0x30000000 ^ (int)bounds.x * 8192 ^ Mathf.RoundToInt(bounds.y - CostaUi.FocusOffsetY));
            if (required > bounds.width)
            {
                // Em vez de cortar o final do rótulo em telas pequenas, preserve uma linha útil.
                string reduzido = AjustarLinha(name, style, bounds.width,required);
                foco ??= unchecked(name.GetHashCode() * 397 ^ (int)bounds.x * 31 ^
                    Mathf.RoundToInt(bounds.y - CostaUi.FocusOffsetY) * 17);
                name = reduzido;
            }
            bool pressed = CostaUi.Button(bounds, name, style, focusId: foco, animarEscala: false);
            if(tamanhoMudou)style.fontSize=fontSize;
            GUI.contentColor = before;
            return pressed;
        }

        private void CreateStyles()
        {
            // Degraus fixos de hierarquia; TV tem corpo maior mas mantém a mesma grade.
            hero = Style(72, FontStyle.Bold);
            headline = Style(48, FontStyle.Bold);
            pauseHeadline = Style(40, FontStyle.Bold);
            subhead = Style(MenuXbox ? 22 : 20, FontStyle.Bold);
            label = Style(MenuXbox ? 18 : 16, FontStyle.Normal);
            button = Style(MenuXbox ? 19 : 17, FontStyle.Bold);
            button.padding = new RectOffset(12, 6, 0, 0);
            centeredButton = new GUIStyle(button)
            {
                alignment = TextAnchor.MiddleCenter,
                padding = new RectOffset(3, 3, 0, 0)
            };
        }

        private static GUIStyle Style(int size, FontStyle weight, bool wrap = false)
        {
            return new GUIStyle
            {
                font = GUI.skin.font,
                fontSize = size,
                fontStyle = weight,
                alignment = TextAnchor.MiddleLeft,
                wordWrap = wrap,
                clipping = TextClipping.Clip,
                normal = { textColor = Color.white },
                hover = { textColor = Color.white },
                active = { textColor = Color.white }
            };
        }

        private static string AjustarLinha(string texto, GUIStyle estilo, float largura,float? larguraMedida=null)
        {
            MeasureContent.text = texto;
            if ((larguraMedida??estilo.CalcSize(MeasureContent).x) <= largura)
                return texto;
            if (largura <= 0 || string.IsNullOrEmpty(texto))
                return "";
            MeasureContent.text = "…";
            if (estilo.CalcSize(MeasureContent).x > largura)
                return "";
            int menor = 0, maior = texto.Length;
            while (menor < maior)
            {
                int teste = (menor + maior + 1) / 2;
                MeasureContent.text = texto.Substring(0, teste).TrimEnd() + "…";
                if (estilo.CalcSize(MeasureContent).x <= largura)
                    menor = teste;
                else
                    maior = teste - 1;
            }
            if (menor > 0 && menor < texto.Length && char.IsHighSurrogate(texto[menor - 1]))
                menor--;
            return texto.Substring(0, menor).TrimEnd() + "…";
        }

        private static void Text(Rect bounds, string value, GUIStyle style, Color color)
        {
            style.normal.textColor = CostaTvSettings.ContrasteNaTv && color == Grey ? Color.white : color;
            GUI.Label(bounds, value, style);
        }

        private static void Fill(Rect bounds, Color color)
        {
            Color before = GUI.color;
            color.a *= before.a;
            GUI.color = color;
            GUI.DrawTexture(bounds, Texture2D.whiteTexture);
            GUI.color = before;
        }
    }
}
