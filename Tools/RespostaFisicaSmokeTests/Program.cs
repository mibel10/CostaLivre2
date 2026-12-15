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
static bool Dentro(CostaJuntas j) =>
    j.Torax is >= -12f and <= 11f && j.Nuca is >= -14f and <= 14f &&
    j.OmbroE is >= -8f and <= 43f && j.OmbroD is >= -8f and <= 40f &&
    j.CoxaE is >= 0f and <= 24f && j.CoxaD is >= 0f and <= 24f;

foreach (int fps in new[] { 10, 15, 30, 45, 60, 90, 120, 144 })
foreach (int voo in new[] { 0, 1, 2 })
{
    CostaQueda q = default;
    q.Iniciar(.85f);
    float maiorAtraso = 0f;
    for (int i = 0; i < (voo + 3) * fps; i++)
    {
        q.Avancar(1f / fps, i < voo * fps);
        Exigir(Dentro(q.Juntas), "limites físicos");
        var observador = CostaJuntas.Replicar(q.Inclinacao);
        Exigir(Dentro(observador), "limites em réplica");
        maiorAtraso = Math.Max(maiorAtraso, Math.Abs(q.Juntas.Nuca - observador.Nuca));
    }
    Exigir(maiorAtraso > 3f, "inércia não é pose estática");
    Exigir(q.Dormindo && Math.Abs(q.Juntas.OmbroD - 14f) < 1f, "assentamento do ombro");
    Exigir(Math.Abs(q.Juntas.CoxaE - 8f) < 1f, "assentamento da perna");
    float ombro = q.Juntas.OmbroE;
    q.Avancar(.1f, false, .3f);
    Exigir(q.Peso is > .49f and < .51f, "metade da recuperação");
    q.Iniciar(.2f);
    Exigir(Math.Abs(q.Juntas.OmbroE - .5f * ombro) < .001f, "novo lançamento conserva ângulo atual");
    q.Avancar(.1f, false, 0f);
    Exigir(q.Juntas.OmbroD == 0f && q.Juntas.Nuca == 0f && q.Inclinacao == 0f, "devolução completa");
}
long inicio = GC.GetAllocatedBytesForCurrentThread();
CostaQueda amostra = default;
for (int i = 0; i < 1000; i++)
{
    amostra.Iniciar(.75f);
    for (int f = 0; f < 120; f++) amostra.Avancar(1f / 60f, f < 20, (119 - f) / 60f);
}
long bytes = GC.GetAllocatedBytesForCurrentThread() - inicio;
Exigir(bytes == 0, "alocação recorrente no integrador");
Console.WriteLine($"Integrador .NET: {bytes} bytes gerenciados em 1.000 ciclos (120.000 passos), não inclui Transform/Unity.");
Console.WriteLine($"Resposta física: {casos} verificações numéricas. Sem renderização Unity.");
if (args.Length > 0) HarborCharacter.Verificar(args[0]);
