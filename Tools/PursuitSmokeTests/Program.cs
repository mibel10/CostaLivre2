using CostaLivre;
using R = CostaLivre.CostaPerseguicaoRegras;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    checks++;
}

Check(R.Viaturas(0, false) == 0 && R.Viaturas(1, false) == 0 && R.Viaturas(2, false) == 1 && R.Viaturas(4, false) == 4 && R.Viaturas(6, false) == 6, "viaturas por nivel");
Check(R.Viaturas(6, true) == 4 && R.Viaturas(9, false) == 6, "teto mobile e clamp");
Check(R.VelocidadePerseguicao(0, 30f) == 0f, "sem nivel parado");
Check(R.VelocidadePerseguicao(3, 5f) == 10.5f && Math.Abs(R.VelocidadePerseguicao(3, 15f) - 15.75f) < 1e-4f && R.VelocidadePerseguicao(3, 40f) == 20f, "velocidade com teto");
Check(R.JanelaDePit(2f, -1f, 20f, 12f) && !R.JanelaDePit(3f, -1f, 20f, 12f) && !R.JanelaDePit(2f, 1f, 20f, 12f) && !R.JanelaDePit(2f, -1f, 40f, 12f) && !R.JanelaDePit(2f, -1f, 20f, 7f), "janela de pit");
var p = R.CalcularPit(20f, 24f, 1, false);
Check(Math.Abs(p.Lateral - 6.4f) < 1e-4f && Math.Abs(p.Giro - 260f) < 1e-4f && Math.Abs(p.Duracao - .69f) < 1e-4f && Math.Abs(p.Dano - 12f) < 1e-4f, "pit base");
var b = R.CalcularPit(20f, 24f, -1, true);
Check(Math.Abs(b.Lateral + 10.24f) < 1e-3f && Math.Abs(b.Giro + 325f) < 1e-3f && Math.Abs(b.Dano - 19.2f) < 1e-3f, "pit blindado e lado");
Check(R.CalcularPit(60f, 60f, 1, false).Duracao <= R.PitDuracaoMax, "perda de controle limitada");
Check(R.IntensidadePit(.8f, .8f) == 1f && R.IntensidadePit(0f, .8f) == 0f && Math.Abs(R.IntensidadePit(.4f, .8f) - .25f) < 1e-5f && R.IntensidadePit(1f, 0f) == 0f, "intensidade");
Check(R.CamaraLentaPermitida(false, false, true, false) && !R.CamaraLentaPermitida(true, false, true, false) && !R.CamaraLentaPermitida(false, true, true, false) && !R.CamaraLentaPermitida(false, false, false, false) && !R.CamaraLentaPermitida(false, false, true, true), "camera lenta");
Check(R.PitDeJogadorValido(3f, 30f, 15f, 12f, true, 2) && !R.PitDeJogadorValido(3f, 30f, 15f, 12f, false, 2) && !R.PitDeJogadorValido(3f, 30f, 15f, 12f, true, 0) && !R.PitDeJogadorValido(5f, 30f, 15f, 12f, true, 2), "pit de jogador");
Check(R.FolgaDeGiroRede(0f, 260f, .1f) == 0f && Math.Abs(R.FolgaDeGiroRede(.3f, -260f, .1f) - 34f) < 1e-4f, "folga de rede");
var cd = new CostaCooldownPit();
cd.Registrar(1, 7, 10f);
Check(!cd.Pode(1, 8, 15f) && cd.Pode(1, 8, 16f), "cooldown viatura");
Check(!cd.Pode(2, 7, 13.9f) && cd.Pode(2, 7, 14f), "CooldownAlvoCompartilhado");
var sw = new CostaSwatRelogio();
bool chegou = false;
for (int i = 0; i < 210; i++) chegou |= sw.Atualizar(5, true, .1f);
Check(chegou && sw.Chegou && !sw.Atualizar(5, true, .1f), "swat chega uma vez");
sw.Atualizar(4, true, .1f);
Check(!sw.Chegou, "SwatZeraAbaixoDe5");
var sw2 = new CostaSwatRelogio();
for (int i = 0; i < 300; i++) sw2.Atualizar(6, false, .1f);
Check(!sw2.Chegou, "swat so conta em perseguicao");

