# ECHO SHIFT — Decisions

Significant implementation decisions, newest first. Each entry notes status and
reversibility.

## D-017 — VolumeProfile components must be embedded as sub-assets

**Date:** 2026-12-24 · **Status:** active

`profile.Add<T>()` creates loose in-memory ScriptableObjects; without
`AssetDatabase.AddObjectToAsset(component, profile)` they never serialize —
the saved profile had `components: []`, so **no post-processing** (ACES,
exposure, bloom, vignette, grain) **ever applied** to captures or play mode
despite the overrides being set in code. Symptom: exposure changes measured
zero effect in `Logs/img_stats.py` while light changes did. Rule: generated
assets that hold sub-objects must embed them explicitly, then `SaveAssets`
and re-import the asset.

## D-016 — Prop placement is data-driven: size dump + overlap checker

**Date:** 2026-12-24 · **Status:** active

`StationKit.Place()` logs every prop's final bounds size and center, and
`WarnOverlappingProps()` pairwise-checks strict bounds intersection
(> 1 cm on all three axes) after the dressing pass. The first run found 17
interpenetrations (including a dropped console covering the player spawn);
all were fixed from the logged numbers, not from screenshots. Touching and
stacking are allowed; only strict overlap fails. Current state: 0 overlaps
among 35 props.

## D-015 — Kenney kit uniformly scaled 3.00× (door-calibrated)

**Date:** 2026-12-24 · **Status:** active

The Kenney Space Station Kit FBXes are ~1/3 real-world scale (`door-single`
measures 0.40 × 0.70 m native). `StationKit.Load()` calibrates a uniform
`Scale = DoorHeight / nativeDoorHeight` (3.00×) from the kit's own door;
`Place()` and `Measure()` apply it everywhere. Before this, every prop
rendered doll-house sized — the root cause of consoles reading as "basic
blocks". Gotcha: `Place()`'s third parameter is `bottomY` (elevation); the
y inside the position vector is ignored — props ground to the floor by
default.

## D-014 — Visual pass is calibrated objectively, not by eye

**Date:** 2026-12-24 · **Status:** active

