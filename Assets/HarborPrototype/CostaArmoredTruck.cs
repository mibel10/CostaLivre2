using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    // Carros-Fortes Blindados circulando pela rodovia costeira de Santa Luz:
    // arrombar/atacar a traseira libera malotes de dinheiro vivo e dispara procura.
    internal sealed class CostaArmoredTruck
    {
        private static readonly Vector3[] Route =
        {
            new(-30f, 0f, 15f),
            new(-30f, 0f, 220f),
            new(-30f, 0f, 440f),
            new(-30f, 0f, 680f)
        };

        private readonly CostaVehicle truck;
        private int waypoint;
        private int rearDamage;
        private bool looted;
        private float respawnAt;

        internal bool Active => truck != null && truck.Root.gameObject.activeSelf && !looted;
        internal Vector3 Position => truck != null ? truck.Root.position : Vector3.zero;

        internal CostaArmoredTruck(HarborBlockout art, Transform parent)
        {
            truck = new CostaVehicle(art, parent, Route[0], 0f, new Color(0.18f, 0.22f, 0.28f),
                style: CostaVehicle.Style.Kombi, traffic: true);
            truck.Root.name = "Santa Luz Armored Truck";
            waypoint = 1;
        }

        internal static int RollPayout(int respectStat)
        {
            int baseCash = 3200;
            return Mathf.RoundToInt(baseCash * (1f + Mathf.Clamp(respectStat, 0, 100) * 0.0025f));
        }

        internal bool TryDamageRear(Vector3 hitPoint, int damage, int respectStat, CostaEffects effects,
            out int lootCash, out string notice)
        {
            lootCash = 0;
            notice = null;
            if (!Active) return false;
            Vector3 rear = truck.Root.position - truck.Root.forward * 1.9f;
            if ((hitPoint - rear).sqrMagnitude > 2.4f * 2.4f) return false;

            rearDamage += Mathf.Max(15, damage);
            effects?.PlayAt(CostaEffects.Cue.MetalHit, hitPoint, 0.65f);
            if (rearDamage >= 100)
            {
                looted = true;
                respawnAt = Time.time + 150f;
                lootCash = RollPayout(respectStat);
                truck.Root.gameObject.SetActive(false);
                effects?.Explosion(rear);
                notice = L($"Armored truck breached! +${lootCash:N0}", $"Carro-forte arrombado! +${lootCash:N0}");
                return true;
            }
            return false;
        }

        internal void Tick(float dt)
        {
            if (truck == null) return;
            if (looted)
            {
                if (Time.time >= respawnAt)
                {
                    looted = false;
                    rearDamage = 0;
                    waypoint = 1;
                    truck.SetAuthoritativePose(Route[0], 0f);
                    truck.Root.gameObject.SetActive(true);
                }
                return;
            }
            Vector3 target = Route[waypoint];
            Vector3 toTarget = target - truck.Root.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude < 6f * 6f)
            {
                waypoint = (waypoint + 1) % Route.Length;
                return;
            }
            Vector3 dir = toTarget.normalized;
            Quaternion rot = Quaternion.LookRotation(dir);
            truck.Root.SetPositionAndRotation(
                truck.Root.position + dir * (10.5f * dt),
                Quaternion.RotateTowards(truck.Root.rotation, rot, 55f * dt));
        }
    }
}
