using System;
using CostaLivre;
static void Check(bool b,string text) {if(!b)throw new Exception(text);}
for(int seed=0;seed<100;seed++) {
 var j=new CostaJogosDeBairro(seed,CostaJogosDeBairro.Jogo.Sinuca,0);
 j.Iniciar(0);var v=j.Para(0,0,"Treino");
 Check(v.estado==CostaJogosDeBairro.Estado.Jogando && v.bolas.Length==7 && v.vez==0,"setup");
 j.Jogar(1,0,2,.1f);Check(!j.Para(0,.1f,"Treino").bolando,"bot fora de vez");
 j.Jogar(0,72,2,.1f);Check(!j.Para(0,.1f,"Treino").bolando,"ângulo inválido");
 j.Jogar(0,0,2,.1f);Check(j.Para(0,.1f,"Treino").bolando,"tacada aceita");
 float t=.1f;int shots=0,frames=0;
 while(j.Fase==CostaJogosDeBairro.Estado.Jogando && t<155) {
  t+=.025f;j.Tick(t,.025f);frames++;
  v=j.Para(0,t,"Treino");
  if(!v.bolando) {
   int a=(seed*13+shots*17)%72;
   j.Jogar(v.vez,a,1+(shots%4),t);shots++;
  }
  Check(v.a+v.b<=6,"placar duplica");
 }
 Check(j.Fase==CostaJogosDeBairro.Estado.Resultado,"partida não encerrou");
 v=j.Para(0,t,"Treino");Check(v.vencedor is >= -1 and <=1,"vencedor");
 int score=v.a+v.b;j.Jogar(0,0,2,t);j.Tick(t+.1f,.1f);
 Check(j.Para(0,t+.1f,"Treino").a+j.Para(0,t+.1f,"Treino").b==score,"resultado alterado");
}
Console.WriteLine("100 partidas de sinuca: entrada, turno, tacada, término, placar e bloqueio pós-resultado OK; física simulada.");
