using UnityEngine;

namespace CostaLivre
{
    // Atributos físicos RPG estilo GTA San Andreas / GTA 6:
    // evoluem pela prática e afetam fôlego, recuo de mira, aderência e respeito.
    internal static class CostaBodyStats
    {
        internal static float StaminaMultiplier(CostaBodyStatsSave stats) =>
            stats == null ? 1f : 1f + Mathf.Clamp(stats.stamina, 0, 100) * 0.005f; // até +50%

        internal static float RecoilMultiplier(CostaBodyStatsSave stats) =>
            stats == null ? 1f : 1f - Mathf.Clamp(stats.shooting, 0, 100) * 0.004f; // até -40% dispersão

        internal static float GripBonus(CostaBodyStatsSave stats) =>
            stats == null ? 1f : 1f + Mathf.Clamp(stats.driving, 0, 100) * 0.002f; // até +20% aderência

        internal static float PayoutMultiplier(CostaBodyStatsSave stats) =>
            stats == null ? 1f : 1f + Mathf.Clamp(stats.respect, 0, 100) * 0.0025f; // até +25% bônus

        internal static bool AddStamina(CostaBodyStatsSave stats, int delta)
        {
            if (stats == null || delta <= 0 || stats.stamina >= 100) return false;
            stats.stamina = Mathf.Min(100, stats.stamina + delta);
            return true;
        }

        internal static bool AddShooting(CostaBodyStatsSave stats, int delta)
        {
            if (stats == null || delta <= 0 || stats.shooting >= 100) return false;
            stats.shooting = Mathf.Min(100, stats.shooting + delta);
            return true;
        }

        internal static bool AddDriving(CostaBodyStatsSave stats, int delta)
        {
            if (stats == null || delta <= 0 || stats.driving >= 100) return false;
            stats.driving = Mathf.Min(100, stats.driving + delta);
            return true;
        }

        internal static bool AddRespect(CostaBodyStatsSave stats, int delta)
        {
            if (stats == null || delta <= 0 || stats.respect >= 100) return false;
            stats.respect = Mathf.Min(100, stats.respect + delta);
            return true;
        }
    }
}
