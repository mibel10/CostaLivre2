using System;
using System.IO;
using System.Linq;
using CostaLivre;
using A = CostaLivre.CostaAmostraDesempenho;
int n=0;
void Check(bool b){n++;if(!b)throw new Exception("case "+n);}
foreach(int fps in new[]{15,20,30,60,120,240})
for(int t=0;t<64;t++)
{
    A.Relogio relogio=default;
    A.Intervalo parcial=default;
    double agora=10000d;
    relogio.Iniciar(agora);
    int quadros=0;
    for(int i=0;i<t*7;i++)
    {
        agora+=i%17==0?.145:1d/fps;
        if(relogio.Terminou)break;
        Check(relogio.Avancar(agora,out int trecho,out float ms));
        Check(trecho>=0&&trecho<A.Segundos);
        parcial.Somar(ms,fps);
        quadros++;
        Check(A.ParcialExportavel(quadros,parcial));
        Check(!A.ParcialExportavel(quadros+1,parcial));
    }
    Check(A.ParcialExportavel(quadros,parcial)==(quadros>0));
    Check(parcial.acima100ms<=parcial.acima50ms&&parcial.acima50ms<=quadros);
}
A.Intervalo ruim=new(){amostras=1,tempoMs=double.NaN,picoMs=1f};
Check(!A.ParcialExportavel(1,ruim));
ruim.tempoMs=10d;ruim.picoMs=float.PositiveInfinity;
Check(!A.ParcialExportavel(1,ruim));
foreach(bool pt in new[]{false,true})
foreach(bool completa in new[]{false,true})
{
    string resumo=CostaExportacaoBenchmark.Resumo(pt,completa,1800,30,60,25,20,40,5,190,"0.5","Windows","i5","Intel HD",1280,720,1,80,100);
    Check(resumo.Contains("1800")&&resumo.Contains("≥50 ms: 5")&&resumo.Contains("Intel HD"));
    Check(resumo.Contains("FPS 60.0")==completa);
    Check(!resumo.Contains("GUID")&&!resumo.Contains("AppData"));
}
Check(CostaExportacaoBenchmark.Resumo(true,false,0,0,0,0,0,0,0,0,null,null,null,null,0,0,0,0,0)==null);
var dir=Directory.CreateTempSubdirectory("cl2-benchmark-");
try{
    string file=Path.Combine(dir.FullName,"parcial.json");
    string json="{\"estado\":\"interrompido\",\"completa\":false,\"segundosMedidos\":2.5}";
    Check(CostaExportacaoBenchmark.Publicar(file,json));
    Check(File.ReadAllText(file)==json);
    Check(!CostaExportacaoBenchmark.Publicar(file,"não substituir"));
    Check(File.ReadAllText(file)==json);
    string failure=Path.Combine(dir.FullName,"falha.json");
    Check(!CostaExportacaoBenchmark.Publicar(failure,json,(_,_)=>throw new IOException("teste")));
    Check(!File.Exists(failure) && !Directory.GetFiles(dir.FullName).Any(x=>x.EndsWith(".partial")));
    Check(!CostaExportacaoBenchmark.Publicar(null,json));
    Check(!CostaExportacaoBenchmark.Publicar("",json));
    Check(!CostaExportacaoBenchmark.Publicar(failure," "));
    Check(!CostaExportacaoBenchmark.Publicar(failure,json,null));
    Check(!CostaExportacaoBenchmark.Publicar(dir.FullName+"/invalid\0name",json));
    Check(!CostaExportacaoBenchmark.Publicar(failure,json,(_,_)=>throw new ArgumentException("teste")));
    Check(!File.Exists(failure)&&!Directory.GetFiles(dir.FullName).Any(x=>x.EndsWith(".partial")));

}finally{dir.Delete(true);}
foreach(bool pt in new[]{true,false})
foreach(bool mesmo in new[]{true,false})
{
    string texto=CostaExportacaoBenchmark.Comparacao(pt,20d,25d,mesmo,true);
    Check(texto.Contains("20")&&texto.Contains("25")&&texto.Contains("+5")&&
        texto.Contains(pt?"percurso pode variar":"route may vary"));
    Check(CostaExportacaoBenchmark.Comparacao(pt,50d,45d,mesmo).Contains("-5"));
    Check(CostaExportacaoBenchmark.Comparacao(pt,0d,45d,mesmo)=="");
    Check(CostaExportacaoBenchmark.Comparacao(pt,45d,double.NaN,mesmo)=="");
}
Check(!CostaExportacaoBenchmark.Comparacao(true,20.01d,20d,true).Contains("-0"));
Check(CostaExportacaoBenchmark.Comparacao(true,20d,25d,false).Contains("condições diferentes"));
foreach(int fps in new[]{20,30,40,60,120,240})
{
    A.Intervalo janela=default;
    int alvo=0,em60=0;
    for(int i=1;i<=20000;i++)
    {
        float ms=i*.01f;
        janela.Somar(ms,fps);
        if(ms<=1000f/fps)alvo++;
        if(ms<=1000f/60f)em60++;
    }
    Check(janela.dentroDoAlvo==alvo&&janela.dentroDe60==em60&&janela.amostras==20000);
    Check(A.PercentualNoOrcamento(alvo,janela.amostras)==100d*alvo/20000d);
    string resumo=CostaExportacaoBenchmark.Resumo(true,true,20000,30,60,40,20,30,0,40,
        "teste","Windows","CPU","GPU",1280,720,1,100,100,fps,alvo,em60);
    Check(resumo.Contains("Quadros ≤16,7 ms (60 FPS):")&&resumo.Contains("%"));
    Check(resumo.Contains("Dentro do alvo")== (fps!=60));
}
Check(A.PercentualNoOrcamento(-1,3)==-1&&A.PercentualNoOrcamento(4,3)==-1&&A.PercentualNoOrcamento(0,0)==-1);
Check(A.FpsDaJanela(new A.Intervalo{amostras=1,tempoMs=3000})==1d/3d);
Check(A.FpsDaJanela(new A.Intervalo{amostras=60,tempoMs=1000})==60d);
Check(A.FpsDaJanela(new A.Intervalo{amostras=0,tempoMs=1000})<0d);
Check(A.FpsDaJanela(new A.Intervalo{amostras=1,tempoMs=double.NaN})<0d);
Console.WriteLine($"{n} benchmark sampling/partial export checks passed.");
