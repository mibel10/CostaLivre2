#ifndef COSTA_AMBIENTE_SUPERFICIE
#define COSTA_AMBIENTE_SUPERFICIE
// Mesma cúpula analítica para vidro próximo, vitrines e piso. O quarto
// canal da faixa é zero no menu: não herdar o céu da última partida.
half4 _CostaVidroCeu, _CostaVidroFaixa, _CostaVidroSol;

half3 CostaCeuNoReflexo(half altura, half espalhamento)
{
    half largura = .13h * saturate(espalhamento);
    return lerp(_CostaVidroFaixa.rgb, _CostaVidroCeu.rgb,
        smoothstep(.02h - largura, .68h + largura, altura));
}

half CostaAsperezaDaPoca(half filme, half chuva, half perturbacao)
{
    return lerp(.34h, .17h, saturate(filme)) + .12h * saturate(chuva) + .09h * saturate(perturbacao);
}

// A mesma frente para P1/P2: amostra no ponto do piso, não no olho.
// Quadrado primeiro, raiz só na borda, longe da zona dá zero.
half4 _CostaAguaRegional; // x = película residual, y = pancada ativa.
half CostaFrenteDeAgua(float2 ponto)
{
    float2 d = ponto - float2(58, 56);
    float distancia2 = dot(d, d);
    UNITY_BRANCH if (distancia2 >= 16900.0) return 0.0h;
    UNITY_BRANCH if (distancia2 <= 1444.0) return 1.0h;
    return (half)(1.0 - smoothstep(38.0, 130.0, sqrt(distancia2)));
}

// Limites da galeria norte de CostaCity.Orla: a estrada termina em z=786.
// Peso por ponto da superfície, nunca por câmera (inclusive tela dividida).
half CostaAbrigoDaGaleria(float3 p)
{
    // A cidade fica ao sul da boca norte (z = 786). Evitar as cinco
    // rampas onde a primeira é zero, mantendo 0,5 m antes da transição.
    UNITY_BRANCH if (p.z < 782.0)
        return 0.0h;
    return (half)(smoothstep(782.5, 786.5, p.z) *
        (1.0 - smoothstep(7.3, 9.0, abs(p.x + 30.0))) *
        smoothstep(-.8, -.05, p.y) * (1.0 - smoothstep(5.8, 6.8, p.y)) *
        (1.0 - smoothstep(796.0, 800.0, p.z)));
}
half3 CostaTetoDaGaleria(half3 direcao)
{
    return lerp(half3(.039,.047,.053), half3(.094,.086,.071),
        saturate(direcao.y * .76h + .35h));
}
#endif
