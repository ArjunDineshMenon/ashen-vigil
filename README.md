# Ashen Vigil

A keyboard-only, side-scrolling exploration game. Chapter I: **The Forsaken Graveyard**.

The current stage builds the map, traversal, relics and rest points. The traveler can walk, sprint, double jump, dodge and perform a two-stroke sword combo. Enemies and boss AI are not yet included.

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

The remaining areas continue that treatment: the Bellkeeper's ruined tower, ornate tomb and key pedestal; the Sunken Ossuary's carved burial walls, bone pits and torchlit descent; the candlelit Last Vigil; and the Gatekeeper's enormous pillars, swaying lanterns and sealed stone door. Routes, loot, checkpoints and saves are preserved. Enemies and boss encounters remain a later stage.

The title is a worn leather book cover; pause, inventory, map and graphics are parchment journal pages. Inscriptions, loot and messages are scrolls with warm paper, ink and rubric accents. Menus support arrows, Enter, Tab / Shift+Tab and Escape, with responsive layouts and reduced-motion support. The title artwork is menu decoration; gameplay still uses separate terrain and scenery assets.

See the [opening verification report](docs/CINEMATIC-UPGRADE.md), [remaining-area renders and checks](docs/DEPTHS-UPGRADE.md), and [artwork notes and prompts](docs/ARTWORK.md). Runtime artwork for the entire region, including the menu backdrop, totals about 2.88 MiB including the new interface materials. Sustained 60 fps on integrated graphics still needs a foreground laptop playtest.

![Traveler poses — offscreen engine render](docs/previews/traveler-poses.png)

See the [character implementation and verification](docs/CHARACTER-MECHANICS.md) and [interface artwork source prompts](docs/INTERFACE-ARTWORK.md).

![Upgraded graveyard opening](docs/previews/cinematic-watchman.jpg)

![Gatekeeper hall — offscreen production-renderer capture](docs/previews/depths-hall.jpg)

## Development

Run `npm install` to install the optional development Canvas renderer. `npm run check` checks every browser JavaScript file. `npm test` runs 38 simulation, asset-loading and rendering checks using Node's built-in test runner. `npm run render` writes seven local scene views into `artifacts/region-upgrade`; these render the production scene code without a browser or access to the user's save. Playing the static game still needs no installed packages.

World geometry and interactions are in `src/world.js`; shared terrain sampling is in `src/terrain.js`; deterministic movement and game state are in `src/engine.js`. The full-region renderer is in `src/depths.js`, extending `src/cinematic.js` and the common drawing loop in `src/renderer.js`. UI is in `src/main.js`, with the cinematic base in `interface.css` and the book/scroll treatment in `manuscript.css`. `src/actions.js` holds timed actions, `src/motion.js` handles foot placement, `src/traveler.js` draws articulated poses and `src/fire.js` composites the resting flames. Python/Pillow is only needed to package generated source artwork, not to run the game.
