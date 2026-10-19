# Unity knight and undead upgrade

Implemented 18 October 2026 in the Unity/C# app. The browser prototype remains separate.

Historical milestone: the [rusty armor and combat revision](RUSTY-KNIGHT-COMBAT.md) replaces this procedural knight and restores the earlier textured zombies.

![Solid knight and cleaver meshes](previews/unity-knight-and-cleaver.png)

The reference informed the closed steel helmet, plate silhouette, chainmail and restrained medieval palette. Characters are articulated, UV-mapped three-dimensional meshes with worn-material shading. The background and terrain retain the existing side-view treatment. This is a procedural character-art pass; it does not reproduce the photograph's material or anatomical detail.

The knight's collision height increased from 54 to 74 world pixels and enemies from 62 to 82. The camera's normal vertical half-span decreased from 360 to 280 pixels, easing to 325 for fast movement and jumps. Feet sample the same terrain heights as collision. Stance feet remain planted, arms reach weapon grips, and the simulated cape is a folded mesh.

## Encounters and evasion

The region now contains 22 zombies, up from nine. Fist, cleaver and bow variants use distinct reach, windup, damage and recovery. Runners pursue visible players, remember their last position for 2.2 seconds and can jump onto reachable ledges. They stop before unreachable gaps, respect resting sanctuaries and avoid crowding. Nearby attack limits allow two melee attackers and one archer at once.

Attacks track during preparation, then lock their direction/aim 200 ms before activation. Cleavers resist stagger in the late windup and active phase; their long recovery still gives an opening. Archers lead movement and retreat when crowded.

![Perfect dodge violet effect](previews/unity-perfect-dodge.png)

Contact 15–115 ms into a roll triggers a violet rim/aura and 35% simulation speed for 180 ms of real time. Protection applies only to that attack for 120 ms of simulation time. Another attack can still hurt. Damage, respawn and pause clear slow motion. The fixed-step simulation remains 120 Hz and buffers input edges during the slowdown.

## Movement interruption fix

Inscriptions emit a separate event displayed as a non-pausing parchment overlay. E or Esc closes it while movement continues. Ground collision also steps over walkable seams up to eight pixels high, with an overhead-clearance check; steep walls still block. Checkpoint positions use the larger body's center and height. Save IDs and inventory are unchanged.

## Verification

- 16 C# checks passed, including all eight regions from spawn to seal, optional/recovery routes, joins in both directions, non-pausing inscriptions, one-attack dodge protection, real-time focus expiry, enemy tracking commitment and reachable/unreachable gap pursuit. Traversal checks disable enemies to isolate reachability.
- Unity 6000.3.26f1 compiled the project and rendered native camera views at spawn, watchman and grounds, plus sampled running, airborne, sword and dodge poses.
- Windows x64 build succeeded. A 20-second scripted player run exercised movement and combat without reading or writing the existing save; no exceptions were logged.
- At 1366×768 on NVIDIA GeForce RTX 3050 Laptop GPU, the 17-second measured portion reported **144.0 average fps**, **7.4 ms worst frame**, and **zero frames over 33 ms**. VSync follows the display refresh rate. This short local run does not establish integrated-GPU or sustained whole-map performance.
- Direct Windows UI control was unavailable because the desktop-control helper failed to initialize. Review used the project sources, Unity compilation, native camera renders and the built player. Hands-on input and difficulty balance still benefit from player testing.

The portable app is generated locally at `unity/AshenVigil/Builds/Windows/AshenVigil.exe`. Keep its data folder and DLLs alongside it. In an already-open Unity Editor, use **Assets → Refresh**, wait for compilation, then press **Play** in the graveyard scene.
