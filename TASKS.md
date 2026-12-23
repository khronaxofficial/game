# ECHO SHIFT — Task Checklist

Legend: [x] done & verified · [~] in progress · [ ] not started

## Milestone 1 — Foundation

- [x] Project inspection (empty workspace → new project, Unity 6000.7.1f1)
- [x] Skills: router loaded, Unity skills applied (scripting/input/physics/SO)
- [x] Project documentation (GDD, TECHNICAL_DESIGN, TASKS, TEST_PLAN, DECISIONS)
- [x] Folder structure + assembly definitions (Runtime/Editor/Tests)
- [x] Input System package 6.7.0, activeInputHandler=1, actions asset
- [x] PlayerInputSource abstraction + GameInput (Input System)
- [x] PlayerConfig ScriptableObject + generated asset
- [x] PlayerController (walk/sprint/crouch/jump/gravity/ground check)
- [x] PlayerCamera (yaw/pitch, sensitivity, cursor lock)
- [x] Interaction system (IInteractable, InteractableBase, SwitchObject,
      PlayerInteractor, prompt UI)
- [x] Test scene (room, lights, jumpable platform, wall switch, player rig)
- [x] EditMode + PlayMode test assemblies
- [x] Batch compile verification (0 errors / 0 warnings, 84 files)
- [x] EditMode test run — **14/14 passed**
- [x] PlayMode test run — **9/9 passed** (after D-008 ground-check fix)

**Acceptance:** player can move around and interact with a test object.

## Milestone 2 — Time System

- [ ] Recording data model (samples + timestamped interaction events)
- [ ] Recording service (60 s ring buffer, 20 Hz, configurable)
- [ ] Rewind (restore player start, preserve recording, reset transient state)
- [ ] Echo prefab (translucent cyan holographic look, digital audio)
- [ ] Echo playback (interpolated movement, once-per-event interactions)
- [ ] Stable interaction-target registry (GUIDs), safe missing-target handling
- [ ] One Echo first; raise to configurable max 3 after tests pass

**Acceptance:** record → rewind → Echo reproduces the run.

## Milestone 3 — Puzzle System

- [ ] Puzzle-state manager + reusable switch components
- [ ] Exit door logic (all-switches condition)
- [ ] Echo-compatible puzzle interactions
- [ ] Multiple concurrent Echoes in one puzzle
- [ ] Reset & retry support

**Acceptance:** three-switch puzzle solvable with multiple Echoes.

## Milestone 4 — Stealth

- [ ] Sentinel Drone: state machine (Patrol/Suspicious/Investigate/Search/Alert)
- [ ] Vision detection (distance, FOV, line of sight, target type, motion)
- [ ] Detection feedback (audio/visual/HUD indicator)
- [ ] Echo distraction behaviour
- [ ] Return-to-patrol after losing target

**Acceptance:** drone encounter avoidable/distractable and completable.

## Milestone 5 — Level 01 "Awakening"

- [ ] Containment room, corridor, interaction tutorial
- [ ] Recording/rewind chamber, three-switch puzzle room
- [ ] Security corridor + drone encounter, exit sequence
- [ ] Checkpoints in level flow

**Acceptance:** level completable start to finish.

## Milestone 6 — Polish

- [ ] Lighting/material pass (URP decision executed here at latest)
- [ ] Audio pass, UI/HUD pass, VFX, animation, game feel tuning

## Milestone 7 — QA & Build

- [ ] Full test suite green, performance check, PC build configured & produced

## Known open items

- Low-ceiling stand-up check for crouch (add with level design).
- URP adoption decision (D-001) before art pass.
- Pause menu wiring (Pause action exists, no handler yet — UI milestone).