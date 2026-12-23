# Plano de Melhoria Visual HDRP: Ray Tracing, Path Tracing, Atmosfera Física e Upscaling

## Objetivo
Tornar **Ray Tracing** e **Path Tracing** visualmente impactantes e funcionais no HDRP (`Unity 6000.3.29f1` / HDRP `17.3.0`), corrigindo os bloqueios atuais que fazem o jogo parecer igual ao modo rasterizado:
1. **Asset HDRP (`HDRP_PathTracingAsset.asset`)**: `supportSSR: 0` e `supportSSGI: 0` desligam completamente reflexos e iluminação global em tempo real; `dynamicResolutionSettings` está desabilitado.
2. **Volume Profile ativo (`UltraLighting.asset`) e `DefaultSettingsVolumeProfile.asset`**: `GlobalIllumination` está desligado (`enable: 0`), `ScreenSpaceReflection` exige `minSmoothness: 0.9` (excluindo carros, asfalto molhado e metais), e o céu usa um `GradientSky` estático ignorado pelo `HarborDaylight`.
3. **Padrão de inicialização (`HarborGraphics.cs`)**: `CostaPathTracing` inicia ligado por padrão (`1`), pesando no gameplay em tempo real sem necessidade, e `ApplyHdrpRayTracing()` não configura `ScreenSpaceReflection`, `GlobalIllumination` nem `AmbientOcclusion`.
4. **Materiais e emissivos (`HarborBlockout.cs`, `HarborStreetLights.cs`)**: propriedades emissivas em HDRP (`_EmissiveColor`, `_EmissiveIntensity`) e rugosidade/verniz precisam de calibração para refletir e rebater luz no RTGI e no Path Tracing.
5. **Upscaling**: habilitar **FSR 2 / STP** nativos do HDRP com toggle no menu e preparar gancho limpo para **AMD FidelityFX FSR 3.1 + Frame Generation** (plugin externo).

> [!IMPORTANT]
> O Unity 6 HDRP (`17.3.0`) **não inclui AMD FSR 3.1 nem Frame Generation nativamente** — esses recursos exigem o plugin oficial da AMD FidelityFX (DLLs nativas + RenderPass). Este plano configura **FSR 2 e STP nativos** agora e isola uma interface/ponto de extensão para acoplar o FSR 3.1 + Frame Gen sem refatorar o `HarborGraphics`.

---

## Arquitetura Proposta

```mermaid
flowchart LR
    Menu["HarborMenu (Gráficos)"] --> Graphics["HarborGraphics"]
    Graphics -->|"RT On/Off"| VolRT["Volume Overrides (RTR, RTGI, RTAO)"]
    Graphics -->|"PT On/Off (padrão Off)"| VolPT["Volume Override (PathTracing)"]
    Graphics -->|"Upscaler (STP / FSR2)"| CamHD["HDAdditionalCameraData + DynamicResolution"]
    Graphics -->|"RT Sombras"| Daylight["HarborDaylight"]
    Daylight -->|"Sol/Clima/Hora"| SkyFog["PhysicallyBasedSky + VolumetricFog + Exposure"]
    Blockout["HarborBlockout (PBR / Emissivos)"] -->|"Smoothness + EmissiveHDRP"| Scene["Cena HDRP"]
```

---

## Mudanças Propostas

### 1. Pipeline Asset e Câmera HDRP (`HDRP_PathTracingAsset.asset` e `HarborRun.unity`)

#### [MODIFY] [HDRP_PathTracingAsset.asset](file:///d:/Costa2Antigravity/CostaLivre2/Assets/Settings/HDRP_PathTracingAsset.asset)
- Habilitar os passes necessários para Ray Tracing em tempo real e upscaling:
  - `supportSSR: 1` e `supportSSRTransparent: 1` (reflexos ray-traced em carros, poças, água e vidros).
  - `supportSSGI: 1` (iluminação global ray-traced — RTGI).
  - `supportVolumetricClouds: 0` (mantido leve) e `supportVolumetrics: 1` (já ativo, usado pelo Volumetric Fog).
  - `dynamicResolutionSettings`:
    - `enabled: 1`
    - `dynResType: 1` (Hardware/Advanced Upscaler)
    - `upsampleFilter: 5` (ou `FSR2` / `STP` selecionável via `advancedUpscalersByPriority`: `STP`, `FSR2`)
    - `minPercentage: 50`, `maxPercentage: 100`
    - `FSR2EnableSharpness: 1`, `FSR2Sharpness: 0.35`, `FSR2UseOptimalSettings: 1`.

