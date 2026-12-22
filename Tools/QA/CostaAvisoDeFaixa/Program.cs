using System;
using CostaLivre;
using A = CostaLivre.CostaAvisoDeFaixa;

int n=0;
void Check(bool a){n++;if(!a)throw new Exception($"case {n}");}
for (int i=0;i<A.Total;i++)
{
    var p=A.Ponto(i,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ);
    Check(A.Perto(p.x,.10f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,1.02f)==i);
    Check(A.Perto(p.x,.69f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,1.02f)<0);
    Check(A.Perto(p.x+1.07f,.10f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,1.02f)<0);
    Check(A.Perto(p.x+1.07f,.10f,p.z,CostaOrlaPorto.FaixaPortoX,CostaOrlaPorto.FaixaLesteZ,2.12f)==i);
}
for (int frame=-24000;frame<=24000;frame++)
{
    float fase=CostaFluxoViario.Fase(CostaVidaDaOrla.IndiceSinal, frame/60d);
    bool announce=A.PodeAnunciar(CostaFluxoViario.Pedestre(fase),CostaFluxoViario.Pedestre(fase+A.MargemVerde));
    Check(announce==(fase>=39f && fase<47.5f));
    if (announce)
    {
        Check(CostaVidaDaOrla.CorSolo(fase,false)==0);
        Check(CostaVidaDaOrla.CorSolo(fase,true)==0);
    }
}
foreach(int canto in new[]{-1,0,1,2,3})
foreach(int pendente in new[]{-1,0,1,2})
foreach(bool verde in new[]{false,true})
{
    var esperado=canto<0||canto>=A.Total?A.Acao.Ignorar:canto==pendente?A.Acao.Cancelar:
        verde?A.Acao.Avisar:A.Acao.Armar;
    Check(A.Escolher(canto,pendente,verde)==esperado);
}
float proximaCampainha=0f;
Check(A.PodeSoar(10f,ref proximaCampainha));
Check(!A.PodeSoar(10.5f,ref proximaCampainha)&&proximaCampainha==11.25f);
Check(A.Escolher(1,0,true)==A.Acao.Avisar); // Mantém confirmação mesmo com som bloqueado.
Check(A.PodeSoar(11.25f,ref proximaCampainha)&&proximaCampainha==12.5f);
Check(!A.PodeSoar(float.NaN,ref proximaCampainha)&&proximaCampainha==12.5f);
Check(!A.DentroDoPrazo(1f,2f));
Check(A.DentroDoPrazo(1f,1f));
Check(A.DentroDoPrazo(65.9f,1f));
Check(!A.DentroDoPrazo(66f,1f));
Check(!A.DentroDoPrazo(float.PositiveInfinity,1f));
foreach(float dt in new[]{.02f,.05f,.1f,.2f,.4f})
for(int i=0;i<=100;i++) for(int j=0;j<=100;j++)
{
    float a=i*.1f,b=j*.1f;
    float normal=CostaFluxoViario.LuzDeFreio(a,b,dt,false);
    float retido=CostaFluxoViario.LuzDeFreio(a,b,dt,true);
    Check(normal>=0f&&normal<=1f && retido>=0f&&retido<=1f);
    if(b>=a)Check(normal==0f);
    if(b<.35f)Check(retido==.75f);
    else Check(retido==normal);
}
Check(CostaFluxoViario.LuzDeFreio(float.NaN,0,.1f,true)==0f);
Check(CostaFluxoViario.LuzDeFreio(4f,0f,0f,true)==0f);
for(int i=-1000;i<=2000;i++){
float v=i/1000f;
Check(CostaFluxoViario.LimitarBrilhoFreio(v,true)==Math.Clamp(v,0f,.375f));
Check(CostaFluxoViario.LimitarBrilhoFreio(v,false)==Math.Clamp(v,0f,1f));
}
Check(CostaFluxoViario.LimitarBrilhoFreio(float.NaN,true)==0f);
foreach(bool mobile in new[]{false,true})
foreach(bool xbox in new[]{false,true})
{
    int carros=CostaDensidadeDaCidade.CarrosOriginais(mobile,xbox),ultimo=0;
    float antes=0;
    int total=carros+7;
    foreach(var passo in CostaDensidadeDaCidade.Preparacao(carros,3))
    {
        var etapa=passo.Etapa;
        Check(passo.Fracao>antes && passo.Fracao<=1f);
        Check(ultimo<carros ? etapa==CostaDensidadeDaCidade.EtapaDeFluxo.Carro&&passo.Indice==ultimo :
            ultimo<carros+3 ? etapa==CostaDensidadeDaCidade.EtapaDeFluxo.Ocorrencia&&passo.Indice==ultimo-carros :
            (int)etapa==ultimo-carros-1);
        antes=passo.Fracao;
        ultimo++;
    }
    Check(ultimo==total&&antes==1f&&carros>=10);
}
var agenda=new CostaSantaLuzAgenda.FasePorHora();
for(int hora=-60;hora<=1500;hora++)
foreach(var (abertura,fechamento) in new[]{(0,0),(8,18),(17,2),(0,6),(5,3)})
{
    float h=hora/60f;
    var fase=CostaSantaLuzAgenda.Comercio(h,abertura,fechamento);
    Check(agenda.Ler(h,abertura,fechamento)==fase);
    Check(agenda.Ler(h,abertura,fechamento)==fase);
}
Check(agenda.Ler(float.NaN,8,18)==CostaSantaLuzAgenda.Comercio(float.NaN,8,18));
for(int i=0;i<6;i++){
 var cor=CostaSantaLuzAgenda.CorDePendente(i);
 Check(cor.R is >=.8f and <=1f && cor.G is >=.7f and <=1f && cor.B is >=.5f and <=1f);
}
Check(CostaSantaLuzAgenda.CorDePendente(3).B>CostaSantaLuzAgenda.CorDePendente(5).B);
foreach(bool identidade in new[]{false,true})
foreach(bool antes in new[]{false,true})
foreach(bool depois in new[]{false,true})
{
    var entrada=new CostaCitizenRules.ClassificacaoDeCobertura(identidade);
    bool primeira=entrada.MovelAgora(antes);
    Check(primeira==(identidade||antes));
    Check(entrada.MovelAgora(depois)==(identidade||depois));
    if(!identidade&&!antes&&depois)Check(!primeira&&entrada.MovelAgora(depois));
}
CostaCitizenRules.ProvaDaVisibilidade prova=default;
Check(!prova.Atual);
for(int count=0;count<=CostaCitizenRules.MaxObservers;count++)
{
    prova.Confirmar(count);
    Check(prova.Atual==(count>0));
    prova.Invalidar();
    Check(!prova.Atual);
    prova.Confirmar(count);
    Check(prova.Atual==(count>0));
}
int antigosAtiva=0, novosAtiva=0;
var exibicao=new CostaCitizenRules.ExibicaoLocal[11];
var espelho=new bool[11];
for(int quadro=0;quadro<30000;quadro++)
for(int i=0;i<exibicao.Length;i++)
{
    bool ativa=(quadro/(55+i*3)+i)%5==0;
    if(quadro%97==0) ativa=false; // reset de cena/fluxo
    if(exibicao[i].Mudar(ativa)){espelho[i]=ativa;novosAtiva++;}
    antigosAtiva++;
    Check(espelho[i]==ativa&&exibicao[i].Ativa==ativa);
}
Check(novosAtiva<antigosAtiva/10);
exibicao[0].ObservarInicial(true);
Check(!exibicao[0].Mudar(true)&&exibicao[0].Mudar(false)&&!exibicao[0].Mudar(false));
Console.WriteLine($"Visibilidade: {antigosAtiva} -> {novosAtiva} chamadas de ativação no ensaio.");
foreach(int total in new[]{5,7})
foreach(int sal in new[]{17,71,-12,int.MaxValue})
for(int grupo=0;grupo<5000;grupo++)
{
    int vistos=0;
    for(int pos=0;pos<total;pos++)
    {
        int id=grupo*total+pos+1;
        int cor=CostaPessoasDaRua.TomPorPerfil(id,total,sal);
        Check(cor>=0&&cor<total&&(vistos&(1<<cor))==0);
        Check(cor==CostaPessoasDaRua.TomPorPerfil(id,total,sal));
        vistos|=1<<cor;
    }
    Check(vistos==(1<<total)-1);
}
for(int grupo=0;grupo<20000;grupo++) {
    int mascara=0;
    for(int i=1;i<=5;i++) {
        int id=grupo*10+i*2, cor=CostaPessoasDaRua.TomDaCapa(id);
        Check(cor>=0 && cor<5 && (mascara&(1<<cor))==0);
        Check(CostaPessoasDaRua.TomDaCapa(id-1)==cor);
        mascara|=1<<cor;
    }
    Check(mascara==31);
}
Check(CostaPessoasDaRua.TomDaCapa(int.MaxValue)>=0 && CostaPessoasDaRua.TomDaCapa(int.MaxValue)<5);
Check(CostaPessoasDaRua.TomPorPerfil(-1,5,71)==0);
Check(CostaPessoasDaRua.TomPorPerfil(1,0,71)==0);
var exibicoesReplica=new CostaCitizenRules.ExibicaoLocal[32];
var capasReplica=new CostaCitizenRules.ExibicaoLocal[32];
int tentativasReplica=0, mudancasReplica=0;
for(int q=0;q<12000;q++)
for(int i=0;i<32;i++)
{
    bool emCena=q/120%5!=0 && i<16 + q/90%17;
    bool comCapa=emCena && (i&1)==0 && q/180%3==1;
    tentativasReplica+=2;
    if(exibicoesReplica[i].Mudar(emCena))mudancasReplica++;
    if(capasReplica[i].Mudar(comCapa))mudancasReplica++;
    Check(exibicoesReplica[i].Ativa==emCena&&capasReplica[i].Ativa==comCapa);
}
Check(mudancasReplica<tentativasReplica);
Console.WriteLine($"Replica NPC: {tentativasReplica} -> {mudancasReplica} ativações na bancada.");
var angulosAlvo=new CostaCitizenRules.AngulosReplica[32];
var armazenado=new (float p,float y,float r)[32];
int eulerAntigo=0,eulerNovo=0;
for(int q=0;q<24000;q++)
for(int i=0;i<32;i++) {
    var alvo=(p:(q/120%3)*.4f, y:(q/18+i*2)%360f,r:((q/270)%5)*.5f);
    if(angulosAlvo[i].Mudou(alvo.p,alvo.y,alvo.r)){armazenado[i]=alvo;eulerNovo++;}
    eulerAntigo++;
    Check(armazenado[i]==alvo);
}
Check(eulerNovo<eulerAntigo/10);
Console.WriteLine($"Conversões de alvo angular: {eulerAntigo} -> {eulerNovo} na bancada.");

