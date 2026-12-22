using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.Profiling;

namespace CostaLivre
{
    /// <summary>
    /// Universal NPC reaction, health, bleeding, procedural death fall, vehicle launch, and Rob Run intimidation component.
    /// Attached to all NPCs so shooting, stabbing, threatening, and vehicle impacts work uniformly.
    /// </summary>
    internal sealed class CostaNpcReactions : MonoBehaviour
    {
        internal enum SurrenderState
        {
            None,
            HandsUp,
            Kneeling,
            CallingPolice,
            Fleeing
        }

        private const float DeathDespawnDelay = 9f;
        private const float StaggerDuration = 0.28f;
        private static readonly ProfilerMarker BehaviorStepMarker = new("Costa.NPC.ReactionStep");

        private CostaCitizenLife life = new(60f);
        internal float MaxHealth { get => life.Maximum; set => life.SetMaximum(value); }
        internal float Health
        {
            get => life.Health;
            set
            {
                if (replica) return;
                life.SetHealth(value);
                if (life.Health <= 0f && !launching) TriggerDeath(-transform.forward);
            }
        }
        internal float Courage = 0.35f;
        internal bool CanDropCash = true;
        internal bool ImmuneToIntimidation;
        internal HarborCharacter Character;
        internal NavMeshAgent Agent;
        internal CapsuleCollider Hitbox;
        internal Action<int, Vector3, Vector3> ExternalHitHandler;
        public event Action Died;
        private Action legacyDeath;
        // Compatibilidade com Health=0; OnDied?.Invoke() do HarborRun antigo.
        // Notificações novas devem assinar Died, não invocar nem substituir a morte.
        internal Action OnDied => legacyDeath ??= NotifyLegacyDeath;
        internal Func<int, bool> OnCashDropped;
        internal Action OnPoliceCalled;

        internal bool Alive => Health > 0f && !dead;
        // A mesma Transform pode ser devolvida e ocupada de novo no mesmo quadro.
        internal uint RevisaoDoCorpo { get; private set; }
        internal bool CanExecute => !replica && Alive && Health <= MaxHealth * 0.3f && !launching;
        internal bool IsLaunched => launching;
        internal bool IsIntimidated => Surrender == SurrenderState.HandsUp || Surrender == SurrenderState.Kneeling;
        internal SurrenderState Surrender { get; private set; } = SurrenderState.None;
        internal float Intimidation { get; private set; }
        internal float PoliceCallProgress { get; private set; }
        internal bool IsReplica => replica;
        internal bool IsRecovering => recoverTimer > 0f;
        internal bool DespawnReady => dead && deadTimer >= DeathDespawnDelay;
        internal bool OwnsDespawn;
        internal Vector3 ThreatOrigin { get; private set; }

        private bool dead => life.Dead;
        private bool replica, externalTick, suspendedAgent, agentWasEnabled;
        private bool agentUpdatedPosition, agentUpdatedRotation;
        private Collider[] replicaColliders;
        private bool[] replicaColliderStates;
        private Rigidbody[] replicaBodies;
        private bool[] replicaKinematic, replicaCollisions;
        private double simulationNow;
        private float Now => externalTick ? (float)simulationNow : Time.time;
        private float fleeUntil;
        private float deadTimer;
        private float staggerTimer;
        private float forcaDoAbalo;
        private Vector3 impulsoDoAbalo;
        private CostaQueda queda;
        private Vector3 fallAxis = Vector3.right;
        private bool launching;
        private Vector3 launchVelocity;
        private float launchTimer;
        private readonly RaycastHit[] pontosDeImpacto = new RaycastHit[12];
        private float recoverTimer;
        private float hitFlashUntil;
        private bool hitFlashAtivo;
        private Renderer[] hitFlashRenderers;
        private MaterialPropertyBlock hitFlashBlock;
        private Color[] emissoesAnteriores;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private bool cashLooted;
        private int cashDrop;
        private float nextCashDropAt;
        private float lastThreatenTime = -10f;
        private float callTriggeredCooldown;
        private float nextBloodAt;
        private int scheduleBias;

        private static CostaImpactParticles sharedParticles;
        private static CostaEffects sharedEffects;

        internal static readonly List<CostaNpcReactions> Active = new();

