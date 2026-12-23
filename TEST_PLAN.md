# ECHO SHIFT — Test Plan

Rules: a test is **passed** only after it actually ran and its result was read
from the NUnit XML / Unity log. Untested behaviour is listed as untested, never
as passing.

## How tests run

```bash
# EditMode
Unity.exe -batchmode -nographics -projectPath <proj> -runTests \
  -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/em.log
# PlayMode: -testPlatform PlayMode, results Logs/playmode.xml
```

Results are read from the XML (case names + pass/fail/skip counts), not just
exit codes. Manual play checks happen in the editor when available.

## Milestone 1 — Foundation (implemented)

### EditMode (logic, no frames)

| Test | Verifies |
|---|---|
| `InputAssetTests.Asset_Exists_And_HasPlayerMap` | actions asset imports, Player map present |
| `InputAssetTests.PlayerMap_ContainsAllGameplayActions` | Move/Look/Jump/Sprint/Crouch/Interact/Record/Rewind/Pause |
| `InputAssetTests.EveryAction_HasAtLeastOneBinding` | no orphan actions |
| `InputAssetTests.MoveComposite_HasAllFourKeyboardParts` | WASD composite complete |
| `SwitchObjectTests.*` | toggle semantics, events, disabled/inactive gating, prompt |
| `PlayerInteractorTests.*` | raycast detection: in range, out of range, blocked by wall, disabled target |
| `PlayerConfigTests.ConfigAsset_Exists_WithSaneDefaults` | generated config asset sanity |

### PlayMode (frames, fake input device)

| Test | Verifies |
|---|---|
| `PlayerMovementTests.Player_MovesForward_WithMoveInput` | WASD intent → forward motion |
| `PlayerMovementTests.Player_StaysGrounded_WithNoInput` | gravity + ground contact |
| `PlayerMovementTests.Player_Jump_RisesThenLands` | jump impulse + landing |
| `PlayerMovementTests.Player_Crouch_LowersCapsule` | capsule resize + restore |
| `PlayerMovementTests.Player_Sprint_IsFaster_ThanWalk` | sprint multiplier |
| `PlayerInteractionTests.*` | E toggles switch in range; out of range / disabled / double-toggle |

### Manual (editor, human)

- Mouse look feels right at default sensitivity; pitch clamps; cursor locked.
- Prompt appears/hides as the crosshair passes over the switch.
- Visual feedback: switch material + indicator light toggle.

## Milestone 2 — Time/Echo (implemented)

### EditMode (new suites)

| Test | Verifies |
|---|---|
| `RecordingDataTests.*` (12) | empty buffer; out-of-order writes ignored; position/yaw interpolation; yaw wrap through 360; clamping; window trimming; unreachable-event trimming; `CopyFrom` re-basing + event filtering; null/empty edges; `Clear` |
| `InteractionRegistryTests.*` (6) | register/resolve round-trip; unknown/empty ids; unregister; same-id no-op unregister; duplicate keeps first; destroyed entries pruned lazily |
| `EchoInteractorTests.*` (5) | recorded state applied; recorded OFF restored (not a blind toggle); unknown/disabled/inactive targets skipped with callback |
| `StableIdTests.*` (1) | auto-generated ids: non-empty, stable per object, distinct across objects |

### PlayMode (new suites; fake input, EchoConfig loaded from project assets)

| Test | Verifies |
|---|---|
| `TimeRecorderTests.*` (5) | ~20 Hz sampling over 1 s; movement captured; interaction event captured with stable ID + resulting state; new take discards previous; `ClearTake` |
| `RewindTests.*` (5) | hold-Q scrubs the player backward + freezes the controller; no-take no-op; scrub-to-start auto-completes + spawns an Echo; `R` starts a take via the controller; rewind consumes the take |
| `EchoPlaybackTests.*` (7) | Echo follows the recorded path; keeps an already-ON switch ON (blind-toggle regression); restores ON after a reset to OFF; opens a wired `SlidingDoor`; despawn after completion + linger; FIFO recycling at max 3; null/empty spawn guards |

### Manual (editor, human)

- Record a walk to the main switch, flip it, rewind, release: the Echo
  walks the same path and the chamber door sinks open.
- Echo hologram reads as translucent cyan; no collision with the player.

### Deferred (later milestones)

Scene transition during recording; checkpoint restart during playback;
record/playback at different frame rates (covered by game-time waits + the
synthetic-timestamp design, D-009); Echo audio cues.

## Milestone 4 — AI (planned)

Player outside vision range; inside range; behind obstacle; crossing the FOV;
Echo distraction; target lost; return to patrol.

## Milestone 3 — Puzzles (planned)

One/two/all switches active; switch reset; Echo-triggered activation;
player-triggered activation; door completion condition.

## Results log

| Date | Suite | Result |
|---|---|---|
| 2026-12-23 | EditMode | 14/14 passed (`Logs/editmode2.xml`) |
| 2026-12-23 | PlayMode | 7/9 passed (`Logs/playmode3.xml`) — 2 failures diagnosed |
| 2026-12-24 | PlayMode | 9/9 passed (`Logs/playmode5.xml`) — after `Physics.SyncTransforms` fix in out-of-range test + raycast-augmented ground check (D-008) |
| 2026-12-24 | EditMode (re-run on final code) | **14/14 passed** (`Logs/editmode3.xml`) |
| 2026-12-24 | EditMode (M2) | 37/38 passed (`Logs/m2_editmode.xml`) — yaw-wrap expectation bug in the *test* fixed (`LerpAngle` returns 360 ≡ 0) |
| 2026-12-24 | EditMode (M2 re-run) | **38/38 passed** (`Logs/m2_editmode2.xml`) |
| 2026-12-24 | PlayMode (M2) | 23/26 passed (`Logs/m2_playmode.xml`) — 3 failures: the test rig spawns above the floor, so the camera settles below the pre-placed switch; tests now wait for grounding and re-place the switch on the settled camera ray |
| 2026-12-24 | PlayMode (M2 re-run) | **26/26 passed** (`Logs/m2_playmode2.xml`) |

### Batch-mode testing notes (why some tests look unusual)

- Batch mode runs with an **uncapped frame rate**: waits use game time
  (`WaitForSeconds` / accumulated `Time.deltaTime`), never frame counts.
- After moving a collider in a test, call `Physics.SyncTransforms()` before
  relying on raycasts against its new pose.
- `CharacterController.isGrounded` flickers at very high frame rates
  (per-frame moves too small to register contacts); the production ground
  check augments it with a short downward raycast (D-008).
- A test caught a real bug: `SwitchObject.SetState` is idempotent (no event
  when the state is unchanged) — required so Echo replay won't double-fire.- The code-built player rig spawns 1.5 m above the floor; tests that
  interact after a delay must first wait for grounding and re-place targets
  on the settled camera ray.