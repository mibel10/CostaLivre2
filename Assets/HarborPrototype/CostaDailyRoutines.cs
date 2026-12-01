using UnityEngine;

namespace CostaLivre
{
    internal static class CostaDailyRoutines
    {
        private static readonly Vector3[] morning = { new(-48,0,43), new(12,0,-8), new(-20,0,60) };
        private static readonly Vector3[] day = { new(30,0,20), new(-60,0,-30), new(0,0,0) };
        private static readonly Vector3[] evening = { new(-48,0,43), new(14,0,10), new(-30,0,-20) };
        private static readonly Vector3[] night = { new(-48,0,43), new(-10,0,5), new(20,0,-10) };

        internal static Vector3 PreferredSpot(int npcIndex, float hour)
        {
            Vector3[] set = hour < 6f ? night : hour < 10f ? morning : hour < 18f ? day : hour < 22f ? evening : night;
            return set[Mathf.Abs(npcIndex) % set.Length];
        }

        internal static void Tick(System.Collections.Generic.List<CostaNpcReactions> npcs, float hour)
        {
            if (npcs == null) return;
            float dt = Time.deltaTime;
            float maxStep = 0.4f * dt;
            for (int i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                if (npc == null || !npc.Alive) continue;
                if (npc.IsIntimidated || npc.IsLaunched) continue;
                Transform t = npc.transform;
                Vector3 to = PreferredSpot(i, hour) - t.position;
                to.y = 0f;
                float sq = to.sqrMagnitude;
                if (sq < 4f || sq > 40000f) continue;
                float mag = Mathf.Sqrt(sq);
                Vector3 dir = to / mag;
                t.position += dir * Mathf.Min(mag, maxStep);
                t.rotation = Quaternion.Slerp(t.rotation, Quaternion.LookRotation(dir), dt * 2f);
            }
        }
    }
}
