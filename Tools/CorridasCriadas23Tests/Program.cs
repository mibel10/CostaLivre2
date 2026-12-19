using System;
using System.Buffers.Binary;
using System.IO;
using CostaLivre;
using Banco = CostaLivre.CostaCorridasCriadas23;
using Ponto = CostaLivre.CostaCorridasCriadas23.Ponto;
using Resultado = CostaLivre.CostaCorridasCriadas23.Corrida.Resultado;

int casos = 0;
void Conferir(bool ok, string nome) { if (!ok) throw new Exception(nome); casos++; }
Ponto P(float x, float z = 0, float y = 0) => new(x, y, z);
var banco = new Banco();
var pista = banco.Pistas[0];
Conferir(!pista.Jogavel && !pista.Desfazer(), "rascunho vazio");
Conferir(pista.Adicionar(P(0)) && !pista.Adicionar(P(11.99f)) && pista.Adicionar(P(12)), "distância mínima");
Conferir(!pista.Adicionar(P(float.NaN)) && !pista.Adicionar(P(float.PositiveInfinity)) &&
    !pista.Adicionar(P(146)) && !pista.Adicionar(P(40, y:31)), "limites, NaN e infinito");
Conferir(pista.Adicionar(P(24)) && pista.Jogavel, "3 pontos válidos");
pista.CiclarVoltas();
Conferir(pista.Voltas == 2, "duas voltas");
byte[] dados = banco.Serializar(-1,null);
var lido = Banco.Ler(dados);
Conferir(lido != null && lido.Pistas[0].Voltas == 2 && lido.Pistas[0].Pontos[2].X == 24 &&
    !lido.Pistas[1].Jogavel, "slots e voltas persistem sem afetar outros slots");
Conferir(Banco.Ler(dados.AsSpan(0,dados.Length-1).ToArray()) == null, "payload truncado");
Conferir(Banco.Ler(new byte[2048]) == null, "payload maior que o máximo");
Array.Resize(ref dados, dados.Length + 1);
Conferir(Banco.Ler(dados) == null, "lixo no final é rejeitado");
dados = banco.Serializar(-1,null);
dados[4] = 0;
Conferir(Banco.Ler(dados) == null, "zero voltas no arquivo");
dados[4] = 2; dados[5] = 25;
Conferir(Banco.Ler(dados) == null, "contagem inválida");
dados[5] = 3;
BinaryPrimitives.WriteInt32LittleEndian(dados.AsSpan(6), BitConverter.SingleToInt32Bits(float.NaN));
Conferir(Banco.Ler(dados) == null, "NaN salvo");

var racha = new Banco.Corrida(pista);
void Ir(float x, float tempo = .125f, float y=0) => racha.Avancar(P(x,y:y),tempo);
Ir(-7); Ir(7); // atravessa a largada sem parar no círculo.
Conferir(racha.Estado == Resultado.Correndo && racha.Indice == 1 && racha.Tempo > 0, "largada por trajetória");
Ir(17); Ir(28);
Conferir(racha.Ativa && racha.Indice == 0 && racha.Volta == 1, "não conta volta antes de voltar à largada");
Ir(16); Ir(5); Ir(-5);
Conferir(racha.Ativa && racha.Indice == 1 && racha.Volta == 2, "fecha a primeira volta");
Ir(6); Ir(18); Ir(28); Ir(17); Ir(5); Ir(-5);
Conferir(racha.Estado == Resultado.Concluida && racha.Tempo is > 1 and < 2, "conclui duas voltas no tempo");
float fim = racha.Tempo; Ir(10);
Conferir(racha.Tempo == fim, "ignora avanço após conclusão");

var direta = new Banco.Pista();
direta.Adicionar(P(0)); direta.Adicionar(P(12)); direta.Adicionar(P(24));
racha = new Banco.Corrida(direta); Ir(-5); Ir(28,.4f);
Conferir(racha.Estado == Resultado.Concluida && Math.Abs(racha.Tempo - .4f * 24f / 33f) < .0001f,
    "múltiplos portões ordenados no mesmo quadro e tempo proporcional");
