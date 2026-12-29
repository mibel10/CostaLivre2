# PROGRESS — Costa Livre 2

## 24/12 — Melhoria visual HDRP (`docs/plano-melhoria-visual-hdrp.md`) — Código concluído

- **Já estava configurado no repositório**: `com.unity.rendering.denoising` `1.0.5` e `com.unity.modules.amd` `1.0.0` em `Packages/manifest.json` (+ `packages-lock.json`), define `ENABLE_UNITY_DENOISING_PLUGIN` no `Standalone` em `ProjectSettings/ProjectSettings.asset`, e `Assets/Settings/HDRP_PathTracingAsset.asset` com `supportSSR`, `supportSSRTransparent`, `supportSSGI`, `supportVolumetrics`, `supportVolumetricClouds`, `supportRayTracing`, `supportedRayTracingMode: 3` e `dynamicResolutionSettings` (`STP` e `FSR2`, `50–100%`, nitidez FSR 2 `0.35`).
- **Gerenciador RT/PT/Upscaling e menu**: criado `CostaHdrpRayTracing.cs` (+ `.meta` GUID `8f4e2a91c7d34b6891a5e0f3c2b7d419`) com Volume global dedicado (`priority = 100f`) para RTGI, RTR, RTAO, `ContactShadows`, `PathTracing` (OptiX/OIDN protegido por `ENABLE_UNITY_DENOISING_PLUGIN`, clamping `maximumIntensity = 8f`, `skyImportanceSampling = On`), `ACES`, `Bloom`, `ChromaticAberration`, `TAA` e `HdrpUpscalerMode` (`Off` / `STP` / `FSR2` / gancho `FSR3External`). Integrado em `HarborGraphics.cs` (`CostaPathTracing` desligado por padrão, `SombrasDePoste` ativo no HDRP, orçamento `StreetLightBudget` expandido para até `48` luzes com RT) e alternância `Off / STP / FSR 2` em `HarborMenu.cs`.
- **Atmosfera física, God Rays e nuvens**: `HarborDaylight.cs` cria Volume global dedicado (`priority = 50f`) com `VisualEnvironment` (`SkyType.PhysicallyBased`), `PhysicallyBasedSky`, `Exposure` automática, `Fog` volumétrico (`anisotropy = 0.65f`, `volumetricFogBudget = 0.5f`, `maxFogDistance = 450f`), `VolumetricClouds`, curva de Lux física do Sol/Lua e `ConfigurarRayTracing` com `affectsVolumetric`, `volumetricDimmer = 1.6f`, `semiTransparentShadow`, `numRayTracingSamples = 2` e `filterTracedShadow`.
- **Luzes RT e materiais PBR/emissivos**: `HarborStreetLights.cs` expandido para `MaxLights = 48` em Lumen com `volumetricDimmer = 1.4f` e sombras RT nos até `10` postes mais próximos; `CostaFarolLocal.cs`, `CostaVehicleBuild.cs` e `CostaVenueLighting.cs` adaptados para Lumen + `affectsVolumetric` + sombras RT quando ativo; `HarborBlockout.cs` calibrado no HDRP com verniz automotivo (`Finish.Paint` `smoothness = 0.86f`, `_CoatMask = 0.85f`), `Finish.Metal = 0.68f`, `Finish.Glass = 0.95f`, asfalto molhado (`0.78f–0.90f`) e neon emissivo (`28` nits).
- **Validação e limitações**: assinaturas verificadas diretamente nos fontes do HDRP `17.3.0` (`Unity 6000.3.29f1`), `validar_meta_unity.py Assets` (**1.385** metadados válidos e únicos) e checagem estática de sintaxe nos 9 arquivos. Compilação em batchmode e verificação visual em **Play (DX12)** não foram executadas localmente a pedido do usuário (para não travar o laptop); validação final aguarda abertura no Editor.

## 27/12 — Mundo Aberto Vivo & Contratos Emergentes (4 Lotes · Protocolo 63) — Concluído

- **4 commits atômicos em `origin/main`** (`ffce3632`, `da236959`, `c9378e25` + Lote 4), promovendo `CostaSession.Protocol` de `62` para **`63`**, preservando zero-GC, perfil leve no Android, autoridade do host no multiplayer e retrocompatibilidade de saves:
  1. `ffce3632` — **Lote 1 (Núcleo Puro Zero-GC & Persistência)**: criado `CostaContratosEmergentes.cs` (+ `.meta` GUID `8e3f4a1b2c9d4e7f8a1b2c3d4e5f6a71`) com `CostaCacaRecompensasCore` (8 fugitivos nos 4 bairros, vivo `100% + 20%` vs neutralizado `60%`), `CostaExportacaoPortuariaCore` (5 carros rotativos, Impecável `>= 90%` `+25%`, piso `35%`, combo `+10%` até `+50%`), `CostaEncontrosRua2Core` (4 cenários 3D, `Ajudar` vs `Saque/Confronto`), `CostaMundoVivoNet` + `ValidarQuadro` (NaN-safe), `CostaContratosSave` e `CostaContratosHudCache` (0 B GC); campo opcional `contratosEmergentes` em `CostaLedger.Account`; `.csproj` de `Gta6AaaaSmokeTests`, `LiberdadeSmokeTests` e `MarePercursoTests` atualizados; suíte `TestarContratosEmergentes` em `Gta6AaaaSmokeTests`.
  2. `da236959` — **Lote 2 (Protocolo 63 Autoritativo)**: `CostaSession.Protocol` promovido para **`63`**, `mundoVivo` adicionado em `CostaSession.Frame`, criado `CostaSessionContratos.cs` (+ `.meta` GUID `9f4a5b2c3d1e4f8a9b2c3d4e5f6a7b82`) com tick autoritativo, validação estrita de distância/integridade/estado, recibos sem duplicidade por `peer.ResumeKey`, limpeza `quadroMundoVivoHost = null` quando ocioso, pagamento via `ledger.RegistrarServico` e `RaiseHeat` quando aplicável.
  3. `c9378e25` — **Lote 3 (Mundo 3D, Quadro no Porto, Encontros 2.0 & Pausa)**: `CostaStreetEncounters.cs` integrado ao `CostaEncontrosRua2Core` (com sync remoto); exposto `CostaVehicle.IntegridadeVisual01`; criado `HarborRun.ContratosEmergentes.cs` (+ `.meta` GUID `a05b6c3d4e2f4a9b8c3d4e5f6a7b8c93`) com quadro físico no Porto (`14.5, 22.5`), zona iluminada de entrega (`22.5, 12.0`, luzes só em PC/Xbox), pool 3D fixo para Fugitivo/Exportação/Encontros 2.0, bloqueio com chat/menu/morte/campanha e `LiberarContratosEmergentes()`; botão opcional `Contratos` na linha inferior da Pausa em `HarborMenu.cs` (zero mudança de altura de layout).
  4. **Lote 4 (Radar, HUD Zero-GC, Rádio, Trilha & Háptica)**: `CostaMap.cs` com `BountyTargetPoint`, `ExportVehiclePoint`, `ExportDockPoint` e `StreetEncounterPoint` no minimapa, bússola e mapa completo (respeitando `reduzirMovimento`); `HarborHud.DrawRun` com parâmetros opcionais `faixaContrato`/`progressoContrato`/`destaqueContrato` na `SafeArea` (alto contraste TV e Android); `CostaCartaoMissao`, manchetes no `CostaRadio`, escalada da `CostaTrilhaDinamicaCore` em contratos com procura e háptica.
- **Validação (zero Unity local)**: 12 bancadas `.NET` (`Gta6AaaaSmokeTests`, `NetworkSmokeTests`, `HudSmokeTests`, `RadarSmokeTests`, `InterfaceRebornSmokeTests`, `PursuitSmokeTests`, `SaveSmokeTests`, `CityEventsSmokeTests`, `AudioVeiculosSmokeTests`, `PaisagemSonoraSmokeTests`, `VehicleSmokeTests`, `CombatSmokeTests`), `node --check Server/relay/relay.mjs`, `validar_meta_unity.py Assets` (**1.374** GUIDs únicos) e auditoria estática Python (`Protocol = 63`, chaves/parênteses balanceados, zero marcas antigas).
- **Limitações**: quebra intencional de protocolo (`62 → 63`); inspeção visual/sonora, física de captura/entrega, quadro no Porto em cena e sessão real **host + cliente** aguardam build/Player em hardware (registrado em `PENDENCIAS.md`).

## 25/12 — Varredura 360° de Bugs & Polimento Cirúrgico (3 Lotes · Protocolo 62) — Concluído

- **3 commits atômicos em `origin/main`** (`20b692a8`, `2187e69f`, `f9058bcd`), preservando `CostaSession.Protocol = 62`, zero novos `.cs`/`.meta` e perfil leve do Android:
  1. `20b692a8` — **Lote 1 (Vazamentos, Isolamento Online, Bolsa 3D, Chat & Benchmark)**: `LiberarGameplayGta6()` conectado em `HarborRun.LimparCenaAoDestruir()`; `matFitaCenaCrime` cacheado com fallback seguro (`URP/Unlit → Unlit/Color → Sprites/Default`) e destruído em `LiberarPolimentoAaaa()`; visibilidade da `bolsaProp3D` corrigida para respeitar `car == null || PortadorBolsa.Parceiro`; `ResetBypassVeicular()` ao entrar online e bloqueio de bypass/polícia tática solo em `session.Online` (inclusive como host); cooldown `25 s` e trava solo no comboio (`R`); bloqueio de atalhos com `chatOpen == true`; Câmera Cinema isolada para P1; háptica `GearShift`/`GlassCrunch` respeitando menu/sliders; cancelamento do Benchmark Visual com botão `B` no controle.
  2. `2187e69f` — **Lote 2 (Pausa/Desconexão, PTT, Roda 2P & Curva P2)**: `CostaAudioDirector.CancelarPttPendente()` + `AtualizarFechamentoPtt(permitirSom)` acionados em `SilenciarAmbiencia()` e `OnApplicationPause(true)` (junto com `score?.PausarStems()`); `HandleHudDeviceChange` cancela Roda Radial/slow-mo antes de congelar a desconexão solo; `RestaurarDoFoco()` protege `desconexaoControle.PausaAutomatica`; `LimparCenaAoDestruir()` restaura `Time.timeScale = 1` se pausado por desconexão; retomada com `A` retorna naquele frame evitando pulo/freio involuntário; Roda Radial isolada para controle P1 e bloqueada com `chatOpen`; `HarborRunSplitScreen.cs`, `HarborRun.ProfissoesP2.cs` e `HarborRunUltimoDeposito.cs` passam `menu.CurvaCamera` (e `InverterY` no *Último Depósito*).
  3. `f9058bcd` — **Lote 3 (HUD GTA VI & Zero-GC)**: `DesenharHudGta6()` refatorado com preservação de `GUI.color`, `SafeAreaFitter.AreaDaTela`, cartões escuros contrastados (`DesenharCartaoGta6`) respeitando Alto Contraste da TV, chip `Disfarçado (-60% visão)` reposicionado sem colidir com estrelas/despacho e suporte completo ao controle Xbox (`D-Pad →/←/↓/↑`); Zero-GC em `CostaCartaoMissao` (`tituloCaixaAlta` pré-calculado em `Exibir`) e `CostaRodaRadial` (cache de `dicaRadio` e `dicaInferior`).
- **Validação (zero Unity local)**: 12 bancadas `.NET` aprovadas com `EXIT=0` — `Gta6AaaaSmokeTests` (Lotes 1–4 + Integrações + Trilha/Despacho/Xbox), `PursuitSmokeTests` (`42.477` + `92.500`), `NetworkSmokeTests` (`96.465`; `0 B`), `HudSmokeTests` (`628.869` + `78` [0 B] + `9` + `5`), `InterfaceRebornSmokeTests` (Xbox `43.081` / Android `52.813` / Padrão `42.952`), `CameraSmokeTests` (`50.276` + `27.082` + `79.072`), `AudioVeiculosSmokeTests` (`195.947`; `0 B`), `PaisagemSonoraSmokeTests` (`174.000` + `13`), `CombatSmokeTests` (`249` + `3.129` + `256` + `2.889`), `VehicleSmokeTests` (`53.395`), `SaveSmokeTests` (PASS) e `CampaignSmokeTests` (`671`). Também aprovados `validar_meta_unity.py Assets` (**1.371** GUIDs únicos), `node --check Server/relay/relay.mjs` e `check_cs.py` (`BALANCE_OK=True` nos 8 arquivos, `Protocol = 62`, zero marcas antigas).
- **Limitações**: validação visual, háptica real, desconexão física com Roda Radial aberta e sessão host+cliente permanecem pendentes em `PENDENCIAS.md`.

## 25/12 — Trilha Dinâmica Interativa, Rádio Policial Vivo (Protocolo 62) & Pacote Console Xbox (4 Lotes) — Concluído

- **4 commits atômicos em `origin/main`** (`9db26a82`, `dc9caf48`, `15b4e74b`, `5820aa00`), preservando zero-GC, perfil leve no Android, autoridade do anfitrião no multiplayer e promovendo `CostaSession.Protocol` de `61` para **`62`**:
  1. `9db26a82` — **Lote 1 (Núcleo Puro Zero-GC)**: criado `CostaTrilhaEDespacho.cs` (+ `.meta`, GUID `7c4e9b2a1d8f4a639e50c3f1b8d2a749`) com `CostaTrilhaDinamicaCore` (5 camadas + 3 stingers + convivência Rádio FM + teto de 2 vozes no Android), `CostaDespachoPolicial` / `CostaDespachoNet` (validação estrita, cooldown anti-spam e formatação PT/EN com 6 setores reais), `CostaControleXbox` (curvas `Linear`/`Precisa`/`Ágil` + trava suave `LT` exclusiva do solo) e `CostaDesconexaoControle` (solo pausa / online avisa). Suíte `TestarTrilhaDespachoXbox` adicionada em `Gta6AaaaSmokeTests` (0 B alocados pós-aquecimento).
  2. `dc9caf48` — **Lote 2 (Áudio Procedural & HUD)**: `CostaScore.cs` ganhou 5 loops sincronizados em fase (`118 BPM`, `4,0678 s`, `22.050 Hz` PC/Xbox e `11.025 Hz` Android) + 3 stingers curtos roteados em `CostaAudioMix.Canal.Musica` (geração PCM sob demanda e pausa com volume zero); `CostaAudioDirector.cs` ganhou 4 clipes táticos (squelch padrão/urgente/limpo/fechamento PTT), `TickDespachoSolo`, `AplicarDespachoRemoto` e cache zero-GC `TextoDespachoAtual`; `CostaRadio.cs` recebeu `fatorTrilha` (abafamento suave `0,25×` em `3★+`/tiroteio) e nome real do setor em `BuildLiveBulletin`; `HarborHud.cs` exibe faixa tática `[RÁDIO PM]` / `[DISPATCH]` com cache zero-GC; `CostaPoliceSystem.cs` expôs `HelicopteroAtivo` e `CategoriaDeEstilo`.
  3. `15b4e74b` — **Lote 3 (Protocolo 62 Autoritativo)**: `CostaPoliceFrame` recebeu `CostaDespachoNet despacho` validado em `CostaPerseguicaoRegras.ValidarQuadroPolicial`; `CostaSession.Protocol` promovido para **`62`**; `CostaSessionPit.cs` calcula e replica autoritativamente o despacho do alvo (incluindo `FugaConfirmada` ao escapar); `HarborRun.cs` consome `session.DespachoPolicialAtual` via `AplicarDespachoRemoto` e limpa em `ResetDespacho()`; 4 `.csproj` (`Pursuit`, `CoopHeist`, `Heist`, `Liberdade`) atualizados com `CostaTrilhaEDespacho.cs` e 6 novos asserts em `PursuitSmokeTests`.
  4. `5820aa00` — **Lote 4 (Pacote Console Xbox)**: `HarborMenu.cs` persiste `TrilhaDinamica` (`CostaTrilhaDinamica`), `CurvaCamera` (`CostaCameraCurva`, padrão `Precisa`) e `TravaMiraSolo` (`CostaTravaMiraSolo`), com encaixe sem sobreposição em Áudio e Controles (PC/Xbox/Android) e rodapé TV com `CostaPadBindings.DesenharIcone` (`[A]/[B]/[LB]/[RB]`); `CostaAssistenciaMira.cs` e `HarborRunChaos.cs` conectam `CostaControleXbox.ModelarCamera` e trava suave opcional `LT` (`0,18 s`, cone `9°`, `Physics.Linecast`, 100% bloqueada online); `CostaSpatialAudio.cs` e `CostaEffects.cs` liberam orçamento pleno de áudio espacial no Xbox solo (reduzindo apenas no Android, pressão de memória ou tela dividida); `HarborRun.cs` integra `CostaDesconexaoControle` com modal `[A]` em solo e faixa não-bloqueante em online.
