using CostaLivre;

int checks = 0;
void Check(bool ok)
{
    checks++;
    if (!ok) throw new Exception($"Densidade/domingo: falha na verificação {checks}");
}

foreach (var spec in new[] { (true, false, 24, 34, 18, 26), (false, true, 36, 52, 26, 38), (false, false, 52, 76, 38, 54) })
{
    var (mobile, xbox, pedBase, pedMax, carBase, carMax) = spec;
    Check(CostaDensidadeDaCidade.PedestresOriginais(mobile, xbox) == pedBase);
    Check(CostaDensidadeDaCidade.Pedestres(mobile, xbox) == pedMax);
    Check(CostaDensidadeDaCidade.CarrosOriginais(mobile, xbox) == carBase);
    Check(CostaDensidadeDaCidade.Carros(mobile, xbox) == carMax);
    foreach (var (antigo, teto) in new[] { (pedBase, pedMax), (carBase, carMax) })
    {
        int anterior = teto;
        for (int p = 0; p <= 1000; p++)
        {
            float pressao = p / 1000f;
            int seco = CostaDensidadeDaCidade.Folego(antigo, teto, true, pressao, false, false);
            int dupla = CostaDensidadeDaCidade.Folego(antigo, teto, true, pressao, true, false);
            int chuva = CostaDensidadeDaCidade.Folego(antigo, teto, true, pressao, false, true);
            int ambos = CostaDensidadeDaCidade.Folego(antigo, teto, true, pressao, true, true);
            Check(seco <= anterior && ambos >= antigo && ambos <= Math.Min(dupla, chuva) && Math.Max(dupla, chuva) <= seco);
            Check(CostaDensidadeDaCidade.Folego(antigo, teto, false, pressao, false, false) == antigo);
            if (p >= 480) Check(seco == antigo);
            if (p <= 100) Check(seco == teto);
            anterior = seco;
        }
        foreach (float p in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
            Check(CostaDensidadeDaCidade.Folego(antigo, teto, true, p, false, false) == antigo);
    }
}

for (int dia = -1; dia <= 56; dia++)
    for (int t = 0; t <= 96; t++)
        Check(CostaDomingoDaMare.Horario(dia, t * .25f) == (dia >= 0 && dia % 7 == 2 && t >= 40 && t < 72));
Check(!CostaDomingoDaMare.Horario(2, float.NaN));
Console.WriteLine($"Densidade e encontro: {checks} verificações passaram.");
