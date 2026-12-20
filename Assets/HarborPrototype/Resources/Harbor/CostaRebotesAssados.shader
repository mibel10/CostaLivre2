Shader "CostaLivre/RebotesLocaisAssados"
{
    Properties
    {
        _Resposta("RGB linear pré-calculado", 2D) = "black" {}
        _CostaGanho("Intensidade local", Range(0,2)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-55" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            ZTest LEqual
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Resposta);
            SAMPLER(sampler_Resposta);
            CBUFFER_START(UnityPerMaterial)
                half _CostaGanho;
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
                half borda = min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));
                half3 irradiancia = SAMPLE_TEXTURE2D(_Resposta,sampler_Resposta,i.uv).rgb;
                return half4(irradiancia * (_CostaGanho * smoothstep(0.006h,0.075h,borda)),0);
            }
            ENDHLSL
        }
    }
}
