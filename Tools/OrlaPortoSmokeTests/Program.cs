using CostaLivre;
using static CostaLivre.CostaOrlaPorto;

// Verifica volumes publicados e trajetos em planta, não emula Unity/PhysX.
internal static partial class Program
{
    private static int verificacoes, segmentos;
    private static void Confere(bool ok, string mensagem)
    {
        if (!ok) throw new Exception(mensagem);
        verificacoes++;
    }

    // Círculo contido em retângulo inflado: conservador nos cantos.
    // Interseção contínua, sem pular uma parede fina entre duas amostras.
    private static bool Intercepta(Ponto de, Ponto ate, Bloco v, float raio, float altura)
    {
        if (v.Y - v.A * .5f >= altura || v.Y + v.A * .5f < .04f) return false;
        float inicio = 0, fim = 1;
        return Eixo(de.X, ate.X, v.X, v.L) && Eixo(de.Z, ate.Z, v.Z, v.P);
        bool Eixo(float a, float b, float centro, float tamanho)
        {
            float semieixo = tamanho * .5f + raio;
            if (a == b) return Math.Abs(a - centro) <= semieixo;
            float p = (centro - semieixo - a) / (b - a);
            float q = (centro + semieixo - a) / (b - a);
            inicio = Math.Max(inicio, Math.Min(p,q));
            fim = Math.Min(fim, Math.Max(p,q));
            return inicio <= fim;
        }
    }

    private static readonly Bloco[] Volumes = Camara.Volumes.Concat(Clube.Volumes).Concat(Parada).Concat(new[] {
        new Bloco(Peca.Pilar,61.2f,2.45f,46,.13f,4.7f,.13f),
        new Bloco(Peca.Pilar,61.2f,2.45f,59,.13f,4.7f,.13f),
        // Obstáculos preexistentes próximos. As demais ruas não são modeladas.
        new Bloco(Peca.Parede, 13, 1.05f, 17.5f, 2.2f, 2.10f, 4.1f), // contêiner
        new Bloco(Peca.Parede, 51.5f, 1.15f, 22, 53, 2.3f, .5f), // muro
        new Bloco(Peca.Balcao, 49f, .52f, 41.26f, 5.30f, 1.03f, .49f),
        new Bloco(Peca.Parede, 55f, 1f, 59.5f, 7.20f, 2f, 19.8f), // quatro quiosques, sem atalhos
        new Bloco(Peca.Parede, 37f, 4f, 58.5f, 23f, 8f, 17f),
        new Bloco(Peca.Pilar, 5.92f, 2.43f, 21.64f, .56f, 4.86f, .56f),
        new Bloco(Peca.Pilar, 38.74f, 1.38f, 34.6f, .091f, 2.56f, .091f),
        new Bloco(Peca.Pilar, 41.26f, 1.38f, 34.6f, .091f, 2.56f, .091f)
    }).ToArray();

    private static void Passa(float raio, float altura, params Ponto[] pontos)
    {
        for (int i = 1; i < pontos.Length; i++)
        {
            var a = pontos[i - 1]; var b = pontos[i];
            foreach (var v in Volumes)
                if (Intercepta(a, b, v, raio, altura))
                    throw new Exception($"Trecho {a.X},{a.Z} → {b.X},{b.Z} bate em {v.Uso} ({v.X},{v.Z})");
            segmentos++;
        }
    }

