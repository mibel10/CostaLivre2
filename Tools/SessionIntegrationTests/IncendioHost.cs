using System;
using System.Linq;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarAvariaAposImpacto()
        {
            using var l = new Laboratorio(1, transito: true);
            var host = l.Host;
            var carro = host.hostCars[0];
            carro.yaw = 0f;
            carro.frontDamage = .75f;
            var antes = carro.frontDamage;
            var ponto = carro.pos + Vector3.forward * 2f;

            // Um modelo defasado ainda não vê a nova avaria. A decisão
            // deve acessar a avaria do host já atualizada pelo impacto.
            host.AvariarFrota(0, ponto, 27f, 100f, false);
            Verificar(carro.frontDamage > .82f && carro.fuelBurning && carro.rearDamage == 0f,
                "batida dianteira atualiza dano antes de avaliar incêndio");

            var protegido = host.hostCars[1];
            protegido.yaw = 0f;
            protegido.rearDamage = antes;
            protegido.extrasMask = CostaBuildExtras.SetArmor(0, 3);
            host.AvariarFrota(1, protegido.pos + Vector3.back * 2f, 27f, 100f, false);
            Verificar(protegido.frontDamage == 0f && protegido.rearDamage > antes &&
                protegido.rearDamage < carro.frontDamage && !protegido.fuelBurning,
                "blindagem do host reduz a avaria traseira e impede incêndio leve");
        }

        private static void TestarIncendioNoHost(RedeKcp rede = null) => VerificarSaidaDoIncendio(rede, corredor: true);
        private static void TestarRetornoNoIncendio() => VerificarSaidaDoIncendio(null, corredor: false);

        private static void VerificarSaidaDoIncendio(RedeKcp rede, bool corredor)
        {
            using var l = new Laboratorio(2, rede: rede);
            var anfitriao = l.Host;
            var carro = anfitriao.hostCars[0];
            l.Posicionar(0, carro.pos + Vector3.left * 2f);
            l.Posicionar(1, carro.pos + Vector3.right * 2f);
            anfitriao.Request("enter", 0);
            l.Esperar(() => anfitriao.Local.vehicle == 0 && anfitriao.Local.doorTime == 0, "piloto embarcou");
            l.salas[1].Request("enter", 0);
            l.Esperar(() => l.salas[1].Local.vehicle == 0 && l.salas[1].Local.seatIndex == 1 &&
                l.salas[1].Local.doorTime == 0, "passageiro embarcou");
            carro.yaw = 90f;
            // Confirme a nova orientação antes do incêndio. Sem isso ainda pode
            // chegar uma pose do ângulo anterior que aumenta a revisão por outro motivo.
            for (int i = 0; i < l.salas.Length; i++)
            {
                l.Par(i).Pose.yaw = carro.yaw;
                l.Par(i).Pose.revision++;
            }
            l.Esperar(() => l.salas.Select((s, i) => s.Local.yaw == carro.yaw &&
                s.Local.revision == l.Par(i).Pose.revision).All(ok => ok), "curva confirmada pelos dois jogadores");
            var origem = carro.pos;
            var traseira = Quaternion.Euler(0f, carro.yaw, 0f) * Vector3.back;
            var antes = l.salas.Select((_, i) => l.Par(i).Pose.health).ToArray();
            var revisao = l.salas.Select((_, i) => l.Par(i).Pose.revision).ToArray();
            // Injeta somente as condições da cena e o disparo do evento.
            CostaParkour.EspacoDoEnsaio = p => (p - origem).sqrMagnitude > 24f ||
                corredor && Vector3.Dot(p - origem, traseira) >= 2f;
            try
            {
                anfitriao.sceneVehicles[0].IncendioInjetado = true;
                l.Passo();
                var a = l.Par(0).Pose;
                var b = l.Par(1).Pose;
                Verificar(a.vehicle < 0 && b.vehicle < 0 && carro.driver == 0 && carro.speed == 0,
                    "desembarque autoritativo no incêndio");
                Verificar((a.pos - b.pos).sqrMagnitude >= .8f * .8f &&
                    CostaParkour.EspacoDoEnsaio(a.pos) && CostaParkour.EspacoDoEnsaio(b.pos),
                    "saídas seguras e distintas");
                if (corredor)
                    Verificar((a.pos - origem).sqrMagnitude < 16f && (b.pos - origem).sqrMagnitude < 16f,
                        "o corredor traseiro livre deve evitar o retorno distante");
                else
                    Verificar((a.pos - origem).sqrMagnitude > 24f && (b.pos - origem).sqrMagnitude > 24f,
                        "sem corredor livre, usar a zona de retorno");
                l.Esperar(() => l.salas.All(s => s.Local.vehicle < 0), "convidado e anfitrião receberam a saída");
                for (int i = 0; i < l.salas.Length; i++)
                {
                    var local = l.salas[i].Local;
                    var host = l.Par(i).Pose;
                    Verificar(local.vehicle < 0 && local.doorTime == 0 && local.doorCar == -1 &&
                        local.revision == revisao[i] + 1 && local.revision == host.revision &&
                        local.health == (antes[i] - CostaDanoVeicular.DanoAoEvacuar(antes[i])) && local.health == host.health &&
                        (local.pos - host.pos).sqrMagnitude < .001f,
                        $"perfil {i}: banco {local.vehicle}, porta {local.doorTime}/{local.doorCar}, " +
                        $"revisão {local.revision}/{host.revision} antes {revisao[i]}, vida {local.health}/{host.health} " +
                        $"antes {antes[i]}, diferença de posição {(local.pos-host.pos).magnitude:F3}m");
                }
            }
            finally { CostaParkour.EspacoDoEnsaio = null; }
        }
    }
}
