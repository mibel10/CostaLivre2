using System;
using System.IO;
using Part = CostaLivre.CostaBuildTuning.Part;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarOficinaDeTuning()
        {
            TestarGaragemTunadaOffline();
            TestarOficinaDeTuning(null);
            using var rede = new RedeKcp(60, 2, 1912);
            TestarOficinaDeTuning(rede);
        }

        private static void TestarGaragemTunadaOffline()
        {
            var pasta = Directory.CreateTempSubdirectory("cl2-oficina-local-");
            try
            {
                string caminho = Path.Combine(pasta.FullName, "garagem.json");
                var livro = new CostaLedger(caminho);
                var conta = livro.Get("colecionador", 1000000);
                var esperados = new long[CostaVehicle.GarageSize];
                foreach (var modelo in CostaDealership.Catalog)
                {
                    int carro = modelo.VehicleIndex;
                    Verificar(livro.BuyVehicle(conta, carro, modelo.Price), "carro adquirido para tunagem local");
                    long atual = 0;
                    foreach (var (peca, opcao) in new[]
                    {
                        (Part.Color, 0x245ac9 + carro), (Part.Paint, 3), (Part.Wheels, 1 + carro % 3),
                        (Part.Suspension, 1), (Part.Engine, 1), (Part.Exhaust, 1 + carro % 3),
                        (Part.Stripe, 1 + carro % 3), (Part.Underglow, 1 + carro % 3)
                    })
                    {
                        int preco = CostaBuildTuning.Price(peca, opcao);
                        long seguinte = CostaBuildTuning.Change(atual, peca, opcao);
                        int antes = conta.cash;
                        Verificar(CostaBuildTuning.Allowed(peca, opcao, modelo.VehicleIndex is 11 or global::CostaLivre.CostaVehicle.FlechaIndex)
                            && CanTune(atual, peca, opcao, conta) &&
                            livro.Apply(conta, CostaLedger.Operation.Workshop, preco, vehicle: carro, build: seguinte)
                            && conta.cash == antes - preco && conta.mods[carro] == seguinte,
                            "tuning comprado no slot civil, inclusive em modelos locais");
                        atual = seguinte;
                    }
                    esperados[carro] = atual;
                }

                var reaberta = new CostaLedger(caminho).Get(conta.key);
                Verificar(reaberta.cash == conta.cash && reaberta.ownedVehicles == conta.ownedVehicles &&
                    reaberta.mods.AsSpan().SequenceEqual(esperados), "posse, tuning e saldo dos 27 carros persistiram");
            }
            finally { pasta.Delete(true); }
        }

        private static void TestarOficinaDeTuning(RedeKcp rede)
        {
            using var l = new Laboratorio(2, rede: rede);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            const int carro = 0;
            conta.ownedVehicles |= 1 << carro;
            l.Host.sceneVehicles[carro].Customizable = true;
            l.Posicionar(1, CostaEnderecos.Guiche(0));
            int recibo = cliente.GarageSummonRequest(carro, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(carro, recibo) == 1 &&
                cliente.Local.vehicle == carro && cliente.Local.seatIndex == 0, "carro entregue à oficina");
            Verificar(l.Host.ledger.Apply(conta, CostaLedger.Operation.Reward, 20000), "saldo em dinheiro");
            Verificar(l.Host.ledger.Apply(conta, CostaLedger.Operation.Payroll, 4000), "saldo bancário");
            long anterior = 0;
            foreach (var (peca, opcao, banco) in new[]
            {
                (Part.Color, 0x123abc, false), (Part.Paint, 2, true), (Part.Wheels, 3, false),
                (Part.Suspension, 1, true), (Part.Suspension, 2, false), (Part.Engine, 1, false),
                (Part.Engine, 2, true), (Part.Engine, 3, false), (Part.Exhaust, 2, false),
                (Part.Stripe, 3, false), (Part.Underglow, 2, false), (Part.Nitro, 1, false),
                (Part.Pingente, 1, false), (Part.Stripe, 0, false), (Part.Underglow, 0, false),
                (Part.Color, 0, false), (Part.Stripe, 2, true), (Part.Underglow, 3, false)
            })
            {
                long seguinte = CostaBuildTuning.Change(anterior, peca, opcao);
                int preco = CostaBuildTuning.Price(peca, opcao);
                int carteira = conta.cash, pessoal = conta.personal;
                cliente.WorkshopRequest(carro, peca, opcao, banco);
                l.Esperar(() => cliente.CarRelevant(carro) && cliente.Cars[carro].tune == seguinte &&
                    l.Host.hostCars[carro].tune == seguinte && conta.mods[carro] == seguinte,
                    "host, save e cliente concordam no tuning: " + peca);
                Verificar(conta.cash == carteira - (banco ? 0 : preco) &&
                    conta.personal == pessoal - (banco ? preco : 0), "débito único na origem escolhida");
                anterior = seguinte;
            }

            int caixa = conta.cash, saldo = conta.personal, sequencia = conta.serial;
            l.gravacoesRestantes = 0;
            cliente.WorkshopRequest(carro, Part.Underglow, 1, false);
            l.Esperar(() => l.errosDeDisco > 0, "compra teve falha de gravação");
            Verificar(conta.cash == caixa && conta.personal == saldo && conta.serial == sequencia &&
                conta.mods[carro] == anterior && l.Host.hostCars[carro].tune == anterior,
                "falha de escrita mantém carro, saldo e serial");
            l.gravacoesRestantes = int.MaxValue;

            var reaberta = new CostaLedger(l.caminho).Get(conta.key);
            Verificar(reaberta.mods[carro] == anterior && reaberta.cash == caixa && reaberta.personal == saldo &&
                CostaBuildTuning.Option(reaberta.mods[carro], Part.Pingente) == 1,
                "carro completo preserva os 64 bits, saldos e opções após reabrir o livro");
        }
    }
}