        private void OnEnable()
        {
            scheduleBias = GetInstanceID() & 7;
            if (!replica && !Active.Contains(this))
                Active.Add(this);
            if (staggerTimer > 0f || queda.Ativa) Apresentar();
        }

        private void OnDisable()
        {
            RevisaoDoCorpo = unchecked(RevisaoDoCorpo + 1);
            Active.Remove(this);
            LimparClarao();
            RetirarResposta();
        }

        // Somente personagens em reação entram no passe posterior à locomoção.
        // Um único LateUpdate do jogo atende o grupo, inclusive em telas divididas.
        private static readonly List<CostaNpcReactions> emReacao = new(16);
        private bool emApresentacao;

        private void Apresentar()
        {
            if (emApresentacao || replica || Character == null || !isActiveAndEnabled) return;
            emApresentacao = true;
            emReacao.Add(this);
        }

        private void RetirarResposta()
        {
            Character?.RetirarQueda();
            Character?.RetirarAbalo();
            if (!emApresentacao) return;
            emApresentacao = false;
            emReacao.Remove(this);
        }

        // O mesmo snapshot de orientação já usado pelas réplicas, sem inclinar
        // o volume de colisão ou o agente de navegação no anfitrião.
        internal Quaternion RotacaoPublicada
        {
            get
            {
                if (queda.Ativa) return Quaternion.AngleAxis(queda.Inclinacao, fallAxis) * transform.rotation;
                if (staggerTimer <= 0f || dead || launching || IsRecovering) return transform.rotation;
                float angulo = CostaRespostaFisica.Abalo(1f - staggerTimer / StaggerDuration, forcaDoAbalo);
                return Quaternion.AngleAxis(angulo, Vector3.Cross(Vector3.up, impulsoDoAbalo)) * transform.rotation;
            }
        }

        internal static void ApresentarRespostas()
        {
            if (emReacao.Count == 0) return;
            bool leve = Application.isMobilePlatform;
            Vector3 ouvinte = default;
            bool comOuvinte = sharedEffects != null && sharedEffects.WorldAudio.TryGetListener(out ouvinte);
            for (int i = emReacao.Count - 1; i >= 0; i--)
            {
                CostaNpcReactions npc = emReacao[i];
                if (npc == null) { emReacao.RemoveAt(i); continue; }
                if (npc.queda.Ativa)
                {
                    float distancia2 = comOuvinte ? (npc.transform.position - ouvinte).sqrMagnitude : 0f;
                    npc.Character.ApresentarQuedaLocal(npc.fallAxis, npc.queda, distancia2, leve);
                    if (npc.dead && npc.queda.Dormindo)
                    {
                        // Não gastar novos quadros em um corpo imóvel. A próxima
                        // ativação do pool ainda desfaz a pose em RetirarResposta.
                        npc.emApresentacao = false;
                        emReacao.RemoveAt(i);
                    }
                }
                else if (npc.staggerTimer > 0f && !npc.dead && !npc.launching && !npc.IsRecovering)
                    npc.Character.ReagirAoImpacto(npc.impulsoDoAbalo,
                        1f - npc.staggerTimer / StaggerDuration, npc.forcaDoAbalo);
                else npc.RetirarResposta();
            }
        }

        internal static void BindEffects(CostaEffects effects, CostaImpactParticles particles)
        {
            sharedEffects = effects;
            sharedParticles = particles;
        }

        internal static CostaNpcReactions Attach(GameObject npcRoot, HarborCharacter character, float maxHealth = 60f,
            float courage = 0.35f, bool canDropCash = true, bool ensureCollider = true)
        {
            if (npcRoot == null)
                return null;
            CostaNpcReactions reactions = npcRoot.GetComponent<CostaNpcReactions>();
            if (reactions == null)
                reactions = npcRoot.AddComponent<CostaNpcReactions>();
            reactions.Character = character;
            reactions.Agent = npcRoot.GetComponent<NavMeshAgent>();
            reactions.Courage = courage;
            reactions.CanDropCash = canDropCash;

            CapsuleCollider col = npcRoot.GetComponent<CapsuleCollider>();
            if (col == null && ensureCollider)
            {
                col = npcRoot.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0f, 0.9f, 0f);
                col.radius = 0.36f;
                col.height = 1.8f;
            }
            reactions.Hitbox = col;
            // Attach pode ocorrer após o autor ter posado o ator para a cena.
            if (!reactions.replica) reactions.PrepararVida(maxHealth);
            return reactions;
        }