int raizAntes=0,raizDepois=0;
float limite;
for(int q=0;q<=576000;q++)
{
    float distancia2=q/1000f;
    float original=4f*Math.Clamp((MathF.Sqrt(distancia2)-4f)/13f,0f,1f);
    limite=CostaFluxoViario.LimiteDaPerseguicao(distancia2);
    Check(BitConverter.SingleToInt32Bits(original)==BitConverter.SingleToInt32Bits(limite));
    raizAntes++;
    if(distancia2>16f && distancia2<289f)raizDepois++;
}
foreach(float borda in new[]{16f,289f}) {
    float a=MathF.BitDecrement(borda),b=MathF.BitIncrement(borda);
    foreach(float d in new[]{a,borda,b})
        Check(CostaFluxoViario.LimiteDaPerseguicao(d)==4f*Math.Clamp((MathF.Sqrt(d)-4f)/13f,0f,1f));
}
Console.WriteLine($"Fuga no tráfego: {raizAntes} -> {raizDepois} raízes, mesmas velocidades.");
var quadrosSemaforo=new CostaFluxoViario.QuadroSemaforo();
int calculosSemaforo=0, consultasSemaforo=0;
for(int i=-600;i<54000;i++)
{
    double segundo=i/20d;
    bool solo=i%5400<2700;
    int total=solo?4:3;
    for(int j=0;j<4;j++)
    {
        bool calculou=quadrosSemaforo.Resolver(segundo,total,solo,out int mascara);
        consultasSemaforo++;
        if(calculou)calculosSemaforo++;
        Check(calculou==(j==0)&&mascara==CostaFluxoViario.Mascara(segundo,total,solo));
    }
}
foreach(bool solo in new[]{true,false,true})
{
    Check(quadrosSemaforo.Resolver(0d,solo?4:3,solo,out int mascara));
    Check(mascara==CostaFluxoViario.Mascara(0d,solo?4:3,solo));
}
Console.WriteLine($"Semáforos: {consultasSemaforo} -> {calculosSemaforo} decisões modeladas; mesma máscara.");
for(int modo=-5;modo<=5;modo++)
for(int preset=0;preset<5;preset++)
for(int flags=0;flags<4;flags++)
{
    bool leve=(flags&1)!=0,memoria=(flags&2)!=0;
    Check(CostaDensidadeDaCidade.ExtrasPermitidos(modo,preset,leve,memoria)==
        (!leve&&!memoria&&modo!=1&&(modo==2||preset>0)));
}
Console.WriteLine($"{n} targeted crossing-chime assertions passed.");
