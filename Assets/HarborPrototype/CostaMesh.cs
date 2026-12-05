using UnityEngine;

namespace CostaLivre
{
    internal static class CostaMesh
    {
        internal readonly struct Section
        {
            internal readonly float Z;
            internal readonly float Width;
            internal readonly float Bottom;
            internal readonly float Top;

            internal Section(float z, float width, float bottom, float top)
            {
                Z = z;
                Width = width;
                Bottom = bottom;
                Top = top;
            }
        }

        // Perfil de fora para dentro (ou de baixo para cima): costura UV sem fissura.
        internal static Mesh PerfilCircular(string name, int sides, params Vector2[] profile)
        {
            int stride = sides + 1;
            var vertices = new Vector3[profile.Length * stride];
            var uv = new Vector2[vertices.Length];
            var indices = new int[(profile.Length - 1) * sides * 6];
            float distance = 0f;
            int triangle = 0;
            for (int ring = 0; ring < profile.Length; ring++)
            {
                if (ring > 0)
                    distance += Vector2.Distance(profile[ring], profile[ring - 1]);
                int baseVertex = ring * stride;
                for (int side = 0; side <= sides; side++)
                {
                    float angle = (side % sides) * Mathf.PI * 2f / sides;
                    vertices[baseVertex + side] = new Vector3(Mathf.Cos(angle) * profile[ring].x,
                        profile[ring].y, Mathf.Sin(angle) * profile[ring].x);
                    uv[baseVertex + side] = new Vector2((float)side / sides, distance);
                    if (ring == 0 || side == sides)
                        continue;
                    int a = baseVertex - stride + side, b = a + 1;
                    indices[triangle++] = a;
                    indices[triangle++] = a + stride;
                    indices[triangle++] = b;
                    indices[triangle++] = b;
                    indices[triangle++] = a + stride;
                    indices[triangle++] = b + stride;
                }
            }
            Mesh mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = indices };
            mesh.RecalculateNormals();
            Vector3[] normals = mesh.normals;
            for (int ring = 0; ring < profile.Length; ring++)
            {
                int first = ring * stride, last = first + sides;
                normals[first] = normals[last] = (normals[first] + normals[last]).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        internal static Mesh Loft(string name, params Section[] sections)
        {
            const int sides = 8, stride = sides + 1;
            Vector3[] vertices = new Vector3[sections.Length * stride];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] indices = new int[(sections.Length - 1) * sides * 6 + (sides - 2) * 6];

            for (int i = 0; i < sections.Length; i++)
            {
                Section ring = sections[i];
                float bevel = 0.26f * Mathf.Min(ring.Width, ring.Top - ring.Bottom);
                int v = i * stride;
                vertices[v] = new(-ring.Width + bevel, ring.Bottom, ring.Z);
                vertices[v + 1] = new(ring.Width - bevel, ring.Bottom, ring.Z);
                vertices[v + 2] = new(ring.Width, ring.Bottom + bevel, ring.Z);
                vertices[v + 3] = new(ring.Width, ring.Top - bevel, ring.Z);
                vertices[v + 4] = new(ring.Width - bevel, ring.Top, ring.Z);
                vertices[v + 5] = new(-ring.Width + bevel, ring.Top, ring.Z);
                vertices[v + 6] = new(-ring.Width, ring.Top - bevel, ring.Z);
                vertices[v + 7] = new(-ring.Width, ring.Bottom + bevel, ring.Z);
                vertices[v + sides] = vertices[v];
                for (int side = 0; side <= sides; side++)
                    uv[v + side] = new Vector2(ring.Z * 0.33f, (float)side / sides);
            }

            int face = 0;
            for (int i = 0; i < sections.Length - 1; i++)
            {
                for (int side = 0; side < sides; side++)
                {
                    int a = i * stride + side;
                    int b = a + 1;
                    indices[face++] = a;
                    indices[face++] = b;
                    indices[face++] = a + stride;
                    indices[face++] = b;
                    indices[face++] = b + stride;
                    indices[face++] = a + stride;
                }
            }

            int back = vertices.Length - stride;
            for (int i = 1; i < sides - 1; i++)
            {
                indices[face++] = 0;
                indices[face++] = i + 1;
                indices[face++] = i;
                indices[face++] = back;
                indices[face++] = back + i;
                indices[face++] = back + i + 1;
            }

            Mesh mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = indices };
            mesh.RecalculateNormals();
            Vector3[] normals = mesh.normals;
            for (int ring = 0; ring < sections.Length; ring++)
            {
                int first = ring * stride;
                normals[first] = normals[first + sides] = (normals[first] + normals[first + sides]).normalized;
            }
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Casco leve, com painéis facetados ou ombros arredondados.</summary>
        internal static Mesh Coachwork(string name, bool faceted, params Section[] stations)
        {
            Vector2[] panel = {
                new(-.72f, 0), new(.72f, 0), new(1, .34f), new(.98f, .68f),
                new(.75f, 1), new(-.75f, 1), new(-.98f, .68f), new(-1, .34f)
            };
            int sides = faceted ? panel.Length : 16;
            int stride = faceted ? sides * 2 : sides;
            int rings = stations.Length;
            Vector3[] vertices = new Vector3[rings * stride + sides * 2];
            Vector2[] uv = new Vector2[vertices.Length];
            int[] triangles = new int[(rings - 1) * sides * 6 + (sides - 2) * 6];
            Vector3 Point(int ring, int edge)
            {
                Section section = stations[ring];
                edge %= sides;
                Vector2 shape;
                if (faceted)
                    shape = panel[edge];
                else
                {
                    float angle = edge * (2f * Mathf.PI / sides) - Mathf.PI * .5f;
                    float h = (1f + Mathf.Sin(angle)) * .5f;
                    shape = new Vector2(Mathf.Cos(angle) * Mathf.Lerp(.92f, 1.12f, h), h);
                }
                return new Vector3(section.Width * shape.x, Mathf.Lerp(section.Bottom, section.Top, shape.y), section.Z);
            }

            for (int ring = 0; ring < rings; ring++)
                for (int side = 0; side < sides; side++)
                {
                    int at = ring * stride + side * (faceted ? 2 : 1);
                    vertices[at] = Point(ring, side);
                    uv[at] = new Vector2((float)ring / (rings - 1), (float)side / sides);
                    if (faceted)
                    {
                        vertices[at + 1] = Point(ring, side + 1);
                        uv[at + 1] = new Vector2((float)ring / (rings - 1), (side + 1f) / sides);
                    }
                }

            int written = 0;
            for (int ring = 0; ring < rings - 1; ring++)
                for (int side = 0; side < sides; side++)
                {
                    int a = ring * stride + side * (faceted ? 2 : 1);
                    int b = faceted ? a + 1 : ring * stride + (side + 1) % sides;
                    triangles[written++] = a;
                    triangles[written++] = b;
                    triangles[written++] = a + stride;
                    triangles[written++] = b;
                    triangles[written++] = b + stride;
                    triangles[written++] = a + stride;
                }
            for (int cap = 0; cap < 2; cap++)
            {
                int ring = cap == 0 ? 0 : rings - 1;
                int start = rings * stride + cap * sides;
                for (int side = 0; side < sides; side++)
                {
                    vertices[start + side] = Point(ring, side);
                    uv[start + side] = new Vector2(vertices[start + side].x * .4f + .5f, vertices[start + side].y);
                }
                for (int side = 1; side < sides - 1; side++)
                {
                    triangles[written++] = start;
                    triangles[written++] = start + side + (cap == 0 ? 1 : 0);
                    triangles[written++] = start + side + (cap == 0 ? 0 : 1);
                }
            }

            Mesh mesh = new Mesh { name = name, vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
