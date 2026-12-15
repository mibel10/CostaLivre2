using System;
using CostaLivre;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Rendering.Universal.CameraOverrideOption;
using Fonte = CostaLivre.CostaEntradasDaCamera.Fonte;

static void Verificar(Camera camera, CameraOverrideOption profundidade, CameraOverrideOption cor)
{
    if (camera.Dados.requiresDepthOption != profundidade || camera.Dados.requiresColorOption != cor)
        throw new Exception($"Texturas da câmera: esperado {profundidade}/{cor}, encontrado " +
            $"{camera.Dados.requiresDepthOption}/{camera.Dados.requiresColorOption}.");
}

var jogo = new Camera(CameraType.Game, UsePipelineSettings, Off);
var espelho = new Camera(CameraType.Reflection, Off, Off);
var outroJogo = new Camera(CameraType.Game, Off, UsePipelineSettings);
CostaEntradasDaCamera.Definir(espelho, Fonte.Clima, true, true);
Verificar(espelho, Off, Off);
CostaEntradasDaCamera.Definir(jogo, Fonte.Clima, true, false);
Verificar(jogo, On, Off);
CostaEntradasDaCamera.Definir(jogo, Fonte.Reflexos, true, true);
Verificar(jogo, On, On);
CostaEntradasDaCamera.Definir(jogo, Fonte.PosProcessamento, false, true);
CostaEntradasDaCamera.Definir(jogo, Fonte.Reflexos, false, false);
Verificar(jogo, On, On);
CostaEntradasDaCamera.Definir(jogo, Fonte.Clima, false, false);
Verificar(jogo, UsePipelineSettings, On);
CostaEntradasDaCamera.Definir(outroJogo, Fonte.Clima, true, false);
CostaEntradasDaCamera.Liberar(jogo);
Verificar(jogo, UsePipelineSettings, Off);
Verificar(outroJogo, On, UsePipelineSettings);
CostaEntradasDaCamera.Definir(outroJogo, Fonte.Clima, false, false);
Verificar(outroJogo, Off, UsePipelineSettings);
CostaEntradasDaCamera.Definir(jogo, Fonte.Reflexos, true, true);
jogo.Morto = true;
CostaEntradasDaCamera.Liberar(jogo);
Verificar(jogo, UsePipelineSettings, Off);
Console.WriteLine("9 verificações de arbitragem das texturas de câmera; sem renderização Unity.");

// A lógica usa a classe de produção, com componentes mínimos neste ensaio.
namespace UnityEngine
{
    enum CameraType { Game, Reflection }
    sealed class Camera
    {
        public Camera(CameraType tipo, CameraOverrideOption profundidade, CameraOverrideOption cor)
        {
            cameraType = tipo;
            Dados = new() { requiresDepthOption = profundidade, requiresColorOption = cor };
        }

        public bool Morto;
        public CameraType cameraType;
        public UniversalAdditionalCameraData Dados;
        public static implicit operator bool(Camera c) => c != null && !c.Morto;
        public bool TryGetComponent(out UniversalAdditionalCameraData dados)
        {
            dados = Dados;
            return dados != null;
        }
    }
}

namespace UnityEngine.Rendering.Universal
{
    enum CameraOverrideOption { Off, On, UsePipelineSettings }
    sealed class UniversalAdditionalCameraData
    {
        public CameraOverrideOption requiresDepthOption, requiresColorOption;
        public static implicit operator bool(UniversalAdditionalCameraData c) => c != null;
    }
}
