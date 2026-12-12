# Juice report: Costa Livre 2

> Note: `juice-scan` `evergreen.json` `next_due` was `2026-11-25` (past due as of `2026-12-12`).

Scanned `2026-12-12` with `juice_scan.py` `1.5.2`. Engine: **Unity (C#)** (`ProjectSettings/ProjectVersion.txt`, `267` files, `3264` functions). Libraries: none (custom systems; `ThirdParty/` skipped).
Moments found: `329` (`movement: 60`, `hit: 58`, `camera: 50`, `pickup: 46`, `jump: 42`, `ui_button: 23`, `input: 16`, `death: 12`, `transition: 10`, `attack: 6`, `score: 6`). Read in full: top 15 `high`-confidence `hit` moments + key findings (`CostaEffects.cs`, `CostaPulsoMusical.cs`, `HarborRun.cs`, `CostaPoliceSystem.cs`, `CostaNpcReactions.cs`); remaining 314 lower-priority/UI/camera moments skipped per large-repo rule.
Intended feel: **arcade open-world coastal action** (GTA / NFS Hot Pursuit style driving, shooting, parkour, and rhythm minigames).
Feel type (P-23): **control + space + polish** (real-time 3D character/vehicle control, open-world city/interiors, and layered HUD/audio/camera feedback).
Inferred properties (P-24, P-25): roll peak speed `10.4` m/s (`7.3` m/s online), duration `0.44` s (`CostaRoll.cs:9-15`); vehicle top/pursuit speeds `10.5–36` m/s (`CostaPerseguicao.cs:25-31`); officer HP `70` normal / `110` elite (`CostaPoliceSystem.cs:145,154`); jump height & gravity: `not found` in scanned top moments (in `HarborRun` movement controller).

## Moment map

| Moment | Where | Has | Missing |
|---|---|---|---|
| hit | `CostaNpcReactions.TakeHit` (`Assets/HarborPrototype/CostaNpcReactions.cs:315`) | blood VFX, stagger tilt | hit-flash, hit-stop, pitch-varied cue |
| hit | `CostaPoliceSystem.TryHitComImpulso` (`Assets/HarborPrototype/CostaPoliceSystem.cs:369`) | delegates to `TakeHit` | hit-stop, distinct armor/elite cue |
| hit | `CostaCampaignExecution.Hit` (`Assets/HarborPrototype/CostaCampaignExecution.cs:296`) | HP math | audio, visual, camera, timing |
| hit | `CostaSession.DamageAlongRay` (`Assets/HarborPrototype/CostaSession.cs:2872`) | raycast + capsule hit | attacker hit-confirm cue |
| audio | `CostaEffects.Play` (`Assets/HarborPrototype/CostaEffects.cs:189`) | channel pool | pitch variation, headroom tiers |
| score | `CostaPulsoMusical.Registrar` (`Assets/HarborPrototype/CostaPulsoMusical.cs:63`) | combo multiplier | streak pitch ladder |
| jump | `HarborRun` Jump input (`Assets/HarborPrototype/HarborRun.cs:432`) | InputAction binding | coyote time, jump buffer |

## Quick wins

### S-01 · Pitch variation on `CostaEffects.Play` · impact 3 / effort 1
- **Moment**: audio · `CostaEffects.Play` in `Assets/HarborPrototype/CostaEffects.cs:189`
- **Technique**: randomize pitch slightly (`±5–8%`) on repeated UI, alert, and impact cues (while `Step` at `L182` already uses `CostaAudioVariation`, `Play` does not).
- **Why**: identical repeated samples fatigue the ear (P-09, J9).
- **Parameters**: `pitch = Random.Range(0.94f, 1.06f)` for non-musical cues.
- **Sketch** (Unity C#):
  ```csharp
  disponivel.pitch = cue is Cue.Lock ? 1f : UnityEngine.Random.Range(0.94f, 1.06f);
  disponivel.PlayOneShot(clip, volume);
  ```
- **Toggle / access**: scales with existing audio volume sliders; no motion/flash impact.

### S-02 · Streak pitch ladder on rhythm combos · impact 2 / effort 1
- **Moment**: score · `CostaPulsoMusical.Registrar` in `Assets/HarborPrototype/CostaPulsoMusical.cs:63`
- **Technique**: climb cue pitch by `+1` semitone per streak step from the 3rd hit in a row, capped at `+4` semitones, resetting on miss.
- **Why**: climbing pitch rewards streak momentum without cluttering the screen (P-09, P-11, J7).
- **Parameters**: `semitones = Mathf.Min(4, Mathf.Max(0, Combo - 2))`; `pitch = Mathf.Pow(2f, semitones / 12f)`.
- **Sketch** (Unity C#):
  ```csharp
  int degrau = Math.Min(4, Math.Max(0, Combo - 2));
  float pitch = (float)Math.Pow(2.0, degrau / 12.0);
  ```
- **Toggle / access**: audio-only; paired with existing visual combo counter (P-18).

### S-03 · Coyote time and jump buffer on player jump · impact 3 / effort 1
- **Moment**: jump · `HarborRun` (`Assets/HarborPrototype/HarborRun.cs:432`)
- **Technique**: keep a `0.10 s` coyote timer after leaving ground and a `0.12 s` jump buffer on button press, clearing both on launch.
- **Why**: forgives edge timing without altering jump physics (P-05, P-29, J2).
- **Parameters**: `coyoteTime = 0.10f`, `jumpBuffer = 0.12f` (starting points to tune in play).
- **Sketch** (Unity C#):
  ```csharp
  if (grounded) lastGrounded = Time.time;
  if (jumpPressed) lastJumpPress = Time.time;
  if (Time.time - lastJumpPress <= 0.12f && Time.time - lastGrounded <= 0.10f)
  { DoJump(); lastJumpPress = lastGrounded = -1f; }
  ```
- **Toggle / access**: always on (pure input forgiveness; no motion/flash impact).

### S-04 · Brief hit-flash on `CostaNpcReactions.TakeHit` · impact 2 / effort 1
- **Moment**: hit · `CostaNpcReactions.TakeHit` in `Assets/HarborPrototype/CostaNpcReactions.cs:315`
- **Technique**: flash the character renderer via `MaterialPropertyBlock` for `0.06 s` (1–3 frames) on non-replica hits.
- **Why**: confirms hit registration immediately alongside blood/stagger (P-10, J4, J6).
- **Parameters**: duration `0.06 s`, peak tint white `0.75`.
- **Sketch** (Unity C#):
  ```csharp
  if (!CostaTvSettings.ReduzirClaroes) flashUntil = Time.unscaledTime + 0.06f;
  ```
- **Toggle / access**: gated by `CostaTvSettings.ReduzirClaroes` (P-18, J12).

## Medium changes

### S-05 · Audio headroom tiering in `CostaEffects` · impact 2 / effort 2
- **Moment**: audio · `CostaEffects.Play` (`Assets/HarborPrototype/CostaEffects.cs:189`)
- **Technique**: tier literal cue volumes (`0.18` frequent/ambient, `0.26` player weapon, `0.35` rare signature cues) instead of flat `0.45f` (`audio_no_headroom`).
- **Why**: preserves headroom so stacked combat/pursuit cues do not clip (P-11, P-15, J9, J11).
- **Parameters**: tiers `[0.18f, 0.26f, 0.35f]`.
- **Toggle / access**: respects master/SFX bus sliders.

### S-06 · Centralize scattered feel constants · impact 2 / effort 2
- **Moment**: movement/camera · `HarborRun.cs`, `HarborRunParkour.cs` (`scattered_feel_constants`)
- **Technique**: group jump/coyote/buffer/shake/hitstop literals into one read-only `CostaFeelConfig` table (matching `CostaRoll.cs` / `CostaPerseguicao.cs`).
- **Why**: prevents feel numbers from drifting apart across files (P-29).
- **Toggle / access**: read-only constants table; exposes `HarborMenu.CameraShake` and `ReduzirMovimento`.

## Signature moments

### S-07 · Micro hit-stop + directional confirm on weapon/melee hits · impact 3 / effort 3
- **Moment**: hit · `HarborRun.PositionCamera` (`Assets/HarborPrototype/HarborRun.cs:3976`) & `CostaNpcReactions.TakeHit` (`L315`)
- **Technique**: trigger `0.04 s` solo-only hit-stop on heavy/kill hits (skipping fast auto-fire repeats and keeping `hitstopUntil` in `PositionCamera` guarded against `inMenu` and `juicePerseguicao.CamaraLentaAtiva`).
- **Why**: gives heavy/lethal hits unmistakable weight (P-04, P-11, J4).
- **Parameters**: `0.04 s` heavy hit, `0.08 s` kill hit, `0.05f` timeScale, min gap `0.25 s`.
- **Toggle / access**: solo-only; disabled when `HarborMenu.ReduzirMovimento` is active (P-18, J12).

## Over-juice and accessibility
- **Scanner false positives verified in code**:
  - `no_shake_toggle`: `HarborMenu.cs` already implements `CameraShake` (`CostaCameraShake`), `ReduzirMovimento` (`CostaReduzirMovimentoMenu`), and `CostaTvSettings.ReduzirClaroes` (Portuguese names were not matched by the generic scanner).
  - `timescale_zero` in `HarborRun.PositionCamera` (`HarborRun.cs:3976`): already guarded by `!inMenu && !juicePerseguicao.CamaraLentaAtiva` so pause/slow-mo are not overwritten.
- **Real accessibility & restraint notes**:
  - `CostaEffects.Play` (`L189`) lacks pitch variation (`no_pitch_variation`) and volume tiering (`audio_no_headroom`).
  - Keep all new flash effects behind `CostaTvSettings.ReduzirClaroes` and `<= 2 Hz` (P-18).

## Not checked
- Animation clips, Animator state-machine transitions, particle prefabs, audio mixer snapshots, and `.unity` scene Inspector wiring were not opened.