        public void ResetForSpawn(float maximumHealth)
        {
            if (replica) return;
            PrepararVida(maximumHealth);
            Character?.ReporRigDoOcupante();
        }

        private void PrepararVida(float maximumHealth)
        {
            life.Reset(maximumHealth);
            ResetState();
        }

        // Estado lógico do cidadão, não do corpo que o representa no pool.
        // Os prazos usam o mesmo relógio da população e continuam a vencer sem corpo.
        internal readonly struct Memory
        {
            internal readonly bool Valid, CashLooted;
            internal readonly SurrenderState Surrender;
            internal readonly Vector3 ThreatOrigin;
            internal readonly float Intimidation, CallProgress, LastThreat, FleeUntil, CallCooldown, NextCashDrop;
            internal readonly int CashDrop;

            internal Memory(CostaNpcReactions npc)
            {
                Valid = true;
                CashLooted = npc.cashLooted;
                CashDrop = npc.cashDrop;
                Surrender = npc.Surrender;
                ThreatOrigin = npc.ThreatOrigin;
                Intimidation = npc.Intimidation;
                CallProgress = npc.PoliceCallProgress;
                LastThreat = npc.lastThreatenTime;
                FleeUntil = npc.fleeUntil;
                CallCooldown = npc.callTriggeredCooldown;
                NextCashDrop = npc.nextCashDropAt;
            }
        }

        internal Memory CaptureMemory() => new(this);

        internal void RestoreMemory(Memory memory, double now)
        {
            // Ajusta o relógio inclusive na primeira materialização deste cidadão;
            // eventos podem chegar antes do primeiro TickAuthority do corpo.
            simulationNow = now;
            if (!memory.Valid) return;

            cashLooted = memory.CashLooted;
            cashDrop = memory.CashDrop;
            nextCashDropAt = memory.NextCashDrop;
            Surrender = memory.Surrender;
            ThreatOrigin = memory.ThreatOrigin;
            Intimidation = memory.Intimidation;
            PoliceCallProgress = memory.CallProgress;
            lastThreatenTime = memory.LastThreat;
            fleeUntil = memory.FleeUntil;
            callTriggeredCooldown = memory.CallCooldown;
        }

        internal void BindLife(CostaCitizenLife state) => life = state ?? throw new ArgumentNullException(nameof(state));

        public void ResetState(float? newHealth = null)
        {
            if (replica) return;
            RevisaoDoCorpo = unchecked(RevisaoDoCorpo + 1);
            float maximum = MaxHealth;
            life.Reset(maximum);
            life.SetHealth(newHealth ?? maximum);
            deadTimer = 0f;
            RetirarResposta();
            staggerTimer = 0f;
            LimparClarao();
            queda = default;
            fallAxis = Vector3.right;
            launching = false;
            launchVelocity = Vector3.zero;
            launchTimer = 0f;
            recoverTimer = 0f;
            cashLooted = false;
            cashDrop = 0;
            nextCashDropAt = 0f;
            nextBloodAt = 0f;
            lastThreatenTime = -100f;
            callTriggeredCooldown = fleeUntil = 0f;
            ThreatOrigin = transform.position;
            Intimidation = 0f;
            PoliceCallProgress = 0f;
            Surrender = SurrenderState.None;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            // Reset de uma vida nova é feito antes da ativação/warp pelo dono do pool.
            if (suspendedAgent && Agent != null)
            {
                Agent.updatePosition = agentUpdatedPosition;
                Agent.updateRotation = agentUpdatedRotation;
                Agent.enabled = agentWasEnabled;
                suspendedAgent = false;
            }
            if (Hitbox != null)
                Hitbox.enabled = true;
            if (Agent != null && Agent.isActiveAndEnabled && Agent.isOnNavMesh)
            {
                Agent.ResetPath();
                Agent.isStopped = false;
            }
            if (Health <= 0f) TriggerDeath(-transform.forward);
        }

        public bool TryExecute(Vector3 impulse) => CanExecute && Kill(impulse);
        public bool Execute(Vector3 impulse) => TryExecute(impulse);

        public bool Kill(Vector3 impulse)
        {
            if (replica || dead || !CostaCitizenNavigation.Finite(impulse)) return false;
            return TriggerDeath(impulse);
        }

