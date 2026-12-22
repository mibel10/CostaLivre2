using System;
using Bandeja = CostaLivre.CostaBandejaDoMorro;

int testes = 0;
void Ok(bool b, string caso)
{
    testes++;
    if (!b) throw new Exception(caso);
}

foreach (int fps in new[] { 10, 20, 30, 60, 120, 240 })
{
    Bandeja b = default;
    b.Iniciar();
    for (int i = 0; i < fps * 35; i++)
        Ok(b.Avancar(1f / fps, .0f, -4.15f, false) == Bandeja.Desfecho.Nenhum, "caminhada normal preserva os copos");
    Ok(b.Copos == 4 && b.Gorjeta == 90 && b.Risco == 0f, "caminhada completa");
    b.Avancar(.05f, 0, 0, false);
    Ok(b.Avancar(.05f, 0, 0, true) == Bandeja.Desfecho.Derramou, "salto/rolamento derrama um copo");
    for (int i = 0; i < fps; i++)
        Ok(b.Avancar(1f / fps, 0f, 3f, true) == Bandeja.Desfecho.Nenhum, "um salto não perde copos extras");
    Ok(b.Copos == 3 && b.Gorjeta == 65, "gorjeta parcial");
    int total = 0, tentativas = 0;
    Ok(!b.Entregar(p => { tentativas++; return false; }), "falha no save");
    Ok(b.Ativa && b.Copos == 3 && tentativas == 1, "falha não perde a bandeja");
    Ok(b.Entregar(p => { total += p; return true; }), "salva ao tentar novamente");
    Ok(!b.Entregar(p => { total += p; return true; }) && total == 65, "entrega única");
    b.Iniciar();
    for (int i = 0; i < fps * 4 && b.Ativa; i++) b.Avancar(1f / fps, 7.9f, 0f, false);
    Ok(!b.Ativa && b.Copos == 0 && b.Gorjeta == 0, "corrida longa derrama tudo");
}
{
    Bandeja b = default;
    b.Iniciar();
    b.Avancar(.05f, 4.1f, 0f, false);
    b.Avancar(.05f, -4.1f, 0f, false);
    Ok(b.Risco > .32f && b.Copos == 4, "virada brusca balança a bandeja");
    b.PausarAmostra();
    b.Avancar(.05f, 4.1f, 0f, false);
    Ok(b.Risco < .34f, "retomar não interpreta a amostra antiga como virada");
    b.Avancar(3600, 0f, 8.9f, false);
    Ok(b.Copos == 4 && b.Risco < 1f, "quadro longo não resvala");
    float antes = b.Risco;
    b.Avancar(float.NaN, 10, 10, false);
    b.Avancar(.05f, float.NaN, 1f, true);
    Ok(b.Risco == antes, "valores inválidos são descartados");
    for (int i = 0; i < 120; i++) b.Avancar(1f / 60f, 0, .5f, false);
    Ok(b.Risco == 0f, "caminhar devagar estabiliza sem restaurar copo");
    b.Cancelar();
    Ok(!b.Ativa && b.Copos == 0, "cancelamento não concede gorjeta");
}
foreach (float x in new[] { -119f, -75f })
{
    var baixada = Bandeja.PontoGuia(x, .0f, -32f);
    Ok(baixada.x == x && baixada.y == 1.2f && baixada.z == -40f, "rota em ambos os lados da quadra");
    var meio = Bandeja.PontoGuia(x, 4.2f, -57.5f);
    Ok(meio.x == x && meio.y == 5.55f, "primeiro patamar do Alto");
    var alto = Bandeja.PontoGuia(x, 7.25f, -73.6f);
    Ok(alto == Bandeja.Destino, "as duas vielas alcançam o mirante");
    Ok(Bandeja.Perto(alto, alto.x, alto.y, alto.z, 2.23f), "terminal exato");
    Ok(!Bandeja.Perto(alto, alto.x, .0f, alto.z, 2.23f), "o piso de baixo não entrega");
}
var rng = new Random(77);
for (int j=0;j<1000;j++)
{
    Bandeja pago=default, treino=default;
    pago.Iniciar(); treino.Iniciar(true);
    for(int k=0;k<120 && pago.Ativa;k++)
    {
        float dt=(float)rng.NextDouble()*.12f;
        float vx=(float)rng.NextDouble()*4f-.5f,vz=(float)rng.NextDouble()*5f-3f;
        bool agitou=rng.Next(50)==0;
        Ok(pago.Avancar(dt,vx,vz,agitou)==treino.Avancar(dt,vx,vz,agitou),"mesma física do treino");
        Ok(pago.Copos==treino.Copos&&pago.Risco==treino.Risco&&pago.Ativa==treino.Ativa,"mesma bandeja");
        Ok(treino.Gorjeta==0,"treino não paga");
    }
    bool tem=treino.Ativa;int chamadas=0;
    Ok(treino.Entregar(_=>{chamadas++;return true;})==tem,"treino encerra");
    Ok(chamadas==0,"treino nunca chama prêmio");
    treino.Iniciar();
    Ok(!treino.Treino&&treino.Gorjeta==90,"voltar ao trabalho pago");
}
var coresDeTelha=new int[3];
var marquises=new int[3];
var caixasEscuras=0;
for(int faixa=0;faixa<CostaLivre.CostaPlantaAltoDaMare.TotalFaixas;faixa++)
for(int i=0;i<CostaLivre.CostaPlantaAltoDaMare.CasasPorFaixa;i++)
{
    var casa=CostaLivre.CostaPlantaAltoDaMare.Casa(faixa,i);
    if(casa.pavimentos==0) continue;
    int indice=i+faixa*CostaLivre.CostaPlantaAltoDaMare.CasasPorFaixa;
    for(int p=0;p<casa.pavimentos;p++)
    {
        int cor=CostaLivre.CostaPlantaAltoDaMare.Cobertura(indice,p);
        Ok(cor>=0&&cor<=2&&(cor==1)==((indice+p)%6==1),"zinco preservado, paleta limitada");
        coresDeTelha[cor]++;
        var m=CostaLivre.CostaPlantaAltoDaMare.MarquiseDaJanela(indice,p);
        Ok(m.tipo>=0&&m.tipo<3&&m.altura>=.05f&&m.altura<=.15f&&m.fundo>=.20f&&m.fundo<=.30f,"marquise cabe sem novo volume");
        Ok(Math.Abs((.44f+m.altura*.5f)-m.altura*.5f-.44f)<.000001f&&
            Math.Abs((m.fundo-.20f)*.5f-m.fundo*.5f+.10f)<.000001f,"bordas de apoio preservadas");
        marquises[m.tipo]++;

    }
    int mascara=0;
    for(int pos=-1;pos<=1;pos++)
        mascara|=1<<CostaLivre.CostaPlantaAltoDaMare.RoupaDoVaral(indice,pos);
    Ok(mascara==7,"varal mantém as três cores, só varia posição");
    if(CostaLivre.CostaPlantaAltoDaMare.CaixaEscura(indice))
    { caixasEscuras++; Ok(indice%3!=1,"cisterna escura apenas em laje com caixa"); }
}
Ok(coresDeTelha[0]>coresDeTelha[1] && coresDeTelha[1]>0 && coresDeTelha[2]>0 && caixasEscuras>0,
    "predomínio de concreto e azul, variedade presente");
