using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;
using Textura = CostaLivre.CostaSomDeConducao.Textura;
using Resposta = CostaLivre.CostaSomInteracao.Resposta;

namespace CostaLivre
{
    internal sealed class CostaEffects
    {
        internal enum Cue
        {
            Jump = 3, Land, Roll, Lock, DoorOpen, DoorShut, Mount, Brake,
            Equip, PanelOpen, PanelClose, Loot, Sale, Purchase, Alert, Cuffs, Reward, CarEngine, BikeEngine,
            Concrete, MetalHit, Wood, Glass, Earth, Blast, Incoming, Hurt, ReloadOut, ReloadIn, ReloadDone, LiftChime,
            Wasted, Discovery, Thunder, Buzina, Batimento, ValvulaTurbo, RadioMareRecebido, RadioMareErro, Estacionamento, BoatEngine
        }

        internal struct Footfalls
        {
            private CostaPassada passada;
            private int variant;
            internal float Ciclo => passada.Ciclo;

            internal bool Update(CostaEffects effects, Transform character, float meters, bool grounded,
                bool running, bool crouched, float speed) =>
                Update(effects,character,meters,grounded,running,crouched,speed,out _);

            internal bool Update(CostaEffects effects, Transform character, float meters, bool grounded,
                bool running, bool crouched, float speed,out Piso? pisoContato)
            {
                pisoContato=null;
                if (!grounded)
                {
                    passada = default;
                    return false;
                }
                if (!passada.Avancar(meters, speed, running, crouched) || effects == null) return false;
                Vector3 foot = character.position + character.right * (passada.Esquerdo ? -.13f : .13f);
                pisoContato=effects.Step(foot, crouched ? .24f : running ? .54f : .39f, ref variant);
                return true;
            }
        }

        private const int Rate = 22050;
        private const int TotalDeCues = (int)Cue.BoatEngine + 1;
        private readonly AudioClip[] bank = new AudioClip[TotalDeCues];
        private readonly AudioClip[] amostras = new AudioClip[TotalDeCues];
        private readonly bool[] consultouAmostra = new bool[TotalDeCues];
        private float[] tentarSinteseEm;
        private readonly AudioSource[] feedback = new AudioSource[4];
        private readonly CostaSpatialAudio spatialAudio;
        private readonly CostaAcousticScene acousticScene;
        private readonly CostaWorldDamage surfaces;
        private readonly CostaFootstepBank footsteps = new();
        private readonly CostaSpatialAudio.Voice engine;
        private readonly CostaSpatialAudio.Voice exhaust;
        private AudioClip exhaustClip;
        private float exhaustGain, exhaustPitch, exhaustFilter = .52f;
        private AudioClip engineClip;
        private float engineGain;
        private float enginePitch = .75f;
        private CostaVehicle motorEmUso;
        private Transform barcoEmUso;
        private CostaSomDeConducao somDaVia;
        private CostaVehicle rodasEmUso;
        private int rodaSonora, varianteDoPneu;
        private readonly CostaSomInteracao[] interacoes = new CostaSomInteracao[(int)Cue.Buzina + 1];

        internal static int MarchaSonora(float speed, int anterior) => CostaSomDeConducao.SelecionarMarcha(speed, anterior);

        private float nextBrake;
        private int varianteDePouso;
        private readonly CostaImpactParticles particles;
        private float nextPressure;
        private float pressureAt = -10;
        private float hurtAt = -10;
        private float strength;
        private float blastImpulse;
        private Vector3 sourcePoint;
        private Texture2D edgeFade;
        private Texture2D threatArc;
        private readonly CostaAudioVariation variation = new(31849);
        private readonly Texture2D criticalVignette;
        internal float CriticalHealth { get; private set; }

        internal CostaEffects(Transform parent, Transform listener, HarborBlockout art)
        {
            for (int i = 0; i < feedback.Length; i++)
                feedback[i] = NewSource("Gameplay cue " + (i + 1), parent);
            acousticScene = art.Acoustics;
            surfaces = art.Damage;
            spatialAudio = new CostaSpatialAudio(parent, listener, acousticScene, surfaces);
            engine = spatialAudio.LoopVoice("Local vehicle engine");
            if (!Application.isMobilePlatform)
                exhaust = spatialAudio.LoopVoice("Local exhaust perspective");
            particles = new CostaImpactParticles(parent);
            criticalVignette = CostaDeathScreen.CreateVignette("Critical health vignette");
            CostaNpcReactions.BindEffects(this, particles);
            CostaKnockdownProp.AoDerrubarProp += ReagirPropDerrubado;
            Get(Cue.Discovery);
        }

        private CostaJatoHidrante jatoHidrante;
        private Vector3 pontoHidrante;

        private void ReagirPropDerrubado(CostaKnockdownProp.TipoProp tipo, Vector3 ponto, Vector3 normal)
        {
            if (Application.isMobilePlatform) return;
            if (tipo == CostaKnockdownProp.TipoProp.Poste)
            {
                particles.SpawnElectricalSparks(ponto + Vector3.up * .4f);
                PlayAt(Cue.MetalHit, ponto, .45f);
            }
            else if (tipo == CostaKnockdownProp.TipoProp.Hidrante)
            {
                pontoHidrante = ponto;
                jatoHidrante.Romper();
                PlayAt(Cue.Glass, ponto, .42f);
            }
        }

        internal CostaSpatialAudio WorldAudio => spatialAudio;
        internal void DefinirAudioEspacialReduzido(bool reduzido) => spatialAudio?.DefinirOrcamentoReduzido(reduzido);

        internal bool AlertaSonoroAtivo
        {
            get
            {
                foreach (AudioSource fonte in feedback)
                    // O mixer mantém a voz tocando no mudo. Só os avisos
                    // do canal Efeitos usam essa prioridade neste pool.
                    if (fonte.isPlaying && fonte.priority <= 75)
                        return CostaAudioMix.Nivel(CostaAudioMix.Canal.Efeitos) > .0001f;
                return false;
            }
        }

        private int varianteDaAgua;
        internal void OuvirAguaNoCais(Vector3 ponto, float ganho)
        {
            AudioClip respingo = footsteps.Pick(CostaAcousticScene.Floor.Water, ref varianteDaAgua);
            spatialAudio.Play(respingo, ponto, ganho, 2.4f, 20f, 164, .84f, CostaAudioMix.Canal.Ambiente);
        }

