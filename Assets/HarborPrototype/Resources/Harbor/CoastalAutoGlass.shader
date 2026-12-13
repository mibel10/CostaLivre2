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
                half4 vidro : TEXCOORD3; // filete e perfis de ambiente para a opção leve
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                float2 p = output.positionWS.xz;
                // Santa Luz: entre duas esquinas o bloco de sacadas encobre o
                // horizonte. Na avenida da Orla predomina o reflexo aberto do mar.
                half praia = smoothstep(33, 63, p.x);
                float ateCruzamento = abs(frac((p.y - 29) / 47 + .5) - .5) * 47;
                half fachadas = smoothstep(4, 13, ateCruzamento) * (1 - praia)
                    * (1 - smoothstep(134, 166, p.y)) * smoothstep(12, 29, p.y);
                half curso = input.laminado.z < 0 ? _CostaJanelas.x : _CostaJanelas.y;
                output.vao = half2(input.positionOS.z, curso * abs(input.laminado.z) * 1.04h - (1.02h - input.laminado.w));
                output.vidro = half4(input.laminado.xy, praia, fachadas) * (1 - saturate(_VidroFachada));
                return output;
            }
            half4 Fragment(Varyings input, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                if (input.vao.y > 0 && input.vao.x > -.545h && input.vao.x < .651h) return 0;
                bool interno = IS_FRONT_VFACE(face, false, true);
                if (interno && _VidroFachada > .5h) discard;
                half3 normal = normalize(input.normalWS) * (interno ? -1.0h : 1.0h);
                half3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half edge = 1.0h - saturate(dot(normal, view));
                half square = edge * edge;
                // Schlick dielectric Fresnel: clear head-on; reflective at grazing angles.
                half fresnel = 0.045h + 0.955h * square * square * edge;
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
                }
                UNITY_BRANCH
                if (_CostaReflexoVidro > 0.0h)
                {
                    // A condição é uniforme para o draw. No perfil barato,
                    // a reflexão de céu não precisa de derivadas nem da sonda.
                    float3 dx = ddx(reflected);
                    float3 dy = ddy(reflected);
                    half blurFootprint = min(.38h, sqrt(max(dot(dx, dx), dot(dy, dy))) * .46h);
                    half roughness = saturate(max(.12h, 1.0h - _Smoothness) + blurFootprint);
                    half3 ambiente = GlossyEnvironmentReflection(reflected, input.positionWS, roughness, 1,
                        GetNormalizedScreenSpaceUV(input.positionCS));
                    if (all(isfinite(ambiente)))
                        reflexo = lerp(reflexo, clamp(ambiente, 0, 2), saturate(_CostaReflexoVidro));
                }
                half reflectivity = saturate(lerp(.13h, .08h, _VidroFachada) +
                    fresnel * lerp(.67h, .77h, _VidroFachada) * _Smoothness);
                // Fachadas têm vidro mais espesso; o para-brisa permanece legível de frente.
                half fachada = saturate(_VidroFachada);
                half percurso = lerp(1.0h, lerp(1.55h, 2.0h, fachada), square);
                half translucidez = saturate(1.0h - _BaseColor.a);
                half absorcao = 1.0h - lerp(translucidez, translucidez * translucidez, percurso - 1.0h);
                half3 tint = lerp(_BaseColor.rgb, _BaseColor.rgb * _BaseColor.rgb, (percurso - 1.0h) * .40h);
                half opacidade = min(lerp(.80h, .94h, fachada), absorcao + fresnel * lerp(.47h, .62h, fachada));
                if (input.vidro.x > .5h)
                {
                    half vinco = 1.0h - smoothstep(.03h, .20h, abs(input.vidro.y - .27h));
                    half3 laminado = lerp(half3(.014h,.052h,.055h), reflexo, .09h + .25h * vinco);
                    return half4(MixFog(laminado, input.fog), .82h);
                }
                if (interno)
                    return half4(MixFog(reflexo, input.fog), .045h + .12h * fresnel);
                return half4(MixFog(lerp(tint, reflexo, reflectivity), input.fog), opacidade);
            }
            ENDHLSL
        }
    }
}
