using System.Collections.Generic;

namespace CostaLivre
{
    // Planta em metros. A malha, a colisão e as fontes do NavMesh recebem
    // exatamente os mesmos volumes, inclusive nos aparelhos de perfil leve.
    internal static class CostaOrlaPorto
    {
        internal readonly struct Ponto
        {
            internal readonly float X, Z;
            internal Ponto(float x, float z) { X = x; Z = z; }
            internal float Distancia2(float x, float z)
            {
                float dx = x - X, dz = z - Z;
                return dx * dx + dz * dz;
            }
        }

        internal enum Peca { Parede, Teto, Piso, Balcao, Banco, Estante, Pilar }
        internal readonly struct Bloco
        {
            internal readonly Peca Uso;
            internal readonly float X, Y, Z, L, A, P;
            internal Bloco(Peca uso, float x, float y, float z, float largura, float altura, float fundo)
            {
                Uso = uso; X = x; Y = y; Z = z;
                L = largura; A = altura; P = fundo;
            }
        }

        internal sealed class Sala
        {
            internal readonly float X, Z, L, A, P, LarguraPorta, AlturaPorta;
            internal readonly Ponto Sul, Norte;
            internal readonly Bloco[] Volumes;
            internal float Frente => Z - P * .5f;
            internal float Fundo => Z + P * .5f;
            internal bool Dentro(float x, float y, float z, float recuo) =>
                y >= -.18f && y <= .38f && x > X - L * .5f + recuo && x < X + L * .5f - recuo &&
                z > Frente + recuo && z < Fundo - recuo;

            internal Sala(float x, float z, float largura, float altura, float profundidade,
                float sulX, float norteX, float porta, float vao, params Bloco[] moveis)
            {
                X = x; Z = z; L = largura; A = altura; P = profundidade;
                LarguraPorta = porta; AlturaPorta = vao;
                Sul = new(sulX, Frente);
                Norte = new(norteX, Fundo);
                const float e = .20f;
                float esq = X - L * .5f, dir = X + L * .5f;
                var partes = new List<Bloco>(10 + moveis.Length)
                {
                    new(Peca.Piso, X, .018f, Z, L, .036f, P),
                    new(Peca.Teto, X, A - .085f, Z, L, .17f, P),
                    new(Peca.Parede, esq + e * .5f, A * .5f, Z, e, A, P - 2 * e),
                    new(Peca.Parede, dir - e * .5f, A * .5f, Z, e, A, P - 2 * e)
                };
                Abrir(Sul.X, Frente + e * .5f);
                Abrir(Norte.X, Fundo - e * .5f);
                partes.AddRange(moveis);
                Volumes = partes.ToArray();

                void Abrir(float cx, float face)
                {
                    float esquerda = cx - porta * .5f, direita = cx + porta * .5f;
                    partes.Add(new(Peca.Parede, (esq + esquerda) * .5f, A * .5f, face, esquerda - esq, A, e));
                    partes.Add(new(Peca.Parede, (dir + direita) * .5f, A * .5f, face, dir - direita, A, e));
                    partes.Add(new(Peca.Parede, cx, (A + vao) * .5f, face, porta, A - vao, e));
                }
            }
        }

        // Não ampliar as plantas: o terraço, a entrada das missões, o
        // contêiner e a passagem entre a sede e o hospital já têm usuários.
        internal const int GalpaoFrio = 1;
        internal static readonly Sala Camara = new(8.5f, 9f, 10.5f, 5.2f, 8.5f, 10.5f, 6.75f, 2.70f, 2.82f,
            new Bloco(Peca.Balcao, 5.39f, .51f, 7.32f, 3.32f, 1.02f, .85f),
            new Bloco(Peca.Estante, 12.8f, 1.26f, 9.13f, 1.12f, 2.52f, 5.58f),
            new Bloco(Peca.Estante, 4.18f, 1.26f, 10.63f, 1.12f, 2.52f, 3.62f));
        internal static readonly Sala Clube = new(38f, 44.3f, 8f, 3.10f, 3.75f, 38f, 39.76f, 2.18f, 2.18f,
            new Bloco(Peca.Balcao, 35.66f, .496f, 45.49f, 2.42f, .992f, .74f),
            new Bloco(Peca.Banco, 41.40f, .251f, 44.06f, .63f, .502f, 2.02f));
        internal static readonly Bloco[] Parada =
        {
            new(Peca.Teto, 29f, 2.80f, 36.93f, 6.40f, .15f, 2.40f),
            new(Peca.Pilar, 26.04f, 1.38f, 37.95f, .16f, 2.76f, .16f),
            new(Peca.Pilar, 31.96f, 1.38f, 37.95f, .16f, 2.76f, .16f),
            new(Peca.Banco, 29f, .245f, 37.89f, 3.54f, .49f, .47f)
        };

        internal const float FaixaPortoX = 10.85f, FaixaLesteZ = 34.6f, PasseioZ = 36.67f;

        // São 9 ou 11 traços por travessia. Intercale as metades ao montar
        // para registrar duas vezes seguidas a mesma malha no streaming,
        // mas com as manchas afastadas pelo menos cinco posições na rua.
        internal static (int Posicao, int Ordem) TracoDaFaixa(int passo, int meia, int esquina)
            => (passo / 2 + ((passo & 1) == 0 ? -meia : 1), esquina * 2 + passo);

        // Doze carimbos para o zebrado mais longo (onze traços). Cada par
        // usa a mesma malha em sentidos opostos; os dois eixos da esquina
        // também a compartilham. A fase em V vale para a tinta inteira
        // (cor, relevo e resposta), ladrilhável a cada metro, não para atlas.
        internal static (float L, float P, float Giro, float Fase) Carimbo(float largura, float fundo, int ordem)
        {
            int i = ordem % 12;
            if (i < 0) i += 12;
            int quartos = (largura > fundo ? 1 : 0) + (i & 1) * 2 + (i / 2) % 2;
            float giro = (quartos % 4) * 90f;
            if ((quartos & 1) != 0) (largura, fundo) = (fundo, largura);
            return (largura, fundo, giro, (i / 4) * .33f);
        }

        internal static readonly Ponto BalcaoFrio = new(6.27f, 8.62f);
        internal static readonly Ponto Mural = new(35.95f, 44.02f);
        internal static readonly Ponto Abrigo = new(29f, PasseioZ);
        internal static readonly Ponto Feira = new(60.9f, 68.4f);
    }
}
