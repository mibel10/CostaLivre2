using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed class HarborWeather
    {
        internal readonly struct Conditions
        {
            internal readonly float Rain, Mist, Clouds, Wet, Flash;
            internal readonly float ChuvaGlobal, UmidadeGlobal, FrenteDaOrla;

            internal Conditions(float rain, float mist, float clouds, float wet, float flash)
                : this(rain, mist, clouds, wet, flash, rain, wet, 0f) { }

            private Conditions(float rain, float mist, float clouds, float wet, float flash,
                float chuvaGlobal, float umidadeGlobal, float frenteDaOrla)
            {
                Rain = CostaClimaVisual.Unidade(rain);
                Mist = CostaClimaVisual.Unidade(mist);
                Clouds = CostaClimaVisual.Unidade(clouds);
                Wet = CostaClimaVisual.Unidade(wet);
                Flash = CostaClimaVisual.Unidade(flash);
                ChuvaGlobal = CostaClimaVisual.Unidade(chuvaGlobal);
                UmidadeGlobal = CostaClimaVisual.Unidade(umidadeGlobal);
                FrenteDaOrla = CostaClimaVisual.Unidade(frenteDaOrla);
            }

            // Use the same continuous clock as the sun on the host and every guest.
            internal static Conditions At(float hour)
            {
                float mist = Window(hour, 2f, 5f, 6.2f, 8f);
                float clouds = Window(hour, 11f, 14f, 17.6f, 21f);
                float rain = Window(hour, 13f, 15.2f, 17.2f, 19.5f);
                float wet = Window(hour, 13.4f, 16f, 19.5f, 23.9f);
                float flash = Mathf.Max(Pulse(hour, 15.42f), Mathf.Max(Pulse(hour, 16.34f), Pulse(hour, 17.06f)));
                return new Conditions(rain, mist, clouds, wet, flash * rain);
            }

            internal Conditions SemClarao() => new Conditions(Rain, Mist, Clouds, Wet, 0f,
                ChuvaGlobal, UmidadeGlobal, FrenteDaOrla);

            internal static Conditions TransicaoDaLuz(Conditions de, Conditions para, float segundos)
            {
                float t = 1f - Mathf.Exp(-2.6f * segundos);
                // Relâmpagos não devem se arrastar além da duração original.
                return new Conditions(Mathf.Lerp(de.Rain, para.Rain, t), Mathf.Lerp(de.Mist, para.Mist, t),
                    Mathf.Lerp(de.Clouds, para.Clouds, t), Mathf.Lerp(de.Wet, para.Wet, t), para.Flash);
            }

            internal Conditions ComTemporalDaOrla(float intensidade, Vector3 observador)
            {
                float temporal = CostaClimaVisual.TemporalNaOrla(intensidade, observador.x, observador.z);
                return new Conditions(Mathf.Max(Rain, temporal), Mathf.Max(Mist, temporal * .35f),
                    Mathf.Max(Clouds, temporal * .89f), Mathf.Max(Wet, temporal), Flash,
                    ChuvaGlobal, UmidadeGlobal, intensidade);
            }

            internal Conditions ComTemporalDaCampanha(float i) =>
                new(Mathf.Max(Rain, i), Mathf.Max(Mist, i * .30f), Mathf.Max(Clouds, i * .91f),
                    Mathf.Max(Wet, i * .92f), Flash);

            private static float Window(float hour, float start, float peak, float hold, float end) =>
                Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, peak, hour)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hold, end, hour)));

            private static float Pulse(float hour, float start)
            {
                float elapsed = hour - start;
                return elapsed < 0 || elapsed > 0.035f ? 0 : Mathf.Exp(-elapsed * 195f);
            }
        }

        internal static float FilmeDaRua(float chuva, float umidade)
        {
            // O filme fino continua pelo relógio do mundo, sem alterar a aderência da simulação.
            float residual = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.03f, .88f, umidade));
            return Mathf.Max(chuva, Mathf.Lerp(umidade, residual, .45f));
        }

        private readonly Transform root;
        private readonly CostaClimaOptico optica;
        private ParticleSystem rain;
        private Material rainMaterial;
        private readonly CostaSondasDaRua reflexosDeRua = new();
        private readonly CostaReflexosLocais ambientesLeves = new();
        private static readonly int ReflexoVidro = Shader.PropertyToID("_CostaReflexoVidro");
        private float reflexoDoVidroAnterior = -1f;
        private float lastWet = -1;
        private bool aguaDoMundoValida;
        private float aguaGeral, aguaDaOrla, chuvaApresentada, chuvaGeral, chuvaDaFrente;
        private Vector4 ultimaAguaRegional = new(-1f, -1f, -1f, -1f);
        private static readonly int AguaRegional = Shader.PropertyToID("_CostaAguaRegional");
        private static readonly int Temporal = Shader.PropertyToID("_CostaTemporal");
        private bool semShaderDeChuva;
        private int rainPreset = -1;
        private int rainMobileTier = -1;
        private int rainLevel = -1;
        private Vector3 priorCenter;
        private float rainRange;
        private Texture2D lensDrop;
        private bool lightning;
        private float thunderAt = float.PositiveInfinity;
        private float proximaSondagemAbrigo;
        private Vector3 ultimaSondagemAbrigo;
        private float coberturaDoSolo;
        private CostaChuvaOrla chuvaDaOrla;
        private static readonly int SegundoAbrigo = Shader.PropertyToID("_CostaAbrigoB");
        private static readonly int TerceiroAbrigo = Shader.PropertyToID("_CostaAbrigoC");
        private static readonly int TetoShader = Shader.PropertyToID("_CostaAlturas");
        private static readonly int AbrigoShader = Shader.PropertyToID("_CostaAbrigoChuva");
        internal float AbrigoDaChuva { get; private set; }

        private void AtualizarAbrigo(HarborBlockout art, Vector3 observador, Vector3 olho, CostaVehicle carro, bool ativo)
        {
            if (!ativo && AbrigoDaChuva <= 0f)
                return;
            if (ativo && (Time.unscaledTime >= proximaSondagemAbrigo ||
                (observador - ultimaSondagemAbrigo).sqrMagnitude > 1.44f))
            {
                ultimaSondagemAbrigo = observador;
                proximaSondagemAbrigo = Time.unscaledTime + .14f;
                Vector3 cabeca = observador + Vector3.up * 1.37f;
                bool abriga = art.AbrigosDaRua(cabeca, olho, out Bounds rua, out Bounds outro);
                Bounds teto = default;
                if (Physics.Raycast(cabeca, Vector3.up, out RaycastHit hit, 7f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && (carro == null || !carro.OwnsCollider(hit.collider)))
                    teto = hit.collider.bounds;
                coberturaDoSolo = abriga || CostaEntregaOrla.AbrigoDaColeta.Contains(cabeca) ||
                    teto.size.x > 0f ? .85f : 0f;
                if (rainMaterial != null)
                {
                    rainMaterial.SetVector(AbrigoShader, HarborBlockout.Planta(teto));
                    rainMaterial.SetVector(SegundoAbrigo, HarborBlockout.Planta(rua));
                    rainMaterial.SetVector(TerceiroAbrigo, HarborBlockout.Planta(outro));
                    rainMaterial.SetVector(TetoShader, new Vector4(teto.max.y, rua.max.y, outro.max.y, 0));
                }
            }
            float cabine = carro != null && !carro.IsBike ? (carro.GlassMask == 0 ? 1f : .55f) : 0f;
            float alvo = ativo ? Mathf.Max(cabine, coberturaDoSolo) : 0f;
            AbrigoDaChuva = Mathf.MoveTowards(AbrigoDaChuva, alvo, Time.unscaledDeltaTime * 4.8f);
            if (rainMaterial != null) CostaVehicle.AbrigarCabine(rainMaterial, carro);
        }

        internal void TickThunder(float? hour, Conditions conditions, CostaEffects effects, CostaHaptics haptics)
        {
            if (!hour.HasValue)
            {
                lightning = false;
                thunderAt = float.PositiveInfinity;
                return;
            }
            bool flashing = conditions.Flash > .12f;
            if (flashing && !lightning)
            {
                float distance = Mathf.Lerp(320f, 1050f, Mathf.PingPong(hour.Value * 1.3f, 1f));
                thunderAt = Time.unscaledTime + distance / 343f;
            }
            lightning = flashing;
            if (Time.unscaledTime < thunderAt)
                return;
            thunderAt = float.PositiveInfinity;
            effects.Play(CostaEffects.Cue.Thunder, .47f);
            haptics.Play(CostaHaptics.Cue.Thunder, .64f);
        }

        internal void DrawLens(float intensity, int preset)
        {
            if (Event.current.type != EventType.Repaint || intensity < .62f || preset == 0)
                return;
            if (lensDrop == null)
            {
                const int size = 32;
                lensDrop = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Rain lens droplet" };
                var pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 offset = new(x / 15.5f - 1f, y / 15.5f - 1f);
                        float r = offset.magnitude;
                        float rim = Mathf.Clamp01(1f - Mathf.Abs(r - .76f) * 9f);
                        float highlight = Mathf.InverseLerp(-.8f, .6f, offset.y - offset.x * .5f);
                        pixels[y * size + x] = new Color(.76f, .89f, .97f, rim * highlight);
                    }
                lensDrop.SetPixels(pixels);
                lensDrop.Apply(false, true);
            }
            Color previous = GUI.color;
            int count = Application.isMobilePlatform || preset < 3 ? 5 : 12;
            float now = Time.unscaledTime;
            int largura = Screen.width, altura = Screen.height;
            float scale = Mathf.Min(largura, altura) * .055f;
            float intensidadeDaLente = Mathf.InverseLerp(.62f, 1f, intensity);
            for (int i = 0; i < count; i++)
            {
                float cycle = now * (.33f + i * .019f) + i * .73f;
                float age = Mathf.Repeat(cycle, 1f);
                float volta = Mathf.Floor(cycle);
                float x = Mathf.Repeat(i * .618f + volta * .392f + .072f, 1f);
                float y = Mathf.Repeat(i * .315f + volta * .233f, .72f) + age * .23f;
                float alpha = Mathf.Sin(age * Mathf.PI) * intensidadeDaLente * .32f;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(x * largura, y * altura, scale, scale * (1f + age)), lensDrop);
            }
            GUI.color = previous;
        }

        internal HarborWeather(Transform root)
        {
            this.root = root;
            optica = new CostaClimaOptico(root);
        }

        internal void AtualizarOpticaDoClima(float? hora, Conditions tempo, Camera camera, CostaVehicle local,
            int preset, int pressao, bool emJogo, bool miragem)
        {
            bool chuvaProxima = emJogo && hora.HasValue && (tempo.Rain > .015f || tempo.Mist > .06f);
            // Apenas o cone do farol já renderizado, nenhuma luz por partícula.
            optica.AtualizarFarol(chuvaProxima && preset >= 2 && pressao < 4);
            bool bruma = chuvaProxima && preset >= 3 && pressao < 2 && !Application.isMobilePlatform;
            optica.AtualizarBruma(bruma ? camera : null, .61f * tempo.Mist + .39f * tempo.Rain);
            bool habilitarMiragem = emJogo && miragem;
            float peso = 0f;
            if (habilitarMiragem && hora.HasValue && camera != null)
            {
                Vector3 ponto = camera.transform.position;
                float filme = CostaClimaVisual.ChuvaNaRua(aguaGeral, aguaDaOrla, ponto.x, ponto.z);
                peso = CostaClimaOptico.PesoDoCalor(HarborDaylight.SolarHeight(hora.Value),
                    tempo.Rain, tempo.Clouds, Mathf.Max(tempo.Wet, filme));
            }
            optica.AtualizarMiragem(camera, local, peso, habilitarMiragem);
        }

        internal void Apply(float? hour, Conditions weather, Camera camera, int preset, HarborBlockout art, int mobileTier,
            Vector3 observador, CostaVehicle carro, CostaVehicle[] frota, CostaVehicle[] trafego, bool emJogo, int pressaoGrafica)
        {
            // A frente local não escurece a cidade inteira quando a câmera
            // cruza a Orla. O filme base usa só o clima comum.
            bool mundo = hour.HasValue && emJogo;
            bool repor = !aguaDoMundoValida || !mundo;
            float dt = Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
            aguaDoMundoValida = mundo;
            aguaGeral = CostaClimaVisual.AguaNaSuperficie(aguaGeral,
                hour.HasValue ? FilmeDaRua(weather.ChuvaGlobal, weather.UmidadeGlobal) : 0f, dt, repor);
            aguaDaOrla = mundo ? CostaClimaVisual.AguaNaSuperficie(aguaDaOrla, weather.FrenteDaOrla, dt, repor) : 0f;
            chuvaApresentada = CostaClimaVisual.ChuvaNaCortina(chuvaApresentada, weather.Rain, dt, repor);
            chuvaGeral = CostaClimaVisual.ChuvaNaCortina(chuvaGeral, weather.ChuvaGlobal, dt, repor);
            chuvaDaFrente = mundo ? CostaClimaVisual.ChuvaNaCortina(chuvaDaFrente, weather.FrenteDaOrla, dt, repor) : 0f;
            float wet = Mathf.Round(aguaGeral * 32f) / 32f;
            // Quantização só no material Lit; as poças mantêm a secagem contínua.
            var regional = new Vector4(aguaDaOrla, chuvaDaFrente, 0f, 0f);
            if (!ultimaAguaRegional.Equals(regional))
            {
                Shader.SetGlobalVector(AguaRegional, regional);
                ultimaAguaRegional = regional;
            }
            if (wet != lastWet)
            {
                lastWet = wet;
                art.SetSurfaceWetness(wet);
            }
            bool chovendo = hour.HasValue && chuvaApresentada > .015f;
            if (chovendo && rain == null && !semShaderDeChuva)
                CreateRain();
            bool mobile = Application.isMobilePlatform;
            int tierDeChuva = mobile ? mobileTier : Mathf.Min(4, pressaoGrafica / 2);
            float campo = chovendo ? CostaAderecosVivos.CampoDeVento(observador, emJogo ? Time.time : Time.unscaledTime) : 0f;
            var cortina = CostaClimaVisual.Cortina(chovendo ? chuvaApresentada : 0f, campo, mobile, preset, tierDeChuva);
            float noite = hour.HasValue ? HarborDaylight.CityNight(hour.Value) : 0f;
            // Uma leitura por aplicação, não por quadro: a câmera local pode mudar na tela dividida.
            Transform vista = camera.transform;
            Vector3 center = vista.position;
            AtualizarAbrigo(art, observador, center, carro, emJogo && weather.Rain > .015f);
            if (rain != null)
            {
                int level = cortina.Nivel;
                var emission = rain.emission;
                if (rainPreset != preset || rainMobileTier != tierDeChuva)
                {
                    rainPreset = preset;
                    rainMobileTier = tierDeChuva;
                    rainLevel = -1;
                    var main = rain.main;
                    main.maxParticles = cortina.Maximo;
                    var collision = rain.collision;
                    // O recorte analítico de tetos e cabines continua em todos os perfis.
                    collision.enabled = cortina.Colisao;
                    collision.quality = ParticleSystemCollisionQuality.Low;
                }
                if (rainLevel != level)
                {
                    rainLevel = level;
                    emission.rateOverTime = cortina.PorSegundo * level / 48f;
                    emission.enabled = level > 0;
                }
                if (level > 0)
                {
                    if ((center - priorCenter).sqrMagnitude > rainRange * rainRange)
                        rain.Clear();
                    priorCenter = center;
                    var vento = rain.velocityOverLifetime;
                    vento.x = cortina.X;
                    vento.z = cortina.Z;
                    rainMaterial.SetVector(Temporal, new Vector4(chuvaApresentada, cortina.Rajada, noite,
                        Mathf.Clamp01(weather.Mist + chuvaApresentada * .77f)));
                    // Com 12 m de queda a 20 m/s a cortina antiga ficava atrás
                    // do carro em alta velocidade. Antecipe sem aumentar a emissão.
                    Vector3 frente = vista.forward;
                    frente.y = 0;
                    Vector3 antecipa = carro == null ? Vector3.zero :
                        carro.Root.forward * Mathf.Clamp(carro.SignedSpeed * .56f, -6f, 40f);
                    rain.transform.position = center + Vector3.up * 12 + frente * 4.4f + antecipa -
                        new Vector3(cortina.X * .6f, 0f, cortina.Z * .6f);
                    if (!rain.isPlaying)
                        rain.Play();
                }
                // emission.enabled já é falso aqui; isEmitting não detecta o
                // sistema vazio em loop. Drene na rua e limpe ao sair do mundo.
                else if (!hour.HasValue && (rain.isPlaying || rain.particleCount != 0))
                    rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                else if (rain.isPlaying)
                    rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            if (mundo && Mathf.Max(aguaGeral, aguaDaOrla) > .06f && chuvaDaOrla == null)
                chuvaDaOrla = new CostaChuvaOrla(root);
            chuvaDaOrla?.Atualizar(mundo ? aguaGeral : 0f, mundo ? aguaDaOrla : 0f,
                mundo ? chuvaGeral : 0f, mundo ? chuvaApresentada : 0f, observador,
                noite, preset, tierDeChuva, cortina.Rajada, art.PocasDaRua, carro, frota, trafego);
            UpdateReflections(hour.HasValue, noite, center, preset, mobile, mobileTier, pressaoGrafica, weather);
        }

        private void CreateRain()
        {
            Shader shader = Resources.Load<Shader>("Harbor/CoastalRain");
            if (shader == null || !shader.isSupported)
            {
                semShaderDeChuva = true;
                return;
            }

            GameObject emitter = new GameObject("World rain");
            emitter.SetActive(false);
            emitter.transform.SetParent(root, false);
            rain = emitter.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.maxParticles = Application.isMobilePlatform ? 320 : 520;
            main.startSpeed = 0;
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.026f);
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.62f, 0.92f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var shape = rain.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            rainRange = 27;
            shape.scale = new Vector3(rainRange, 1, rainRange);
            var velocity = rain.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(2.4f);
            velocity.y = new ParticleSystem.MinMaxCurve(-20f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.8f);
            var collision = rain.collision;
            collision.enabled = false;
            collision.type = ParticleSystemCollisionType.World;
            collision.quality = ParticleSystemCollisionQuality.Medium;
            collision.enableDynamicColliders = false;
            collision.lifetimeLoss = 1;
            collision.maxCollisionShapes = 16;

            var renderer = emitter.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 1.8f;
            renderer.velocityScale = 0.016f;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            rainMaterial = new Material(shader);
            Vector3 teto = CostaEntregaOrla.Marquise, tamanho = CostaEntregaOrla.TamanhoMarquise;
            rainMaterial.SetVector("_CostaMarquise", new Vector4(teto.x, teto.z, tamanho.x * .5f, tamanho.z * .5f));
            rainMaterial.SetFloat("_CostaAlturaMarquise", teto.y);
            renderer.sharedMaterial = rainMaterial;
            emitter.SetActive(true);
        }

        private void UpdateReflections(bool mundo, float noite, Vector3 view, int preset, bool mobile, int mobileTier,
            int pressaoGrafica, Conditions clima)
        {
            // Sem captura, não consultar o driver. Ainda passar lado zero para liberar a sonda anterior.
            bool permitir = false;
#if !UNITY_WSA
            permitir = mundo && !mobile && CostaSondasDaRua.PedeCaptura(preset, pressaoGrafica) &&
                CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
#endif
            int lado = CostaSondasDaRua.Orcamento(preset, pressaoGrafica,
                permitir ? SystemInfo.maxCubemapSize : 0, permitir);
            float luz = (1f - noite) * (1f - .45f * clima.Clouds);
            bool local = ambientesLeves.Atualizar(root, mundo && pressaoGrafica < 5, noite, clima.Clouds);
            bool captura = reflexosDeRua.Atualizar(root, view, lado, luz, clima.Flash > .01f);
            float vidro = CostaLuzDetalhe.MisturaDaSondaNoVidro(mundo, preset, mobile, mobileTier,
                pressaoGrafica, captura, local);
            if (reflexoDoVidroAnterior != vidro)
            {
                reflexoDoVidroAnterior = vidro;
                Shader.SetGlobalFloat(ReflexoVidro, vidro);
            }
        }

        internal void Release()
        {
            if (rain != null)
                Object.Destroy(rain.gameObject);
            Object.Destroy(rainMaterial);
            chuvaDaOrla?.Release();
            optica.Liberar();
            Shader.SetGlobalVector(AbrigoShader, Vector4.zero);
            Shader.SetGlobalVector(AguaRegional, Vector4.zero);
            Shader.SetGlobalFloat(ReflexoVidro, 0f);
            Object.Destroy(lensDrop);
            ambientesLeves.Liberar();
            reflexosDeRua.Liberar();
        }
    }
}
