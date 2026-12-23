# Plano de Melhoria Visual HDRP: Ray Tracing, Path Tracing sem Granulação, God Rays, Luzes e Upscaling

Este plano unifica o documento anterior com as correções para eliminar o granulado do Path Tracing, ativar God Rays e Nuvens Volumétricas, e expandir as luzes ray-tracadas no HDRP (`Unity 6000.3.29f1` / HDRP `17.3.0`).

---

## Descrição do Problema e Objetivos

1. **Path Tracing todo granulado:** Em `Assets/HarborPrototype/HarborGraphics.cs`, `CostaPathTracing` inicia ligado por padrão (`1`) e ativa apenas `PathTracing.enable = true` sem **Denoiser** (`com.unity.rendering.denoising` ausente no `Packages/manifest.json`), sem `maximumIntensity` (clamping de *fireflies*), e sem `minimumDepth`/`maximumDepth`/`skyImportanceSampling`.
2. **Ray Tracing "não muda em nada":** `ApplyHdrpRayTracing()` só liga `useRayTracedShadows` no **Sol**. Além disso, `Assets/Settings/HDRP_PathTracingAsset.asset` tem `supportSSR: 0` e `supportSSGI: 0`, e `Assets/Settings/HDRP_PathTracingProfile.asset` está vazio. Faltam **RTR** (Reflexos), **RTGI** (Iluminação Global), **RTAO** (Oclusão de Ambiente) e **Contact Shadows**.
3. **Sem God Rays nem Nuvens Volumétricas no HDRP:** `Assets/HarborPrototype/HarborAtmosphereFeature.cs` é de URP (não roda no HDRP). Falta configurar `PhysicallyBasedSky`, `Fog` (`enableVolumetricFog` + `anisotropy` para God Rays reais), `VolumetricClouds`, `Exposure`, `Bloom` físico e `ACES Tonemapping`.
4. **Poucas luzes e zero sombras nos postes no HDRP:** `Assets/HarborPrototype/HarborStreetLights.cs` limita a `MaxLights = 10` (`StreetLights = { 2, 4, 6, 8, 10 }`), `SombrasDePoste` retorna `false` no HDRP (`pipeline == null`), e a intensidade está em escala URP em vez de Lumen/Candela.
5. **Materiais PBR e Upscaling:** Falta calibrar verniz automotivo, asfalto molhado e emissivos HDRP em `Assets/HarborPrototype/HarborBlockout.cs`, além de ativar **STP / FSR 2** (e deixar gancho para **FSR 3.1 + Frame Gen**).

---

## Arquitetura Proposta

```mermaid
flowchart LR
    Menu["HarborMenu (Gráficos)"] --> Graphics["HarborGraphics"]
    Graphics -->|"RT On/Off"| VolRT["CostaHdrpRayTracing (RTR, RTGI, RTAO, ContactShadows)"]
    Graphics -->|"PT On/Off (padrão Off)"| VolPT["PathTracing (OptiX/OIDN Denoiser + Clamping)"]
    Graphics -->|"Upscaler (Off / STP / FSR2)"| CamHD["HDAdditionalCameraData + DynamicResolution + TAA"]
    Graphics -->|"RT Sombras + Dimmer"| Daylight["HarborDaylight (PhysicallyBasedSky + VolumetricFog + Clouds)"]
    Graphics -->|"Orçamento 32-48 Luzes"| Lights["HarborStreetLights + Veículos + Interiores (RT Shadows)"]
    Blockout["HarborBlockout (Verniz / Piso Molhado / Emissivos HDRP)"] --> Scene["Cena HDRP"]
```

---

## Revisão do Usuário Necessária

> [!IMPORTANT]
> **Pacote oficial de Denoising (`com.unity.rendering.denoising`):**
> A inclusão no `Packages/manifest.json` fará o Unity baixar o plugin NVIDIA OptiX / Intel OpenImageDenoise ao abrir o Editor. O código usará `#if UNITY_64 && ENABLE_UNITY_DENOISING_PLUGIN && (UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN)` para compilar com segurança em qualquer estado.

> [!NOTE]
> **FSR 3.1 + Frame Generation:**
> O HDRP `17.3.0` não inclui FSR 3.1 nativamente. Este plano ativa **STP** e **FSR 2** nativos agora e isola o enum/gancho `HdrpUpscalerMode` para acoplar o plugin externo da AMD futuramente sem refatoração.

---

## Mudanças Propostas

### 1. Pacotes e Pipeline Asset HDRP