- **Validação (zero Unity local)**: `Gta6AaaaSmokeTests` (Lotes 1–4 + Integrações + Trilha/Despacho/Xbox: PASS, 0 B GC), `PursuitSmokeTests` (`42.477` + `92.500`), `CoopHeistSmokeTests` (`12` checks), `HeistSmokeTests` (PASS), `NetworkSmokeTests` (`96.465`; `0 B`), `HudSmokeTests` (`628.869` + `78` [0 B] + `9` + `5`), `AudioVeiculosSmokeTests` (`195.947`; `0 B`), `PaisagemSonoraSmokeTests` (`174.000` + `13`), `CameraSmokeTests` (`50.276` + `27.082` + `79.072`), `InterfaceRebornSmokeTests` (Xbox `43.081` / Android `52.813` / Padrão `42.952`), `validar_meta_unity.py Assets` (**1.371** metadados com GUIDs válidos e únicos) e auditoria estática Python (`BALANCE_OK=True` nos 15 arquivos, `Protocol = 62`, zero marcas antigas).
- **Limitações**: quebra intencional de protocolo (`61 → 62`); qualidade sonora real dos stems/stingers/squelch, trava suave `LT`, desconexão física do controle no Xbox Dev Mode, áudio espacial pleno sob carga real e sessão host+cliente aguardam build/Player em hardware.

## 24/12 — Polimento Xbox & PC (4 Lotes · Protocolo 61) — Concluído

- **4 commits atômicos em `origin/main`** (`b935634d`, `679d9145`, `7fcae4fc`, `21759103`), preservando `CostaSession.Protocol = 61`, autoridade do host no multiplayer, perfil leve do Android e zero novos arquivos `.cs`/`.meta`:
  1. `b935634d` — **Lote 1 (Háptica P1/P2 + Inverter Y + ADS + FOV base)**: envelopes de `GearShift`, `CaliberHeavy`, `CobbleRoad` e `GlassCrunch` implementados em `CostaHaptics.Envelope`; `CostaHaptics hapticsP2` dedicado ao `secondPad` em tela dividida (tiros, pouso, motor/derrapagem e colisão no `carroP2`, com parada limpa em foco/pausa/saída); helpers puros em `CostaControlesHud.cs`; `InverterY`, `SensibilidadeMira` (`0,35–1,50`) e `FovBase` (`56°–84°`) persistidos em `HarborMenu.cs` e aplicados a P1 e P2 (`HarborRun.cs`, `HarborRunChaos.cs`, `HarborRunCameraViaria.cs`, `HarborRunSplitScreen.cs`, `HarborRun.ProfissoesP2.cs`).
  2. `679d9145` — **Lote 2 (Badges Xbox/PlayStation, Roda Radial & Som de Foco)**: `CostaPadBindings.PlayStation` + ícones circulares coloridos de `×`, `○`, `□`, `△` e pílulas `L1/R1/LB/RB`; `CostaRodaRadial` exibindo setas direcionais (`←/↑/→/↓`), rótulo real (`LB`/`L1`) e alto contraste na TV; `HarborRun.GuiaDeControles` renderizando mini-pílulas coloridas no controle; `CostaUi.FocusMoved` ligado a `CostaUiClickAudio.PlayFocus` (roteado em `CostaAudioMix.Canal.Interface`); abas `L1/R1` dinâmicas e ícones no PC em `HarborMenu.DrawPadBindings`.
  3. `7fcae4fc` — **Lote 3 (QoL de PC)**: `Janela` / `Sem bordas` / `Tela cheia exclusiva`, seletor de resolução (`>= 960×540`) com persistência em `CostaResolucaoL`/`CostaResolucaoA`, atalho global `Alt+Enter` no desktop e opção `Silenciar em 2º plano` integrada em `CostaAudioMix.DefinirSilencioSegundoPlano`.
  4. `21759103` — **Lote 4 (Xbox Qualidade Desktop + Diagnóstico Completo)**: `HarborGraphics.SetupPipeline()` passou a usar o renderer desktop (`PC_Renderer` via `Medium_RPAsset`) no Xbox com gating `XboxQualidadeDesktop` — **Qualidade (30 FPS)** libera volumetria, sombras desktop, SSAO, lente de cena e detalhe do céu quando sem pressão de memória e em solo, enquanto **Desempenho (60 FPS)** e tela dividida permanecem no orçamento leve (`useSRPBatcher = false` preservado em UWP); painel completo de métricas (FPS, P95/P99, CPU/GPU, Memória Unity, GC, status adaptativo) habilitado no Xbox em `HarborMenu.DrawGraphicsDiagnostics` (eliminando a sobreposição de texto no layout simplificado).
- **Validação (zero Unity local)**: `Gta6AaaaSmokeTests` (Lotes 1–4 + Integrações: PASS), `PerfisVisuaisSmokeTests` (50.524), `FotografiaSmokeTests` (120.000 + 203.940), `CameraSmokeTests` (50.276 + 27.082 + 79.072), `HudSmokeTests` (628.869 + 78 [0 B] + 9 + 5 novos de Polimento PC/Xbox), `InterfaceRebornSmokeTests` (Xbox 43.081 / Android 52.813 / Padrao 42.952), `LuzTests` (537.495; 0 B fotografia) e `validar_meta_unity.py Assets` (**1.370** metadados com GUIDs válidos e únicos).
- **Limitações**: uso real de RAM/GPU no Xbox One/Series Dev Mode no modo Qualidade, comportamento de `ExclusiveFullScreen`/`Alt+Enter`/Alt+Tab no Windows/Linux, e vibração física simultânea em 2 controles aguardam validação em hardware.

## 24/12 — Upgrade Gráfico Arcade / Solar Ultra-Vibrante (Zero Perda de FPS · Protocolo 61) — Concluído

- **3 commits atômicos em `origin/main`** (`e5d1c3a8`, `dfffa73e`, `9b71e659`), sem novos passes, sem novas texturas, sem amostras adicionais de depth/sombra/ruído, zero novos `.cs`/`.shader`/`.meta`, `CostaSession.Protocol = 61` preservado e Bloom mantido 100% desligado no Android, Preset Baixo (`0–1`), `Extreme`, pressão `>= 3` e `ReduzirClaroes`:
  1. `e5d1c3a8` — **Lote 1 (Pós-Processamento Solar, TAA CAS & Volumetria Real)**: `CostaArteUrpTropical.Para` recalibrado para visual Arcade / Solar Ultra-Vibrante (NaN-safe); blend elevado de `0,25` para `0,65` em `HarborGraphics.ApplyWeatherVolume` reforçando `haloDoClima` somente quando `cor.Halo > 0f`; `taa.contrastAdaptiveSharpening = 0.28f`; `AnisotropicFiltering.Enable` a partir de `TextureQuality >= 1`; `_CostaGodRayWeight` e `_CostaConeDensity` finalmente lidos e aplicados em `CoastalAtmosphere.shader` (`LampScattering` e `Lighting`) com zero amostras extras.
  2. `dfffa73e` — **Lote 2 (Céu Azul-Royal, Sol/Luar, Mar Turquesa & Letreiros)**: `HarborDaylight.cs` com zênite azul-royal (`0.06, 0.34, 0.92`), pôr-do-sol violeta-coral intenso, sol (`1.54 → 1.78`) e luar (`0.26 → 0.34`) mais brilhantes, exposição (`0.36 → 1.24`) e `reflectionIntensity` `1.22x` (teto `1.5f`); `CoastalSky.shader` com disco/halo solar e bordas de nuvem mais luminosas (zero `Noise()` extra); `CoastalWater.shader` com plataforma turquesa vibrante, brilho solar reforçado e reflexo do céu (`fresnel * 0.88h`); `CostaLetreiroNoturno.shader` (`target 2.0`) com tubos mais luminosos (`0.16h * centro + 0.88h * tubo`).
  3. `9b71e659` — **Lote 3 (Lataria Polida, Verniz Perolado & Poças Espelhadas)**: `HarborBlockout.cs` (`Finish.Paint`: smoothness `0.74 → 0.88`, metallic `0.10 → 0.24`, bumpScale `0.085 → 0.045`; `Metal`: `0.46 → 0.68`; `Glass`: `0.92 → 0.96`; `VidroPredio`: `0.91 → 0.95`); `CostaLuzDetalhe.ReflexoDaPintura` reforçado em metálica/perolizada preservando fosca e `BrilhoDoVerniz`; `CostaVernizVeicular.hlsl`/`.shader` com filme perolado `peso * 0.85h` e verniz mínimo `0.82h / 0.96h`; `CoastalPuddle.shader` com reflexo `0.38h + fresnel * 0.58h` e brilho de poste noturno mais quente (máscara física e gating SSR preservados).
- **Validação (zero build Unity local)**: `Gta6AaaaSmokeTests` (Lotes 1–4 + Integrações: PASS, com novos asserts da paleta Solar/NaN-safety), `FotografiaSmokeTests` (120.000 + 203.940), `PerfisVisuaisSmokeTests` (50.524), `OpticaSmokeTests` (60.000 [0 B] + 165.976 + 168.000), `OficinaVisualSmokeTests` (20.645), `LuzTests` (EXIT=0 via `UnityManagedDir` em `6000.3.29f1`), `validar_meta_unity.py Assets` (**1.370** metadados com GUIDs válidos e únicos) e auditoria estática Python (`PROTOCOL=61`, zero marcas antigas, `_CostaGodRayWeight`/`_CostaConeDensity` presentes, chaves e parênteses balanceados em todos os 12 arquivos; diferença em `CoastalWater.shader` confirmada apenas em comentário `[0,1)`).
- **Limitações**: aparência visual final, compilação real dos shaders no driver (DX11/Vulkan/GL) e confirmação de FPS sustentado em hardware aguardam Player/build no CI (Windows HD 4400 + GPU dedicada, Android físico e Xbox).

## 24/12 — Polimento de O Preço da Liberdade · Onda 2 (12 Capítulos Restantes · Protocolo 61) — Concluído

- **3 commits atômicos em `origin/main`** (`8578382d`, `ef5d66aa`, `633fdb30`), preservando `CostaSession.Protocol = 61`, `edicaoEtapas = 3`, zero novos `.cs`/`.meta`, zero quebra de saves/checkpoints/desvios/finais e zero compilação Unity local:
  1. `8578382d` — **Lote 1 (Base Compartilhada + Ato 1 · Caps. 1–4)**: `alertaPortaoAlternativo` em `CostaCampaign.Stage`, conclusão limpa generalizada (`ConclusaoLimpaDaFuga`/`ChegouLimpoAoFechamento`) aplicada ao solo, host individual, `CostaSessionHistoriaEmGrupo` e `CampanhaCompartilhada`; Cap. 1 concentra confronto no cofre (`entrada_eletronicos`: `3 → 2`), rótulo claro na bifurcação do táxi e 2 falas contextuais da passageira em trânsito; Cap. 2 destaca nomes da prefeitura e desvio *Maré de Tinta*; Cap. 3 traz 2 falas de Nando no carro ligando seu depoimento ao mirante; Cap. 4 zera `wantedStars` no `Levar` e fecha em `"calado"` sem patrulha forçada.
  2. `ef5d66aa` — **Lote 2 (Meio da Campanha · Caps. 6–10)**: Cap. 6 diferencia os dois terminais da torre (`terminal_escritorio_2` chave de acesso, `terminal_escritorio_5` transferências); Cap. 7 dramatiza o dilema barco vs carga na marina; Cap. 8 diferencia as vias do apagão (`desvio_oeste` `< 45 km/h` silenciosa com `0★` vs `desvio_leste` rápida com `alertaPortaoAlternativo = 3`) e fecha limpo em `"vertice"`; Cap. 9 traz pistas do registro e da gravação sem antecipar `"Bento"` antes de Lia; Cap. 10 alterna o GPS da van isca (`z <= 330`) para a escolta (`z > 330`) com avisos únicos no solo e na réplica.
  3. `633fdb30` — **Lote 3 (Clímax · Caps. 13–15)**: Cap. 13 alivia ondas do hospital (`entrada_hospital`: `4 → 2`, `enfermaria_hospital`: `3 → 2`) e adiciona status zero-GC de ritmo da testemunha por faixa de distância; Cap. 14 introduz `AliadosNoMirante`/`ResumoDoMirante` e renderização 3D determinística (`CriarAliadoDaCampanha`, `aliadosEmCena`) de Nando, Célia, Lia e Rui ao lado da Duda no mirante; Cap. 15 dá efeito autoritativo a cada aliado (`Testemunhas`: `-1` guarda com piso `>= 2`; `Nando`: `FatorCadenciaGuardas = 1.25f` no solo e no host; `Chefes do Porto`: `-1` estrela em `curva_pier` preservando a fuga final `>= 2★`), exibe até 2 aliados em apoio seguro no píer e destaca a perseguição final.
- **Validação (zero Unity local)**: `CampaignSmokeTests` (**671 verificações puras**, `3.439` estados, `1.408` chegadas a final — incluindo `TestarPolimentoAto1`, `TestarPolimentoMeio` e `TestarPolimentoClimax`), `NetworkSmokeTests` (**96.465 checagens**; `0 B` alocados após aquecimento), `Gta6AaaaSmokeTests` (**Lotes 1–4 + Integrações: PASS**), `validar_meta_unity.py Assets` (**1.370** metadados com GUIDs válidos e únicos), `validar_vozes.py` (**74** falas / **37** cenas, **88** WAV vinculados; `VOZES_EXIT=0`) e auditoria estática Python (`AUDIT_ERRORS=0`, `PROTOCOL=61`, zero marcas antigas introduzidas).
- **Limitações**: `SessionIntegrationTests/CampanhaCompartilhada` foi atualizado para `ConclusaoLimpaDaFuga`, mas continua exigindo DLLs do Player compilado (`-p:UnityManagedDir`); inspeção visual das falas, dos aliados no mirante/píer e das rotas em sessão real host+cliente aguardam build/Player em hardware.

## 24/12 — Polimento Real & Fechamento de Integrações (`main` · Protocolo 61) — Concluído

- **4 commits atômicos em `origin/main`** (`dbb610c8`, `8a60cdf0`, `48e8c134`, `aeea9400`), mantendo `main` 100% URP, gating leve no Android/Super Batata, GUIDs `.meta` preservados e zero compilação Unity local:
  1. `dbb610c8` — **Lote 1 (Visual URP)**: `HarborAtmosphereFeature.AtualizarVolumetria(...)` conectado em `HarborGraphics.ApplyWeatherVolume` (`!Application.isMobilePlatform && !Extreme && Preset >= 2 && PressaoGrafica < 2`), adaptação ocular ajustada sem sobrescrever o alvo de `CostaFotografia.Exposicao`, sujeira veicular com cache zero-GC em `CostaVehicle.Suspensao.cs`, rádio externo refletindo `car.GlassMask != 0 || vehicleMotion?.Active == true` e override de hora/chuva do Benchmark Visual em solo (bloqueado em sessão online).
  2. `8a60cdf0` — **Lote 2 (Veículos & Protocolo 61)**: `CostaSession.Protocol` promovido para **`61`** replicando estado cosmético veicular (`sj`, `bf`, `bk`, `fi = 1f`) com validação finita/`[0..1]` em `MovimentosDosAssentosValidos`, sync autoritativo no tick `hostCars[i]` e no motorista remoto, cache `renderersRodas` zero-GC e `ResetarCosmeticos()` em `CostaVehicleCombat.ResetCombat()`, além de `AtualizarDetalhesMecanicos`, `EstagioFumacaAtual`, `farolIgnicaoAplicado` em `AplicarLuzNaLente` e `CostaEffects.PulsoBackfire`. Stub `Tools/NetworkSmokeTests/CenaDeRede.cs` atualizado.
  3. `48e8c134` — **Lote 3 (HUD, Minimapa 3D, Roda Radial & Cartão de Missão)**: `HarborHud.DrawRun` recebeu `velocidadeVeiculo` opcional com inclinação 3D suavizada (respeitando `reduzirMovimento`) e cache `0,5 s` de `CostaHudSempreVisivel`; `CostaRodaRadial` ganhou seleção por analógico direito, legenda `LB`/`Alt` e `Liberar()` (também em `CostaCartaoMissao`); `LB` segurado `> 0,22 s` abre a Roda Radial no controle (toque curto troca para arma anterior sem disparo duplo); `V` segurado `> 0,30 s` alterna Câmera Cinema (toque curto troca ombro); `ExibirCartaoMissaoConcluida` conectado em `HarborRunCampaign.cs`, `HarborRun.Dia23Corridas.cs` e `HarborRun.Dia23Missoes.cs`.
  4. `aeea9400` — **Lote 4 (Game Feel, Balística, Queda & Destruição Reativa)**: `PulsarDisparo()` aciona `effects.EjetarCapsulaEFumaca(...)` em PC/Xbox; `ResolveParkourLanding` aciona `playerBody.AvaliarRolamentoQueda(fall)` e aplica `FatorAmortecimentoQueda` no solo (anfitrião autoritativo intocado no online), com `playerBody.AvancarRecuperacao(dt)` no tick; `CostaCity.cs` marca postes com `TipoProp.Poste` e adiciona `Hidrante(...)` esparso/determinístico (`BlockHash % 7 == 0`) com `TipoProp.Hidrante`.
