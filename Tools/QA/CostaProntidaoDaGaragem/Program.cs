using System;
using CostaLivre;
static class Program
{
    static int n;
    static void E(bool v) { n++; if(!v)throw new Exception("Check " + n); }
    static void Main()
    {
        for(int g=-2;g<=102;g++)
        for(int w=-2;w<=102;w++)
        for(int d=-2;d<=102;d++)
        {
            bool want = g>=22&&g<=100&&w>=0&&w<=65&&d>=0&&d<=60;
            int p=CostaProntidaoDaGaragem.Nota(g/100f,w/100f,d/100f,0,200,true);
            E((p>=0)==want);
        }
        E(CostaProntidaoDaGaragem.Nota(.25f,.64f,.55f,0,625,true) >
            CostaProntidaoDaGaragem.Nota(1f,0f,0f,0,626,true));
        E(CostaProntidaoDaGaragem.Nota(.9f,.1f,0f,0,626,true) >
            CostaProntidaoDaGaragem.Nota(.6f,.2f,.1f,0,626,true));
        E(CostaProntidaoDaGaragem.Nota(1f,0f,0f,.31f,0,true)==-1);
        E(CostaProntidaoDaGaragem.Nota(1f,0f,0f,0,0,false)==-1);
        E(CostaProntidaoDaGaragem.Nota(float.NaN,0f,0f,0,0,true)==-1);
        E(CostaProntidaoDaGaragem.Nota(1f,0f,0f,0,float.PositiveInfinity,true)==-1);
        for(int i=-20;i<=20;i++)
        for(int j=-20;j<=20;j++)
        for(int k=-5;k<=5;k++)
        {
            float x=i*.25f,y=k*.25f,z=j*.25f;
            float d=x*x+y*y+z*z;
            E(CostaProntidaoDaGaragem.Marcavel(x,y,z,.3f,0f)==(d>6.25f));
            E(!CostaProntidaoDaGaragem.Marcavel(x,y,z,.31f,0f));
        }
        E(!CostaProntidaoDaGaragem.Marcavel(5,0,0,0,-.7f));
        E(!CostaProntidaoDaGaragem.Marcavel(float.NaN,0,0,0,0));
        CostaProntidaoDaGaragem.QuadroDeVitrine quadro=default;
        for(int carro=0;carro<28;carro++)
        for(long build=0;build<1024;build++)
        {
            E(quadro.Precisa(true,true,carro,build));
            quadro.Publicar(true,true,carro,build);
            E(!quadro.Precisa(true,true,carro,build));
            E(quadro.Precisa(false,true,carro,build));
            E(quadro.Precisa(true,false,carro,build));
            quadro.Publicar(true,false,carro,build);
            E(quadro.Precisa(true,true,carro,build));
            quadro.Publicar(true,true,carro,build);
            quadro.Invalidar();
            E(quadro.Precisa(true,true,carro,build));
        }
        var random=new Random(173);
        for(int teste=0;teste<10000;teste++)
        {
            int mask=(int)random.NextInt64(int.MinValue,(long)int.MaxValue+1);
            int total=random.Next(0,40);
            for(int j=-2;j<=35;j++)
                E(CostaProntidaoDaGaragem.FavoritoValido(mask,j,total)==
                    (j>=0&&j<Math.Min(32,total)&&(((uint)mask>>j)&1)==1));
        }
        for(int caso=0;caso<16;caso++)
        for(int resposta=-1;resposta<=1;resposta++)
        {
            bool online=(caso&1)!=0,valido=(caso&2)!=0,pronto=(caso&4)!=0,expirou=(caso&8)!=0;
            var r=CostaProntidaoDaGaragem.EstadoDaOficina(online,valido,resposta,pronto,expirou);
            E((r==CostaProntidaoDaGaragem.Oficina.Abrir)==(online&&valido&&resposta==1&&pronto));
            E((r==CostaProntidaoDaGaragem.Oficina.SemSincronia)==(online&&valido&&resposta==1&&!pronto&&expirou));
            E((r==CostaProntidaoDaGaragem.Oficina.SemConfirmacao)==(online&&valido&&resposta==0&&expirou));
            E((r==CostaProntidaoDaGaragem.Oficina.Recusada)==(online&&valido&&resposta<0));
            E((r==CostaProntidaoDaGaragem.Oficina.SemSala)==(!online||!valido));
        }
        for(int total=0;total<40;total++)
        for(int a=-2;a<=40;a++)
        for(int b=-2;b<=40;b++)
            E(CostaProntidaoDaGaragem.ComparacaoValida(a,b,total)==
                (a>=0&&b>=0&&a<total&&b<total&&a!=b));
        foreach(float escala in new[]{.4f,.65f,1f,1.25f,1.6f,2f})
        {
            float fim=171f*escala;
            for(int linha=0;linha<4;linha++){
                float inicio=CostaProntidaoDaGaragem.ComparacaoY(linha)*escala;
                E(inicio+.0001f>=fim);
                fim=inicio+CostaProntidaoDaGaragem.ComparacaoLinha*escala;
            }
            E(CostaProntidaoDaGaragem.ComparacaoRodape*escala>=fim);
            E((CostaProntidaoDaGaragem.ComparacaoRodape+20f)*escala<270f*escala);
        }
        var rostos=new CostaProntidaoDaGaragem.QuadroDeAvatares();
        int atualizacoes=0;
        for(int frame=0;frame<10000;frame++)
        {
            int pagina=(frame/1000)%2,foco=(frame/800)%4-1;
            bool textura=frame%499!=0,imovel=frame%1250<1150,mudou=frame%97==0;
            bool esperado=!imovel||frame==0||frame%97==0||!textura||
                (frame-1)%1250>=1150||(frame-1)%499==0||
                (frame-1)/1000!=frame/1000||(frame-1)/800!=frame/800;
            bool render=rostos.Precisa(imovel,textura,pagina,foco,mudou);
            if(render!=esperado)throw new Exception($"Avatar preview mismatch {frame}");
            if(render){atualizacoes++;rostos.Publicar(imovel,textura,pagina,foco);}
        }
        if(atualizacoes>=10000)throw new Exception("Avatar preview never reused");
        rostos.Invalidar();
        if(!rostos.Precisa(true,true,1,0,false))throw new Exception("Hidden preview not invalidated");
        Console.WriteLine($"Avatar static preview: 10000 -> {atualizacoes} modelled renders");
        for(int a=-360;a<=360;a+=11)
        for(int x=-420;x<=420;x+=7)
        for(int y=-75;y<=75;y+=15)
        {
            bool ok=CostaProntidaoDaGaragem.GiroManual(a,x,y,out float giro);
            E(ok==(Math.Abs(x)>=8&&Math.Abs(x)>=Math.Abs(y)));
            if(ok)E(giro>=0f&&giro<360f);
        }
        E(!CostaProntidaoDaGaragem.GiroManual(float.NaN,10,0,out _));
        E(!CostaProntidaoDaGaragem.GiroManual(1,float.PositiveInfinity,0,out _));
        E(!CostaProntidaoDaGaragem.GiroManual(1,10,float.NaN,out _));
        E(CostaProntidaoDaGaragem.GiroManual(float.MaxValue,10,0,out float extremo)&&extremo>=0&&extremo<360);
        for(int flags=0;flags<128;flags++)
            E(CostaProntidaoDaGaragem.ReusarModeloDaVitrine((flags&1)!=0,(flags&2)!=0,(flags&4)!=0,
                (flags&8)!=0,(flags&16)!=0,(flags&32)!=0,(flags&64)!=0)==(flags==127));
        for(int i=0;i<65536;i+=3)
        for(int v=0;v<32;v++)
        {
            int mask=i|(i<<16);
            bool a=CostaProntidaoDaGaragem.NoFiltroDoCatalogo(mask,v,1);
            bool b=CostaProntidaoDaGaragem.NoFiltroDoCatalogo(mask,v,2);
            E(a!=b&&CostaProntidaoDaGaragem.NoFiltroDoCatalogo(mask,v,0));
            E(b==((mask&(1<<v))!=0));
        }
        E(!CostaProntidaoDaGaragem.NoFiltroDoCatalogo(-1,32,0));
        E(!CostaProntidaoDaGaragem.NoFiltroDoCatalogo(-1,1,8));
        int[] lista={1,3,4,9,17,31};
        for(int total=0;total<=lista.Length;total++)
        for(int v=-1;v<34;v++)
            E(CostaProntidaoDaGaragem.OrdemDaSelecao(lista,total,v)==Array.IndexOf(lista,v,0,total));
        E(CostaProntidaoDaGaragem.OrdemDaSelecao(lista,lista.Length+1,1)==-1);
        E(CostaProntidaoDaGaragem.OrdemDaSelecao(null,0,1)==-1);
        long[] modsComparacao=new long[28];
        for(int j=0;j<modsComparacao.Length;j++)modsComparacao[j]=j+100;
        for(int mascara=0;mascara<16000;mascara+=9)
        for(int j=-1;j<=32;j++)
        {
            bool dono=j>=0&&j<modsComparacao.Length&&(mascara&(1<<j))!=0;
            E(CostaProntidaoDaGaragem.PreparoComparado(true,mascara,j,modsComparacao)==(dono?modsComparacao[j]:0L));
            E(CostaProntidaoDaGaragem.PreparoComparado(false,mascara,j,modsComparacao)==0L);
        }
        foreach(bool online in new[]{false,true})
        foreach(int mascara in new[]{0,1,2,3,-1})
        for(int i=-1;i<=32;i++)
        {
            var builds=new long[]{123,456};
            long? confirmado=987L;
            E(CostaProntidaoDaGaragem.PreparoDaPrevia(online,mascara,i,builds,confirmado)==987L);
            long esperado=!online&&i>=0&&i<builds.Length&&(mascara&(1<<i))!=0?builds[i]:0L;
            E(CostaProntidaoDaGaragem.PreparoDaPrevia(online,mascara,i,builds,null)==esperado);
        }
        foreach(bool moto in new[]{false,true})
        for(int r=0;r<=64;r++)for(int g=0;g<=64;g++)for(int b=0;b<=64;b++)
        {
            var fundo=CostaProntidaoDaGaragem.FundoDaVitrine(r/64f,g/64f,b/64f,moto);
            E(fundo.R>=.065f&&fundo.R<=.191f&&fundo.G>=.085f&&fundo.G<=.221f&&
                fundo.B>=.105f&&fundo.B<=.251f&&fundo.R<fundo.G&&fundo.G<fundo.B);
        }
        E(CostaProntidaoDaGaragem.FundoDaVitrine(0f,0f,0f,false).R>
            CostaProntidaoDaGaragem.FundoDaVitrine(1f,1f,1f,false).R);
        var textoVel=new CostaProntidaoDaGaragem.TextoDeVelocidade();
        foreach(var cultura in new[]{"pt-BR","en-US"})
        {
            var anterior=System.Globalization.CultureInfo.CurrentCulture;
            try
            {
                System.Globalization.CultureInfo.CurrentCulture=new System.Globalization.CultureInfo(cultura);
                for(int i=0;i<=4000;i++)
                {
                    float kmh=i*.1f;
                    string a=textoVel.Ler(kmh);
                    E(a==$"  ·  {kmh:0} km/h"&&ReferenceEquals(a,textoVel.Ler(kmh)));
                }
            }
            finally{System.Globalization.CultureInfo.CurrentCulture=anterior;}
        }
        E(textoVel.Ler(float.NaN)==""&&textoVel.Ler(-1f)=="");
        int vista=0;
        foreach(int esperada in new[]{1,2,3,5,0})
        {
            vista=CostaProntidaoDaGaragem.ProximaVista(vista);
            E(vista==esperada&&CostaProntidaoDaGaragem.FovDaVitrine(vista)==(vista==5?34f:42f));
        }
        E(CostaProntidaoDaGaragem.ProximaVista(4)==0);
        {
    var ficha=new CostaProntidaoDaGaragem.TextoDaFicha();
    string primeiro=ficha.Ler("Próprio","  ·  90 km/h");
    long antes=GC.GetAllocatedBytesForCurrentThread();
    for(int j=0;j<10000;j++) E(object.ReferenceEquals(primeiro,ficha.Ler("Próprio","  ·  90 km/h")));
    E(GC.GetAllocatedBytesForCurrentThread()-antes==0);
    E(ficha.Ler("Em chamas","  ·  90 km/h")=="Em chamas  ·  90 km/h");
    E(ficha.Ler("Em chamas","  ·  95 km/h")=="Em chamas  ·  95 km/h");
}
for(int flags=0;flags<16;flags++)
    E(CostaProntidaoDaGaragem.RecuperarPerdaTotal((flags&1)!=0,(flags&2)!=0,(flags&4)!=0,(flags&8)!=0)==(flags==5));
{
    (float,float)[] guiches={(-30,40),(-40,265),(-40,495),(-40,721)};
    for(int x=-160;x<=160;x+=4)
    for(int z=-80;z<=800;z+=2)
    {
        int escolhido=CostaProntidaoDaGaragem.GuicheMaisProximo(x,z,guiches);
        double atual=double.PositiveInfinity;int esperado=-1;
        for(int k=0;k<guiches.Length;k++)
        {
            double d=Math.Pow(guiches[k].Item1-x,2)+Math.Pow(guiches[k].Item2-z,2);
            if(d<atual){atual=d;esperado=k;}
        }
        E(escolhido==esperado);
    }
    E(CostaProntidaoDaGaragem.GuicheMaisProximo(0,0,Array.Empty<(float,float)>())==-1);
    E(CostaProntidaoDaGaragem.GuicheMaisProximo(float.NaN,0,guiches)==-1);
    E(CostaProntidaoDaGaragem.GuicheMaisProximo(0,0,new[]{(float.NaN,0f),(0f,float.PositiveInfinity),(0f,1f)})==2);
}
Console.WriteLine($"{n} garage suggestion checks passed");
    }
}
