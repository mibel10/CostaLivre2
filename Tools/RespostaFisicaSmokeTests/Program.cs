using System;
using CostaLivre;

int casos = 0;
void Exigir(bool ok, string caso)
{
    if (!ok) throw new Exception(caso);
    casos++;
}

foreach (float forca in new[] { -1f, 0f, .15f, .9f, 1f, 20f })
{
    Exigir(CostaRespostaFisica.Abalo(0f, forca) == 0f, "início sem salto");
    Exigir(CostaRespostaFisica.Abalo(1f, forca) == 0f, "fim neutro");
    Exigir(CostaRespostaFisica.Abalo(.18f, forca) > CostaRespostaFisica.Abalo(.5f, forca), "ataque rápido");
    Exigir(CostaRespostaFisica.Abalo(.69f, forca) < 0f, "contrapeso de retorno");
    for (int i = 0; i <= 200; i++)
    {
        float angulo = CostaRespostaFisica.Abalo(i / 200f, forca);
        Exigir(angulo is >= -3.1f and <= 22.1f, "abalo limitado");
    }
}
foreach (float ruim in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
    Exigir(CostaRespostaFisica.Abalo(.3f, ruim) == 0f && CostaRespostaFisica.Abalo(ruim, 1f) == 0f, "sem NaN");
Console.WriteLine($"Resposta física: {casos} verificações numéricas. Sem renderização Unity.");