        internal void UpdateWorldAudio(bool inWorld, Vector3 ouvido)
        {
            spatialAudio.Update(inWorld, ouvido);
            particles.UpdateFloorMarks();
            if (jatoHidrante.Ativo)
            {
                jatoHidrante.Avancar(Time.unscaledDeltaTime);
                if (jatoHidrante.Ativo)
                    particles.SpawnHydrantJet(pontoHidrante, jatoHidrante.Pressao);
            }
        }

        // A carga do mundo já cede um quadro entre os nove pisos. Distribua
        // estes clipes pequenos ali, não no primeiro engate ou impacto.
        private static readonly Cue[] PreparoDeRua = { Cue.Brake, Cue.Lock, Cue.Wood, Cue.Earth, Cue.Concrete,
            Cue.MetalHit, Cue.Glass, Cue.Purchase, Cue.Sale };

        internal void WarmSteps(int surface)
        {
            footsteps.Warm(surface);
            if ((uint)surface < PreparoDeRua.Length) Get(PreparoDeRua[surface]);
        }
        internal CostaAcousticScene.Floor SuperficieDePasso(Vector3 ponto) => acousticScene.FloorAt(ponto, surfaces);
        internal CostaAcousticScene.Floor SuperficieDaRoda(Collider apoio, Vector3 ponto) =>
            acousticScene.PisoDeRoda(apoio, ponto, surfaces);

        internal void SetMobileParticleTier(int tier) => particles.SetMobileBudget(tier);

        internal void SlideDust(Vector3 position, Vector3 direction, float strength) =>
            particles.SlideDust(position, direction, strength, Application.isMobilePlatform);

        internal void KickMovementDust(Vector3 feet, Vector3 direction, float strength)
        {
            var floor = acousticScene.FloorAt(feet, surfaces, out Vector3 point, out Vector3 normal);
            if (normal.y < .45f || floor is CostaAcousticScene.Floor.Water or CostaAcousticScene.Floor.Carpet
                or CostaAcousticScene.Floor.Metal)
                return;
            particles.SlideDust(point, direction, strength, Application.isMobilePlatform);
        }

        private Piso? Step(Vector3 foot, float volume, ref int variant)
        {
            const float far = 23f;
            if ((foot - spatialAudio.Listener).sqrMagnitude >= far * far)
                return null;
            var floor = acousticScene.FloorAt(foot, surfaces, out Vector3 contact, out Vector3 normal);
            float pitch = variation.Next(ref volume);
            spatialAudio.Play(footsteps.Pick(floor, ref variant), contact + Vector3.up * .17f, volume, 3.3f, far,
                117, pitch, CostaAudioMix.Canal.Personagem);
            if (normal.y > .30f && (contact - spatialAudio.Listener).sqrMagnitude < 12f * 12f)
                particles.Footfall(floor, contact, normal, Application.isMobilePlatform);
            return floor;
        }

        internal void Play(Cue cue, float volume = CostaFeelConfig.VolumeAssinatura) =>
            TocarConfirmacao(cue, volume, null);

        internal void PlayWithPitch(Cue cue, float volume, float pitch) =>
            TocarConfirmacao(cue, volume, float.IsFinite(pitch) ? Mathf.Clamp(pitch, .5f, 2f) : 1f);

        private void TocarConfirmacao(Cue cue, float volume, float? tom)
        {
            if (!(volume > 0f) || !float.IsFinite(volume))
                return;
            bool resultado = cue is Cue.Purchase or Cue.Loot or Cue.Sale or Cue.Reward;
            int prioridade = cue==Cue.Estacionamento?127:
                cue is Cue.Wasted or Cue.Hurt or Cue.Alert or Cue.Batimento ? 75 : resultado ? 89 : 96;
            AudioSource disponivel = null;
            foreach (AudioSource fonte in feedback)
            {
                if (!fonte.isPlaying)
                {
                    disponivel = fonte;
                    break;
                }
                if (fonte.priority > prioridade &&
                    (disponivel == null || fonte.priority > disponivel.priority))
                    disponivel = fonte;
            }
            if (disponivel == null)
                return;
            if (resultado)
            {
                if (!interacoes[(int)cue].Tentar(Time.unscaledTime, out float sequencia)) return;
                tom ??= sequencia;
            }
            // Nunca roubar uma voz do pool se o novo clipe falhou.
            AudioClip clip = Get(cue);
            if (clip == null) return;
            // Definir o tom ANTES do Play, na voz realmente reservada. Buscar
            // por clipe depois poderia desafinar outra instância já em curso.
            disponivel.Stop();
            CostaAudioMix.Roteiar(disponivel, CanalDoCue(cue));
            disponivel.clip = clip;
            disponivel.priority = prioridade;
            disponivel.pitch = tom ?? (cue is Cue.Lock or Cue.Wasted or Cue.Discovery or Cue.LiftChime
                or Cue.RadioMareRecebido or Cue.RadioMareErro
                ? 1f
                : UnityEngine.Random.Range(CostaFeelConfig.PitchVariacaoMin, CostaFeelConfig.PitchVariacaoMax));
            float teto = cue is Cue.PanelOpen or Cue.PanelClose or Cue.Loot or Cue.ReloadOut or Cue.ReloadIn
                ? CostaFeelConfig.VolumeFrequente
                : cue is Cue.Concrete or Cue.MetalHit or Cue.Wood or Cue.Glass or Cue.Earth or Cue.Hurt
                    ? CostaFeelConfig.VolumeArma
                    : CostaFeelConfig.VolumeAssinatura;
            // O banco gravado de compra/venda chega cerca de 8/11 dB
            // acima da confirmação. Não aplique a correção ao tom de reserva.
            float ganho = cue is Cue.PanelOpen or Cue.PanelClose ? .75f :
                amostras[(int)cue] == null ? 1f : cue == Cue.Sale ? .37f : cue == Cue.Purchase ? .50f : 1f;
            disponivel.volume = Mathf.Clamp01(Mathf.Min(volume, teto) * ganho);
            disponivel.Play();
        }

        // Terminais, serviços e recusas: o aviso é produzido depois do
        // resultado da transação, nunca na tentativa feita pelo cliente.
        internal void RespostaDeInteracao(int aviso)
        {
            switch (CostaSomInteracao.Interpretar(aviso))
            {
                case Resposta.Pagamento:
                    Play(Cue.Reward);
                    break;
                case Resposta.Negada:
                    PlayWithPitch(Cue.PanelClose, .16f, .76f);
                    break;
                case Resposta.Terminal:
                    PlayWithPitch(Cue.PanelOpen, .16f, 1.14f);
                    break;
                case Resposta.Atendimento:
                    PlayWithPitch(Cue.Reward, .23f, 1.12f);
                    break;
                case Resposta.Transacao:
                    PlayWithPitch(Cue.Lock, .24f, 1.04f);
                    break;
            }
        }

