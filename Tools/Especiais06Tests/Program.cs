using CostaLivre;

int verificacoes = 0;
void Verificar(bool resultado, string descricao)
{
    if (!resultado) throw new Exception(descricao);
    verificacoes++;
}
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

Console.WriteLine($"{verificacoes} verificações do Ensaio. Não toca o áudio do Unity.");
