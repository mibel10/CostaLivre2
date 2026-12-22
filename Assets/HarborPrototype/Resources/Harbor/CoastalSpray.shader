Shader "CostaLivre/CoastalSpray"
{
    Properties{[HideInInspector] _CostaFita("Fita de espuma",Float)=0}
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _CostaFita;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; half4 cor : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 cor : COLOR; float2 uv : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.cor = input.cor;
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                half2 ponto = input.uv * 2.0h - 1.0h;
                // A esteira prolonga a espuma entre os segmentos; o spray
                // existente continua radial sem mudar nenhuma partícula.
                half borda=_CostaFita>.5h?saturate(1.0h-ponto.x*ponto.x):
                    saturate(1.0h-dot(ponto,ponto));
                return half4(MixFog(input.cor.rgb, input.fog), input.cor.a * borda * borda);
            }
            ENDHLSL
        }
    }
}
