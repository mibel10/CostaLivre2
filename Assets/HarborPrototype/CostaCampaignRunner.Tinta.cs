using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaCampaignRunner
    {
        private bool pistasMontadas;

        // O texto identifica a mesma caixa que o anfitrião vai verificar, sem
        // exigir que o jogador distinga cores ou enxergue o detalhe de longe.
        private static string PromptDaCaixa(Vector3 jogador, Vector3 marco, string usar) =>
            CostaCampaignExecution.FaixasAoAlcance(jogador, marco) switch
            {
                1 => L($"{usar} Open crate with one stripe", $"{usar} Abrir caixa com uma faixa"),
                2 => L($"{usar} Open crate with two stripes", $"{usar} Abrir caixa com duas faixas"),
                _ => ""
            };

        private void MostrarPistas(CostaCampaign.Stage etapa, Vector3 marco, Vector3 jogador)
        {
            if (pistasMontadas || etapa.type != CostaCampaign.StageType.LootCollect ||
                !CostaJobs.Near(jogador, marco, 38f)) return;
            pistasMontadas = true;
            if (scene == null)
            {
                scene = new GameObject("Maré de Tinta");
                scene.transform.SetParent(root, false);
            }
            // Parte da cena da etapa, nunca da cidade permanente ou de seu NavMesh.
            void Peca(string nome, Vector3 ponto, Vector3 tamanho, Color tinta)
            {
                var peca = art.Box(nome, ponto, tamanho, tinta, bake: false);
                peca.transform.SetParent(scene.transform, true);
            }
            Color tinta = new(.09f, .17f, .24f);
            Color papel = new(.98f, .91f, .63f);
            if (etapa.anchor == "porto_radio")
            {
                Peca("Pasta de carga", marco + Vector3.up * .04f, new(.72f, .075f, .5f), tinta);
                Peca("Via carbono", marco + Vector3.up * .084f, new(.56f, .012f, .43f), papel);
                for (int i = -1; i <= 1; i += 2)
                    Peca("Marca do lacre", marco + new Vector3(.09f * i, .094f, 0f), new(.056f, .008f, .36f), tinta);
                return;
            }
            for (int faixas = 1; faixas <= 2; ++faixas)
            {
                Vector3 caixa = CostaCampaignExecution.CaixaDaPraia(marco, faixas);
                Peca("Caixote de carga", caixa + Vector3.up * .31f, new(.98f, .61f, .72f), tinta);
                Peca("Tampa", caixa + Vector3.up * .64f, new(1f, .065f, .75f), new(.5f, .31f, .18f));
                for (int i = 0; i < faixas; i++)
                {
                    float dx = (i - (faixas - 1) * .5f) * .37f;
                    Peca("Faixa do lote", caixa + new Vector3(dx, .346f, 0), new(.129f, .69f, .775f), papel);
                }
                Peca("Lacre", caixa + Vector3.up * .71f, new(.18f, .04f, .135f), new(.85f, .2f, .08f));
            }
        }
    }
}
