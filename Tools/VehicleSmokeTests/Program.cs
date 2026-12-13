using CostaLivre;
using C = CostaLivre.CostaConducao;

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    ++checks;
}

foreach (int hz in new[] { 15, 30, 45, 60, 90, 120, 144 })
{
    float dt = 1f / hz;
    foreach (float duracao in new[] { .04f, .56f, .80f })
    {
        float restante = duracao, area = 0;
        for (int passo = 0; passo < hz; ++passo)
        {
            float k = C.ConsumirImpulso(ref restante, duracao, dt);
            Check(k is >= 0 and <= 1, "impulso limitado");
            area += k * dt;
        }
        Check(restante == 0f && Math.Abs(area - duracao / 3f) < .00001f, "impulso por tempo, não por quadro");
    }
    foreach (float rigidez in new[] { .8f, 1f, 1.39f })
    {
        float curso = 0f, v = 0f;
        for (int i = 0; i < hz * 2; ++i)
        {
            CostaMolaNumerica.Avancar(ref curso, ref v, i < hz ? .37f : 0f,
                i == hz ? .32f : dt, 115f * rigidez, 15f);
            Check(curso is >= -.19f and <= .25f && float.IsFinite(v), "amortecedor sem instabilidade");
        }
        Check(Math.Abs(curso) < .005f, "suspensão volta ao repouso");
    }
}
foreach (float giro in new[] { 0f, 10f, 45f, 91f, 145f })
foreach (float lateral in new[] { 3f, 8f, 12f })
for (int kmh = 0; kmh <= 300; kmh++)
{
    float velocidade = kmh / 3.6f;
    float saida = C.LimitarCurva(giro, velocidade, lateral, false);
    Check(saida >= 0 && saida <= giro && C.LimitarCurva(-giro, velocidade, lateral, false) == -saida, "esterço simétrico");
    Check(C.LimitarCurva(giro, velocidade, lateral, true) == giro, "derrapagem deliberada");
    if (kmh < 36) Check(saida == giro, "manobra em baixa");
    if (kmh > 130 && giro > 45f) Check(saida < giro, "proteção em alta");
    Check(C.IntervaloDoPiso(velocidade, true) >= C.IntervaloDoPiso(velocidade, false), "limite móvel");
}
foreach (float forca in new[] { -34f, -15f, 12f, 29f })
{
    float frente = C.Transferencia(1f, forca, 1f), tras = C.Transferencia(-1f, forca, 1f);
    Check(frente == -tras && Math.Abs(frente) <= .074f, "transferência por eixo");
    Check(Math.Sign(C.Arfagem(2f * (tras - frente), forca)) == -Math.Sign(forca), "nariz inclina no sentido correto");
    Check(C.ReservaLateral(forca, true, false) < C.ReservaLateral(0f, false, false), "frenagem consome reserva");
}
Check(C.Tracao(0f, .5f, .9f) == 1f && C.Tracao(19f, .5f, 1f) < C.Tracao(19f, 1f, 1f), "reserva de aceleração e piso");
Check(C.PerdaEmDeriva(22f, 1f, 1f) > C.PerdaEmDeriva(8f, 1f, 1f), "freio de mão dissipa energia");
foreach (float percurso in new[] { .001f, .05f, .45f, 4f, 28f })
foreach (float fracao in new[] { 0f, .03f, .5f, .9f, 1f })
{
    float contato = percurso * fracao, anterior = 1f;
    for (int n = 0; n <= 100; n++)
    {
        float incidencia = n / 100f, k = C.RetencaoNaParede(-incidencia);
        float restante = C.DesvioRestante(percurso, contato, k);
        Check(k >= 0 && k <= anterior && k == C.RetencaoNaParede(incidencia), "energia e simetria na parede");
        Check(contato + restante <= percurso + .00001f && restante >= 0f, "percurso não aumenta");
        if (n == 100 || fracao == 1) Check(restante == 0, "pare ou consuma o curso");
        if (n == 0 && fracao == 0) Check(restante == percurso, "deslize desde a parede");
        anterior = k;
    }
}
foreach (bool forte in new[] { false, true })
{
    byte anterior = 255;
    for (int i = 0; i < 20 * 60; i++)
    {
        float t = i / 60f;
        byte v = C.MarcaDoPneu(t, forte);
        Check(v <= anterior && (t < (forte ? 18f : 10f) || v == 0), "desaparecimento progressivo da marca");
        anterior = v;
    }
    Check(C.MarcaDoPneu(-1f, forte) == 0 && C.MarcaDoPneu(float.NaN, forte) == 0,
        "marca fora de validade");
}
foreach (float dt in new[] { .04f, .075f, .09f, .12f, .16f })
foreach (float speed in new[] { 5f, 15f, 41f, 60f, 77f })
{
    float normal = dt * speed;
    Check(C.EmendarPneu(dt, normal * normal, speed) && !C.EmendarPneu(dt, 80f * 80f, speed),
        "curva válida sem linha após teleporte");
}
Check(!C.EmendarPneu(.2f, 1f, 50f) && !C.EmendarPneu(.05f, 0f, 10f) &&
    !C.EmendarPneu(.11f, float.NaN, 12f), "marca após interrupção ou sem distância");
Console.WriteLine($"{checks} verificações de condução em C# puro, sem PhysX.");
