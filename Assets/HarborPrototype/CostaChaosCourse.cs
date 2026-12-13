using UnityEngine;

namespace CostaLivre
{
    internal static class CostaChaosCourse
    {
        internal static readonly Vector3 Origin = new(2560f, 0f, -3300f);
        internal const float HalfWidth = 43f;
        internal const float HalfLength = 57f;
        internal const float CheckpointRadius = 6f;
        internal const float RingRadius = 18f;
        internal const float BaseRadius = 4.5f;
        private static readonly Color[] BaseColors = { new(.21f, .57f, .88f), new(.91f, .43f, .24f) };

        internal static readonly Vector3[] Checkpoints =
        {
            Origin + new Vector3(0, 0, -22),
            Origin + new Vector3(26, 0, -3),
            Origin + new Vector3(22, 0, 32),
            Origin + new Vector3(-21, 0, 29),
            Origin + new Vector3(-27, 0, -11),
            Origin + new Vector3(0, 0, -35)
        };

        private static readonly Vector3[] LiftZones =
        {
            Origin + new Vector3(24, 0, 16),
            Origin + new Vector3(-23, 0, 13)
        };

        internal static bool InLiftZone(Vector3 point)
        {
            point.y = 0;
            foreach (Vector3 zone in LiftZones)
                if ((point - zone).sqrMagnitude <= 4.25f * 4.25f)
                    return true;
            return false;
        }

        internal static Vector3 Grid(int slot) =>
            Origin + new Vector3((slot % 4 - 1.5f) * 6.5f, 0, -34f - (slot / 4) * 5.4f);

        internal static Vector3 Spectator(int slot) =>
            Origin + new Vector3(-39f + (slot % 4) * 2f, .03f, -47f + (slot / 4) * 2f);

        internal static Vector3 RingGrid(int slot)
        {
            float angle = slot * (Mathf.PI * 2f / CostaSession.MaxPlayers);
            return Origin + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 12.75f;
        }

        internal static bool InRing(Vector3 point, float radius = RingRadius)
        {
            Vector3 offset = point - Origin;
            return offset.x * offset.x + offset.z * offset.z <= radius * radius;
        }

        internal static Vector3 FlagBase(int team) => Origin + Vector3.right * (team == 0 ? -30f : 30f);

        internal static Vector3 FlagGrid(int team, int slot) =>
            FlagBase(team) + new Vector3(team == 0 ? 5.5f : -5.5f, 0, (slot - 3.5f) * 5.7f);

        internal static string TeamName(int team) => team == 0
            ? CostaText.L("Blue", "Azul") : CostaText.L("Orange", "Laranja");

        internal static Color TeamColor(int team) => BaseColors[team];

        internal static bool Contains(Vector3 point) =>
            Mathf.Abs(point.x - Origin.x) <= HalfWidth + 2f && Mathf.Abs(point.z - Origin.z) <= HalfLength + 2f;

        internal static bool PassesCheckpoint(Vector3 previous, Vector3 position, int checkpoint)
        {
            if ((uint)checkpoint >= (uint)Checkpoints.Length)
                return false;
            Vector3 target = Checkpoints[checkpoint];
            Vector3 normal = target - (checkpoint == 0 ? Grid(1) : Checkpoints[checkpoint - 1]);
            float a = Vector3.Dot(previous - target, normal);
            float b = Vector3.Dot(position - target, normal);
            if (!(a < 0f && b >= 0f))
                return false;
            // Interseção entre amostras com o mesmo plano usado pelos postes.
            Vector3 ponto = previous + (position - previous) * (a / (a - b)) - target;
            return ponto.y >= -.5f && ponto.y <= 3.5f &&
                ponto.x * ponto.x + ponto.z * ponto.z <= CheckpointRadius * CheckpointRadius;
        }

