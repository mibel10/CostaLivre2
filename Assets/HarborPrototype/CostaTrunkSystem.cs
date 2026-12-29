using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Porta-Malas como Arsenal (estilo GTA 6):
    // a pé o jogador carrega Pistola + 1 Arma Pesada + Faca;
    // armas pesadas extras ficam guardadas no porta-malas do carro ou nos motéis.
    internal static class CostaTrunkSystem
    {
        internal const int HeavySlotsMask = (1 << 1) | (1 << 2) | (1 << 3) | (1 << 4);

        internal static bool IsHeavyWeapon(int slot) => slot is >= 1 and <= 4;

        internal static bool IsAtTrunk(Vector3 playerPos, CostaVehicle car)
        {
            if (car == null || car.IsBike || car.Wrecked || car.Root == null) return false;
            Vector3 trunkPos = car.Root.position - car.Root.forward * 2.15f;
            Vector3 d = playerPos - trunkPos;
            d.y = 0f;
            return d.sqrMagnitude <= 2.3f * 2.3f;
        }

        internal static int FirstOwnedHeavy(int ownedMask, int trunkMask)
        {
            int carried = ownedMask & HeavySlotsMask & ~trunkMask;
            for (int i = 1; i <= 4; i++)
                if ((carried & (1 << i)) != 0)
                    return i;
            return -1;
        }

        internal static int SwapNextHeavy(int ownedMask, ref int trunkMask, int currentHeavy)
        {
            int ownedHeavy = ownedMask & HeavySlotsMask;
            if (ownedHeavy == 0) return -1;

            // Coloca todas as pesadas no porta-malas e libera apenas a próxima selecionada
            int start = currentHeavy is >= 1 and <= 4 ? currentHeavy : 1;
            for (int step = 1; step <= 4; step++)
            {
                int cand = 1 + ((start - 1 + step) % 4);
                if ((ownedHeavy & (1 << cand)) != 0)
                {
                    trunkMask = ownedHeavy & ~(1 << cand);
                    return cand;
                }
            }
            return currentHeavy;
        }

        internal static string PromptText(string useKey, int currentHeavy)
        {
            string weapon = currentHeavy is >= 1 and <= 4
                ? HarborArsenal.WeaponNames[currentHeavy]
                : L("None", "Nenhuma");
            return L($"{useKey} Trunk Arsenal ({weapon})", $"{useKey} Porta-Malas ({weapon})");
        }

        internal static bool AlternarBolsaNoPortaMalas(ref CostaBolsaTatica bolsa)
        {
            if (!bolsa.Visivel) return false;
            return bolsa.Portador == PortadorBolsa.PortaMalas
                ? bolsa.RetirarDoPortaMalas()
                : bolsa.GuardarNoPortaMalas();
        }
    }
}