---

### 2. Atmosfera Física e Ciclo Dia/Noite HDRP (`HarborDaylight.cs`)

#### [MODIFY] [HarborDaylight.cs](file:///d:/Costa2Antigravity/CostaLivre2/Assets/HarborPrototype/HarborDaylight.cs)
- Garantir que o `Global Volume` (ou um perfil runtime em `HarborDaylight`) possua e atualize em tempo real:
  - `VisualEnvironment`: `skyType = SkyType.PhysicallyBasedSky`, `skyAmbientMode = SkyAmbientMode.Dynamic`.
  - `PhysicallyBasedSky`: ajustar `zenithTint`, `horizonTint`, `groundTint`, `airDensity`, `aerosolDensity` e `exposure` conforme `height` (dia/crepúsculo/noite), `weather.Clouds`, `weather.Rain` e `regionSky` — fazendo com que o céu, os reflexos RT e o rebote difuso do RTGI acompanhem o horário e o clima.
  - `Fog`: habilitar `enable = true`, `enabled = true` (volumétrico `enableVolumetricFog = true`), sincronizando `albedo`, `meanFreePath` e `tint` com a névoa regional/chuva calculada no `HarborDaylight`.
  - `Exposure`: manter `Automatic` (`limitMin` ~ `-1`, `limitMax` ~ `12`) ou `Fixed` calibrado com `compensation` suave para evitar estouro ao entardecer/noite.
  - `sun.intensity`: calibrar a curva de Lux do sol no HDRP para acompanhar a intensidade real do `PhysicallyBasedSky` (ex.: `~20000`–`65000` lux ao meio-dia com céu claro, reduzindo no pôr do sol e na chuva, e luar suave à noite), garantindo que o céu e a luz direta fiquem equilibrados tanto no RT quanto no Path Tracing.

---

### 3. Controle de Ray Tracing, Path Tracing e Upscaling (`HarborGraphics.cs` e `HarborMenu.cs`)

#### [MODIFY] [HarborGraphics.cs](file:///d:/Costa2Antigravity/CostaLivre2/Assets/HarborPrototype/HarborGraphics.cs)
- **Padrões ao iniciar:**
  - `RayTracingEnabled = PlayerPrefs.GetInt("CostaRayTracing", 1) != 0;` (ligado por padrão quando suportado).
  - `PathTracingEnabled = PlayerPrefs.GetInt("CostaPathTracing", 0) != 0;` (**desligado por padrão** no gameplay, ativável no menu/foto).
- **Aplicação real no HDRP (`ApplyHdrpRayTracing()`):**
  - Configurar no `Volume.profile` da cena:
    - `ScreenSpaceReflection`: `enabled = true`, `tracing = RayCastingMode.RayTracing` (quando `rtAtivo`) ou `ScreenSpace`, `minSmoothness = 0.35f`, `smoothnessFadeStart = 0.45f`, `rayMaxIterations = 128`, `fullResolution = false` (ou `true` no preset Ultra), `denoise = true`.
    - `GlobalIllumination`: `enable = rtAtivo`, `tracing = RayCastingMode.RayTracing`, `mode = RayTracingMode.Quality` (ou `Performance` nos presets médios), `bounceCount = 2`, `denoise = true`, `fullResolution = false`.
    - `ScreenSpaceAmbientOcclusion`: `intensity = 0.65f`, `rayTracing = rtAtivo`, `denoise = true`.
    - `PathTracing`: `enable = ptAtivo`, `maximumSamples = 64` (ou `128` para equilíbrio em tempo real), `minimumDepth = 1`, `maximumDepth = 4`, `skyImportanceSampling = true`.
