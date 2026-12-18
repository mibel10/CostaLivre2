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
    !R.ValidarQuadro(new CostaEventoCidadeFrame { tipo = R.Tipos + 1, sequence = 1 }),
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
    TipoEventoCidade.CarnavalOrla,
    TipoEventoCidade.CorreioDoClube,
    TipoEventoCidade.RitmoDaLinha
};
for (int seed = 0; seed <= 20; seed++)
{
    foreach (var anterior in todosTipos)
    {
        var prox = R.ProximoTipo(anterior, seed);
        int val = (int)prox;
        Check(val >= 1 && val <= R.Tipos && prox != anterior, "proximo tipo valido e diferente do anterior");
    }
}

var premio = new CostaPremioEventoSolo();
Check(!premio.Atualizar(1, false, 10f) && premio.Atualizar(1, true, 11f), "só paga após cumprir");
premio.Confirmar(false, 11f);
Check(!premio.Pago && !premio.Atualizar(1, true, 12.99f) && premio.Atualizar(1, false, 13f),
    "falha de gravação retenta após dois segundos, inclusive fora da chegada");
premio.Confirmar(true, 13f);
Check(premio.Pago && !premio.Atualizar(1, true, 80f), "confirma prêmio uma só vez");
Check(!premio.Atualizar(2, false, 81f) && !premio.Pago, "nova ocorrência não herda confirmação");
Check(premio.Atualizar(2, true, 82f) && !premio.Atualizar(0, true, 83f) && !premio.Atualizar(3, false, 84f),
    "prêmio pendente não vaza para evento novo");

var abordagem = new CostaPassagemBlitz();
Check(!abordagem.Atualizar(1, 10, 0, 14, 70, out bool disparou) && disparou, "disparo não conclui a blitz");
Check(!abordagem.Atualizar(1, 15, 0, 14, 69, out disparou) && !disparou, "pose atrasada sem confirmação");
Check(!abordagem.Atualizar(1, 30, 1, 14, 68, out disparou) && !disparou, "host confirmou a perseguição");
Check(abordagem.Atualizar(1, 50, 0, 0, 15, out disparou) && !disparou, "fuga só após o fim da perseguição");
Check(!abordagem.Atualizar(2, R.RaioBlitz, 0, 0, 4, out _), "outra blitz não herda a abordagem");
Check(abordagem.Atualizar(2, R.RaioBlitz + .1f, 0, 0, 4, out _), "quem visitou pode concluir fora do raio");
Check(!abordagem.Atualizar(3, R.RaioBlitz + .1f, 0, 0, 4, out _), "espectador distante não ganha");
Check(!abordagem.Atualizar(2, R.RaioBlitz + .1f, 1, 0, 4, out _), "fora da área ainda procurado não ganha");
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
    diretor.ProximoEm >= R.PrimeiroMin &&
    diretor.ProximoEm <= R.PrimeiroMax,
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
    diretor.ProximoEm >= R.PrimeiroMin &&
    diretor.ProximoEm <= R.PrimeiroMax,
    "Reset volta ao estado inicial");

foreach (int seed in new[] { int.MinValue, -45, 0, 1, 9784, int.MaxValue })
{
    diretor.Reset(seed);
    var anterior = TipoEventoCidade.Nenhum;
    for (int ciclo = 0; ciclo < 32; ciclo++)
    {
        var vistos = new HashSet<TipoEventoCidade>();
        for (int i = 0; i < R.Tipos; i++)
        {
            diretor.Atualizar(diretor.ProximoEm + 1, false, seed);
            var ativo = diretor.CapturarQuadro();
            Check(diretor.Tipo != anterior && vistos.Add(diretor.Tipo), "sem repetição dentro do ciclo e na virada");
            Check(R.ValidarQuadro(ativo) && ativo.recompensa == R.BonusPorEvento(diretor.Tipo), "âncora e prêmio oficiais");
            anterior = diretor.Tipo;
            diretor.Atualizar(R.DuracaoEvento, false, seed);
            Check(diretor.TerminouAgora && diretor.CapturarQuadro() == null, "fim limpa o evento");
        }
        Check(vistos.Count == R.Tipos, "todos os tipos em cada rodada");
    }
}
diretor.Reset(123);
float inicial = diretor.ProximoEm;
diretor.Atualizar(float.NaN, false, 1);
diretor.Atualizar(float.PositiveInfinity, false, 1);
Check(diretor.ProximoEm == inicial, "tempo inválido não atinge sorteio");

