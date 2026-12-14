using System;
using CostaLivre;

int n = 0;
void Check(bool ok) { if (!ok) throw new Exception("Verificação " + n); n++; }
var ritmo = new CostaPulsoMusical(1, 3, 4, 5, 6);
foreach (CostaPulsoMusical.Nivel nivel in Enum.GetValues<CostaPulsoMusical.Nivel>())
foreach (double fps in new[] { 15d, 30, 60, 120 })
foreach (double atraso in new[] { -.2, -.08, 0, .06, .2 })
{
    ritmo.Iniciar(5, .66, nivel, atraso);
    foreach (int batida in new[] { 1, 3, 4, 5, 6 })
    {
        double acertar = 5 + batida * .66 + atraso;
        double frame = Math.Ceiling(acertar * fps) / fps;
        ritmo.Avancar(frame);
        Check(ritmo.Tocar(frame) >= CostaPulsoMusical.Acerto.Bom);
        Check(ritmo.Tocar(frame) < CostaPulsoMusical.Acerto.Bom);
    }
    Check(ritmo.Acertos == 5 && ritmo.Terminou);
}
ritmo.Iniciar(5, .66, CostaPulsoMusical.Nivel.Padrao, 0);
Check(ritmo.Tocar(5.66) == CostaPulsoMusical.Acerto.Perfeito);
ritmo.Avancar(7.25);
Check(ritmo.Combo == 0 && ritmo.MelhorCombo == 1);
Check(ritmo.Tocar(double.NaN) == CostaPulsoMusical.Acerto.Nenhum);
Check(CostaPulsoMusical.Milissegundos(400) == 200);
ritmo.Iniciar(0, .6, CostaPulsoMusical.Nivel.Padrao, 0);
Check(ritmo.Tocar(.6) == CostaPulsoMusical.Acerto.Perfeito && ritmo.Combo == 1);
Check(ritmo.Tocar(.635) == CostaPulsoMusical.Acerto.Nenhum && ritmo.Combo == 1);
Check(ritmo.Tocar(.84) == CostaPulsoMusical.Acerto.Fora && ritmo.Combo == 0);
Check(!CostaPulsoMusical.ShowCompleto(3, 8, 0));
Check(!CostaPulsoMusical.ShowCompleto(2, 16, 8));
Check(!CostaPulsoMusical.ShowCompleto(3, 7, 4));
Check(CostaPulsoMusical.ShowCompleto(3, 8, 4));
Check(CostaPulsoMusical.Segurar(.64f, 2f, 20d) == 0f);
Check(CostaPulsoMusical.Segurar(.15f, .05f, 0d) == .15f);
foreach (int hz in new[] { 15, 30, 45, 60, 90, 120 })
{
    float acumulado = 0;
    for (int i = 0; i <= hz; i++)
        acumulado = CostaPulsoMusical.Segurar(acumulado, 1f / hz, (double)i / hz);
    Check(Math.Abs(acumulado - 1f) < .0001f);
}
Console.WriteLine(n + " verificações de ritmo aprovadas.");
var dio = new CostaDueloDio();
dio.Reiniciar();
for (int i = 0; i < 3; i++)
{
    float x = i == 0 ? 1 : i == 1 ? -1 : 0;
    dio.Observar(i * CostaDueloDio.Intervalo + 2.6, x, true);
    Check(dio.Janela && dio.Revidar() && !dio.Revidar());
}
Check(dio.Venceu && dio.Vitais == 3 && dio.Impactos == 4);
dio.Observar(2.6, 1f, true);
Check(dio.Fase == 2 && !dio.Janela && !dio.Revidar());
dio.Reiniciar();
dio.Observar(2.26, 1, true);
dio.Observar(7.46, -1, true);
dio.Observar(11.8, .8f, true);
Check(dio.SegundoGolpe && dio.Impactos == 3 && dio.Vitais == 2 && !dio.Janela);
dio.Observar(12.1, 0, true);
Check(dio.Antecipacao > 0 && dio.Antecipacao < 1 && !dio.Janela);
dio.Observar(13, 0, true);
Check(!dio.SegundoGolpe && dio.Vitais == 2 && dio.Janela && dio.Revidar());
dio.Reiniciar();
dio.Observar(CostaDueloDio.Duracao, 0, false);
Check(!dio.Venceu && dio.Vitais == 0 && dio.Encerrado);
Console.WriteLine(n + " verificações incluindo o duelo aprovadas.");
var calib = new CostaCalibracaoRitmica();
calib.Iniciar(100);
Check(!calib.Tocar(100));
Check(!calib.Estimar(out _));
for (int i = 1; i < 11; i++)
{
    double t = 100 + i * CostaCalibracaoRitmica.Periodo + (i % 2 == 0 ? .074 : .086);
    Check(calib.Tocar(t));
    Check(!calib.Tocar(t + .04));
}
Check(calib.Estimar(out int milis) && milis == 80);
calib.Iniciar(200);
for (int i = 1; i < 11; i++)
    Check(calib.Tocar(200 + i * CostaCalibracaoRitmica.Periodo + (i % 2 == 0 ? -.13 : .13)));