        private void NotifyLegacyDeath()
        {
            if (Health <= 0f && !dead && !replica) Kill(-transform.forward);
        }

        internal void SetExternalTick(bool value) { externalTick = value; simulationNow = Time.time; }

        internal void SetReplica(bool value)
        {
            if (replica == value) return;
            LimparClarao();
            RetirarResposta();
            staggerTimer = recoverTimer = 0f;
            queda = default;
            launching = false;
            replica = value;
            if (value)
            {
                Active.Remove(this);
                replicaColliders = GetComponentsInChildren<Collider>(true);
                replicaColliderStates = new bool[replicaColliders.Length];
                for (int i = 0; i < replicaColliders.Length; i++)
                {
                    replicaColliderStates[i] = replicaColliders[i].enabled;
                    replicaColliders[i].enabled = false;
                }
                replicaBodies = GetComponentsInChildren<Rigidbody>(true);
                replicaKinematic = new bool[replicaBodies.Length];
                replicaCollisions = new bool[replicaBodies.Length];
                for (int i = 0; i < replicaBodies.Length; i++)
                {
                    replicaKinematic[i] = replicaBodies[i].isKinematic;
                    replicaCollisions[i] = replicaBodies[i].detectCollisions;
                    replicaBodies[i].isKinematic = true;
                    replicaBodies[i].detectCollisions = false;
                }
                if (Agent != null) Agent.enabled = false;
            }
            else
            {
                if (replicaColliders != null)
                    for (int i = 0; i < replicaColliders.Length; i++)
                        if (replicaColliders[i] != null) replicaColliders[i].enabled = replicaColliderStates[i];
                if (replicaBodies != null)
                    for (int i = 0; i < replicaBodies.Length; i++)
                        if (replicaBodies[i] != null)
                        {
                            replicaBodies[i].isKinematic = replicaKinematic[i];
                            replicaBodies[i].detectCollisions = replicaCollisions[i];
                        }
                if (isActiveAndEnabled && !Active.Contains(this)) Active.Add(this);
            }
        }

        internal void ApplyReplica(float health, CostaCitizenVital vital, int surrender)
        {
            if (!replica) return;
            life.Read(health, vital == CostaCitizenVital.Dead);
            launching = vital == CostaCitizenVital.Launched;
            Surrender = (SurrenderState)Mathf.Clamp(surrender, 0, 4);
            if (Hitbox != null) Hitbox.enabled = false;
        }

        internal bool TakeHit(int damage, Vector3 hitPoint, Vector3 hitNormal, Vector3 impulse)
        {
            if (replica || dead || damage <= 0 || !CostaCitizenNavigation.Finite(impulse))
                return false;

            if (ExternalHitHandler != null)
                ExternalHitHandler.Invoke(damage, hitPoint, impulse);

            life.Damage(damage);
            SpawnBlood(hitPoint, hitNormal);
            if (!CostaTvSettings.ReduzirClaroes)
                hitFlashUntil = Time.unscaledTime + CostaFeelConfig.HitFlashSegundos;

            Vector3 flatDir = new Vector3(impulse.x, 0f, impulse.z);
            if (flatDir.sqrMagnitude < 0.01f)
                flatDir = -transform.forward;
            flatDir.Normalize();
            if (Health <= 0f)
            {
                TriggerDeath(flatDir);
            }
            else
            {
                staggerTimer = queda.Ativa ? 0f : StaggerDuration;
                impulsoDoAbalo = flatDir;
                forcaDoAbalo = Mathf.Clamp01(damage * 2f / Mathf.Max(1f, MaxHealth));
                Apresentar();
                Intimidation = Mathf.Clamp01(Intimidation + 0.35f);
                lastThreatenTime = Now;
            }
            return true;
        }

        internal void LaunchFromVehicle(Vector3 velocity, float damage)
        {
            if (replica || dead || launching || !CostaCitizenNavigation.Finite(velocity) ||
                !CostaCitizenRules.Finite(damage) || damage < 0)
                return;

            life.Damage(damage);
            SpawnBlood(transform.position + Vector3.up * 0.9f, Vector3.up);
            launching = true;
            launchVelocity = velocity;
            launchTimer = 0f;
            recoverTimer = 1.4f;
            SuspendAgent();

            Vector3 flatDir = new Vector3(velocity.x, 0f, velocity.z);
            fallAxis = flatDir.sqrMagnitude > .01f ? Vector3.Cross(Vector3.up, flatDir.normalized) : transform.right;
            staggerTimer = 0f;
            queda.Iniciar(velocity.magnitude / 18f);
            Character?.ClearFootContacts();
            Apresentar();
        }

