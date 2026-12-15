namespace CostaLivre
{
    // Todas as curvas usam a mesma fração de tempo da porta, fornecida pela sessão
    // ou pela partida solo. Um salto de quadros nunca precisa reproduzir passos
    // intermediários, nem reabre uma porta ao receber a mesma amostra do táxi.
    internal readonly struct CostaCoreografiaVeicular
    {
        internal const float Puxar = .42f, Abertura = .62f;
        internal readonly float Banco, Quadril, Giro, Flexao, Porta, Macaneta;
        internal readonly float PeInterno, PeExterno, ApoioInterno, ApoioExterno;

        private CostaCoreografiaVeicular(float banco, float quadril, float giro, float flexao,
            float porta, float macaneta, float peInterno, float peExterno,
            float apoioInterno, float apoioExterno)
        {
            Banco = banco;
            Quadril = quadril;
            Giro = giro;
            Flexao = flexao;
            Porta = porta;
            Macaneta = macaneta;
            PeInterno = peInterno;
            PeExterno = peExterno;
            ApoioInterno = apoioInterno;
            ApoioExterno = apoioExterno;
        }

        private static float Trecho(float t, float inicio, float fim)
        {
            if (!(t > inicio)) return 0f;
            if (t >= fim) return 1f;
            float u = (t - inicio) / (fim - inicio);
            return u * u * (3f - 2f * u);
        }

        private static float Janela(float t, float a, float b, float c, float d) =>
            Trecho(t, a, b) * (1f - Trecho(t, c, d));

        internal static float Arco(float t) => 4f * t * (1f - t);

        // Primeiro o pé oposto à porta entra; o do passeio só perde o apoio
        // depois da flexão. Na moto essa perna descreve um arco sobre o selim.
        internal static CostaCoreografiaVeicular Entrar(float t, bool moto, bool aberta)
        {
            if (moto)
                return new(Trecho(t,.43f,.91f), 0f, Trecho(t,.34f,.80f),
                    Janela(t,.34f,.51f,.72f,.93f), 0f, 0f,
                    Trecho(t,.43f,.83f), Trecho(t,.63f,.94f),
                    Trecho(t,.39f,.68f), Trecho(t,.47f,.82f));
            float assentamento = Trecho(t,.57f,.93f);
            return new(assentamento, Trecho(t,.51f,.84f), Trecho(t,.49f,.89f),
                Janela(t,.43f,.64f,.71f,.94f),
                (aberta ? 1f : Trecho(t,Puxar,Abertura)) * (1f - Trecho(t,.89f,.99f)),
                aberta ? 0f : Janela(t,.30f,Puxar,.56f,.70f),
                Trecho(t,.54f,.82f), Trecho(t,.69f,.93f),
                Trecho(t,.61f,.84f), Trecho(t,.73f,.95f));
        }

        internal float LevantarPe(bool externo, bool moto)
        {
            float altura = moto ? (externo ? .12f : .62f) : (externo ? .23f : .26f);
            return Arco(externo ? PeExterno : PeInterno) * altura;
        }

        internal float RecuarPe(bool externo, bool moto) =>
            moto && !externo ? .28f * Arco(PeInterno) : 0f;
    }
}
