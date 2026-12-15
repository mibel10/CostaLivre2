using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        // As peças são autoria local: uma curva de arco, uma empena e uma
        // faixa de mosaico por mundo. Geometria e materiais entram nas células
        // existentes; "models" é a lista liberada junto com HarborBlockout.
        private Mesh arcadaDoCentro, frontaoDasVilas, mosaicoDasPracas;

        private void ModuloDeSantaLuz(Mesh malha, Vector3 centro, Vector3 escala, Color tinta, float giro = 0)
        {
            modulosUrbanos.Add((centro, malha, Matrix4x4.TRS(centro, Quaternion.Euler(0,giro,0), escala),
                SolidMaterial(tinta, Finish.Standard)));
        }

        internal void ArcoDeSantaLuz(Vector3 centro, float largura, Color cor)
        {
            if (arcadaDoCentro == null)
            {
                arcadaDoCentro = CostaMesh.Loft("Santa Luz · arco abatido",
                    new(-.5f,.12f,0,.52f),new(-.47f,.12f,.17f,.52f),new(-.37f,.12f,.29f,.52f),
                    new(-.21f,.12f,.39f,.52f),new(0,.12f,.43f,.52f),new(.21f,.12f,.39f,.52f),
                    new(.37f,.12f,.29f,.52f),new(.47f,.12f,.17f,.52f),new(.5f,.12f,0,.52f));
                models.Add(arcadaDoCentro);
            }
            ModuloDeSantaLuz(arcadaDoCentro,centro,new(1,1,largura),cor,90);
        }

        internal void EmpenaDaVila(Vector3 centro, float fundo, float altura, Color cor)
        {
            if (frontaoDasVilas == null)
            {
                frontaoDasVilas = CostaMesh.Loft("Santa Luz · oitão da varanda",
                    new(-.5f,.072f,0,.035f),new(0,.072f,0,1),new(.5f,.072f,0,.035f));
                models.Add(frontaoDasVilas);
            }
            ModuloDeSantaLuz(frontaoDasVilas,centro,new(1,altura,fundo),cor);
        }

        internal void OndaDePedra(Vector3 posicao, float largura, Color cor, bool volta)
        {
            if (mosaicoDasPracas == null)
            {
                // Quatro ondas contínuas. O sentido dos índices deixa a face
                // visível de cima, mesmo sob backface culling no Android.
                const int passos = 48;
                var v = new Vector3[(passos + 1) * 2];
                var t = new int[passos * 6];
                for (int i=0; i<=passos; i++)
                {
                    float u = (float)i/passos;
                    float z = Mathf.Sin(u * 8 * Mathf.PI) * .155f;
                    int a = i*2, b = i*6;
                    v[a] = new(u-.5f,0,z-.083f);
                    v[a+1] = new(u-.5f,0,z+.083f);
                    if (i == passos) continue;
                    t[b] = a; t[b+1] = a+1; t[b+2] = a+2;
                    t[b+3] = a+2; t[b+4] = a+1; t[b+5] = a+3;
                }
                mosaicoDasPracas = new Mesh { name = "Santa Luz · maré de pedra", vertices = v, triangles = t };
                mosaicoDasPracas.RecalculateNormals();
                mosaicoDasPracas.RecalculateBounds();
                models.Add(mosaicoDasPracas);
            }
            ModuloDeSantaLuz(mosaicoDasPracas,posicao,new(largura,1,1),cor,volta ? 180 : 0);
        }
    }
}
