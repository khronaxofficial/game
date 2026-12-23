# ECHO SHIFT — Game Design Document

Version 0.2 — Milestone 2 (Time System). Status: **active, synchronized with implementation.**

## 1. Overview

| | |
|---|---|
| **Title** | ECHO SHIFT |
| **Genre** | First-person sci-fi puzzle / stealth / exploration |
| **Engine** | Unity 6000.7.1f1, PC (Windows) first |
| **Mode** | Single-player |
| **Session target** | 20–45 minute first level; replay-driven puzzles |

**Pitch:** The player records their own actions, rewinds time, and spawns
holographic **Echoes** that replay those actions. Echoes are teammates made of
the player's past: they hold switches, walk through security grids and distract
Sentinel Drones while the present self does what only the present can do.

**Design principle:** *"Your past selves are your teammates. Your mistakes
become part of the solution."*

## 2. Core Loop

1. **Observe** — read the room: switches, doors, hazards, drone patrol.
2. **Record** — press `R` to start a new take (up to 60 s, 20 samples/s; a
   new press discards the previous take).
3. **Rewind** — hold `Q` to scrub backward through the take (3× speed);
   release to confirm. Scrubbing all the way to the take start
   auto-completes. The remainder of the take spawns as an **Echo**.
4. **Cooperate** — while the Echo replays its actions, the player acts freely;
   Echoes and player together satisfy puzzle conditions.
5. **Repeat** — up to 3 concurrent Echoes (configurable); the oldest is
   recycled first.

Failure (detection, wrong switch order, death) restarts from the last
checkpoint with the world reset but the player's knowledge intact.

## 3. Player Abilities

- Move (WASD), look (mouse), sprint (Shift), crouch (Ctrl), jump (Space).
- Interact (E) with switches, doors and devices.
- Record (R) / Rewind (Q) — the time mechanic.
- Pause (Esc).

All bindings live in `EchoShiftInput.inputactions`; controllers are supported
at the binding level (gamepad bindings included) and can be expanded later.

## 4. Time & Echo System (gameplay rules)

- Recording is **take-based**: `R` starts a fresh take (discarding any
  previous one); the buffer keeps the newest 60 s. It captures position,
  yaw, crouch state and timestamped interaction events with stable target
  identifiers.
- Rewind: hold `Q` to scrub the **player only** backward through the take
  (3× speed); release to confirm, scrub-to-start to auto-complete. The
  remainder of the take is consumed and spawns one Echo; the world is
  **not** globally rewound (explicit, per-system state rules).
- Echo replay restores the **recorded outcome** of each interaction (a
  switch the player turned ON stays ON when the Echo presses it — replay
  never blindly toggles and undoes the solution).
- Echoes look like translucent cyan holograms, emit soft digital audio, and
  can activate any object implementing the shared interaction contract.
- Echo interactions fire once per recorded event — never per frame.
- Missing/destroyed/disabled targets are skipped safely during playback.

## 5. Puzzle Design

- **Room 01 (demo): three-switch room.** Three switches, one locked exit.
  Switches are too far apart to press within one recording window; the player
  must leave an Echo holding/pressing some switches while pressing the rest.
- Switches keep their state per puzzle rules (reset on checkpoint restart).
- Puzzles are data-driven components; new puzzle types must not require
  changes to the Echo core (and vice versa).

## 6. Enemy — Sentinel Drone

Patrols waypoints; scans with a readable vision cone; builds **suspicion**
based on distance, field of view, line of sight and target motion; enters
Suspicious → Investigate → Search states and returns to Patrol; full detection
triggers an alarm. Echoes register as distraction targets. The drone is never
omniscient; detection is communicated with light, audio and a HUD indicator.

## 7. Level 01 — "Awakening"

Abandoned futuristic research facility. Beats: containment room wake-up →
movement corridor → interaction tutorial → recording/rewind chamber →
three-switch puzzle room → security corridor with Sentinel Drone → exit
sequence. Mechanics are taught through play, not text dumps.

## 8. Art & Audio Direction

Dark industrial environments; cold blue primary lighting with orange accents;
red for security warnings; cyan for Echo holograms; metal/glass/concrete
materials; atmospheric fog; minimal futuristic UI; controlled particles for
temporal distortion. Audio: quiet facility ambience, hologram digital
textures, clear switch/door feedback, drone detection stingers.

**Current status:** all scene geometry and materials in the repository are
**placeholders** (grey boxes, emissive switch/lamp materials) and are not
final art.

## 9. UI & Game Flow

Main menu (New Game / Continue / Settings / Credits), pause menu with
checkpoint restart, objective display, interaction prompt, recording timer,
Echo count, stealth detection indicator, level-complete screen. Settings:
mouse sensitivity, master/music/SFX volume, graphics quality, subtitles,
accessibility options.

## 10. Save / Checkpoint

Stable-identifier based progression saves (no live scene serialization).
Checkpoint restart reliably resets puzzle state, Echoes and player position.

## 11. Milestones

See `TASKS.md` for the live checklist. Milestone order: Foundation → Time
System → Puzzle System → Stealth → Level Design → Polish → QA & Build.