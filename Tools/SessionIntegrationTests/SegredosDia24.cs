using System;
using System.IO;
using System.Text;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarSegredosDia24()
        {
            var pasta = Directory.CreateTempSubdirectory("costa-segredos24-");
            try
            {
                string path = Path.Combine(pasta.FullName, "ledger");
                var inicial = new CostaLedger(path);
                var conta = inicial.Get("solo");
                inicial.MigrateSolo(conta, 0, 0, 0, new int[CostaBag.Catalog.Length]);
                conta.relics = 1 << 3;
                Verificar(inicial.SaveSolo(conta), "grava conta para fixture legado");
                var arquivo = new CostaArquivoTransacional(path);
                byte[] dados = arquivo.Ler(x => x);
                const string campoNovo = ",\"segredos24\":0";
                string json = dados == null ? "" : Encoding.UTF8.GetString(dados);
                Verificar(json.Contains(campoNovo) && arquivo.Gravar(Encoding.UTF8.GetBytes(json.Replace(campoNovo, ""))),
                    "fixture tem JSON antigo sem campo do Dia 24");
                inicial = new CostaLedger(path);
                conta = inicial.Get("solo");
                Verificar(conta.soloMigrated && conta.segredos24 == 0 && conta.relics == 1 << 3,
                    "JSON antigo preserva relíquias e inicia sem achados");
                int cash = conta.cash, ativo = conta.activeGarageVehicle, relics = conta.relics;
                var contaOnline = inicial.Get("jogador-online");
                Verificar(!inicial.ResgatarSegredo24(contaOnline, 0, 2500, 16),
                    "chamada à conta online do mesmo livro é recusada");
                var outro = new CostaLedger(Path.Combine(pasta.FullName, "outro")).Get("solo");
                Verificar(!inicial.ResgatarSegredo24(null, 0, 2500, 16) &&
                    !inicial.ResgatarSegredo24(outro, 0, 2500, 16), "sem conta ou de outro livro recusados");
                Verificar(!inicial.ResgatarSegredo24(conta, -1, 2500, 16) &&
                    !inicial.ResgatarSegredo24(conta, 20, 2500, 16) &&
                    !inicial.ResgatarSegredo24(conta, 0, 1, 16) &&
                    !inicial.ResgatarSegredo24(conta, 0, 2500, 21), "índice, prêmio e veículo adulterados recusados");
                conta.segredos24 = 1 << 25;
                Verificar(!inicial.ResgatarSegredo24(conta, 0, 2500, 16), "máscara inválida recusada");
                conta.segredos24 = 0;
                var falha = new CostaLedger(path, _ => false);
                var semGravar = falha.Get("solo");
                Verificar(!falha.ResgatarSegredo24(semGravar, 0, 2500, 16) &&
                    semGravar.cash == cash && semGravar.segredos24 == 0 && semGravar.relics == relics &&
                    (semGravar.ownedVehicles & (1 << 16)) == 0 && semGravar.activeGarageVehicle == ativo,
                    "falha reverte dinheiro, legado e posse");
                Verificar(!falha.Disponivel, "publicação incerta bloqueia nova tentativa até reler");
                Verificar(inicial.ResgatarSegredo24(conta, 0, 2500, 16) &&
                    conta.cash == cash + 2500 && conta.relics == relics &&
                    conta.segredos24 == 1 && (conta.ownedVehicles & (1 << 16)) != 0 &&
                    conta.activeGarageVehicle == ativo, "dinheiro, posse e flag juntos; seleção e legado intactos");
                Verificar(!inicial.ResgatarSegredo24(conta, 0, 2500, 16) && conta.cash == cash + 2500,
                    "não credita duas vezes em memória");
                var reaberto = new CostaLedger(path);
                var depois = reaberto.Get("solo");
                Verificar(depois.cash == cash + 2500 && depois.segredos24 == 1 &&
                    depois.relics == relics && (depois.ownedVehicles & (1 << 16)) != 0,
                    "salva e recarrega todas as partes");
                Verificar(!reaberto.ResgatarSegredo24(depois, 0, 2500, 16), "não duplica depois de reiniciar");
                Verificar(reaberto.ResgatarSegredo24(depois, 1, 2500, 21), "segundo segredo funciona");
                var final = new CostaLedger(path).Get("solo");
                Verificar(final.cash == cash + 5000 && final.segredos24 == 3 &&
                    (final.ownedVehicles & (1 << 16)) != 0 && (final.ownedVehicles & (1 << 21)) != 0,
                    "reabertura preserva ambos carros e créditos");
                Verificar(reaberto.BuyVehicle(depois, 27, 1), "veículo de achado comprado antes");
                int antesDaFlecha = depois.cash;
                int ativoDaFlecha = depois.activeGarageVehicle;
                Verificar(reaberto.ResgatarSegredo24(depois, 2, 2500, 27) &&
                    depois.cash == antesDaFlecha + 2500 && depois.activeGarageVehicle == ativoDaFlecha,
                    "compra anterior mantém o carro e recebe somente o dinheiro do achado");
                int total = depois.cash;
                for (int i = 3; i < CostaSegredos24.Todos.Length; i++)
                {
                    var local = CostaSegredos24.Todos[i];
                    total += local.Premio;
                    Verificar(reaberto.ResgatarSegredo24(depois, i, local.Premio, local.Veiculo),
                        "crédito válido para o achado " + i);
                    Verificar(!reaberto.ResgatarSegredo24(depois, i, local.Premio, local.Veiculo),
                        "sem duplicar o achado " + i);
                }
                var todos = new CostaLedger(path).Get("solo");
                Verificar(todos.segredos24 == CostaLedger.MascaraSegredos24 && todos.cash == total &&
                    todos.relics == relics, "os vinte achados persistem sem alterar as doze relíquias");
            }
            finally { pasta.Delete(true); }
        }
    }
}
