Shader "CostaLivre/HaloNeon"
{
    Properties { _CostaCorDoHalo("Cor do halo", Color) = (0, 0, 0, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-50" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ColorMask RGB
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _CostaJanelaNoite;
            CBUFFER_START(UnityPerMaterial)
                half4 _CostaCorDoHalo;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Saida { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; half neblina : TEXCOORD1; };

            Saida Vert(Entrada e)
            {
                Saida o;
                o.pos = TransformObjectToHClip(e.pos.xyz);
                o.uv = e.uv;
                o.neblina = ComputeFogFactor(o.pos.z);
                return o;
            }

            half4 Frag(Saida i) : SV_Target
            {
                // Halo difuso com duas listras de energia, sem textura ou luz dinâmica.
                half2 p = abs(i.uv * 2.0h - 1.0h);
                // O clarão termina em curvas sob os para-choques, não em quatro
                // cantos retangulares. Em pleno sol o tubo ainda aparece, mas o
                // halo sobre o asfalto perde intensidade de forma contínua.
                half extremo = p.y + .15h * p.x * p.x * p.y;
                half borda = (1.0h - smoothstep(.61h, 1.0h, p.x)) *
                    (1.0h - smoothstep(.38h, 1.0h, extremo));
                half energia = (.32h + .57h * (1.0h - smoothstep(.07h, .57h, abs(p.x - .60h)))) *
                    (.68h + .32h * saturate(_CostaJanelaNoite));
                return half4(MixFogColor(_CostaCorDoHalo.rgb * (borda * energia), half3(0, 0, 0), i.neblina), 0);
            }
            ENDHLSL
        }
    }
}
