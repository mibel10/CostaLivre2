using System;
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
Console.WriteLine($"{checks} targeted braking-practice assertions passed.");
