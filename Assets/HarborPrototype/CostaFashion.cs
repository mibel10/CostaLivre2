using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaFashion
    {
        internal enum Slot { Top, Pants, Shoes, Hair, Hat, Accessory }
        internal enum Source { Shop, Football, Racing, Fishing, Parkour }

        internal const int Cities = 4;
        internal const int Slots = 6;
        internal const int Colors = 3;
        internal const int InventoryMask = (1 << (Cities * Slots)) - 1;
        private const int SlotBits = 7;
        private const int SlotMask = (1 << SlotBits) - 1;

        internal readonly struct Piece
        {
            internal readonly int Id;
            internal readonly int City;
            internal readonly Slot Category;
            internal readonly Source Unlock;
            internal readonly int Price;
            private readonly string english, portuguese;
            internal string Name => L(english, portuguese);

            internal Piece(int city, Slot category, Source unlock, int price, string english, string portuguese)
            {
                City = city;
                Category = category;
                Id = city * Slots + (int)category + 1;
                Unlock = unlock;
                Price = price;
                this.english = english;
                this.portuguese = portuguese;
            }
        }

        private static readonly Piece[] Catalog =
        {
            new(0, Slot.Top, Source.Shop, 145, "Beach court jersey", "Camisa de várzea"),
            new(0, Slot.Pants, Source.Fishing, 0, "Quay cargos", "Cargo do cais"),
            new(0, Slot.Shoes, Source.Shop, 115, "Boardwalk sneakers", "Tênis do calçadão"),
            new(0, Slot.Hair, Source.Shop, 65, "Barbershop fade", "Degradê da barbearia"),
            new(0, Slot.Hat, Source.Football, 0, "Golden goal cap", "Boné do gol de ouro"),
            new(0, Slot.Accessory, Source.Parkour, 0, "Beaded bracelet", "Pulseira de miçangas"),
            new(1, Slot.Top, Source.Shop, 230, "Workshop windbreaker", "Corta-vento da oficina"),
            new(1, Slot.Pants, Source.Racing, 0, "Track trousers", "Calça de pista"),
            new(1, Slot.Shoes, Source.Shop, 185, "Street runners", "Tênis de rua"),
            new(1, Slot.Hair, Source.Shop, 95, "Brushed wave", "Ondulado penteado"),
            new(1, Slot.Hat, Source.Shop, 120, "Pit crew cap", "Boné dos boxes"),
            new(1, Slot.Accessory, Source.Parkour, 0, "Rooftop crossbody bag", "Bolsa dos telhados"),
            new(2, Slot.Top, Source.Shop, 270, "Oversized puffer", "Jaqueta puffer oversized"),
            new(2, Slot.Pants, Source.Shop, 215, "Loose urban cargos", "Cargo urbana larga"),
            new(2, Slot.Shoes, Source.Parkour, 0, "Concrete trainers", "Tênis do concreto"),
            new(2, Slot.Hair, Source.Shop, 120, "Tight curls", "Cachos fechados"),
            new(2, Slot.Hat, Source.Shop, 145, "Fisherman bucket", "Bucket de pescador"),
            new(2, Slot.Accessory, Source.Fishing, 0, "Sea-glass necklace", "Colar de vidro do mar"),
            new(3, Slot.Top, Source.Shop, 340, "Neon parade jacket", "Jaqueta de desfile neon"),
            new(3, Slot.Pants, Source.Shop, 250, "Reflective wide-leg pants", "Calça larga refletiva"),
            new(3, Slot.Shoes, Source.Shop, 300, "Platform sneakers", "Tênis plataforma"),
            new(3, Slot.Hair, Source.Shop, 150, "Carnival crest", "Moicano de carnaval"),
            new(3, Slot.Hat, Source.Parkour, 0, "Skyline visor", "Viseira do horizonte"),
            new(3, Slot.Accessory, Source.Football, 0, "Championship chain", "Corrente do campeonato")
        };

        private static readonly Color[,] Palette =
        {
            { new(.09f,.55f,.53f), new(.83f,.37f,.26f), new(.90f,.77f,.48f) },
            { new(.18f,.26f,.33f), new(.32f,.49f,.27f), new(.83f,.58f,.20f) },
            { new(.20f,.47f,.77f), new(.55f,.42f,.70f), new(.79f,.83f,.85f) },
            { new(.84f,.20f,.52f), new(.18f,.75f,.70f), new(.88f,.63f,.21f) }
        };

        internal static string CityName(int city) => city == 0 ? "Santa Luz" : CostaCity.Districts[city - 1].Name;

        internal static string SlotName(Slot category) => category switch
        {
            Slot.Top => L("Top", "Parte de cima"),
            Slot.Pants => L("Pants", "Calça"),
            Slot.Shoes => L("Shoes", "Tênis"),
            Slot.Hair => L("Hair", "Cabelo"),
            Slot.Hat => L("Headwear", "Chapéu"),
            _ => L("Accessory", "Acessório")
        };

        internal static bool TryGet(int id, out Piece piece)
        {
            piece = id > 0 && id <= Catalog.Length ? Catalog[id - 1] : default;
            return piece.Id != 0;
        }

        internal static Piece ForCity(int city, Slot slot)
        {
            int idx = city * Slots + (int)slot;
            return idx >= 0 && idx < Catalog.Length ? Catalog[idx] : default;
        }
        internal static Color Tint(Piece piece, int variant) => Palette[piece.City, variant];
        internal static int Code(long look, Slot slot) => (int)(look >> ((int)slot * SlotBits)) & SlotMask;
        internal static int PieceId(int code) => code >> 2;
        internal static int Variant(int code) => code & 3;
        internal static int Bit(int id) => 1 << (id - 1);

        // Rascunhos nunca equipam nem dão posse. O livro revalida ao confirmar.
        internal static bool LerVisualSalvo(string registro, int possuidas, out long visual)
        {
            if (!string.IsNullOrEmpty(registro) && registro.Length <= 13 &&
                long.TryParse(registro, System.Globalization.NumberStyles.None,
                    System.Globalization.CultureInfo.InvariantCulture, out visual) &&
                OwnsLook(possuidas, visual))
                return true;
            visual = 0;
            return false;
        }

        internal static (int cidade, int variante) SelecaoDaPeca(long visual, Slot categoria, int loja)
        {
            int codigo = Code(visual, categoria);
            if (TryGet(PieceId(codigo), out Piece peca) && peca.Category == categoria &&
                (loja < 0 || peca.City == loja) && Variant(codigo) < Colors)
                return (peca.City, Variant(codigo));
            return (loja < 0 ? 0 : loja, 0);
        }

        internal static int Rewards(Source source, int city = -1)
        {
            int mask = 0;
            foreach (Piece piece in Catalog)
                if (piece.Unlock == source && (city < 0 || piece.City == city))
                    mask |= Bit(piece.Id);
            return mask;
        }

        internal static Vector3 ShopPoint(int city)
        {
            if (city <= 0 || CostaCity.Districts == null || city - 1 >= CostaCity.Districts.Length)
                return new Vector3(-24.6f, 0, 27.1f);
            return new Vector3(13.5f, 0, CostaCity.Districts[city - 1].Center - 8.2f);
        }

        internal static Vector3 HomePoint(int home)
        {
            if (CostaCity.Estate == null || (uint)home >= (uint)CostaCity.Estate.Length)
                return Vector3.zero;
            return CostaCity.Estate[home] + new Vector3(-4.3f, 0, 2.65f);
        }

        // A porta da vila continua igual para todos na sessão; o armário
        // exterior dá acesso ao figurino do proprietário sem mudar a colisão.
        internal static Vector3 PontoDoArmarioDaSala(int imovel) =>
            CostaCity.Estate[imovel] + new Vector3(-5f, 0f, -4.8f);

        internal static bool NoArmarioDaSala(Vector3 pe, int imoveis)
        {
            for (int i = 0; i < CostaCity.Estate.Length; i++)
                if ((imoveis & (1 << i)) != 0 && (pe - PontoDoArmarioDaSala(i)).sqrMagnitude < 2.35f * 2.35f)
                    return true;
            return false;
        }

        internal static int NearbyShop(Vector3 position)
        {
            for (int city = 0; city < Cities; city++)
                if ((ShopPoint(city) - position).sqrMagnitude < 2.65f * 2.65f)
                    return city;
            return -1;
        }

        internal static bool AtWardrobe(Vector3 position, int homes)
        {
            for (int i = 0; i < CostaCity.Estate.Length; i++)
                if ((homes & (1 << i)) != 0 && (HomePoint(i) - position).sqrMagnitude < 2.35f * 2.35f)
                    return true;
            return false;
        }

        internal static long Choose(long look, Slot slot, int id, int variant)
        {
            int shift = (int)slot * SlotBits;
            long code = id == 0 ? 0 : (id << 2) | variant;
            return (look & ~((long)SlotMask << shift)) | (code << shift);
        }

        internal static bool Valid(long look)
        {
            if (look < 0 || (look >> (Slots * SlotBits)) != 0)
                return false;
            for (int i = 0; i < Slots; i++)
            {
                int code = Code(look, (Slot)i);
                if (code != 0 && (!TryGet(PieceId(code), out Piece piece) ||
                    (int)piece.Category != i || Variant(code) >= Colors))
                    return false;
            }
            return true;
        }

        internal static bool OwnsLook(int owned, long look)
        {
            if (!Valid(look))
                return false;
            for (int i = 0; i < Slots; i++)
            {
                int id = PieceId(Code(look, (Slot)i));
                if (id > 0 && (owned & Bit(id)) == 0)
                    return false;
            }
            return true;
        }
    }
}
