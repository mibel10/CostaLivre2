Shader "CostaLivre/JanelaDistante"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Back ZWrite On
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
            };
            float _CostaJanelaNoite;

            Varyings Vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = i.uv;
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // A fachada olha para -Z. O raio entra por uma abertura e bate no fundo,
                // no teto ou nas laterais do cômodo virtual; não depende de câmera extra.
                float3 ray = SafeNormalize(i.positionWS - _WorldSpaceCameraPos);
                float2 slope = clamp(ray.xy / max(abs(ray.z), .12), -2.5, 2.5);
                float2 direction = float2(slope.x * .58, slope.y * .66);
                float2 side = step(0, direction);
                float2 edges = max(float2(.001, .001), abs(direction));
                float2 toEdge = abs(side - i.uv) / edges;
                float distanceIn = min(1.0, min(toEdge.x, toEdge.y));
                float2 at = saturate(i.uv + direction * distanceIn);
                half back = step(.995, distanceIn);
                half under = (1 - back) * step(toEdge.y, toEdge.x) * (1 - side.y);
                half ceiling = (1 - back) * step(toEdge.y, toEdge.x) * side.y;
                half wall = 1 - back - under - ceiling;
                half furniture = back * step(.13, at.x) * step(at.x, .56) * step(at.y, .29);
                half hanging = back * step(.74, at.x) * step(at.x, .84) * step(.53, at.y) * step(at.y, .68);
                half3 day = half3(.145, .194, .199) * back + half3(.103, .135, .146) * wall +
                    half3(.18, .159, .131) * under + half3(.235, .222, .187) * ceiling;
                half3 warm = half3(.56, .38, .215) * back + half3(.305, .223, .149) * wall +
                    half3(.229, .157, .092) * under + half3(.58, .43, .264) * ceiling;
                half downlight = smoothstep(0.24, .61, at.y);
                half3 room = lerp(day, warm * lerp(.56, 1, downlight), saturate(_CostaJanelaNoite) * .81);
                room *= (1 - furniture * .65 - hanging * .28);
                half frame = 1 - smoothstep(.022, .044, min(min(i.uv.x, i.uv.y), min(1 - i.uv.x, 1 - i.uv.y)));
                half middleBar = 1 - smoothstep(.008, .016, abs(i.uv.x - .5));
                half facing = saturate(abs(ray.z));
                half3 reflection = lerp(half3(.205, .33, .39), half3(.052, .081, .144), _CostaJanelaNoite);
                half3 glass = lerp(room, reflection, lerp(.63, .12, facing));
                half3 color = lerp(glass, half3(.085, .122, .144), max(frame, middleBar));
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
