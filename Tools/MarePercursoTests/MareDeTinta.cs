using UnityEngine;
using Cam = CostaLivre.CostaCampaign;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private static void TestarTinta(string pasta)
        {
            for (int i = 0; i < 2; ++i)
            {
                var jogo = new HarborRun();
                jogo.Iniciar(40 + i * 3, pasta);
                try { jogo.InvestigarTinta(i); }
                finally { jogo.campaignRunner.Dispose(); }
            }
            Console.WriteLine("Maré de Tinta: runner solo em PT e EN; entrada, pistas, falha, retomada e retorno ao capítulo 3.");
        }

        private void InvestigarTinta(int escolha)
        {
            for (numero = 1; numero <= 2; numero++)
            {
                Passo(Vector3.zero);
                foreach (var etapa in Capitulo.stages) EtapaAtual(etapa);
                Escolher(numero == 1 ? 0 : 1);
            }
            Exigir(Capitulo.id == CostaCampaignDefinition.MareDeTinta, "Desvio pela caixa de Nando");
            Passo(Vector3.zero);
            int saldo = jobs.Account.cash;
            for (int i = 0; i < Capitulo.stages.Length; ++i)
            {
                var etapa = Capitulo.stages[i];
                Vector3 alvo = P(etapa.anchor);
                Confirmar(i);
                if (etapa.anchor == "praia")
                {
                    Retomar(i);
                    var legitima = CostaCampaignExecution.CaixaDaPraia(alvo, 2);
                    var falsa = CostaCampaignExecution.CaixaDaPraia(alvo, 1);
                    Exigir(!Passo(alvo, usar:true) && Etapa == i && campaignRunner.Prompt(alvo, "E") == "" &&
                        campaignRunner.Prompt(legitima, "E").Contains(CostaText.Portuguese ? "duas" : "two") &&
                        campaignRunner.Prompt(falsa, "E").Contains(CostaText.Portuguese ? "uma" : "one"),
                        "Os prompts diferenciam as duas caixas em qualquer idioma");
                    Passo(falsa, usar:true, carro:0);
                    Confirmar(i);
                    Passo(legitima, usar:true);
                    Reiniciar(i);
                    Exigir(jobs.Account.cash == saldo && Passo(falsa, usar:true), "Resolver sem crédito adiantado");
                }
                else
                {
                    EtapaAtual(etapa);
                    if (etapa.type == Cam.StageType.WorldContact)
                        Exigir(avisos[^1] == (CostaText.Portuguese ? etapa.responsePt : etapa.responseEn),
                            "Fala de " + etapa.speaker);
                }
                Confirmar(i + 1);
            }
            Escolher(escolha);
            Exigir(Capitulo.id == "cl2_03" && jobs.Account.cash == saldo + (escolha == 0 ? 1250 : 1750),
                "Pagamento único antes do resgate");
        }
    }
}
