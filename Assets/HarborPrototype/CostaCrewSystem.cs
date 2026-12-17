using System;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Elenco persistente de até 4 comparsas recrutáveis (Motorista, Atirador, Hacker, Olheiro),
    // com até 2 ativos em campo acompanhando o jogador, embarcando em veículos e dando suporte.
    internal sealed class CostaCrewSystem
    {
        internal const int RoleDriver = 0;
        internal const int RoleGunner = 1;
        internal const int RoleHacker = 2;
        internal const int RoleScout = 3;

        private readonly HarborBlockout art;
        private readonly Transform root;
        private readonly HarborCharacter[] bodies = new HarborCharacter[CostaCrewSave.MaxActive];
        private readonly NavMeshAgent[] agents = new NavMeshAgent[CostaCrewSave.MaxActive];
        private readonly CostaNpcReactions[] reactions = new CostaNpcReactions[CostaCrewSave.MaxActive];
        private readonly int[] spawnedSlot = { -1, -1 };
        private readonly float[] fireCooldown = new float[CostaCrewSave.MaxActive];
        private CostaCrewSave currentSave;

        internal bool TemHackerAtivo => HasActiveRole(currentSave, RoleHacker);
        internal bool TemMotoristaAtivo => HasActiveRole(currentSave, RoleDriver);
        internal bool TemOlheiroAtivo => HasActiveRole(currentSave, RoleScout);

        internal CostaCrewSystem() { }

        internal CostaCrewSystem(HarborBlockout art, Transform parent)
        {
            this.art = art;
            root = new GameObject("Recruitable Crew").transform;
            root.SetParent(parent, false);
            Color[] colors = { new(.18f, .52f, .64f), new(.64f, .38f, .18f) };
            for (int i = 0; i < CostaCrewSave.MaxActive; i++)
            {
                var body = art.Person($"Crew companion {i + 1}", root, Vector3.zero, colors[i]);
                body.Root.gameObject.SetActive(false);
                var agent = body.Root.gameObject.AddComponent<NavMeshAgent>();
                agent.speed = 5.1f;
                agent.radius = .34f;
                agent.height = CostaEscalaHumana.Altura;
                var col = body.Root.gameObject.AddComponent<CapsuleCollider>();
                col.height = CostaEscalaHumana.Altura;
                col.radius = .34f;
                col.center = Vector3.up * (CostaEscalaHumana.Altura * .5f);
                var rx = CostaNpcReactions.Attach(body.Root.gameObject, body, 110f, courage: 1f, canDropCash: false, ensureCollider: false);
                rx.ImmuneToIntimidation = true;
                bodies[i] = body;
                agents[i] = agent;
                reactions[i] = rx;
            }
        }

        internal static int HirePrice(int role) => role switch
        {
            RoleDriver => 2400,
            RoleGunner => 3000,
            RoleHacker => 3500,
            _ => 2000
        };

        internal static string RoleName(int role) => role switch
        {
            RoleDriver => L("Getaway Driver", "Motorista de Fuga"),
            RoleGunner => L("Heavy Gunner", "Atirador Pesado"),
            RoleHacker => L("Systems Hacker", "Hacker"),
            _ => L("Street Scout", "Olheiro")
        };

        internal static string RoleBonusText(int role, int level) => role switch
        {
            RoleDriver => L($"Car delivery -40% CD · +{level * 5}% armor", $"Entrega -40% CD · +{level * 5}% blindagem"),
            RoleGunner => L($"Combat escort · +{level * 12} HP", $"Escolta armada · +{level * 12} Vida"),
            RoleHacker => L($"-25% Pay'n'Spray · +{20 + level * 4}% launder", $"-25% Pay'n'Spray · +{20 + level * 4}% lavagem"),
            _ => L("Marks Chop Shop & patrols", "Marca Desmanche e rondas")
        };

        internal static bool HasActiveRole(CostaCrewSave save, int role)
        {
            if (save?.members == null) return false;
            return (save.activeSlot0 >= 0 && save.activeSlot0 < save.members.Length &&
                    save.members[save.activeSlot0].hired && save.members[save.activeSlot0].role == role) ||
                   (save.activeSlot1 >= 0 && save.activeSlot1 < save.members.Length &&
                    save.members[save.activeSlot1].hired && save.members[save.activeSlot1].role == role);
        }

        internal static int CutPercent(CostaCrewSave save)
        {
            if (save?.members == null) return 0;
            int cut = 0;
            if (save.activeSlot0 >= 0 && save.activeSlot0 < save.members.Length && save.members[save.activeSlot0].hired)
                cut += 4 + save.members[save.activeSlot0].level;
            if (save.activeSlot1 >= 0 && save.activeSlot1 < save.members.Length && save.members[save.activeSlot1].hired)
                cut += 4 + save.members[save.activeSlot1].level;
            return cut;
        }

        internal static bool TryHire(CostaCrewSave save, int slot, int availableClean, out int cost)
        {
            cost = 0;
            if (save?.members == null || slot < 0 || slot >= CostaCrewSave.MaxRoster)
                return false;
            var m = save.members[slot];
            if (m.hired) return false;
            cost = HirePrice(m.role);
            if (availableClean < cost) return false;
            m.hired = true;
            m.level = 1;
            m.xp = 0;
            m.loyalty = 75;
            if (save.activeSlot0 < 0) save.activeSlot0 = slot;
            else if (save.activeSlot1 < 0) save.activeSlot1 = slot;
            return true;
        }

        internal static bool ToggleActive(CostaCrewSave save, int slot)
        {
            if (save?.members == null || slot < 0 || slot >= CostaCrewSave.MaxRoster || !save.members[slot].hired)
                return false;
            if (save.activeSlot0 == slot) { save.activeSlot0 = -1; return true; }
            if (save.activeSlot1 == slot) { save.activeSlot1 = -1; return true; }
            if (save.activeSlot0 < 0) { save.activeSlot0 = slot; return true; }
            if (save.activeSlot1 < 0) { save.activeSlot1 = slot; return true; }
            save.activeSlot0 = save.activeSlot1;
            save.activeSlot1 = slot;
            return true;
        }

        internal static bool GrantXp(CostaCrewSave save, int xpGain)
        {
            if (save?.members == null || xpGain <= 0) return false;
            bool leveled = false;
            for (int i = 0; i < CostaCrewSave.MaxActive; i++)
            {
                int s = i == 0 ? save.activeSlot0 : save.activeSlot1;
                if (s < 0 || s >= save.members.Length) continue;
                var m = save.members[s];
                if (!m.hired || m.level >= 5) continue;
                m.xp += xpGain;
                int req = m.level * 100;
                if (m.xp >= req)
                {
                    m.xp -= req;
                    m.level++;
                    m.loyalty = Mathf.Min(100, m.loyalty + 5);
                    leveled = true;
                }
            }
            return leveled;
        }

        internal void SyncSave(CostaCrewSave save) => currentSave = save;

        internal void HideAll()
        {
            for (int i = 0; i < CostaCrewSave.MaxActive; i++)
            {
                if (bodies[i] != null) bodies[i].Root.gameObject.SetActive(false);
                spawnedSlot[i] = -1;
            }
        }

        internal void Tick(float dt, Vector3 playerPos, float playerYaw, CostaVehicle playerCar, CostaCrewSave save,
            bool online, CostaEffects effects)
        {
            currentSave = save;
            if (online || save == null || bodies[0] == null)
            {
                HideAll();
                return;
            }

            // O primeiro comparsa pode disparar callbacks. Preserve os dois
            // índices deste quadro sem alocar um vetor, inclusive com vaga vazia.
            int primeiro = save.activeSlot0, segundo = save.activeSlot1;
            // Ao dispensar a dupla, ainda passe uma vez para recolher os corpos.
            if (primeiro < 0 && segundo < 0 && spawnedSlot[0] < 0 && spawnedSlot[1] < 0)
                return;

            long nowUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            for (int i = 0; i < CostaCrewSave.MaxActive; i++)
            {
                int slot = i == 0 ? primeiro : segundo;
                bool valid = slot >= 0 && slot < save.members.Length && save.members[slot].hired &&
                             save.members[slot].recoverUntilUtc <= nowUtc;
                if (!valid)
                {
                    if (bodies[i].Root.gameObject.activeSelf)
                        bodies[i].Root.gameObject.SetActive(false);
                    spawnedSlot[i] = -1;
                    continue;
                }

                var member = save.members[slot];
                if (!bodies[i].Root.gameObject.activeSelf || spawnedSlot[i] != slot)
                {
                    Vector3 spawnPos = playerPos + Quaternion.Euler(0f, playerYaw, 0f) * new Vector3(i == 0 ? -1.8f : 1.8f, 0f, -2.2f);
                    if (NavMesh.SamplePosition(spawnPos, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                        spawnPos = hit.position;
                    bodies[i].Root.gameObject.SetActive(true);
                    bodies[i].Root.position = spawnPos;
                    agents[i].Warp(spawnPos);
                    reactions[i].ResetForSpawn(90f + member.level * 15f);
                    spawnedSlot[i] = slot;
                }

                if (!reactions[i].Alive)
                {
                    member.recoverUntilUtc = nowUtc + 90;
                    bodies[i].Root.gameObject.SetActive(false);
                    spawnedSlot[i] = -1;
                    continue;
                }

                // Se o jogador estiver em carro com assento livre, o comparsa embarca.
                if (playerCar != null && !playerCar.IsBike && i + 1 < playerCar.SeatCount)
                {
                    if (agents[i].enabled) agents[i].enabled = false;
                    bodies[i].Root.SetPositionAndRotation(playerCar.RaizOcupante(i + 1), playerCar.RotacaoCabine);
                    bodies[i].Passageiro(playerCar);
                    continue;
                }

                if (!agents[i].enabled)
                {
                    agents[i].enabled = true;
                    Vector3 exitPos = playerPos + new Vector3(i == 0 ? -1.6f : 1.6f, 0f, -1.8f);
                    if (NavMesh.SamplePosition(exitPos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                        agents[i].Warp(hit.position);
                }

                // Combate próximo contra inimigos hostis ativos (ex. raiders ou gangues).
                // A consulta só serve à ação deste comparsa, não à navegação.
                // Refaça-a ao liberar a ação: o primeiro já pode ter mudado a cena.
                float agora = Time.time;
                var targetEnemy = agora >= fireCooldown[i] ? FindHostileNearby(bodies[i].Root.position, 22f) : null;
                if (targetEnemy != null)
                {
                    fireCooldown[i] = agora + Mathf.Max(0.45f, 1.1f - member.level * 0.1f);
                    Vector3 dir = (targetEnemy.transform.position - bodies[i].Root.position).normalized;
                    bodies[i].Root.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z));
                    int dmg = member.role == RoleGunner ? 18 + member.level * 4 : 11 + member.level * 2;
                    targetEnemy.TakeHit(dmg, targetEnemy.transform.position + Vector3.up, -dir, dir * 3f);
                    effects?.PlayAt(CostaEffects.Cue.Incoming, bodies[i].Root.position + Vector3.up * 1.4f, 0.35f);
                }

                Vector3 followPos = playerPos + Quaternion.Euler(0f, playerYaw, 0f) * new Vector3(i == 0 ? -2.2f : 2.2f, 0f, -2.6f);
                float distSq = (bodies[i].Root.position - followPos).sqrMagnitude;
                if (distSq > 36f * 36f)
                {
                    if (NavMesh.SamplePosition(followPos, out NavMeshHit warpHit, 6f, NavMesh.AllAreas))
                        agents[i].Warp(warpHit.position);
                }
                else if (distSq > 2.2f * 2.2f && agents[i].isOnNavMesh)
                {
                    agents[i].SetDestination(followPos);
                }
                bodies[i].Animate(agents[i].velocity.sqrMagnitude > .2f ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Idle);
            }
        }

        private CostaNpcReactions FindHostileNearby(Vector3 origin, float radius)
        {
            float best = radius * radius;
            CostaNpcReactions chosen = null;
            var list = CostaNpcReactions.Active;
            for (int i = 0; i < list.Count; i++)
            {
                var npc = list[i];
                if (npc == null || !npc.ImmuneToIntimidation || !npc.Alive ||
                    npc == reactions[0] || npc == reactions[1]) continue;
                float d = (npc.transform.position - origin).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    chosen = npc;
                }
            }
            return chosen;
        }
    }
}
