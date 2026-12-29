Shader "CostaLivre/JanelaDistante"
{
    Properties
    {
        [NoScaleOffset] _CostaVitrines ("Atlas de vitrines", 2D) = "white" {}
        [NoScaleOffset] _CostaMoradias ("Atlas de moradias", 2D) = "black" {}
        [HideInInspector] _CostaMoradiasDisponiveis ("Moradias carregadas", Float) = 0
        [HideInInspector] _CostaVitrinesDisponiveis ("Atlas carregado", Float) = 0
    }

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

            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; float2 room : TEXCOORD1; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half fog : TEXCOORD2;
                half3 roomLight : TEXCOORD3;
            };
            float _CostaJanelaNoite, _CostaJanelaEconomica, _CostaHoraDasJanelas;

            TEXTURE2D(_CostaVitrines);
            SAMPLER(sampler_CostaVitrines);
            TEXTURE2D(_CostaMoradias); SAMPLER(sampler_CostaMoradias);
            CBUFFER_START(UnityPerMaterial)
                float _CostaVitrinesDisponiveis;
                float _CostaMoradiasDisponiveis;
            CBUFFER_END

            #include "CostaAmbienteSuperficie.hlsl"

            half3 Lamina(half3 antiga, half altura)
            {
                half3 faixa = CostaCeuNoReflexo(altura, _CostaVidroCeu.w);
                return lerp(antiga, faixa, _CostaVidroFaixa.w * smoothstep(-.34h, .06h, altura));
            }

            // Brilho especular direcional do sol/ocaso nos vidros sem texturas extras.
            half3 ReflexoSolarVidro(float3 ray, half night)
            {
                half brilhoSol = saturate((half)dot(-ray, _CostaVidroSol.xyz));
                half s = brilhoSol * brilhoSol;
                s = s * s;
                s = s * s;
                return _CostaVidroFaixa.rgb * (s * s * 0.55h * (1.0h - night) * _CostaVidroFaixa.w);
            }

            Varyings Vert(Attributes i)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(i.positionOS);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.uv = i.uv;
                // UV2 reproduz a mesma escolha por toda a janela, inclusive
                // depois da combinação de malhas. O relógio é o da sessão.
                float agenda = floor(i.room.x * .125);
                float tipo = i.room.x - agenda * 8;
                float abre = 18.15 + agenda * .74 + (tipo < 2 ? .22 : 0);
                float fecha = 22.75 + agenda * 1.2 + (tipo < 2 ? 1.25 : 0);
                float h = _CostaHoraDasJanelas;
                float aceso = smoothstep(abre, abre + .46, h) * (1 - smoothstep(fecha, fecha + .56, h));
                o.roomLight = half3(tipo, i.room.y, tipo >= 6 ? 0 : aceso);
                o.fog = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half4 VitrineAtlas(float2 uv, float coluna, float linha)
            {
                // Células de 128 com 4 texels de margem extrudida. O atlas
                // usa as linhas 1..3 de baixo para cima (UV do Unity).
                float2 atlasUV = (float2(coluna, linha) * 128 + 4.5 + saturate(uv) * 119) * (1.0 / 512);
                return SAMPLE_TEXTURE2D(_CostaVitrines, sampler_CostaVitrines, atlasUV);
            }

            // Um caixilho estreito ocupa uma fração do pixel à distância.
            // A derivada acompanha o eixo perpendicular à borda, inclusive
            // na vista oblíqua do carro, sem novas amostras de textura.
            half CaixilhoDaJanela(float2 uv, float2 pixel, float largura)
            {
                float2 borda = min(uv, 1.0 - uv);
                float2 cobertura = (1 - smoothstep(largura - pixel, largura + pixel, borda)) *
                    saturate((2 * largura) / max(2 * largura, pixel));
                return max(cobertura.x, cobertura.y);
            }

            half3 Vitrine(Varyings i, half night)
            {
                float coluna = clamp(round(i.roomLight.y) - 1, 0, 2);
                float3 ray = SafeNormalize(i.positionWS - _WorldSpaceCameraPos);
                half3 room;
                UNITY_BRANCH if (_CostaJanelaEconomica > .5)
                {
                    // A composição já contém os dois planos. Um sample, sem
                    // buscar cor/profundidade da cena e sem sobreposição.
                    // Parallax barato em uma amostra: o balcão e o fundo
                    // da composição deslizam atrás da esquadria fixa.
                    float2 dir = clamp(ray.xy / max(abs(ray.z), .22), -1.25, 1.25);
                    float2 margem = min(i.uv, 1.0 - i.uv);
                    float2 uvSala = i.uv + clamp(dir * float2(.065,.075), -margem, margem);
                    room = VitrineAtlas(uvSala, coluna, 3).rgb;
                }
                else
                {
                    float2 dir = clamp(ray.xy / max(abs(ray.z), .14), -2.2, 2.2) * float2(.52, .70);
                    float2 limite = lerp(i.uv, 1 - i.uv, step(0, dir)) / max(abs(dir), .001);
                    float t = min(1.0, min(limite.x, limite.y));
                    float2 fundoUV = i.uv + dir * t;
                    half3 fundo = VitrineAtlas(fundoUV, coluna, 1).rgb;
                    half salaVisivel = smoothstep(.88, 1.0, t);
                    half teto = step(limite.y, limite.x) * step(0, dir.y);
                    half3 lateral = lerp(half3(.095,.099,.115), half3(.18,.15,.12), teto);
                    fundo = lerp(lateral, fundo, salaVisivel);
                    float2 pertoUV = i.uv + dir * .31;
                    half4 balcao = VitrineAtlas(pertoUV, coluna, 2);
                    room = lerp(fundo, balcao.rgb, balcao.a * step(.31, t));
                }
                // Luz de vitrine já pintada no atlas; o vidro usa a mesma
                // paleta de reflexos da rua, inclusive no perfil econômico.
                room *= lerp(.57h, 1.24h, night);
                half3 luzLocal = coluna < .5 ? half3(.22h,.12h,.048h) :
                    coluna < 1.5 ? half3(.08h,.18h,.23h) : half3(.23h,.088h,.17h);
                half faixaDeLuz = (half)(smoothstep(.44,.88,i.uv.y) *
                    (1 - smoothstep(.91,1.0,i.uv.y)) * (1 - .38*abs(i.uv.x*2-1)));
                // Teto aceso no anoitecer: mesmo sample da vitrine e nenhum Dynamic Light.
                room += luzLocal * (faixaDeLuz * night);
                half grazing = 1 - saturate(abs(ray.z));
                half3 reflexo = Lamina(lerp(half3(.24,.37,.43),half3(.052,.081,.144),night), ray.y);
                half3 vidro = lerp(room, reflexo, .085h + .54h * grazing * grazing) + ReflexoSolarVidro(ray, night);
                float2 aa = clamp(fwidth(i.uv), .002, .16);
                half moldura = CaixilhoDaJanela(i.uv, aa, .025);
                half travessa = (1 - smoothstep(.008-aa.x,.008+aa.x,abs(i.uv.x-.5))) * saturate(.016 / aa.x);
                return lerp(vidro, half3(.071,.095,.105), max(moldura, travessa));
            }

            half3 Moradia(Varyings i, half night)
            {
                float2 pix = clamp(fwidth(i.uv), .002, .18);
                float2 centro = i.uv * 2 - 1;
                float3 raio = SafeNormalize(i.positionWS - _WorldSpaceCameraPos);
                float2 p = clamp(raio.xy / max(abs(raio.z), .27), -1.5, 1.5);
                // A composição mantém a moldura fixa. Só o desenho do
                // quarto recua alguns texels, em uma única leitura do atlas.
                float recuo = _CostaJanelaEconomica > .5 ? .056 : .105;
                float2 uv = i.uv + p * recuo * saturate(1 - abs(centro));
                float tipo = round(i.roomLight.x);
                float2 celular = float2(tipo - floor(tipo * .25) * 4, floor(tipo * .25));
                half4 quadro = SAMPLE_TEXTURE2D(_CostaMoradias, sampler_CostaMoradias,
                    (celular * 64 + 4.5 + saturate(uv) * 55) * float2(1.0/256.0, 1.0/128.0));
                half3 sombra = quadro.rgb * lerp(.68h, .16h, night);
                half3 luz = quadro.rgb * (quadro.a * i.roomLight.z * night * 1.05h);
                half3 reflexo = Lamina(lerp(half3(.23h,.37h,.42h), half3(.038h,.062h,.116h), night), raio.y);
                half lado = 1 - abs(raio.z);
                half3 vidro = lerp(sombra + luz, reflexo, .08h + .53h * lado * lado) + ReflexoSolarVidro(raio, night);
                half caixilho = CaixilhoDaJanela(i.uv, pix, .0115);
                half meio = (1 - smoothstep(.009 - pix.x, .009 + pix.x, abs(i.uv.x - .5))) *
                    saturate(.024 / max(.024,pix.x));
                return lerp(vidro, half3(.066h,.088h,.104h), max(caixilho, meio));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // x = célula residencial; y = tipo de vitrine; z = iluminação agendada.
                // Sombreamento opaco: a transmissão é na sala virtual, não na parede atrás dela.
                half night = saturate(_CostaJanelaNoite);
                UNITY_BRANCH if (i.roomLight.y > .5 && _CostaVitrinesDisponiveis > .5)
                    return half4(MixFog(Vitrine(i, night), i.fog), 1);
                UNITY_BRANCH if (i.roomLight.y < .5 && _CostaMoradiasDisponiveis > .5)
                    return half4(MixFog(Moradia(i, night), i.fog), 1);
                half shop = step(.5, i.roomLight.y);
                half lights = saturate(i.roomLight.z + shop);
                half3 lamp = lerp(half3(1,1,1),half3(1.07,1.57,2.35),shop);
                half darkness = lerp(.095h, 1.0h, lights);
                // Uniforme no draw: mantém esquadria e luz da fachada sem
                // calcular um cômodo virtual inteiro nos perfis leves.
                UNITY_BRANCH if (_CostaJanelaEconomica > 0.5)
                {
                    float2 largura = min(.18, max(fwidth(i.uv), .002));
                    float borda = min(min(i.uv.x, i.uv.y), min(1 - i.uv.x, 1 - i.uv.y));
                    float aa = max(largura.x, largura.y);
                    half moldura = 1 - smoothstep(.028 - aa, .028 + aa, borda);
                    half divisao = 1 - smoothstep(0, .024 + largura.x, abs(i.uv.x - .5));
                    float3 vista = SafeNormalize(_WorldSpaceCameraPos - i.positionWS);
                    float2 deslocamento = clamp(-vista.xy / max(.24, abs(vista.z)), -1.25, 1.25);
                    float2 quarto = i.uv + deslocamento * float2(.085,.095);
                    half parede = smoothstep(.022,.11,min(min(quarto.x,quarto.y),min(1-quarto.x,1-quarto.y)));
                    half cortina = smoothstep(.03,.10,min(quarto.x,1-quarto.x));
                    half3 fundoDia = lerp(half3(.11, .17, .20), half3(.22, .31, .35), saturate(quarto.y));
                    half3 fundoNoite = lerp(half3(.25, .145, .095), half3(.43, .30, .18), saturate(quarto.y));
                    half3 vidro = lerp(fundoDia, fundoNoite * lamp * darkness, night);
                    vidro *= (.58h + .42h * parede) * (.76h + .24h * cortina);
                    half bordasVidro = 1 - saturate(abs(vista.z));
                    vidro = lerp(vidro, Lamina(lerp(half3(.33,.46,.52),half3(.038,.064,.112),night), -vista.y),
                        .065h + .36h * bordasVidro * bordasVidro);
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
                half3 room = lerp(day, warm * lamp * darkness * lerp(.56, 1, downlight), night);
                room *= (1 - furniture * .65 - hanging * .28);
                float2 tecido = lerp(i.uv, at, .57);
                float tecidoAA = max(.008, fwidth(tecido.x));
                half cortina = (1.0h - smoothstep(.13 - tecidoAA, .13 + tecidoAA,
                    min(tecido.x, 1.0 - tecido.x))) * back;
                half dobra = .84h + .16h * cos(tecido.x * 73.0) * (1.0h - smoothstep(.013h, .075h, tecidoAA));
                half3 linho = lerp(half3(.245h, .263h, .250h), half3(.49h, .37h, .25h), saturate(_CostaJanelaNoite));
                room = lerp(room, linho * dobra * lerp(1.0h, darkness, night), cortina * .82h * (1 - shop));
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
                reflection = Lamina(reflection, ray.y);
                // Faces -Z: mesma direção de reflexo das vidraças próximas,
                // sem textura translúcida ou sobreposição extra à distância.
                half alinhamento = saturate(dot(half3(ray.xy, -ray.z), _CostaVidroSol.xyz));
                half brilho = smoothstep(.945h - .02h * _CostaVidroCeu.w, .998h, alinhamento);
                reflection += half3(1,.74h,.52h) * (.42h * brilho * brilho * _CostaVidroSol.w);
                half grazing = 1.0h - facing;
                half3 glass = lerp(room, reflection, .065h + .47h * grazing * grazing);
                half3 color = lerp(glass, half3(.085, .122, .144), max(frame, middleBar));
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
