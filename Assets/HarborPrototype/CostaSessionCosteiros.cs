using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal int TrunkMask { get; private set; }
        internal int MotelsMask { get; private set; }
        internal CostaOrlaGramSave OrlaGramState { get; private set; }

        internal void TrunkSwapRequest(int currentHeavy) =>
            Send(new Frame { type = "trunk_swap", index = currentHeavy, transaction = NextTransaction() });

        internal void MotelRestRequest(int motelIdx) =>
            Send(new Frame { type = "motel_rest", index = motelIdx, transaction = NextTransaction() });

        internal void SurrenderRequest() =>
            Send(new Frame { type = "surrender", transaction = NextTransaction() });

        internal void ArmoredLootRequest() =>
            Send(new Frame { type = "armored_loot", transaction = NextTransaction() });

        private void ReceiveTrunkSwap(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || msg.transaction <= 0 ||
                peer.Pose.vehicle >= 0)
            {
                SetNotice(peer, 37);
                return;
            }
            int trunk = peer.Account.trunkMask;
            int next = CostaTrunkSystem.SwapNextHeavy(peer.Account.weapons, ref trunk, msg.index);
            if (next < 0)
            {
                SetNotice(peer, 37);
                return;
            }
            peer.Account.trunkMask = trunk;
            if (!ledger.ApplyCoastalState(peer.Account, 0, 0, CostaLedger.Operation.Workshop, msg.transaction))
            {
                SetNotice(peer, 37);
                return;
            }
            peer.Pose.equipped = next;
            SetNotice(peer, 36);
        }

        private void ReceiveMotelRest(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || msg.transaction <= 0 ||
                peer.Pose.vehicle >= 0)
            {
                SetNotice(peer, 37);
                return;
            }
            int idx = msg.index;
            if (idx < 0 || idx >= CostaMotels.All.Length ||
                !Near(peer.Pose.pos, CostaMotels.All[idx].Position, CostaMotels.InteractRadius + 1.2f))
            {
                SetNotice(peer, 37);
                return;
            }
            if (!ledger.ApplyCoastalState(peer.Account, -CostaMotels.StayPrice, 0, CostaLedger.Operation.MotelStay, msg.transaction))
            {
                SetNotice(peer, 37);
                return;
            }
            peer.Account.motelsMask |= 1 << idx;
            peer.Pose.health = CostaEncounter.VidaPadrao;
            if (peer.Pose.wantedLevel > 0)
            {
                peer.Pose.wantedLevel = Mathf.Max(0, peer.Pose.wantedLevel - 1);
                if (peer.Pose.wantedLevel == 0) peer.Rastro = default;
            }
            SetNotice(peer, 36);
        }

        private void ReceiveSurrender(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || msg.transaction <= 0 ||
                peer.Pose.vehicle >= 0 || peer.Pose.wantedLevel is < 1 or > 2)
            {
                SetNotice(peer, 37);
                return;
            }
            int bail = peer.Pose.wantedLevel * 200;
            if (!ledger.ApplyPhoneService(peer.Account, bail, serial: msg.transaction))
            {
                SetNotice(peer, 37);
                return;
            }
            peer.Pose.wantedLevel = 0;
            peer.Rastro = default;
            SetNotice(peer, 36);
        }

        private void ReceiveArmoredLoot(Peer peer, Frame msg)
        {
            if (peer?.Account == null || peer.Pose == null || ledger == null || msg.transaction <= 0)
            {
                SetNotice(peer, 37);
                return;
            }
            int payout = CostaArmoredTruck.RollPayout(peer.Account.bodyStats?.respect ?? 10);
            if (!ledger.ApplyCoastalState(peer.Account, payout, 0, CostaLedger.Operation.ArmoredLoot, msg.transaction))
            {
                SetNotice(peer, 37);
                return;
            }
            peer.Account.orlaGram = CostaOrlaGramSave.Validar(peer.Account.orlaGram);
            peer.Account.orlaGram.viralFame = Mathf.Clamp(peer.Account.orlaGram.viralFame + 15, 0, 100);
            peer.Account.orlaGram.bountyActive = peer.Account.orlaGram.viralFame >= 60;
            peer.Pose.wantedLevel = Mathf.Max(peer.Pose.wantedLevel, 3);
            SetNotice(peer, 36);
        }
    }
}