        private static CostaAudioMix.Canal CanalDoCue(Cue cue) => cue switch
        {
            Cue.Jump or Cue.Land or Cue.Roll or Cue.Mount => CostaAudioMix.Canal.Personagem,
            Cue.Brake or Cue.CarEngine or Cue.BikeEngine or Cue.BoatEngine or Cue.Buzina or Cue.ValvulaTurbo or Cue.Estacionamento => CostaAudioMix.Canal.Veiculos,
            Cue.PanelOpen or Cue.PanelClose or Cue.Purchase or Cue.Sale or Cue.Reward or Cue.Discovery
                or Cue.RadioMareRecebido or Cue.RadioMareErro
                => CostaAudioMix.Canal.Interface,
            Cue.Thunder => CostaAudioMix.Canal.Ambiente,
            _ => CostaAudioMix.Canal.Efeitos
        };

        internal void SurfaceHit(CostaWorldDamage.Surface surface, Vector3 point, Vector3 normal, bool broken, Vector3 listener)
        {
            if ((listener - point).sqrMagnitude > 56 * 56)
                return;
            particles.Burst(surface, point, normal, broken, Application.isMobilePlatform);
            if (!broken && !Application.isMobilePlatform)
                particles.SpawnBulletHole(point, normal, surface);
            PlayAt((Cue)((int)Cue.Concrete + (int)surface), point, broken ? .60f : .25f);
        }

        internal void EjetarCapsulaEFumaca(Vector3 origemCapsula, Vector3 direita, Vector3 bocaCano, Vector3 frente)
        {
            if (Application.isMobilePlatform) return;
            particles.SpawnShellCasing(origemCapsula, direita);
            particles.SpawnBarrelSmoke(bocaCano, frente);
        }

        internal void PulsoBackfire(Vector3 ponto)
        {
            if (Application.isMobilePlatform) return;
            particles.SpawnElectricalSparks(ponto);
            PlayAt(Cue.MetalHit, ponto, .18f);
        }

        internal void ChamaEscapamento(Vector3 ponto, Vector3 tras, bool azul)
        {
            particles.ChamaEscapamento(ponto, tras, azul, Application.isMobilePlatform);
            PlayAt(Cue.MetalHit, ponto, azul ? .26f : .21f);
        }

        internal void FumacaDePneu(Vector3 ponto, Vector3 direcao, Piso piso, float intensidade) =>
            particles.FumacaDePneu(ponto, direcao, piso, intensidade, Application.isMobilePlatform);

        internal void FaiscasDeContato(Vector3 ponto, Vector3 tras, float intensidade) =>
            particles.FaiscasDeContato(ponto, tras, intensidade, Application.isMobilePlatform);

        internal void Explosion(Vector3 point)
        {
            particles.Blast(point, Application.isMobilePlatform, CostaTvSettings.ReduzirClaroes);
            PlayAt(Cue.Blast, point, .68f);
            blastImpulse = Mathf.Max(blastImpulse, ExplosionCameraImpulse((spatialAudio.Listener - point).magnitude));
        }

