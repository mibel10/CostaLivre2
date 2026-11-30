using System;
using UnityEngine;

namespace CostaLivre
{
    [CreateAssetMenu(menuName = "Costa Livre/Campanha ramificada")]
    public sealed class CostaCampaignDefinition : ScriptableObject
    {
        [SerializeField] private string start = "intro";
        [SerializeField] private CostaCampaign.Node[] objectives;

        internal CostaCampaign Compile() => new(start, objectives);

        internal static CostaCampaign CreateDefaultCampaign()
        {
            CostaCampaign.Node[] nodes =
            {
                Mission("m1_carga", "cais", 1, "Hot Cargo", "Carga Quente", "Ação · Cais",
                    "Hit the quay depot, clear the guards and escape with the case.",
                    "Invada o depósito do cais, elimine os guardas e fuja com a maleta.",
                    new[]
                    {
                        Reach("cais", "Reach the quay depot", "Chegue ao depósito do cais"),
                        Combat("cais", 4, "Eliminate the guards", "Elimine os guardas"),
                        Loot("cais", "Collect the case", "Recolha a maleta"),
                        Escape(1, "Lose the police", "Despiste a polícia")
                    },
                    new[] { Choice("c1_carga", "Deliver the cargo (+$2,500)", "Entregar a carga (+$2.500)", "m2_oficina", 2500) }),

                Mission("m2_oficina", "oficina", 1, "Workshop Debt", "Dívida na Oficina", "Ação · Oficina",
                    "Take the marked car to the workshop bay in Santa Luz.",
                    "Leve o carro marcado até a baia da oficina em Santa Luz.",
                    new[]
                    {
                        Reach("oficina", "Reach the workshop", "Chegue à oficina"),
                        Delivery("oficina", "Deliver the vehicle", "Entregue o veículo")
                    },
                    new[] { Choice("c2_oficina", "Settle the debt (+$3,000)", "Quitar a dívida (+$3.000)", "m3_golpe", 3000) }),

                Mission("m3_golpe", "praca", 1, "First Score", "Primeiro Golpe", "Ação · Joalheria",
                    "Clear the jewelers and decide who receives the cargo.",
                    "Limpe a joalheria e decida quem recebe a carga.",
                    new[]
                    {
                        Reach("praca", "Reach the jeweler", "Chegue à joalheria"),
                        Combat("praca", 5, "Eliminate the security", "Elimine os seguranças"),
                        Decision("praca", "Choose a contact", "Escolha um contato")
                    },
                    new[]
                    {
                        Choice("c3_lia", "Hand the cargo to Lia", "Entregar a carga à Lia", "m4_comboio", 3500),
                        Choice("c3_rui", "Hand the cargo to Rui", "Entregar a carga ao Rui", "m4_comboio", 3500)
                    }),

                Mission("m4_comboio", "calado", 2, "Highway Convoy", "Comboio na Rodovia", "Ação · Rodovia",
                    "Intercept the convoy in Calado City and shake the heat.",
                    "Intercepte o comboio em Calado City e despiste a polícia.",
                    new[]
                    {
                        Reach("calado", "Reach Calado City", "Chegue a Calado City"),
                        Delivery("calado", "Intercept the vehicle", "Intercepte o veículo"),
                        Escape(2, "Lose the convoy police", "Despiste a polícia do comboio")
                    },
                    new[] { Choice("c4_comboio", "Secure the convoy (+$4,500)", "Garantir o comboio (+$4.500)", "m5_museu", 4500) }),

                Mission("m5_museu", "museu", 2, "Museum Break-In", "Invasão ao Museu", "Ação · Museu",
                    "Storm the Santa Luz Museum, take the artifact and disappear.",
                    "Invada o Museu de Santa Luz, leve o artefato e desapareça.",
                    new[]
                    {
                        Reach("museu", "Reach the museum", "Chegue ao museu"),
                        Combat("museu", 6, "Eliminate the guards", "Elimine os guardas"),
                        Loot("museu", "Collect the artifact", "Recolha o artefato"),
                        Escape(2, "Lose the police", "Despiste a polícia")
                    },
                    new[] { Choice("c5_museu", "Extract the artifact (+$5,500)", "Extrair o artefato (+$5.500)", "m6_cerco", 5500) }),

                Mission("m6_cerco", "antutu", 2, "Antutu Siege", "Cerco em Antutu", "Ação · Antutu",
                    "Survive the siege and choose how the crew answers the police.",
                    "Sobreviva ao cerco e escolha como a crew responde à polícia.",
                    new[]
                    {
                        Reach("antutu", "Reach Antutu City", "Chegue a Antutu City"),
                        Combat("antutu", 8, "Survive the waves", "Sobreviva às ondas"),
                        Decision("antutu", "Choose your path", "Escolha seu caminho")
                    },
                    new[]
                    {
                        Choice("c6_celia", "Deal with Inspector Célia", "Acordo com a Inspetora Célia", "m7_retomada", 6000),
                        Choice("c6_guerra", "Total war", "Guerra Total", "m7_retomada", 6000)
                    }),

                Mission("m7_retomada", "cais", 3, "Take Back the Quay", "Retomada do Cais", "Ação · Cais",
                    "Retake the warehouses and push the rival crew out for good.",
                    "Retome os armazéns e expulse a crew rival de vez.",
                    new[]
                    {
                        Reach("cais", "Reach the warehouses", "Chegue aos armazéns"),
                        Combat("cais", 8, "Clear the warehouses", "Limpe os armazéns")
                    },
                    new[] { Choice("c7_retomada", "Claim the quay (+$7,000)", "Dominar o cais (+$7.000)", "m8_assalto", 7000) }),

                Mission("m8_assalto", "hotel", 3, "The Grand Score", "O Grande Assalto", "Ação · Grand Hotel",
                    "Crack the Grand Hotel vault and escape the three-star response.",
                    "Arrombe o cofre do Grand Hotel e fuja da resposta três estrelas.",
                    new[]
                    {
                        Reach("hotel", "Reach the Grand Hotel", "Chegue ao Grand Hotel"),
                        Loot("hotel", "Crack the vault", "Arrombe o cofre"),
                        Escape(3, "Escape the police", "Fuja da polícia")
                    },
                    new[] { Choice("c8_assalto", "Finish the heist (+$9,000)", "Concluir o assalto (+$9.000)", "m9_acerto", 9000) }),

                Mission("m9_acerto", "vice", 3, "Reckoning", "Acerto de Contas", "Ação · Vice City",
                    "Face the boss in Vice City and decide the future of the coast.",
                    "Enfrente o chefe em Vice City e decida o futuro do litoral.",
                    new[]
                    {
                        Reach("vice", "Reach Vice City", "Chegue a Vice City"),
                        Combat("vice", 6, "Defeat the boss and escort", "Derrote o chefe e a escolta"),
                        Decision("vice", "Choose the ending", "Escolha o final")
                    },
                    new[]
                    {
                        Choice("c9_rei", "Take the crown", "Assumir o trono", "end_rei", 12000),
                        Choice("c9_limpa", "Clean up the coast", "Limpar a costa", "end_limpa", 12000),
                        Choice("c9_fuga", "Run for the horizon", "Fugir para o horizonte", "end_fuga", 12000)
                    }),

                Ending("end_rei", 1, "King of the Coast", "Rei do Litoral", "Campanha concluída",
                    "You rule Santa Luz. Every dock, hotel and highway answers to your crew.",
                    "Você domina Santa Luz. Cada cais, hotel e rodovia responde à sua crew."),
                Ending("end_limpa", 2, "Clean Coast", "Costa Limpa", "Campanha concluída",
                    "The cartel falls and the coast gets a rare second chance.",
                    "O cartel cai e o litoral ganha uma rara segunda chance."),
                Ending("end_fuga", 3, "Horizon Escape", "Fuga para o Horizonte", "Campanha concluída",
                    "You leave Santa Luz behind with a full tank and no regrets.",
                    "Você deixa Santa Luz para trás com o tanque cheio e sem arrependimentos.")
            };
            return new CostaCampaign("m1_carga", nodes);
        }

