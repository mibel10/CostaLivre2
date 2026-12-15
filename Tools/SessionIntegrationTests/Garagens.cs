using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        // O laboratório não simula CheckBox. Prova o acesso ao serviço:
        // a posição confirmada pelo anfitrião autoriza (ou não) o cofre.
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
        }
    }
}
