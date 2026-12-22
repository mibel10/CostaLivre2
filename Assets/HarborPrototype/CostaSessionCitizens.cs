using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private CostaLivingWorld cidadaosDaSessao;
        private readonly CostaCitizenObserver[] observadoresDosCidadaos = new CostaCitizenObserver[MaxPlayers];
        private CostaCitizenSimulationMode modoDosCidadaos = CostaCitizenSimulationMode.Disabled;
        private int epocaDosCidadaos = 1, sequenciaDosCidadaos;
        private CostaCitizenFrame quadroDosCidadaos;
        private float proximaAmeacaLocal;
        internal CostaCitizenFrame CitizensReceived { get; private set; }

        internal void AttachLivingWorld(CostaLivingWorld mundo)
        {
            cidadaosDaSessao = mundo;
            modoDosCidadaos = CostaCitizenSimulationMode.Solo;
            mundo?.SetMode(modoDosCidadaos);
            FonteDeSaqueNoHost = ValidarFonteDeDinheiro;
        }

        private bool ValidarFonteDeDinheiro(int id, int geracao, Vector3 ponto) => Hosting && cidadaosDaSessao != null &&
            cidadaosDaSessao.TryGetCitizen(id, geracao, out var reacao) && reacao.Alive && reacao.IsIntimidated &&
            (reacao.transform.position - ponto).sqrMagnitude < 1f;

        private void ModoCidadaos(CostaCitizenSimulationMode modo, int epoca)
        {
            if (modoDosCidadaos == modo && epocaDosCidadaos == epoca) return;
            modoDosCidadaos = modo; epocaDosCidadaos = epoca;
            cidadaosDaSessao?.SetMode(modo, epoca);
        }

        private void TickCitizensHost(float now, float delta)
        {
            if (cidadaosDaSessao == null) return;
            ModoCidadaos(CostaCitizenSimulationMode.Host, epocaDosCidadaos);
            int quantidade = 0;
            bool perigo = false;
            foreach (var peer in peers)
            {
                if (!peer.Ready || peer.Pose == null || !peer.Pose.playing || !ValidPoint(peer.Pose.pos)) continue;
                observadoresDosCidadaos[quantidade++] = new CostaCitizenObserver(peer.Pose.pos, null,
                    peer.Pose.vehicle < 0, height: peer.Pose.crouched ? 1.2f : 1.8f,
                    emPerseguicao: peer.Pose.wantedLevel > 0);
                perigo |= peer.Pose.wantedLevel > 0;
                if (quantidade == observadoresDosCidadaos.Length) break;
            }
            var clima = HarborWeather.Conditions.At(WorldHour);
            cidadaosDaSessao.TickAuthority(delta, now, WorldHour, observadoresDosCidadaos, quantidade,
                new CostaCitizenWeather(clima.Rain, clima.Mist, temporalDaOrla: temporalDaOrlaHost), traffic, perigo);
        }

        private CostaCitizenFrame CaptureCitizens(float now)
        {
            if (cidadaosDaSessao == null) return null;
            if (sequenciaDosCidadaos == int.MaxValue)
            {
                epocaDosCidadaos = epocaDosCidadaos == int.MaxValue ? 1 : epocaDosCidadaos + 1;
                sequenciaDosCidadaos = 0;
                cidadaosDaSessao.SetMode(CostaCitizenSimulationMode.Host, epocaDosCidadaos);
            }
            return quadroDosCidadaos=cidadaosDaSessao.CaptureSnapshot(++sequenciaDosCidadaos,now,quadroDosCidadaos);
        }

        private void ApplyCitizens(CostaCitizenFrame frame)
        {
            // Única origem: apresentação aprovada em InvalidStateFrame.
            if (Hosting || frame == null || cidadaosDaSessao == null) return;
            if (CitizensReceived != null && frame.epoch != epocaDosCidadaos &&
                !CostaCitizenRules.GenerationIsNewer(frame.epoch, epocaDosCidadaos)) return;
            ModoCidadaos(CostaCitizenSimulationMode.Replica, frame.epoch);
            if (cidadaosDaSessao.AplicarQuadroValidado(frame)) CitizensReceived = frame;
        }

        internal void PedirAmeacaCidadaos(bool grito, bool mirando, Vector3 direcao)
        {
            float agora = Time.realtimeSinceStartup;
            if (!Online || agora < proximaAmeacaLocal) return;
            proximaAmeacaLocal = agora + .12f;
            Send(new Frame { type = "citizen_threat", index = grito ? 1 : 0, amount = mirando ? 1 : 0, direction = direcao });
        }

        internal bool PedirExecucaoCidadao(Vector3 posicao)
        {
            var quadro = CitizensReceived;
            if (quadro?.citizens == null) return false;
            foreach (var c in quadro.citizens)
                if (c.health > 0 && c.surrender == 2 && (new Vector3(c.x, c.y, c.z) - posicao).sqrMagnitude < 4f)
                { Send(new Frame { type = "citizen_execute", index = c.id, amount = c.generation }); return true; }
            return false;
        }

        private bool HandleCitizenCommand(Peer peer, Frame msg, float now)
        {
            if (msg.type is not ("citizen_threat" or "citizen_execute")) return false;
            if (cidadaosDaSessao == null || quadroDosCidadaos?.citizens == null || !CanCarryCargo(peer, now) ||
                peer.Pose.vehicle >= 0 || peer.Pose.seat >= 0 || peer.Pose.lift >= 0 || now < peer.DoorUntil ||
                now < peer.NextCitizenCommand || peer.Football != null) return true;
            peer.NextCitizenCommand = now + .12f;
            foreach (var c in quadroDosCidadaos.citizens)
            {
                if (msg.type == "citizen_execute" && (c.id != msg.index || c.generation != msg.amount)) continue;
                if (!cidadaosDaSessao.TryGetCitizen(c.id, c.generation, out var npc) || !npc.Alive) continue;
                Vector3 pos = npc.transform.position;
                Vector3 ate = pos + Vector3.up - (peer.Pose.pos + Vector3.up);
                float raio = msg.type == "citizen_execute" ? 2f : msg.index == 1 ? 9f : 12f;
                if (ate.sqrMagnitude > raio * raio ||
                    Physics.Linecast(peer.Pose.pos + Vector3.up, pos + Vector3.up, out RaycastHit obstaculo,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !obstaculo.collider.transform.IsChildOf(npc.transform)) continue;
                if (msg.type == "citizen_execute")
                {
                    if (peer.Pose.equipped == HarborArsenal.Knife && npc.TryExecute((pos - peer.Pose.pos).normalized * 4f)) RaiseHeat(peer, now, true);
                    return true;
                }
                bool grito = msg.index == 1;
                bool armado = CanEquip(peer, peer.Pose.equipped) && peer.Pose.equipped >= 0;
                if (!grito && (!armado || !peer.Pose.aiming || !Finite(msg.direction.x) || !Finite(msg.direction.y) || !Finite(msg.direction.z) ||
                    msg.direction.sqrMagnitude is < .85f or > 1.15f || Vector3.Dot(ate.normalized, msg.direction.normalized) < .9f)) continue;
                // O host escolhe a fonte e o valor uma única vez por ID+geração.
                npc.OnCashDropped = valor => RegistrarSaqueAutorizado(c.id, c.generation, peer.ResumeKey, pos, valor);
                string ameaçador = peer.ResumeKey;
                npc.OnPoliceCalled = () =>
                {
                    var responsavel = EncontrarMembroDoGolpe(ameaçador);
                    if (responsavel != null && Hosting) RaiseHeat(responsavel, Time.realtimeSinceStartup, true);
                };
                npc.ApplyThreat(grito ? .45f : .65f * .12f, !grito, peer.Pose.pos);
                npc.OnCashDropped = null;
                if (npc.IsIntimidated) RaiseHeat(peer, now, false);
            }
            return true;
        }

        private bool ColisorDeCidadaoDaSessao(Collider colisor)
        {
            if (colisor == null || cidadaosDaSessao == null || quadroDosCidadaos?.citizens == null) return false;
            foreach (var c in quadroDosCidadaos.citizens)
                if (cidadaosDaSessao.TryGetCitizen(c.id, c.generation, out var npc) &&
                    colisor.transform.IsChildOf(npc.transform)) return true;
            return false;
        }

        private CostaNpcReactions CidadaoNoRaio(Vector3 origem, Vector3 direcao, ref float limite)
        {
            if (cidadaosDaSessao == null || quadroDosCidadaos?.citizens == null) return null;
            CostaNpcReactions alvo = null;
            foreach (var c in quadroDosCidadaos.citizens)
            {
                if (!cidadaosDaSessao.TryGetCitizen(c.id, c.generation, out var npc) || !npc.Alive) continue;
                float entrada = CapsuleEntry(origem - npc.transform.position - Vector3.up * .91f, direcao, .56f, .32f);
                if (entrada >= limite) continue;
                alvo = npc; limite = entrada;
            }
            return alvo;
        }

        private bool AtingirCidadaoNoHost(Peer atirador, Vector3 origem, Vector3 direcao, float limite,
            int dano, float now, ref (bool surface, bool bloqueio, bool acerto, bool baixa) retorno)
        {
            var alvo = CidadaoNoRaio(origem, direcao, ref limite);
            if (alvo == null || !alvo.TakeHit(dano, origem + direcao * limite, -direcao, direcao * 7.5f)) return false;
            atirador.Snapshot.hitMarkerSequence++;
            atirador.Snapshot.hitMarkerKill = !alvo.Alive;
            retorno.acerto = true; retorno.baixa |= !alvo.Alive;
            RaiseHeat(atirador, now, true);
            cidadaosDaSessao.AlertDanger(alvo.transform.position, 24f);
            return true;
        }

        private void ResetCitizensBridge()
        {
            ModoCidadaos(CostaCitizenSimulationMode.Solo, 1);
            sequenciaDosCidadaos = 0; quadroDosCidadaos = CitizensReceived = null; proximaAmeacaLocal = 0f;
        }
    }
}
