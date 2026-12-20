using System;
using CostaLivre;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

var render = new DadosRenderer();
var suave = new ScreenSpaceAmbientOcclusion { name = "ScreenSpaceAmbientOcclusion", isActive = true };
var forte = new ScreenSpaceAmbientOcclusion { name = "Costa SSAO Forte" };
render.rendererFeatures.Add(suave);
render.rendererFeatures.Add(forte);
var pipeline = new UniversalRenderPipelineAsset { rendererDataList = new[] { render } };
var jogo = new Camera { Dados = new() };
var efeito = new CostaOclusaoPipelines(pipeline, jogo);
var secundaria = new Camera();
var previa = new Camera { targetTexture = new object() };
var reflexo = new Camera { cameraType = CameraType.Reflection };
int total = 0;
Checar(0, "antes da primeira câmera");
for (int i = 0; i <= 2; i++)
{
    efeito.Aplicar(i);
    RenderPipelineManager.Iniciar(jogo);
    Checar(i, "câmera principal");
    foreach (var outra in new[] { previa, reflexo, secundaria })
    {
        RenderPipelineManager.Iniciar(outra);
        Checar(0, "câmera auxiliar dentro de jogo");
        RenderPipelineManager.Terminar(outra);
        Checar(i, "restaura a câmera de jogo");
    }
    RenderPipelineManager.Terminar(jogo);
    Checar(0, "encerramento de jogo");
    foreach (var outra in new[] { previa, reflexo, secundaria })
    {
        RenderPipelineManager.Iniciar(outra);
        Checar(0, "câmera auxiliar independente");
        RenderPipelineManager.Terminar(outra);
        Checar(0, "encerramento auxiliar");
    }
}

efeito.Aplicar(2);
foreach (var faixa in new[] { new Rect { width = .5f, height = 1 }, new Rect { width = 1, height = .5f } })
{
    jogo.rect = faixa;
    RenderPipelineManager.Iniciar(jogo);
    Checar(0, "tela dividida sem textura de outra vista");
    RenderPipelineManager.Terminar(jogo);
}
jogo.rect = new Rect { width = 1, height = 1 };
jogo.Dados.renderType = CameraRenderType.Overlay;
RenderPipelineManager.Iniciar(jogo);
Checar(0, "overlay desabilitado");
RenderPipelineManager.Terminar(jogo);
jogo.Dados.renderType = CameraRenderType.Base;
jogo.stereoEnabled = true;
RenderPipelineManager.Iniciar(jogo);
Checar(0, "estéreo desabilitado");
RenderPipelineManager.Terminar(jogo);
jogo.stereoEnabled = false;
efeito.Restaurar();
Checar(1, "restaura o estado autorado");
RenderPipelineManager.Iniciar(jogo);
Checar(1, "callback removido");
RenderPipelineManager.Terminar(jogo);
Console.WriteLine($"{total} verificações na seleção real do renderizador, com eventos de câmera simulados.");

void Checar(int modo, string caso)
{
    if (suave.isActive != (modo == 1) || forte.isActive != (modo == 2))
        throw new InvalidOperationException(caso);
    total++;
}
