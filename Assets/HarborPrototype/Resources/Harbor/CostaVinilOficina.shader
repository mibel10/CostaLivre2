Shader "CostaLivre/VinilOficina"
{
    Properties
    {
        _CostaVinilX("Projeção X", Vector) = (1, 0, 0, 0)
        _CostaVinilY("Projeção Y", Vector) = (0, 1, 0, 0)
        _CostaVinilZ("Projeção Z", Vector) = (0, 0, 1, 0)
        _CostaPadraoVinil("Grafismo", Float) = 1
    }
    SubShader
    {
        // Um segundo acabamento só nos painéis modificados. A pintura original
        // conserva sua passada de sombras/profundidade e o material da lataria.
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-150" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Name "Vinil"
            Tags { "LightMode"="UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            Cull Back
            ColorMask RGB
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #define _SURFACE_TYPE_TRANSPARENT 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CostaVinilX, _CostaVinilY, _CostaVinilZ;
                float _CostaPadraoVinil;
            CBUFFER_END

            struct Entrada
            {
                float4 pos : POSITION;
                float3 normal : NORMAL;
            };
            struct Saida
            {
                float4 pos : SV_POSITION;
                float3 localCarro : TEXCOORD0;
                float3 mundo : TEXCOORD1;
                half3 normal : TEXCOORD2;
                half neblina : TEXCOORD3;
            };

            Saida Vert(Entrada e)
            {
                Saida o;
                VertexPositionInputs p = GetVertexPositionInputs(e.pos.xyz);
                o.pos = p.positionCS;
                o.mundo = p.positionWS;
                o.neblina = ComputeFogFactor(p.positionCS.z);
                o.normal = TransformObjectToWorldNormal(e.normal);
                o.localCarro = float3(dot(_CostaVinilX, e.pos), dot(_CostaVinilY, e.pos), dot(_CostaVinilZ, e.pos));
                return o;
            }

            half Borda(float distancia, float largura, float aa)
            {
                return 1.0h - smoothstep(largura - aa, largura + aa, distancia);
            }

            // Distâncias analíticas em coordenadas do veículo: preserva a continuidade
            // do desenho entre carroceria, tampa, para-choques e portas.
            half4 Grafismo(float3 p, int estilo, float aa)
            {
                float x = abs(p.x);
                float y = p.y;
                float z = p.z;
                half trespasse, miolo;
                half3 cor;
                if (estilo <= 1)
                {
                    trespasse = Borda(x, .181, aa);
                    miolo = Borda(x, .153, aa);
                    cor = half3(.87, .77, .57); // Marfim.
                }
                else if (estilo == 2)
                {
                    float faixa = abs(x - .148);
                    trespasse = Borda(faixa, .090, aa);
                    miolo = Borda(faixa, .065, aa);
                    cor = half3(.82, .075, .032); // Coral de pista.
                }
                else
                {
                    float lateral = abs(y - (.340 + .102 * z));
                    float diagonal = abs(y - (.396 - .35 * (z + .28)));
                    half lado = smoothstep(.55 - aa, .55 + aa, x);
                    half cauda = 1.0h - smoothstep(.30 - aa, .30 + aa, z);
                    float recorte = abs(x - .260);
                    half topo = smoothstep(.49 - aa, .49 + aa, y);
                    trespasse = max(lado * max(Borda(lateral, .103, aa), cauda * Borda(diagonal, .066, aa)),
                                    topo * Borda(recorte, .065, aa));
                    miolo = max(lado * max(Borda(lateral, .077, aa), cauda * Borda(diagonal, .042, aa)),
                                topo * Borda(recorte, .037, aa));
                    cor = half3(.045, .56, .45); // Verde atlântico.
                }
                // A borda de grafite permanece legível mesmo sobre uma pintura
                // com a mesma cor do vinil. Nada por cima do assoalho.
                half visivel = smoothstep(.12 - aa, .16 + aa, y);
                return half4(lerp(half3(.021, .026, .032), cor, miolo), trespasse * visivel);
            }

            half4 Frag(Saida i) : SV_Target
            {
                float aa = clamp(max(fwidth(i.localCarro.x), fwidth(i.localCarro.y)) * .72, .001, .045);
                half4 padrao = Grafismo(i.localCarro, (int)_CostaPadraoVinil, aa);
                clip(padrao.a - .004h);

                // Verniz dielétrico do vinil sob a mesma iluminação/reflexão URP.
                InputData luz = (InputData)0;
                luz.positionWS = i.mundo;
                luz.positionCS = i.pos;
                luz.normalWS = NormalizeNormalPerPixel(i.normal);
                luz.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.mundo);
                luz.shadowCoord = TransformWorldToShadowCoord(i.mundo);
                luz.bakedGI = SampleSH(luz.normalWS);
                luz.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos);
                luz.shadowMask = half4(1, 1, 1, 1);

                SurfaceData tinta = (SurfaceData)0;
                tinta.albedo = padrao.rgb;
                tinta.normalTS = half3(0, 0, 1);
                tinta.smoothness = .68h;
                tinta.occlusion = 1.0h;
                tinta.alpha = 1.0h;
                half4 cor = UniversalFragmentPBR(luz, tinta);
                cor.rgb = MixFog(cor.rgb, i.neblina);
                cor.a = padrao.a * .88h;
                return cor;
            }
            ENDHLSL
        }
    }
}
