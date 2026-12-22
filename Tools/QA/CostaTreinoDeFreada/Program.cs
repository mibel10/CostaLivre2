using System;
using CostaLivre;
using F = CostaLivre.CostaTreinoDeFreada;
int checks=0;
void Check(bool b){checks++;if(!b)throw new Exception($"check {checks}");}
Check(F.NoInicio(F.XInicial,0,.024f,1f,0f));
Check(!F.NoInicio(F.XInicial,0,.024f,-1f,0f));
Check(!F.NoInicio(F.XInicial,0,1f,1f,0f));
Check(!F.NoInicio(F.XInicial,0,.024f,1f,2f));
foreach(int fps in new[] { 20,30,45,60,90,120,144 })
foreach(float inicio in new[] { 14.3f,14.6f,15f,16f,17.6f,17.9f })
foreach(float v in new[] { 3.6f,4f,4.7f,5.4f })
{
    F f=default;
    f.Iniciar(1f);
    float x=inicio;
    bool terminou=false;
    for(int i=0;i<fps*2;i++)
    {
        float t=(float)i/fps, dt=1f/fps;
        float v0=Math.Max(0f,v-6f*t),v1=Math.Max(0f,v-6f*(t+dt));
        float nova=x+(v0+v1)*.5f*dt;
        var r=f.Observar(2f+t,x,nova,0f,.024f,1f,v0,v1,true,false,false);
        if(i==0)Check(r==F.Resposta.Freou);
        else if(r==F.Resposta.Completo)
        {
            Check(f.Atual==F.Etapa.Inativa);
            Check(Math.Abs(f.Velocidade-v)<.001f);
            Check(Math.Abs(f.Distancia-v*v/12f)<.02f);
            terminou=true;
            break;
        }
        else Check(r==F.Resposta.Nada);
        x=nova;
    }
    Check(terminou);
}
F Run(){F f=default;f.Iniciar(1f);return f;}
Check(Run().Observar(2f,13f,13.1f,0f,0f,1f,4f,4f,true,false,false)==F.Resposta.FreouCedo);
Check(Run().Observar(2f,18f,18.1f,0f,0f,1f,4f,4f,true,false,false)==F.Resposta.FreouTarde);
Check(Run().Observar(2f,14.4f,14.5f,0f,0f,1f,3.5f,3.2f,true,false,false)==F.Resposta.Lento);
Check(Run().Observar(2f,14.4f,14.5f,0f,0f,1f,5.5f,5.2f,true,false,false)==F.Resposta.Rapido);
Check(Run().Observar(2f,14.4f,14.5f,0f,0f,1f,4f,3.8f,true,false,true)==F.Resposta.Impacto);
Check(Run().Observar(2f,14.4f,14.5f,0f,0f,1f,4f,3.8f,true,true,false)==F.Resposta.Rapido);
Check(Run().Observar(2f,14.4f,14.5f,1f,0f,1f,4f,3.8f,true,false,false)==F.Resposta.Fora);
Check(Run().Observar(25f,14.4f,14.5f,0f,0f,1f,4f,3.8f,true,false,false)==F.Resposta.Fora);
var solto=Run();
Check(solto.Observar(2f,14.5f,14.6f,0f,.1f,1f,4f,3.5f,true,false,false)==F.Resposta.Freou);
Check(solto.Observar(2.1f,14.6f,14.7f,0f,.1f,1f,3.5f,3.4f,false,false,false)==F.Resposta.Soltou);
for(int n=0;n<=1800;n++){
    float v=F.Minimo+(F.Maximo-F.Minimo)*n/1800f;
    for(int a=2;a<=10;a++){
        float d=v*v/(2f*a);
        Check(Math.Abs(F.IndiceDaParada(d,v)-25f/(2*a))<.00001f);
    }
}
Check(float.IsPositiveInfinity(F.IndiceDaParada(0f,4f)));
Check(float.IsPositiveInfinity(F.IndiceDaParada(float.NaN,4f)));
Check(Run().Observar(2f,14.5f,14.4f,0,0,1,4f,3f,true,false,false)==F.Resposta.Fora);
foreach(int fps in new[]{15,20,30,60,120,240})
{
    foreach(float rain in new[]{.07f,.15f,.23f,.24f,.45f,1f})
    {
        var wiper=new CostaConducao.RitmoLimpador();
        int repousos=0;
        for(int i=0;i<fps*15;i++)
        {
            float phase=wiper.Avancar(rain,1f/fps,true);
            Check(float.IsFinite(phase)&&phase>=0f&&phase<CostaConducao.RitmoLimpador.Volta);
            if(phase==0)repousos++;
        }
        Check(rain<.24f?repousos>fps:repousos<fps);
        float antes=wiper.Avancar(rain,1f/fps,true);
        Check(wiper.Avancar(rain,float.NaN,true)==antes);
        for(int i=0;i<fps;i++)wiper.Avancar(0f,1f/fps,true);
        Check(wiper.Avancar(0f,1f/fps,true)==0f);
        wiper.Avancar(.65f,1f/fps,true);
        Check(wiper.Avancar(.65f,1f/fps,false)==0f);
    }
}
foreach(int fps in new[]{10,20,30,60,120,240})
{
    var salto=new CostaAcrobacia22();
    for(int i=0;i<fps;i++)
        Check(salto.Passo(true,false,false,i/(float)fps*6,0,0,1f/fps)==CostaAcrobacia22.Resultado.Nenhum);
    float origem=(fps-1)/(float)fps*6;
    for(int i=1;i<=fps;i++)
        Check(salto.Passo(false,true,false,origem+i/(float)fps*8,0,0,1f/fps)==CostaAcrobacia22.Resultado.Nenhum);
    Check(salto.Passo(false,false,false,origem+8,0,0,1f/fps)==CostaAcrobacia22.Resultado.Pouso);
    Check(Math.Abs(salto.DistanciaDoVoo-8)<.0001f && Math.Abs(salto.DuracaoDoVoo-1)<.0001f);
    Check(salto.Passo(false,false,false,origem+8,0,0,1f/fps)==CostaAcrobacia22.Resultado.Nenhum);
    salto.Reset();
    Check(salto.DistanciaDoVoo==0&&salto.DuracaoDoVoo==0);
    salto.Passo(true,false,false,0,0,0,.1f);
    salto.Passo(false,true,false,100,0,0,.1f);
    Check(salto.Passo(false,false,false,110,0,0,.1f)==CostaAcrobacia22.Resultado.Nenhum);
    salto.Passo(true,false,false,0,0,0,.1f);
    salto.Passo(false,true,false,2,0,0,.1f);
    Check(salto.Passo(false,false,false,7,0,.2f,.1f)==CostaAcrobacia22.Resultado.Impacto && salto.DistanciaDoVoo==0);
}
CostaAcrobacia22.Recorde recorde=default;
Check(!recorde.Registrar(float.NaN)&&!recorde.Registrar(.5f));
Check(recorde.Registrar(8)&&!recorde.Registrar(8.02f)&&recorde.Registrar(8.1f));
Check(recorde.MaiorDistancia==8.1f);
foreach(int fps in new[]{8,10,20,30,60,90,120,240,360})
{
    var suave=new CostaConducao.AvaliacaoTaxi();
    var corrida=new CostaConducao.AvaliacaoTaxi();
    var parado=new CostaConducao.AvaliacaoTaxi();
    var travada=new CostaConducao.AvaliacaoTaxi();
    for(int i=0;i<12*fps;i++)
    {
        float t=i/(float)fps;
        float velocidade=Math.Min(12f,3f*t);
        suave.Observar(velocidade,1f/fps);
        corrida.Observar(28f,1f/fps);
        parado.Observar(0f,1f/fps);
        if(i%fps==0) travada.Observar(float.NaN,.5f);
        else travada.Observar(10f,1f/fps);
        Check(suave.Nota>=0&&suave.Nota<=5);
    }
    Check(suave.Nota==5&&corrida.Nota==1&&parado.Nota==0&&travada.Nota==5);
    suave.Observar(100f,1.5f);
    Check(suave.Nota==5);
    suave=default;
    Check(suave.Nota==0);
}
foreach(int fps in new[]{10,15,30,60,120,240})
{
    var manobra=new CostaTreinoDeRe();
    float x=CostaTreinoDeRe.Inicio;
    Check(CostaTreinoDeRe.NoInicio(x,0,0,1,0));
    manobra.Iniciar(0,x);
    for(int i=1;i<=fps*5;i++)
    {
        float anterior=x;
        x=Math.Max(CostaTreinoDeRe.Alvo,x-1.5f/fps);
        float v=x==CostaTreinoDeRe.Alvo?0f:-1.5f;
        var resposta=manobra.Observar(i/(float)fps,anterior,x,.10f,0,1,v,false,false);
        if(resposta==CostaTreinoDeRe.Resposta.Completo)break;
        Check(resposta==CostaTreinoDeRe.Resposta.Nada);
    }
    Check(!manobra.Ativo&&Math.Abs(manobra.Erro-.10f)<.001f&&manobra.Duracao>=3f);
    manobra.Iniciar(0,CostaTreinoDeRe.Inicio);
    Check(manobra.Observar(.1f,21.25f,21.2f,0,0,1,-4f,false,false)==CostaTreinoDeRe.Resposta.Rapido);
    manobra.Iniciar(0,CostaTreinoDeRe.Inicio);
    Check(manobra.Observar(.1f,21.25f,21.2f,0,0,1,-1f,false,true)==CostaTreinoDeRe.Resposta.Impacto);
    manobra.Iniciar(0,CostaTreinoDeRe.Inicio);
    Check(manobra.Observar(.1f,21.25f,16.1f,0,0,1,0f,false,false)==CostaTreinoDeRe.Resposta.Fora);
    manobra.Iniciar(0,CostaTreinoDeRe.Inicio);
    Check(manobra.Observar(30f,21.25f,21.2f,0,0,1,0f,false,false)==CostaTreinoDeRe.Resposta.Expirou);
}
CostaTreinoDeRe.Recorde re=default;
Check(re.Registrar(.2f,5f)&&!re.Registrar(.3f,1f)&&re.Registrar(.1f,8f)&&re.Registrar(.1f,7f));
Check(!re.Registrar(float.NaN,2f)&&!re.Registrar(.1f,31f));
Check(CostaTreinoDeRe.Guia(CostaTreinoDeRe.Alvo,0,1,0).Acao==CostaTreinoDeRe.Dica.Segurar);
Check(CostaTreinoDeRe.Guia(CostaTreinoDeRe.Alvo,0,1,1).Acao==CostaTreinoDeRe.Dica.Frear);
Check(CostaTreinoDeRe.Guia(CostaTreinoDeRe.Alvo+2,0,1,1)==(CostaTreinoDeRe.Dica.Re,20));
Check(CostaTreinoDeRe.Guia(CostaTreinoDeRe.Alvo-2,0,1,1)==(CostaTreinoDeRe.Dica.Avancar,20));
Check(CostaTreinoDeRe.Guia(CostaTreinoDeRe.Alvo,.8f,1,0).Acao==CostaTreinoDeRe.Dica.Alinhar);
Check(CostaTreinoDeRe.Guia(float.NaN,0,1,0).Acao==CostaTreinoDeRe.Dica.Alinhar);
CostaTreinoDeRe.Recorde centimetros=default;
Check(centimetros.Registrar(.1001f,12f));
Check(centimetros.Registrar(.104f,11f));
Check(!centimetros.Registrar(.109f,10f));
Check(!centimetros.Registrar(.114f,9f));
Check(centimetros.Registrar(.094f,15f));
foreach(float v in new[]{-4f,-3.6f,-1f,0f,.2f,.21f,float.NaN,float.PositiveInfinity})
foreach(float acelerador in new[]{-1f,-.16f,-.15f,0f,1f,float.NaN})
foreach(bool freando in new[]{false,true})
    Check(CostaConducao.SensorReAtivo(v,acelerador,freando)==
        (v>=-3.6f&&v<=.2f&&acelerador<-.15f&&!freando));
