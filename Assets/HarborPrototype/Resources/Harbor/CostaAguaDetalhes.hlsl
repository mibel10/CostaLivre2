#ifndef COSTA_AGUA_DETALHES
#define COSTA_AGUA_DETALHES
TEXTURE2D(_CostaAtlasAgua);
SAMPLER(sampler_CostaAtlasAgua);
// x: atlas ativo; y: chuva geral; z: congelar movimento; w: frente regional.
float4 _CostaApresentacaoMolhada;

half2 CostaTexturaDaPoca(float2 mundo, float distanciaVisual)
{
    UNITY_BRANCH if (_CostaApresentacaoMolhada.x > .5 && distanciaVisual > 0.0)
    {
        // LOD explícito: as bordas da máscara são divergentes entre pixels.
        float mip = (1 - distanciaVisual) * 3.5;
        half2 relevo = SAMPLE_TEXTURE2D_LOD(_CostaAtlasAgua, sampler_CostaAtlasAgua, mundo * .88, mip).rg;
        return (relevo - .5h) * distanciaVisual;
    }
    return 0;
}

half2 CostaTexturaDaGota(float2 vidro, half chuva, float distancia)
{
    // A gota é parte da malha, não desenhada na câmera. Trava o movimento
    // sem esconder a leitura do tempo quando Reduzir movimento está ativo.
    float fase = _Time.y * .18 * (1 - _CostaApresentacaoMolhada.z);
    float2 uv = vidro * float2(.61, .92) + float2(0, fase);
    half2 gota = SAMPLE_TEXTURE2D_LOD(_CostaAtlasAgua, sampler_CostaAtlasAgua, uv, saturate((distancia - 2) / 10) * 3.5).ba;
    return gota * chuva;
}
#endif
