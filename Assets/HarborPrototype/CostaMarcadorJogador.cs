using UnityEngine;

namespace CostaLivre
{
    internal static class CostaMarcadorJogador
    {
        internal const int Textura = 32;
        internal const int LadoAtlas = 8;
        internal const int Quadros = LadoAtlas * LadoAtlas;
        internal static readonly Color32 Contorno = new(15, 23, 28, 255);
        internal static readonly Color32 Miolo = new(245, 250, 226, 255);

        internal static float Tamanho(float escala) => Mathf.Max(19f, 16f / Mathf.Max(.01f, escala));

        internal static int Quadro(float angulo) =>
            !float.IsNaN(angulo) && !float.IsInfinity(angulo)
                ? Mathf.RoundToInt(Mathf.Repeat(angulo, 360f) * Quadros / 360f) % Quadros : 0;

        internal static Rect Recorte(float angulo)
        {
            int quadro = Quadro(angulo);
            // Sample up to the centre of the last pixel, never the neighbouring tile.
            float pixel = 1f / (Textura * LadoAtlas);
            return new Rect((quadro % LadoAtlas * Textura + .5f) * pixel,
                (quadro / LadoAtlas * Textura + .5f) * pixel,
                (Textura - 1) * pixel, (Textura - 1) * pixel);
        }

        internal static float Angulo(Vector3 frente, float ultimo = 0f)
        {
            float plano = frente.x * frente.x + frente.z * frente.z;
            // Ignora um eixo quase vertical (mergulho, impacto ou animação de queda).
            return plano > .0025f && !float.IsInfinity(plano)
                ? Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg : ultimo;
        }

        internal static (Vector2 Ponta, Vector2 Esquerda, Vector2 Direita, float Opacidade)
            DirecaoDaCamera(float camera, float jogador, float tamanhoSeta)
        {
            // Na projeção norte para cima, o eixo Z positivo sobe na GUI.
            float theta = camera * Mathf.Deg2Rad;
            var frente = new Vector2(Mathf.Sin(theta), -Mathf.Cos(theta));
            var lado = new Vector2(-frente.y, frente.x);
            float raio = Mathf.Clamp(tamanhoSeta * .78f, 13f, 18f);
            float opacidade = Mathf.SmoothStep(0f, .82f, Mathf.InverseLerp(8f, 27f,
                Mathf.Abs(Mathf.DeltaAngle(jogador, camera))));
            Vector2 baseDoSinal = frente * (raio - 4.5f);
            return (frente * raio, baseDoSinal - lado * 4.2f, baseDoSinal + lado * 4.2f, opacidade);
        }

        internal static Color32 Pixel(int x, int y, float seno = 0f, float cosseno = 1f)
        {
            const int sub = 3;
            int contorno = 0, miolo = 0;
            for (int sy = 0; sy < sub; sy++)
                for (int sx = 0; sx < sub; sx++)
                {
                    float px = (x + (sx + .5f) / sub) / Textura - .5f;
                    float py = (y + (sy + .5f) / sub) / Textura - .5f;
                    // In texture space Y points up. Inverse rotation samples a
                    // clockwise screen heading without rotating the IMGUI matrix.
                    float u = px * cosseno - py * seno;
                    float v = px * seno + py * cosseno;
                    if (!Dentro(u, v))
                        continue;
                    contorno++;
                    // Texturas Unity têm v = 1 no topo: essa é a ponta voltada para o norte.
                    if (Dentro(u / .71f, (v + .01f) / .71f))
                        miolo++;
                }
            Color32 cor = Color32.Lerp(Contorno, Miolo, contorno > 0 ? miolo / (float)contorno : 0f);
            cor.a = (byte)Mathf.RoundToInt(contorno * (255f / (sub * sub)));
            return cor;
        }

        private static bool Dentro(float x, float y)
        {
            float lado = Mathf.Abs(x);
            return y <= .44f && lado <= (.44f - y) * .46f && y >= -.16f - lado * .48f;
        }
    }
}
