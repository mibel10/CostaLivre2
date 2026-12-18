using System;
using CostaLivre;
int checks=0;
void Check(bool b,string msg){checks++;if(!b)throw new Exception(msg);}
for(int seed=0;seed<200;seed++)
{
 var b=new CostaBoliche22(); b.Iniciar();
 Check(b.Ativo&&b.Rodada==1&&b.Jogada==1&&b.Restantes==10,"inicio");
 b.Passo(float.NaN);Check(b.Mira==0,"NaN");
 int bolas=0, ultimo=0;
 while(b.Estado!=CostaBoliche22.Fase.Resultado && bolas++<10)
 {
   for(int k=0;k<(seed*19+bolas*13)%90;k++)b.Passo(.03f);
   b.Acionar();Check(b.Estado==CostaBoliche22.Fase.Forca,"mira");
   for(int k=0;k<(seed*7+bolas*17)%60;k++)b.Passo(.04f);
   int tinha=b.Restantes;
   b.Acionar();Check(b.Estado==CostaBoliche22.Fase.Bola,"forca");
   for(int k=0;k<11;k++)b.Passo(.1f);
   Check(b.Total>=ultimo&&b.Total-ultimo<=tinha,"pontuação");
   ultimo=b.Total;
 }
 Check(b.Estado==CostaBoliche22.Fase.Resultado && b.Rodada==5 && b.Total<=50,"fim");
 b.Acionar();Check(b.Estado==CostaBoliche22.Fase.Mira&&b.Total==0&&b.Rodada==1,"reiniciar");
 b.Cancelar();Check(!b.Ativo,"sair");
}
var strike=new CostaBoliche22();strike.Iniciar();strike.Acionar();
for(int k=0;k<9;k++)strike.Passo(.1f);
strike.Acionar();for(int k=0;k<11;k++)strike.Passo(.1f);
Check(strike.Total==10&&strike.Rodada==2&&strike.Jogada==1,"strike central");
Console.WriteLine($"BOLICHE22_OK: {checks} validações reais do núcleo (200 partidas), sem simular Unity/entradas.");
