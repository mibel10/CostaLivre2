using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class CostaVehicle
    {
        private static Mesh malhaVolante;

        private static Mesh MalhaCompartilhadaDoVolante()
        {
            if (malhaVolante != null)
                return malhaVolante;
            const int major = 24, minor = 6;
            var v = new List<Vector3>((major + 1) * (minor + 1) + 96);
            var n = new List<Vector3>(v.Capacity);
            var uv = new List<Vector2>(v.Capacity);
            var indices = new List<int>(major * minor * 6 + 144);
            for (int i = 0; i <= major; i++)
            {
                float theta = i * (Mathf.PI * 2f / major);
                Vector3 radial = new(Mathf.Cos(theta), Mathf.Sin(theta), 0f);
                for (int j = 0; j <= minor; j++)
                {
                    float phi = j * (Mathf.PI * 2f / minor);
                    Vector3 normal = radial * Mathf.Cos(phi) + Vector3.forward * Mathf.Sin(phi);
                    v.Add(radial * .15f + normal * .015f);
                    n.Add(normal);
                    uv.Add(new Vector2(i / (float)major, j / (float)minor));
                    if (i == major || j == minor)
                        continue;
                    int first = i * (minor + 1) + j;
                    Quad(indices, first, first + minor + 1, first + minor + 2, first + 1);
                }
            }
            AddBox(v, n, uv, indices, Vector3.zero, new Vector3(.080f, .074f, .037f), 0f);
            for (int i = 0; i < 3; i++)
            {
                float angle = 60f + i * 120f;
                Vector3 center = Quaternion.Euler(0f, 0f, angle) * (Vector3.up * .088f);
                AddBox(v, n, uv, indices, center, new Vector3(.024f, .108f, .021f), angle);
            }
            malhaVolante = new Mesh { name = "Volante compartilhado • aro contínuo" };
            malhaVolante.SetVertices(v);
            malhaVolante.SetNormals(n);
            malhaVolante.SetUVs(0, uv);
            malhaVolante.SetTriangles(indices, 0, true);
            malhaVolante.UploadMeshData(true);
            return malhaVolante;
        }

        private static void AddBox(List<Vector3> vertices, List<Vector3> normals, List<Vector2> uv,
            List<int> indices, Vector3 center, Vector3 dimensions, float angle)
        {
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            for (int axis = 0; axis < 3; axis++)
            {
                int axisU = (axis + 1) % 3, axisV = (axis + 2) % 3;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    int first = vertices.Count;
                    Vector3 normal = Vector3.zero;
                    normal[axis] = sign;
                    normal = rotation * normal;
                    for (int i = 0; i < 4; i++)
                    {
                        float u = i is 1 or 2 ? 1f : 0f;
                        float v = i >= 2 ? 1f : 0f;
                        Vector3 corner = Vector3.zero;
                        corner[axis] = dimensions[axis] * sign * .5f;
                        corner[axisU] = dimensions[axisU] * (u - .5f);
                        corner[axisV] = dimensions[axisV] * (v - .5f);
                        vertices.Add(center + rotation * corner);
                        normals.Add(normal);
                        uv.Add(new Vector2(u, v));
                    }
                    if (sign > 0)
                        Quad(indices, first, first + 1, first + 2, first + 3);
                    else
                        Quad(indices, first, first + 3, first + 2, first + 1);
                }
            }
        }

        private static void Quad(List<int> indices, int a, int b, int c, int d)
        {
            indices.Add(a);
            indices.Add(b);
            indices.Add(c);
            indices.Add(a);
            indices.Add(c);
            indices.Add(d);
        }
    }
}
