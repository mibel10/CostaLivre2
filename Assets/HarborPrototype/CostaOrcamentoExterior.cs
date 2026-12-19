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

        // Antecipe 720 ms nas duas câmeras usando movimento medido (não quadros).
        // O mesmo teto de uma única construção serve a P1 e P2.
        internal static float FatorDeAntecipacao(float trecho2, float segundos, bool leve, bool memoria)
        {
            if (memoria || !(segundos >= .04f && segundos <= .4f) ||
                !(trecho2 > 8f * 8f * segundos * segundos && trecho2 <= 80f * 80f * segundos * segundos))
                return 0f; // Caminhada, teleporte, pausa ou amostra inválida.
            return Math.Min(.72f / segundos, (leve ? 12f : 23f) / MathF.Sqrt(trecho2));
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

        // Tempo cooperativo: só despacha a próxima operação entre chamadas da Unity.
        // A primeira tem passagem garantida, mas uma mesclagem individual pode
        // ultrapassar a meta. Não descarte a cabeça da fila quando acabar a fatia.
        internal struct Fatia
        {
            private readonly double inicio, segundos;
            private readonly int limiteFrios;
            private int executados, frios;
            internal Fatia(double inicio, bool leveOuPressao)
            {
                this.inicio = inicio;
                segundos = leveOuPressao ? .0015 : .0025;
                limiteFrios = leveOuPressao ? 1 : 2;
                executados = frios = 0;
            }
            internal bool PodeContinuar(double agora) => executados == 0 ||
                (double.IsFinite(agora) && agora >= inicio && agora - inicio < segundos);
            internal bool PodeMontarFrio => frios < limiteFrios;
            internal void Registrar(bool frio)
            {
                executados++;
                if (frio) frios++;
            }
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
