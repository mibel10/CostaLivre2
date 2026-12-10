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

        private static bool ConviteVigente(Peer destino, float agora) =>
            destino.ConviteEquipeDe is { Ready: true, Wire: { Closed: false }, Pose: { police: false } } autor &&
            autor.Pose.squad > 0 && autor.Pose.squad == destino.EquipeConvidada &&
            !destino.Pose.police && destino.Pose.squad == 0 && agora < destino.ConviteEquipeAte;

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
                        ChangeSquad(origem, grupo); // Reconfere a capacidade no instante da aceitação.
                }
                return true;
            }
            if (msg.type != "squad_invite")
                return false;
            if (origem.Pose.police || origem.Pose.squad <= 0 || agora < origem.ProximoConviteEquipe)
                return true;
            origem.ProximoConviteEquipe = agora + 5f;
            foreach (Peer destino in peers)
                if (destino != origem && destino.Ready && destino.Pose.id == msg.index &&
                    !destino.Pose.police && destino.Pose.squad == 0 && !ConviteVigente(destino, agora))
                {
                    destino.ConviteEquipeDe = origem;
                    destino.EquipeConvidada = origem.Pose.squad;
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

        private void ChangeSquad(Peer peer, int id)
        {
            if (HostUsesChaosRounds)
                return;
            if (id == 0)
            {
                peer.Pose.squad = 0;
                return;
            }
            if (peer.Pose.police)
                return;
            if (id == peer.Pose.id)
            {
                if (peer.Pose.squad == 0)
                {
                    int count = 0;
                    foreach (Peer other in peers)
                        if (other.Ready && other.Pose.squad == id)
                            count++;
                    if (count < 4)
                        peer.Pose.squad = id;
                }
                return;
            }
            int members = 0;
            foreach (Peer other in peers)
                if (other.Ready && !other.Pose.police && other.Pose.squad == id)
                    members++;
            if (members is > 0 and < 4)
                peer.Pose.squad = id;
        }

        private void RestaurarEquipeDepoisDaQueda(Peer peer)
        {
            int equipe = peer.Pose.squad;
            if (equipe <= 0)
                return;
            int membros = 0;
            foreach (Peer outro in peers)
                if (outro != peer && outro.Ready && !outro.Pose.police && outro.Pose.squad == equipe)
                    membros++;
            if (peer.Pose.police || membros >= 4 || membros == 0 && equipe != peer.Pose.id)
                peer.Pose.squad = 0;
        }

        private static bool SquadMates(Peer first, Peer second) =>
            first != second && first.Pose.squad > 0 && first.Pose.squad == second.Pose.squad &&
            !first.Pose.police && !second.Pose.police;

        private int RobberySquadPay(Peer peer, int amount)
        {
            if (amount > 0)
                foreach (Peer other in peers)
                    if (other.Ready && other.Pose.playing && SquadMates(peer, other)
                        && (peer.Pose.pos - other.Pose.pos).sqrMagnitude < 85f * 85f)
                        return amount + amount / 5;
            return amount;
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