Ok(marquises[0]>0&&marquises[1]>0&&marquises[2]>0,"três tipos na cidade real");
int[] estilos=new int[3];
for(int faixa=0;faixa<CostaLivre.CostaPlantaAltoDaMare.TotalFaixas;faixa++)
for(int casa=0;casa<CostaLivre.CostaPlantaAltoDaMare.CasasPorFaixa;casa++)
for(int andar=0;andar<CostaLivre.CostaPlantaAltoDaMare.Casa(faixa,casa).pavimentos;andar++)
{
    int estilo=CostaLivre.CostaPlantaAltoDaMare.EstiloJanela(casa+faixa*CostaLivre.CostaPlantaAltoDaMare.CasasPorFaixa,andar);
    Ok(estilo>=0&&estilo<3,"estilo dentro da paleta");
    estilos[estilo]++;
    for(int peca=-1;peca<=1;peca++)
    {
        var grade=CostaLivre.CostaPlantaAltoDaMare.GradeDaJanela(estilo,peca);
        Ok(Math.Abs(grade.X)+grade.Largura*.5f<=.395f&&Math.Abs(grade.Y)+grade.Altura*.5f<=.35f,"grade dentro do vão");
        if(peca==0&&estilo==0)Ok(grade.X==0f&&grade.Y==0f&&grade.Largura==.034f&&grade.Altura==.67f,"estilo original preservado");
    }
}
Ok(estilos[0]>0&&estilos[1]>0&&estilos[2]>0,"três estilos nas casas reais");
int portasBaixas=0;
for(int i=0;i<128;i++)
{
    int mascara=0;
    for(int j=0;j<3;j++)
        mascara|=1<<CostaLivre.CostaPlantaAltoDaMare.JanelaDaCasaBaixa(i,j);
    Ok(mascara==7,"três aberturas de serralheria sem repetição");
    portasBaixas|=1<<CostaLivre.CostaPlantaAltoDaMare.PortaDaCasaBaixa(i);
}
Ok(portasBaixas==31,"variantes de porta existentes");
Console.WriteLine($"{testes:N0} verificações da Bandeja do Morro passaram.");
