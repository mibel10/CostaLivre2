using CostaLivre;

if (args is ["--walker", var caminho])
{
    using var saida = File.CreateText(caminho);
    foreach (string gesto in new[] { "alcance", "coleta", "porta" })
        foreach (float forca in new[] { 0f, .5f, 1f })
            for (int i = 0; i <= 100; i++)
            {
                var pose = new CostaGestoDeContato(i / 100f, gesto == "coleta", gesto == "porta", forca);
                if (pose.Alcance < 1f) continue;
                foreach (int lado in new[] { -1, 1 })
                    foreach (bool comAlvo in new[] { false, true })
                    {
                        var d = pose.Destino(lado, 0f, comAlvo, lado * .27f, 1.15f, .47f);
                        saida.WriteLine(FormattableString.Invariant(
                            $"{gesto},{forca},{i},{lado},{(comAlvo ? 1 : 0)},{pose.Flexao},{pose.Giro},{d.X},{d.Y},{d.Z},{d.DedosY}"));
                    }
            }
    return;
}

int testes = 0;
void Exigir(bool valor, string falha)
{
    ++testes;
    if (!valor) throw new InvalidOperationException(falha);
}

static bool Igual(float a, float b) => MathF.Abs(a - b) < .00001f;
foreach (int hz in new[] { 10, 15, 24, 30, 45, 60, 90, 120, 144 })
{
    float dt = 1f / hz;
    CostaGestoDeAcao acao = default;
    uint amostra = uint.MaxValue - 1;
    for (int i = 1; i <= hz; ++i)
    {
        acao.NovaAmostra(dt, false);
        Exigir(acao.Preparar(++amostra, 1, true) && acao.Equipado, "primeira aplicação omitida");
        Exigir(!acao.Preparar(amostra, 0, false), "pose duplicada no LOD");
        Exigir(Igual(acao.Foco, Math.Min(1f, i * dt * 8.3f)), "postura amortecida duas vezes");
        Exigir(acao.Troca == 1f && !acao.Trocou, "troca espúria no spawn");
    }
    for (int i = 1; i <= hz; ++i)
    {
        acao.NovaAmostra(dt, false);
        acao.Preparar(++amostra, -1, false);
        Exigir(!acao.Equipado && acao.Trocou == (i == 1), "não guardou o acessório");
        Exigir(Igual(acao.Foco, Math.Max(0f, 1f - i * dt * 6.8f)), "saída do foco irregular");
        Exigir(Igual(acao.Troca, CostaGestoDeAcao.Suave(i * dt / .21f)), "troca depende da taxa de quadros");
    }

    acao.NovaAmostra(dt, false);
    acao.Preparar(++amostra, 2, false);
    Exigir(acao.PartiuLivre && acao.Trocou, "equipar partiu da pose antiga em vez do clipe");
    foreach (int indice in new[] { 3, 5, -1, 0, 1, 4 })
    {
        acao.NovaAmostra(dt, false);
        acao.Preparar(++amostra, indice, false);
        Exigir(acao.Trocou && !acao.PartiuLivre && acao.Troca is > 0f and < 1f,
            "troca rápida precisa partir da última posição intermediária");
    }
    // Uma pose de travessia ou banco assume os braços sem carregar a troca.
    acao.NovaAmostra(dt, false);
    Exigir(!acao.Equipado, "trava de ação deixou mãos presas");
    acao.NovaAmostra(dt, false);
    acao.Preparar(++amostra, 2, true);
    Exigir(acao.Troca == 1f && !acao.Trocou, "carregou braços de outra camada");

    acao.Marcar(2, 10d);
    Exigir(Igual(acao.Acento(10.035d), 1f) && acao.Acento(10.146d) < 0f &&
        acao.Acento(10.22d) == 0f, "acento sem retorno ao neutro");
    acao.Marcar(2, 14d);
    acao.NovaAmostra(dt, false);
    acao.Preparar(++amostra, 3, false);
    Exigir(acao.Acento(14.035d) == 0f, "novo acessório herdou o pulso do anterior");
    acao.Marcar(3, 15d);
    acao.NovaAmostra(dt, true);
    Exigir(acao.Foco == 0f && acao.Acento(15.035d) == 0f && !acao.Equipado, "eco após reuso");
}

