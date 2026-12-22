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

        private static void TestarCatalogoLojas()
        {
            using var l = new Laboratorio(1);
            var sites = CostaRobberies.Sites;
            Verificar(sites.Length == 28 && sites.Select(x => x.Point).Distinct().Count() == sites.Length,
                "28 locais nomeados e balcões sem índices duplicados");
            Verificar(CostaBag.Catalog.Length == 11, "mochila e protocolo preservam 11 tipos de item");
            var saldo = l.Host.ledger.Get("teste-lojas-solo", 100);
            l.Host.ledger.MigrateSolo(saldo, 0, 0, 0, new int[CostaBag.Catalog.Length]);
            long agoraUtc = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            for (int site = 0; site < sites.Length; site++)
            {
                var loja = sites[site];
                bool casual = site >= CostaRobberies.LegacySites;
                Verificar(loja.Casual == casual && loja.Name.Length > 0 && loja.Aberta(loja.Abre) &&
                    (!casual || !loja.Aberta(loja.Fecha) && !loja.Aberta(float.NaN)),
                    "janela e nome válidos " + site);
                Verificar(!casual || CostaRobberies.PertoDoBalcao(loja.Point, true) == site &&
                    loja.SegundosDeColeta > 0 && loja.Reposicao > loja.SegundosDeColeta,
                    "balcão e duração pesquisáveis " + site);
                var mochila = new CostaBag();
                var outra = new CostaBag();
                long reposicao = agoraUtc + loja.Reposicao;
                Verificar(mochila.AddLoot(site) && mochila.Value > 0 && mochila.Count <= CostaBag.Capacity &&
                    mochila.TransferLoot(site, outra) && mochila.Count == 0 && outra.Value > 0,
                    "saque e transferência existentes funcionam " + site);
                if (loja.Comercio >= 0)
                    Verificar(loja.DoJogador(new CostaComercio.Conta { lojas = 1 << loja.Comercio }) &&
                        !loja.DoJogador(default), "propriedade barra a coleta " + site);
                Verificar(l.Host.ledger.SalvarSaqueDeAssalto(saldo, outra.Amounts, site, reposicao),
                    "grava reposição e mochila juntas " + site);
            }
            var reaberta = new CostaLedger(l.caminho).Get(saldo.key);
            Verificar(reaberta.assaltoRestauraEmUtc.Length == sites.Length &&
                reaberta.assaltoRestauraEmUtc.Count(t => t > agoraUtc) == sites.Length &&
                reaberta.soloBag.Sum() > 0 && reaberta.cash == 100,
                "save recarrega cooldown dos 28 pontos sem creditar dinheiro extra");
        }

        private static void TestarLojasCasual()
        {
            using var l = new Laboratorio(3);
            var host = l.Host;
            var cliente = l.salas[1];
            var vigia = l.salas[2];
            int site = CostaRobberies.LegacySites;
            var loja = CostaRobberies.Sites[site];
            Verificar(cliente.Sites.Length == CostaRobberies.Sites.Length && host.world.sites.Length == site,
                "receptor novo mescla as lojas, sem aumentar o campo legado");
            bool[] buffer = null;
            Verificar(JuntarLojas(host.world.sites, null, ref buffer) == host.world.sites && buffer == null,
                "anfitrião antigo só anuncia os locais originais");
            int escolha(bool aberto) => Enumerable.Range(0,24).First(h => loja.Aberta(h) == aberto);
            void Hora(int hora) => host.worldStart = l.Agora -
                (HarborDaylight.CycleSecondsFromHour(hora) - HarborDaylight.CycleSecondsFromHour(HarborDaylight.StartHour));
            l.Posicionar(1, loja.Point);
            Hora(escolha(false));
            cliente.Request("loot", site);
            EsperarFilaEconomica(l, cliente);
            Verificar(host.robbers[site] == null && cliente.Bag.Count == 0, "loja fechada não inicia coleta");
            Hora(escolha(true));
            l.Par(1).TemLojasExtras = false;
            cliente.Request("loot", site);
            EsperarFilaEconomica(l, cliente);
            Verificar(host.robbers[site] == null, "cliente sem suporte não entra por engano");
            l.Par(1).TemLojasExtras = true;
            l.Posicionar(2, loja.Point);
            cliente.Request("loot", site);
            l.Esperar(() => host.robbers[site] == l.Par(1), "coleta começa em loja aberta");
            vigia.Request("crew", site);
            l.Esperar(() => vigia.CrewTask?.site == site && vigia.CrewTask.role == 2, "vigia recebe tarefa expandida");
            l.Esperar(() => cliente.Bag.Count > 0 && !cliente.Sites[site], "saque concluído e reposição em curso", 500);
            var qtd = cliente.Bag.Count;
            cliente.Request("loot", site);
            EsperarFilaEconomica(l, cliente);
            Verificar(cliente.Bag.Count == qtd && host.robbers[site] == null && host.restock[site] > l.Agora,
                "não paga duas vezes durante reposição");
            Verificar(new CostaLedger(l.caminho).Get(l.Par(1).Account.key).networkBag.Sum() == qtd, "mochila persistida");
        }

        private static void TestarVendaSoloDia30()
        {
            using var l = new Laboratorio(1);
            var livro = l.Host.ledger;
            var conta = livro.Get("teste-venda-solo30", 200);
            var legado = new int[CostaBag.LegacyCatalogSize];
            legado[0] = 1;
            legado[1] = 2;
            livro.MigrateSolo(conta, 0, 0, 0, legado);
            Verificar(livro.SaveSolo(conta), "persiste save de mochila legado");
            var exibida = new CostaBag();
            exibida.Replace(conta.soloBag);
            conta.heists = CostaHeistConsequences.Aplicar(conta.heists, 4);
            int ComBonus(int bruto) => bruto + bruto / 10 + bruto / 20;
            int unidade = ComBonus(exibida.PriceOfSale(1));
            var mascaraAntiga = conta.soloBag;
            var extratoAntigo = conta.history;

            l.gravacoesRestantes = 0;
            Verificar(!livro.VenderSaqueSolo(conta, 1, exibida.Amounts, out int valor) && valor == 0 &&
                conta.cash == 200 && exibida.Count == 3 && ReferenceEquals(conta.history, extratoAntigo) &&
                ReferenceEquals(conta.soloBag, mascaraAntiga), "falha de disco não publica retirada, crédito ou extrato");
            var reaberto = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(reaberto.cash == 200 && reaberto.soloBag.SequenceEqual(legado), "falha conserva a gravação anterior");

            l.gravacoesRestantes = int.MaxValue;
            Verificar(livro.VenderSaqueSolo(conta, 1, exibida.Amounts, out valor) && valor == unidade &&
                conta.cash == 200 + unidade && conta.history[^1].amount == unidade && conta.soloBag[1] == 1 &&
                exibida.Amounts[1] == 2, "uma unidade vendida, extrato e mochila mudam no mesmo commit");
            Verificar(!livro.VenderSaqueSolo(conta, 1, exibida.Amounts, out _) && conta.soloBag[1] == 1,
                "mochila desatualizada não vende a segunda unidade igual");
            var estrangeiro = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(!livro.SaveSolo(estrangeiro, 5) && estrangeiro.cash == conta.cash,
                "conta de outro livro não recebe confirmação falsa");
            int[] invalida = new int[CostaBag.Catalog.Length];
            invalida[0] = CostaBag.Capacity;
            invalida[1] = 1;
            Verificar(!livro.SaveSolo(conta, bag: invalida) && conta.soloBag[1] == 1,
                "não grava mochila acima da capacidade");

            exibida.Replace(conta.soloBag);
            int restante = ComBonus(exibida.Value);
            Verificar(livro.VenderSaqueSolo(conta, -1, exibida.Amounts, out valor) && valor == restante &&
                !conta.soloBag.Any(x => x != 0), "vender tudo usa o restante do save");
            reaberto = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(reaberto.cash == 200 + unidade + restante && reaberto.history.Length == 2 &&
                !reaberto.soloBag.Any(x => x != 0), "nenhuma perda ou duplicação ao reabrir");
            var cheia = livro.Get("teste-carteira-cheia30", Limit - 10);
            livro.MigrateSolo(cheia, 0, 0, 0, legado);
            exibida.Replace(cheia.soloBag);
            Verificar(!livro.VenderSaqueSolo(cheia, -1, exibida.Amounts, out valor) &&
                valor == 0 && cheia.cash == Limit - 10 && cheia.soloBag.SequenceEqual(legado) && cheia.history.Length == 0,
                "limite da carteira não queima o saque");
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

        private static void TestarGaragemLegada()
        {
            var pasta = Directory.CreateTempSubdirectory("cl2-garagem-legada-");
            try
            {
                foreach (int tamanho in new[] { 16, 17, 20, 28 })
                {
                    string caminho = Path.Combine(pasta.FullName, tamanho + ".json");
                    var perfil = new Account
                    {
                        key = "garagem", cash = 15432, personal = 46001,
                        mods = new long[tamanho], vehicleExtras = new int[tamanho],
                        activeGarageVehicle = tamanho - 1, ownedVehicles = 1 << (tamanho - 1)
                    };
                    perfil.mods[^1] = 42;
                    perfil.vehicleExtras[^1] = 1;
                    var arquivo = new CostaArquivoTransacional(caminho);
                    arquivo.Ler(bytes => bytes);
                    var json = JsonUtility.ToJson(new LivroDoInventarioAntigo { accounts = new[] { perfil } });
                    Verificar(arquivo.Gravar(System.Text.Encoding.UTF8.GetBytes(json)), "grava livro legado");
                    var livro = new CostaLedger(caminho);
                    var conta = livro.Get(perfil.key);
                    Verificar(!livro.LeituraInsegura && conta.cash == perfil.cash && conta.personal == perfil.personal &&
                        conta.ownedVehicles == perfil.ownedVehicles && conta.activeGarageVehicle == perfil.activeGarageVehicle,
                        $"preserva conta e saldo da garagem com {tamanho} slots");
                    Verificar(conta.mods.Length == CostaVehicle.GarageSize && conta.mods[tamanho - 1] == 42 &&
                        conta.mods.Skip(tamanho).All(build => build == 0) &&
                        conta.vehicleExtras.Length == CostaVehicle.GarageSize && conta.vehicleExtras[tamanho - 1] == 1,
                        $"preserva tunagem, extras e vagas novas após migrar {tamanho} slots");
                    Verificar(livro.Apply(conta, Operation.Reward, 2), "livro migrado pode gravar");
                    var reaberto = new CostaLedger(caminho).Get(perfil.key);
                    Verificar(reaberto.cash == perfil.cash + 2 && reaberto.mods[tamanho - 1] == 42 &&
                        reaberto.ownedVehicles == perfil.ownedVehicles && reaberto.activeGarageVehicle == perfil.activeGarageVehicle,
                        "saldo e garagem sobrevivem à reabertura");
                }
            }
            finally { pasta.Delete(true); }
        }

        private static void TestarPostaisPersistentes()
        {
            var pasta = Directory.CreateTempSubdirectory("cl2-postais-");
            try
            {
                string caminho = Path.Combine(pasta.FullName, "solo.json");
                var livro = new CostaLedger(caminho);
                var conta = livro.Get("solo");
                livro.MigrateSolo(conta, 0, 0, 0, new int[CostaBag.Catalog.Length]);
                var visitante = livro.Get("visitante");
                int saldo = conta.cash;
                bool? resultado = null;
                Verificar(!livro.IniciarRegistroPostais(visitante, 1, _ => { }), "não grava perfil online");
                Verificar(!livro.IniciarRegistroPostais(conta, 256, _ => { }), "máscara inválida");
                Verificar(livro.IniciarRegistroPostais(conta, 1, sucesso => resultado = sucesso), "início assíncrono");
                Verificar(conta.postaisFoto == 0 && resultado == null, "não confirma antes de concluir gravação");
                Verificar(!livro.IniciarRegistroPostais(conta, 2, _ => { }), "sem gravações concorrentes");
                livro.FinishBank(true);
                Verificar(resultado == true && conta.postaisFoto == 1 && conta.cash == saldo, "confirma álbum sem prêmio");
                var reaberto = new CostaLedger(caminho);
                var salvo = reaberto.Get("solo");
                Verificar(salvo.postaisFoto == 1 && salvo.cash == saldo, "postal sobrevive a reabertura");
                Verificar(reaberto.IniciarRegistroPostais(salvo, 6, null), "acrescenta postais");
                reaberto.FinishBank(true);
                Verificar(salvo.postaisFoto == 7, "mantém os carimbos anteriores");
                Verificar(reaberto.IniciarRegistroPostais(salvo, 128, null), "novo postal do final da coleção");
                reaberto.FinishBank(true);
                Verificar(salvo.postaisFoto == 135, "cartões originais e novos coexistem");
                var falha = new CostaLedger(caminho, _ => false);
                var antes = falha.Get("solo");
                resultado = null;
                Verificar(falha.IniciarRegistroPostais(antes, 8, sucesso => resultado = sucesso), "falha simulada no disco");
                falha.FinishBank(true);
                Verificar(resultado == false && antes.postaisFoto == 135, "falha não confirma postal");
                Verificar(!falha.IniciarRegistroPostais(antes, 8, null), "publicação indeterminada bloqueia novo write");
                Verificar(new CostaLedger(caminho).Get("solo").postaisFoto == 135, "save anterior intacto");
                Verificar(new CostaLedger(Path.Combine(pasta.FullName, "outro.json")).Get("solo").postaisFoto == 0,
                    "outro slot não herda postais");
                var danificado = new CostaLedger(Path.Combine(pasta.FullName,"danificado.json"));
                var perfil = danificado.Get("solo");
                danificado.MigrateSolo(perfil,0,0,0,new int[CostaBag.Catalog.Length]);
                perfil.postaisFoto = -1;
                Verificar(danificado.IniciarRegistroPostais(perfil,128,null),"álbum inválido ainda admite uma foto legítima");
                danificado.FinishBank(true);
                Verificar(perfil.postaisFoto==128 && new CostaLedger(Path.Combine(pasta.FullName,"danificado.json")).Get("solo").postaisFoto==128,
                    "máscara negativa não inventa outros postais");

            }
            finally { pasta.Delete(true); }
        }

        private static void TestarCatalogoDeGaragem()
        {
            var catalogo = CostaDealership.Catalog;
            Verificar(catalogo.Length == CostaVehicle.GarageSize - 1 &&
                catalogo.Select(item => item.VehicleIndex).Distinct().Count() == catalogo.Length,
                "todos os modelos civis aparecem uma vez");
            Verificar(catalogo.All(item => item.VehicleIndex >= 0 && item.VehicleIndex < CostaVehicle.GarageSize &&
                item.VehicleIndex != 3 && item.Price > 0), "a viatura e o carro da prisão não estão à venda");
            Verificar(catalogo.All(item => item.VehicleIndex < CostaVehicle.NetworkGarageSize) &&
                CostaVehicle.NetworkGarageSize == CostaVehicle.GarageSize,
                "todo o catálogo civil cabe antes do início do trânsito na rede");
            var pasta = Directory.CreateTempSubdirectory("cl2-compra-catalogo-");
            try
            {
                string caminho = Path.Combine(pasta.FullName, "catalogo.json");
                var livro = new CostaLedger(caminho);
                var conta = livro.Get("comprador", catalogo.Sum(item => item.Price) + 1000);
                foreach (var item in catalogo)
                {
                    int anterior = conta.cash;
                    Verificar(livro.BuyVehicle(conta, item.VehicleIndex, item.Price) &&
                        conta.cash == anterior - item.Price && conta.activeGarageVehicle == item.VehicleIndex,
                        "compra, débito e seleção do catálogo");
                    Verificar(!livro.BuyVehicle(conta, item.VehicleIndex, item.Price) &&
                        conta.cash == anterior - item.Price, "nenhum débito em compra repetida");
                }
                var reaberta = new CostaLedger(caminho).Get(conta.key);
                Verificar(reaberta.cash == 1000 && reaberta.ownedVehicles == catalogo.Aggregate(0,
                    (mascara, item) => mascara | (1 << item.VehicleIndex)), "posse e saldo dos 27 modelos sobrevivem à reabertura");
            }
            finally { pasta.Delete(true); }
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
