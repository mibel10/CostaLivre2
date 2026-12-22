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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float proximity : TEXCOORD1; };
            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Fade;
            CBUFFER_END

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = v.uv;
                // Atenua no vértice, inclusive para a câmera do carro e telas divididas.
                float dist = distance(TransformObjectToWorld(v.vertex.xyz), GetCameraPositionWS());
                o.proximity = smoothstep(2.5, 14.0, dist);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                // Blend SrcAlpha One, profundidade sem escrita: alfa zero
                // junto da câmera e nos limites da malha não contribui.
                UNITY_BRANCH if (i.proximity <= 0.0 || i.uv.y <= 0.0 ||
                    i.uv.y >= 1.0 || i.uv.x <= 0.0 || i.uv.x >= 1.0)
                    return float4(0,0,0,0);
                // A base ainda aponta para o objetivo; a luz perde energia
                // ao subir e não forma uma coluna tão dominante no cenário.
                float vertical = smoothstep(0.0, 0.22, i.uv.y) *
                    (1.0 - smoothstep(0.45, 1.0, i.uv.y)) * (1.0 - .26 * saturate(i.uv.y));
                float edge = smoothstep(0.0, 0.16, i.uv.x) * (1.0 - smoothstep(0.84, 1.0, i.uv.x));
                return float4(_Color.rgb, _Color.a * _Fade * vertical * edge * i.proximity);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