        internal void ApplyThreat(float amount, bool aimingDirectly, Vector3? origin = null)
        {
            if (replica || dead || ImmuneToIntimidation || !CostaCitizenRules.Finite(amount) || amount <= 0f)
                return;

            lastThreatenTime = Now;
            ThreatOrigin = origin.HasValue && CostaCitizenNavigation.Finite(origin.Value)
                ? origin.Value : transform.position - transform.forward * 2f;
            PoliceCallProgress = Mathf.Max(0f, PoliceCallProgress - amount * 0.8f);
            Intimidation = Mathf.Clamp01(Intimidation + amount);

            if (Intimidation >= 0.85f)
            {
                Surrender = SurrenderState.Kneeling;
                if (CanDropCash && !cashLooted && aimingDirectly && OnCashDropped != null && Now >= nextCashDropAt)
                {
                    nextCashDropAt = Now + 1f;
                    if (cashDrop == 0)
                        cashDrop = UnityEngine.Random.Range(45, 185);
                    cashLooted = OnCashDropped(cashDrop);
                }
            }
            else if (Intimidation >= 0.35f)
            {
                Surrender = SurrenderState.HandsUp;
            }
        }

        public bool TriggerDeath(Vector3 pushDir)
        {
            if (replica || !life.Kill()) return false;
            // Não reiniciar em pé ao terminar um lançamento fatal.
            if (!queda.Ativa)
            {
                Vector3 planar = new(pushDir.x, 0f, pushDir.z);
                fallAxis = CostaCitizenNavigation.Finite(planar) && planar.sqrMagnitude > .001f
                    ? Vector3.Cross(Vector3.up, planar.normalized) : transform.right;
            }
            if (!queda.Ativa || queda.Peso < 1f) queda.Iniciar(.38f);
            // Uma outra causa pode encerrar a vida no ar. O lançamento já
            // autorizado ainda precisa atingir o chão, sem disparar Died de novo.
            recoverTimer = staggerTimer = deadTimer = 0f;
            Character?.ClearFootContacts();
            Apresentar();
            Surrender = SurrenderState.None;
            SuspendAgent();
            if (Hitbox != null)
                Hitbox.enabled = false;
            SpawnBlood(transform.position + Vector3.up * 0.35f, Vector3.up);
            Died?.Invoke();
            return true;
        }

        private void SpawnBlood(Vector3 point, Vector3 normal)
        {
            if (Now < nextBloodAt)
                return;
            nextBloodAt = Now + 0.06f;
            sharedParticles?.SpawnBlood(point, normal, transform);
        }

        private void Update()
        {
            if (!replica && !externalTick) TickAuthority(Time.deltaTime, Time.time);
        }

