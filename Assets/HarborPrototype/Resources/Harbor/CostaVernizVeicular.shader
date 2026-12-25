Shader "CostaLivre/Verniz Veicular"
{
    Properties
    {
        [MainTexture] _BaseMap ("Mapa base", 2D) = "white" {}
        [MainColor] _BaseColor ("Tinta", Color) = (1,1,1,1)
        _BumpMap ("Microrrelevo", 2D) = "bump" {}
        _BumpScale ("Intensidade", Float) = 1
        _Metallic ("Metal", Range(0,1)) = 0
        _MetallicGlossMap ("Metal e polimento", 2D) = "white" {}
        _Smoothness ("Polimento", Range(0,1)) = .8
        _SpecColor ("Reflexo dielétrico", Color) = (.2,.2,.2,1)
        _ClearCoatMap ("Mapa do verniz", 2D) = "white" {}
        _ClearCoatMask ("Verniz", Range(0,1)) = .8
        _ClearCoatSmoothness ("Brilho do verniz", Range(0,1)) = .94
        _OcclusionMap ("Oclusão", 2D) = "white" {}
        _OcclusionStrength ("Fator de oclusão", Range(0,1)) = 1
        [HDR] _EmissionColor ("Facho e freio", Color) = (0,0,0,0)
        _EmissionMap ("Difusão da lâmpada", 2D) = "white" {}
        [HideInInspector] _Cutoff ("Corte", Float) = .5
        [HideInInspector] _Surface ("Superfície", Float) = 0
        [HideInInspector] _Cull ("Face", Float) = 2
        [HideInInspector] _ZWrite ("Profundidade", Float) = 1
        [HideInInspector] _AddPrecomputedVelocity ("Velocidade", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"
               "UniversalMaterialType"="ComplexLit" "IgnoreProjector"="True" }
        Pass
        {
            Name "Verniz"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Back
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile_local _ _NORMALMAP
            #pragma multi_compile_local_fragment _ _METALLICSPECGLOSSMAP
            #pragma multi_compile_local_fragment _ _OCCLUSIONMAP
            #pragma multi_compile_local_fragment _ _EMISSION
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #define _CLEARCOAT 1
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #ifndef REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
                #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR 1
            #endif
            #include "CostaVernizVeicular.hlsl"

            half4 CostaFragmentoVeicular(InputData entrada, SurfaceData dados)
            {
                half ndv = saturate(dot(entrada.normalWS, entrada.viewDirectionWS));
                #if defined(_EMISSION)
                    float3 p = TransformWorldToObject(entrada.positionWS);
                    float u = p.x * 45 + p.y * 23 + p.z * 14;
                    half estria = CostaEstriaDaLente(u, fwidth(u));
                    dados.albedo *= .81h + .27h * ndv + .27h * estria;
                    dados.smoothness = lerp(.80h,.98h,ndv);
                    dados.clearCoatMask = .66h;
                    dados.clearCoatSmoothness = .92h;
                    // O facho, luz de posição, e freio seguem a intensidade
                    // autoritativa existente; a lente só modula a cor difusa.
                #else
                    dados.albedo = CostaPerola(dados.albedo, ndv);
                    dados.clearCoatMask = max(dados.clearCoatMask, .82h);
                    dados.clearCoatSmoothness = max(dados.clearCoatSmoothness, .96h);
                #endif
                return UniversalFragmentPBR(entrada, dados);
            }
            // Usar geometria/luz/GI/sombras da URP, sem duplicar a física da luz.
            #define UniversalFragmentPBR CostaFragmentoVeicular
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"
            #undef UniversalFragmentPBR
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Complex Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Complex Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Complex Lit/DepthNormalsOnly"
        UsePass "Universal Render Pipeline/Complex Lit/MotionVectors"
    }
    Fallback "Universal Render Pipeline/Complex Lit"
}
