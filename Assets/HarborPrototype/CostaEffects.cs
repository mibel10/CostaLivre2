using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaEffects
    {
        internal enum Cue
        {
            Jump = 3, Land, Roll, Lock, DoorOpen, DoorShut, Mount, Brake,
            Equip, PanelOpen, PanelClose, Loot, Sale, Purchase, Alert, Cuffs, Reward, CarEngine, BikeEngine,
            Concrete, MetalHit, Wood, Glass, Earth, Blast, Incoming, Hurt, ReloadOut, ReloadIn, ReloadDone, LiftChime,
            Wasted, Discovery, Thunder, Buzina, Batimento
        }

        internal struct Footfalls
        {
            private CostaPassada passada;
            private int variant;
            internal float Ciclo => passada.Ciclo;

            internal bool Update(CostaEffects effects, Transform character, float meters, bool grounded,
                bool running, bool crouched, float speed)
            {
                if (!grounded)
                {
                    passada = default;
                    return false;
                }
                if (!passada.Avancar(meters, speed, running, crouched) || effects == null) return false;
                Vector3 foot = character.position + character.right * (passada.Esquerdo ? -.13f : .13f);
                effects.Step(foot, crouched ? .24f : running ? .54f : .39f, ref variant);
                return true;
            }
        }

        private const int Rate = 22050;
        private readonly AudioClip[] bank = new AudioClip[(int)Cue.Batimento + 1];
        private readonly AudioClip[] amostras = new AudioClip[(int)Cue.Batimento + 1];
        private readonly bool[] consultouAmostra = new bool[(int)Cue.Batimento + 1];
        private readonly AudioSource[] feedback = new AudioSource[4];
        private readonly CostaSpatialAudio spatialAudio;
        private readonly CostaAcousticScene acousticScene;
        private readonly CostaWorldDamage surfaces;
        private readonly CostaFootstepBank footsteps = new();
        private readonly CostaSpatialAudio.Voice engine;
        private readonly CostaSpatialAudio.Voice exhaust;
        private AudioClip exhaustClip;
        private float exhaustGain;
        private AudioClip engineClip;
        private float engineGain;
        private float enginePitch = .75f, pulsoDaMarcha;
        private CostaVehicle motorEmUso;
        private int marchaDoMotor;
        private static readonly float[] FaixasDeMarcha = { 0f, .17f, .33f, .52f, .73f, .90f, 1.15f };

        private readonly struct TimbreDeMotor
        {
            internal readonly float Base, Faixa, Ganho, Queda, Posicao;
            internal TimbreDeMotor(float tom, float faixa, float ganho, float queda, float posicao)
            {
                Base = tom; Faixa = faixa; Ganho = ganho; Queda = queda; Posicao = posicao;
            }
        }

        private static TimbreDeMotor Timbre(CostaVehicle.Style categoria) => categoria switch
        {
            CostaVehicle.Style.Compact => new(.90f, .44f, .92f, .105f, .72f),
            CostaVehicle.Style.Executive => new(.67f, .31f, .84f, .080f, .82f),
            CostaVehicle.Style.Kombi => new(.65f, .32f, 1.08f, .14f, -.94f),
            CostaVehicle.Style.Voluta => new(.84f, .63f, 1.04f, .14f, -.85f),
            CostaVehicle.Style.Arraia => new(.72f, .76f, 1.14f, .17f, -1.23f),
            CostaVehicle.Style.Vertice => new(.66f, .65f, 1.12f, .13f, -.86f),
            CostaVehicle.Style.Super or CostaVehicle.Style.Track => new(.75f, .56f, 1.07f, .13f, -.7f),
            CostaVehicle.Style.StreetBike => new(.93f, .63f, 1f, .105f, .02f),
            CostaVehicle.Style.Cruiser => new(.61f, .41f, 1.11f, .095f, .03f),
            _ => new(.74f, .45f, 1f, .12f, .72f)
        };

        internal static int MarchaSonora(float speed, int anterior)
        {
            // A folga entre subida/descida evita tremular no limiar com aceleração leve.
            int marcha = Mathf.Clamp(anterior, 0, FaixasDeMarcha.Length - 2);
            while (marcha < FaixasDeMarcha.Length - 2 && speed > FaixasDeMarcha[marcha + 1] + .019f)
                marcha++;
            while (marcha > 0 && speed < FaixasDeMarcha[marcha] - .025f)
                marcha--;
            return marcha;
        }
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
            Get(Cue.Discovery);
        }

        internal CostaSpatialAudio WorldAudio => spatialAudio;

        internal bool AlertaSonoroAtivo
        {
            get
            {
                foreach (AudioSource fonte in feedback)
                    if (fonte.isPlaying && fonte.priority <= 75)
                        return true;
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
        }

        internal void WarmSteps(int surface) => footsteps.Warm(surface);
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

        private void Step(Vector3 foot, float volume, ref int variant)
        {
            const float far = 23f;
            if ((foot - spatialAudio.Listener).sqrMagnitude >= far * far)
                return;
            var floor = acousticScene.FloorAt(foot, surfaces, out Vector3 contact, out Vector3 normal);
            float pitch = variation.Next(ref volume);
            spatialAudio.Play(footsteps.Pick(floor, ref variant), contact + Vector3.up * .17f, volume, 3.3f, far,
                117, pitch, CostaAudioMix.Canal.Personagem);
            if (normal.y > .30f && (contact - spatialAudio.Listener).sqrMagnitude < 12f * 12f)
                particles.Footfall(floor, contact, normal, Application.isMobilePlatform);
        }

        internal void Play(Cue cue, float volume = CostaFeelConfig.VolumeAssinatura)
        {
            if (volume <= 0f)
                return;
            int prioridade = cue is Cue.Wasted or Cue.Hurt or Cue.Alert or Cue.Batimento ? 75 : 96;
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
            disponivel.Stop();
            CostaAudioMix.Roteiar(disponivel, CanalDoCue(cue));
            disponivel.clip = Get(cue);
            disponivel.priority = prioridade;
            disponivel.pitch = cue is Cue.Lock or Cue.Wasted or Cue.Discovery or Cue.LiftChime
                ? 1f
                : UnityEngine.Random.Range(CostaFeelConfig.PitchVariacaoMin, CostaFeelConfig.PitchVariacaoMax);
            float teto = cue is Cue.PanelOpen or Cue.PanelClose or Cue.Loot or Cue.ReloadOut or Cue.ReloadIn
                ? CostaFeelConfig.VolumeFrequente
                : cue is Cue.Concrete or Cue.MetalHit or Cue.Wood or Cue.Glass or Cue.Earth or Cue.Hurt
                    ? CostaFeelConfig.VolumeArma
                    : CostaFeelConfig.VolumeAssinatura;
            float ganho = cue is Cue.PanelOpen or Cue.PanelClose ? .75f : 1f;
            disponivel.volume = Mathf.Clamp01(Mathf.Min(volume, teto) * ganho);
            disponivel.Play();
        }

        internal void PlayWithPitch(Cue cue, float volume, float pitch)
        {
            if (volume <= 0f)
                return;
            Play(cue, volume);
            foreach (AudioSource fonte in feedback)
            {
                if (fonte.isPlaying && fonte.clip == Get(cue))
                {
                    fonte.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
                    break;
                }
            }
        }

        private static CostaAudioMix.Canal CanalDoCue(Cue cue) => cue switch
        {
            Cue.Jump or Cue.Land or Cue.Roll or Cue.Mount => CostaAudioMix.Canal.Personagem,
            Cue.Brake or Cue.CarEngine or Cue.BikeEngine or Cue.Buzina => CostaAudioMix.Canal.Veiculos,
            Cue.PanelOpen or Cue.PanelClose or Cue.Purchase or Cue.Sale or Cue.Reward or Cue.Discovery
                => CostaAudioMix.Canal.Interface,
            Cue.Thunder => CostaAudioMix.Canal.Ambiente,
            _ => CostaAudioMix.Canal.Efeitos
        };

        internal void SurfaceHit(CostaWorldDamage.Surface surface, Vector3 point, Vector3 normal, bool broken, Vector3 listener)
        {
            if ((listener - point).sqrMagnitude > 56 * 56)
                return;
            particles.Burst(surface, point, normal, broken, Application.isMobilePlatform);
            PlayAt((Cue)((int)Cue.Concrete + (int)surface), point, broken ? .60f : .25f);
        }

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

        private readonly float[] repetirEm = new float[(int)Cue.Batimento + 1];
        private readonly Vector3[] ultimaFonte = new Vector3[(int)Cue.Batimento + 1];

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

        internal void Drive(CostaVehicle vehicle, float throttle, AudioClip amostra, bool nitroActive, bool drifting)
        {
            float speed = vehicle != null ? Mathf.Clamp01(vehicle.TopSpeed > 0f ? vehicle.Speed / vehicle.TopSpeed : 0f) : 0f;
            float load = Mathf.Clamp01(Mathf.Abs(throttle));
            float dt = Mathf.Min(.10f, Time.unscaledDeltaTime);
            float blend = 1f - Mathf.Exp(-8f * dt);
            float volume = 0f;
            float targetPitch = enginePitch;
            float motorZ = 0f;
            if (vehicle != null)
            {
                if (vehicle.TireMask != 0 && vehicle.Speed > 5f && Time.time >= proximaFaisca &&
                    !CostaTvSettings.ReduzirClaroes)
                {
                    proximaFaisca = Time.time + .38f;
                    vehicle.FaiscasDoAro(this);
                }
                TimbreDeMotor timbre = Timbre(vehicle.VisualStyle);
                motorZ = timbre.Posicao;
                int anterior = marchaDoMotor;
                bool mudouDeCarro = motorEmUso != vehicle;
                motorEmUso = vehicle;
                marchaDoMotor = MarchaSonora(speed, mudouDeCarro ? 0 : anterior);
                if (mudouDeCarro)
                    pulsoDaMarcha = 0f;
                else if (marchaDoMotor > anterior && load > .2f && !drifting)
                    pulsoDaMarcha = 1f;
                else
                    pulsoDaMarcha = Mathf.MoveTowards(pulsoDaMarcha, 0f, dt * 6.2f);

                float giro = Mathf.InverseLerp(FaixasDeMarcha[marchaDoMotor],
                    FaixasDeMarcha[marchaDoMotor + 1], speed);
                giro = Mathf.Max(giro * .76f + speed * .21f, load * (drifting ? .76f : .39f));
                targetPitch = Mathf.Clamp(timbre.Base + giro * timbre.Faixa + (nitroActive ? .09f : 0f)
                    - timbre.Queda * pulsoDaMarcha, .58f, 1.58f);
                float corpoDoMotor = vehicle.IsBike ? .86f : 1f;
                volume = (.085f + speed * .095f + load * .125f + (nitroActive ? .028f : 0f))
                    * timbre.Ganho * corpoDoMotor * (1f - .27f * pulsoDaMarcha);
            }
            else
            {
                motorEmUso = null;
                pulsoDaMarcha = 0f;
            }
            engineGain = Mathf.Lerp(engineGain, volume, blend);
            enginePitch = Mathf.Lerp(enginePitch, targetPitch, blend);
            if (vehicle != null)
            {
                AudioClip clip = amostra != null && amostra.loadState == AudioDataLoadState.Loaded
                    ? amostra : Get(vehicle.IsBike ? Cue.BikeEngine : Cue.CarEngine);
                Vector3 motor = vehicle.Root.TransformPoint(new Vector3(0, .60f, motorZ));
                if (!engine.Playing || engineClip != clip)
                    engine.Play(clip, motor, engineGain, 4f, 32f, 84, enginePitch, true, spatialAudio,
                        CostaAudioMix.Canal.Veiculos);
                engineClip = clip;
                float clausura = Mathf.Clamp01(spatialAudio.Enclosure);
                // Cabine e interior reduzem o brilho sem tirar o peso da amostra original.
                bool dentro = (spatialAudio.Listener - vehicle.Root.position).sqrMagnitude < 4.5f;
                engine.AtenuarPeloAr((dentro ? .29f : 0f) + clausura * .22f);
                engine.Move(motor, engineGain, enginePitch);
            }
            else if (engine.Playing)
            {
                if (engineGain <= .003f)
                    engine.Stop();
                else
                    engine.Move(engine.Position, engineGain, enginePitch);
            }
            engine.Update(spatialAudio, blend, .12f);
            if (exhaust != null)
                AtualizarEscapeSonoro(vehicle, engineClip, load, speed, blend);
        }

        private void AtualizarEscapeSonoro(CostaVehicle vehicle, AudioClip clip, float carga, float velocidade, float blend)
        {
            Vector3 pos = exhaust.Position;
            float target = 0f;
            if (vehicle != null && !vehicle.IsBike && clip != null)
            {
                Transform carro = vehicle.Root;
                Vector3 ouvinte = spatialAudio.Listener - carro.position;
                float paraTras = Mathf.Clamp01(.5f - .12f*Vector3.Dot(ouvinte, carro.forward));
                target = engineGain * (.10f + carga*.22f) * Mathf.Lerp(.24f, 1f, paraTras)
                    * (.48f + velocidade*.52f) * (1f-pulsoDaMarcha*.71f);
                pos = carro.TransformPoint(new Vector3(0,.32f,-2.01f));
                if (target > .008f && (!exhaust.Playing || exhaustClip != clip))
                {
                    exhaust.Play(clip,pos,0f,2.8f,25f,104,enginePitch*.92f,true,spatialAudio,CostaAudioMix.Canal.Veiculos);
                    exhaustClip=clip;
                }
            }
            exhaustGain = Mathf.Lerp(exhaustGain,target,blend);
            if (!exhaust.Playing) return;
            if (exhaustGain < .003f && target == 0f) { exhaust.Stop(); return; }
            exhaust.AtenuarPeloAr(.52f);
            exhaust.Move(pos,exhaustGain,enginePitch*.92f);
            exhaust.Update(spatialAudio,blend,.22f);
        }

        private float nextVehicleContact;

        internal void VehicleContact(CostaVehicle vehicle, float speedLoss)
        {
            float now = Time.unscaledTime;
            if (now < nextVehicleContact || speedLoss < 2.5f || vehicle.DriveObstacle == null)
                return;
            nextVehicleContact = now + .30f;
            Vector3 point = vehicle.ImpactPoint, normal = vehicle.ImpactNormal;
            var surface = surfaces.Resolve(vehicle.DriveObstacle);
            if (speedLoss >= 7.5f)
            {
                // One existing pooled burst. Avoid a second metal burst on dirt/wood etc.
                particles.Burst(surface, point, normal, false, Application.isMobilePlatform);
            }
            else
            {
                Vector3 tangential = Vector3.ProjectOnPlane(vehicle.ImpactDirection, normal);
                if (tangential.sqrMagnitude > .03f)
                    particles.SlideDust(point, tangential.normalized,
                        Mathf.Lerp(.17f, .37f, Mathf.InverseLerp(2.5f, 7.5f, speedLoss)), Application.isMobilePlatform);
            }
        }

        internal void Brake(CostaVehicle vehicle, float previousSpeed, float speed)
        {
            float now = Time.time;
            if (previousSpeed < 4f || previousSpeed - speed < 1.8f || now < nextBrake)
                return;
            SomDoPneu(vehicle, Mathf.Lerp(.22f, .57f, Mathf.Clamp01(previousSpeed / 19f)));
            nextBrake = now + 0.33f;
        }

        internal void Skid(CostaVehicle vehicle, float slip, float speed)
        {
            slip = Mathf.Abs(slip);
            if (slip < 5 || speed < 5.5f || Time.time < nextBrake)
                return;
            SomDoPneu(vehicle, Mathf.Lerp(.12f, .36f, Mathf.InverseLerp(5, 13, slip)));
            nextBrake = Time.time + .45f;
        }

        private void SomDoPneu(CostaVehicle vehicle, float ganho)
        {
            Vector3 ponto = vehicle.Root.TransformPoint(new Vector3(0, .27f, -.65f));
            float tom = variation.Next(ref ganho);
            spatialAudio.Play(Get(Cue.Brake), ponto, ganho, 3f, 25f, 115, tom, CostaAudioMix.Canal.Veiculos);
        }

        internal void Release()
        {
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
                amostras[index] = Resources.Load<AudioClip>("Harbor/Foley2026/" + cue);
                if (amostras[index] == null && (cue is Cue.PanelOpen or Cue.PanelClose or Cue.Purchase or Cue.Sale or Cue.DoorOpen or Cue.DoorShut
                    or Cue.Lock or Cue.Concrete or Cue.MetalHit or Cue.Wood or Cue.Glass or Cue.Earth or Cue.Thunder
                    or Cue.Blast or Cue.ReloadOut or Cue.ReloadIn or Cue.ReloadDone))
                    amostras[index] = Resources.Load<AudioClip>("Harbor/Sfx2026/" + cue);
            }
            return amostras[index] != null ? amostras[index] : bank[index] ??= Create(cue);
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

            AudioClip clip = AudioClip.Create("Costa " + cue, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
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