Brightness is measured per iteration with `Logs/img_stats.py` (mean
luminance, percentile, near-black and clipped percentages) over four fixed
`ScenePreview` captures; target band 0.20–0.28 mean. The vision model
proves unreliable for this (reports bright measured lamps as "dull gray
bars", real-sized chairs as "doll-house"), so numbers + the user's eyes in
the editor are the only accepted judges. ACES crushes dim input to black —
dim areas need more in-scene light, not more global exposure.

## D-013 — URP 17.7 adopted now (executes D-001)

**Date:** 2026-12-24 · **Status:** active (supersedes D-001's deferral)

The Stage 3 visual pass runs on URP 17.7 with a code-generated pipeline
asset, SSAO renderer feature, and a PBR Lit material library packed from
CC0 textures (metalness ×0.7 — full-metal PBR has zero diffuse albedo and
read as a black void under baked GI). Baked GI with OpenImage denoisers,
20 texels/m. The built-in pipeline path is closed; D-001's "revisit before
art pass" is resolved.

## D-012 — Echo replay restores recorded outcomes, not blind toggles

**Date:** 2026-12-24 · **Status:** active

`TimelineEvent.boolState` records the target's state **after** the live
interaction (e.g. switch now ON). `SwitchObject.ReplayEchoInteraction` calls
`SetState(evt.boolState)` instead of toggling. Without this, an Echo
re-pressing an already-ON switch (the common case — the player left it on)
would flip it OFF and undo the solution. `SetState` idempotence from M1
makes outcome-restore a no-op when states already match. Regression-tested
by `Echo_Replay_KeepsSwitchOn_WhenAlreadyOn`.

## D-011 — Rewind is hold-to-scrub, not press-to-snap

**Date:** 2026-12-24 · **Status:** active (amends the GDD v0.1 control note)

The GDD described `Q` as "snap back to the recording start". Implemented
instead: hold `Q` to scrub backward at `EchoConfig.RewindSpeed` (3× timeline
speed); release confirms at the current point; scrubbing to the take start
auto-completes (a quick tap therefore approximates the old snap). Scrubbing
gives the player control over *how much* past to spend on an Echo — needed
for multi-step puzzles. Player systems (controller, camera, recorder) are
frozen during the scrub by disabling the components;
`PlayerController.TeleportTo` restores pose and zeroes velocities on release.

## D-010 — Static InteractionRegistry with explicit reset

**Date:** 2026-12-24 · **Status:** active

Echo playback resolves recorded targets through a static
`InteractionRegistry` (stable-ID → `IInteractable`). Static mutable state is
normally banned (Play Mode has no domain reload), so the map clears via
`[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` and exposes
`ClearAll()` for EditMode tests, where `OnEnable` never fires and tests must
register/unregister manually. Destroyed entries are pruned lazily on resolve
(interface references bypass Unity's null override).

## D-009 — Take-based recording with synthetic sample timestamps

**Date:** 2026-12-24 · **Status:** active

`R` starts a **new take**, discarding the previous one (no continuous rolling
capture). Samples use synthetic, evenly spaced timestamps
(`nextSampleTime += 1/rate`) rather than wall-clock deltas: this guarantees
strict ordering regardless of frame jitter, keeps `SampleAt` interpolation
stable, and makes the 60 s window trim deterministic. Interaction events are
stamped between samples (`lastSampleTime + accumulator`).

## D-008 — Raycast-augmented ground check (amends D-002)

**Date:** 2026-12-24 · **Status:** active · **Reversible:** yes

`CharacterController.isGrounded` alone proved frame-rate fragile: in batch
mode (uncapped fps) per-frame `Move` displacements are sub-millimetre, too
small for PhysX to register contacts, so the flag flickered almost
permanently while the capsule rested stably one skin width above the floor.
`CheckGrounded()` now returns `controller.isGrounded || downward raycast`
(0.1 m below the capsule bottom, layer-masked, triggers ignored), skipped
while ascending (`verticalVelocity > 0`) so a fresh jump is never re-grounded
and cancelled by the ground stick force. Side effect: a 0.1 m coyote-style
grounding tolerance — acceptable, arguably desirable. Found by
`Player_StaysGrounded_WithNoInput`, which samples grounding over 0.5 s of
game time.

## D-007 — Project created via Unity batch mode, not the Hub template

**Date:** 2026-12-23 · **Status:** active · **Reversible:** no (project root)

The workspace was empty, so the project was created with
`Unity.exe -batchmode -createProject` (empty template) and then configured by
hand. `ProjectVersion.txt` initially read `UnknownUnityVersion` (the aborted
first batch run exited before stamping it); it was corrected manually to
`6000.7.1f1 (d6f3d73be958)` from the editor binary's version info.

## D-006 — Input System core package 6.7.0, handler = Input System only

**Date:** 2026-12-23 · **Status:** active · **Reversible:** yes

Unity 6000.7 ships the Input System as a core package versioned with the
Editor (`6.7.0`, verified in the editor's BuiltInPackages folder). Pinned
`com.unity.inputsystem: 6.7.0` in `Packages/manifest.json` and set
`activeInputHandler: 1` (Input System only). Legacy `UnityEngine.Input` is
never used, so mode 1 is safe.

## D-005 — Interaction prompt uses legacy TextMesh (placeholder)

**Date:** 2026-12-23 · **Status:** placeholder until the UI milestone

The M1 prompt is a billboarded `TextMesh` (world space, cyan). Real screen
space UI (uGUI/TMP) arrives with the HUD milestone; TMP essentials import is
interactive and was avoided in batch mode. Clearly labelled placeholder.

## D-004 — Test rigs are built in code; private fields wired via SerializedObject

**Date:** 2026-12-23 · **Status:** active

Runtime classes keep `[SerializeField] private` fields (skill convention);
tests and the scene builder assign them through `SerializedObject` instead of
adding public setters. PlayMode tests inject `FakeInputSource` (subclass of
the abstract `PlayerInputSource`) so movement tests run without devices.

## D-003 — Scene generated by an editor script, not hand-authored YAML

**Date:** 2026-12-23 · **Status:** active

`TestSceneBuilder` creates the test scene from primitives with real GUID
references (materials, config, input asset). Deterministic, reviewable, and
regenerable from the menu `Echo Shift > Generate Project Assets` or batch
`-executeMethod`. Hand-writing scene YAML risks broken script GUID references.

## D-002 — CharacterController (kinematic) for the player, not Rigidbody

**Date:** 2026-12-23 · **Status:** active · **Reversible:** moderate

First-person puzzle movement needs precise, non-physics motion, and Echo
playback will be kinematic anyway. `CharacterController.Move` + grounding
via `controller.isGrounded` (later augmented with a raycast — see D-008).
Physics-driven bodies (props, drones) can still use Rigidbody in the same
scenes.

## D-001 — Built-in Render Pipeline for Milestone 1; URP deferred

**Date:** 2026-12-23 · **Status:** pending revisit (before art pass, ~M5/M6)

The GDD's holographic look (transparency, bloom, post-processing) wants URP,
but pinning the correct URP package version for 6000.7 in batch mode and
configuring pipeline assets adds risk with no M1 gameplay value. Built-in is
the empty-template default. Migration is planned **before** the art pass so
no final materials are created twice. Standard-shader placeholder materials
upgrade automatically. Requires user approval per the master prompt rules.

## Assumptions (unspecified in the design document)

- Jump is enabled (test scene includes a 1 m jumpable platform; GDD says
  "if appropriate for the level design" — treat as appropriate, configurable).
- Recording duration 60 s, 20 samples/s, max 3 Echoes — per master prompt.
- Switch states persist across a rewind (only checkpoint restart resets them)
  — required for the three-switch puzzle to be solvable.