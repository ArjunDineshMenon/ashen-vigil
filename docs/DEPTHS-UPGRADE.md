# Remaining-region cinematic upgrade

Implemented on 2026-10-17. The entire region now uses the textured Canvas renderer; there is no graphics fade back to procedural scenery beyond the opening.

| Area | Treatment |
| --- | --- |
| Bellkeeper's Grounds | Layered woodland, broken carved walls, rubble, torn banners, recessed armor crypt and iron ladders. |
| Bellkeeper's Tomb | A complete ruined local tower, supported climbing shelves, carved sarcophagus, lit key pedestal and textured swinging bell. |
| Sunken Ossuary | Slow parallax vaults behind world-anchored burial bays, damp masonry, worn slab edges, skull piles, iron chains, wooden shortcut bridge and animated torchlight. |
| Last Vigil | Carved alcove, small angel statue, warm resting flame, candles, pillars and worn cloth. |
| Gatekeeper's Hall | Monumental fluted pillars, layered burial architecture, swaying chained lanterns, broad clear floor and an enormous sealed stone door. |

The tower is a local traversable landmark. No distant castles were added. The new background image contains only distant interior architecture; floors, platforms, props, pillars, doors and the traveler are separate pieces. All world geometry, object IDs, loot, save version, checkpoints and interaction rules remain unchanged. No enemies or combat were added.

## Verification

- `npm test`: **28 passed**. Includes complete spawn-to-seal traversal, optional sword/armor/supplies routes, recovery exits, slopes, saves and checkpoints, asset failure/retry, and malformed atlas rejection.
- New rendering tests exercise all eight areas with the actual Canvas drawing code. They reject any late-area prop or platform that falls back to procedural artwork, confirm drawing leaves saved state intact, and exercise the 36-chunk cache limit and eviction.
- A camera test verifies that a hall pillar moves by exactly the expected pixel displacement for both horizontal and vertical camera changes.
- A door test unlocks the actual ossuary interaction and verifies the textured gate lifts by 210 world units. Low keeps its geometry and props while reducing the particle budget.
- `npm run check`: browser JavaScript passes syntax checks.
- `npm run render`: seven views generated at 1366 × 768, reviewed for legible edges, texture detail, the open dungeon gate, area transitions, lighting and large architectural scale.
- Total runtime artwork: **2,477,148 bytes** (about **2.36 MiB**), including the menu reference. The new architecture/detail atlases are each 1254 × 1254; the distant vault image is 2048 × 768. Original PNGs are stored separately and never loaded by the browser.

The app's URL policy rejected live browser inspection in this turn. The captures below are **offscreen renders of the production Canvas scene using `@napi-rs/canvas`**, not browser screenshots. They omit the DOM HUD and menus. No user browser storage was read or changed. A live browser playtest, responsive recheck and target-laptop frame-rate measurement remain unverified; native offscreen timings would not certify browser FPS. Refresh the existing preview to load the updated modules and assets.

## Scene captures

![Bellkeeper's Grounds](previews/depths-grounds.jpg)

![Bellkeeper's Tomb](previews/depths-tower.jpg)

![Descent into the ossuary](previews/depths-descent.jpg)

![Sunken Ossuary](previews/depths-ossuary.jpg)

![Last Vigil](previews/depths-sanctuary.jpg)

![Gatekeeper's Hall](previews/depths-hall.jpg)

![Sealed road](previews/depths-seal.jpg)
