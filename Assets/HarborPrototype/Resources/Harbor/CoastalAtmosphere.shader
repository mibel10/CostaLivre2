Shader "Hidden/CostaLivre/CoastalAtmosphere"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        TEXTURE2D(_CostaExposureHistory);
        TEXTURE2D(_CostaExposure);
        TEXTURE2D(_CostaScattering);
        TEXTURE2D_X(_CostaMotionVectors);
        float _CostaObjectBlur;
        float _CostaGodRayWeight, _CostaConeDensity, _CostaCinemaAo;
        float4 _CostaMist, _CostaMistColor, _CostaMeterParams, _CostaOcasoPorAltitude;

        // A cor da câmera pode ser R11G11B10, não necessariamente FP16.
        // Sete paradas acima do branco difuso preservam o brilho dos faróis
        // e dão margem à pós-exposição e aos produtos em half da curva ACES.
        static const float COSTA_LIMITE_HDR = 128.0;

        bool CostaFinito3(float3 cor)
        {
            // IsFinite da Core usa os bits do expoente inclusive sob fast-math.
            return IsFinite(cor.r) && IsFinite(cor.g) && IsFinite(cor.b);
        }

        float3 SceneColor(float2 uv)
        {
            return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
        }

        float EyeDepth(float2 uv)
        {
            return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
        }

        float3 WorldPoint(float2 uv, float depth)
        {
            #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
            #endif
            return ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
        }

        float3 WorldPoint(float2 uv) { return WorldPoint(uv, SampleSceneDepth(uv)); }

        float4 Meter(Varyings input) : SV_Target
        {
            bool continuous = _CostaMeterParams.y > .5;
            float previousEV = continuous ? LOAD_TEXTURE2D(_CostaExposureHistory, int2(0, 0)).r : 0;
            previousEV = IsFinite(previousEV) ? clamp(previousEV, -.68, .64) : 0;
            // Congelar exposição na foto/pausa; primeiro quadro usa medição limitada.
            if (continuous && _CostaMeterParams.z > .5)
                return previousEV;
            float total = 0, weight = 0;
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 12; x++)
            {
                float2 uv = (float2(x, y) + 0.5) / float2(12, 8);
                float importance = 1 - 0.85 * saturate(dot(uv - 0.5, uv - 0.5) * 2);
                float3 sampleColor = SceneColor(uv);
                if (!CostaFinito3(sampleColor))
                    continue;
                float luminance = dot(max(0, sampleColor), float3(0.2126, 0.7152, 0.0722));
                // Farol, sol, néon e pixels quase pretos não dominam o meio-tom.
                float weightMid = importance * lerp(.26, 1, smoothstep(.019, .060, luminance)) *
                    lerp(1, .14, smoothstep(.88, 3.3, luminance));
                total += log2(clamp(luminance, .028, 1.7)) * weightMid;
                weight += weightMid;
            }
            float targetEV = weight > .001 ? clamp(log2(.22) - total / weight, -.68, .64) : 0;
            if (!continuous)
                return clamp(targetEV, -.48, .34);
            float speed = targetEV < previousEV ? 5.4 : 1.25;
            return lerp(previousEV, targetEV, 1 - exp(-_CostaMeterParams.x * speed));
        }

        float3 MovingColor(float2 uv, float3 scene, float rawDepth, float depth)
        {
            if (!IsFinite(depth) || depth >= _ProjectionParams.z * .99)
                return scene;
            float3 positionWS = WorldPoint(uv, rawDepth);
            float4 viewNow = mul(_NonJitteredViewProjMatrix, float4(positionWS, 1));
            float4 viewPrev = mul(_PrevViewProjMatrix, float4(positionWS, 1));
            if (viewNow.w < .001 || viewPrev.w < .001)
                return scene;
            // Em UV, mesma convenção da etapa de movimento da URP. A diferença
            // remove a projeção da câmera num objeto parado, inclusive durante curvas.
            float2 cameraMotion = .5 * (viewNow.xy / viewNow.w - viewPrev.xy / viewPrev.w);
            #if UNITY_UV_STARTS_AT_TOP
                cameraMotion.y = -cameraMotion.y;
            #endif
            float2 action = SAMPLE_TEXTURE2D_X_LOD(_CostaMotionVectors, sampler_PointClamp, uv, 0).xy - cameraMotion;
            float2 resolution = _BlitTexture_TexelSize.zw;
            float pixels = length(action * resolution);
            if (!IsFinite(pixels) || pixels < 1.6)
                return scene;
            // Confine a amostragem à superfície em movimento. Não mistura céu
            // nem prédios atrás do carro quando um disco da roda cruza o recorte.
            float2 span = action * min(_CostaObjectBlur, 12.0 / pixels);
            float3 sum = scene * 2.0;
            float weight = 2.0;
            [unroll] for (int i = -2; i <= 2; i++)
            {
                if (i == 0) continue;
                float2 tap = uv + span * (i * .5);
                if (any(tap <= .001) || any(tap >= .999)) continue;
                float tapDepth = EyeDepth(tap);
                float depthWeight = 1.0 - smoothstep(max(.025, depth * .012),
                    max(.1, depth * .035), abs(tapDepth - depth));
                if (depthWeight > .015)
                {
                    sum += SceneColor(tap) * depthWeight;
                    weight += depthWeight;
                }
            }
            return lerp(scene, sum / weight, smoothstep(1.6, 4.0, pixels));
        }

        float4 Composite(Varyings input) : SV_Target
        {
            float2 uv = input.texcoord;
            float3 scene = SceneColor(uv);
            // O desfoque e a bruma leem o mesmo pixel central da mesma textura.
            // Fora do mundo e sem desfoque, a câmera pode nem fornecer profundidade.
            bool desfoque = _CostaObjectBlur > .001;
            bool bruma = _CostaMeterParams.x > 0.5;
            UNITY_BRANCH if (desfoque || bruma)
            {
                float rawDepth = SampleSceneDepth(uv);
                float depth = LinearEyeDepth(rawDepth, _ZBufferParams);
                UNITY_BRANCH if (desfoque)
                    scene = MovingColor(uv, scene, rawDepth, depth);
                if (bruma)
                {
                    // Bilateral upsampling avoids halos where the half resolution fog crosses silhouettes.
                    float2 texel = _CostaMeterParams.yz;
                    float2 pixel = uv / texel - 0.5;
                    float2 lower = floor(pixel);
                    float2 mixWeight = frac(pixel);
                    // Só colore a geometria visível: a própria skybox já trata o horizonte.
                    UNITY_BRANCH if (_CostaOcasoPorAltitude.x > .002 && depth < _ProjectionParams.z * .99)
                    {
                        float3 world = WorldPoint(uv, rawDepth);
                        if (CostaFinito3(world))
                        {
                            float roof = smoothstep(_CostaOcasoPorAltitude.y, _CostaOcasoPorAltitude.z, world.y);
                            float separation = smoothstep(5, 28, depth);
                            float3 coastShade = float3(.82, .87, 1.01);
                            float3 rooftopGold = float3(1.28, 1.01, .84);
                            scene *= lerp(1, lerp(coastShade, rooftopGold, roof),
                                _CostaOcasoPorAltitude.x * separation);
                        }
                    }
                    float4 volume;
                    // No perfil econômico, uma leitura linear em planos contínuos.
                    // Preserve as quatro amostras com guia de profundidade nas bordas.
                    float salto = fwidth(depth);
                    UNITY_BRANCH if (_CostaMeterParams.w > .5 && salto < max(.005, depth * .002))
                        volume = SAMPLE_TEXTURE2D_LOD(_CostaScattering, sampler_LinearClamp, uv, 0);
                    else
                    {
                        float4 sum = 0;
                        float weights = 0;
                        [unroll] for (int i = 0; i < 4; i++)
                        {
                            float2 offset = float2(i & 1, i >> 1);
                            float2 tap = saturate((lower + offset + 0.5) * texel);
                            float2 bilinear = lerp(1 - mixWeight, mixWeight, offset);
                            float difference = abs(EyeDepth(tap) - depth) / max(0.35, depth * 0.04);
                            float weight = max(0.001, bilinear.x * bilinear.y) * exp2(-difference);
                            sum += SAMPLE_TEXTURE2D_LOD(_CostaScattering, sampler_PointClamp, tap, 0) * weight;
                            weights += weight;
                        }
                        volume = weights > 0.0001 ? sum / weights :
                            SAMPLE_TEXTURE2D_LOD(_CostaScattering, sampler_PointClamp, uv, 0);
                    }
                    if (CostaFinito3(volume.rgb) && IsFinite(volume.a))
                        scene = scene * volume.a + volume.rgb;
                }
            }
            float ev = LOAD_TEXTURE2D(_CostaExposure, int2(0, 0)).r;
            float exposure = IsFinite(ev) ? exp2(clamp(ev, -0.72, 0.68)) : 1;
            // Um pixel inválido não pode contaminar o bloom da tela inteira.
            float3 exposto = scene * exposure;
            return float4(CostaFinito3(exposto) ? clamp(exposto, 0.0, COSTA_LIMITE_HDR) : float3(0, 0, 0), 1);
        }
        ENDHLSL

        Pass
        {
            Name "Luminance"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Meter
            ENDHLSL
        }
        Pass
        {
            Name "Scattering"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Lighting
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
            #include "CostaFarolAtmosferico.hlsl"
            float4 _CostaBrumaLocal; // xy: xz; z: raio; w: intensidade

            float _CostaFogLightCount;
            float4 _CostaFogLights[6];
            float4 _CostaFogLightColor[6];
            float4 _CostaFogWeights, _CostaFogWeightsB;

            float3 LampScattering(float3 positionWS)
            {
                float3 radiance = 0;
                int total = min(6, (int)_CostaFogLightCount);
                [loop] for (int i = 0; i < total; i++)
                {
                    float3 offset = positionWS - _CostaFogLights[i].xyz;
                    float squared = dot(offset, offset);
                    float range = _CostaFogLights[i].w;
                    float range2 = max(.001, range * range);
                    float rangeFade = saturate(1 - squared / range2);
                    float direction = -offset.y * rsqrt(max(0.001, squared));
                    float cone = smoothstep(_CostaFogLightColor[i].w, 0.88, direction);
                    // Núcleo de feixe nítido + halo suave no ar úmido.
                    float feixe = cone * cone + cone * 0.45;
                    float peso = i < 4 ? _CostaFogWeights[i] : _CostaFogWeightsB[i - 4];
                    radiance += _CostaFogLightColor[i].rgb * saturate(peso) * feixe * rangeFade * rangeFade / max(1, squared);
                }
                float ganho = 0.58 + saturate(_CostaConeDensity) * 0.62 + saturate(_CostaMist.y * 28.0) * 0.45;
                return radiance * ganho;
            }

            // Interseção de um segmento da câmera com a bruma. Integra as
            // amostras no próprio volume, não ao longo dos 250 m do horizonte.
            float2 CostaCortarVolume(float3 camera, float3 raio, float distancia, float3 centro, float raioVolume)
            {
                float3 delta = centro - camera;
                float meio = dot(raio, delta);
                float r2 = raioVolume * raioVolume - dot(delta, delta) + meio * meio;
                float meiaCorda = sqrt(max(0, r2));
                return float2(max(0, meio - meiaCorda), min(distancia, meio + meiaCorda));
            }

            void CostaBruma(float3 direcao, float distancia, float jitter, inout float3 luz, inout float passagem)
            {
                // A névoa úmida abraça o cais/entrada do túnel. O feixe pode
                // acompanhá-la, sem afetar a qualidade dos faróis na pista.
                UNITY_BRANCH if (_CostaBrumaLocal.w > .01)
                {
                    float3 centro = float3(_CostaBrumaLocal.x, .6, _CostaBrumaLocal.y);
                    float2 intervalo = CostaCortarVolume(_WorldSpaceCameraPos, direcao, distancia, centro, _CostaBrumaLocal.z);
                    float trecho = max(0, intervalo.y - intervalo.x) * .3333333;
                    UNITY_BRANCH if (trecho > .02)
                    {
                        float trans = 1;
                        float3 cor = 0;
                        [unroll] for (int i = 0; i < 3; ++i)
                        {
                            float3 p = _WorldSpaceCameraPos + direcao * (intervalo.x + (i + jitter) * trecho);
                            float3 d = p - centro;
                            float ponto = saturate(1 - dot(d, d) / (_CostaBrumaLocal.z * _CostaBrumaLocal.z));
                            float estrato = exp(-max(0, p.y) * .27);
                            float ondas = .79 + .21 * sin(dot(p.xz, float2(.47, -.35)) + _Time.y * .23);
                            float visivel = exp(-trecho * ponto * estrato * ondas * _CostaBrumaLocal.w * .024);
                            float3 rad = _CostaMistColor.rgb * .87;
                            if (_CostaFogLightCount > 0) rad += LampScattering(p);
                            cor += trans * (1 - visivel) * rad;
                            trans *= visivel;
                        }
                        luz = luz * trans + cor;
                        passagem *= trans;
                    }
                }

                UNITY_BRANCH if (_CostaFarolEnergia.w > .01 && _CostaFarolPonto.w > .1)
                {
                    float alcance = _CostaFarolPonto.w;
                    float3 centro = _CostaFarolPonto.xyz + _CostaFarolDirecao.xyz * (alcance * .48);
                    float2 intervalo = CostaCortarVolume(_WorldSpaceCameraPos, direcao, distancia, centro, alcance * .56);
                    float trecho = max(0, intervalo.y - intervalo.x) * .25;
                    UNITY_BRANCH if (trecho > .02)
                    {
                        float3 feixe = 0;
                        [unroll] for (int i = 0; i < 4; ++i)
                        {
                            float3 p = _WorldSpaceCameraPos + direcao * (intervalo.x + (i + jitter) * trecho);
                            feixe += CostaFarolNoAr(p) * exp(-max(0, p.y - _CostaFarolPonto.y) * .14);
                        }
                        luz += min(.20, trecho * _CostaMist.y * 2.4) * feixe * passagem;
                    }
                }
            }

            float3 SurfaceNormal(float2 uv, float3 center, float eyeDepth)
            {
                float2 step = rcp(_ScaledScreenParams.xy);
                float2 left = uv - float2(step.x, 0), right = uv + float2(step.x, 0);
                float2 down = uv - float2(0, step.y), up = uv + float2(0, step.y);
                float rawLeft = SampleSceneDepth(left), rawRight = SampleSceneDepth(right);
                float rawDown = SampleSceneDepth(down), rawUp = SampleSceneDepth(up);
                float3 dx = abs(LinearEyeDepth(rawLeft, _ZBufferParams) - eyeDepth) <
                        abs(LinearEyeDepth(rawRight, _ZBufferParams) - eyeDepth) ?
                    center - WorldPoint(left, rawLeft) : WorldPoint(right, rawRight) - center;
                float3 dy = abs(LinearEyeDepth(rawDown, _ZBufferParams) - eyeDepth) <
                        abs(LinearEyeDepth(rawUp, _ZBufferParams) - eyeDepth) ?
                    center - WorldPoint(down, rawDown) : WorldPoint(up, rawUp) - center;
                float3 normal = SafeNormalize(cross(dx, dy));
                return dot(normal, _WorldSpaceCameraPos - center) < 0 ? -normal : normal;
            }

            float3 DiffuseBounce(float2 uv, float3 surface, float eyeDepth, out float occlusion)
            {
                float3 receiver = SurfaceNormal(uv, surface, eyeDepth);
                float2 radius = float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1) *
                    min(0.085, 1.1 / max(eyeDepth, 1));
                float3 irradiance = 0;
                float occ = 0;
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float angle = (i + 0.23) * 1.570796;
                    float2 tap = uv + float2(cos(angle), sin(angle)) * radius;
                    if (any(tap <= 0.002) || any(tap >= 0.998))
                        continue;
                    float rawDepth = SampleSceneDepth(tap);
                    float sampleDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                    if (sampleDepth >= _ProjectionParams.z * 0.99)
                        continue;
                    float3 emitter = WorldPoint(tap, rawDepth);
                    float3 offset = emitter - surface;
                    float separation = length(offset);
                    if (separation < 0.15 || separation > 5)
                        continue;
                    float3 direction = offset / separation;
                    float receive = saturate(dot(receiver, direction));
                    if (receive <= 0)
                        continue;
                    // Micro-AO de contato reaproveitando os mesmos 4 taps de profundidade (0 leituras extras).
                    if (separation < 2.6 && receive > 0.18)
                        occ += saturate((receive - 0.18) * 1.25) * (1.0 - smoothstep(0.18, 2.6, separation));
                    float3 sourceNormal = SurfaceNormal(tap, emitter, sampleDepth);
                    float emit = saturate(dot(sourceNormal, -direction));
                    float middleDepth = EyeDepth((uv + tap) * 0.5);
                    float expectedDepth = (2 * sampleDepth * eyeDepth) / max(sampleDepth + eyeDepth, 0.001);
                    float visibility = smoothstep(expectedDepth - 0.45, expectedDepth - 0.12, middleDepth);
                    irradiance += min(3.0, SceneColor(tap)) *
                        (receive * emit * visibility / (1 + separation * separation));
                }
                occlusion = saturate(occ * 0.28 * saturate(_CostaCinemaAo));
                return irradiance * min(0.75, SceneColor(uv)) * 0.14;
            }

            float4 Lighting(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float rawDepth = SampleSceneDepth(uv);
                float3 positionWS = WorldPoint(uv, rawDepth);
                float3 ray = positionWS - _WorldSpaceCameraPos;
                float distanceToSurface = length(ray);
                if (!CostaFinito3(ray) || !IsFinite(distanceToSurface))
                    return float4(0, 0, 0, 1); // Transparência neutra quando o depth do céu não é finito.
                float3 direction = ray / max(distanceToSurface, 0.001);
                int steps = (int)clamp(min(_CostaMist.w, _CostaMeterParams.y), 1.0, 6.0);
                float rayLength = min(distanceToSurface, 250.0);
                float segment = rayLength / max(steps, 1);
                Light sunlight = GetMainLight();
                float cosine = dot(direction, sunlight.direction);
                const float g = 0.53;
                float phaseBase = max(0.04, 1 + g * g - 2 * g * cosine);
                float phase = (1 - g * g) * rsqrt(phaseBase) / phaseBase;
                float3 airlight = 0;
                float transmittance = 1;
                float jitter = InterleavedGradientNoise(input.positionCS.xy, 0);
                [loop] for (int index = 0; index < steps; index++)
                {
                    float3 samplePoint = _WorldSpaceCameraPos + direction * ((index + lerp(0.18, 0.82, jitter)) * segment);
                    float density = _CostaMist.y * exp(-max(0, samplePoint.y) * _CostaMist.z);
                    float through = exp(-density * segment);
                    half shadow = 1;
                    UNITY_BRANCH if (_CostaMeterParams.z < .5)
                    {
                        float shadowFade = GetMainLightShadowFade(samplePoint);
                        if (shadowFade < 0.999)
                        {
                            float4 shadowCoord = TransformWorldToShadowCoord(samplePoint);
                            // Mantém o denominador seguro na URP em D3D11.
                            shadowCoord.w = 1.0;
                            shadow = lerp(MainLightRealtimeShadow(shadowCoord), 1, shadowFade);
                        }
                    }
                    float godRayBoost = 1.0 + saturate(_CostaGodRayWeight) * 1.35;
                    float3 light = _CostaMistColor.rgb * 0.67 + sunlight.color * (0.095 * phase * shadow * godRayBoost);
                    if (_CostaFogLightCount > 0)
                        light += LampScattering(samplePoint);
                    airlight += transmittance * (1 - through) * light;
                    transmittance *= through;
                }
                UNITY_BRANCH if (_CostaMeterParams.x > .5 && (_CostaBrumaLocal.w > .01 || _CostaFarolEnergia.w > .01))
                    CostaBruma(direction, rayLength, lerp(.20, .80, jitter), airlight, transmittance);
                float depth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float occlusion = 0.0;
                if (_CostaMeterParams.x > 0.5 && depth < min(100, _ProjectionParams.z * 0.99))
                {
                    airlight += transmittance * DiffuseBounce(uv, positionWS, depth, occlusion);
                    occlusion *= 1.0 - smoothstep(32.0, 72.0, depth);
                }
                // Bound extinction to avoid swallowing the skyline even in rain.
                float visible = clamp(transmittance, 0.57, 1.0);
                airlight *= (1 - visible) / max(0.001, 1 - transmittance);
                visible = max(0.42, visible * (1.0 - occlusion * 0.24));
                // A interpolação bilinear espalharia um único texel inválido
                // da bruma para a vizinhança. Sem leitura válida, não velar a cena.
                if (!CostaFinito3(airlight) || !IsFinite(transmittance))
                    return float4(0, 0, 0, 1);
                return float4(clamp(airlight, 0.0, COSTA_LIMITE_HDR), visible);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Composite"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Composite
            ENDHLSL
        }
    }
}
