using System;
using CostaLivre;
using Luneta = CostaLivre.CostaLunetaDoCobre;

int testes = 0;
void Ok(bool ok, string caso)
{
    testes++;
    if (!ok) throw new Exception(caso);
}

Luneta l = default;
l.Iniciar();
Ok(l.Vista == Luneta.Panorama.Vila && l.Abertura == 48f, "vista inicial");
Ok(!l.Controlar(.9f, 0f, .1f, 0), "não herda movimento de entrada");
Ok(!l.Controlar(.3f, 0f, .1f, 0) && !l.Controlar(.9f, 0f, .1f, 0), "rearme em zona neutra");
l.Controlar(.2f, 0f, .1f, 0);
Ok(l.Controlar(.9f, 0f, .1f, 0) && l.Vista == Luneta.Panorama.Travessia && l.Abertura == 36f, "avanço e zoom inicial");
for (int i=0; i<500; ++i) Ok(!l.Controlar(.8f, 0f, 1f/60f, 0), "não repete enquanto segura");
Ok(l.Controlar(0f, 0f, .1f, 1) && l.Vista == Luneta.Panorama.SantaLuz, "próxima por toque");
Ok(l.Controlar(0f, 0f, .1f, 80) && l.Vista == Luneta.Panorama.Ceu && l.Abertura==27f, "nova vista celeste");
Ok(l.Controlar(0f, 0f, .1f, 80) && l.Vista == Luneta.Panorama.Vila, "gira na última, um evento por quadro");
Ok(l.Controlar(0f, 0f, .1f, -80) && l.Vista == Luneta.Panorama.Ceu, "giro reverso");
Ok(l.Controlar(.99f, 0f, .1f, 1) && l.Vista == Luneta.Panorama.Vila, "analógico e toque simultâneos não duplicam");
Ok(!l.Controlar(.99f, 0f, .1f, 0), "segurar depois do toque não muda novamente");
foreach (int fps in new[] { 15, 20, 30, 60, 120, 240 })
{
    l.Iniciar();
    for (int i=0; i<fps; ++i) l.Controlar(0f, .5f, 1f/fps, 0);
    Ok(Math.Abs(l.Abertura - 37.5f) < .002f, "zoom tem velocidade consistente entre FPS");
    for (int i=0; i<500; ++i) l.Controlar(0f, 1f, 1f/fps, 0);
    Ok(l.Abertura == Luneta.ZoomMin, "zoom mínimo");
    for (int i=0; i<720; ++i) l.Controlar(0f, -1f, 1f/fps, 0);
    Ok(l.Abertura == Luneta.ZoomMax, "zoom máximo");
}
l.Iniciar();
l.Controlar(0f, 1f, 300, 0);
Ok(l.Abertura is > 46f and < 48f, "travada não dá zoom máximo");
float abertura = l.Abertura;
l.Controlar(float.NaN, float.PositiveInfinity, -.1f, 0);
l.Controlar(0f, 1f, float.PositiveInfinity, 0);
Ok(l.Abertura == abertura, "entradas inválidas ignoradas");