- **Validação (zero Unity local)**: `Gta6AaaaSmokeTests` (Lotes 1–4 + Integracoes expandidas: PASS), `CombatSmokeTests` (249 + 3.129 + 256 + 2.889), `LocomocaoSmokeTests` (56.427; 0 B), `NetworkSmokeTests` (96.465; 0 B), `HudSmokeTests` (628.869 + 78 [0 B] + 9), `RadarSmokeTests` (315.109 + 476 [0 B]), `VehicleSmokeTests` (53.395), `ChassiSmokeTests` (2.750.382; 0 B), `AvariaSmokeTests` (54.659 + 157.953 + 4.466), `CameraSmokeTests` (79.072), `OpticaSmokeTests` (60.000 [0 B] + 165.976 + 168.000), `FotografiaSmokeTests` (120.000 + 203.940), `PerfisVisuaisSmokeTests` (50.524), `LuzTests` (537.495; 0 B), `InterfaceRebornSmokeTests` (Xbox 43.081 / Android 52.813 / Padrao 42.952), `validar_meta_unity.py Assets` (1.370 GUIDs válidos e únicos), `Dia22Esportes/verificar.py` (14/14) e auditoria estática Python (`19` arquivos, `Protocol=61`, `BRACE_ERRORS=0`).
- **Limitações**: quebra intencional de protocolo (`60 → 61`); verificação visual/sonora, física PhysX, controles físicos e sessão real host+cliente aguardam build/Player em hardware.

## 24/12 — Limpeza Pré-Lançamento & Correção de Bancadas (`main` · Protocolo 60) — Concluído

- **10 commits pequenos e atômicos em `origin/main`** (`1f96fccc`..`85223788` + Commit de documentação), mantendo `main` 100% URP, GUIDs `.meta` preservados e zero compilação Unity local:
  1. `1f96fccc` — `CostaHorizonte.cs`: ajustado `corte` de Vértice (`5.85f` → `4.80f`) corrigindo normal do telhado (`HorizonteTests`: 7.955 verificações PASS).
  2. `1c637b3f` — `CostaTouch.cs`: corrigida perda de captura do manche ao mudar apenas `Screen.height` (`recorteDaCaptura` compara área/controles/escala) e corrigida sobreposição real de `Map`/`Bag`/`Menu` ao dirigir em `640×360` escala `3` no Android.
  3. `9ebf04d5` — `Tools/InterfaceRebornSmokeTests`: adicionados 4 stubs faltantes (`Time.unscaledTimeAsDouble`, `Rect.position`, `TextAnchor.MiddleRight`, `Vector2 / float`) e atualizado rótulo `Mochila cheia` / `Backpack full` (Xbox: 43.081, Android: 52.813, Padrão: 42.952 — PASS).
  4. `3aac3d76` — `Tools/QuadrasSmokeTests`: atualizadas 7 chamadas `Oclusor.Cobre(min, max)` (880.866 verificações; 0 B — PASS).
  5. `de9432e7` — Renomeados símbolos do remake de Vértice em 11 arquivos (`CostaAntutuRemake` → `CostaVerticeRemake`, `MontarRemakeAntutu` → `MontarRemakeVertice`, `MarcoDoEixoCorporativoAntutu` → `MarcoDoEixoCorporativoVertice`, `PlacaParaPostalAntutu` → `PlacaParaPostalVertice`, `AntutuPalette` → `VerticePalette`, `LetreirosComerciaisAntutu` → `LetreirosComerciaisVertice`) preservando nomes `.cs` e `.meta`.
  6. `33e77fbb` — Renomeados símbolos `Antutu` → `Vertice` em bairros Ultra, concessionária, contratos, reflexos e checkpoints (7 arquivos).
  7. `c11c22d2` — Renomeados parâmetros `antutu`/`vice` em `CostaSomDeConducao.cs`, `placaDeAntutu` → `placaDeVertice` e `"dealer_antutu"` → `"dealer_vertice"` em `CostaWorldInteractive.cs` + `Tools/CostaCarros/ver_arquitetura.py`.
  8. `80c1bfc4` — Aliases `"vertice"`, `"costa_rosa"`, `"mare_desvio_vertice"`, `"mare_desvio_costa_rosa"` em `CostaCampaign.cs`, `CostaCampaignDefinition.cs` e `CostaMareDeVirada.cs`, preservando fallback para saves/checkpoints antigos.
  9. `3f11d62f` — Limpos comentários e referências antigas em `Tools/Gta6AaaaSmokeTests/Program.cs`, `Tools/Visual/assar_costa_motors.py` e `Tools/Visual/fachada_da_tunagem.py`.
  10. `85223788` — Renomeados os 4 helpers internos restantes em `CostaCity.RemakeAntutu.cs` (`DetalharPortariaVertice`, `MontarVidroVertice`, `MarcoDeVertice`, `ColisaoVertice`).
- **Validação (zero Unity local)**: `HorizonteTests` (7.955), `InterfaceRebornSmokeTests` (Xbox 43.081 / Android 52.813 / Padrão 42.952), `HudSmokeTests` (628.869 + 78 + 9), `QuadrasSmokeTests` (880.866; 0 B), `ContatoPesSmokeTests` (205.424; 0 B), `RemakeAntutu/verificar.py` (10.429), `RadarSmokeTests` (315.109 + 476), `SaveSmokeTests` (PASS), `HeistSmokeTests` (PASS), `Dia22Esportes/verificar.py` (14/14), `AudioVeiculosSmokeTests` (195.947; 0 B), `PaisagemSonoraSmokeTests` (174.000 + 13), `CampaignSmokeTests` (643), `MareDeViradaSmokeTests` (16.214), `Gta6AaaaSmokeTests` (Lotes 1–4 + Integrações: PASS), `NetworkSmokeTests` (96.465; 0 B), `validar_meta_unity.py Assets` (1.370 GUIDs válidos e únicos) e auditoria estática Python (`Protocol = 60`, `STATIC_BALANCE_ERRORS=0`, apenas os 3 fallbacks intencionais de save restando em `Assets/HarborPrototype/*.cs`).
- **Limitações**: `SessionIntegrationTests` e `LeonidaGta6Tests` exigem DLLs de Player compilado (InputSystem/UGS/Cinemachine).

## 24/12 — Conexão dos 9 Sistemas Desconectados + Polimento Gameplay/URP (`main` · Protocolo 60) — Concluído

- **16 commits pequenos e atômicos em `origin/main`** (`9474ae59`..Commit 16), mantendo `main` 100% URP (branch `hdrp-path-tracing` intocada), zero smartphone/OrlaGram visível e zero compilação Unity local:
  1. `9474ae59` — Bypass veicular jogável em carros estacionados de terceiros (`0,8 s` popular / `1,6 s` luxo ou quebra de vidro com alarme; usa `jobs.Account.ownedVehicles`).
  2. `bec9bb65` — Postura Prone real (`radius = 0,26`, `height = 0,56`, velocidade `0,34x` e câmera `0,58 m`, bloqueando pulo/rolamento direto do chão).
  3. `28812ba0` — Balística por zona de acerto no combate solo (`ResolveSoloHit`, `HitGuard` e `CostaPoliceSystem.EhElite` para colete/cabeça/perna).
  4. `563edd6e` — Recarga tática (`0,72x` com câmara carregada) sincronizada no solo (`HarborArsenal.cs` autocontido) e no host online (`CostaSession.cs` com `ReloadDurations`).
  5. `ef96aed5` — Disfarce policial real (`-60%` via `RaioComDisfarce` em `CostaPoliceSystem.Update`, `Observar` e `VerificarPlacaProcurada`).
  6. `7fbe08d8` — Interdição real de lojas assaltadas com cena de perícia, fita 3D, manchete de rádio e saque na bolsa tática (`CostaRobberies.cs`, `HarborRun.cs`).
  7. `05b72152` — Transferência interativa da Bolsa Tática 3D via tecla `B` com porta-malas e parceiro IA (`HarborRun.Gta6Gameplay.cs`).
  8. `c8b8e5d6` — Pool zero-GC de cacos de vidro (`CostaWorldDamage.BreakGlassAtBumper` retornando `bool`, impactos/tiros/bypass) com som e háptica em cooldown `0,55 s`.
  9. `fbc10d80` — IK procedural (inclinação lateral, olhar da cabeça e pose Prone reversível em `HarborCharacter.cs`, amostragem de pés só no desktop).
  10. `ae4e918d` — Câmera cinematográfica orbital (`V`) com `CameraClearance` cedendo ao mouse/analógico direito e enquadramento *over-the-shoulder* social.
  11. `41f6f93c` — Estabilidade de mira por postura (`EstabilidadeMira` em `HarborArsenal.cs` reduzindo cone/recuo em Prone e agachado).
  12. `ac980c40` — Peso de suspensão, frenagem e rolagem visual dos veículos (`CostaConducao.cs` preservando teto `<= 0,074` + `CostaVehicle.cs`).
  13. `e479879c` — Fade real do HUD dinâmico nas barras (`CostaHudMeters.cs`), saldo/dinheiro sujo e equipamento (`HarborHud.cs`), mantendo minimapa/objetivo/estrelas em alfa `1,0`.
  14. `e25fe9fc` — Inclinação 3D e look-ahead dinâmico no minimapa ao dirigir (`CostaMap.DrawMini`, respeitando `reduzirMovimento`).
  15. `befae571` — Polimento gráfico URP (`CostaLuzDaRua.cs` anti-acne/contraste noturno/bloom + `HarborBlockout.Escala.cs` brilho de asfalto e concreto molhados no PC/Xbox, mantendo Android leve).
  16. Testes smoke expandidos em `Tools/Gta6AaaaSmokeTests/Program.cs` (`Integracoes: PASS`) e registro em `PROGRESS.md`.
- **Validação (zero Unity local)**: `Gta6AaaaSmokeTests` (Lotes 1–4 + Integrações: PASS), `CombatSmokeTests` (249 + 3.129 + 256 + 2.889), `HudSmokeTests` (628.869 + 78 + 9), `RadarSmokeTests` (315.109 + 476), `VehicleSmokeTests` (53.395), `ChassiSmokeTests` (2.750.382; 0 B), `CameraSmokeTests` (79.072), `LocomocaoSmokeTests` (56.427), `RigSmokeTests` (17.149; 0 B), `FotografiaSmokeTests` (120.000 + 203.940), `PursuitSmokeTests` (42.477 + 92.494), `NetworkSmokeTests` (96.465), `OpticaSmokeTests` (60.000 + 165.976 + 168.000), `LuzTests` (537.495; 0 B gerenciados), `validar_meta_unity.py Assets` (1.370 GUIDs válidos e únicos) e auditoria estática Python (`Protocol = 60`, `STATIC_AUDIT_ERRORS=0`).
- **Limitações**: verificação em Play/Editor e sessão host+cliente aguardam abertura em máquina mais forte (não compilamos Unity localmente a pedido do usuário). `HorizonteTests` apresentou falha pré-existente em `CostaHorizonte.cs` (não editado neste trabalho).

## 24/12 — Ligação 100% no Gameplay (main/URP · Protocolo 60) · Etapa C — Concluído

- **HUD Dinâmico + Minimapa 3D (`HarborHud.cs`)**: integrado `CostaHudDinamico` (lendo `CostaHudSempreVisivel`, padrão `0`), `CostaRadar.Inclinacao3D` e indicador de altura `↑`/`↓` (`CostaRadar.IndicadorDeAltura`) junto ao minimapa.
- **Direção de Arte URP Tropical + Eye Adaptation (`HarborGraphics.cs`)**: blend sutil da paleta `CostaArteUrpTropical` no `ApplyWeatherVolume` e curva suave `CostaFotografia.AdaptacaoOcularSuave` em `AdaptarExposicao`.
- **Benchmark Visual real & Haptics (`HarborMenu.cs`, `HarborRun.PolimentoAaaa.cs`)**: botão `Benchmark visual` no Diagnóstico aciona `IniciarTourBenchmarkVisual()` (~24 s, 4 cenas, restaura posição/yaw ao terminar ou cancelar com `Esc`); disparos de `CostaHaptics.Cue.GearShift` nas trocas de marcha e `GlassCrunch` sobre cacos.
- **Validação**: `Gta6AaaaSmokeTests` (Lotes 1–4: PASS), `HudSmokeTests` (628.869 + 78 + 9 + 779), `RadarSmokeTests` (315.109 + 476), `OpticaSmokeTests` (60.000 + 165.976 + 168.000), `SaveSmokeTests` (PASS), `PerformanceSmokeTests` (386.261), `NetworkSmokeTests` (96.465), `validar_meta_unity.py Assets` (1.370 GUIDs válidos e únicos) e checagem estática dos 12 arquivos C# (0 erros). Sem compilação Unity local.

## 24/12 — Ligação 100% no Gameplay (main/URP · Protocolo 60) · Etapa B

- **Mundo 3D e sistemas AAAA (`HarborRun.PolimentoAaaa.cs` + `.meta` GUID `f6c1ad7e409f437fd13805e0c6413d97`)**: pool 3D fixo de cenas de crime (fita zebrada amarelo/preto, manchete no rádio e interdição em `CostaRobberies`), vida noturna/cultura de rua (avaliação de tuning e comboio de motos na orla), IK procedural do protagonista, desgaste/sujeira veicular via `MaterialPropertyBlock` (`_SujeiraPiso`) com lavagem na chuva, micro-física zero-GC (cacos + `Cue.GlassCrunch` e gotejamento), áudio espacial DSP (reverb por zona e vazamento externo do rádio), câmera cinema sob demanda (`V` cedendo controle no input), balística tátil por altura do `RaycastHit` e controlador do tour de Benchmark Visual (`~24 s`, 4 cenas com restauração de estado).
- **Validação**: `Gta6AaaaSmokeTests` (Lotes 1–4: PASS), `VehicleSmokeTests` (53.395), `CombatSmokeTests` (249 + 3.129 + 256 + 2.889), `AvariaSmokeTests` (54.659 + 157.953 + 4.466), `AudioVeiculosSmokeTests` (195.947; 0 B), `PaisagemSonoraSmokeTests` (174.000 + 13), `RigSmokeTests` (17.149; 0 B), `validar_meta_unity.py Assets` (1.370 GUIDs válidos e únicos). Sem compilação Unity local.

## 24/12 — Ligação 100% no Gameplay (main/URP · Protocolo 60) · Etapa A

- **Remoção total do OrlaGram visível e zero smartphone**: removido `DesenharPainelOrlaGram` de `HarborMenu.cs`; removida notícia de OrlaGram em `CostaRadio.cs`; `CostaWitnessPhone.cs` agora denuncia direto à polícia; `HarborRun.cs` desativa publicações visíveis do OrlaGram (campo legado `orlaGram` preservado silencioso no `CostaLedger` para retrocompatibilidade de saves).
- **Protocolo `CostaSession.Protocol = 60`**: replicados explicitamente `posturaTatica`, `inclinadoJanela`, `anguloTiro360`, `bolsaPreenchimento` e `statusDisfarce` no `Avatar` com validação autoritativa no anfitrião; `CostaRemoteView.cs` exibe bolsa remota quando `bolsaPreenchimento > 0.01f`.
- **Gameplay GTA VI (`HarborRun.Gta6Gameplay.cs` + `.meta` GUID `e5b09c6d3f8e426ec027f4d9b5302c86`)**: segurar Agachar = Prone; toque rápido em `K` = chama/alterna Parceiro IA físico (`HarborCharacter`) e segurar `K` = troca de dupla; bypass em todos os carros estacionados de terceiros (`0,8 s` popular / `1,6 s` luxo, ou quebra imediata com alarme; carros próprios instantâneos); Bolsa Tática 3D estética; interação social `E`/`G` com NPCs; tiro 360° e salto contextual `R` em comboio; disfarce policial (`-60%` visão) e rendição por megafone (`R` em 1 estrela).
- **Validação**: `Gta6AaaaSmokeTests` (Lotes 1–4: PASS), `NetworkSmokeTests` (96.465), `LocomocaoSmokeTests` (56.427), `PursuitSmokeTests` (42.477 + 92.494), `validar_meta_unity.py Assets` (1.369 GUIDs válidos e únicos). Sem compilação Unity local.

