# ECHO SHIFT — Technical Design

Version 0.2 — Milestone 2. Synchronized with implementation unless noted.

## 1. Environment

| | |
|---|---|
| Editor | Unity 6000.7.1f1 (batch-mode verified) |
| Render pipeline | Built-in (URP adoption is a pending decision, see `DECISIONS.md`) |
| Input | Unity Input System, core package `com.unity.inputsystem` **6.7.0**, `activeInputHandler: 1` |
| C# | C# 9 on .NET Standard 2.1 |
| Testing | Unity Test Framework (EditMode + PlayMode) |

## 2. Assembly Layout

```
Assets/
  _Project/
    Config/          PlayerConfig.asset, EchoConfig.asset (ScriptableObjects)
    Input/           EchoShiftInput.inputactions
    Scenes/          TestScene.unity
    Art/Materials/   placeholder materials (ES_*, incl. ES_Echo hologram)
    Scripts/         EchoShift.Runtime.asmdef  (all gameplay code)
      Input/         PlayerInputSource, GameInput
      Player/        PlayerConfig, PlayerController, PlayerCamera
      Interaction/   IInteractable, InteractableBase, SwitchObject,
                     PlayerInteractor, InteractionPromptUI, InteractionRegistry
      TimeSystem/    TimelineSample, TimelineEvent, RecordingData, EchoConfig,
                     TimeRecorder, TimeController, EchoManager, EchoPlayback,
                     EchoInteractor
      Environment/   SlidingDoor
    Editor/          EchoShift.Editor.asmdef (ProjectSetup, TestSceneBuilder,
                     SerializedField)
  Tests/
    EditMode/        EchoShift.EditModeTests.asmdef
    PlayMode/        EchoShift.PlayModeTests.asmdef (FakeInputSource, rigs)
```

## 3. System Communication

- **Input:** gameplay scripts never read devices. They depend on the abstract
  `PlayerInputSource`; `GameInput` implements it via the Input System
  (`Player` map of `EchoShiftInput`). Tests inject `FakeInputSource`. This is
  the seam through which controller support and rebinding are added later.
- **Interaction:** `IInteractable` is the single contract shared by the live
  player (`PlayerInteractor`, screen-centre raycast) and, in Milestone 2, by
  Echo playback (direct calls on recorded targets). Interactables raise C#
  events (`Interacted`, `StateChanged`); nothing in the interaction system
  knows about Echoes.
- **Configuration:** `PlayerConfig` (ScriptableObject) holds all tunables for
  movement, look, crouch and interaction range. One asset, referenced by
  controller + camera, editable without touching scenes.
- **Decoupled events:** M1 uses component-level C# events. Cross-system
  ScriptableObject event channels arrive when the Echo/puzzle systems need
  them (M2+), keeping senders and listeners unrelated.

## 4. Player Rig

```
Player (CharacterController, GameInput, PlayerController)
└─ CameraPivot (localPosition = eye height; crouch-animated)
   └─ MainCamera (Camera, PlayerCamera, PlayerInteractor)
InteractionPromptUI (separate root, billboards a TextMesh child)
```

- `PlayerController` — CharacterController.Move with SmoothDamp planar
  velocity, gravity + ground-stick, jump impulse `sqrt(2·g·h)`, crouch resizes
  capsule + eye height via `MoveTowards`. No low-ceiling stand-up check yet
  (no low ceilings in M1 scenes; tracked in TASKS).
- `PlayerCamera` — yaw on the body, pitch clamped on the pivot; locks the
  cursor on Start.
- Physics note: CharacterController reports via `OnControllerColliderHit`;
  no Rigidbody on the player.

## 5. Interaction Flow

```
GameInput.InteractPressedThisFrame ─▶ PlayerInteractor.Update
  ├─ TryGetTarget: ViewportPointToRay(0.5,0.5) → Physics.Raycast(range, mask,
  │   QueryTriggerInteraction.Ignore) → GetComponentInParent<IInteractable>()
  │   → CanInteract gate
  ├─ TargetChanged event (ReferenceEquals comparison) ─▶ InteractionPromptUI
  └─ InteractWith(target) ─▶ IInteractable.Interact(gameObject) ─▶ events
```

