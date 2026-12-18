using System;
using CostaLivre;
int n=0;
void Check(bool a) { if(!a)throw new Exception("checagem "+n); n++; }
var c=new CostaJetCircuito();
Check(!c.Ativo);
c.Iniciar();
Check(c.Ativo && c.Tempo==90 && c.Portao==0);
for(int i=0;i<4;i++) {
 var (x,z)=CostaJetCircuito.Ponto(i);
 Check(x>=89 && x<=133 && z>=42 && z<=77);
 Check(c.Avancar(.01f,x+3.6f,z)==CostaJetCircuito.Resultado.Nenhum);
 Check(c.Portao==i);
 Check(c.Avancar(.01f,x,z)==(i==3?CostaJetCircuito.Resultado.Concluido:CostaJetCircuito.Resultado.Portao));
}
Check(!c.Ativo && c.Portao==4);
Check(c.Avancar(.1f,96,51)==CostaJetCircuito.Resultado.Nenhum);
c.Iniciar();
Check(c.Avancar(0,float.NaN,1)==CostaJetCircuito.Resultado.Nenhum && c.Tempo==90);
Check(c.Avancar(-1,102,68)==CostaJetCircuito.Resultado.Nenhum && c.Portao==0);
Check(c.Avancar(90,102,68)==CostaJetCircuito.Resultado.Esgotado && !c.Ativo);
c.Iniciar(); c.Avancar(.1f,102,68);c.Cancelar();
Check(!c.Ativo && c.Portao==0 && c.Tempo==0);
c.Iniciar(); Check(c.Portao==0 && c.Tempo==90);
Console.WriteLine($"{n}/{n} regras do circuito de jet ski aprovadas; sem Player Unity");
