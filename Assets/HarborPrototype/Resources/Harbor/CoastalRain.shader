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
            #include "CostaFarolAtmosferico.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 cor : TEXCOORD4;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 local : TEXCOORD2;
                half2 depth : TEXCOORD3;
                half feixe : TEXCOORD5;
            };
            float4 _CostaMistColor;
            CBUFFER_START(UnityPerMaterial)
                float4 _CostaAbrigoChuva, _CostaAbrigoB, _CostaAbrigoC;
                float4 _CostaAlturas, _CostaMarquise;
                float4 _CostaTemporal; // precipitação, rajada, noite, umidade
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
                output.depth.x = (half)smoothstep(2.0, 15.0, d);
                float fundo = lerp(25.0, 19.0, _CostaTemporal.w);
                float distancia = smoothstep(.28, 1.14, d) * (1 - smoothstep(fundo * .61, fundo, d));
                // Garôa quase transparente, fios mais fortes nas rajadas.
                output.depth.y = (half)(distancia * (.64 + .24 * _CostaTemporal.x + .12 * _CostaTemporal.y));
                float rua = 1 - smoothstep(.25, 4.0, output.positionWS.y);
                float3 gotas = _CostaMistColor.rgb * .75 + float3(.048, .068, .081);
                output.cor = (half3)(gotas + _CostaTemporal.z * lerp(float3(.014,.034,.069),
                    float3(.145,.085,.042), rua));
                output.feixe = 0;
                UNITY_BRANCH if (_CostaFarolEnergia.w > .001)
                {
                    float3 farol = CostaFarolNoAr(output.positionWS);
                    output.feixe = (half)saturate(dot(farol, float3(.2126, .7152, .0722)));
                    output.cor += (half3)(farol * 2.2);
                }
                return output;
            }

            bool SobTeto(float3 p, float4 planta, float topo)
            {
                return topo > 0 && p.y < topo && all(p.xz >= planta.xy) && all(p.xz <= planta.zw);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                // Os pixels já transparentes ficam fora das sondas de teto e
                // cabine. ZWrite Off e SrcAlpha preservam exatamente a imagem.
                UNITY_BRANCH if(input.depth.y<=0.0h)return half4(0,0,0,0);
                half depth = input.depth.x;
                // A chuva próxima não vira uma cortina; ao fundo, fios finos mantêm a leitura da rajada.
                half edge = (half)saturate(1 - abs(input.uv.x * 2 - 1) * lerp(1.0h,1.54h,depth));
                half lengthFade = (half)(smoothstep(0, 0.28, input.uv.y) * smoothstep(0, 0.32, 1 - input.uv.y));
                half alpha = edge * lengthFade * input.depth.y * (half)lerp(.65h,.375h,depth);
                UNITY_BRANCH if(alpha<=0.0h)return half4(0,0,0,0);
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

                // O fio tem um núcleo sutilmente mais claro que sua borda.
                // A silhueta/alfa e a contagem de gotas não mudam.
                half nucleo = edge * edge;
                half3 chuva = input.cor * (.94h + .12h * nucleo);
                return half4(chuva, saturate(alpha * (1 + input.feixe * .64h)));
            }
            ENDHLSL
        }
    }
}