foreach(float altura in new[]{-1f,-.121f,-.12f,0f,.8f,float.NaN})
foreach(float nuvens in new[]{0f,.749f,.75f,1f,float.NaN})
foreach(float chuva in new[]{0f,.699f,.7f,1f,float.NaN})
{
    var esperado=!float.IsFinite(altura)||altura>=-.12f?Luneta.Ceu.Diurno:
        !float.IsFinite(nuvens)||!float.IsFinite(chuva)||nuvens>=.75f||chuva>=.7f?
            Luneta.Ceu.Encoberto:Luneta.Ceu.Favoravel;
    Ok(Luneta.EstadoDoCeu(altura,nuvens,chuva)==esperado,"estado celeste não promete vista sob tempestade");
}
foreach(int largura in new[]{240,320,640,720,1280,1920,2560,3840})
foreach(int altura in new[]{144,240,480,720,1080,2160})
foreach(float preferida in new[]{.35f,.75f,1f,1.5f,2f,4f,float.NaN})
{
    float e=Luneta.EscalaDoPainel(largura,altura,preferida);
    Ok(e>0f&&e<=2f&&392*e<=largura+.001f&&250*e<=altura+.001f,"painel adaptado à área segura");
    Ok(352*e<=largura && (79+44+4+23+62)*e<=altura+.001f,"cartão, sair e botões sem sobreposição");
}
Ok(Luneta.EscalaDoPainel(float.NaN,480,1)==0,"área inválida");
l.Iniciar();
for(int i=1;i<=8;i++){
    Ok(l.NumeroDaVista==1+(i-1)%Luneta.Total,"contagem da vista sincronizada");
    l.Controlar(0,0,0,1);
}
int subiu = 0, baixou = 0, virou = 0;
foreach (float chuva in new[] { 0f, .12f, .5f, 1f })
foreach (int minuto in System.Linq.Enumerable.Range(0, 24*60))
{
    float hora = minuto / 60f;
    var leitura = Luneta.Leitura(hora, chuva);
    Ok(leitura.Cm == (int)MathF.Round(CostaClimaVisual.MareDaOrla(hora, chuva) * 100f), "mesma simulação do nível do mar");
    Ok(leitura.Cm is >= -19 and <= 27, "escala física visual");
    subiu += leitura.Fase == Luneta.Mare.Subindo ? 1 : 0;
    baixou += leitura.Fase == Luneta.Mare.Baixando ? 1 : 0;
    virou += leitura.Fase == Luneta.Mare.Estavel ? 1 : 0;
}
Ok(subiu > 0 && baixou > 0 && virou > 0, "três fases existem");
foreach (float chuva in new[] { 0f, .5f, 1f })
{
    var antes = Luneta.Leitura(23.999f, chuva);
    var depois = Luneta.Leitura(.001f, chuva);
    Ok(antes.Fase == depois.Fase && Math.Abs(antes.Cm - depois.Cm) <= 1, "passagem contínua pela meia-noite");
}
foreach(bool areia in new[]{false,true})
{
    var anterior=CostaClimaVisual.TomDoSpray(-1f,areia);
    Ok(anterior==(1f,1f,1f),"spray diurno idêntico");
    for(int i=0;i<=10000;i++)
    {
        var cor=CostaClimaVisual.TomDoSpray(i/10000f,areia);
        Ok(cor.R>=.519999f&&cor.R<=1f&&cor.G>=.509999f&&cor.G<=1f&&cor.B>=.459999f&&cor.B<=1f,"tom limitado");
        Ok(cor.R<=anterior.R&&cor.G<=anterior.G&&cor.B<=anterior.B,"transição gradual");
        Ok(areia?cor.R>=cor.G&&cor.G>=cor.B:cor.B>=cor.G&&cor.G>=cor.R,"cor coerente");
        anterior=cor;
    }
    Ok(CostaClimaVisual.TomDoSpray(2f,areia)==anterior,"noite limitada");
    Ok(CostaClimaVisual.TomDoSpray(float.NaN,areia)==(1f,1f,1f),"entrada inválida segura");
}
CostaClimaVisual.QuadroDeSpray[] quadros=new CostaClimaVisual.QuadroDeSpray[27];
int chamadas=0,aceitas=0;
for(int q=0;q<10000;q++)
{
    int continuidade=unchecked(int.MaxValue-100+q);
    for(int i=0;i<quadros.Length;i++)
    {
        Ok(quadros[i].Iniciar(continuidade),"única primeira amostra");
        chamadas++;aceitas++;
        for(int repetida=0;repetida<(q+i)%5;repetida++)
        {
            chamadas++;
            Ok(!quadros[i].Iniciar(continuidade),"frota duplicada não apaga trilha");
        }
    }
}
Console.WriteLine($"Spray: {chamadas} -> {aceitas} amostras na bancada.");
var cach=new CostaClimaVisual.ValorVisual<(float,float,float,float)>[2];
var nativos=new (float,float,float,float)[2];
int tentativas=0,envios=0;
for(int i=0;i<100000;i++)
for(int vista=0;vista<2;vista++)
{
    if(i%997==0)cach[vista].Invalidar();
    var alvo=(MathF.Floor(i/20f)/5000f, i/2500, vista, .1f);
    tentativas++;
    if(cach[vista].Mudou(alvo)){envios++;nativos[vista]=alvo;}
    Ok(nativos[vista]==alvo,"parâmetros exatos por vista");
}
Ok(envios<tentativas,"menos setters");
Console.WriteLine($"Cortina: {tentativas} -> {envios} envios no ensaio.");
var rngTeto=new Random(175);
for(int i=0;i<10000;i++)
{
    float maisPerto=float.PositiveInfinity, esperado=float.PositiveInfinity;
    for(int j=0;j<12;j++)
    {
        float distancia=(float)rngTeto.NextDouble()*9-1f;
        bool proprio=rngTeto.Next(3)==0,valido=rngTeto.Next(5)!=0;
        if(valido&&!proprio&&distancia>=0&&distancia<=7)esperado=Math.Min(esperado,distancia);
        if(CostaClimaVisual.TetoMaisProximo(distancia,maisPerto,proprio,valido))maisPerto=distancia;
    }
    Ok(maisPerto==esperado,"teto externo mais próximo sem ordenar hits");
}
Ok(!CostaClimaVisual.TetoMaisProximo(float.NaN,7,false,true),"dado inválido");
Ok(!CostaClimaVisual.TetoMaisProximo(1,7,true,true),"cabine não vira teto do mapa");
var globalMemo = new CostaClimaVisual.ValorVisual<(float,float,float,float)>[11];
var globalEstado = new (float,float,float,float)[11];
int visitasGlobal=0, escritasGlobal=0;
for(int i=0;i<50000;i++)
{
    bool restaurar=i%227==0;
    for(int canal=0;canal<11;canal++)
    {
        if(restaurar){globalMemo[canal].Invalidar();globalEstado[canal]=default;}
        var alvo=(canal<2?i/1000f:MathF.Floor(i/50f)/25f, (float)canal, 0f, 1f);
        visitasGlobal++;
        if(globalMemo[canal].Mudou(alvo)){globalEstado[canal]=alvo;escritasGlobal++;}
        Ok(globalEstado[canal]==alvo,"valores de cada global após restore e mudança");
    }
}
Ok(escritasGlobal<visitasGlobal,"reduz chamadas sem aproximação");
Console.WriteLine($"Globals: {visitasGlobal} -> {escritasGlobal} escritas no ensaio.");
var memoBase=new CostaClimaVisual.ValorVisual<(float,float,float,float)>[2];
var memoTeto=new CostaClimaVisual.ValorVisual<(float,float,float,float)>[2];
var memoMatriz=new CostaClimaVisual.ValorVisual<(float,float,float,float)>[2];
var estadoBase=new (float,float,float,float)[2];
var estadoTeto=new (float,float,float,float)[2];
var estadoMatriz=new (float,float,float,float)[2];
int antigosCabine=0,novosCabine=0;
for(int i=0;i<60000;i++)
for(int vista=0;vista<2;vista++) {
    if(i%919==0){
        memoBase[vista].Invalidar();memoTeto[vista].Invalidar();memoMatriz[vista].Invalidar();
        estadoBase[vista]=estadoTeto[vista]=estadoMatriz[vista]=default;
    }
    bool carro=(i/500+vista)%5!=0 && vista==0;
    var baseAlvo=carro?(1f,(float)(i/1400),-2f,1f):(0f,0f,0f,0f);
    antigosCabine++;
    if(memoBase[vista].Mudou(baseAlvo)){novosCabine++;estadoBase[vista]=baseAlvo;}
    Ok(estadoBase[vista]==baseAlvo,"cabine desabilita/muda sem atraso");
    if(carro){
        var tetoAlvo=(.8f,(float)(i/1400),-1f,.7f);
        var matrizAlvo=(i/3f,.34f,1f,(float)vista);
        antigosCabine+=2;
        if(memoTeto[vista].Mudou(tetoAlvo)){novosCabine++;estadoTeto[vista]=tetoAlvo;}
        if(memoMatriz[vista].Mudou(matrizAlvo)){novosCabine++;estadoMatriz[vista]=matrizAlvo;}
        Ok(estadoTeto[vista]==tetoAlvo&&estadoMatriz[vista]==matrizAlvo,"recorte da cabine preservado");
    }
}
Ok(novosCabine<antigosCabine,"reduz uploads de cabine");
Console.WriteLine($"Cabine sob chuva: {antigosCabine} -> {novosCabine} setters na bancada.");
var blocosPiso=new CostaClimaVisual.ValorVisual<(int,int,int,int,int,int)>[8];
var blocoDeCadaPiso=new (int,int,int,int,int,int)[8];
int blocosAntigos=0,blocosNovos=0,amostrasAntigas=0,amostrasNovas=0;
for(int q=0;q<40000;q++)
for(int piso=0;piso<8;piso++)
{
    if((q+piso)%97==0){blocosPiso[piso].Invalidar();blocoDeCadaPiso[piso]=default;}
    bool ativa=(q/70+piso)%4!=0;
    if(!ativa)continue;
    var a=(piso,q/240,(q/400+piso)%2,piso*5,(q/350+piso)%2,piso*6);
    blocosAntigos++;
    if(blocosPiso[piso].Mudou(a)){blocoDeCadaPiso[piso]=a;blocosNovos++;}
    Ok(blocoDeCadaPiso[piso]==a,"parametros por piso, incl descarte e reativação");
    amostrasAntigas+=2;amostrasNovas+=a.Item3+a.Item5;
}
Ok(blocosNovos<blocosAntigos&&amostrasNovas<amostrasAntigas,"menos envios e amostras desligadas");
Console.WriteLine($"Piso: {blocosAntigos} -> {blocosNovos} blocos; {amostrasAntigas} -> {amostrasNovas} amostras modeladas.");



