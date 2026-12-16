#ifndef COSTA_AMBIENTE_SUPERFICIE
#define COSTA_AMBIENTE_SUPERFICIE
// Limites da galeria norte de CostaCity.Orla: a estrada termina em z=786.
// Peso por ponto da superfície, nunca por câmera (inclusive tela dividida).
half CostaAbrigoDaGaleria(float3 p)
{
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
