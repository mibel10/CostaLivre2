using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed class CostaCampaignRunner
    {
        private sealed class Guard
        {
            internal HarborCharacter Character;
            internal CapsuleCollider Hitbox;
            internal GameObject Flash;
            internal int Health = 70;
            internal float AimTime, AimInterval, FlashTime;
            }

        private static readonly Vector3[] GuardOffsets =
        {
            new(-3.4f, 0, -1.6f), new(3.5f, 0, -1.3f), new(-2.4f, 0, 3.2f),
            new(3.1f, 0, 3.0f), new(0, 0, -4.0f), new(-5.1f, 0, 1.2f),
            new(5.0f, 0, 1.4f), new(0, 0, 4.6f)
        };

        private readonly HarborBlockout art;
        private readonly Transform root;
        private readonly CostaEffects effects;
        private readonly CostaCampaign campaign;
        private readonly Func<CostaCampaign.Progress> progress;
        private readonly Action<int> escalate;
        private readonly Action<string> notice;
        private readonly List<Guard> guards = new();
        private AudioClip enemyShot;
        private GameObject scene;
        private string nodeId;
        private int decisionCount, stageIndex, kills;
        private float elapsed;
        private bool complete, failed, escapeStarted, sawWanted;
        private int health = 100;
        private string cachedStatus;
        private int cachedStatusNode;
        private int cachedStatusStage;
        private int cachedStatusKills;
        private bool cachedStatusComplete;
        private bool cachedStatusPortuguese;

        internal CostaCampaignRunner(HarborBlockout art, Transform parent, CostaEffects effects, CostaCampaign campaign,
            Func<CostaCampaign.Progress> progress, Action<int> escalate, Action<string> notice)
        {
            this.art = art;
            this.effects = effects;
            this.campaign = campaign;
            this.progress = progress;
            this.escalate = escalate;
            this.notice = notice;
            root = new GameObject("Costa campaign stages").transform;
            root.SetParent(parent, false);
        }

        internal int Health => health;
        internal int DamageTaken { get; private set; }
        internal Vector3? DamageSource { get; private set; }
        internal bool Failed => failed;
        internal bool ReadyForChoice => Current == null || Current.ending != 0 ||
            (nodeId != null && nodeId == Current.id && complete);
        internal int CompletedStages
        {
            get
            {
                CostaCampaign.Node node = Current;
                int total = node?.stages?.Length ?? 0;
                if (node == null || node.ending != 0 || total == 0)
                    return total;
                return complete ? total : Mathf.Clamp(stageIndex, 0, total);
            }
        }

        private CostaCampaign.Node Current => campaign?.Current(progress?.Invoke());

        internal Vector3? Objective
        {
            get
            {
                CostaCampaign.Node node = Current;
                if (node == null || node.ending != 0 || !CostaCampaign.TryPoint(node.anchor, out Vector3 anchor))
                    return null;
                CostaCampaign.Stage[] stages = node.stages;
                int idx = Mathf.Clamp(stageIndex, 0, (stages?.Length ?? 1) - 1);
                if (stages != null && idx >= 0 && idx < stages.Length && stages[idx] != null &&
                    stages[idx].type == CostaCampaign.StageType.EscapePolice)
                    return null;
                if (stages != null && idx >= 0 && idx < stages.Length && stages[idx] != null && stages[idx].type == CostaCampaign.StageType.CombatEliminate)
                {
                    Vector3? closest = null;
                    float distance = float.PositiveInfinity;
                    foreach (Guard guard in guards)
                    {
                        if (guard.Health <= 0 || guard.Character == null)
                            continue;
                        float separation = (guard.Character.Root.position - anchor).sqrMagnitude;
                        if (separation < distance)
                        {
                            distance = separation;
                            closest = guard.Character.Root.position;
                        }
                    }
                    if (closest.HasValue)
                        return closest;
                }
                return anchor;
            }
        }

        internal string Status
        {
            get
            {
                CostaCampaign.Node node = Current;
                if (node == null)
                    return "";
                CostaCampaign.Stage[] stages = node.stages;
                if (node.ending != 0 || stages == null || stages.Length == 0)
                    return node.Title;
                bool pt = CostaText.Portuguese;
                int clampedStage = Mathf.Clamp(stageIndex, 0, stages.Length - 1);
            CostaCampaign.Stage currentStage = stages[clampedStage];
            if (cachedStatus != null && cachedStatusNode == (node.id?.GetHashCode() ?? 0)
                    && cachedStatusStage == clampedStage && cachedStatusComplete == complete
                    && cachedStatusPortuguese == pt
                    && (currentStage?.type != CostaCampaign.StageType.CombatEliminate || cachedStatusKills == kills))
                    return cachedStatus;
            string result;
            if (complete)
                result = L("Mission complete · return to the marker", "Missão concluída · volte ao marcador");
            else if (currentStage == null)
                result = node.Title;
            else
            {
                result = currentStage.type == CostaCampaign.StageType.CombatEliminate
                    ? $"{currentStage.Title} · {Mathf.Min(Mathf.Max(0, kills), Mathf.Max(1, currentStage.targetCount))}/{Mathf.Max(1, currentStage.targetCount)}"
                    : currentStage.Title;
            }
                cachedStatus = result;
                cachedStatusNode = node.id?.GetHashCode() ?? 0;
                cachedStatusStage = clampedStage;
                cachedStatusKills = kills;
                cachedStatusComplete = complete;
                cachedStatusPortuguese = pt;
                return result;
            }
        }

        internal string Prompt(Vector3 player, string use)
        {
            CostaCampaign.Node node = Current;
            if (node == null || node.ending != 0 || failed || complete || !CostaCampaign.TryPoint(node.anchor, out Vector3 anchor))
                return "";
            CostaCampaign.Stage[] stages = node.stages;
            int idx = Mathf.Clamp(stageIndex, 0, (stages?.Length ?? 1) - 1);
            if (stages == null || idx < 0 || idx >= stages.Length)
                return "";
            CostaCampaign.Stage stage = stages[idx];
            if (stage == null || !CostaJobs.Near(player, anchor, 4.5f))
                return "";
            return stage.type switch
            {
                CostaCampaign.StageType.LootCollect => L($"{use} Collect", $"{use} Recolher"),
                CostaCampaign.StageType.KeyChoice => L($"{use} Decide", $"{use} Decidir"),
                CostaCampaign.StageType.VehicleDelivery => L("Park the marked vehicle here", "Estacione o veículo marcado aqui"),
                _ => ""
            };
        }

        internal bool Step(Vector3 player, bool driving, float speed, bool use, bool invulnerable, int wanted, float delta)
        {
            DamageTaken = 0;
            DamageSource = null;
            CostaCampaign.Progress prog = progress?.Invoke();
            CostaCampaign.Node node = campaign?.Current(prog);
            if (node == null)
            {
                ClearScene();
                return false;
            }

            int decisions = prog?.decisions?.Length ?? 0;
            if (node.id != nodeId)
            {
                nodeId = node.id;
                decisionCount = decisions;
                stageIndex = 0;
                kills = 0;
                elapsed = 0;
                complete = node.ending != 0 || node.stages == null || node.stages.Length == 0;
                failed = false;
                escapeStarted = false;
                sawWanted = false;
                health = 100;
                ClearScene();
            }
            else if (decisions != decisionCount)
            {
                // A choice was accepted by the host; re-read the node on the next frame.
                decisionCount = decisions;
                nodeId = null;
                return false;
            }

            if (failed || complete || node.ending != 0)
                return false;
            CostaCampaign.Stage[] stages = node.stages;
            if (stages == null || stages.Length == 0)
            {
                complete = true;
                ClearScene();
                return false;
            }
            stageIndex = Mathf.Clamp(stageIndex, 0, stages.Length);
            if (stageIndex >= stages.Length)
            {
                complete = true;
                ClearScene();
                return false;
            }
            if (!CostaCampaign.TryPoint(node.anchor, out Vector3 anchor))
            {
                complete = true;
                ClearScene();
                return false;
            }

            CostaCampaign.Stage stage = stages[stageIndex];
            if (stage == null)
            {
                CompleteStage();
                return false;
            }
            if (float.IsFinite(delta) && delta > 0f)
                elapsed += delta;
            if (stage.timeLimit > 0f && elapsed > stage.timeLimit)
            {
                Fail();
                return false;
            }
            bool near = CostaJobs.Near(player, anchor, 4.5f);
            switch (stage.type)
            {
                case CostaCampaign.StageType.ReachLocation:
                    if (near)
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.CombatEliminate:
                    if (guards.Count == 0 && (player - anchor).sqrMagnitude < 68f * 68f)
                        SpawnGuards(anchor, Mathf.Clamp(stage.targetCount, 1, GuardOffsets.Length));
                    TickGuards(player, invulnerable, delta);
                    if (kills >= Mathf.Max(1, stage.targetCount))
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.VehicleDelivery:
                    if (driving && speed < 4f && near)
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.LootCollect:
                    if (near && use)
                    {
                        CompleteStage();
                        return true;
                    }
                    break;
                case CostaCampaign.StageType.EscapePolice:
                    if (!escapeStarted)
                    {
                        escapeStarted = true;
                        escalate?.Invoke(Mathf.Max(1, stage.wantedStars));
                    }
                    if (wanted > 0)
                        sawWanted = true;
                    if ((sawWanted || elapsed > 4f) && wanted == 0)
                        CompleteStage();
                    break;
                case CostaCampaign.StageType.KeyChoice:
                    if (near)
                        CompleteStage();
                    break;
            }
            return false;
        }

        internal bool TryHit(Collider hit, int damage) => TryHit(hit, damage, out _);

        internal bool TryHit(Collider hit, int damage, out bool kill)
        {
            kill = false;
            if (hit == null || damage <= 0)
                return false;
            foreach (Guard guard in guards)
            {
                if (guard == null || guard.Health <= 0 || guard.Hitbox != hit)
                    continue;
                guard.Health -= damage;
                if (guard.Health <= 0)
                {
                    guard.Health = 0;
                    if (guard.Character?.Root != null)
                        guard.Character.Root.gameObject.SetActive(false);
                    kill = true;
                    kills = Mathf.Max(0, kills + 1);
                    health = Mathf.Clamp(health + 4, 0, 100);
                    notice?.Invoke(L("Campaign target down", "Alvo da campanha eliminado"));
                }
                return true;
            }
            return false;
        }

        internal void Retry()
        {
            failed = false;
            complete = false;
            health = 100;
            kills = 0;
            elapsed = 0;
            escapeStarted = false;
            sawWanted = false;
            ClearScene();
            notice?.Invoke(L("Mission restarted", "Missão reiniciada"));
        }

        internal void Dispose()
        {
            ClearScene();
            if (root != null)
                UnityEngine.Object.Destroy(root.gameObject);
            if (enemyShot != null)
                UnityEngine.Object.Destroy(enemyShot);
        }

        private void CompleteStage()
        {
            stageIndex = Mathf.Max(0, stageIndex + 1);
            kills = 0;
            elapsed = 0;
            escapeStarted = false;
            sawWanted = false;
            ClearScene();
            CostaCampaign.Node node = Current;
            CostaCampaign.Stage[] stages = node?.stages;
            int total = stages?.Length ?? 0;
            if (total == 0 || stageIndex >= total)
            {
                stageIndex = total;
                complete = true;
                notice?.Invoke(L("Mission complete · return to the marker", "Missão concluída · volte ao marcador"));
            }
            else
                notice?.Invoke(L("Objective complete", "Objetivo concluído"));
        }

        private void Fail()
        {
            if (failed)
                return;
            failed = true;
            ClearScene();
            notice?.Invoke(L("Mission failed", "Missão falhou"));
        }

        private void SpawnGuards(Vector3 anchor, int count)
        {
            if (root == null)
                return;
            int spawnCount = Mathf.Clamp(count, 0, GuardOffsets.Length);
            if (spawnCount <= 0)
                return;
            scene = new GameObject("Campaign objective");
            scene.transform.SetParent(root, false);
            for (int i = 0; i < spawnCount; i++)
            {
                Vector3 point = Walkable(anchor + GuardOffsets[i]);
                HarborCharacter character = art.Person("Campaign guard", scene.transform, point,
                    new Color(0.52f, 0.21f, 0.18f));
                CapsuleCollider hitbox = character.Root.gameObject.AddComponent<CapsuleCollider>();
                hitbox.center = Vector3.up * 0.91f;
                hitbox.radius = 0.32f;
                hitbox.height = 1.82f;
                hitbox.isTrigger = true;
                Transform mount = new GameObject("Weapon mount").transform;
                mount.SetParent(character.Root, false);
                character.Animate(HarborCharacter.Motion.Idle);
                character.HoldWeapon(true, 0, true);
                mount.position = character.WeaponHand;
                Transform muzzle = HarborArsenal.BuildModel(art, mount, 0);
                GameObject flash = art.WeaponFlash(muzzle).gameObject;
                flash.SetActive(false);
                enemyShot ??= HarborArsenal.MakeShot("Campaign guard", 0);
                guards.Add(new Guard
                {
                    Character = character, Hitbox = hitbox, Flash = flash,
                    AimInterval = 1.65f + .18f * i
                });
            }
        }

        private void TickGuards(Vector3 player, bool invulnerable, float delta)
        {
            if (failed || guards.Count == 0)
                return;
            foreach (Guard guard in guards)
            {
                if (guard.Health <= 0 || guard.Character == null)
                    continue;
                guard.FlashTime -= delta;
                guard.Flash.SetActive(guard.FlashTime > 0f);
                Transform enemy = guard.Character?.Root;
                if (enemy == null)
                    continue;
                Vector3 toward = player - enemy.position;
                toward.y = 0f;
                bool aiming = toward.sqrMagnitude < 24f * 24f && Accessible(enemy.position, player);
                if (!aiming)
                {
                    guard.AimTime = 0f;
                    continue;
                }
                if (toward.sqrMagnitude > .001f)
                    enemy.rotation = Quaternion.LookRotation(toward);
                guard.AimTime += delta;
                if (guard.AimTime < guard.AimInterval)
                    continue;
                guard.AimTime = 0f;
                guard.FlashTime = .07f;
                effects.PlayShot(enemyShot, guard.Flash.transform.position, .28f);
                int amount = Mathf.Min(6, health);
                if (invulnerable || amount <= 0)
                    continue;
                health -= amount;
                DamageTaken += amount;
                DamageSource = enemy.position + Vector3.up;
                if (health <= 0)
                {
                    failed = true;
                    ClearScene();
                    return;
                }
            }
        }

        private void ClearScene()
        {
            foreach (Guard guard in guards)
                if (guard.Character != null)
                    guard.Character.Release();
            guards.Clear();
            if (scene != null)
            {
                scene.SetActive(false);
                UnityEngine.Object.Destroy(scene);
                scene = null;
            }
        }

        private static bool Accessible(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from + Vector3.up, to + Vector3.up, out RaycastHit hit,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private static Vector3 Walkable(Vector3 position) =>
            NavMesh.SamplePosition(position, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : position;
    }
}
