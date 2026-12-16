using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarEjecaoEmCorredor()
        {
            foreach (int lateral in new[] { -1, 1 })
            foreach (bool frenteLivre in new[] { true, false })
            {
                using var l = new Laboratorio(2);
                var anfitriao = l.Host;
                var moto = anfitriao.hostCars[0];
                foreach (var sala in l.salas) sala.sceneVehicles[0].IsBike = true;
                l.Posicionar(1, moto.pos + Vector3.left * 2f);
                l.Posicionar(0, moto.pos + Vector3.right * 2f);
                l.salas[1].Request("enter", 0);
                l.Esperar(() => l.salas[1].Local.vehicle == 0 && l.salas[1].Local.doorTime == 0, "piloto na moto");
                anfitriao.Request("enter", 0);
                l.Esperar(() => anfitriao.Local.vehicle == 0 && anfitriao.Local.seatIndex == 1 &&
                    anfitriao.Local.doorTime == 0, "garupa na moto");

                // Um lado e a traseira estão obstruídos, com ou sem área livre à frente.
                var modelo = anfitriao.sceneVehicles[0];
                modelo.portaBloqueada = lateral;
                var rumo = Quaternion.Euler(0f, moto.yaw, 0f) * Vector3.forward;
                CostaParkour.EspacoDoEnsaio = p => frenteLivre && Vector3.Dot(p - moto.pos, rumo) > .7f;
                try
                {
                    anfitriao.MarcarImpactoAcrobatico(0, Vector3.back, 18f);
                    l.Passo();
                    var a = l.Par(0).Pose;
                    var b = l.Par(1).Pose;
                    Verificar((a.pos - b.pos).sqrMagnitude >= .7f * .7f, "piloto e garupa saíram sobrepostos");
                    Verificar(moto.speed == 0f && (a.ejetado || b.ejetado), "moto deve parar e usar a saída livre");
                    if (frenteLivre)
                        Verificar(a.ejetado && b.ejetado, "saída dianteira livre desperdiçada");
                    else
                        Verificar(a.ejetado != b.ejetado && (a.ejetado ? b : a).vehicle == 0,
                            "manter o banco do segundo ocupante se não houver espaço");
                    l.Esperar(() => l.salas[0].Local.vehicle == a.vehicle && l.salas[1].Local.vehicle == b.vehicle &&
                        !l.salas[0].Local.ejetado && !l.salas[1].Local.ejetado, "bancos e fim da queda replicados");
                }
                finally { CostaParkour.EspacoDoEnsaio = null; }

                if (frenteLivre) continue;
                modelo.portaBloqueada = 0;
                var restante = l.salas[0].Local.vehicle == 0 ? l.salas[0] : l.salas[1];
                restante.ExitVehicle(lateral);
                l.Esperar(() => restante.Local.vehicle == -1 && restante.Local.doorTime == 0 && moto.driver == 0,
                    "ocupante retido pode sair após a desobstrução");
            }
        }
    }
}
