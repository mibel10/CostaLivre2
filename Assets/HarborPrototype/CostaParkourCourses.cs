using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaParkourCourses
    {
        internal const float Duration = 80f;
        internal const float StartRadius = 3.4f;
        private const float GateRadius = 1.92f;

        internal readonly struct Roof
        {
            internal readonly float X, Z, Width, Length, Height;
            internal Roof(float x, float z, float width, float length, float height) =>
                (X, Z, Width, Length, Height) = (x, z, width, length, height);
        }

        internal sealed class Course
        {
            internal readonly int City;
            internal readonly Vector3 Start;
            internal readonly Roof[] Roofs;
            internal readonly Color Accent;
            internal readonly string English, Portuguese;
            internal string Name => L(English, Portuguese);
            internal int Count => Roofs.Length;

            internal Course(int city, Vector3 start, Color accent, string english, string portuguese, params Roof[] roofs)
            {
                City = city;
                Start = start;
                Accent = accent;
                English = english;
                Portuguese = portuguese;
                Roofs = roofs;
            }

            internal Vector3 Checkpoint(int index)
            {
                if (Roofs == null || index < 0 || index >= Roofs.Length) return Start;
                Roof roof = Roofs[index];
                return Start + new Vector3(roof.X, roof.Height + .045f, roof.Z);
            }

            internal bool AtStartingLine(Vector3 point) =>
                point.z <= Start.z + .70f && (point - Start).sqrMagnitude <= StartRadius * StartRadius;

            internal bool InCourse(Vector3 point)
            {
                Vector3 local = point - Start;
                return Mathf.Abs(local.x) <= 13f && local.z >= -9f &&
                    (Roofs == null || Roofs.Length == 0 || local.z <= Roofs[^1].Z + 10f) && local.y >= -.15f && local.y <= 14f;
            }

            internal bool Reached(int index, Vector3 feet)
            {
                Vector3 difference = Checkpoint(index) - feet;
                return Mathf.Abs(difference.y) < .46f &&
                    difference.x * difference.x + difference.z * difference.z <= GateRadius * GateRadius;
            }

            internal float EntryFraction(int index, Vector3 from, Vector3 to)
            {
                if (Reached(index, from))
                    return 0;
                float lo = 0, hi = 1;
                for (int i = 0; i < 7; i++)
                {
                    float middle = (lo + hi) * .5f;
                    if (Reached(index, Vector3.Lerp(from, to, middle)))
                        hi = middle;
                    else
                        lo = middle;
                }
                return hi;
            }
        }

        internal static readonly Course[] All =
        {
            new(0, new(69f, 0, 122f), new(.96f, .68f, .34f), "Port terraces", "Terraços do porto",
                new Roof(0, 5.2f, 6, 5.4f, .72f), new Roof(0, 12f, 5.6f, 5.2f, 1.38f),
                new Roof(0, 20.15f, 5.6f, 5.2f, 1.41f), new Roof(0, 25.5f, 6, 5.2f, 3f),
                new Roof(0, 32.55f, 6.8f, 5.5f, 2.94f)),
            new(1, new(41f, 0, 211f), new(.29f, .83f, .71f), "Market roofs", "Telhados do mercado",
                new Roof(0, 5.4f, 6.2f, 5.6f, .84f), new Roof(-.6f, 12.35f, 6, 5.4f, 1.45f),
                new Roof(-.6f, 20.85f, 6, 5.5f, 1.46f), new Roof(-.25f, 26.6f, 6.4f, 5.9f, 3.25f),
                new Roof(.45f, 34.7f, 6.8f, 6f, 3.22f)),
            new(2, new(41f, 0, 439f), new(.37f, .67f, 1f), "Concrete skyline", "Horizonte de concreto",
                new Roof(.3f, 5.2f, 6, 5.2f, .80f), new Roof(.3f, 12.25f, 5.6f, 5.3f, 1.42f),
                new Roof(.3f, 20.7f, 5.6f, 5.2f, 1.38f), new Roof(0, 26.2f, 6.0f, 5.6f, 3.32f),
                new Roof(-.4f, 33.85f, 6.8f, 5.8f, 3.34f), new Roof(-.4f, 41.6f, 7f, 5.6f, 3.78f)),
            new(3, new(41f, 0, 666f), new(.97f, .40f, .66f), "Neon rooftop run", "Circuito neon",
                new Roof(0, 5.2f, 6, 5.4f, .76f), new Roof(-.4f, 12.25f, 6.1f, 5.4f, 1.4f),
                new Roof(-.4f, 20.75f, 6.1f, 5.6f, 1.42f), new Roof(.3f, 26.75f, 6.8f, 6.1f, 3.5f),
                new Roof(.5f, 35.05f, 6.8f, 6f, 3.55f), new Roof(.1f, 42.7f, 7.2f, 5.6f, 4.02f))
        };

        internal static int NearbyStart(Vector3 feet, bool startingLineOnly)
        {
            for (int i = 0; i < All.Length; i++)
                if (startingLineOnly ? All[i].AtStartingLine(feet) :
                    (All[i].Start - feet).sqrMagnitude <= StartRadius * StartRadius)
                    return i;
            return -1;
        }

        internal static void Build(HarborBlockout art, Transform parent)
        {
            foreach (Course course in All)
            {
                var root = new GameObject($"Parkour · {course.Name}").transform;
                root.SetParent(parent, false);
                root.position = course.Start;
                art.Sign("PARKOUR", course.Start + new Vector3(0, 1.3f, .8f), .15f, course.Accent);
                art.Part(root, PrimitiveType.Cube, "Starting line", Vector3.up * .012f,
                    new Vector3(5f, .025f, .50f), course.Accent);
                for (int i = 0; i < course.Roofs.Length; i++)
                {
                    Roof roof = course.Roofs[i];
                    Color concrete = Color.Lerp(new Color(.32f, .34f, .36f), course.Accent, .19f);
                    art.Part(root, PrimitiveType.Cube, "Roof", new Vector3(roof.X, roof.Height * .5f, roof.Z),
                        new Vector3(roof.Width, roof.Height, roof.Length), concrete, solid: true);
                    art.Part(root, PrimitiveType.Cube, "Ledge paint",
                        new Vector3(roof.X, roof.Height + .012f, roof.Z - (roof.Length * .5f - .14f)),
                        new Vector3(roof.Width, .023f, .22f), course.Accent);
                    art.Part(root, PrimitiveType.Cylinder, "Checkpoint",
                        new Vector3(roof.X, roof.Height + .019f, roof.Z),
                        new Vector3(GateRadius * 2f, .015f, GateRadius * 2f), course.Accent);
                }

                Roof beforeWall = course.Roofs[1];
                Roof afterWall = course.Roofs[2];
                float edge = beforeWall.X + beforeWall.Width * .5f;
                float z = (afterWall.Z + beforeWall.Z) * .5f;
                art.Part(root, PrimitiveType.Cube, "Wall run face", new Vector3(edge + .35f, 1.75f, z),
                    new Vector3(.70f, 3.5f, afterWall.Z - beforeWall.Z + 1.65f), new Color(.29f, .35f, .39f), solid: true);
            }
        }
    }
}