racha = new Banco.Corrida(direta); Ir(-5); Ir(35,.016f);
Conferir(racha.Estado == Resultado.Interrompida, "teleporte não vale chegada");
racha = new Banco.Corrida(direta); Ir(-5,y:6); Ir(5,y:6);
Conferir(racha.Estado == Resultado.Aguardando, "viaduto acima do ponto não pontua");
racha = new Banco.Corrida(direta); Ir(-6); Ir(5);
float parcial=racha.Tempo; racha.PausarAmostra(); Ir(23);
Conferir(racha.Indice == 1 && racha.Tempo > parcial, "pausa não cria passagem falsa");
racha.Cancelar(); Ir(12);
Conferir(!racha.Ativa, "saída impede progresso");
racha = new Banco.Corrida(direta); Ir(0); Ir(0);
Conferir(racha.Estado == Resultado.Aguardando, "começar parado dentro da largada exige nova travessia");
Ir(-6); Ir(2);
Conferir(racha.Estado == Resultado.Correndo && racha.Indice == 1, "sair e cruzar a largada inicia");
float antesDaPausa = racha.Tempo;
racha.PausarAmostra(); Ir(12); Ir(12);
Conferir(racha.Indice == 1 && racha.Tempo > antesDaPausa,
    "voltar da pausa dentro da baliza não concede ponto e o relógio volta");
Ir(18);
Conferir(racha.Indice == 1, "sair da baliza não vale cruzamento");
Ir(12);
Conferir(racha.Indice == 2, "reentrar na baliza valida o ponto");
Ir(24, .65f); Ir(24);
Conferir(racha.Ativa && racha.Indice == 2, "quadro longo não deixa validação fantasma no quadro seguinte");
Ir(30); Ir(24);
Conferir(racha.Estado == Resultado.Concluida, "chegada válida após nova travessia");

Conferir(Banco.Cruzou(P(-9,4),P(9,4),P(0),0,out float t) && Math.Abs(t-.5f)<.00001f, "tangência");
Conferir(!Banco.Cruzou(P(-9,4.01f),P(9,4.01f),P(0),0,out _), "quase toque");
Conferir(Banco.Cruzou(P(0,y:6),P(0,y:0),P(0),0,out t) && Math.Abs(t-.6f)<.00001f, "corte em altura");
string raiz = Path.Combine(Path.GetTempPath(), "cl2-corridas23-" + Guid.NewGuid().ToString("N"));
try
{
    string salva = Path.Combine(raiz,"pistas");
    var writer = new CostaArquivoTransacional(salva);
    Conferir(writer.Ler(Banco.Ler)==null && !writer.EncontrouGeracao, "instalação sem dados");
    Conferir(writer.Gravar(banco.Serializar(-1,null)), "grava geração inicial");
    var stale = new CostaArquivoTransacional(salva);
    Conferir(stale.Ler(Banco.Ler).Pistas[0].Voltas==2, "reabrir arquivo real");
    Conferir(writer.Gravar(banco.Serializar(0,direta)), "grava geração editada");
    Conferir(stale.GravarComDiagnostico(banco.Serializar(-1,null))==CostaArquivoTransacional.Gravacao.ConflitoDeBase,
        "segunda instância não sobrescreve edições novas");
    Conferir(new CostaArquivoTransacional(salva).Ler(Banco.Ler).Pistas[0].Voltas==1,
        "edita, fecha e reabre sem perder pista");
    File.WriteAllBytes(salva+".1", new byte[10]);
    Conferir(new CostaArquivoTransacional(salva).Ler(Banco.Ler).Pistas[0].Voltas==2,
        "arquivo novo corrompido recua à geração confirmada anterior");
}
finally { if (Directory.Exists(raiz)) Directory.Delete(raiz, recursive:true); }
Console.WriteLine($"{casos}/{casos} verificações de pistas, persistência, voltas e passagem em alta velocidade.");
