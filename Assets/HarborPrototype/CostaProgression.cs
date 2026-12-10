using UnityEngine;
using static CostaLivre.CostaText;

using PlayerPrefs = CostaLivre.CostaPreferencias;

namespace CostaLivre
{
    internal sealed class CostaProgression
    {
        internal enum Perk { Vitality, FastHands, Nitro, Influence, Stamina }

        private const int XpPerLevel = 500;
        private int xp;
        private int perks;
        private (int xp, int perks, bool pt)? headerState;
        private string headerText;
        private bool? perkNamesPortuguese;
        private readonly string[] perkNames = new string[5];
        private readonly string[] perkNamesOwned = new string[5];

        internal void Load()
        {
            xp = Mathf.Max(0, PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaProgress.XP")));
            perks = PlayerPrefs.GetInt(CostaSlots.ChaveProgresso("CostaProgress.Perks")) & 31;
        }

        internal void Award(int amount)
        {
            xp = Mathf.Min(1000000, xp + amount);
            PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaProgress.XP"), xp);
            PlayerPrefs.Save();
        }

        internal bool Has(Perk perk) => (perks & (1 << (int)perk)) != 0;

        private int Points
        {
            get
            {
                int spent = 0;
                for (int i = 0; i < 5; i++)
                    if (Has((Perk)i))
                        spent++;
                return Mathf.Max(0, xp / XpPerLevel - spent);
            }
        }

        internal void Draw(float x, float top, GUIStyle button)
        {
            var headerKey = (xp, perks, Portuguese);
            if (headerState != headerKey)
            {
                headerState = headerKey;
                headerText = L($"Level {1 + xp / XpPerLevel}  ·  {xp % XpPerLevel}/{XpPerLevel} XP  ·  {Points} skill points",
                    $"Nível {1 + xp / XpPerLevel}  ·  {xp % XpPerLevel}/{XpPerLevel} XP  ·  {Points} pontos");
            }
            GUI.Label(new Rect(x, top, 560, 27), headerText);
            if (perkNamesPortuguese != Portuguese)
            {
                perkNamesPortuguese = Portuguese;
                string[] names =
                {
                    L("Vitality · +25% max health", "Vitalidade · +25% vida máxima"),
                    L("Fast Hands · +30% reload speed", "Mãos Rápidas · +30% velocidade de recarga"),
                    L("Turbo Nitro · +35% duration and recharge", "Nitro Turbinado · +35% duração e recarga"),
                    L("Urban Influence · 15% discount", "Influência Urbana · 15% de desconto"),
                    L("Iron Breath · +35% stamina and recovery", "Fôlego de Ferro · +35% fôlego e recuperação")
                };
                for (int i = 0; i < names.Length; i++)
                {
                    perkNames[i] = names[i];
                    perkNamesOwned[i] = names[i] + "  ✓";
                }
            }
            for (int i = 0; i < perkNames.Length; i++)
            {
                bool owned = Has((Perk)i);
                Rect row = new(x, top + 32 + i * 37, 490, 33);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && !owned && Points > 0;
                if (CostaUi.Button(row, owned ? perkNamesOwned[i] : perkNames[i], button))
                {
                    perks |= 1 << i;
                    PlayerPrefs.SetInt(CostaSlots.ChaveProgresso("CostaProgress.Perks"), perks);
                    PlayerPrefs.Save();
                }
                GUI.enabled = enabled;
            }
            GUI.Label(new Rect(x, top + 222, 530, 27), L("Bonuses apply in solo play", "Bônus ativos no modo solo"));
        }
    }
}
