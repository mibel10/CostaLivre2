using System;

namespace CostaLivre
{
    // Uma malha por lado no catálogo. Mesmo passo angular e mesma origem do
    // contorno do pneu: a borda não pisca no vão entre a calota e a borracha.
    internal static class CostaAroDistante
    {
        internal const int Setores = 16;
        private const int Lados = 9;
        internal const int TriangulosDeLiga = Setores * 4 - 2 * Lados;

        internal static bool Frente(float dy1, float dz1, float dy2, float dz2, bool direita)
        {
            // Componente X da normal não unitária. Exclui a parede cilíndrica.
            float x = dy1 * dz2 - dz1 * dy2;
            return (direita ? x : -x) > .000001f;
        }

        // O fundo escuro ocupa as 18 faces retiradas da liga, no mesmo
        // renderer da borracha. Duas conchas fecham até a roda vista por trás.
        internal static ((float X, float Y, float Z)[] Pontos, int[] Faces) Fundo(
            float esquerda, float direita, float interno)
        {
            if (!(esquerda > -.13f && esquerda < -.11f && direita > .11f && direita < .13f &&
                interno > .19f && interno < .20f)) return default;
            var pontos = new (float X, float Y, float Z)[2 * (Lados + 1)];
            var faces = new int[2 * Lados * 3];
            int k = 0;
            // O apótema deve ultrapassar o raio interno, mesmo entre vértices.
            float raio = interno * 1.10f;
            for (int lado = 0; lado < 2; lado++)
            {
                int centro = lado * (Lados + 1);
                pontos[centro] = (lado == 0 ? -.012f : .012f, 0, 0);
                for (int i = 0; i < Lados; i++)
                {
                    int a = centro + 1 + i, b = centro + 1 + (i + 1) % Lados;
                    double angulo = i * (2.0 * Math.PI / Lados);
                    pontos[a] = (lado == 0 ? esquerda : direita,
                        (float)Math.Sin(angulo) * raio, (float)Math.Cos(angulo) * raio);
                    faces[k++] = centro;
                    faces[k++] = lado == 0 ? a : b;
                    faces[k++] = lado == 0 ? b : a;
                }
            }
            return (pontos, faces);
        }

        internal static ((float X, float Y, float Z)[] Pontos, int[] Faces) Perfil(
            float raio, float face, bool direita)
        {
            if (!(raio > .05f && raio < 1f && Math.Abs(face) < .25f)) return default;
            int n = Setores;
            float sinal = direita ? 1f : -1f;
            var pontos = new (float X, float Y, float Z)[n * 3 + 2];
            var faces = new int[n * 12];
            int k = 0;

            void Triangulo(int a, int b, int c)
            {
                faces[k++] = a;
                faces[k++] = direita ? c : b;
                faces[k++] = direita ? b : c;
            }

            pontos[0] = (face - sinal * raio * .017f, 0f, 0f);
            pontos[2*n + 1] = (face - sinal * raio * .22f, 0f, 0f);
            for (int i = 0; i < n; i++)
            {
                int p = i + 1, q = (i + 1) % n + 1;
                double a = i * 2.0 * Math.PI / n;
                float y = (float)Math.Sin(a) * raio, z = (float)Math.Cos(a) * raio;
                // Oito vincos alternados refletem o giro sem detalhar cada parafuso.
                float sulco = (i & 1) == 0 ? .036f : .166f;
                pontos[p] = (face - sinal * raio * sulco, y * .74f, z * .74f);
                pontos[p+n] = (face, y, z);
                Triangulo(0, p, q);
                Triangulo(p, p+n, q+n);
                Triangulo(p, q+n, q);
                // Arestas internas duplicadas mantêm as normais dos dois lados independentes.
                pontos[p+2*n+1] = pontos[p+n];
                Triangulo(2*n+1, q+2*n+1, p+2*n+1);
            }
            return (pontos, faces);
        }
    }
}
