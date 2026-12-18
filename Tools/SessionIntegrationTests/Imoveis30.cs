using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarImoveisDaSala30(RedeKcp rede = null)
        {
            using var lab = new Laboratorio(2, rede: rede);
            var anfitriao = lab.Host;
            var cliente = lab.salas[1];
            var comprador = lab.Par(1);
            int inicio = comprador.Account.cash;
            Vector3 primeira = CostaSede.EntradaDoImovel(0);
            void Comprar(int imovel) => cliente.Request("comprar_imovel", imovel);
            void Amostrar()
            {
                for (int i = 0; i < 16; i++) lab.Passo();
            }

            lab.Posicionar(1, primeira + Vector3.right * 6);
            Comprar(0);
            Amostrar();
            Verificar(cliente.FashionHomes == 0 && comprador.Account.cash == inicio, "compra somente no marco do imóvel");

            lab.Posicionar(1, CostaSede.EntradaDoImovel(2));
            Comprar(2);
            Amostrar();
            Verificar(cliente.FashionHomes == 0 && comprador.Account.cash == inicio, "saldo insuficiente preserva posse");

            lab.Posicionar(1, primeira);
            lab.gravacoesRestantes = 0;
            Comprar(0);
            lab.Esperar(() => lab.errosDeDisco > 0, "compra aguardou gravação");
            Verificar(cliente.FashionHomes == 0 && comprador.Account.properties == 0 &&
                comprador.Account.cash == inicio, "falha de disco não cobra ou concede imóvel");
            lab.gravacoesRestantes = int.MaxValue;

            int todos = 0;
            int saldo = inicio;
            Verificar(anfitriao.ledger.Apply(comprador.Account, CostaLedger.Operation.Reward, 30000), "saldo de ensaio");
            saldo += 30000;
            for (int i = 0; i < CostaCity.Estate.Length; i++)
            {
                lab.Posicionar(1, CostaSede.EntradaDoImovel(i));
                Comprar(i);
                Comprar(i);
                todos |= 1 << i;
                saldo -= CostaJobs.Prices[i];
                lab.Esperar(() => cliente.FashionHomes == todos && cliente.Cash == saldo, "posse e saldo registrados uma vez");
                Verificar(comprador.Account.properties == todos && comprador.Account.cash == saldo,
                    "uma cobrança por imóvel");
                Vector3 armario = CostaFashion.PontoDoArmarioDaSala(i);
                Verificar(CostaFashion.NoArmarioDaSala(armario, todos) &&
                    !CostaFashion.NoArmarioDaSala(armario, todos & ~(1 << i)),
                    "armário exterior respeita o dono");
            }

            lab.Posicionar(1, CostaSede.Casa);
            cliente.Request("decorar_casa", 2);
            lab.Esperar(() => cliente.EstiloCasa == 2, "decoração da casa após compra");
            lab.Posicionar(1, CostaSede.Garagem);
            cliente.Request("decorar_garagem", 3);
            lab.Esperar(() => cliente.EstiloGaragem == 3, "decoração da garagem após compra");

            int peca = CostaFashion.ForCity(0, CostaFashion.Slot.Top).Id;
            lab.Posicionar(1, CostaFashion.ShopPoint(0));
            cliente.Request("fashion_buy", peca);
            int bitDaPeca = CostaFashion.Bit(peca);
            saldo -= CostaFashion.ForCity(0, CostaFashion.Slot.Top).Price;
            lab.Esperar(() => (cliente.FashionOwned & bitDaPeca) != 0 && cliente.Cash == saldo, "compra da roupa");
            long roupa = CostaFashion.Choose(0L, CostaFashion.Slot.Top, peca, 1);
            lab.Posicionar(1, CostaFashion.PontoDoArmarioDaSala(2));
            cliente.EquipFashion(roupa);
            lab.Esperar(() => cliente.Local.fashion == roupa, "figurino aplicado no armário da vila");
            Verificar(comprador.Account.cash == saldo, "usar armário não cobra a roupa novamente");

            string chave = comprador.Account.key;
            var bancoReaberto = new CostaLedger(lab.caminho);
            var salvo = bancoReaberto.Get(chave);
            Verificar(salvo.cash == saldo && salvo.properties == todos && salvo.estiloCasa == 2 &&
                salvo.estiloGaragem == 3 && salvo.fashionEquipped == roupa,
                "saldo, imóveis, estilos e roupa sobrevivem a reabrir o arquivo");
            lab.Cair(1);
            lab.Voltar(1);
            Verificar(cliente.FashionHomes == todos && cliente.Cash == saldo, "imóveis voltam junto com a sessão");
        }
    }
}
