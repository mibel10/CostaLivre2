Shader "CostaLivre/ImpactParticle"
{
    Properties
    {
        [HideInInspector] _CostaForma ("Forma do emissor", Float) = 0
    }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _CostaForma;
            CBUFFER_END
            struct Attributes { float3 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2 - 1;
                // O perfil vale para a chamada inteira, não muda com o fade.
                // Sem textura, luz, leitura de profundidade ou passe extra.
                // A chama tem núcleo quente e ponta afunilada, não a
                // silhueta circular da fumaça. Mesma partícula, sem textura.
                UNITY_BRANCH
                if (_CostaForma > 3.5)
                {
                    float y = saturate(input.uv.y);
                    float largura = lerp(.74, .13, y);
                    float deslocamento = .11 * p.y * (1 - abs(p.y));
                    float eixo = abs(p.x - deslocamento);
                    float margem = 1 - smoothstep(largura * .58, largura + .04, eixo);
                    float vida = smoothstep(0, .11, y) * (1 - smoothstep(.78, 1, y));
                    float nucleo = (1 - smoothstep(.07, .29, eixo)) * (1 - smoothstep(.38, .80, y));
                    half3 quente = lerp(input.color.rgb, half3(1.0h,.83h,.37h), (half)(nucleo*.75));
                    return half4(quente, input.color.a * margem * vida);
                }
                UNITY_BRANCH
                if (_CostaForma > 2.5)
                {
                    float cauda = saturate(1 - abs(p.y)) * lerp(.41, 1., input.uv.y);
                    float centro = saturate(1 - abs(p.x) * 2.65);
                    float risco = centro * centro * cauda;
                    return half4(input.color.rgb, input.color.a * risco);
                }
                UNITY_BRANCH
                if (_CostaForma > 1.5)
                {
                    float r2 = dot(p, p);
                    float irregular = saturate(.84 + .18 * p.x * p.y - .12 * p.x * p.x);
                    float nuvem = smoothstep(0., .91, 1. - r2) * irregular;
                    return half4(input.color.rgb, input.color.a * nuvem);
                }
                UNITY_BRANCH
                if (_CostaForma > .5)
                {
                    float faceta = max(abs(p.x + .35 * p.y), abs(p.y - .22 * p.x));
                    float borda = max(abs(p.x), abs(p.y));
                    float silhueta = (1. - smoothstep(.57, .93, faceta)) * (1. - smoothstep(.82, 1., borda));
                    return half4(input.color.rgb * lerp(.65, 1., input.uv.y), input.color.a * silhueta);
                }
                // Marcas no chão não têm bloco por renderer; preservam o desenho antigo.
                float falloff = saturate(1 - dot(p, p));
                float cloud = smoothstep(0, 0.78, falloff) *
                    (0.83 + 0.17 * sin(p.x * 8 + p.y * 5) * sin(p.y * 9 - p.x * 3));
                float chip = smoothstep(0, .22, 1 - max(abs(p.x + .33 * p.y), abs(p.y - .2 * p.x)));
                float form = lerp(cloud, chip, smoothstep(.35, .7, input.color.a));
                float hot = step(input.color.b, input.color.r * .34) * step(.51, input.color.a);
                return half4(input.color.rgb * (1 + .58 * hot), input.color.a * form);
            }
            ENDHLSL
        }
    }
}
