using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal CostaServicos21.Vista Servico21Recebido { get; private set; }

        private static int AmbulanciaDoPlantao21 =>
            global::CostaLivre.CostaVehicle.IndiceServico21(global::CostaLivre.CostaVehicle.Style.Ambulancia, true);

        private bool PodePegarAmbulancia21(Peer peer, float agora, int indice)
        {
            if (!CanRunParkour(peer, agora) || peer.Pose.police || peer.Pose.mergulhando ||
                HostUsesChaosRounds || indice < 0 || hostCars == null || (uint)indice >= (uint)hostCars.Length ||
                !CostaServicos21.NaBaseDoHospital(peer.Pose.pos, 8f)) return false;
            var ambulancia = hostCars[indice];
            return ambulancia != null && ambulancia.driver == 0 && !ambulancia.wrecked && !ambulancia.fuelBurning &&
                Mathf.Abs(ambulancia.speed) < 1f && CostaServicos21.NaBaseDoHospital(ambulancia.pos);
        }

        private bool PilotoDoServico21(Peer peer, float agora, int tipo, out Vehicle veiculo)
        {
            veiculo = null;
            if (!PodeUsarProvas(peer, agora) || peer.Account == null || peer.Pose.police ||
                peer.Pose.seatIndex != 0 || peer.Pose.ejetado || peer.Pose.doorCar >= 0 || hostCars == null) return false;
            int indice = peer.Pose.vehicle;
            bool ambulancia = tipo == CostaServicos21.Emergencia && indice >= 0 && indice == AmbulanciaDoPlantao21;
            if ((!ambulancia && !CostaPostosVeiculares.Civil(indice)) || (uint)indice >= (uint)hostCars.Length ||
                sceneVehicles == null || (uint)indice >= (uint)sceneVehicles.Length || sceneVehicles[indice] == null ||
                (tipo == CostaServicos21.Mecanica && (peer.Account.ownedVehicles & (1 << indice)) == 0) ||
                (tipo == CostaServicos21.Emergencia && sceneVehicles[indice].IsBike)) return false;
            veiculo = hostCars[indice];
            return veiculo != null && veiculo.driver == peer.Pose.id && !veiculo.wrecked && !veiculo.fuelBurning &&
                Mathf.Abs(veiculo.capotamento) <= 50f && Mathf.Abs(veiculo.arfagem) <= 30f;
        }

        private bool ComandoServico21(Peer peer, Frame msg, float agora)
        {
            switch (msg.type)
            {
                case "prof_ambulancia_pegar":
                    int ambulancia = AmbulanciaDoPlantao21;
                    // O identificador que chega pelo menu não escolhe o carro
                    // nem o banco. Reuse embarque/alcance/porta autoritativos.
                    if (agora >= peer.ProximoServico21 && PodePegarAmbulancia21(peer, agora, ambulancia))
                    {
                        peer.ProximoServico21 = agora + .5f;
                        Handle(peer, new Frame { type = "enter", index = ambulancia }, agora);
                    }
                    return true;
                case "prof_servico_cancelar":
                    peer.Servico21?.Cancelar();
                    return true;
                case "prof_servico_iniciar":
                    if ((uint)msg.index > CostaServicos21.Emergencia || ledger?.Disponivel != true ||
                        agora < peer.ProximoServico21 || peer.SideJob?.Active == true || peer.Racha?.Ativa == true ||
                        peer.Carga21 is { Ativo: true } or { Pendente: true } || ledger.TemPagamentoServico(peer.Account) || peer.Account == null ||
                        temporadaHost.Estado(peer.ResumeKey).ativo || criadorHost.EmProva(peer.Pose.id) ||
                        !PilotoDoServico21(peer, agora, msg.index, out var inicial) ||
                        Mathf.Abs(inicial.speed) > 1.2f ||
                        (msg.index == CostaServicos21.Mecanica
                            ? CostaServicos21.RegiaoDaOficina(inicial.pos) < 0 ||
                              !CostaServicos21.PrecisaMecanica(CostaLedger.EstadoDaFrota(peer.Account, peer.Pose.vehicle))
                            : !CostaServicos21.NaBaseDoHospital(inicial.pos)))
                        return true;
                    peer.ProximoServico21 = agora + .7f;
                    (peer.Servico21 ??= new CostaServicos21.Trabalho()).Iniciar(msg.index, peer.Pose.vehicle,
                        inicial.pos, inicial.speed, inicial.frontDamage + inicial.rearDamage, agora);
                    return true;
                case "prof_servico_usar":
                    if (peer.Servico21 is not { Estado: CostaServicos21.Fase.EmCurso } trabalho ||
                        agora < peer.ProximoServico21 ||
                        !PilotoDoServico21(peer, agora, trabalho.Tipo, out var atual))
                        return true;
                    peer.ProximoServico21 = agora + .28f;
                    trabalho.Interagir(msg.index, peer.Pose.vehicle, true, atual.pos, atual.speed);
                    return true;
                default: return false;
            }
        }

        private void AtualizarServicos21(float agora)
        {
            foreach (Peer peer in peers)
            {
                if (peer.Servico21 is not { } trabalho || !trabalho.Ocupado) continue;
                if (trabalho.Estado == CostaServicos21.Fase.EmCurso)
                {
                    bool ok = PilotoDoServico21(peer, agora, trabalho.Tipo, out var carro);
                    trabalho.Atualizar(peer.Pose.vehicle, ok, carro?.pos ?? default,
                        carro?.speed ?? 0f, carro == null ? 0f : carro.frontDamage + carro.rearDamage, agora);
                }
                if (trabalho.Estado != CostaServicos21.Fase.Pagando || agora < peer.ProximoServico21)
                    continue;
                peer.ProximoServico21 = agora + 2.5f;
                if (trabalho.Tipo == CostaServicos21.Mecanica)
                {
                    if (!ledger.ConcluirMecanica21(peer.Account, trabalho.Veiculo, out var pronto)) continue;
                    var carro = hostCars[trabalho.Veiculo];
                    if (carro.DonoDaCondicao == peer.Account.key)
                        carro.CondicaoVeicular = pronto;
                }
                else if (!ledger.Apply(peer.Account, CostaLedger.Operation.Reward, trabalho.Premio)) continue;
                trabalho.Confirmar();
                peer.ProximoServico21 = agora + 8f;
            }
        }

        private static void EscreverServico21(Peer peer, float agora)
        {
            if (peer.Servico21 == null) return;
            peer.Servico21.Preencher(peer.Snapshot.servico21 ??= new CostaServicos21.Vista(), agora);
        }
    }
}
