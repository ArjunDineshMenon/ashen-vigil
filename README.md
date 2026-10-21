# Ashen Vigil

A keyboard-only, side-scrolling exploration game. Chapter I: **The Forsaken Graveyard**.

The full graveyard includes traversal, relics, rest points and nine undead encounters. The traveler can walk, sprint, double jump, dodge and perform a two-stroke sword combo, with a simulated cloth cape. Unarmed, cleaver and bow enemies stalk the route; the Gatekeeper boss remains a later stage.

## Unity / C# migration

The Unity project is in **`unity/AshenVigil`**. It uses the supplied textured rusty armor, three directional combo chains, taller textured undead with distinct attack sequences, purple perfect rolls, Will-powered sword attacks and a timed death/checkpoint transition. The regular J chain now uses two full-body slashes followed by a physical jumping cleave; V spends 50 Will to empower the next attack for 4× damage. See the [five delivery milestones](docs/BOSS-STORY-MILESTONES.md). See [Unity setup and verification](unity/README.md) for opening the scene and building the Windows app. The first boss is playable beyond the seal, with randomized spells, ballistic jumps, a tentacle repulse, arena-wide meteors, a half-health transformation and explosive ENEMY FELLED victory. Continue your pilgrimage follows one connected road from the graveyard into the boss arena; its outer gate opens on approach. Optional no-save shortcuts are grouped under Practice encounters. See [the revised Gatekeeper encounter](docs/GATEKEEPER-ENRAGED.md). Its C# simulation passes 51 checks, including the eight-area route with encounters disabled. The first boss defeat now leads through a portal to Maerun, who grants stronger equipment. The Furnace Cloister adds lava crossings, ten stronger undead, healing/Will caches, an optional sword, three flames and a return route. Both boss and dungeon have no-save practice options. See [exile and the furnace](docs/EXILE-AND-FURNACE.md). The existing browser prototype below remains available independently; these upgrades are in Unity.

## Run

Requires Node.js 20 or newer. No dependencies or installation required.

```sh
npm run dev
```

Open http://127.0.0.1:4173. The game is also a static site: serve the repository with any static web server. A game server is not needed. Fonts fall back to system fonts if Google Fonts is unavailable.

## Controls

| Action                      | Key                          |
| --------------------------- | ---------------------------- |
| Move                        | A / D or left / right arrows |
| Sprint                      | Shift + move                 |
| Jump / double jump          | Space (hold for height)      |
| Dodge / air dash            | K or L                       |
| Swing / return cut          | J, then J again during cut   |
| Drop through thin platforms | S + Space                    |
| Climb                       | W / S or up / down arrows    |
| Interact / rest / collect   | E                            |
| Drink healing draught       | Q                            |
| Inventory / equip           | I, arrows, Enter             |
| Region map                  | M                            |
| Pause                       | Esc                          |
| Toggle sound                | O                            |

Progress is stored in this browser's local storage. Collecting loot, changing equipment, resting and discovering a location saves progress. On the title screen, **Enter the graveyard** revisits the cinematic opening while keeping your relics and saved flame. **Continue your vigil** (C) resumes at the named checkpoint. The pause menu also offers both destinations, graphics, the title screen and a confirmed new game. Sound is off until enabled.

## Build milestones

1. The Unmarked Tomb — safe spawn, coffin, resting flame, ruined arch.
2. The Fallen Watchman — first chest and Rusted Sword.
3. The Broken Procession — introductory parkour, recovery path, optional high route.
4. The Bellkeeper's Grounds — branching cemetery, locked entrance, optional armor.
5. The Bellkeeper's Tomb — tower climb, dungeon key, return ladder.
6. The Sunken Ossuary — descent, bone pits, supplies, shortcut.
7. The Last Vigil — quiet sanctuary and checkpoint before the arena.
8. The Gatekeeper's Hall — enormous explorable chamber and sealed door.

Each milestone is committed separately. All eight areas now use original generated artwork composed with Canvas 2D, with woodland above ground and carved vaults below.

All eight areas are implemented. See [the region layout](docs/REGION.md) for the route, optional paths and map-stage boundaries. The repository is private by default; the game itself is static and can later be hosted without a dedicated game server.