    private static void TestarPlanta()
    {
        foreach (Sala sala in new[] { Camara, Clube })
        {
            Confere(sala.LarguraPorta >= 2f && sala.AlturaPorta - .036f >= 2.12f, "vão útil");
            Confere(sala.Volumes.All(b => b.A > 0 && b.P > 0 && b.L > 0), "medidas positivas");
            Confere(sala.Volumes.Count(b => b.Uso == Peca.Piso) == 1, "piso único");
            Confere(sala.Volumes.Count(b => b.Uso == Peca.Teto) == 1, "teto único");
            foreach (var porta in new[] { sala.Sul, sala.Norte })
            {
                Passa(.62f, 2.04f, new Ponto(porta.X, porta.Z-.8f), new Ponto(porta.X, porta.Z+.8f));
                Confere(sala.Volumes.Any(v => Intercepta(new Ponto(porta.X, porta.Z-1f),
                    new Ponto(porta.X, porta.Z+1f),v, .36f, sala.AlturaPorta + .2f)), "verga realmente fecha o alto");
            }
            Confere(sala.Volumes.Any(v => Intercepta(new Ponto(sala.X - sala.L, sala.Z),
                new Ponto(sala.X,sala.Z),v,.36f,1.8f)), "parede lateral sólida");
        }
        Confere(Clube.Dentro(Mural.X,.04f,Mural.Z,.34f), "mural alcançável na sede");
        Confere(Camara.Dentro(BalcaoFrio.X,.04f,BalcaoFrio.Z,.34f), "coleta dentro da câmara");
        Confere(!Camara.Dentro(BalcaoFrio.X,5.2f,BalcaoFrio.Z,.34f), "telhado não é interior");
        // Raio da cápsula do jogador (.36) e folga conservadora (.62).
        foreach (float raio in new[] { .36f, .62f })
        {
            Passa(raio, 2.04f, new(10.5f,2.8f), Camara.Sul, new(10.5f,8.75f), BalcaoFrio,
                Camara.Norte, new(6.75f,14.5f), new(FaixaPortoX,21.2f), new(FaixaPortoX,FaixaLesteZ),
                new(23.8f,FaixaLesteZ), new(25.67f,PasseioZ), Abrigo,
                new(38f,PasseioZ), Clube.Sul, new(38f,44.02f), Mural);
            Passa(raio, 2.04f, Mural, new(39.76f,44.02f), Clube.Norte,
                new(39.76f,47.56f),new(37f,47.56f),new(37f,49.2f));
            Passa(raio, 2.04f, Abrigo, new(59.98f,PasseioZ), new(59.98f,64f), Feira);
        }
    }

    private static void TestarPintura()
    {
        var moldes = new HashSet<(float, float, float)>();
        foreach (var (l, p, n) in new[] {
            (.43f,2.65f,11), (2.65f,.43f,11), (.47f,1.70f,9), (1.70f,.47f,9),
            (1.90f,.48f,9), (.50f,1.68f,9)
        })
        for (int baseDaEsquina = -12; baseDaEsquina < 12; baseDaEsquina++)
        {
            var marcas = new HashSet<(float, float)>();
            var anterior = new Dictionary<(float, float, float), int>();
            var lugares = new HashSet<int>();
            for (int passo = 0; passo < n; passo++)
            {
                var (i, ordem) = TracoDaFaixa(passo, n / 2, baseDaEsquina);
                Confere(Math.Abs(i) <= n / 2 && lugares.Add(i), "traço ausente, duplicado ou fora da rua");
                var m = Carimbo(l, p, ordem);
                Confere(m == Carimbo(l, p, ordem + 12), "fase mudou na segunda montagem");
                Confere(m.Giro is 0 or 90 or 180 or 270 && m.Fase is >= 0 and < 1, "fase ou eixo inválido");
                Confere(marcas.Add((m.Giro, m.Fase)), "traço clonado na mesma travessia");
                bool gira = m.Giro == 90 || m.Giro == 270;
                Confere((gira ? m.P : m.L) == l && (gira ? m.L : m.P) == p, "escala física do traço");
                var outra = Carimbo(p, l, ordem);
                Confere(m.L == outra.L && m.P == outra.P && m.Fase == outra.Fase,
                    "não compartilhou o molde com o eixo oposto");
                var molde = (m.L, m.P, m.Fase);
                bool repetido = anterior.TryGetValue(molde, out int ultimo);
                Confere(repetido == (passo % 2 == 1), "quebrou o par da malha no lote");
                Confere(!repetido || i - ultimo >= 5,
                    "desgaste idêntico em traços vizinhos, mesmo com giro de 180°");
                anterior[molde] = i;
                moldes.Add(molde);
            }
        }
        Confere(moldes.Count == 24, "mais de seis moldes por dimensão de tinta");
    }

    public static void Main()
    {
        TestarPintura();
        TestarPlanta();
        TestarVida();
        TestarTurnos();
        TestarColetor();
        Console.WriteLine($"Orla–Porto: {verificacoes} verificações, {segmentos} trechos livres em planta. Sem Unity/PhysX.");
    }
}
