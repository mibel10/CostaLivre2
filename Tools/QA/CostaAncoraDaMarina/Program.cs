using System;
using A = CostaLivre.CostaAncoraDaMarina;
int n=0;
void Check(bool ok){n++;if(!ok)throw new Exception($"check {n}");}
for (int x=885;x<=1340;x++)
for (int z=415;z<=775;z++)
{
    bool espera=x>=940&&x<=1270&&z>=440&&z<=750;
    Check(A.PodeBaixar(x/10f,z/10f,0f)==espera);
    if(espera)
    {
        Check(A.PodeBaixar(x/10f,z/10f,.62f));
        Check(A.PodeManter(x/10f+.06f,z/10f+.06f,.50f));
    }
}
Check(!A.PodeBaixar(112f,58f,float.NaN));
Check(!A.PodeBaixar(112f,58f,.63f));
Check(!A.PodeBaixar(112f,58f,-.63f));
Check(!A.PodeManter(112f,58f,.68f));
foreach (int fps in new[]{20,24,30,45,60,90,120,144})
foreach (float eixo in new[]{-.98f,-.43f,.43f,.98f})
{
    A a=default;
    Check(!a.Segurar(0,0,1f/fps));
    a.Baixar();
    for(int i=0;i<fps;i++) Check(a.Segurar(eixo,.03f,1f/fps));
    for(int i=0;i<fps/20;i++) Check(a.Segurar(0,0,1f/fps));
    Check(a.Segurar(eixo,0,1f/fps));
    for(int i=0;i<fps/3;i++) Check(a.Segurar(.06f,.05f,1f/fps));
    for(int i=0;i<fps;i++) Check(a.Segurar(.30f,.30f,1f/fps));
    Check(!a.Segurar(0,eixo,1f/fps));
    Check(!a.Baixada);
    a.Baixar();
    Check(a.Segurar(float.NaN,0,1f/fps));
    a.Recolher();
    Check(!a.Baixada);
}
foreach(bool ilha in new[]{false,true})
foreach(int hz in new[]{12,20,30,60,120,240})
{
    var canal=new CostaLivre.CostaTreinoDoCanal();canal.Iniciar(ilha);
    float inicio=ilha?132.1f:89.6f,fim=ilha?89.6f:132.1f;
    float z0=ilha?62f:58f,z1=ilha?58f:62f;
    float x=inicio,z=z0;
    CostaLivre.CostaTreinoDoCanal.Resultado r=default;
    float dt=1f/hz;
    for(int i=0;i<hz*13;i++)
    {
        float xNovo=inicio<fim?Math.Min(fim,x+4f*dt):Math.Max(fim,x-4f*dt);
        float zNovo=z0+(z1-z0)*(xNovo-inicio)/(fim-inicio);
        r=canal.Avancar(x,z,xNovo,zNovo,xNovo==fim?0f:4f,dt);
        x=xNovo;z=zNovo;
        Check(r!=CostaLivre.CostaTreinoDoCanal.Resultado.Fora);
        if(!canal.Ativo)break;
    }
    Check(r==CostaLivre.CostaTreinoDoCanal.Resultado.Completo&&canal.Portao==3&&canal.Medalha==2);
}
{
    var c=new CostaLivre.CostaTreinoDoCanal();
    c.Iniciar(false);
    var p=CostaLivre.CostaTreinoDoCanal.Ponto(0,1);
    Check(c.Avancar(p.X+.2f,p.Z,p.X-.2f,p.Z,-4f,.1f)==CostaLivre.CostaTreinoDoCanal.Resultado.Nada&&c.Portao==0);
    Check(c.Avancar(p.X-.2f,p.Z+3f,p.X+.2f,p.Z+3f,4f,.1f)==CostaLivre.CostaTreinoDoCanal.Resultado.Fora&&!c.Ativo);
    c.Iniciar(false);
    Check(c.Avancar(89.6f,58f,132.1f,62f,8f,.1f)==CostaLivre.CostaTreinoDoCanal.Resultado.Fora&&!c.Ativo);
    c.Iniciar(true);
    Check(c.Avancar(132.1f,62f,float.NaN,62f,0f,.1f)==CostaLivre.CostaTreinoDoCanal.Resultado.Fora&&!c.Ativo);
    c.Iniciar(false);
    for(int i=0;i<301;i++)c.Avancar(89.6f,58f,89.6f,58f,0f,.1f);
    Check(!c.Ativo&&c.Tempo>30d&&c.Portao==0);
    c.Iniciar(false);
    Check(c.Avancar(89.6f,58f,89.6f,58f,0f,0f)==CostaLivre.CostaTreinoDoCanal.Resultado.Nada&&c.Tempo==0d);
}
{
    var r=new CostaLivre.CostaRecordeDoCanal();
    Check(r.Melhor(1)==0d&&r.Melhor(-1)==0d);
    Check(r.Confirmar(1,12d)&&r.Confirmar(-1,15d));
    Check(!r.Confirmar(1,12d)&&!r.Confirmar(1,13d)&&r.Melhor(1)==12d);
    Check(r.Confirmar(1,11d)&&r.Melhor(1)==11d&&r.Melhor(-1)==15d);
    foreach(double t in new[]{-1d,0d,30.01d,double.NaN,double.PositiveInfinity})
        Check(!r.Confirmar(1,t)&&r.Melhor(1)==11d);
    Check(!r.Confirmar(0,5d)&&r.Melhor(0)==0d);
}
foreach(bool jet in new[]{false,true})
for(int i=0;i<=1800;i++)
{
    float t=i*.001f;
    var w=CostaLivre.CostaEspumaDaLancha.Largura(t,jet);
    float a=CostaLivre.CostaEspumaDaLancha.Opacidade(t);
    Check(w.Dentro>=0f&&w.Fora>w.Dentro&&w.Fora<2f&&a>=0f&&a<=.46f);
    if(t>=CostaLivre.CostaEspumaDaLancha.Duracao)Check(a==0f);
}
for(int j=-100;j<=100;j++)
for(int i=0;i<750;i++)
{
    float v=j*.1f,d=i*.01f;
    Check(CostaLivre.CostaEspumaDaLancha.Amostrar(d,v)==(d>=.035f&&d<=6.25f&&Math.Abs(v)>=.9f));
}
foreach(bool jet in new[]{false,true})
for(int v=-200;v<=200;v++)
{
    var som=CostaLivre.CostaSomDaLancha.Parametros(v*.1f,jet);
    Check(som.Tom>=.71f&&som.Tom<=1.64f&&som.Ganho>=.12f&&som.Ganho<=.341f);
    Check(som==CostaLivre.CostaSomDaLancha.Parametros(-v*.1f,jet));
}
for(int i=0;i<=22050;i++)
{
    float t=i/22050f;
    float som=CostaLivre.CostaSomDaLancha.Amostra(t);
    Check(float.IsFinite(som)&&Math.Abs(som)<=.58f);
    Check(Math.Abs(som-CostaLivre.CostaSomDaLancha.Amostra(t+1f))<.0004f);
}
Check(CostaLivre.CostaSomDaLancha.Amostra(0f)==CostaLivre.CostaSomDaLancha.Amostra(1f));
foreach(bool jet in new[]{false,true})
{
    Check(CostaLivre.CostaEspumaDaLancha.Intensidade(float.NaN,jet)==.38f);
    float anterior=0f;
    for(int i=0;i<=2000;i++)
    {
        float v=i*.01f;
        float atual=CostaLivre.CostaEspumaDaLancha.Intensidade(v,jet);
        Check(atual>=anterior&&atual<=1f&&atual==CostaLivre.CostaEspumaDaLancha.Intensidade(-v,jet));
        anterior=atual;
    }
}
{
    var cache=new CostaLivre.CostaPoseDeEmbarcacao();
    int mudancas=0;
    for(int f=0;f<90000;f++)
    {
        float x=89.6f+(f/90)%22*.12f,y=-.25f,z=58f,rumo=(f/240)%8*45f;
        var atual=cache.Receber(x,y,z,rumo);
        bool pos=f==0||f%90==0;
        bool rot=f==0||f%240==0;
        Check(atual.Pos==pos&&atual.Rot==rot);
        mudancas+=(atual.Pos?1:0)+(atual.Rot?1:0);
    }
    Check(mudancas==1000+375);
    cache.Invalidar();
    Check(cache.Receber(89.6f,-.25f,58f,90f)==(true,true));
    Check(cache.Receber(89.6f,-.25f,58f,90f)==(false,false));
    Check(cache.Receber(89.6f,-.25f,58f,90f,true)==(true,true));
    Check(cache.Receber(89.6f,-.25f,58f,91f)==(false,true));
    Console.WriteLine($"Pose de barco: {mudancas}/180000 setters no modelo de quadros repetidos.");
}
{
    var vista=new CostaLivre.CostaVistaDaMarina();
    for(int i=0;i<2048;i++)
    {
        Check(!vista.Alta&&vista.Distancia==6.8f&&vista.Elevacao==2.5f);
        vista.Alternar();
        Check(vista.Alta&&vista.Distancia==8.1f&&vista.Elevacao==5.4f);
        if(i%2==0)vista.Alternar();else vista.Limpar();
    }
}
{
    var vista=new CostaLivre.CostaVistaDaMarina();object a=new(),b=new();
    vista.Vincular(a,1);vista.Alternar();vista.Vincular(a,1);Check(vista.Alta);
    vista.Vincular(b,1);Check(!vista.Alta);vista.Alternar();vista.Vincular(b,2);Check(!vista.Alta);
    vista.Alternar();vista.Limpar();vista.Vincular(b,2);Check(!vista.Alta);
}
{
   int consultas=0;float proximo=0,ultimo=0;bool tem=false;
   for(int i=0;i<6000;i++)
   {
       float agora=i/60f;
       bool precisa=CostaLivre.CostaEspumaDaLancha.PrecisaAtualizar(agora,proximo,ultimo,tem);
       Check(precisa==(agora>=proximo));
       if(precisa){consultas++;ultimo=agora;tem=true;proximo=agora+.09f;}
   }
   Check(consultas>=900&&consultas<=1200);
   Check(CostaLivre.CostaEspumaDaLancha.PrecisaAtualizar(0,2,1.91f,true));
   Console.WriteLine($"Esteira: {consultas}/6000 amostras de posição no modelo a 60Hz.");
}
foreach(int fps in new[]{20,30,60,120})
{
    var vista=new CostaLivre.CostaVistaDaMarina();
    vista.Vincular(new object(),1);
    for(int i=0;i<fps;i++)
    {
        Check(vista.Olhar(200f/fps,-100f/fps,i/(double)fps,1f/fps,.85f));
        Check(vista.Giro>=-95f&&vista.Giro<=95f&&vista.AlturaExtra>=-.8f&&vista.AlturaExtra<=1.5f);
    }
    Check(vista.Giro==95f&&vista.AlturaExtra==1.5f);
    for(int i=0;i<fps/2;i++)vista.Olhar(0,0,1d+i/(double)fps,1f/fps,.85f);
    Check(vista.Giro==95f&&vista.AlturaExtra==1.5f);
    for(int i=0;i<fps*3;i++)vista.Olhar(0,0,2d+i/(double)fps,1f/fps,.85f);
    Check(vista.Giro==0f&&vista.AlturaExtra==0f);
    vista.Olhar(-20,10,6d,1f/fps,float.PositiveInfinity);
    vista.Olhar(0,0,600d,1f/fps,float.PositiveInfinity);
    Check(vista.Giro==-20&&vista.AlturaExtra<0f);
    vista.Alternar();Check(vista.Giro==0f&&vista.AlturaExtra==0f);
}
Console.WriteLine($"{n} targeted anchor assertions passed.");
