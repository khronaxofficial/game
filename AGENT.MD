# ECHO SHIFT — Project Instructions

## Game-Development Skills

For any game-development task, load the router skill first and follow the skill it points to.

- The router skill is installed at `~/.agents/skills/router/SKILL.md` (from the
  `gamedev-skills/awesome-gamedev-agent-skills` collection).
- Pick the specialist skill the router recommends for the current step
  (e.g. `unity-csharp-scripting`, `unity-input-system`, `unity-physics`,
  `unity-scriptableobjects`, `game-ai`, `puzzle`, `level-design`) and read it
  before writing code.

## Project Conventions

- Unity 6000.7.1f1, PC target, Built-in Render Pipeline (URP adoption is a
  documented, pending decision — see `DECISIONS.md`).
- Runtime code lives in `Assets/_Project/Scripts` (assembly `EchoShift.Runtime`).
- Editor tooling lives in `Assets/_Project/Editor` (assembly `EchoShift.Editor`).
- Tests live in `Assets/Tests` (`EchoShift.EditModeTests`, `EchoShift.PlayModeTests`).
- Player input goes through the Unity Input System via `PlayerInputSource`
  subclasses — never poll `UnityEngine.Input` and never hardcode keys in
  gameplay scripts.
- Interactables implement `IInteractable` (or derive `InteractableBase`) so the
  player and future Echo playback share one interaction contract.
- Preserve `.meta` files and GUIDs. Never delete or regenerate metadata for
  existing assets.
- Keep the project compiling and tested after each meaningful change
  (batch-mode commands are documented in `TECHNICAL_DESIGN.md`).
- Keep `GDD.md`, `TECHNICAL_DESIGN.md`, `TASKS.md`, `TEST_PLAN.md` and
  `DECISIONS.md` synchronized with the actual implementation.