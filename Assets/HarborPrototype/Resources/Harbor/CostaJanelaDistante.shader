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
            float _CostaJanelaNoite, _CostaJanelaEconomica;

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
                // Uniforme no draw: mantém esquadria e luz da fachada sem
                // calcular um cômodo virtual inteiro nos perfis leves.
                UNITY_BRANCH if (_CostaJanelaEconomica > 0.5)
                {
                    float2 largura = min(.18, max(fwidth(i.uv), .002));
                    float borda = min(min(i.uv.x, i.uv.y), min(1 - i.uv.x, 1 - i.uv.y));
                    float aa = max(largura.x, largura.y);
                    half moldura = 1 - smoothstep(.028 - aa, .028 + aa, borda);
                    half divisao = 1 - smoothstep(0, .024 + largura.x, abs(i.uv.x - .5));
                    half3 fundoDia = lerp(half3(.11, .17, .20), half3(.22, .31, .35), i.uv.y);
                    half3 fundoNoite = lerp(half3(.25, .145, .095), half3(.43, .30, .18), i.uv.y);
                    half3 vidro = lerp(fundoDia, fundoNoite, saturate(_CostaJanelaNoite));
                    return half4(MixFog(lerp(vidro, half3(.085, .122, .144), max(moldura, divisao)), i.fog), 1);
                }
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
                // Smooth screen-space coverage prevents subpixel props and mullions from flashing.
                float2 shapeWidth = max(fwidth(at), 0.002);
                half furniture = back * smoothstep(.13 - shapeWidth.x, .13 + shapeWidth.x, at.x) *
                    (1 - smoothstep(.56 - shapeWidth.x, .56 + shapeWidth.x, at.x)) *
                    (1 - smoothstep(.29 - shapeWidth.y, .29 + shapeWidth.y, at.y));
                half hanging = back * smoothstep(.74 - shapeWidth.x, .74 + shapeWidth.x, at.x) *
                    (1 - smoothstep(.84 - shapeWidth.x, .84 + shapeWidth.x, at.x)) *
                    smoothstep(.53 - shapeWidth.y, .53 + shapeWidth.y, at.y) *
                    (1 - smoothstep(.68 - shapeWidth.y, .68 + shapeWidth.y, at.y));
                half3 day = half3(.145, .194, .199) * back + half3(.103, .135, .146) * wall +
                    half3(.18, .159, .131) * under + half3(.235, .222, .187) * ceiling;
                half3 warm = half3(.56, .38, .215) * back + half3(.305, .223, .149) * wall +
                    half3(.229, .157, .092) * under + half3(.58, .43, .264) * ceiling;
                half downlight = smoothstep(0.24, .61, at.y);
                half3 room = lerp(day, warm * lerp(.56, 1, downlight), saturate(_CostaJanelaNoite) * .81);
                room *= (1 - furniture * .65 - hanging * .28);
                float2 tecido = lerp(i.uv, at, .57);
                float tecidoAA = max(.008, fwidth(tecido.x));
                half cortina = (1.0h - smoothstep(.13 - tecidoAA, .13 + tecidoAA,
                    min(tecido.x, 1.0 - tecido.x))) * back;
                half dobra = .84h + .16h * cos(tecido.x * 73.0) * (1.0h - smoothstep(.013h, .075h, tecidoAA));
                half3 linho = lerp(half3(.245h, .263h, .250h), half3(.49h, .37h, .25h), saturate(_CostaJanelaNoite));
                room = lerp(room, linho * dobra, cortina * .82h);
                float2 pixelUV = max(fwidth(i.uv), .001);
                float edge = min(min(i.uv.x, i.uv.y), min(1 - i.uv.x, 1 - i.uv.y));
                float edgeWidth = min(.20, max(pixelUV.x, pixelUV.y) * .64);
                half frame = (1 - smoothstep(.033 - edgeWidth, .033 + edgeWidth, edge)) *
                    saturate(.068 / max(.068, edgeWidth));
                float barWidth = min(.22, max(.004, pixelUV.x * .60));
                half middleBar = (1 - smoothstep(.012 - barWidth, .012 + barWidth, abs(i.uv.x - .5))) *
                    saturate(.028 / max(.028, barWidth));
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
