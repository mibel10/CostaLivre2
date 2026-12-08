using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Projeção pessoal, derivada do histórico. Não altera a sala nem repete pagamentos ao carregar.
    internal static class CostaCampaignConsequences
    {
        internal const int Version = 1;
        [Serializable] internal sealed class Receipt
        {
            public int version = Version;
            public string id, node, choice, next;
            public string scope = "personal";
            public int reward;
        }

        internal static bool Decided(CostaCampaign.Progress progress, string id) =>
            Array.IndexOf(progress?.decisions ?? Array.Empty<string>(), id) >= 0;

        internal static void Record(CostaCampaign.Progress progress, string node, CostaCampaign.Choice choice, int reward)
        {
            var old = progress.consequences ?? Array.Empty<Receipt>();
            string id = "campaign:v1:" + choice.id;
            if (Array.Exists(old, receipt => receipt?.id == id))
                return;
            var next = new Receipt[old.Length + 1];
            Array.Copy(old, next, old.Length);
            next[old.Length] = new Receipt { id = id, node = node, choice = choice.id, next = choice.next, reward = reward };
            progress.consequences = next;
            progress.consequenceVersion = Version;
        }

        internal static int GuardCount(CostaCampaign.Node node, CostaCampaign.Stage stage, CostaCampaign.Progress progress)
        {
            int count = Mathf.Clamp(stage?.targetCount ?? 1, 1, 8);
            // Lia entrega a escala da milícia; os moradores abrem uma passagem na ponte.
            if (node?.id == "m6_cerco_favela" && Decided(progress, "c5_expor") ||
                node?.id == "m7_ponte_chamas" && Decided(progress, "c6_proteger"))
                count = Math.Max(1, count - 1);
            return count;
        }

        internal static int Wanted(CostaCampaign.Node node, CostaCampaign.Stage stage, CostaCampaign.Progress progress)
        {
            int stars = Math.Max(1, stage?.wantedStars ?? 1);
            if (node?.id == "m11_livro_varela" && Decided(progress, "c10_guerra"))
                stars++;
            if (node?.id == "m13_sangue_marina" && Decided(progress, "c12_capturar"))
                stars--;
            return Mathf.Clamp(stars, 1, 5);
        }

        internal static bool WorkshopSupport(CostaCampaign.Progress progress) => Decided(progress, "c2_reconstruir_oficina");

        internal static string Preview(CostaCampaign.Choice choice, CostaCampaign.Progress progress)
        {
            if (choice == null) return "";
            int bonus = choice.bonusFlags != 0 && ((progress?.flags ?? 0) & choice.bonusFlags) == choice.bonusFlags
                ? Math.Max(0, choice.bonusPay) : 0;
            string effect = choice.id switch
            {
                "c2_reconstruir_oficina" => L("Workshop: +25 health every 95s", "Oficina: +25 vida a cada 95s"),
                "c5_expor" => L("Hill: one fewer guard per wave", "Morro: menos um guarda por onda"),
                "c6_proteger" => L("Bridge: one fewer guard", "Ponte: menos um guarda"),
                "c10_guerra" => L("Press escape: +1 wanted star", "Fuga da imprensa: +1 estrela"),
                "c12_capturar" => L("Marina escape: -1 wanted star", "Fuga da marina: -1 estrela"),
                "calado_escolha_festa" => L("Convoy reward: +$350", "Prêmio do comboio: +$350"),
                "calado_escolha_amizade" => L("Duda meets you before the convoy", "Duda te recebe antes do comboio"),
                "porto_escolha_coop" => L("Final pier support: first aid", "Apoio final no píer: primeiros socorros"),
                "porto_escolha_oficina" => L("Final pier support: ammunition", "Apoio final no píer: munição"),
                _ => ""
            };
            string trust = choice.journalist != 0 ? $"Lia {choice.journalist:+0;-0}" :
                choice.mechanic != 0 ? $"Duda/Rui {choice.mechanic:+0;-0}" :
                choice.inspector != 0 ? $"Célia {choice.inspector:+0;-0}" : "";
            return $"{L("Personal", "Pessoal")} · +${Math.Max(0, choice.pay) + bonus}" +
                (trust.Length > 0 ? " · " + trust : "") + (effect.Length > 0 ? " · " + effect : "");
        }
    }
}
