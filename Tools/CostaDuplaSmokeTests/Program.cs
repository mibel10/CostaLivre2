using System;
using static CostaLivre.CostaDupla;
using CostaLivre;

const float metrosPorPassageiro = 26f;
int verificacoes = 0;
void Verificar(bool c, string descricao)
{
    verificacoes++;
    if (!c) throw new InvalidOperationException(descricao);
}

Amostra Amostrar(bool aPe = true, bool dirige = false, bool noAlvo = false, bool naAlternativa = false,
    bool naPlataforma = false, bool comPassageiro = false, bool noCais = false, bool naTroca = false) =>
    new(true, aPe, dirige, noAlvo, naAlternativa, naPlataforma, comPassageiro, noCais, naTroca);

var balsa = new CostaDupla(Tipo.Balsa, 1);
var parado = Amostrar();
Verificar(balsa.Inscrever(0) && !balsa.Inscrever(0) && balsa.Etapa == Fase.Convite,
    "uma pessoa não inicia a operação nem ocupa duas vagas");
Verificar(balsa.Inscrever(1) && balsa.Etapa == Fase.Estrada, "início da missão em dupla");

bool Usar(CostaDupla atividade, int i, Acao acao) =>
    atividade.Agir(i, atividade.Revisao, acao, apto: true, perto: true, outroNaTroca: true);

Verificar(!balsa.Agir(1, balsa.Revisao, Acao.RotaA, apto: true, perto: false, outroNaTroca: false) &&
    !Usar(balsa, 0, Acao.RotaA), "rota não é marcada fora do rádio nem pelo motorista");
int revisaoAntiga = balsa.Revisao;
Verificar(Usar(balsa, 1, Acao.RotaA) &&
    !balsa.Agir(1, revisaoAntiga, Acao.RotaB, true, true, false), "comando repetido com revisão anterior");
balsa.Avancar(1, Amostrar(noAlvo: true), parado, metrosPorPassageiro);
Verificar(balsa.Trecho == 0, "chegar a pé não confirma o carro de apoio");

void Segundos(CostaDupla run, int segundos, Amostra a, Amostra b)
{
    for (int i = 0; i < segundos; i++) run.Avancar(1, a, b, metrosPorPassageiro);
}

Segundos(balsa, 12, Amostrar(aPe: false, dirige: true, naAlternativa: true), parado);
Verificar(balsa.Rota == 1 && balsa.Trecho == 0, "desvio alternativo conserva o checkpoint");
balsa.Avancar(1, Amostrar(aPe: false, dirige: true, noAlvo: true), parado, metrosPorPassageiro);
Verificar(balsa.Trecho == 1 && balsa.Rota == -1, "marco confirmado pelo carro");
Verificar(Usar(balsa, 0, Acao.Trocar) && balsa.Papel(0) == 0 && Usar(balsa, 1, Acao.Trocar) &&
    balsa.Papel(0) == 1, "troca mútua sem zerar rota");
for (int i = 1; i < Trechos; i++)
{
    Verificar(Usar(balsa, 0, Acao.RotaA), "novo navegador marca o próximo trecho");
    balsa.Avancar(1, parado, Amostrar(aPe: false, dirige: true, noAlvo: true), metrosPorPassageiro);
}
Verificar(balsa.Trecho == Trechos && balsa.Etapa == Fase.Estrada, "estacionamento obrigatório");
balsa.Avancar(1, parado, Amostrar(aPe: false, dirige: true, noAlvo: true), metrosPorPassageiro);
Verificar(balsa.Etapa == Fase.Cais, "estacionou no cais");

var escolta = Amostrar(comPassageiro: true);
var operador = Amostrar(naPlataforma: true);
Verificar(Usar(balsa, 0, Acao.Usar) && Usar(balsa, 1, Acao.Usar), "operar a plataforma e chamar o passageiro");
Segundos(balsa, 30, escolta, parado);
Verificar(balsa.CaminhoPassageiro == .88f && balsa.Embarcados == 0 && balsa.Plataforma == 1,
    "passageiro espera a plataforma e operador ausente do painel não move a carga");
var vista = new Vista();
balsa.Ler(vista, 0);
int antesDaQueda = vista.segundos;
Segundos(balsa, 25, escolta, default);
balsa.Ler(vista, 0);
Verificar(vista.parceiroAusente && vista.segundos == antesDaQueda && vista.embarque == .88f &&
    vista.fase == Fase.Cais, "queda conserva tempo, plataforma e percurso do passageiro");
Segundos(balsa, 17, escolta, operador);
Verificar(balsa.Plataforma == 0f && balsa.CaminhoPassageiro == 1f && Usar(balsa, 1, Acao.Usar),
    "passageiro entra na plataforma e operador libera embarque");
