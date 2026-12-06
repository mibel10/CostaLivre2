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
        private const float FallDuration = 0.36f;
        private static readonly ProfilerMarker BehaviorStepMarker = new("Costa.NPC.ReactionStep");

        internal float MaxHealth = 60f;
        internal float Health = 60f;
        internal float Courage = 0.35f;
        internal bool CanDropCash = true;
        internal bool ImmuneToIntimidation;
        internal HarborCharacter Character;
        internal NavMeshAgent Agent;
        internal CapsuleCollider Hitbox;
        internal Action<int, Vector3, Vector3> ExternalHitHandler;
        internal Action OnDied;
        internal Func<int, bool> OnCashDropped;
        internal Action OnPoliceCalled;

        internal bool Alive => Health > 0f && !dead;
        internal bool CanExecute => Alive && Health <= MaxHealth * 0.3f && !launching;
        internal bool IsLaunched => launching;
        internal bool IsIntimidated => Surrender == SurrenderState.HandsUp || Surrender == SurrenderState.Kneeling;
        internal SurrenderState Surrender { get; private set; } = SurrenderState.None;
        internal float Intimidation { get; private set; }
        internal float PoliceCallProgress { get; private set; }

        private bool dead;
        private float deadTimer;
        private float staggerTimer;
        private Vector3 staggerAxis;
        private float fallProgress;
        private Vector3 fallAxis = Vector3.right;
        private Quaternion baseRotation;
        private bool hasBaseRotation;
        private bool launching;
        private Vector3 launchVelocity;
        private float launchTimer;
        private Vector3 posicaoAntesDoImpacto;
        private readonly RaycastHit[] pontosDeImpacto = new RaycastHit[12];
        private float recoverTimer;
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
            if (!Active.Contains(this))
                Active.Add(this);
        }

        private void OnDisable()
        {
            Active.Remove(this);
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
            reactions.MaxHealth = maxHealth;
            reactions.Health = maxHealth;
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
            return reactions;
        }

        internal void ResetState(float? newHealth = null)
        {
            Health = newHealth ?? MaxHealth;
            dead = false;
            deadTimer = 0f;
            staggerTimer = 0f;
            fallProgress = 0f;
            launching = false;
            launchVelocity = Vector3.zero;
            launchTimer = 0f;
            recoverTimer = 0f;
            cashLooted = false;
            cashDrop = 0;
            nextCashDropAt = 0f;
            Intimidation = 0f;
            PoliceCallProgress = 0f;
            Surrender = SurrenderState.None;
            if (hasBaseRotation)
                transform.localRotation = baseRotation;
            if (Hitbox != null)
                Hitbox.enabled = true;
            if (Agent != null && Agent.isOnNavMesh)
                Agent.isStopped = false;
        }

        internal bool TakeHit(int damage, Vector3 hitPoint, Vector3 hitNormal, Vector3 impulse)
        {
            if (dead)
                return false;

            if (ExternalHitHandler != null)
                ExternalHitHandler.Invoke(damage, hitPoint, impulse);

            Health = Mathf.Max(0f, Health - Mathf.Max(1, damage));
            SpawnBlood(hitPoint, hitNormal);

            Vector3 flatDir = new Vector3(impulse.x, 0f, impulse.z);
            if (flatDir.sqrMagnitude < 0.01f)
                flatDir = -transform.forward;
            flatDir.Normalize();
            fallAxis = Vector3.Cross(Vector3.up, flatDir).normalized;
            if (fallAxis.sqrMagnitude < 0.01f)
                fallAxis = transform.right;

            if (!hasBaseRotation)
            {
                baseRotation = transform.localRotation;
                hasBaseRotation = true;
            }

            if (Health <= 0f)
            {
                TriggerDeath(flatDir);
            }
            else
            {
                staggerTimer = StaggerDuration;
                staggerAxis = fallAxis;
                Intimidation = Mathf.Clamp01(Intimidation + 0.35f);
                lastThreatenTime = Time.time;
            }
            return true;
        }

        internal void LaunchFromVehicle(Vector3 velocity, float damage)
        {
            if (dead || launching)
                return;

            Health = Mathf.Max(0f, Health - damage);
            SpawnBlood(transform.position + Vector3.up * 0.9f, Vector3.up);
            launching = true;
            launchVelocity = velocity;
            launchTimer = 0f;
            posicaoAntesDoImpacto = transform.position;
            recoverTimer = 1.4f;
            if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
                Agent.isStopped = true;

            Vector3 flatDir = new Vector3(velocity.x, 0f, velocity.z);
            if (flatDir.sqrMagnitude > 0.01f)
                fallAxis = Vector3.Cross(Vector3.up, flatDir.normalized).normalized;
        }

        internal void ApplyThreat(float amount, bool aimingDirectly)
        {
            if (dead || ImmuneToIntimidation)
                return;

            lastThreatenTime = Time.time;
            PoliceCallProgress = Mathf.Max(0f, PoliceCallProgress - amount * 0.8f);
            Intimidation = Mathf.Clamp01(Intimidation + amount);

            if (Intimidation >= 0.85f)
            {
                Surrender = SurrenderState.Kneeling;
                if (CanDropCash && !cashLooted && aimingDirectly && OnCashDropped != null && Time.time >= nextCashDropAt)
                {
                    nextCashDropAt = Time.time + 1f;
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

        private void TriggerDeath(Vector3 pushDir)
        {
            dead = true;
            deadTimer = 0f;
            fallProgress = 0f;
            Surrender = SurrenderState.None;
            if (Agent != null && Agent.enabled && Agent.isOnNavMesh)
                Agent.isStopped = true;
            if (Hitbox != null)
                Hitbox.enabled = false;
            SpawnBlood(transform.position + Vector3.up * 0.35f, Vector3.up);
            OnDied?.Invoke();
        }

        private void SpawnBlood(Vector3 point, Vector3 normal)
        {
            if (Time.time < nextBloodAt)
                return;
            nextBloodAt = Time.time + 0.06f;
            sharedParticles?.SpawnBlood(point, normal, transform);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
                return;

            if (launching)
            {
                launchTimer += dt;
                launchVelocity += Vector3.down * 19.5f * dt;
                Vector3 nextPos = transform.position + launchVelocity * dt;
                transform.Rotate(fallAxis, 420f * dt, Space.World);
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
                        launching = false;
                        if (Health <= 0f)
                            TriggerDeath(launchVelocity.normalized);
                    }
                }
                if (launching && launchTimer >= 4f)
                {
                    launching = false;
                    nextPos = posicaoAntesDoImpacto;
                    if (Health <= 0f)
                        TriggerDeath(launchVelocity.normalized);
                }
                transform.position = nextPos;
                return;
            }

            if (dead)
            {
                deadTimer += dt;
                if (fallProgress < 1f)
                {
                    fallProgress = Mathf.Min(1f, fallProgress + dt / FallDuration);
                    float angle = Mathf.SmoothStep(0f, 88f, fallProgress);
                    transform.rotation = Quaternion.AngleAxis(angle, fallAxis) * Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
                }
                if (deadTimer >= DeathDespawnDelay)
                    gameObject.SetActive(false);
                return;
            }

            if (recoverTimer > 0f)
            {
                recoverTimer = Mathf.Max(0f, recoverTimer - dt);
                if (recoverTimer <= 0f && Agent != null && Agent.enabled && Agent.isOnNavMesh)
                    Agent.isStopped = false;
            }

            if (staggerTimer > 0f)
            {
                staggerTimer = Mathf.Max(0f, staggerTimer - dt);
                float t = staggerTimer / StaggerDuration;
                float tilt = Mathf.Sin(t * Mathf.PI) * 18f;
                transform.rotation = Quaternion.AngleAxis(tilt, staggerAxis) * Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            }

            // Distant, passive actors can resume an idle agent on a later frame.
            // Death, launch, recovery, active intimidation and police calls retain full rate.
            if (staggerTimer <= 0f && recoverTimer <= 0f && Intimidation <= 0f
                && Surrender == SurrenderState.None && sharedEffects != null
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

            float timeSinceThreat = Time.time - lastThreatenTime;
            if (timeSinceThreat > 3.5f)
            {
                bool recuperandoDaAmeaca = Intimidation > 0f;
                Intimidation = Mathf.Max(0f, Intimidation - (0.18f + Courage * 0.22f) * dt);
                if ((recuperandoDaAmeaca || Surrender == SurrenderState.CallingPolice) &&
                    Intimidation < .30f && Courage >= .45f && Surrender != SurrenderState.Fleeing)
                {
                    if (Time.time < callTriggeredCooldown)
                    {
                        Surrender = SurrenderState.Fleeing;
                        PoliceCallProgress = 0f;
                    }
                    else
                    {
                        Surrender = SurrenderState.CallingPolice;
                        PoliceCallProgress = Mathf.Min(1f, PoliceCallProgress + .28f * dt);
                        if (PoliceCallProgress >= 1f)
                        {
                            callTriggeredCooldown = Time.time + 15f;
                            Surrender = SurrenderState.Fleeing;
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
                if (Surrender == SurrenderState.Kneeling)
                    Character.CrouchPose();
            }
            else if (Agent != null && Agent.enabled && Agent.isOnNavMesh && recoverTimer <= 0f && Agent.isStopped)
            {
                Agent.isStopped = false;
            }
        }
    }
}