## Cinematic graveyard

The opening now includes textured rocky terrain with real slopes, layered woodland, drifting fog, animated fire, and a textured traveler. Press **G** to choose Standard or Low graphics; the choice saves locally. Artwork loading shows progress and supports keyboard retry if a download fails. Both modes keep the same terrain detail and gameplay.

The remaining areas continue that treatment: the Bellkeeper's ruined tower, ornate tomb and key pedestal; the Sunken Ossuary's carved burial walls, bone pits and torchlit descent; the candlelit Last Vigil; and the Gatekeeper's enormous pillars, swaying lanterns and sealed stone door. Routes, loot, checkpoints and saves are preserved. Resting flames and the opening sword courtyard remain safe.

The title is a worn leather book cover; pause, inventory, map and graphics are parchment journal pages. Inscriptions, loot and messages are scrolls with warm paper, ink and rubric accents. Menus support arrows, Enter, Tab / Shift+Tab and Escape, with responsive layouts and reduced-motion support. The title artwork is menu decoration; gameplay still uses separate terrain and scenery assets.

See the [opening verification report](docs/CINEMATIC-UPGRADE.md), [remaining-area renders and checks](docs/DEPTHS-UPGRADE.md), and [artwork notes and prompts](docs/ARTWORK.md). Runtime artwork for the entire region, metadata, menu backdrop and interface materials totals 3,380,341 bytes (3.22 MiB). Sustained 60 fps on integrated graphics still needs a foreground laptop playtest.

![Traveler poses — offscreen engine render](docs/previews/traveler-poses.png)

See the [character implementation and verification](docs/CHARACTER-MECHANICS.md) and [interface artwork source prompts](docs/INTERFACE-ARTWORK.md).

## Undead combat

The Hollow jabs and lunges, Grave Cleavers wind up overhead chops and sweeps, and Burial Hunters fire ballistic arrows or shove at close range. Sword hits stagger enemies; deaths use constrained ragdolls. Enemies follow terrain, stop before pits and cannot attack through walls. Encounters reset on death or reload; relics and checkpoints retain their existing save format.

Press **K / L just before contact** to earn a perfect dodge: the contact must arrive 15–115 ms into the roll. The traveler weaves through that one attack for 120 ms. A second attack can still hit, and rolling early or late gives no blanket immunity. **J** cuts; a second press during the cut queues a return stroke. The cape reacts to momentum, turning, jumping, rolling and resting.

![Undead poses — enlarged offscreen production render](docs/previews/undead-study.png)

See [combat implementation and verification](docs/COMBAT-UPGRADE.md) and the [original undead artwork and final prompt](docs/UNDEAD-ARTWORK.md).

![Upgraded graveyard opening](docs/previews/cinematic-watchman.jpg)

![Gatekeeper hall — offscreen production-renderer capture](docs/previews/depths-hall.jpg)

## Development

Run `npm install` to install the optional development Canvas renderer. `npm run check` checks every browser JavaScript file. `npm test` runs 55 simulation, asset-loading and rendering checks using Node's built-in test runner. `npm run render` writes seven local scene views into `artifacts/region-upgrade`. `node scripts/render-combat.mjs --motion` writes enemy/cloth studies and a six-second combat sequence (144 frames at 24 fps) into `artifacts/combat-upgrade`. These render the production scene code without a browser or access to the user's save. Playing the static game still needs no installed packages.

World geometry and interactions are in `src/world.js`; shared terrain sampling is in `src/terrain.js`; deterministic movement and game state are in `src/engine.js`. The full-region renderer is in `src/depths.js`, extending `src/cinematic.js` and the common drawing loop in `src/renderer.js`. UI is in `src/main.js`, with the cinematic base in `interface.css` and the book/scroll treatment in `manuscript.css`. `src/actions.js` holds timed actions, `src/motion.js` handles foot placement, `src/traveler.js` draws articulated poses and `src/fire.js` composites the resting flames. `src/combat.js` owns enemy AI, attacks, arrows and ragdolls; `src/undead.js` draws their articulated textures; `src/cloth.js` simulates and draws the cape. Python/Pillow is only needed to package generated source artwork, not to run the game.