## 24/12 — Plano GTA VI + Polimento AAAA (main/URP) · Lote 4 (Itens 16 a 20) — Plano Concluído

- **Modelos puros (`CostaPolimentoAaaaFinal.cs` + `.meta` GUID `d4af8b5c2e7d415db916e3c8a42f1b75`)**: criados `CostaArteUrpTropical` (paleta tropical URP por bairro/horário + *eye adaptation*), `CostaBalisticaTatil` (zonas autoritativas `Cabeca`/`TroncoColete`/`Braco`/`Perna`, resposta por material com ricochete no metal e recarga tática `-22%`), `CostaHudDinamico` (fade após `5 s` mantendo minimapa sempre visível, toggle `SempreVisivel`, inclinação 3D por velocidade, seta de altura `↑`/`↓` e `SmartphoneAtivo = false`), `CostaMemoriaCidade` (ciclo `1080 s` in-game: fita zebrada/perícia, manchete citando bairro/carro e loja fechada por 1 turno reabrindo com segurança extra), `CostaHapticsRicos` e `CostaBenchmarkVisual`.
- **Integrações autocontidas (`main`/URP, zero smartphone)**: `CostaFotografia.cs` (`AdaptacaoOcularSuave`), `CostaRadar.cs` (`Inclinacao3D`, `IndicadorDeAltura`), `CostaHaptics.cs` (novos cues `GearShift`, `CaliberHeavy`, `CobbleRoad`, `GlassCrunch`), `CostaRadio.cs` (`PublicarMancheteMemoria`), `CostaRobberies.cs` (`InterditarTemporariamente`, `EstaInterditada`) e `HarborMenu.cs` (toggle `CostaHudSempreVisivel` + botão `Benchmark visual` no Diagnóstico).
- **Validação**: `Gta6AaaaSmokeTests` (Lotes 1–4: PASS), `OpticaSmokeTests` (60.000 + 165.976 + 168.000), `CombatSmokeTests` (249 + 3.129 + 256 + 2.889), `HudSmokeTests` (628.869 + 78 + 9 + 779), `RadarSmokeTests` (315.109 + 476), `SaveSmokeTests` (PASS), `PerformanceSmokeTests` (386.261), `NetworkSmokeTests` (96.465), `validar_meta_unity.py Assets` (1.368 GUIDs válidos e únicos) e checagem estática dos 21 arquivos C# (0 erros).
- **Fechamento**: todos os 4 lotes (10 ideias 100% GTA VI + 10 ideias de Polimento AAAA) concluídos na branch `main` (URP) sem abrir/compilar Unity localmente e sem tocar em `hdrp-path-tracing`.

## 24/12 — Plano GTA VI + Polimento AAAA (main/URP) · Lote 3 (Itens 11 a 15)

- **Modelos puros (`CostaPolimentoAaaaCore.cs` + `.meta` GUID `c39e7f4a1d6b404ca805f2d7b31e0a64`)**: criados `CostaIkProcedural` (IK completo nos protagonistas; apenas olhar da cabeça em NPCs), `CostaDesgasteVeicular` (sujeira por piso `Areia`/`Lama`/`Respingo`, lavagem, balanço/desprendimento de peça solta, 4 estágios de fumaça/fogo e faíscas no aro), `CostaMicroFisicaMundo` (pool zero-GC `64` PC/Xbox / `16` Android para cacos, espirros em poça, folhas no vácuo e gotejamento), `CostaAudioEspacialAaaa` (reverb por zona/túnel, Doppler, vazamento de rádio pela porta e estalos térmicos do motor) e `CostaCameraCinematicaAaaa` (transições zero-corte, *over-the-shoulder* e câmera cinema sob demanda cedendo controle ao input e respeitando `ReduzirMovimento`).
- **Integrações autocontidas (`main`/URP)**: `CostaAvariaVisual.cs` (`EstagioDeFumaca`), `CostaAudioMix.cs` (`GanhoRadioExterno`) e `CostaTransitions.cs` (`TransicaoZeroCorteAtiva`).
- **Validação**: `Gta6AaaaSmokeTests` (Lotes 1–3: PASS), `RigSmokeTests` (17.149; 0 B), `AvariaSmokeTests` (54.659 + 157.953 + 4.466), `PaisagemSonoraSmokeTests` (174.000 + 13), `AudioVeiculosSmokeTests` (195.947; 0 B), `CameraSmokeTests` (79.072), `validar_meta_unity.py Assets` (1.367 GUIDs válidos e únicos). Limitação: `ContatoPesSmokeTests` requer `-p:UnityManagedDir`; sem compilação Unity local.

## 24/12 — Plano GTA VI + Polimento AAAA (main/URP) · Lote 2 (Itens 6 a 10)

- **Modelos puros (`CostaMundoVivoGta6.cs` + `.meta` GUID `b28d6e3f0c5a493bb7f4e1c6a20d9f53`)**: criados `CostaBolsaTatica` (100% estética, `MultiplicadorVelocidade = 1f`, `PerdeSaqueAoCair = false`, guardar no porta-malas e passar ao parceiro), `CostaInteracaoSocialNpc` (`Cumprimentar`/`Provocar`/`Acalmar`/`Intimidar` + acalmar testemunhas), `CostaAcaoVeicularExtrema` (arco de tiro 360°, validação autoritativa de salto entre veículos e assalto a comboio), `CostaNoiteViral` (boates vivas com grave abafado + eventos virais noturnos/OrlaGram) e `CostaCulturaDeRua` (pontuação de tuning, comboio de motos na orla e drift espontâneo).
- **Integrações (`main`/URP)**: `CostaTrunkSystem.cs` (`AlternarBolsaNoPortaMalas`), `CostaWitnessPhone.cs` (`TentarAcalmar`), `CostaArmoredTruck.cs` (`EmMovimentoAssaltavel`), `CostaVenueLife.cs` (`AtualizarNoiteViral`) e `CostaStreetEncounters.cs` (sorteio de `EventoViralAtivo` + `HashtagViral`).
- **Validação**: `Gta6AaaaSmokeTests` (Lotes 1 e 2: PASS), `VehicleSmokeTests` (53.395), `CityEventsSmokeTests` (3.500 + 3.509), `CitizenSmokeTests` (197.933 + 826.613), `validar_meta_unity.py Assets` (1.366 GUIDs válidos e únicos). Sem compilação Unity local.

## 24/12 — Plano GTA VI + Polimento AAAA (main/URP) · Lote 1 (Itens 1 a 5)

- **Modelos puros (`CostaTaticaGta6.cs` + `.meta` GUID `a17c5d2e9b4f482aa6e3d0b5f19c8e42`)**: criados `CostaPosturaTatica` (`EmPe`/`Agachado`/`DeitadoProne` + troca de ombro), `CostaBypassVeicular` (luxo exige bypass `1,6 s` ou quebra de vidro com alarme), `CostaParceiroIa` (3 ordens, passageiro + *drive-by*, desativa com 2º jogador humano), `CostaIdentidadeProcurada` (`-60%` no raio ao trocar carro/repintar/disfarçar) e `CostaPoliciaTatica` (megafone/rendição com fiança em 1 estrela mantendo armas legais, cerco/negociação em loja com refém e *open carry* balanceado `3,5 s`).
- **Integrações (`main`/URP, zero smartphone)**: `CostaOrlaGram.cs` expandido para OrlaGram 2.0 (ring buffer de até `6` thumbnails `160×90`, hashtags/bairro e `DeveReconhecerNaRua` acima de fama `35`); painel limpo `DesenharPainelOrlaGram` em `HarborMenu.cs` (sem moldura de smartphone); `CostaDuoSystem.cs` ligado a `CostaParceiroIa`; `CostaPoliceSystemRitmo.cs` ganhou `RaioComDisfarce`.
- **Validação**: `Gta6AaaaSmokeTests` (Lote 1: PASS), `LocomocaoSmokeTests` (56.427), `PursuitSmokeTests` (42.477 + 92.494), `CameraSmokeTests` (79.072), `NetworkSmokeTests` (96.465), `validar_meta_unity.py Assets` (1.365 GUIDs válidos e únicos). Sem compilação Unity local (a pedido do usuário).

## 23/12 — Polimento AAA inédito (PC/Xbox) · Lote 3 (Ideias 7, 8 e 9) — Plano Concluído

- **Modelo puro C# (`CostaAtmosferaAcustica.cs` + `.meta` GUID `3d8e9c740d58429c9c6bd44f84a6ee2d`)**: criados `CostaJatoHidrante`, `CostaVolumetriaAtmosferica` e `CostaOclusaoCabine` (independentes de FPS, `NaN`-safe e com gating `altaQualidade` para PC/Xbox).
- **Ideia 7 (Destruição Urbana Reativa)**: `TipoProp`, `MarcarTipo(...)` e evento estático `AoDerrubarProp` em `CostaKnockdownProp` (`CostaWorldDamage.cs`), `SpawnElectricalSparks` / `SpawnHydrantJet` em `CostaImpactParticles.cs`, assinatura e gerenciamento do jato em `CostaEffects.cs` (com desinscrição limpa em `Release()`).
- **Ideia 8 (Luz Volumétrica & Neblina Atmosférica)**: `AtualizarVolumetria(...)` em `HarborAtmosphereFeature.cs` publicando `_CostaGodRayWeight` e `_CostaConeDensity` somente em perfis `altaQualidade && Enabled && !Reduced`.
- **Ideia 9 (Acústica Espacial & Oclusão Sonora)**: `AtualizarOclusaoCabine(...)` em `CostaAudioMix.cs` para corte passa-baixa (`1450 Hz` fechado / `7800 Hz` vidro quebrado / `22000 Hz` aberto) e eco de túnel/interior.
- **Validação**: `PaisagemSonoraSmokeTests` (174.000 amostras + 13), `PerfisVisuaisSmokeTests` (50.524), `AudioVeiculosSmokeTests` (195.947), `NetworkSmokeTests` (96.465), `validar_meta_unity.py` (1.376 GUIDs válidos e únicos). Protocolo multiplayer preservado.
- **Fechamento**: todos os 3 lotes (10 ideias inéditas de polimento AAA PC/Xbox) concluídos em código e bancadas .NET/Python; validação visual/sonora final aguarda Editor/builds Windows e Xbox.

## 23/12 — Polimento AAA inédito (PC/Xbox) · Lote 2 (Ideias 3, 4, 5 e 6)

- **Modelo puro C# (`CostaMecanicaVeicular.cs` + `.meta` GUID `fdba552356de4dbe98fb81f697509764`)**: criados `CostaTermicaFreio`, `CostaBackfireEscapamento`, `CostaIgnicaoVeicular` e `CostaRecuperacaoFisica` (independentes de FPS e seguros contra `NaN`/`Infinity`).
- **Ideias 3 e 4 (Veículos & Embarque)**: exposto `CursoDaMola(int)` e integrados `BrilhoDiscoFreio`, `PulsoBackfire`, `IntensidadeFaroisIgnicao` e `AtualizarDetalhesMecanicos(...)` em `CostaVehicle.Suspensao.cs` (somente PC/Xbox); `CostaVehicleMotion.cs` dispara `IniciarIgnicao()` ao concluir o embarque do motorista (`entering && seat == 0`).
- **Ideia 5 (Recuperação Física & Rolamento)**: integrado `CostaRecuperacaoFisica` em `HarborCharacter.Impacto.cs` (`IniciarRecuperacao`, `AvaliarRolamentoQueda`, `EmRolamentoFisico`, `FatorAmortecimentoQueda`, `AvancarRecuperacao`).
- **Ideia 6 (Balística Visível)**: adicionados pool de **32 marcas de bala** orientadas pela normal (`bulletHoles`, cor por superfície + estilhaços extras em `Surface.Glass`), `SpawnShellCasing` e `SpawnBarrelSmoke` em `CostaImpactParticles.cs`, ligados via `CostaEffects.cs` (`SurfaceHit` e `EjetarCapsulaEFumaca`, ativos em PC/Xbox).
- **Validação**: `VehicleSmokeTests` (53.395), `ChassiSmokeTests` (2.750.382; perda máx. `0,39938 m`), `LocomocaoSmokeTests` (56.427), `CombatSmokeTests` (249 + 3.129 + 256 + 2.889), `NetworkSmokeTests` (96.465), `validar_meta_unity.py` (1.375 GUIDs válidos e únicos). Protocolo multiplayer preservado.
- **Limitações**: aparência visual de discos de freio/backfire/decals/cápsulas aguarda inspeção no Editor/build PC/Xbox; Lote 3 (Ideias 7, 8 e 9) segue pronto para execução.

## 23/12 — Polimento AAA inédito (PC/Xbox) · Lote 1 (Ideias 1, 2 e 10)

- **Ideia 1 (Câmera Dinâmica & Stunt Cam)**: adicionados `Inclinacao` (roll sutil de horizonte em curvas até `±2,8°`), `FovExtra` (FOV progressivo até `+6,5°` em perfil PC/Xbox) e `CostaCameraStunt` (limiar `0,35 s`, `1,8 m`, `10 m/s`, slow-motion solo até `0,62x`) em `CostaCameraViaria.cs`, conectados em `HarborRunCameraViaria.cs` e `HarborRun.cs`.
- **Ideia 2 (Transição Aérea Estilo GTA V)**: adicionado `CostaTransicaoAerea` em 3 estágios (`85 m → 28 m → encaixe`, `1,35 s`, curva cúbica) acionado ao sair do menu (`deployFromMenu`) e ao fechar o mapa (`FieldOverlay.Map`), respeitando `menu.ReduzirMovimento` e perfil leve.
- **Ideia 10 (Roda Radial, Cartão de Missão & Morte Cinematográfica)**: criado `CostaRodaRadial.cs` (+ `.meta` GUID `c7367c0ed86641c08e83e2f3edb372bd`) com roda de armas/rádio acionada por `LeftAlt` (slow-mo `0,25x` **exclusivamente em solo**, sempre `1,0x` em sessão online) e `CostaCartaoMissao` (faixa cinematográfica estilo Rockstar); ajustada órbita/elevação de câmera em `CostaDeathScreen.cs`.
- **Validação**: `CameraSmokeTests` (79.072), `HudSmokeTests` (628.869 + 78 + 9), `NetworkSmokeTests` (96.465), `validar_meta_unity.py` (1.374 GUIDs válidos e únicos). Protocolo multiplayer preservado.
- **Limitações**: `Time.timeScale` em solo, enquadramento visual de Stunt Cam/Transição Aérea e aparência da roda/faixa aguardam validação no Editor/build PC/Xbox; Lotes 2 e 3 seguem planejados em `implementation_plan.md`.

## 22/12 — Correções completas das Ondas 1–4 do Beta v0.9