Check(!calib.Estimar(out _));
Console.WriteLine(n + " verificações incluindo calibração aprovadas.");

// Reproduz o controlador de tempo e de pontuação usado na cena inteira, sem Unity.
var palco = new CostaDesafioDeRitmo();
int partidas = 0;
foreach (var missao in Enum.GetValues<CostaDesafioDeRitmo.Missao>())
foreach (int hz in new[] { 15, 30, 45, 60, 120 })
foreach (string falha in new[] { "normal", "sem faixa", "reinício", "congelou", "saltou", "inválido" })
{
    var marcacao = new CostaDesafioDeRitmo.Marcacao { intervalo = 2f / 3f, pontoNaFaixa = 0f };
    palco.Iniciar(missao, marcacao, 500, 8700);
    Check(palco.UsaDsp && !palco.Encerrado && palco.Acertos == 0 && palco.Duelo.Respostas == 0);
    if (falha == "sem faixa") palco.UsarPistasVisuais();
    bool monotono = true;
    for (int quadro = 0; quadro <= 80 * hz && !palco.Encerrado; quadro++)
    {
        double t = (double)quadro / hz;
        double dsp = t < 6 ? 500 + t : falha switch
        {
            "reinício" => t - 6, "congelou" => 506, "saltou" => 9300 + t,
            "inválido" => double.NaN, _ => 500 + t
        };
        double antes = palco.Decorrido;
        palco.Atualizar(dsp, 8700 + t);
        monotono &= palco.Decorrido >= antes && palco.Decorrido - antes <= 1d / hz + 1e-8;
        if (missao == CostaDesafioDeRitmo.Missao.Pose)
        {
            double fase = (palco.Decorrido - palco.EntradaDaFaixa) / CostaDueloDio.Intervalo;
            palco.ObservarPose(new UnityEngine.Vector3(fase < 1 ? 1 : fase < 2 ? -1 : 0, 0, 0));
            if (palco.Duelo.Janela) palco.Duelo.Revidar();
        }
        else
        {
            palco.OcuparMarca(palco.MarcaAtual, (float)(palco.Decorrido - antes));
            if (palco.Decorrido >= palco.ProximaBatida) palco.MarcarBatida();
        }
    }
    Check(monotono && palco.Encerrado && palco.Etapa == CostaDesafioDeRitmo.Fase.Resultado);
    Check(palco.UsaDsp == (falha == "normal"));
    Check(palco.Venceu && (missao == CostaDesafioDeRitmo.Missao.Pose
        ? palco.Duelo.Respostas == 3 : palco.Acertos == 16 && palco.Formacoes == 3));
    palco.Cancelar();
    double fim = palco.Decorrido;
    palco.Atualizar(9000, 9500);
    Check(!palco.Ativo && palco.Decorrido == fim);
    partidas++;
}
palco.Iniciar(CostaDesafioDeRitmo.Missao.Refrao,
    new CostaDesafioDeRitmo.Marcacao { entrada = float.NaN, intervalo = float.NaN }, 100, 300);
palco.Atualizar(103, 303);
palco.Atualizar(107, 307); // Travou a renderização, mas não o DSP.
Check(palco.UsaDsp && palco.Decorrido == 7 && double.IsFinite(palco.FimDaFaixa));
palco.Atualizar(105, 305);
Check(palco.Decorrido == 7);
palco.Atualizar(200, 400);
Check(palco.Encerrado && !palco.Venceu);
palco.Iniciar(CostaDesafioDeRitmo.Missao.Pose, null, double.NaN, double.NaN);
palco.Atualizar(0, 85);
palco.Atualizar(0, 86);
Check(!palco.UsaDsp && palco.Decorrido == 1);
Console.WriteLine($"{n} verificações, incluindo {partidas} execuções completas de desafio com relógios injetados.");
