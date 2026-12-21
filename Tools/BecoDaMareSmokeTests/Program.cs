using Feira = CostaLivre.CostaFeiraDoBeco;
using Etapa = CostaLivre.CostaFeiraDoBeco.Etapa;
using Resultado = CostaLivre.CostaFeiraDoBeco.Resultado;

int passou = 0;
void Exige(bool condicao, string erro)
{
    if (!condicao) throw new Exception(erro);
    passou++;
}

for (int i = 0; i < 24 * 60; i++)
    Exige(Feira.Abre(i / 60f) == (i < 5 * 60 || i >= 18 * 60), "Horário em minuto " + i);
foreach (float h in new[] { -1f, 24f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
    Exige(!Feira.Abre(h), "Horário inválido não abre");

var feira = new Feira();
var gravacoes = 0;
var gravou = false;
bool Gravar()
{
    gravacoes++;
    return gravou;
}
Resultado Usar(Etapa e, bool pronto = false)
{
    var p = Feira.Ponto(e);
    return feira.Usar(p.x, p.y, p.z, pronto, Gravar);
}
foreach (var e in Enum.GetValues<Etapa>())
{
    var p = Feira.Ponto(e);
    Exige(Feira.Perto(e, p.x, p.y, p.z), "A interação usa o chão do alvo");
    Exige(!Feira.Perto(e, p.x, p.y + 1.2f, p.z), "Não ativa de outro nível");
    Exige(!Feira.Perto(e, float.NaN, p.y, p.z), "Poses inválidas rejeitadas");
    foreach (var outra in Enum.GetValues<Etapa>())
    {
        var o = Feira.Ponto(outra);
        Exige(Feira.Perto(e, o.x, o.y, o.z) == (e == outra), "Alvos distintos");
    }
}
Exige(Usar(Etapa.SegundoPoste) == Resultado.Nada && gravacoes == 0, "Não queima etapas");
Exige(Usar(Etapa.Conversa) == Resultado.Comecou && feira.Ativa, "Conversa abre a feira");
Exige(Usar(Etapa.PrimeiroPoste) == Resultado.Nada, "Faltam as lanternas do bar");
Exige(Usar(Etapa.Bar) == Resultado.Pegou && feira.Proximo == Etapa.PrimeiroPoste, "Caixa do bar");
Exige(Usar(Etapa.PrimeiroPoste) == Resultado.PrimeiroAceso, "Primeiro poste");
Exige(Usar(Etapa.SegundoPoste) == Resultado.FalhaAoGuardar &&
    feira.Proximo == Etapa.SegundoPoste && gravacoes == 1, "Falha não conclui nem perde o percurso");
gravou = true;
Exige(Usar(Etapa.SegundoPoste) == Resultado.Concluiu && !feira.Ativa && gravacoes == 2, "Disco confirmou");
foreach (var e in Enum.GetValues<Etapa>())
    Exige(Usar(e, pronto: true) == (e == Etapa.Conversa ? Resultado.Cumprimento : Resultado.Nada) &&
        gravacoes == 2 && !feira.Ativa, "Atividade concluída não grava nem reinicia");
Exige(Usar(Etapa.Conversa) == Resultado.Comecou, "Outro slot é independente");
feira.Cancelar();
Exige(!feira.Ativa && feira.Proximo == Etapa.Conversa, "Saída ou amanhecer reseta apenas o percurso");
Console.WriteLine($"{passou} verificações da Feira do Beco da Maré passaram.");
