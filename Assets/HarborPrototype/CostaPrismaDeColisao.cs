using System;

namespace CostaLivre
{
    // Casco fechado compartilhado por todas as bacias. Sem vértices repetidos na
    // costura nem faces degeneradas nos centros: a mesma malha vai a PhysX e NavMesh.
    internal static class CostaPrismaDeColisao
    {
        internal const int Lados = 24;
        internal static ((float X, float Y, float Z)[] Vertices, int[] Faces) Disco()
        {
            var vertices = new (float, float, float)[2 * Lados + 2];
            var faces = new int[12 * Lados];
            const int baseDisco = Lados * 2, topo = baseDisco + 1;
            vertices[baseDisco] = (0f, -.5f, 0f);
            vertices[topo] = (0f, .5f, 0f);
            int cursor = 0;
            for (int i = 0; i < Lados; i++)
            {
                float angulo = 2f * MathF.PI * i / Lados;
                float x = .5f * MathF.Cos(angulo), z = .5f * MathF.Sin(angulo);
                int a = i * 2, b = ((i + 1) % Lados) * 2;
                vertices[a] = (x, -.5f, z);
                vertices[a + 1] = (x, .5f, z);
                Face(baseDisco, a, b);
                Face(topo, b + 1, a + 1);
                Face(a, a + 1, b);
                Face(b, a + 1, b + 1);
            }
            return (vertices, faces);

            void Face(int a, int b, int c)
            {
                faces[cursor++] = a;
                faces[cursor++] = b;
                faces[cursor++] = c;
            }
        }
    }
}
