#ifndef COSTA_SSR_MEIA_INCLUDED
#define COSTA_SSR_MEIA_INCLUDED

TEXTURE2D(_CostaSSRMeia);
float4 _CostaSSRMeiaGrade;
half _CostaSSRPronto;

half4 CostaTracarPisoMeia(float4 tela, float3 mundo, half cobertura, half fresnel)
{
    // A máscara vem dos próprios triângulos/molde de água, não de um pós-
    // efeito que tenta inferir chão em tudo. O buffer não tem depth anexado,
    // então respeite o depth opaco resolvido para não refletir através de carros.
    clip(cobertura - .07h);
    clip(fresnel - .035h);
    float2 uv = tela.xy * _CostaSSRMeiaGrade.xy;
    TransformNormalizedScreenUV(uv);
    float z = -TransformWorldToView(mundo).z;
    float cena;
    if (z < .08 || !CostaProfundidadeOpaca(uv, cena) ||
        z > cena + (.16 + z * .006) || z < cena - (.14 + z * .007)) return 0;
    float3 olho = _WorldSpaceCameraPos - mundo;
    float d = length(olho);
    if (d < .15 || d > 36) return 0;
    float3 direcao = reflect(-olho / d,float3(0,1,0));
    if (direcao.y < .016) return 0;
    half3 cor;
    half peso;
    CostaReflexoDeTela(mundo + float3(0,.052,0),direcao,d,cor,peso);
    // Pré-multiplicação evita borda preta ao interpolar com píxeis sem hit.
    peso *= smoothstep(.07h,.25h,cobertura) * smoothstep(.035h,.09h,fresnel)
        * smoothstep(.016,.052,direcao.y);
    return half4(cor * peso,peso);
}

void CostaLerPisoMeia(float4 tela, out half3 cor, out half peso)
{
    cor = 0.0h;
    peso = 0.0h;
    UNITY_BRANCH if (_CostaSSRPronto < .5h || !CostaOpticaEstaCamera()) return;
    float2 uv = GetNormalizedScreenSpaceUV(tela);
    half4 reflete = SAMPLE_TEXTURE2D(_CostaSSRMeia,sampler_LinearClamp,uv);
    // Só os materiais que pintam água consomem esta amostra. Borda fraca
    // volta ao ambiente e textura vazia não substitui a cor da poça.
    peso = reflete.a * smoothstep(.01h,.09h,reflete.a);
    cor = reflete.rgb / max(.001h, reflete.a);
}

#endif
