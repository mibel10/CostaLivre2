using System;

namespace CostaLivre
{
    // Usada na importação de um único FBX. As coordenadas são em metros,
    // relativas à cabeça em repouso; não seguem a câmera e não exigem física.
    internal static class CostaEspessuraDaPele
    {
        private static float Suave(float de, float ate, float valor)
        {
            float t = Math.Clamp((valor - de) / (ate - de), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        private static bool PaletaDio(float r, float g, float b) =>
            r is > .34f and < .73f && g is > .056f and < .154f &&
            b is > .024f and < .058f && b > .26f * g;

        private static float Linear(float v) => v <= .04045f ? v / 12.92f :
            (float)Math.Pow((v + .055f) / 1.055f, 2.4);

        internal static float Mascara(float x, float altura, float fundo, float r, float g, float b)
        {
            if (!(float.IsFinite(x) && float.IsFinite(altura) && float.IsFinite(fundo)) ||
                !(PaletaDio(r, g, b) || PaletaDio(Linear(r), Linear(g), Linear(b)))) return 0f;
            x = Math.Abs(x);
            fundo = Math.Abs(fundo);
            float orelha = Suave(.057f, .070f, x) * (1f - Suave(.079f, .087f, x)) *
                Suave(.004f, .030f, altura) * (1f - Suave(.067f, .082f, altura)) *
                (1f - Suave(.057f, .092f, fundo));
            float nariz = (1f - Suave(.006f, .017f, x)) *
                Suave(.007f, .035f, altura) * (1f - Suave(.056f, .068f, altura)) *
                Suave(.087f, .109f, fundo) * (1f - Suave(.128f, .146f, fundo));
            return Math.Max(orelha, .65f * nariz);
        }
    }
}
