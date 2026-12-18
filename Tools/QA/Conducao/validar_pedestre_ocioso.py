"""Exercita a varredura de pedestre e a sincronização reais com contatos injetados.

Não carrega cenas nem dados do jogador, não executa o Player e não usa PhysX.
"""
from pathlib import Path
import os
import re
import subprocess
import tempfile

root = Path(__file__).resolve().parents[3]
a = root / "Assets/HarborPrototype"

def fase(arq,inicio,fim):
    s=(a/(arq+".cs")).read_text()
    p=s.index(inicio)
    return s[p:s.index(fim,p)]
coast=fase("HarborRun","        private bool CoastIdleVehicles(", "        private readonly Stack<FieldOverlay>")
sweep=fase("CostaVehicle","        internal bool SweepsPedestrian(", "        internal bool SetAuthoritativePose(")
veiculo = (a / "CostaVehicle.cs").read_text(encoding="utf-8")
ini=veiculo.index("                if (actualDistance > 0f)\n                    SpinWheels")
fim=veiculo.index("            finally",ini)
miolo=veiculo[ini:fim]
# A pose, os contatos e o relógio são do dublê; a decisão de sucesso é do jogo.
inicio_saida=miolo.index("                bool percorreu")
sinal=miolo[inicio_saida:miolo.rindex("            }")]
inicio=veiculo.index("                    Root.SetPositionAndRotation(origin, initial);")
volta=re.search(r"return [^;]+;", veiculo[inicio:]).group()
text="""
using System;
using UnityEngine;
namespace CostaLivre;
static class Physics { public static int Sync; public static void SyncTransforms()=>Sync++; }
static class CostaParkour { public static Vector3 Planar(Vector3 v)=>new(v.x,0f,v.z); }
internal class CostaVehicle
{
    internal readonly Transform Root=new();
    internal float Speed=4.5f,TopSpeed=24f;
    internal bool RetiradoDoFluxo, AcrobaciaPendente;
    internal Vector3 Ajuste=new(.205f,0f,0f), Avanco;
    internal bool Voltar;
    internal bool PercorreuNoDrive {get;private set;}

    readonly Caixa body=new();
    internal class Caixa { internal Vector3 center=new(0,.75f,0),size=new(2,1.5f,4.5f); }
    internal bool Drive(Vector2 input,bool frear,bool acrobacias)
    {
        if(input.sqrMagnitude!=0f || frear) throw new Exception("ensaio só de veículo em costa sem input");
        PercorreuNoDrive=false;
        var inicioDoPasso=Root.position;
        var origin=Root.position+=Ajuste;
        Root.position+=Avanco;
        float actualDistance=Avanco.magnitude;
        if(Voltar) { Root.position=origin; """+volta+""" }
        var posicaoFinal=Root.position;
        """+sinal+"""
    }
"""+sweep+"""
}
internal sealed class HarborRun
{
    class Estado {internal bool Online,Hosting;}
    class Fluxo {internal CostaVehicle[] VehiclesForAudio;}
    class Jogador {internal readonly Transform transform=new(); internal float height=1.8f,radius=.35f;}
    readonly Fluxo traffic=new();
    readonly Estado session=new();
    readonly Jogador player=new();
    CostaVehicle car;
    CostaVehicle RebocadoGuinchoRealSolo;
    bool VeiculoOcupadoPelaDupla(CostaVehicle _) => false;
    CostaVehicle[] cars,soloFleet;
    float knockbackTimer;
    int dano;
    void LaunchPlayer(Vector3 v,int dano)=>this.dano+=dano;
"""+coast+"""
    public static int Main()
    {
        int falhas=0;
        var margem=.205f;
        void Caso(string nome, Vector3 ajuste, Vector3 avanco, Vector3 pe,
            bool voltar, float speed, bool sync, bool derrubar, bool defer=false)
        {
            var h=new HarborRun();
            var ocioso=new CostaVehicle { Ajuste=ajuste, Avanco=avanco, Voltar=voltar, Speed=speed };
            h.cars=h.soloFleet=new[]{ocioso};
            h.player.transform.position=pe;
            if (defer) h.car=new CostaVehicle(){TopSpeed=24f};
            if (defer) h.car.Root.position=new(50,0,0);
            Physics.Sync=0;
            bool pendente=h.CoastIdleVehicles(defer:defer,checkPedestrians:true);
            bool ok=Physics.Sync==(sync&&!defer?1:0) && pendente==(sync&&defer) && (h.dano>0)==derrubar;
            falhas+=ok?0:1;
            Console.WriteLine($"{(ok?"OK":"FALHA")} {nome}: sync={Physics.Sync}, pendente={pendente}, dano={h.dano}, x={ocioso.Root.position.x:F3}, z={ocioso.Root.position.z:F3}");
        }
        const float meiaCaixaFisica=1f-.015f, raio=.35f;
        float perto=1f+raio-.007f;
        if(perto-meiaCaixaFisica<=raio||perto-1f>=raio)throw new Exception("fixture de folga");
        Vector3 lateral=new(margem,0,0), passo=new(0,0,.32f), peLateral=new(margem+perto,0,0);

        Caso("correção lateral pura com sonda livre",lateral,default,peLateral,false,4.5f,true,false);
        Caso("retorno à origem corrigida, sem rolagem",lateral,passo,peLateral,true,4.5f,true,false);
        Caso("lateral e avanço legítimo",lateral,passo,new(margem,0,2.72f),false,4.5f,true,true);
        Caso("costa antiga para frente",default,passo,new(0,0,2.72f),false,4.5f,true,true);
        Caso("costa antiga para trás",default,new(0,0,-.32f),new(0,0,-2.72f),false,4.5f,true,true);
        Caso("ficou completamente preso",default,default,new(0,0,2.5f),false,4.5f,false,false);
        Caso("movimento real abaixo do limiar",default,passo,new(0,0,2.72f),false,3.9f,true,false);
        Caso("coleção adia o sync se o motorista está longe",lateral,default,peLateral,false,4.5f,true,false,true);
        Console.WriteLine($"Condução ociosa: {8-falhas}/8 casos de varredura e sincronização.");
        return falhas==0?0:1;
    }
}
"""
with tempfile.TemporaryDirectory(prefix="costa-reposicao-qa16-") as d:
    p=Path(d)
    motor=(root/"Tools/MarePercursoTests/MotorSimulado.cs").read_text()
    motor=motor.replace("public struct Vector2\n    {","public struct Vector2\n    {\n        public static Vector2 zero=>default;")
    motor=motor.replace("public static Quaternion identity => default;", "public static Quaternion identity => default; public static Quaternion Inverse(Quaternion q)=>Euler(0,-q.EulerAngles.y,0);")
    (p/"Motor.cs").write_text(motor)
    (p/"Prova.cs").write_text(text)
    (p/"NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    (p/"Prova.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net8.0</TargetFramework><OutputType>Exe</OutputType><NoWarn>0649;0414</NoWarn><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>""")
    syscmd=[os.environ.get("DOTNET", "dotnet"),"run","-c","Release","--project","Prova.csproj"]
    raise SystemExit(subprocess.run(syscmd,cwd=p).returncode)
