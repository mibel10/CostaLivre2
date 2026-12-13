Shader "CostaLivre/RastroPneus"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            ZWrite Off
            Cull Off
            Offset -1, -1
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Entrada { float3 pos : POSITION; half4 cor : COLOR; float2 uv : TEXCOORD0; };
            struct Saida { float4 pos : SV_POSITION; half4 cor : COLOR; float largura : TEXCOORD0; };

            Saida Vert(Entrada v)
            {
                Saida o;
                o.pos = TransformObjectToHClip(v.pos);
                o.cor = v.cor;
                o.largura = v.uv.x;
                return o;
            }

            half4 Frag(Saida i) : SV_Target
            {
                // A largura do pixel mistura os sulcos à distância, sem moiré.
                float d = abs(i.largura - .5);
                float aa = clamp(fwidth(i.largura), .007, .24);
                half borda = 1 - smoothstep(.4 - aa, .50 + aa, d);
                half sulco = 1 - smoothstep(.025, .04 + aa, abs(d - .17));
                half tinta = borda * (1 - .48h * sulco * (1 - smoothstep(.01, .16, aa)));
                return half4(i.cor.rgb, i.cor.a * tinta);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
