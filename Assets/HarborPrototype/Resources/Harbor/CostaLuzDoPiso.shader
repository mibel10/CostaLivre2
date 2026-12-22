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
                // A abertura espalha a luz suavemente no piso: centro sem
                // quina, penumbra contínua junto aos pilares e paredes laterais.
                half lateral = 1 - .48h * (half)smoothstep(0.0, 1.0, abs(distancia.x));
                half3 dia = _CorDaFachada.rgb * (profundidade * profundidade * lateral);
                // Com a lâmpada desligada, a resposta era multiplicada por
                // zero. Ramo uniforme por sala, sem perder o termo diurno.
                half3 a = 0, b = 0;
                UNITY_BRANCH if (any(_CorA.rgb != 0)) a = Resposta(i.xz, _LampadaA) * _CorA.rgb;
                UNITY_BRANCH if (any(_CorB.rgb != 0)) b = Resposta(i.xz, _LampadaB) * _CorB.rgb;
                return half4(a + b + dia, 0);
            }
            ENDHLSL
        }
    }
}
