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

        // Na saída não basta tocar o embarque ao contrário: largar o aro,
        // abrir, colocar primeiro o pé da porta no chão e só então levantar.
        internal const float Empurrar = .14f;
        internal static CostaCoreografiaVeicular Sair(float t, bool moto)
        {
            if (moto)
                return new(1f - Trecho(t,.13f,.81f), 0f, 1f - Trecho(t,.15f,.72f),
                    Janela(t,.03f,.30f,.61f,.89f), 0f, 0f,
                    1f - Trecho(t,.27f,.80f), 1f - Trecho(t,.08f,.54f),
                    1f - Trecho(t,.43f,.75f), 1f - Trecho(t,.22f,.61f));
            return new(1f - Trecho(t,.25f,.85f), 1f - Trecho(t,.41f,.83f), 1f - Trecho(t,.17f,.75f),
                Janela(t,.06f,.29f,.56f,.88f),
                Janela(t,Empurrar,.31f,.77f,.98f), Janela(t,.12f,.24f,.35f,.57f),
                1f - Trecho(t,.45f,.83f), 1f - Trecho(t,.22f,.63f),
                1f - Trecho(t,.19f,.42f), 1f - Trecho(t,0f,.12f));
        }

        internal static float VirarParaRua(float t) => Trecho(t, .76f, 1f);

        internal float LevantarPe(bool externo, bool moto)
        {
            float altura = moto ? (externo ? .12f : .62f) : (externo ? .23f : .26f);
            return Arco(externo ? PeExterno : PeInterno) * altura;
        }

        internal float RecuarPe(bool externo, bool moto) =>
            moto && !externo ? .28f * Arco(PeInterno) : 0f;
    }

    // Duas saídas podem disputar a mesma folha. Nem Clear nem a última
    // amostra de um avatar deve fechar a porta no corpo de outro neste frame.
    internal struct CostaAberturaDaPorta
    {
        private int quadro;
        private float abertura;

        internal float Compor(int atual, float valor)
        {
            abertura = quadro == atual ? System.Math.Max(abertura, valor) : valor;
            quadro = atual;
            return abertura;
        }
    }

    // Somente amostras visuais já filtradas pelo veículo. Não há uma segunda
    // simulação de suspensão nem outro cronômetro dependente dos FPS do cliente.
    internal readonly struct CostaPoseDoPiloto
    {
        internal readonly float Ombros, Flexao, Giro, Olhar, Horizonte, Pedal, Pressao;

        private static float Limite(float valor, float maximo) =>
            float.IsFinite(valor) ? System.Math.Clamp(valor, -maximo, maximo) : 0f;

        internal CostaPoseDoPiloto(float roda, float arfagem, float rolagem, float velocidade,
            bool moto, bool chopper, bool manoplas)
        {
            roda = Limite(roda, 35f);
            float carga = Limite(arfagem / 3.4f, 1f);
            float movimento = Limite(velocidade / 5f, 1f);
            float curva = Limite(roda / 32.75f, 1f);
            float inclinacao = Limite(rolagem, moto ? 24f : 8f);
            Ombros = moto ? 0f : -8f * curva;
            Flexao = moto ? (!manoplas ? 26f : chopper ? 16f : 21f) + System.Math.Abs(roda) * .42f
                           : carga * (carga > 0f ? 2.5f : .65f);
            Giro = moto ? roda * .35f : 0f;
            Olhar = curva * (7f + 11f * movimento) - Giro * .42f;
            Horizonte = -(Ombros + inclinacao) * (moto ? .58f : .76f);
            Pedal = moto ? 0f : Limite(carga * movimento, 1f);
            Pressao = .86f + .08f * System.Math.Abs(carga) + .05f * System.Math.Abs(curva);
        }
    }
}
