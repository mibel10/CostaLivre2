using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using CostaLivre;
using Grid=CostaLivre.CostaRegioesExternas;

int checks=0;
void E(bool ok,string where)
{
    checks++;
    if(!ok)throw new Exception(where+" · "+checks);
}
var rng=new Random(120);
float F(int range)=>(float)(rng.NextDouble()*range*2-range);
bool Antigo(float px,float pz,float raio,float x,float z,float fx,float fz,float alcance,bool residente)
{
    float limite=alcance+raio+(residente?64f:32f);
    float dx=px-x,dz=pz-z,atual2=dx*dx+dz*dz,limite2=limite*limite;
    if(float.IsFinite(fx)&&float.IsFinite(fz)&&atual2<=limite2)return true;
    dx=px-fx;dz=pz-fz;
    return Math.Min(atual2,dx*dx+dz*dz)<=limite2;
}
int paradas=0,foraParado=0;
for(int i=0;i<100000;i++)
{
    float x=F(800),z=F(800),fx=i%2==0?x:x+F(50),fz=i%2==0?z:z+F(50);
    float px=F(900),pz=F(900),raio=Math.Abs(F(60)),alcance=Math.Abs(F(400));
    bool residente=i%3==0;
    var vista=new Grid.Vista(x,z,fx,fz,alcance);
    bool antigo=Antigo(px,pz,raio,x,z,fx,fz,alcance,residente);
    E(vista.Quer(px,pz,raio,residente)==antigo,"janela válida equivalente");
    if(i%2==0){paradas++;if(!antigo)foraParado++;}
    var falha=new Grid.Vista(x,z,float.NaN,float.PositiveInfinity,alcance);
    E(falha.Quer(px,pz,raio,residente)==Antigo(px,pz,raio,x,z,x,z,alcance,residente),"previsão inválida vira posição atual");
}
E(new Grid.Vista(0,0,float.NaN,0,40).Quer(5,0,0,false),"visível com previsão NaN");
for(int round=0;round<32;round++)
{
    int n=257;
    var grid=new Grid(n);
    var itens=new (int Id,float X,float Z,float Raio,long Bytes,float Uso)[n];
    for(int i=0;i<n;i++)
    {
        float x=F(250),z=F(900),raio=Math.Abs(F(26));long bytes=1000+rng.Next(90000);
        float uso=i%3==0?float.NegativeInfinity:(float)rng.NextDouble()*5;
        grid.Adicionar(i%4,x,z,raio,bytes);
        itens[i]=(i,x,z,raio,bytes,uso);
        if(!float.IsNegativeInfinity(uso))grid.Montou(i,uso);
    }
    var v1=new Grid.Vista(F(250),F(850),F(250),F(850),120);
    var v2=new Grid.Vista(F(250),F(850),F(250),F(850),120);
    var janela=new Grid.Janela(v1,v2,round%2==0);
    long saldo=round%4==0?-1000:round%3==0?5000:100000;
    bool estrito=round%3==0;
    float agora=6.2f;
    var entrada=new List<(int Id,float Chave)>();
    var saida=new List<(int Id,float Chave)>();
    foreach(var p in itens)
    {
        bool perto=janela.Imediata(p.X,p.Z,p.Raio);
        if(!float.IsNegativeInfinity(p.Uso))
        {
            if(estrito&&saldo<0)saida.Add((p.Id,-janela.DistanciaAtual2(p.X,p.Z)));
            else if(!perto&&!(saldo>=0&&janela.Quer(p.X,p.Z,p.Raio,true))&&agora-p.Uso>=Grid.Retencao)
                saida.Add((p.Id,p.Uso));
        }
        else if((!estrito||p.Bytes<=saldo)&&janela.Quer(p.X,p.Z,p.Raio,false)&&
            CostaOrcamentoExterior.PodeMontar(p.Bytes,saldo,perto,estrito))
            entrada.Add((p.Id,janela.Prioridade(p.X,p.Z)-(perto?1_000_000f:0f)));
    }
    var plano=new Grid.Plano();
    plano.Iniciar(grid,janela,agora,saldo,estrito);
    E(SpinWait.SpinUntil(()=>plano.Pronto,5000)&&plano.Confirmar(grid),"worker confirmado");
    int[] esperados=entrada.OrderBy(p=>p.Chave).ThenBy(p=>p.Id).Select(p=>p.Id).ToArray();
    E(plano.Entradas==esperados.Length,"fila de entrada");
    foreach(int id in esperados)E(plano.ProximaEntrada()==id,"ordem de entrada");
    esperados=saida.OrderBy(p=>p.Chave).ThenBy(p=>p.Id).Select(p=>p.Id).ToArray();
    E(plano.Saidas==esperados.Length,"fila de saída");
    foreach(int id in esperados)E(plano.ProximaSaida()==id,"ordem de saída");
}
{
    var grade=new Grid(1);
    grade.Adicionar(0,0,0,1,1000);
    grade.Montou(0,1);
    var p=new Grid.Plano();
    var j=new Grid.Janela(new Grid.Vista(0,0,0,0,32),default,false);
    p.Iniciar(grade,j,2,1000);
    E(p.Confirmar(grade)&&p.Reaproveitar(grade,j,3,1000,false),"repouso sem worker");
    grade.Soltou(0);
    E(!p.Reaproveitar(grade,j,4,1000,false),"residência invalida repouso");
    p.Iniciar(grade,j,5,1000);
    p.Cancelar();
    E(!p.Confirmar(grade),"descarta plano cancelado");
}
Console.WriteLine($"{checks} regional-plan checks; {paradas} stationary view samples, {foraParado} out-of-range stationary samples skip duplicate distance.");
