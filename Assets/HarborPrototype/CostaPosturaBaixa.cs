using System;

namespace CostaLivre
{
    // Camada visual local. O pedido de abaixar já passou pelas regras de
    // locomoção do ator; nenhuma posição de jogo ou de rede é escrita aqui.
    internal struct CostaPosturaBaixa
    {
        // Flexão distribuída para conservar o espaço da cabeça no Walker,
        // incluindo as duas malhas alternativas ligadas ao mesmo esqueleto.
        internal const float Lombar = 45f, Dorsal = 12f, Peito = 7f, Cabeca = -47f;
        internal const float AberturaDoJoelho = .30f;
        internal const float AbrirBracos = 23f, Ombro = -25f, Cotovelo = -62f;
        private float curso, lateral, frente, fase, passada;
        internal float Balanco { get; private set; }
        internal float Torcao { get; private set; }
        internal float Elevacao { get; private set; }
        internal float Peso => Suave(curso);
        internal float Queda => .460f * Peso;
        internal float Recuo => .157f * Peso;
        internal bool Ativa => curso > 0f;

        // A mesma curva mistura as pernas e o contato com o piso. Partir
        // de 1 em vez do apoio do clipe puxava o pé livre para baixo
        // no início e no fim do agachamento, até quando as duas poses voavam.
        internal float MisturarApoio(float emPe, float baixo)
        {
            float peso = Peso;
            return peso == 1f ? baixo : emPe + (baixo - emPe) * peso;
        }

        internal void Avancar(bool abaixar, float dt, bool imediato = false)
        {
            if (imediato) curso = abaixar ? 1f : 0f;
            else if (dt > 0f && dt < float.PositiveInfinity)
            {
                // Inverter o comando a meio caminho não reinicia a curva.
                if (abaixar) curso = Math.Min(1f, curso + dt / .148f);
                else curso = Math.Max(0f, curso - dt / .185f);
            }
            if (imediato || !Ativa && passada != 0f)
                lateral = frente = fase = passada = Balanco = Torcao = Elevacao = 0f;
        }

        // O ciclo de CostaPassada é a mesma distância medida que produziu
        // os sons. Não avançar outro relógio por tempo ou intenção do controle.
        internal void Deslocar(float x, float z, float ciclo, float dt, bool imediato)
        {
            if (!Ativa || !imediato && !(dt > 0f && dt < float.PositiveInfinity)) return;
            float modulo2 = x * x + z * z;
            if (modulo2 >= .08f * .08f && modulo2 < 60f * 60f && ciclo >= 0f && ciclo < 1f)
            {
                float norma = 1f / MathF.Sqrt(modulo2);
                x *= norma;
                z *= norma;
                fase = ciclo;
            }
            else x = z = 0f; // repousar na última fase, inclusive ao perder pacotes
            float resposta = imediato ? 1f : 1f - MathF.Exp(-24f * dt);
            lateral += (x - lateral) * resposta;
            frente += (z - frente) * resposta;
            passada = Math.Min(1f, MathF.Sqrt(lateral * lateral + frente * frente));
            if (passada < .001f)
            {
                lateral = frente = passada = Balanco = Torcao = Elevacao = 0f;
                return;
            }

            // A massa migra para a perna de apoio; os ombros contrabalançam.
            float onda = MathF.Sin(fase * 2f * MathF.PI);
            Balanco = -onda * .024f * passada;
            Elevacao = onda * onda * .012f * passada;
            Torcao = MathF.Cos(fase * 2f * MathF.PI) * (frente * 4.4f + lateral * 2.2f);
        }

        internal readonly struct Alvo
        {
            internal readonly float X, Y, Z, Ponta;
            internal Alvo(float x, float y, float z, float ponta)
            {
                X = x; Y = y; Z = z; Ponta = ponta;
            }
        }

        internal Alvo Pe(bool esquerdo)
        {
            float lado = esquerdo ? -1f : 1f;
            float repouso = -.007f - lado * .054f;
            if (passada == 0f) return new Alvo(lado * .159f, .081f, repouso, 0f);

            float t = fase - (esquerdo ? 0f : .5f);
            if (t < 0f) t += 1f;
            float voo = Math.Max(0f, t * 2f - 1f);
            // Durante apoio, a trajetória é inversa ao avanço da raiz.
            // Na volta, a curva cúbica casa posição e velocidade na emenda.
            float passo = CostaPassada.MetrosPorCiclo(0f, false, true) * (.25f - t + Suave(voo));
            float arco = 4f * voo * (1f - voo);
            arco *= arco * passada;
            // O centro do apoio lateral percorre um metro por metro de raiz.
            // Amortecer só as extremidades: abrir além disso cruzaria as pernas.
            float extensao = MathF.Abs(passo);
            if (extensao > .112f)
            {
                float excedente = extensao - .112f;
                extensao = .112f + .083f * excedente / (.083f + excedente);
            }
            float x = lado * (.159f + .089f * MathF.Abs(lateral)) + MathF.Sign(passo) * extensao * lateral;
            // Adiantar o ciclo 6 cm dá margem ao joelho traseiro do Walker
            // sem alongar a passada ou alterar a distância entre contatos.
            float z = repouso * (1f - passada) + passo * frente + .060f * MathF.Abs(frente);
            return new Alvo(x, .081f + .067f * arco, z, (20f - 35f * voo) * arco * frente);
        }

        internal static float FimDoDeslize(float progresso) =>
            progresso >= 1f ? 1f : progresso > .68f ? Suave((progresso - .68f) / .32f) : 0f;

        private static float Suave(float t) => t * t * (3f - 2f * t);
    }
}