for(int i=-1000;i<=2600;i++){
    float m=i/1000f;
    int d=CostaConducao.DistanciaSensorRe(m);
    Check(m<0f||m>2.5f?d==-1:d>=1&&d<=25&&d/10f+.00001f>=m);
}
Check(CostaConducao.DistanciaSensorRe(float.NaN)==-1);
foreach(int fps in new[]{15,20,30,60,120,240}){
    CostaConducao.SensorDeRe sensor=default;
    int amostras=0;
    for(int i=0;i<fps*10;i++){
        float t=10f+i/(float)fps;
        if(sensor.Amostrar(t,true)){amostras++;sensor.Medir(.83f);}
        Check(sensor.Ler(t)==9);
    }
    Check(amostras>=65&&amostras<=86);
    Check(sensor.Ler(21f)==-1);
    Check(!sensor.Amostrar(21f,false)&&sensor.Ler(21f)==-1);
    Check(sensor.Amostrar(0f,true));
    sensor.Medir(float.PositiveInfinity);
    Check(sensor.Ler(0f)==-1);
}
foreach(float v in new[]{-4f,-3.6f,-.21f,-.2f,0f,.2f,2f,2.01f,float.NaN})
foreach(float pedal in new[]{-1f,-.16f,-.15f,0f,.15f,.16f,1f,float.NaN})
foreach(bool freando in new[]{false,true})
foreach(bool frente in new[]{false,true})
{
    int lado=CostaConducao.LadoDoSensor(v,pedal,freando,frente);
    Check(lado==-1?CostaConducao.SensorReAtivo(v,pedal,freando):
        !CostaConducao.SensorReAtivo(v,pedal,freando));
    Check((lado==1)==(frente&&!freando&&v>=-.2f&&v<=2f&&pedal>.15f));
}
CostaConducao.SensorDeRe incompleto=default;
Check(incompleto.Amostrar(1f,true));
incompleto.Medir(.5f,false);
Check(incompleto.Ler(1f)==CostaConducao.SensorDeRe.LeituraIncompleta&&!CostaConducao.SensorUrgente(incompleto.Ler(1f)));
Check(incompleto.Ler(1.3f)==-1);
Check(incompleto.Amostrar(1.3f,true));
incompleto.Medir(float.PositiveInfinity,true);
Check(incompleto.Ler(1.3f)==-1);
Check(incompleto.Amostrar(1.5f,true));
incompleto.Medir(.5f,true);
Check(incompleto.Ler(1.5f)==5);
CostaConducao.SensorDeRe duplo=default;
Check(duplo.Amostrar(5f,-1)); duplo.Medir(.1f);
Check(duplo.Lado==-1&&duplo.Ler(5f)==1);
Check(!duplo.Amostrar(5.01f,1)&&duplo.Ler(5.01f)==-1);
Check(duplo.Amostrar(5.13f,1));
duplo.Medir(1f); Check(duplo.Lado==1&&duplo.Ler(5.13f)==10);
Check(!duplo.Amostrar(5.14f,1)&&duplo.Ler(5.14f)==10);
Check(!duplo.Amostrar(5.15f,0)&&duplo.Lado==0&&duplo.Ler(5.15f)==-1);
Check(!duplo.Amostrar(5.16f,-1)&&duplo.Ler(5.16f)==-1);
int totalDuplo=0;
for(int i=0;i<3600;i++){
    float t=6f+i/60f;
    int lado=(i%3)-1;
    if(duplo.Amostrar(t,lado)){totalDuplo++;duplo.Medir(1f);}
    Check(duplo.Lado==lado);
}
Check(totalDuplo<=501);
for(int d=-5;d<=30;d++) Check(CostaConducao.SensorUrgente(d)==(d>=1&&d<=5));

