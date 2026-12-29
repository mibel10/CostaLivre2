Shader "CostaLivre/CoastalWater"
{
    Properties
    {
        _Deep ("Azul oceânico", Color) = (0.027, 0.19, 0.39, 1)
        _Shallow ("Verde-água costeiro", Color) = (0.09, 0.64, 0.59, 1)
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
                float4 _CostaFaixasDoMar[8];
                float _CostaTotalDoMar;
            CBUFFER_END

            // Paleta por clima; o ângulo de reflexão pertence a cada câmera.
            half4 _CostaMarHorizonte, _CostaMarZenite, _CostaVidroSol;
            float4 _CostaLuaNoMar;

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

            // Faixas finitas, ligadas à topologia usada pelo leito. Ao passar
            // da ponta da faixa, o arco converge para a praia seguinte, em
            // vez de desenhar uma crista reta infinita atravessando o mapa.
            float CostaDistanciaAoTrecho(float2 mundo, float4 trecho)
            {
                float2 local = lerp(mundo, mundo.yx, trecho.w);
                float aoLongo = local.x - clamp(local.x, trecho.x, trecho.y);
                float perpendicular = local.y - trecho.z;
                return aoLongo * aoLongo + perpendicular * perpendicular;
            }

            float CostaDistanciaDaAreia(float2 mundo)
            {
                // Ilha tem apenas uma linha: ignora a lista inteira de Velas.
                UNITY_BRANCH if (_CostaTotalDoMar >= 8 &&
                    mundo.x > 152 && mundo.x < 204 && mundo.y > 23 && mundo.y < 106)
                    return sqrt(CostaDistanciaAoTrecho(mundo, _CostaFaixasDoMar[7]));
                UNITY_BRANCH if (_CostaTotalDoMar < 1 ||
                    mundo.x <= 16 || mundo.x >= 101 || mundo.y <= -20 || mundo.y >= 47)
                    return 1000.0;
                float menor = 1000000.0;
                [unroll]
                for (int indice = 0; indice < 7; ++indice)
                {
                    if (indice >= _CostaTotalDoMar) continue;
                    menor = min(menor, CostaDistanciaAoTrecho(mundo, _CostaFaixasDoMar[indice]));
                }
                return sqrt(menor);
            }

            half3 CostaCorDaAgua(float distanciaDaAreia, half matiz, half temporal)
            {
                // Três massas distintas: lagoa sobre a areia, plataforma
                // verde-azulada e alto-mar ultramarino. Sem textura de profundidade.
                half baixio = (half)(1 - smoothstep(.85, 8.2, distanciaDaAreia));
                half plataforma = (half)(1 - smoothstep(5.2, 28.0, distanciaDaAreia));
                half3 azul = lerp(_Deep.rgb, half3(.074h,.211h,.305h), temporal * .56h);
                half3 plataformaAzul = lerp(azul, half3(.03h,.54h,.52h), .74h * plataforma);
                half3 raso = lerp(_Shallow.rgb, half3(.13h,.485h,.525h), temporal * .5h);
                half3 cor = lerp(plataformaAzul, raso, baixio);
                // A faixa de transição recebe a claridade turquesa do baixio
                // em dia limpo, sem clarear todo o mar profundo nem a areia seca.
                half transluz = baixio * (1.0h - baixio) * saturate(_Daylight) *
                    (1.0h - saturate(temporal));
                cor += half3(.04h,.20h,.18h) * transluz;
                return cor * matiz;
            }

            half CostaTrilhaDaLua(float3 raio, float3 vista, float2 ondas, half fresnel)
            {
                // A direção sem ondas abre a faixa vertical no mar; a normal
                // da superfície só divide o brilho em pequenos trechos vivos.
                float2 lua = _CostaLuaNoMar.xz;
                float2 faixa = -vista.xz;
                float paralelo = dot(faixa, lua);
                UNITY_BRANCH if (paralelo <= 0.003) return 0.0h;
                float lado = dot(faixa, float2(-lua.y,lua.x));
                float inclinacao = abs(vista.y - _CostaLuaNoMar.y);
                // Alcance e leito eram exatamente zero fora destas regiões.
                // Não normalizar/refinar a cintilação lunar nesses pixels.
                UNITY_BRANCH if (inclinacao >= .81) return 0.0h;
                float largura = .026 + .19 * inclinacao + 1.43 * length(ondas);
                UNITY_BRANCH if (abs(lado) >= largura) return 0.0h;
                half leito = (half)(1 - smoothstep(.012, largura, abs(lado)));
                half alcance = (half)(1 - smoothstep(.095, .81, inclinacao));
                half luz = (half)saturate(dot(raio, _CostaLuaNoMar.xyz));
                half quente = luz * luz, a4 = quente * quente, a8 = a4 * a4;
                half cintila = .38h + .62h * (a8 * a8);
                return leito * leito * alcance * cintila * (.23h + .77h * fresnel) *
                    (half)(_CostaLuaNoMar.w * smoothstep(.01,.20,dot(lua,lua)));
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
                half bordaFresnel=1.0h-saturate(dot(normal,view));
                half borda2=bordaFresnel*bordaFresnel;
                half fresnel=.04h+.87h*borda2*borda2;
                Light sun = GetMainLight();
                float3 refletido = reflect(-view, normal);
                half alignment = (half)saturate(dot(refletido, sun.direction));
                // Chuva espalha a luz pelas ondulações, em vez de manter
                // o mesmo ponto de brilho de mar calmo. Mesmas duas lobas e
                // mesma intensidade no centro, sem mais amostras do céu.
                half dispersao = (half)saturate(_Coast.y) * .28h;
                half sparkle = (0.40h + dispersao) * pow(alignment, 30.0h) +
                    (0.68h - dispersao) * pow(alignment, 100.0h);
                // Cintilação solar nítida (sun glitter) analítica, sem texturas extras.
                half glitter = (0.85h - dispersao * 1.4h) * pow(alignment, 260.0h) *
                    (0.65h + 0.35h * (half)sin(dot(waterPosition, float2(7.3, -5.9)) + time * 4.2));
                sparkle += max(0.0h, glitter) * (0.35h + 0.65h * (half)distanceFade);
                half tint = 0.92h + 0.10h * sin(dot(waterPosition, float2(0.44, -0.23)) + time * 0.35);
                float z = waterPosition.y;
                float costa = lerp(78.0, 25.0, 1.0 - smoothstep(20.0, 26.0, z));
                float calado = smoothstep(203.0, 208.0, z) * (1.0 - smoothstep(322.0, 327.0, z));
                costa = lerp(costa, 50.0, calado);
                float dDoCais = waterPosition.x - costa - _Coast.x * 4.0;
                float areia = CostaDistanciaDaAreia(waterPosition);
                float usarAreia = 1.0 - smoothstep(16.0, 23.0, areia);
                float dDaPraia = areia - _Coast.x * 2.2;
                bool quebraNaPraia = areia < 7.0;
                float d = quebraNaPraia ? dDaPraia : dDoCais;
                half pesoGeometria = quebraNaPraia ? 1.0h : (half)smoothstep(7.0, 13.0, areia);
                // Não misturar distâncias assinadas: sinais diferentes no cais
                // poderiam criar um falso zero e uma crista no meio d'água.
                float distanciaRasa = lerp(abs(dDoCais), abs(dDaPraia), usarAreia);
                half3 waterBase = CostaCorDaAgua(distanciaRasa, tint, (half)_Coast.y);
                // Em |d| >= 6 o leito (5,8), a quebra (até 4,01 com chuva
                // máxima) e a crista (< 3,82) já não contribuem. O reflexo
                // do cais ainda precisa do traçado durante a hora azul.
                bool praia = abs(d) < 6.0 || _Coast.y < 0.0 || _Coast.y > 1.0;
                half orla = (1.0h - smoothstep(0.0h, 19.0h, dDoCais)) * calado;
                bool reflexoDoCais = orla != 0.0h && _Coast.w != 0.0;
                half faixa = 0.0h;
                half espuma = 0.0h;
                UNITY_BRANCH if (praia || reflexoDoCais)
                {
                    // A frente de Velas é norte/sul: usar X ao longo
                    // da areia. Ilha e cais continuam balançando ao longo de Z.
                    float origemDaOnda = quebraNaPraia && waterPosition.x < 120 ? waterPosition.x : z;
                    float along = origemDaOnda * 0.49;
                    float pulse = sin(along - time * 1.37 + sin(origemDaOnda * 0.127) * 1.53);
                    float trace = sin(origemDaOnda * 1.16 + d * 2.47 + pulse * 1.1);
                    if (reflexoDoCais)
                        faixa = smoothstep(0.52h, 0.89h, trace + slope.x * 0.30h);
                    UNITY_BRANCH if (praia)
                    {
                        float quebra = pulse * (0.43 + _Coast.y * 0.75) + sin(origemDaOnda * 0.24 + time * 0.61) * 0.29;
                        // Areia sob a água: amostra analítica de leito, sem passe de transparência.
                        half leito = (1.0h - smoothstep(0.15h, 5.8h, abs(d))) *
                            saturate(dot(normal, view)) * (.38h + _Daylight * .42h) *
                            (1.0h - _Coast.y * .67h) * distanceFade;
                        half sedimento = 0.94h + 0.06h * pulse;
                        // Areia dourada em Velas e na ilha, sedimento frio no porto.
                        // A máscara costeira já existe e evita tingir o fundo do cais.
                        half3 corDoLeito = lerp(half3(.42h,.41h,.30h), half3(.65h,.533h,.302h),
                            (half)usarAreia * (1.0h - (half)_Coast.y));
                        // Caustica suave no fundo raso, usando as mesmas
                        // fases já calculadas para o movimento das cristas.
                        // A chuva e a noite apagam a diferença no leito.
                        half cabeca=(half)smoothstep(.52,.94,trace);
                        half cabeca2=(half)smoothstep(.45,.92,sin(origemDaOnda*1.9-d*2.1-time*1.1));
                        half brilhoDaAreia=cabeca*cabeca*_Daylight*
                            saturate((half)usarAreia)*(1.0h-saturate((half)_Coast.y));
                        half brilhoCaustico2=cabeca2*cabeca2*_Daylight*
                            saturate((half)usarAreia)*(1.0h-saturate((half)_Coast.y))*.65h;
                        corDoLeito+=half3(.085h,.115h,.082h)*(brilhoDaAreia+brilhoCaustico2);
                        waterBase = lerp(waterBase, corDoLeito * sedimento, leito * .68h * pesoGeometria);
                        espuma = (1.0h - smoothstep(0.10, 1.34 + _Coast.y * 1.20, abs(d - quebra)))
                            * smoothstep(-0.42, 0.70, trace);
                        if (_Coast.z > 0.0)
                        {
                            float rise = frac(input.fogECiclo.y + origemDaOnda * 0.042 + 0.08 * pulse);
                            float linhaDaOnda = 2.65 - rise * 1.90 + pulse * 0.47;
                            float wake = 1.0 - smoothstep(0.09, 0.44 + rise * 0.25, abs(d - linhaDaOnda));
                            espuma += wake * smoothstep(0.04, 0.37, rise) * (1.0 - smoothstep(0.73, 1.0, rise))
                                * smoothstep(-0.1, 0.7, trace) * (0.33h + _Coast.y * 0.29h);
                        }
                        espuma *= pesoGeometria;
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
                    // A coluna real refina o baixio, sem apagar as cores do
                    // leito visual quando uma rampa entra na cópia opaca.
                    waterBase = lerp(waterBase, lerp(_Deep.rgb, _Shallow.rgb, (half)litoral) * tint,
                        (half)(perfilCosteiro * .74));
                    // Onde o leito quase encosta, formam-se espuma e língua
                    // de onda; também funciona perto das pedras e pilares.
                    float pulsaRaso = sin(dot(waterPosition, float2(1.7, .8)) - time * 1.62);
                    float faixaLocal = .20 + .12 * pulsaRaso + _Coast.y * .22;
                    float borda = 1 - smoothstep(.075, faixaLocal + .40, abs(coluna - faixaLocal));
                    float detalhe = smoothstep(-.32, .76, sin(dot(waterPosition, float2(3.5, 2.8)) + pulsaRaso + time * .62));
                    espuma = max(espuma, (half)(borda * (.40 + .60 * detalhe) * perfilCosteiro));
                }
                #endif
                half3 luz = lerp(half3(0.14h, 0.24h, 0.42h), half3(1, 1, 1), _Daylight);
                // O céu já inclui a exposição noturna. Não atenuá-lo duas vezes.
                // Creme no sol, branca/fria quando a chuva encontra a espuma.
                half3 espumaDoMar = half3(0.96h - 0.16h * (half)_Coast.y, 0.96h, 0.95h) * (half)(espuma * (0.29h + _Coast.y * 0.46h));
                half3 color = lerp(waterBase * luz, CeuNaAgua((half3)refletido, luz), fresnel * 0.88h)
                    + (sun.color * sparkle + espumaDoMar) * luz;
                UNITY_BRANCH if (_CostaLuaNoMar.w > .006)
                    color += half3(.43h,.68h,.98h) * CostaTrilhaDaLua(refletido, view, slope, fresnel) * .67h;
                color += half3(0.42h, 0.22h, 0.08h) * (orla * faixa * _Coast.w *
                    (0.28h + fresnel * 0.62h) * (1.0h - _Coast.y * 0.40h));
                // Reflexo neon noturno ao longo da orla (ciano tropical, rosa-flamingo e âmbar).
                half faixaOrlaNoite = (1.0h - (half)smoothstep(0.0, 24.0, abs(d))) *
                    (1.0h - _Daylight) * (0.30h + 0.70h * fresnel) * (1.0h - (half)_Coast.y * 0.35h);
                UNITY_BRANCH if (faixaOrlaNoite > 0.004h)
                {
                    float misturaNeon = sin(waterPosition.y * 0.14);
                    float misturaQuente = 0.5 + 0.5 * cos(waterPosition.y * 0.09 + 1.2);
                    half3 corOrla = lerp(half3(.08h, .52h, .68h), half3(.68h, .14h, .46h), (half)(0.5 + 0.5 * misturaNeon));
                    corOrla = lerp(corOrla, half3(.64h, .34h, .10h), (half)(misturaQuente * 0.38));
                    half tremulacao = smoothstep(.35h, .90h, (half)(0.5 + 0.5 * sin(waterPosition.y * 1.3 + slope.x * 14.0 - time * 1.8)));
                    color += corOrla * (faixaOrlaNoite * tremulacao * 0.42h);
                }
                #if defined(COSTA_AGUA_PROFUNDIDADE)
                UNITY_BRANCH if (temFundo && coluna < 3.5)
                {
                    // A imagem real do fundo tem absorção RGB e perde
                    // contraste com a profundidade; nos ângulos rasantes
                    // preserva o reflexo do céu, em vez de espelhar o fundo.
                    float visibilidade = (1 - smoothstep(.46, 3.5, coluna)) * perfilCosteiro *
                        smoothstep(.09, .57, anguloDaAgua) * (1 - fresnel) *
                        // Duas cristas podem somar espuma acima de 1.
                        // A transmissão não pode virar subtração do fundo.
                        (1 - _Coast.y * .46) * max(0.0, 1 - espuma * .73);
                    // Em zero o lerp não usa a textura opaca ou exp RGB.
                    UNITY_BRANCH if(visibilidade!=0.0)
                    {
                        float3 transmitida=exp(-coluna*float3(1.48,.54,.34));
                        float3 leitoReal=max(0,SampleSceneColor(uv));
                        color=(half3)lerp(color,leitoReal*transmitida+
                            _Shallow.rgb*(1-transmitida)*(_Daylight*.50+.09),visibilidade);
                    }
                }
                #endif
                return half4(MixFog(color, input.fogECiclo.x), 1.0h);
            }
            ENDHLSL
        }
    }
}
