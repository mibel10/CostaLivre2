using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh chapaDaLinha02;

        internal void DobrarCoberturaDaLinha02(GameObject cobertura)
        {
            if (chapaDaLinha02 == null)
            {
                var forma = CostaAbrigoVisual.Chapa();
                chapaDaLinha02 = new Mesh { name = "Linha 02 · cobertura dobrada", vertices = forma.Pontos,
                    triangles = forma.Indices };
                chapaDaLinha02.RecalculateNormals();
                chapaDaLinha02.RecalculateBounds();
                // A malha ainda entra em FinishDecoration, com a mesma tinta.
                models.Add(chapaDaLinha02);
            }
            cobertura.GetComponent<MeshFilter>().sharedMesh = chapaDaLinha02;
        }
    }

    internal static class CostaAbrigoVisual
    {
        internal static (Vector3[] Pontos, int[] Indices) Chapa()
        {
            // Perfil local da cobertura antiga. O ressalto da frente e o
            // trecho traseiro dos pilares conservam a mesma face inferior.
            Vector3[] seccoes =
            {
                new(-.50f, -.50f, .08f), new(-.424f, -.50f, .50f),
                new(-.35f, -.50f, .50f), new(-.276f, -.14f, .50f),
                new(-.20f, -.14f, .50f), new(-.128f, -.50f, .50f),
                new(-.052f, -.50f, .50f), new(.022f, -.14f, .50f),
                new(.098f, -.14f, .50f), new(.17f, -.50f, .50f),
                new(.246f, -.50f, .50f), new(.312f, -.14f, .50f),
                new(.352f, -.50f, .50f), new(.473f, -.50f, .50f),
                new(.50f, -.50f, .08f)
            };
            int quads = 2 + (seccoes.Length - 1) * 4;
            var pontos = new Vector3[quads * 4];
            var indices = new int[quads * 6];
            int q = 0;
            for (int i = 0; i + 1 < seccoes.Length; i++)
            {
                Vector3 a = seccoes[i], b = seccoes[i + 1];
                Face(new(-.5f,a.y,a.x), new(.5f,a.y,a.x), new(.5f,b.y,b.x), new(-.5f,b.y,b.x));
                Face(new(-.5f,b.z,b.x), new(.5f,b.z,b.x), new(.5f,a.z,a.x), new(-.5f,a.z,a.x));
                Face(new(-.5f,a.y,a.x), new(-.5f,b.y,b.x), new(-.5f,b.z,b.x), new(-.5f,a.z,a.x));
                Face(new(.5f,b.y,b.x), new(.5f,a.y,a.x), new(.5f,a.z,a.x), new(.5f,b.z,b.x));
            }
            Vector3 frente = seccoes[0], costas = seccoes[^1];
            Face(new(.5f,frente.y,frente.x), new(-.5f,frente.y,frente.x),
                new(-.5f,frente.z,frente.x), new(.5f,frente.z,frente.x));
            Face(new(-.5f,costas.y,costas.x), new(.5f,costas.y,costas.x),
                new(.5f,costas.z,costas.x), new(-.5f,costas.z,costas.x));
            return (pontos, indices);

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int v = q * 4, k = q * 6;
                pontos[v] = a; pontos[v+1] = b; pontos[v+2] = c; pontos[v+3] = d;
                indices[k] = v; indices[k+1] = v+1; indices[k+2] = v+2;
                indices[k+3] = v; indices[k+4] = v+2; indices[k+5] = v+3;
                q++;
            }
        }
    }
}