        internal void TickAuthority(float dt, double now)
        {
            if (replica || dt <= 0f || !CostaCitizenRules.Finite(dt) || !CostaCitizenRules.Finite(now)) return;
            simulationNow = now;
            dt = Mathf.Min(dt, .1f);
            if (!dead && !launching && Health <= 0f) TriggerDeath(-transform.forward);
            // Também expira em voo, que retorna antes da lógica de comportamento.
            AtualizarHitFlash(Time.unscaledTime < hitFlashUntil && !CostaTvSettings.ReduzirClaroes);

            if (launching)
            {
                launchTimer += dt;
                launchVelocity += Vector3.down * 19.5f * dt;
                Vector3 nextPos = transform.position + launchVelocity * dt;
                queda.Avancar(dt, true);
                if (launchVelocity.y < 0f && TentarPouso(transform.position, nextPos, out Vector3 chao))
                {
                    nextPos = chao + Vector3.up * .05f;
                    if (launchVelocity.magnitude > 4.5f)
                    {
                        launchVelocity.y = -launchVelocity.y * 0.25f;
                        launchVelocity.x *= 0.55f;
                        launchVelocity.z *= 0.55f;
                        SpawnBlood(nextPos + Vector3.up * 0.1f, Vector3.up);
                    }
                    else
                    {
                        // O agente precisa estar a menos de 2,5 cm da malha para
                        // reassumir o controle. Os 5 cm só pertencem ao rebote.
                        nextPos = chao + Vector3.up * .01f;
                        launching = false;
                        if (Health <= 0f)
                            TriggerDeath(launchVelocity.normalized);
                    }
                }
                if (launching && launchTimer >= 4f)
                {
                    Vector3 rumo = launchVelocity.normalized;
                    launching = false;
                    // Não saltar para o ponto do impacto na frente de uma câmera.
                    // O dono do pool poderá recuperar uma posição inválida somente fora de vista.
                    launchVelocity = Vector3.zero;
                    if (Health <= 0f)
                        TriggerDeath(rumo);
                }
                transform.position = nextPos;
                if (!launching && !dead) RestoreAgent();
                return;
            }

            if (dead)
            {
                deadTimer += dt;
                queda.Avancar(dt, false);
                if (!OwnsDespawn && deadTimer >= DeathDespawnDelay)
                    gameObject.SetActive(false);
                return;
            }

            if (recoverTimer > 0f)
            {
                recoverTimer = Mathf.Max(0f, recoverTimer - dt);
                queda.Avancar(dt, false, recoverTimer);
                if (recoverTimer <= 0f && Agent != null && Agent.enabled && Agent.isOnNavMesh)
                    Agent.isStopped = false;
            }

            if (staggerTimer > 0f)
                staggerTimer = Mathf.Max(0f, staggerTimer - dt);

            // Distant, passive actors can resume an idle agent on a later frame.
            // Death, launch, recovery, active intimidation and police calls retain full rate.
            if (staggerTimer <= 0f && recoverTimer <= 0f && Intimidation <= 0f
                && Surrender == SurrenderState.None && sharedEffects != null
                && ((Time.frameCount + scheduleBias) & 7) != 0
                && sharedEffects.WorldAudio.TryGetListener(out Vector3 listener))
            {
                float distanceSquared = (transform.position - listener).sqrMagnitude;
                int periodMask = BehaviorPeriodMask(distanceSquared);
                if (((Time.frameCount + scheduleBias) & periodMask) != 0)
                    return;
            }
            using (BehaviorStepMarker.Auto())
                UpdateIntimidationState(dt);
        }

        private void LimparClarao()
        {
            hitFlashUntil = 0f;
            AtualizarHitFlash(false);
        }

        private void AtualizarHitFlash(bool ligar)
        {
            if (ligar == hitFlashAtivo) return;
            hitFlashAtivo = ligar;
            if (hitFlashRenderers == null)
            {
                hitFlashRenderers = GetComponentsInChildren<Renderer>(true);
                emissoesAnteriores = new Color[hitFlashRenderers.Length];
                hitFlashBlock = new MaterialPropertyBlock();
            }
            Color pulso = Color.white * CostaFeelConfig.HitFlashIntensidade;
            for (int i = 0; i < hitFlashRenderers.Length; i++)
            {
                Renderer r = hitFlashRenderers[i];
                if (r == null) continue;
                // Não substituir cores de facção/roupa nem criar instâncias
                // de materiais. Cada renderer pode ter a sua própria emissão.
                r.GetPropertyBlock(hitFlashBlock);
                if (ligar)
                {
                    if (hitFlashBlock.HasColor(EmissionColorId))
                        emissoesAnteriores[i] = hitFlashBlock.GetColor(EmissionColorId);
                    else
                    {
                        Material material = r.sharedMaterial;
                        emissoesAnteriores[i] = material != null && material.HasProperty(EmissionColorId)
                            ? material.GetColor(EmissionColorId) : Color.black;
                    }
                }
                else if (!hitFlashBlock.HasColor(EmissionColorId) || hitFlashBlock.GetColor(EmissionColorId) != pulso)
                    continue; // outro sistema já assumiu a emissão
                hitFlashBlock.SetColor(EmissionColorId, ligar ? pulso : emissoesAnteriores[i]);
                r.SetPropertyBlock(hitFlashBlock);
            }
        }

        private void SuspendAgent()
        {
            if (Agent == null || suspendedAgent) return;
            suspendedAgent = true;
            agentWasEnabled = Agent.enabled;
            agentUpdatedPosition = Agent.updatePosition;
            agentUpdatedRotation = Agent.updateRotation;
            if (Agent.isActiveAndEnabled && Agent.isOnNavMesh) Agent.isStopped = true;
            Agent.updatePosition = Agent.updateRotation = false;
            Agent.enabled = false;
        }

