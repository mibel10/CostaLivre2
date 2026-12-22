using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaUrbanAudio
    {
        private static readonly string[] SoundNames =
        {
            "Wind", "DistantTraffic", "StreetMotor", "BikeMotor", "Siren",
            "Conversation1", "Conversation2", "Conversation3", "EngineStreet", "EngineSport"
        };

        private sealed class Motor
        {
            internal CostaSpatialAudio.Voice Voice;
            internal CostaVehicle Vehicle;
            internal CostaVehicle Desired;
            internal float Gain;
            internal float Pitch = .78f;
            internal float DistanciaAnterior = -1f;
        }

        private readonly CostaSpatialAudio space;
        private readonly CostaPaisagemSonora paisagem;
        private readonly CostaVehicle[] traffic;
        private readonly CostaVehicle[] parked;
        private readonly CostaVenueLife venues;
        private readonly System.Random random = new();
        private readonly Transform root;
        private readonly AudioSource wind;
        private readonly AudioSource streets;
        private readonly AudioSource chuvaNaRua;
        private readonly AudioLowPassFilter filtroDaChuva;
        private readonly AudioLowPassFilter[] ambientFilters;
        private readonly CostaAudioMix.FiltroLocal[] estadoDosFiltros = new CostaAudioMix.FiltroLocal[2];
        private CostaAudioMix.FiltroLocal estadoDaChuva;
        private bool zonaCalculada;
        private readonly CostaSpatialAudio.Voice siren;
        private readonly CostaSpatialAudio.Voice conversa;
        private readonly Motor[] motors;
        private readonly CostaVehicle[] selected;
        private readonly float[] distancias;
        private bool sireneSolicitada;
        private ResourceRequest[] pending;
        private readonly AudioClip[] clips = new AudioClip[SoundNames.Length];
        private float motorsAt;
        private float conversationAt, buzinaEm, avisoDeBatidaEm;
        private bool ruaLivre;

        internal void AvisoDoCondutor(Vector3 motorista)
        {
            float agora = Time.unscaledTime;
            if (!ruaLivre || agora < avisoDeBatidaEm || !CostaAudioMix.AmbienteAudivel ||
                (space.Listener - motorista).sqrMagnitude > 28f * 28f) return;
            effects.PlayAt(CostaEffects.Cue.Buzina, motorista, .36f * CostaAudioMix.GanhoLocalDoAmbiente);
            avisoDeBatidaEm = agora + 8f;
            buzinaEm = Mathf.Max(buzinaEm, avisoDeBatidaEm);
        }
        private int lastConversation = -1;
        private float sirenAt;
        private float incidentUntil;
        private float sirenGain;
        private Vector3 incident;
        private float presence, ventoDeRodagem;
        private float falaDaRua, ganhoDaConversa, mixDePrioridade = 1f;
        private Transform pessoaDaConversa;
        private CostaNpcReactions donoDaConversa;
        private uint revisaoDaConversa;
        private Vector3 pontoDaConversa;
        private Vector3 bairros, alvosDosBairros;
        private float densidadeDaRua, alvoDaRua, proximaAmostraDaZona;
        private Vector2 assinaturaRegional = Vector2.one, assinaturaDesejada = Vector2.one;
        private float proximaAgua;
        private Vector3 margem, ultimaZona;
        private readonly CostaEffects effects;

        internal CostaUrbanAudio(Transform parent, CostaEffects effects, CostaVehicle[] traffic,
            CostaVehicle[] parked, CostaVenueLife venues)
        {
            this.effects = effects;
            space = effects.WorldAudio;
            this.traffic = traffic;
            this.parked = parked;
            this.venues = venues;
            root = new GameObject("Santa Luz ambient layers").transform;
            root.SetParent(parent, false);
            wind = Bed("Coastal wind");
            streets = Bed("Distant traffic");
            chuvaNaRua = Bed("Chuva na rua e na cabine");
            filtroDaChuva = AddAmbientFilter(chuvaNaRua);
            ambientFilters = new[] { AddAmbientFilter(wind), AddAmbientFilter(streets) };
            siren = space.LoopVoice("Street siren");
            siren.UsarCurvaDaSirene();
            conversa = space.LoopVoice("Conversa de rua");
            bool leve = Application.isMobilePlatform || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox;
            paisagem = new CostaPaisagemSonora(space, leve);
            motors = new Motor[leve ? 2 : 4];
            selected = new CostaVehicle[motors.Length];
            distancias = new float[motors.Length];
            for (int i = 0; i < motors.Length; i++)
                motors[i] = new Motor { Voice = space.LoopVoice("Passing motor " + (i + 1)) };
            pending = new ResourceRequest[SoundNames.Length];
            for (int i = 0; i < pending.Length; i++)
                pending[i] = Resources.LoadAsync<AudioClip>((i < 8 ? "Harbor/CityAudio/" : "Harbor/Sfx2026/") + SoundNames[i]);
            sirenAt = Time.unscaledTime + Between(12, 22);
            conversationAt = Time.unscaledTime + Between(2, 5);
            buzinaEm = Time.unscaledTime + Between(8, 15);
        }

        private AudioSource Bed(string name)
        {
            AudioSource source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(root, false);
            CostaAudioMix.Roteiar(source, CostaAudioMix.Canal.Ambiente);
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0;
            source.reverbZoneMix = 0;
            source.volume = 0;
            source.priority = 158;
            return source;
        }

        private static AudioLowPassFilter AddAmbientFilter(AudioSource source)
        {
            var filter = source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.lowpassResonanceQ = 1f;
            filter.enabled = false;
            return filter;
        }

        internal AudioClip AmostraDeMotor(CostaVehicle veiculo)
        {
            if (veiculo == null)
                return null;
            int perfil = PerfilDeMotor(veiculo.VisualStyle);
            AudioClip principal = clips[perfil];
            if (principal != null && principal.loadState == AudioDataLoadState.Loaded)
                return principal;
            // Para uma moto, a reserva sintetizada do controlador é melhor
            // que tocar o loop de um carro esperando carregar.
            AudioClip reserva = perfil == 3 ? null : clips[2];
            return reserva != null && reserva.loadState == AudioDataLoadState.Loaded ? reserva : null;
        }

        internal static int PerfilDeMotor(CostaVehicle.Style estilo) => CostaSomDeConducao.FamiliaSonora(estilo) switch
        {
            CostaSomDeConducao.Gravacao.Moto => 3,
            CostaSomDeConducao.Gravacao.Pesado => 2,
            CostaSomDeConducao.Gravacao.Esportivo => 9,
            _ => 8
        };

        // A câmera pode girar ou recuar instantaneamente. A aproximação usa
        // a posição do ouvinte na cena, não a da câmera. Descartar teleporte,
        // retorno de pausa, primeira leitura e delta sem tempo suficiente.
        internal static float EfeitoDePassagem(float anterior, float atual, float dt)
        {
            if (anterior < 0f || dt < .001f || dt > .15f || Mathf.Abs(anterior - atual) > 150f * dt + .20f)
                return 1f;
            float radial = Mathf.Clamp((anterior - atual) / dt, -34f, 31f);
            return 343f / (343f - radial);
        }

        private float saudeCritica;

        internal void SetCriticalHealth(float severity) => saudeCritica = Mathf.Clamp01(severity);

        private void AtualizarFiltroDaRua(float clausura, float blend)
        {
            float abafamento = Mathf.Max(saudeCritica, clausura);
            float corte = Mathf.Lerp(20000f, 2450f, abafamento);
            for (int i = 0; i < ambientFilters.Length; i++)
            {
                AudioLowPassFilter filter = ambientFilters[i];
                ref var estado = ref estadoDosFiltros[i];
                if (!estado.Valido) estado.Ler(filter.cutoffFrequency, filter.enabled);
                int mudancas = estado.Rua(corte, abafamento, blend);
                if ((mudancas & 1) != 0) filter.cutoffFrequency = estado.Corte;
                if ((mudancas & 2) != 0) filter.enabled = estado.Ligado;
            }
        }

        internal void Update(Vector3 player, float activity, float night, float rain, float abrigoDaChuva, int heat,
            CostaVehicle localCar, Vector3? officer, float combatBlend, bool prioridade, bool palcoOcupado, bool sireneDeViatura)
        {
            ResolverClipes();

            float now = Time.unscaledTime;
            float dt = Mathf.Min(.1f, Time.unscaledDeltaTime);
            float blend = 1 - Mathf.Exp(-6 * dt);
            presence = Mathf.Lerp(presence, activity, blend);
            mixDePrioridade = Mathf.Lerp(mixDePrioridade, prioridade ? .40f : 1f,
                1 - Mathf.Exp(-(prioridade ? 13f : 3.2f) * dt));
            // Geographic targets are sampled at 8 Hz; all audible levels keep fading each frame.
            if (now >= proximaAmostraDaZona || (player - ultimaZona).sqrMagnitude > 12f * 12f)
            {
                proximaAmostraDaZona = now + .125f;
                if (!zonaCalculada || !ultimaZona.Equals(player))
                {
                    zonaCalculada = true;
                    ultimaZona = player;
                    margem = AguaMaisProxima(player);
                    alvosDosBairros = ZonasDaRua(player, margem);
                    alvoDaRua = CityDensity(player);
                    var regiao = CostaSomDeConducao.Bairro(player.z, CostaCity.Districts[0].Center,
                        CostaCity.Districts[1].Center, CostaCity.Districts[2].Center);
                    assinaturaDesejada = new Vector2(regiao.Vento, regiao.Rua);
                }
                // Ouvinte imóvel ainda percebe a passagem de hora e a chuva.
                paisagem.Amostrar(player, margem, night, rain, now);
            }
            float transicaoRegional = 1f - Mathf.Exp(-2.8f * dt);
            bairros = Vector3.Lerp(bairros, alvosDosBairros, transicaoRegional);
            assinaturaRegional = Vector2.Lerp(assinaturaRegional, assinaturaDesejada, transicaoRegional);
            densidadeDaRua = Mathf.Lerp(densidadeDaRua, alvoDaRua, transicaoRegional);
            float passagem = space.TransmissaoExterior;
            bool cabine = localCar != null && !localCar.IsBike;
            AtualizarFiltroDaRua(Mathf.Max((1f - passagem) * .93f, cabine ? .68f : 0f), blend);
            float density = densidadeDaRua;
            float dayTraffic = Mathf.Lerp(1, .34f, night);
            float gust = .91f + .09f * Mathf.Sin(now * .57f);
            float bedPresence = CostaAudioMix.AmbienteAudivel
                ? presence * CostaAudioMix.GanhoLocalDoAmbiente * Mathf.Lerp(1f, .64f, combatBlend) : 0f;
            float vento = .13f + .15f * bairros.x - .07f * bairros.y + .19f * bairros.z + .13f * rain;
            float rua = (.23f - .07f * rain) * density * (1f + .47f * bairros.y - .59f * bairros.z);
            // Preserve a quiet coastal-distance bed instead of disappearing between districts.
            rua = Mathf.Max(.027f + .019f * (1f - night), rua);
            // Use a camada costeira já carregada e seu próprio mixer, sem
            // empilhar fontes. Dentro da carroceria o ruído do ar é mais abafado.
            float arrasto = localCar != null && activity > .55f && !palcoOcupado
                ? CostaCameraViaria.Vento(localCar.Speed, localCar.IsBike) : 0f;
            AfinarVento(arrasto, blend);
            MixBed(wind, bedPresence * (vento * gust * assinaturaRegional.x + arrasto * .21f) * passagem, blend);
            MixBed(streets, bedPresence * rua * assinaturaRegional.y * dayTraffic * passagem, blend);
            AtualizarChuva(rain, Mathf.Max(abrigoDaChuva, 1f - passagem), cabine, bedPresence, blend);
            paisagem.Atualizar(bedPresence, passagem, cabine, prioridade || palcoOcupado ||
                heat > 0 || activity < .65f || combatBlend > .18f, rain, dt, now, sintese != null);

            ruaLivre = activity > .65f && !prioridade && !palcoOcupado && heat == 0 && passagem > .35f;
            if (now >= motorsAt)
            {
                PickMotors(localCar, activity > .05f, ruaLivre);
                motorsAt = now + .21f;
            }
            AtualizarMotores(localCar, blend, player);

            // A sirene de fundo só representa uma ocorrência distante.
            // As duas viaturas mais próximas já têm voz própria.
            if (sireneDeViatura)
            {
                incidentUntil = 0f;
                sirenAt = now + 18f;
                SilenciarSirene(1f - Mathf.Exp(-24f * dt));
            }
            else UpdateSiren(player, density, heat, officer, blend, now);
            AtualizarConversa(player, activity > .65f && !prioridade && !palcoOcupado && heat < 3, night, now, blend);
            if (activity > .55f && !prioridade && !palcoOcupado && bairros.x > .25f &&
                bedPresence > .05f && passagem > .18f && now >= proximaAgua)
            {
                if ((margem - player).sqrMagnitude <= 16f * 16f)
                {
                    float distancia = Vector3.Distance(player, margem);
                    float ganho = .12f * bairros.x * passagem * bedPresence * (1f - Mathf.InverseLerp(3f, 16f, distancia));
                    if (ganho > .006f)
                        effects.OuvirAguaNoCais(margem, ganho);
                    proximaAgua = now + Between(3.3f, 7.2f);
                }
                else
                    proximaAgua = now + .65f;
            }
        }

        private void ResolverClipes()
        {
            if (pending == null)
                return;
            bool carregando = false;
            for (int i = 0; i < pending.Length; i++)
            {
                ResourceRequest pedido = pending[i];
                if (pedido == null)
                    continue;
                if (!pedido.isDone)
                {
                    carregando = true;
                    continue;
                }
                clips[i] = pedido.asset as AudioClip;
                pending[i] = null;
                if (i == 0) wind.clip = clips[i];
                if (i == 1) streets.clip = clips[i];
            }
            if (!carregando)
                pending = null;
        }

        internal static Vector3 ZonasDaRua(Vector3 ponto) => ZonasDaRua(ponto, AguaMaisProxima(ponto));

        private static Vector3 ZonasDaRua(Vector3 ponto, Vector3 agua)
        {
            float cais = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(5f, 35f, Vector3.Distance(ponto, agua)));
            float praca = Mathf.Max(PesoDaZona(ponto, CostaBanda.Locais[1], 10f, 29f),
                PesoDaZona(ponto, CostaInteriorPlan.Cafe, 9f, 23f));
            float mirante = PesoDaZona(ponto, (CostaCity.ParkGate + CostaCity.ParkWheel) * .5f, 14f, 37f);
            return new Vector3(cais, praca, mirante) / Mathf.Max(1f, cais + praca + mirante);
        }

        private static float PesoDaZona(Vector3 ponto, Vector3 centro, float perto, float longe)
        {
            Vector2 distancia = new(ponto.x - centro.x, ponto.z - centro.z);
            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(perto, longe, distancia.magnitude)) *
                (1 - Mathf.InverseLerp(4f, 15f, Mathf.Abs(ponto.y - centro.y)));
        }

        internal static Vector3 AguaMaisProxima(Vector3 ponto)
        {
            // Authored shore segments, not a city-wide radius or a moving emitter at the camera.
            Vector3 agua = new(25.45f, -.49f, Mathf.Clamp(ponto.z, -19f, 20f));
            float distancia = (agua - ponto).sqrMagnitude;
            Considerar(new(78.5f, -.49f, Mathf.Clamp(ponto.z, 22f, CostaArquipelago.SulDaMarina - .5f)));
            Considerar(new(78.5f, -.49f, Mathf.Clamp(ponto.z, CostaArquipelago.NorteDaMarina + .5f, 168f)));
            Considerar(new(50.70f, -.49f, Mathf.Clamp(ponto.z, 268f, 298f)));
            // Respeitar os recortes dos areais e não posicionar o som por
            // baixo da areia, da ponte da ilha ou do píer da marina.
            float anterior = CostaCity.Areais[0].yMax;
            Horizontal(anterior - .28f, 25.28f, CostaCity.Areais[0].xMin - .28f);
            foreach (Rect areia in CostaCity.Areais)
            {
                Horizontal(areia.yMin - .28f, areia.xMin + .28f, areia.xMax - .28f);
                float lado = anterior > areia.yMin ? -.28f : .28f;
                Vertical(areia.xMin + lado, Mathf.Min(anterior, areia.yMin), Mathf.Max(anterior, areia.yMin) - .28f);
                anterior = areia.yMin;
            }
            Rect ultima = CostaCity.Areais[CostaCity.Areais.Length-1];
            Vertical(ultima.xMax + .28f, ultima.yMin, ultima.yMax - .28f);
            Horizontal(ultima.yMax - .28f, ultima.xMax + .28f, 78f);
            Rect ilha = CostaArquipelago.Ilha, ponte = CostaArquipelago.Passarela, cais = CostaArquipelago.PierDaMarina;
            Horizontal(ilha.yMin - .5f, ilha.xMin, ilha.xMax);
            Horizontal(ilha.yMax + .5f, ilha.xMin, ilha.xMax);
            Vertical(ilha.xMax + .5f, ilha.yMin, ilha.yMax);
            Vertical(ilha.xMin - .5f, ilha.yMin, ponte.yMin - .5f);
            Vertical(ilha.xMin - .5f, ponte.yMax + .5f, ilha.yMax);
            Horizontal(ponte.yMin - .5f, ponte.xMin, ilha.xMin - .5f);
            Horizontal(ponte.yMax + .5f, ponte.xMin, ilha.xMin - .5f);
            Vertical(ponte.xMin - .5f, ponte.yMin, ponte.yMax);
            Horizontal(cais.yMin - .5f, 78f, cais.xMax);
            Horizontal(cais.yMax + .5f, 78f, cais.xMax);
            Vertical(cais.xMax + .5f, cais.yMin, cais.yMax);
            return agua;

            void Horizontal(float z, float min, float max) => Considerar(new(Mathf.Clamp(ponto.x, min, max), -.49f, z));
            void Vertical(float x, float min, float max) => Considerar(new(x, -.49f, Mathf.Clamp(ponto.z, min, max)));
            void Considerar(Vector3 candidata)
            {
                float d = (candidata - ponto).sqrMagnitude;
                if (d >= distancia) return;
                distancia = d;
                agua = candidata;
            }
        }

        private void AtualizarConversa(Vector3 jogador, bool ativa, float noite, float agora, float blend)
        {
            if (conversa.Playing)
            {
                if (pessoaDaConversa == null || !pessoaDaConversa.gameObject.activeInHierarchy ||
                    !ReferenceEquals(donoDaConversa, null) && (donoDaConversa == null ||
                        !donoDaConversa.Alive || donoDaConversa.RevisaoDoCorpo != revisaoDaConversa))
                {
                    PararConversaDaRua();
                    return;
                }
                pontoDaConversa = pessoaDaConversa.position + Vector3.up * 1.56f;
                ativa &= (pontoDaConversa - jogador).sqrMagnitude < 23f * 23f;
                falaDaRua = Mathf.Lerp(falaDaRua, ativa ? ganhoDaConversa * CostaAudioMix.GanhoLocalDoAmbiente : 0f, blend);
                if (!ativa && falaDaRua < .004f)
                {
                    PararConversaDaRua();
                    return;
                }
                conversa.Move(pontoDaConversa, falaDaRua, tomDaConversa);
                conversa.Update(space, blend, .21f);
                return;
            }
            if (!ativa || agora < conversationAt)
                return;

            Transform pessoa = PessoaNaRua(jogador);
            conversationAt = agora + (pessoa == null ? 2.4f : Mathf.Lerp(Between(10f, 16f), Between(6.7f, 10.3f), bairros.y));
            if (pessoa == null)
                return;
            // A consulta do componente só acontece ao escolher uma nova fala.
            var dono = pessoa.GetComponent<CostaNpcReactions>();
            if (dono != null && !dono.Alive)
                return;
            int clip = random.Next(3);
            if (clip == lastConversation)
                clip = (clip + 1) % 3;
            AudioClip audio = clips[5 + clip];
            tomDaConversa = Between(.96f, 1.04f);
            if (!CostaAudioMix.TentarConversa(clip+1, audio, tomDaConversa))
                return;
            lastConversation = clip;
            pessoaDaConversa = pessoa;
            donoDaConversa = dono;
            revisaoDaConversa = dono != null ? dono.RevisaoDoCorpo : 0;
            pontoDaConversa = pessoa.position + Vector3.up * 1.56f;
            ganhoDaConversa = Mathf.Lerp(.17f, .30f, bairros.y) * Mathf.Lerp(1f, .64f, noite);
            falaDaRua = 0f;
            conversa.Play(audio, pontoDaConversa, 0f, 2.3f, 22f, 147, tomDaConversa, false, space,
                CostaAudioMix.Canal.Ambiente);
        }

        private void PararConversaDaRua()
        {
            conversa.Stop();
            pessoaDaConversa = null;
            donoDaConversa = null;
            falaDaRua = 0f;
        }

        private float tomDaConversa;

        private Transform PessoaNaRua(Vector3 jogador)
        {
            if (bairros.y < .35f)
                return venues.NearestSpeaker(jogador);
            Transform maisPerto = null;
            float melhor = 16f * 16f;
            foreach (CostaNpcReactions pessoa in CostaNpcReactions.Active)
            {
                if (pessoa == null || !pessoa.Alive || !pessoa.gameObject.activeInHierarchy)
                    continue;
                float distancia = (pessoa.transform.position - jogador).sqrMagnitude;
                if (distancia > 2.5f * 2.5f && distancia < melhor)
                {
                    maisPerto = pessoa.transform;
                    melhor = distancia;
                }
            }
            return maisPerto ?? venues.NearestSpeaker(jogador);
        }

        internal static float CityDensity(Vector3 player)
        {
            // Blend across the actual street grid and district edges. A point in
            // open water at the same latitude should not sound like downtown.
            var downtown = new Rect(-146f, 33f, 201f, 111f);
            float density = .20f + .80f * PesoRetangulo(player, downtown, 27f);
            for (int i = 0; i < CostaCity.Districts.Length; i++)
            {
                var area = CostaCity.Districts[i].Area;
                var streets = Rect.MinMaxRect(area.xMin + 12f, area.yMin + 12f, area.xMax - 12f, area.yMax - 12f);
                float local = i switch { 0 => .73f, 1 => .61f, _ => .87f };
                density = Mathf.Max(density, .20f + (local - .20f) * PesoRetangulo(player, streets, 31f));
            }
            return density;
        }

        private static float PesoRetangulo(Vector3 player, Rect area, float transicao)
        {
            float x = Mathf.Clamp(player.x, area.xMin, area.xMax);
            float z = Mathf.Clamp(player.z, area.yMin, area.yMax);
            float distance = new Vector2(player.x - x, player.z - z).magnitude;
            return Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(0f, transicao, distance));
        }

        // Duas ou quatro vozes. Uma leitura de posição por candidato, não
        // uma por voz. Em empate preserve a ordem do trânsito e depois das vagas.
        private void SelecionarMotores(CostaVehicle[] vehicles, CostaVehicle localCar, Vector3 listenerPos)
        {
            if (vehicles == null) return;
            int fim = selected.Length - 1;
            foreach (CostaVehicle item in vehicles)
            {
                if (item == null || item == localCar || vehicles == parked && Mathf.Abs(item.Speed) < .32f ||
                    item.Root == null || !item.Root.gameObject.activeInHierarchy)
                    continue;
                float separation = (listenerPos - item.Root.position).sqrMagnitude;
                if (!(separation < distancias[fim]) || System.Array.IndexOf(selected, item) >= 0)
                    continue;
                int slot = fim;
                while (slot > 0 && separation < distancias[slot - 1])
                {
                    selected[slot] = selected[slot - 1];
                    distancias[slot] = distancias[slot - 1];
                    --slot;
                }
                selected[slot] = item;
                distancias[slot] = separation;
            }
        }

        private void PickMotors(CostaVehicle localCar, bool active, bool ouvirFila)
        {
            System.Array.Clear(selected, 0, selected.Length);
            if (active)
            {
                Vector3 listenerPos = space.Listener;
                for (int i = 0; i < distancias.Length; ++i) distancias[i] = 44f * 44f;
                SelecionarMotores(traffic, localCar, listenerPos);
                if (ouvirFila && Time.unscaledTime >= buzinaEm)
                {
                    buzinaEm = Time.unscaledTime + 2f;
                    // Somente trânsito parado em fila. Não atribuir a buzina
                    // a vagas, ao condutor local nem a uma rua sem carros.
                    for (int j = 1; j < selected.Length; j++)
                    {
                        CostaVehicle a = selected[j-1], b = selected[j];
                        if (a == null || b == null || distancias[j] > 26f*26f ||
                            Mathf.Abs(a.Speed) > .9f || Mathf.Abs(b.Speed) > .9f) continue;
                        Vector3 posB = b.Root.position, posA = a.Root.position;
                        Vector3 fila = posB - posA;
                        float separacao = fila.sqrMagnitude;
                        if (separacao > 10f*10f || separacao < 3f*3f) continue;
                        Vector3 frente = a.Root.forward;
                        if (Vector3.Dot(frente, b.Root.forward) < .8f) continue;
                        float alinhamento = Vector3.Dot(fila.normalized, frente);
                        if (Mathf.Abs(alinhamento) < .83f) continue;
                        effects.PlayAt(CostaEffects.Cue.Buzina, alinhamento > 0 ? posA : posB, .23f);
                        avisoDeBatidaEm = Time.unscaledTime + 8f;
                        buzinaEm = Time.unscaledTime + Between(12f, 24f);
                        break;
                    }
                }
                SelecionarMotores(parked, localCar, listenerPos);
            }

            foreach (Motor motor in motors)
            {
                int match = motor.Vehicle == null ? -1 : System.Array.IndexOf(selected, motor.Vehicle);
                motor.Desired = match >= 0 ? motor.Vehicle : null;
                if (match >= 0)
                    selected[match] = null;
            }
            foreach (CostaVehicle vehicle in selected)
            {
                if (vehicle == null)
                    continue;
                foreach (Motor motor in motors)
                {
                    if (motor.Desired != null)
                        continue;
                    motor.Desired = vehicle;
                    break;
                }
            }
        }

        private void AtualizarMotores(CostaVehicle localCar, float blend, Vector3 jogador, bool silenciar = false)
        {
            // Posição da câmera apenas para a absorção do ar. Não confundir
            // com a do jogador (efeito de passagem), nem reter entre quadros.
            Vector3? ouvinte = null;
            foreach (Motor motor in motors)
            {
                if (silenciar) motor.Desired = null;
                UpdateMotor(motor, localCar, blend, jogador, ref ouvinte);
            }
        }

        private void UpdateMotor(Motor motor, CostaVehicle localCar, float blend, Vector3 jogador, ref Vector3? ouvinte)
        {
            bool Inativo(CostaVehicle v) => v == localCar || v.Root == null || !v.Root.gameObject.activeInHierarchy;
            // Enquanto a voz segue o mesmo carro, consultar a hierarquia uma só vez.
            bool mesmo = motor.Vehicle == motor.Desired;
            if (!mesmo && motor.Desired != null && Inativo(motor.Desired)) motor.Desired = null;
            if (motor.Vehicle != null && Inativo(motor.Vehicle))
            {
                if (mesmo) motor.Desired = null;
                motor.Voice.Stop();
                motor.Vehicle = null;
                motor.Gain = 0f;
            }
            if (motor.Vehicle == null && motor.Desired == null) return;
            bool keep = mesmo && motor.Vehicle != null;
            motor.Gain = Mathf.Lerp(motor.Gain, keep ? presence * mixDePrioridade *
                (.20f + .04f * bairros.y - .08f * bairros.z) : 0, blend);
            if (!keep && motor.Gain < .004f)
            {
                if (motor.Vehicle != null) motor.Voice.Stop();
                motor.Vehicle = motor.Desired;
                motor.DistanciaAnterior = -1f;
                motor.Gain = 0;
            }
            CostaVehicle car = motor.Vehicle;
            if (car == null)
                return;

            float speed = Mathf.Clamp01(Mathf.Abs(car.Speed) / Mathf.Max(1f, car.TopSpeed * .74f));
            var timbre = CostaSomDeConducao.Passagem(car.VisualStyle, speed);
            Vector3 point = car.Root.TransformPoint(new Vector3(0f, .61f, timbre.Posicao));
            float distancia = keep ? Vector3.Distance(point, jogador) : -1f;
            float passagem = keep ? EfeitoDePassagem(motor.DistanciaAnterior, distancia, Time.unscaledDeltaTime) : 1f;
            motor.DistanciaAnterior = distancia;
            float rotacao = timbre.Tom * passagem;
            float gain = motor.Gain * timbre.Ganho;
            int escape = car.NivelDeEscape;
            if (escape > 0)
            {
                var afinacao = CostaSomDeConducao.PerfilDoEscape(escape);
                rotacao *= 1f + (afinacao.Tom - .92f) * .55f;
                gain *= 1f + (afinacao.Presenca - 1f) * .29f * speed;
            }
            motor.Pitch = Mathf.Lerp(motor.Pitch, rotacao, blend);
            bool tocando=motor.Voice.Playing;
            if (keep && !tocando)
            {
                AudioClip clip = AmostraDeMotor(car);
                if (clip != null)
                {
                    // A gravação pode chegar depois da seleção de tráfego:
                    // só abrir o ganho depois que a voz realmente começar.
                    motor.Gain = gain = 0f;
                    motor.Voice.Play(clip, point, 0f, 3.5f, 45, 144, motor.Pitch, true, space,
                        CostaAudioMix.Canal.Veiculos);
                    // Só a tentativa de abrir uma voz pode alterar o estado
                    // durante este trecho. Releia após Play, inclusive se falhar.
                    tocando=motor.Voice.Playing;
                }
            }
            if (tocando)
            {
                ouvinte ??= space.Listener;
                float distanciaDoAr=keep&&ouvinte.Value.Equals(jogador)?distancia:Vector3.Distance(point,ouvinte.Value);
                motor.Voice.AtenuarPeloAr(Mathf.InverseLerp(8f, 45f, distanciaDoAr) * .72f);
                motor.Voice.Move(point, gain, motor.Pitch);
                motor.Voice.AtualizarAtiva(space, blend, .18f,Time.unscaledTime);
            }
        }

        internal void PararSireneDaRua()
        {
            incidentUntil = 0f;
            sirenGain = 0f;
            PararSirene();
        }

        private void PararSirene()
        {
            if (!sireneSolicitada) return;
            siren.Stop();
            sireneSolicitada = false;
        }

        private void UpdateSiren(Vector3 player, float density, int heat, Vector3? officer, float blend, float now)
        {
            if (heat == 0 && presence > .6f && now >= sirenAt)
            {
                sirenAt = now + Between(28, 65);
                if (density > .42f)
                {
                    incident = OnRoad(player, Between(56, 84) * (random.Next(2) == 0 ? -1 : 1));
                    incidentUntil = now + Between(4.5f, 8.7f);
                }
            }
            bool alarm = heat > 0 || now < incidentUntil;
            float volume = heat > 0 ? .15f + Mathf.Clamp(heat, 1, 5) * .024f : .130f;
            // Asymmetric fades retain a tail when the real officer is replaced by a distant cue.
            float sirenFade = 1f - Mathf.Exp(-(alarm ? 3.8f : 1.75f) * Mathf.Min(.1f, Time.unscaledDeltaTime));
            float alarme = alarm && CostaAudioMix.AmbienteAudivel ? presence * volume * CostaAudioMix.GanhoLocalDoAmbiente : 0f;
            sirenGain = Mathf.Lerp(sirenGain, alarme, sirenFade);
            if ((sirenGain <= .003f && alarme <= .003f) || clips[4] == null ||
                clips[4].loadState != AudioDataLoadState.Loaded)
            {
                PararSirene();
                return;
            }
            Vector3 point = !alarm ? siren.Position : heat > 0 ? officer ?? OnRoad(player, player.z > CostaCity.HighwayStart ? 46 : 35) : incident;
            if (!siren.Playing)
            {
                sirenGain = 0f;
                siren.Play(clips[4], point, 0f, 9, 178, 96, 1, true, space,
                    CostaAudioMix.Canal.Ambiente);
                sireneSolicitada = true;
            }
            else
                point = Vector3.Lerp(siren.Position, point, blend * .72f);
            float distance = Vector3.Distance(player, point);
            siren.AtenuarPeloAr(Mathf.SmoothStep(0f, .87f, Mathf.InverseLerp(12f, 166f, distance)));
            siren.Move(point, sirenGain, 1f);
            siren.Update(space, blend, .16f);
        }

        private static Vector3 OnRoad(Vector3 player, float ahead)
        {
            float z = Mathf.Clamp(player.z + ahead, -15, CostaCity.HighwayEnd - 3);
            if (z >= CostaCity.HighwayStart)
                return new Vector3(CostaCity.HighwayX - 2, 1.27f, z);
            float x = CostaCity.Avenues[0];
            foreach (float avenue in CostaCity.Avenues)
                if (Mathf.Abs(avenue - player.x) < Mathf.Abs(x - player.x))
                    x = avenue;
            return new Vector3(x - 2, 1.27f, z);
        }

        private void AfinarVento(float alvo, float blend)
        {
            if (alvo == ventoDeRodagem) return;
            ventoDeRodagem = Mathf.Lerp(ventoDeRodagem, alvo, blend);
            if (Mathf.Abs(ventoDeRodagem - alvo) < .0005f)
                ventoDeRodagem = alvo;
            wind.pitch = 1f + ventoDeRodagem * .225f;
        }

        private static void MixBed(AudioSource source, float level, float blend) =>
            MixBed(source, source.clip, level, blend);

        private static void MixBed(AudioSource source, AudioClip clip, float level, float blend)
        {
            if (clip == null || clip.loadState != AudioDataLoadState.Loaded)
                return;
            if (!source.isPlaying)
            {
                if (level > .003f)
                {
                    source.volume = 0f;
                    source.Play();
                }
                return;
            }
            float anterior = source.volume;
            float novo = Mathf.Lerp(anterior, level, blend);
            if (novo <= .002f && level <= .002f)
            {
                source.volume = 0f;
                source.Stop();
            }
            else if (Mathf.Abs(anterior - novo) > .000025f) source.volume = novo;
        }

        internal void Silenciar(bool imediato = false)
        {
            float blend = imediato ? 1f : 1f - Mathf.Exp(-12f * Mathf.Min(.10f, Time.unscaledDeltaTime));
            presence = Mathf.Lerp(presence, 0f, blend);
            AfinarVento(0f, blend);
            if (imediato)
            {
                // Uma fonte pausada também responde isPlaying=false.
                // Stop descarta a reprodução anterior em vez de retomá-la.
                PararCamada(wind);
                PararCamada(streets);
                PararCamada(chuvaNaRua);
                for (int i=0; i<estadoDosFiltros.Length; i++) estadoDosFiltros[i].Invalidar();
                estadoDaChuva.Invalidar();
                zonaCalculada = false;
            }
            else
            {
                MixBed(wind, 0f, blend);
                MixBed(streets, 0f, blend);
                MixBed(chuvaNaRua, 0f, blend);
            }
            paisagem.Silenciar(blend);
            proximaAmostraDaZona = 0f;
            if (imediato) PararConversaDaRua();
            else AtualizarConversa(Vector3.zero, false, 0f, Time.unscaledTime, blend);
            SilenciarSirene(blend);
            AtualizarMotores(null, blend, default, silenciar: true);
        }

        private static void PararCamada(AudioSource source)
        {
            if (source == null) return;
            source.Stop();
            source.volume = 0f;
        }

        private void SilenciarSirene(float blend)
        {
            sirenGain = Mathf.Lerp(sirenGain, 0f, blend);
            if (sirenGain < .003f || !sireneSolicitada)
            {
                sirenGain = 0f;
                PararSirene();
                return;
            }
            siren.Move(siren.Position, sirenGain, 1f);
            siren.Update(space, blend, .16f);
        }

        private void AtualizarChuva(float chuva, float abrigo, bool cabine, float presenca, float blend)
        {
            AudioClip clip = PrepararChuva(chuva, presenca);
            if (clip == null) return;
            float nivel = NivelDeChuva(chuva, abrigo, cabine, space.Enclosure);
            float corte = Mathf.Lerp(15200f, cabine ? 1250f : 3200f, abrigo);
            corte = Mathf.Lerp(corte, 1550f, space.Enclosure);
            bool ativo = chuvaNaRua.isPlaying || nivel * presenca > .003f;
            if (!estadoDaChuva.Valido) estadoDaChuva.Ler(filtroDaChuva.cutoffFrequency, filtroDaChuva.enabled);
            int mudancas = estadoDaChuva.Chuva(ativo, corte, blend);
            if ((mudancas & 1) != 0) filtroDaChuva.cutoffFrequency = estadoDaChuva.Corte;
            if ((mudancas & 2) != 0) filtroDaChuva.enabled = estadoDaChuva.Ligado;
            MixBed(chuvaNaRua, clip, presenca * nivel, blend);
        }

        internal static float NivelDeChuva(float chuva, float abrigo, bool cabine, float dentro)
        {
            float cobertura = Mathf.Lerp(.56f, cabine ? .51f : .38f, abrigo);
            return Mathf.Clamp01(chuva) * Mathf.Lerp(cobertura, .16f, dentro);
        }

        private CostaSinteseChuva sintese;
        private AudioClip chuvaEmPreparo;
        private float tentarChuvaEm;

        // AudioClip pertence ao thread principal. Não entregue áudio parcial
        // ao mixer nem crie um clipe novo a cada quadro se o dispositivo falhar.
        private AudioClip PrepararChuva(float chuva, float presenca)
        {
            // Compartilhar a leitura só neste quadro. No seguinte a fonte
            // pode ter perdido o clipe e precisa voltar a preparar o áudio.
            AudioClip clip = chuvaNaRua.clip;
            if (clip != null || Time.unscaledTime < tentarChuvaEm)
                return clip;
            if (chuvaEmPreparo == null)
            {
                if (chuva <= .001f || presenca <= .02f)
                    return null;
                chuvaEmPreparo = AudioClip.Create("Chuva e gotas no teto", CostaSinteseChuva.Duracao,
                    1, CostaSinteseChuva.Taxa, false);
                if (chuvaEmPreparo == null)
                {
                    tentarChuvaEm = Time.unscaledTime + 5f;
                    return null;
                }
                sintese = new CostaSinteseChuva();
            }
            if (sintese != null)
            {
                float[] bloco = sintese.Avancar(out int destino);
                if (!chuvaEmPreparo.SetData(bloco, destino))
                {
                    Object.Destroy(chuvaEmPreparo);
                    chuvaEmPreparo = null;
                    sintese = null;
                    tentarChuvaEm = Time.unscaledTime + 5f;
                    return null;
                }
                if (!sintese.Pronta) return null;
                sintese = null;
            }
            if (chuva > .035f && presenca > .02f)
            {
                chuvaNaRua.clip = chuvaEmPreparo;
                chuvaEmPreparo = null;
                return chuvaNaRua.clip;
            }
            return null;
        }

        private float Between(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        internal void Release()
        {
            if (chuvaEmPreparo != null) Object.Destroy(chuvaEmPreparo);
            chuvaEmPreparo = null;
            sintese = null;
            paisagem.Release();
            Object.Destroy(chuvaNaRua.clip);
            Object.Destroy(root.gameObject);
        }
    }
}
