# Juice Scan: Perseguicao Policial, PIT e SWAT

- **Engine**: Unity (C# 9.0, plain engine APIs + `CostaSpatialAudio`, `CostaEffects`, `CostaHaptics`)
- **Scanner**: `juice_scan.py` v1.5.2 (258 files, 3198 functions scanned; 6 focused pursuit/PIT/SWAT moments verified in code)
- **Feel profile (P-23)**: Real-time control + simulated vehicle space + presentation polish

## Moments Covered

| ID | Moment | File & Function | Existing Feedback | Gaps |
|----|--------|-----------------|-------------------|------|
| M-01 | PIT maneuver impact | `Assets/HarborPrototype/CostaPoliceSystemPerseguicao.cs:62` `AtualizarPerseguicao` | Vehicle lateral/yaw impulse (`alvo.ReceberPit`) | Camera kick, haptics, brief solo slow-mo |
| M-02 | Wanted level escalation | `Assets/HarborPrototype/HarborRun.cs:4705` `UpdatePursuit` | HUD star count & `StatusBanner` text | Audio stinger on level-up |
| M-03 | Active patrol pursuit | `Assets/HarborPrototype/CostaPoliceSystem.cs:860` `UpdatePatrolCars` | Alternating beacon meshes (`Beacons[0/1]`) | Per-car spatial sirens (capped 2 mobile / 3 desktop) |
| M-04 | Close patrol proximity | `Assets/HarborPrototype/HarborRun.cs:5162` `OnGUI` | `CostaUrbanAudio` single ambient siren | Subtle desktop-only red/blue screen wash (`<= 2 Hz`) |
| M-05 | SWAT armored arrival | `Assets/HarborPrototype/CostaPoliceSystemSwat.cs:23` `AtualizarSwat` | Armored vehicle spawn + elite disembark | Uses patrol siren slot when active |
| M-06 | Police gunshot damage | `Assets/HarborPrototype/HarborRun.cs:4720` `UpdatePursuit` | `effects.CombatFeedback`, `CameraKick`, `hurtPulse` | None (already juiced) |

## Prioritized Suggestions

### Quick Wins (Impact >= 2, Effort 1)

- **S-01 — PIT Camera Kick, Haptics & Solo Slow-Mo**
  - **Moment**: `M-01` (`CostaPoliceSystemPerseguicao.cs:62` `AtualizarPerseguicao`, consumed in `HarborRun.cs:4705` `UpdatePursuit`)
  - **Technique**: Trigger `CameraKick(Mathf.Lerp(0.35f, 0.75f, e.Intensidade))`, `haptics.Play(CostaHaptics.Cue.VehicleImpact, Mathf.Clamp01(e.Intensidade * ganhoVibracao))`, and solo-only first-PIT slow-mo (`Time.timeScale = 0.35f` for `0.20f` unscaled seconds) with guaranteed restoration on pause, online transition, and `ResetRun`.
  - **Why**: P-04 (impact composite), P-16 (control before polish: never freeze online or while paused).
  - **Accessibility**: Respects `menu.CameraShake`, `menu.ReduzirMovimento` (suppresses slow-mo and camera kick), `menu.VibracaoColisao` / `menu.GanhoVibracaoChoque`.

- **S-02 — Wanted Level-Up Stinger**
  - **Moment**: `M-02` (`HarborRun.cs:4705` `UpdatePursuit`)
  - **Technique**: Play one-shot `CostaEffects.Cue.Lock` (`Resources/Harbor/Sfx2026/Lock.ogg`) at `0.34f` volume when `nivel > ultimoNivel && nivel > 0`.
  - **Why**: P-09 (clear state transition cue without cluttering HUD).
  - **Accessibility**: Routed through `CostaAudioMix.Canal.Efeitos` (respects user volume sliders).

### Medium Changes (Effort 2)

- **S-03 — Desktop Proximity Red/Blue Screen Wash**
  - **Moment**: `M-04` (`HarborRun.cs:5162` `OnGUI`)
  - **Technique**: Draw 1x1 `Texture2D.whiteTexture` tint when `nivel > 0` and nearest active patrol car is within `25f` meters. Disabled on `Application.isMobilePlatform`.
  - **Why**: P-18 (accessibility & headroom: keep alpha `<= 0.08f` and alternation `<= 2 Hz`).
  - **Accessibility**: Disabled on mobile; when `CostaTvSettings.ReduzirClaroes` is true, uses fixed low-alpha blue tint (`0.03f`) with zero alternation.

- **S-04 — Capped Spatial Patrol Sirens**
  - **Moment**: `M-03` & `M-05` (`CostaPoliceSystem.cs:860` `UpdatePatrolCars`, `CostaPoliceSystem.cs:256` `ResetAll`, `CostaPoliceSystem.cs:323` `Release`)
  - **Technique**: Attach `CostaSpatialAudio.Voice` with `UsarCurvaDaSirene()` and `"Harbor/CityAudio/Siren"` clip to the closest active patrol cars, capped at **3** voices on desktop and **2** voices on `Application.isMobilePlatform`.
  - **Why**: P-15 (stacking cap), P-09 (spatial threat readability).
  - **Accessibility & Budget**: Respects `CostaAudioMix.Canal.Veiculos` / `Ambiente` headroom (`0.22f` max gain) and releases/stops on `ResetAll()` and `Release()`.

## Over-Juice & Accessibility Checks

- **Flash rate (P-18)**: Screen wash alternates at `2.0 Hz` (`<= 3 Hz` photosensitivity limit) and switches to static `0.03f` alpha when `CostaTvSettings.ReduzirClaroes` is enabled.
- **TimeScale trap**: `CostaJuicePerseguicao.Atualizar` and `Reset()` only restore `Time.timeScale = 1f` if `camaraLentaAtiva && Mathf.Approximately(Time.timeScale, CamaraLentaEscala)` and `!pausado`, avoiding clobbering pause (`Time.timeScale == 0f`) or other systems.
- **Mobile budget**: Screen wash is skipped on `Application.isMobilePlatform`; spatial sirens are capped at 2 voices on mobile.

## Not Checked

- Unity scenes, prefab AudioMixer bus curves, and imported `.ogg`/`.wav` loudness normalization in `Resources/Harbor/Sfx2026`.
