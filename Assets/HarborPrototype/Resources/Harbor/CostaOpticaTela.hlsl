#ifndef COSTA_OPTICA_TELA_INCLUDED
#define COSTA_OPTICA_TELA_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

half4 _CostaOpticaTela; // x: SSR de poças, y: vidros, z: miragem, w: água
float4 _CostaOpticaVista;

bool CostaOpticaEstaCamera()
{
    // A guarda também cobre capturas internas de sonda sem eventos próprios.
    float3 erro = _WorldSpaceCameraPos - _CostaOpticaVista.xyz;
    return dot(erro, erro) < .0004;
}

bool CostaProfundidadeOpaca(float2 uv, out float profundidade)
{
    float bruto = SampleSceneDepth(uv);
    profundidade = LinearEyeDepth(bruto, _ZBufferParams);
    #if UNITY_REVERSED_Z
        return bruto > .000001 && isfinite(profundidade);
    #else
        return bruto < .999999 && isfinite(profundidade);
    #endif
}

float CostaMargemOptica(float2 uv)
{
    float2 lados = min(uv, 1 - uv);
    return min(lados.x, lados.y);
}

bool CostaProjetaOptica(float3 mundo, out float2 uv, out float profundidade)
{
    float4 clip = TransformWorldToHClip(mundo);
    profundidade = clip.w; // Câmera perspectiva, ortográfica desativada em CostaOpticaTela.
    uv = clip.xy * (.5 / max(clip.w, .001));
    #if UNITY_UV_STARTS_AT_TOP
        uv.y = -uv.y; // O mesmo sinal da conversão de rasterizador a SV_POSITION.
    #endif
    uv += .5;
    TransformNormalizedScreenUV(uv); // A mesma correção de câmera usada no SV_POSITION.
    return profundidade > .065 && CostaMargemOptica(uv) > .012;
}

void CostaReflexoDeTela(float3 origem, float3 direcao, float distancia,
    out half3 cor, out half confianca)
{
    cor = 0;
    confianca = 0;
    float2 uv;
    float raio, cena;
    float tAnterior = 0;
    bool emFrente = false;
    // Range curto de propósito: refletir carros e luzes próximos, não tentar
    // recuperar a cidade inteira a partir do quadro. Objetos fora de quadro
    // voltam à sonda, assim como céu, raios sem interseção e bordas.
    [loop] for (int i = 1; i <= 10; i++)
    {
        float f = i * (1.0 / 10.0);
        float t = .24 + 17 * f * f;
        if (!CostaProjetaOptica(origem + direcao * t, uv, raio)) return;
        if (!CostaProfundidadeOpaca(uv, cena))
        {
            emFrente = false;
            continue;
        }
        if (raio >= cena && emFrente)
        {
            float minimo = tAnterior, maximo = t;
            // O extremo atrás da superfície já tem projeção e profundidade válidas.
            float2 uvMaximo = uv;
            float raioMaximo = raio, cenaMaxima = cena;
            [loop] for (int j = 0; j < 3; j++)
            {
                float medio = .5 * (minimo + maximo);
                if (!CostaProjetaOptica(origem + direcao * medio, uv, raio)) return;
                if (CostaProfundidadeOpaca(uv, cena) && raio >= cena)
                {
                    maximo = medio;
                    uvMaximo = uv;
                    raioMaximo = raio;
                    cenaMaxima = cena;
                }
                else minimo = medio;
            }
            uv = uvMaximo;
            raio = raioMaximo;
            cena = cenaMaxima;
            float separacao = raio - cena;
            float espessura = .075 + .009 * min(cena, 35);
            if (separacao >= 0 && separacao < espessura)
            {
                cor = min(SampleSceneColor(uv), 8);
                confianca = smoothstep(.012,.10,CostaMargemOptica(uv)) *
                    (1 - smoothstep(.55, 1, separacao / espessura)) *
                    (1 - smoothstep(20, 36, distancia)) *
                    (1 - smoothstep(12, 17, maximo));
                return;
            }
        }
        emFrente = raio < cena;
        tAnterior = t;
    }
}

half3 CostaDesvioVidro(float4 posicaoCS, float3 mundo, half3 normal, half3 vista, half fresnel)
{
    float2 uv = GetNormalizedScreenSpaceUV(posicaoCS);
    float z = -TransformWorldToView(mundo).z;
    if (z > 9 || CostaMargemOptica(uv) < .015 || fresnel > .82h) return 0;
    float3 raio = refract(-vista, normal, .676);
    float2 desvio = TransformWorldToViewDir(raio + vista, false).xy;
    desvio *= float2(GetScaledScreenParams().y / GetScaledScreenParams().x, _ProjectionParams.x);
    float2 alvo = uv + desvio * .012;
    float centro, borda;
    if (!CostaProfundidadeOpaca(uv, centro) || !CostaProfundidadeOpaca(alvo, borda) ||
        min(centro, borda) <= z + .045) return 0;
    float suave = (1 - smoothstep(5, 9, z)) * smoothstep(.015,.055,CostaMargemOptica(alvo)) *
        (1 - smoothstep(.15,.8,fresnel)) * (1 - smoothstep(.65, 2.8, abs(centro - borda)));
    // Só a diferença de fundo mantém a composição alfa de passageiros,
    // partículas, saliências e outras transparências já desenhadas.
    return clamp(SampleSceneColor(alvo) - SampleSceneColor(uv), -.35h, .35h) * (half)(.36 * suave);
}
#endif
