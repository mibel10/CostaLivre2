using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarSistemasLeonidaNaSala()
        {
            Verificar(Protocol == 59, "O cenário remodelado deve negociar o protocolo 59.");
            using var l = new Laboratorio(2);
            var cliente = l.salas[1];
            var conta = l.Par(1).Account;
            l.Host.ledger.Apply(conta, CostaLedger.Operation.Reward, 5000);
            conta.weapons |= (1 << 0) | (1 << 1) | (1 << 3);

            // 1. Troca no Porta-Malas autoritativa
            cliente.TrunkSwapRequest(1);
            l.Esperar(() => cliente.TrunkMask != 0, "TrunkMask sincronizado no cliente após troca");

            // 2. Motel rejeitado longe do motel, aceito quando posicionado no Motel Maré Mansa
            int saldoAntes = cliente.Cash;
            cliente.MotelRestRequest(0);
            EsperarFilaEconomica(l, cliente);
            Verificar(cliente.Cash == saldoAntes, "Motel deve ser rejeitado longe do ponto");

            l.Posicionar(1, CostaMotels.All[0].Position);
            cliente.MotelRestRequest(0);
            l.Esperar(() => (cliente.MotelsMask & 1) != 0, "Descanso no Motel validado e sincronizado");

            // 3. Saque de Carro-Forte e atualização de OrlaGram
            int antesFame = cliente.OrlaGramState?.viralFame ?? 0;
            cliente.ArmoredLootRequest();
            l.Esperar(() => (cliente.OrlaGramState?.viralFame ?? 0) > antesFame && cliente.Local.wantedLevel >= 3,
                "Carro-forte creditou saque, fama viral e elevou procura");
        }
    }
}
