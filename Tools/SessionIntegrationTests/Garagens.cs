using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // O laboratório prova as decisões da sessão usando posições confirmadas e
        // uma resposta controlada da consulta de vagas; não executa a física da Unity.
        private static void TestarRetiradaSegura(RedeKcp rede=null)
        {
            using var l=new Laboratorio(2,rede:rede);
            var cliente=l.salas[1];const int indice=0;
            var carro=l.Host.hostCars[indice];
            var conta=l.Par(1).Account;
            conta.ownedVehicles|=1<<indice;
            var guiche=CostaEnderecos.Guiche(0);
            l.Posicionar(1,guiche);
            Vector3 anterior=carro.pos;
            int geracao=carro.GeracaoDeUso,saldo=conta.cash;
            // O host reconcilia FuelBurning com o modelo a cada passo.
            // Avaria real da sessão atualiza ambos, sem injeção de flag solta.
            carro.yaw=0f;carro.frontDamage=.75f;
            l.Host.AvariarFrota(indice,carro.pos+Vector3.forward*2f,27f,l.Agora,false);
            Verificar(carro.fuelBurning&&l.Host.sceneVehicles[indice].FuelBurning,"estado de incêndio consistente");
            cliente.GarageSummonRequest(indice);
            for(int i=0;i<30;i++)l.Passo();
            Verificar(carro.pos==anterior&&carro.GeracaoDeUso==geracao&&carro.fuelBurning,
                "retirada comum não pode transportar carro em chamas para o guichê");
            l.Host.sceneVehicles[indice].Reset();
            carro.fuelBurning=false;
            l.Host.doorBusyUntil[indice]=l.Agora+3f;
            cliente.GarageSummonRequest(indice);
            for(int i=0;i<20;i++)l.Passo();
            Verificar(carro.pos==anterior&&carro.GeracaoDeUso==geracao,
                "retirada comum respeita a animação de abrir/fechar a porta");
            l.Host.doorBusyUntil[indice]=0f;
            cliente.GarageSummonRequest(indice);
            l.Esperar(()=>carro.GeracaoDeUso==geracao+1&&cliente.CarRelevant(indice)&&
                (cliente.Cars[indice].pos-carro.pos).sqrMagnitude<.01f,"pedido liberado depois de cessar o perigo");
            Verificar(conta.cash==saldo&&cliente.Local.vehicle<0&&carro.driver==0,
                "não debita ou transfere o banco na retirada comum");
        }

        private static void TestarGaragensRegionais()
        {
            using var l = new Laboratorio(2);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            int inicial = conta.cash;
            for (int i=0;i<CostaEnderecos.Postos.Length;i++)
            {
                Vector3 ponto = CostaEnderecos.Guiche(i);
                Verificar(CostaDealership.AtGarage(ponto,null,true) &&
                    CostaDealership.AtGarage(ponto,null,false), "garagem no solo e na rede");
                Verificar(!CostaDealership.AtGarage(ponto+Vector3.up*4,null,true),"sem acesso pelo teto");
                foreach (var vaga in CostaEnderecos.Postos[i].Cobertas)
                {
                    Vector3 piso = new(vaga.X, 0, vaga.Z);
                    Verificar(CostaBuildTuning.AtWorkshop(piso), "vaga coberta é oficina no solo e no host");
                    Verificar(!CostaBuildTuning.AtWorkshop(piso + Vector3.up * 4), "oficina não vale acima do piso");
                }
                foreach (var vaga in CostaEnderecos.Postos[i].Externas)
                    Verificar(!CostaBuildTuning.AtWorkshop(new Vector3(vaga.X, 0, vaga.Z)), "vaga externa não é oficina");
                var vagas = CostaEnderecos.Postos[i].Externas;
                bool viuBomba = false;
                int consultadas = 0;
                Verificar(CostaDealership.TryFindDeliverySpot(ponto, 292f, out Vector3 retirada, out float rumo,
                    (centro, _, angulo) =>
                    {
                        viuBomba |= Mathf.Abs(centro.z - vagas[0].Z) < .01f;
                        Verificar(angulo == 90f, "retirada segue a demarcação, não o rumo do jogador");
                        ++consultadas;
                        return Mathf.Abs(centro.z - vagas[1].Z) < .01f;
                    }, oficina: false) && !viuBomba && consultadas == 2 && rumo == 90f &&
                    retirada == new Vector3(vagas[2].X, 0f, vagas[2].Z), "usa R2 quando R1 bloqueada, nunca a bomba");
                Verificar(!CostaDealership.TryFindDeliverySpot(ponto, 0f, out _, out _, (_, _, _) => false,
                    oficina: false, cabeVeiculo: (_, _) => false), "recusa se o modelo não couber, sem improvisar na rua");
                conta.territoryVault = 61;
                l.Posicionar(1,ponto+Vector3.forward*5);
                cliente.CollectVaultRequest();
                for (int passo=0;passo<12;passo++) l.Passo();
                Verificar(conta.territoryVault==61 && conta.cash==inicial+i*61,"saque longe do guichê");
                l.Posicionar(1,ponto);
                cliente.CollectVaultRequest();
                l.Esperar(()=>conta.territoryVault==0,"saque autorizado da garagem");
                cliente.CollectVaultRequest();
                for (int passo=0;passo<12;passo++) l.Passo();
                Verificar(conta.cash==inicial+(i+1)*61,"saque único por saldo");
            }
            Verificar(CostaDealership.AtGarage(CostaInteriorPlan.Garage.Entrance,null,true),"garagem original");

            // Sem posse não entra nem recebe a confirmação de entrega.
            const int indice = 0;
            l.Host.sceneVehicles[indice].Customizable = true;
            Vector3 anterior = l.Host.hostCars[indice].pos;
            Vector3 guiche = CostaEnderecos.Guiche(0);
            l.Posicionar(1, guiche);
            int semPosse = cliente.GarageSummonRequest(indice, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(indice, semPosse) == -1, "entrega recusada sem posse");
            Verificar(cliente.Local.vehicle == -1 && l.Host.hostCars[indice].pos == anterior, "recusa preserva posição e banco");

            conta.ownedVehicles |= 1 << indice;
            Physics.VagasBloqueadas = true;
            try
            {
                int lotado = cliente.GarageSummonRequest(indice, oficina: true);
                l.Esperar(() => cliente.ResultadoDaOficina(indice, lotado) == -1, "entrega recusada com vagas bloqueadas");
                Verificar(cliente.Local.vehicle == -1 && l.Host.hostCars[indice].pos == anterior, "vaga bloqueada não transporta");
            }
            finally { Physics.VagasBloqueadas = false; }

            int confirmado = cliente.GarageSummonRequest(indice, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(indice, confirmado) == 1 &&
                cliente.Local.vehicle == indice && cliente.Local.seatIndex == 0 && cliente.CarRelevant(indice) &&
                cliente.Cars[indice].driver == cliente.Local.id, "recibo e assento de motorista no snapshot");
            Verificar(cliente.ResultadoDaOficina(indice, semPosse) == 0 &&
                cliente.ResultadoDaOficina(indice + 1, confirmado) == 0, "recibo não vale para outro pedido ou carro");
            Verificar(CostaBuildTuning.AtWorkshop(cliente.Cars[indice].pos), "entrega ocupa vaga válida da oficina");
            var peca = CostaBuildTuning.Part.Color;
            int preco = CostaBuildTuning.Price(peca, 1);
            Verificar(l.Host.ledger.Apply(conta, CostaLedger.Operation.Reward, preco), "saldo para a compra da oficina");
            int saldo = conta.cash;
            cliente.WorkshopRequest(indice, peca, 1, false);
            l.Esperar(() => cliente.CarRelevant(indice) && CostaBuildTuning.Option(cliente.Cars[indice].tune, peca) == 1,
                "compra da oficina propagada do host para o motorista");
            Verificar(conta.cash == saldo - preco && CostaBuildTuning.Option(conta.mods[indice], peca) == 1,
                "compra paga e gravada uma vez");

            // Segundo jogador no guichê não toma a posse de um banco ocupado.
            var segundo = l.salas[0];
            l.Par(0).Account.ownedVehicles |= 1 << indice;
            l.Posicionar(0, guiche);
            int ocupado = segundo.GarageSummonRequest(indice, oficina: true);
            l.Esperar(() => segundo.ResultadoDaOficina(indice, ocupado) == -1, "pedido recusado para veículo ocupado");
            Verificar(segundo.Local.vehicle < 0 && l.Host.hostCars[indice].driver == cliente.Local.id,
                "segunda entrega não interfere no motorista atual");

            const int outroCarro = 2;
            var posto = CostaEnderecos.Postos[0];
            var vagaR1 = new Vector3(posto.Externas[1].X, 0f, posto.Externas[1].Z);
            using var normal = new Laboratorio(2, transito: true);
            var motorista = normal.salas[1];
            normal.Par(1).Account.ownedVehicles |= 1 << outroCarro;
            normal.Posicionar(1,guiche);
            var perdaTotal=normal.Host.hostCars[outroCarro];
            perdaTotal.wrecked=true;perdaTotal.frontDamage=perdaTotal.rearDamage=1f;
            perdaTotal.glassMask=3;perdaTotal.tireMask=5;
            var saldoAntes=normal.Par(1).Account.cash;
            motorista.GarageSummonRequest(outroCarro);
            normal.Esperar(() => (normal.Host.hostCars[outroCarro].pos - vagaR1).sqrMagnitude < .01f &&
                motorista.CarRelevant(outroCarro) && (motorista.Cars[outroCarro].pos - vagaR1).sqrMagnitude < .01f,
                "retirada comum replica na vaga R1");
            Verificar(motorista.Local.vehicle == -1 && normal.Host.hostCars[outroCarro].driver == 0 &&
                (normal.Par(1).Account.ownedVehicles & (1 << outroCarro)) != 0, "retirada sem teleporte nem mudança de posse");
            Verificar(!perdaTotal.wrecked&&!perdaTotal.fuelBurning&&perdaTotal.frontDamage==0f&&
                perdaTotal.rearDamage==0f&&perdaTotal.glassMask==0&&perdaTotal.tireMask==0&&
                normal.Par(1).Account.cash==saldoAntes,"perda total própria recuperada na vaga sem cobrar ou mudar o banco");
            Verificar(!motorista.Cars[outroCarro].wrecked,"recuperação chega ao snapshot");

        }
    }
}
