using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private float proximoRetornoDaFrota21;

        private void RecuperarFrotaDeServico21(float agora)
        {
            if (HostUsesChaosRounds || hostCars.Length < CostaVehicle.FrotaOnlineSize || agora < proximoRetornoDaFrota21)
                return;
            proximoRetornoDaFrota21 = agora + 1f;
            bool houveMovimento = false;
            for (int id = CostaVehicle.PrimeiroServicoOnline; id < CostaVehicle.FrotaOnlineSize; ++id)
            {
                var estado = hostCars[id];
                var modelo = sceneVehicles[id];
                if (estado.driver != 0 || agora < doorBusyUntil[id] || estado.fuelBurning ||
                    Mathf.Abs(estado.speed) > .12f || OcupadoPorPessoa(id) ||
                    !estado.wrecked && (estado.pos - modelo.Home).sqrMagnitude < 3f * 3f ||
                    GentePertoDeFrotaDeServico21(estado.pos, modelo.Home))
                {
                    estado.abandonadoDesde = 0f;
                    continue;
                }
                if (estado.abandonadoDesde <= 0f)
                {
                    estado.abandonadoDesde = agora;
                    continue;
                }
                if (agora < estado.abandonadoDesde + 18f) continue;
                float rumo = initialHomes[id];
                if (!modelo.PodeRestaurarEm(modelo.Home, Quaternion.Euler(0, rumo, 0), null)) continue;
                modelo.Reset();
                modelo.SetAuthoritativePose(modelo.Home, rumo);
                hostCars[id] = new Vehicle { pos = modelo.Home, yaw = rumo,
                    GeracaoDeUso = estado.GeracaoDeUso + 1 };
                houveMovimento = true;
            }
            if (houveMovimento) Physics.SyncTransforms();
        }

        private bool GentePertoDeFrotaDeServico21(Vector3 de, Vector3 para)
        {
            foreach (var peer in peers)
            {
                if (!peer.Ready || peer.Pose is not { playing: true } pose) continue;
                if ((pose.pos - de).sqrMagnitude < 90f * 90f || (pose.pos - para).sqrMagnitude < 90f * 90f)
                    return true;
            }
            return false;
        }
    }
}
