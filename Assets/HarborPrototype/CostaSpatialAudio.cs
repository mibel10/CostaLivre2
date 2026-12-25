using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaSpatialAudio
    {
        internal sealed class Voice
        {
            private readonly Transform emissor;
            private readonly AudioSource source;
            private readonly AudioLowPassFilter filter;
            // Só esta voz configura o filtro e o pitch deste host. Não guardar
            // position ou isPlaying: o pai pode mover e a reprodução pode parar.
            private bool filtroAtivo;
            private float tomAplicado = float.NaN;
            private float obstruction;
            private float targetObstruction;
            private float volume;
            private bool orcamentoDeFundo;
            private float sampleAt;
            private float absorcaoDoAr;
            private float tetoDeOclusao = 1f;
            private float appliedVolume = -1f;
            private float appliedCutoff = -1f;
            private float envioAplicado = .36f;
            private static readonly AnimationCurve CurvaDaSirene = new(
                new Keyframe(0f, 1f), new Keyframe(.06f, 1f), new Keyframe(.25f, .62f),
                new Keyframe(.56f, .26f), new Keyframe(.82f, .10f), new Keyframe(1f, 0f));

            internal Voice(Transform root, string name)
            {
                var host = new GameObject(name);
                emissor = host.transform;
                emissor.SetParent(root, false);
                source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.dopplerLevel = 0;
                source.reverbZoneMix = .36f;
                filter = host.AddComponent<AudioLowPassFilter>();
                filter.cutoffFrequency = 22000;
                filter.lowpassResonanceQ = 1;
                filter.enabled = false;
            }

            internal bool Playing => source.isPlaying;
            internal int Priority => source.priority;
            internal Vector3 Position => emissor.position;
            internal float Relevancia(Vector3 listener) => CostaSpatialAudio.Relevancia(volume, Position, listener,
                source.minDistance, source.maxDistance);
            internal void Stop() => source.Stop();

            internal void Play(AudioClip clip, Vector3 point, float gain, float near, float far, int priority,
                float pitch, bool loop, CostaSpatialAudio audio, CostaAudioMix.Canal canal)
            {
                source.Stop();
                emissor.position = point;
                source.clip = clip;
                source.loop = loop;
                source.pitch = tomAplicado = pitch;
                source.priority = priority;
                source.reverbZoneMix = envioAplicado = canal is CostaAudioMix.Canal.Dialogo or CostaAudioMix.Canal.Interface
                    ? 0f : priority <= 98 || loop ? .18f : .42f;
                source.minDistance = near;
                source.maxDistance = far;
                CostaAudioMix.Roteiar(source, canal);
                volume = gain;
                // Não herdar a absorção do ar do ciclo anterior desta voz.
                absorcaoDoAr = 0f;
                // Detalhes ambientais não competem com avisos e passos pelo
                // orçamento de oclusão dos efeitos imediatos.
                orcamentoDeFundo = loop || (canal == CostaAudioMix.Canal.Ambiente && priority >= 160);
                float? inicial = audio.Obstruction(point, far, orcamentoDeFundo);
                obstruction = targetObstruction = inicial ?? 0f;
                sampleAt = Time.unscaledTime + (inicial.HasValue ? .095f : .03f);
                Apply();
                source.Play();
            }

            // O ponto representa uma frente de água extensa. Uma mureta
            // interceptando o raio central não deve silenciar toda a margem.
            // A transmissão de sala/cabine continua sendo aplicada à parte.
            internal void ConfigurarMargem(bool mar)
            {
                source.spread = mar ? 82f : 19f;
                tetoDeOclusao = mar ? .50f : 1f;
            }

            internal void UsarCurvaDaSirene()
            {
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, CurvaDaSirene);
                source.rolloffMode = AudioRolloffMode.Custom;
                source.spread = 14f;
            }

            // Altera só o envio desta voz. Nunca o volume do canal, a zona
            // do ouvinte ou outras fontes. Play redefine o envio no reuso.
            internal void EnviarParaSala(float valor)
            {
                if (Mathf.Abs(valor - envioAplicado) < .005f && !(valor == .18f && envioAplicado != .18f))
                    return;
                source.reverbZoneMix = envioAplicado = valor;
            }

            internal void AtenuarPeloAr(float valor) => absorcaoDoAr = Mathf.Clamp01(valor);

            internal void Move(Vector3 point, float gain, float pitch)
            {
                emissor.position = point;
                volume = gain;
                if (pitch != tomAplicado)
                    source.pitch = tomAplicado = pitch;
            }

            internal void Update(CostaSpatialAudio audio, float blend, float interval)
            {
                if (Playing)
                    AtualizarAtiva(audio, blend, interval, Time.unscaledTime);
            }

            internal void AtualizarAtiva(CostaSpatialAudio audio, float blend, float interval, float now)
            {
                if (now >= sampleAt)
                {
                    float? amostra = audio.Obstruction(Position, source.maxDistance, orcamentoDeFundo);
                    if (amostra.HasValue)
                        targetObstruction = amostra.Value;
                    sampleAt = now + (amostra.HasValue ? interval : .03f);
                }
                obstruction = Mathf.Lerp(obstruction, targetObstruction, blend);
                Apply();
            }

            private void Apply()
            {
                float perda = Mathf.Min(tetoDeOclusao, obstruction);
                float targetVolume = volume * Mathf.Lerp(1f, .32f, perda);
                // Keep fades smooth but avoid resending native audio properties
                // each frame once a voice has stopped changing.
                if (Mathf.Abs(appliedVolume - targetVolume) >= .0005f ||
                    targetVolume == 0f && appliedVolume != 0f)
                {
                    source.volume = targetVolume;
                    appliedVolume = targetVolume;
                }
                bool obstructed = perda > .015f || absorcaoDoAr > .025f;
                if (filtroAtivo != obstructed)
                    filter.enabled = filtroAtivo = obstructed;
                if (obstructed)
                {
                    float cutoff = Mathf.Min(Mathf.Lerp(18000, 790, Mathf.Sqrt(perda)),
                        Mathf.Lerp(19000, 2350, absorcaoDoAr));
                    if (Mathf.Abs(appliedCutoff - cutoff) >= 3f)
                    {
                        filter.cutoffFrequency = cutoff;
                        appliedCutoff = cutoff;
                    }
                }
            }
        }

        private readonly Voice[] transients;
        private int rodadaDeAmostras;
        private int reverbRoomAplicado = int.MinValue;
        private float reverbDecayAplicado = float.NegativeInfinity;
        private readonly Transform root;
        private readonly Transform listener;
        private readonly AudioReverbZone reverb;
        private readonly CostaAcousticScene scene;
        private readonly CostaWorldDamage surfaces;
        private int next;
        private float enclosure;
        private float exterior = 1f, decay = .32f;
        private CostaAcousticScene.RespostaDaSala targetRoom;
        private Vector3 ouvido, ultimaSondagem;
        private bool noMundo;
        private bool orcamentoReduzido;
        private float roomSampleAt;
        private int quadroRaios = -1;
        private int raiosEfeitos, raiosContinuos;

        internal CostaSpatialAudio(Transform parent, Transform listener, CostaAcousticScene scene, CostaWorldDamage surfaces)
        {
            this.listener = listener;
            this.scene = scene;
            this.surfaces = surfaces;
            orcamentoReduzido = Application.isMobilePlatform;
            root = new GameObject("World sound").transform;
            root.SetParent(parent, false);
            reverb = new GameObject("Acoustic room").AddComponent<AudioReverbZone>();
            reverb.transform.SetParent(root, false);
            reverb.minDistance = .5f;
            reverb.maxDistance = 2f;
            reverb.reverbPreset = AudioReverbPreset.User;
            reverb.room = -10000;
            reverb.roomHF = -1380;
            reverb.decayHFRatio = .63f;
            reverb.reflections = -1180;
            reverb.reflectionsDelay = .012f;
            reverb.reverb = -420;
            reverb.reverbDelay = .023f;
            reverb.diffusion = 91;
            reverb.enabled = false;

            transients = new Voice[Application.isMobilePlatform ? 10 : 16];
            for (int i = 0; i < transients.Length; i++)
                transients[i] = LoopVoice("Spatial effect " + (i + 1));
        }

        internal float Enclosure => enclosure;
        internal void DefinirOrcamentoReduzido(bool reduzido) =>
            orcamentoReduzido = Application.isMobilePlatform || reduzido;
        internal CostaAcousticScene Cena => scene;
        internal Vector3? Goteira => targetRoom.Goteira;
        internal float TransmissaoExterior => exterior;
        internal Vector3 Listener => listener.position;
        internal bool TryGetListener(out Vector3 position)
        {
            bool existe = listener != null;
            position = existe ? listener.position : default;
            return existe;
        }
        internal Voice LoopVoice(string name) => new(root, name);

        internal void Play(AudioClip clip, Vector3 point, float gain, float near, float far, int priority,
            float pitch = 1, CostaAudioMix.Canal canal = CostaAudioMix.Canal.Efeitos)
        {
            if (clip == null || clip.loadState != AudioDataLoadState.Loaded || gain <= 0 ||
                !TryGetListener(out Vector3 listenerPosition) || (point - listenerPosition).sqrMagnitude >= far * far)
                return;

            int slot = EscolherVoz(listenerPosition, priority, gain, point, near, far);
            if (slot < 0) return;
            transients[slot].Play(clip, point, gain, near, far, priority, pitch, false, this, canal);
            next = (slot + 1) % transients.Length;
        }

        private int EscolherVoz(Vector3 listenerPosition, int priority, float gain, Vector3 point, float near, float far)
        {
            // Uma vaga sempre vence. Só consultar propriedades nativas de
            // prioridade/alcance e medir distâncias com todas as vozes ocupadas.
            int index = next;
            for (int i = 0; i < transients.Length; i++)
            {
                if (!transients[index].Playing) return index;
                if (++index == transients.Length) index = 0;
            }

            int slot = next;
            index = next;
            int lowestPriority = -1;
            float lowestRelevance = 0f;
            bool relevanceKnown = false;
            for (int i = 0; i < transients.Length; i++)
            {
                Voice candidate = transients[index];
                int voicePriority = candidate.Priority;
                if (voicePriority > lowestPriority)
                {
                    slot = index;
                    lowestPriority = voicePriority;
                    relevanceKnown = false;
                }
                // Uma voz mais importante nunca será substituída pela nova.
                // Se surgir um lote menos prioritário, o desempate recomeça nele.
                else if (voicePriority == lowestPriority && priority <= lowestPriority)
                {
                    if (!relevanceKnown)
                    {
                        lowestRelevance = transients[slot].Relevancia(listenerPosition);
                        relevanceKnown = true;
                    }
                    float relevance = candidate.Relevancia(listenerPosition);
                    if (relevance < lowestRelevance)
                    {
                        slot = index;
                        lowestRelevance = relevance;
                    }
                }
                if (++index == transients.Length) index = 0;
            }
            if (lowestPriority >= 0 && (priority > lowestPriority ||
                priority == lowestPriority && Relevancia(gain, point, listenerPosition, near, far) <=
                    (relevanceKnown ? lowestRelevance : transients[slot].Relevancia(listenerPosition))))
                return -1;
            return slot;
        }

        private static float Relevancia(float gain, Vector3 point, Vector3 listener, float near, float far)
            => gain * (1f - Mathf.InverseLerp(near, far, Vector3.Distance(point, listener)));

        internal void Update(bool inWorld, Vector3 ouvidoDoJogador)
        {
            ouvido = ouvidoDoJogador;
            if (noMundo != inWorld || (ouvido - ultimaSondagem).sqrMagnitude > 12f * 12f)
                roomSampleAt = 0f;
            noMundo = inWorld;
            float dt = Mathf.Min(.10f, Time.unscaledDeltaTime);
            float agora = Time.unscaledTime;
            if (agora >= roomSampleAt)
            {
                ultimaSondagem = ouvido;
                targetRoom = inWorld ? scene.AmostrarSala(ouvido, surfaces) : new(0f, 1f, .32f);
                roomSampleAt = agora + (orcamentoReduzido ? .18f : .12f);
            }
            float fadeDaSala = 1 - Mathf.Exp(-5.5f * dt);
            enclosure = Mathf.Lerp(enclosure, targetRoom.Enclosure, fadeDaSala);
            exterior = Mathf.Lerp(exterior, targetRoom.Exterior, fadeDaSala);
            decay = Mathf.Lerp(decay, targetRoom.Decay, fadeDaSala);
            bool reverbAtivo = reverb.enabled;
            bool reverberant = enclosure > (reverbAtivo ? .022f : .055f);
            if (reverbAtivo != reverberant)
                reverb.enabled = reverberant;
            if (reverberant)
            {
                Vector3 listener = Listener;
                Transform zona = reverb.transform;
                if ((zona.position - listener).sqrMagnitude > .0001f)
                    zona.position = listener;
                int room = Mathf.RoundToInt(Mathf.Lerp(-8500f, -1550f, enclosure));
                if (room != reverbRoomAplicado) reverb.room = reverbRoomAplicado = room;
                if (Mathf.Abs(decay - reverbDecayAplicado) >= .005f) reverb.decayTime = reverbDecayAplicado = decay;
            }
            float intervalo = orcamentoReduzido ? .20f : .13f;
            // Não guardar a lista entre quadros: o sistema pode pausar e
            // retomar uma voz. Calcular o peso uma só vez, se houver som.
            float blend = 0f;
            bool pesoCalculado = false;
            int indice = rodadaDeAmostras;
            for (int i = 0; i < transients.Length; i++)
            {
                Voice voz = transients[indice];
                if (++indice == transients.Length) indice = 0;
                if (!voz.Playing) continue;
                if (!pesoCalculado)
                {
                    blend = 1 - Mathf.Exp(-11 * dt);
                    pesoCalculado = true;
                }
                voz.AtualizarAtiva(this, blend, intervalo, agora);
            }
            if (++rodadaDeAmostras == transients.Length) rodadaDeAmostras = 0;
        }

        private float? Obstruction(Vector3 point, float far, bool loop)
        {
            Vector3 delta = (noMundo ? ouvido : Listener) - point;
            float length = delta.magnitude;
            if (length < .45f || length >= far)
                return 0;
            if (!ConsumirRaios(loop, 1))
                return null;
            Vector3 direction = delta / length;
            float center = TransmissionLoss(point, direction, length);
            if (center == 0 || orcamentoReduzido || length > 18f || !ConsumirRaios(loop, 2))
                return center;
            Vector3 side = Vector3.Cross(direction, Vector3.up) * .23f;
            float left = TransmissionLoss(point - side, direction, length);
            float right = TransmissionLoss(point + side, direction, length);
            return .62f * center + .19f * (left + right);
        }

        private bool ConsumirRaios(bool loop, int quantidade)
        {
            if (quadroRaios != Time.frameCount)
            {
                quadroRaios = Time.frameCount;
                raiosEfeitos = orcamentoReduzido ? 3 : 8;
                raiosContinuos = orcamentoReduzido ? 2 : 6;
            }
            ref int saldo = ref (loop ? ref raiosContinuos : ref raiosEfeitos);
            if (saldo < quantidade)
                return false;
            saldo -= quantidade;
            return true;
        }

        private float TransmissionLoss(Vector3 start, Vector3 direction, float length)
        {
            if (!Physics.Raycast(start + direction * .13f, direction, out RaycastHit hit, length - .27f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return 0;
            return scene.MaterialDeTransmissao(hit.collider, surfaces) switch
            {
                CostaWorldDamage.Surface.Glass => .46f,
                CostaWorldDamage.Surface.Wood => .69f,
                CostaWorldDamage.Surface.Metal => .94f,
                _ => 1
            };
        }

        internal void Release() => Object.Destroy(root.gameObject);
    }
}
