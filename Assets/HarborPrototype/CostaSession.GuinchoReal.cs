using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private sealed class Reboque21
        {
            internal Peer Motorista, Dono;
            internal int Guincho, Alvo, Id;
            internal float Prazo;
            internal bool Engatado;
            internal Vector3 Encaixe;
            internal float DesvioDeRumo;
        }

        private readonly List<Reboque21> reboques21 = new();
        private int contadorReboque21;
        internal CostaGuinchoReal.Vista GuinchoRealRecebido { get; private set; }
        internal bool GuinchoRealDisponivel { get; private set; }
        internal void PedirGuinchoReal(int indice) => Request("c21_gr_ini", indice);
        internal void ResponderGuinchoReal(int id, bool sim) =>
            Send(new Frame { type = "c21_gr_dono", index = id, amount = sim ? 1 : 0 });
        internal void SoltarGuinchoReal(int id) => Request("c21_gr_sair", id);

        private bool EstaRebocado21(int indice)
        {
            foreach (var link in reboques21)
                if (link.Engatado && link.Alvo == indice) return true;
            return false;
        }

        private bool VeiculoEmMissaoGuincho21(int indice)
        {
            if (Campaign == null) return false;
            foreach (var peer in peers)
            {
                if (!peer.Ready || peer.Account == null ||
                    !campaignAuthorityRuns.TryGetValue(peer.ResumeKey, out var execucao)) continue;
                var dados = execucao.Execution.Data;
                if (dados.outcome != CostaCampaignExecution.Outcome.Active) continue;
                var atual = Campaign.Current(peer.Account.campaign);
                if (dados.targetVehicle == indice || CostaCampaignExecution.VeiculoDaEtapa(atual, dados.stage) == indice)
                    return true;
            }
            return false;
        }

        private Peer DonoDoRebocavel21(int indice)
        {
            Peer dono = null;
            int bit = 1 << indice;
            foreach (Peer candidato in peers)
            {
                if (!candidato.Ready || candidato.Account == null || (candidato.Account.ownedVehicles & bit) == 0)
                    continue;
                // Os modelos são IDs compartilhados: com dois donos na sala,
                // nenhuma assinatura pode dispor desse veículo ambíguo.
                if (dono != null) return null;
                dono = candidato;
            }
            if (dono == null) return null;
            foreach (var reserva in disconnected.Values)
                if (reserva.State.ResumeKey != dono.ResumeKey && reserva.State.Account != null &&
                    (reserva.State.Account.ownedVehicles & bit) != 0) return null;
            return dono;
        }

        private bool MotoristaDoGuincho21(Peer peer, int indice, float agora)
        {
            if (HostUsesChaosRounds || !PodeUsarProvas(peer, agora) || peer.Pose.police || peer.Pose.ejetado ||
                peer.Pose.vehicle != indice || peer.Pose.seatIndex != 0 || peer.Pose.doorCar >= 0 ||
                peer.Carga21?.Ativo == true || peer.Servico21?.Ocupado == true || peer.SideJob?.Active == true ||
                peer.Racha?.Ativa == true || temporadaHost.Estado(peer.ResumeKey).ativo ||
                criadorHost.EmProva(peer.Pose.id) || hostCars == null || (uint)indice >= (uint)hostCars.Length ||
                !CostaGuinchoReal.EhGuincho(indice, true))
                return false;
            var v = hostCars[indice];
            return v != null && v.driver == peer.Pose.id && !v.wrecked && !v.fuelBurning &&
                Mathf.Abs(v.capotamento) < 22f && Mathf.Abs(v.arfagem) < 22f;
        }

        private bool CarroRebocavel21(int indice, float agora)
        {
            if (!CostaGuinchoReal.Civil(indice) || hostCars == null ||
                (uint)indice >= (uint)hostCars.Length || sceneVehicles[indice] == null ||
                sceneVehicles[indice].IsBike || VeiculoEmMissaoGuincho21(indice))
                return false;
            var v = hostCars[indice];
            return v != null && v.driver == 0 && v.corrida == null && !v.wrecked && !v.fuelBurning &&
                Mathf.Abs(v.capotamento) < 12f && Mathf.Abs(v.arfagem) < 12f &&
                agora >= doorBusyUntil[indice] && !ReservaVeicularGuincho(indice, agora) && !OcupadoPorPessoa(indice);
        }

        private bool ReservaVeicularGuincho(int indice, float agora)
        {
            foreach (var reserva in disconnected.Values)
                if (reserva.State.BancoAoCair is var lugar && lugar.CarroMaisUm == indice + 1 && agora < lugar.Ate && agora < reserva.Expires)
                    return true;
            return false;
        }

        private bool AlinharGuincho21(Reboque21 link, float agora)
        {
            if (!MotoristaDoGuincho21(link.Motorista, link.Guincho, agora) ||
                !CarroRebocavel21(link.Alvo, agora) || DonoDoRebocavel21(link.Alvo) != link.Dono)
                return false;
            var a = hostCars[link.Guincho];
            var b = hostCars[link.Alvo];
            if (!(Mathf.Abs(a.speed) <= .55f && Mathf.Abs(b.speed) <= .38f) ||
                !Supported(a.pos) || !Supported(b.pos) ||
                !CostaGuinchoReal.Alinhar(a.pos, a.yaw, sceneVehicles[link.Guincho].BodyLength,
                    b.pos, b.yaw, sceneVehicles[link.Alvo].BodyLength, out link.Encaixe))
                return false;
            link.DesvioDeRumo = Mathf.DeltaAngle(a.yaw, b.yaw);
            return true;
        }

        private bool ComandoGuinchoReal21(Peer peer, Frame mensagem, float agora)
        {
            if (mensagem.type is not ("c21_gr_ini" or "c21_gr_dono" or "c21_gr_sair")) return false;
            if (!peer.Ready || agora < peer.ProximoComandoReboque21) return true;
            peer.ProximoComandoReboque21 = agora + .50f;
            int atual = reboques21.FindIndex(r => r.Motorista == peer || r.Dono == peer);
            if (mensagem.type == "c21_gr_ini")
            {
                if (atual >= 0 || !CostaGuinchoReal.Civil(mensagem.index)) return true;
                var dono = DonoDoRebocavel21(mensagem.index);
                if (dono == null || reboques21.Exists(r => r.Dono == dono || r.Motorista == dono || r.Alvo == mensagem.index))
                    return true;
                var link = new Reboque21
                {
                    Motorista = peer, Dono = dono, Guincho = peer.Pose.vehicle, Alvo = mensagem.index,
                    Id = contadorReboque21 == int.MaxValue ? contadorReboque21 = 1 : ++contadorReboque21,
                    Prazo = agora + CostaGuinchoReal.EsperaDeAutorizacao
                };
                if (AlinharGuincho21(link, agora))
                {
                    if (dono == peer) link.Engatado = true;
                    else if (!PodeAutorizarGuincho21(link, agora)) return true;
                    reboques21.Add(link);
                }
                return true;
            }
            if (atual < 0) return true;
            var existente = reboques21[atual];
            if (mensagem.index != existente.Id) return true;
            if (mensagem.type == "c21_gr_sair")
                SoltarReboque21(atual);
            else if (!existente.Engatado && existente.Dono == peer && agora < existente.Prazo &&
                (mensagem.amount == 0 || mensagem.amount == 1))
            {
                if (mensagem.amount == 1 && AlinharGuincho21(existente, agora) && PodeAutorizarGuincho21(existente, agora))
                    existente.Engatado = true;
                else SoltarReboque21(atual);
            }
            return true;
        }

        private bool PodeAutorizarGuincho21(Reboque21 link, float agora) =>
            PodeCompetir(link.Dono, agora) && link.Dono.Pose.vehicle < 0 &&
            link.Dono.Pose.doorCar < 0 && agora >= link.Dono.DoorUntil &&
            Mathf.Abs(link.Dono.Pose.pos.y - hostCars[link.Alvo].pos.y) <= 1.25f &&
            Near(link.Dono.Pose.pos, hostCars[link.Alvo].pos, CostaGuinchoReal.AlcanceDeAutorizacao);

        private void SoltarReboque21(int i)
        {
            var link = reboques21[i];
            if (link.Engatado && hostCars != null && (uint)link.Alvo < (uint)hostCars.Length &&
                hostCars[link.Alvo] is { driver: 0 } alvo)
            {
                alvo.speed = 0f;
                alvo.GeracaoDeUso++;
            }
            reboques21.RemoveAt(i);
        }

        private void RemoverGuinchos21(Peer peer)
        {
            for (int i = reboques21.Count - 1; i >= 0; --i)
                if (reboques21[i].Dono == peer || reboques21[i].Motorista == peer) SoltarReboque21(i);
        }

        private void AtualizarGuinchos21(float agora)
        {
            for (int i = reboques21.Count - 1; i >= 0; --i)
            {
                var link = reboques21[i];
                if (!link.Engatado)
                {
                    if (agora >= link.Prazo || !AlinharGuincho21(link, agora) || !PodeAutorizarGuincho21(link, agora))
                        SoltarReboque21(i);
                    continue;
                }
                if (!MotoristaDoGuincho21(link.Motorista, link.Guincho, agora) ||
                    !CarroRebocavel21(link.Alvo, agora) || DonoDoRebocavel21(link.Alvo) != link.Dono)
                {
                    SoltarReboque21(i);
                    continue;
                }
                var fonte = hostCars[link.Guincho];
                var alvo = hostCars[link.Alvo];
                float rumo = CostaQuadrosDaSessao.NormalizarRumo(fonte.yaw + link.DesvioDeRumo);
                if (Mathf.Abs(fonte.speed) > CostaGuinchoReal.VelocidadeMaxima ||
                    !CostaGuinchoReal.Posicao(fonte.pos, fonte.yaw, link.Encaixe, alvo.pos, out Vector3 novo) ||
                    !ValidPoint(novo) || !Supported(novo) ||
                    !sceneVehicles[link.Alvo].TrajetoLivre(alvo.pos, novo, Quaternion.Euler(0f, alvo.yaw, 0f),
                        Quaternion.Euler(0f, rumo, 0f)))
                {
                    SoltarReboque21(i);
                    continue;
                }
                alvo.pos = novo;
                alvo.yaw = rumo;
                alvo.speed = fonte.speed;
                if (sceneVehicles[link.Alvo].SetAuthoritativePose(novo, rumo)) Physics.SyncTransforms();
            }
        }

        private void EscreverGuinchoReal21(Peer peer, float agora)
        {
            foreach (var link in reboques21)
            {
                if (peer != link.Motorista && peer != link.Dono) continue;
                var vista = peer.Snapshot.gr21 ??= new CostaGuinchoReal.Vista();
                vista.id = link.Id; vista.f = link.Engatado ? 2 : 1;
                vista.a = link.Motorista == peer ? 2 : 1;
                vista.t = link.Alvo; vista.g = link.Guincho;
                vista.s = link.Engatado ? 0 : Mathf.Max(0, Mathf.CeilToInt(link.Prazo - agora));
                return;
            }
            peer.Snapshot.gr21 = null;
        }
    }
}