- **Câmera HDRP e Upscaling (`HDAdditionalCameraData`):**
  - Obter ou adicionar `HDAdditionalCameraData` na câmera principal (`camera.TryGetComponent` / `AddComponent`).
  - Habilitar `hdCameraData.allowDynamicResolution = upscalerAtivo` e `hdCameraData.allowDeepLearningSuperSampling` / `allowFidelityFX2SuperResolution` (ou `DynamicResolutionHandler.SetDynamicResolutionScaler`), alternando entre **Off / STP / FSR 2**.
  - Criar um enum/método isolado (`HdrpUpscalerMode { Off, STP, FSR2, FSR3External }`) para que o futuro plugin **AMD FidelityFX FSR 3.1 + Frame Gen** se integre apenas preenchendo esse gancho.

#### [MODIFY] [HarborMenu.cs](file:///d:/Costa2Antigravity/CostaLivre2/Assets/HarborPrototype/HarborMenu.cs)
- Atualizar o botão de **Upscaler / FSR** no menu de gráficos para alternar entre **Desligado / STP / FSR 2** no HDRP (mantendo o texto claro sobre FSR 2 nativo e suporte futuro a FSR 3.1).

---

### 4. Materiais PBR, Pintura Automotiva, Asfalto Molhado e Emissivos (`HarborBlockout.cs` e `HarborStreetLights.cs`)

#### [MODIFY] [HarborBlockout.cs](file:///d:/Costa2Antigravity/CostaLivre2/Assets/HarborPrototype/HarborBlockout.cs)
- **Pintura de veículos (`Finish.Paint`)**: aumentar `smoothness` para `0.86f` e adicionar `_CoatMask` (`0.85f`) no `HDRP/Lit` (efeito verniz automotivo refletindo céu e postes no RTR).
- **Vidros e metais**: garantir `Finish.Metal` com `_Smoothness = 0.68f` e `Finish.Glass` com `_Smoothness = 0.95f`.
- **Asfalto / piso molhado na chuva (`HarborBlockout.Escala.cs` / `Surface`)**: garantir que `_Smoothness` chegue a `0.78f`–`0.90f` nas poças/pista molhada para refletir faróis, néon e edifícios com RTR.
- **Emissivos HDRP (`MaterialNeon` e letreiros)**: além de `_EmissiveColor`, configurar `_UseEmissiveIntensity = 1` e `_EmissiveIntensity` (ex.: `15`–`40` nits/EV compensado) para que o néon e as janelas noturnas iluminem o entorno no RTGI e no Path Tracing.

#### [MODIFY] [HarborStreetLights.cs](file:///d:/Costa2Antigravity/CostaLivre2/Assets/HarborPrototype/HarborStreetLights.cs)
- Escalar a intensidade dos postes e faróis quando o HDRP estiver ativo (unidade em Lumen/Candela em vez de escala URP) para que a iluminação noturna apareça com força correta no RTGI e no Path Tracing.

---

## Plano de Verificação

### Verificação no Unity Editor (Manual)
1. Abrir `Assets/Scenes/HarborRun.unity` no Unity Editor (`6000.3.29f1`) e entrar em **Play** com DirectX 12.
2. Verificar no **Console** que não há erros de compilação nem warnings de componentes ausentes na câmera/luz.
3. Com **Ray Tracing: Ligado** e **Path Tracing: Desligado**:
   - Conferir reflexos em tempo real na lataria dos carros, água e poças de chuva.
   - Conferir rebote de cor (RTGI) nas paredes próximas ao chão/néon e sombras nítidas do sol.
   - Testar alternância do upscaler (**STP / FSR 2 / Off**) no menu de gráficos e observar ganho de FPS/nitidez.
4. Com **Path Tracing: Ligado**:
   - Conferir iluminação global multi-rebote, sombras suaves reais de área/sol e reflexos completos, além da troca dinâmica de hora do dia (manhã, pôr do sol, noite).