        internal static GameObject Build(HarborBlockout art, Transform parent, out GameObject[] gates,
            out GameObject ring, out GameObject flagField, out Transform flag)
        {
            var root = new GameObject("Costa Livre · pista do caos");
            root.transform.SetParent(parent, false);
            root.transform.position = Origin;
            Color surface = new(.24f, .28f, .31f);
            Color wall = new(.26f, .44f, .47f);
            Color paint = new(.92f, .81f, .56f);
            art.Part(root.transform, PrimitiveType.Cube, "Course surface", new(0, -.3f, 0),
                new(HalfWidth * 2f + 1f, .6f, HalfLength * 2f + 1f), surface, solid: true);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Part(root.transform, PrimitiveType.Cube, "Course side wall", new(side * HalfWidth, 1.65f, 0),
                    new(.55f, 3.3f, HalfLength * 2f), wall, solid: true);
                art.Part(root.transform, PrimitiveType.Cube, "Course end wall", new(0, 1.65f, side * HalfLength),
                    new(HalfWidth * 2f, 3.3f, .55f), wall, solid: true);
            }
            art.Part(root.transform, PrimitiveType.Cube, "Start stripe", new(0, .008f, -31f),
                new(28f, .016f, .4f), paint);
            art.Part(root.transform, PrimitiveType.Cube, "Spectator rail", new(-31f, .9f, -43f),
                new(.45f, 1.8f, 15f), paint, solid: true);
            foreach (Vector3 zone in LiftZones)
                art.Part(root.transform, PrimitiveType.Cylinder, "Low gravity launch zone", zone - Origin + Vector3.up * .012f,
                    new(8.5f, .015f, 8.5f), new Color(.30f, .68f, .77f));
            ring = new GameObject("Arena ring");
            ring.transform.SetParent(root.transform, false);
            art.Part(ring.transform, PrimitiveType.Cylinder, "Safe arena", Vector3.up * .014f,
                new(RingRadius * 2f, .014f, RingRadius * 2f), new Color(.23f, .49f, .50f));
            art.Part(ring.transform, PrimitiveType.Cylinder, "Arena launch zone", Vector3.up * .031f,
                new(8.5f, .014f, 8.5f), new Color(.66f, .76f, .52f));
            ring.SetActive(false);
            flagField = new GameObject("Flag bases");
            flagField.transform.SetParent(root.transform, false);
            for (int team = 0; team < 2; team++)
            {
                Vector3 point = FlagBase(team) - Origin;
                art.Part(flagField.transform, PrimitiveType.Cylinder, "Flag delivery zone", point + Vector3.up * .021f,
                    new(BaseRadius * 2f, .016f, BaseRadius * 2f), BaseColors[team]);
            }
            var pole = new GameObject("Neutral flag");
            flag = pole.transform;
            flag.SetParent(flagField.transform, false);
            art.Part(flag, PrimitiveType.Cube, "Flag pole", Vector3.up * .95f, new(.10f, 1.9f, .10f), paint);
            art.Part(flag, PrimitiveType.Cube, "Flag", new(.48f, 1.63f, 0), new(.90f, .53f, .065f),
                new Color(.97f, .85f, .23f));
            flagField.SetActive(false);
            gates = new GameObject[Checkpoints.Length];
            for (int i = 0; i < Checkpoints.Length; i++)
            {
                var gate = new GameObject($"Checkpoint {i + 1}");
                gate.transform.SetParent(root.transform, false);
                gate.transform.localPosition = Checkpoints[i] - Origin;
                Vector3 from = i == 0 ? Grid(1) : Checkpoints[i - 1];
                gate.transform.rotation = Quaternion.LookRotation(Checkpoints[i] - from);
                for (int side = -1; side <= 1; side += 2)
                    art.Part(gate.transform, PrimitiveType.Cube, "Gate post", new(side * CheckpointRadius, 1.75f, 0),
                        new(.34f, 3.5f, .34f), paint);
                art.Part(gate.transform, PrimitiveType.Cube, "Gate bar", new(0, 3.5f, 0),
                    new(CheckpointRadius * 2f + .34f, .35f, .34f), paint);
                art.Part(gate.transform, PrimitiveType.Cube, "Checkpoint stripe", new(0, .012f, 0),
                    new(CheckpointRadius * 2f, .017f, .3f), paint);
                gate.SetActive(false);
                gates[i] = gate;
            }
            return root;
        }
    }
}
