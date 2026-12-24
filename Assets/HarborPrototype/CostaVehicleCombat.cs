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
        private ParticleSystem chamaDaAvaria, fumacaDaAvaria;
        private Transform brasaFallback, fumacaFallback;
        private static bool consultouMaterialDoIncendio;
        private bool? destrocoApresentado;
        private static Material materialDoIncendio;
        private bool explosaoApresentada;
        private int fuelTankDamage;
        private System.Collections.Generic.List<(Renderer Peca,MaterialPropertyBlock Antes)> pinturaQueimada;
        private System.Collections.Generic.List<Renderer> coletaDaFuligem;
        // Só os carros que chegam a queimar têm backups. A oficina e a
        // mudança de LOD reaproveitam até doze blocos em vez de alocar novos.
        private System.Collections.Generic.Stack<MaterialPropertyBlock> reservaDaFuligem;

        // A carroceria queimada perde cor e brilho. É só a apresentação:
        // mesmos renderers/meshes, nenhum colisor, sem instância de material.
        private void AplicarFuligemDaAvaria()
        {
            if(!Wrecked||shell==null||pinturaQueimada?.Count>0)return;
            pinturaQueimada??=new();
            coletaDaFuligem??=new(32);
            try
            {
                shell.GetComponentsInChildren(true,coletaDaFuligem);
                foreach(var peca in coletaDaFuligem)
                {
                    if(peca==null)continue;
                    if(!CostaDanoVeicular.PainelDeFuligem(peca.name)&&peca!=estadoEscultura?.Pintura)continue;
                    var material=peca.sharedMaterial;
                    if(material==null)continue;
                    if(!material.HasProperty("_BaseColor")&&!material.HasProperty("_Color"))continue;
                    var antes=reservaDaFuligem is {Count:>0}?reservaDaFuligem.Pop():new MaterialPropertyBlock();
                    peca.GetPropertyBlock(antes);
                    pinturaQueimada.Add((peca,antes));
                    peca.GetPropertyBlock(paintBlock);
                    var cor=new Color(.09f,.078f,.069f);
                    if(material.HasProperty("_BaseColor"))paintBlock.SetColor(BaseColor,cor);
                    if(material.HasProperty("_Color"))paintBlock.SetColor("_Color",cor);
                    if(material.HasProperty("_Smoothness"))paintBlock.SetFloat(Smoothness,.12f);
                    if(material.HasProperty("_Metallic"))paintBlock.SetFloat(Metallic,.035f);
                    if(material.HasProperty("_ClearCoatMask"))paintBlock.SetFloat(Coat,0f);
                    peca.SetPropertyBlock(paintBlock);
                    paintBlock.Clear();
                }
            }
            finally{coletaDaFuligem.Clear();}
        }
        private void RestaurarPinturaDaAvaria()
        {
            if(pinturaQueimada==null)return;
            foreach(var (peca,antes) in pinturaQueimada)
            {
                if(peca!=null)peca.SetPropertyBlock(antes.isEmpty?null:antes);
                antes.Clear();
                reservaDaFuligem??=new(8);
                if(reservaDaFuligem.Count<12)reservaDaFuligem.Push(antes);
            }
            pinturaQueimada.Clear();
        }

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
            EnsureFuelFlame(true,frente,tras);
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
                    EnsureFuelFlame(true,0f,1f);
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
            ReporVisualDoIncendioSeNecessario();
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
                AplicarFuligemDaAvaria();
                ApresentarExplosaoVeicular(effects);
                explodedNow = true;
                return true;
            }
            return false;
        }

        internal void ApplyCombatState(int tireMask,int glassMask,bool fuelBurning,bool wrecked,CostaEffects effects,
            bool estadoHistorico=false)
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
                if(brokeMore&&!estadoHistorico)
                    effects?.PlayAt(CostaEffects.Cue.Glass, Root.position + Vector3.up * 1.1f, 0.5f);
            }
            fuelBurning &= !wrecked;
            bool estavaIncendiando = FuelBurning;
            bool estavaDestruido = Wrecked;
            if (fuelBurning != FuelBurning || wrecked != Wrecked)
            {
                bool destruiu=wrecked&&!Wrecked;
                if(!wrecked&&Wrecked)RestaurarPinturaDaAvaria();
                FuelBurning=fuelBurning;
                FuelBurnTimer = fuelBurning ? CostaDanoVeicular.AvisoDeIncendioSegundos : 0f;
                Wrecked = wrecked;
                EnsureFuelFlame(FuelBurning || Wrecked);
                if (destruiu)
                {
                    speed = slip = 0f;
                    SetDamage(Vector2.one);
                    AplicarFuligemDaAvaria();
                }
            }
            if (!fuelBurning && !wrecked && (estavaIncendiando || estavaDestruido || (tireMask == 0 && glassMask == 0)))
                fuelTankDamage = 0;
            ReporVisualDoIncendioSeNecessario();
            // O objeto do anfitrião já pode estar destruído pela simulação, que
            // roda sem áudio. Apresente a explosão uma vez também nessa vista.
            if(Wrecked)
            {
                if(estadoHistorico)explosaoApresentada=true;
                else if(CostaDanoVeicular.ExplosaoAoApresentar(Wrecked,estadoHistorico,explosaoApresentada))
                    ApresentarExplosaoVeicular(effects);
            }
            else explosaoApresentada=false;
        }

        internal void ResetCombat()
        {
            RestaurarPinturaDaAvaria();
            TireMask=0;
            GlassMask = 0;
            FuelBurning = false;
            FuelBurnTimer = 0f;
            Wrecked = false;
            fuelTankDamage = 0;
            explosaoApresentada = false;
            EnsureFuelFlame(false);
            ResetarCosmeticos();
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
            efeitos?.SurfaceHit(CostaWorldDamage.Surface.Glass, ponto, -Root.right, true, ponto);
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

        private void ReporVisualDoIncendioSeNecessario()
        {
            if(!FuelBurning&&!Wrecked||Root==null)return;
            bool existe=fuelFlame!=null;
            if(CostaDanoVeicular.ReporVisualDoIncendio(FuelBurning,Wrecked,existe,existe&&fuelFlame.gameObject.activeSelf))
                EnsureFuelFlame(true);
        }

        private void EnsureFuelFlame(bool active,float? frenteVisual=null,float? trasVisual=null)
        {
            if (!active)
            {
                if(fuelFlame!=null&&fuelFlame.gameObject.activeSelf)
                {
                    // Partículas são World, portanto uma retirada/reparação
                    // não pode reaproveitar a nuvem velha de outra posição.
                    chamaDaAvaria?.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    fumacaDaAvaria?.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                    fuelFlame.gameObject.SetActive(false);
                }
                return;
            }
            if (fuelFlame == null)
            {
                // Novo objeto precisa aplicar a cor/limite/taxa atual, mesmo
                // quando a carroceria já estava destruída no quadro anterior.
                destrocoApresentado=null;
                chamaDaAvaria=fumacaDaAvaria=null;
                brasaFallback=fumacaFallback=null;
                var go = new GameObject("Incêndio visível do veículo");
                go.SetActive(false);
                go.transform.SetParent(Root, false); // Jamais vira para o chão com a carroceria.
                go.transform.localPosition = IsBike ? new(0f, .93f, .21f) : new(0f, 1.21f, .8f);
                fuelFlame = go.transform;
                if (materialDoIncendio == null && !consultouMaterialDoIncendio)
                {
                    consultouMaterialDoIncendio = true;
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
                    // Reserva estilizada só nos dispositivos sem o shader:
                    // não é uma luz nova, nem objeto sólido no mundo.
                    brasaFallback = FormaDoIncendio("Chama simples", luzDeAvaria);
                    fumacaFallback = FormaDoIncendio("Fumaça simples",
                        mapaDaPista.MaterialDeCena(new Color(.13f,.14f,.15f)));
                }
            }
            AtualizarAspectoDoIncendio();
            if(!fuelFlame.gameObject.activeSelf)
            {
                // A posição é amostrada só na ignição, não salta durante
                // a deflagração nem com a deformação posterior do modelo.
                fuelFlame.localPosition=new(0f,IsBike?.93f:1.21f,
                    CostaDanoVeicular.PosicaoVisualDoIncendio(IsBike,frenteVisual??frontDamage,trasVisual??rearDamage));
                fuelFlame.gameObject.SetActive(true);
                if(chamaDaAvaria!=null&&!chamaDaAvaria.isPlaying)chamaDaAvaria.Play(true);
                if(fumacaDaAvaria!=null&&!fumacaDaAvaria.isPlaying)fumacaDaAvaria.Play(true);
            }
        }

        private Transform FormaDoIncendio(string nome, Material material)
        {
            var forma = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            if (forma.TryGetComponent<Collider>(out var collider))
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }
            forma.name = nome;
            forma.transform.SetParent(fuelFlame, false);
            var render = forma.GetComponent<Renderer>();
            render.sharedMaterial = material;
            render.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            render.receiveShadows = false;
            return forma.transform;
        }

        private void AtualizarAspectoDoIncendio()
        {
            if (destrocoApresentado == Wrecked) return;
            destrocoApresentado = Wrecked;
            Ajustar(chamaDaAvaria, false);
            Ajustar(fumacaDaAvaria, true);
            if (brasaFallback != null)
                brasaFallback.localScale = Wrecked ? new(.48f,.61f,.48f) : new(.54f,.92f,.54f);
            if (fumacaFallback != null)
            {
                fumacaFallback.localPosition=Vector3.up*Mathf.Max(Wrecked?.76f:.62f,
                    CostaDanoVeicular.AlturaLocalDaFumaca(IsBike,collisionSize.y)+.14f);
                fumacaFallback.localScale = Wrecked ? new(.73f,.94f,.73f) : new(.39f,.57f,.39f);
            }
            void Ajustar(ParticleSystem sistema, bool fumaca)
            {
                if (sistema == null) return;
                var aspecto = CostaDanoVeicular.VisualDoIncendio(Wrecked, fumaca);
                var main = sistema.main;
                main.maxParticles = aspecto.Limite;
                main.startSize = new(aspecto.Minimo, aspecto.Maximo);
                main.startColor = fumaca
                    ? Wrecked
                        ? new(new Color(.065f,.07f,.08f,.84f), new Color(.17f,.15f,.14f,.86f))
                        : new(new Color(.11f,.13f,.16f,.78f), new Color(.25f,.23f,.22f,.86f))
                    : Wrecked
                        ? new(new Color(.83f,.16f,.045f,.93f), new Color(1f,.57f,.12f,.96f))
                        : new(new Color(1f,.24f,.065f,.95f), new Color(1f,.77f,.19f,.98f));
                var emissao = sistema.emission;
                emissao.rateOverTime = aspecto.Taxa;
            }
        }

        private void CriarParticulasDoIncendio(bool fumaca)
        {
            var obj = new GameObject(fumaca ? "Fumaça da avaria" : "Chamas da avaria");
            obj.transform.SetParent(fuelFlame, false);
            obj.transform.localPosition=Vector3.up*(fumaca?
                CostaDanoVeicular.AlturaLocalDaFumaca(IsBike,collisionSize.y):.05f);
            var system = obj.AddComponent<ParticleSystem>();
            if (fumaca) fumacaDaAvaria = system; else chamaDaAvaria = system;
            var main = system.main;
            main.loop = true;
            main.playOnAwake = true;
            main.cullingMode = ParticleSystemCullingMode.Pause;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = fumaca ? new(1.2f, 1.8f) : new(.48f, .82f);
            main.startSpeed = 0f;
            main.gravityModifier = fumaca ? -.18f : -.35f;
            if(fumaca)
            {
                // Deriva suave da brisa costeira. Mantém os mesmos emissores,
                // vida útil e partículas; a chama permanece no veículo.
                var deriva=system.velocityOverLifetime;
                deriva.enabled=true;
                deriva.space=ParticleSystemSimulationSpace.World;
                deriva.x=new ParticleSystem.MinMaxCurve(.12f,.26f);
                deriva.z=new ParticleSystem.MinMaxCurve(.04f,.14f);
            }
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
            props.SetFloat("_CostaForma", fumaca?2f:4f);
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
