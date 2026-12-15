Shader "Hidden/CostaLivre/CoastalHeat"
{
    Properties { _Calor ("Intensidade", Range(0, 1)) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-4" "RenderType"="Transparent" }
        Pass
        {
            Name "Mirage"
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest LEqual ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "CostaOpticaTela.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Calor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float profundidade : TEXCOORD1;
            };
            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 world = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(world);
                output.profundidade = -TransformWorldToView(world).z;
                output.uv = input.uv;
                return output;
            }
            half4 Fragment(Varyings input) : SV_Target
            {
                // Somente a câmera de jogo autorizada pelo orçamento entrega as cópias.
                UNITY_BRANCH if (_CostaOpticaTela.z < .5h || _Calor < .01h || !CostaOpticaEstaCamera()) return 0;
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 area = input.uv * 2 - 1;
                float peso = 1 - smoothstep(.12, .99, dot(area, area));
                if (peso < .004) return 0;
                float cena;
                if (!CostaProfundidadeOpaca(uv, cena) || cena < input.profundidade + .04)
                    return 0;
                float distorcao = sin(input.uv.y * 28 - _Time.y * 7 + sin(input.uv.x * 13))
                    * cos(input.uv.x * 17 + _Time.y * 3.4);
                float2 deslocado = uv + float2(distorcao, .45 * cos(input.uv.y * 34 - _Time.y * 8))
                    * (1.65 * peso * _Calor) / _ScaledScreenParams.xy;
                float teste;
                if (any(deslocado <= .001) || any(deslocado >= .999) ||
                    !CostaProfundidadeOpaca(deslocado, teste) || teste < input.profundidade + .04)
                    return 0;
                half3 cenaRefratada = SampleSceneColor(deslocado);
                return half4(cenaRefratada, (half)(peso * _Calor * .58));
            }
            ENDHLSL
        }
    }
}
