using static CostaLivre.CostaOrlaPorto;

namespace CostaLivre
{
    // Rotinas locais da Linha 02. Não há identidades, snapshots, slots ou
    // relógios novos; o jogo em rede mantém a agenda e os circuitos publicados.
    internal static class CostaVidaDaOrla
    {
        internal static bool Morador(int id) => id is 2 or 8 or 11 or 14;
        internal static bool Noturno(int id) => id is 8 or 14;

        internal static bool Destino(int id, CostaCitizenGoal meta, float x, float z, out Ponto local)
        {
            local = default;
            if (!Morador(id)) return false;
            switch (meta)
            {
                case CostaCitizenGoal.Work:
                    local = id switch
                    {
                        2 => new(9.55f,10.42f), 8 => new(38.47f,44.99f),
                        11 => new(PasseioLesteX,57.20f), _ => new(10.67f,7.17f)
                    };
                    return true;
                case CostaCitizenGoal.Leisure:
                    local = id switch
                    {
                        2 => new(30.58f,36.90f), 8 => new(7.83f,9.65f),
                        11 => new(8.25f,15.8f), _ => new(37.42f,44.08f)
                    };
                    return true;
                case CostaCitizenGoal.Shelter:
                    // Se estiver longe da orla, vale o abrigo original perto de casa.
                    if (x < -2f || x > 75f || z < -6f || z > 78f) return false;
                    int vaga = id switch { 2 => 0, 8 => 1, 11 => 2, _ => 3 };
                    local = z < 24.5f && x < 22f ? new(8f + vaga * 1.08f,11.4f) :
                        x < 33f ? new(Abrigo.X + (vaga - 1.5f) * 1.3f, Abrigo.Z) :
                        new(37.51f + (vaga % 2)*.98f,43.67f + (vaga / 2)*1.16f);
                    return true;
                default: return false;
            }
        }

        // Os quatro vértices ficam no fim da lista de circuitos locais. A volta
        // anti-horária passa a oeste da praça do show, nunca por cima do palco
        // (x = 19). Todas as pistas conservam a mão direita.
        internal static readonly Ponto[] Volta =
        {
            new(15.75f,26.75f), new(69.25f,26.75f), new(69.25f,78.25f), new(15.75f,78.25f)
        };

        internal const int IndiceSinal = 3;
        internal const float PasseioLesteX = 59.98f; // entre os quiosques e os postes em x=61,20
        internal const float CruzX = 18f, CruzZ = 29f;

        // A distância vem do vértice da curva, não do centro da interseção.
        // Manter a frente da Kombi antes da pintura inclusive girando à esquerda.
        internal static float LinhaDeRetencao(float alvoX, float alvoZ, float rumoX, float rumoZ)
        {
            if (System.Math.Abs(rumoZ) >= System.Math.Abs(rumoX))
                return rumoZ < 0 ? FaixaLesteZ + 4.75f - alvoZ : alvoZ - (CruzZ - 8.9f);
            return rumoX > 0 ? alvoX - (FaixaPortoX - 4.75f) : CruzX + 8.9f - alvoX;
        }

        // Fase local em segundos. Os outros três sinais já usam o mesmo ciclo.
        internal static int CorSolo(float fase, bool lesteOeste)
        {
            fase -= lesteOeste ? 20f : 0f;
            return fase < 0f || fase >= 17f ? 0 : fase < 14f ? 2 : 1;
        }

        // Todos vermelhos de 37 a 60: reserva de dez segundos a quem já entrou.
        internal static bool IniciarTravessia(float fase) => fase >= 39f && fase < 50f;

        internal static bool EntrandoNaFaixa(float antes, float depois, float lado) =>
            System.Math.Abs(lado) >= 4.8f && System.Math.Abs(lado) <= 8.9f &&
            System.Math.Abs(antes) >= 5.15f && System.Math.Abs(depois) < 5.15f;

        // Caminho em etapas para não aceitar a diagonal mais curta da malha
        // entre os quatro cantos do cruzamento. Cada perna ainda exige NavMesh
        // completo, piso real, teste de cápsula e passagem livre no sinal.
        internal struct Caminhada
        {
            private int indice, ultimo, rumo;
            internal bool Ativa => rumo != 0;
            internal Ponto Proximo
            {
                get
                {
                    float lateral = rumo * .45f;
                    return indice switch
                    {
                        -1 => new(Camara.Norte.X + lateral,11.94f),
                        0 => new(Camara.Norte.X + lateral,14.38f),
                        1 => new(FaixaPortoX + lateral,23.26f),
                        2 => new(FaixaPortoX + lateral,FaixaLesteZ - lateral),
                        3 => new(23.97f,FaixaLesteZ - lateral),
                        4 => new(25.74f,PasseioZ - .12f - lateral),
                        5 => new(37.96f,PasseioZ - .12f - lateral),
                        6 => new(PasseioLesteX + lateral,PasseioZ - .12f - lateral),
                        _ => new(PasseioLesteX + lateral,47.86f)
                    };
                }
            }

            internal void Avancar()
            {
                if (indice == ultimo) rumo = 0;
                else indice += rumo;
            }

            internal static Caminhada Iniciar(float x, float z, float destinoX, float destinoZ)
            {
                static int Setor(float px, float pz)
                {
                    if (px >= 2f && px <= 16f && pz >= 3f && pz <= 24.1f)
                        return pz < 13.25f ? -1 : pz < 15f ? 0 : 1;
                    // A malha leva o morador até a esquina do lado do seu bairro.
                    if (px < 13f && pz >= 33.5f) return 2;
                    if (px >= 13f && px < 24f && pz >= 33.5f && pz <= 39f) return 3;
                    if (px < 24f || px > 63f || pz < 33.5f || pz > 71f) return -2;
                    return px < 33f ? 4 : px < 58f ? 5 : pz < 47f ? 6 : 7;
                }
                int de = Setor(x,z), ate = Setor(destinoX,destinoZ);
                if (de < -1 || ate < -1 || de == ate)
                    return default;
                return new Caminhada { indice = de, ultimo = ate, rumo = ate > de ? 1 : -1 };
            }
        }
    }
}