foreach(int fps in new[]{15,30,60,120,240})
foreach(int d in new[]{1,5,6,10,11,15,16,20})
{
    CostaConducao.RitmoDoEstacionamento ritmo=default;
    float ultimo=-100f;
    int pulsos=0;float intervalo=CostaConducao.RitmoDoEstacionamento.Intervalo(d);
    for(int i=0;i<fps*10;i++)
    {
        float t=i/(float)fps;
        if(ritmo.Tocar(t,i%2==0?1:-1,d,true))
        {
            Check(t-ultimo>=intervalo-.000001f);
            ultimo=t;pulsos++;
        }
        Check(!ritmo.Tocar(t,1,d,true));
        Check(!ritmo.Tocar(t,0,d,true));
        Check(!ritmo.Tocar(t,-1,d,false));
        Check(!ritmo.Tocar(t,1,21,true));
    }
    Check(pulsos>0&&pulsos<=Math.Ceiling(10f/intervalo)+1);
    Check(!ritmo.Tocar(float.NaN,1,d,true));
}
var avisoSonoro=new CostaConducao.RitmoDoEstacionamento();
Check(avisoSonoro.Tocar(10f,1,20,true));
Check(!avisoSonoro.Tocar(10.1f,-1,5,true));
Check(avisoSonoro.Tocar(10.2f,-1,5,true));
Check(!avisoSonoro.Tocar(10.21f,0,5,true));
// A ordem de iteração não pode matar alguém que começou o tick na cabine.
for(int vida=1;vida<=100;vida++)
for(int proprio=0;proprio<27;proprio++)
{
    int saldo=vida;
    bool exposto=CostaDanoVeicular.ExpostoNoInicioDoTick(true,false);
    bool evacuou=false;
    for(int carro=0;carro<27;carro++)
    {
        if(carro==proprio){saldo-=CostaDanoVeicular.DanoAoEvacuar(saldo);evacuou=true;}
        else if(exposto&&!evacuou)saldo-=CostaDanoVeicular.DanoExpostoAoRedor(1f,true);
    }
    Check(saldo==vida-CostaDanoVeicular.DanoAoEvacuar(vida)&&saldo>=1);
}
Check(CostaDanoVeicular.ExpostoNoInicioDoTick(false,false));
Check(CostaDanoVeicular.ExpostoNoInicioDoTick(true,true));
Check(!CostaDanoVeicular.ExpostoNoInicioDoTick(true,false));
Check(CostaDanoVeicular.DanoExpostoAoRedor(4f,true)>0);
Check(CostaDanoVeicular.DanoExpostoAoRedor(4f,false)==0);
foreach(bool ordem in new[]{false,true})
{
    F.Selo selo=default;
    Check(selo.Total(0)==0&&!selo.Registrar(8,ordem)&&selo.Total(8)==1);
    Check(!selo.Registrar(8,ordem)&&selo.Total(8)==1);
    Check(selo.Registrar(8,!ordem)&&selo.Total(8)==2&&!selo.Registrar(8,!ordem));
    Check(selo.Total(9)==0&&!selo.Registrar(9,!ordem)&&selo.Total(9)==1&&selo.Total(8)==0);
    Check(selo.Registrar(9,ordem)&&selo.Total(9)==2);
}
foreach(int fps in new[]{15,30,60,120,240})
foreach(float largura in new[]{1.7f,2f,2.4f})
foreach(float comprimento in new[]{3.6f,4.4f,5f})
{
    CostaTreinoNaVaga treino=default;
    Check(CostaTreinoNaVaga.NoInicio(5f,0,0,1f,0f));
    treino.Iniciar(0);
    float x=5f;bool completo=false;
    for(int f=1;f<fps*8;f++)
    {
        float antes=x;
        x=Math.Max(.09f,x-1.5f/fps);
        var r=treino.Observar(f/(float)fps,antes,0,x,0,0,1f,0f,comprimento,largura,x>.09f?-1.5f:0f,false,false);
        if(r==CostaTreinoNaVaga.Resposta.Completo){completo=true;break;}
        Check(r==CostaTreinoNaVaga.Resposta.Nada);
    }
    Check(completo&&!treino.Ativo&&treino.Medalha==3&&treino.Angulo==0&&treino.Erro<.21f);
    Check(!CostaTreinoNaVaga.Dentro(0f,1.2f,1f,0f,comprimento,largura));
    treino.Iniciar(0);
    Check(treino.Observar(.1f,5f,0,4.9f,0,0,1f,0f,comprimento,largura,4f,false,false)==CostaTreinoNaVaga.Resposta.Rapido);
    treino.Iniciar(0);
    Check(treino.Observar(.1f,5f,0,4.9f,0,0,1f,0f,comprimento,largura,0f,false,true)==CostaTreinoNaVaga.Resposta.Impacto);
    treino.Iniciar(0);
    Check(treino.Observar(.1f,5f,0,0f,0,0,1f,0f,comprimento,largura,0f,false,false)==CostaTreinoNaVaga.Resposta.Fora);
    treino.Iniciar(0);
    Check(treino.Observar(41f,5f,0,4.9f,0,0,1f,0f,comprimento,largura,0f,false,false)==CostaTreinoNaVaga.Resposta.Expirou);
}
CostaTreinoNaVaga invalida=default;
invalida.Iniciar(0);
Check(invalida.Observar(.1f,5,0,4.9f,0,0,2f,0,4.4f,2f,0,false,false)==CostaTreinoNaVaga.Resposta.Fora);
invalida.Iniciar(0);
Check(invalida.Observar(.1f,5,0,4.9f,0,0,1f,0,6f,2f,0,false,false)==CostaTreinoNaVaga.Resposta.Fora);
Check(!CostaTreinoNaVaga.Dentro(0,0,float.NaN,0,4.4f,2f));
Check(!CostaTreinoNaVaga.Dentro(0,0,0,1f,4.4f,2f));
foreach(string painel in new[]{"Sculpted body","Wedge body","Roof","Roof ivory","Door skin","Deformable rear trim","Tank and fairing"})
Check(CostaDanoVeicular.PainelDeFuligem(painel));
foreach(string painel in new[]{"Headlight","Windshield","Glass cabin","Tire","Alloy rim","Seat back",null})
Check(!CostaDanoVeicular.PainelDeFuligem(painel));
var avaria=new CostaDanoVeicular.AvariaObservada();
Check(avaria.Ler(.6f,.2f,3,1).Tipo==CostaDanoVeicular.TipoDeAvaria.Nenhuma);
Check(avaria.Ler(.62f,.2f,3,1).Tipo==CostaDanoVeicular.TipoDeAvaria.Nenhuma);
Check(avaria.Ler(.74f,.2f,3,1)==(CostaDanoVeicular.TipoDeAvaria.Frente,12,0));
Check(avaria.Ler(.74f,.4f,3,1)==(CostaDanoVeicular.TipoDeAvaria.Tras,0,20));
Check(avaria.Ler(.9f,.6f,7,1).Tipo==CostaDanoVeicular.TipoDeAvaria.Pneu);
Check(avaria.Ler(.9f,.6f,7,3).Tipo==CostaDanoVeicular.TipoDeAvaria.Vidro);
Check(avaria.Ler(.1f,.1f,0,0).Tipo==CostaDanoVeicular.TipoDeAvaria.Nenhuma);
Check(avaria.Ler(float.NaN,0,0,0).Tipo==CostaDanoVeicular.TipoDeAvaria.Nenhuma);
Check(avaria.Ler(.8f,.8f,15,7).Tipo==CostaDanoVeicular.TipoDeAvaria.Nenhuma);
for(int flags=0;flags<8;flags++)
{
    bool destroco=(flags&1)!=0,historico=(flags&2)!=0,apresentada=(flags&4)!=0;
    Check(CostaDanoVeicular.ExplosaoAoApresentar(destroco,historico,apresentada)==(flags==1));
}
for(int d=0;d<=200;d++)
for(int y=-40;y<=40;y++)
{
    float distancia=d*.05f,altura=y*.1f;
    Check(CostaDanoVeicular.IncendioVizinhoAvisavel(distancia*distancia,altura)==
        (distancia<=10f&&Math.Abs(altura)<=3f));
}
Check(!CostaDanoVeicular.IncendioVizinhoAvisavel(float.NaN,0));
Check(!CostaDanoVeicular.IncendioVizinhoAvisavel(1,float.PositiveInfinity));
for(int a=0;a<=24;a++)
for(int b=0;b<=24;b++)
for(int c=0;c<=24;c++)
{
    int d1=CostaDanoVeicular.MaiorDanoColateral(CostaDanoVeicular.MaiorDanoColateral(a,b),c);
    int d2=CostaDanoVeicular.MaiorDanoColateral(CostaDanoVeicular.MaiorDanoColateral(c,a),b);
    Check(d1==d2&&d1==Math.Max(a,Math.Max(b,c)));
    Check(CostaDanoVeicular.DanoColateralFinal(true,d1)==0);
    Check(CostaDanoVeicular.DanoColateralFinal(false,d1)==d1);
}