var validFrame = new CostaPoliceFrame
{
    sequence = 1,
    swatActive = false,
    cars = new[]
    {
        new CostaPoliceCarNet { active = true, blindado = false, siren = true, x = 1f, y = 2f, z = 3f, yaw = 90f, speed = 15f }
    }
};
Check(R.ValidarQuadroPolicial(validFrame), "quadro policial valido");
Check(!R.ValidarQuadroPolicial(null) && !R.ValidarQuadroPolicial(new CostaPoliceFrame { sequence = 2, cars = null }), "quadro policial nulo ou sem carros");
Check(!R.ValidarQuadroPolicial(new CostaPoliceFrame { sequence = 3, cars = new CostaPoliceCarNet[R.MaxViaturas + 2] }), "quadro policial excede limite de viaturas");
Check(
    !R.ValidarQuadroPolicial(new CostaPoliceFrame { cars = new[] { new CostaPoliceCarNet { x = float.NaN } } }) &&
    !R.ValidarQuadroPolicial(new CostaPoliceFrame { cars = new[] { new CostaPoliceCarNet { y = float.PositiveInfinity } } }) &&
    !R.ValidarQuadroPolicial(new CostaPoliceFrame { cars = new[] { new CostaPoliceCarNet { z = float.NegativeInfinity } } }) &&
    !R.ValidarQuadroPolicial(new CostaPoliceFrame { cars = new[] { new CostaPoliceCarNet { yaw = float.NaN } } }) &&
    !R.ValidarQuadroPolicial(new CostaPoliceFrame { cars = new[] { new CostaPoliceCarNet { speed = float.PositiveInfinity } } }),
    "quadro policial rejeita NaN ou infinito");

// A escala de serviço não pode emitir uma rajada de pedidos no mesmo tick.
// Simular a pior distribuição, em que todos os postos precisam de rota.
foreach (bool leve in new[] { false, true })
for (int total = 0; total <= 40; total++)
{
    var turno = new CostaTurnoDaPatrulha();
    int[] usados = new int[total];
    for (int ciclo = 0; ciclo < total + 1; ciclo++)
    {
        int inicio = turno.Iniciar(total, leve);
        Check(inicio >= 0 && inicio < Math.Max(1, total), "índice inicial");
        int tentativas = 0;
        for (int i = 0; i < total; i++)
        {
            if (!turno.Reservar()) continue;
            usados[(i + inicio) % total]++;
            tentativas++;
        }
        Check(tentativas == Math.Min(total, leve ? 3 : 5) && !turno.Reservar(), "orçamento");
    }
    if (total > 0)
        Check(usados.Min() > 0 && usados.Max() - usados.Min() <= 1, "rotação sem fome");
}

foreach (float hz in new float[] { 5, 10, 30, 60, 90, 120, 144 })
for (int inicio = 0; inicio < 16; inicio++)
{
    var ronda = new CostaRondaDeBairro();
    ronda.Iniciar(0, inicio);
    Check(ronda.Ativa && !ronda.Observando && ronda.Ponto == -1, "rumo à vistoria");
    int anterior = -1, pontos = 0;
    float chegadaEm = .25f;
    int n = 0;
    while (ronda.Ativa && n < 10 * hz)
    {
        float agora = ++n / hz;
        bool noLocal = agora >= chegadaEm;
        if (!ronda.Atualizar(agora, noLocal, false)) break;
        if (ronda.Ponto != anterior)
        {
            Check(noLocal && !ronda.Observando && ronda.Ponto == ((inicio + 2 * pontos) & 3), "ponto de observação");
            anterior = ronda.Ponto;
            pontos++;
            chegadaEm = agora + .25f;
        }
        Check(!ronda.Observando || noLocal, "pausa sem chegada");
    }
    Check(!ronda.Ativa && pontos == 2 && n / hz >= 3.87f && n / hz < 6f, "fim da ronda");
    ronda.Iniciar(10f, inicio);
    Check(ronda.Atualizar(11f, true, false) && ronda.Observando, "primeira observação");
    Check(ronda.Atualizar(12f, false, false) && !ronda.Observando, "pausa interrompida");
    Check(ronda.Atualizar(13f, true, false) && ronda.Ponto == -1, "retomar no mesmo ponto");
    Check(!ronda.Atualizar(13.1f, true, true) && !ronda.Ativa, "cancelamento sem resíduo");
    ronda.Iniciar(40f, inicio);
    Check(!ronda.Atualizar(62f, false, false), "prazo esgotado");
    ronda.Iniciar(float.NaN, 0);
    Check(!ronda.Ativa, "tempo inválido");
}

Console.WriteLine($"{checks} checks OK");
