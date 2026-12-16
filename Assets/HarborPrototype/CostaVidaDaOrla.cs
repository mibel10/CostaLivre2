using static CostaLivre.CostaOrlaPorto;

namespace CostaLivre
{
    // Rotinas locais da Linha 02. Não há identidades, snapshots, slots ou
    // relógios novos; o jogo em rede mantém a agenda e os circuitos publicados.
    internal static class CostaVidaDaOrla
    {
        internal static float AbrirSom(float atual, float distancia2, float hora, bool livre, float delta)
        {
            if (!livre || !(distancia2 >= 0f && distancia2 < 18f * 18f)) return 0f;
            float alvo = hora >= 18.8f || hora < 1.5f
                ? .42f * System.Math.Clamp((324f - distancia2) / 288f, 0f, 1f) : 0f;
            float passo = System.Math.Clamp(delta, 0f, .1f) * .76f;
            return atual < alvo ? System.Math.Min(alvo, atual + passo) : System.Math.Max(alvo, atual - passo);
        }

        // Trecho reto entre a travessia da Linha 02 e a esquina dos quiosques.
        internal static bool NaRua(float x, float y, float z) =>
            x >= 24f && x <= 62f && y >= -.45f && y <= 2.2f && z >= 24.1f && z <= 34f;

        internal static Ponto Recuo(float x, float z, float impactoX)
        {
            // Não atravessar a pista para chegar ao passeio do outro lado.
            float lado = x >= impactoX ? 1f : -1f;
            float calcada = z < CruzZ ? 23.5f : PasseioZ;
            float limite = lado > 0f ? System.Math.Max(x,59.9f) : System.Math.Min(x,25.8f);
            return new(lado > 0f ? System.Math.Min(x + 2.15f, limite) :
                System.Math.Max(x - 2.15f, limite), calcada);
        }

        // Deslocamento gradual dentro da própria faixa. O impacto determina
        // o lado, não concede passagem: a sonda de tráfego e a varredura da
        // carroceria continuam podendo vetar cada passo.
        internal struct Incidente
        {
            private double termina, novoAviso;
            private Ponto impacto;
            internal bool Registrar(float x, float y, float z, double agora)
            {
                if (!NaRua(x,y,z) || !double.IsFinite(agora) || agora < novoAviso) return false;
                impacto = new(x,z);
                termina = agora + 7d;
                novoAviso = agora + 8d;
                return true;
            }

            internal bool Proximo(float x, float z, double agora) => agora < termina &&
                impacto.X - x >= -5f && impacto.X - x <= 16f && z >= 24.4f && z <= 29f;

            internal bool Manobra(float x, float z, float meiaLargura, double agora, out float correcao)
            {
                correcao = 0f;
                if (!Proximo(x,z,agora) || x < 25f || x > 61f ||
                    System.Math.Abs(impacto.Z - Volta[0].Z) > 2.8f) return false;
                float margem = System.Math.Clamp(2.25f - meiaLargura - .24f, 0f, 1.05f);
                float peso = System.Math.Clamp((16f - (impacto.X - x)) / 7f, 0f, 1f);
                correcao = (impacto.Z >= Volta[0].Z ? margem : -margem) * peso;
                return true;
            }

            internal bool Contornou(float antesX, float x, float z, double agora, out Ponto lugar)
            {
                lugar = impacto;
                return agora < termina && antesX < impacto.X && x >= impacto.X &&
                    (impacto.Z >= Volta[0].Z ? Volta[0].Z - z : z - Volta[0].Z) >= .42f;
            }
        }

        internal static bool Morador(int id) => id is 2 or 8 or 11 or 14;
        internal static bool Noturno(int id) => id is 8 or 14;

        internal enum Cena { Rotina, Pesca, Cooper, Quiosques, Boteco }
        // O píer termina em z=20,50 e o parapeito em x=24,875.
        // Lançar na diagonal para a água, não diretamente sobre o tablado.
        internal const float RumoDaPesca = 59f, ComprimentoDaVara = 2.64f;
        internal static readonly Ponto Pesqueiro = new(23.36f,20.05f);
        internal static bool SaidaDoTrabalho(float hora) => hora >= 16.35f && hora < 18.8f;

