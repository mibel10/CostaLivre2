using UnityEngine;
using Modelo = CostaLivre.CostaVehicle.Style;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarFrotaServico21()
        {
            using var l = new Laboratorio(2, transito: true, profissoes: true);
            var cliente = l.salas[1];
            var host = l.Host;
            var modelos = new[] { Modelo.Caminhao, Modelo.Guincho, Modelo.Ambulancia };
            Verificar(host.hostCars.Length == CostaVehicle.FrotaOnlineSize && host.traffic.Cars.Length == 10 &&
                CostaVehicle.GarageSize == 28, "frota compartilhada conserva garagem e tráfego");
            foreach (Modelo modelo in modelos)
            {
                int id = CostaVehicle.IndiceServico21(modelo, true);
                int indiceSolo = CostaVehicle.IndiceServico21(modelo, false);
                Verificar(id >= 38 && indiceSolo >= 29 && !host.EmCirculacao(id)
                    && CostaVehicle.IndiceDeServico21(id, true) && !CostaVehicle.IndiceDeTransito(id)
                    && host.sceneVehicles[id].VisualStyle == modelo &&
                    host.sceneVehicles[id].SeatCount == 2 && !CostaDealership.FindListing(id, out _),
                    "modelo em slot não comprável, dois bancos, sem confundir com tráfego");
            }

            int ambulancia = CostaVehicle.IndiceServico21(Modelo.Ambulancia, true);
            var local = host.hostCars[ambulancia].pos + Vector3.left * 2.1f;
            l.Posicionar(1, local);
            int recebeu = cliente.GarageSummonRequest(ambulancia, oficina: true);
            l.Esperar(() => cliente.ResultadoDaOficina(ambulancia, recebeu) == -1,
                "serviço não pode ser retirado como carro de garagem");
            cliente.Request("tomar", ambulancia);
            for (int i = 0; i < 15; ++i) l.Passo();
            Verificar(cliente.Local.vehicle < 0, "não pode tomar fluxo num slot dedicado");
            cliente.Request("enter", ambulancia);
            l.Esperar(() => cliente.Local.vehicle == ambulancia && cliente.Cars[ambulancia].driver == cliente.Local.id,
                "embarque real com snapshot do veículo dedicado");
            const float futuro = 1000f;
            var estado = host.hostCars[ambulancia];
            estado.pos += Vector3.forward * 17f;
            estado.abandonadoDesde = 10f;
            host.RecuperarFrotaDeServico21(futuro);
            Verificar(ReferenceEquals(host.hostCars[ambulancia], estado), "nunca retorna com condutor");
            estado.pos += Vector3.forward * 420f;
            estado.driver = 0;
            l.Par(1).Pose.vehicle = -1;
            l.Par(1).Pose.doorCar = -1;
            l.Par(1).Pose.pos = l.Par(0).Pose.pos = new Vector3(-300, 0, -80);
            estado.abandonadoDesde = futuro + 1f;
            host.RecuperarFrotaDeServico21(futuro + 23f);
            Verificar(!ReferenceEquals(host.hostCars[ambulancia], estado) &&
                host.hostCars[ambulancia].pos == host.sceneVehicles[ambulancia].Home,
                "retorna ao mesmo slot só depois de abandono longe dos jogadores");
        }
    }
}