#### [MODIFY] `Packages/manifest.json`
- Adicionar `"com.unity.rendering.denoising": "1.0.4"` para habilitar `HDDenoiserType.Optix` e `HDDenoiserType.OpenImageDenoise` no Path Tracing.

#### [MODIFY] `Assets/Settings/HDRP_PathTracingAsset.asset`
- Habilitar passes de Ray Tracing, Atmosfera e Upscaling:
  - `supportSSR: 1` e `supportSSRTransparent: 1` (reflexos ray-traced em carros, poças, água e vidros).
  - `supportSSGI: 1` (iluminação global ray-traced — RTGI).
  - `supportVolumetrics: 1` e `supportVolumetricClouds: 1` (God Rays e Nuvens Volumétricas).
  - `supportRayTracing: 1`, `supportedRayTracingMode: 3`.
  - `dynamicResolutionSettings`: `enabled: 1`, `dynResType: 1`, `advancedUpscalersByPriority` com `STP` e `FSR2`, `minPercentage: 50`, `maxPercentage: 100`, `FSR2EnableSharpness: 1`, `FSR2Sharpness: 0.35`, `FSR2UseOptimalSettings: 1`.

---

### 2. Gerenciador Central de Ray Tracing, Path Tracing e Pós-Processamento

#### [NEW] `Assets/HarborPrototype/CostaHdrpRayTracing.cs`
Gerencia um `Volume` global dedicado de alta prioridade (`priority = 100f`) no HDRP, além do anti-aliasing e upscaling na câmera (`HDAdditionalCameraData`):

- **Modo Ray Tracing em Tempo Real (`rtAtivo && !ptAtivo`):**
  - `GlobalIllumination`: `enable = true`, `tracing = RayCastingMode.RayTracing`, `mode = RayTracingMode.Performance` (ou `Quality` no Ultra), `bounceCount = 2`, `denoise = true`, `halfResolutionDenoiser = true`, `secondDenoiserPass = true`.
  - `ScreenSpaceReflection`: `enabled = true`, `tracing = RayCastingMode.RayTracing`, `mode = RayTracingMode.Quality`, `bounceCount = 2`, `minSmoothness = 0.28f`, `smoothnessFadeStart = 0.40f`, `denoise = true`.
  - `ScreenSpaceAmbientOcclusion` (RTAO): `intensity = 0.75f`, `rayTracing = true`, `sampleCount = 4`, `denoise = true`, `radius = 1.5f`.
  - `ContactShadows`: `enable = true`, `length = 0.15f`, `sampleCount = 12`, `rayTracing = true`.
- **Modo Path Tracing (`ptAtivo`):**
  - `PathTracing`: `enable = true`, `maximumSamples = 512`, `minimumDepth = 2`, `maximumDepth = 6`, `maximumIntensity = 8f` (remove *fireflies*), `skyImportanceSampling = SkyImportanceSamplingMode.On`.
  - Com `ENABLE_UNITY_DENOISING_PLUGIN`: `denoising = HDDenoiserType.Optix` (ou `OpenImageDenoise`), `useAOVs = true`, `temporal = true`, `separateVolumetrics = true`.
- **Pós-processamento Cinematográfico HDRP:**
  - `Tonemapping`: `mode = TonemappingMode.ACES`.
  - `Bloom`: `intensity = 0.28f`, `threshold = 1.1f`, `scatter = 0.72f`.
  - `ChromaticAberration`: `intensity = 0.06f`.
- **Câmera HDRP (`HDAdditionalCameraData`):**
  - Configurar `TAA` (`TemporalAntialiasing`) com sharpening para suavizar ruído em movimento.
  - Expor `HdrpUpscalerMode { Off, STP, FSR2, FSR3External }` com `allowDynamicResolution` e `allowFidelityFX2SuperResolution`.

#### [MODIFY] `Assets/HarborPrototype/HarborGraphics.cs`
- **Padrão de inicialização:** `CostaRayTracing` ligado (`1`), `CostaPathTracing` **desligado por padrão (`0`)** para gameplay fluido.
- Integrar `CostaHdrpRayTracing` em `ApplyHdrpRayTracing()` e `RestorePipeline()`.
- Corrigir `SombrasDePoste` para funcionar também no HDRP (`GraphicsSettings.currentRenderPipeline is HDRenderPipelineAsset`).
- Expandir `StreetLightBudget` no HDRP + Ray Tracing para **32–48 luzes** (High/Ultra), em vez do teto antigo de `10`.

