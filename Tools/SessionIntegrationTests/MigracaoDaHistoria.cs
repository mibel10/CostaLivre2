using System;
using System.IO;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarMigracaoDaHistoria()
        {
            var pasta = Directory.CreateTempSubdirectory("CL2-historia-");
            try
            {
                string caminho = Path.Combine(pasta.FullName, "livro");
                var antigo = new CostaLedger(caminho);
                var conta = antigo.Get("perfil-migracao");
                conta.versaoNarrativa = 0;
                conta.cash = 13579;
                conta.personal = 2800;
                conta.ownedVehicles = 5;
                conta.properties = 3;
                conta.soloMigrated = true;
                conta.soloBag = new int[CostaBag.Catalog.Length];
                conta.soloBag[0] = 2;
                conta.campaign = new CostaCampaign.Progress { node = "m2_divida_sangue", decisions = new[] { "c1_lia_manifest" } };
                conta.campanhaArquivada = new CostaCampaign.Progress { node = "mare_02" };
                conta.checkpoint = new CostaCheckpoint { node = conta.campaign.node, health = 71 };
                if (!antigo.SaveSolo(conta)) throw new Exception("Falha ao montar o livro anterior");
                string copia = null;
                for (int leitura = 0; leitura < 2; leitura++)
                {
                    var livro = new CostaLedger(caminho);
                    var atual = livro.Get(conta.key);
                    if (atual.versaoNarrativa != 1 || atual.campaign != null || atual.campanhaArquivada != null ||
                        atual.checkpoint != null || atual.cash != 13579 || atual.personal != 2800 ||
                        atual.ownedVehicles != 5 || atual.properties != 3 || atual.soloBag[0] != 2 ||
                        atual.history.Length != 0 || string.IsNullOrEmpty(atual.narrativaAnterior) ||
                        !atual.narrativaAnterior.Contains("c1_lia_manifest") || !atual.narrativaAnterior.Contains("mare_02") ||
                        !atual.narrativaAnterior.Contains("m2_divida_sangue") ||
                        copia != null && copia != atual.narrativaAnterior)
                        throw new Exception("Migração divergente na leitura " + leitura);
                    copia = atual.narrativaAnterior;
                    if (!livro.SaveSolo(atual)) throw new Exception("Falha ao persistir a migração");
                }
            }
            finally { pasta.Delete(true); }
        }
    }
}
