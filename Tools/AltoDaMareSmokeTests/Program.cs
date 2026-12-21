using P = CostaLivre.CostaPlantaAltoDaMare;

int n = 0, fachadas = 0, pisos = 0;
void Check(bool ok, string condition)
{
    if (!ok) throw new InvalidOperationException(condition);
    ++n;
}
float anterior = P.Norte, altura = 4.20f;
for (int k = 0; k < P.TotalFaixas; k++)
{
    var (frente, fundo, baixo, alto) = P.Faixa(k);
    Check(frente == anterior && baixo == altura, "Patamares tocam as duas rotas no mesmo nível, sem degrau-raiz");
    Check(Math.Atan2(alto - baixo, P.Subida) * 180 / Math.PI < 27, "Subida contínua sem precisar saltar");
    Check(fundo > -76, "Dentro do limite Sul real do NavMesh");
    foreach (float eixo in new[] { P.VielaOeste, P.VielaLeste })
        for (int i = 0; i <= 40; ++i)
        {
            float t = i / 40f;
            float z = frente - P.Subida * t, y = baixo + (alto - baixo) * t;
            Check(P.NoAlto(eixo, y, z), "Entradas físicas de subida não são rejeitadas pelo limite de mapa");
            Check(!P.NoAlto(eixo, .1f, z), "Mar/solo sob a plataforma nunca são aceitos como alto jogável");
        }
    for (int i = 0; i < P.CasasPorFaixa; ++i)
    {
        var c = P.Casa(k, i);
        if (c.pavimentos == 0) continue;
        ++fachadas;
        pisos += c.pavimentos;
        Check(c.pavimentos is > 0 and <= 3, "Altura deliberada não estoura a escala");
        Check(c.x - c.largura / 2 > P.Oeste + .22f && c.x + c.largura / 2 < P.Leste - .22f, "Lote entre os guardas laterais");
        Check(c.z + c.fundo / 2 < frente - P.Subida - 1.45f, "Passeio contínuo de pelo menos 1,45m após subida");
        Check(c.z - c.fundo / 2 > fundo + .08f, $"Frente de terraço seguinte não corta a casa {k}:{i} {c.z - c.fundo / 2} vs {fundo + .08f}");
        foreach (float eixo in new[] { P.VielaOeste, P.VielaLeste })
            Check(Math.Abs(eixo - c.x) >= P.MeiaViela + c.largura / 2 + .06f, "Viela desimpedida");
        for (int j = i + 1; j < P.CasasPorFaixa; ++j)
        {
            var b = P.Casa(k, j);
            if (b.pavimentos != 0)
                Check(Math.Abs(b.x - c.x) > (b.largura + c.largura) / 2 + .20f, "Lotes com respiro, sem interseção");
        }
        if (k == 1) Check(Math.Abs(c.x - P.MiranteX) > 4f + c.largura * .5f, "Faixa central do mirante livre");
    }
    anterior = fundo;
    altura = alto;
}
Check(anterior == P.Sul && altura == P.MiranteY, "Cotas e limites coincidem com o mapa");
Check(P.NoAlto(P.MiranteX, P.MiranteY, P.MiranteZ), "Marco do mirante na superfície do bairro");
Check(!P.NoAlto(float.NaN, 7.25f, -70.8f) && !P.NoAlto(-96f, 7.25f, -83f) &&
    !P.NoAlto(-40f, 7.25f, -70.8f), "Limite rejeita posição inválida e áreas vizinhas");
Check(fachadas == 30 && pisos >= 51 && pisos <= 68, "Densidade e orçamento de volumes permanecem estáveis");
Console.WriteLine($"Alto da Maré: {n} verificações, {fachadas} casas, {pisos} volumes de pavimentos.");
