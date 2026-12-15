using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CostaLivre
{
    // Os efeitos dividem a mesma câmera de jogo. Desligar um não pode tirar
    // a textura que outro ainda está usando, nem alterar câmeras auxiliares.
    internal static class CostaEntradasDaCamera
    {
        internal enum Fonte { Clima = 1, Reflexos = 2, PosProcessamento = 4 }

        private sealed class Pedido
        {
            internal readonly UniversalAdditionalCameraData Dados;
            internal readonly CameraOverrideOption ProfundidadeOriginal;
            internal readonly CameraOverrideOption CorOriginal;
            internal int Profundidade;
            internal int Cor;

            internal Pedido(UniversalAdditionalCameraData dados)
            {
                Dados = dados;
                ProfundidadeOriginal = dados.requiresDepthOption;
                CorOriginal = dados.requiresColorOption;
            }

            internal void Aplicar()
            {
                if (!Dados) return;
                CameraOverrideOption profundidade = Profundidade != 0 ? CameraOverrideOption.On : ProfundidadeOriginal;
                CameraOverrideOption cor = Cor != 0 ? CameraOverrideOption.On : CorOriginal;
                if (Dados.requiresDepthOption != profundidade) Dados.requiresDepthOption = profundidade;
                if (Dados.requiresColorOption != cor) Dados.requiresColorOption = cor;
            }
        }

        private static readonly Dictionary<Camera, Pedido> Entradas = new();

        internal static void Definir(Camera camera, Fonte fonte, bool profundidade, bool cor)
        {
            if (!camera || camera.cameraType != CameraType.Game) return;
            if (!Entradas.TryGetValue(camera, out Pedido pedido))
            {
                if (!profundidade && !cor) return;
                // Evita criar um componente em câmeras que não são gerenciadas pelo jogo.
                if (!camera.TryGetComponent(out UniversalAdditionalCameraData dados)) return;
                pedido = new Pedido(dados);
                Entradas.Add(camera, pedido);
            }

            int bit = (int)fonte;
            pedido.Profundidade = profundidade ? pedido.Profundidade | bit : pedido.Profundidade & ~bit;
            pedido.Cor = cor ? pedido.Cor | bit : pedido.Cor & ~bit;
            pedido.Aplicar();
            if ((pedido.Profundidade | pedido.Cor) == 0) Entradas.Remove(camera);
        }

        internal static void Liberar(Camera camera)
        {
            // A chave deve sair do dicionário mesmo se o objeto Unity já foi destruído.
            if (ReferenceEquals(camera, null) || !Entradas.TryGetValue(camera, out Pedido pedido)) return;
            pedido.Profundidade = pedido.Cor = 0;
            pedido.Aplicar();
            Entradas.Remove(camera);
        }
    }
}
