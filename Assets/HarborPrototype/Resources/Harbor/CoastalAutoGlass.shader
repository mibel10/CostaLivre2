Shader "CostaLivre/CoastalAutoGlass"
{
    Properties
    {
        [MainColor] _BaseColor ("Cor do vidro", Color) = (0.19, 0.35, 0.40, 0.19)
        _Smoothness ("Polimento", Range(0, 1)) = 0.82
        [HideInInspector] _Metallic ("Metallic", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            half _CostaReflexoVidro;
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = 1.0h - saturate(dot(normal, view));
                half rim = edge * edge;
                half refletividade = lerp(0.13h, 0.73h, rim) * _Smoothness;
                half3 reflexo = half3(0.22h, 0.28h, 0.30h);
                UNITY_BRANCH
                if (_CostaReflexoVidro > 0.0h)
                {
                    half mip = PerceptualRoughnessToMipmapLevel(1.0h - _Smoothness);
                    half4 encoded = SAMPLE_TEXTURECUBE_LOD(_GlossyEnvironmentCubeMap,
                        sampler_GlossyEnvironmentCubeMap, reflect(-view, normal), mip);
                    half3 ambiente = DecodeHDREnvironment(encoded, _GlossyEnvironmentCubeMap_HDR);
                    reflexo = lerp(reflexo, ambiente, _CostaReflexoVidro);
                }
                return half4(MixFog(lerp(_BaseColor.rgb, reflexo, refletividade), input.fog),
                    saturate(_BaseColor.a + 0.49h * rim));
            }
            ENDHLSL
        }
    }
}
