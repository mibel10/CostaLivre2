# Juice changes

## 2026-12-12 — S-01, S-02, S-03, S-04, S-05, S-06, S-07

- **Files created/changed**:
  - `Assets/HarborPrototype/CostaFeelConfig.cs` (**S-06**): centralized constants table and accessibility toggles (`HitStopAtivo`, `ReduzirMovimento`, `EscalaTremor`, `FatorTremor`, `PitchCombo`).
  - `Assets/HarborPrototype/CostaEffects.cs` (**S-01**, **S-05**): added per-play pitch variation (`PitchVariacaoMin = 0.94f`, `PitchVariacaoMax = 1.06f`), volume headroom caps (`VolumeFrequente = 0.18f`, `VolumeArma = 0.26f`, `VolumeAssinatura = 0.35f`), and `PlayWithPitch(Cue, float, float)`.
  - `Assets/HarborPrototype/HarborRunDesafiosDeRitmo.cs` (**S-02**): plays `Cue.LiftChime` with `CostaFeelConfig.PitchCombo(desafioDeRitmo.Combo)` (`+1` semitone per step from combo `3`, max `+4`) on good/perfect rhythm hits.
  - `Assets/HarborPrototype/HarborRun.cs` (**S-03**, **S-07**): added `CoyoteTimeSegundos = 0.10f` (`lastGroundedAt`) and `JumpBufferSegundos = 0.12f` to player jump; added solo-only micro hit-stop (`HitStopLeveSegundos = 0.04f`, `HitStopKillSegundos = 0.08f`, `HitStopEscala = 0.05f`, `HitStopIntervaloMin = 0.25f`) in `RegisterCombatHit` gated by `CostaFeelConfig.HitStopAtivo` and `!menu.ReduzirMovimento`.
  - `Assets/HarborPrototype/CostaNpcReactions.cs` (**S-04**): added `MaterialPropertyBlock` emission hit-flash (`HitFlashSegundos = 0.06f`, `HitFlashIntensidade = 0.75f`) in `TakeHit`/`Step`/`ResetState`, gated by `!CostaTvSettings.ReduzirClaroes`.
- **Toggles**:
  - `CostaFeelConfig.HitStopAtivo` (default `true`) + `HarborMenu.ReduzirMovimento` (disables hit-stop).
  - `CostaTvSettings.ReduzirClaroes` (disables NPC hit-flash).
  - `HarborMenu.CameraShake` / `CostaFeelConfig.FatorTremor` (0 disables shake).
- **How to revert**:
  - Set `CostaFeelConfig.HitStopAtivo = false` or `CostaTvSettings.ReduzirClaroes = true` / `HarborMenu.ReduzirMovimento = true` to disable effects at runtime, or revert the commit on `main`.