{
    for(int vida=1;vida<=100;vida++)
    for(int dano=-4;dano<=110;dano++)
    {
        var registro=new CostaUltimoDanoSolo();
        int nova=registro.Aplicar(vida,dano,FonteDanoSolo.Bairro,12d);
        Check(nova==Math.Max(0,vida-Math.Max(0,dano)));
        Check(registro.Pontos==vida-nova);
        Check(registro.Recente(12d)==(nova<vida));
        if(nova<vida)
        {
            Check(registro.Fonte==FonteDanoSolo.Bairro&&registro.Recente(15d)&&!registro.Recente(15.01d));
            Check(registro.Aplicar(nova,0,FonteDanoSolo.Queda,13d)==nova&&registro.Fonte==FonteDanoSolo.Bairro);
        }
        registro.Limpar();Check(!registro.Recente(12d));
    }
    var fatal=new CostaUltimoDanoSolo();
    Check(fatal.Aplicar(2,int.MaxValue,FonteDanoSolo.Queda,1d)==0&&fatal.Pontos==2);
    Check(fatal.Aplicar(0,6,FonteDanoSolo.Patrulha,1.1d)==0&&fatal.Fonte==FonteDanoSolo.Queda);
    Check(!fatal.Recente(double.NaN)&&!fatal.Recente(.5d));
}

