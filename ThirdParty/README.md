# Third-Party Asset Staging — ECHO SHIFT

Staging area for externally sourced, commercially-licensed (CC0/MIT) assets used to build
ECHO SHIFT's presentation layer. Nothing here is imported into the Unity project yet;
packs are extracted/converted when the milestone that needs them begins.

All zips were integrity-verified (`zipfile.testzip` = OK) on 2026-12-24.
Binaries are **not** committed to git (re-downloadable from the sources below);
this manifest is the provenance record.

## Downloads/ — Kenney packs (all CC0)

| File | Pack | Source | Verified contents |
|---|---|---|---|
| Kenney_SpaceKit.zip | Space Kit | https://kenney.nl/assets/space-kit | 153 models (FBX/GLB/OBJ/DAE/STL) + 772 PNGs — aliens, astronauts, rovers, props |
| Kenney_SPACE_STATION_KIT.zip | Space Station Kit | https://kenney.nl/assets/space-station-kit | 97 models (FBX/GLB/OBJ) + 104 PNGs — modular facility interiors |
| Kenney_SciFiSounds.zip | Sci-Fi Sounds | https://kenney.nl/assets/sci-fi-sounds | 73 OGG SFX — ambience, doors, computers, weapons |
| Kenney_DigitalAudio.zip | Digital Audio | https://kenney.nl/assets/digital-audio | 63 OGG SFX — sci-fi UI beeps/clicks |
| Kenney_InterfaceSounds.zip | Interface Sounds | https://kenney.nl/assets/interface-sounds | 100 OGG SFX — generic UI feedback |
| Kenney_UI_PACK_SCI_FI.zip | UI Pack Sci-Fi | https://kenney.nl/assets/ui-pack-sci-fi | 742 PNG + 370 SVG + 2 TTF — HUD/menu elements |
| Kenney_ParticlePack.zip | Particle Pack | https://kenney.nl/assets/particle-pack | 193 PNG VFX sprites + .unitypackage — smoke/sparks/energy |

License (from each pack's License.txt): Creative Commons Zero, CC0 1.0 —
free for personal, educational and commercial projects. Crediting Kenney is appreciated
but not mandatory.

## Quaternius_ModularSciFi/ — Ultimate Modular Sci-Fi Pack (CC0)

- Official source: https://quaternius.com/packs/ultimatemodularscifi.html
- Mirror cloned (depth 1, 69 MB): https://github.com/Malcolmnixon/Quaternius-Modular-Scifi-Pack
- License: CC0 (see LICENSE in the clone)
- Contents: 47 .blend files — modular floor tiles, walls, doors, columns, props
  (computers, chests, capsules), detail trims, collider meshes
- **Format note:** .blend only. Convert to GLB for Unity import with Blender
  (5.3 installed at `C:\Program Files\Blender Foundation\Blender 5.3`) using
  `Tools/blend2glb.py`. Pipeline validated 2026-12-24
  (`FloorTile_Basic.blend` → GLB, 2 primitives, 0.2 s).
- Manual alternatives (if the mirror disappears):
  - https://quaternius.itch.io/modular-scifi (name-your-price, requires itch login)
  - Google Drive folder `1zpr6HxVa-sCV93IHubN3A1d8HhF2wGbM` (rate-limits automated downloads)

## UniTask/ — async/await framework (MIT)

- Source: https://github.com/Cysharp/UniTask (cloned)
- License: MIT — Copyright (c) 2019 Yoshifumi Kawai / Cysharp, Inc.
- Purpose: allocation-free async/await for time-rewind recording/playback loops (M2+)
- Integration when needed: copy the `Assets/UniTask` subtree into the project, or add via
  UPM git URL `https://github.com/Cysharp/UniTask.git?path=Assets/UniTask`

## Tools/

- `blend2glb.py` — Blender batch-mode script: opens a .blend and exports GLB.
  Usage: `blender --background <model>.blend --python Tools/blend2glb.py -- <output.glb>`

## Re-downloading Kenney packs (automation recipe)

Kenney's download button is a signed-URL endpoint. Working recipe (UA header is mandatory):

```bash
curl -sc cookies.txt -A "Mozilla/5.0" -o /dev/null https://kenney.nl/assets/<slug>
HEX=$(python -c "print('assets/<slug>'.encode().hex())")
URL=$(curl -sb cookies.txt -A "Mozilla/5.0" -H "Referer: https://kenney.nl/assets/<slug>" \
      -H "Origin: https://kenney.nl" -H "Accept: application/json" \
      "https://kenney.nl/download-link/$HEX" | python -c "import sys,json;print(json.load(sys.stdin)['url'])")
curl -sL -A "Mozilla/5.0" -o pack.zip "$URL"
```

## Mapping to ECHO SHIFT milestones

- M2 (Time System): UniTask for echo recording/playback coroutines
- M3 (Puzzles): Sci-Fi Sounds + Digital Audio for switch/door feedback
- M4 (Level Design): Space Station Kit + Quaternius modular kits for the facility,
  Space Kit for set dressing, Particle Pack for hologram/portal VFX
- M5+ (Polish): UI Pack Sci-Fi for HUD/menus, Interface Sounds for UI feedback