- **Onda 1 (`63022869` — Game Feel)**: assistência de mira aplicada também ao toque Android em `HarborRunChaos.cs`; blindado da SWAT preserva giroflex/sirene, freada suave e visão durante desembarque (`Desembarcando` em `CostaPoliceSystem.cs`/`CostaPoliceSystemSwat.cs`); impulso PIT derivado do lado real do contato (`CostaPoliceSystemPerseguicao.cs`); reset de `fuelTankDamage` após reparo e null-guard em `QuebrarJanelaDoCondutor` (`CostaVehicleCombat.cs`); classificação completa dos 25 estilos de veículo na faixa de busca policial. Bancadas: `Combat` (249+3.129+256+2.889), `Pursuit` (42.477+92.494), `Avaria` (54.659+157.953+4.466), `Vehicle` (53.381), `Chassi` (2.750.382; perda máxima preservada em `0,39938 m`), `Hud` (628.869+78+9).
- **Onda 2 (`35eef2ca` — Performance / Zero-GC)**: cache de identidade `Shader` em `CostaExteriorStreaming.cs` (sem `shader.name` por quadro, limpo em `Liberar()`); substituição de `GetBindingDisplayString` por `bindings.Name`/`NameByKey` em `HarborRun.cs` e `HarborRunTutorialDaBalsa.cs`; reuso de `GUIContent` em `DesenharCartaoDeEstado`; tabela estática lazy `0..512 m` em `CostaHudTexto.Distancia`/`DistanciaComNivel`; cache dos 6 prompts de interação em `HarborRun.cs` (`CostaHudConducao.Nitro` mantido com `SingleToInt32Bits` para preservar o arredondamento `P0` exigido por `InterfaceRebornSmokeTests`). Bancadas: `Performance` (386.261), `Hud` (628.869+78+9), `Regioes` (39.747; 0 B streaming), `TutorialDaBalsa` (2.898), `Mips` (92; 0 B).
- **Onda 3 (`5cc7dc4f` — Visual, Lavagem e HUD)**: cópia de propriedades movida para dentro do cache-miss em `HarborBlockout.VernizVeicular` e restauração de slot 0 ao sair de perto com vinil (`CostaVehicle.Acabamentos.cs`); `CostaOrlaModels.TemRevestimento(Transform)` com cache por veículo em `CostaVehicle.PodeLavarPintura` impedindo falso positivo de lavagem em motos e modelos não-CLV1; clamp de `ghostHealth`/`ghost` e contraste do marcador de limite de velocidade (`CostaHudMeters.cs`); bounds defensivos não-negativos em `AreaDosControles`/`BotaoDeToque` (`CostaHudLayout.cs`). Bancadas: `OficinaVisual` (20.645), `PerfisVisuais` (50.524), `Hud` (628.869+78+9), `Radar` (315.109+476), `Optica` (165.976+60.000+168.000).
- **Onda 4 (`39be23e1` — Relay, MPS, Campanha e Vozes)**: `Server/relay/relay.mjs` endurecido (listeners `message`/`close` registrados antes de `host.send`, rejeição `503` em `shuttingDown`, reset de `hasPassword`/`maxPlayers` em `claimRoom`, teto `maxRateEntries = 8192` em `hitRateLimit`); fail-fast em `CostaSession.TickClient` quando a sala MPS está fechada (`MotivoSalaMps.Fechada`); bounds/null-guards em `CaptureState`/`TryHit` e liberação de `testemunha` réplica em `ApplyReplica` (`CostaCampaignRunner.cs`); 6 `CostaVozFrete.Recado` no tutorial da balsa e `RadioGrandeGolpe` ligados a `VozFrete.Tocar` com fallback silencioso para legenda enquanto os WAVs não forem gerados (`HarborRunUltimoFrete.cs` permite reprodução durante `transitions.Active`). Validadores: `node --check Server/relay/relay.mjs`, `gerar_falas_piper.py --verificar` (7 falas / 8 chamadas), `validar_vozes.py` (74 falas / 37 cenas, 81 WAV, 41 lacunas ativas), `validar_meta_unity.py` (1.354 GUIDs), `Dia22Esportes/verificar.py` (14/14), `Campaign` (643), `TutorialDaBalsa` (2.898), `Network` (96.465), `RelayLocal` (14 quadros TCP/WebSocket).
- **Limitações de ambiente**: `QuadrasSmokeTests` requer `UnityEngine.CoreModule.dll`, `SessionIntegrationTests` requer `-p:UnityManagedDir`, `InterfaceRebornSmokeTests` possui stubs pré-existentes desatualizados em `CostaTouch`/`CostaBagPanel` (`Rect.position`, `Time.unscaledTimeAsDouble`, `TextAnchor.MiddleRight`), síntese dos 7 WAVs aguarda `piper-tts 1.3.0`, e playtest real aguarda as builds Windows + Android.

## 22/12 — Execução das Ondas 1–5 do Beta v0.9 (código e bancadas)

- **Onda 1 (Game Feel)** e **Onda 2 (Performance/FPS & GC)**: bancadas validadas (`RespostaFisica` 30.178, `Camera` 78.906, `Locomocao` 56.427, `Combat` 249+3.129+256+2.889, `Pursuit` 42.477+92.494, `Vehicle` 53.381, `Hud` 628.869+78+9, `Mips` 92, `Performance` 386.261). `PressaoMobile.cs` e `SerieAndroid.cs` atualizados para o cache de 250 ms do alvo Android (`ValidadeAndroid`) e para preservar parcial exportável quando interrompido com amostras válidas.
- **Onda 3 (Visual/HUD/Marcas)**: varredura em literais C# de `Assets/HarborPrototype/*.cs` e `README.md` confirmou `ZERO_VISIBLE_BRANDS` (`Antutu`, `Vice City`, `KATSEYE`). `Tools/QA/Dia22Esportes/verificar.py` atualizado para `HarborRun.TresPosicoes.cs` e `RestaurarPausaDoMinigame` (**14/14** ligações estáticas).
- **Onda 4 (Campanha, falas Piper e Multiplayer)**: criados `Tools/CampaignSmokeTests/falas_beta09_pendentes.json` e `Tools/CampaignSmokeTests/gerar_falas_piper.py` (Piper `pt_BR/faber/medium`, `--verificar`: **7 falas únicas / 8 pontos de chamada**). Validadores: `validar_vozes.py` (74 falas em 37 cenas, 81 WAV vinculados), `node --check Server/relay/relay.mjs`, `CampaignSmokeTests` (643), `TutorialDaBalsaSmokeTests` (2.898), `NetworkSmokeTests` (96.465) e `RelayLocal` (14 quadros TCP/WebSocket após `npm ci --ignore-scripts`). Limitação: `SessionIntegrationTests` exige `-p:UnityManagedDir` e `piper` não está instalado localmente para sintetizar os WAVs.
- **Onda 5 (Migração de save)**: implementado `CostaMigracaoSave.cs` (+ `.meta`, GUID único validado em `validar_meta_unity.py`: **1.354 metadados únicos**) copiando uma única vez arquivos elegíveis de `DefaultCompany` para `Costa Livre` no Windows/Linux (`BeforeSceneLoad`), ignorando `.tmp`/`.new`/`.writer-lock`, sem sobrescrever saves novos e sem apagar a pasta legada. Validado em `SaveSmokeTests` (EXIT=0).

## 22/12 — Configuração de release (sem build)

- `companyName` alterado para `Costa Livre`, `bundleVersion` para `1.0.0` e `AndroidBundleVersionCode` para `10000`; pacote `com.costalivre2.game`, ARM64 e IL2CPP preservados.
- CI aceita `versao` e `codigo_android`, usa `versioning: Custom` do GameCI e tem secrets opcionais de keystore Android (falha se apenas alguns forem configurados; avisa e usa debug se nenhum). `CostaPlatformBuild` e `CostaUwpBuild` aceitam `COSTA_BUILD_VERSION`/`VERSION`; o Android aceita `COSTA_ANDROID_VERSION_CODE` e as variáveis `COSTA_ANDROID_KEYSTORE_*`/`KEYALIAS_*` localmente.
- `.gitignore` cobre keystores e certificados. Instruções em [configuracao-release.md](docs/configuracao-release.md). Keystore real, secrets e builds das quatro plataformas seguem pendentes; nenhuma build disparada.
- Atenção: a troca de `companyName` muda o `persistentDataPath` no Windows/Linux; saves antigos de `DefaultCompany` precisam ser copiados para a nova pasta.

## 22/12 — Fase 0: marcas visíveis e checklist mestre

- Textos visíveis renomeados: `Antutu` → `Vértice`; `Vice City`/`Vice` → `Costa Rosa`, com `Rosa Nights`, `Rosa Palms Inn` e `Varanda Rosa`; `Leonida Wildlife`/métodos internos → `Costa Wildlife`/`Coastal`. IDs e chaves de save (`antutu`, `vice`, `dealer_antutu`, `club_vice` etc.) preservados; nomes de classes/ferramentas internas antigas permanecem onde não aparecem ao jogador.
- Auditoria de KATSEYE sem ocorrências em `Assets`; referências restantes apenas em documentos antigos. Checklist mestre criado com P0/P1/P2, gates e status da Fase 0.
- Validação estática: `Dia23` 9/9 e 4/4, `Dia24` 20/20; zero literais C# de produção com as marcas visíveis antigas. `Dia22Esportes/verificar.py` falhou por checagem de chamada desatualizada em `HarborRun.cs`, já ausente no HEAD anterior. Sem dotnet/Unity/build/Player nesta rodada; varredura visual final e compilação continuam pendentes.

## Polimento de O Preço da Liberdade

- Primeiras mudanças jogáveis: busca visual no desfile de Calado, saída furtiva no Hotel Atlântico sem alerta obrigatório, escolha de Lia ou Rui antes da evacuação e boletins de rádio distintos para os três finais. A escolha confirmada é salva no checkpoint; o protocolo de sala passa a 58. Os boletins são texto no HUD. 643 verificações de campanha em bancada, sem teste no Player. [Plano dos 16 capítulos](docs/campanha-preco-da-liberdade-polimento.md).

## Pacote Ultra no Xbox Dev Mode

- Menu de ativação no Xbox e preparação dos 12 mapas BC3 na etapa anterior à assinatura do APPX. O Android e os formatos de desktop não mudam. [Roteiro](docs/pacote-ultra.md).

## Correções da build #108

- Linux. A prova da cena usa um nome próprio para o posto da dupla. A bancada do compilador reproduziu o CS0136 e confirmou que o conflito sumiu com a condição `UNITY_STANDALONE_LINUX`.
- Android. A inspeção e a verificação final do APK usam o OpenJDK embarcado na imagem pelo `JAVA_HOME` e pelo `PATH`. O Build Tools 36.0.0 original reproduziu o erro 127 sem o ajuste e, com ele, verificou um APK de teste assinado e rejeitou o APK sem assinatura. A compilação e a assinatura do jogo aguardam o CI.

## Costa em Dupla

- Implementados convite e entrada isolada, retorno à sala privada, Última Balsa, revezamento e entregas em dupla. Streaming e adereços usam as duas vistas e a medição registra a posição de cada jogador.
- Bancadas de interface, relay, missão, persistência e comparação passaram. A cronometragem da missão e os resultados de Player e hardware permanecem pendentes. [Commits, métricas sintéticas e roteiro](docs/costa-em-dupla.md).

## 09/02 e 10/02 — Pré-lançamento adiantado
- A validação optativa Linux rejeita Players sem as provas dos dias 06/07 e acontece antes do upload do pacote.
- [Relatório preliminar](docs/pre-lancamento-dia-10.md) e [roteiro de trailer](docs/trailer-dia-10.md) preparados. Sem novas builds, congelamento, candidata ou vídeo publicado.

## 07/02 — Multiplayer e tela dividida
- Rede: 177/177 cenários, 116 retomadas e relay local com 14 quadros aprovados.
- Player Linux sem janela: duas orientações, teclado/mouse e controle, par de controles simulados, pausa, retomada e desmontagem aprovados. Cinco compilações de referência sem erros.
- [Evidência e roteiro](docs/validacao-dia-07.md). Ainda falta validar sessão online e controles físicos em aparelhos, com builds da mesma revisão.

## 06/02 — Missões e atividades
- Corrigida a baliza fantasma do Criador de Corridas (`4bb6bb9`) e restaurados projetos/bancadas de missões, diretor, replay e pagamentos.
- Player Linux real sem janela, com DLL de jogo recompilada em cópia da #99: 16 aberturas carregadas, nove atividades e retomada de corrida aprovadas. Bancadas: 32 percursos de campanha, 23/23 cenários de sessão e cinco perfis de referência.
- [Evidência do Dia 06](docs/validacao-dia-06.md). Sem nova build Unity, sem avaliação visual/manual ou em hardware das quatro plataformas.

## 05/02 — Auditoria de código da Operação Final
- Bug reproduzido e corrigido em `2ffbf64`: um atalho reservado de perfil antigo não é mais transferido ao trocar duas teclas.
- Bancadas atualizadas e reexecutadas para campanha/rádio, apresentação, som, garagem, modelos e geometria. Cinco perfis C#, 2.070 verificações de controles, 123 testes Python e 177/177 cenários de sessão aprovados.
- Inventário e resultados: [auditoria do Dia 05](docs/auditoria-dia-05.md). Comparação histórica sem a referência anterior e validações de Player ainda pendentes; nenhuma build da Unity foi iniciada.


## 02/02 — Acessibilidade, controles e configurações
- **Opções → Acessibilidade → Conforto visual** reduz clarões e movimento e desliga balanço, tremor e desfoque. O perfil tem preferência própria e não sobrescreve os ajustes individuais. Desligar restaura os valores anteriores. A mesma tela oferece uma amostra do tamanho da legenda.
- Esc ganha de outra tecla no mesmo quadro de captura. B/Esc cancela a troca conflitante sem sair da aba. Cada conflito abre com foco inicial seguro; controle com botão antigo compartilhado não transfere a colisão para outro comando, mas ainda pode escolher um botão livre.
- 138.847 verificações de interface, 2.010 de remapeamento, foco e reabertura de preferências em cinco perfis, e cinco compilações C# de referência. Bancada de controles atualizada para acompanhar o estado neutro na reconexão 2P e o rótulo atual da garagem. Sem build ou teste em hardware real.

## 01/02 — Polimento do áudio
- Calado, Antutu e Vice têm novas assinaturas no balanço das camadas já existentes de vento e trânsito. A mistura muda gradualmente pela posição, preservando chuva/abrigo e o ambiente neutro entre cidades. Não acrescenta fonte, arquivo de áudio, raycast ou atualização por objeto.
- Tráfego e carro do jogador usam a mesma família de gravação: rua, esportivo, moto ou pesado. Passagens usam o timbre e a posição próprios do veículo; a Flecha vai para o banco de motos. Se uma gravação não chegar, a moto do jogador pode continuar com a síntese existente sem tocar um loop de carro.
- A fala em primeiro plano baixa moderadamente os motores e efeitos no mixer, além do tratamento já existente de música, rádio e ambiente. Alerta sem fala não abafa o próprio canal de efeitos. A volta ao nível anterior é gradual, sem alterar volumes gravados.
- 195.947 verificações de motores e mixer simulado, 174.000 amostras PCM da paisagem, cinco suítes de QA de efeitos, sirenes, chuva, pausas e conversa, e cinco perfis de compilação C#. Nenhuma build ou audição do Unity Player; medir clareza e níveis finais em hardware.

## 31/01 — Interface Android e Xbox
- A área livre de câmera acima dos botões no Android agora acompanha a largura real do minimapa e dos medidores. Sobram laterais para arrastar em vez de uma faixa central fixa; bordas de gesto, coluna de chat, botões e analógico mantêm prioridade. Sem mover controles personalizados ou alterar a sensibilidade.
- O direcional do Xbox considera a área ocupada por cada botão já escalado, não só o centro. Escolhe primeiro um alvo no mesmo trilho visual, mantendo navegação geométrica quando não há correspondente. O atalho do analógico direito no rodapé ficou mais legível. Confirmação e seleção continuam separadas; teclado/mouse mantêm a regra anterior.
- 43.073 verificações Xbox, 52.804 Android e 42.943 desktop na bancada de interface. Inclui navegação no D-pad por botões de alturas diferentes, A simultâneo, formatos/orientações/entalhe e volante + pedal + câmera. Cinco perfis de compilação C# de referência. Sem build ou teste físico de TV/celular nesta etapa.

## 30/01 — HUD, notificações, GPS e interfaces
- O mapa grande e o HUD principal passaram a usar a mesma ordem de destinos. Uma etapa obrigatória mantém a linha da rota; a marcação manual é preservada e o mapa explica que ela fica em espera. Sem etapa obrigatória, o GPS manual continua no comando. O ponto de interação e os destinos independentes do segundo jogador não mudam.
- Melhorada a leitura da próxima curva: segmentos de caminho antigo durante recálculo não viram orientação, mudanças verticais bruscas não são tratadas como curvas de rua, e a dica de curva some enquanto se mira. O marcador continua visível quando não há rota válida.
- O HUD retém um aviso importante que compete com outro e dá prioridade a erros sobre notificações comuns; a reserva é única e expira, sem fila de avisos de nitro/trânsito. No Android a interação é medida com seu ícone e vem antes da notificação, sem invadir a faixa de controles. Objetivo muito comprido pode ser limitado para preservar a interação e o relógio.
- 315.585 verificações de radar/composição, 628.862 de controles/HUD e 78 do diagnóstico; 10.000 repetições sem alocação gerenciada na bancada de avisos. Não foi gerada build nem feita inspeção visual no Unity Player.

## 29/01 — Polimento dos menus
- Capa com Campanha e Modo livre lado a lado, mantendo Continuar como atalho do último modo. Modo livre abre o mapa de escolha de bairro diretamente; mapa indica que não há missão obrigatória e explica se a partida estiver indisponível. Os atalhos dividem a mesma linha, sem reduzir altura dos botões.
- Voltar no mapa inicial e nas partidas salvas retorna à tela de origem, Capa ou Campanha. B/Esc bloqueia a confirmação de controle, teclado e toque no mesmo quadro e não aciona o atalho principal; edição de slider continua sendo cancelada antes de sair. As ações principais da pausa mantêm o mesmo identificador de foco ao mudar posição ou legenda.
- 25.454 verificações de regras/geometria e 42.949 de lógica de interface; ajustes na simulação da mochila acompanharam a assinatura de descarte de textura introduzida no Dia 25. Sem novo Player; confirmar legibilidade e navegação em hardware com os três métodos de entrada.

