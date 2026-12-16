using System;

namespace CostaLivre
{
    // Norte = +Z, leste = +X, ângulos positivos no sentido horário.
    // A GUI cresce para baixo; a textura do atlas cresce para cima.
    internal static class CostaRumo
    {
        internal static float Angulo(float x, float z, float ultimo = 0f)
        {
            float d = x * x + z * z;
            if (d > .0025f && float.IsFinite(d))
                return AnguloValido(x, z);
            return float.IsFinite(ultimo) ? ultimo : 0f;
        }

        private static float AnguloValido(float x, float z) => (float)(Math.Atan2(x, z) * (180.0 / Math.PI));

        internal static int Indice(float graus, int divisores)
        {
            if (!float.IsFinite(graus)) return 0;
            float g = graus % 360f;
            if (g < 0) g += 360f;
            return (int)Math.Round(g * divisores / 360f) % divisores;
        }

        internal static (float U, float V, float Lado) Recorte(int quadro, int grade, int textura)
        {
            float pixel = 1f / (grade * textura);
            return ((quadro % grade * textura + .5f) * pixel,
                (quadro / grade * textura + .5f) * pixel, (textura - 1) * pixel);
        }

        // A bússola é angular. Projetar os pontos pela lente da câmera e
        // desenhar os cardeais em graus deslocava o mesmo rumo em telas largas.
        internal static bool Projetar(float dx, float dz, float olhar, float meioCampo, bool destino,
            out float fracao)
        {
            fracao = 0;
            float d = dx * dx + dz * dz;
            if (!float.IsFinite(d) || d < 4f || !destino && d > 155f * 155f ||
                !(meioCampo > 0f) || !float.IsFinite(olhar)) return false;
            // A norma já é finita e >= 4; não repetir o teste por ponto da bússola.
            float delta = (AnguloValido(dx, dz) - olhar) % 360f;
            if (delta > 180f) delta -= 360f;
            if (delta <= -180f) delta += 360f;
            if (!destino && Math.Abs(delta) > meioCampo) return false;
            fracao = Math.Clamp(delta / meioCampo, -1f, 1f);
            return true;
        }

        internal static (float X, float Y, float Rumo, bool Fora) Localizar(float x, float y,
            float largura, float altura, float rumo, float raio)
        {
            float margem = Math.Min(Math.Min(largura, altura) * .4f, raio + 3f);
            bool fora = x < 0 || x > largura || y < 0 || y > altura;
            float cx = largura * .5f, cy = altura * .5f;
            var p = CostaRadar.Borda(x, y, cx, cy, largura, altura, margem);
            // Dentro do quadro, preservar o rumo físico; fora dele indicar
            // onde está o jogador, sem simular que ele parou na borda.
            return (p.X, p.Y, fora ? Angulo(x - cx, cy - y, rumo) : rumo, fora);
        }

        // Mesma rotação inversa para a ponta sólida do corpo e o chevron
        // aberto da câmera. O atlas é preparado uma vez, não gira GUI.matrix.
        internal static (float Cobertura, float Interior) Amostra(int x, int y, int tamanho, float seno,
            float cosseno, bool camera)
        {
            const int sub = 3;
            int contorno = 0, miolo = 0;
            for (int sy = 0; sy < sub; sy++)
                for (int sx = 0; sx < sub; sx++)
                {
                    float px = (x + (sx + .5f) / sub) / tamanho - .5f;
                    float py = (y + (sy + .5f) / sub) / tamanho - .5f;
                    float u = Math.Abs(px * cosseno - py * seno);
                    float v = px * seno + py * cosseno;
                    if (camera)
                    {
                        float faixa = v + u * .78f;
                        if (u > .18f || faixa < .315f || faixa > .475f) continue;
                        contorno++;
                        if (u <= .15f && faixa >= .355f && faixa <= .44f) miolo++;
                    }
                    else if (Dentro(u, v))
                    {
                        contorno++;
                        if (Dentro(u / .73f, (v + .01f) / .73f)) miolo++;
                    }
                }
            return (contorno / (float)(sub * sub), contorno > 0 ? miolo / (float)contorno : 0f);
        }

        private static bool Dentro(float lado, float y) =>
            y <= .46f && lado <= (.46f - y) * .46f && y >= -.16f - lado * .48f;
    }
}
