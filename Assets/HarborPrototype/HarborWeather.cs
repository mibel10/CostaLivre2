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

            // O mesmo horário costuma ser consultado pela apresentação, IA,
            // tráfego e anfitrião. Dois resultados exatos por thread acomodam a
            // alternância de relógio/preview e não compartilham estado mutável.
            internal static Conditions At(float hour)=>MemoClima.Resolver(hour);

            // Classe separada evita ciclo de layout do struct e não inicia
            // recursos gráficos quando só a simulação consulta o clima.
            private static class MemoClima
            {
                [System.ThreadStatic] private static AmostraClima recente,anterior;
                private struct AmostraClima
                {
                    internal bool Valida;
                    internal int Chave;
                    internal Conditions Valor;
                }
                internal static Conditions Resolver(float hour)
                {
                    int chave=System.BitConverter.SingleToInt32Bits(hour);
                    if(recente.Valida&&recente.Chave==chave)return recente.Valor;
                    if(anterior.Valida&&anterior.Chave==chave)
                    {var tmp=recente;recente=anterior;anterior=tmp;return recente.Valor;}
                    Conditions valor=Calcular(hour);
                    anterior=recente;recente=new AmostraClima{Valida=true,Chave=chave,Valor=valor};
                    return valor;
                }
            }

            // Use the same continuous clock as the sun on the host and every guest.
            internal static Conditions Calcular(float hour)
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
                // Céu estável ou foto com relógio parado: o lerp de quatro
                // grandezas idênticas dá o mesmo resultado. Só retornar o
                // pacote pronto quando os canais regionais também coincidem
                // com a construção original desta transição de luz.
                if(float.IsFinite(segundos)&&segundos>=0f&&de.Rain==para.Rain&&de.Mist==para.Mist&&
                    de.Clouds==para.Clouds&&de.Wet==para.Wet&&para.ChuvaGlobal==para.Rain&&
                    para.UmidadeGlobal==para.Wet&&para.FrenteDaOrla==0f)return para;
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

            private static float Window(float hour, float start, float peak, float hold, float end)
            {
                if (hour <= start || hour >= end) return 0f;
                if (hour >= peak && hour <= hold) return 1f;
                if (hour > start && hour < peak)
                    return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, peak, hour));
                if (hour > hold && hour < end)
                    return 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hold, end, hour));
                return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, peak, hour)) *
                    (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(hold, end, hour)));
            }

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
        // Camadas de câmera reservadas à chuva local; nenhuma colisão usa estes emissores como alvo.
        internal const int CamadaChuvaP1 = 9, CamadaChuvaP2 = 10;
        private const float RainRange = 27f;
        private sealed class CortinaDaVista
        {
            internal ParticleSystem Rain;
            internal Material Material;
            internal int Preset = -1, Tier = -1, Level = -1, Cap = -1;
            internal float Fracao = -1f, ProximaSonda, Cobertura, Abrigo;
            internal Vector3 CentroAnterior, SondaAnterior;
            internal CostaClimaVisual.ValorVisual<(float X,float Z)> Vento;
            internal CostaClimaVisual.ValorVisual<Vector4> Temporal, Teto, Rua, Outro, Alturas;
            internal CostaClimaVisual.ValorVisual<Vector4> BaseDaCabine, TetoDaCabine;
            internal CostaClimaVisual.ValorVisual<Matrix4x4> MatrizDaCabine;
            internal void InvalidarMaterial()
            {
                Vento.Invalidar(); Temporal.Invalidar(); Teto.Invalidar();
                Rua.Invalidar(); Outro.Invalidar(); Alturas.Invalidar();
                BaseDaCabine.Invalidar(); TetoDaCabine.Invalidar(); MatrizDaCabine.Invalidar();
            }
        }
        private readonly CortinaDaVista cortinaP1 = new(), cortinaP2 = new();
        private float chuvaP2;
        internal float IntensidadeNaLenteP2 => chuvaP2 * (1f - cortinaP2.Abrigo);
        private readonly CostaSondasDaRua reflexosDeRua = new();
        private readonly CostaReflexosLocais ambientesLeves = new();
        private static readonly int ReflexoVidro = Shader.PropertyToID("_CostaReflexoVidro");
        private float reflexoDoVidroAnterior = -1f;
        private static readonly int AtlasDaAgua = Shader.PropertyToID("_CostaAtlasAgua");
        private static readonly int ApresentacaoMolhada = Shader.PropertyToID("_CostaApresentacaoMolhada");
        private bool tentouCarregarAtlas;
        private ResourceRequest pedidoAtlasDaAgua;
        private Texture2D atlasDaAgua;
        private Vector4 ultimaApresentacao = new(-1f, -1f, -1f, -1f);
        private float lastWet = -1;
        private bool aguaDoMundoValida;
        private float aguaGeral, aguaDaOrla, chuvaApresentada, chuvaGeral, chuvaDaFrente;
        private Vector4 ultimaAguaRegional = new(-1f, -1f, -1f, -1f);
        private static readonly int AguaRegional = Shader.PropertyToID("_CostaAguaRegional");
        private static readonly int Temporal = Shader.PropertyToID("_CostaTemporal");
        private bool semShaderDeChuva;
        private Texture2D lensDrop;
        private bool lightning;
        private float thunderAt = float.PositiveInfinity;
        private CostaChuvaOrla chuvaDaOrla;
        private static readonly int SegundoAbrigo = Shader.PropertyToID("_CostaAbrigoB");
        private static readonly int TerceiroAbrigo = Shader.PropertyToID("_CostaAbrigoC");
        private static readonly int TetoShader = Shader.PropertyToID("_CostaAlturas");
        private static readonly int AbrigoShader = Shader.PropertyToID("_CostaAbrigoChuva");
        internal float AbrigoDaChuva => cortinaP1.Abrigo;
        private readonly RaycastHit[] sondaDeAbrigo = new RaycastHit[12];

        private void AtualizarAbrigo(CortinaDaVista cortina, HarborBlockout art, Vector3 observador, Vector3 olho, CostaVehicle carro, bool ativo)
        {
            if (!ativo && cortina.Abrigo <= 0f)
                return;
            if (ativo && (Time.unscaledTime >= cortina.ProximaSonda ||
                (observador - cortina.SondaAnterior).sqrMagnitude > 1.44f))
            {
                cortina.SondaAnterior = observador;
                cortina.ProximaSonda = Time.unscaledTime + .14f;
                Vector3 cabeca = observador + Vector3.up * 1.37f;
                bool abriga = art.AbrigosDaRua(cabeca, olho, out Bounds rua, out Bounds outro);
                Bounds teto = default;
                if (Physics.Raycast(cabeca, Vector3.up, out RaycastHit hit, 7f, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore))
                {
                    if (carro == null || !carro.OwnsCollider(hit.collider))
                        teto = hit.collider.bounds;
                    else
                    {
                        // O primeiro contato pode ser o próprio teto do
                        // carro; procurar a cobertura real acima dele.
                        int n = Physics.RaycastNonAlloc(cabeca, Vector3.up, sondaDeAbrigo, 7f,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        float melhor = float.PositiveInfinity;
                        Collider colisor = null;
                        for (int i = 0; i < n; i++)
                        {
                            var candidato = sondaDeAbrigo[i];
                            bool valido = candidato.collider != null;
                            if (!CostaClimaVisual.TetoMaisProximo(candidato.distance, melhor,
                                valido && carro.OwnsCollider(candidato.collider), valido)) continue;
                            melhor = candidato.distance;
                            colisor = candidato.collider;
                        }
                        if (colisor != null) teto = colisor.bounds;
                    }
                }
                cortina.Cobertura = abriga || CostaEntregaOrla.AbrigoDaColeta.Contains(cabeca) ||
                    teto.size.x > 0f ? .85f : 0f;
                if (cortina.Material != null)
                {
                    Vector4 a = HarborBlockout.Planta(teto), b = HarborBlockout.Planta(rua), c = HarborBlockout.Planta(outro);
                    Vector4 alturas = new(teto.max.y, rua.max.y, outro.max.y, 0);
                    if (cortina.Teto.Mudou(a)) cortina.Material.SetVector(AbrigoShader, a);
                    if (cortina.Rua.Mudou(b)) cortina.Material.SetVector(SegundoAbrigo, b);
                    if (cortina.Outro.Mudou(c)) cortina.Material.SetVector(TerceiroAbrigo, c);
                    if (cortina.Alturas.Mudou(alturas)) cortina.Material.SetVector(TetoShader, alturas);
                }
            }
            float cabine = carro != null && !carro.IsBike ? (carro.GlassMask == 0 ? 1f : .55f) : 0f;
            float alvo = ativo ? Mathf.Max(cabine, cortina.Cobertura) : 0f;
            cortina.Abrigo = Mathf.MoveTowards(cortina.Abrigo, alvo, Time.unscaledDeltaTime * 4.8f);
            if (cortina.Material != null) CostaVehicle.AbrigarCabine(cortina.Material, carro,
                ref cortina.BaseDaCabine, ref cortina.TetoDaCabine, ref cortina.MatrizDaCabine);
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

        private struct GotaDaLente
        {
            internal bool Valida;
            internal float Agora, Volta, Idade, X, BaseY, Seno;
        }

        private GotaDaLente[] gotasDaLente;

        internal void DrawLens(float intensity, int preset, Rect? vista = null)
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
            var area = vista ?? new Rect(0f, 0f, Screen.width, Screen.height);
            float largura = area.width, altura = area.height;
            float scale = Mathf.Min(largura, altura) * .055f;
            if (vista.HasValue) GUI.BeginGroup(area);
            float intensidadeDaLente = Mathf.InverseLerp(.62f, 1f, intensity);
            gotasDaLente ??= new GotaDaLente[12];
            for (int i = 0; i < count; i++)
            {
                ref var gota = ref gotasDaLente[i];
                if (!gota.Valida || gota.Agora != now)
                {
                    float cycle = now * (.33f + i * .019f) + i * .73f;
                    float volta = Mathf.Floor(cycle);
                    if (!gota.Valida || gota.Volta != volta)
                    {
                        gota.X = Mathf.Repeat(i * .618f + volta * .392f + .072f, 1f);
                        gota.BaseY = Mathf.Repeat(i * .315f + volta * .233f, .72f);
                        gota.Volta = volta;
                    }
                    gota.Idade = Mathf.Repeat(cycle, 1f);
                    gota.Seno = Mathf.Sin(gota.Idade * Mathf.PI);
                    gota.Agora = now;
                    gota.Valida = true;
                }
                float y = gota.BaseY + gota.Idade * .23f;
                float alpha = gota.Seno * intensidadeDaLente * .32f;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(gota.X * largura, y * altura, scale, scale * (1f + gota.Idade)), lensDrop);
            }
            if (vista.HasValue) GUI.EndGroup();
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
            Vector3 observador, CostaVehicle carro, CostaVehicle[] frota, CostaVehicle[] trafego, bool emJogo, int pressaoGrafica,
            Camera segunda = null, Vector3? jogadorP2 = null, bool reduzirMovimento = false)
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
            bool mobile = Application.isMobilePlatform;
            int tierDeChuva = mobile ? mobileTier : Mathf.Min(4, pressaoGrafica / 2);
            float noite = hour.HasValue ? HarborDaylight.CityNight(hour.Value) : 0f;
            bool detalhesDaAgua = mundo && !mobile && preset >= 2 && pressaoGrafica < 4 &&
                Mathf.Max(aguaGeral, aguaDaOrla) > .07f;
            if (detalhesDaAgua && !tentouCarregarAtlas)
            {
                tentouCarregarAtlas = true;
                pedidoAtlasDaAgua = Resources.LoadAsync<Texture2D>("Harbor/CostaAguaDetalhes");
            }
            if (pedidoAtlasDaAgua != null && pedidoAtlasDaAgua.isDone)
            {
                atlasDaAgua = pedidoAtlasDaAgua.asset as Texture2D;
                pedidoAtlasDaAgua = null;
                if (atlasDaAgua != null)
                    Shader.SetGlobalTexture(AtlasDaAgua, atlasDaAgua);
            }
            bool usarAtlas = detalhesDaAgua && atlasDaAgua != null;
            var apresentacao = new Vector4(usarAtlas ? 1 : 0,
                usarAtlas ? chuvaGeral : 0, reduzirMovimento ? 1 : 0, usarAtlas ? chuvaDaFrente : 0);
            if (!ultimaApresentacao.Equals(apresentacao))
            {
                Shader.SetGlobalVector(ApresentacaoMolhada, apresentacao);
                ultimaApresentacao = apresentacao;
            }
            bool dupla = segunda != null && segunda.isActiveAndEnabled && mundo;
            Vector3 center = camera.transform.position;
            Vector3? centro2 = dupla ? jogadorP2 ?? segunda.transform.position : (Vector3?)null;
            float chuvaAlvoP2 = !dupla ? 0f : Mathf.Max(weather.ChuvaGlobal,
                CostaClimaVisual.TemporalNaOrla(weather.FrenteDaOrla, centro2.Value.x, centro2.Value.z));
            chuvaP2 = dupla ? CostaClimaVisual.ChuvaNaCortina(chuvaP2, chuvaAlvoP2, dt, repor) : 0f;
            bool molha1 = hour.HasValue && chuvaApresentada > .015f;
            bool molha2 = dupla && chuvaP2 > .015f;
            float fracao = molha1 && molha2 ? .5f : 1f;
            // Mantém a mesma soma de partículas e de emissão de uma vista.
            // Uma região seca não tira metade do orçamento da vista chuvosa.
            float tempo = emJogo ? Time.time : Time.unscaledTime;
            float vento1 = molha1 ? CostaAderecosVivos.CampoDeVento(observador, tempo) : 0f;
            float vento2 = molha2 ? CostaAderecosVivos.CampoDeVento(centro2.Value, tempo) : 0f;
            var local1 = CostaClimaVisual.Cortina(molha1 ? chuvaApresentada : 0f, vento1, mobile, preset, tierDeChuva);
            var local2 = CostaClimaVisual.Cortina(molha2 ? chuvaP2 : 0f, vento2, mobile, preset, tierDeChuva);
            AtualizarCortina(cortinaP1, camera, art, observador, carro, local1, noite, weather.Mist,
                chuvaApresentada, emJogo && weather.Rain > .015f, hour.HasValue, preset, tierDeChuva, fracao, CamadaChuvaP1);
            if (dupla)
                AtualizarCortina(cortinaP2, segunda, art, centro2.Value, null, local2, noite, weather.Mist,
                    chuvaP2, molha2, true, preset, tierDeChuva, fracao, CamadaChuvaP2);
            else if (cortinaP2.Rain != null && (cortinaP2.Rain.isPlaying || cortinaP2.Rain.particleCount != 0))
            {
                cortinaP2.Rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                cortinaP2.Level = -1; // A emissão precisa ser restabelecida ao reconectar.
                cortinaP2.ProximaSonda = cortinaP2.Abrigo = cortinaP2.Cobertura = 0f;
            }

            if (mundo && Mathf.Max(aguaGeral, aguaDaOrla) > .06f && chuvaDaOrla == null)
                chuvaDaOrla = new CostaChuvaOrla(root);
            chuvaDaOrla?.Atualizar(mundo ? aguaGeral : 0f, mundo ? aguaDaOrla : 0f,
                mundo ? chuvaGeral : 0f, mundo ? chuvaApresentada : 0f, observador,
                noite, preset, tierDeChuva, local1.Rajada, art.PocasDaRua, carro, frota, trafego, centro2, chuvaP2, local2.Rajada);
            UpdateReflections(hour.HasValue, noite, center, preset, mobile, mobileTier, pressaoGrafica, weather);
        }

        private void AtualizarCortina(CortinaDaVista estado, Camera camera, HarborBlockout art, Vector3 observador,
            CostaVehicle carro, (float X, float Z, float Rajada, int Nivel, int Maximo, int PorSegundo, bool Colisao) cortina,
            float noite, float bruma, float chuva,
            bool sondar, bool permiteDrenar, int preset, int tier, float fracao, int camada)
        {
            int level = cortina.Nivel;
            if (level > 0 && estado.Rain == null && !semShaderDeChuva)
                CreateRain(estado, camada);
            Transform vista = camera.transform;
            Vector3 center = vista.position;
            AtualizarAbrigo(estado, art, observador, center, carro, sondar);
            var rain = estado.Rain;
            if (rain == null) return;
            var emission = rain.emission;
            int maximo = Mathf.Max(1, Mathf.FloorToInt(cortina.Maximo * fracao));
            if (estado.Cap != maximo)
            {
                var main = rain.main;
                main.maxParticles = maximo;
                estado.Cap = maximo;
            }
            if (estado.Preset != preset || estado.Tier != tier)
            {
                estado.Preset = preset;
                estado.Tier = tier;
                estado.Level = -1;
                var collision = rain.collision;
                collision.enabled = cortina.Colisao;
                collision.quality = ParticleSystemCollisionQuality.Low;
            }
            if (estado.Level != level || estado.Fracao != fracao)
            {
                estado.Level = level;
                estado.Fracao = fracao;
                emission.rateOverTime = cortina.PorSegundo * level / 48f * fracao;
                emission.enabled = level > 0;
            }
            if (level > 0)
            {
                if ((center - estado.CentroAnterior).sqrMagnitude > RainRange * RainRange)
                    rain.Clear();
                estado.CentroAnterior = center;
                if (estado.Vento.Mudou((cortina.X, cortina.Z)))
                {
                    var vento = rain.velocityOverLifetime;
                    vento.x = cortina.X;
                    vento.z = cortina.Z;
                }
                Vector4 temporal = new(chuva, cortina.Rajada, noite, Mathf.Clamp01(bruma + chuva * .77f));
                if (estado.Temporal.Mudou(temporal)) estado.Material.SetVector(Temporal, temporal);
                Vector3 frente = vista.forward;
                frente.y = 0f;
                Vector3 antecipa = carro == null ? Vector3.zero :
                    carro.Root.forward * Mathf.Clamp(carro.SignedSpeed * .56f, -6f, 40f);
                rain.transform.position = center + Vector3.up * 12f + frente * 4.4f + antecipa -
                    new Vector3(cortina.X * .6f, 0f, cortina.Z * .6f);
                if (!rain.isPlaying) rain.Play();
            }
            else if (!permiteDrenar && (rain.isPlaying || rain.particleCount != 0))
                rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            else if (rain.isPlaying)
                rain.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        private void CreateRain(CortinaDaVista estado, int camada)
        {
            Shader shader = Resources.Load<Shader>("Harbor/CoastalRain");
            if (shader == null || !shader.isSupported)
            {
                semShaderDeChuva = true;
                return;
            }

            GameObject emitter = new GameObject(camada == CamadaChuvaP1 ? "World rain P1" : "World rain P2")
                { layer = camada };
            emitter.SetActive(false);
            emitter.transform.SetParent(root, false);
            estado.InvalidarMaterial();
            // A última sonda pode ter ocorrido sem material; não começar
            // com uma cortina que ainda desconhece os tetos daquela vista.
            estado.ProximaSonda = 0f;
            var rain = estado.Rain = emitter.AddComponent<ParticleSystem>();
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
            shape.scale = new Vector3(RainRange, 1, RainRange);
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
            var rainMaterial = estado.Material = new Material(shader);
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
            if (cortinaP1.Rain != null) Object.Destroy(cortinaP1.Rain.gameObject);
            if (cortinaP2.Rain != null) Object.Destroy(cortinaP2.Rain.gameObject);
            Object.Destroy(cortinaP1.Material);
            Object.Destroy(cortinaP2.Material);
            chuvaDaOrla?.Release();
            optica.Liberar();
            Shader.SetGlobalVector(AbrigoShader, Vector4.zero);
            Shader.SetGlobalVector(AguaRegional, Vector4.zero);
            Shader.SetGlobalVector(ApresentacaoMolhada, Vector4.zero);
            if (atlasDaAgua != null) Shader.SetGlobalTexture(AtlasDaAgua, null);
            pedidoAtlasDaAgua = null;
            atlasDaAgua = null;
            Shader.SetGlobalFloat(ReflexoVidro, 0f);
            Object.Destroy(lensDrop);
            ambientesLeves.Liberar();
            reflexosDeRua.Liberar();
        }
    }
}