## 28/01 — Fechamento de desempenho
- A bancada longa encontrou um degrau de contenção atrasado: depois que a janela atual já recuperava a cadência, o histórico ainda podia reduzir o orçamento. Agora o corte normal precisa de atraso na janela atual e na média. Recuperação progressiva, proteção térmica e pressão de memória continuam independentes.
- Laudo de séries A/B valida pelo menos três pares, exige as duas ordens, separa capturas interrompidas por travamento sem inventar posição e mostra mediana e extremos dos deltas. Se B restringiu escala, efeitos ou mundo, o laudo não atribui o ganho a desempenho preservando qualidade. Contagens incompatíveis com o pico de quadro são rejeitadas.
- 385.418 verificações de desempenho, incluindo uma hora simulada (155.520 quadros, 7.200 janelas e 60 retomadas); 96.465 checagens locais de rede; 37 testes Python de desempenho e 27 de pacotes. A bancada não mede FPS do Player. As builds e a sessão em hardware são evidências distintas.

## 27/01 — Desempenho de Windows, Linux e Xbox
- Unificada a meta usada pela resolução adaptativa, trânsito, pedestres e benchmark. Com VSync, a taxa da tela é consultada por cache de 0,75 s e o divisor atual entra imediatamente. Retomar foco, suspensão ou alternar janela força nova leitura. Sem taxa confiável, usa o limite configurado ou 60 como orçamento de referência (não como FPS medido).
- As mesmas proteções de timing do Android agora valem no PC e Xbox: amostras de CPU/GPU sem marca válida ou já vistas não acionam ajustes. Quando o backend não fornece timings recentes utilizáveis, continua pelo tempo de quadro. Troca da meta descarta a janela anterior sem zerar os degraus; perder foco suspende a coleta gráfica sem pausar o multiplayer.
- Não alterados gráficos padrão, API gráfica, pipeline, limite salvo, protocolo ou física. Bancada .NET: 357.217 verificações, incluindo Windows/Linux/Xbox-UWP/GameCore simulados para cadência; 36.000 consultas, 132 leituras de tela e 0 B gerenciados em 100 s simulados. 32 testes Python e cinco compilações C# de referência (513 fontes, 169 referências). Não houve novas builds Unity ou medição de FPS.

## 26/01 — Desempenho no Android
- Habilitada a cadência de apresentação otimizada da Unity para Android (Swappy). Nenhuma troca de API gráfica, redução fixa de preset ou mudança da meta salva de FPS.
- Ao trocar a meta efetiva, descarte os quadros da janela anterior sem zerar o perfil de carga. Depois de pausa ou troca, o temporizador Android aguarda 12 quadros; ignora amostras repetidas ou sem timestamp e usa a política por frametime quando não houver temporizador recente.
- No perfil normal, calor moderado alivia efeitos antes de baixar a escala. Calor severo mantém proteção rápida e a recuperação gradual existente. Sem redução automática do limite de FPS.
- Bancada .NET: 297.292 verificações de desempenho, 10.000 rejeições sem alocação no filtro de timings; 32 testes Python e cinco perfis de referência C# (513 fontes, 169 referências). Nenhuma build nem captura de FPS em hardware nesta etapa.

## 25/01 — RAM, memória gráfica e coleta de lixo
- A pausa não inicia mais uma varredura de assets. A limpeza global roda uma vez por retorno ao menu principal, na capa offline estável por dois segundos, respeitando 30 segundos entre varreduras e sem sobrepor operações. O marcador CL2.Memoria.InicioDaLimpeza marca o disparo, não toda a duração da operação da Unity.
- A mochila libera a superfície de prévia ao fechar sem reconstruir modelos. Retrovisores liberam superfícies sem imagem ativa após 15 segundos sem captura recente (3 segundos sob pressão). Texturas, tamanho/cadência de capturas ativas e qualidade de renderização não foram alterados nesta etapa.
- O HUD reaproveita o texto quando tempo, etapa, jogador e idioma não mudam. O diagnóstico acrescenta heap gerenciado e estimativa de memória gráfica da Unity ao JSON v2, até 61 pontos por contador em 30 segundos. Dado ausente vira N/D; memória gráfica estimada não é VRAM física.
- Bancadas: 297.252 verificações de desempenho, 92 de mips e 31 Python. O cache fez 10.000 leituras repetidas sem alocação gerenciada no teste .NET. Cinco perfis de referência C# (512 fontes/169 referências). Sem build Unity ou medição real de RAM, memória gráfica ou FPS.

## 24/01 — LOD, oclusão e instanciamento
- Lotes estáticos de detalhe usam a mesma faixa por tamanho das regiões: objetos pequenos não somem tão perto; lotes grandes não mantêm enfeites detalhados tão longe. Mantém a transição suave e não troca malhas, texturas, distâncias de visão ou colisões.
- Blocos comerciais maciços, galpões sem interior e bases sólidas de Antutu podem ocultar lotes puramente visuais e sem sombra. Até quatro bloqueadores próximos por câmera; cada bloqueador precisa cobrir sozinho toda a caixa por uma face, com margem. Sem prova nas duas vistas de tela dividida, o lote fica visível. Portas, vidro, silhuetas com transição ativa e câmeras auxiliares não fornecem oclusão.
- Postes se agrupam também pela configuração do passe. Quedas e retornos invalidam apenas seus próprios lotes. Mantém sombras, difusor, câmeras e a volta ao renderer normal se o driver recusar instanciamento.
- Bancada: 188.945 verificações de corte e LOD (15.336 raios de referência), 25 de instanciamento e 29 Python de desempenho. Cinco perfis C# de referência, 510 fontes e 169 referências. Sem build, inspeção visual ou FPS no Unity Player.

## 23/01 — Streaming assíncrono do mapa
- O planejador regional existente continua fora da thread da cena nos lotes grandes. A montagem exterior agora usa uma fatia cooperativa de 1,5 ms em hardware leve/sob pressão e 2,5 ms nos demais, com no máximo uma ou duas combinações novas por quadro de gameplay, respectivamente. Checagem entre operações; o custo de uma única combinação pode exceder a meta. Operações adiadas continuam na fila por prioridade. Reserva, duas câmeras e descarte emergencial preservados.
- Interiores separam mobília, eletrônicos, espelhos e exposição em quadros distintos mesmo no perfil alto. Os detalhes de cada perfil e a geometria de colisão continuam iguais. Marcadores separam mesclagem e upload da malha para investigação.
- 39.747 verificações de regiões/navegação, incluindo 18 cenários de orçamento da fila; 29 testes Python e cinco compilações C# de referência. Sem build Unity ou novo FPS em aparelho.

## 22/01 — Profiling de CPU/GPU
- Linha de base real no Windows, i5-4210U/HD 4400, 4 GB, D3D11, 960×540 e escala 50%: 41,4 FPS em 30 s, P95 de 47,0 ms, P99 de 109,4 ms, pico de 1.027,5 ms e 57 quadros de pelo menos 50 ms. CPU ocupada/GPU de 17,1/14,2 ms em médias amostradas, não no pico. Aproximadamente 1.552 draw calls por quadro; houve quatro coletas de geração 0, sem leitura dos bytes de GC. Uma segunda volta foi relatada como semelhante, sem arquivo. Nenhuma atribuição do pico ao disco, CPU, GPU ou GC a partir disso.
- Exportação v2 mantém compatibilidade e inclui CPU, GPU, draw calls e bytes de GC por trecho com cobertura explícita. O laudo aceita arquivos antigos e recusa somas incompatíveis; a meta de redução de draw calls não é validada com cobertura parcial. Marcadores no Profiler separam atualização, observadores, exterior e moradores; sem mudança de qualidade ou gameplay.
- 29 testes Python, cinco compilações C# de referência e laudo executado sobre captura real anterior à mudança. Sem nova build de Player, ganho de FPS ou causa do travamento confirmados.

## 21/01 — Presets e modo cinematográfico
- PC: botão **Usar recomendado** usa memória, GPU e resolução para escolher entre Super baixa e Alta, preservando qualquer escolha existente até o clique e sem promover automaticamente a Ultra. Ajuste adaptativo reativado quando suportado ao aceitar a recomendação. Xbox e Costa Mobile conservam seus perfis dedicados.
- F7 abre a foto; F9 aplica Alta ou Ultra temporariamente no PC conforme o orçamento. Ultra pede pelo menos 16 GiB de RAM, 6 GiB de VRAM e baixa pressão. Foto cinematográfica não ativa em GPU por software, saída acima de 2,3 MP, pressão alta ou memória pressionada. Só a foto muda; sair, perder foco ou ficar incompatível restaura o perfil anterior.
- 50.524 verificações de perfis, 46 testes Python e cinco compilações C# de referência. Windows e Xbox são as builds de validação solicitadas; validação visual e FPS exigem rodar o jogo.

## 20/01 — Partículas e pós-processamento cinematográfico
- Poeira de contorno macio, fragmentos facetados e faíscas com cauda mais fina, usando os três emissores existentes. O fade agora muda a transparência sem trocar a forma. As marcas de chão continuam com o desenho anterior. Nenhuma textura, luz, sistema ou passe extra; limites e sequência de emissão preservados para os níveis válidos.
- Planos cinematográficos em desktop moderno, no Alto/Ultra sem pressão, ganham aumento gradual e limitado do halo e um contorno de lente suave. O jogo devolve o peso ao clima ao sair da cena. Foto, pausa, tela dividida, Android, Xbox, perfil extremo, pressão ou Reduzir Clarões não ativam esse reforço. Mesmo volume, limiar de realce e exposição.
- 44 testes Python, 203.940 verificações de fotografia, 893.788 emissões de referência comparadas em bancada, seis compilações HLSL e cinco perfis C# de referência. Sem build, imagens do Player ou FPS medido.

## 19/01 — Materiais PBR, texturas e modelos
- Tijolo aparente próprio para fachadas selecionadas do porto, da oficina de Calado e do Morro da Maré. A textura antiga de calçada não é mais usada como tijolo. Módulo de 96 × 32 cm com 16 peças desencontradas, juntas, cor e relevo próprios.
- Três mapas originais de 128 × 128, 74.518 bytes no repositório: albedo sRGB, normal tangente e máscara linear R=metal (zero para barro), G=oclusão, A=brilho. Android, perfil leve do launcher e máquinas com até 4 GiB não carregam a máscara nova. Cor e relevo continuam; o material usa brilho médio. Sem sobrepor o detalhe genérico de concreto no Ultra.
- 10 casas e quatro puxadinhos usam a fachada métrica com quinas chanfradas. Substitui as antigas tiras laterais decorativas. Sem colisores extras, mudança de pontos do mapa, alteração de saves ou mensagens de rede.
- 41 testes Python, 336 triângulos de fachada verificados, 95.700 amostras de caminhada, cinco perfis C# de referência. Sem build, captura no Player ou medição de FPS.

## 18/01 — Céu, nuvens e ciclo dia/noite
- Aurora azul e rosada, poente violeta e dourado. A diferença também aparece na luz do sol e no reflexo do mar, com intensidade menor sob nuvens e chuva.
- Bancos baixos e cirros passam a percorrer trajetórias distintas; o céu estrelado se move com o relógio do mundo e a Lua recebe um sombreado no próprio disco. A virada de 24h para 0h é contínua.
- Mesmo passe de céu, sem textura ou câmera nova. Perfis leves preservam os limites de camadas; não muda duração do ciclo, horário das missões ou sincronização de rede.
- 165.974 checagens de óptica, 37 testes Python, seis compilações HLSL do céu e cinco perfis C# de referência. Sem build Unity e sem teste visual ou FPS no Player.

## 17/01 — Clima e superfícies molhadas
- A chuva visual ganha rampas de entrada e saída; a película de água demora mais a secar que a cortina de chuva. Pausar não acelera a secagem, a volta de suspensão limita o passo e o menu não herda a reserva da última partida.
- A pancada da Orla molha as poças e as marcas na região atingida, não a cidade inteira conforme a posição da câmera. As duas telas calculam a mesma umidade por ponto do chão; a cortina e os respingos próximos conservam o orçamento e a referência do observador principal.
- Gotas nas poças respondem à chuva, rodas leem água pelo ponto de contato aproximado do carro, e a miragem respeita a película remanescente. Sem emissores, texturas ou passes de renderização novos; relógio e aderência de gameplay não mudaram.
- 102.467 verificações de óptica, 36 testes Python e 324 variantes dos shaders com URP 17.3.0. Cinco perfis de compilação C#; sem nova build, teste visual no Player ou medição de FPS.

## 16/01 — Reflexos em carros, vidros e superfícies
- Pinturas metálica, fosca e perolizada usam parâmetros distintos do material existente. As sondas prontas de rua, orla e interior também passam a responder separadamente à hora e às nuvens; sem cubos extras ou novas câmeras de captura.
- Para-brisa e vitrines usam a mesma faixa do céu. Na cabine diminui a contribuição da sonda de frente sem aumentar a opacidade. No Android com preset baixo ou sob pressão, o vidro continua usando só a aproximação do céu.
- Poças refletem o mesmo céu, com borrão variável conforme o filme de água, a chuva e as ondulações. As portas e o custo máximo do traçado de tela não mudaram. Sem alterações em saves, sala ou aderência dos pneus.
- 344.312 verificações na bancada de luz, 36 testes Python e cinco perfis de compilação C#. Quatro shaders: 324 variantes HLSL compiladas com DXC e includes da URP 17.3.0. Não equivale a uma build Unity ou a medição de FPS.

## 15/01 — Iluminação global e interiores
- A iluminação ambiente das fachadas absorve um pouco mais do rebote do piso regional sob céu aberto; nuvens, água e noite atenuam o termo. É uma aproximação difusa, não GI em tempo real.
- Cada tipo de prédio tem abertura própria à luz do dia. A frente recebe um tom mais próximo da fachada, sem reativar interruptores. Nos andares superiores com laje e em presets compatíveis, a luz natural decai a partir da fachada no shader de piso existente e pode aparecer com as lâmpadas apagadas.
- Sem novos componentes Light, texturas, sombras ou capturas. Android e perfis leves não ganham a passagem de piso. Nos perfis compatíveis, o piso natural pode manter o desenho existente ativo de dia mesmo com as lâmpadas apagadas.
- Cinco compilações C# de referência, 299.666 verificações na bancada de luz e quatro compilações isoladas DXIL/SPIR-V do piso. Sem renderização no Unity, medição de FPS ou build nesta etapa.

## 14/01 — Segurança defensiva, reconexão e estabilidade
- Queda sem suspensão agora tenta voltar também pelo serviço MPS. LAN e Noray preservam a retomada; o relay legado mantém sua eleição separada. A retomada exige identidade da sala e vaga do perfil anterior, sem entrar como perfil novo. Repetir suspensão não estende o prazo aberto.
- Fila local de feedback limita avisos cosméticos durante pausas, sem descartar os que acionam progresso, conquistas ou derrota. Protocolo 56 e formato do save preservados.
- 30 cenários de reconexão, salas, coop e réplicas (92 conexões, 34 retomadas), mais 96.465 checagens de rede e cinco compilações de referência. MPS real e validação da build não foram executados.

## 13/01 — Tela dividida no Windows e Linux
- O jogo respeita o dispositivo ativo de P1 (teclado/mouse ou controle) quando há mais de um controle conectado. Dispositivos atribuídos a um jogador não alimentam o outro.
- Na reconexão, a partida continua pausada até os controles estarem neutros; aceitar com A ou manter gatilhos/analógicos segurados não dispara uma ação ao voltar. Modos vertical/horizontal e entrada com dois controles no Xbox preservados.
- Compilações de referência e bancadas verificam a lógica. Teste com periféricos reais no Player ainda pendente.

## 12/01 — Fuga e perseguição cooperativas
- O host libera a saída após os dois confirmarem e inicia uma perseguição de uma estrela por participante. A fuga só termina no ponto de encontro depois que ambos deixam de ser procurados.
- Antes da abertura, preso ou parceiro pode desistir. A tentativa só restaura a pena anterior se ainda for dona da extensão do prazo; não substitui uma detenção mais recente. Fuga solo no multiplayer preservada, sem teleporte ou crédito novo.
- 21 cenários de fuga, detenção e procura passaram em TCP/KCP, com 59 conexões, sete retomadas e 7.583 passos de rede. Sem Unity Player.

