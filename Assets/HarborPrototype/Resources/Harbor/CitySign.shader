Shader "Costa Livre/City Sign"
{
    Properties { _MainTex ("Font atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Off
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _COSTA_RAISED_SIGN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_TexelSize;
            CBUFFER_END
            float _CostaJanelaNoite;
            Output Vert(Input input)
            {
                Output result;
                result.position = TransformObjectToHClip(input.position.xyz);
                result.uv = input.uv;
                result.color = input.color;
                return result;
            }
            half4 Frag(Output input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                // Impulso HDR para acionar o Bloom da URP em todas as placas à noite e na chuva.
                half night = saturate(_CostaJanelaNoite);
                half boost = lerp(1.18h, 2.35h, night);
                #if defined(_COSTA_RAISED_SIGN)
                    // Grade com a própria borda do glifo: não cria outra malha nem outro draw call.
                    float2 d = _MainTex_TexelSize.xy * float2(-1.10, 1.10);
                    half above = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv + d).a;
                    half below = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv - d).a;
                    float pixels = max(length(ddx(input.uv)), length(ddy(input.uv)));
                    float fade = 1.0 - smoothstep(_MainTex_TexelSize.x * 1.15, _MainTex_TexelSize.x * 4.0, pixels);
                    half bevel = (below - above) * fade;
                    half3 lit = (input.color.rgb * (1 + bevel * .45h) + max(0, bevel) * .12h) * boost;
                    return half4(max(0, lit), input.color.a * alpha);
                #else
                    return half4(input.color.rgb * boost, input.color.a * alpha);
                #endif
            }
            ENDHLSL
        }
    }
}
