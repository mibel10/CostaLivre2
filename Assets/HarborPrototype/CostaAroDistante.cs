using System;

namespace CostaLivre
{
    // Uma malha por lado no catálogo. Mesmo passo angular e mesma origem do
    // contorno do pneu: a borda não pisca no vão entre a calota e a borracha.
    internal static class CostaAroDistante
    {
        internal const int Setores = 16;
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
