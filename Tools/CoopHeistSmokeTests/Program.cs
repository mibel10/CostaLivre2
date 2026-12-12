using CostaLivre;
using R = CostaLivre.CostaHeistCoopRegras;

int checks = 0;
void Check(bool ok, string label)
{
    if (!ok) throw new Exception(label);
    checks++;
}

// 1. NivelDeFuga(membros, forcada)
Check(
    R.NivelDeFuga(-1, false) == 0 &&
    R.NivelDeFuga(0, false) == 0 &&
    R.NivelDeFuga(0, true) == 0,
    "nivel de fuga zero quando membros <= 0");
Check(
    R.NivelDeFuga(1, true) == 3 &&
    R.NivelDeFuga(2, true) == 3 &&
    R.NivelDeFuga(3, true) == 5 &&
    R.NivelDeFuga(4, true) == 5,
    "nivel de fuga forcada por quantidade de membros");
Check(
    R.NivelDeFuga(1, false) == 2 &&
    R.NivelDeFuga(2, false) == 2 &&
    R.NivelDeFuga(3, false) == 2 &&
    R.NivelDeFuga(4, false) == 2,
    "nivel de fuga furtiva");

// 2. AjustarPitParaPapel(basePit, motoristaNaFuga)
var basePit = new PitImpulso(10f, -200f, 0.7f, 15f);
var pitMotorista = R.AjustarPitParaPapel(basePit, true);
Check(
    Math.Abs(pitMotorista.Lateral - 6.5f) < 1e-4f &&
    Math.Abs(pitMotorista.Giro - (-130f)) < 1e-4f &&
    Math.Abs(pitMotorista.Duracao - 0.7f) < 1e-4f &&
    Math.Abs(pitMotorista.Dano - 15f) < 1e-4f,
    "ajuste de pit para motorista reduz lateral e giro em 65%");
var pitOutro = R.AjustarPitParaPapel(basePit, false);
Check(
    Math.Abs(pitOutro.Lateral - 10f) < 1e-4f &&
    Math.Abs(pitOutro.Giro - (-200f)) < 1e-4f &&
    Math.Abs(pitOutro.Duracao - 0.7f) < 1e-4f &&
    Math.Abs(pitOutro.Dano - 15f) < 1e-4f,
    "ajuste de pit sem motorista mantem campos inalterados");

// 3. JanelaCoordenadaMs(temOperador)
Check(
    R.JanelaCoordenadaMs(false) == 20000L &&
    R.JanelaCoordenadaMs(true) == 25000L,
    "janela coordenada com e sem operador");

// 4. AlertaVigiaAtivo(eVigia, emFugaOuExecucao, distanciaViatura, swatAtiva)
Check(
    !R.AlertaVigiaAtivo(false, true, 10f, true) &&
    !R.AlertaVigiaAtivo(true, false, 10f, true) &&
    !R.AlertaVigiaAtivo(false, false, 10f, false),
    "alerta vigia inativo fora de papel ou fase");
Check(
    R.AlertaVigiaAtivo(true, true, 120f, true) &&
    R.AlertaVigiaAtivo(true, true, 0f, true),
    "alerta vigia ativo quando swat ativa independente da distancia");
Check(
    R.AlertaVigiaAtivo(true, true, 1f, false) &&
    R.AlertaVigiaAtivo(true, true, 45f, false),
    "alerta vigia ativo dentro do raio sem swat");
Check(
    !R.AlertaVigiaAtivo(true, true, 0f, false) &&
    !R.AlertaVigiaAtivo(true, true, -5f, false) &&
    !R.AlertaVigiaAtivo(true, true, 45.01f, false),
    "alerta vigia inativo fora do raio sem swat");

// 5. BonusEquipeIntacta(premioBase, membros, temApoio, semBaixas)
Check(
    R.BonusEquipeIntacta(4000, 1, true, true) == 0 &&
    R.BonusEquipeIntacta(4000, 2, false, true) == 0 &&
    R.BonusEquipeIntacta(4000, 2, true, false) == 0 &&
    R.BonusEquipeIntacta(0, 2, true, true) == 0 &&
    R.BonusEquipeIntacta(-100, 2, true, true) == 0,
    "bonus equipe intacta zerado quando requisitos nao atendidos");
Check(
    R.BonusEquipeIntacta(4000, 2, true, true) == 600 &&
    R.BonusEquipeIntacta(4600, 4, true, true) == 690,
    "bonus equipe intacta 15% inteiro");

Console.WriteLine($"{checks} checks OK");