for(int flags=0;flags<8;flags++)
for(int vidro=0;vidro<16;vidro++)
    Check(CostaDanoVeicular.CabineProtegePrimeiroImpacto((flags&1)!=0,(flags&2)!=0,(flags&4)!=0,vidro)==
        (flags==1&&(vidro&7)==0));
{
    var contato=new CostaRaidContact();
    Check(contato.Tick(5f,true)==CostaRaidContact.Sinal.Aviso);
    Check(contato.Tick(5.99f,true)==CostaRaidContact.Sinal.Nada);
    Check(contato.Tick(6f,false)==CostaRaidContact.Sinal.Nada);
    Check(contato.Tick(6.1f,true)==CostaRaidContact.Sinal.Aviso);
    Check(contato.Tick(7f,true)==CostaRaidContact.Sinal.Nada);
    Check(contato.Tick(7.2f,true)==CostaRaidContact.Sinal.Disparo);
    float proximo=0f;
    int impactos=0;
    for(int i=0;i<6;i++)if(CostaRaidContact.AplicarImpacto(10f,false,true,ref proximo))impactos++;
    Check(impactos==1&&!CostaRaidContact.AplicarImpacto(10.1f,false,true,ref proximo));
    Check(!CostaRaidContact.AplicarImpacto(11f,true,true,ref proximo));
    Check(CostaRaidContact.AplicarImpacto(11f,false,true,ref proximo));
}
for(int f=0;f<=100;f++)
for(int t=0;t<=100;t++)
{
    float p=CostaDanoVeicular.PosicaoVisualDoIncendio(false,f/100f,t/100f);
    Check(p>=-.8f&&p<=.8f&&Math.Sign(p)==Math.Sign(f-t));
    Check(p==-CostaDanoVeicular.PosicaoVisualDoIncendio(false,t/100f,f/100f));
    Check(CostaDanoVeicular.PosicaoVisualDoIncendio(true,f/100f,t/100f)==.21f);
}
Check(CostaDanoVeicular.PosicaoVisualDoIncendio(false,float.NaN,0)==0f);
for(int bits=0;bits<32;bits++)
{
    bool f=(bits&1)!=0,c=(bits&2)!=0,a=(bits&4)!=0,d=(bits&8)!=0,u=(bits&16)!=0;
    Check(CostaDanoVeicular.PriorizarSaidaDeIncendio(f,c,a,d,u)==(f&&c&&!a&&(d||u)));
}
float anteriorFumaca=.34f;
for(int i=0;i<=400;i++)
{
    float h=i*.01f,v=CostaDanoVeicular.AlturaLocalDaFumaca(false,h);
    Check(v>=anteriorFumaca&&v>=.34f&&v<=2.5f);
    if(h>=1.5f&&h<=3.6f)Check(1.21f+v>=h+.09f);
    Check(CostaDanoVeicular.AlturaLocalDaFumaca(true,h)==.34f);
    anteriorFumaca=v;
}
Check(CostaDanoVeicular.AlturaLocalDaFumaca(false,float.NaN)==.34f);
Console.WriteLine($"{checks} targeted braking-practice assertions passed.");