        internal static float ExplosionCameraImpulse(float distance) =>
            .75f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 32f, distance)));

        internal float ConsumeExplosionImpulse()
        {
            float impulse = blastImpulse;
            blastImpulse = 0f;
            return impulse;
        }

        private readonly float[] repetirEm = new float[TotalDeCues];
        private readonly Vector3[] ultimaFonte = new Vector3[TotalDeCues];

        internal void PlayAt(Cue cue, Vector3 point, float volume)
        {
            if (cue is Cue.Buzina or Cue.Glass or Cue.DoorOpen or Cue.DoorShut or Cue.MetalHit)
            {
                int indice = (int)cue;
                if (cue == Cue.Buzina && (!spatialAudio.TryGetListener(out var ouvinte) ||
                    (point - ouvinte).sqrMagnitude >= 32f * 32f)) return;
                if (Time.unscaledTime < repetirEm[indice] && (cue == Cue.Buzina ||
                    (point - ultimaFonte[indice]).sqrMagnitude < 4f)) return;
                repetirEm[indice] = Time.unscaledTime + (cue == Cue.Buzina ? .4f : .09f);
                ultimaFonte[indice] = point;
            }
            float far = cue == Cue.Blast ? 85 : cue == Cue.Incoming ? 18 : 32;
            float pitch = cue is Cue.Concrete or Cue.MetalHit or Cue.Wood or Cue.Glass or Cue.Earth or Cue.Land or Cue.Blast
                ? variation.Next(ref volume) : 1f;
            if (cue == Cue.Land)
            {
                var piso = acousticScene.FloorAt(point, surfaces);
                spatialAudio.Play(footsteps.Pick(piso, ref varianteDePouso), point, volume, 2f, far, 100, pitch, CanalDoCue(cue));
                if (piso != CostaAcousticScene.Floor.Water && volume >= .23f)
                    spatialAudio.Play(Get(Cue.Land), point, volume * .43f, 2f, 18f, 142, pitch * .94f, CanalDoCue(cue));
                return;
            }
            spatialAudio.Play(Get(cue), point, volume, cue == Cue.Blast ? 8 : 2, far, 100, pitch, CanalDoCue(cue));
        }

        private AudioClip portaDeMadeira;
        private bool preparouPortaDeMadeira;
        internal void PortaDeInterior(Vector3 ponto, bool abrindo, bool madeira)
        {
            if (madeira && abrindo)
            {
                if (!preparouPortaDeMadeira)
                {
                    portaDeMadeira = Resources.Load<AudioClip>("Harbor/Foley2026/DoorWood");
                    preparouPortaDeMadeira = true;
                }
                if (portaDeMadeira != null && portaDeMadeira.loadState == AudioDataLoadState.Loaded)
                {
                    float ganho = .28f, pitch = variation.Next(ref ganho);
                    spatialAudio.Play(portaDeMadeira, ponto, ganho, 2f, 18f, 107, pitch, CostaAudioMix.Canal.Ambiente);
                    return;
                }
            }
            PlayAt(abrindo ? Cue.DoorOpen : Cue.DoorShut, ponto, .21f);
        }

        internal void PlayShot(AudioClip clip, Vector3 point, float volume, bool melee = false) =>
            spatialAudio.Play(clip, point, volume * (melee ? 1f : .82f), melee ? 2 : 5f,
                melee ? 23 : 93, 68, 1f, CostaAudioMix.Canal.Efeitos);

        private float proximaCamadaDeDisparo;
        internal void PlayLocalShotLayer(Vector3 point, float volume, bool pesada)
        {
            // Existing synthetic/foley cues, pooled, and no second voice for remote fire.
            if (Time.unscaledTime < proximaCamadaDeDisparo || volume < .2f) return;
            proximaCamadaDeDisparo = Time.unscaledTime + (Application.isMobilePlatform ? .20f : .12f);
            spatialAudio.Play(Get(pesada ? Cue.ReloadDone : Cue.ReloadIn), point,
                Mathf.Min(.16f, volume * (pesada ? .20f : .15f)), 2f, 14f, 123,
                pesada ? .83f : 1.06f, CostaAudioMix.Canal.Efeitos);
        }

        internal void CombatFeedback(Vector3 from, int damage)
        {
            float now = Time.time;
            if (damage > 0)
            {
                bool sound = now - hurtAt > .085f;
                strength = Mathf.Clamp01(Mathf.Max((now - hurtAt < .12f ? strength * .65f : 0),
                    .23f + damage / 92f));
                hurtAt = now;
                sourcePoint = from;
                if (sound)
                    Play(Cue.Hurt, Mathf.Lerp(.25f, .47f, strength));
            }
            else if (now >= nextPressure)
            {
                pressureAt = now;
                nextPressure = now + .46f;
                PlayAt(Cue.Incoming, from, .34f);
            }
        }

        internal void ResetCombat()
        {
            hurtAt = pressureAt = -10;
            nextPressure = 0;
            blastImpulse = 0f;
        }

        internal static float CriticalHealthTarget(int health) =>
            health is > 0 and < 20 ? Mathf.Lerp(.28f, 1f, 1f - health / 20f) : 0f;

        internal void UpdateCriticalHealth(int health)
        {
            float target = CriticalHealthTarget(health);
            if (target == 0f && CriticalHealth == 0f)
                return;
            float blend = 1f - Mathf.Exp(-8f * Mathf.Min(.08f, Time.deltaTime));
            CriticalHealth = Mathf.Lerp(CriticalHealth, target, blend);
            if (target == 0f && CriticalHealth < .01f)
                CriticalHealth = 0f;
        }

        internal void DrawCombat(Camera camera, Vector3 playerPosition)
        {
            if (CriticalHealth > 0f)
            {
                Color original = GUI.color;
                float pulse = .78f + .22f * Mathf.Sin(Time.time * 6f);
                GUI.color = new Color(.45f, .06f, .055f, .25f * pulse * CriticalHealth);
                if (criticalVignette != null) GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), criticalVignette);
                GUI.color = original;
            }
            float damage = Mathf.Clamp01(1 - (Time.time - hurtAt) / .86f) * strength;
            float pressure = Mathf.Clamp01(1 - (Time.time - pressureAt) / .39f);
            if (damage <= 0 && pressure <= 0)
                return;

            float w = Screen.width, h = Screen.height;
            float edge = Mathf.Min(w, h) * .12f;
            Color previous = GUI.color;
            GUI.color = new Color(.54f + damage * .23f, .32f - damage * .13f, .22f,
                .26f * damage + .12f * pressure);
            edgeFade ??= CreateEdgeFade();
            GUI.DrawTexture(new Rect(0, 0, edge, h), edgeFade);
            GUI.DrawTextureWithTexCoords(new Rect(w - edge, 0, edge, h), edgeFade, new Rect(1, 0, -1, 1));
            if (damage > 0 && TryThreatBearing(camera, playerPosition, sourcePoint, out float bearing))
            {
                threatArc ??= CreateThreatArc();
                Vector2 center = new(w * .5f, h * .5f);
                Matrix4x4 matrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(bearing, center);
                GUI.color = new Color(.94f, .42f, .29f, damage * .88f);
                float radius = Mathf.Min(w, h) * .15f;
                GUI.DrawTexture(new Rect(center.x - radius * .46f, center.y - radius * 1.035f,
                    radius * .92f, radius * .19f), threatArc);
                GUI.matrix = matrix;
            }
            GUI.color = previous;
        }

        internal static bool TryThreatBearing(Camera camera, Vector3 playerPosition, Vector3 source,
            out float bearing)
        {
            bearing = 0f;
            Vector3 direction = source - playerPosition;
            direction.y = 0f;
            if (camera == null || direction.sqrMagnitude < .01f)
                return false;

            Vector3 screen = camera.WorldToViewportPoint(source);
            if (screen.z >= camera.nearClipPlane && screen.z <= camera.farClipPlane &&
                screen.x is >= 0f and <= 1f && screen.y is >= 0f and <= 1f)
                return false;

            Vector3 right = camera.transform.right;
            right.y = 0f;
            Vector3 forward = Vector3.Cross(right, Vector3.up);
            bearing = Mathf.Atan2(Vector3.Dot(direction, right), Vector3.Dot(direction, forward)) * Mathf.Rad2Deg;
            return true;
        }

        private static Texture2D CreateThreatArc()
        {
            const int width = 96, height = 24;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = "Directional threat arc", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float vertical = .845f + .19f * (y + .5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float horizontal = .92f * (x + .5f) / width - .46f;
                    float distance = Mathf.Abs(new Vector2(horizontal, vertical).magnitude - 1f);
                    float stroke = 1f - Mathf.SmoothStep(.0f, 1f, Mathf.InverseLerp(.009f, .025f, distance));
                    float taper = 1f - Mathf.SmoothStep(.0f, 1f,
                        Mathf.InverseLerp(.23f, .45f, Mathf.Abs(horizontal)));
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * stroke * taper));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateEdgeFade()
        {
            var texture = new Texture2D(48, 1, TextureFormat.RGBA32, false)
                { name = "Combat edge fade", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[texture.width];
            for (int i = 0; i < pixels.Length; i++)
            {
                float alpha = 1 - Mathf.SmoothStep(0, 1, i / (float)(pixels.Length - 1));
                pixels[i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private float proximaFaisca;
        internal bool EngateNoQuadro { get; private set; }

        internal void PararVeiculo()
        {
            // isPlaying também é falso para uma voz pausada pelo sistema.
            if (engineClip != null) engine.Stop();
            if (exhaustClip != null) exhaust?.Stop();
            engineClip = exhaustClip = null;
            engineGain = exhaustGain = 0f;
            motorEmUso = rodasEmUso = null;
            barcoEmUso=null;
            somDaVia = default;
            EngateNoQuadro = false;
        }

        private bool driveBlendKnown;
        private int driveBlendKey;
        private float driveBlendValue;

        private float DriveBlend(float dt)
        {
            float exponent = -8f * dt;
            int bits = System.BitConverter.SingleToInt32Bits(exponent);
            if (!driveBlendKnown || bits != driveBlendKey)
            {
                driveBlendKnown = true;
                driveBlendKey = bits;
                driveBlendValue = 1f - Mathf.Exp(exponent);
            }
            return driveBlendValue;
        }

        // Reutiliza a mesma voz do motor terrestre. Som só do piloto/
        // passageiro local, roteado ao volume Veículos, sem motor duplicado.
        internal void DriveBoat(Transform barco,float velocidade,bool jet)
        {
            if(barco==null||!barco.gameObject.activeInHierarchy||!spatialAudio.TryGetListener(out _))
            {Drive(null,0f,null,false,false);return;}
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.10f),blend=DriveBlend(dt);
            if(barcoEmUso!=barco)
            {
                PararVeiculo();
                barcoEmUso=barco;
            }
            var alvo=CostaSomDaLancha.Parametros(velocidade,jet);
            engineGain=Mathf.Lerp(engineGain,alvo.Ganho,blend);
            enginePitch=engine.Playing?Mathf.Lerp(enginePitch,alvo.Tom,blend):alvo.Tom;
            AudioClip clip=Get(Cue.BoatEngine);
            if(clip==null)
            {
                if(engine.Playing)engine.Stop();
                engineClip=null;engineGain=0f;return;
            }
            Vector3 pos=barco.TransformPoint(new Vector3(0f,.36f,-.95f));
            if(!engine.Playing||engineClip!=clip)
                engine.Play(clip,pos,engineGain,4f,26f,84,enginePitch,true,spatialAudio,CostaAudioMix.Canal.Veiculos);
            engineClip=clip;
            engine.AtenuarPeloAr(spatialAudio.Enclosure*.15f);
            engine.EnviarParaSala(0f);
            engine.Move(pos,engineGain,enginePitch);
            engine.Update(spatialAudio,blend,.12f);
        }

        internal void Drive(CostaVehicle vehicle, float throttle, AudioClip amostra, bool nitroActive, bool drifting)
        {
            EngateNoQuadro = false;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0f, .10f);
            if (vehicle == null || vehicle.Root == null || !vehicle.Root.gameObject.activeInHierarchy || vehicle.Wrecked ||
                !spatialAudio.TryGetListener(out Vector3 ouvinte))
            {
                // Fim da condução: deixar uma cauda curta na posição antiga,
                // nunca reativar o motor de um carro já destruído.
                motorEmUso = rodasEmUso = null;
                somDaVia = default;
                if (engineClip == null && exhaustClip == null) return;
                float tailBlend = DriveBlend(dt);
                engineGain *= 1f - tailBlend;
                if (engineGain <= .003f)
                {
                    PararVeiculo();
                    return;
                }
                engine.Move(engine.Position, engineGain, enginePitch);
                engine.Update(spatialAudio, tailBlend, .12f);
                if (exhaustClip != null) AtualizarEscapeSonoro(null, default, tailBlend);
                return;
            }

            float blend = DriveBlend(dt);
            Transform carro = vehicle.Root;
            if (motorEmUso != vehicle)
            {
                if (engineClip != null) engine.Stop();
                if (exhaustClip != null) exhaust?.Stop();
                engineClip = exhaustClip = null;
                motorEmUso = vehicle;
                barcoEmUso=null;
                somDaVia = default;
                proximaFaisca = engineGain = exhaustGain = 0f;
            }
            SelecionarRodas(vehicle);
            if (vehicle.TireMask != 0 && vehicle.Speed > 5f && Time.time >= proximaFaisca &&
                !CostaTvSettings.ReduzirClaroes)
            {
                proximaFaisca = Time.time + .38f;
                vehicle.FaiscasDoAro(this);
            }
            Vector3 local = carro.InverseTransformPoint(ouvinte);
            Vector2 danos = vehicle.Damage;
            bool engate = somDaVia.Atualizar(new CostaSomDeConducao.Leitura
            {
                Estilo = vehicle.VisualStyle, Velocidade = vehicle.SignedSpeed, Limite = vehicle.TopSpeed,
                Pedal = throttle, Freando = vehicle.RiscandoAoFrear, Nitro = nitroActive, Derrapando = drifting,
                PressaoDoTurbo = vehicle.PressaoDoTurbo, NivelDeEscape = vehicle.NivelDeEscape,
                DanosNaFrente = danos.x, DanosAtras = danos.y, EmChamas = vehicle.FuelBurning,
                VidroQuebrado = vehicle.GlassMask != 0,
                Cabine = Mathf.Abs(local.x) < 1.05f && Mathf.Abs(local.z) < 1.48f && local.y > .24f && local.y < 2f
            }, dt);
            float cabine = somDaVia.Cabine;
            engineGain = Mathf.Lerp(engineGain, somDaVia.Volume, blend);
            enginePitch = engine.Playing ? Mathf.Lerp(enginePitch, somDaVia.Tom, blend) : somDaVia.Tom;
            AudioClip clip = amostra != null && amostra.loadState == AudioDataLoadState.Loaded
                ? amostra : Get(vehicle.IsBike ? Cue.BikeEngine : Cue.CarEngine);
            Vector3 motor = carro.TransformPoint(new Vector3(0, .60f, somDaVia.Posicao));
            // Conserve a amostra válida do mesmo carro se a de reserva
            // falhar. Sem motor, rodas e engates continuam independentes.
            if (clip == null && engineClip != null && engineClip.loadState == AudioDataLoadState.Loaded)
                clip = engineClip;
            if (clip == null)
            {
                if (engine.Playing) engine.Stop();
                engineGain = 0f;
            }
            else if (!engine.Playing || engineClip != clip)
                engine.Play(clip, motor, engineGain, 4f, 32f, 84, enginePitch, true, spatialAudio, CostaAudioMix.Canal.Veiculos);
            engineClip = clip;
            engine.AtenuarPeloAr(cabine * .72f + spatialAudio.Enclosure * .22f);
            engine.EnviarParaSala(CostaSomDeConducao.RetornoDaSala(spatialAudio.Enclosure,
                cabine, somDaVia.Carga, escape: false));
            engine.Move(motor, engineGain, enginePitch);
            engine.Update(spatialAudio, blend, .12f);
            if (exhaust != null) AtualizarEscapeSonoro(vehicle, local, blend);
            if (somDaVia.Valvula > 0f)
                spatialAudio.Play(Get(Cue.ValvulaTurbo), motor, .115f * somDaVia.Valvula * (1f - .60f * cabine),
                    2.4f, 19f, 135, .81f + .27f * somDaVia.Valvula, CostaAudioMix.Canal.Veiculos);
            if (engate)
            {
                EngateNoQuadro = true;
                spatialAudio.Play(Get(Cue.Lock), carro.TransformPoint(new Vector3(0f, .52f, 0f)),
                    .060f + .048f * cabine, 3f, 14f, 139, vehicle.IsBike ? 1.04f : .76f, CostaAudioMix.Canal.Veiculos);
            }

            // O aviso de freio vem do chassi, não da perda de velocidade por
            // frame. Também cobre passageiro e corrida interpolada em rede.
            if (Time.time < nextBrake) return;
            if (vehicle.RiscandoAoFrear && vehicle.Speed > 7f)
            {
                SomDoPneu(vehicle, .12f + .15f * Mathf.InverseLerp(7f, 26f, vehicle.Speed));
                nextBrake = Time.time + .40f;
            }
            else if (somDaVia.Rolar(vehicle.Speed, dt, Application.isMobilePlatform,
                vehicle.TremorDoPiso > .15f || vehicle.Grip < .91f || vehicle.TireMask != 0))
                SomDoPneu(vehicle, .07f + .08f * Mathf.InverseLerp(3f, 23f, vehicle.Speed), rodando: true);
        }

        private void AtualizarEscapeSonoro(CostaVehicle vehicle, Vector3 ouvinteLocal, float blend)
        {
            Vector3 pos = exhaust.Position;
            float target = 0f;
            if (vehicle != null && engineClip != null)
            {
                var afinacao = CostaSomDeConducao.PerfilDoEscape(vehicle.NivelDeEscape);
                float paraTras = Mathf.Clamp01(.5f - .12f * ouvinteLocal.z);
                target = engineGain * somDaVia.Escape * Mathf.Lerp(.24f, 1f, paraTras);
                if (!vehicle.IsBike || target > 0f)
                {
                    float lado = vehicle.IsBike ? .29f : afinacao.Lado;
                    float altura = vehicle.IsBike ? .41f : .32f;
                    float cauda = vehicle.IsBike ? -.82f : -.46f * vehicle.BodyLength;
                    pos = vehicle.Root.TransformPoint(new Vector3(lado, altura, cauda));
                }
                exhaustPitch = enginePitch * afinacao.Tom;
                exhaustFilter = afinacao.Filtro;
                if (target > .008f && (!exhaust.Playing || exhaustClip != engineClip))
                {
                    exhaust.Play(engineClip, pos, 0f, 2.8f, 25f, 104, exhaustPitch, true,
                        spatialAudio, CostaAudioMix.Canal.Veiculos);
                    exhaustClip = engineClip;
                }
            }
            exhaustGain = Mathf.Lerp(exhaustGain, target, blend);
            if (!exhaust.Playing) return;
            if (exhaustGain < .003f && target == 0f)
            {
                exhaust.Stop();
                exhaustClip = null;
                exhaustGain = 0f;
                return;
            }
            exhaust.AtenuarPeloAr(exhaustFilter + .38f * somDaVia.Cabine);
            if (vehicle != null)
                exhaust.EnviarParaSala(CostaSomDeConducao.RetornoDaSala(spatialAudio.Enclosure,
                    somDaVia.Cabine, somDaVia.Carga, escape: true));
            exhaust.Move(pos, exhaustGain, exhaustPitch);
            exhaust.Update(spatialAudio, blend, .22f);
        }

        private void SelecionarRodas(CostaVehicle vehicle)
        {
            if (vehicle == rodasEmUso) return;
            rodasEmUso = vehicle;
            rodaSonora = 0;
            nextBrake = nextVehicleContact = 0f;
        }

        private float nextVehicleContact;

        internal void VehicleContact(CostaVehicle vehicle, float intensidade)
        {
            if (vehicle == null || vehicle.Wrecked || !float.IsFinite(intensidade)) return;
            SelecionarRodas(vehicle);
            float now = Time.unscaledTime;
            if (now < nextVehicleContact || intensidade < 2.5f || vehicle.DriveObstacle == null)
                return;
            nextVehicleContact = now + .30f;
            Vector3 point = vehicle.ImpactPoint, normal = vehicle.ImpactNormal;
            var surface = surfaces.Resolve(vehicle.DriveObstacle);
            float incidencia = Mathf.Abs(Vector3.Dot(normal, vehicle.ImpactDirection));
            var batida = CostaSomDeConducao.Batida(intensidade, incidencia, motorEmUso == vehicle ? somDaVia.Cabine : 0f);
            Cue contato = (Cue)((int)Cue.Concrete + (int)surface);
            float ganho = batida.Ganho * (contato == Cue.Glass ? .60f : 1f);
            float tom = batida.Tom * variation.Next(ref ganho);
            spatialAudio.Play(Get(contato), point, ganho, 3f, 34f, 97, tom, CostaAudioMix.Canal.Veiculos);
            // A perda brusca por colisão não é uma segunda freada.
            nextBrake = Mathf.Max(nextBrake, Time.time + .18f);
            if (intensidade >= 7.5f)
            {
                // One existing pooled burst. Avoid a second metal burst on dirt/wood etc.
                particles.Burst(surface, point, normal, false, Application.isMobilePlatform);
            }
            else
            {
                Vector3 tangential = Vector3.ProjectOnPlane(vehicle.ImpactDirection, normal);
                if (tangential.sqrMagnitude > .03f)
                    particles.SlideDust(point, tangential.normalized,
                        Mathf.Lerp(.17f, .37f, Mathf.InverseLerp(2.5f, 7.5f, intensidade)), Application.isMobilePlatform);
            }
        }

        internal void Brake(CostaVehicle vehicle, float previousSpeed, float speed)
        {
            if (vehicle == null || vehicle.Wrecked) return;
            SelecionarRodas(vehicle);
            float now = Time.time;
            if (previousSpeed < 4f || previousSpeed - speed < 1.8f || now < nextBrake)
                return;
            SomDoPneu(vehicle, Mathf.Lerp(.22f, .57f, Mathf.Clamp01(previousSpeed / 19f)));
            nextBrake = now + 0.33f;
        }

        internal void Skid(CostaVehicle vehicle, float slip, float speed)
        {
            if (vehicle == null || vehicle.Wrecked) return;
            SelecionarRodas(vehicle);
            slip = Mathf.Abs(slip);
            if (slip < 5 || speed < 5.5f || Time.time < nextBrake)
                return;
            SomDoPneu(vehicle, Mathf.Lerp(.12f, .36f, Mathf.InverseLerp(5, 13, slip)));
            nextBrake = Time.time + .45f;
        }

        private void SomDoPneu(CostaVehicle vehicle, float ganho, bool rodando = false)
        {
            if (!vehicle.ContatoSonoro(ref rodaSonora, out Vector3 ponto, out Piso piso)) return;
            Textura textura = piso switch
            {
                Piso.Sand or Piso.Earth or Piso.Grass or Piso.Carpet => Textura.Solta,
                Piso.Water => Textura.Agua,
                Piso.Wood => Textura.Madeira,
                Piso.Metal => Textura.Metal,
                _ => Textura.Pavimento
            };
            float cabine = motorEmUso == vehicle ? somDaVia.Cabine : 0f;
            var pneu = CostaSomDeConducao.Pneu(textura, vehicle.Grip, rodando, vehicle.TireMask != 0, vehicle.IsBike, cabine);
            if (pneu.Ganho <= 0f) return;
            float tom = variation.Next(ref ganho) * Mathf.Lerp(.83f, 1.19f, Mathf.InverseLerp(3f, 30f, vehicle.Speed));
            if (piso == Piso.Sand) tom *= .87f;
            if (piso == Piso.Grass) tom *= 1.14f;
            AudioClip som = pneu.Som switch
            {
                Textura.Agua => footsteps.Pick(Piso.Water, ref varianteDoPneu),
                Textura.Solta => Get(Cue.Earth),
                Textura.Madeira => Get(Cue.Wood),
                Textura.Metal => Get(Cue.MetalHit),
                Textura.Aro => Get(Cue.Concrete),
                _ => Get(Cue.Brake)
            };
            spatialAudio.Play(som, ponto + Vector3.up * .16f, Mathf.Min(.57f, ganho * pneu.Ganho), 3f, rodando ? 18f : 25f,
                rodando ? 160 : 115, tom * pneu.Tom, CostaAudioMix.Canal.Veiculos);
        }

        internal void Release()
        {
            CostaKnockdownProp.AoDerrubarProp -= ReagirPropDerrubado;
            jatoHidrante.Resetar();
            particles.Release();
            if (edgeFade != null) Object.Destroy(edgeFade);
            if (threatArc != null) Object.Destroy(threatArc);
            if (criticalVignette != null) Object.Destroy(criticalVignette);
            spatialAudio.Release();
            footsteps.Release();
            foreach (AudioSource fonte in feedback)
            {
                fonte.Stop();
                Object.Destroy(fonte.gameObject);
            }
            foreach (AudioClip clip in bank)
                Object.Destroy(clip);
        }

        private static AudioSource NewSource(string label, Transform parent)
        {
            var source = new GameObject(label).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.playOnAwake = false;
            source.reverbZoneMix = 0;
            source.priority = 96;
            return source;
        }

        private AudioClip Get(Cue cue)
        {
            int index = (int)cue;
            if (!consultouAmostra[index])
            {
                consultouAmostra[index] = true;
                amostras[index]=cue is not (Cue.Estacionamento or Cue.BoatEngine)?
                    Resources.Load<AudioClip>("Harbor/Foley2026/"+cue):null;
                if (amostras[index] == null && (cue is Cue.PanelOpen or Cue.PanelClose or Cue.Purchase or Cue.Sale or Cue.DoorOpen or Cue.DoorShut
                    or Cue.Lock or Cue.Concrete or Cue.MetalHit or Cue.Wood or Cue.Glass or Cue.Earth or Cue.Thunder
                    or Cue.Blast or Cue.ReloadOut or Cue.ReloadIn or Cue.ReloadDone))
                    amostras[index] = Resources.Load<AudioClip>("Harbor/Sfx2026/" + cue);
            }
            if (amostras[index] != null) return amostras[index];
            if (bank[index] != null) return bank[index];
            // Drive pede a reserva em cada quadro enquanto a gravação carrega.
            if (tentarSinteseEm != null && Time.unscaledTime < tentarSinteseEm[index]) return null;
            AudioClip clip = Create(cue);
            if (clip == null)
            {
                tentarSinteseEm ??= new float[bank.Length];
                tentarSinteseEm[index] = Time.unscaledTime + 5f;
            }
            return bank[index] = clip;
        }

        private static AudioClip Create(Cue cue)
        {
            float length = cue switch
            {
                Cue.Jump or Cue.Mount or Cue.Equip or Cue.PanelOpen or Cue.PanelClose => 0.19f,
                Cue.Lock or Cue.DoorShut or Cue.Cuffs => 0.24f,
                Cue.DoorOpen or Cue.Land or Cue.Roll => 0.34f,
                Cue.Brake or Cue.Loot or Cue.Sale or Cue.Purchase => 0.40f,
                Cue.Alert or Cue.Reward or Cue.LiftChime => 0.56f,
                Cue.Concrete or Cue.Wood or Cue.Earth or Cue.Hurt => 0.20f,
                Cue.MetalHit or Cue.Glass or Cue.Incoming => 0.30f,
                Cue.Blast => 0.70f,
                Cue.Wasted => 1.55f,
                Cue.Batimento => .36f,
                Cue.Discovery => 1.24f,
                Cue.Thunder => 2.6f,
                Cue.Buzina => .33f,
                Cue.ValvulaTurbo => .22f,
                Cue.RadioMareRecebido => .28f,
                Cue.RadioMareErro => .24f,
                Cue.Estacionamento => .095f,
                Cue.ReloadOut or Cue.ReloadIn or Cue.ReloadDone => .13f,
                _ => 1f
            };
            var samples = new float[Mathf.RoundToInt(Rate * length)];
            var random = new System.Random(570 + (int)cue);
            float low = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float time = (float)i / Rate;
                float noise = (float)(random.NextDouble() * 2 - 1);
                low += (noise - low) * 0.12f;
                float high = noise - low;
                if(cue==Cue.BoatEngine){samples[i]=CostaSomDaLancha.Amostra(time);continue;}
                if (cue is Cue.CarEngine or Cue.BikeEngine)
                {
                    // Integer fundamentals and harmonics finish at the same phase as they start.
                    float frequency = cue == Cue.BikeEngine ? 46 : 32;
                    samples[i] = 0.27f * Wave(time, frequency) + 0.14f * Wave(time, frequency * 2)
                        + 0.07f * Wave(time, frequency * 3) * (0.69f + 0.31f * Wave(time, 8))
                        + 0.04f * Wave(time, frequency * 5);
                    continue;
                }

                float sample = cue switch
                {
                    Cue.Batimento => .60f * Wave(time, 53f) * Fade(time, 26f)
                        + .42f * Wave(time - .13f, 45f) * Fade(time - .13f, 30f)
                        + .10f * Wave(time - .23f, 41f) * Fade(time - .23f, 24f),
                    Cue.Jump => (0.43f * low + 0.34f * high) * Fade(time, 21),
                    Cue.Land => (0.65f * low + 0.32f * Wave(time, 54)) * Fade(time, 17)
                        + 0.30f * high * Fade(time - 0.041f, 32),
                    Cue.Roll => (0.40f * low + 0.21f * high)
                        * (0.65f * Fade(time, 16) + Fade(time - 0.11f, 13)),
                    Cue.Lock => Metal(time, high, 720) + 0.7f * Metal(time - 0.085f, high, 1020),
                    Cue.DoorOpen => (0.28f * Wave(time, 148 - time * 126) + 0.33f * low) * Fade(time, 12)
                        + 0.65f * Metal(time, high, 530),
                    Cue.DoorShut => (0.50f * low + 0.42f * Wave(time, 73)) * Fade(time, 23)
                        + 0.7f * Metal(time - 0.020f, high, 610),
                    Cue.Mount or Cue.Equip => Metal(time, high, 840) * 0.62f + 0.25f * low * Fade(time, 24),
                    Cue.Concrete => (0.74f * low + .37f * high) * Fade(time, 43) + .22f * high * Fade(time - .027f, 56),
                    Cue.MetalHit => .55f * Metal(time, high, 1530) + .42f * Wave(time, 2316) * Fade(time, 19),
                    Cue.Wood => (.65f * low + .26f * Wave(time, 287)) * Fade(time, 41) + .22f * high * Fade(time - .014f, 66),
                    Cue.Glass => (.59f * high + .27f * Wave(time, 3297)) * Fade(time, 49)
                        + .33f * Metal(time - .024f, high, 2490) + .18f * Metal(time - .065f, high, 3954),
                    Cue.Earth => (.82f * low + .13f * high) * Fade(time, 31),
                    Cue.Hurt => (.59f * low + .32f * Wave(time, 74)) * Fade(time, 27),
                    Cue.Incoming => (.37f * high + .19f * Wave(time, 1650 - 2730 * time))
                        * Fade(time, 21) * Mathf.Clamp01(time * 53),
                    Cue.Blast => (.87f * low + .51f * Wave(time, 66 - 72 * time)) * Fade(time, 8)
                        + .35f * high * Fade(time, 20),
                    Cue.ValvulaTurbo => (.41f * high + .20f * low +
                        .19f * Wave(time, 2020f - 3300f * time)) * Fade(time, 17f),
                    // Chiado curto de portadora, seguido por dois sinais opostos.
                    Cue.RadioMareRecebido => .17f * high * Fade(time, 62f)
                        + .66f * Tone(time - .022f, 692f) + .78f * Tone(time - .106f, 945f),
                    Cue.Estacionamento => .65f * Wave(time,930f) * Mathf.Sin(Mathf.PI*Mathf.Clamp01(time/.095f)),
                    Cue.RadioMareErro => .22f * high * Fade(time, 55f)
                        + .65f * Tone(time - .018f, 602f) + .52f * Tone(time - .082f, 388f),
                    Cue.Buzina => (.44f * Wave(time, 381f) + .36f * Wave(time, 454f) +
                        .09f * Wave(time, 762f)) * Mathf.Clamp01(time * 70f),
                    Cue.Thunder => (.74f * low + .28f * Wave(time, 37f) + .15f * Wave(time, 53f))
                        * Mathf.Clamp01(time * 13f) * (Fade(time, 1.75f) + .32f * Fade(time - .58f, 2.4f)),
                    Cue.ReloadOut => .54f * Metal(time, high, 680),
                    Cue.ReloadIn => .72f * Metal(time, high, 940) + .16f * low * Fade(time, 30),
                    Cue.ReloadDone => .62f * Metal(time, high, 1290),
                    Cue.Brake => (0.32f * high + 0.13f * Wave(time, 630 - time * 270)) * Fade(time, 10),
                    Cue.PanelOpen => Tone(time, 480) + Tone(time - 0.032f, 680) * 0.68f,
                    Cue.PanelClose => Tone(time, 620) + Tone(time - 0.032f, 420) * 0.65f,
                    Cue.Loot => Tone(time, 720) + Tone(time - 0.08f, 980),
                    Cue.Sale => Tone(time, 1020) + Tone(time - 0.075f, 1350) + 0.53f * Tone(time - 0.15f, 1480),
                    Cue.LiftChime => .66f * Tone(time, 784) + .47f * Tone(time - .14f, 1046),
                    Cue.Purchase => Tone(time, 660) + Tone(time - 0.072f, 910),
                    Cue.Alert => Tone(time, 246) + Tone(time - 0.09f, 320) + Tone(time - 0.22f, 272),
                    Cue.Cuffs => Metal(time, high, 1130) + 0.6f * Metal(time - 0.09f, high, 880),
                    Cue.Discovery => (0.29f * Wave(time, 196f) + .16f * Wave(time, 293.7f)) *
                        Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time * 6f)) * Fade(time, 2.8f)
                        + .22f * Tone(time - .19f, 392f) + .13f * Tone(time - .34f, 587.3f),
                    Cue.Wasted => (0.72f * Wave(time, Mathf.Lerp(58f, 29f, Mathf.Clamp01(time * 0.75f)))
                        + 0.34f * Wave(time, Mathf.Lerp(116f, 54f, Mathf.Clamp01(time * 0.65f)))
                        + 0.42f * low) * Fade(time, 2.2f)
                        + 0.28f * Metal(time - 0.02f, high, 390) * Fade(time, 6.5f),
                    _ => Tone(time, 660) + Tone(time - 0.09f, 825) + Tone(time - 0.19f, 940)
                };
                samples[i] = Mathf.Clamp(sample, -1f, 1f) * Mathf.Clamp01((length - time) * 38f);
            }

            return CostaAudioPcm.Criar("Costa " + cue, samples, Rate);
        }

        private static float Wave(float time, float frequency) => Mathf.Sin(2f * Mathf.PI * time * frequency);
        private static float Fade(float time, float speed) =>
            time < 0 ? 0 : Mathf.Clamp01(time * 375f) * Mathf.Exp(-speed * time);
        private static float Metal(float time, float noise, float frequency) =>
            (0.37f * noise + 0.38f * Wave(time, frequency) + 0.16f * Wave(time, frequency * 1.63f)) * Fade(time, 39);
        private static float Tone(float time, float frequency) =>
            (0.27f * Wave(time, frequency) + 0.10f * Wave(time, frequency * 2)) * Fade(time, 17);
    }
}
