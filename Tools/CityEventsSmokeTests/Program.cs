using CostaLivre;
using R = CostaLivre.CostaEventosCidadeRegras;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    checks++;
}

var validFrame = new CostaEventoCidadeFrame
{
    sequence = 1,
    tipo = (int)TipoEventoCidade.BlitzPolicial,
    restante = 45f,
    x = 0f,
    y = 0f,
    z = 180f,
    recompensa = 250
};
Check(R.ValidarQuadro(validFrame), "quadro valido");
Check(!R.ValidarQuadro(null), "quadro nulo rejeitado");
Check(
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = -1 }) &&
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 4 }),
    "tipo fora do intervalo rejeitado");
Check(
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, restante = -0.1f }) &&
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, restante = R.DuracaoEvento + 1.1f }),
    "restante fora do intervalo rejeitado");
Check(!R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, sequence = -1 }), "sequence negativa rejeitada");
Check(
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, recompensa = -1 }) &&
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, recompensa = 1001 }),
    "recompensa fora do intervalo rejeitada");
Check(
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, x = float.NaN }) &&
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, y = float.PositiveInfinity }) &&
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, z = float.NaN }) &&
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = 1, restante = float.PositiveInfinity }),
    "NaN ou infinito rejeitado");

var todosTipos = new[]
{
    TipoEventoCidade.Nenhum,
    TipoEventoCidade.BlitzPolicial,
    TipoEventoCidade.TemporalOrla,
    TipoEventoCidade.CarnavalOrla
};
for (int seed = 0; seed <= 20; seed++)
{
    foreach (var anterior in todosTipos)
    {
        var prox = R.ProximoTipo(anterior, seed);
        int val = (int)prox;
        Check(val >= 1 && val <= 3 && prox != anterior, "proximo tipo valido e diferente do anterior");
    }
}

var abordagem = new CostaPassagemBlitz();
Check(!abordagem.Atualizar(1, 10, 0, 14, 70, out bool disparou) && disparou, "disparo não conclui a blitz");
Check(!abordagem.Atualizar(1, 15, 0, 14, 69, out disparou) && !disparou, "pose atrasada sem confirmação");
Check(!abordagem.Atualizar(1, 30, 1, 14, 68, out disparou) && !disparou, "host confirmou a perseguição");
Check(abordagem.Atualizar(1, 50, 0, 0, 15, out disparou) && !disparou, "fuga só após o fim da perseguição");
Check(!abordagem.Atualizar(2, R.RaioBlitz, 0, 0, 4, out _), "outra blitz não herda a abordagem");
Check(abordagem.Atualizar(2, R.RaioBlitz + .1f, 0, 0, 4, out _), "fim da blitz fora do raio");
Check(!abordagem.Atualizar(0, 60, 0, 0, 0, out disparou) && !disparou, "sem sequência ativa");
abordagem = default;
Check(!abordagem.Atualizar(1, 20, 0, 0, 30, out _), "reset sem memória da sala antiga");

Check(R.BlitzDisparaPerseguicao(26f, 1, 0f), "blitz dispara por nivel no limite");
Check(R.BlitzDisparaPerseguicao(10f, 0, 11f), "blitz dispara por velocidade no limite");
Check(!R.BlitzDisparaPerseguicao(26.1f, 3, 25f), "blitz nao dispara fora do raio");
Check(!R.BlitzDisparaPerseguicao(10f, 0, 10.9f), "blitz nao dispara sem nivel e abaixo da velocidade");

Check(
    R.BonusPorEvento(TipoEventoCidade.BlitzPolicial) == 250 &&
    R.BonusPorEvento(TipoEventoCidade.TemporalOrla) == 300 &&
    R.BonusPorEvento(TipoEventoCidade.CarnavalOrla) == 220 &&
    R.BonusPorEvento(TipoEventoCidade.Nenhum) == 0,
    "bonus por evento");

Check(R.MultiplicadorAtrito(TipoEventoCidade.BlitzPolicial, 1f) == 1f, "atrito normal fora do temporal");
Check(R.MultiplicadorAtrito(TipoEventoCidade.TemporalOrla, 0f) == 1f, "atrito normal com intensidade zero");
Check(R.MultiplicadorAtrito(TipoEventoCidade.TemporalOrla, -0.5f) == 1f, "atrito clamp inferior");
Check(Math.Abs(R.MultiplicadorAtrito(TipoEventoCidade.TemporalOrla, 1f) - 0.72f) < 1e-5f, "atrito temporal maximo");
Check(Math.Abs(R.MultiplicadorAtrito(TipoEventoCidade.TemporalOrla, 2.5f) - 0.72f) < 1e-5f, "atrito clamp superior");

var diretor = new CostaDiretorEventos(7);
Check(
    diretor.Tipo == TipoEventoCidade.Nenhum &&
    diretor.ProximoEm >= R.IntervaloMin &&
    diretor.ProximoEm <= R.IntervaloMax,
    "estado inicial do diretor");
Check(diretor.CapturarQuadro() == null, "quadro nulo quando nenhum evento ativo");

float proximoInicial = diretor.ProximoEm;
diretor.Atualizar(10f, true, 7);
Check(
    diretor.Tipo == TipoEventoCidade.Nenhum &&
    Math.Abs(diretor.ProximoEm - proximoInicial) < 1e-5f,
    "pausado nao avanca temporizador");

diretor.Atualizar(proximoInicial + 1f, false, 7);
Check(
    diretor.Tipo != TipoEventoCidade.Nenhum &&
    Math.Abs(diretor.Restante - R.DuracaoEvento) < 1e-5f &&
    diretor.Sequencia == 1 &&
    diretor.IniciouAgora &&
    !diretor.TerminouAgora,
    "evento inicia ao ultrapassar ProximoEm");

var quadroAtivo = diretor.CapturarQuadro();
Check(quadroAtivo != null && R.ValidarQuadro(quadroAtivo), "quadro capturado durante evento e valido");

diretor.Atualizar(1f, false, 7);
Check(
    !diretor.IniciouAgora &&
    Math.Abs(diretor.Restante - (R.DuracaoEvento - 1f)) < 1e-5f,
    "IniciouAgora limpa no tick seguinte");

diretor.Atualizar(R.DuracaoEvento, false, 7);
Check(
    diretor.Tipo == TipoEventoCidade.Nenhum &&
    diretor.TerminouAgora &&
    diretor.ProximoEm >= R.IntervaloMin &&
    diretor.ProximoEm <= R.IntervaloMax,
    "evento encerra ao ultrapassar duracao e agenda proximo");

diretor.Forcar(TipoEventoCidade.CarnavalOrla, 45f);
Check(
    diretor.Tipo == TipoEventoCidade.CarnavalOrla &&
    Math.Abs(diretor.Restante - 45f) < 1e-5f &&
    diretor.Sequencia == 2 &&
    diretor.IniciouAgora,
    "Forcar ativa Carnaval imediatamente e incrementa sequencia");

diretor.Reset();
Check(
    diretor.Tipo == TipoEventoCidade.Nenhum &&
    diretor.Sequencia == 0 &&
    diretor.ProximoEm >= R.IntervaloMin &&
    diretor.ProximoEm <= R.IntervaloMax,
    "Reset volta ao estado inicial");

Console.WriteLine($"{checks} checks OK");
