using System;
using UnityEngine;
using UnityEngine.AI;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Império Criminal de Santa Luz: 4 esquemas compráveis e evoluíveis,
    // lavagem progressiva de Dinheiro Sujo em saldo limpo e defesa contra Raids.
    internal sealed class CostaEmpireSystem
    {
        internal readonly struct SchemeDef
        {
            internal readonly string En;
            internal readonly string Pt;
            internal readonly Vector3 Position;
            internal readonly int BuyPrice;
            internal readonly int BaseCapacity;
            internal readonly int BaseLaunderPerCycle;

            internal string Name => L(En, Pt);

            internal SchemeDef(string en, string pt, Vector3 pos, int price, int cap, int launder)
            {
                En = en;
                Pt = pt;
                Position = pos;
                BuyPrice = price;
                BaseCapacity = cap;
                BaseLaunderPerCycle = launder;
            }
        }

        internal static readonly SchemeDef[] Schemes =
        {
            new("Quay Chop Yard", "Desmanche da Doca", new(-18f, 0f, -14f), 12000, 6000, 550),
            new("Rosa Nights Front", "Boate Rosa Nights", new(-72f, 0f, CostaCity.Districts[2].Center - 14f), 22000, 12000, 1200),
            new("Cold Cargo Pier", "Doca de Carga Fria", new(CostaOrlaPorto.BalcaoFrio.X, 0f, CostaOrlaPorto.BalcaoFrio.Z), 30000, 18000, 1500),
            new("Clandestine Press", "Gráfica Clandestina", new(-74f, 0f, 62f), 18000, 9000, 850)
        };

        internal const float CycleSeconds = 20f;
        internal const float RaidDuration = 90f;
        private const int RaidEnemies = 3;

        private readonly HarborBlockout art;
        private readonly Transform root;
        private readonly HarborCharacter[] raiders = new HarborCharacter[RaidEnemies];
        private readonly NavMeshAgent[] agents = new NavMeshAgent[RaidEnemies];
        private readonly CostaNpcReactions[] reactions = new CostaNpcReactions[RaidEnemies];
        private readonly CapsuleCollider[] hitboxes = new CapsuleCollider[RaidEnemies];
        private readonly CostaRaidContact[] contatos = new CostaRaidContact[RaidEnemies];
        private float proximoImpacto, proximoAviso;
        internal Vector3? AvisoDeMira { get; private set; }
        internal bool VidroProtegeu{get;private set;}
        internal Vector3? OrigemDoDano { get; private set; }

        private readonly float[] proximoCaminhoEm = new float[RaidEnemies];
        private readonly Vector3[] ultimoDestino = new Vector3[RaidEnemies];
        private float nextCycleAt = CycleSeconds, salvarInvasaoEm;
        private bool? invasaoDefendida;
        internal int ActiveRaidScheme { get; private set; } = -1;
        internal float RaidRemaining { get; private set; }
        internal Vector3? ActiveRaidPoint => ActiveRaidScheme >= 0 && ActiveRaidScheme < Schemes.Length
            ? Schemes[ActiveRaidScheme].Position : null;

        internal CostaEmpireSystem() { }

        internal CostaEmpireSystem(HarborBlockout art, Transform parent)
        {
            this.art = art;
            root = new GameObject("Criminal Empire Raids").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < RaidEnemies; i++)
            {
                var body = art.Person($"Raid attacker {i + 1}", root, Vector3.zero, new Color(.78f, .24f, .24f));
                body.Root.gameObject.SetActive(false);
                var agent = body.Root.gameObject.AddComponent<NavMeshAgent>();
                agent.speed = 4.2f;
                agent.radius = .36f;
                agent.height = CostaEscalaHumana.Altura;
                var col = body.Root.gameObject.AddComponent<CapsuleCollider>();
                col.height = CostaEscalaHumana.Altura;
                col.radius = .36f;
                col.center = Vector3.up * (CostaEscalaHumana.Altura * .5f);
                var rx = CostaNpcReactions.Attach(body.Root.gameObject, body, 65f, courage: 1f, canDropCash: false, ensureCollider: false);
                rx.ImmuneToIntimidation = true;
                raiders[i] = body;
                agents[i] = agent;
                reactions[i] = rx;
                hitboxes[i] = col;
            }
        }

        internal static bool Owns(CostaEmpireSave save, int scheme) =>
            save != null && scheme >= 0 && scheme < CostaEmpireSave.SchemeCount &&
            (save.ownedMask & (1 << scheme)) != 0;

        internal static int MaxStock(int scheme, int capLevel) =>
            Schemes[Mathf.Clamp(scheme, 0, Schemes.Length - 1)].BaseCapacity * (1 + Mathf.Clamp(capLevel, 0, 3));

        internal static int LaunderPerCycle(int scheme, int launderLevel) =>
            Mathf.RoundToInt(Schemes[Mathf.Clamp(scheme, 0, Schemes.Length - 1)].BaseLaunderPerCycle *
                (1f + 0.45f * Mathf.Clamp(launderLevel, 0, 3)));

        internal static int UpgradePrice(int scheme, int track, int currentLevel)
        {
            int next = Mathf.Clamp(currentLevel + 1, 1, 3);
            int baseCost = Schemes[Mathf.Clamp(scheme, 0, Schemes.Length - 1)].BuyPrice / 4;
            return baseCost * next + track * 600;
        }

        internal static bool TryBuyScheme(CostaEmpireSave save, int scheme, int availableClean, out int cost)
        {
            cost = 0;
            if (save == null || scheme < 0 || scheme >= CostaEmpireSave.SchemeCount || Owns(save, scheme))
                return false;
            cost = Schemes[scheme].BuyPrice;
            if (availableClean < cost) return false;
            save.ownedMask |= 1 << scheme;
            return true;
        }

        internal static bool TryUpgradeScheme(CostaEmpireSave save, int scheme, int track, int availableClean, out int cost)
        {
            cost = 0;
            if (!Owns(save, scheme) || track is < 0 or > 2) return false;
            int[] arr = track == 0 ? save.securityLevel : track == 1 ? save.capacityLevel : save.launderLevel;
            if (arr[scheme] >= 3) return false;
            cost = UpgradePrice(scheme, track, arr[scheme]);
            if (availableClean < cost) return false;
            arr[scheme]++;
            return true;
        }

        internal static int DepositDirtyToScheme(CostaEmpireSave save, int scheme, int amount, int playerDirtyCash)
        {
            if (!Owns(save, scheme) || amount <= 0 || playerDirtyCash <= 0) return 0;
            int cap = MaxStock(scheme, save.capacityLevel[scheme]);
            int space = Mathf.Max(0, cap - save.dirtyStock[scheme]);
            int moved = Mathf.Min(amount, Mathf.Min(playerDirtyCash, space));
            save.dirtyStock[scheme] += moved;
            return moved;
        }

        internal static void TickCycle(CostaEmpireSave save, bool hasHacker, out int cleanGain, out int raidScheme)
        {
            cleanGain = 0;
            raidScheme = -1;
            if (save == null || save.ownedMask == 0) return;

            int nowSec = (int)Math.Min(int.MaxValue, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            int totalHeatDelta = 0;
            int highestStockScheme = -1;
            int highestStock = 0;

            for (int i = 0; i < CostaEmpireSave.SchemeCount; i++)
            {
                if (!Owns(save, i)) continue;
                if (save.pausedUntilUtc[i] > nowSec) continue;
                int stock = save.dirtyStock[i];
                if (stock <= 0) continue;

                int rate = LaunderPerCycle(i, save.launderLevel[i]);
                if (hasHacker) rate = Mathf.RoundToInt(rate * 1.2f);
                int processed = Mathf.Min(stock, rate);
                save.dirtyStock[i] -= processed;
                // Taxa de lavagem: 85% convertido em dinheiro limpo (92% na Boate Costa Rosa Nights).
                float efficiency = i == 1 ? 0.92f : 0.85f;
                cleanGain += Mathf.Max(1, Mathf.RoundToInt(processed * efficiency));

                int sec = save.securityLevel[i];
                totalHeatDelta += Mathf.Max(2, 7 - sec * 2);
                if (save.dirtyStock[i] > highestStock)
                {
                    highestStock = save.dirtyStock[i];
                    highestStockScheme = i;
                }
            }

            if (cleanGain == 0)
                save.heat = Mathf.Max(0, save.heat - 4);
            else
                save.heat = Mathf.Clamp(save.heat + totalHeatDelta, 0, 100);

            if (save.heat >= 75 && highestStockScheme >= 0)
            {
                raidScheme = highestStockScheme;
                save.heat = 40;
            }
        }

        internal static void ResolveRaid(CostaEmpireSave save, int scheme, bool defended, out int bonusClean)
        {
            bonusClean = 0;
            if (save == null || !Owns(save, scheme)) return;
            if (defended)
            {
                save.heat = 0;
                bonusClean = 1500;
            }
            else
            {
                save.dirtyStock[scheme] /= 2;
                int nowSec = (int)Math.Min(int.MaxValue, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                save.pausedUntilUtc[scheme] = nowSec + 120;
                save.heat = 15;
            }
        }

        internal void StartRaid(int scheme)
        {
            if (ActiveRaidScheme >= 0 || scheme < 0 || scheme >= Schemes.Length || raiders[0] == null)
                return;
            ActiveRaidScheme = scheme;
            RaidRemaining = RaidDuration;
            proximoImpacto = proximoAviso = 0f;
            Vector3 center = Schemes[scheme].Position;
            for (int i = 0; i < RaidEnemies; i++)
            {
                float ang = i * (Mathf.PI * 2f / RaidEnemies);
                Vector3 pos = center + new Vector3(Mathf.Cos(ang) * 7f, 0f, Mathf.Sin(ang) * 7f);
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                    pos = hit.position;
                raiders[i].Root.gameObject.SetActive(true);
                raiders[i].Root.position = pos;
                agents[i].Warp(pos);
                reactions[i].ResetForSpawn(65f);
                contatos[i] = default;
                proximoCaminhoEm[i] = 0f;
            }
        }

        internal void StopRaid()
        {
            ActiveRaidScheme = -1;
            RaidRemaining = 0f;
            invasaoDefendida = null;
            salvarInvasaoEm = 0f;
            for (int i = 0; i < RaidEnemies; i++)
                if (raiders[i] != null)
                    raiders[i].Root.gameObject.SetActive(false);
        }

        internal static bool TentarGravarCiclo(CostaEmpireSave anterior, bool hasHacker,
            Func<CostaEmpireSave, int, bool> registrar, out CostaEmpireSave pronto, out int cleanGain, out int triggered)
        {
            pronto = anterior.Copiar();
            TickCycle(pronto, hasHacker, out cleanGain, out triggered);
            bool alterado = cleanGain > 0 || pronto.heat != anterior.heat;
            if (!alterado || registrar?.Invoke(pronto, cleanGain) == true) return true;
            pronto = anterior;
            cleanGain = 0;
            triggered = -1;
            return false;
        }

        internal bool TickRuntime(float dt,Vector3 playerPos,Vector3 miraNoJogador,Collider jogador,CostaVehicle veiculo,
            CostaEffects efeitos,bool protegido,CostaEmpireSave save,bool hasHacker,
            Func<CostaEmpireSave, int, bool> registrar, out int cleanGain, out int raidStarted, out int raidEnded, out bool raidDefended, out int raidBonus,
            out int damageToPlayer)
        {
            cleanGain = 0;
            raidStarted = -1;
            raidEnded = -1;
            raidDefended = false;
            raidBonus = 0;
            damageToPlayer = 0;
            AvisoDeMira=OrigemDoDano=null;VidroProtegeu=false;

            if (save == null || save.ownedMask == 0) return false;

            nextCycleAt -= dt;
            if (nextCycleAt <= 0f && !invasaoDefendida.HasValue)
            {
                bool confirmado = TentarGravarCiclo(save, hasHacker, registrar, out var pronto, out cleanGain, out int triggered);
                nextCycleAt = confirmado ? CycleSeconds : .5f;
                if (confirmado)
                {
                    save = pronto;
                    if (triggered >= 0 && ActiveRaidScheme < 0)
                    {
                        StartRaid(triggered);
                        raidStarted = ActiveRaidScheme;
                    }
                }
            }

            if (ActiveRaidScheme >= 0 && !invasaoDefendida.HasValue)
            {
                RaidRemaining -= dt;
                int alive = 0;
                Vector3 center = Schemes[ActiveRaidScheme].Position;
                float now = Time.time;
                for (int i = 0; i < RaidEnemies; i++)
                {
                    if (reactions[i] == null || !reactions[i].Alive)
                    {
                        if (raiders[i] != null && raiders[i].Root.gameObject.activeSelf && reactions[i]?.IsLaunched != true)
                            raiders[i].Root.gameObject.SetActive(false);
                        continue;
                    }
                    alive++;
                    Vector3 pos = raiders[i].Root.position;
                    float distSq = (playerPos - pos).sqrMagnitude;
                    Vector3 target = distSq < 42f * 42f ? playerPos : center;
                    if (agents[i].isOnNavMesh && now >= proximoCaminhoEm[i])
                    {
                        bool primeiro = proximoCaminhoEm[i] <= 0f;
                        proximoCaminhoEm[i] = now + .2f + .025f * i;
                        var agent = agents[i];
                        if (primeiro || (target - ultimoDestino[i]).sqrMagnitude > .5f ||
                            !agent.pathPending && !agent.hasPath && (target - pos).sqrMagnitude > 1f)
                        {
                            if (agent.SetDestination(target)) ultimoDestino[i] = target;
                        }
                    }
                    raiders[i].Animate(agents[i].velocity.sqrMagnitude > .15f ? HarborCharacter.Motion.Run : HarborCharacter.Motion.Idle);
                    Vector3 origem = pos + Vector3.up * 1.35f;
                    bool podeMirar = !protegido && distSq < 24f * 24f && raiders[i].Root.gameObject.activeSelf &&
                        !reactions[i].IsLaunched && !reactions[i].IsRecovering &&
                        (!Physics.Linecast(origem, miraNoJogador, out RaycastHit bloqueio,
                            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ||
                         bloqueio.collider == jogador || veiculo != null && veiculo.OwnsCollider(bloqueio.collider));
                    switch (contatos[i].Tick(now, podeMirar))
                    {
                        case CostaRaidContact.Sinal.Aviso when now >= proximoAviso:
                            AvisoDeMira = origem;
                            proximoAviso = now + 2.5f;
                            break;
                        case CostaRaidContact.Sinal.Disparo when now >= proximoImpacto:
                            if (CostaRaidContact.AplicarImpacto(now, protegido, UnityEngine.Random.value < .45f, ref proximoImpacto))
                            {
                                if(CostaDanoVeicular.CabineProtegePrimeiroImpacto(veiculo!=null,
                                    veiculo?.IsBike==true,veiculo?.Wrecked==true,veiculo?.GlassMask??0))
                                {
                                    veiculo.QuebrarJanelaDoCondutor(efeitos);
                                    VidroProtegeu=true;AvisoDeMira=origem;
                                    proximoImpacto=now+1.15f;
                                }
                                else{damageToPlayer=6;OrigemDoDano=origem;}
                            }
                            break;
                    }
                }
                if (alive == 0 || RaidRemaining <= 0f)
                {
                    invasaoDefendida = alive == 0;
                    for (int i = 0; i < RaidEnemies; i++)
                        if (raiders[i] != null) raiders[i].Root.gameObject.SetActive(false);
                }
            }
            if (invasaoDefendida is bool venceu && Time.time >= salvarInvasaoEm)
            {
                salvarInvasaoEm = Time.time + .5f;
                var pronto = save.Copiar();
                ResolveRaid(pronto, ActiveRaidScheme, venceu, out int premio);
                if (registrar?.Invoke(pronto, premio) == true)
                {
                    raidDefended = venceu;
                    raidEnded = ActiveRaidScheme;
                    raidBonus = premio;
                    StopRaid();
                }
            }
            return cleanGain > 0 || raidStarted >= 0 || raidEnded >= 0;
        }
    }
}
