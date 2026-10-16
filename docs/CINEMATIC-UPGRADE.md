# Cinematic opening — implementation and verification

This report records the opening upgrade and its earlier browser checks. The remaining five areas were subsequently upgraded as documented in [the full-region follow-up](DEPTHS-UPGRADE.md); statements below about their older scenery describe the earlier milestone.

The Unmarked Tomb, Fallen Watchman and Broken Procession now use separate textured terrain, trees, graves, the angel statue, an arch, coffin and loot chest. An articulated textured traveler, four-frame photographic fire, fog banks, embers, contact shadows and three parallax woodland layers replace the opening's flat-shape treatment. There are no background castles. The other five areas retain their established scenery and interactions, with a crossfade near the Bellkeeper's Grounds.

Terrain profiles use local `[x, heightOffset]` points. `surfaceHeight()` is shared by physical collision, textured terrain outlines, prop bases and checkpoint placement. Gentle slopes support ground-following; faces over 30° block ordinary walking. The established gaps, lower recovery path, optional upper sword and later dungeon route are preserved. Existing save version and object IDs are unchanged.

## Checks completed

- `npm run check`: all browser JavaScript parses.
- `npm test`: 23 tests pass, including the original complete spawn-to-seal route, optional loot routes, slope ascent/descent, steep faces, sloped drop-through ledges, save/checkpoint compatibility, particle pooling and budgets, and failed-asset retry/atlas validation.
- Browser: Rusted Sword collection and auto-equip, resting-flame healing/checkpoint, Standard/Low keyboard selection, saved graphics preference, and a blocked-artwork request followed by successful keyboard retry.
- Layout: 1366 × 768 desktop and 480 × 800 narrow window. Simulated 2× device pixel ratio confirms Standard renders at 1.5× and Low at 1×.
- Visual checks: all three opening views, layered horizontal/vertical scrolling, the transition through x 5850/6250/7000, and rendering in the tower, ossuary, sanctuary and hall. No JavaScript exceptions occurred in the final visual pass.
- Runtime art: 1,075,589 bytes; the two sprite sheets are each 1254 × 1254. Terrain cache is bounded to 36 chunks. Failed loads show a retry control rather than starting an incomplete scene.

## Performance observations

Measured in the Codex in-app Chromium preview on 2026-10-16, at a confirmed CSS viewport of 1366 × 768 and device pixel ratio 1. A warm-cache run submitted 300 draws of the watchman courtyard per mode:

| Mode     | Mean draw-command submission | 95th percentile | Total for 300 draws |
| -------- | ---------------------------- | --------------- | ------------------- |
| Standard | 0.23 ms                      | 0.40 ms         | 69.0 ms             |
| Low      | 0.16 ms                      | 0.30 ms         | 48.7 ms             |

These are JavaScript/Canvas command-submission measurements, **not GPU-completion timings or achieved gameplay FPS**. The preview's `requestAnimationFrame` loop was throttled to approximately 1 fps in both modes despite reporting visible/focused: Standard's independent sample was 6 frames over 6027.6 ms; Low's was 4 frames over 4020.9 ms. Therefore this environment cannot certify sustained 60 fps on integrated graphics. A foreground browser playtest on the target laptop remains necessary; use **G → Low** if Standard misses the target. No automatic switch is made from the throttled preview's misleading timing.

The development export `performanceSnapshot()` from `src/main.js` reports actual visible-play frame intervals, including long frames, plus renderer command timing. It is not displayed in the player interface.

## Matching captures

![Unmarked Tomb](previews/cinematic-spawn.jpg)

![Fallen Watchman](previews/cinematic-watchman.jpg)

![Broken Procession](previews/cinematic-procession.jpg)

Artwork generation briefs, packaging details and the revised castle-free reference are documented in [ARTWORK.md](ARTWORK.md).

## Saved-game entry and interface follow-up

A completed save at `vigil-flame` starts beyond the upgraded three areas. Previously, the title also rendered this saved location, making the new artwork appear absent even though it had loaded. The title now has its own castle-free cinematic artwork and drifting mist. Its main entry leads to the Unmarked Tomb with collected items, opened chests, world flags and the original checkpoint intact. A separate Continue action names the saved checkpoint and resumes there. The pause menu provides the same opening revisit without starting a new game.

All overlay screens share the graveyard's materials and typography: title, pause, graphics, inventory, map, loot, inscriptions, reset confirmation and completion. The HUD uses a flame sigil and subdued metal borders. Keyboard focus is contained within the active menu; Tab and Shift+Tab work alongside arrow navigation. Selected options scroll into view. The title mist respects reduced-motion preferences.

Follow-up verification on 2026-10-16:

- All **25 tests** pass, including new checks that revisiting the opening retains the complete state and the original flame remains usable afterward. Browser JavaScript syntax checks pass.
- With the existing Last Vigil save, C resumes at x 13250 with the original scenery; Enter and the pause-menu revisit put the player at x 300 with the textured renderer fully active. The original checkpoint remains `vigil-flame`.
- Verified first-time entry, title graphics selection, pause return to title, inventory Tab navigation, region map, new-game cancellation, and blocked atlas loading followed by successful keyboard retry.
- Inspected a CSS viewport of 1366 × 768 and a narrow 480 × 800 viewport. Neither the narrow title nor graphics panel overflows horizontally. Menu entries remain reachable by keyboard.
- The user's original local save was restored after browser checks. No migration or reset is required.
- Runtime artwork including the reused menu reference totals 1,471,459 bytes, covered by the asset-budget test. The performance limitations documented above still apply.

![Title screen](previews/interface-title.jpg)

![Pause menu](previews/interface-pause.jpg)

![Relic inventory](previews/interface-inventory.jpg)

![Playable opening reached from the title](previews/interface-opening.jpg)
