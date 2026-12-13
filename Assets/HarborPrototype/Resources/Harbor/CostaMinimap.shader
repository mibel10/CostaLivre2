Shader "CostaLivre/Minimap"
{
    Properties
    {
        _MainTex ("Map", 2D) = "white" {}
        _PlayerUV ("Player UV", Vector) = (0.5, 0.5, 0, 0)
        _CosSin ("Cos Sin", Vector) = (1, 0, 0, 0)
        _Zoom ("Zoom", Float) = 0.2
        _Aspect ("Aspect", Float) = 1
        _Radius ("Corner Radius", Range(0, 0.5)) = 0.16
        _WaterColor ("Water Color", Color) = (0.09, 0.15, 0.19, 1)
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _PlayerUV;
                float4 _CosSin;
                float _Zoom;
                float _Aspect;
                float _Radius;
                float4 _WaterColor;
            CBUFFER_END

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = TransformObjectToHClip(v.vertex.xyz);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                float2 centered = i.uv - 0.5;

                float2 local = float2(centered.x * _Aspect, centered.y);
                float2 rotated = float2(
                    local.x * _CosSin.x - local.y * _CosSin.y,
                    local.x * _CosSin.y + local.y * _CosSin.x);
                float2 mapUV = _PlayerUV.xy + rotated * _Zoom;

                float4 color = _WaterColor;
                if (mapUV.x >= 0.0 && mapUV.x <= 1.0 && mapUV.y >= 0.0 && mapUV.y <= 1.0)
                    color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, mapUV);

                // Arredonda os cantos sem depender de stencil ou de clip externo.
                float radius = max(_Radius, 0.0001);
                float2 corner = abs(centered) - (0.5 - radius);
                if (corner.x > 0.0 && corner.y > 0.0)
                {
                    float distance = length(corner);
                    color.a *= 1.0 - smoothstep(radius * 0.72, radius, distance);
                }

                return color;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
