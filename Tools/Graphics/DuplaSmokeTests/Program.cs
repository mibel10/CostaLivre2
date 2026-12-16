using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using CostaLivre;

void Check(bool ok,string label) { if(!ok) throw new Exception(label); }
HarborAtmosphereFeature NewFeature() {
    var feature=new HarborAtmosphereFeature();
    HarborAtmosphereFeature.MeterPaused = false;
    typeof(HarborAtmosphereFeature).GetField("atmosphereShader",BindingFlags.NonPublic|BindingFlags.Instance)!.SetValue(feature,new Shader());
    feature.Create();
    return feature;
}
RenderGraph Render(HarborAtmosphereFeature feature, Camera c,int frame,float target) {
    Time.frameCount=frame;
    var renderer=new ScriptableRenderer();
    var data=new RenderingData{cameraData=new(){
        camera=c,postProcessEnabled=c.dados.renderPostProcessing,renderType=c.dados.renderType}};
    feature.AddRenderPasses(renderer,ref data);
    var graph=new RenderGraph{TargetEv=target};
    if (renderer.Pass != null) {
        var context=new ContextContainer();
        var resources=new UniversalResourceData();
        context.Set(resources);
        context.Set(new UniversalCameraData{camera=c});
        renderer.Pass.RecordRenderGraph(graph,context);
        Check(resources.cameraColor.IsValid(),"passo atmosférico sem cor de saída");
    }
    return graph;
}

var p1=new Camera{tag="MainCamera"};
var p2=new Camera();
var preview=new Camera{tag="MainCamera",cameraType=CameraType.Reflection};
p1.transform.position=new Vector3(78f,2f,40f);
p2.transform.position=p1.transform.position;
preview.transform.position=p1.transform.position;

int id=Shader.PropertyToID("_CostaOpticaTela");
Vector4 Perfil(Camera c) {
    RenderPipelineManager.Begin(c);
    var result=Shader.GetGlobalVector(id);
    RenderPipelineManager.End(c);
    return result;
}
Console.WriteLine("Diagnóstico com classes C# de produção e dublês, sem imagem, FPS ou execução Unity.");
var optica = new CostaOpticaTela();
foreach (int preset in new[] { 3, 4 })
{
    optica.Atualizar(p1, Ligacoes.JogoOptico(null), preset, 0, .8f, true, true);
    Check(optica.AguaAtiva && p1.dados.requiresColorOption == CameraOverrideOption.On &&
        p1.dados.requiresDepthOption == CameraOverrideOption.On, $"solo preset {preset} pede buffers");
    Check(Perfil(p1).w == 1 && Perfil(p2) == Vector4.zero && Perfil(preview) == Vector4.zero,
        "isolar captura mesmo com posições idênticas");
    Check(Shader.GetGlobalVector(id) == Vector4.zero, "buffer cessa ao fim da câmera");
}

Ligacoes.Dividir(p1,p2);
optica.Atualizar(p1,Ligacoes.JogoOptico(p2),4,0,.8f,true,true);
Check(!optica.AguaAtiva&&p1.dados.requiresDepthOption!=CameraOverrideOption.On&&p1.dados.requiresColorOption!=CameraOverrideOption.On,"split restaura pedidos");
foreach(var c in new[]{p1,p2,preview}) Check(Perfil(c)==Vector4.zero,"split não vaza perfil");
optica.Atualizar(p1,true,4,0,.8f,true,true);
Check(!optica.AguaAtiva&&p1.dados.requiresColorOption!=CameraOverrideOption.On,"mesmo sem guarda de gameplay, viewport de meia tela desativa óptica");
Console.WriteLine("Água de tela elegível e isolada no solo; nenhuma das duas câmeras pede captura pela óptica em split.");
p1.rect=new Rect(0,0,1,1);
optica.Atualizar(p1,Ligacoes.JogoOptico(null),4,0,.8f,true,true);
Check(optica.AguaAtiva&&Perfil(p1).w==1&&Perfil(p2)==Vector4.zero,"optica volta limpo ao solo");
optica.Liberar();

Ligacoes.Dividir(p1,p2);
HarborAtmosphereFeature original = null;
var cameraSolo = new Camera { tag = "MainCamera" };
foreach (int preset in new[] { 3, 4 })
{
    original = NewFeature();
    var solo = NewFeature();
    Ligacoes.AjustarAtmosfera(p1, true, false, true, 100, 0, preset);
    for (int i = 1; i <= 4096; i++)
    {
        var ev = .5f * MathF.Sin(i * .1f);
        var esperado = Render(solo, cameraSolo, i, ev);
        var a = Render(original, p1, i, ev);
        var b = Render(original, p2, i, -ev);
        Check(a.FogWrites == 1 && a.CompositeWrites == 1 && b.FogWrites == 0 &&
            b.CompositeWrites == 0 && !RenderSettings.fog, "P2 sem fallback ao usar volumetria no P1");
        Check(a.Ev == esperado.Ev && a.MeterWrites == esperado.MeterWrites, "P2 atualmente não altera EV do P1");
    }
    Console.WriteLine($"Preset {preset}, 4096 quadros: P1 volumétrico e EV iguais ao solo; P2 sem passe e sem névoa linear.");
}
p2.tag="MainCamera";
Check(Render(original,p2,4097,-.4f).CompositeWrites==0,"tag sozinha não habilita P2");
p2.tag="Untagged";p2.dados.renderPostProcessing=true;
Check(Render(original,p2,4097,-.4f).CompositeWrites==0,"pós sozinho não passa filtro de tag");

p2.tag="MainCamera";
var alternado=NewFeature();
var esperadoP1=NewFeature();
int dif=0;
for(int i=1;i<=600;i++) {
    var a=Render(alternado,p1,i,i<300?-.4f:.4f);
    var b=Render(alternado,p2,i,.4f);
    var c=Render(esperadoP1,p1,i,i<300?-.4f:.4f);
    if(a.Ev!=c.Ev)dif++;
    Check(b.FogWrites==1&&b.CompositeWrites==1,"câmera indevidamente aceita");
}
Check(dif>0,"deve perder continuidade");
Console.WriteLine($"Admitir P2 sem estado separado: {dif}/600 quadros alteraram o EV de P1 (histórico alternando IDs).");

p2.tag="Untagged";p2.dados.renderPostProcessing=false;
foreach(var x in new[]{ (false,false,100,0), (true,true,100,0), (true,false,64,0), (true,false,100,6) }){
    Ligacoes.AjustarAtmosfera(p1,x.Item1,x.Item2,true,x.Item3,x.Item4);
    Check(RenderSettings.fog&&Render(original,p1,4098,.2f).FogWrites==0&&Render(original,p2,4098,-.2f).FogWrites==0,
        "perfil sem volume usa névoa linear para os dois");
}
Console.WriteLine("Android/Xbox (modo não desktop), Extremo, resolução <65% e pressão ≥6: névoa linear ligada para os dois.");
