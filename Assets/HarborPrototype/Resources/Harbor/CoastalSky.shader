Shader "CostaLivre/CoastalSky"
{
    Properties
    {
        _SkyTint ("Zenith", Color) = (0.34, 0.47, 0.66, 1)
        _GroundColor ("Horizon", Color) = (0.56, 0.61, 0.68, 1)
        _Exposure ("Sky radiance", Float) = 1
        _SunSize ("Solar disk", Float) = 0.02
        _CloudCover ("Cloud cover", Float) = 0
        _CostaDerivaDoCeu ("Deriva dos bancos e cirros", Vector) = (0,0,0,0)
        _CostaRotacaoDasEstrelas ("Orientação do firmamento", Vector) = (1,0,0,0)
        _CostaCamadasDoCeu ("Moon, sunset, rain, detail", Vector) = (0, 0, 0, 0)
        _SunDirection ("Sun direction", Vector) = (0, 1, 0, 0)
        _SunRadiance ("Sun radiance", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyTint, _GroundColor, _SunRadiance;
                float4 _SunDirection, _CostaCamadasDoCeu;
                float4 _CostaDerivaDoCeu, _CostaRotacaoDasEstrelas;
                float _Exposure, _SunSize, _CloudCover;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 direction : TEXCOORD0; };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            float Noise(float2 cloudUV)
            {
                float2 cell = floor(cloudUV);
                float2 f = frac(cloudUV);
                f = f * f * (3 - 2 * f);
                float4 x = frac((cell.x + float4(0, 1, 0, 1)) * 0.1031);
                float4 y = frac((cell.y + float4(0, 0, 1, 1)) * 0.1099);
                float4 mixed = x * (y + 31.37) + y * (x + 21.91);
                float4 h = frac((x + y + 2 * mixed) * (y + mixed));
                return lerp(lerp(h.x, h.y, f.x), lerp(h.z, h.w, f.x), f.y);
            }

            // Projeção contínua do hemisfério. O tamanho angular não depende
            // da orientação da câmera. Dissolver estrelas menores que um pixel.
            float2 MapaDasEstrelas(float3 ray)
            {
                float2 eixo=_CostaRotacaoDasEstrelas.xy;
                float2 giro=float2(dot(ray.xz,float2(eixo.x,-eixo.y)),dot(ray.xz,eixo.yx));
                return giro*(108.0/(1.0+max(0.0,ray.y)));
            }
            float Estrelas(float2 mapa,float pixel)
            {
                float2 celula=floor(mapa);
                float3 h = frac(celula.xyx * float3(.1031, .11369, .13787));
                h += dot(h, h.yzx + 19.19);
                h = frac((h.xxy + h.yzz) * h.zyx);
                float2 local = frac(mapa);
                float2 r = local - lerp(float2(.23,.23), float2(.77,.77), h.xy);
                float raio = .056 + .55 * pixel;
                float raio2 = raio * raio;
                // O pé do filtro pode ultrapassar a célula na resolução baixa.
                // Zerar suavemente só essa franja, sem mover ou clarear a estrela.
                float2 doMeio = abs(local - .5);
                float folga = .5 - max(doMeio.x, doMeio.y);
                float distancia2 = max(dot(r,r), raio2 - 1.6 * folga);
                float perfil = 1.0 - smoothstep(0.0, raio2, distancia2);
                return perfil * smoothstep(.928, 1.0, h.z) * (.0031 / raio2);
            }

            float4 Fragment(Varyings input) : SV_Target
            {
                float3 ray = normalize(input.direction);
                float altitude = max(0.0, ray.y);
                float cosSol = dot(ray, _SunDirection.xyz);
                float a = saturate(cosSol);
                float a2 = a*a, a4 = a2*a2, a8 = a4*a4;
                float horizonte = exp2(-altitude * 6.35);
                float luar = _CostaCamadasDoCeu.x;
                float ocaso = _CostaCamadasDoCeu.y;
                float chuva = _CostaCamadasDoCeu.z;
                float detalhe = _CostaCamadasDoCeu.w;
                float camada = min(1.0, detalhe);
                float limpo = 1.0 - _CloudCover;
                float3 faixa = _GroundColor.rgb;
                float3 zenite = _SkyTint.rgb;
                // Faixa clara só a favor do sol; a contraluz é turquesa, não laranja.
                float3 ceu = lerp(zenite, faixa, horizonte) * _Exposure;
                ceu *= lerp(float3(1,1,1), float3(.68,.95,1.07), ocaso * saturate(-cosSol) * limpo);
                float disco = smoothstep(1 - _SunSize * _SunSize * .83, 1 - _SunSize * _SunSize * .42, a);
                float halo = .16 * a8 * a4 + .08 * a4 * horizonte + .27 * a8 * a8 * a8 * a8;
                ceu += _SunRadiance.rgb * (disco * 3.1 + halo * (1.15 + .85 * ocaso));
                UNITY_BRANCH if (luar > .001)
                {
                    float lua = smoothstep(.99898, .99930, -cosSol);
                    UNITY_BRANCH if (lua > 0.0)
                    {
                        // Relevo analítico no próprio disco. Mantém a posição
                        // oposta ao sol e evita uma textura ou luz nova.
                        float3 eixo = -_SunDirection.xyz;
                        float2 ladoBruto=float2(eixo.z,-eixo.x);
                        float lado2=dot(ladoBruto,ladoBruto);
                        // Nos polos do eixo, normalize(0) não pode manchar
                        // a cúpula. A base permanece ortogonal no disco.
                        float2 lado=lado2>1e-8?ladoBruto*rsqrt(max(lado2,1e-8)):float2(1,0);
                        float bordaLateral = dot(ray.xz, lado) * 25.4;
                        float fase = smoothstep(-.68, -.37, bordaLateral);
                        float bordo = saturate((-cosSol - .9988) * 835.0);
                        lua *= (.15 + .85 * fase) * lerp(.69, 1.0, bordo);
                        // Duas áreas suaves de relevo, ancoradas no disco;
                        // só no perfil detalhado e só dentro da lua.
                        UNITY_BRANCH if(camada>0)
                        {
                            float3 eixoVertical=cross(eixo,float3(lado.x,0,lado.y));
                            float2 discoLocal=float2(bordaLateral,dot(ray,eixoVertical)*25.4);
                            float2 marA=discoLocal-float2(.20,.18);
                            float2 marB=discoLocal-float2(-.24,-.16);
                            float sombraA=1.0-smoothstep(.018,.135,dot(marA,marA));
                            float sombraB=1.0-smoothstep(.011,.086,dot(marB,marB));
                            lua*=1.0-camada*(.08*sombraA+.045*sombraB);
                        }
                        // Disco de marfim frio, halo azul: pigmento só no
                        // círculo já calculado, sem amostras/nuvens adicionais.
                        ceu += float3(.27,.14,0.0) * luar * (lua*.75) * (1.0-.9*_CloudCover);
                    }
                    float brilho = exp2(-37.0 * (1.0 + cosSol));
                    float estrelas = 0.0;
                    // Derivada permanece no ramo uniforme, inclusive junto
                    // à borda de altitude. Só a parte sem derivadas pode ser
                    // omitida onde a contribuição já era exatamente zero.
                    UNITY_BRANCH if(camada>0&&limpo!=0)
                    {
                        float2 mapa=MapaDasEstrelas(ray);
                        float pixel=clamp(max(fwidth(mapa.x),fwidth(mapa.y)),.04,.50);
                        float visibilidade=smoothstep(.07,.42,altitude);
                        UNITY_BRANCH if(visibilidade>0)
                            estrelas=Estrelas(mapa,pixel)*visibilidade*limpo*camada;
                    }
                    ceu += float3(.59,.79,1.0) * luar * (lua * .75 + brilho * .061 + estrelas) *
                        (1.0 - .9 * _CloudCover);
                    // Halo urbano noturno suave rente ao horizonte.
                    float cityGlow = exp2(-altitude * 14.0) * (1.0 - 0.55 * chuva);
                    float3 corUrbana = lerp(float3(.09, .18, .28), float3(.24, .11, .18),
                        0.5 + 0.5 * sin(ray.x * 3.2 + ray.z * 2.1));
                    ceu += corUrbana * (luar * cityGlow * 0.34);
                }

                // Duas altitudes e derivas distintas. A base comum evita trocar a
                // posição dos bancos ao mudar de qualidade durante uma perseguição.
                UNITY_BRANCH if (ray.y > .008 && _CloudCover > .01)
                {
                    float2 vento = _CostaDerivaDoCeu.xy;
                    float2 plano = ray.xz * (2.23 / (.19 + altitude));
                    float2 p = plano + vento;
                    float massa = Noise(p);
                    float2 dobra = float2(p.x * 1.84 + p.y * 1.29, p.y * 1.84 - p.x * 1.29);
                    float corpo = .68 * massa + .32 * Noise(dobra);
                    float limite = lerp(.632, .235, _CloudCover);
                    float3 alto = lerp(zenite, faixa, .53) * _Exposure;
                    float3 luz = _SunRadiance.rgb * (.245 + .43 * a8) + float3(.03,.039,.06) * luar;
                    // O véu é desenhado ANTES do banco: não depende da
                    // possibilidade de haver massa de nuvem neste pixel.
                    UNITY_BRANCH if (camada > 0 && limpo != 0)
                    {
                        float2 u = plano * float2(.38,1.57) + _CostaDerivaDoCeu.zw + 6.8;
                        float veus = smoothstep(.51, .81, Noise(u + massa * .22));
                        ceu = lerp(ceu, alto + luz, veus * limpo * smoothstep(.04,.32,altitude) * .34 * camada);
                    }
                    // Noise é uma combinação convexa de valores [0,1].
                    // Mesmo com o maior ruído possível, se a massa não pode
                    // cruzar o limiar, a opacidade seria rigorosamente zero.
                    float maximoCorpo = corpo + .0805 * max(0.0, camada);
                    #if !defined(SHADER_API_MOBILE)
                    maximoCorpo += .0455 * max(0.0, detalhe - 1.0);
                    #endif
                    UNITY_BRANCH if (maximoCorpo + .0002 > limite - .052)
                    {
                    float relevo = 0.0;
                    UNITY_BRANCH if (camada > 0)
                        corpo += (Noise(dobra * 2.31 + massa) - .5) * .161 * camada;
                    #if !defined(SHADER_API_MOBILE)
                    UNITY_BRANCH if (detalhe > 1.0)
                    {
                        float peso = detalhe - 1.0;
                        float2 eixo = _SunDirection.xz * lerp(1.0,-1.0,luar);
                        relevo = clamp((massa - Noise(p + eixo * .18)) * 3.4, -.44, .49) * peso;
                        corpo += (Noise(dobra * 4.96 + corpo * 1.6) - .5) * .091 * peso;
                    }
                    #endif
                    float densidade = smoothstep(limite - .052, limite + .19, corpo);
                    float borda = saturate(1.0 - densidade + relevo);
                    // A massa densa retém a sombra; o contorno devolve luz ao céu.
                    // Reaproveita a densidade já calculada, inclusive em perfis leves.
                    float3 base = lerp(alto, faixa * _Exposure, .54)
                        * (.891 - .18 * densidade - .39 * chuva + .36 * relevo);
                    // Base cinza/fria no temporal, borda quente no ocaso.
                    // Reutiliza a densidade já calculada, inclusive no celular.
                    float chuvaDensa = chuva * saturate(densidade * 1.25 - .23);
                    // Orla prateada nas bordas finas em contraluz clara.
                    // O temporal e o luar apagam o pigmento: nenhuma textura,
                    // amostra ou fonte adicional, só a densidade já calculada.
                    float prata = saturate(4.0 * densidade * (1.0 - densidade)) * a8 *
                        (1.0 - chuva) * (1.0 - .65 * ocaso) * (1.0 - luar);
                    float3 nuvem = base * lerp(float3(1,1,1), float3(.71,.78,.92), chuvaDensa * .56)
                        + luz * (.66 + .88 * borda) + _SunRadiance.rgb * float3(.048,.072,.095) * prata;
                    // Rim dourado/magenta no entardecer reaproveitando densidade e borda já calculadas.
                    float ocasoLimpo = ocaso * (1.0 - chuva * 0.75) * (1.0 - luar);
                    float3 rimOcaso = lerp(float3(.88, .24, .46), float3(1.18, .58, .22), saturate(a8 * 1.4 + borda * 0.35));
                    nuvem = nuvem * lerp(float3(1,1,1), float3(.78, .72, .94), ocasoLimpo * densidade * 0.42)
                        + rimOcaso * (ocasoLimpo * borda * (0.22 + 0.48 * a8));
                    float opacidade = densidade * lerp(.81, .995, _CloudCover);
                    ceu = lerp(ceu, nuvem, opacidade * smoothstep(.008,.125,altitude));
                    }
                }
                return float4(ceu, 1);
            }
            ENDHLSL
        }
    }
}
