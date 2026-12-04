using UnityEngine;

namespace CostaLivre
{
    internal static class CostaMarcadorJogador
    {
        internal const int Textura = 48;
        internal static readonly Color32 Contorno = new(15, 23, 28, 255);
        internal static readonly Color32 Miolo = new(245, 250, 226, 255);

        internal static float Tamanho(float escala) => Mathf.Max(17f, 14f / Mathf.Max(.01f, escala));

        internal static float Angulo(Vector3 frente) => Mathf.Atan2(frente.x, frente.z) * Mathf.Rad2Deg;

        internal static Color32 Pixel(int x, int y)
        {
            const int sub = 4;
            int contorno = 0, miolo = 0;
            for (int sy = 0; sy < sub; sy++)
                for (int sx = 0; sx < sub; sx++)
                {
                    float px = (x + (sx + .5f) / sub) / Textura - .5f;
                    float py = (y + (sy + .5f) / sub) / Textura - .5f;
                    if (!Dentro(px, py))
                        continue;
                    contorno++;
                    // Texturas Unity têm v = 1 no topo: essa é a ponta voltada para o norte.
                    if (Dentro(px / .72f, (py + .015f) / .72f))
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
