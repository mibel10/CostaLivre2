using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Motéis e esconderijos temporários de Santa Luz:
    // descanso (cura total, avança 6h, reduz 1 estrela fora de busca) e cofre de armas.
    internal static class CostaMotels
    {
        internal const int StayPrice = 150;
        internal const float InteractRadius = 3.2f;

        internal readonly struct MotelDef
        {
            internal readonly string En;
            internal readonly string Pt;
            internal readonly Vector3 Position;

            internal string Name => L(En, Pt);

            internal MotelDef(string en, string pt, Vector3 pos)
            {
                En = en;
                Pt = pt;
                Position = pos;
            }
        }

        internal static readonly MotelDef[] All =
        {
            new("Calm Tide Motel", "Motel Maré Mansa", new(-62f, 0f, 18f)),
            new("Rosa Palms Inn", "Pousada Rosa", new(-84f, 0f, CostaCity.Districts[2].Center + 16f)),
            new("North Highway Motel", "Motel Rodovia Norte", new(26f, 0f, CostaCity.Districts[1].Center + 28f))
        };

        internal static int FindNearby(Vector3 pos)
        {
            for (int i = 0; i < All.Length; i++)
            {
                Vector3 d = pos - All[i].Position;
                d.y = 0f;
                if (d.sqrMagnitude <= InteractRadius * InteractRadius)
                    return i;
            }
            return -1;
        }
    }
}