        // Usa quatro cadastros da Linha 02, nunca cria figurantes. A agenda
        // ampliada é só do passeio solo. Chuva e perigo têm a última palavra.
        internal static Cena Agenda(int id, float hora, ref CostaCompromisso turno)
        {
            if (!Morador(id)) return Cena.Rotina;
            if (hora >= 6f && hora < 9.75f && (id == 2 || id == 11))
            {
                turno = new(CostaPeriodo.Passeio);
                return id == 2 ? Cena.Pesca : Cena.Cooper;
            }
            if (SaidaDoTrabalho(hora) && (id != 14 || hora >= 17f))
            {
                turno = new(CostaPeriodo.Praca);
                return Cena.Quiosques;
            }
            if (hora >= 18.8f && hora < 21.6f && (id == 2 || id == 11))
            {
                turno = new(CostaPeriodo.Saida);
                return Cena.Boteco;
            }
            return Cena.Rotina;
        }

        internal static bool Destino(Cena cena, int id, CostaCitizenGoal meta, float x, float z, out Ponto local)
        {
            if (cena == Cena.Rotina || meta != CostaCitizenGoal.Leisure)
                return Destino(id, meta, x, z, out local);
            // Não ocupar o meio da calçada junto às colunas da marquise,
            // a retirada das encomendas nem a faixa usada pela escolta.
            local = cena switch
            {
                Cena.Pesca => Pesqueiro,
                Cena.Cooper => new(34.2f, PasseioZ),
                Cena.Quiosques => new(59.32f, id switch { 2 => 51f, 8 => 52.8f, 11 => 56f, _ => 57.8f }),
                _ => new(id == 2 ? 47.75f : 49.58f, 39.88f)
            };
            return true;
        }

        internal static bool Pescando(int id, Cena cena, CostaCitizenActivity atividade, float x, float z)
            => id == 2 && cena == Cena.Pesca && atividade == CostaCitizenActivity.Leisure &&
                Pesqueiro.Distancia2(x,z) < .54f * .54f;

        internal static Ponto RetornoCooper(int visita) => new((visita & 1) == 0 ? 34.2f : 57.4f, PasseioZ);

        internal static bool NoCooper(Cena cena, CostaCitizenGoal meta, float x, float z) =>
            cena == Cena.Cooper && meta == CostaCitizenGoal.Leisure && x >= 33f && x <= 58.5f &&
            z >= PasseioZ - 1.15f && z <= PasseioZ + 1.15f;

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
            private bool peloCais;
            internal bool Ativa => rumo != 0;
            internal Ponto Proximo
            {
                get
                {
                    float lateral = rumo * .45f;
                    return indice switch
                    {
                        -1 => new(Camara.Norte.X + lateral,11.94f),
                        0 when peloCais => new(FaixaPortoX + lateral,20.05f),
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
                    if (px >= 22f && px < 24.5f && pz >= 18.5f && pz <= 21.5f) return 1;
                    if (px >= 2f && px <= 16f && pz >= 3f && pz <= 24.1f)
                        return pz < 13.25f ? -1 : pz < 15f ? 0 : 1;
                    // A malha leva o morador até a esquina do lado do seu bairro.
                    if (px < 13f && pz >= 33.5f) return 2;
                    if (px >= 13f && px < 24f && pz >= 33.5f && pz <= 39f) return 3;
                    if (px < 24f || px > 63f || pz < 33.5f || pz > 71f) return -2;
                    return px < 33f ? 4 : px < 58f ? 5 : pz < 47f ? 6 : 7;
                }
                int de = Setor(x,z), ate = Setor(destinoX,destinoZ);
                // Do pesqueiro para o mercado sair primeiro da faixa do
                // semáforo. A diagonal do retorno cruzava uma terceira vez.
                bool cais = (de == 1 && x >= 22f && ate >= 2) || (ate == 1 && destinoX >= 22f && de >= 2);
                if (cais)
                {
                    if (de == 1) de = 0;
                    else ate = 0;
                }
                if (de < -1 || ate < -1 || de == ate)
                    return default;
                return new Caminhada { peloCais = cais, indice = de, ultimo = ate, rumo = ate > de ? 1 : -1 };
            }
        }
    }
}
