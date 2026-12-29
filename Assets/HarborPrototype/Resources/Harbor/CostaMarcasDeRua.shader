Shader "CostaLivre/MarcasDeRua"
{
    Properties { _ChuvaNaRua("Saturação da rua", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-30" }
        Pass
        {
            ZWrite Off Cull Back
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "CostaOpticaTela.hlsl"
            #include "CostaSsrMeia.hlsl"
            #include "CostaAmbienteSuperficie.hlsl"
            #include "CostaAguaDetalhes.hlsl"
            TEXTURE2D(_CostaPlanarRoadTex);
            SAMPLER(sampler_CostaPlanarRoadTex);
            float _CostaPlanarRoadWeight;
            CBUFFER_START(UnityPerMaterial)
                float _ChuvaNaRua;
            CBUFFER_END
            float _CostaJanelaNoite;
            struct Entrada { float3 pos : POSITION; float2 uv : TEXCOORD0; float2 tipo : TEXCOORD1; };
            struct Saida
            {
                float4 pos : SV_POSITION;
                float3 uvTipo : TEXCOORD0;
                half3 fatores : TEXCOORD1;
                float3 mundo : TEXCOORD2;
            };
            Saida Vert(Entrada v)
            {
                Saida o;
                VertexPositionInputs p = GetVertexPositionInputs(v.pos);
                o.pos = p.positionCS;
                o.mundo = p.positionWS;
                o.uvTipo = float3(v.uv * 2 - 1, v.tipo.x);
                float3 olho = _WorldSpaceCameraPos - p.positionWS;
                half distancia = length(olho);
                o.fatores = half3(ComputeFogFactor(p.positionCS.z),
                    saturate(1 - abs(olho.y) / max(.02, distancia)), 1 - smoothstep(29,60,distancia));
                return o;
            }
            half4 Frag(Saida i) : SV_Target
            {
                // O pass usa SrcAlpha/OneMinusSrcAlpha e não escreve depth:
                // fora do fade a contribuição dos quatro canais é zero.
                UNITY_BRANCH if (i.fatores.z <= 0.0h) return half4(0,0,0,0);
                float2 p = i.uvTipo.xy;
                float tipo = i.uvTipo.z;
                float2 a = abs(p);
                half n = saturate(_CostaJanelaNoite);
                half4 marca;
                if (tipo < .5)
                {
                    float2 q = p * p;
                    marca = half4(.012,.012,.018, .57 * (1 - smoothstep(.06,.95,dot(q,q))));
                }
                else if (tipo < 1.5)
                {
                    // Uma máscara por depressão: a frente de água cresce das bordas baixas.
                    half filme = _ChuvaNaRua;
                    UNITY_BRANCH if (_CostaAguaRegional.x > 0.0h)
                        filme = max(filme, _CostaAguaRegional.x * CostaFrenteDeAgua(i.mundo.xz));
                    // Abaixo da margem do halo, chuva e halo eram zero.
                    UNITY_BRANCH if (filme <= .045) return half4(0,0,0,0);
                    half chuva = smoothstep(.24,.95,filme);
                    float r = dot(p,p) + .106 * sin(p.y * 11 + p.x * 6) + .074 * sin(p.x * 17 - p.y * 4);
                    half area = 1 - smoothstep(.63 * chuva, .08 + .73 * chuva, r);
                    // A margem porosa retém um halo escuro sem mudar a
                    // meia-borda da água usada pela física dos respingos.
                    half halo = (1 - smoothstep(.24 + .62 * chuva, .38 + .64 * chuva, r)) *
                        smoothstep(.045, .27, filme) * (1 - area) *
                        (1 - smoothstep(.82, 1.0, max(a.x, a.y)));
                    half alfaAgua = area * chuva * .74;
                    half alfaHalo = halo * .30;
                    // Nos intervalos secos entre manchas não há reflexão a
                    // compor, nem amostra de sonda/atlas a fazer.
                    UNITY_BRANCH if (alfaAgua + alfaHalo <= 0.0h) return half4(0,0,0,0);
                    half reflexo = i.fatores.y * i.fatores.y;
                    half3 agua = lerp(half3(.045,.064,.071),half3(.42,.54,.65),reflexo);
                    agua = lerp(agua,half3(.047,.069,.10),n);
                    // O ângulo de reflexão no chão tem a mesma componente
                    // vertical que a vista. Sem amostra nova no decalque.
                    half3 ceu = CostaCeuNoReflexo(1.0h - i.fatores.y, chuva);
                    agua = lerp(agua, ceu, _CostaVidroFaixa.w * (.14h + .49h * reflexo));
                    #if !defined(SHADER_API_MOBILE)
                        half aguaVisivel = area * chuva;
                        UNITY_BRANCH if (_CostaOpticaTela.x > .5h && CostaOpticaEstaCamera() &&
                            aguaVisivel > .22h && reflexo > .035h)
                        {
                            float3 olho = _WorldSpaceCameraPos - i.mundo;
                            float d = length(olho);
                            UNITY_BRANCH if (d > .12 && d < 36)
                            {
                                float3 direcao = reflect(-olho / d,float3(0,1,0));
                                float2 tela = GetNormalizedScreenSpaceUV(i.pos);
                                half3 sonda = GlossyEnvironmentReflection(direcao,i.mundo,
                                    lerp(.32h,.12h,chuva),1.0h,tela);
                                if (all(isfinite(sonda))) agua = lerp(agua,sonda,.41h * reflexo);
                                half3 cor;
                                half peso;
                                CostaLerPisoMeia(i.pos,cor,peso);
                                UNITY_BRANCH if (peso > 0.0h)
                                {
                                    half transicao = smoothstep(.22h, .32h, aguaVisivel) *
                                        smoothstep(.035h, .090h, reflexo);
                                    agua = lerp(agua,cor,peso * reflexo * .88h * transicao);
                                }
                            }
                        }
                    #endif
                    // Reflexo planar inteligente no asfalto molhado (High/Ultra quando chove/molhado).
                    #if !defined(SHADER_API_MOBILE)
                        UNITY_BRANCH if (_CostaPlanarRoadWeight > 0.01h && area * chuva > 0.10h)
                        {
                            float2 planarUV = saturate(GetNormalizedScreenSpaceUV(i.pos) +
                                float2(sin(i.mundo.x * 3.1 + _Time.y) * 0.004, 0));
                            half3 planar = SAMPLE_TEXTURE2D_LOD(_CostaPlanarRoadTex, sampler_CostaPlanarRoadTex, planarUV, 0).rgb;
                            if (all(isfinite(planar)))
                                agua = lerp(agua, planar, saturate((half)_CostaPlanarRoadWeight) * reflexo * 0.65h *
                                    smoothstep(0.10h, 0.35h, area * chuva));
                        }
                    #endif
                    // Reflexo analítico sutil de neons noturnos nas poças (PC, Xbox e Android).
                    UNITY_BRANCH if (n > 0.05h && area * chuva > 0.05h)
                    {
                        float ondaNeon = sin(i.mundo.x * 0.23 + i.mundo.z * 0.17);
                        half3 corNeon = ondaNeon > 0.33
                            ? half3(.10h, .72h, .88h)
                            : ondaNeon < -0.33 ? half3(.88h, .18h, .58h) : half3(.92h, .46h, .14h);
                        half pulsoPoca = (half)(0.55 + 0.45 * sin(i.mundo.x * 2.1 - i.mundo.z * 1.9 + _Time.y * 1.4));
                        agua += corNeon * (n * reflexo * area * chuva * pulsoPoca * 0.26h);
                    }
                    agua = lerp(agua, CostaTetoDaGaleria(half3(0,1,0)), CostaAbrigoDaGaleria(i.mundo));
                    #ifndef SHADER_API_MOBILE
                        UNITY_BRANCH if (_CostaApresentacaoMolhada.x > .5 && area * chuva > .015h)
                        {
                            float3 olhoPoca = _WorldSpaceCameraPos - i.mundo;
                            float detalhe = 1 - smoothstep(100, 400, dot(olhoPoca, olhoPoca));
                            half2 fundo = CostaTexturaDaPoca(i.mundo.xz, detalhe);
                            agua *= 1 + (fundo.x * .35h + fundo.y * .18h) * (1 - reflexo);
                        }
                    #endif

                    marca = half4(lerp(half3(.057,.059,.064), agua,
                        alfaAgua / max(.001h, alfaAgua + alfaHalo)), alfaAgua + alfaHalo);
                }
                else if (tipo < 2.5)
                {
                    float borda = max(a.x,a.y) + .039 * sin(p.x * 31 + p.y * 22) + .03 * sin(p.y * 17);
                    half grao = smoothstep(.74,.86,borda);
                    // A emenda seca mostra o agregado na borda; quando a pista
                    // molha o contraste diminui. Mesma máscara e mesma malha.
                    half detalhe = grao * (1.0h - .62h * saturate(_ChuvaNaRua)) * (1.0h - .65h * n);
                    half3 remendo = half3(.018h,.019h,.025h) + half3(.035h,.031h,.025h) * detalhe;
                    marca = half4(remendo, (.32 + .17 * grao) * (1 - smoothstep(.86,.99,borda)));
                }
                else if (tipo < 3.5)
                {
                    // Duas trilhas de pneu na curva; sem malha por segmento.
                    float linha = abs(abs(p.x - .56 * (p.y * p.y - .5)) - .39);
                    marca = half4(.011,.014,.018,.42 * (1 - smoothstep(.025,.072,linha)) * (1 - smoothstep(.5,.97,a.y)));
                }
                else
                {
                    float gasto = .42 + .17 * sin(22*p.y + sin(13*p.x)) + .09 * sin(32*p.x - 8*p.y);
                    marca = half4(lerp(half3(.75,.71,.58),half3(.2,.19,.16),n),
                        gasto * (1 - smoothstep(.86,1,max(a.x,a.y))));
                }
                return half4(MixFog(marca.rgb, i.fatores.x),marca.a * i.fatores.z);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Asfalto SSR meia resolução"
            Tags { "LightMode"="CostaSsrPiso" }
            ZWrite Off ZTest Always Cull Back
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma only_renderers d3d11 metal vulkan glcore
            #pragma vertex CostaVert
            #pragma fragment CostaFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CostaOpticaTela.hlsl"
            #include "CostaAmbienteSuperficie.hlsl"
            #include "CostaSsrMeia.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _ChuvaNaRua;
            CBUFFER_END
            struct Entrada { float3 pos : POSITION; float2 uv : TEXCOORD0; float2 tipo : TEXCOORD1; };
            struct Saida
            {
                float4 tela : SV_POSITION;
                float3 mundo : TEXCOORD0;
                float2 uv : TEXCOORD1;
                nointerpolation float tipo : TEXCOORD2;
            };
            Saida CostaVert(Entrada v)
            {
                Saida s;
                s.mundo = TransformObjectToWorld(v.pos);
                s.tela = TransformWorldToHClip(s.mundo);
                s.uv = v.uv * 2.0 - 1.0;
                s.tipo = v.tipo.x;
                return s;
            }
            half4 CostaFrag(Saida i) : SV_Target
            {
                // Células molhadas apenas. Sombras, marcas de pneu e tinta
                // pertencem à mesma malha, mas nunca emitem SSR.
                clip(i.tipo - .5);
                clip(1.499 - i.tipo);
                half filme = _ChuvaNaRua;
                UNITY_BRANCH if (_CostaAguaRegional.x > 0.0h)
                    filme = max(filme, _CostaAguaRegional.x * CostaFrenteDeAgua(i.mundo.xz));
                half chuva = smoothstep(.24,.95,filme);
                float2 p = i.uv;
                float r = dot(p,p) + .106 * sin(p.y * 11 + p.x * 6) + .074 * sin(p.x * 17 - p.y * 4);
                half area = 1 - smoothstep(.63 * chuva, .08 + .73 * chuva, r);
                half angulo = 1.0h - saturate(GetWorldSpaceNormalizeViewDir(i.mundo).y);
                return CostaTracarPisoMeia(i.tela,i.mundo,area * chuva,angulo * angulo);
            }
            ENDHLSL
        }
    }
}
