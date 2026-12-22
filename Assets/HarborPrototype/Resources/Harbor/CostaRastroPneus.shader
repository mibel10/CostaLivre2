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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Entrada { float3 pos : POSITION; half4 cor : COLOR; float2 uv : TEXCOORD0; };
            struct Saida { float4 pos : SV_POSITION; half4 cor : COLOR; float largura : TEXCOORD0; half neblina : TEXCOORD1; };

            Saida Vert(Entrada v)
            {
                Saida o;
                o.pos = TransformObjectToHClip(v.pos);
                o.cor = v.cor;
                o.largura = v.uv.x;
                o.neblina = ComputeFogFactor(o.pos.z);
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
                // A borracha distante recebe a mesma bruma da pista.
                // Mantém a marca e o fade de perto, sem textura ou novo passe.
                return half4(MixFog(i.cor.rgb,i.neblina), i.cor.a * tinta);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