var clube = CostaOrlaPorto.Clube;
var correioUrbano = TipoEventoCidade.CorreioDoClube;
Check(CostaRondaUrbana.Orientar(correioUrbano, 1, 33f, 39f, out var entrada) == CostaRondaUrbana.Guia.EntradaSul &&
    entrada.Distancia2(clube.Sul.X, clube.Sul.Z) == 0f, "guiar pelo vão sul");
Check(CostaRondaUrbana.Orientar(correioUrbano, 1, 51f, 46f, out entrada) == CostaRondaUrbana.Guia.EntradaNorte &&
    entrada.Distancia2(clube.Norte.X, clube.Norte.Z) == 0f, "guiar pelo vão norte");
Check(CostaRondaUrbana.Orientar(correioUrbano, 1, clube.X, clube.Z, out var dentro) == CostaRondaUrbana.Guia.Objetivo &&
    dentro.Distancia2(CostaOrlaPorto.Mural.X, CostaOrlaPorto.Mural.Z) == 0f, "mural dentro do clube");
Check(CostaRondaUrbana.Orientar(correioUrbano, 2, clube.X, clube.Z, out var saida) == CostaRondaUrbana.Guia.SaidaNorte &&
    saida.Distancia2(clube.Norte.X, clube.Norte.Z) == 0f, "saída rumo à feira");

foreach (var tipo in new[] { TipoEventoCidade.CorreioDoClube, TipoEventoCidade.RitmoDaLinha })
{
    diretor.Forcar(tipo);
    var quadro = diretor.CapturarQuadro();
    quadro.recompensa++;
    Check(!R.ValidarQuadro(quadro), "crédito divergente");
    quadro = diretor.CapturarQuadro();
    quadro.x += 1;
    Check(!R.ValidarQuadro(quadro), "âncora divergente");
    bool correio = tipo == TipoEventoCidade.CorreioDoClube;
    foreach (int hz in new[] { 10, 30, 45, 60, 90, 120, 240 })
    {
        var ronda = new CostaRondaUrbana();
        float dt = 1f / hz;
        void Amostrar(int indice, int ticks, float v, bool inverter = false, float altura = 0f)
        {
            var alvo = CostaRondaUrbana.Alvo(tipo, indice);
            for (int k = 0; k < ticks; k++)
            {
                float trecho = !correio && indice < 2 ? Math.Min(3f, k * v * dt) : 0f;
                ronda.Avancar(tipo, dt, alvo.X + (indice == 0 ? trecho : 0f), altura,
                    alvo.Z + (indice == 1 ? trecho : 0f), correio != inverter, correio == inverter, v);
            }
        }
        Amostrar(2, 2 * hz, 0);
        Amostrar(0, 2 * hz, 5, inverter: true);
        Amostrar(0, 2 * hz, 5, altura: 2);
        Amostrar(0, 2 * hz, float.NaN);
        if (!correio)
        {
            Amostrar(0, 2 * hz, 0);
            Amostrar(0, 2 * hz, 12.1f);
            Amostrar(0, 2 * hz, -7);
            var parado = CostaRondaUrbana.Alvo(tipo, 0);
            for (int k = 0; k < hz; k++)
                ronda.Avancar(tipo, dt, parado.X, 0f, parado.Z, false, true, 6f);
            Check(ronda.Etapa == 0, "velocímetro sem deslocamento não cruza a faixa");
            ronda.Interromper();
        }
        Check(!ronda.Iniciada, "ordem, altura, veículo e limite de velocidade");
        Amostrar(0, 1, 7);
        Check(ronda.Iniciada, "não perde o início em FPS alto");
        ronda.Avancar(tipo, .5f, quadro.x - 1, 0, quadro.z, correio, !correio, 7);
        Check(!ronda.Iniciada, "quadro longo não vale permanência");
        Amostrar(0, hz, 7);
        Check(ronda.Etapa == 1 && ronda.Sinal(tipo) == 100, "primeira parada");
        Amostrar(1, 2, 7);
        Check(ronda.Sinal(tipo) == 100, "sem teletransporte à segunda");
        Amostrar(2, 3 * hz, 7); // janela fora da primeira e segunda áreas
        Amostrar(1, 2 * hz, 7);
        Check(ronda.Etapa == 2 && ronda.Sinal(tipo) == 200, "segunda parada");
        Amostrar(0, 6 * hz, 5); // tempo de deslocamento fora das duas áreas
        if (!correio)
        {
            Amostrar(2, 2 * hz, 1);
            Check(ronda.Sinal(tipo) == 200, "frear antes da chegada");
        }
        Amostrar(2, hz / 4, 0);
        Check(ronda.Sinal(tipo) is > 200 and < 300, "barra parcial");
        Amostrar(0, 1, 0);
        Check(ronda.Sinal(tipo) == 200, "sair do alvo desfaz permanência");
        int ticks = (int)Math.Ceiling(hz * (correio ? .45d : 1.5d));
        Amostrar(2, ticks - 1, 0);
        Check(!ronda.Completa, "sem antecipar chegada");
        Amostrar(2, 1, 0);
        Check(ronda.Completa && ronda.Sinal(tipo) == CostaRondaUrbana.Entregue, "entrega no mesmo instante em todas as taxas");
        Amostrar(2, 3 * hz, 0);
        Check(ronda.Etapa == 3, "parada terminal não repete progresso");
    }
}

