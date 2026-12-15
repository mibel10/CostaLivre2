#ifndef COSTA_FAROL_ATMOSFERICO
#define COSTA_FAROL_ATMOSFERICO

float4 _CostaFarolPonto;   // xyz: origem em metros, w: alcance
float4 _CostaFarolDirecao; // xyz: eixo do farol, w: cosseno da abertura externa
float4 _CostaFarolEnergia; // rgb: cor linear, w: intensidade

float3 CostaFarolNoAr(float3 ponto)
{
    float3 deslocamento = ponto - _CostaFarolPonto.xyz;
    float d2 = dot(deslocamento, deslocamento);
    float alcance2 = max(.01, _CostaFarolPonto.w * _CostaFarolPonto.w);
    float atenuacao = saturate(1 - d2 / alcance2);
    float coseno = dot(deslocamento, _CostaFarolDirecao.xyz) * rsqrt(max(.04, d2));
    float largura = max(.008, (1 - _CostaFarolDirecao.w) * .44);
    float feixe = smoothstep(_CostaFarolDirecao.w, min(1, _CostaFarolDirecao.w + largura), coseno);
    return _CostaFarolEnergia.rgb * saturate(_CostaFarolEnergia.w) * feixe *
        atenuacao * atenuacao * rcp(1 + d2 * .020);
}

#endif
