using System;

namespace CostaLivre.Editor
{
    // Coordenadas em metros, origem entre os olhos do rig de controle.
    // Os três FBX têm o mesmo esqueleto, mas a posição dos lábios, pálpebras
    // e sobrancelhas na malha não é a mesma. Nenhum índice de vértice é fixo.
    internal static class CostaFormaFacial
    {
        internal enum Perfil { Walker, Calado, Dio }

        private static float Rampa(float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        internal static (float x, float y, float z) Deslocar(Perfil perfil, string canal, float x, float y, float z)
        {
            float lado = Math.Abs(x);
            if (lado >= .068f || y < -.119f || y > .083f || z <= -.022f) return default;
            float face = Rampa((z + .022f) / .030f) * Rampa((.068f - lado) / .023f);
            bool calado = perfil == Perfil.Calado;
            float labio = y + (calado ? .0385f : perfil == Perfil.Dio ? .062f : .069f);
            float olho = y - (calado ? .042f : 0f);
            float boca = face * Rampa((.042f - lado) / .021f);
            if (canal == CostaCanaisDoRosto.Fala)
            {
                // Pivô inferior no queixo e zona morta no nariz. Não é uma
                // escala global da cabeça; a ponta dos lábios abre primeiro.
                float peso = boca * Rampa((.0045f - labio) / .009f) * Rampa((labio + .050f) / .025f);
                return (-x * peso * .038f, -.0075f * peso, -.0017f * peso);
            }

            if (canal == CostaCanaisDoRosto.Palpebras)
            {
                float fenda = face * Rampa((lado - .006f) / .011f) * Rampa((.020f - Math.Abs(olho)) / .012f);
                return (0f, -.77f * olho * fenda, 0f);
            }

            float canto = boca * Rampa((.018f - Math.Abs(labio)) / .014f) * Rampa(lado / .022f);
            float arco = face * Rampa((.015f - Math.Abs(olho - .021f)) / .011f) * Rampa((lado - .005f) / .010f);
            if (canal == CostaCanaisDoRosto.Acolher)
                return (x * .073f * canto, .0047f * canto + .0027f * arco, .0007f * canto);
            if (canal == CostaCanaisDoRosto.Tensao)
            {
                // A malha colorida tem triângulos muito estreitos sob os
                // lábios. Espalhar a contração pela bochecha, sem puxar a
                // linha central da boca nem colapsar o contorno do queixo.
                if (perfil == Perfil.Dio)
                    canto = face * Rampa((.031f - Math.Abs(labio)) / .024f) * Rampa(lado / .044f) * .65f;
                float centro = arco * Rampa((.047f - lado) / .031f);
                return (-x * .043f * centro, -.0034f * canto - .0037f * centro + .0009f * arco, -.0005f * canto);
            }
            return default;
        }
    }
}
