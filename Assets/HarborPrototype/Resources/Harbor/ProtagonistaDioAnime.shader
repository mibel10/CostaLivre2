Shader "CostaLivre/ProtagonistaDioAnime"
{
    Properties
    {
        [MainColor]_BaseColor("Tint", Color) = (1,1,1,1)
        [MainTexture]_BaseMap("Base Map", 2D) = "white" {}
        _Cutoff("Cutoff", Range(0,1)) = .5
        [Enum(UnityEngine.Rendering.CullMode)]_Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Name "DioForward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _BaseMap_ST;
                half _Cutoff;
                half _Cull;
            CBUFFER_END

            #if !defined(SHADER_API_MOBILE)
                half _CostaTransmissaoDaPele;
            #endif

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                half4 color : COLOR;
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 albedoPele : COLOR;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = pos.positionCS;
                output.positionWS = pos.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.shadowCoord = GetShadowCoord(pos);
                output.fog = ComputeFogFactor(pos.positionCS.z);
                half mascara = input.color.a < .80h ? saturate(input.color.a * (1.0h / .78h)) : 0.0h;
                output.albedoPele = half4(input.color.rgb * _BaseColor.rgb, mascara);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 n = normalize(input.normalWS);
                #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                #else
                    Light sun = GetMainLight(input.shadowCoord);
                #endif
                half f = saturate(dot(n, sun.direction)) * sun.shadowAttenuation;
                half3 toon = lerp(half3(.60h, .52h, .66h), half3(.86h, .75h, .76h), smoothstep(.14h, .25h, f));
                toon = lerp(toon, half3(1.11h, 1.02h, .88h), smoothstep(.51h, .61h, f));
                half3 amb = saturate(SampleSH(n));
                half energy = saturate(dot(sun.color, half3(.25h, .60h, .15h)));
                half3 lightColor = lerp(half3(.29h, .33h, .46h) + amb * .64h, toon, energy);
                half3 color = input.albedoPele.rgb * lightColor;
                #if !defined(SHADER_API_MOBILE)
                    UNITY_BRANCH if (_CostaTransmissaoDaPele > 0.0h && input.albedoPele.a > 0.001h)
                    {
                        // Aproximação de transmissão fina: a fonte atrás da
                        // face atravessa a máscara, sem vidro/alpha ou segundo passe.
                        half3 vista = GetWorldSpaceNormalizeViewDir(input.positionWS);
                        half contra = saturate(-dot(sun.direction, vista));
                        half reverso = saturate(-dot(sun.direction, n) * 1.5h);
                        half passagem = contra * contra * reverso * input.albedoPele.a *
                            saturate(sun.distanceAttenuation * sun.shadowAttenuation * energy);
                        color += input.albedoPele.rgb * half3(1.0h, .39h, .18h) *
                            (passagem * _CostaTransmissaoDaPele);
                    }
                #endif
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    FallBack Off
}
