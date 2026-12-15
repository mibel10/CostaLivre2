using System;
using System.Collections.Generic;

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

        // Uma peça por quadro; a câmera invalida a fila em 0,16 s. Monte
        // o heap em O(n) e só ordene o prefixo que realmente será consumido.
        internal static void Preparar<T>(List<T> fila, Comparison<T> comparar)
        {
            for (int i = fila.Count / 2 - 1; i >= 0; i--)
                Descer(fila, comparar, i, fila[i]);
        }

        internal static T Retirar<T>(List<T> fila, Comparison<T> comparar)
        {
            T primeiro = fila[0];
            int fim = fila.Count - 1;
            T ultimo = fila[fim];
            fila.RemoveAt(fim);
            if (fim > 0) Descer(fila, comparar, 0, ultimo);
            return primeiro;
        }

        private static void Descer<T>(List<T> fila, Comparison<T> comparar, int pai, T item)
        {
            int n = fila.Count;
            while (pai < n / 2)
            {
                int filho = pai * 2 + 1;
                if (filho + 1 < n && comparar(fila[filho + 1], fila[filho]) < 0) ++filho;
                if (comparar(item, fila[filho]) <= 0) break;
                fila[pai] = fila[filho];
                pai = filho;
            }
            fila[pai] = item;
        }

        internal static bool PodeMontar(long bytes, long saldo, bool perto, bool estrito)
            => bytes <= saldo || perto && !estrito;

        internal static long Limite(bool plataformaLeve, int pressao, bool pocaMemoria)
        {
            int nivel = Math.Min(4, Math.Max(0, pressao));
            int mib = plataformaLeve ? 84 - 10 * nivel : 224 - 22 * nivel;
            if (pocaMemoria) mib = Math.Max(plataformaLeve ? 26 : 64, mib / 2);
            return mib * 1048576L;
        }
    }
}