#### [MODIFY] `Assets/HarborPrototype/HarborMenu.cs`
- Atualizar o botão de Upscaler/FSR no menu de gráficos para alternar entre **Desligado / STP / FSR 2** no HDRP.

---

### 3. Atmosfera Física, God Rays e Nuvens Volumétricas

#### [MODIFY] `Assets/HarborPrototype/HarborDaylight.cs`
- Atualizar `VisualEnvironment` (`SkyType.PhysicallyBasedSky`, `SkyAmbientMode.Dynamic`), `PhysicallyBasedSky` (tint/densidade conforme hora, nuvens, chuva e região) e `Exposure` (`Automatic` calibrado).
- Calibrar a curva de Lux do Sol/Lua no HDRP (`~20000`–`65000` lux ao meio-dia, reduzindo no crepúsculo/chuva).
- Configurar `Fog` com `enableVolumetricFog = true`, `anisotropy = 0.65f` (para **God Rays** nítidos), `volumetricFogBudget = 0.5f`, `maxFogDistance = 450f`, sincronizando `albedo`, `meanFreePath` e `tint` com o clima.
- Habilitar `VolumetricClouds` (`enable = true`) reagindo à cobertura de nuvens e hora do dia.
- Em `ConfigurarRayTracing(bool ativo)`: configurar `hdDadosDoSol.useRayTracedShadows = ativo`, `volumetricDimmer = 1.6f`, `affectVolumetricFog = true`, `semiTransparentShadow = true`, `numRayTracingSamples = 2`, `filterTracedShadow = true`.

---

### 4. Mais Luzes Ray-Tracadas e Materiais PBR / Emissivos

#### [MODIFY] `Assets/HarborPrototype/HarborStreetLights.cs`
- Aumentar `MaxLights` de `10` para `48`.
- Escalar a intensidade dos postes para **Lumen/Candela** quando o HDRP estiver ativo.
- Configurar `HDAdditionalLightData` nos postes: `affectVolumetricFog = true`, `volumetricDimmer = 1.4f` (cones volumétricos reais à noite) e habilitar `shadows = LightShadows.Soft` + `useRayTracedShadows = true` nos **8–12 postes mais próximos** quando Ray Tracing estiver ligado.

#### [MODIFY] `Assets/HarborPrototype/CostaVehicleBuild.cs` & `Assets/HarborPrototype/CostaVenueLighting.cs`
- Adicionar/configurar `HDAdditionalLightData` nos faróis de veículos e luzes-chave de interiores com `affectVolumetricFog = true`, `volumetricDimmer` para feixes na neblina/chuva e `useRayTracedShadows` quando RT estiver ativo.

#### [MODIFY] `Assets/HarborPrototype/HarborBlockout.cs`
- **Pintura automotiva (`Finish.Paint`)**: `smoothness = 0.86f` e `_CoatMask = 0.85f` no `HDRP/Lit`.
- **Vidros e metais**: `Finish.Metal` com `_Smoothness = 0.68f` e `Finish.Glass` com `_Smoothness = 0.95f`.
- **Asfalto / piso molhado na chuva**: `_Smoothness` entre `0.78f`–`0.90f` para refletir faróis, néon e prédios no RTR.
- **Emissivos HDRP (`MaterialNeon` e letreiros)**: configurar `_UseEmissiveIntensity = 1` e `_EmissiveIntensity` (`15`–`40` nits) para iluminar ruas e paredes no RTGI e Path Tracing.

---

## Plano de Verificação

### Compilação / Testes Automatizados
- Validar compilação C# no Unity `6000.3.29f1` (`-batchmode -quit`) sem erros de API HDRP 17.3.0.

### Verificação Manual no Unity Editor
1. Abrir `Assets/Scenes/HarborRun.unity` em **Play** (DirectX 12).
2. **Ray Tracing: Ligado | Path Tracing: Desligado:**
   - Verificar reflexos RT em poças, água, vidros e lataria de carros (`_CoatMask`).
   - Verificar rebote de cor (RTGI) de neons/emissivos e sombras suaves (Sol + 8–12 postes + faróis).
   - Verificar **God Rays** do Sol/Lua no amanhecer/entardecer, cones volumétricos nos postes à noite e **Nuvens Volumétricas**.
   - Testar alternância de Upscaler (**Desligado / STP / FSR 2**) no menu de gráficos.
3. **Path Tracing: Ligado:**
   - Verificar que o granulado desapareceu (Denoiser OptiX/OIDN + clamping `maximumIntensity` + TAA) e a cena converge limpa quando a câmera para.
