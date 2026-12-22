Shader "CostaLivre/CoastalAutoGlass"
{
    Properties
    {
        [MainColor] _BaseColor ("Cor do vidro", Color) = (0.19, 0.35, 0.40, 0.19)
        _Smoothness ("Polimento", Range(0, 1)) = 0.82
        [HideInInspector] _VidroFachada ("Vidro de fachada", Float) = 0
        [HideInInspector] _CostaJanelas ("Curso das janelas", Vector) = (0,0,0,0)
        [HideInInspector] _Metallic ("Metallic", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CostaOpticaTela.hlsl"
            #include "CostaAmbienteSuperficie.hlsl"
            #include "CostaAguaDetalhes.hlsl"
            half _CostaReflexoVidro;
            float _CostaJanelaNoite;
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Smoothness;
                half _VidroFachada;
                half4 _CostaJanelas;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 laminado : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half fog : TEXCOORD2;
                half2 vao : TEXCOORD4;
                float2 vidroLocal : TEXCOORD5;
                half4 vidro : TEXCOORD3; // filete e perfis de ambiente para a opção leve
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                half carro = 1.0h - saturate(_VidroFachada);
                output.vidro = 0;
                // Uniforme por material: a fachada nunca consome a faixa de
                // contexto da carroceria, que antes era calculada e zerada.
                UNITY_BRANCH if (carro > 0.0h)
                {
                    float2 p = output.positionWS.xz;
                    half praia = smoothstep(33, 63, p.x);
                    float ateCruzamento = abs(frac((p.y - 29) / 47 + .5) - .5) * 47;
                    half fachadas = smoothstep(4, 13, ateCruzamento) * (1 - praia)
                        * (1 - smoothstep(134, 166, p.y)) * smoothstep(12, 29, p.y);
                    output.vidro = half4(input.laminado.xy, praia, fachadas) * carro;
                }
                half curso = input.laminado.z < 0 ? _CostaJanelas.x : _CostaJanelas.y;
                output.vao = half2(input.positionOS.z, curso * abs(input.laminado.z) * 1.04h - (1.02h - input.laminado.w));
                // Coordenadas da própria carroceria: gotas acompanham o carro e são
                // iguais nas duas câmeras. Nenhuma textura impressa na tela.
                output.vidroLocal = float2(input.positionOS.x * .71 + input.positionOS.z, input.positionOS.y);

                return output;
            }
            half4 Fragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                if (input.vao.y > 0 && input.vao.x > -.545h && input.vao.x < .651h) return 0;
                bool interno = IS_FRONT_VFACE(face, false, true);
                if (interno && _VidroFachada > .5h) discard;
                half3 normalExterna = SafeNormalize(input.normalWS);
                half3 normal = normalExterna * (interno ? -1.0h : 1.0h);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = 1.0h - saturate(dot(normal, view));
                half square = edge * edge;
                // Schlick dielectric Fresnel: clear head-on; reflective at grazing angles.
                half fresnel = 0.039h + 0.961h * square * square * edge; // IOR ~1.49
                half3 reflected = reflect(-view, normal);
                half skyWeight = smoothstep(-0.24h, 0.38h, reflected.y);
                half3 reflexo = lerp(half3(0.12h, 0.13h, 0.14h), half3(0.29h, 0.36h, 0.42h), skyWeight);
                if (_VidroFachada < .5h)
                {
                    // Apenas o fallback de céu: os perfis com sondas usam a fachada
                    // pré-filtrada e a projeção local na pintura e nos vidros.
                    half night = saturate(_CostaJanelaNoite);
                    half3 horizonte = lerp(half3(.19h,.23h,.27h), half3(.08h,.34h,.40h), input.vidro.z);
                    half fachadaBaixa = input.vidro.w * (1 - smoothstep(.08h, .52h, reflected.y));
                    horizonte = lerp(horizonte, half3(.37h,.26h,.19h), fachadaBaixa);
                    reflexo = lerp(reflexo, horizonte, .78h * (1 - abs(reflected.y)));
                    reflexo *= lerp(1.0h, .26h, night);
                    // À noite, a faixa baixa de fachadas guarda o reflexo
                    // morno dos comércios. Sem textura, luz nova ou opacidade
                    // adicional na visão interna da cabine.
                    half luzDeRua = night * fachadaBaixa * (1.0h - abs(reflected.y)) * (interno ? 0.0h : 1.0h);
                    reflexo += half3(.072h,.045h,.024h) * luzDeRua;
                }
                // Faixa quente na linha da costa e cúpula fria no contraluz.
                // No salão/menu (w = 0) permanece a paleta original da vitrine.
                // No pano CLV1 (X negativo) a chuva cai na face externa,
                // mesmo quando a normal para refletir foi virada para a cabine.
                // Fachadas e outros vidros não usam essa marca.
                bool cabine = interno && input.vidro.x < -.5h;
                half molhado = _CostaVidroCeu.w * saturate(.45h + .55h * (cabine ? normalExterna.y : normal.y));
                // O showroom/capa desliga a contribuição da faixa.
                UNITY_BRANCH if (_CostaVidroFaixa.w != 0.0h)
                {
                    half3 faixa = CostaCeuNoReflexo(reflected.y, molhado);
                    half perfil = lerp(.58h, .91h, _VidroFachada) * _CostaVidroFaixa.w;
                    reflexo = lerp(reflexo, faixa, perfil * smoothstep(-.32h, .08h, reflected.y));
                }
                reflexo *= 1.0h - .52h * saturate(_CostaJanelaNoite) * _VidroFachada * (1 - skyWeight);
                UNITY_BRANCH
                if (_CostaReflexoVidro > 0.0h)
                {
                    // A condição é uniforme para o draw. No perfil barato,
                    // a reflexão de céu não precisa de derivadas nem da sonda.
                    float3 dx = ddx(reflected);
                    float3 dy = ddy(reflected);
                    half blurFootprint = min(.38h, sqrt(max(dot(dx, dx), dot(dy, dy))) * .46h);
                    half roughness = saturate(max(.12h, 1.0h - _Smoothness) + blurFootprint + .16h * molhado);
                    half3 ambiente = GlossyEnvironmentReflection(reflected, input.positionWS, roughness, 1,
                        GetNormalizedScreenSpaceUV(input.positionCS));
                    if (all(isfinite(ambiente)))
                    {
                        // Misturar menos da sonda olhando de frente pela cabine.
                        // A opacidade e o recorte da janela ficam intactos.
                        half peso = saturate(_CostaReflexoVidro) *
                            (cabine ? lerp(.46h, .82h, square) : lerp(.80h, 1.0h, skyWeight));
                        reflexo = lerp(reflexo, clamp(ambiente, 0, 2), peso);
                    }
                }
                // Reflexo solar de borda contínua. A luz não invade a vista de
                // dentro do carro e o halo abre antes de sumir sob a chuva.
                // O termo interno é sempre zero, e à noite a intensidade
                // solar pode ser exatamente zero. Nenhum reflexo é removido.
                UNITY_BRANCH if(!interno&&_CostaVidroSol.w!=0.0h)
                {
                    half alinhamento=saturate(dot(reflected,_CostaVidroSol.xyz));
                    half brilho=smoothstep(.955h-.035h*molhado,.999h,alinhamento);
                    half3 contraluz=lerp(half3(1,.55h,.29h),half3(1,.92h,.78h),saturate(_CostaVidroSol.y*2));
                    reflexo+=contraluz*(brilho*brilho*_CostaVidroSol.w*.71h*(1.0h-.64h*input.vidro.w));
                }
                half abrigo = CostaAbrigoDaGaleria(input.positionWS);
                UNITY_BRANCH if (abrigo > 0.0h)
                    reflexo = lerp(reflexo, CostaTetoDaGaleria(reflected), abrigo);
                half reflectivity = saturate(lerp(.13h, .08h, _VidroFachada) +
                    fresnel * lerp(.67h, .77h, _VidroFachada) * _Smoothness);
                // Fachadas têm vidro mais espesso; o para-brisa permanece legível de frente.
                half fachada = saturate(_VidroFachada);
                half percurso = lerp(1.0h, lerp(1.55h, 2.0h, fachada), square);
                half translucidez = saturate(1.0h - _BaseColor.a);
                half absorcao = 1.0h - lerp(translucidez, translucidez * translucidez, percurso - 1.0h);
                half3 tint = lerp(_BaseColor.rgb, _BaseColor.rgb * _BaseColor.rgb, (percurso - 1.0h) * .40h);
                // A camada externa esverdeada aparece só em incidência rasante;
                // nunca prejudicar a leitura da pista na câmera da cabine.
                tint *= lerp(half3(1,1,1), half3(.53h,.91h,.96h), square * (.54h + .26h * molhado));
                half opacidade = min(lerp(.80h, .94h, fachada), absorcao + fresnel * lerp(.47h, .62h, fachada));
                if (input.vidro.x > .5h)
                {
                    half vinco = 1.0h - smoothstep(.03h, .20h, abs(input.vidro.y - .27h));
                    // A borda cerâmica recebe um filete frio em ângulo
                    // rasante, sem clarear a faixa nem alterar os vãos.
                    half3 laminado = lerp(half3(.014h,.052h,.055h), reflexo, .09h + .25h * vinco);
                    half brilhoDoFilete=vinco*fresnel*(interno?0.12h:1.0h);
                    laminado+=half3(.018h,.065h,.074h)*brilhoDoFilete;
                    return half4(MixFog(laminado, input.fog), .82h);
                }
                // A chuva dispersa o reflexo por dentro do vidro. Preserve a
                // leitura da pista em incidência rasante, quando o véu cobre
                // mais o fundo, mas mantenha um reflexo visível da cabine.
                half alfa = interno ? .045h + fresnel * lerp(.12h, .050h, cabine ? molhado : 0.0h) : opacidade;
                half3 corDoVidro = interno ? reflexo : lerp(tint, reflexo, reflectivity);
                #ifndef SHADER_API_MOBILE
                    UNITY_BRANCH if (_CostaApresentacaoMolhada.x > .5 && fachada < .5h &&
                        max(_CostaApresentacaoMolhada.y, _CostaApresentacaoMolhada.w) > .025 &&
                        abs(normalExterna.y) < .95h)
                    {
                        float3 olho = _WorldSpaceCameraPos - input.positionWS;
                        float dist2 = dot(olho, olho);
                        UNITY_BRANCH if (dist2 < 225)
                        {
                            half chuvaLocal = (half)_CostaApresentacaoMolhada.y;
                            UNITY_BRANCH if (_CostaApresentacaoMolhada.w > 0)
                                chuvaLocal = max(chuvaLocal,
                                    (half)(_CostaApresentacaoMolhada.w * CostaFrenteDeAgua(input.positionWS.xz)));
                            half quantidade = chuvaLocal * (1 - smoothstep(64, 225, dist2)) *
                                (1 - smoothstep(.80h, .95h, abs(normalExterna.y)));
                            UNITY_BRANCH if (quantidade > .025h)
                            {
                                half2 gotas = CostaTexturaDaGota(input.vidroLocal, quantidade, sqrt(dist2));
                                // Acabamento sem amostrar o fundo; mantém o para-brisa desobstruído.
                                half3 brilhoDaGota = lerp(half3(.39h,.59h,.68h), half3(.43h,.37h,.30h),
                                    saturate(_CostaJanelaNoite));
                                half ganho = interno ? .46h : 1.0h;
                                corDoVidro = lerp(corDoVidro, brilhoDaGota,
                                    ganho * saturate(gotas.x * .62h + gotas.y * .17h));
                                half margem = max(0.0h, (interno ? .21h : .81h) - alfa);
                                alfa += min(margem, gotas.y * ganho * .11h);
                            }
                        }
                    }
                #endif
                #if !defined(SHADER_API_MOBILE)
                    UNITY_BRANCH if (_VidroFachada < .5h && _CostaOpticaTela.y > .5h && CostaOpticaEstaCamera())
                    {
                        half3 desvio = CostaDesvioVidro(input.positionCS, input.positionWS, normal, view, fresnel);
                        // Apply after fog to avoid fogging the already-rendered background a second time.
                        return half4(max(0, MixFog(corDoVidro, input.fog) + desvio / max(alfa, .12h)), alfa);
                    }
                #endif
                return half4(MixFog(corDoVidro, input.fog), alfa);
            }
            ENDHLSL
        }
    }
}
