using CostaLivre;

int verificacoes = 0;
void Verificar(bool resultado, string descricao)
{
    if (!resultado) throw new Exception(descricao);
    verificacoes++;
}
foreach (int hz in new[] { 24, 30, 60, 90, 120, 144 })
foreach (double ritmo in new[] { .75d, 1d })
{
    var duelo = new CostaDueloDio();
    duelo.Reiniciar();
    Verificar(duelo.Vitais == 3 && !duelo.Revidar() && !duelo.Venceu, "entrada não gera contra-ataque");
    for (int quadro = 1; !duelo.Encerrado && quadro < 6000; quadro++)
    {
        double tempo = quadro * ritmo / hz;
        int fase = Math.Min(2, (int)(tempo / CostaDueloDio.Intervalo));
        int x = fase == 0 ? 1 : fase == 1 ? -1 : 0;
        duelo.Observar(tempo, x, true);
        if (!duelo.Janela) continue;
        Verificar(duelo.Revidar() && !duelo.Revidar(), "uma resposta por janela");
        Verificar(!duelo.Venceu, "resultado só quando o relógio termina");
    }
    Verificar(duelo.Encerrado && duelo.Venceu && duelo.Perfeito && duelo.Impactos == 4,
        "três rodadas e quatro pulsos, com o ritmo normal e assistido");
}

var par = new CostaDueloDio();
par.Reiniciar();
par.Observar(2.25d, 1f, true);
par.Observar(2.50d, 1f, true);
Verificar(par.Revidar(), "a primeira resposta continua jogável");
par.Observar(7.45d, -1f, true);
par.Observar(7.80d, -1f, true);
Verificar(par.Revidar(), "a segunda resposta continua jogável");
par.Observar(11.75d, 0f, true);
Verificar(par.SegundoGolpe && !par.Janela && !par.Revidar(), "não revida antes do segundo pulso");
par.Observar(12.65d, 1f, true);
par.Observar(12.90d, 0f, true);
Verificar(par.Vitais == 2 && !par.Perfeito && par.Revidar(), "errar um pulso tem consequência, mas permite recuperação");
par.Observar(CostaDueloDio.Duracao, 0f, true);
Verificar(par.Venceu, "o ritmo ainda pode ser recuperado");

var perdido = new CostaDueloDio();
perdido.Reiniciar();
perdido.Observar(2.6d, 1f, true);
Verificar(perdido.Vitais == 2, "amostra tardia não corrige pulso passado");
perdido.Observar(double.NaN, 1f, true);
perdido.Observar(1d, 1f, true);
Verificar(perdido.Vitais == 2 && perdido.Impactos == 1, "entrada inválida não redefine o relógio");
perdido.Observar(40, float.NaN, true);
Verificar(perdido.Encerrado && perdido.Vitais == 0 && !perdido.Revidar(),
    "salto de relógio não inventa vitória e encerra quando acaba a vida");
Verificar(!CostaDueloDio.NaFaixaSegura(8, 0f) && !CostaDueloDio.NaFaixaSegura(0, 2f),
    "faixa ou posição inválida nunca dá ponto");

var ensaio = new CostaEnsaioEspecial();
ensaio.Reiniciar();
Verificar(!ensaio.Tocar(3, 3) && !ensaio.Tocar(1, 0) && ensaio.Pontos == 0, "tecla inválida ou nota errada");
for (int i = 0; i < 24; i++)
{
    Verificar(ensaio.Pulso == i, "contador ou andamento fora do compasso");
    Verificar(ensaio.Tocar(i % 3, i % 3) && !ensaio.Tocar(i % 3, i % 3), "uma nota confirmada por batida");
    ensaio.Avancar((i + 1) * .68d - ensaio.Tempo + .00001d, .68d, 24);
}
Verificar(ensaio.Finalizou && ensaio.Pontos == 24 && !ensaio.Tocar(0, 0), "fechamento sem nota extra");
ensaio.Reiniciar();
ensaio.Avancar(1d, double.NaN, 24);
ensaio.Avancar(.10d, .68d, 24);
Verificar(!ensaio.Finalizou && ensaio.Pulso == 0 && ensaio.Pontos == 0, "reinício e amostra inválida");

Console.WriteLine($"{verificacoes} verificações do Duelo e do Ensaio. Não renderiza a cena ou toca o áudio do Unity.");
