using System;
using System.Collections.Generic;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed class CostaCampaign
    {
        public enum StageType { ReachLocation, CombatEliminate, VehicleDelivery, LootCollect, EscapePolice, KeyChoice }

        [Serializable] public sealed class Stage
        {
            public StageType type = StageType.ReachLocation;
            public string anchor;
            public string en, pt;
            public int targetCount = 1;
            public int wantedStars;
            public float timeLimit;
            public string Title => L(en, pt);
        }

        [Serializable] internal sealed class Progress
        {
            public string node;
            public int flags;
            public int journalist, mechanic, inspector;
            public string[] decisions = Array.Empty<string>();
        }

        [Serializable] public sealed class Choice
        {
            public string id, en, pt, next, cinematic;
            public int needs, earns, journalist, mechanic, inspector, pay;
            public int needTrust, contact, excludes, bonusFlags, bonusPay;
            [Tooltip("Completa um objetivo no mesmo local. Exige uma flag exclusiva de recompensa.")]
            public bool optional;
            public string Caption => L(en,pt);
        }

        [Serializable] public sealed class Node
        {
            public string id, anchor, en, pt, speaker, objective;
            public string cinematic;
            [Tooltip("Exige que o veículo chegue parado.")]
            public bool stoppedVehicle;
            public ConditionalDialogue[] dialogue;
            public Stage[] stages;
            public int act, loot = -1, ending;
            public string Title => L(en,pt);
            public Choice[] choices;
        }

        [Serializable] public sealed class ConditionalDialogue
        {
            public int flags;
            [TextArea] public string en, pt;
        }

        private readonly Dictionary<string,Node> nodes = new(StringComparer.Ordinal);
        private readonly Dictionary<string,string> captions = new(StringComparer.Ordinal);
        private readonly string first;

        internal static CostaCampaign Load()
        {
            CostaCampaignDefinition definition = Resources.Load<CostaCampaignDefinition>("Harbor/CampaignDefinition");
            if (definition != null)
            {
                try
                {
                    return definition.Compile();
                }
                catch (ArgumentException error)
                {
                    Debug.LogWarning("Campaign asset invalid; using the built-in action campaign. " + error.Message);
                }
            }
            return CostaCampaignDefinition.CreateDefaultCampaign();
        }

        internal static CostaCampaign CreateLinearActionCampaign()
        {
            Node[] linear =
            {
                new()
                {
                    id = "m1_dock", act = 1, anchor = "press", objective = "action",
                    en = "1/8: Dock Cargo Heist", pt = "1/8: Roubo no Cais",
                    speaker = "Ação · Porto",
                    dialogue = new[] { new ConditionalDialogue { en = "Hit the harbor depot, grab the guarded crate, and secure the stash.", pt = "Invada o depósito do porto, pegue a carga vigiada e garanta o saque." } },
                    choices = new[] { new Choice { id = "c1", en = "Complete Dock Heist (+$2,500)", pt = "Concluir Roubo no Cais (+$2.500)", next = "m2_delivery", pay = 2500 } }
                },
                new()
                {
                    id = "m2_delivery", act = 1, anchor = "workshop", objective = "vehicle", stoppedVehicle = true,
                    en = "2/8: Hot Car Delivery", pt = "2/8: Entrega Sob Pressão",
                    speaker = "Ação · Oficina",
                    dialogue = new[] { new ConditionalDialogue { en = "Drive a vehicle into the Coastal Workshop bay and park cleanly.", pt = "Dirija um veículo até a baia da Oficina Costeira e estacione." } },
                    choices = new[] { new Choice { id = "c2", en = "Deliver Vehicle (+$3,000)", pt = "Entregar Veículo (+$3.000)", next = "m3_robbery", pay = 3000 } }
                },
                new()
                {
                    id = "m3_robbery", act = 2, anchor = "exchange", objective = "loot", loot = -1,
                    en = "3/8: Store Hold-Up", pt = "3/8: Assalto ao Mercado",
                    speaker = "Ação · Assalto",
                    dialogue = new[] { new ConditionalDialogue { en = "Rob a store, intimidate hostages, and bring loot to the exchange.", pt = "Assalte uma loja, intimide os reféns e traga o saque ao receptador." } },
                    choices = new[] { new Choice { id = "c3", en = "Deliver Stolen Loot (+$4,000)", pt = "Entregar Saque (+$4.000)", next = "m4_escape", pay = 4000 } }
                },
                new()
                {
                    id = "m4_escape", act = 2, anchor = "plaza", objective = "action",
                    en = "4/8: Police Pursuit Escape", pt = "4/8: Fuga Quente",
                    speaker = "Ação · Perseguição",
                    dialogue = new[] { new ConditionalDialogue { en = "Shake off the heat and regroup at the central plaza.", pt = "Despiste a polícia e chegue à praça central." } },
                    choices = new[] { new Choice { id = "c4", en = "Confirm Escape (+$4,500)", pt = "Confirmar Fuga (+$4.500)", next = "m5_territory", pay = 4500 } }
                },
                new()
                {
                    id = "m5_territory", act = 2, anchor = "station", objective = "action",
                    en = "5/8: Turf Takeover", pt = "5/8: Guerra de Território",
                    speaker = "Ação · Território",
                    dialogue = new[] { new ConditionalDialogue { en = "Push back rival crews and report at the downtown sector.", pt = "Enfrente os rivais de gangue e avance pelo setor central." } },
                    choices = new[] { new Choice { id = "c5", en = "Claim Sector (+$5,500)", pt = "Dominar Setor (+$5.500)", next = "m6_stealth", pay = 5500 } }
                },
                new()
                {
                    id = "m6_stealth", act = 3, anchor = "museum", objective = "action",
                    en = "6/8: Silent Heist", pt = "6/8: Invasão Silenciosa",
                    speaker = "Ação · Furtividade",
                    dialogue = new[] { new ConditionalDialogue { en = "Infiltrate the museum perimeter and extract the vault key.", pt = "Infiltre o perímetro do museu e extraia a chave do cofre." } },
                    choices = new[] { new Choice { id = "c6", en = "Extract Key (+$6,000)", pt = "Extrair Chave (+$6.000)", next = "m7_convoy", pay = 6000 } }
                },
                new()
                {
                    id = "m7_convoy", act = 3, anchor = "regional", objective = "vehicle", stoppedVehicle = false,
                    en = "7/8: Highway Convoy", pt = "7/8: Comboio na Rodovia",
                    speaker = "Ação · Rodovia",
                    dialogue = new[] { new ConditionalDialogue { en = "Race up the Coastal Highway to Antutu City and intercept the convoy.", pt = "Acelere pela Rodovia Costeira até Antutu City para interceptar o comboio." } },
                    choices = new[] { new Choice { id = "c7", en = "Intercept Convoy (+$7,500)", pt = "Interceptar Comboio (+$7.500)", next = "m8_heist", pay = 7500 } }
                },
                new()
                {
                    id = "m8_heist", act = 3, anchor = "lobby", objective = "action",
                    en = "8/8: The Grand Coast Score", pt = "8/8: O Grande Golpe da Costa",
                    speaker = "Ação · Final",
                    dialogue = new[] { new ConditionalDialogue { en = "Storm the Grand Hotel vault and claim the biggest score in Santa Luz.", pt = "Invada o cofre do Grand Hotel e garanta o maior golpe de Santa Luz." } },
                    choices = new[] { new Choice { id = "c8", en = "Finish Campaign (+$15,000)", pt = "Concluir Grande Golpe (+$15.000)", next = "m_done", pay = 15000 } }
                },
                new()
                {
                    id = "m_done", act = 3, ending = 1,
                    en = "King of Santa Luz", pt = "Rei de Santa Luz",
                    speaker = "Campanha Concluída",
                    dialogue = new[] { new ConditionalDialogue { en = "You conquered every action mission in Costa Livre 2. Free roam is yours!", pt = "Você concluiu todas as missões de ação do Costa Livre 2. A cidade é sua!" } },
                    choices = Array.Empty<Choice>()
                }
            };
            return new CostaCampaign("m1_dock", linear, linearMode: true);
        }

        internal CostaCampaign(string start, Node[] objectives, bool linearMode = false)
        {
            if (objectives == null || objectives.Length == 0)
                throw new ArgumentException("A campanha precisa de objetivos.");
            first = start;
            if (linearMode)
            {
                foreach (Node node in objectives)
                {
                    nodes[node.id] = node;
                    foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                        captions[choice.id] = choice.Caption;
                }
                return;
            }
            var reachable = new HashSet<string>();
            var endings = new HashSet<int>();
            foreach (Node node in objectives)
            {
                if (node == null || string.IsNullOrWhiteSpace(node.id) || !nodes.TryAdd(node.id,node)
                    || node.ending == 0 && (!TryPoint(node.anchor,out _) || node.choices == null || node.choices.Length is < 1 or > 3))
                    throw new ArgumentException("Invalid campaign node.");
                if (node.ending != 0 && !endings.Add(node.ending))
                    throw new ArgumentException("Duplicate ending.");
                foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                    if (choice == null || string.IsNullOrWhiteSpace(choice.id)
                        || !captions.TryAdd(choice.id,choice.Caption) || choice.pay is < 0 or > 20000 || choice.bonusPay is < 0 or > 20000
                        || choice.contact is < 0 or > 2 || (choice.needs & choice.excludes) != 0
                        || choice.optional && (choice.next != node.id || choice.earns <= 0
                            || (choice.earns & (choice.earns - 1)) != 0 || (choice.earns & choice.needs) != 0))
                        throw new ArgumentException("Invalid campaign choice.");
            }
            var optionalRewards = new HashSet<int>();
            foreach (Node node in objectives)
                foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                    if (choice.optional && (!optionalRewards.Add(choice.earns)
                        || Array.Exists(objectives, other => Array.Exists(other.choices ?? Array.Empty<Choice>(),
                            branch => branch != choice && (branch.earns & choice.earns) != 0))))
                        throw new ArgumentException("Objetivo opcional sem flag exclusiva em " + node.id);

            var visiting = new HashSet<string>();
            void Visit(string id)
            {
                if (string.IsNullOrEmpty(id) || !nodes.TryGetValue(id,out Node node))
                    throw new ArgumentException("Unknown campaign destination: " + id);
                if (visiting.Contains(id))
                    throw new ArgumentException("Campaign path cycles at " + id);
                if (!reachable.Add(id)) return;
                visiting.Add(id);
                foreach (Choice choice in node.choices ?? Array.Empty<Choice>())
                    if (!choice.optional)
                        Visit(choice.next);
                visiting.Remove(id);
            }
            Visit(first);
            if (reachable.Count != nodes.Count || endings.Count < 3)
                throw new ArgumentException("Campaign requires every node to be reachable and at least three endings.");

            var visited = new HashSet<(string, int, int, int, int, int)>();
            var possibleEndings = new HashSet<int>();
            void CheckPaths(string id, int depth, Progress progress)
            {
                if (depth > 100)
                    throw new ArgumentException("Campaign path exceeds the saved decision limit.");
                if (!visited.Add((id,depth,progress.flags,progress.journalist,progress.mechanic,progress.inspector)))
                    return;
                if (visited.Count > 50000)
                    throw new ArgumentException("Campaign exceeds the path validation budget.");
                Node node = nodes[id];
                if (node.ending != 0)
                {
                    possibleEndings.Add(node.ending);
                    return;
                }
                bool canContinue = false;
                foreach (Choice choice in node.choices)
                {
                    if (!Available(choice,progress))
                        continue;
                    canContinue |= !choice.optional;
                    CheckPaths(choice.next,depth+1,Branch(progress,choice));
                }
                if (!canContinue)
                    throw new ArgumentException("No available choices at " + id);
            }
            CheckPaths(first,0,new Progress());
            if (!endings.SetEquals(possibleEndings))
                throw new ArgumentException("Campaign contains endings blocked by trust or flags.");
        }

        private static Progress Branch(Progress old, Choice choice) => new()
        {
            node = choice.next, flags = old.flags | choice.earns,
            journalist = old.journalist + choice.journalist,
            mechanic = old.mechanic + choice.mechanic,
            inspector = old.inspector + choice.inspector
        };

        internal Node Current(Progress progress) =>
            progress?.node != null && nodes.TryGetValue(progress.node,out var node) ? node : nodes[first];

        internal string Caption(string id) => id != null && captions.TryGetValue(id,out string caption) ? caption : id;

        internal static bool Available(Choice choice,Progress progress)
        {
            int flags = progress?.flags ?? 0;
            int trust = choice.contact switch
            {
                0 => progress?.journalist ?? 0,
                1 => progress?.mechanic ?? 0,
                _ => progress?.inspector ?? 0
            };
            return (flags & choice.needs) == choice.needs && (flags & choice.excludes) == 0 &&
                (!choice.optional || (flags & choice.earns) == 0) && trust >= choice.needTrust;
        }

        internal static string Dialogue(Node node, Progress progress)
        {
            if (node.dialogue != null)
                foreach (ConditionalDialogue dialogue in node.dialogue)
                    if (dialogue != null && ((progress?.flags ?? 0) & dialogue.flags) == dialogue.flags)
                        return L(dialogue.en, dialogue.pt);
            return node.Title;
        }

        internal bool Checkpoint(Progress progress,Vector3 position,bool driving,CostaBag bag,float vehicleSpeed = 0)
        {
            Node node = Current(progress);
            if (node.ending != 0 || !TryPoint(node.anchor,out Vector3 point) ||
                Mathf.Abs(position.y-point.y) > 1.2f || (position-point).sqrMagnitude > 4.2f*4.2f)
                return false;
            if (node.objective == "vehicle" && (!driving || node.stoppedVehicle && vehicleSpeed > .8f) || node.objective != "vehicle" && driving)
                return false;
            if (node.objective != "loot")
                return true;
            if (bag == null || bag.Count <= 0)
                return false;
            return node.loot < 0 || node.loot < bag.Amounts.Length && bag.Amounts[node.loot] > 0;
        }

        internal bool TryAdvance(CostaLedger ledger,CostaLedger.Account account, int index, string checkpoint, int serial,
            Vector3 position,bool driving,CostaBag bag,float vehicleSpeed = 0, CostaCheckpoint snapshot = null)
        {
            if (account == null)
                return false;
            Node node = Current(account.campaign);
            if (index < 0 || index >= (node.choices?.Length ?? 0) || checkpoint != node.id ||
                !Checkpoint(account.campaign,position,driving,bag,vehicleSpeed) || !Available(node.choices[index],account.campaign))
                return false;
            Choice choice = node.choices[index];
            Progress old = account.campaign ?? new();
            string[] trail = old.decisions ?? Array.Empty<string>();
            Array.Resize(ref trail,trail.Length+1);
            trail[^1] = choice.id;
            Progress progress = Branch(old,choice);
            progress.decisions = trail;
            if (snapshot != null)
            {
                snapshot.node = progress.node;
                snapshot.atObjective = choice.optional;
            }
            int bonus = choice.bonusFlags != 0 && (old.flags & choice.bonusFlags) == choice.bonusFlags
                ? choice.bonusPay : 0;
            return ledger.SaveCampaign(account,old.node,serial,progress,choice.pay + bonus,snapshot);
        }

        internal bool TryAdvanceDirect(CostaLedger ledger, CostaLedger.Account account, int index, int serial = 0,
            CostaCheckpoint snapshot = null)
        {
            Node node = Current(account?.campaign);
            if (account == null || node == null || node.ending != 0 || index < 0 ||
                index >= (node.choices?.Length ?? 0) || !Available(node.choices[index], account.campaign))
                return false;
            Choice choice = node.choices[index];
            Progress old = account.campaign ?? new Progress();
            string[] trail = old.decisions ?? Array.Empty<string>();
            Array.Resize(ref trail, trail.Length + 1);
            trail[^1] = choice.id;
            Progress progress = Branch(old, choice);
            progress.decisions = trail;
            if (snapshot != null)
            {
                snapshot.node = progress.node;
                snapshot.atObjective = choice.optional;
            }
            int bonus = choice.bonusFlags != 0 && (old.flags & choice.bonusFlags) == choice.bonusFlags
                ? choice.bonusPay : 0;
            return ledger.SaveCampaign(account, old.node, serial, progress, choice.pay + bonus, snapshot);
        }

        internal static bool TryPoint(string anchor,out Vector3 point)
        {
            point = anchor switch
            {
                "press" => new(-48,0,43),
                "workshop" => CostaBuildTuning.CityWorkshop + new Vector3(.9f,0,-5.4f),
                "museum" => CostaCity.Museum + new Vector3(3.2f,0,-4.5f),
                "lobby" => CostaCity.Hotel + new Vector3(-4.2f,0,-3.6f),
                "station" => CostaCity.Station + new Vector3(2.5f,0,-5.8f),
                "exchange" => CostaCity.Vendors[1] + new Vector3(3.4f,0,-1.6f),
                "delivery" => new(-30,0,153),
                "plaza" => new(-31,0,76),
                "regional" => new(-31,0,CostaCity.Districts[1].Center),
                "cais" => HarborBlockout.Cargo,
                "calado" => new(CostaCity.HighwayX,0,CostaCity.Districts[0].Center),
                "antutu" => new(CostaCity.HighwayX,0,CostaCity.Districts[1].Center),
                "vice" => new(CostaCity.HighwayX,0,CostaCity.Districts[2].Center),
                "hotel" => CostaCity.Hotel + new Vector3(-4.2f,0,-3.6f),
                "museu" => CostaCity.Museum + new Vector3(3.2f,0,-4.5f),
                "oficina" => CostaBuildTuning.CityWorkshop + new Vector3(.9f,0,-5.4f),
                "praca" => new(-31,0,76),
                _ => default
            };
            return point.sqrMagnitude > 0;
        }
    }
}
