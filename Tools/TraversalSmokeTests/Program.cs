using static CostaLivre.CostaTravessia;

int total = 0;
void Exigir(bool ok, string nome)
{
    ++total;
    if (!ok) throw new InvalidOperationException(nome);
}

int[] taxas = { 10, 15, 24, 30, 45, 60, 90, 120, 144 };
foreach (int hz in taxas)
foreach (float g in new[] { 8.5f, 19f })
{
    float anterior = -1f;
    for (int quadro = 0; quadro <= hz * 3; quadro++)
    {
        float v = 5.8f - g * quadro / hz;
        float fase = Voo(v);
        Exigir(fase >= anterior && fase < Contato && fase <= .77f, "fase aérea monotônica");
        Exigir(Clipe(fase) is >= .1f and <= .661f, "sem antecipação ou pouso em voo");
        Exigir(Recolher(fase) is >= 0f and <= 1f, "joelho dentro do envelope");
        Exigir(v >= 0f ? fase <= .385f : fase >= .385f, "ápice independe da gravidade");
        anterior = fase;
    }
}
Exigir(Recolher(Voo(0)) > .97f && Recolher(Voo(-13f)) == 0f, "joelho no ápice, extensão na queda");
Exigir(Voo(-2.3f) > Voo(0f), "sem novo impulso ao sair da borda");
foreach (float t in new[] { 0f, .15f, .5f, .9f, .99999f })
{
    Exigir(Interpolar(-1f, .47f, t) == -1f && Interpolar(.68f, -1f, t) == .68f, "sem saltos fabricados");
    Exigir(Interpolar(.63f, .85f, t) < Contato, "sem pouso antes do contato");
    Exigir(Interpolar(.21f, .43f, t) is >= .21f and <= .43f, "apenas entre amostras");
    Exigir(Interpolar(.91f, .04f, t) == .91f, "salto consecutivo sem reproduzir ao contrário");
}
Exigir(Interpolar(.61f, .90f, 1f) == .90f, "instante do pouso");


foreach (float intensidade in new[] { 0f, .23f, .5f, .95f, 1f })
{
    float segundos = DuracaoPouso(intensidade);
    Exigir(segundos is >= .14f and <= .431f, "duração dentro da janela física original");
    Exigir(Compressao(.31f, intensidade) > Compressao(.50f, intensidade), "impacto antecede a recuperação");
    foreach (int hz in taxas)
    {
        float maior = 0f;
        float anterior = .66f;
        for (int quadro = 0; quadro <= Math.Ceiling(segundos * hz); quadro++)
        {
            float t = quadro / (segundos * hz);
            float fase = Pouso(t);
            float clipe = Clipe(fase);
            float carga = Compressao(t, intensidade);
            maior = Math.Max(maior, carga);
            Exigir(fase >= Contato && fase <= 1f && clipe >= anterior && clipe <= 1f, "pouso contínuo");
            Exigir(carga is >= 0f and <= 1f && CompressaoRemota(fase, carga) == carga, "mesma resposta remota");
            anterior = clipe;
        }
        Exigir(maior > 0 && anterior > .9999f, "não perder a recuperação em FPS baixo");
    }
}
Exigir(Compressao(0,1) == 0 && Compressao(1,1) == 0 && CompressaoRemota(.77f,1f) == 0 &&
    CompressaoRemota(-1f,1f) == 0, "sem compressão residual no ar ou após cancelamento");
Exigir(Math.Abs(Clipe(Pouso(.31f)) - .826f) < .0001f, "máxima flexão sincronizada ao Walker");


foreach (float altura in new[] { .46f, .60f, .92f, 1.3f, 1.85f, 2.335f })
{
    float anterior = 0f;
    float maior = 0f;
    for (int q = 0; q <= 440; ++q)
    {
        float fase = q / 440f;
        float u = Math.Min(fase / .62f, 1f);
        float restante = altura * (1f - u * u * (3f - 2f * u));
        float apoio = ApoioNaBorda(fase, restante, true);
        maior = Math.Max(maior, apoio);
        Exigir(apoio >= ApoioNaBorda(fase, restante, false) && apoio <= 1f, "mãos escalonadas");
        Exigir(fase < .62f || apoio == 0f, "soltar antes da translação");
        Exigir(PernaNaBorda(fase, true) is >= 0f and <= 1f &&
            PernaNaBorda(fase, false) is >= 0f and <= 1f, "passagem dos pés");
        float clipe = ClipeDaBorda(fase);
        Exigir(clipe >= anterior && clipe <= .661f, "subida sem reverter o clipe");
        anterior = clipe;
    }
    Exigir(maior > .4f, "inclusive borda baixa");
}
Exigir(PernaNaBorda(.27f, true) > PernaNaBorda(.27f, false) &&
    PernaNaBorda(.84f, true) < PernaNaBorda(.84f, false), "perna de ataque antes do arrasto");
Exigir(PernaNaBorda(1f,true) == 0f && PernaNaBorda(1f,false) == 0f, "fim sem contato residual");


foreach (int hz in taxas)
{
    float anterior = 1f;
    float positivo = 0f, negativo = 0f;
    for (int i = 0; i <= hz; i++)
    {
        float fase = FaseImpulso(DuracaoImpulso - (float)i / hz);
        float peso = SoltarParede(fase);
        Exigir(peso <= anterior && peso >= 0f && Contrapor(fase) is >= 0f and <= 1f, "impulso progressivo");
        anterior = peso;
        float passada = PassoNaParede(i / (hz * .67f));
        positivo = Math.Max(positivo, passada);
        negativo = Math.Min(negativo, passada);
    }
    Exigir(positivo > .78f && negativo < -.78f && anterior == 0f, "apoios alternados mesmo em baixa taxa");
}
Exigir(SoltarParede(0f) == 1f && SoltarParede(1f) == 0f &&
    Contrapor(0f) == 0f && Contrapor(1f) == 0f, "retorno ao salto após impulso");


if (args is ["--walker", var destino])
{
    using var arquivo = new StreamWriter(new FileStream(destino, FileMode.CreateNew, FileAccess.Write));
    for (int i = 0; i <= 120; ++i)
    {
        float u = i / 120f;
        arquivo.WriteLine(FormattableString.Invariant(
            $"{u:R},{Clipe(Voo(5.8f - 11.6f * u)):R},{Clipe(Pouso(u)):R},{ClipeDaBorda(u):R},{Compressao(u, 1f):R}"));
    }
}

Console.WriteLine($"{total} verificações de travessia; curvas C# sem apresentação Unity.");
