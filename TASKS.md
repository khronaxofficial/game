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

- [x] Recording data model (samples + timestamped interaction events,
      `RecordingData` ring buffer with window trimming)
- [x] Recording service (`TimeRecorder`: take-based, 60 s window, 20 Hz,
      configurable via `EchoConfig` ScriptableObject)
- [x] Rewind (`TimeController`: hold-Q scrub, player-only, systems frozen
      during scrub, auto-complete at take start, `TeleportTo` restore)
- [x] Echo body (code-built translucent cyan hologram capsule; prefab hook
      exists for the art pass)
- [x] Echo playback (`EchoPlayback`: interpolated movement, crouch scaling,
      once-per-event interactions, linger + despawn)
- [x] Stable interaction-target registry (GUID `StableId`s +
      `InteractionRegistry`), safe missing-target handling
- [x] Configurable max 3 Echoes with FIFO recycling — verified by test
- [x] Echo chamber sandbox in the test scene (sliding door driven by the
      main switch + console switch inside)
- [x] EditMode tests — **24/24 new tests passed** (38/38 total)
- [x] PlayMode tests — **17/17 new tests passed** (26/26 total)

**Acceptance:** record → rewind → Echo reproduces the run. **Met**
(`Logs/m2_editmode2.xml`, `Logs/m2_playmode2.xml`).

## Milestone 3 — Puzzle System

- [ ] Puzzle-state manager + reusable switch components
- [ ] Exit door logic (all-switches condition)
- [ ] Echo-compatible puzzle interactions
- [ ] Multiple concurrent Echoes in one puzzle
- [ ] Reset & retry support

**Acceptance:** three-switch puzzle solvable with multiple Echoes.

## Stage 3 — Visual Pass (test scene; in progress)

- [x] URP 17.7 pipeline + PBR material library (CC0 textures, baked GI) — D-013
- [x] Kenney Space Station Kit props at calibrated 3.00× scale — D-015
- [x] Full dressing pass: 35 props, 0 bounds overlaps — D-016
- [x] Hero chamber: kit door + console bank + interactable console
- [x] Disaster storytelling: red alert beacons, tipped/knocked/dropped props
- [x] Post-processing stack actually applying (profile sub-asset fix) — D-017
- [x] Brightness calibrated per-view via `Logs/img_stats.py` — D-014
- [ ] User review of iteration 15 (walk the scene in the editor)
- [ ] Residual fixes from user feedback
- [ ] Level 01 room layouts built from this foundation (Khronos facility)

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
- ~~URP adoption decision (D-001) before art pass.~~ Resolved: URP 17.7 active (D-013).
- Pause menu wiring (Pause action exists, no handler yet — UI milestone).- Echo audio (spawn/playback digital texture) — audio milestone.
- Echo visual is a placeholder capsule; replace with the art-pass hologram.