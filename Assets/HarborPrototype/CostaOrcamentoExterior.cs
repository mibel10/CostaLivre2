using System;

namespace CostaLivre
{
    internal static class CostaOrcamentoExterior
    {
        // Distância no plano da rua. Projete o trecho que será percorrido sem
        // fazer um prédio distante furar a fila de uma peça debaixo dos pés.
        internal static float Prioridade(float x, float z, float avancarX, float avancarZ)
        {
            float atual = x*x + z*z;
            if (atual <= 8f * 8f) return atual;
            float futuroX = x - avancarX, futuroZ = z - avancarZ;
            float previsto = futuroX*futuroX + futuroZ*futuroZ;
            return Math.Min(atual, Math.Max(8f * 8f, .32f*atual + .68f*previsto));
        }

        internal static long Limite(bool plataformaLeve, int pressao, bool pocaMemoria)
        {
            int nivel = Math.Min(4, Math.Max(0, pressao));
            int mib = plataformaLeve ? 84 - 10 * nivel : 224 - 22 * nivel;
            if (pocaMemoria) mib = Math.Max(plataformaLeve ? 26 : 64, mib / 2);
            return mib * 1048576L;
        }
    }
}
