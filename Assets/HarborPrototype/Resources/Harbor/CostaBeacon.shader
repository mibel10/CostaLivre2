Shader "CostaLivre/ObjectiveBeacon"
{
    Properties
    {
        _Color ("Color", Color) = (0.94, 0.68, 0.40, 0.55)
        _Fade ("Fade", Range(0.05, 1)) = 0.82
    }
    SubShader
    {
        Tags { "Queue"="Transparent+20" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha One

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            float4 _Color;
            float _Fade;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float vertical = smoothstep(0.0, 0.22, i.uv.y) * smoothstep(1.0, 0.45, i.uv.y);
                float edge = smoothstep(0.0, 0.16, i.uv.x) * smoothstep(1.0, 0.84, i.uv.x);
                return float4(_Color.rgb, _Color.a * _Fade * vertical * edge);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
