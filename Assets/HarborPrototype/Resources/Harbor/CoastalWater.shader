Shader "CostaLivre/CoastalWater"
{
    Properties
    {
        _Deep ("Deep water", Color) = (0.025, 0.29, 0.40, 1)
        _Shallow ("Shallow turquoise", Color) = (0.08, 0.64, 0.67, 1)
        _Sky ("Sky reflection", Color) = (0.30, 0.71, 0.86, 1)
        _Daylight ("Daylight", Range(0, 1)) = 1
        _Coast ("Maré, chuva, detalhe e hora azul", Vector) = (0, 0, 1, 0)
        [HideInInspector] _CostaEspuma ("Tempo, fase, ciclos por segundo", Vector) = (0, 0, .25, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile_local_fragment _ COSTA_AGUA_PROFUNDIDADE
            #pragma target 3.5 COSTA_AGUA_PROFUNDIDADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #if defined(COSTA_AGUA_PROFUNDIDADE)
                #include "CostaOpticaTela.hlsl"
            #endif

            CBUFFER_START(UnityPerMaterial)
                half4 _Deep;
                half4 _Shallow;
                half4 _Sky;
                half _Daylight;
                float4 _Coast;
                float4 _CostaEspuma;
            CBUFFER_END

            // Paleta por clima; o ângulo de reflexão pertence a cada câmera.
            half4 _CostaMarHorizonte, _CostaMarZenite, _CostaVidroSol;

            half3 CeuNaAgua(half3 raio, half3 luz)
            {
                // Perfil angular contínuo, sem uma segunda avaliação de nuvens.
                half faixaCeu = (half)saturate(1.0h - 1.55h * raio.y);
                half3 ceu = lerp(_CostaMarZenite.rgb, _CostaMarHorizonte.rgb, faixaCeu * faixaCeu);
                #if !defined(SHADER_API_MOBILE)
                    // A luz direcional gira ao trocar o sol pela lua. O halo do
                    // poente segue o disco do céu, não essa rotação das sombras.
                    half c = dot(raio, _CostaVidroSol.xyz);
                    half sol = saturate(c);
                    half s2 = sol * sol, s4 = s2 * s2, halo = s4 * s4;
                    half s16 = halo * halo, s32 = s16 * s16, s64 = s32 * s32;
                    half ocaso = _CostaMarZenite.w;
                    ceu *= lerp(half3(1,1,1), half3(.68h,.95h,1.07h), ocaso * saturate(-c));
                    ceu += _CostaMarHorizonte.rgb * (ocaso * (.25h * halo + 1.25h * s64 * s64));
                #endif
                // Sem a cúpula do mundo, inclusive após voltar ao menu, peso zero.
                return lerp(_Sky.rgb * luz, ceu, _CostaMarHorizonte.w);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half2 fogECiclo : TEXCOORD2;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                world.y += _Coast.x;
                output.positionCS = TransformWorldToHClip(world);
                output.positionWS = world;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                // O relógio é comum à malha inteira. Reduzir a [0,1) em float
                // antes de empacotar junto à névoa; não calcular por pixel.
                float ciclo = (_Time.y - _CostaEspuma.x) * _CostaEspuma.z + _CostaEspuma.y;
                output.fogECiclo = half2(ComputeFogFactor(output.positionCS.z), (half)frac(ciclo));
                return output;
            }

            #if defined(COSTA_AGUA_PROFUNDIDADE)
            // Uma coluna de água vertical em metros, não distância da praia
            // em X/Z. Considera a superfície deslocada pela maré neste quadro.
            bool CostaFundoDaCena(float3 topo, float4 raster, out float coluna, out float2 uv)
            {
                uv = GetNormalizedScreenSpaceUV(raster);
                float z = -TransformWorldToView(topo).z;
                float cena;
                coluna = 0;
                if (!CostaProfundidadeOpaca(uv, cena) || z < .075 || cena <= z + .004)
                    return false;
                coluna = (cena - z) * (_WorldSpaceCameraPos.y - topo.y) / z;
                return isfinite(coluna) && coluna > .002;
            }
            #endif

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 waterPosition = input.positionWS.xz;
                float time = _Time.y;
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float distanciaDaAgua = distance(_WorldSpaceCameraPos, input.positionWS);
                float distanceFade = 1.0 - smoothstep(16.0, 100.0, distanciaDaAgua);
                float2 slope = float2(0.049, 0.031) * cos(dot(waterPosition, float2(1.1, 0.7)) - time * 1.18);
                slope += float2(-0.035, 0.059) * cos(dot(waterPosition, float2(-0.8, 1.35)) + time * 1.52);
                UNITY_BRANCH if (distanceFade > 0.0)
                    slope += distanceFade * float2(0.064, -0.028) * cos(dot(waterPosition, float2(4.8, -2.1)) + time * 2.45);
                slope *= lerp(0.8, 2.45, _Coast.y);
                float3 normal = normalize(input.normalWS + float3(slope.x, 0, slope.y));
                half fresnel = 0.04h + 0.87h * pow(1.0h - saturate(dot(normal, view)), 4.0h);
                Light sun = GetMainLight();
                float3 refletido = reflect(-view, normal);
                half alignment = (half)saturate(dot(refletido, sun.direction));
                half sparkle = 0.32h * pow(alignment, 32.0h) + 0.52h * pow(alignment, 110.0h);
                half tint = 0.92h + 0.10h * sin(dot(waterPosition, float2(0.44, -0.23)) + time * 0.35);
                float z = waterPosition.y;
                float costa = lerp(78.0, 25.0, 1.0 - smoothstep(20.0, 26.0, z));
                float calado = smoothstep(203.0, 208.0, z) * (1.0 - smoothstep(322.0, 327.0, z));
                costa = lerp(costa, 50.0, calado);
                float d = waterPosition.x - costa - _Coast.x * 4.0;
                half shallow = 1.0h - smoothstep(0.0, 17.0, d);
                half3 waterBase = lerp(_Deep.rgb, _Shallow.rgb, shallow * 0.85h) * tint;
                // Em |d| >= 6 o leito (5,8), a quebra (até 4,01 com chuva
                // máxima) e a crista (< 3,82) já não contribuem. O reflexo
                // do cais ainda precisa do traçado durante a hora azul.
                bool praia = abs(d) < 6.0 || _Coast.y < 0.0 || _Coast.y > 1.0;
                half orla = (1.0h - smoothstep(0.0h, 19.0h, d)) * calado;
                bool reflexoDoCais = orla != 0.0h && _Coast.w != 0.0;
                half faixa = 0.0h;
                half espuma = 0.0h;
                UNITY_BRANCH if (praia || reflexoDoCais)
                {
                    float along = z * 0.49;
                    float pulse = sin(along - time * 1.37 + sin(z * 0.127) * 1.53);
                    float trace = sin(z * 1.16 + d * 2.47 + pulse * 1.1);
                    if (reflexoDoCais)
                        faixa = smoothstep(0.52h, 0.89h, trace + slope.x * 0.30h);
                    UNITY_BRANCH if (praia)
                    {
                        float quebra = pulse * (0.43 + _Coast.y * 0.75) + sin(z * 0.24 + time * 0.61) * 0.29;
                        // Areia sob a água: amostra analítica de leito, sem passe de transparência.
                        half leito = (1.0h - smoothstep(0.15h, 5.8h, abs(d))) *
                            saturate(dot(normal, view)) * (.38h + _Daylight * .42h) *
                            (1.0h - _Coast.y * .67h) * distanceFade;
                        half sedimento = 0.94h + 0.06h * pulse;
                        waterBase = lerp(waterBase, half3(.42h, .41h, .30h) * sedimento, leito * .68h);
                        espuma = (1.0h - smoothstep(0.10, 1.34 + _Coast.y * 1.20, abs(d - quebra)))
                            * smoothstep(-0.42, 0.70, trace);
                        if (_Coast.z > 0.0)
                        {
                            float rise = frac(input.fogECiclo.y + z * 0.042 + 0.08 * pulse);
                            float linhaDaOnda = 2.65 - rise * 1.90 + pulse * 0.47;
                            float wake = 1.0 - smoothstep(0.09, 0.44 + rise * 0.25, abs(d - linhaDaOnda));
                            espuma += wake * smoothstep(0.04, 0.37, rise) * (1.0 - smoothstep(0.73, 1.0, rise))
                                * smoothstep(-0.1, 0.7, trace) * (0.33h + _Coast.y * 0.29h);
                        }
                    }
                }
                #if defined(COSTA_AGUA_PROFUNDIDADE)
                float coluna = 0;
                float2 uv = 0;
                float anguloDaAgua = saturate(dot(normal, view));
                float perfilCosteiro = 1 - smoothstep(23.0, 40.0, distanciaDaAgua);
                bool temFundo = false;
                UNITY_BRANCH if (_CostaOpticaTela.w > .5 && CostaOpticaEstaCamera() &&
                    anguloDaAgua > .075 && perfilCosteiro > .005)
                    temFundo = CostaFundoDaCena(input.positionWS, input.positionCS, coluna, uv);
                UNITY_BRANCH if (temFundo)
                {
                    float litoral = 1 - smoothstep(.73, 2.7, coluna);
                    waterBase = lerp(waterBase, lerp(_Deep.rgb, _Shallow.rgb, (half)litoral) * tint,
                        (half)perfilCosteiro);
                    // Onde o leito quase encosta, formam-se espuma e língua
                    // de onda; também funciona perto das pedras e pilares.
                    float pulsaRaso = sin(dot(waterPosition, float2(1.7, .8)) - time * 1.62);
                    float faixaLocal = .20 + .12 * pulsaRaso + _Coast.y * .22;
                    float borda = 1 - smoothstep(.075, faixaLocal + .40, abs(coluna - faixaLocal));
                    float detalhe = smoothstep(-.32, .76, sin(dot(waterPosition, float2(3.5, 2.8)) + pulsaRaso + time * .62));
                    espuma = (half)lerp(espuma, borda * (.40 + .60 * detalhe), perfilCosteiro);
                }
                #endif
                half3 luz = lerp(half3(0.14h, 0.24h, 0.42h), half3(1, 1, 1), _Daylight);
                // O céu já inclui a exposição noturna. Não atenuá-lo duas vezes.
                half3 espumaDoMar = half3(0.86h, 0.94h, 0.95h) * (half)(espuma * (0.29h + _Coast.y * 0.46h));
                half3 color = lerp(waterBase * luz, CeuNaAgua((half3)refletido, luz), fresnel * 0.82h)
                    + (sun.color * sparkle + espumaDoMar) * luz;
                color += half3(0.30h, 0.16h, 0.055h) * (orla * faixa * _Coast.w *
                    (0.28h + fresnel * 0.62h) * (1.0h - _Coast.y * 0.40h));
                #if defined(COSTA_AGUA_PROFUNDIDADE)
                UNITY_BRANCH if (temFundo && coluna < 3.5)
                {
                    // A imagem real do fundo tem absorção RGB e perde
                    // contraste com a profundidade; nos ângulos rasantes
                    // preserva o reflexo do céu, em vez de espelhar o fundo.
                    float3 transmitida = exp(-coluna * float3(1.48, .54, .34));
                    float3 leitoReal = max(0, SampleSceneColor(uv));
                    float visibilidade = (1 - smoothstep(.46, 3.5, coluna)) * perfilCosteiro *
                        smoothstep(.09, .57, anguloDaAgua) * (1 - fresnel) *
                        (1 - _Coast.y * .46) * (1 - espuma * .73);
                    color = (half3)lerp(color, leitoReal * transmitida +
                        _Shallow.rgb * (1 - transmitida) * (_Daylight * .50 + .09), visibilidade);
                }
                #endif
                return half4(MixFog(color, input.fogECiclo.x), 1.0h);
            }
            ENDHLSL
        }
    }
}
