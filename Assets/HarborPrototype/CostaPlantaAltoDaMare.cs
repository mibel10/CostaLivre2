using System;

namespace CostaLivre
{
    // Todas as medidas são de um bairro ficcional. As referências públicas
    // orientam a ocupação da encosta, não endereços ou imóveis particulares.
    internal static class CostaPlantaAltoDaMare
    {
        internal const float Oeste = -141f, Leste = -52f, Norte = -60f, Sul = -75.2f;
        internal const float VielaOeste = -119f, VielaLeste = -75f, MeiaViela = 2f;
        internal const float Subida = 3.45f, MiranteX = -96f, MiranteZ = -70.8f;
        internal const float MiranteY = 7.25f;
        internal const int TotalFaixas = 2;
        private static readonly float[] Eixos =
            { -137.8f, -133.65f, -129.4f, -125.15f, -114.15f, -109.2f, -104.65f, -100.15f, -95.7f,
              -91.25f, -86.85f, -82.55f, -70.55f, -66.35f, -62.2f, -58.05f, -54.1f };
        internal static int CasasPorFaixa => Eixos.Length;

        internal static (float frente, float fundo, float baseY, float topo) Faixa(int i) =>
            i == 0 ? (Norte, -67.5f, 4.20f, 5.55f) : (-67.5f, Sul, 5.55f, MiranteY);

        internal static bool NoAlto(float x, float y, float z) =>
            x >= Oeste && x <= Leste && z >= Sul && z <= Norte && y >= 3.9f && y <= 23f;

        internal static (float x, float z, float largura, float fundo, int pavimentos) Casa(int faixa, int i)
        {
            float x = Eixos[i];
            if (faixa > 0 && x >= -105f && x <= -87f) return default; // praça e mirante
            float z = Faixa(faixa).frente - (6.07f + i % 3 * .105f);
            return (x, z, 3.25f + (i * 13 % 5) * .12f, 2.10f + (i % 3) * .075f,
                1 + ((i * 31 + faixa * 11) % 10 < 7 ? 1 : 0) + ((i + faixa * 3) % 7 == 0 ? 1 : 0));
        }
    }
}
