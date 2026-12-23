# ECHO SHIFT — Technical Design

Version 0.1 — Milestone 1. Synchronized with implementation unless noted.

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
    Config/          PlayerConfig.asset (ScriptableObject)
    Input/           EchoShiftInput.inputactions
    Scenes/          TestScene.unity
    Art/Materials/   placeholder materials (ES_*)
    Scripts/         EchoShift.Runtime.asmdef  (all gameplay code)
      Input/         PlayerInputSource, GameInput
      Player/        PlayerConfig, PlayerController, PlayerCamera
      Interaction/   IInteractable, InteractableBase, SwitchObject,
                     PlayerInteractor, InteractionPromptUI
    Editor/          EchoShift.Editor.asmdef (ProjectSetup, TestSceneBuilder)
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

## 6. Planned: Time/Echo System (Milestone 2 — design locked, not built)

- `RecordingData`: fixed ring buffer of samples (position, rotation, flags) at
  20 Hz + timestamped interaction events with stable target IDs (GUIDs).
- Playback: interpolated kinematic transform on an Echo prefab; interactions
  fired once per event when playback time crosses the timestamp; targets
  resolved via an interaction registry (stable IDs), missing/disabled targets
  skipped safely.
- Rewind restores the player transform only; per-system world-state rules are
  explicit (puzzle state persists by design; hazards reset).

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

## 8. Coding Rules

- `[SerializeField] private` for tunables; `FormerlySerializedAs` on renames.
- No static mutable state (Play-mode domain reload is off by default in 6.7).
- `FindAnyObjectByType` if a scene scan is ever needed (cache it).
- No `?.`/`??` on `UnityEngine.Object` references.
- One MonoBehaviour/ScriptableObject per file, matching names.
- Preserve `.meta` files; new files get metas on import.