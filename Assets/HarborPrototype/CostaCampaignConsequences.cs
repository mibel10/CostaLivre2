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

        internal static bool LiaDisponivel(CostaCampaign.Progress p) =>
            Decided(p, "cl2_12_equipe") && Decided(p, "cl2_09_equipe");

        internal static bool RuiDisponivel(CostaCampaign.Progress p) =>
            Decided(p, "cl2_12_negocio");

        internal static int GuardCount(CostaCampaign.Node node, CostaCampaign.Stage stage, CostaCampaign.Progress progress)
        {
            int count = Mathf.Clamp(stage?.targetCount ?? 1, 1, 8);
            // Lia entrega a escala da milícia; os moradores abrem uma passagem na ponte.
            if (node?.id == "m6_cerco_favela" && Decided(progress, "c5_expor") ||
                node?.id == "m7_ponte_chamas" && Decided(progress, "c6_proteger"))
                count = Math.Max(1, count - 1);
            if (node?.id == "cl2_15" && Decided(progress, "cl2_07_equipe")) count--;
            if (node?.id == "cl2_15" && LiaDisponivel(progress)) count--;
            if (node?.id == "cl2_16" && Decided(progress, "cl2_14_equipe")) count--;
            return Math.Max(1, count);
        }

        internal static int Wanted(CostaCampaign.Node node, CostaCampaign.Stage stage, CostaCampaign.Progress progress)
        {
            int stars = Math.Max(1, stage?.wantedStars ?? 1);
            if (node?.id == "cl2_15" && RuiDisponivel(progress)) stars--;
            if (node?.id == "m11_livro_varela" && Decided(progress, "c10_guerra"))
                stars++;
            if (node?.id == "m13_sangue_marina" && Decided(progress, "c12_capturar"))
                stars--;
            if (node?.id == "cl2_04" && Decided(progress, "cl2_03_equipe") ||
                node?.id == "cl2_10" && Decided(progress, "cl2_09_equipe") ||
                node?.id == "cl2_13" && Decided(progress, "cl2_12_negocio")) stars--;
            return Mathf.Clamp(stars, 1, 5);
        }

        // Reputação projetada a partir de escolhas já gravadas. Saves antigos recuperam
        // o mesmo valor do histórico, sem criar uma segunda fonte que possa duplicar bônus.
        internal static int ReputacaoRegional(CostaCampaign.Progress progress, int regiao) => regiao switch
        {
            0 => (Decided(progress, "c2_reconstruir_oficina") ? 2 : 0) -
                (Decided(progress, "c2_tomar_divida") ? 1 : 0) + (Decided(progress, "c5_expor") ? 1 : 0),
            1 => (Decided(progress, "c6_proteger") ? 2 : 0) -
                (Decided(progress, "c10_guerra") ? 1 : 0),
            2 => (Decided(progress, "c12_capturar") ? 2 : 0),
            _ => 0
        };

        internal static int ReputacaoComApoio(CostaCampaign.Progress progress, int regiao, int apoio)
        {
            int narrativa = ReputacaoRegional(progress, regiao);
            // Ajuda comunitária repara a penalidade, sem recontar recompensa ou empilhar desconto positivo.
            return narrativa < 0 ? narrativa + Math.Clamp(apoio / 100, 0, -narrativa) : narrativa;
        }

        internal static float FatorDeReputacao(CostaCampaign.Progress progress, int regiao, int apoio = 0) =>
            Math.Clamp(1f - ReputacaoComApoio(progress, regiao, apoio) * .015f, .95f, 1.04f);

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
