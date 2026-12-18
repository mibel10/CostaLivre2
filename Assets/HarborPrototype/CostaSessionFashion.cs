namespace CostaLivre
{
    internal sealed partial class CostaSession
    {
        internal void EquipFashion(long look) => Send(new Frame { type = "fashion_equip", option = look });

        private void HandleFashion(Peer peer, Frame frame)
        {
            Avatar avatar = peer.Pose;
            if (avatar.vehicle >= 0 || avatar.rollPose >= 0 || avatar.sliding || avatar.health <= 0 || !Supported(avatar.pos))
            {
                SetNotice(peer, 43);
                return;
            }
            int shop = CostaFashion.NearbyShop(avatar.pos);
            if (frame.type == "fashion_buy")
            {
                if (shop < 0 || !CostaFashion.TryGet(frame.index, out CostaFashion.Piece piece) ||
                    piece.City != shop || peer.Account == null || !ledger.BuyFashion(peer.Account, piece.Id))
                    SetNotice(peer, 43);
                return;
            }
            int imoveis = peer.Account?.properties ?? 0;
            if ((shop >= 0 || CostaFashion.AtWardrobe(avatar.pos, imoveis) ||
                    CostaFashion.NoArmarioDaSala(avatar.pos, imoveis)) &&
                ledger.EquipFashion(peer.Account, frame.option))
                avatar.fashion = peer.Account.fashionEquipped;
            else
                SetNotice(peer, 43);
        }
    }
}
