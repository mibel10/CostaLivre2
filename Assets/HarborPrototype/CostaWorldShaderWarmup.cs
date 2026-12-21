using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal static class CostaWorldShaderWarmup
    {
        private static readonly ProfilerMarker WarmupMarker = new("Costa.City.ShaderWarmup");
        private static readonly string[] SemPalavras = Array.Empty<string>();
        private static readonly string[] Normal = { "_NORMALMAP" };
        private static readonly string[] TexturaDaRua = { "_METALLICSPECGLOSSMAP", "_NORMALMAP", "_OCCLUSIONMAP" };
        private static readonly string[] NevoaLinear = { "FOG_LINEAR" };
        private static readonly string[] Emissao = { "_EMISSION" };
        private static bool feito;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => feito = false;

        internal static IEnumerable<float> Prepare(Shader lit)
        {
            // O aquecimento é apenas especulativo. Uma única chamada nativa
            // síncrona já pode prender a tela no Xbox; o limite de 50 ms só era
            // conferido depois. A Unity ainda carrega as variantes ao renderizar.
            if (feito || CostaHudLayout.Atual == CostaHudLayout.Plataforma.Xbox ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                yield break;

            var variantes = new ShaderVariantCollection();
            try
            {
                Adicionar(variantes, lit, PassType.ScriptableRenderPipeline, SemPalavras);
                Adicionar(variantes, lit, PassType.ScriptableRenderPipeline, Normal);
                Adicionar(variantes, lit, PassType.ScriptableRenderPipeline, TexturaDaRua);
                Adicionar(variantes, lit, PassType.ScriptableRenderPipeline, Emissao);
                Adicionar(variantes, lit, PassType.ShadowCaster, SemPalavras);
                Adicionar(variantes, Resources.Load<Shader>("Harbor/CoastalWater"),
                    PassType.ScriptableRenderPipeline, SemPalavras);
                Adicionar(variantes, Resources.Load<Shader>("Harbor/CoastalAutoGlass"),
                    PassType.ScriptableRenderPipelineDefaultUnlit, SemPalavras);
                Adicionar(variantes, Resources.Load<Shader>("Harbor/ImpactParticle"),
                    PassType.ScriptableRenderPipelineDefaultUnlit, SemPalavras);

                Adicionar(variantes, Resources.Load<Shader>("Harbor/CostaRastroPneus"),
                    PassType.ScriptableRenderPipelineDefaultUnlit, SemPalavras);

                // Dois passes URP sem LightMode, com neblina linear do ciclo costeiro.
                Adicionar(variantes, Resources.Load<Shader>("Harbor/CostaJanelaDistante"),
                    PassType.ScriptableRenderPipelineDefaultUnlit, NevoaLinear);
                Adicionar(variantes, Resources.Load<Shader>("Harbor/CostaMarcasDeRua"),
                    PassType.ScriptableRenderPipelineDefaultUnlit, NevoaLinear);

                // Do not compile all project shaders. One selected variant per frame
                // during initial loading, no material or render-pipeline changes.
                int total = variantes.variantCount;
                double acumulado = 0;
                bool limitado = Application.isMobilePlatform;
                for (int i = 0; i < total; i++)
                {
                    double inicio = Time.realtimeSinceStartupAsDouble;
                    bool pronto;
                    using (WarmupMarker.Auto())
                        pronto = TryWarmOne(variantes);
                    acumulado += Time.realtimeSinceStartupAsDouble - inicio;
                    yield return (i + 1f) / total;
                    // A API é síncrona por variante: não podemos interromper uma
                    // compilação em curso. Só deixamos de antecipar a próxima.
                    if (pronto || (limitado && acumulado >= .050))
                        break;
                }
                feito = true;
            }
            finally
            {
                UnityEngine.Object.Destroy(variantes);
            }
        }

        private static bool TryWarmOne(ShaderVariantCollection variants)
        {
            try { return variants.WarmUpProgressively(1); }
            catch (InvalidOperationException) { return true; } // validated assets remain optional
        }

        private static void Adicionar(ShaderVariantCollection variantes, Shader shader, PassType pass, string[] palavras)
        {
            if (shader == null || !shader.isSupported)
                return;
            try { variantes.Add(new ShaderVariantCollection.ShaderVariant(shader, pass, palavras)); }
            catch (ArgumentException) { } // stripped variants must not block entry into the city
        }
    }
}
