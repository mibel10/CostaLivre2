using CostaLivre;

int total = 0;
void Verificar(bool ok, string cenario)
{
    total++;
    if (!ok) throw new InvalidOperationException(cenario);
}

foreach (bool carro in new[] { false, true })
foreach (float raio in new[] { 12f, 38.5f, 112f, 181f })
{
    for (int angulo = 0; angulo < 360; angulo += 3)
    {
        float x = MathF.Cos(angulo * MathF.PI / 180), y = MathF.Sin(angulo * MathF.PI / 180);
        float anterior = 0f;
        for (int i = 0; i <= 140; i++)
        {
            float curso = raio * i / 100f;
            var a = CostaControlesHud.Analogo(x * curso, y * curso, raio, carro);
            var b = CostaControlesHud.Analogo(-x * curso, -y * curso, raio, carro);
            float intensidade = MathF.Sqrt(a.X * a.X + a.Y * a.Y);
            Verificar(intensidade >= anterior - .00001f && intensidade <= 1.00001f &&
                (i < 100 || intensidade > .9999f) && (i > 11 || intensidade == 0f), "curso/deadzone");
            Verificar(a.X == -b.X && a.Y == -b.Y, "simetria");
            anterior = intensidade;
        }
    }
}
Verificar(CostaControlesHud.Analogo(2, 48, 50, true).X == 0f, "desvio ao acelerar");
Verificar(CostaControlesHud.Analogo(44, -1, 50, true).Y == 0f, "ré fantasma");
Verificar(CostaControlesHud.Analogo(float.NaN, 3, 45, true) == default &&
    CostaControlesHud.Analogo(1, -1, 0, false) == default, "área inválida");
for (float escala = .33f; escala < 3f; escala += .025f)
{
    Verificar(CostaControlesHud.SepararDestino(2f * escala, 2f, 21f) == 0f, "chegada");
    Verificar(CostaControlesHud.SepararDestino(6f * escala, 6f, 21f) >= 21f, "direção próxima");
    Verificar(CostaControlesHud.SepararDestino(150f * escala, 150f, 21f) == 150f * escala, "destino distante");
}
Verificar(CostaControlesHud.ManterPico(.8f, .2f, .02f, .1f) &&
    !CostaControlesHud.ManterPico(.8f, .2f, .06f, .1f) &&
    !CostaControlesHud.ManterPico(.8f, .9f, .02f, .1f), "prioridade tátil");
Console.WriteLine($"{total} verificações numéricas de analógico, destino e resposta tátil passaram.");
