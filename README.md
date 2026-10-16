# Ashen Vigil

A keyboard-only, side-scrolling exploration game. Chapter I: **The Forsaken Graveyard**.

The current stage builds the map, traversal, relics and rest points. No enemies, attacks, boss AI, multiplayer, advertising or purchases are included.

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
| Run                         | Shift + move                 |
| Jump / double jump          | Space (hold for height)      |
| Dash                        | L                            |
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

Each milestone is committed separately. The opening three areas use original generated artwork composed with Canvas 2D; later areas retain their procedural scenery.

All eight areas are implemented. See [the region layout](docs/REGION.md) for the route, optional paths and map-stage boundaries. The repository is private by default; the game itself is static and can later be hosted without a dedicated game server.

## Cinematic opening

The opening now includes textured rocky terrain with real slopes, layered woodland, drifting fog, animated fire, and a textured traveler. Press **G** to choose Standard or Low graphics; the choice saves locally. Artwork loading shows progress and supports keyboard retry if a download fails. Both modes keep the same terrain detail and gameplay.

The title, pause menu, inventory, map, graphics, inscriptions and loot screens now share the castle-free graveyard art, dark stone treatment and ember accents. Menus support arrows, Enter, Tab / Shift+Tab and Escape, with responsive layouts and reduced-motion support. The title artwork is menu decoration; gameplay still uses separate terrain and scenery assets.

See the [verification report and matching screenshots](docs/CINEMATIC-UPGRADE.md) and [artwork notes](docs/ARTWORK.md). Runtime artwork, including the menu backdrop, totals about 1.4 MiB. Sustained 60 fps on integrated graphics still needs a foreground laptop playtest; the automated preview throttles animation callbacks.

![Cinematic title screen](docs/previews/interface-title.jpg)

![Upgraded graveyard opening](docs/previews/cinematic-watchman.jpg)

## Development

`npm run check` checks every browser JavaScript file. `npm test` runs simulation and asset-loading tests using Node's built-in test runner. World geometry and interactions are in `src/world.js`; shared terrain sampling is in `src/terrain.js`; deterministic movement and game state are in `src/engine.js`. The textured opening renderer is in `src/cinematic.js`, layered over the existing `src/renderer.js`; UI is in `src/main.js`, with the cinematic theme in `interface.css`. Python/Pillow is only needed to repackage generated source artwork, not to run the game.
