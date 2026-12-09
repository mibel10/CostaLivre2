using System;

namespace CostaLivre
{
    // Grafo dirigido; uma única área de trabalho por simulação, sem alocações
    // na busca ou prioridades instáveis entre arestas de mesmo peso.
    internal sealed class CostaCaminhoViario
    {
        private readonly float[,] custo;
        private readonly float[] dist;
        private readonly int[] anterior;
        private readonly bool[] fechado;

        internal CostaCaminhoViario(int total)
        {
            custo = new float[total, total];
            dist = new float[total];
            anterior = new int[total];
            fechado = new bool[total];
        }

        internal int Total => dist.Length;

        internal void Ligar(int de, int para, float metros)
        {
            if (de == para || (uint)de >= Total || (uint)para >= Total || !float.IsFinite(metros) || metros <= 0f)
                return;
            custo[de, para] = metros;
        }

        internal bool Ligado(int de, int para) => custo[de, para] > 0f;

        internal int Buscar(int inicio, int fim, int[] rota, int evitarDe = -1, int evitarPara = -1)
        {
            if ((uint)inicio >= Total || (uint)fim >= Total || rota == null || rota.Length < 2 || inicio == fim)
                return 0;
            for (int i = 0; i < Total; i++)
            {
                dist[i] = float.PositiveInfinity;
                anterior[i] = -1;
                fechado[i] = false;
            }
            dist[inicio] = 0f;
            for (int repeticao = 0; repeticao < Total; repeticao++)
            {
                int u = -1;
                float menor = float.PositiveInfinity;
                for (int i = 0; i < Total; i++)
                    if (!fechado[i] && dist[i] < menor)
                    {
                        u = i;
                        menor = dist[i];
                    }
                if (u < 0 || u == fim) break;
                fechado[u] = true;

                for (int v = 0; v < Total; v++)
                {
                    float w = custo[u, v];
                    if (w <= 0f || fechado[v] || u == evitarDe && v == evitarPara) continue;
                    float d = menor + w;
                    if (d < dist[v])
                    {
                        dist[v] = d;
                        anterior[v] = u;
                    }
                }
            }

            int n = 0;
            for (int id = fim; id >= 0 && n < rota.Length; id = anterior[id])
            {
                rota[n++] = id;
                if (id != inicio) continue;
                Array.Reverse(rota, 0, n);
                return n;
            }
            return 0;
        }
    }
}
