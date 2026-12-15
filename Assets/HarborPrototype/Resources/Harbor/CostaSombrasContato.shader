Shader "CostaLivre/SombrasContato"
{
    Properties { _CostaAlfa("Alfa", Range(0,1)) = 0.28 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            ColorMask RGB
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _CostaAlfa;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Saida { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Saida Vert(Entrada e)
            {
                Saida o;
                o.pos = TransformObjectToHClip(e.pos.xyz);
                o.uv = e.uv;
                return o;
            }
            half4 Frag(Saida i) : SV_Target
            {
                float2 d = i.uv * 2.0 - 1.0;
                half peso = saturate(1.0 - dot(d, d));
                return half4(.017, .021, .031, peso * peso * _CostaAlfa);
            }
            ENDHLSL
        }
    }
}