## 11/01 — Assaltos cooperativos
- O quadro mostra quem confirmou saída e quem ainda falta. Se alguém sai da zona antes do fim, o host retira apenas aquela confirmação; o jogador pode voltar e confirmar de novo. O fim do golpe continua exigindo toda a equipe original e o crédito continua sendo registrado uma vez.
- A janela de coordenação usada pelo host é a mesma mostrada no quadro, incluindo os 25 segundos com operador. Iniciar só fica disponível para o líder quando todo mundo está pronto e os papéis são válidos.
- Nenhuma alteração de protocolo ou schema de save. Bancada valida a saída e o retorno, a publicação de estado e os recibos de recompensa em TCP e KCP.

## 10/01 — Amigos, convites e sessões
- Jogo e launcher passaram a usar o mesmo controle de convites. O jogador vê quando já enviou um convite e pode retirar o envio no painel **Amigos**. Retirar é um aviso ao destinatário, não revogação do código da sala.
- Não substituir a sala ou uma entrada em andamento por um convite. Quando um convite expira ou é retirado enquanto a tela de senha está aberta, ela é fechada e não reutiliza aquela senha.
- A lista de convites e o estado local de envio não são carregados para outro titular de conta. Salas cheias não aparecem como convidáveis.
- Bancadas integradas: 16/16 cenários, 48 conexões, 19 retomadas e 4.009 passos de rede; 96.465 checagens de rede; cinco compilações de referência. Sem tráfego ao Friends real ou build jogada.

## 09/01 — Sincronização online
- Jogadores remotos param de animar a passada após uma interrupção de quadros. Veículos mostram a posição mais recente depois de uma troca de motorista ou reposicionamento; se a conexão atrasa, a velocidade visual não fica presa no último valor.
- NPCs remotos se reposicionam em saltos grandes em vez de deslizar pelo mapa; são réplicas dos NPCs do host. Nenhuma dessas regras altera a física, recompensa, posse ou protocolo 56.
- 96.461 checagens de rede, 21 cenários de integração TCP/KCP, e cinco compilações de referência. Sem medição no Player.

## 08/01 — Arquitetura do servidor da sala
- O host agora lê os canais em rodízio, sem dar a primeira vez fixa ao jogador que entrou por último. Cada conexão tem o mesmo teto de leitura, e saída/recusa não desloca os canais restantes.
- Separadas as etapas de leitura de pedidos, simulação autoritativa e publicação. Continuidade de poses e comandos, senha, lotação, retomada e prêmios continuam no anfitrião. O relay só transporta; não foi criado servidor dedicado separado.
- Teste novo com quatro conexões, saída e retomada: cada participante inicia o giro uma vez; o estado confirmado pelo host chega a todos.

## 07/01 — Fechamento da campanha
- Ao voltar de segundo plano, a cutscene reposiciona a dublagem no relógio da legenda e só então reproduz; em salas segue o relógio do anfitrião. Um WAV que ainda carrega não segura o ajuste de volume das outras falas.
- **Diário → Seu final** resume o desfecho registrado e deixa rever sua cena em solo a pé, em segurança, sem outra decisão ou prêmio. Liberdade, Império e Queda preservam suas consequências no pós-jogo.
- **Uma Última Volta** volta a estar acessível no catálogo principal: cais, praça e mirante. O epílogo solo conserva o final em cada carregamento, inclusive de saves antigos, e não paga nem toca a cena final de novo ao terminar.
- **Recarregar save** mostra o número de etapas gravadas e exige confirmação. Proteções rejeitam marco de outro capítulo, versão incompatível e retomada durante gravação ou em situação insegura. Não há mudança de formato do save nem no protocolo.
- Bancadas: 610 verificações de campanha, 57.440 de animação e legendas, oito cenários de rede, cinco compilações de referência. Catálogo dos finais: seis WAVs e legendas PT/EN. Sem build nova ou teste em Player.

## 06/01 — Missões especiais
- Em Diário → Replays e extras, o Palco da Orla ganhou ensaio solo de 24 batidas, com percussão, baixo ou teclas, usando as notas do palco existente. O show multiplayer continua separado, com seu placar original.
- O ensaio pausa o mundo sem avançar a história. O áudio local é liberado ao sair. O protagonista padrão usa a malha Calado; nenhuma etapa da campanha, carteira ou protocolo mudou.

## 05/01 — Grandes golpes em múltiplas etapas
- O Grande Golpe ganhou uma sintonização de quatro símbolos no lugar de só confirmar o contato com Duda. É um quebra-cabeça fictício sem cronômetro, com resposta visual, nova tentativa imediata e entrada por teclado, controle ou toque. O painel **Etapas da operação** no diário mostra as sete etapas, o progresso confirmado e se a equipe está aguardando reconexão.
- No solo, o rádio avança pelo checkpoint normal; no grupo, continua com quem recebeu esse papel e só avança após confirmação e gravação do anfitrião. Chaves, píer, livro-caixa, carro marcado, entrega na marina e fuga ainda são necessários; formato do save, numeração, prêmios e protocolo foram preservados.

## 04/01 — Infiltração e furtividade
- No Hotel Atlântico, copiar a lista agora confere o andar, a postura e o alerta pelas mesmas regras no solo e na sala. O HUD diferencia chegar ao marcador, agachar, esperar passar o alerta e ser visto pelos guardas do jogo.
- Duas passagens discretas nos patamares do 2º e 6º andares permitem atravessar os bloqueios do saguão e do 5º andar sem eliminar os guardas. O caminho direto continua disponível. No multiplayer, o anfitrião valida a interação e grava a etapa antes de replicar o avanço ao grupo.
- A rota alternativa não muda a numeração das etapas, o formato do save, o protocolo ou os pagamentos. O terminal da suíte e o restante da missão continuam necessários.

## 03/01 — Perseguições cinematográficas
- Fuga de Táxi, travessia costeira, Apagão, Comboio Fantasma, divisa e transporte das provas ganharam indicações próprias. As fugas distinguem patrulha a caminho, contato, busca e refúgio. A faixa usa espaço livre no HUD, sem tomar o lugar de uma interação.
- A câmera externa reage ao ritmo da perseguição e relaxa na busca, respeitando o ajuste de lente e Reduzir Movimento. Não toma a câmera nem usa câmera lenta. A trilha de sinais é pontual, respeita diálogos e não repete no mesmo trecho ou ao reconectar.
- Nos percursos com alternativa, a orientação só muda com vantagem real e o segundo portão aparece também para clientes na sessão. No Comboio Fantasma, a instrução avisa quando descer para pegar o manifesto e a coleta solo usa a posição real da escolta, como no host.

## 02/01 — Protagonistas e antagonistas
- Diário → Contatos → Elenco da história reúne 12 fichas possíveis, com papel na trama e desdobramentos das escolhas. Rafa e Duda abrem a lista; aliados, antagonistas e contatos de desvios aparecem conforme a história confirma os encontros. Não é preciso criar outro save.
- Em Amigo ou Inimigo, o objetivo não entrega mais o nome do infiltrado. Lia confirma a descoberta ao receber as provas; a sala exibe a informação após a etapa confirmada pelo anfitrião. O diário não altera condições dos objetivos, pagamentos, vozes gravadas, saves nem protocolo de rede.

## Garagem e HUD de toque
- As abas Comprar e Meus carros usam o mesmo visual da pausa. O catálogo pode ser percorrido por arrasto, botões ou roda; compra, retirada, oficina e cofre continuam usando as validações existentes. A troca de aba não libera compra nem retirada fora do guichê correspondente.
- No Android, o centro livre aceita arrasto de câmera, inclusive acima dos controles. Manche, câmera e pedais têm dedos independentes. O motorista ganha acelerador e ré sem perder o freio ou o manche; passageiros não recebem os pedais. O HUD adaptativo oculta ações de combate fora de contexto e o editor de toque permanece compatível com o modo canhoto.

## 01/01 — Introdução e tutorial da campanha
- O briefing do primeiro capítulo espera o fim de manobras, preserva os diálogos e tenta mais enquadramentos. Ao fim da cena, ao pular ou no fallback, o cartão de Última Corrida indica o táxi marcado.
- Na Última Balsa, a parada precisa acontecer de verdade antes da conversa a pé. Se o carro voltar ao início do percurso, as etapas de direção são limpas sem zerar o relógio. A tentativa de saída bloqueada recebe instrução. O menu de pausa mostra a instrução atual e distingue encerrar o treino avulso de pular para a campanha.
- Saves e progresso da campanha coletiva foram preservados. Bancadas de tutorial, introdução, HUD e sessão e cinco perfis C# de referência. Builds de Windows, Android e Xbox seguem separadas, sem publicação de release oficial.

## Dia 31: eventos e atividades no Modo Livre
- Eventos da cidade aparecem mais cedo: primeiro intervalo de 75–105 segundos, seguintes de 135–225 segundos, sem repetir o mesmo evento em sequência. O mapa mostra o ponto ativo e permite marcar o GPS sem interferir na campanha. O destino temporário é limpo quando o evento termina ou muda.
- A recompensa da blitz exige participação realmente observada (pelo anfitrião na sala). No solo, uma falha temporária ao salvar não consome a recompensa nem altera o saldo antes da confirmação.
- Circuito do Morro: passeio opcional a pé no solo, com três carimbos na praça, quadra e patamar do Morro da Maré. Paga $135 após gravação e permite repetir a confirmação se ela falhar; o GPS manual continua prioritário.
- Bancadas de eventos, Circuito e regressões dos dias anteriores. Cinco perfis C# de referência. O smoke opcional da build Linux checa também o piso das quatro interações do Circuito e o crédito no save isolado.

## Dia 30: economia, imóveis e personalização
- A venda de saque no solo confirma saldo, mochila e extrato na mesma gravação. Falhas de disco ou carteira cheia preservam os itens. O extrato distingue operações que antes apareciam como compra genérica.
- As três vilas podem ser compradas em salas normais. O anfitrião valida a posição, o preço e o saldo; posse e débito persistem juntos. O armário externo dá acesso ao figurino sem mudar portas ou colisores compartilhados.
- O guarda-roupa solo guarda três combinações por perfil, com prévia antes de equipar. Peças não compradas ou registros inválidos são recusados. O provador acompanha a variação equipada e ajusta o painel à área segura da tela.
- Verificação em bancada: venda, posse, reabertura, retomada, guarda-roupa e sala TCP/KCP. Cinco perfis C# de referência; protocolo e formato dos saves existentes preservados. Sem build ou teste jogado no Unity.

## Dia 29: polícia, perseguições e níveis de procurado
- No solo, patrulheiros incapacitados ou fora da navegação deixam de manter o contato. A fuga natural é concluída antes de nova leitura de placa, o progresso da prisão não pula em quadros longos e a tropa especial não entra como reforço comum.
- Na sala, o anfitrião prioriza as estrelas e, entre níveis iguais, o contato confirmado. Patrulha e viaturas preservam o alvo em empate. A prisão e o confisco não são publicados enquanto a gravação da apreensão não for confirmada.
- O HUD distingue patrulha a caminho, contato, busca e refúgio; mostra cinco níveis no solo, inclusive no P1 da tela dividida, e seis na sala. O aviso de busca sem prazo só menciona saque quando ele está na mochila.
- Bancadas da perseguição/HUD, integração TCP/KCP e cinco perfis C# de referência. Protocolo 56 preservado. Sem build ou teste jogado no Unity.

## Dia 28: combate, armas, cobertura e ragdoll
- Rastro, clarão e luz do disparo são atualizados mesmo fora da mira, em veículo ou durante menus. Trocar de arma limpa a dispersão acumulada; o P2 não aplica assistência de mira durante a recarga.
- A cobertura verifica a origem e a passagem da espiada em consultas sem alocações, do lado do jogador e do anfitrião. Uma origem obstruída cancela a abertura. Camadas e gatilhos ignorados continuam os mesmos.
- Um novo impacto restaura as juntas antes de substituir a pose de queda. A distância de detalhe usa uma margem para reduzir trocas perto do limite, também nas réplicas, sem mudar colisores nem autoridade de rede.
- Validação em bancada: combate e cobertura, rig .NET/FBX e rede TCP/KCP com dois jogadores (inclusive confirmação de disparo e recarga). Cinco perfis C# de referência; protocolo 56 preservado. O smoke Linux inclui cobertura física e foi compilado, mas ainda não foi executado no Player.

## Dia 27: movimentação, animações e parkour
- No movimento local do P1, soltar a corrida reduz a velocidade gradualmente sem aumentar a velocidade existente. Mira, agachamento e regras do anfitrião mantêm os limites rígidos.
- A árvore de caminhada e corrida Reborn mantém a última direção durante a parada, suaviza a inversão e continua na mesma fase do passo. A mudança é visual e acompanha a árvore compartilhada, sem mandar novos dados pela rede.
- No parkour local, a detecção de bancos baixos consulta a face a uma altura menor e só usa o topo da própria peça. Um topo mais fundo bloqueado não impede testar o próximo; ambos precisam de espaço real para a cápsula. Na sala, permanece a sonda padrão.
- Bancadas de locomoção, animação, apoio e sessão foram executadas. O smoke Linux opcional agora verifica banco estreito, teto bloqueado e o retorno da cápsula ao chão; não executado neste lote.

## Dia 26: colisões e avarias dos veículos
- Colisões distinguem raspão de impacto direto e usam a aproximação na direção da batida, inclusive contra um veículo em movimento. Entre contatos no mesmo quadro, o evento selecionado é o de maior intensidade nessa direção. As varreduras e o espaço ocupado pelo carro permanecem conservadores.
- Toques leves acumulam menos avaria; pancadas fortes preservam o limite anterior. A blindagem influencia as batidas no solo e na sala normal, sem alterar o protocolo ou o formato do save.
- O anfitrião continua calculando cada contato e confirmando suas avarias. O critério de incêndio usa o dano recém-confirmado, em vez de esperar a réplica visual.
- Validação: bancadas de avaria, condução e sessão; compile de referência para Windows, Linux, Android e dois perfis de Xbox. O smoke opcional do Player Linux agora inclui batidas de frente e de ré, pressão contra parede e reparo; não executado neste lote.

## Fechamento do Dia 21: frota, guincho real e dupla local
- Caminhão, guincho e ambulância dedicados têm carroceria, cabine, portas, rodas e colisão próprias. Nascem nos pátios de serviço e no Hospital de Santa Luz; não entram no catálogo nem mudam a posse ou índices dos 27 civis. Reposição segura de veículo abandonado respeita jogadores nas proximidades.
- O guincho real move o próprio carro no solo ou, na sala, um carro vazio com consentimento explícito do único proprietário conectado. O anfitrião verifica engate, área livre e soltura; não permite entrar, chamar na garagem ou tomar posse do veículo enquanto estiver preso.
- O plantão permite dirigir a ambulância emprestada, visível na vaga do hospital. O serviço civil continua possível. O paciente passa do local da ocorrência ao banco e ao ponto de entrega, sem ocupar visualmente um banco humano.
- O P2 local dirige e tem seu próprio turno, guia, HUD, destino e estado dos sete trabalhos. O pagamento vai para o mesmo save do Modo Livre local, sem criar outra conta. O mesmo carro não pode ser dirigido pelos dois.
- Protocolo 55: builds 54 e anteriores não entram em salas 55. Garagem/slots 0–27 preservados; frota de serviço da sala em 38–40.
- Bancada final: 160/160 cenários de sessão, 407 conexões, 112 retomadas e 41.678 passos. 128 quadros de sala densa com 16 jogadores/41 carros dentro de 32 KiB por quadro. Cinco perfis C#; chassi, áudio, menu e radar também passaram.
- O teste opcional do Player Linux usa perfil temporário, carrega HarborRun, entra no Modo Livre, confere bases e frota, conclui uma entrega e abre/desmonta a segunda câmera. Não mede FPS nem substitui teste humano em hardware real.

## 2026-12-21: Profissões no Modo Livre
- Sete opções em Pausa → Profissões, com orientação até os pontos de início e filtro Serviços no mapa. O guia não inicia trabalhos de longe; é preciso chegar e interagir. Há opção de encerrar o turno sem sair do jogo.
- Táxi tem embarque com prazo. Entregador retira encomenda e precisa parar no destino. Motorista particular transporta passageiros em rotas maiores e recebe bônus pela condução suave.
- Caminhoneiro (carga leve) e guincho usam Duna ou Serra. Retirada, alinhamento, parada, checkpoints e integridade afetam a remuneração. O carro rebocado é uma representação local do serviço, não um veículo de outro jogador transferido na sessão.
- Mecânico precisa de veículo próprio com desgaste, faz diagnóstico e percurso de teste; revisão e dinheiro são gravados juntos. O plantão de emergência usa carro civil de quatro rodas para atender e levar o paciente ao hospital. Não adiciona caminhão pesado nem ambulância dirigível.
- No online, o anfitrião valida motorista, local, etapa e pagamento. Novos contratos não podem começar sobre outro turno ativo. TCP/KCP de bancada cobre confirmação, reconexão e gravação sem duplicidade. O protocolo passou de 53 para 54: builds anteriores não entram em salas novas.
- Validação conjunta: 153/153 cenários, 397 conexões iniciais, 112 retomadas e 41.061 passos TCP/KCP; 128 pacotes de sala densa dentro do envelope; cinco perfis C# sem erros (457 fontes). Regressões de interface, HUD, mapa e campanha passaram.
- Sem build Unity ou teste jogando neste lote. Pontos, animações e aparência prática devem ser conferidos no Player.

