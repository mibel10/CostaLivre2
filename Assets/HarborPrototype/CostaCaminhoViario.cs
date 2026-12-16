using System;

namespace CostaLivre
{
    // Grafo dirigido; uma única área de trabalho por simulação, sem alocações
    // na busca ou prioridades instáveis entre arestas de mesmo peso.
    internal sealed class CostaCaminhoViario
    {
        private struct Ligacao
        {
            internal int Destino, Proxima;
            internal float Metros;
        }

        // A malha tem poucas saídas por cruzamento. Índice zero encerra a lista.
        private readonly int[] primeira;
        private Ligacao[] ligacoes;
        private int quantidade;
        private readonly float[] dist;
        private readonly int[] anterior, fronteira;

        internal CostaCaminhoViario(int total)
        {
            primeira = new int[total];
            ligacoes = new Ligacao[2 * total + 1];
            dist = new float[total];
            anterior = new int[total];
            fronteira = new int[total];
        }

        internal int Total => dist.Length;

        private int Encontrar(int de, int para)
        {
            for (int a = primeira[de]; a != 0; a = ligacoes[a].Proxima)
                if (ligacoes[a].Destino == para) return a;
            return 0;
        }

        internal void Ligar(int de, int para, float metros)
        {
            if (de == para || (uint)de >= Total || (uint)para >= Total || !float.IsFinite(metros) || metros <= 0f)
                return;
            int a = Encontrar(de, para);
            if (a == 0)
            {
                // Crescer só ao montar o mapa, nunca durante o percurso.
                if (quantidade + 1 == ligacoes.Length)
                    Array.Resize(ref ligacoes, ligacoes.Length * 2);
                a = ++quantidade;
                ligacoes[a].Destino = para;
                ligacoes[a].Proxima = primeira[de];
                primeira[de] = a;
            }
            ligacoes[a].Metros = metros;
        }

        internal bool Ligado(int de, int para) => Encontrar(de, para) != 0;

        internal int Buscar(int inicio, int fim, int[] rota, int evitarDe = -1, int evitarPara = -1)
        {
            if ((uint)inicio >= Total || (uint)fim >= Total || rota == null || rota.Length < 2 || inicio == fim)
                return 0;
            for (int i = 0; i < Total; i++)
            {
                dist[i] = float.PositiveInfinity;
                anterior[i] = -1;
            }
            dist[inicio] = 0f;
            fronteira[0] = inicio;
            int abertos = 1;
            while (abertos > 0)
            {
                // Mesmo desempate da varredura completa: menor índice vence.
                int melhor = 0;
                int u = fronteira[0];
                for (int i = 1; i < abertos; i++)
                {
                    int outro = fronteira[i];
                    if (dist[outro] < dist[u] || (dist[outro] == dist[u] && outro < u))
                    {
                        melhor = i;
                        u = outro;
                    }
                }
                if (u == fim) break;
                fronteira[melhor] = fronteira[--abertos];

                for (int a = primeira[u]; a != 0; a = ligacoes[a].Proxima)
                {
                    int v = ligacoes[a].Destino;
                    if (u == evitarDe && v == evitarPara) continue;
                    float d = dist[u] + ligacoes[a].Metros;
                    if (d >= dist[v]) continue;
                    // Pesos positivos: um nó retirado nunca melhora. O primeiro
                    // custo finito o enfileira uma única vez, mesmo em ciclos.
                    if (float.IsPositiveInfinity(dist[v])) fronteira[abertos++] = v;
                    dist[v] = d;
                    anterior[v] = u;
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