## 6. Time/Echo System (Milestone 2 — built as designed)

- **Recording** (`TimeRecorder` + `RecordingData`): take-based; `R` starts a
  fresh take. Fixed-rate samples (20 Hz default, `EchoConfig.SampleRateHz`)
  with synthetic evenly spaced timestamps; the buffer trims to a 60 s
  window. Interaction events are captured from `PlayerInteractor.Interacted`
  with the target's stable ID and resulting boolean state.
- **Rewind** (`TimeController`): hold `Q` to scrub the player backward at
  3×; player systems freeze (components disabled) during the scrub;
  release (or scrub to start) consumes the take from the cursor, teleports
  the player via `PlayerController.TeleportTo`, and hands the remainder to
  the Echo manager.
- **Echo playback** (`EchoManager` + `EchoPlayback`): kinematic capsule
  hologram (code-built when no prefab is assigned; translucent cyan
  `ES_Echo` material), interpolated movement + crouch scaling, events fired
  once per recorded timestamp through `EchoInteractor.TryExecute` (registry
  resolve → replayable check → `CanInteract` → recorded-outcome restore).
  Max concurrent Echoes enforced FIFO; completed Echoes linger briefly,
  then despawn.
- **Registry** (`InteractionRegistry`): static stable-ID → interactable map
  (see D-010); interactables self-register in OnEnable/OnDisable.
- **World state:** rewind moves the player only; switch states persist
  (three-switch puzzle requirement). `SlidingDoor` polls its trigger switch
  each frame — state-driven, so the player and an Echo open it identically.

## 7. Editor Tooling & Batch Commands

Scenes and config assets are generated from code
(`Echo Shift > Generate Project Assets`), so the project can be rebuilt from
scripts deterministically. Command-line equivalents (git-bash):

```bash
UNITY="/c/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Unity.exe"
PROJ="C:\\Users\\m.jashwanth reddy\\IDEProjects\\game"

# Compile + regenerate assets/scene
"$UNITY" -batchmode -nographics -quit -projectPath "$PROJ" \
  -executeMethod EchoShift.EditorTools.ProjectSetup.GenerateAll \
  -logFile "$PROJ\\Logs\\setup.log"

# Tests (runner exits by itself; no -quit)
"$UNITY" -batchmode -nographics -projectPath "$PROJ" -runTests \
  -testPlatform EditMode -testResults "$PROJ\\Logs\\editmode.xml" \
  -logFile "$PROJ\\Logs\\editmode_tests.log"
```

Check compile errors with `grep "error CS" Logs/setup.log`; read NUnit XML
results from `Logs/*.xml`.

### Scene generation pipeline (Stage 3)

`TestSceneBuilder` + `RenderingSetup` regenerate the whole look from code:

- **StationKit** loads Kenney kit FBXes at a uniform 3.00× scale
  calibrated from the kit's own door (D-015). `Place()` grounds props,
  takes elevation via its `bottomY` parameter (the y inside the position
  vector is ignored), and logs each prop's final bounds size and center.
- **Overlap checker** fails any strict bounds intersection (> 1 cm on all
  three axes) after the dressing pass (D-016) — currently 0 overlaps among
  35 props.
- **Preview loop:** `ScenePreview.Capture` renders 4 fixed views, then
  `python Logs/img_stats.py Logs/preview_*.png` measures mean luminance
  (target 0.20–0.28; ACES crushes anything dimmer to black). Brightness is
  judged by these numbers and the user's eyes, not by the vision model
  (D-014).
- **Post profile:** components are embedded via
  `AssetDatabase.AddObjectToAsset` (D-017) — without this the profile
  saves with `components: []` and post-processing silently never applies.

## 8. Coding Rules

- `[SerializeField] private` for tunables; `FormerlySerializedAs` on renames.
- No static mutable state (Play-mode domain reload is off by default in 6.7).
- `FindAnyObjectByType` if a scene scan is ever needed (cache it).
- No `?.`/`??` on `UnityEngine.Object` references.
- One MonoBehaviour/ScriptableObject per file, matching names.
- Preserve `.meta` files; new files get metas on import.