## Garagem: apresentação e retirada regional
- A garagem usa os cartões, botões, contraste e seleção do menu de pausa, mostra o total da coleção, a prévia 3D e separa retirada da entrada na oficina. Reutiliza o foco do teclado/controle e o toque do painel seguro.
- Os guichês de Calado, Antutu e Vice entregam o carro próprio nas vagas externas R1/R2 sinalizadas; a bomba não é usada para retirada. A oficina mantém as vagas cobertas. Solo e anfitrião tentam a segunda vaga quando a primeira está ocupada ou não comporta o modelo; se nenhuma servir, não movem o carro. Outros locais existentes preservam a busca local.
- Catálogo dos 27 civis, saves e protocolo 53 preservados. A bancada verifica posse, recusa de carro ocupado, entrega comum sem mover o jogador, redirecionamento de vaga e entrada exclusiva na oficina. A aparência e as colisões reais continuam para Player.

## 2026-12-20: Atividades automotivas
- Antutu e Vice ganham corridas noturnas em seis portões. Calado tem drift com zona, pontuação e combo; a Rodovia Costeira tem arrancada de 120 m com alinhamento, espera pelo verde e queima de largada. Provas têm HUD, checkpoints, prêmio gravado com o recorde e validação pelo anfitrião nas sessões online.
- O Encontro do Pátio Costeiro, junto à Oficina Costeira de Santa Luz, tem vitrine 3D e julgamento solo em três temas com recordes por slot. Online, usa as fases de inscrição, voto e resultado dos encontros públicos/privados validadas pelo anfitrião.
- Distância percorrida, carga, nitro e derrapagem alteram o consumo ou o desgaste. A condição reduz a resposta do veículo conforme piora, e tanque vazio preserva marcha de emergência. Calado, Antutu e Vice têm uma vaga externa de abastecimento e uma coberta de revisão com sinalização; o serviço só se aplica após débito e gravação. O estado do carro próprio persiste e saves sem condição começam novos.
- O mapa mostra as quatro provas, o Pátio Costeiro e os três pontos de serviço. As marcações existentes de Drift e Corrida preservam as visitas salvas.
- Protocolo 53: o anfitrião usa a condição na validação de direção. Toda a sala deve jogar na mesma build atual; entradas de versões antigas são recusadas antes de sincronizar estado. Catálogo online dos 27 civis preservado.
- Validação: 143/143 cenários de sessão, 379 conexões, 108 retomadas confirmadas e 38.119 passos em TCP/KCP de bancada. A fatia densa de 16 jogadores e 28 veículos coube em 32 KiB. Cinco perfis C# e suítes de campanha, saves, chassi e mapa passaram.
- Sem build Unity, FPS medido ou confirmação visual em Player. Próximo dia do roadmap: profissões em 21/12.

## Frota online completa (complemento dos dias 18 e 19)
- Os 27 modelos civis agora aparecem na concessionária, garagem e oficina também nas salas online. O anfitrião valida preço, posse, disponibilidade da vaga e saldo antes de gravar ou entregar.
- Protocolo 52: garagem em 0–27 (inclui viatura fora do catálogo); trânsito compartilhado em 28–37; carro da missão da prisão continua exclusivo do solo. Cliente e anfitrião comparam a versão e a assinatura da frota no primeiro contato. Builds 51 precisam atualizar para entrar em salas 52.
- O save mantém seus IDs, os 64 bits de tuning e a migração de 16/17/20 para 28. O estado compacto de veículos mantém a precisão e os campos dentro do limite de 32 KiB; o teste com 16 jogadores e 28 veículos na mesma região preserva a visibilidade. Bancada TCP/KCP comprou os 27 em cada transporte, conferiu débitos e recusas, entregou e tunou o último slot e verificou save e reconexão. Incompatibilidade foi testada em ambos os sentidos em TCP. Sem teste no Player ou build Unity.

## 2026-12-19 — Tuning visual e mecânico
- A oficina usa categorias Visual, Mecânica e Detalhes, mostra as peças instaladas, oferece paleta e RGB com pintura de fábrica, e permite conferir a aparência antes de comprar. A aplicação offline só ocorre depois do débito e da gravação bem-sucedidos.
- Envelopamento projetado na carroceria, três desenhos de rodas e neon sob chassi. As peças voltam ao original sem perder cor, dano ou outros ajustes; prévia e carros usam a mesma montagem.
- Rodas mudam a resposta da direção; suspensão muda amortecimento, rolagem e recuperação na deriva. Turbo entrega potência em três estágios progressivos e tem som de válvula; nitro continua separado. Escapes modificam geometria e timbre.
- Reutiliza as opções existentes: protocolo 51, os 64 bits do tuning, 27 modelos civis no modo local e o catálogo anterior no multiplayer (ampliado para 27 no protocolo 52). Compra de todas as opções principais, reabertura do livro e falha de disco foram exercitadas; a compra online foi testada em TCP e KCP com o anfitrião cobrando e replicando.
- Validação: 135/135 cenários de sessão (TCP/KCP); cinco perfis C# sem erro; 198 estágios/variantes compilados com DXC e URP 17.3; 2.418.372 verificações de chassi e 169.808 de áudio em bancada. A oficina passou 20.645 verificações de geometria/alternância e o grafismo foi avaliado em 42 malhas completas e leves. A geometria de aro distante é mais simples e o neon não adiciona luz dinâmica.
- Banco de testes reaproveitável: `Tools/OficinaVisualSmokeTests`, `Tools/CostaCarros/validar_tuning_visual.py` e `Tools/SessionIntegrationTests -- oficinadetuning` (referências especificadas no projeto).
- O tuning preservou o formato do save, inclusive após a ampliação da frota de rede. Não houve build Unity, inspeção visual ou audição no Player, nem FPS medido.
- Próximo: 20/12, corridas de rua, arrancadas, drift, combustível e desgaste.

## 2026-12-18 (sessão atual)
- Lido roadmap Notion (55 dias, 8 fases) e analisados sistemas existentes de veículos/garagem/oficina/áudio/tráfego.
- Implementados 8 novos veículos jogáveis locais (IDs 20–27, garagem 28):
  - Furia (supercarro V10), Corvo (hipercarro V12), Falcao (cupê esportivo RWD), Lince (hatch GT esportivo FWD),
  - Brasa (hatch popular), Vila (sedã popular), Serra (SUV urbano),
  - Flecha (moto esportiva, novo modelo CLM2).
- Geradores atualizados: `Tools/CostaCarros/coach.py` (7 novas carrocerias CLV1 + refinamento de perfis existentes Compact/Samba), `marina.py` (Flecha), `validate.py`/`validar_marina.py` ajustados.
- Integração C#: enum/handling/balance (`CostaVehicle.Dinamica.cs`), garagem/loja (`CostaVehicle.Garagem.cs`, `CostaDealership.cs`), construção/cabine/abrigo/build/áudio/desmanche/spawn/câmera.
- Melhoria de modelos existentes (18/12): ajuste de perfis Compact/Samba no gerador CLV1 e regeneração de seus packs; manutenção da compatibilidade dos demais.
- Validação medida:
  - `python -B Tools/CostaCarros/validate.py` OK (38 packs, 77666 Lite / 238860 detailed tris) após refinamento.
  - `python -B Tools/CostaCarros/validar_marina.py` OK (kits/encaixes/referências, inclui Flecha).
  - `dotnet run --project Tools/ChassiSmokeTests/ChassiSmokeTests.csproj -c Release` OK (2161805 verificações). Texto hardcoded "14 modelos" removido.
  - `dotnet run --project Tools/AudioVeiculosSmokeTests/AudioVeiculosSmokeTests.csproj -c Release` FALHA em asserção de clima pré-existente/não relacionada a veículos (`clima real, com temporal na região`, linha 122) após passar loop de veículos; correção aplicada no áudio da Flecha para passar o loop.
- Não executado (bloqueio/escopo): Unity Editor/Play, build/compilação do jogo Unity, testes mobile/Xbox reais, benchmark FPS (não compilamos o jogo nesta sessão).

## Revisão posterior dos commits do OpenCode
- Corrigidos dois erros de compilação no escapamento e nos rótulos dos novos modelos. A concessionária passou a mostrar até sete modelos por página, com seleção visível, foco estável e preço exibido igual ao cobrado pelo host no online. O jogo mantém os IDs e preços-base existentes.
- Corrigida a migração do livro de contas: saves de 20 vagas não eram aceitos depois da expansão para 28. A bancada reproduziu a falha antes e conferiu saldo, posse, carro ativo, tunagem e extras após carregar e reabrir arquivos de 16, 17, 20 e 28 vagas.
- Os oito veículos e os refinamentos de Compact/Samba foram preservados. Validadores dos 38 packs de carro e dos kits/encaixes (incluindo Flecha) passaram; chassi 2.203.728 verificações e áudio 169.458. A falha antiga de áudio não se reproduziu nesta revisão. Sem Unity Player, build ou FPS medido, sem expandir o catálogo online ou alterar o protocolo.

## Santa Luz Viva e Maré Alta · Frequência das Garças
- Santa Luz: oito moradores seguem rotinas costeiras por horário e chuva, seis estabelecimentos exibem fases de atendimento e a frota redistribui a população existente. Feira da Orla, Volta de Santa Luz e Vigília são atividades voluntárias do Modo Livre solo. A feira atrai pedestres; a frota usa as ruas livres durante interdições pontuais.
- Maré Alta: seis capítulos em 29 etapas. No posto da Marina o jogador pode entrar em dupla local/online ou usar apoio automático no solo. O piloto conduz; a pessoa no rádio recebe os sinais e guia os trajetos. Duas travessias usam a lancha e o Farol do Cobre reage aos sinais. As confirmações são limpas quando alguém cai; o anfitrião mantém a vaga e o checkpoint da sessão.
- Bancadas de regras, geometria, transporte e referência C# em cinco perfis. Não houve nova build Unity, teste físico de controles ou medição de FPS. [Roteiro para o Player](docs/santa-luz-mare-alta-qa.md).

## Pacote HD opcional v1
- Oito materiais originais (24 mapas 2K) em ZIP separado de 118 MB. Suporte local para Windows e Linux, com opção gráfica desligada por padrão. Materiais aplicados aos carros, à prévia da garagem/concessionária, à Oficina Costeira e à orla. O modo Super Batata não carrega o pacote.
- Validação dos arquivos e do fluxo de ativação/restauração com API gráfica simulada; aparência e desempenho no Player ainda precisam ser validados. [Instalação e QA](docs/pacote-hd.md).

## Geometria HD, carros e Orla Cinematográfica
- Brasa, Vila, Serra, Fúria, Corvo e Falcão ganham geometrias próprias para carroceria, óptica, rodas e cabine. A frente, as laterais, os acabamentos traseiros e os painéis retroiluminados não substituem física ou pivôs.
- A orla ganha quatro trechos decorados, incluindo sacada, marquise, hospital, boteco, vitrines de quiosques e quatro postes âmbar. Limite de uma luz sem sombras solo e duas em tela dividida, com alívio sob pressão gráfica.
- O visual extra usa o ZIP v1 já disponível e fica fora do modo Super Batata. Sem alterar colisores, missões, salvamento ou protocolo. [Roteiro no Player](docs/pacote-hd-geometria.md).
- Bancadas: 317.739 verificações veiculares e 9.676 verificações geométricas da orla. A compilação de referência da integração passou em Windows, Linux, Android, Xbox GameCore e Xbox UWP. Não houve build Unity nem teste no Player nesta rodada.

## Pacote Ultra opcional
- 30 casas do Morro, três torres de Antutu, mercearia, galeria, garagem e pátio. Interiores físicos são locais; decoração externa não muda a colisão online. A planta passou 18.140 checagens, incluindo passagem e folgas.
- Costa Motors: ateliê visitável com elevador de demonstração, dez carros existentes com detalhes de cabine, e alternância original/tuning. Catálogo e elevador passaram 2.582 checagens.
- ZIP de 277.782.797 bytes: 12 mapas 4K originais, verificados com CRC e decodificação completa, separados do jogo base. Instalação e requisitos em [Pacote Ultra](docs/pacote-ultra.md).
- Integração Ultra/HD: compilação de referência sem erros nos cinco perfis (Windows, Linux, Android, Xbox GameCore e UWP). Repetidos o teste de catálogo/elevador e o contrato do Pacote HD anterior sem regressão na bancada. Nenhuma build Unity ou medição de FPS nesta rodada.

## HD e Ultra na build de PC
- Windows e Linux incorporam as 36 texturas em `StreamingAssets` após compilar. O empacotador confere a identidade oficial, tamanho, manifesto, formato e conteúdo de cada pacote antes do upload. A build de origem e mobile/console permanecem intocados.
- O menu detecta os arquivos integrados sem instalação à parte. Super Batata não carrega as texturas; pastas legadas só valem quando a integrada não existe.

## Iluminação e reflexos leves
- Cinco superfícies de Costa Motors/Oficina recebem luz indireta pré-calculada. Quatro ambientes capturados alimentam reflexos locais, sem novas câmeras de captura contínua.
- Sombras reais ficaram limitadas ao entorno; o contato usa pneus/pés e uma silhueta simples quando o perfil é leve ou tela dividida. Oclusão URP de meia resolução só na câmera principal desktop elegível.
- SSR molhado optativo no Alto/Ultra: redesenha apenas poças/manchas em meia largura e altura, não em tela dividida ou Super Batata. Quando falta cor visível, usa reflexo de ambiente. [Roteiro de aceite](docs/iluminacao-leve.md).

## Otimização de CPU, trânsito e streaming
- As quadras reaproveitam os testes de visibilidade do setor; o trânsito guarda direções de rotas fixas e só projeta candidatos próximos.
- Interiores usam um índice conservador para soleiras, streaming, avisos e zonas de áudio sem alterar ordem de decisão. O Super Batata evita trabalho repetido de HD/Ultra desativados.
- [Resultados de bancada e laudo para medição](docs/otimizacao-cpu-fps.md). As comparações contam operações, não FPS.

## Interiores, moradores e clima noturno
- Mercado, oficina, postos, garagem e hotel receberam mobiliário próprio; oficina e postos ganharam vitrines transparentes sem novos caminhos de colisão.
- Vinte atlas de 512×512, quatro novos cortes e gestos de orla, oficina e quadra dão variedade ao elenco existente; não há NPC extra nem mudança de protocolo. [Detalhes](docs/pessoas-da-rua.md).
- Placas e vitrines reagem à noite. Textura original para poças e gotas nos vidros é carregada de forma assíncrona; sem ray tracing ou câmera extra. [Roteiro integrado](docs/polimento-regioes.md).

## Litoral e tamanho
- Três vistas na Rodovia Costeira e um mirante no Morro da Maré. Santa Luz e Calado ganham mosaicos, azulejos e toldos listrados. O mar varia entre raso e oceano, tem espuma em duas praias e reflete a direção da lua.
- Carros próximos e prévias no desktop em Médio ou acima ganham verniz perolado dependente do ângulo, prismas nas ópticas, frisos de borracha e materiais de cabine.
- Os 36 mapas oficiais HD/Ultra não têm duplicatas. A recompressão verificou os pixels e reduziu em 20.162.362 bytes o espaço dos PNGs. Mesma instalação, sem pacote separado.
- Windows/Linux filtram resíduos comprovadamente exclusivos de autoria/depuração. O CI registra os 20 maiores arquivos. A auditoria de mídia não encontrou vídeos para converter; não alterou os loops de motor. [Detalhes](docs/litoral-e-tamanho.md).

## Janelas habitadas e expressão do elenco
- Oito composições de apartamento e três agendas por janela, no mesmo material de fachada e sem luzes físicas novas. Vitrines mantêm a apresentação original. [Janelas](docs/janelas-habitadas.md).
- Calado, Lia, Duda, Rui, Rafa e Varela recebem detalhes próprios de rosto, cabelo e figurino conforme aparecem nas cenas; reações refinadas de escuta preservam o envelope de voz do falante. [Aceite no Player](docs/rostos-e-janelas-qa.md).
