"""Exercita o relógio, a troca e o cancelamento dos WAV reais. Não emula um Player Unity."""
import os
import re
from pathlib import Path
import subprocess
import tempfile

base = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype"


def secao(nome, inicio, fim=None):
    texto = (base / (nome + ".cs")).read_text(encoding="utf8")
    p = texto.index(inicio)
    if fim is not None:
        return texto[p: texto.index(fim, p)]
    # Classe ou método: pare na chave de fechamento com a mesma indentação.
    # Comentários e atributos do próximo membro não fazem parte da bancada.
    margem = texto[texto.rfind("\n", 0, p) + 1:p]
    fechamento = re.search(r"^" + re.escape(margem) + r"}[ \t]*$", texto[p:], re.MULTILINE)
    if not margem.isspace() or not fechamento:
        raise ValueError(f"Não foi possível isolar {inicio} em {nome}.cs")
    return texto[p:p + fechamento.end()]


with tempfile.TemporaryDirectory(prefix="CostaVoz-") as pasta:
    projeto = Path(pasta)
    (projeto / "Falas.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings><Nullable>disable</Nullable></PropertyGroup>
    </Project>""", encoding="utf8")
    for arquivo in ("CostaVozFrete.cs", "CostaDialogueLevel.cs"):
        (projeto / arquivo).write_bytes((base / arquivo).read_bytes())
    cais = secao("CostaMareDeVirada", "internal static class CostaPlanoDoCais")
    metodos = secao("HarborRunUltimoFrete", "private CostaVozFrete vozFrete;", "private CostaWorldBeacon")
    galeria = secao("CostaCinematic", "internal static Line FalaLocal(")
    (projeto / "Testes.cs").write_text(r'''
using UnityEngine;
namespace UnityEngine
{
    public static class Mathf
    {
        public static int Clamp(int x, int a, int b) => Math.Clamp(x,a,b);
        public static float Clamp(float x, float a, float b) => Math.Clamp(x,a,b);
        public static int Min(int a, int b) => Math.Min(a,b);
        public static float Min(float a, float b) => Math.Min(a,b);
        public static float Max(float a, float b) => Math.Max(a,b);
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static float Abs(float x) => Math.Abs(x);
    }
    public static class Time { public static float unscaledDeltaTime, unscaledTime; }
    public static class Application { public static bool isFocused = true; }
    public class GameObject
    {
        public AudioSource som;
        public T AddComponent<T>() where T : AudioSource, new() { var fonte=new T(); som=fonte; return fonte; }
    }
    public class AudioSource
    {
        public int priority;
        public float time, volume, spatialBlend;
        public bool isPlaying, playOnAwake, loop;
        public AudioClip clip;
        public List<string> ordem = new();
        public void Play() { ordem.Add(clip.id); isPlaying=true; }
        public void Stop() => isPlaying=false;
        public void Pause() => isPlaying=false;
        public void UnPause() => isPlaying=clip!=null;
    }
    public enum AudioClipLoadType { DecompressOnLoad }
    public enum AudioDataLoadState { Unloaded, Loaded, Failed }
    public class AudioClip
    {
        public AudioDataLoadState loadState = AudioDataLoadState.Loaded;
        public AudioClipLoadType loadType=AudioClipLoadType.DecompressOnLoad;
        public string id;
        public int samples,channels=1;
        public float length;
        readonly byte[] dados;
        public AudioClip(string path)
        {
            dados=File.ReadAllBytes(path);
            id=Path.GetFileNameWithoutExtension(path);
            samples=(dados.Length-44)/2;
            length=samples/22050f;
        }
        public void LoadAudioData() => loadState=AudioDataLoadState.Loaded;
        public bool GetData(float[] bloco,int inicio)
        {
            for(int i=0;i<bloco.Length;i++)
                bloco[i]=BitConverter.ToInt16(dados,44+2*(inicio+i))/32768f;
            return true;
        }
    }
    public class ResourceRequest { public bool isDone; public object asset; }
    public static class Resources
    {
        public static string raiz;
        public static Dictionary<string,ResourceRequest> esperas = new();
        public static T Load<T>(string id) where T : class
        {
            string path=Path.Combine(raiz,id+".wav");
            return File.Exists(path) ? new AudioClip(path) as T : null;
        }
        public static ResourceRequest LoadAsync<T>(string id) where T : class =>
            esperas[id]=new ResourceRequest { isDone=true, asset=Load<T>(id) };
    }
}
namespace CostaLivre
{
    static class CostaAudioMix
    {
        internal enum Canal { Dialogo }
        internal static void Roteiar(AudioSource s, Canal c) {}
    }
    static class CostaText { internal static string L(string en,string pt) => pt; }
    ''' + cais + '''
    class Teste
    {
        public struct Line { public float start,seconds; public AudioClip voice; public string english, portuguese; }
        ''' + galeria + '''
        class Tela { public bool Active = false, BlocksGameplay = false; }
        enum FieldOverlay { Frete, None, Outro }
        FieldOverlay overlay;
        readonly GameObject gameObject = new();
        readonly Tela deathScreen = new(), cinematics = new();
        bool worldReady=true, soloFrete=true, EmCenaDoCais, TransicaoDaSala=false, inMenu=false, pauseMenu=false,
            FalhaDaCampanhaAtiva=false, aplicativoSuspenso=false, pausedForFocus=false, photoActive=false;
        float revelacaoFrete, interiorNoticeUntil;
        string interiorNotice;
        void ShowWorldNotice(string texto) { interiorNotice=texto; interiorNoticeUntil=Time.unscaledTime+4.2f; }
        ''' + metodos + r'''
        int total;
        void Ok(bool cond,string erro) { total++; if(!cond) throw new Exception(erro); }
        void Rodar()
        {
            Time.unscaledDeltaTime=.02f;
            foreach (var arquivo in Directory.GetFiles(Path.Combine(Resources.raiz,"Harbor/Falas"),"galeria_*.wav"))
            {
                string id=Path.GetFileNameWithoutExtension(arquivo);
                var fala=FalaLocal(id,"Guia",.8f,3.4f,"Speech","Fala");
                Ok(fala.voice?.id==id && fala.portuguese=="Guia: Fala" && fala.english=="Guide: Speech",id);
                Ok(FalaLocal(id,"Guia",0f,.1f,"","").voice==null,"Janela insuficiente");
            }
            Ok(FalaLocal("inexistente","Guia",0f,4.2f,"","").voice==null,"Sem arquivo");
            overlay=FieldOverlay.Frete;
            VozFrete.Tocar(CostaVozFrete.Convite);
            AtualizarVozFrete();
            var som=gameObject.som;
            Ok(som.clip.id=="frete_convite" && vozFrete.Falando,"Convite");
            for (int i=0;i<100;i++) AtualizarVozFrete();
            Ok(som.ordem.Count==1,"Oferta repetida");
            vozFrete.Parar();
            overlay=FieldOverlay.None;
            foreach(var voz in new[]{CostaVozFrete.Avenida,CostaVozFrete.Mercado,CostaVozFrete.Barca,CostaVozFrete.Portao})
            {
                AvisarFrete(voz);
                AtualizarVozFrete();
                Ok(vozFrete.Falando && voz.Caminho.EndsWith(som.clip.id) && som.volume>0 && som.volume<1,"Rota");
                Application.isFocused=false; AtualizarVozFrete(); Ok(!vozFrete.Falando,"Pausa");
                Application.isFocused=true; AtualizarVozFrete(); Ok(vozFrete.Falando,"Retorno");
            }
            ShowWorldNotice("Outro aviso");
            AtualizarVozFrete();
            Ok(som.clip==null && !som.isPlaying,"Aviso substituído");
            AvisarFrete(CostaVozFrete.Avenida); AtualizarVozFrete();
            soloFrete=false; AtualizarVozFrete(); Ok(som.clip==null,"Cancelou ao sair do solo");
            soloFrete=true;
            foreach(int hz in new[]{10,30,45,60,90,120})
            {
                som.ordem.Clear();
                EmCenaDoCais=true;
                for(int f=0; ;f++)
                {
                    revelacaoFrete=(float)f/hz;
                    if(CostaPlanoDoCais.Encerrar(revelacaoFrete,false)) break;
                    AtualizarVozFrete();
                    var fala=CostaVozFrete.NoCais(revelacaoFrete);
                    int pos=CostaPlanoDoCais.Fala(revelacaoFrete);
                    float teto=pos==2 ? CostaPlanoDoCais.Duracao : CostaPlanoDoCais.InicioFala(pos+1);
                    Ok(Math.Abs(teto-CostaPlanoDoCais.InicioFala(pos)-fala.Janela)<.001f,"Duração da legenda");
                    Ok(fala.Caminho.EndsWith(som.clip.id) && som.ordem.Count==pos+1,"Ordem/relógio");
                }
                Ok(string.Join(",",som.ordem)=="frete_som,frete_palco,frete_enchente","Sequência");
                vozFrete.Parar(); Ok(!som.isPlaying && som.clip==null,"Fim");
            }
            var requisicao=Resources.esperas["Harbor/Falas/frete_palco"];
            requisicao.isDone=false;
            revelacaoFrete=3.01f; AtualizarVozFrete(); Ok(!som.isPlaying,"Atraso no disco");
            requisicao.isDone=true;
            revelacaoFrete=3.4f; AtualizarVozFrete(); Ok(som.clip.id=="frete_palco" && Math.Abs(som.time-.5f)<.001f,"Busca no áudio");
            revelacaoFrete=6f; AtualizarVozFrete(); Ok(som.clip.id=="frete_enchente","Salto de frame");
            vozFrete.Parar(); EmCenaDoCais=false; AtualizarVozFrete(); Ok(som.clip==null,"Pular");
            requisicao.isDone=false; EmCenaDoCais=true; revelacaoFrete=3.1f; AtualizarVozFrete();
            revelacaoFrete=5.7f; AtualizarVozFrete(); requisicao.isDone=true; AtualizarVozFrete();
            Ok(som.clip.id=="frete_enchente","Pedido obsoleto");
            requisicao.asset=null; revelacaoFrete=3.2f; AtualizarVozFrete();
            Ok(som.clip==null && CostaVozFrete.NoCais(revelacaoFrete).Texto.StartsWith("Lia:"),"Só legenda");
            Console.WriteLine($"{total} verificações: galeria, oferta, rotas, foco, cais a 10–120 Hz, atraso, salto e áudio ausente. Fontes de teste, WAV reais.");
        }
        public static void Main(string[] args) { Resources.raiz=args[0]; new Teste().Rodar(); }
    }
}
''', encoding="utf8")
    subprocess.run([os.getenv("DOTNET", "dotnet"), "run", "--project", str(projeto / "Falas.csproj"),
                    "-p:NuGetAudit=false", "--disable-build-servers", "--", str(base / "Resources")], check=True)
