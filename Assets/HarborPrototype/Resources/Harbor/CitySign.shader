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
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ _COSTA_RAISED_SIGN
            #include "UnityCG.cginc"

            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Output { float4 position : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            Output Vert(Input input)
            {
                Output result;
                result.position = UnityObjectToClipPos(input.position);
                result.uv = input.uv;
                result.color = input.color;
                return result;
            }
            fixed4 Frag(Output input) : SV_Target
            {
                fixed alpha = tex2D(_MainTex, input.uv).a;
                #if defined(_COSTA_RAISED_SIGN)
                    // Grade com a própria borda do glifo: não cria outra malha nem outro draw call.
                    float2 d = _MainTex_TexelSize.xy * float2(-1.10, 1.10);
                    fixed above = tex2D(_MainTex, input.uv + d).a;
                    fixed below = tex2D(_MainTex, input.uv - d).a;
                    float pixels = max(length(ddx(input.uv)), length(ddy(input.uv)));
                    float fade = 1.0 - smoothstep(_MainTex_TexelSize.x * 1.15, _MainTex_TexelSize.x * 4.0, pixels);
                    fixed bevel = (below - above) * fade;
                    return fixed4(saturate(input.color.rgb * (1 + bevel * .45) + max(0, bevel) * .12), input.color.a * alpha);
                #else
                    return fixed4(input.color.rgb, input.color.a * alpha);
                #endif
            }
            ENDCG
        }
    }
}
