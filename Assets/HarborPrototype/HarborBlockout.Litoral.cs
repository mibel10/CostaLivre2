using UnityEngine;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal enum PerfilLitoral { Reto, Afunilado, Copa, Tenda }

        // Volume de revolução, base em y=0, raio unitário. Tampas e gomos
        // independentes: os vincos continuam legíveis com luz rasante.
        private readonly Mesh[] perfisLitoraneos = new Mesh[4];

        internal static Mesh CriarPerfilLitoral(PerfilLitoral perfil)
        {
            const int lados = 10;
            float raio = perfil switch
            {
                PerfilLitoral.Afunilado => .66f,
                PerfilLitoral.Copa => 1.44f,
                PerfilLitoral.Tenda => .14f,
                _ => 1f
            };
            Vector3[] vertices = new Vector3[lados * 10];
            int[] indices = new int[lados * 12];
            Vector3 Raio(int i)
            {
                float t = i % lados * (2f * Mathf.PI / lados);
                return new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t));
            }
            for (int i = 0; i < lados; i++)
            {
                int j = i * 10, k = i * 12;
                Vector3 a = Raio(i), b = Raio(i + 1);
                vertices[j] = vertices[j+5] = a;
                vertices[j+1] = vertices[j+9] = a * raio + Vector3.up;
                vertices[j+2] = vertices[j+8] = b * raio + Vector3.up;
                vertices[j+3] = vertices[j+6] = b;
                vertices[j+4] = Vector3.zero;
                vertices[j+7] = Vector3.up;
                indices[k] = j; indices[k+1] = j+1; indices[k+2] = j+2;
                indices[k+3] = j; indices[k+4] = j+2; indices[k+5] = j+3;
                for (int m = 0; m < 6; m++) indices[k+6+m] = j+4+m;
            }
            var forma = new Mesh { name = "Costa · " + perfil, vertices = vertices, triangles = indices };
            forma.RecalculateNormals();
            return forma;
        }

        private Mesh esmalteDaOrla;

        // Um mesmo par de linhas recortadas para os dois frisos. Conserva
        // a célula e o material dos antigos traços verticais da placa.
        internal void FrisoDeEsmalteDaOrla(Vector3 centro, Color cor)
        {
            if (esmalteDaOrla == null)
            {
                esmalteDaOrla = DesenharEsmalteDaOrla();
                models.Add(esmalteDaOrla);
            }
            modulosUrbanos.Add((centro, esmalteDaOrla,
                Matrix4x4.TRS(centro, Quaternion.Euler(0,90,0), Vector3.one),
                SolidMaterial(cor, Finish.Standard)));
        }

        private static Mesh DesenharEsmalteDaOrla()
        {
            const int segmentos = 8, linha = (segmentos + 1) * 2;
            var pontos = new Vector3[2 * linha];
            var indices = new int[2 * segmentos * 6];
            for (int onda = 0; onda < 2; onda++)
                for (int i = 0; i <= segmentos; i++)
                {
                    float u = (float)i / segmentos;
                    float x = (u - .5f) * .88f, y = Mathf.Sin(u * 2 * Mathf.PI) * .065f + (onda - .5f) * .145f;
                    int a = onda * linha + i * 2;
                    pontos[a] = new(x, y - .024f, 0);
                    pontos[a + 1] = new(x, y + .024f, 0);
                    if (i == segmentos) continue;
                    int b = (onda * segmentos + i) * 6;
                    indices[b] = a; indices[b+1] = a+1; indices[b+2] = a+2;
                    indices[b+3] = a+2; indices[b+4] = a+1; indices[b+5] = a+3;
                }
            var malha = new Mesh { name = "Orla de Calado · esmalte ondulado", vertices = pontos, triangles = indices };
            malha.RecalculateNormals();
            malha.RecalculateBounds();
            return malha;
        }

        // Construção anterior a FinishDecoration: mesmo lote por célula e
        // descarte da cidade. Nenhum GameObject de decoração por gomo ou ripa.
        internal void FusteLitoral(Vector3 baseDoPilar, float raio, float altura, Color cor,
            PerfilLitoral perfil = PerfilLitoral.Reto)
        {
            ref Mesh forma = ref perfisLitoraneos[(int)perfil];
            if (forma == null)
            {
                forma = CriarPerfilLitoral(perfil);
                models.Add(forma);
            }
            modulosUrbanos.Add((baseDoPilar, forma, Matrix4x4.TRS(baseDoPilar, Quaternion.identity,
                new Vector3(raio, altura, raio)), SolidMaterial(cor, Finish.Standard)));
        }

        internal void TravessaLitoral(Vector3 inicio, Vector3 fim, float largura, float espessura, Color cor)
        {
            var eixo = fim - inicio;
            if (eixo.sqrMagnitude < .00001f) return;
            var meio = (fim + inicio) * .5f;
            var cima = eixo.x * eixo.x + eixo.z * eixo.z < .00001f ? Vector3.right : Vector3.up;
            modulosUrbanos.Add((meio, cubeMesh, Matrix4x4.TRS(meio, Quaternion.LookRotation(eixo, cima),
                new Vector3(largura, espessura, eixo.magnitude)), SolidMaterial(cor, Finish.Standard)));
        }
    }
}
