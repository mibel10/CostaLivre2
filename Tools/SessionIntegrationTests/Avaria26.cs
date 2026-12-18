using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarAvariaVeicular26(RedeKcp rede = null)
        {
            using var l = new Laboratorio(2, rede: rede, transito: true);
            var host = l.Host;
            var frente = host.hostCars[0];
            var tras = host.hostCars[1];
            frente.yaw = tras.yaw = 0f;
            frente.extrasMask = CostaBuildExtras.SetArmor(frente.extrasMask, 0);
            tras.extrasMask = CostaBuildExtras.SetArmor(tras.extrasMask, 3);
            frente.frontDamage = frente.rearDamage = tras.frontDamage = tras.rearDamage = 0f;
            float agora = Time.realtimeSinceStartup;

            // Injeta apenas os contatos resultantes de um sweep para validar
            // a aplicação autoritativa e o transporte da avaria, sem PhysX.
            host.AvariarFrota(0, frente.pos + Vector3.forward, 17f, agora, false);
            host.AvariarFrota(1, tras.pos - Vector3.forward, 17f, agora, false);
            Verificar(frente.frontDamage > .05f && frente.rearDamage == 0f &&
                tras.frontDamage == 0f && Mathf.Abs(tras.rearDamage / frente.frontDamage - .35f) < .0001f &&
                !frente.fuelBurning && !tras.fuelBurning, "dano no lado certo, blindagem e sem incêndio indevido");
            l.Esperar(() =>
            {
                var cliente = l.salas[1].Cars;
                return cliente != null && cliente.Length >= 2 && Mathf.Abs(cliente[0].frontDamage - frente.frontDamage) < .002f &&
                    cliente[0].rearDamage == 0f && cliente[1].frontDamage == 0f &&
                    Mathf.Abs(cliente[1].rearDamage - tras.rearDamage) < .002f;
            }, "valores de frente, traseira e blindagem chegaram ao cliente");
        }
    }
}
