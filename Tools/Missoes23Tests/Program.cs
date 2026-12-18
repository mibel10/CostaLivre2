using System;
using System.Globalization;
using CostaLivre;
using static CostaLivre.CostaCriacaoMissoes23;

int n = 0;
void Confere(bool ok, string msg) { if (!ok) throw new Exception(msg); n++; }
var d = new CostaCriacaoMissoes23();
Confere(!d.Comecar(), "empty");
Confere(!d.Adicionar(new Marco(float.NaN, 0, 0, Objetivo.Chegar)), "nonfinite");
Confere(!d.Adicionar(new Marco(0, 361, 0, Objetivo.Chegar)), "world cap");
Confere(d.Adicionar(new Marco(40.5f, 2.7f, -13.9f, Objetivo.Chegar)), "first");
Confere(!d.Adicionar(new Marco(41, 5, -13, Objetivo.Observar)), "overlap");
Confere(!d.Comecar(), "single");
Confere(d.Adicionar(new Marco(47, 2.7f, -13, Objetivo.Observar)), "second");
Confere(d.Mover(1, -1) && d.Este(0).Tipo == Objetivo.Observar && d.Mover(0, 1), "ordered moves");
Confere(!d.Mover(0, -1) && !d.Remover(5), "indices");
d.CiclarTempo();
CultureInfo.CurrentCulture = new CultureInfo("pt-BR");
var texto = d.Gravar();
Confere(TentarLer(texto, out var rec) && rec.Gravar() == texto && rec.Tempo == 60, "international save round trip");
Confere(rec.Comecar(), "start");
Confere(rec.Passo(.2f, 47, 2.7f, -13, true) == Resultado.Nenhum, "ordered");
Confere(rec.Passo(.2f, 40.5f, 11, -13.9f, true) == Resultado.Nenhum, "another floor");
Confere(rec.Passo(.2f, 40.5f, 2.7f, -13.9f, false) == Resultado.Nenhum, "vehicles don't validate");
Confere(rec.Passo(.2f, 40.5f, 2.7f, -13.9f, true) == Resultado.Objetivo, "first goal");
for(int i = 0; i < 11; i++)
    Confere(rec.Passo(.25f, 47, 2.7f, -13, true) == Resultado.Nenhum, "dwell 2.75 s");
Confere(rec.Passo(.25f, 80, 1, 40, true) == Resultado.Nenhum, "leaving resets dwell");
Confere(rec.Passo(0f, 47, 2.7f, -13, true) == Resultado.Nenhum, "paused");
for(int i = 0; i < 11; i++)
    Confere(rec.Passo(.25f, 47, 2.7f, -13, true) == Resultado.Nenhum, "new dwell");
Confere(rec.Passo(.25f, 47, 2.7f, -13, true) == Resultado.Concluida && !rec.Ativa, "success");
Confere(rec.Passo(.25f, 47, 2.7f, -13, true) == Resultado.Nenhum && rec.Ultimo == Resultado.Concluida, "terminal");
Confere(rec.Comecar(), "retry");
for (int i = 0; i < 239; i++) rec.Passo(.25f, 0, 0, 0, true);
Confere(rec.Passo(.25f, 0, 0, 0, true) == Resultado.Esgotada && !rec.Ativa, "time out");
Confere(rec.Comecar() && rec.Cancelar() == Resultado.Cancelada && !rec.Ativa, "cancel");

foreach(string ruim in new[] { "", "X23|0", "M23|-1", "M23|61", "M23|60|3,1,2,3", "M23|60|0,NaN,0,0",
    "M23|60|0,Infinity,0,0", "M23|60|0,0,361,0", "M23|60|0,0,0,5001",
    "M23|60|0,1,2,3|1,2,2,3", "M23|60|", new string('X',1101) })
    Confere(!TentarLer(ruim, out _), "reject invalid: "+ ruim[..Math.Min(ruim.Length, 48)]);
d.Limpar();
for (int i = 0; i < Maximo; i++)
    Confere(d.Adicionar(new Marco(i * 8, 0, 0, Objetivo.Chegar)), "bounds insert");
Confere(!d.Adicionar(new Marco(256, 0, 0, Objetivo.Chegar)), "capacity");
Confere(!TentarLer(d.Gravar() + "|0,300,0,0", out _), "capacity on load");
Confere(d.Comecar() && d.Remover(0) && d.TotalEmTeste == Maximo && d.Alvo.X == 0, "test keeps snapshot");
Console.WriteLine($"{n}/{n} verificações: rascunhos, validação, objetivos e ciclo de teste; não é Unity Player.");
