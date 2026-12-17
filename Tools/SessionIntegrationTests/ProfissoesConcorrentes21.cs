using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private static void TestarExclusividadeProfissoes21()
        {
            using var l = new Laboratorio(2, transito: true);
            var cliente = l.salas[1];
            var piloto = l.Par(1);
            var baseEntrega = CostaSideJobs.DeliveryHub;
            l.Posicionar(1, baseEntrega);

            var carga = new CostaCargas21.Contrato();
            var ponto = CostaCargas21.Rotas[CostaCargas21.Frete].Base;
            // A carga foi admitida no pátio. Antes do próximo tick, o
            // roteador deve negar a segunda profissão mesmo em local válido.
            Verificar(carga.Iniciar(CostaCargas21.Frete,
                global::CostaLivre.CostaVehicle.SerraIndex, ponto, 0, l.Agora), "frete ativo do mesmo perfil");
            piloto.Carga21 = carga;
            l.Host.StartSideJob(piloto, l.Agora);
            Verificar(piloto.SideJob?.Active != true, "não abre entrega enquanto tem frete");

            carga.Cancelar();
            var plantao = new CostaServicos21.Trabalho();
            Verificar(plantao.Iniciar(CostaServicos21.Emergencia, 0,
                CostaServicos21.Base(CostaServicos21.Emergencia), 0, 0, l.Agora), "plantão ativo do mesmo perfil");
            piloto.Servico21 = plantao;
            l.Host.StartSideJob(piloto, l.Agora);
            Verificar(piloto.SideJob?.Active != true, "não abre entrega enquanto tem plantão");

            plantao.Cancelar();
            cliente.Request("side_job_start");
            l.Esperar(() => cliente.SideJob?.job == CostaSideJobs.JobType.Delivery, "cancelar libera o balcão existente");
            Verificar(piloto.SideJob?.Active == true, "novo turno confirmado só depois de encerrar o anterior");
        }
    }
}
