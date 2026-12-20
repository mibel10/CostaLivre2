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

p1.transform.position=new Vector3(63f,2f,66f);
optica.Atualizar(p1,true,4,0,.85f,false,false);
Check(Perfil(p1).x==0 && CostaSsrPisoFeature.CameraDoPiso==null, "SSR começa desligado");
optica.Atualizar(p1,true,3,1,.85f,false,false,pedirSsr:true);
Check(Perfil(p1).x==1 && CostaSsrPisoFeature.CameraDoPiso==p1 && Perfil(p2).x==0,
    "SSR recebe só a câmera principal em Alto");
Shader.SetGlobalFloat(CostaSsrPisoFeature.Pronto,1f);
_ = Perfil(p1);
Check(Shader.GetGlobalFloat(CostaSsrPisoFeature.Pronto)==0, "buffer anterior nunca alimenta próximo quadro");
optica.Atualizar(p1,Ligacoes.JogoOptico(p2),4,0,.85f,false,false,pedirSsr:true);
Check(Perfil(p1).x==0 && CostaSsrPisoFeature.CameraDoPiso==null, "split desarma SSR");
optica.Atualizar(p1,true,4,0,.12f,false,false,pedirSsr:true);
Check(Perfil(p1).x==0 && CostaSsrPisoFeature.CameraDoPiso==null, "seco não arma SSR");
CostaSsrPisoFeature.Disponivel=false;
optica.Atualizar(p1,true,4,0,.85f,false,false,pedirSsr:true);
Check(Perfil(p1).x==0 && CostaSsrPisoFeature.CameraDoPiso==null, "hardware sem suporte usa ambiente");
CostaSsrPisoFeature.Disponivel=true;
p1.transform.position=new Vector3(78f,2f,40f);

// Sair de um perfil aceito deve soltar só a requisição da óptica,
// antes de consultar geometria ou memória que não fazem falta no celular.
CostaEntradasDaCamera.Definir(p1, CostaEntradasDaCamera.Fonte.Clima, true, false);
Application.isMobilePlatform = true;
Camera.leiturasDoTransform = SystemInfo.leiturasDoHardware = 0;
for (int i = 0; i < 512; ++i)
    optica.Atualizar(p1, true, 3 + (i & 1), 0, .8f, true, true);
Check(Perfil(p1) == Vector4.zero && !optica.AguaAtiva && !optica.MiragemAtiva &&
    p1.dados.requiresColorOption != CameraOverrideOption.On &&
    p1.dados.requiresDepthOption == CameraOverrideOption.On, "celular mantém profundidade do clima, não da óptica");
Check(Camera.leiturasDoTransform == 0 && SystemInfo.leiturasDoHardware == 0,
    "celular não consulta câmera nem hardware da óptica de desktop");
Application.isMobilePlatform = false;
CostaEntradasDaCamera.Definir(p1, CostaEntradasDaCamera.Fonte.Clima, false, false);
foreach (var (ativo, tv, sm, ram, vram, preset, pressao, elegivel) in new[] {
    (false,false,45,6000,3000,4,0,false), (true,true,45,6000,3000,4,0,false),
    (true,false,44,6000,3000,4,0,false), (true,false,45,4096,3000,4,0,false),
    (true,false,45,5999,3000,4,0,false), (true,false,45,6000,2999,4,0,false),
    (true,false,45,6000,3000,2,0,false), (true,false,45,6000,3000,4,2,false),
    (true,false,45,6000,3000,3,1,true),  (true,false,45,6000,3000,4,0,true) })
{
    CostaHudLayout.Atual = tv ? CostaHudLayout.Plataforma.Xbox : CostaHudLayout.Plataforma.Padrao;
    SystemInfo.graphicsShaderLevel = sm;
    SystemInfo.systemMemorySize = ram;
    SystemInfo.graphicsMemorySize = vram;
    Camera.leiturasDoTransform = SystemInfo.leiturasDoHardware = 0;
    optica.Atualizar(p1, ativo, preset, pressao, .8f, true, true);
    Check(Camera.leiturasDoTransform == (elegivel ? 1 : 0), "sem posição ou distância para perfil inelegível");
    if (ram < 6000) Check(SystemInfo.leiturasDoHardware == 1, "RAM insuficiente dispensa consulta de vídeo");
    Check(optica.AguaAtiva == elegivel && (Perfil(p1).w == 1) == elegivel, "respeitar limites da óptica");
}
SystemInfo.graphicsShaderLevel = 60;
SystemInfo.systemMemorySize = 16384;
SystemInfo.graphicsMemorySize = 4096;