var visRemota=new CostaClimaVisual.ValorVisual<bool>[15,3];
var nativoRemoto=new bool[15,3];
int antigoRemoto=0,novoRemoto=0;
for(int q=0;q<12000;q++)
for(int i=0;i<15;i++)
{
    if((q+i*17)%701==0)
        for(int k=0;k<3;k++){visRemota[i,k].Invalidar();nativoRemoto[i,k]=!nativoRemoto[i,k];}
    bool mochila=(q/(53+i)+i)%3==0;
    bool suporte=(q/(97+i)+i)%4!=0;
    bool clarao=suporte&&(q+i)%19<2;
    for(int k=0;k<3;k++)
    {
        bool alvo=k==0?mochila:k==1?suporte:clarao;
        antigoRemoto++;
        if(visRemota[i,k].Mudou(alvo)){nativoRemoto[i,k]=alvo;novoRemoto++;}
        Ok(nativoRemoto[i,k]==alvo,"visuais remotos idênticos após estado novo/reuso");
    }
}
Ok(novoRemoto<antigoRemoto/3,"evita ativações de visuais remotos repetidas");
Console.WriteLine($"Remotos: {antigoRemoto} -> {novoRemoto} chamadas SetActive na bancada.");

var dobrasCache=new CostaClimaVisual.ValorVisual<(float,float,float,float,float,float)>[4];
var poseNativa=new (float,float,float,float,float,float)[4];
int antigasDobras=0,novasDobras=0;
for(int q=0;q<40000;q++)
for(int k=0;k<4;k++)
{
    if((q+k)%179==0){dobrasCache[k].Invalidar();poseNativa[k]=default;}
    var pose=(q/20f-(q%20)/20f,0f,k*1f,q/100,0f,1f);
    // Cada amostra lógica repetida em etapas de pose no mesmo quadro.
    for(int pass=0;pass<3;pass++)
    {
        antigasDobras++;
        if(dobrasCache[k].Mudou(pose)){novasDobras++;poseNativa[k]=pose;}
        Ok(poseNativa[k]==pose,"mesma amostra da costura depois de reativar");
    }
}
Ok(novasDobras<antigasDobras/2,"menos reavaliações exatas de dobrinhas");
Console.WriteLine($"Costuras: {antigasDobras} -> {novasDobras} amostras na bancada.");
float minimoPiscina=1f,maximoPiscina=0f;
for(int y=0;y<128;y++)
for(int x=0;x<128;x++)
{
    float u=x/128f,v=y/128f;
    float c=CostaClimaVisual.CausticaDaPiscina(u,v);
    Ok(c>=.62f&&c<=1f&&float.IsFinite(c),"caustica em faixa visível");
    Ok(c==CostaClimaVisual.CausticaDaPiscina(u+1f,v-1f),"textura sem emenda");
    minimoPiscina=Math.Min(minimoPiscina,c);maximoPiscina=Math.Max(maximoPiscina,c);
}
Ok(maximoPiscina-minimoPiscina>.15f&&CostaClimaVisual.CausticaDaPiscina(float.NaN,0)==.78f,"variação real e fallback");
float tramaMin=1f,tramaMax=0f;
for(int y=0;y<128;y++)
for(int x=0;x<128;x++)
{
    float u=x/128f,v=y/128f,t=CostaClimaVisual.TramaDaBandeirola(u,v);
    Ok(t>=.84f&&t<=1f&&float.IsFinite(t),"trama fosca dentro da faixa");
    Ok(t==CostaClimaVisual.TramaDaBandeirola(u+1f,v-1f),"trama periódica");
    tramaMin=Math.Min(tramaMin,t);tramaMax=Math.Max(tramaMax,t);
}
Ok(tramaMax-tramaMin>.1f&&CostaClimaVisual.TramaDaBandeirola(float.NaN,0)==.93f,"trama não lisa com fallback");
var cacheVento=new CostaClimaVisual.EnvelopeDoVento[240];
int envelopeAntes=0,envelopeDepois=0;
for(int frame=0;frame<5000;frame++)
{
    ulong revisao=(ulong)(frame/15);
    for(int i=0;i<cacheVento.Length;i++)
    {
        float x=(i%31)*2.4f-24f-(frame/15)%9,z=(i/31)*5.4f-18f;
        float dist=x*x+z*z;bool fora=dist>=48f*48f;
        float t=Math.Clamp((dist-28f*28f)/(48f*48f-28f*28f),0f,1f);
        float peso=fora?0f:dist<=28f*28f?1f:1f-t*t*(3f-2f*t);
        envelopeAntes++;
        if(!cacheVento[i].Ler(revisao,out bool f,out float w))
        {
            envelopeDepois++;f=fora;w=peso;
            cacheVento[i].Gravar(revisao,f,w);
        }
        Ok(f==fora&&w.Equals(peso),"mesma atenuação de vento nesta posição");
    }
}
Ok(envelopeDepois<envelopeAntes,"menos cálculos de envelope parado");
Console.WriteLine($"Vento: {envelopeAntes} -> {envelopeDepois} envelopes na bancada.");
for(int i=0;i<=10000;i++)
{
    float d=i/10000f,p=CostaClimaVisual.BordaPrateada(d,1f,0f,0f,0f);
    Ok(p>=0f&&p<=1f&&float.IsFinite(p),"orla prateada limitada");
    Ok(CostaClimaVisual.BordaPrateada(d,1f,1f,0f,0f)==0f,"temporal sem orla prateada");
    Ok(CostaClimaVisual.BordaPrateada(d,1f,0f,0f,1f)==0f,"luar sem orla solar");
    Ok(CostaClimaVisual.BordaPrateada(d,.2f,0f,.7f,0f)<=p,"luz e ocaso atenuam a orla");
}
Ok(CostaClimaVisual.BordaPrateada(0,1,0,0,0)==0&&CostaClimaVisual.BordaPrateada(1,1,0,0,0)==0&&
    CostaClimaVisual.BordaPrateada(.5f,1,0,0,0)==1,"pigmento só na borda");
