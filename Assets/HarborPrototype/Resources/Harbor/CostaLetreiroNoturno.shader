Shader "CostaLivre/LetreiroNoturno"
{
    Properties
    {
        [MainColor] _BaseColor ("Placa diurna", Color) = (.18,.19,.23,1)
        _CostaLuzLetreiro ("Temperatura do letreiro", Color) = (.62,.88,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 2.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _CostaJanelaNoite;
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _CostaLuzLetreiro;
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
                half night = saturate(_CostaJanelaNoite);
                half2 eixo = i.uv * 2 - 1;
                half2 p = abs(eixo);
                half centro = saturate(1 - p.x * p.x) * saturate(1 - p.y);
                // Só o tubo é chanfrado; a chapa conserva a quina da malha.
                // O mesmo contorno vale nos dois sentidos e não exige textura.
                half contorno = max(p.x, p.y) + .17h * saturate((min(p.x, p.y) - .55h) * 2.22h);
                half tubo = smoothstep(.73h,.93h,contorno) * (1 - smoothstep(.94h,1.0h,contorno));
                // Esmalte inclinado: topo mais claro, base em sombra mesmo de dia.
                half3 metal = _BaseColor.rgb * lerp(.78h, .30h, night) * (.79h + .21h * centro + .08h * eixo.y);
                // Um painel opaco em emissão HDR para atravessar o limiar do Bloom à noite e na chuva.
                half3 luz = _CostaLuzLetreiro.rgb * night * (.42h * centro + 2.45h * tubo);
                return half4(MixFog(metal + luz, i.neblina), 1);
            }
            ENDHLSL
        }
    }
}