foreach (bool ladoALado in new[] { false, true })
{
    foreach (int preset in new[] { 3, 4 })
    {
        Rect inicial = Ligacoes.Dividir(p1, p2, ladoALado, out int mascaraInicial);
        Check((p1.cullingMask & 1536) == 512 && (p2.cullingMask & 1536) == 1024, "cada câmera vê só a própria chuva");
        Check(inicial == new Rect(0,0,1,1), "solo anterior");
        Check(p1.rect == (ladoALado ? new Rect(0,0,.5f,1) : new Rect(0,.5f,1,.5f)), "vista P1");
        Check(p2.rect == (ladoALado ? new Rect(.5f,0,.5f,1) : new Rect(0,0,1,.5f)), "vista P2");
        Check(!p2.dados.renderPostProcessing && HarborAtmosphereFeature.SplitScreenCamera == p2,
            "P2 entra por registro explícito sem forçar pós ou tag");
        optica.Atualizar(p1, Ligacoes.JogoOptico(p2), 4, 0, .8f, true, true);
        Check(!optica.AguaAtiva && p1.dados.requiresDepthOption != CameraOverrideOption.On &&
            p1.dados.requiresColorOption != CameraOverrideOption.On, "split restaura pedidos");
        foreach (var c in new[] { p1, p2, preview }) Check(Perfil(c) == Vector4.zero, "split não vaza perfil");
        optica.Atualizar(p1, true, 4, 0, .8f, true, true);
        Check(!optica.AguaAtiva && p1.dados.requiresColorOption != CameraOverrideOption.On,
            "mesmo sem guarda de gameplay, viewport de meia tela desativa óptica");
        int antes = RTHandles.Ativos;
        var dupla = NewFeature();
        var solo1 = NewFeature();
        var solo2 = NewFeature();
        var ref1 = new Camera { tag = "MainCamera" };
        var ref2 = new Camera { tag = "MainCamera" };
        Ligacoes.AjustarAtmosfera(p1, true, false, true, 100, 0, preset);
        Check(RTHandles.Ativos == antes + 6, "sem alocação da dupla antes de desenhar P2");
        int diferentes = 0;
        for (int i = 1; i <= 4096; i++)
        {
            float ev1 = .5f * MathF.Sin(i * .1f), ev2 = -.42f * MathF.Cos(i * .08f);
            HarborAtmosphereFeature.MeterPaused = i is >= 901 and <= 1000;
            Time.frameCount = i;
            if (i == 1300) HarborAtmosphereFeature.ResetCameraHistory(ref2);
            var esperado2 = Render(solo2, ref2, i, ev2);
            var esperado1 = Render(solo1, ref1, i, ev1);
            if (i == 1300) HarborAtmosphereFeature.ResetCameraHistory(p2);
            // Alternar a ordem detecta o compartilhamento acidental de um fotômetro.
            bool inverter = i % 2 == 0;
            var primeiro = inverter ? Render(dupla, p2, i, ev2) : Render(dupla, p1, i, ev1);
            var segundo = inverter ? Render(dupla, p1, i, ev1) : Render(dupla, p2, i, ev2);
            var a = inverter ? segundo : primeiro;
            var b = inverter ? primeiro : segundo;
            Check(a.FogWrites == 1 && a.CompositeWrites == 1 && b.FogWrites == 1 &&
                b.CompositeWrites == 1 && !RenderSettings.fog, "volume nos dois sem névoa linear sobreposta");
            Check(a.Ev == esperado1.Ev && a.MeterWrites == esperado1.MeterWrites &&
                b.Ev == esperado2.Ev && b.MeterWrites == esperado2.MeterWrites, "históricos independentes");
            Check(a.UnsafeImports == 0 && b.UnsafeImports == 0 && RTHandles.Ativos == antes + 8,
                "dois alvos por fotômetro, sem reter texturas extras");
            if (a.Ev != b.Ev) diferentes++;
        }
        Check(diferentes > 0, "não aceitar comparação entre trajetórias idênticas");
        Check(Render(dupla, preview, 4097, -.4f).CompositeWrites == 0, "prévia não entra");
        var auxiliar = new Camera { tag = "MainCamera" };
        auxiliar.dados.renderPostProcessing = false;
        Check(Render(dupla, auxiliar, 4097, -.4f).CompositeWrites == 0, "tag sozinha não habilita uma terceira vista");
        auxiliar.tag = "Untagged";
        auxiliar.dados.renderPostProcessing = true;
        Check(Render(dupla, auxiliar, 4097, -.4f).CompositeWrites == 0, "pós sozinho não passa filtro de tag");
        foreach (var x in new[] { (false,false,100,0), (true,true,100,0), (true,false,64,0), (true,false,100,6) })
        {
            Ligacoes.AjustarAtmosfera(p1, x.Item1, x.Item2, true, x.Item3, x.Item4);
            Check(RenderSettings.fog && Render(dupla, p1, 4098, .2f).FogWrites == 0 &&
                Render(dupla, p2, 4098, -.2f).FogWrites == 0, "perfil sem volume usa névoa linear para os dois");
        }
        Ligacoes.Sair(p1, p2, inicial, mascaraInicial);
        Check(p1.cullingMask == mascaraInicial, "restaura máscara ao sair da dupla");
        Check(HarborAtmosphereFeature.SplitScreenCamera == null && p1.rect == inicial, "fim da dupla");
        Render(dupla, p1, 4099, .1f);
        Check(RTHandles.Ativos == antes + 6, "libera alvos do P2 mesmo com volume desligado");
        Ligacoes.AjustarAtmosfera(p1, true, false, true, 100, 0, preset);
        Check(Render(dupla, p2, 4100, -.1f).CompositeWrites == 0, "P2 não entra após sair");
        var novo = new Camera();
        Ligacoes.Dividir(p1, novo, ladoALado, out int mascaraNova);
        var volta = Render(dupla, novo, 4101, .2f);
        Check(volta.FogWrites == 1 && volta.Ev == (float)(Half).2f, "novo P2 começa sem histórico herdado");
        Ligacoes.Sair(p1, novo, inicial, mascaraNova);
        dupla.Liberar();
        solo1.Liberar();
        solo2.Liberar();
        Check(RTHandles.Ativos == antes, "descarta os históricos ao liberar o renderer");
        Console.WriteLine($"Lado a lado: {ladoALado}, preset {preset}, 4096 quadros; exposições iguais aos respectivos controles solo. Perfis leves: névoa linear nos dois.");
        optica.Atualizar(p1, Ligacoes.JogoOptico(null), 4, 0, .8f, true, true);
        Check(optica.AguaAtiva && Perfil(p1).w == 1 && Perfil(p2) == Vector4.zero, "óptica volta limpa ao solo");
    }
}
optica.Liberar();
