#ifndef COSTA_VERNIZ_VEICULAR
#define COSTA_VERNIZ_VEICULAR

// Verniz de interferência aproximado: a cor muda em ângulo rasante,
// não a cor escolhida, o reflexo da sonda nem a entrada do mapa.
half3 CostaPerola(half3 rgb, half ndv)
{
    half obliquo = 1.0h - saturate(ndv);
    half peso = obliquo * obliquo * (.36h + obliquo * .64h);
    // Reflexo cobre → verde-azulado sem escurecer o verniz sobre tinta neutra.
    half3 frio = half3(.73h,1.058h,1.236h);
    half3 quente = half3(1.245h,.957h,.77h);
    half3 filme = lerp(quente, frio, obliquo);
    // Um tom escuro revela o pigmento no filete sem ficar cinza pintado.
    half irradiado = dot(rgb, half3(.2126h,.7152h,.0722h));
    half3 nacar = (.023h + .047h * irradiado) * (filme - .56h);
    return saturate(lerp(rgb, rgb * filme + nacar, peso * .70h));
}

half CostaEstriaDaLente(float p, float largura)
{
    half f = (half)abs(frac(p) - .5);
    half peso = 1.0h - smoothstep(.16h,.31h,f);
    return (peso - .45h) * (1.0h - smoothstep(.11h,.44h, (half)largura));
}
#endif
