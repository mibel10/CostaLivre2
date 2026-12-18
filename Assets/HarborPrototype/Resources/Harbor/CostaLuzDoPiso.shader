Shader "CostaLivre/LuzDoPiso"
{
    Properties { _Resposta("Resposta pré-calculada", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-55" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Resposta);
            SAMPLER(sampler_Resposta);
            CBUFFER_START(UnityPerMaterial)
                float4 _LampadaA, _LampadaB;
                half4 _CorA, _CorB, _CorDaFachada;
                float4 _Fachada;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; };
            struct Saida { float4 pos : SV_POSITION; float2 xz : TEXCOORD0; };
            Saida Vert(Entrada e)
            {
                Saida o;
                float3 mundo = TransformObjectToWorld(e.pos.xyz);
                o.pos = TransformWorldToHClip(mundo);
                o.xz = mundo.xz;
                return o;
            }
            half Resposta(float2 xz, float4 lampada)
            {
                float2 d = (xz - lampada.xy) * lampada.z;
                return SAMPLE_TEXTURE2D(_Resposta, sampler_Resposta, saturate(d * .5 + .5)).r;
            }
            half4 Frag(Saida i) : SV_Target
            {
                float2 distancia = (i.xz - _Fachada.xy) * _Fachada.zw;
                half profundidade = saturate(1 - distancia.y);
                half lateral = 1 - .48h * saturate(abs(distancia.x));
                half3 dia = _CorDaFachada.rgb * (profundidade * profundidade * lateral);
                return half4(Resposta(i.xz, _LampadaA) * _CorA.rgb + Resposta(i.xz, _LampadaB) * _CorB.rgb + dia, 0);
            }
            ENDHLSL
        }
    }
}
