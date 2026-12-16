using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Tapete de Pregos Tático (3+ estrelas):
    // fura pneus de veículos sem Pneus à Prova de Balas (BulletproofTires).
    internal sealed class CostaSpikeStrips
    {
        private static readonly Vector3[] Positions =
        {
            new(-30f, 0.04f, 158f),
            new(-30f, 0.04f, 46f)
        };

        private readonly GameObject[] strips = new GameObject[Positions.Length];
        private float lastHitAt;

        internal CostaSpikeStrips(HarborBlockout art, Transform parent)
        {
            var root = new GameObject("Police Spike Strips").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < Positions.Length; i++)
            {
                var go = art.Part(root, PrimitiveType.Cube, $"SpikeStrip_{i + 1}",
                    Positions[i], new Vector3(7.5f, 0.07f, 0.45f), new Color(0.85f, 0.72f, 0.16f));
                go.SetActive(false);
                strips[i] = go;
            }
        }

        internal void SetActive(bool active)
        {
            for (int i = 0; i < strips.Length; i++)
                if (strips[i] != null && strips[i].activeSelf != active)
                    strips[i].SetActive(active);
        }

        internal bool CheckVehicle(CostaVehicle vehicle, CostaEffects effects, out string notice)
        {
            notice = null;
            if (vehicle == null || vehicle.Wrecked || vehicle.Speed < 3f || Time.time < lastHitAt + 1.5f)
                return false;
            Vector3 pos = vehicle.Root.position;
            for (int i = 0; i < strips.Length; i++)
            {
                if (strips[i] == null || !strips[i].activeSelf) continue;
                Vector3 d = pos - Positions[i];
                if (Mathf.Abs(d.z) < 0.85f && Mathf.Abs(d.x) < 3.9f && Mathf.Abs(d.y) < 1.2f)
                {
                    lastHitAt = Time.time;
                    if (vehicle.BulletproofTires)
                    {
                        effects?.PlayAt(CostaEffects.Cue.MetalHit, pos, 0.4f);
                        notice = L("Bulletproof tires resisted spike strip!", "Pneus blindados resistiram aos pregos!");
                        return false;
                    }
                    int nextMask = vehicle.TireMask | 0b0011;
                    vehicle.ApplyCombatState(nextMask, vehicle.GlassMask, vehicle.FuelBurning, vehicle.Wrecked, effects);
                    effects?.PlayAt(CostaEffects.Cue.MetalHit, pos, 0.7f);
                    notice = L("Tires punctured by spike strip!", "Pneus furados pelo tapete de pregos!");
                    return true;
                }
            }
            return false;
        }
    }
}