int nuvensAntes=0,nuvensDepois=0;
var randomNuvem=new Random(9823);
for(int i=0;i<400000;i++)
{
    float corpo=(float)randomNuvem.NextDouble(),limite=.235f+.397f*(float)randomNuvem.NextDouble(),
        detalhe=2f*(float)randomNuvem.NextDouble();
    bool pc=i%2==0;
    float camada=Math.Min(1f,detalhe),peso=pc?Math.Max(0f,detalhe-1f):0f;
    // Explore inclusive o ruído máximo, não só amostras médias.
    float n1=i%7==0?1f:(float)randomNuvem.NextDouble(),n2=i%11==0?1f:(float)randomNuvem.NextDouble();
    float final=corpo+(n1-.5f)*.161f*camada+(n2-.5f)*.091f*peso;
    bool calcular=CostaClimaVisual.BancoPodeAparecer(corpo,limite,detalhe,pc);
    Ok(calcular||final<=limite-.052f,"banco invisível somente quando nenhuma massa pode aparecer");
    nuvensAntes+=(camada>0?1:0)+(peso>0?2:0);
    if(calcular)nuvensDepois+=(camada>0?1:0)+(peso>0?2:0);
}
Ok(nuvensDepois<nuvensAntes,"ruído de massa invisível evitado");
Console.WriteLine($"Nuvens: {nuvensAntes} -> {nuvensDepois} amostras opcionais na bancada.");
Console.WriteLine($"{testes:N0} verificações da Luneta do Cobre passaram.");
