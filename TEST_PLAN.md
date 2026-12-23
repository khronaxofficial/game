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

## Milestone 2 — Time/Echo (planned; from master spec)

Empty recording; max-duration recording; rewind before recording; repeated
rewind; playback completion; multiple Echo playback; missing/disabled/destroyed
interaction target; scene transition during recording; checkpoint restart during
playback; Echo vs player on different switches; Echoes on the same switch;
record/playback at different frame rates.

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

### Batch-mode testing notes (why some tests look unusual)

- Batch mode runs with an **uncapped frame rate**: waits use game time
  (`WaitForSeconds` / accumulated `Time.deltaTime`), never frame counts.
- After moving a collider in a test, call `Physics.SyncTransforms()` before
  relying on raycasts against its new pose.
- `CharacterController.isGrounded` flickers at very high frame rates
  (per-frame moves too small to register contacts); the production ground
  check augments it with a short downward raycast (D-008).
- A test caught a real bug: `SwitchObject.SetState` is idempotent (no event
  when the state is unchanged) — required so Echo replay won't double-fire.