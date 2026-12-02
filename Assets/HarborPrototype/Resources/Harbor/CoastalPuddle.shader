Shader "CostaLivre/CoastalPuddle"
{
    Properties
    {
        _Molhado ("Umidade", Range(0, 1)) = 0
        _Chuva ("Chuva", Range(0, 1)) = 0
        _Detalhe ("Ondulações", Range(0, 1)) = 0
        _Noite ("Luzes da rua", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-8" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _Molhado;
                half _Chuva;
                half _Detalhe;
                half _Noite;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 oval = input.uv * 2.0 - 1.0;
                float borda = dot(oval, oval) + sin(oval.x * 19.0 + oval.y * 9.0) * 0.055
                    + sin(oval.y * 23.0 - oval.x * 6.0) * 0.035;
                half mascara = 1.0h - smoothstep(0.46h + _Molhado * 0.24h, 0.68h + _Molhado * 0.27h, borda);
                half3 normal = half3(0, 1, 0);
                if (_Detalhe > 0.5h && _Chuva > 0.1h)
                {
                    float2 a = oval - float2(-0.19, 0.34);
                    float2 b = oval - float2(0.41, -0.13);
                    float onda = sin(length(a) * 36.0 - _Time.y * 9.0) * 0.028;
                    onda += sin(length(b) * 29.0 - _Time.y * 13.0) * 0.018;
                    normal = normalize(half3(onda * _Chuva, 1, -onda * _Chuva));
                }
                half3 vista = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half angulo = 1.0h - saturate(dot(normal, vista));
                half fresnel = angulo * angulo;
                half3 reflexo = GlossyEnvironmentReflection(reflect(-vista, normal), input.positionWS,
                    0.17h, 1.0h, GetNormalizedScreenSpaceUV(input.positionCS));
                half3 agua = lerp(half3(0.035h, 0.047h, 0.053h), reflexo, 0.30h + fresnel * 0.56h);
                float2 poste = float2(62.0, 35.0 + round((input.positionWS.z - 35.0) / 24.0) * 24.0);
                float2 distPoste = abs(poste - input.positionWS.xz);
                half brilho = (1.0h - smoothstep(0.3h, 5.5h, distPoste.x)) *
                    (1.0h - smoothstep(0.6h, 8.0h, distPoste.y));
                agua += half3(0.48h, 0.31h, 0.13h) * brilho * _Noite * (0.4h + 0.6h * fresnel);
                return half4(MixFog(agua, input.fog), mascara * _Molhado * (0.44h + fresnel * 0.49h));
            }
            ENDHLSL
        }
    }
}
