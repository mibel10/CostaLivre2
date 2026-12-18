using CostaLivre;

var checks = 0;
void Check(bool valid, string label)
{
    if (!valid) throw new InvalidOperationException(label);
    ++checks;
}
bool Near(float a, float b) => MathF.Abs(a - b) < .00001f;
float First(bool walking, bool sprint, bool crouched)
{
    var state = new CostaPulsoDisparo();
    return state.Disparar(0, 0f, .01f, walking, sprint, crouched);
}

var stand = First(false, false, false);
Check(Near(stand, .01f), "first stationary shot retains base spread");
Check(First(true, false, false) > stand, "walking raises spread");
Check(First(true, true, false) > First(true, false, false), "sprinting adds further spread");
Check(First(false, false, true) < stand, "stationary crouch stabilizes");
var pulse = new CostaPulsoDisparo();
var first = pulse.Disparar(3, 1f, .01f, false, false, false);
Check(Near(first, .01f), "first rifle shot");
var firedAgain = pulse.Disparar(3, 1.06f, .01f, false, false, false);
Check(firedAgain > first, "short rifle burst blooms");
for (int i = 0; i < 240; ++i)
{
    var cone = pulse.Disparar(3, 1.1f + .04f * i, .01f, false, false, false);
    Check(cone <= .017801f && cone >= .01f, "rapid shots remain bounded");
}
Check(Near(pulse.Disparar(3, 20f, .01f, false, false, false), stand), "bloom recovers after cease fire");
Check(Near(pulse.Disparar(2, 20.01f, .01f, false, false, false), stand), "changing weapons discards previous bloom");
Check(Near(pulse.Disparar(2, 1f, .01f, false, false, false), stand), "restart/clock reversal clears bloom");
int disparoChecks = checks;
foreach (var dt in new [] { 1f / 120f, 1f / 60f, 1f / 30f, 1f / 15f, .18f })
foreach (var rig in new [] { (k:85f, d:13f), (k:147f, d:17f), (k:190f,d:14f) })
{
    float x = 0f, v = 0f;
    for (int i = 0; i * dt < 4.5f; i++)
    {
        var t = i * dt;
        var alvo = t < 1.1f ? .12f : t < 1.36f ? -.55f : .08f;
        CostaMolaNumerica.Avancar(ref x, ref v, alvo, dt, rig.k, rig.d);
        Check(float.IsFinite(x) && float.IsFinite(v) && x >= -.19f && x <= .25f,
            "implicit suspension step remains physically bounded");
    }
    Check(MathF.Abs(x - .08f) < .004f, "spring settles after a pothole");
}
Console.WriteLine($"{disparoChecks} verificações de dispersão e {checks-disparoChecks} de suspensão passaram.");
int antesDaEspiada = checks;
foreach (long lado in new long[] { long.MinValue, -2, -1, 0, 1, 2, 3, long.MaxValue })
for (int estado = 0; estado < 32; estado++)
{
    bool faca = (estado & 1) != 0, carro = (estado & 2) != 0, agachado = (estado & 4) != 0;
    bool mira = (estado & 8) != 0, ar = (estado & 16) != 0;
    bool esperado = estado == 12 && (lado == -1 || lado == 1 || lado == 2);
    Check(CostaIntencaoDeEspiada.PodeConsultar(lado, faca, carro, agachado, mira, ar) == esperado,
        "only grounded crouched firearm aim with a discrete side gets geometry validation");
}
Console.WriteLine($"{checks-antesDaEspiada} verificações de intenção de cobertura passaram.");

int antesDoRastro = checks;
foreach (float hz in new[] { 10f, 15f, 30f, 60f, 120f, 240f })
foreach (float duracao in new[] { .065f, .10f, .15f })
{
    const float inicio = 10f;
    float ate = inicio + duracao;
    float anterior = 1f;
    for (int i = 0; i <= hz; i++)
    {
        float agora = inicio + i / hz;
        float fase = CostaRastroDeDisparo.Fase(ate, agora, duracao);
        Check(fase >= 0f && fase <= anterior, "rastro encolhe mesmo fora do modo de mira");
        Check((agora >= ate) == (fase == 0f), "rastro expira mesmo pulando a janela inteira");
        anterior = fase;
    }
}
Check(CostaRastroDeDisparo.Fase(1f, 1f, .065f) == 0f, "prazo exato");
Check(CostaRastroDeDisparo.Fase(1f, .5f, 0f) == 0f, "efeito sem duração");
Check(CostaRastroDeDisparo.Fase(1f, .5f, .065f) == 1f, "fase limitada na retomada do relógio");
Console.WriteLine($"{checks-antesDoRastro} verificações do desligamento do rastro passaram.");
