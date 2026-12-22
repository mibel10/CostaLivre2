Shader "CostaLivre/SombrasContato"
{
    Properties { _CostaAlfa("Alfa", Range(0,1)) = 0.28 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            ColorMask RGB
            // O RGB do piso é multiplicado pela transmissão da sombra.
            // Sem cor adicionada: nem asfalto preto ganha brilho em chuva/noite.
            Blend Zero SrcColor
            ZWrite Off
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half _CostaAlfa;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Saida { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Saida Vert(Entrada e)
            {
                Saida o;
                o.pos = TransformObjectToHClip(e.pos.xyz);
                o.uv = e.uv;
                return o;
            }
            half4 Frag(Saida i) : SV_Target
            {
                float2 d = i.uv * 2.0 - 1.0;
                half peso = saturate(1.0 - dot(d, d));
                // Blend Zero SrcColor: RGB=1 deixa o destino intacto.
                // Não calcular a absorção nos cantos fora da elipse.
                UNITY_BRANCH if(peso<=0.0h||_CostaAlfa<=0.0h)
                    return half4(1.0h,1.0h,1.0h,1.0h);
                // Penumbra um pouco mais larga sem aumentar o alcance da
                // malha, a opacidade central ou a quantidade de sombras.
                half penumbra=peso*peso*(1.18h-.18h*peso);
                half opacidade=saturate(penumbra*_CostaAlfa);
                // Manter a leve separação fria no asfalto de meio-tom
                // (aproximadamente .105 linear), agora sem adicionar luz.
                #if defined(UNITY_COLORSPACE_GAMMA)
                    const half3 absorcao = half3(.9525h, .9413h, .9133h);
                #else
                    const half3 absorcao = half3(.8381h, .8000h, .7048h);
                #endif
                return half4(1.0h - absorcao * opacidade, 1.0h);
            }
            ENDHLSL
        }
    }
}
