using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        [Serializable]
        internal sealed class CargoEventView
        {
            public Vector3 point;
            public int carrier;
            public string carrierName;
            public int seconds;
        }

        private const int CargoPrize = 2500;
        private const float CargoInterval = 180f;
        private static readonly Vector3 CargoPickup = CostaRobberies.PickupTarget(0);
        private static readonly Vector3 CargoDrop = HarborBlockout.Safehouse;
        private float nextCargo;
        private float cargoExpires;
        private float nextCargoPayment;
        private Peer cargoCarrier;
        private CargoEventView hostCargo;
        internal CargoEventView CargoEvent { get; private set; }
        internal RosterEntry[] SquadRoster => bankRoster;

        internal void RequestSquad(int id) => Request("squad", id);

        private sealed class PoliticaEsquadrao
        {
            internal int Lider;
            internal bool Privado;
            internal readonly System.Collections.Generic.HashSet<string> Removidos = new();
        }

        private readonly System.Collections.Generic.Dictionary<int, PoliticaEsquadrao> politicasEsquadrao = new();

        internal void PedirPrivacidadeEsquadrao(bool fechado) => Request("squad_privacy", fechado ? 1 : 0);
        internal void PedirLiderEsquadrao(int id) => Request("squad_leader", id);
        internal void RemoverDoEsquadrao(int id) => Request("squad_remove", id);

        private int LiderDoEsquadrao(int grupo)
        {
            if (grupo <= 0)
                return 0;
            politicasEsquadrao.TryGetValue(grupo, out var politica);
            int primeiro = int.MaxValue;
            int preferido = politica?.Lider ?? grupo;
            foreach (Peer membro in peers)
            {
                if (!membro.Ready || membro.Wire.Closed || membro.Pose.police || membro.Pose.squad != grupo)
                    continue;
                int id = membro.Pose.id;
                if (id == preferido)
                    return id;
                primeiro = Math.Min(primeiro, id);
            }
            int lider = primeiro == int.MaxValue ? 0 : primeiro;
            if (politica != null && lider > 0)
                politica.Lider = lider;
            return lider;
        }

        private bool EsquadraoOcupado(int grupo)
        {
            // Conta também a conexão em processo de queda, até entrar no cache de retomada.
            foreach (var membro in peers)
                if (membro.Ready && !membro.Pose.police && membro.Pose.squad == grupo)
                    return true;
            return TemReservaDeEsquadrao(grupo);
        }

        private bool TemReservaDeEsquadrao(int grupo)
        {
            foreach (var ausente in disconnected.Values)
                if (ausente.State.Pose.squad == grupo)
                    return true;
            return false;
        }

        private void PrepararPoliticaEsquadrao()
        {
            if (politicasEsquadrao.Count < MaxPlayers * 5)
                return;
            var remover = new System.Collections.Generic.List<int>();
            foreach (int grupo in politicasEsquadrao.Keys)
                if (!EsquadraoOcupado(grupo))
                    remover.Add(grupo);
            foreach (int id in remover)
                politicasEsquadrao.Remove(id);
        }

        private bool ComandoPoliticaEsquadrao(Peer origem, Frame pedido)
        {
            if (pedido.type is not ("squad_privacy" or "squad_leader" or "squad_remove"))
                return false;
            int grupo = origem.Pose.squad;
            if (grupo <= 0 || origem.Pose.police || LiderDoEsquadrao(grupo) != origem.Pose.id)
                return true;
            if (!politicasEsquadrao.TryGetValue(grupo, out var politica))
            {
                PrepararPoliticaEsquadrao();
                politica = new PoliticaEsquadrao { Lider = origem.Pose.id };
                politicasEsquadrao.Add(grupo, politica);
            }
            if (pedido.type == "squad_privacy")
            {
                if (pedido.index is 0 or 1)
                    politica.Privado = pedido.index == 1;
                return true;
            }
            foreach (Peer membro in peers)
            {
                if (membro == origem || !membro.Ready || membro.Wire.Closed ||
                    membro.Pose.id != pedido.index || membro.Pose.squad != grupo || membro.Pose.police)
                    continue;
                if (pedido.type == "squad_leader")
                {
                    // Na equipe fechada a autorização pertence à liderança atual.
                    // Não reative convites antigos se o cargo voltar depois.
                    if (politica.Privado) origem.RevisaoDosConvites++;
                    politica.Lider = membro.Pose.id;
                }
                else if (!TemGolpeAtivo(membro.ResumeKey) && politica.Removidos.Count < MaxPlayers * 4)
                {
                    politica.Removidos.Add(membro.ResumeKey);
                    DefinirEsquadrao(membro, 0);
                }
                break;
            }
            return true;
        }

        [Serializable]
        internal sealed class ConviteEsquadrao
        {
            public int id, grupo, segundos;
            public string nome;
        }

        internal bool ConvitesDeEsquadraoDisponiveis { get; private set; }
        internal ConviteEsquadrao ConviteDeEsquadrao { get; private set; }

        internal void ConvidarParaEsquadrao(int id) => Request("squad_invite", id);
        internal void ResponderConviteEsquadrao(bool aceita)
        {
            if (ConviteDeEsquadrao is { } convite)
                Send(new Frame { type = "squad_reply", index = convite.id, amount = aceita ? 1 : 0 });
        }

        private bool ConviteVigente(Peer destino, float agora)
        {
            if (destino.ConviteEquipeDe is not { Ready: true, Wire: { Closed: false }, Pose: { police: false } } autor ||
                autor.Pose.squad <= 0 || autor.Pose.squad != destino.EquipeConvidada ||
                autor.RevisaoDosConvites != destino.RevisaoDoAutorDoConvite ||
                destino.Pose.police || destino.Pose.squad != 0 || agora >= destino.ConviteEquipeAte)
                return false;
            return !politicasEsquadrao.TryGetValue(autor.Pose.squad, out var politica) ||
                !politica.Privado && !politica.Removidos.Contains(destino.ResumeKey) ||
                LiderDoEsquadrao(autor.Pose.squad) == autor.Pose.id;
        }

        private ConviteEsquadrao VistaConviteEsquadrao(Peer destino, float agora)
        {
            if (!ConviteVigente(destino, agora))
            {
                destino.ConviteEquipeDe = null;
                return null;
            }
            var vista = destino.Snapshot.conviteEsquadrao ?? new ConviteEsquadrao();
            vista.id = destino.ConviteEquipeDe.Pose.id;
            vista.grupo = destino.EquipeConvidada;
            vista.segundos = Mathf.CeilToInt(destino.ConviteEquipeAte - agora);
            vista.nome = destino.ConviteEquipeDe.Pose.name;
            return vista;
        }

        private void RestaurarConviteDepoisDaQueda(Peer novo, Peer reserva, float agora)
        {
            // O convite é do host, vinculado à identidade e à conexão do autor.
            // Uma reconexão do destinatário não antecipa o aceite nem renova o prazo.
            if (!ConviteVigente(reserva, agora)) return;
            novo.ConviteEquipeDe = reserva.ConviteEquipeDe;
            novo.EquipeConvidada = reserva.EquipeConvidada;
            novo.RevisaoDoAutorDoConvite = reserva.RevisaoDoAutorDoConvite;
            novo.ConviteEquipeAte = reserva.ConviteEquipeAte;
        }

        private void LerConviteEsquadrao(ConviteEsquadrao convite) =>
            ConviteDeEsquadrao = convite is { id: > 0, grupo: > 0, segundos: > 0 and <= 30 } ? convite : null;

        private bool ComandoConviteEsquadrao(Peer origem, Frame msg, float agora)
        {
            if (msg.type == "squad_reply")
            {
                if (ConviteVigente(origem, agora) && origem.ConviteEquipeDe.Pose.id == msg.index && msg.amount is 0 or 1)
                {
                    int grupo = origem.EquipeConvidada;
                    origem.ConviteEquipeDe = null;
                    if (msg.amount == 1)
                        ChangeSquad(origem, grupo, convidado: true); // Reconfere a capacidade ao aceitar.
                }
                return true;
            }
            if (msg.type != "squad_invite")
                return false;
            if (origem.Pose.police || origem.Pose.squad <= 0 || agora < origem.ProximoConviteEquipe ||
                politicasEsquadrao.TryGetValue(origem.Pose.squad, out var politica) &&
                (politica.Privado || politica.Removidos.Count > 0) && LiderDoEsquadrao(origem.Pose.squad) != origem.Pose.id)
                return true;
            origem.ProximoConviteEquipe = agora + 5f;
            foreach (Peer destino in peers)
                if (destino != origem && destino.Ready && destino.Pose.id == msg.index &&
                    !destino.Pose.police && destino.Pose.squad == 0 && !ConviteVigente(destino, agora))
                {
                    destino.ConviteEquipeDe = origem;
                    destino.EquipeConvidada = origem.Pose.squad;
                    destino.RevisaoDoAutorDoConvite = origem.RevisaoDosConvites;
                    destino.ConviteEquipeAte = agora + 30f;
                    break;
                }
            return true;
        }

        internal enum SinalDeEquipe { Destino, Espera, Entrada }

        internal readonly struct SinalRecebido
        {
            internal readonly SinalDeEquipe Tipo;
            internal readonly Vector3 Posicao;
            internal readonly float Expira;
            internal SinalRecebido(SinalDeEquipe tipo, Vector3 posicao, float expira)
            {
                Tipo = tipo;
                Posicao = posicao;
                Expira = expira;
            }
        }

        internal SinalRecebido UltimoSinal { get; private set; }

        internal void EnviarSinalDeEquipe(SinalDeEquipe tipo)
        {
            if (Online && Local is { squad: > 0, police: false })
                Request("squad_ping", (int)tipo);
        }

        internal static string NomeDoSinal(SinalDeEquipe tipo) => tipo switch
        {
            SinalDeEquipe.Destino => L("Meet here", "Destino"),
            SinalDeEquipe.Espera => L("Wait here", "Espera"),
            _ => L("Entrance here", "Entrada")
        };

        private void DistribuirSinal(Peer origem, int tipo, float agora)
        {
            if (tipo is < 0 or > 2 || origem.Pose.squad <= 0 || origem.Pose.police
                || !origem.Pose.playing || agora < origem.NextSquadPing)
                return;
            origem.NextSquadPing = agora + 1.5f;
            // The host derives the position and squad from its accepted pose.
            var sinal = new Frame { type = "squad_ping", protocol = Protocol, index = tipo,
                name = origem.Pose.name, id = origem.Pose.squad, direction = origem.Pose.pos };
            string pacote = JsonUtility.ToJson(sinal);
            foreach (Peer destino in peers)
                if (destino.Ready && (destino == origem || SquadMates(origem, destino)))
                    destino.Wire?.Send(pacote);
        }

        private void ReceberSinal(Frame sinal)
        {
            if (Local == null || Local.squad <= 0 || Local.squad != sinal.id || Local.police || sinal.index is < 0 or > 2
                || !Finite(sinal.direction.x) || !Finite(sinal.direction.y) || !Finite(sinal.direction.z))
                return;
            var tipo = (SinalDeEquipe)sinal.index;
            UltimoSinal = new SinalRecebido(tipo, sinal.direction, Time.unscaledTime + 8f);
            PushChat("", $"{NomeDoSinal(tipo)} · {sinal.name}", system: true);
        }

        // O mesmo número é reutilizado quando o fundador recria seu grupo.
        // Um convite anterior não vale se o autor rompeu o vínculo.
        private static void DefinirEsquadrao(Peer peer, int grupo)
        {
            if (peer.Pose.squad == grupo) return;
            peer.Pose.squad = grupo;
            peer.RevisaoDosConvites++;
        }

        private void ChangeSquad(Peer peer, int id, bool convidado = false)
        {
            if (HostUsesChaosRounds)
                return;
            if (id == 0)
            {
                DefinirEsquadrao(peer, 0);
                return;
            }
            if (peer.Pose.police || id < 0)
                return;
            // Sair e criar de novo pode chegar no mesmo tick, antes de TickEncontro.
            if (id == peer.Pose.id && peer.Pose.squad == 0)
                EncerrarEncontroSemEquipe();
            politicasEsquadrao.TryGetValue(id, out var politica);
            // A mesma pessoa volta a criar pelo próprio ID. Não herdar o cadeado
            // e as remoções de uma equipe já dissolvida, mesmo em salas pequenas.
            if (politica != null && !convidado && id == peer.Pose.id && peer.Pose.squad == 0 && !EsquadraoOcupado(id))
            {
                politicasEsquadrao.Remove(id);
                politica = null;
            }
            if (!convidado && politica != null && (politica.Privado || politica.Removidos.Contains(peer.ResumeKey)) &&
                peer.Pose.squad != id)
                return;
            if (id == peer.Pose.id && !convidado)
            {
                if (peer.Pose.squad == 0)
                {
                    int count = 0;
                    foreach (Peer other in peers)
                        if (other.Ready && other.Pose.squad == id)
                            count++;
                    if (count < 4)
                        DefinirEsquadrao(peer, id);
                }
                return;
            }
            int members = 0;
            foreach (Peer other in peers)
                if (other.Ready && !other.Pose.police && other.Pose.squad == id)
                    members++;
            if (members is > 0 and < 4)
            {
                if (convidado) politica?.Removidos.Remove(peer.ResumeKey);
                DefinirEsquadrao(peer, id);
            }
        }

        // Chamado depois de retirar o par da lista ativa. Só o anfitrião
        // registra, na reserva já limitada por prazo, que não havia sucessor.
        private bool UltimoMembroDeEquipePublica(Peer saindo) =>
            saindo.Pose is { police: false, squad: > 0 } pose &&
            !politicasEsquadrao.ContainsKey(pose.squad) && LiderDoEsquadrao(pose.squad) == 0;

        private void RestaurarEquipeDepoisDaQueda(Peer peer, bool ultimoMembroPublico)
        {
            int equipe = peer.Pose.squad;
            if (equipe <= 0)
                return;
            int membros = 0;
            foreach (Peer outro in peers)
                if (outro != peer && outro.Ready && !outro.Pose.police && outro.Pose.squad == equipe)
                    membros++;
            if (peer.Pose.police || membros >= 4)
            {
                DefinirEsquadrao(peer, 0);
                return;
            }

            // A reserva deste perfil já saiu do cache. A prova de liderança
            // pública não substitui uma política explícita criada nesse intervalo.
            politicasEsquadrao.TryGetValue(equipe, out var regra);
            if (membros > 0 || equipe == peer.Pose.id || TemReservaDeEsquadrao(equipe) ||
                (regra == null ? ultimoMembroPublico : regra.Lider == peer.Pose.id))
                return;

            bool vinculoDoPlano = golpes.TryGetValue(equipe, out var plano) && !plano.Encerrado &&
                plano.fase != CostaHeistPlan.Fase.PagamentoPendente &&
                (!plano.pausa || AgoraDoGolpe < plano.pausaAte) && plano.Indice(peer.ResumeKey) >= 0;
            if (!vinculoDoPlano && !VinculoDaCampanha(peer, equipe))
                DefinirEsquadrao(peer, 0);
        }

        private static bool SquadMates(Peer first, Peer second) =>
            first != second && first.Pose.squad > 0 && first.Pose.squad == second.Pose.squad &&
            !first.Pose.police && !second.Pose.police;

        private bool ParceiroNaVenda(Peer peer)
        {
            foreach (Peer other in peers)
                if (other.Ready && other.Pose.playing && SquadMates(peer, other)
                    && (peer.Pose.pos - other.Pose.pos).sqrMagnitude < 85f * 85f)
                    return true;
            return false;
        }

        private void TickCargoEvent(float now)
        {
            if (hostChaos?.mode == CostaChaosMode.Rounds || CountPlayers() == 0)
            {
                ResetCargoEvent();
                return;
            }
            if (nextCargo == 0)
                nextCargo = now + CargoInterval;
            if (hostCargo == null)
            {
                if (now < nextCargo)
                    return;
                hostCargo = new CargoEventView { point = CargoPickup };
                cargoExpires = now + 100f;
                nextCargo = now + CargoInterval;
            }
            if (now >= cargoExpires)
            {
                hostCargo = null;
                cargoCarrier = null;
                return;
            }

            hostCargo.seconds = Mathf.CeilToInt(cargoExpires - now);
            if (cargoCarrier != null && (!peers.Contains(cargoCarrier) || !CanCarryCargo(cargoCarrier, now)))
                cargoCarrier = null;

            if (cargoCarrier == null)
            {
                hostCargo.carrier = 0;
                hostCargo.carrierName = null;
                hostCargo.point = CargoPickup;
                foreach (Peer peer in peers)
                {
                    if (!CanCarryCargo(peer, now) || !CostaJobs.Near(peer.Pose.pos, CargoPickup, 4.5f))
                        continue;
                    cargoCarrier = peer;
                    hostCargo.carrier = peer.Pose.id;
                    hostCargo.carrierName = peer.Pose.name;
                    break;
                }
                return;
            }

            hostCargo.point = CargoDrop;
            if (!CostaJobs.Near(cargoCarrier.Pose.pos, CargoDrop, 5f) || now < nextCargoPayment)
                return;

            var team = new System.Collections.Generic.List<Peer>(4) { cargoCarrier };
            foreach (Peer other in peers)
                if (CanCarryCargo(other, now) && SquadMates(cargoCarrier, other) &&
                    (other.Pose.pos - CargoDrop).sqrMagnitude < 55f * 55f)
                    team.Add(other);
            int pool = team.Count > 1 ? CargoPrize + CargoPrize / 5 : CargoPrize;
            var accounts = new CostaLedger.Account[team.Count];
            for (int i = 0; i < team.Count; i++)
                accounts[i] = team[i].Account;
            if (ledger == null || !ledger.RewardGroup(accounts, pool))
            {
                nextCargoPayment = now + 2f;
                return;
            }
            foreach (Peer member in team)
                SetNotice(member, CargoDeliveredNotice);
            hostCargo = null;
            cargoCarrier = null;
        }

        private static bool CanCarryCargo(Peer peer, float now) =>
            peer.Ready && peer.Pose.playing && !peer.Pose.police && peer.Pose.health > 0 && now >= peer.HeldUntil;

        private const int CargoDeliveredNotice = 45;

        private void ResetCargoEvent()
        {
            hostCargo = CargoEvent = null;
            cargoCarrier = null;
            nextCargo = nextCargoPayment = 0;
        }
    }
}
