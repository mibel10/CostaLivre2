using System;
using System.Collections.Generic;
using CostaLivre;
int checks=0;
void E(bool ok){checks++;if(!ok)throw new Exception("Check "+checks);}
var fila=new CostaFilaDePremios();
var chamadas=new List<(int,string)>();
bool gravar=false;
Func<int,string,bool> confirmar=(v,m)=>{chamadas.Add((v,m));return gravar;};
fila.Entregar(confirmar,10,"primeira",0);
fila.Entregar(confirmar,20,"segunda",2.9f);
E(fila.Pendentes==2 && chamadas.Count==2);
fila.Atualizar(2.99f);E(chamadas.Count==2);
gravar=true;
fila.Atualizar(3);
E(fila.Pendentes==1&&chamadas[2]==(10,"primeira"));
fila.Entregar(confirmar,30,"terceira",3.02f);
E(fila.Pendentes==1&&chamadas[3]==(30,"terceira"));
fila.Atualizar(6);
E(fila.Pendentes==0&&chamadas[4]==(20,"segunda"));
fila.Atualizar(1000);E(chamadas.Count==5);

for(int casos=0;casos<100;casos++)
{
    int chamadasA=0,chamadasB=0,creditos=0;
    var f=new CostaFilaDePremios();
    f.Entregar((v,m)=>{chamadasA++;return false;},75,"a",0);
    f.Entregar((v,m)=>{chamadasB++;if(chamadasB<casos%5+1)return false;creditos+=v;return true;},42,"b",1);
    for(int t=0;t<250;t++)
    {
        int anterior=chamadasA+chamadasB;
        f.Atualizar(float.NaN);
        E(chamadasA+chamadasB==anterior);
        f.Atualizar(t);
        E(chamadasA+chamadasB<=anterior+1);
    }
    E(chamadasA==20&&chamadasB==casos%5+1&&creditos==42&&f.Pendentes==0);
}
Console.WriteLine($"{checks} reward-queue checks passed");
