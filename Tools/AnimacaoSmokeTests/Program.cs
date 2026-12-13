using CostaLivre;
int total = 0;
void Exigir(bool ok, string teste)
{
    total++;
    if (!ok) throw new InvalidOperationException(teste);
}
static float Ciclico(float a, float b) => Math.Abs(a - b - MathF.Round(a - b));
foreach (int hz in new[] { 15, 24, 30, 45, 60, 90, 120, 144 })
{
    foreach (int salto in new[] { 1, 2, 3, 4 })
    foreach (int ator in new[] { -111, -7, 0, 1, 2, 3 })
    foreach (bool leve in new[] { true, false })
    {
        var pose = new CostaRitmoDaPose();
        float soma = 0, ultima = 0;
        int anterior = 0;
        for (int quadro = 0; quadro <= hz * 4; quadro += salto)
        {
            if (!pose.Avancar(quadro, ator, (double)quadro / hz, 1f / hz, 80f * 80f,
                false, leve, out float delta)) continue;
            Exigir(quadro - anterior <= 6, "congelou em paridade fixa");
            if (quadro != 0) soma += delta;
            anterior = quadro;
            ultima = (float)quadro / hz;
        }
        Exigir(Math.Abs(soma - ultima) <= .0001f,
            $"tempo não acumulado {hz}/{salto}/{ator}/{soma}/{ultima}");
        Exigir(pose.Avancar(10000, ator, 1000, 1f / hz, 100, false, leve, out float pausa)
            && pausa <= .1f, "retorno de pausa longa");
    }
    foreach (bool escalada in new[] { false, true })
    {
        float ultimo = 0f;
        for (int frame = 0; frame <= hz; frame++)
        {
            float t = (float)frame / hz;
            float p = CostaPassada.ApoioDeTravessia(t, escalada);
            Exigir(p >= 0f && p <= 1f && (frame != 0 && frame != hz || p == 0f), "apoio sem saltos");
            Exigir(Math.Abs(p - ultimo) <= 12f / hz, "inclinação brusca");
            ultimo = p;
            Exigir(CostaPassada.AproximacaoDaPorta(0f,t) == CostaPassada.NoClipe(0f,false), "passo sem deslocamento");
        }
    }
}
for (int i = 0; i < 1000; ++i)
{
    float ciclo = i / 1000f;
    float andar = CostaPassada.FaseDirecional(ciclo, 0, .48f);
    float correr = CostaPassada.FaseDirecional(ciclo, 0, 1f);
    Exigir(Ciclico(andar, CostaPassada.NoClipe(ciclo, false)) < .000001f, "apoio na caminhada");
    Exigir(Ciclico(correr, CostaPassada.NoClipe(ciclo, true)) < .000001f, "apoio na corrida");
    float antes = CostaPassada.FaseDirecional(.7f, 0f, ciclo);
    float depois = CostaPassada.FaseDirecional(.7f, 0f, ciclo + .001f);
    Exigir(Ciclico(antes, depois) < .001f, "salto ao trocar de marcha");
    Exigir(CostaPassada.Apoio(ciclo, true, 0) * CostaPassada.Apoio(ciclo, true, 1) == 0f, "duplo apoio aéreo");
}
Exigir(CostaPassada.AjusteDaPorta(true,.29f) == 0f && CostaPassada.AjusteDaPorta(false,1f) == 0f &&
    CostaPassada.AjusteDaPorta(true,.42f) == 1f, "transição da maçaneta");
Console.WriteLine($"{total} verificações de cadência, passadas, porta e parkour passaram.");
