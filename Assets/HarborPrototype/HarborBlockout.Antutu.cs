using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private Mesh relevoDaTunagem;

        // Só troca a malha e o material do cubo que já existe. O BoxCollider
        // e o alcance do atendimento não dependem do atlas nem do preset.
        internal bool RevestirCabineDaTunagem(GameObject cabine)
        {
            var material = Resources.Load<Material>("Harbor/FachadaDaTunagem");
            if (!ModeloValido(material) || !material.mainTexture) return false;
            if (relevoDaTunagem == null)
            {
                var forma = CostaTunagemVisual.Fachada();
                relevoDaTunagem = new Mesh { name = "Tunagem Vértice · aço", vertices = forma.Pontos,
                    uv = forma.Uvs, triangles = forma.Indices };
                relevoDaTunagem.RecalculateNormals();
                relevoDaTunagem.RecalculateBounds();
                relevoDaTunagem.UploadMeshData(true);
                models.Add(relevoDaTunagem);
            }
            cabine.GetComponent<MeshFilter>().sharedMesh = relevoDaTunagem;
            cabine.GetComponent<MeshRenderer>().sharedMaterial = material;
            return true;
        }
    }

    internal static class CostaTunagemVisual
    {
        // Coordenadas do cubo em unidades locais. Acima do balcão o friso
        // afunda até 3,2 cm na própria caixa, sem borda saliente na calçada.
        internal static (Vector3[] Pontos, Vector2[] Uvs, int[] Indices) Fachada()
        {
            const float baixo = -.5f, alto = .5f, frente = -.5f, fundo = .5f;
            const float beiral = .457f, baseDaTesteira = .285f;
            const int quadros = 22;
            var pontos = new Vector3[quadros * 4];
            var uvs = new Vector2[pontos.Length];
            var indices = new int[quadros * 6];
            int q = 0;

            Face(new(-.5f, alto, fundo), new(.5f, alto, fundo),
                new(.5f, alto, frente), new(-.5f, alto, frente), new(392, 201, 488, 243));
            Face(new(-.5f, baixo, frente), new(.5f, baixo, frente),
                new(.5f, baixo, fundo), new(-.5f, baixo, fundo), new(392, 201, 488, 243));

            // Linha de chapa de extremidade a extremidade, só na altura
            // do letreiro. Mantém o plano do cubo na subida da calçada.
            Frente(baixo, baseDaTesteira, frente, frente);
            Frente(baseDaTesteira, .303f, frente, frente + .010f);
            Frente(.303f, .434f, frente + .010f, frente + .010f);
            Frente(.434f, beiral, frente + .010f, frente);
            Frente(beiral, alto, frente, frente);
            return (pontos, uvs, indices);

            void Frente(float y0, float y1, float z0, float z1)
            {
                // O UV continua no mesmo pixel ao dobrar a chapa.
                float v0 = 222f - (y0 + .5f) * 214f, v1 = 222f - (y1 + .5f) * 214f;
                Face(new(.5f, y0, z0), new(-.5f, y0, z0),
                    new(-.5f, y1, z1), new(.5f, y1, z1), new(8, v1, 360, v0));
                // Fecham os dois lados na própria dobra; não ficam fendas
                // entre a testa recuada e a chapa na vista de quem chega de carro.
                v0 = 180f - (y0 + .5f) * 172f; v1 = 180f - (y1 + .5f) * 172f;
                Face(new(-.5f, y0, z0), new(-.5f, y0, fundo),
                    new(-.5f, y1, fundo), new(-.5f, y1, z1), new(376, v1, 504, v0));
                Face(new(.5f, y0, fundo), new(.5f, y0, z0),
                    new(.5f, y1, z1), new(.5f, y1, fundo), new(376, v1, 504, v0));
                Face(new(-.5f, y0, fundo), new(.5f, y0, fundo),
                    new(.5f, y1, fundo), new(-.5f, y1, fundo), new(376, v1, 504, v0));
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 pixels)
            {
                int j = q * 4, i = q * 6;
                pontos[j] = a; pontos[j + 1] = b; pontos[j + 2] = c; pontos[j + 3] = d;
                float l = pixels.x / 512f, r = pixels.z / 512f;
                float t = 1f - pixels.y / 256f, btm = 1f - pixels.w / 256f;
                // a→b volta da direita para a esquerda no ponto de vista externo.
                uvs[j] = new(r, btm); uvs[j + 1] = new(l, btm);
                uvs[j + 2] = new(l, t); uvs[j + 3] = new(r, t);
                indices[i] = j; indices[i + 1] = j + 1; indices[i + 2] = j + 2;
                indices[i + 3] = j; indices[i + 4] = j + 2; indices[i + 5] = j + 3;
                q++;
            }
        }
    }
}
