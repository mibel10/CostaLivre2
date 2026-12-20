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
            internal bool Interditada;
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

        // Centro e raio em metros no plano do mapa. A sinalização de eventos
        // é uma preferência operacional da frota civil, não um colisor.
        internal readonly struct Interdicao : IEquatable<Interdicao>
        {
            internal readonly float X, Z, Raio;
            internal Interdicao(float x, float z, float raio)
            {
                X = Z = Raio = 0f;
                if (!float.IsFinite(x) || !float.IsFinite(z) || !float.IsFinite(raio) || raio <= 0f) return;
                X = x;
                Z = z;
                Raio = Math.Min(raio, 24f);
            }

            internal bool Ativa => Raio > 0f;
            internal bool Perto(float x, float z, float margem = 0f)
            {
                float dx = x - X, dz = z - Z, raio = Raio + margem;
                return Ativa && dx * dx + dz * dz <= raio * raio;
            }
            internal bool Cruza(float ax, float az, float bx, float bz)
            {
                if (!Ativa || X < Math.Min(ax, bx) - Raio || X > Math.Max(ax, bx) + Raio ||
                    Z < Math.Min(az, bz) - Raio || Z > Math.Max(az, bz) + Raio) return false;
                float dx = bx - ax, dz = bz - az, extensao = dx * dx + dz * dz;
                float t = extensao > .001f ? Math.Clamp(((X - ax) * dx + (Z - az) * dz) / extensao, 0f, 1f) : 0f;
                return Perto(ax + dx * t, az + dz * t);
            }
            public bool Equals(Interdicao outra) => X == outra.X && Z == outra.Z && Raio == outra.Raio;
        }

        internal void AtualizarInterdicao(Interdicao area, float[] x, float[] z)
        {
            for (int de = 0; de < Total; de++)
                for (int a = primeira[de]; a != 0; a = ligacoes[a].Proxima)
                {
                    int para = ligacoes[a].Destino;
                    ligacoes[a].Interditada = area.Cruza(x[de], z[de], x[para], z[para]);
                }
        }

        internal bool Interditado(int de, int para)
        {
            int no = Encontrar(de, para);
            return no != 0 && ligacoes[no].Interditada;
        }

        internal int Buscar(int inicio, int fim, int[] rota, int evitarDe = -1, int evitarPara = -1,
            bool respeitarInterdicao = false)
            => BuscarInterno(inicio, fim, null, rota, evitarDe, evitarPara, respeitarInterdicao);

        // Uma única busca por desvio: a saída alcançável de menor custo.
        internal int BuscarSaida(int inicio, bool[] saidas, int[] rota)
            => BuscarInterno(inicio, -1, saidas, rota, -1, -1, true);

        private int BuscarInterno(int inicio, int fim, bool[] saidas, int[] rota,
            int evitarDe, int evitarPara, bool respeitarInterdicao)
        {
            if ((uint)inicio >= Total || rota == null || rota.Length < 2 ||
                (saidas == null ? (uint)fim >= Total || inicio == fim : saidas.Length != Total))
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
                if (u == fim || (saidas != null && u != inicio && saidas[u]))
                {
                    fim = u;
                    break;
                }
                fronteira[melhor] = fronteira[--abertos];

                for (int a = primeira[u]; a != 0; a = ligacoes[a].Proxima)
                {
                    int v = ligacoes[a].Destino;
                    if ((u == evitarDe && v == evitarPara) || (respeitarInterdicao && ligacoes[a].Interditada)) continue;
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