Segundos(balsa, 14, escolta, operador);
Verificar(balsa.Embarcados == 1, "embarque confirmado uma vez");
for (int i = 1; i < Passageiros; i++)
{
    Verificar(Usar(balsa, 0, Acao.Usar) && Usar(balsa, 1, Acao.Usar), "próxima saída da plataforma");
    Segundos(balsa, 23, escolta, operador);
    Verificar(balsa.Embarcados == i && Usar(balsa, 1, Acao.Usar), "cada pessoa exige novo embarque");
    Segundos(balsa, 14, escolta, operador);
}
Verificar(balsa.Etapa == Fase.Despedida, "os sete passageiros chegaram à balsa");
balsa.Avancar(1, Amostrar(noCais: true), parado, metrosPorPassageiro);
Verificar(balsa.Etapa == Fase.Despedida, "os dois precisam chegar ao píer");
balsa.Avancar(1, Amostrar(noCais: true), Amostrar(noCais: true), metrosPorPassageiro);
Verificar(balsa.Etapa == Fase.Pagamento && !Usar(balsa, 0, Acao.Sair), "não se perde conclusão enquanto grava");
balsa.MarcarPaga();
balsa.MarcarPaga();
Verificar(balsa.Etapa == Fase.Concluida, "confirmação idempotente da conclusão");

var tempestade = new CostaDupla(Tipo.Balsa, 2);
tempestade.Inscrever(0);
tempestade.Inscrever(1);
Usar(tempestade, 1, Acao.RotaA);
tempestade.Avancar(1, Amostrar(aPe: false, dirige: true, noAlvo: true), parado, metrosPorPassageiro);
Segundos(tempestade, (int)LimiteBalsa, parado, parado);
Verificar(tempestade.Etapa == Fase.Falhou && Usar(tempestade, 1, Acao.Retomar) &&
    tempestade.Trecho == 1 && tempestade.Etapa == Fase.Estrada, "um atraso permite recomeçar no checkpoint");
Segundos(tempestade, 240, parado, parado);
Verificar(tempestade.Etapa == Fase.Falhou && !Usar(tempestade, 1, Acao.Retomar), "o prazo extra não é ilimitado");

var volta = new CostaDupla(Tipo.Revezamento, 3);
volta.Inscrever(0);
volta.Inscrever(1);
Segundos(volta, MarcosDaVolta, Amostrar(noAlvo: true), parado);
Verificar(volta.Trecho == MarcosDaVolta && volta.Papel(0) == 0, "primeira volta, espera bastão");
volta.Avancar(1, Amostrar(naTroca: true), Amostrar(naTroca: true), metrosPorPassageiro);
Verificar(volta.Papel(1) == 0 && volta.Trecho == 0, "passagem de bastão no posto");
Segundos(volta, MarcosDaVolta, parado, Amostrar(noAlvo: true));
Verificar(volta.Etapa == Fase.Pagamento, "dois corredores completaram a rota");

var entregas = new CostaDupla(Tipo.Entregas, 4);
entregas.Inscrever(0);
entregas.Inscrever(1);
Verificar(Usar(entregas, 0, Acao.Usar) && Usar(entregas, 0, Acao.Usar) &&
    entregas.Etapa == Fase.Caixas && !Usar(entregas, 0, Acao.Usar), "uma cota não conclui a entrega nem é entregue duas vezes");
Verificar(Usar(entregas, 1, Acao.Usar) && Usar(entregas, 1, Acao.Usar) &&
    entregas.Etapa == Fase.Pagamento, "entregas complementares confirmadas");

var troca = new CostaDupla(Tipo.Balsa, 5);
troca.Inscrever(0);
troca.Inscrever(1);
var naTroca = Amostrar(naTroca: true);
Verificar(Usar(troca, 0, Acao.Trocar), "o primeiro jogador confirma a troca");
Segundos(troca, (int)LimiteBalsa, naTroca, naTroca);
Verificar(troca.Etapa == Fase.Falhou && Usar(troca, 1, Acao.Retomar), "o ponto de controle da balsa volta");
Verificar(Usar(troca, 1, Acao.Trocar) && troca.Papel(0) == 0,
    "a troca não reaproveita autorização de antes do checkpoint");
Verificar(Usar(troca, 0, Acao.Trocar) && troca.Papel(0) == 1, "a troca volta a funcionar com ambos confirmando");
Verificar(Usar(troca, 0, Acao.Trocar), "nova solicitação antes de uma queda");
Segundos(troca, 1, naTroca, default);
Segundos(troca, 1, naTroca, naTroca);
Verificar(Usar(troca, 1, Acao.Trocar) && troca.Papel(0) == 1,
    "o retorno do parceiro não reaproveita autorização de antes da queda");
Verificar(Usar(troca, 0, Acao.Trocar) && troca.Papel(0) == 0, "a troca funciona depois da reconexão");

Console.WriteLine($"{verificacoes} verificações da Última Balsa, revezamento e entregas passaram.");
