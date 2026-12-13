using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed class HarborWeather
    {
        internal readonly struct Conditions
        {
            internal readonly float Rain, Mist, Clouds, Wet, Flash;

            internal Conditions(float rain, float mist, float clouds, float wet, float flash)
            {
                Rain = CostaClimaVisual.Unidade(rain);
                Mist = CostaClimaVisual.Unidade(mist);
                Clouds = CostaClimaVisual.Unidade(clouds);
                Wet = CostaClimaVisual.Unidade(wet);
                Flash = CostaClimaVisual.Unidade(flash);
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

            internal Conditions SemClarao() => new Conditions(Rain, Mist, Clouds, Wet, 0f);

            internal static Conditions TransicaoDaLuz(Conditions de, Conditions para, float segundos)
            {
                float t = 1f - Mathf.Exp(-2.6f * segundos);
                // Relâmpagos não devem se arrastar além da duração original.
                return new Conditions(Mathf.Lerp(de.Rain, para.Rain, t), Mathf.Lerp(de.Mist, para.Mist, t),
                    Mathf.Lerp(de.Clouds, para.Clouds, t), Mathf.Lerp(de.Wet, para.Wet, t), para.Flash);
            }

            internal Conditions ComTemporalDaOrla(float intensidade, Vector3 observador)
            {
                float perto = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(38f, 130f,
                    Vector2.Distance(new Vector2(observador.x, observador.z), new Vector2(58f, 56f))));
                float temporal = intensidade * perto;
                return new Conditions(Mathf.Max(Rain, temporal), Mathf.Max(Mist, temporal * .35f),
                    Mathf.Max(Clouds, temporal * .89f), Mathf.Max(Wet, temporal), Flash);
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
        private ParticleSystem rain;
        private Material rainMaterial;
        private ReflectionProbe[] probes;
        private readonly CostaReflexosLocais ambientesLeves = new();
        private static readonly int ReflexoVidro = Shader.PropertyToID("_CostaReflexoVidro");
        private int presetDoVidro = -1;
        private ReflectionProbe capturing;
        private ReflectionProbe lastCaptured;
        private bool captureChangesRegion;
        private float nextProbeSearch;
        private int captureId;
        private float nextCapture;
        private float nextRegionCapture;
        private float lastWet = -1;
        private int previousBudget = -1;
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
            float scale = Mathf.Min(Screen.width, Screen.height) * .055f;
            for (int i = 0; i < count; i++)
            {
                float cycle = now * (.33f + i * .019f) + i * .73f;
                float age = Mathf.Repeat(cycle, 1f);
                float x = Mathf.Repeat(i * .618f + Mathf.Floor(cycle) * .392f + .072f, 1f);
                float y = Mathf.Repeat(i * .315f + Mathf.Floor(cycle) * .233f, .72f) + age * .23f;
                float alpha = Mathf.Sin(age * Mathf.PI) * Mathf.InverseLerp(.62f, 1f, intensity) * .32f;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(x * Screen.width, y * Screen.height, scale, scale * (1f + age)), lensDrop);
            }
            GUI.color = previous;
        }

        internal HarborWeather(Transform root) => this.root = root;

        internal void Apply(float? hour, Conditions weather, Camera camera, int preset, HarborBlockout art, int mobileTier,
            Vector3 observador, CostaVehicle carro, CostaVehicle[] frota, CostaVehicle[] trafego, bool emJogo, int pressaoGrafica)
        {
            float wet = Mathf.Round(FilmeDaRua(weather.Rain, weather.Wet) * 32f) / 32f;
            if (wet != lastWet)
            {
                lastWet = wet;
                art.SetSurfaceWetness(wet);
            }
            if (hour.HasValue && weather.Rain > 0.015f && rain == null)
                CreateRain();
            AtualizarAbrigo(art, observador, camera.transform.position, carro, emJogo && weather.Rain > .015f);
            if (rain != null)
            {
                bool mobile = Application.isMobilePlatform;
                int tierDeChuva = mobile ? mobileTier : Mathf.Min(4, pressaoGrafica / 2);
                float emissionBudget = (mobile ? .72f : 1f) - .10f * tierDeChuva;
                int level = hour.HasValue && weather.Rain > .015f
                    ? Mathf.Max(1, Mathf.RoundToInt(weather.Rain * 48f * emissionBudget)) : 0;
                var emission = rain.emission;
                if (rainPreset != preset || rainMobileTier != tierDeChuva)
                {
                    rainPreset = preset;
                    rainMobileTier = tierDeChuva;
                    rainLevel = -1;
                    var main = rain.main;
                    main.maxParticles = mobile ? 320 - 50 * tierDeChuva : 640 - 80 * tierDeChuva;
                    var collision = rain.collision;
                    collision.enabled = preset >= 3 && tierDeChuva == 0;
                    collision.quality = ParticleSystemCollisionQuality.Low;
                }
                if (rainLevel != level)
                {
                    rainLevel = level;
                    emission.rateOverTime = (preset >= 3 ? 520 : preset == 2 ? 300 : 160) * level / 48f;
                    emission.enabled = level > 0;
                }
                if (level > 0)
                {
                    Vector3 center = camera.transform.position;
                    if ((center - priorCenter).sqrMagnitude > rainRange * rainRange)
                        rain.Clear();
                    priorCenter = center;
                    float rajada = CostaChuvaOrla.Rajada(weather.Rain);
                    var vento = rain.velocityOverLifetime;
                    vento.x = 2.4f + rajada * 5f;
                    vento.z = .8f + rajada * 1.6f;
                    // Com 12 m de queda a 20 m/s a cortina antiga ficava atrás
                    // do carro em alta velocidade. Antecipe sem aumentar a emissão.
                    Vector3 frente = camera.transform.forward;
                    frente.y = 0;
                    Vector3 antecipa = carro == null ? Vector3.zero :
                        carro.Root.forward * Mathf.Clamp(carro.SignedSpeed * .56f, -6f, 40f);
                    rain.transform.position = center + Vector3.up * 12 + frente * 4.4f + antecipa -
                        new Vector3(1.44f + rajada * 3f, 0f, .48f + rajada * .96f);
                    if (!rain.isPlaying)
                        rain.Play();
                }
                else if (rain.isEmitting || !hour.HasValue && rain.isPlaying)
                    rain.Stop(true, hour.HasValue ? ParticleSystemStopBehavior.StopEmitting
                        : ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (wet > .06f && emJogo && chuvaDaOrla == null)
                chuvaDaOrla = new CostaChuvaOrla(root);
            chuvaDaOrla?.Atualizar(emJogo ? wet : 0f, emJogo ? weather.Rain : 0f, observador,
                hour.HasValue ? HarborDaylight.CityNight(hour.Value) : 0f,
                preset, mobileTier, art.PocasDaRua, carro, frota, trafego);
            UpdateReflections(hour, camera.transform.position, preset, mobileTier, pressaoGrafica, weather.Clouds);
        }

        private void CreateRain()
        {
            Shader shader = Resources.Load<Shader>("Harbor/CoastalRain");
            if (shader == null)
                return;

            GameObject emitter = new GameObject("World rain");
            emitter.SetActive(false);
            emitter.transform.SetParent(root, false);
            rain = emitter.AddComponent<ParticleSystem>();
            var main = rain.main;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.maxParticles = 640;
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
            collision.enabled = true;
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

        private void UpdateReflections(float? hour, Vector3 view, int preset, int mobileTier, int pressaoGrafica, float nuvens)
        {
            bool mobile = Application.isMobilePlatform;
            bool worldVisible = hour.HasValue;
            bool suporte = !mobile && CostaHudLayout.Atual != CostaHudLayout.Plataforma.Xbox &&
                SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                SystemInfo.maxCubemapSize >= 64 && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            int budget = worldVisible && suporte && pressaoGrafica < 4 && preset >= 3
                ? Mathf.Min(preset - (pressaoGrafica >= 2 && preset == 4 ? 1 : 0),
                    SystemInfo.maxCubemapSize >= 128 ? 4 : 3)
                : 0;
            bool local = ambientesLeves.Atualizar(root, worldVisible && budget == 0 && pressaoGrafica < 5,
                hour.HasValue ? HarborDaylight.CityNight(hour.Value) : 0f, nuvens);
            int vidro = !worldVisible || pressaoGrafica >= 5 ? 0 : local ? 1 : mobile
                ? (preset >= 3 && mobileTier == 0 ? 1 : 0) : (preset >= 2 ? 2 : 0);
            if (presetDoVidro != vidro)
            {
                presetDoVidro = vidro;
                Shader.SetGlobalFloat(ReflexoVidro, vidro == 2 ? .85f : vidro == 1 ? .55f : 0f);
            }
            if (previousBudget != budget)
            {
                previousBudget = budget;
                if (budget > 0 && probes == null)
                    CreateProbes();
                if (probes != null)
                    foreach (ReflectionProbe probe in probes)
                        probe.enabled = false;
                capturing = null;
                lastCaptured = null;
                nextCapture = 0;
                nextRegionCapture = 0;
                nextProbeSearch = 0;
            }
            float now = Time.unscaledTime;
            if (budget == 0 || now < nextProbeSearch)
                return;
            nextProbeSearch = now + 0.6f;
            if (capturing != null)
            {
                if (!capturing.IsFinishedRendering(captureId))
                    return;
                if (captureChangesRegion && capturing.enabled)
                {
                    if (lastCaptured != null)
                        lastCaptured.enabled = false;
                    lastCaptured = capturing;
                    lastCaptured.intensity = 1f;
                }
                capturing = null;
            }

            ReflectionProbe nearest = null;
            float distance = 76f * 76f;
            foreach (ReflectionProbe probe in probes)
            {
                float squared = (probe.transform.position - view).sqrMagnitude;
                if (squared < distance)
                {
                    nearest = probe;
                    distance = squared;
                }
            }
            if (nearest == null)
            {
                if (lastCaptured != null)
                    lastCaptured.enabled = false;
                lastCaptured = null;
                return;
            }
            if (lastCaptured != null && nearest != lastCaptured &&
                (lastCaptured.transform.position - view).sqrMagnitude < distance + 400f)
                nearest = lastCaptured;
            if (now < (nearest == lastCaptured ? nextCapture : nextRegionCapture))
                return;

            captureChangesRegion = nearest != lastCaptured;
            if (captureChangesRegion)
            {
                nearest.intensity = 0f;
                nearest.resolution = budget >= 4 ? 128 : 64;
                nearest.enabled = true;
            }
            capturing = nearest;
            captureId = capturing.RenderProbe();
            nextRegionCapture = now + 3f;
            if (captureId < 0)
            {
                if (captureChangesRegion)
                    capturing.enabled = false;
                capturing = null;
            }
            nextCapture = now + (budget >= 4 ? 12 : 20);
        }

        private void CreateProbes()
        {
            Vector3[] centers =
            {
                new(0, 0, 2), new(-60, 0, 37), new(-10, 0, 42), new(-108, 0, 88),
                new(-50, 0, 97), new(40, 0, 107), new(64, 0, 55), new(0, 0, 265), new(0, 0, 495), new(0, 0, 721)
            };
            probes = new ReflectionProbe[centers.Length];
            for (int i = 0; i < probes.Length; i++)
            {
                GameObject anchor = new GameObject("Street reflection capture");
                anchor.transform.SetParent(root, false);
                anchor.transform.localPosition = centers[i] + Vector3.up * 2.4f;
                var probe = anchor.AddComponent<ReflectionProbe>();
                probe.mode = ReflectionProbeMode.Realtime;
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.size = new Vector3(107, 37, 107);
                probe.boxProjection = true;
                probe.blendDistance = 12;
                probe.hdr = true;
                probe.nearClipPlane = 0.2f;
                probe.farClipPlane = 85;
                probe.shadowDistance = 0f;
                probe.enabled = false;
                probes[i] = probe;
            }
        }

        internal void Release()
        {
            if (rain != null)
                Object.Destroy(rain.gameObject);
            Object.Destroy(rainMaterial);
            chuvaDaOrla?.Release();
            Shader.SetGlobalVector(AbrigoShader, Vector4.zero);
            Shader.SetGlobalFloat(ReflexoVidro, 0f);
            Object.Destroy(lensDrop);
            ambientesLeves.Liberar();
            if (probes != null)
                foreach (ReflectionProbe probe in probes)
                    Object.Destroy(probe.gameObject);
        }
    }
}
