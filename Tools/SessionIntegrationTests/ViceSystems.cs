using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarSistemasViceNaSala()
        {
            Verificar(Protocol >= 50, "Protocolo deve ser >= 50.");
            using var l = new Laboratorio(2);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;

            // Dá saldo suficiente para testar compras do Império, Oficina e Celular.
            l.Host.ledger.Apply(conta, CostaLedger.Operation.Reward, 30000);
            l.Host.ledger.ApplyDirty(conta, 4000, CostaLedger.Operation.DirtyGain);
            l.Esperar(() => cliente.DirtyCash == 4000 && cliente.Cash >= 30000, "dirtyCash e saldo sincronizados no cliente");

            // 1. Rejeição de workshop_extra e pay_n_spray fora da oficina / fora do carro
            int saldoAntes = cliente.Cash;
            cliente.WorkshopExtraRequest(0, CostaBuildExtras.SetArmor(0, 1), CostaBuildExtras.PriceArmor(1), false);
            cliente.PayNSprayRequest(0, CostaBuildExtras.ResprayAndSwapPlate(0, 111), 0L, 280, false);
            EsperarFilaEconomica(l, cliente);
            Verificar(cliente.Cash == saldoAntes, "Oficina extra e Pay'n'Spray devem ser rejeitados fora do carro/oficina");

            // 2. Império: comprar esquema 0 ($12,000), evoluir segurança e depositar dinheiro sujo
            cliente.EmpireActionRequest(0, 0, 0);
            l.Esperar(() => CostaEmpireSystem.Owns(cliente.EmpireState, 0), "Esquema comprado e sincronizado");
            cliente.EmpireActionRequest(1, 0, 0);
            l.Esperar(() => cliente.EmpireState.securityLevel[0] == 1, "Melhoria de segurança sincronizada");
            cliente.EmpireActionRequest(2, 0, 2000);
            l.Esperar(() => cliente.DirtyCash == 2000 && cliente.EmpireState.dirtyStock[0] == 2000,
                "Depósito de dinheiro sujo no esquema sincronizado");

            // 3. Celular: contratar comparsa (slot 2 - Hacker) e verificar elenco sincronizado
            cliente.PhoneServiceRequest(3, 2);
            l.Esperar(() => cliente.CrewRosterState?.members?[2]?.hired == true, "Comparsa contratado via host");

            // 4. Chop Shop: rejeitar entrega de carro da garagem (índice < NetworkGarageSize)
            int sujoAntes = cliente.DirtyCash;
            cliente.ChopDeliverRequest(0);
            EsperarFilaEconomica(l, cliente);
            Verificar(cliente.DirtyCash == sujoAntes, "Desmanche não deve aceitar carro da garagem");
        }
    }
}