foreach (float t in new[] { 0f, 1f, -1f, 2f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
{
    var arco = new CostaGestoDeAcao.Arco(t);
    Exigir(arco.Giro == 0f && arco.Apoio == 0f, "limite do ciclo curto");
}
for (int i = 0; i <= 2000; i++)
{
    float fase = i / 2000f;
    var arco = new CostaGestoDeAcao.Arco(fase);
    var proximo = new CostaGestoDeAcao.Arco(fase + .0005f);
    Exigir(arco.Apoio is >= 0f and <= 1f && arco.Giro is >= -24f and <= 11f, "peso fora da faixa");
    Exigir(Math.Abs(proximo.Giro - arco.Giro) < .08f, "corte na curva");
}
Exigir(new CostaGestoDeAcao.Arco(.2f).Giro > 8f &&
    new CostaGestoDeAcao.Arco(.5f).Giro < -11f, "antecipação e cruzada não se distinguem");
foreach (var (coleta, porta) in new[] { (false, false), (true, false), (false, true) })
{
    foreach (float forca in new[] { 0f, .5f, 1f, float.NaN, float.PositiveInfinity })
    {
        CostaGestoDeContato antes = default;
        for (int i = 0; i <= 1000; ++i)
        {
            float fase = i / 1000f;
            var contato = new CostaGestoDeContato(fase, coleta, porta, forca);
            Exigir(contato.Alcance is >= 0f and <= 1f && contato.Pressao is >= 0f and <= 1f &&
                contato.Apoio is >= 0f and <= 1f, "peso inválido de alcance ou pressão");
            Exigir(float.IsFinite(contato.Giro) && float.IsFinite(contato.Flexao), "tronco inválido");
            Exigir(Math.Abs(antes.Alcance - contato.Alcance) < .012f &&
                Math.Abs(antes.Flexao - contato.Flexao) < .21f &&
                Math.Abs(antes.Giro - contato.Giro) < .13f, "corte no início ou no fim do contato");
            if (i is 0 or 1000)
                Exigir(contato.Alcance == 0f && contato.Pressao == 0f && contato.Apoio == 0f &&
                    contato.Flexao == 0f && contato.Giro == 0f, "não devolveu o controle ao clipe");
            if (i == 460) Exigir(contato.Alcance == 1f && contato.Pressao > .1f, "não encostou");
            if (i == 690)
            {
                Exigir((contato.Recolher > .76f && contato.Apoio > .6f) == coleta, "arco da coleta");
                Exigir((contato.Pressao > .5f && contato.Giro > 5f) == porta, "não girou a maçaneta");
            }
            foreach (int lado in new[] { -1, 1 })
            {
                var alvo = contato.Destino(lado, -.4f, true, -lado * 50f, -100f, -100f);
                Exigir(alvo.X * lado >= -.131f && alvo.Y >= .109f && alvo.Z >= .189f,
                    "marcador distante atrás ou sob o ator");
                var livre = contato.Destino(lado, 0f, false, 0f, 0f, 0f);
                var baixo = contato.Destino(-lado, -.4f, false, 0f, 0f, 0f);
                Exigir(Igual(livre.X, -baixo.X) && Igual(livre.Y, baixo.Y + .4f) &&
                    Igual(livre.Z, baixo.Z) && Igual(livre.DedosY, baixo.DedosY), "palmas não espelham o contato");
            }
            antes = contato;
        }
    }
}
Console.WriteLine($"{testes} verificações das curvas de ação, troca, contato, reação e retorno passaram.");
