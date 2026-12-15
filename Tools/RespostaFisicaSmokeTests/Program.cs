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
foreach (int fps in new[] { 10, 15, 24, 30, 45, 60, 90, 120, 144 })
foreach (float forca in new[] { 0f, .2f, .6f, 1f, float.MaxValue, float.NaN })
{
    CostaQueda q = default;
    q.Iniciar(forca);
    for (int i = 0; i < fps; i++)
    {
        q.Avancar(1f / fps, true);
        Exigir(q.Inclinacao is >= 0f and <= 87f && !q.Dormindo, "voo sem giro infinito");
    }
    Exigir(q.Inclinacao is > 70f and < 78f, "voo amortecido");
    CostaQueda morte = q;
    for (int i = 1; i <= 2 * fps; i++)
    {
        morte.Avancar(1f / fps, false);
        q.Avancar(1f / fps, false, Math.Max(0f, 1.4f - i / (float)fps));
        Exigir(morte.Inclinacao is >= 0f and <= 87f, "batente do piso");
        Exigir(q.Inclinacao is >= 0f and <= 87f, "recuperação limitada");
        if (i == fps)
        {
            float salvo = q.Inclinacao;
            CostaQueda repetida = q;
            repetida.Iniciar(1f);
            Exigir(Math.Abs(repetida.Inclinacao - salvo) < .001f, "queda durante recuperação não reinicia de pé");
        }
    }
    Exigir(!q.Ativa && q.Inclinacao == 0f && q.Peso == 0f, "fim sem pose residual");
    Exigir(morte.Dormindo && morte.Inclinacao == 87f, "repouso após voo");
    q.Iniciar(forca);
    for (int i = 0; i < 2 * fps; i++) q.Avancar(1f / fps, false);
    Exigir(q.Dormindo && q.Inclinacao == 87f, "repouso direto");
    q = default;
    q.Avancar(1f / fps, false);
    Exigir(!q.Ativa && !q.Dormindo && q.Inclinacao == 0f, "pool zerado");
}
Console.WriteLine($"Resposta física: {casos} verificações numéricas. Sem renderização Unity.");
