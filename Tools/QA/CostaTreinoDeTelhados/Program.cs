using System;
using T = CostaLivre.CostaTreinoDeTelhados;
int checks=0;
void Check(bool ok){checks++;if(!ok)throw new Exception($"check {checks}");}
foreach(bool livre in new[]{false,true})
foreach(bool agachado in new[]{false,true})
foreach(bool circuito in new[]{false,true})
    Check(T.Escolher(livre,agachado,circuito)==(livre&&agachado&&circuito));
foreach(bool treino in new[]{false,true})
foreach(bool dentro in new[]{false,true})
foreach(int fps in new[]{20,30,45,60,90,120,144})
for(int segundo=0;segundo<=110;segundo++)
for(int frame=0;frame<fps;frame++)
{
    float t=segundo+frame/(float)fps;
    Check(T.PodeContinuar(treino,dentro,t,80f)==(dentro&&(treino||segundo<80)));
}
foreach(bool treino in new[]{false,true})
foreach(bool ultimo in new[]{false,true})Check(T.ContaParaRecorde(treino,ultimo)==(!treino&&ultimo));
Check(T.PodeContinuar(true,true,2500f,80f));
Check(!T.PodeContinuar(true,false,0f,80f));
Check(!T.PodeContinuar(false,true,float.NaN,80f));
Check(!T.PodeContinuar(false,true,-.25f,80f));
Check(T.PodeContinuar(false,true,79.999f,80f));
Check(!T.PodeContinuar(false,true,80f,80f));
Console.WriteLine($"{checks} targeted rooftop-practice assertions passed.");
