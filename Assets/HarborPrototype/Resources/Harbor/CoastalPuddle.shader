Shader "CostaLivre/CoastalPuddle"
{
    Properties
    {
        _Molhado ("Umidade", Range(0, 1)) = 0
        _Chuva ("Chuva", Range(0, 1)) = 0
        _Detalhe ("Ondulações", Range(0, 1)) = 0
        _Noite ("Luzes da rua", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-8" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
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
                half _Molhado;
                half _Chuva;
                half _Detalhe;
                half _Noite;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 placa : COLOR; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
                half4 placa : TEXCOORD3;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                output.placa = input.placa;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            // Impactos em coordenadas da rua: poças vizinhas não repetem o
            // mesmo desenho. O envelope morre antes da fronteira da célula.
            float2 Onda(float2 pos, float tempo)
            {
                float2 celula = floor(pos);
                float3 h = frac(celula.xyx * float3(.1031, .11369, .13787));
                h += dot(h, h.yzx + 19.19);
                h = frac((h.xxy + h.yzz) * h.zyx);
                float2 d = frac(pos) - (.36 + h.xy * .28);
                float fase = frac(tempo + h.z);
                float r = length(d);
                // Frente e vale da mesma onda: a normal inclina nos dois sentidos
                // em vez de simplesmente mexer o reflexo para fora em todo o anel.
                float diferenca = (r - fase * .27) * 20;
                float crista = saturate(1 - diferenca * diferenca);
                float vida = smoothstep(.025, .16, fase) * (1 - smoothstep(.49, .98, fase));
                float declive = -diferenca * crista * crista * vida * 3;
                return d * (declive / max(r, .025));
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 oval = input.uv * 2.0 - 1.0;
                float borda = dot(oval, oval) + sin(oval.x * 19.0 + oval.y * 9.0) * 0.055
                    + sin(oval.y * 23.0 - oval.x * 6.0) * 0.035;
                half frenteDeAgua = 0.0h;
                UNITY_BRANCH if (max(_CostaAguaRegional.x, _CostaAguaRegional.y) > 0.0h)
                    frenteDeAgua = CostaFrenteDeAgua(input.positionWS.xz);
                half molhado = max(_Molhado, frenteDeAgua * _CostaAguaRegional.x);
                half chuva = max(_Chuva, frenteDeAgua * _CostaAguaRegional.y);
                half mascara = (half)(1.0h - smoothstep(0.46h + molhado * 0.24h, 0.68h + molhado * 0.27h, borda));
                // As derivadas precisam de um quad completo; calculá-las antes
                // da saída não uniforme, somente no modo com ondulações.
                float2 p = input.positionWS.xz * 1.55;
                float nitidez = 0;
                UNITY_BRANCH if (_Detalhe > 0.5h && max(_Chuva, _CostaAguaRegional.y) > 0.1h)
                {
                    float2 passo = fwidth(p);
                    nitidez = 1 - smoothstep(.026, .105, max(passo.x, passo.y));
                }
                // A margem absorve água no asfalto antes de virar lâmina.
                // Só o núcleo usa onda, sonda ou SSR; não estender a máscara
                // física dos pneus e não acender uma quina do quad.
                UNITY_BRANCH if (molhado == 0.0h)
                    return half4(0, 0, 0, 0);
                half halo = (1 - smoothstep(.68h + molhado * .27h, .84h + molhado * .29h, borda))
                    * smoothstep(.06h, .35h, molhado) * (1 - mascara)
                    * (1 - smoothstep(.82, 1.0, max(abs(oval.x), abs(oval.y))));
                half alfaHalo = halo * .24h;
                half3 margem = lerp(half3(.055h,.06h,.067h), half3(.026h,.029h,.04h), saturate(_Noite));
                UNITY_BRANCH if (mascara == 0.0h)
                    return alfaHalo > 0 ? half4(MixFog(margem, input.fog), alfaHalo) : half4(0,0,0,0);
                half3 normal = half3(0, 1, 0);
                UNITY_BRANCH if (nitidez > 0 && chuva > .1h)
                {
                    float2 onda = Onda(p, _Time.y * 1.74);
                    #if !defined(SHADER_API_MOBILE)
                        onda += .66 * Onda(p * 1.27 + .43, _Time.y * 2.16);
                    #endif
                    onda *= .080 * nitidez * chuva;
                    normal = normalize(half3(onda.x, 1, onda.y));
                }
                half3 vista = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half angulo = (half)(1.0h - saturate(dot(normal, vista)));
                half fresnel = angulo * angulo;
                half3 direcao = reflect(-vista, normal);
                half aspereza = CostaAsperezaDaPoca(molhado, chuva, (half)nitidez * chuva);
                half3 ceu = CostaCeuNoReflexo(direcao.y, aspereza);
                half3 reflexo = GlossyEnvironmentReflection(direcao, input.positionWS,
                    aspereza, 1.0h, GetNormalizedScreenSpaceUV(input.positionCS));
                if (!all(isfinite(reflexo))) reflexo = lerp(half3(.12h,.17h,.21h), ceu, _CostaVidroFaixa.w);
                else reflexo = lerp(reflexo, ceu, .34h * _CostaVidroFaixa.w * aspereza);
                #if !defined(SHADER_API_MOBILE)
                    half aguaVisivel = mascara * molhado;
                    UNITY_BRANCH if (_CostaOpticaTela.x > .5h && CostaOpticaEstaCamera() &&
                        aguaVisivel > .14h && fresnel > .035h && direcao.y > .015h)
                    {
                        half3 corVisivel;
                        half peso;
                        CostaLerPisoMeia(input.positionCS, corVisivel, peso);
                        UNITY_BRANCH if (peso > 0.0h)
                        {
                            // As ondulações permanecem suaves sobre o reflexo
                            // plano. Nas bordas, ângulo e máscara voltam à sonda.
                            half margemDaOnda = (half)(.09 * nitidez * chuva);
                            half transicao = smoothstep(.14h, .24h, aguaVisivel) *
                                smoothstep(.035h, .090h, fresnel) *
                                smoothstep(.015h, .065h + margemDaOnda, direcao.y);
                            reflexo = lerp(reflexo, corVisivel, peso * .91h * transicao);
                        }
                    }
                #endif
                reflexo = lerp(reflexo, CostaTetoDaGaleria(direcao), CostaAbrigoDaGaleria(input.positionWS));
                // Reflexo planar real da rua molhada (High/Ultra quando molhado; SSR nos demais).
                #if !defined(SHADER_API_MOBILE)
                    UNITY_BRANCH if (_CostaPlanarRoadWeight > 0.01h)
                    {
                        float2 planarUV = saturate(GetNormalizedScreenSpaceUV(input.positionCS) + normal.xz * 0.045);
                        half3 planar = SAMPLE_TEXTURE2D_LOD(_CostaPlanarRoadTex, sampler_CostaPlanarRoadTex, planarUV, 0).rgb;
                        if (all(isfinite(planar)))
                            reflexo = lerp(reflexo, planar, saturate((half)_CostaPlanarRoadWeight) * (0.48h + 0.44h * fresnel));
                    }
                #endif
                half3 agua = (half3)lerp(half3(0.035h, 0.047h, 0.053h), reflexo, 0.38h + fresnel * 0.58h);
                #ifndef SHADER_API_MOBILE
                    UNITY_BRANCH if (_CostaApresentacaoMolhada.x > .5)
                    {
                        float3 olho = _WorldSpaceCameraPos - input.positionWS;
                        half detalhe = (half)(1 - smoothstep(100, 400, dot(olho, olho)));
                        half2 fundo = CostaTexturaDaPoca(input.positionWS.xz, detalhe);
                        // Pequenas variações de sedimento aparecem no raso sem mudar a
                        // máscara compartilhada com SSR nem a área usada pelos pneus.
                        half raso = 1 - (mascara * .76h);
                        agua *= 1 + (fundo.x * .42h + fundo.y * .21h) * (1 - fresnel) * raso;
                        agua += half3(.04h,.028h,.011h) * max(0, fundo.x) * (1 - fresnel) * raso;
                    }
                #endif
                // As placas da Linha 02 e da coleta olham para o sul. Fazer
                // o filete aparecer na direção de reflexão, não como tinta
                // fixa no chão. A chuva já distorce a normal no perfil alto.
                UNITY_BRANCH if (input.placa.a > .5h)
                {
                    half frente = saturate(direcao.z * 1.65h - .38h);
                    half eixo = (half)oval.x + .35h * direcao.x + .14h * (half)oval.y;
                    half filete = saturate(1.0h - eixo * eixo * 3.1h);
                    half energia = (.16h + .84h * _Noite) * (.21h + .79h * fresnel);
                    agua += input.placa.rgb * (energia * frente * (.20h + .80h * filete * filete));
                }
                UNITY_BRANCH if (_Noite > 0.0h)
                {
                    float2 poste = float2(62.0, 35.0 + round((input.positionWS.z - 35.0) / 24.0) * 24.0);
                    float2 distPoste = abs(poste - input.positionWS.xz);
                    half brilho = (half)((1.0h - smoothstep(0.3h, 5.5h, distPoste.x)) *
                        (1.0h - smoothstep(0.6h, 8.0h, distPoste.y)));
                    agua += (half3)(half3(0.64h, 0.40h, 0.16h) * brilho * _Noite * (0.4h + 0.6h * fresnel));
                }
                half alfaAgua = mascara * molhado * (0.44h + fresnel * 0.49h);
                half alfa = alfaAgua + alfaHalo;
                half3 cor = lerp(margem, agua, alfaAgua / max(.001h, alfa));
                return half4(MixFog(cor, input.fog), alfa);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Poças SSR meia resolução"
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
                half _Molhado;
                half _Chuva;
                half _Detalhe;
                half _Noite;
            CBUFFER_END
            struct Entrada { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct Saida { float4 tela : SV_POSITION; float3 mundo : TEXCOORD0; float2 uv : TEXCOORD1; };
            Saida CostaVert(Entrada v)
            {
                Saida s;
                s.mundo = TransformObjectToWorld(v.pos.xyz);
                s.tela = TransformWorldToHClip(s.mundo);
                s.uv = v.uv;
                return s;
            }
            half4 CostaFrag(Saida i) : SV_Target
            {
                float2 oval = i.uv * 2.0 - 1.0;
                float borda = dot(oval, oval) + sin(oval.x * 19.0 + oval.y * 9.0) * 0.055
                    + sin(oval.y * 23.0 - oval.x * 6.0) * 0.035;
                half molhado = _Molhado;
                UNITY_BRANCH if (_CostaAguaRegional.x > 0.0h)
                    molhado = max(molhado, _CostaAguaRegional.x * CostaFrenteDeAgua(i.mundo.xz));
                half mascara = (half)(1.0h - smoothstep(0.46h + molhado * 0.24h, 0.68h + molhado * 0.27h, borda));
                half angulo = 1.0h - saturate(GetWorldSpaceNormalizeViewDir(i.mundo).y);
                return CostaTracarPisoMeia(i.tela,i.mundo,mascara * molhado,angulo * angulo);
            }
            ENDHLSL
        }
    }
}
