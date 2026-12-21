using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private Renderer[] glassRenderers;
        private Renderer retrovisorEsquerdo, retrovisorDireito;
        private Renderer reflexoRetrovisorEsquerdo, reflexoRetrovisorDireito;
        private readonly Material luzDeAvaria;
        private Transform fuelFlame;
        private static Material materialDoIncendio;
        private bool explosaoApresentada;
        private int fuelTankDamage;
        internal void FaiscasDoAro(CostaEffects efeitos)
        {
            for (int i = 0; i < wheels.Length; i++)
            {
                if ((TireMask & (1 << i)) == 0 || decliveDoPiso[i].y < .5f) continue;
                Vector3 contato = wheels[i].position - Vector3.up * (RaioDaRoda(i) * shell.localScale.y);
                if ((contato - pontoDoPiso[i]).sqrMagnitude > .16f) continue;
                efeitos.SurfaceHit(CostaWorldDamage.Surface.Metal, contato, decliveDoPiso[i], false, Root.position);
                break;
            }
        }

        internal int TireMask { get; private set; }
        internal int GlassMask { get; private set; }
        internal bool FuelBurning { get; private set; }
        internal float FuelBurnTimer { get; private set; }
        internal bool Wrecked { get; private set; }
        internal int SeatCount => IsBike || Servico21(style) ? 2 : 4;

        internal void AvaliarIncendioPorImpacto(float velocidadeNormal) =>
            AvaliarIncendioPorImpacto(velocidadeNormal, frontDamage, rearDamage, ArmorLevel);

        internal void AvaliarIncendioPorImpacto(float velocidadeNormal, float frente, float tras, int blindagem)
        {
            if (FuelBurning || Wrecked || !CostaDanoVeicular.Incendeia(velocidadeNormal, frente, tras, blindagem))
                return;
            FuelBurning = true;
            FuelBurnTimer = CostaDanoVeicular.AvisoDeIncendioSegundos;
            EnsureFuelFlame(true);
        }

        internal static int DanoDaEjecao(float velocidade) =>
            Mathf.RoundToInt(Mathf.Lerp(30f, 65f, Mathf.InverseLerp(15f, 35f, velocidade)));

        private void RegistrarRetrovisor(Renderer peca, string nome)
        {
            float lateral = peca.transform.localPosition.x;
            if (nome == "Mirror")
            {
                if (lateral < 0f) retrovisorEsquerdo = peca;
                else retrovisorDireito = peca;
            }
            else if (Mathf.Abs(lateral) >= .12f)
            {
                if (lateral < 0f) reflexoRetrovisorEsquerdo = peca;
                else reflexoRetrovisorDireito = peca;
            }
        }

        internal Vector3 GetSeatLocalOffset(int seatIndex)
        {
            if (Servico21(style))
                return new Vector3(seatIndex == 1 ? .53f : -.53f, PivoServico21(style).y - .11f,
                    PivoServico21(style).z - .43f);
            if (IsBike)
                return seatIndex == 1 ? new Vector3(0f, 0.90f, -0.78f) : new Vector3(0f, 0.85f, -0.27f);

            return seatIndex switch
            {
                1 => new Vector3(0.48f, 0.92f, 0.12f),     // Front passenger
                2 => new Vector3(-0.36f, 1.38f, -0.42f),   // Rear / sunroof shooter
                3 => new Vector3(0.44f, 1.05f, -0.92f),    // Rear-right / bed shooter
                _ => new Vector3(-0.48f, 0.92f, 0.12f)     // Driver
            };
        }

        internal float LimiteDosPneus(int mascara) => CostaConducao.LimiteAvariado(TopSpeed, CountBits(mascara));

        internal static float TracaoDanificada(int mascara) => CountBits(mascara) >= 3 ? .22f : 1f;

        internal float CombatTopSpeedFactor
        {
            get
            {
                if (Wrecked) return 0f;
                float desgasteDoMotor = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, 1f, frontDamage));
                return 1f - .28f * desgasteDoMotor;
            }
        }

        internal float CombatGripFactor
        {
            get
            {
                int burst = CountBits(TireMask);
                float cargaDaSuspensao = Mathf.Max(frontDamage, rearDamage);
                return Mathf.Max(.25f, (1f - .22f * burst) * (1f - .15f * cargaDaSuspensao));
            }
        }

        internal float CombatSteerDrift
        {
            get
            {
                if (IsBike || TireMask == 0) return 0f;
                int leftBurst = 0, rightBurst = 0;
                for (int i = 0; i < wheels.Length; i++)
                {
                    if ((TireMask & (1 << i)) == 0) continue;
                    if (wheelRest[i].x < 0f) leftBurst++; else rightBurst++;
                }
                float vibracao = Mathf.Sin(Time.time * 31f) * (leftBurst + rightBurst) * 3f;
                return (leftBurst - rightBurst) * 14f + vibracao;
            }
        }

        internal bool TryHitLocalized(Vector3 worldHitPoint, int damage, CostaEffects effects, out string partHit)
        {
            partHit = null;
            if (Wrecked)
                return false;

            Vector3 local = shell.InverseTransformPoint(worldHitPoint);

            // 1. Check Tires
            for (int i = 0; i < wheels.Length; i++)
            {
                if ((TireMask & (1 << i)) != 0)
                    continue;
                if ((local - wheelRest[i]).sqrMagnitude <= 0.52f * 0.52f)
                {
                    if (BulletproofTires)
                    {
                        effects?.PlayAt(CostaEffects.Cue.MetalHit, worldHitPoint, 0.55f);
                        effects?.SurfaceHit(CostaWorldDamage.Surface.Metal, worldHitPoint, (worldHitPoint - Root.position).normalized, false, worldHitPoint);
                        partHit = L("Bulletproof tires held!", "Pneus blindados seguraram!");
                        return true;
                    }
                    TireMask |= 1 << i;
                    ApplyWheelVisual(i, true);
                    ApoiarPneus(0f);
                    effects?.PlayAt(CostaEffects.Cue.MetalHit, worldHitPoint, 0.55f);
                    effects?.SurfaceHit(CostaWorldDamage.Surface.Metal, worldHitPoint, (worldHitPoint - Root.position).normalized, true, worldHitPoint);
                    partHit = L("Tire burst!", "Pneu furado!");
                    return true;
                }
            }

            // 2. Check Windows / Glass (cars)
            if (!IsBike && local.y > 0.80f && local.z > -1.45f && local.z < 1.25f)
            {
                int zone = local.z > 0.35f ? 0 : (local.x < 0f ? 1 : 2);
                if ((GlassMask & (1 << zone)) == 0)
                {
                    GlassMask |= 1 << zone;
                    ApplyGlassVisual();
                    effects?.PlayAt(CostaEffects.Cue.Glass, worldHitPoint, 0.65f);
                    effects?.SurfaceHit(CostaWorldDamage.Surface.Glass, worldHitPoint, (worldHitPoint - Root.position).normalized, true, worldHitPoint);
                    partHit = zone == 0 ? L("Windshield shattered!", "Para-brisa quebrado!")
                        : L("Window shattered!", "Vidro quebrado!");
                    return true;
                }
            }

            // 3. Check Rear Fuel Tank
            bool nearFuelTank = IsBike
                ? (local.z > -0.45f && local.z < 0.45f && local.y > 0.45f)
                : (local.z < -0.90f && Mathf.Abs(local.x) > 0.50f && local.y > 0.22f && local.y < 0.92f);

            if (nearFuelTank && !FuelBurning)
            {
                int danoEfetivo = Mathf.Max(1, Mathf.RoundToInt(damage * CostaBuildExtras.DamageMultiplier(ExtrasMask)));
                fuelTankDamage += danoEfetivo;
                effects?.PlayAt(CostaEffects.Cue.MetalHit, worldHitPoint, 0.5f);
                if (fuelTankDamage >= 35)
                {
                    FuelBurning = true;
                    FuelBurnTimer = CostaDanoVeicular.AvisoDeIncendioSegundos;
                    EnsureFuelFlame(true);
                    effects?.PlayAt(CostaEffects.Cue.Alert, worldHitPoint, 0.6f);
                    partHit = L("Fuel tank leaking fire! Get clear!", "Tanque em chamas! Afaste-se!");
                    return true;
                }
            }

            return false;
        }

        internal bool TickCombat(float dt, CostaEffects effects, out bool explodedNow)
        {
            explodedNow = false;
            if (!FuelBurning)
                return false;

            if (!(dt > 0f) || !float.IsFinite(dt)) return false;
            FuelBurnTimer -= Mathf.Min(.25f, dt);

            if (FuelBurnTimer <= 0f)
            {
                FuelBurning = false;
                Wrecked = true;
                speed = 0f;
                slip = 0f;
                EnsureFuelFlame(true);
                SetDamage(Vector2.one);
                ApresentarExplosaoVeicular(effects);
                explodedNow = true;
                return true;
            }
            return false;
        }

        internal void ApplyCombatState(int tireMask, int glassMask, bool fuelBurning, bool wrecked, CostaEffects effects)
        {
            if (tireMask != TireMask)
            {
                TireMask = tireMask;
                for (int i = 0; i < wheels.Length; i++)
                    ApplyWheelVisual(i, (TireMask & (1 << i)) != 0);
                ApoiarPneus(0f);
            }
            if (glassMask != GlassMask)
            {
                bool brokeMore = (glassMask & ~GlassMask) != 0;
                GlassMask = glassMask;
                ApplyGlassVisual();
                if (brokeMore)
                    effects?.PlayAt(CostaEffects.Cue.Glass, Root.position + Vector3.up * 1.1f, 0.5f);
            }
            fuelBurning &= !wrecked;
            if (fuelBurning != FuelBurning || wrecked != Wrecked)
            {
                bool destruiu = wrecked && !Wrecked;
                FuelBurning = fuelBurning;
                FuelBurnTimer = fuelBurning ? CostaDanoVeicular.AvisoDeIncendioSegundos : 0f;
                Wrecked = wrecked;
                EnsureFuelFlame(FuelBurning || Wrecked);
                if (destruiu)
                {
                    speed = slip = 0f;
                    SetDamage(Vector2.one);
                }
            }
            // O objeto do anfitrião já pode estar destruído pela simulação, que
            // roda sem áudio. Apresente a explosão uma vez também nessa vista.
            if (Wrecked) ApresentarExplosaoVeicular(effects);
            else explosaoApresentada = false;
        }

        internal void ResetCombat()
        {
            TireMask = 0;
            GlassMask = 0;
            FuelBurning = false;
            FuelBurnTimer = 0f;
            Wrecked = false;
            fuelTankDamage = 0;
            explosaoApresentada = false;
            EnsureFuelFlame(false);
            for (int i = 0; i < wheels.Length; i++)
                ApplyWheelVisual(i, false);
            ApoiarPneus(0f);
            ApplyGlassVisual();
        }

        private void ApplyWheelVisual(int index, bool burst)
        {
            if (index < 0 || index >= wheels.Length || wheels[index] == null)
                return;
            wheels[index].localScale = burst ? new Vector3(.86f, RaioFurado, RaioFurado) : Vector3.one;
        }

        internal bool RetrovisorApto(int posicao) => !Wrecked && (posicao == 0 ||
            frontDamage < .62f || (GlassMask & (posicao < 0 ? 2 : 4)) == 0);

        private void AtualizarRetrovisoresDanificados()
        {
            if (retrovisorEsquerdo != null)
                retrovisorEsquerdo.enabled = frontDamage < .62f || (GlassMask & 2) == 0;
            if (reflexoRetrovisorEsquerdo != null)
                reflexoRetrovisorEsquerdo.enabled = RetrovisorApto(-1);
            if (retrovisorDireito != null)
                retrovisorDireito.enabled = frontDamage < .62f || (GlassMask & 4) == 0;
            if (reflexoRetrovisorDireito != null)
                reflexoRetrovisorDireito.enabled = RetrovisorApto(1);
        }

        internal void QuebrarJanelaDoCondutor(CostaEffects efeitos)
        {
            if ((GlassMask & 2) != 0) return;
            GlassMask |= 2;
            ApplyGlassVisual();
            Vector3 ponto = Root.TransformPoint(-.93f, 1.13f, 0f);
            efeitos.SurfaceHit(CostaWorldDamage.Surface.Glass, ponto, -Root.right, true, ponto);
        }

        private void ApplyGlassVisual()
        {
            AtualizarRetrovisoresDanificados();
            if (glassRenderers == null)
                return;
            bool shattered = RetiradoDoFluxo && (GlassMask & 2) != 0 || (GlassMask & 1) != 0 || CountBits(GlassMask) >= 2;
            for (int i = 0; i < glassRenderers.Length; i++)
            {
                if (glassRenderers[i] != null)
                    glassRenderers[i].enabled = !shattered;
            }
        }

        private void ApresentarExplosaoVeicular(CostaEffects efeitos)
        {
            if (efeitos == null || explosaoApresentada) return;
            explosaoApresentada = true;
            efeitos.Explosion(Root.position + Vector3.up * .85f);
        }

        private void EnsureFuelFlame(bool active)
        {
            if (!active)
            {
                if (fuelFlame != null) fuelFlame.gameObject.SetActive(false);
                return;
            }
            if (fuelFlame == null)
            {
                var go = new GameObject("Incêndio visível do veículo");
                go.SetActive(false);
                go.transform.SetParent(Root, false); // Jamais vira para o chão com a carroceria.
                go.transform.localPosition = IsBike ? new(0f, .93f, .21f) : new(0f, 1.21f, .8f);
                fuelFlame = go.transform;
                if (materialDoIncendio == null)
                {
                    var shader = Resources.Load<Shader>("Harbor/ImpactParticle");
                    if (shader != null && shader.isSupported)
                        materialDoIncendio = new Material(shader) { name = "Costa: fogo e fumaça" };
                }
                if (materialDoIncendio != null)
                {
                    CriarParticulasDoIncendio(fumaca: false);
                    CriarParticulasDoIncendio(fumaca: true);
                }
                else
                {
                    var brasa = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    if (brasa.TryGetComponent<Collider>(out var collider))
                    {
                        collider.enabled = false;
                        Object.Destroy(collider);
                    }
                    brasa.transform.SetParent(fuelFlame, false);
                    brasa.transform.localScale = new(.54f, .92f, .54f);
                    brasa.GetComponent<Renderer>().sharedMaterial = luzDeAvaria;
                }
            }
            fuelFlame.gameObject.SetActive(true);
        }

        private void CriarParticulasDoIncendio(bool fumaca)
        {
            var obj = new GameObject(fumaca ? "Fumaça da avaria" : "Chamas da avaria");
            obj.transform.SetParent(fuelFlame, false);
            obj.transform.localPosition = Vector3.up * (fumaca ? .34f : .05f);
            var system = obj.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = fumaca ? 12 : 18;
            main.startLifetime = fumaca ? new(1.2f, 1.8f) : new(.48f, .82f);
            main.startSpeed = 0f;
            main.gravityModifier = fumaca ? -.18f : -.35f;
            main.startSize = fumaca ? new(.36f, .65f) : new(.34f, .72f);
            main.startColor = fumaca
                ? new(new Color(.11f, .13f, .16f, .78f), new Color(.25f, .23f, .22f, .86f))
                : new(new Color(1f, .24f, .065f, .95f), new Color(1f, .77f, .19f, .98f));
            var emission = system.emission;
            emission.rateOverTime = fumaca ? 7f : 17f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = fumaca ? .24f : .32f;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(.85f, 0), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(0f, 1) });
            var cores = system.colorOverLifetime;
            cores.enabled = true;
            cores.color = new ParticleSystem.MinMaxGradient(fade);
            var volumes = system.sizeOverLifetime;
            volumes.enabled = true;
            volumes.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, fumaca ? .65f : 1f, 1f, fumaca ? 2.4f : .35f));
            var visual = obj.GetComponent<ParticleSystemRenderer>();
            visual.sharedMaterial = materialDoIncendio;
            visual.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            visual.receiveShadows = false;
            var props = new MaterialPropertyBlock();
            props.SetFloat("_CostaForma", 2f);
            visual.SetPropertyBlock(props);
        }

        private static int CountBits(int mask)
        {
            int c = 0;
            while (mask != 0) { mask &= mask - 1; c++; }
            return c;
        }
    }
}
