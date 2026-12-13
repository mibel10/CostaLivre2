Shader "CostaLivre/CoastalRain"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 local : TEXCOORD2;
                half2 depth : TEXCOORD3;
            };
            float4 _CostaMistColor;
            CBUFFER_START(UnityPerMaterial)
                float4 _CostaAbrigoChuva, _CostaAbrigoB, _CostaAbrigoC;
                float4 _CostaAlturas, _CostaMarquise;
                float4 _CostaCabine, _CostaTetoCabine;
                float4x4 _CostaChuvaLocal;
                float _CostaAlturaMarquise;
            CBUFFER_END

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.local = mul(_CostaChuvaLocal, float4(output.positionWS,1)).xyz;
                float d = distance(output.positionWS, _WorldSpaceCameraPos);
                output.depth.x = smoothstep(2.0, 15.0, d);
                output.depth.y = smoothstep(.28, 1.14, d) * (1 - smoothstep(16.0, 25.0, d));
                return output;
            }

            bool SobTeto(float3 p, float4 planta, float topo)
            {
                return topo > 0 && p.y < topo && all(p.xz >= planta.xy) && all(p.xz <= planta.zw);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Recorte em metros: deixa a água cair à frente e atrás da janela
                // e nas beiradas da marquise, sem bolha seca ao redor da câmera.
                float3 p = input.positionWS;
                bool marquise = p.y < _CostaAlturaMarquise && all(abs(p.xz - _CostaMarquise.xy) <= _CostaMarquise.zw);
                if (marquise || SobTeto(p,_CostaAbrigoChuva,_CostaAlturas.x) ||
                    SobTeto(p,_CostaAbrigoB,_CostaAlturas.y) || SobTeto(p,_CostaAbrigoC,_CostaAlturas.z))
                    return 0;
                [branch] if (_CostaCabine.x > 0 && input.local.y < _CostaTetoCabine.y && input.local.y > .1)
                {
                    float altura = saturate((input.local.y - _CostaCabine.y) / max(.05,_CostaTetoCabine.y - _CostaCabine.y));
                    float4 perfil = lerp(_CostaCabine, _CostaTetoCabine, altura);
                    if (abs(input.local.x) <= perfil.x && input.local.z >= perfil.z && input.local.z <= perfil.w)
                        return 0;
                }
                half depth = input.depth.x;
                half edge = saturate(1 - abs(input.uv.x * 2 - 1) * lerp(1.0h,1.42h,depth));
                half lengthFade = smoothstep(0, 0.28, input.uv.y) * smoothstep(0, 0.32, 1 - input.uv.y);
                half alpha = edge * lengthFade * input.depth.y * lerp(.70h,.32h,depth);
                return half4(_CostaMistColor.rgb * .75h + .06h, alpha);
            }
            ENDHLSL
        }
    }
}
