using System;
using System.IO;
using System.Linq;
using static CostaLivre.CostaLedger;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // O reconhecimento de um comando inócuo na mesma fila TCP é uma barreira;
        // não mover o avatar antes de o host consumir um comando recusado.
        private static void EsperarFilaEconomica(Laboratorio l, CostaSession cliente)
        {
            int proximo = cliente.EquipAcknowledged + 1;
            cliente.Equip(-1, proximo);
            l.Esperar(() => cliente.EquipAcknowledged == proximo, "fila de comandos processada");
        }

        private static void TestarVendaPersistente()
        {
            using var l = new Laboratorio(2);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            int saldo = conta.cash;
            int prata = CostaBag.Catalog[1].Price;
            Account Reler() => new CostaLedger(l.caminho).Get(conta.key);
            l.Posicionar(1, CostaRobberies.Sites[0].Point);
            l.gravacoesRestantes = 0;
            cliente.Request("loot", 0);
            l.Esperar(() => l.errosDeDisco > 0, "primeira coleta recusada pelo disco", 420);
            for (int i = 0; i < 10; i++) l.Passo();
            Verificar(l.errosDeDisco == 1 && cliente.Bag.Count == 0 && conta.networkBag == null,
                "sem crédito parcial nem gravação por quadro");
            l.gravacoesRestantes = int.MaxValue;
            l.Esperar(() => cliente.Bag.Count == 3, "coleta pela sessão");
            Verificar(Reler().networkBag[1] == 2, "duas unidades iguais persistidas");
            cliente.Request("sell", 1);
            EsperarFilaEconomica(l, cliente);
            l.Posicionar(1, CostaCity.Vendors[0]);
            Verificar(conta.cash == saldo && conta.serial == 0, "não vende longe do ponto");

            l.gravacoesRestantes = 0;
            int falhas = l.errosDeDisco;
            cliente.Request("sell", 1);
            int pedido = cliente.nextTransaction;
            l.Esperar(() => l.errosDeDisco > falhas, "falha induzida na venda");
            Verificar(conta.cash == saldo && conta.networkBag[1] == 2 && conta.serial == 0 &&
                l.Par(1).Bag.Count == 3 && Reler().networkBag[1] == 2, "falha preserva o livro e o espelho");
            l.gravacoesRestantes = int.MaxValue;
            void Repetir(int seq) => cliente.Send(new Frame { type = "sell", index = 1, transaction = seq });
            Repetir(pedido);
            Repetir(pedido);
            l.Esperar(() => cliente.Cash == saldo + prata && cliente.Bag.Count == 2, "nova tentativa única");
            Verificar(conta.networkBag[1] == 1 && conta.serial == pedido && Reler().serial == pedido,
                "serial, mochila e saldo foram gravados juntos");
            l.Cair(1);
            // O livro vence a cópia volátil mesmo se ela ainda apontar para o quadro anterior.
            l.Host.disconnected[conta.key].State.Bag.Clear();
            l.Voltar(1);
            l.Posicionar(1, CostaCity.Vendors[0]);
            Repetir(pedido);
            Repetir(pedido - 1);
            EsperarFilaEconomica(l, cliente);
            Verificar(cliente.Cash == saldo + prata && cliente.Bag.Amounts[1] == 1 &&
                conta.history.Length == 1, "reconexão e comandos antigos não vendem outra unidade");
            cliente.Request("sell", -1);
            int final = saldo + prata * 2 + CostaBag.Catalog[0].Price;
            l.Esperar(() => cliente.Cash == final && cliente.Bag.Count == 0, "venda integral, preço do catálogo");
            var salva = Reler();
            Verificar(salva.cash == final && salva.networkBag.Sum() == 0 && salva.history.Length == 2,
                "reabertura confirma venda e nenhuma duplicação");
        }

        private static void TestarTransferenciasPersistentes()
        {
            using var l = new Laboratorio(2);
            var cliente = l.salas[1];
            var a = l.Par(1).Account;
            var b = l.Par(0).Account;
            int saldo = a.cash;
            l.Posicionar(1, Terminals[0]);
            cliente.BankRequest(Operation.Deposit, 900, 0);
            l.Esperar(() => cliente.BankPersonal == 900 && cliente.Cash == saldo - 900, "depósito confirmado");
            int serial = a.serial;
            l.gravacoesRestantes = 0;
            cliente.BankRequest(Operation.Transfer, 325, l.Id(0));
            l.Esperar(() => !l.Host.ledger.BankWritePending && l.errosDeDisco > 0, "falha da transferência assíncrona");
            Verificar(a.personal == 900 && b.personal == 0 && a.serial == serial && b.history.Length == 0,
                "transferência revertida em ambas as contas");
            l.gravacoesRestantes = int.MaxValue;
            int pedido = cliente.nextTransaction;
            void Transferir() => cliente.Send(new Frame { type = "bank", index = (int)Operation.Transfer,
                amount = 325, transaction = pedido, id = l.Id(0) });
            Transferir();
            Transferir();
            l.Esperar(() => cliente.BankPersonal == 575 && l.Host.BankPersonal == 325,
                "transferência confirmada nos dois clientes");
            Transferir();
            l.Cair(1);
            l.Voltar(1);
            l.Posicionar(1, Terminals[0]);
            Transferir();
            EsperarFilaEconomica(l, cliente);
            var livro = new CostaLedger(l.caminho);
            var de = livro.Get(a.key);
            var para = livro.Get(b.key);
            Verificar(de.personal == 575 && para.personal == 325 && de.serial == pedido &&
                de.history.Length == 2 && para.history.Length == 1 &&
                de.history[^1].id == para.history[^1].id && de.history[^1].amount == -325 &&
                para.history[^1].amount == 325, "um único recibo conciliado após repetição e reconexão");

            var host = l.Host.ledger;
            Verificar(host.RecolherSaque(a, 0) && !host.TransferirSaque(a, a, 0) &&
                !host.TransferirSaque(a, b, 1), "posse e destino validados pelo livro");
            l.gravacoesRestantes = 0;
            Verificar(!host.TransferirSaque(a, b, 0) && a.networkBag.Sum() == 3 && b.networkBag == null,
                "sem transferência parcial na falha de gravação");
            l.gravacoesRestantes = int.MaxValue;
            Verificar(host.TransferirSaque(a, b, 0) && !host.TransferirSaque(a, b, 0) &&
                a.networkBag.Sum() == 0 && b.networkBag.Sum() == 3, "handoff conserva itens por tipo");
            var bonus = new[] { new CostaHeistReceipt { run = "vitrine-exemplo", beneficiario = a.key, valor = 400 } };
            l.gravacoesRestantes = 0;
            int antes = b.cash;
            Verificar(!host.VenderSaque(b, 1, 1, true, bonus) && b.cash == antes && b.serial == 0 &&
                b.networkBag[1] == 2 && host.Recebivel(a.key) == 0, "bônus condicionado à venda inteira");
            l.gravacoesRestantes = int.MaxValue;
            Verificar(host.VenderSaque(b, 1, 1, true, bonus) && host.Recebivel(a.key) == 400 &&
                b.cash == antes + CostaBag.Catalog[1].Price * 6 / 5, "bônus e preço em equipe");
            host.PagarRecebiveis();
            livro = new CostaLedger(l.caminho);
            var vendida = livro.Get(b.key);
            Verificar(livro.Get(a.key).cash == saldo - 900 + 400 && livro.Recebivel(a.key) == 0 &&
                !livro.VenderSaque(vendida, 1, 1, true, bonus) && vendida.networkBag[1] == 1,
                "recibo e serial resistem à reabertura do livro");
        }

        [Serializable]
        private sealed class LivroDoInventarioAntigo
        {
            public int version = 1;
            public Account[] accounts;
        }

        private static void TestarInventarioLegado()
        {
            var pasta = Directory.CreateTempSubdirectory("cl2-inventario-");
            try
            {
                string caminho = Path.Combine(pasta.FullName, "antigo.json");
                var perfil = new Account { key = "legado", cash = 4501, networkBag = new int[CostaBag.LegacyCatalogSize] };
                perfil.networkBag[^1] = 2;
                void GravarGeracao(Account exemplo)
                {
                    var arquivo = new CostaArquivoTransacional(caminho);
                    arquivo.Ler(bytes => bytes);
                    string json = JsonUtility.ToJson(new LivroDoInventarioAntigo { accounts = new[] { exemplo } });
                    Verificar(arquivo.Gravar(System.Text.Encoding.UTF8.GetBytes(json)), "grava geração de teste");
                }
                GravarGeracao(perfil);
                var migrado = new CostaLedger(caminho);
                var conta = migrado.Get(perfil.key);
                Verificar(conta.networkBag.Length == CostaBag.Catalog.Length &&
                    conta.networkBag[CostaBag.LegacyCatalogSize - 1] == 2 && conta.networkBag.Sum() == 2 &&
                    migrado.Apply(conta, Operation.Reward, 2), "expande prefixo antigo, sem perder o item");
                conta.networkBag[0] = CostaBag.Capacity + 1;
                conta.cash += 5;
                GravarGeracao(conta);
                var recuperado = new CostaLedger(caminho).Get(perfil.key);
                Verificar(recuperado.cash == perfil.cash + 2 && recuperado.networkBag.Sum() == 2,
                    "usa a geração anterior válida sem truncar itens");
            }
            finally { pasta.Delete(true); }
        }
    }
}
