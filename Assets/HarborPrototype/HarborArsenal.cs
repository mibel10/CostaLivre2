using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class HarborArsenal : IDisposable
    {
        private sealed class Weapon
        {
            internal readonly string Name;
            internal readonly int Capacity;
            internal readonly int Damage;
            internal readonly int Pellets;
            internal readonly float Range;
            internal readonly float Interval;
            internal readonly float Spread;
            internal readonly float ReloadTime;
            internal readonly float AimFov;
            internal readonly bool Automatic;
            internal int Loaded;
            internal Transform Model;
            internal Transform Muzzle;
            internal AudioClip Shot;

            internal Weapon Copy() => (Weapon)MemberwiseClone();

            internal Weapon(string name, int capacity, int damage, int pellets, float range, float interval,
                float spread, float reloadTime, float aimFov, bool automatic)
            {
                Name = name;
                Capacity = capacity;
                Damage = damage;
                Pellets = pellets;
                Range = range;
                Interval = interval;
                Spread = spread;
                ReloadTime = reloadTime;
                AimFov = aimFov;
                Automatic = automatic;
            }
        }

        internal const int Knife = 5;
        internal const int KnifeMask = 1 << Knife;
        internal const float KnifeSwingTime = 0.33f;
        internal const float KnifeHitHeight = 1.13f;
        internal const float NormalSprintSpeed = 7.9f;
        internal const float NormalWalkSpeed = 4.15f;
        internal const float AimWalkSpeed = 2.65f;
        internal static readonly string[] WeaponNames = { "Pistol", "Shotgun", "SMG", "Rifle", "Sniper", "Knife" };
        private static readonly float[] ModelLengths = { 0.31f, 0.77f, 0.49f, 0.68f, 0.91f };
        internal static Vector3 PosicaoVisualDoClarao(int slot) => new(0, .026f, ModelLengths[slot]);
        private static readonly Color[] ModelColors =
        {
            new(0.27f, 0.29f, 0.30f), new(0.35f, 0.28f, 0.21f),
            new(0.26f, 0.29f, 0.29f), new(0.25f, 0.28f, 0.23f), new(0.27f, 0.30f, 0.32f)
        };

        private static readonly Weapon[] weaponRules =
        {
            new("Pistol", 12, 32, 1, 36, 0.25f, 0.009f, 1.05f, 53, false),
            new("Shotgun", 5, 19, 8, 19, 0.72f, 0.065f, 1.55f, 57, false),
            new("SMG", 24, 18, 1, 29, 0.082f, 0.028f, 1.35f, 54, true),
            new("Rifle", 20, 33, 1, 62, 0.155f, 0.016f, 1.55f, 46, true),
            new("Sniper", 4, 115, 1, 100, 1.05f, 0.002f, 1.8f, 27, false),
            new("Knife", 0, 40, 1, 1.75f, 0.55f, 0, 0, 66, false)
        };

        internal static (float range, float interval, int damage, int magazine, float reload, int pellets, float spread) ShotRules(int index)
        {
            if (index < 0 || index >= weaponRules.Length) return default;
            Weapon weapon = weaponRules[index];
            return (weapon.Range, weapon.Interval, weapon.Damage, weapon.Capacity, weapon.ReloadTime, weapon.Pellets, weapon.Spread);
        }

        private readonly Weapon[] weapons = System.Array.ConvertAll(weaponRules, rule => rule.Copy());
        private readonly Transform mount;
        private readonly Transform flash;
        private readonly Renderer flashRenderer;
        private readonly MaterialPropertyBlock flashColor = new();
        private readonly Light muzzleLight;
        private readonly LineRenderer tracer;
        private readonly Material tracerMaterial;
        private readonly CostaJobs economy;
        private readonly CostaReloadMotion reloadMotion = new();
        private int slot = -1;
        private int heavy = -1;
        private int? onlineWeapons;
        private bool loanerPistol;
        private bool[] hostReloading;
        private float nextShot;
        private float reloadedAt;
        private float duracaoDaRecarga;
        private CostaConfirmacaoRecarga recargaConfirmada;
        private float flashUntil, showTracerFor, widthOnShot;
        private CostaEcoDeAcao ecoDeAcao;
        private float reacaoDeBaixaAte;
        private float knifeSwingUntil;
        private CostaRecuoVisual recuoVisual;
        private CostaRecuoDeCamera recuoCamera;
        private CostaPulsoDisparo pulsoDisparo;
        internal Func<Vector3, Vector3, int, float, bool> AcertoInicialDaCampanha;
        private bool recuoParaEsquerda;

        private Weapon Current => weapons[slot];

        internal int Slot => slot;
        internal bool Armed => slot >= 0;
        internal bool KnifeEquipped => slot == Knife;
        internal bool HasFirearm => Armed && !KnifeEquipped;
        internal float KnifeSwing => KnifeEquipped && Time.time < knifeSwingUntil
            ? 1f - (knifeSwingUntil - Time.time) / KnifeSwingTime : -1;
        internal static bool IsHeavy(int index) => index > 0 && index < Knife;
        internal static float SprintSpeed(int index) => index == Knife ? 9.2f : NormalSprintSpeed;
        internal static float WalkSpeed(int index, bool aiming) =>
            aiming ? (IsHeavy(index) ? 2.35f : AimWalkSpeed) : IsHeavy(index) ? 3.65f : NormalWalkSpeed;
        internal static float GaitSpeed(int index, bool running, bool aiming, bool crouched) =>
            running ? SprintSpeed(index) / NormalSprintSpeed : crouched ? 0.55f
                : aiming ? 0.79f * WalkSpeed(index, true) / AimWalkSpeed : WalkSpeed(index, false) / NormalWalkSpeed;
        internal bool Owned(int index)
        {
            return index == Knife || index >= 0 && index < Knife
                && (onlineWeapons.HasValue ? (onlineWeapons.Value & (1 << index)) != 0
                    : economy.OwnsWeapon(index) || index == 0 && loanerPistol);
        }

        internal int Heavy => Owned(heavy) ? heavy : FirstHeavy();

        internal void SetLoanerPistol(bool enabled)
        {
            if (loanerPistol == enabled)
                return;
            loanerPistol = enabled;
            if (enabled && !HasFirearm && Heavy < 0)
            {
                weapons[0].Loaded = weapons[0].Capacity;
                Select(0);
            }
            else if (Armed && !Owned(slot))
            {
                Select(Heavy >= 0 ? Heavy : Knife);
            }
        }

        internal void SetOnlineWeapons(int? mask)
        {
            if (onlineWeapons == mask)
                return;
            if (onlineWeapons.HasValue != mask.HasValue)
            {
                CancelarRecarga();
                recargaConfirmada = default;
                hostReloading = null;
            }
            onlineWeapons = mask;
            if (!Owned(heavy))
                heavy = FirstHeavy();
            if (!Armed || !Owned(slot))
            {
                SelectDefault();
            }
        }
        internal void GuardarPenteDoReplay(int[] destino)
        {
            if (onlineWeapons.HasValue || destino == null) return;
            for (int i = 0; i < Mathf.Min(destino.Length, weapons.Length); i++)
                destino[i] = weapons[i].Loaded;
        }

        internal void RestaurarPenteDoReplay(int[] origem, int arma, int armaPesada)
        {
            if (onlineWeapons.HasValue || origem == null) return;
            CancelarRecarga();
            for (int i = 0; i < Mathf.Min(origem.Length, weapons.Length); i++)
                weapons[i].Loaded = Mathf.Clamp(origem[i], 0, weapons[i].Capacity);
            Select(arma);
            heavy = IsHeavy(armaPesada) && Owned(armaPesada) ? armaPesada : FirstHeavy();
        }

        internal int Loaded => Armed ? Current.Loaded : 0;
        internal int Capacity => Armed ? Current.Capacity : 0;
        internal float AimFov => Armed ? Current.AimFov : 66f;
        internal float RecuoDeCamera => HasFirearm ? recuoCamera.Amostrar(Time.unscaledTime) : 0f;
        internal RaycastHit? AcertoCentral { get; private set; }
        internal Vector3 ShotDirection { get; private set; }
        internal float ReloadSpeed { get; set; } = 1f;
        internal float EstabilidadeMira { get; set; } = 1f;
        internal float ReloadProgress => HasFirearm && !onlineWeapons.HasValue
            ? CostaTempoRecarga.Progresso(reloadedAt, Time.time, duracaoDaRecarga) : -1;
        internal bool Reloading => Armed && (onlineWeapons.HasValue ? hostReloading?[slot] == true : reloadedAt > 0);
        internal void SyncAmmo(int[] loaded, bool[] reloading)
        {
            hostReloading = reloading;
            if (loaded == null) return;
            for (int i = 0; i < weapons.Length && i < loaded.Length; i++)
                weapons[i].Loaded = loaded[i];
        }
        internal bool HitVisible => ecoDeAcao.Atual(Time.unscaledTime) is
            CostaEcoDeAcao.Marca.Acerto or CostaEcoDeAcao.Marca.Baixa;
        internal CostaEcoDeAcao.Quadro RetornoDeAcao(bool reduzirMovimento) =>
            ecoDeAcao.Amostrar(Time.unscaledTime, reduzirMovimento || CostaTvSettings.ReduzirClaroes);
        internal bool ReacaoDeBaixaAtiva => Time.time < reacaoDeBaixaAte;

        internal HarborArsenal(HarborBlockout harbor, Transform playerModel, Shader shader, CostaJobs economy)
        {
            this.economy = economy;
            mount = new GameObject("Weapon mount").transform;
            mount.SetParent(playerModel, false);
            mount.localPosition = new Vector3(0.31f, 1.24f, 0.22f);

            for (int i = 0; i < weapons.Length; i++)
            {
                Weapon weapon = weapons[i];
                weapon.Model = new GameObject(weapon.Name).transform;
                weapon.Model.SetParent(mount, false);
                weapon.Muzzle = BuildModel(harbor, weapon.Model, i);
                weapon.Shot = MakeShot(weapon.Name, i);
            }

            flash = harbor.WeaponFlash(mount);
            flashRenderer = flash.GetComponent<Renderer>();
            muzzleLight = flash.gameObject.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.range = 6f;
            muzzleLight.intensity = 2.2f;
            muzzleLight.color = HarborBlockout.Amber;
            muzzleLight.shadows = LightShadows.None;
            muzzleLight.enabled = false;
            tracer = new GameObject("Shot tracer").AddComponent<LineRenderer>();
            tracer.transform.SetParent(mount, false);
            tracer.useWorldSpace = true;
            tracer.startWidth = 0.025f;
            tracer.endWidth = 0.012f;
            tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tracer.receiveShadows = false;
            tracerMaterial = new Material(shader);
            tracerMaterial.color = HarborBlockout.Amber;
            tracerMaterial.EnableKeyword("_EMISSION");
            tracerMaterial.SetColor("_EmissionColor", new Color(1.5f, 0.73f, 0.21f));
            tracer.sharedMaterial = tracerMaterial;
            Reset();
        }

        internal static Transform BuildModel(HarborBlockout harbor, Transform parent, int index)
        {
            if (index == Knife)
            {
                Color grip = new(0.16f, 0.19f, 0.17f);
                harbor.Model(parent, "Knife grip", grip, new(-0.07f, 0.014f, -0.018f, 0.018f),
                    new(-0.05f, 0.019f, -0.022f, 0.022f), new(0.063f, 0.018f, -0.022f, 0.022f));
                harbor.Part(parent, PrimitiveType.Cube, "Knife guard", new(0, 0, 0.065f), new(0.061f, 0.048f, 0.018f), grip);
                harbor.Model(parent, "Knife blade", new Color(0.68f, 0.72f, 0.74f),
                    new(0.071f, 0.006f, -0.024f, 0.024f), new(0.22f, 0.005f, -0.024f, 0.019f),
                    new(0.31f, 0.001f, 0.006f, 0.008f));
                return parent;
            }
            return harbor.WeaponModel(parent, index, ModelLengths[index], ModelColors[index]);
        }

        internal void SuprirCarregadores()
        {
            foreach (Weapon weapon in weapons)
                weapon.Loaded = weapon.Capacity;
        }

        internal void Reset()
        {
            pulsoDisparo = default;
            SuprirCarregadores();
            CancelarRecarga();
            nextShot = 0;
            ecoDeAcao = default;
            reacaoDeBaixaAte = 0f;
            knifeSwingUntil = 0;
            recuoVisual = default;
            recuoCamera = default;
            AcertoCentral = null;
            HideEffects();
            SelectDefault();
        }

        internal void Select(int index)
        {
            if (index == slot || index != -1 && !Owned(index))
                return;

            CancelarRecarga();
            if (IsHeavy(index))
                heavy = index;
            slot = index;
            reloadMotion.Attach(index >= 0 && index < Knife ? weapons[index].Model : null, index);
            pulsoDisparo = default;
            knifeSwingUntil = 0;
            recuoVisual = default;
            recuoCamera = default;
            AcertoCentral = null;
            for (int i = 0; i < weapons.Length; i++)
                weapons[i].Model.gameObject.SetActive(i == slot);
            HideEffects();
        }

        private void SelectDefault() => Select(Owned(0) ? 0 : Heavy >= 0 ? Heavy : Knife);

        internal void SelectHeavy()
        {
            int candidate = Heavy;
            if (candidate >= 1 && Slot != candidate)
                Select(candidate);
        }

        private int FirstHeavy()
        {
            for (int i = 1; i < Knife; i++)
                if (Owned(i))
                    return i;
            return -1;
        }

        internal void Cycle(int direction)
        {
            // Indices: 0 = Pistol, 1 = Heavy, 2 = Knife, 3 = Unarmed (-1)
            int current = slot < 0 ? 3 : slot == Knife ? 2 : IsHeavy(slot) ? 1 : 0;
            for (int offset = 1; offset <= 4; offset++)
            {
                int index = (current + direction * offset + 4) % 4;
                int candidate = index == 3 ? -1 : index == 0 ? 0 : index == 1 ? Heavy : Knife;
                if (candidate == -1 || Owned(candidate))
                {
                    Select(candidate);
                    return;
                }
            }
        }

        internal void SetVisible(bool visible)
        {
            mount.gameObject.SetActive(visible);
            if (!visible)
            {
                reloadMotion.OcultarPose();
                HideEffects();
            }
        }

        internal void Reload()
        {
            if (!onlineWeapons.HasValue && HasFirearm && Current.Loaded < Current.Capacity)
            {
                float fatorTatico = Current.Loaded > 0 ? 0.72f : 1f;
                float duracao = (Current.ReloadTime * fatorTatico) / Mathf.Max(.05f, ReloadSpeed);
                if (CostaTempoRecarga.Iniciar(ref reloadedAt, Time.time, duracao))
                    duracaoDaRecarga = duracao;
            }
        }

        internal void CancelarRecarga()
        {
            reloadedAt = 0f;
            reloadMotion.Interromper();
        }

        internal void CompletarRecargaSolo(CostaEffects effects, bool audivel = true)
        {
            if (onlineWeapons.HasValue || !HasFirearm || !CostaTempoRecarga.Completar(ref reloadedAt, Time.time))
                return;
            Current.Loaded = Current.Capacity;
            reloadMotion.Interromper();
            if (audivel)
                effects.PlayAt(CostaEffects.Cue.ReloadDone, mount.position, .46f);
        }

        internal void ConfirmarRecargaOnline(int numero, int arma, bool sincronizar, bool audivel, CostaEffects effects)
        {
            if (sincronizar)
                recargaConfirmada.Sincronizar(numero);
            else if (recargaConfirmada.Receber(numero) && HasFirearm && arma == slot)
            {
                reloadMotion.Interromper();
                if (audivel)
                    effects.PlayAt(CostaEffects.Cue.ReloadDone, mount.position, .46f);
            }
        }

        internal bool Update(Camera camera, HarborCharacter body, float pitch, bool triggerPressed, bool triggerHeld, bool aiming, bool crouching,
            Action<RaycastHit, int, bool> applyHit, CostaEffects effects, float onlineReload, bool canPoseReload, Vector3 peek = default, bool moving = false, bool running = false)
        {
            if (!Armed)
                return false;
            CompletarRecargaSolo(effects);
            float progress = onlineWeapons.HasValue ? onlineReload : ReloadProgress;
            if (!reloadMotion.Apply(progress, body, mount, effects,
                animar: canPoseReload && mount.gameObject.activeInHierarchy, audivel: canPoseReload))
            {
                Vector3 impulso = KnifeEquipped ? Vector3.zero : recuoVisual.Amostrar(Time.unscaledTime);
                Quaternion postura = mount.parent.rotation * Quaternion.Euler(KnifeEquipped ? 20f : pitch, 0, 0);
                Vector3 recuoModelo = postura * new Vector3(impulso.z * .028f, -impulso.x * .019f, impulso.x * .076f);
                mount.SetPositionAndRotation(body.WeaponHand + recuoModelo,
                    postura * Quaternion.Euler(impulso.x * 13f, impulso.z * 10f, -impulso.z * 6f));
            }
            Weapon weapon = Current;
            if (!(weapon.Automatic ? triggerHeld : triggerPressed) || Reloading || Time.time < nextShot)
                return false;
            var resposta = CostaRespostaArma.Para(slot);
            AcertoCentral = null;
            if (KnifeEquipped)
            {
                nextShot = Time.time + weapon.Interval;
                knifeSwingUntil = Time.time + KnifeSwingTime;
                effects.PlayShot(weapon.Shot, mount.position, resposta.Volume, melee: true);
                RegistrarRecuo(resposta, aiming);
                ShotDirection = mount.parent.forward;
                Vector3 knifeOrigin = mount.parent.position + Vector3.up * KnifeHitHeight;
                const float raioDaFaca = .42f;
                if (!onlineWeapons.HasValue &&
                    AcertoInicialDaCampanha?.Invoke(knifeOrigin, ShotDirection, weapon.Damage, raioDaFaca) == true)
                    return true;
                if (Physics.SphereCast(knifeOrigin, raioDaFaca, ShotDirection, out RaycastHit strike, weapon.Range,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                {
                    AcertoCentral = strike;
                    if (!onlineWeapons.HasValue)
                        applyHit(strike, weapon.Damage, true);
                }
                return true;
            }
            if (weapon.Loaded == 0)
            {
                Reload();
                return false;
            }

            if (!onlineWeapons.HasValue)
                weapon.Loaded--;
            nextShot = Time.time + weapon.Interval;

            Ray view = camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0));
            Vector3 muzzle = weapon.Muzzle.position;
            effects.PlayShot(weapon.Shot, muzzle, resposta.Volume);
            effects.PlayLocalShotLayer(muzzle, resposta.Volume, weapon.Pellets > 1 || slot == 4);
            RegistrarRecuo(resposta, aiming);
            float fatorEstabilidade = Mathf.Clamp(EstabilidadeMira, 0.8f, 1.6f);
            recuoCamera.Disparar(resposta.RecuoDeMira / fatorEstabilidade, resposta.Recuperacao, aiming, Time.unscaledTime);
            // Start collision checks at the shoulder so the visual barrel cannot bypass cover.
            Vector3 origin = mount.parent.position + Vector3.up * (crouching ? 0.90f : 1.22f);
            if (peek != Vector3.zero && !Physics.Linecast(origin, origin + peek,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                origin += peek;
            Vector3 aimPoint = Physics.Raycast(view, out RaycastHit aimHit, weapon.Range,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)
                ? aimHit.point : view.GetPoint(weapon.Range);
            Vector3 forward = (aimPoint - origin).normalized;
            if (Vector3.Dot(forward, view.direction) <= 0.1f)
                forward = view.direction;

            ShotDirection = forward;
            Vector3 tracerEnd = origin + forward * weapon.Range;
            int visualPellets = onlineWeapons.HasValue ? 1 : weapon.Pellets;
            float cone = onlineWeapons.HasValue ? 0f :
                pulsoDisparo.Disparar(slot, Time.time, weapon.Spread, moving, running, crouching) / fatorEstabilidade;
            bool firstHit = true;
            for (int i = 0; i < visualPellets; i++)
            {
                Vector2 scatter = onlineWeapons.HasValue ? Vector2.zero : Scatter(i, weapon.Pellets, cone, aiming);
                Vector3 direction = (forward + camera.transform.right * scatter.x + camera.transform.up * scatter.y).normalized;
                if (!onlineWeapons.HasValue && AcertoInicialDaCampanha?.Invoke(origin, direction, weapon.Damage, 0f) == true)
                {
                    firstHit = false;
                    if (i == 0)
                        tracerEnd = origin;
                    continue;
                }
                if (Physics.Raycast(origin, direction, out RaycastHit hit, weapon.Range,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                {
                    if (!onlineWeapons.HasValue)
                        applyHit(hit, weapon.Damage, firstHit);
                    firstHit = false;
                    if (i == 0)
                    {
                        AcertoCentral = hit;
                        tracerEnd = hit.point;
                    }
                }
            }

            if (Vector3.Dot(tracerEnd - muzzle, forward) > 0.08f)
            {
                flash.position = muzzle;
                resposta.AplicarClarao(flash, flashRenderer, flashColor);
                bool claros = !CostaTvSettings.ReduzirClaroes;
                flash.gameObject.SetActive(claros);
                muzzleLight.color = resposta.Cor;
                muzzleLight.intensity = Mathf.Min(2.2f, resposta.EscalaClarao.x * 16f);
                muzzleLight.enabled = claros && !Application.isMobilePlatform;
                widthOnShot = resposta.LarguraRastro;
                tracer.startWidth = widthOnShot;
                tracer.endWidth = resposta.LarguraRastro * .48f;
                tracerMaterial.color = resposta.Cor;
                tracerMaterial.SetColor("_EmissionColor", resposta.Cor * 1.5f);
                tracer.SetPosition(0, muzzle);
                tracer.SetPosition(1, tracerEnd);
                tracer.enabled = true;
                showTracerFor = Mathf.Max(.065f, resposta.DuracaoClarao * 1.35f);
                flashUntil = Time.unscaledTime + showTracerFor;
            }
            return true;
        }

        private void RegistrarRecuo(CostaRespostaArma resposta, bool aiming)
        {
            recuoParaEsquerda = !recuoParaEsquerda;
            recuoVisual.Disparar(resposta, Time.unscaledTime, aiming, recuoParaEsquerda);
        }

        internal static Vector2 Scatter(int pellet, int pellets, float spread, bool aiming) =>
            pellets > 1 && pellet == 0 ? Vector2.zero
                : UnityEngine.Random.insideUnitCircle * (aiming && pellets == 1 ? spread * 0.35f : spread);

        internal void ShowHit(bool kill = false, bool comReacao = true)
        {
            ecoDeAcao.Registrar(kill ? CostaEcoDeAcao.Marca.Baixa :
                CostaEcoDeAcao.Marca.Acerto, Time.unscaledTime);
            if (kill && comReacao)
                reacaoDeBaixaAte = Time.time + .28f;
        }

        internal void ShowBlock() => ecoDeAcao.Registrar(CostaEcoDeAcao.Marca.Bloqueio, Time.unscaledTime);

        internal void MostrarRecusa(CostaJanelaDeAcao.Restricao restricao) =>
            ecoDeAcao.Registrar(restricao == CostaJanelaDeAcao.Restricao.EmCobertura
                ? CostaEcoDeAcao.Marca.Cobertura : CostaEcoDeAcao.Marca.Aguarde, Time.unscaledTime);

        // A apresentação continua mesmo quando o jogador larga a mira no carro,
        // abre um menu ou sai do fluxo de disparo. Não consome entrada nem munição.
        internal void AtualizarEfeitosDeDisparo(float agora)
        {
            if (flashUntil <= 0f)
                return;
            float fase = CostaRastroDeDisparo.Fase(flashUntil, agora, showTracerFor);
            if (fase <= 0f)
            {
                HideEffects();
                return;
            }

            tracer.startWidth = widthOnShot * (.15f + .85f * fase);
            tracer.endWidth = tracer.startWidth * .22f;
            if (flash.gameObject.activeSelf && (fase < .52f || CostaTvSettings.ReduzirClaroes))
            {
                flash.gameObject.SetActive(false);
                muzzleLight.enabled = false;
            }
        }

        internal void HideEffects()
        {
            flashUntil = 0f;
            flash.gameObject.SetActive(false);
            if (muzzleLight != null) muzzleLight.enabled = false;
            tracer.enabled = false;
        }

        public void Dispose()
        {
            foreach (Weapon weapon in weapons)
                ReleaseShot(weapon.Shot);
            if (tracer != null) UnityEngine.Object.Destroy(tracer.gameObject);
            if (mount != null) UnityEngine.Object.Destroy(mount.gameObject);
            if (flash != null) UnityEngine.Object.Destroy(flash.gameObject);
            if (tracerMaterial != null) UnityEngine.Object.Destroy(tracerMaterial);
        }

        private static readonly string[] NomesDeDisparo =
            { "ShotSidearm", "ShotScatter", "ShotCompact", "ShotCarbine", "ShotLong" };
        private static readonly AudioClip[] Disparos = new AudioClip[NomesDeDisparo.Length];
        private static readonly bool[] DisparosConsultados = new bool[NomesDeDisparo.Length];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void LimparDisparos()
        {
            System.Array.Clear(Disparos, 0, Disparos.Length);
            System.Array.Clear(DisparosConsultados, 0, DisparosConsultados.Length);
        }

        internal static void ReleaseShot(AudioClip clip)
        {
            if (clip != null && System.Array.IndexOf(Disparos, clip) < 0)
                UnityEngine.Object.Destroy(clip);
        }

        internal static AudioClip MakeShot(string name, int index)
        {
            if ((uint)index < (uint)NomesDeDisparo.Length)
            {
                if (!DisparosConsultados[index])
                {
                    DisparosConsultados[index] = true;
                    Disparos[index] = Resources.Load<AudioClip>("Harbor/Sfx2026/" + NomesDeDisparo[index]);
                }
                if (Disparos[index] != null)
                    return Disparos[index];
            }
            const int rate = 22050;
            const int sampleCount = 2600;
            AudioClip clip = AudioClip.Create(name + " shot", sampleCount, 1, rate, false);
            float[] samples = new float[sampleCount];
            System.Random noise = new(43 + index);
            var resposta = CostaRespostaArma.Para(index);
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float burst = (float)(noise.NextDouble() * 2 - 1) * Mathf.Exp(-t * (index == Knife ? 80 : 78 - resposta.Cauda * 38));
                float body = Mathf.Sin(2 * Mathf.PI * (resposta.Tom * t - 190 * t * t)) * Mathf.Exp(-t * 36);
                float brilho = Mathf.Sin(2 * Mathf.PI * resposta.Tom * 3.1f * t) * Mathf.Exp(-t * 116);
                float envelope = Mathf.Min(1f, i / 9f) * Mathf.Clamp01((sampleCount - i) / 190f);
                samples[i] = index == Knife
                    ? burst * 0.27f * Mathf.Sin(Mathf.PI * i / sampleCount)
                    : (burst * .43f + body * (.19f + resposta.Cauda * .23f) + brilho * (.17f - resposta.Cauda * .14f))
                        * envelope;
            }
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
