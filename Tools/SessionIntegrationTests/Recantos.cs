using System.IO;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarRelicarios()
        {
            var pasta = Directory.CreateTempSubdirectory("CL2-recantos-");
            try
            {
                string caminho = Path.Combine(pasta.FullName,"livro");
                var fichas = CostaEnderecos.Recantos;
                int[] ids = { 6,9,11 };
                int mask = 1 << 4; // Outra relíquia de um save anterior.
                var anterior = new CostaLedger(caminho);
                var antiga = anterior.Get("solo");
                anterior.MigrateSolo(antiga,0,0,0,new int[CostaBag.Catalog.Length]);
                antiga.relics = mask;
                int saldo = antiga.cash;
                Verificar(anterior.SaveSolo(antiga),"salva antes dos recantos");
                for (int i=0;i<ids.Length;i++)
                {
                    int id = fichas[i].Relicario;
                    Verificar(id==ids[i],"preserva o índice do colecionável");
                    var falha = new CostaLedger(caminho,_=>false);
                    var antes = falha.Get("solo");
                    Verificar(!falha.Apply(antes,CostaLedger.Operation.Reward,500,relic:id)
                        && antes.relics==mask && antes.cash==saldo,"falha de escrita sem perda ou prêmio");
                    var livro = new CostaLedger(caminho);
                    Verificar(livro.Apply(livro.Get("solo"),CostaLedger.Operation.Reward,500,relic:id),
                        "recebe a relíquia");
                    mask |= 1<<id;
                    saldo += 500;
                    var reaberto = new CostaLedger(caminho);
                    var depois = reaberto.Get("solo");
                    Verificar(!reaberto.Apply(depois,CostaLedger.Operation.Reward,500,relic:id) &&
                        depois.cash==saldo && depois.relics==mask,"reabrir sem prêmio duplicado");
                }
            }
            finally { pasta.Delete(true); }
        }
    }
}