// Bancada cinemática: seguir os três eixos da volta da Linha 02, inclusive
// nos dois limites de velocidade. O teste não substitui colisões do Unity.
foreach (int hz in new[] { 10, 30, 45, 60, 90, 120, 240 })
foreach (float velocidade in new[] { 3f, 7f, 12f })
{
    var ronda = new CostaRondaUrbana();
    float x = 30f, z = 26.75f;
    float dt = 1f / hz;
    void Conduzir(float destinoX, float destinoZ)
    {
        float ox = x, oz = z;
        float metros = Math.Abs(destinoX - x) + Math.Abs(destinoZ - z);
        int n = (int)Math.Ceiling(metros * hz / velocidade);
        for (int i = 1; i <= n; i++)
        {
            x = ox + (destinoX - ox) * i / n;
            z = oz + (destinoZ - oz) * i / n;
            ronda.Avancar(TipoEventoCidade.RitmoDaLinha, dt, x, 0f, z, false, true, velocidade);
        }
    }
    Conduzir(69.25f, 26.75f);
    Check(ronda.Etapa == 1, "passagem na pista sul");
    Conduzir(69.25f, 78.25f);
    Check(ronda.Etapa == 2, "passagem na pista leste");
    Conduzir(39f, 78.25f);
    Check(!ronda.Completa, "não entregar em movimento");
    for (int i = 0; i < 2 * hz; i++)
        ronda.Avancar(TipoEventoCidade.RitmoDaLinha, dt, x, 0f, z, false, true, 0f);
    Check(ronda.Completa, "parada na pista norte");
}

Console.WriteLine($"{checks} checks OK");

var marcador31 = new CostaMarcacaoEvento31();
var evento31 = new CostaEventoCidadeFrame {
    sequence = 31, tipo = (int)TipoEventoCidade.CarnavalOrla,
    restante = 40f, x = 12f, y = 0f, z = 20f, recompensa = 220
};
Check(!marcador31.Atualizar(evento31, false) && marcador31.Atual.HasValue &&
    !marcador31.Marcado, "evento aparece sem substituir GPS pessoal");
Check(marcador31.Marcar(), "evento pode ser marcado explicitamente");
evento31.restante = 11f;
Check(!marcador31.Atualizar(evento31, false) && marcador31.Marcado, "contador não derruba rota do evento");
Check(marcador31.Atualizar(evento31, true) && !marcador31.Marcado, "não carrega GPS do solo para sala");
Check(marcador31.Marcar(), "evento da sala permite GPS");
evento31.restante = 0f;
Check(marcador31.Atualizar(evento31, true) && marcador31.Atual == null && !marcador31.Marcado, "evento encerrado tira apenas o GPS dele");
evento31.restante = 25f;
marcador31.Atualizar(evento31, true);
Check(marcador31.Marcar(), "evento ativo pode ser marcado");
marcador31.LimparMarcacao();
evento31.sequence++;
Check(!marcador31.Atualizar(evento31, true), "trocar evento não limpa destino escolhido depois dele");
evento31.x = float.NaN;
Check(!marcador31.Atualizar(evento31, true) && !marcador31.Marcar(), "coordenada inválida não instala destino");
Console.WriteLine($"Eventos e GPS: {checks} verificações.");