        private static CostaCampaign.Node Mission(string id, string anchor, int act, string en, string pt,
            string speaker, string dialogueEn, string dialoguePt, CostaCampaign.Stage[] stages,
            CostaCampaign.Choice[] choices) => new()
        {
            id = id, anchor = anchor, act = act, objective = "action", en = en, pt = pt, speaker = speaker,
            dialogue = new[]
            {
                new CostaCampaign.ConditionalDialogue { en = dialogueEn, pt = dialoguePt }
            },
            stages = stages, choices = choices
        };

        private static CostaCampaign.Node Ending(string id, int ending, string en, string pt, string speaker,
            string dialogueEn, string dialoguePt) => new()
        {
            id = id, ending = ending, act = 3, en = en, pt = pt, speaker = speaker,
            dialogue = new[]
            {
                new CostaCampaign.ConditionalDialogue { en = dialogueEn, pt = dialoguePt }
            },
            choices = Array.Empty<CostaCampaign.Choice>()
        };

        private static CostaCampaign.Choice Choice(string id, string en, string pt, string next, int pay) => new()
        {
            id = id, en = en, pt = pt, next = next, pay = pay
        };

        private static CostaCampaign.Stage Reach(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.ReachLocation, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        private static CostaCampaign.Stage Combat(string anchor, int count, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.CombatEliminate, anchor = anchor, en = en, pt = pt, targetCount = count
        };

        private static CostaCampaign.Stage Delivery(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.VehicleDelivery, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        private static CostaCampaign.Stage Loot(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.LootCollect, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        private static CostaCampaign.Stage Escape(int wanted, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.EscapePolice, en = en, pt = pt, targetCount = 1, wantedStars = wanted
        };

        private static CostaCampaign.Stage Decision(string anchor, string en, string pt) => new()
        {
            type = CostaCampaign.StageType.KeyChoice, anchor = anchor, en = en, pt = pt, targetCount = 1
        };

        [ContextMenu("Validar campanha")]
        private void ValidateCampaign()
        {
            try
            {
                Compile();
                Debug.Log("Campanha válida. Todos os objetivos e finais estão acessíveis.", this);
            }
            catch (ArgumentException exception)
            {
                Debug.LogError(exception.Message, this);
            }
        }
    }
}