        private void RestoreAgent()
        {
            if (Agent == null || !suspendedAgent || replica) return;
            Agent.updatePosition = agentUpdatedPosition;
            Agent.updateRotation = agentUpdatedRotation;
            // Só uma correção subcentimétrica pode ser aplicada na aterrissagem visível.
            if (agentWasEnabled && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, .12f, NavMesh.AllAreas) &&
                (hit.position - transform.position).sqrMagnitude < .025f * .025f)
            {
                Agent.enabled = true;
                if (Agent.isActiveAndEnabled && Agent.isOnNavMesh)
                {
                    Agent.ResetPath();
                    Agent.Warp(hit.position);
                    Agent.isStopped = recoverTimer > 0;
                }
                suspendedAgent = false;
            }
        }

        private bool TentarPouso(Vector3 de, Vector3 ate, out Vector3 fronteira)
        {
            Vector3 origem = de + Vector3.up * .08f;
            Vector3 delta = ate - origem;
            float alcance = delta.magnitude;
            fronteira = default;
            if (alcance <= .001f) return false;
            int quantidade = Physics.RaycastNonAlloc(origem, delta / alcance, pontosDeImpacto, alcance + .05f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float maisPerto = float.PositiveInfinity;
            for (int i = 0; i < quantidade; i++)
            {
                RaycastHit hit = pontosDeImpacto[i];
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform) ||
                    hit.normal.y < .55f || hit.distance >= maisPerto) continue;
                fronteira = hit.point;
                maisPerto = hit.distance;
            }
            return !float.IsPositiveInfinity(maisPerto);
        }

        internal static int BehaviorPeriodMask(float distanceSquared)
            => distanceSquared > 60f * 60f ? 7 : distanceSquared > 32f * 32f ? 3 : 0;

        private void UpdateIntimidationState(float dt)
        {
            if (ImmuneToIntimidation)
                return;

            float timeSinceThreat = Now - lastThreatenTime;
            if (Surrender == SurrenderState.Fleeing && Now >= fleeUntil)
            {
                Surrender = SurrenderState.None;
                PoliceCallProgress = 0f;
            }
            if (timeSinceThreat > 3.5f)
            {
                bool recuperandoDaAmeaca = Intimidation > 0f;
                Intimidation = Mathf.Max(0f, Intimidation - (0.18f + Courage * 0.22f) * dt);
                if ((recuperandoDaAmeaca || Surrender == SurrenderState.CallingPolice) &&
                    Intimidation < .30f && Courage >= .45f && Surrender != SurrenderState.Fleeing)
                {
                    if (Now < callTriggeredCooldown)
                    {
                        Surrender = SurrenderState.Fleeing;
                        fleeUntil = Now + 7f;
                        PoliceCallProgress = 0f;
                    }
                    else
                    {
                        Surrender = SurrenderState.CallingPolice;
                        PoliceCallProgress = Mathf.Min(1f, PoliceCallProgress + .28f * dt);
                        if (PoliceCallProgress >= 1f)
                        {
                            callTriggeredCooldown = Now + 15f;
                            Surrender = SurrenderState.Fleeing;
                            fleeUntil = Now + 7f;
                            OnPoliceCalled?.Invoke();
                        }
                    }
                }
                else if (recuperandoDaAmeaca && Intimidation <= .05f && Surrender != SurrenderState.Fleeing)
                {
                    Surrender = SurrenderState.None;
                    PoliceCallProgress = 0f;
                }
            }

            if (Character != null && (Surrender == SurrenderState.HandsUp || Surrender == SurrenderState.Kneeling))
            {
                if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
                    Agent.isStopped = true;
                // Moradores simulados já recebem esta camada em Morador, inclusive nas réplicas.
                if (!externalTick && Surrender == SurrenderState.Kneeling)
                    Character.AmostrarRepousoDeNpc(HarborCharacter.Motion.Idle, 0f, true);
            }
            else if (Agent != null && Agent.enabled && Agent.isOnNavMesh && recoverTimer <= 0f && Agent.isStopped)
            {
                Agent.isStopped = false;
            }
        }
    }
}
