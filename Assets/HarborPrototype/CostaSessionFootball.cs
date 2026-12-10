using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        private sealed class FootballGame
        {
            internal readonly CostaFootballMatch Match = new();
            internal readonly CostaFootballMatch.View View = new() { winner = -1 };
            internal readonly Peer[] Seats = new Peer[2];
            internal float Accumulator;
            internal float ReturnAt;
            internal CostaLedger.Account RewardAccount;
            internal int Rodada = -1;

            internal CostaFootballMatch.Input InputFor(int side, float now)
            {
                Peer peer = Seats[side];
                if (peer == null)
                    return Match.BotInput(side);
                if (now - peer.FootballInputAt > .40f)
                {
                    peer.FootballActions = CostaFootballMatch.Action.None;
                    return default;
                }
                var input = new CostaFootballMatch.Input(peer.FootballMove, peer.FootballSprint, peer.FootballActions);
                peer.FootballActions = CostaFootballMatch.Action.None;
                return input;
            }
        }

        private readonly List<FootballGame> footballGames = new();
        private int nextFootballId;
        internal IReadOnlyList<RosterEntry> FootballRoster => bankRoster;
        internal CostaFootballMatch.View Football { get; private set; }
        internal int FootballSide { get; private set; }
        private CostaFootballMatch.View interruptedFootball;

        internal CostaFootballMatch.View TakeInterruptedFootball()
        {
            var state = interruptedFootball;
            interruptedFootball = null;
            return state;
        }

        private void DisposeAfterConnectionLoss()
        {
            var state = !explicitLeave && Football?.winner < 0 ? Football : null;
            Dispose();
            interruptedFootball = state;
        }
        internal int FootballInviteFrom { get; private set; }
        internal int FootballInvited { get; private set; }
        private CostaLigaDaOrla ligaHost = new();
        internal CostaLigaDaOrla.Tabela LigaRecebida { get; private set; }

        internal void SendFootballInput(Vector2 move, bool sprint, CostaFootballMatch.Action actions)
        {
            if (Football == null)
                return;
            Send(new Frame
            {
                type = "football_input", index = Football.id, direction = new Vector3(move.x, move.y, 0),
                amount = sprint ? 1 : 0, option = (int)actions
            });
        }

        private bool HandleFootball(Peer peer, Frame frame, float now)
        {
            switch (frame.type)
            {
                case "football_invite":
                case "football_liga":
                    InviteFootball(peer, frame.index, now, frame.type == "football_liga");
                    return true;
                case "liga_reiniciar":
                    if (peer.Pose.id == identity && CanEnterFootball(peer, now) && CostaSede.Perto(peer.Pose.pos, CostaSede.Clube) &&
                        ligaHost.Vista.rodada == 3 && !ligaHost.Vista.emAndamento)
                        ligaHost = new CostaLigaDaOrla();
                    return true;
                case "football_accept":
                    AcceptFootball(peer, frame.index, now);
                    return true;
                case "football_decline":
                    if (peer.FootballOffer?.Pose.id == frame.index)
                        peer.FootballOffer = null;
                    return true;
                case "football_leave":
                    if (peer.Football?.View.id == frame.index)
                        LeaveFootball(peer, now);
                    return true;
                case "football_input":
                    ReadFootballInput(peer, frame, now);
                    return true;
                default:
                    return false;
            }
        }

        private static bool CanEnterFootball(Peer peer, float now) =>
            peer != null && peer.Ready && peer.Wire != null && !peer.Wire.Closed && peer.Football == null && peer.MesaDoBairro == null &&
            peer.Pose.playing && peer.Pose.health > 0 && peer.Pose.vehicle < 0 && peer.Pose.seat < 0 &&
            peer.Pose.lift < 0 && peer.Pose.rollPose < 0 && !peer.Pose.sliding && peer.Pose.wantedLevel == 0 &&
            peer.ArrestTarget == 0 && peer.Pose.arrestThreat <= 0 &&
            now >= peer.HeldUntil && now >= peer.DoorUntil && Supported(peer.Pose.pos);

        private void InviteFootball(Peer inviter, int targetId, float now, bool liga)
        {
            if (now < inviter.NextFootballInvite || inviter.Pose.id == targetId)
                return;
            inviter.NextFootballInvite = now + .6f;
            Peer invited = peers.Find(candidate => candidate.Ready && candidate.Pose.id == targetId);
            if (!CanEnterFootball(inviter, now) || !CanEnterFootball(invited, now) ||
                invited.FootballOffer != null && now < invited.FootballOfferUntil ||
                liga && (!CostaSede.Perto(inviter.Pose.pos, CostaSede.Clube) || !CostaSede.Perto(invited.Pose.pos, CostaSede.Clube)))
            {
                SetNotice(inviter, 42);
                return;
            }
            foreach (Peer candidate in peers)
                if (candidate.FootballOffer == inviter)
                    candidate.FootballOffer = null;
            invited.FootballOffer = inviter;
            invited.ConviteDaLiga = liga;
            invited.FootballOfferUntil = now + 25f;
        }

        private void AcceptFootball(Peer guest, int inviterId, float now)
        {
            Peer inviter = guest.FootballOffer;
            if (inviter?.Pose.id != inviterId)
                return;
            float until = guest.FootballOfferUntil;
            guest.FootballOffer = null;
            if (now >= until || !CanEnterFootball(guest, now) || !CanEnterFootball(inviter, now))
            {
                SetNotice(guest, 42);
                return;
            }
            var game = new FootballGame();
            if (guest.ConviteDaLiga)
            {
                if (!CostaSede.Perto(inviter.Pose.pos, CostaSede.Clube) || !CostaSede.Perto(guest.Pose.pos, CostaSede.Clube) ||
                    !ligaHost.Reservar(out int rodada))
                {
                    SetNotice(guest, 42);
                    return;
                }
                game.Rodada = rodada;
                game.View.liga = rodada + 1;
            }
            game.View.id = ++nextFootballId;
            EnterFootball(inviter, game, 0);
            EnterFootball(guest, game, 1);
            foreach (Peer candidate in peers)
                if (candidate.FootballOffer == inviter || candidate.FootballOffer == guest)
                    candidate.FootballOffer = null;
            footballGames.Add(game);
        }

        private static void EnterFootball(Peer peer, FootballGame game, int side)
        {
            peer.Football = game;
            peer.FootballSide = side;
            peer.FootballOffer = null;
            peer.FootballMove = Vector2.zero;
            peer.FootballSprint = false;
            peer.FootballActions = CostaFootballMatch.Action.None;
            peer.FootballInputAt = float.NegativeInfinity;
            game.Seats[side] = peer;
            peer.Pose.playing = false;
            peer.Pose.moving = peer.Pose.running = peer.Pose.aiming = false;
            ResetMotion(peer);
        }

        private static void LeaveFootball(Peer peer, float now)
        {
            FootballGame game = peer.Football;
            if (game == null)
                return;
            if (peer.FootballSide is >= 0 and < 2 && game.Seats[peer.FootballSide] == peer)
            {
                if (game.ReturnAt > 0 && game.View.winner == peer.FootballSide && game.RewardAccount == null)
                    game.RewardAccount = peer.Account;
                game.Seats[peer.FootballSide] = null;
            }
            else
            {
                for (int side = 0; side < game.Seats.Length; side++)
                    if (game.Seats[side] == peer)
                    {
                        if (game.ReturnAt > 0 && game.View.winner == side && game.RewardAccount == null)
                            game.RewardAccount = peer.Account;
                        game.Seats[side] = null;
                        break;
                    }
            }
            peer.Football = null;
            peer.FootballSide = 0;
            peer.FootballMove = Vector2.zero;
            peer.FootballSprint = false;
            peer.FootballActions = CostaFootballMatch.Action.None;
            peer.FootballInputAt = float.NegativeInfinity;
            peer.Pose.playing = true;
            ResetMotion(peer);
            peer.Pose.revision++;
            peer.LastPose = now;
        }

        private static void ReadFootballInput(Peer peer, Frame frame, float now)
        {
            var move = new Vector2(frame.direction.x, frame.direction.y);
            if (peer.Football?.View.id != frame.index || !Finite(move.x) || !Finite(move.y) ||
                move.sqrMagnitude > 1.1f || frame.amount is < 0 or > 1 || frame.option is < 0 or > 7)
                return;
            peer.FootballMove = Vector2.ClampMagnitude(move, 1f);
            peer.FootballSprint = frame.amount == 1;
            peer.FootballActions |= (CostaFootballMatch.Action)frame.option;
            peer.FootballInputAt = now;
        }

        private void TickFootball(float now, float elapsed)
        {
            for (int i = footballGames.Count - 1; i >= 0; i--)
            {
                FootballGame game = footballGames[i];
                if (game.Rodada >= 0 && game.ReturnAt == 0 && (game.Seats[0] == null || game.Seats[1] == null))
                {
                    ligaHost.Cancelar(game.Rodada);
                    game.Rodada = -1;
                }
                if (game.RewardAccount != null && ledger.GrantFashion(game.RewardAccount, CostaFashion.Source.Football))
                    game.RewardAccount = null;
                if (game.ReturnAt > 0 && now >= game.ReturnAt)
                    for (int side = 0; side < game.Seats.Length; side++)
                        if (game.Seats[side] != null)
                            LeaveFootball(game.Seats[side], now);

                if (game.Seats[0] == null && game.Seats[1] == null)
                {
                    if (game.RewardAccount == null || now > game.ReturnAt + 30f)
                        footballGames.RemoveAt(i);
                    continue;
                }
                if (game.ReturnAt == 0)
                {
                    game.Accumulator += Mathf.Min(elapsed, .20f);
                    while (game.Accumulator >= CostaFootballMatch.Step)
                    {
                        game.Accumulator -= CostaFootballMatch.Step;
                        game.Match.Tick(game.InputFor(0, now), game.InputFor(1, now));
                    }
                    game.Match.Capture(game.View);
                }
                if (game.View.runners != null)
                    for (int side = 0; side < game.Seats.Length && side < game.View.runners.Length; side++)
                        game.View.runners[side].name = game.Seats[side]?.Pose?.name;
                if (game.View.winner >= 0 && game.ReturnAt == 0)
                {
                    if (game.Rodada >= 0)
                    {
                        Peer a = game.Seats[0], b = game.Seats[1];
                        ligaHost.Registrar(game.Rodada, game.View.winner, game.View.runners[0].goals, game.View.runners[1].goals,
                            a.ResumeKey, a.Pose.name, b.ResumeKey, b.Pose.name);
                    }
                    game.ReturnAt = now + 12f;
                    game.RewardAccount = game.Seats[game.View.winner]?.Account;
                    if (game.RewardAccount != null && ledger.GrantFashion(game.RewardAccount, CostaFashion.Source.Football))
                        game.RewardAccount = null;
                }
            }
        }

        private void WriteFootball(Peer peer, PlayerSnapshot snapshot, float now)
        {
            if (peer.FootballOffer != null && (now >= peer.FootballOfferUntil ||
                peer.FootballOffer.Wire == null || peer.FootballOffer.Wire.Closed))
                peer.FootballOffer = null;
            snapshot.footballInviteFrom = peer.FootballOffer?.Pose.id ?? 0;
            int footballInvited = 0;
            for (int i = 0; i < peers.Count; i++)
            {
                Peer candidate = peers[i];
                if (candidate.FootballOffer == peer && now < candidate.FootballOfferUntil)
                {
                    footballInvited = candidate.Pose.id;
                    break;
                }
            }
            snapshot.footballInvited = footballInvited;
            snapshot.footballSide = peer.FootballSide;
            snapshot.football = peer.Football?.View;
        }

        private void ReadFootball(Frame frame)
        {
            LigaRecebida = frame.liga?.pontos?.Length == 3 && frame.liga.gols?.Length == 3 && frame.liga.saldo?.Length == 3
                ? frame.liga : null;
            FootballInviteFrom = frame.footballInviteFrom;
            FootballInvited = frame.footballInvited;
            var state = frame.football;
            bool valid = state?.id > 0 && frame.footballSide is 0 or 1 && state.runners?.Length == 2;
            Football = valid ? state : null;
            FootballSide = valid ? frame.footballSide : 0;
        }

        private void ResetFootball()
        {
            ligaHost = new CostaLigaDaOrla();
            LigaRecebida = null;
            interruptedFootball = null;
            footballGames.Clear();
            Football = null;
            FootballSide = FootballInviteFrom = FootballInvited = nextFootballId = 0;
        }
    }
}
