using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    internal sealed class HarborDaylight
    {
        internal const float StartHour = 8f;
        internal const double DaySeconds = 20 * 60;
        internal const double NightSeconds = 5 * 60;
        internal const double CycleSeconds = DaySeconds + NightSeconds;

        private static readonly int SkyTint = Shader.PropertyToID("_SkyTint");
        private static readonly int SkyGround = Shader.PropertyToID("_GroundColor");
        private static readonly int Exposure = Shader.PropertyToID("_Exposure");
        private static readonly int SunDirection = Shader.PropertyToID("_SunDirection");
        private static readonly int SunRadiance = Shader.PropertyToID("_SunRadiance");
        private static readonly int CloudCover = Shader.PropertyToID("_CloudCover");
        private static readonly int DerivaDoCeu = Shader.PropertyToID("_CostaDerivaDoCeu");
        private static readonly int RotacaoDasEstrelas = Shader.PropertyToID("_CostaRotacaoDasEstrelas");
        private static readonly int CamadasDoCeu = Shader.PropertyToID("_CostaCamadasDoCeu");
        private static readonly int MistColor = Shader.PropertyToID("_CostaMistColor");
        private static readonly int Mist = Shader.PropertyToID("_CostaMist");
        private static readonly int OcasoPorAltitude = Shader.PropertyToID("_CostaOcasoPorAltitude");
        // Cores e energia do reflexo analítico. O alfa carrega a película de água,
        // o peso do perfil de mundo e a visibilidade do sol, respectivamente.
        private static readonly int VidroCeu = Shader.PropertyToID("_CostaVidroCeu");
        private static readonly int VidroFaixa = Shader.PropertyToID("_CostaVidroFaixa");
        private static readonly int VidroSol = Shader.PropertyToID("_CostaVidroSol");
        private static readonly int MarHorizonte = Shader.PropertyToID("_CostaMarHorizonte");
        private static readonly int LuaNoMar = Shader.PropertyToID("_CostaLuaNoMar");
        private static readonly int MarZenite = Shader.PropertyToID("_CostaMarZenite");
        private static readonly int JanelaNoite = Shader.PropertyToID("_CostaJanelaNoite");
        private static readonly int HoraDasJanelas = Shader.PropertyToID("_CostaHoraDasJanelas");
        private static readonly int SunSize = Shader.PropertyToID("_SunSize");

        private readonly bool coresLineares = QualitySettings.activeColorSpace == ColorSpace.Linear;
        private readonly bool hdrpAtivo = GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset;
        private readonly Light sun;
        private readonly UniversalAdditionalLightData dadosDoSol;
        private readonly HDAdditionalLightData hdDadosDoSol;
        private readonly SoftShadowQuality filtroOriginal;
        private readonly Light originalSun = RenderSettings.sun;
        private readonly Material originalSkybox = RenderSettings.skybox;
        private readonly Color originalFog = RenderSettings.fogColor;
        private readonly bool originalFogEnabled = RenderSettings.fog;
        private readonly float originalFogDensity = RenderSettings.fogDensity;
        private readonly FogMode originalFogMode = RenderSettings.fogMode;
        private readonly float originalFogStart = RenderSettings.fogStartDistance;
        private readonly float originalFogEnd = RenderSettings.fogEndDistance;
        private readonly float originalReflections = RenderSettings.reflectionIntensity;
        private readonly UnityEngine.Rendering.AmbientMode modoAmbiente = RenderSettings.ambientMode;
        private readonly Color originalSky = RenderSettings.ambientSkyColor;
        private readonly Color originalHorizon = RenderSettings.ambientEquatorColor;
        private readonly Color originalGround = RenderSettings.ambientGroundColor;
        private readonly Quaternion originalRotation;
        private readonly Color originalColor;
        private readonly float originalIntensity;
        private readonly bool originalTemperature;
        private readonly LightShadows originalShadows;
        private readonly float originalShadowStrength;
        private readonly float originalBias;
        private readonly float originalNormalBias;
        private Material skybox;
        private GameObject hdAtmosferaObjeto;
        private Volume hdAtmosferaVolume;
        private VolumeProfile hdAtmosferaProfile;
        private VisualEnvironment hdVisualEnvironment;
        private PhysicallyBasedSky hdSky;
        private UnityEngine.Rendering.HighDefinition.Exposure hdExposure;
        private Fog hdFog;
        private VolumetricClouds hdClouds;
        // Globals exclusivos de uma instância do ciclo diurno. Não
        // reenvie valores iguais na hora estática, fotos ou menu pausado.
        private CostaClimaVisual.ValorVisual<float> janelaNoiteMemo, horaJanelaMemo;
        private CostaClimaVisual.ValorVisual<Vector4> vidroCeuMemo, vidroFaixaMemo, vidroSolMemo,
            luaMarMemo, ocasoMemo, nevoaMemo, marHorizonteMemo, marZeniteMemo;
        private CostaClimaVisual.ValorVisual<Color> corNevoaMemo;

        private static void Global(int id, Vector4 valor, ref CostaClimaVisual.ValorVisual<Vector4> memo)
        {
            if (memo.Mudou(valor)) Shader.SetGlobalVector(id, valor);
        }

        private void InvalidarGlobais()
        {
            janelaNoiteMemo.Invalidar(); horaJanelaMemo.Invalidar(); vidroCeuMemo.Invalidar();
            vidroFaixaMemo.Invalidar(); vidroSolMemo.Invalidar(); luaMarMemo.Invalidar();
            ocasoMemo.Invalidar(); nevoaMemo.Invalidar(); corNevoaMemo.Invalidar();
            marHorizonteMemo.Invalidar(); marZeniteMemo.Invalidar();
        }

        private bool worldActive;
        private bool temCamadasDoCeu;
        private Vector4 camadasDoCeuAtuais;
        private int detalheDoCeuAlvo;
        private float detalheDoCeuAtual;
        private LightShadows filtroDaRua = LightShadows.Hard;
        private bool sombraDaLua;

        internal void ConfigurarSombras(bool ativa, bool suave, bool lua, SoftShadowQuality filtro)
        {
            filtroDaRua = !ativa ? LightShadows.None : suave ? LightShadows.Soft : LightShadows.Hard;
            sombraDaLua = ativa && lua;
            if (hdDadosDoSol != null) hdDadosDoSol.EnableShadows(ativa);
            if (dadosDoSol != null && dadosDoSol.softShadowQuality != filtro) dadosDoSol.softShadowQuality = filtro;
        }

        internal void ConfigurarRayTracing(bool ativo)
        {
            if (hdDadosDoSol == null)
                return;
            hdDadosDoSol.useScreenSpaceShadows = ativo;
            hdDadosDoSol.useRayTracedShadows = ativo;
            hdDadosDoSol.affectsVolumetric = true;
            hdDadosDoSol.volumetricDimmer = 1.6f;
            hdDadosDoSol.semiTransparentShadow = true;
            hdDadosDoSol.numRayTracingSamples = 2;
            hdDadosDoSol.filterTracedShadow = true;
        }

        private float horaDaDirecao = float.NaN;
        private Color regionSky = Color.white, regionSun = Color.white;
        private float caladoBlend, lastCaladoBlend;
        private float brumaRegional = 1f, ultimaBrumaRegional = 1f;
        private Color reboteRegional = Color.white, ultimoReboteRegional = Color.white;
        private Color haloRegional = new(.41f, .24f, .19f), ultimoHaloRegional;
        private Color lastRegionSky = Color.white, lastRegionSun = Color.white;
        private static readonly (Color Sky, Color Sun, Color Ground, Color Halo, float Fog)[] RegionalPalettes =
        {
            (new Color(.88f, 1.04f, 1.01f), new Color(1.04f, .98f, .90f), new Color(.92f, 1.02f, 1.10f), new Color(.18f, .395f, .352f), 1.18f), // Calado: cais verde e latão
            (new Color(.91f, 1.01f, 1.09f), new Color(.97f, 1.01f, 1.08f), new Color(.94f, 1.01f, 1.08f), new Color(.201f, .337f, .635f), .94f), // Vértice: vidro marinho
            (new Color(1.11f, .91f, 1.06f), new Color(1.03f, .97f, 1.01f), new Color(1.06f, .95f, 1.02f), new Color(.499f, .225f, .493f), 1.05f), // Costa Rosa: rosa e violeta
            (Color.white, Color.white, Color.white, new Color(.32f, .24f, .19f), .85f),                                     // Rodovia: faixa neutra
            (new Color(1.08f, 1.02f, .93f), new Color(1.07f, 1.01f, .90f), new Color(1.15f, 1.055f, .92f), new Color(.538f, .293f, .076f), 1.13f), // Santa Luz: areia e terracota
        };

        internal HarborDaylight(Light sun)
        {
            this.sun = sun;
            if (sun != null)
            {
                if (hdrpAtivo)
                {
                    if (!sun.TryGetComponent(out hdDadosDoSol))
                    {
                        hdDadosDoSol = sun.gameObject.AddComponent<HDAdditionalLightData>();
                        HDAdditionalLightData.InitDefaultHDAdditionalLightData(hdDadosDoSol);
                    }
                    hdDadosDoSol.SetShadowResolution(2048);
                    sun.lightUnit = LightUnit.Lux;
                }
                dadosDoSol = sun.GetUniversalAdditionalLightData();
                filtroOriginal = dadosDoSol.softShadowQuality;
                originalRotation = sun.transform.rotation;
                originalColor = sun.color;
                originalIntensity = sun.intensity;
                originalTemperature = sun.useColorTemperature;
                originalShadows = sun.shadows;
                originalShadowStrength = sun.shadowStrength;
                originalBias = sun.shadowBias;
                originalNormalBias = sun.shadowNormalBias;
            }
        }

        internal static float Advance(float hour, double seconds)
        {
            double cycle = CycleSecondsFromHour(hour) + seconds;
            cycle %= CycleSeconds;
            if (cycle < 0)
                cycle += CycleSeconds;
            return HourFromCycleSeconds(cycle);
        }

        internal static double CycleSecondsFromHour(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            if (h >= 6f && h < 18f)
                return (h - 6f) / 12.0 * DaySeconds;
            float nightHours = h >= 18f ? h - 18f : h + 6f;
            return DaySeconds + nightHours / 12.0 * NightSeconds;
        }

        private static float HourFromCycleSeconds(double cycle)
        {
            if (cycle < DaySeconds)
                return 6f + (float)(cycle / DaySeconds * 12.0);
            double nightFrac = (cycle - DaySeconds) / NightSeconds;
            return Mathf.Repeat(18f + (float)(nightFrac * 12.0), 24f);
        }

        internal static float CityNight(float hour)
        {
            if (hour <= 5f || hour >= 20f) return 1f;
            if (hour >= 7.2f && hour <= 17.7f) return 0f;
            if (hour > 5f && hour < 7.2f)
                return Mathf.Max(0f, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5f, 7.2f, hour)));
            if (hour > 17.7f && hour < 20f)
                return Mathf.Max(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17.7f, 20f, hour)), 0f);
            // Keep legacy behavior for non-finite inputs.
            float evening = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(17.7f, 20f, hour));
            float morning = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5f, 7.2f, hour));
            return Mathf.Max(evening, morning);
        }

        internal static float HoraAzul(float hour)
        {
            float h = Mathf.Repeat(hour, 24f);
            return SmoothRange(17.94f, 18.45f, h) * (1f - SmoothRange(19.02f, 19.72f, h));
        }

        internal static float SolarHeight(float hour) => Mathf.Sin((hour - 6f) * (Mathf.PI / 12f));

        internal bool UpdateRegion(Vector3 viewer, float unscaledDelta, bool inWorld)
        {
            int region = inWorld ? CostaCity.RegionAt(viewer) : 3;
            if ((uint)region >= RegionalPalettes.Length) region = 3;
            var palette = RegionalPalettes[region];
            float blend = 1f - Mathf.Exp(-.75f * Mathf.Clamp(unscaledDelta, 0f, .1f));
            regionSky = Color.Lerp(regionSky, palette.Sky, blend);
            regionSun = Color.Lerp(regionSun, palette.Sun, blend);
            caladoBlend = Mathf.Lerp(caladoBlend, region == CostaCity.RegiaoCalado ? 1f : 0f, blend);
            brumaRegional = Mathf.Lerp(brumaRegional, palette.Fog, blend);
            reboteRegional = Color.Lerp(reboteRegional, palette.Ground, blend);
            haloRegional = Color.Lerp(haloRegional, palette.Halo, blend);
            return ColorDelta(haloRegional, ultimoHaloRegional) >= .004f || ColorDelta(reboteRegional, ultimoReboteRegional) >= .003f ||
                Mathf.Abs(brumaRegional - ultimaBrumaRegional) >= .005f || ColorDelta(regionSky, lastRegionSky) >= .003f || ColorDelta(regionSun, lastRegionSun) >= .003f ||
                Mathf.Abs(caladoBlend - lastCaladoBlend) >= .006f;
        }

        private static float ColorDelta(Color a, Color b) =>
            Mathf.Max(Mathf.Abs(a.r - b.r), Mathf.Max(Mathf.Abs(a.g - b.g), Mathf.Abs(a.b - b.b)));

        internal void MoverSol(float hora)
        {
            if (!worldActive || hora == horaDaDirecao) return;
            float angulo = (hora - 6f) * (Mathf.PI / 12f);
            float altura = Mathf.Sin(angulo);
            float cosseno = Mathf.Cos(angulo);
            MoverSol(hora, CostaLuzDaRua.DirecaoPeloCosseno(cosseno, altura), altura, cosseno);
        }

        private void MoverSol(float hora, Vector3 direcao, float altura, float cosseno)
        {
            if (hora == horaDaDirecao) return;
            horaDaDirecao = hora;
            if (sun != null)
            {
                var eixo = CostaLuzDaRua.Orientacao(direcao, altura);
                sun.transform.rotation = Quaternion.Euler(eixo.Pitch, eixo.Yaw, 0);
            }
            if (skybox != null && skybox.HasProperty(SunDirection))
            {
                skybox.SetVector(SunDirection, (Vector4)direcao);
                // A mesma órbita contínua em foto, relógio da sala e passagem 24 → 0.
                // Não escalonar o deslocamento como a atualização lenta da paleta.
                if (skybox.HasProperty(DerivaDoCeu))
                {
                    var deriva = CostaClimaVisual.DerivaDoCeu(altura, cosseno);
                    skybox.SetVector(DerivaDoCeu,
                        new Vector4(deriva.BaixaX, deriva.BaixaZ, deriva.AltaX, deriva.AltaZ));
                    if (skybox.HasProperty(RotacaoDasEstrelas))
                    {
                        // Pequena volta do firmamento em torno do norte do mapa.
                        float seno = .29f * cosseno;
                        skybox.SetVector(RotacaoDasEstrelas, new Vector4(Mathf.Sqrt(1f - seno * seno), seno, 0f, 0f));
                    }
                }
            }
        }

        internal void AvancarCamadasDoCeu(float delta)
        {
            if (!temCamadasDoCeu || detalheDoCeuAtual == detalheDoCeuAlvo || skybox == null ||
                !(delta > 0f) || !float.IsFinite(delta)) return;
            // A foto pode congelar o relógio; avançar pelo tempo real.
            detalheDoCeuAtual = Mathf.MoveTowards(detalheDoCeuAtual, detalheDoCeuAlvo, 5f * Mathf.Min(delta, .08f));
            float nivel = detalheDoCeuAtual > 1f ? 1f : 0f;
            float peso = nivel + Mathf.SmoothStep(0f, 1f, detalheDoCeuAtual - nivel);
            if (camadasDoCeuAtuais.w == peso) return;
            camadasDoCeuAtuais.w = peso;
            skybox.SetVector(CamadasDoCeu, camadasDoCeuAtuais);
        }

        internal void Apply(float? hour, HarborWeather.Conditions weather, bool volumetric, float viewDistance,
            int detalhe, bool cortarDetalhe)
        {
            if (!hour.HasValue)
            {
                Restore();
                return;
            }

            if (!worldActive)
                BeginWorld();

            lastRegionSky = regionSky;
            lastRegionSun = regionSun;
            lastCaladoBlend = caladoBlend;
            ultimaBrumaRegional = brumaRegional;
            ultimoReboteRegional = reboteRegional;
            ultimoHaloRegional = haloRegional;
            float time = Mathf.Repeat(hour.Value, 24f);
            float azul = HoraAzul(time) * caladoBlend * (1f - weather.Rain * .32f);
            float noite = CityNight(time);
            if (janelaNoiteMemo.Mudou(noite)) Shader.SetGlobalFloat(JanelaNoite, noite);
            // O mesmo relógio do mundo, inclusive em duas vistas e online.
            // Horas após meia-noite seguem a noite anterior sem salto.
            float horaJanela = time < 12f ? time + 24f : time;
            if (horaJanelaMemo.Mudou(horaJanela)) Shader.SetGlobalFloat(HoraDasJanelas, horaJanela);
            float angle = (time - 6f) * (Mathf.PI / 12f);
            float height = SolarHeight(time);
            float skyLight = SmoothRange(-0.27f, 0.34f, height);
            float sunset = SmoothRange(-0.28f, 0.05f, height) * (1f - SmoothRange(0.07f, 0.62f, height));
            float moonlight = SmoothRange(0.01f, 0.36f, -height);
            float cosseno = Mathf.Cos(angle);
            Vector3 direcao = CostaLuzDaRua.DirecaoPeloCosseno(cosseno, height);
            MoverSol(time, direcao, height, cosseno);
            var dourada = CostaClimaVisual.HorasDouradas(height, direcao.x, weather.Clouds);
            Color solDaRua = Color.Lerp(new Color(1f, .946f, .856f), new Color(1f, .62f, .38f), sunset);
            solDaRua = Color.Lerp(solDaRua, new Color(1f, .76f, .56f), dourada.Aurora * .58f) * regionSun;
            if (sun != null)
            {
                float twilight = SmoothRange(-.13f, .15f, height);
                sun.color = Color.Lerp(new Color(.52f, .69f, .96f), solDaRua, twilight);
                sun.color = Color.Lerp(Color.Lerp(sun.color, new Color(0.80f, 0.87f, 0.94f),
                    weather.Clouds * 0.55f), new Color(0.82f, 0.90f, 1f), weather.Flash);
                float nightFactor = 1f - skyLight;
                bool needsExposureLift = !volumetric;
                float mobileLift = needsExposureLift ? Mathf.Lerp(1f, 1.65f, nightFactor) : 1f;
                if (hdrpAtivo)
                {
                    float solLux = Mathf.Lerp(4000f, 65000f, SmoothRange(0f, 0.55f, height))
                        * SmoothRange(-0.08f, 0.08f, height)
                        * CostaClimaVisual.TransmissaoSolarDasNuvens(weather.Clouds);
                    float luaLux = Mathf.Lerp(25f, 180f, moonlight) * (1f - skyLight * 0.8f);
                    sun.lightUnit = LightUnit.Lux;
                    sun.intensity = solLux + luaLux + 25000f * weather.Flash;
                }
                else
                {
                    float direct = 1.78f * SmoothRange(0f, 0.50f, height) + 0.34f * moonlight * mobileLift;
                    sun.intensity = direct * CostaClimaVisual.TransmissaoSolarDasNuvens(weather.Clouds) + 3.0f * weather.Flash;
                }
                float forca = filtroDaRua == LightShadows.None ? 0f :
                    CostaLuzDaRua.Sombra(height, weather.Clouds, weather.Rain, sombraDaLua, filtroDaRua == LightShadows.Soft);
                sun.shadowStrength = forca;
                LightShadows shadows = forca > .005f ? filtroDaRua : LightShadows.None;
                if (hdrpAtivo && shadows == LightShadows.Hard)
                    shadows = LightShadows.Soft;
                if (sun.shadows != shadows)
                    sun.shadows = shadows;
            }

            float nightBoost = (!volumetric)
                ? Mathf.Lerp(1f, 1.65f, 1f - skyLight) : 1f;
            Color blueSky = Color.Lerp(new Color(.36f, .64f, .92f), new Color(.415f, .50f, .56f), weather.Clouds);
            Color horizon = Color.Lerp(new Color(.475f, .535f, .56f), new Color(.355f, .39f, .41f), weather.Clouds);
            Color warmHorizon = Color.Lerp(horizon, new Color(0.68f, 0.44f, 0.34f), sunset * (1 - weather.Clouds));
            Color ceuDifuso = Color.Lerp(new Color(0.16f, 0.25f, 0.44f) * nightBoost,
                Color.Lerp(blueSky, new Color(0.74f, 0.44f, 0.48f), sunset * (1 - weather.Clouds)), skyLight) * regionSky;
            Color horizonteDifuso = Color.Lerp(new Color(.171f, .198f, .25f) * nightBoost, warmHorizon, skyLight) * Color.Lerp(Color.white, regionSky, .65f);
            // Na aurora seca, um leve pêssego junto ao horizonte, sem luz ou passe adicional.
            horizonteDifuso = Color.Lerp(horizonteDifuso, new Color(.84f,.61f,.44f) * regionSky,
                dourada.Aurora * (1f - weather.Clouds) * (1f - weather.Rain) * .13f);
            Color haze = Color.Lerp(new Color(0.55f, 0.77f, 0.86f), new Color(0.43f, 0.54f, 0.62f), weather.Clouds);
            haze = Color.Lerp(new Color(0.11f, 0.16f, 0.27f),
                Color.Lerp(haze, new Color(0.92f, 0.56f, 0.42f), sunset * (1 - weather.Clouds) * 0.82f), skyLight);
            haze *= Color.Lerp(Color.white, regionSky, .55f);
            ceuDifuso = Color.Lerp(ceuDifuso,
                new Color(.22f, .39f, .49f) * nightBoost, azul * .48f);
            horizonteDifuso = Color.Lerp(horizonteDifuso,
                new Color(.17f, .30f, .36f) * nightBoost, azul * .43f);
            haze = Color.Lerp(haze, new Color(.14f, .29f, .35f), azul * .54f);
            // Uma fresta de luz sob o teto do temporal no ocaso. O piso
            // continua molhado e a massa de nuvens permanece opaca acima.
            float fresta = sunset * weather.Clouds * (.30f - .14f * weather.Rain);
            Color poente = new Color(.85f, .51f, .31f) * regionSun;
            haze = Color.Lerp(haze, poente, fresta * .50f);
            // A trégua do temporal muda conjuntamente ar, faixa do céu e
            // reflexo no mar. Nenhuma textura, luz extra ou novo passe.
            float aposChuva = CostaClimaVisual.LuzAposChuva(height, weather.Clouds, weather.Rain, weather.Wet)
                * (1f - weather.Flash);
            Color vaporDaOrla = new Color(.73f, .82f, .78f) * Color.Lerp(Color.white, regionSky, .27f);
            vaporDaOrla = Color.Lerp(vaporDaOrla, new Color(.96f, .73f, .51f) * regionSun,
                .58f * dourada.Poente + .34f * dourada.Aurora);
            haze = Color.Lerp(haze, vaporDaOrla, aposChuva * .31f);
            horizonteDifuso = Color.Lerp(horizonteDifuso, vaporDaOrla, aposChuva * .18f);
            // O solo molhado devolve o âmbar da rua à faixa baixa das nuvens,
            // sem colorir o zênite azul ou alterar a exposição de todos os objetos.
            float halo = CostaClimaVisual.HaloUrbano(noite, weather.Clouds, weather.Wet, weather.Flash);
            Color faixaDaCidade = haloRegional * regionSun;
            haze = Color.Lerp(haze, faixaDaCidade, halo * .48f);
            horizonteDifuso = Color.Lerp(horizonteDifuso,
                faixaDaCidade, halo * (.36f + .075f * weather.Wet));
            var ambiente = CostaLuzDaRua.Indireta(ceuDifuso, horizonteDifuso, solDaRua, skyLight, sunset,
                weather.Clouds, Mathf.Max(weather.Wet, weather.Rain), noite, nightBoost, halo, reboteRegional);
            RenderSettings.ambientSkyColor = ambiente.Ceu;
            RenderSettings.ambientEquatorColor = ambiente.Parede;
            RenderSettings.ambientGroundColor = ambiente.Solo;
            // O vidro e a janela distante convergem para a mesma faixa de luz.
            // Vetores já ponderados, sem captura extra ou leitura do framebuffer.
            Color alto = ambiente.Ceu * Mathf.Lerp(.38f, .69f, skyLight);
            Color faixa = Color.Lerp(ambiente.Parede, haze, .36f) * Mathf.Lerp(.43f, .72f, skyLight);
            Global(VidroCeu, new Vector4(alto.r, alto.g, alto.b, Mathf.Max(weather.Rain, .58f * weather.Wet)), ref vidroCeuMemo);
            Global(VidroFaixa, new Vector4(faixa.r, faixa.g, faixa.b, 1f), ref vidroFaixaMemo);
            float disco = SmoothRange(.01f, .17f, height) * (1f - weather.Clouds) * (1f - weather.Rain);
            Global(VidroSol, new Vector4(direcao.x, direcao.y, direcao.z, disco), ref vidroSolMemo);
            // O disco na cúpula está em -_SunDirection, mesmo quando a luz
            // direcional muda de orientação para sustentar as sombras da rua.
            float luarNoMar = CostaClimaVisual.TrilhaDoLuar(moonlight, weather.Clouds, weather.Rain, weather.Flash);
            Global(LuaNoMar, new Vector4(-direcao.x, -direcao.y, -direcao.z, luarNoMar), ref luaMarMemo);
            // A primeira luz colore a faixa baixa antes de acender a rua.
            // A névoa e o reflexo do mar seguem a cúpula; manter o ambiente,
            // a exposição e as sombras da jogabilidade como já eram.
            float alvorada = CostaClimaVisual.HoraAzulDaOrla(time, weather.Clouds, weather.Rain, weather.Flash);
            Color rosaDaAlvorada = new Color(.51f, .395f, .575f) * Color.Lerp(Color.white, regionSky, .39f);
            haze = Color.Lerp(haze, rosaDaAlvorada, alvorada * .25f);
            Color corDaNevoa = haze;
            // O horizonte converge para a névoa antes do corte da câmera;
            // não aumentar o far clip nos perfis leves.
            float humidity = Mathf.Clamp01((weather.Mist * .83f + weather.Rain * .46f) * brumaRegional);
            var faixaDaNevoa = CostaClimaVisual.FaixaDaNevoa(viewDistance, humidity, volumetric);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = faixaDaNevoa.Inicio;
            RenderSettings.fogEndDistance = faixaDaNevoa.Fim;
            // An elevated skyline holds colour a little longer after the shore has gone into shade.
            float ocaso = SmoothRange(16.65f, 17.72f, time) * (1f - SmoothRange(18.30f, 18.90f, time));
            float alturaDoCorte = Mathf.Lerp(3f, 25f, SmoothRange(17.32f, 18.48f, time));
            float ceuAberto = Mathf.Clamp01(1f - weather.Clouds * .86f - weather.Rain * .5f);
            Global(OcasoPorAltitude,
                new Vector4(volumetric ? ocaso * ceuAberto : 0f, alturaDoCorte, alturaDoCorte + 8f, 0f), ref ocasoMemo);
            if (RenderSettings.fog == volumetric)
                RenderSettings.fog = !volumetric;
            if (corNevoaMemo.Mudou(haze)) Shader.SetGlobalColor(MistColor, haze);
            Global(Mist, new Vector4(volumetric ? 1 : 0, Mathf.Lerp(.00075f, .0045f, humidity),
                CostaClimaVisual.QuedaVerticalDaNevoa(brumaRegional), 6f), ref nevoaMemo);
            RenderSettings.reflectionIntensity = Mathf.Min(1.5f,
                originalReflections * CostaClimaVisual.Reflexo(skyLight, weather.Wet, weather.Clouds) * 1.22f);

            float coberturaAtmosfera = Mathf.Max(weather.Clouds, Mathf.Lerp(.075f, .23f, skyLight));
            if (skybox != null)
            {
                Color tropicalZenith = Color.Lerp(new Color(0.06f, 0.34f, 0.92f), new Color(0.36f, 0.46f, 0.58f), weather.Clouds);
                Color sunsetZenith = new Color(0.46f, 0.22f, 0.68f);
                Color zenith = Color.Lerp(new Color(0.08f, 0.14f, 0.30f),
                    Color.Lerp(tropicalZenith, sunsetZenith, sunset * (1 - weather.Clouds)), skyLight) * regionSky;
                // Amanhecer em azul-rosa; o poente mantém a base violeta.
                // Mistura antes de publicar o céu e o reflexo no mar.
                zenith = Color.Lerp(zenith, new Color(.29f, .37f, .66f) * regionSky, dourada.Aurora * .40f);
                zenith = Color.Lerp(zenith, new Color(.075f, .25f, .34f), azul * .76f);
                zenith = Color.Lerp(zenith, new Color(.108f, .208f, .425f) * regionSky, alvorada * .62f);
                SetColor(SkyTint, zenith);
                Color tropicalHorizon = Color.Lerp(new Color(0.56f, 0.86f, 0.98f), new Color(0.48f, 0.56f, 0.64f), weather.Clouds);
                Color sunsetHorizon = new Color(1.00f, 0.50f, 0.24f);
                Color ceuNoHorizonte = Color.Lerp(new Color(0.08f, 0.12f, 0.22f),
                    Color.Lerp(tropicalHorizon, sunsetHorizon, sunset * (1 - weather.Clouds)), skyLight) * Color.Lerp(Color.white, regionSky, .7f);
                ceuNoHorizonte = Color.Lerp(ceuNoHorizonte, new Color(.97f, .72f, .59f) *
                    Color.Lerp(Color.white, regionSky, .48f), dourada.Aurora * .46f);
                ceuNoHorizonte = Color.Lerp(ceuNoHorizonte, poente, fresta);
                ceuNoHorizonte = Color.Lerp(ceuNoHorizonte, vaporDaOrla, aposChuva * .37f);
                ceuNoHorizonte = Color.Lerp(ceuNoHorizonte, faixaDaCidade, halo * .74f);
                ceuNoHorizonte = Color.Lerp(ceuNoHorizonte, new Color(.31f, .55f, .59f), azul * .59f);
                ceuNoHorizonte = Color.Lerp(ceuNoHorizonte, rosaDaAlvorada, alvorada * .70f);
                SetColor(SkyGround, ceuNoHorizonte);
                SetColor(SunRadiance, solDaRua * CostaLuzDaRua.Radiancia(height, weather.Clouds, weather.Rain));
                float cobertura = coberturaAtmosfera;
                float exposicao = hdrpAtivo
                    ? Mathf.Lerp(0.28f, 1.12f, skyLight) * Mathf.Lerp(1f, 0.72f, weather.Clouds)
                    : Mathf.Lerp(0.36f, 1.24f, skyLight) * Mathf.Lerp(1f, 0.76f, weather.Clouds);
                if (skybox.HasProperty(CamadasDoCeu))
                {
                    // Reentrada começa no perfil selecionado. Se o orçamento
                    // caiu, só a remoção urgente corta sem dissolver.
                    if (!temCamadasDoCeu || cortarDetalhe && detalhe < detalheDoCeuAtual)
                        detalheDoCeuAtual = camadasDoCeuAtuais.w = detalhe;
                    temCamadasDoCeu = true;
                    detalheDoCeuAlvo = detalhe;
                    camadasDoCeuAtuais = new Vector4(moonlight, sunset, weather.Rain, camadasDoCeuAtuais.w);
                    skybox.SetVector(CamadasDoCeu, camadasDoCeuAtuais);
                    // Mesma paleta da cúpula, na cadência do clima. SetGlobalVector
                    // não faz a conversão de cor das propriedades Color do material.
                    Color baixa = (coresLineares ? ceuNoHorizonte.linear : ceuNoHorizonte) * exposicao;
                    Color alta = (coresLineares ? zenith.linear : zenith) * exposicao;
                    // No corte, a névoa linear é a última cor da fachada. Use a
                    // faixa difusa exposta do céu, não o sol de uma câmera só.
                    // A volumetria e os efeitos locais conservam a cor do ar.
                    float ajuste = volumetric ? 0f : CostaClimaVisual.AjusteDaNevoa(height, viewDistance);
                    if (ajuste > 0f)
                    {
                        float pesoAlto = CostaClimaVisual.PesoDoZeniteNaNevoa(viewDistance);
                        Color fundo = Color.Lerp(baixa, alta, pesoAlto);
                        corDaNevoa = Color.Lerp(haze, coresLineares ? fundo.gamma : fundo, ajuste);
                        corDaNevoa.a = 1f;
                    }
                    float peso = Mathf.Lerp(.72f, .86f, cobertura);
                    float faixaSolar = (dourada.Poente + .65f * dourada.Aurora) *
                        (1f - cobertura) * (1f - weather.Rain);
                    Global(MarHorizonte, new Vector4(baixa.r, baixa.g, baixa.b, peso), ref marHorizonteMemo);
                    Global(MarZenite, new Vector4(alta.r, alta.g, alta.b, faixaSolar), ref marZeniteMemo);
                }
                else temCamadasDoCeu = false;
                SetFloat(CloudCover, cobertura);
                SetFloat(Exposure, exposicao);
                SetFloat(SunSize, Mathf.Lerp(0.016f, 0.044f, skyLight));
            }
            if (hdrpAtivo)
                AplicarAtmosferaHdrp(skyLight, sunset, weather, coberturaAtmosfera, humidity, corDaNevoa);
            RenderSettings.fogColor = corDaNevoa;
        }

        private void GarantirAtmosferaHdrp()
        {
            if (hdAtmosferaVolume != null && hdAtmosferaProfile != null)
                return;
            hdAtmosferaObjeto = new GameObject("Costa HDRP Atmosphere Volume")
            {
                hideFlags = HideFlags.DontSave
            };
            hdAtmosferaVolume = hdAtmosferaObjeto.AddComponent<Volume>();
            hdAtmosferaVolume.isGlobal = true;
            hdAtmosferaVolume.priority = 50f;
            hdAtmosferaVolume.weight = 1f;

            hdAtmosferaProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            hdAtmosferaProfile.name = "CostaHdrpAtmosphereProfile";
            hdAtmosferaProfile.hideFlags = HideFlags.DontSave;
            hdAtmosferaVolume.sharedProfile = hdAtmosferaProfile;

            hdVisualEnvironment = hdAtmosferaProfile.Add<VisualEnvironment>(true);
            hdSky = hdAtmosferaProfile.Add<PhysicallyBasedSky>(true);
            hdExposure = hdAtmosferaProfile.Add<UnityEngine.Rendering.HighDefinition.Exposure>(true);
            hdFog = hdAtmosferaProfile.Add<Fog>(true);
            hdClouds = hdAtmosferaProfile.Add<VolumetricClouds>(true);
        }

        private void AplicarAtmosferaHdrp(float skyLight, float sunset, HarborWeather.Conditions weather,
            float cobertura, float humidity, Color corDaNevoa)
        {
            GarantirAtmosferaHdrp();
            hdAtmosferaVolume.weight = 1f;

            hdVisualEnvironment.skyType.Override((int)SkyType.PhysicallyBased);
            hdVisualEnvironment.skyAmbientMode.Override(SkyAmbientMode.Dynamic);

            Color zenithTint = Color.Lerp(new Color(0.75f, 0.85f, 1.0f), regionSky, 0.65f);
            Color horizonTint = Color.Lerp(Color.Lerp(Color.white, new Color(1.0f, 0.72f, 0.56f), sunset * (1f - weather.Clouds)), regionSky, 0.45f);
            hdSky.zenithTint.Override(zenithTint);
            hdSky.horizonTint.Override(horizonTint);
            hdSky.groundTint.Override(Color.Lerp(new Color(0.14f, 0.14f, 0.13f), reboteRegional * 0.25f, 0.5f));
            hdSky.aerosolDensity.Override(Mathf.Clamp01(Mathf.Lerp(0.12f, 0.52f, humidity * 0.7f + weather.Clouds * 0.3f)));

            hdExposure.mode.Override(ExposureMode.Automatic);
            hdExposure.limitMin.Override(-2f);
            hdExposure.limitMax.Override(14.5f);
            hdExposure.compensation.Override(Mathf.Lerp(0.35f, 0.0f, skyLight));

            hdFog.enabled.Override(true);
            hdFog.enableVolumetricFog.Override(true);
            hdFog.anisotropy.Override(0.65f);
            hdFog.volumetricFogBudget = 0.5f;
            hdFog.maxFogDistance.Override(450f);
            hdFog.depthExtent.Override(Mathf.Lerp(120f, 220f, 1f - humidity));
            hdFog.meanFreePath.Override(Mathf.Lerp(320f, 65f, humidity));
            hdFog.albedo.Override(corDaNevoa);
            hdFog.tint.Override(Color.Lerp(Color.white, corDaNevoa, 0.65f));

            hdClouds.enable.Override(true);
            hdClouds.cloudControl.Override(VolumetricClouds.CloudControl.Simple);
            hdClouds.densityMultiplier.Override(Mathf.Clamp01(Mathf.Lerp(0.22f, 0.85f, cobertura)));
            hdClouds.shapeFactor.Override(Mathf.Lerp(0.92f, 0.72f, weather.Clouds));
            hdClouds.shadows.Override(true);
        }

        private void BeginWorld()
        {
            worldActive = true;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            if (sun != null)
            {
                RenderSettings.sun = sun;
                sun.useColorTemperature = false;
                sun.shadowBias = 0.035f;
                sun.shadowNormalBias = 0.23f;
                if (hdrpAtivo)
                    sun.lightUnit = LightUnit.Lux;
            }
            if (skybox == null)
            {
                Shader shader = Resources.Load<Shader>("Harbor/CoastalSky");
                if (shader != null && shader.isSupported)
                    skybox = new Material(shader);
                else if (originalSkybox != null)
                    skybox = new Material(originalSkybox);
            }
            if (skybox != null)
                RenderSettings.skybox = skybox;
        }

        private void Restore()
        {
            worldActive = false;
            if (hdAtmosferaVolume != null)
                hdAtmosferaVolume.weight = 0f;
            InvalidarGlobais();
            temCamadasDoCeu = false;
            horaDaDirecao = float.NaN;
            RenderSettings.sun = originalSun;
            RenderSettings.skybox = originalSkybox;
            Shader.SetGlobalVector(Mist, Vector4.zero);
            Shader.SetGlobalFloat(JanelaNoite, 0f);
            Shader.SetGlobalFloat(HoraDasJanelas, 12f);
            Shader.SetGlobalVector(VidroCeu, Vector4.zero);
            Shader.SetGlobalVector(VidroFaixa, Vector4.zero);
            Shader.SetGlobalVector(VidroSol, Vector4.zero);
            Shader.SetGlobalVector(MarHorizonte, Vector4.zero);
            Shader.SetGlobalVector(LuaNoMar, Vector4.zero);
            Shader.SetGlobalVector(MarZenite, Vector4.zero);
            Shader.SetGlobalVector(OcasoPorAltitude, Vector4.zero);
            RenderSettings.fog = originalFogEnabled;
            RenderSettings.fogColor = originalFog;
            RenderSettings.fogDensity = originalFogDensity;
            RenderSettings.fogMode = originalFogMode;
            RenderSettings.fogStartDistance = originalFogStart;
            RenderSettings.fogEndDistance = originalFogEnd;
            RenderSettings.reflectionIntensity = originalReflections;
            RenderSettings.ambientSkyColor = originalSky;
            RenderSettings.ambientEquatorColor = originalHorizon;
            RenderSettings.ambientGroundColor = originalGround;
            RenderSettings.ambientMode = modoAmbiente;
            if (sun != null)
            {
                sun.transform.rotation = originalRotation;
                sun.color = originalColor;
                sun.intensity = originalIntensity;
                sun.useColorTemperature = originalTemperature;
                sun.shadows = originalShadows;
                sun.shadowStrength = originalShadowStrength;
                sun.shadowBias = originalBias;
                sun.shadowNormalBias = originalNormalBias;
            }
        }

        internal void Release()
        {
            if (dadosDoSol != null) dadosDoSol.softShadowQuality = filtroOriginal;
            Restore();
            if (hdAtmosferaObjeto != null)
            {
                Object.Destroy(hdAtmosferaObjeto);
                hdAtmosferaObjeto = null;
            }
            hdAtmosferaVolume = null;
            if (hdAtmosferaProfile != null)
            {
                Object.Destroy(hdAtmosferaProfile);
                hdAtmosferaProfile = null;
            }
            hdVisualEnvironment = null;
            hdSky = null;
            hdExposure = null;
            hdFog = null;
            hdClouds = null;
            Object.Destroy(skybox);
        }

        private void SetColor(int property, Color value)
        {
            if (skybox.HasProperty(property))
                skybox.SetColor(property, value);
        }

        private void SetFloat(int property, float value)
        {
            if (skybox.HasProperty(property))
                skybox.SetFloat(property, value);
        }

        private static float SmoothRange(float lower, float upper, float value) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lower, upper, value));
    }
}
