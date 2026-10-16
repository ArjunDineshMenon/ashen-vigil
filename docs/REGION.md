# The Forsaken Graveyard

The complete first region is implemented as an original 2D Canvas exploration prototype. Geometry is measured in world units; the usual desktop view spans 1,280 units. Narrow windows use a closer camera. No combat or enemies are present.

| Area                        | Position                                  | Implemented interactions                                                                                                               |
| --------------------------- | ----------------------------------------- | -------------------------------------------------------------------------------------------------------------------------------------- |
| 1. The Unmarked Tomb        | x 0–1,500; floor 640                      | Open coffin, movement clearing, checkpoint flame, inscription, ruined arch                                                             |
| 2. The Fallen Watchman      | x 1,500–2,750                             | Visible Rusted Sword chest, fallen watchman, startled crows, old standard                                                              |
| 3. The Broken Procession    | x 2,750–6,000                             | Seven main ledges, lower recovery path, healing chest, optional upper Pilgrim’s Longsword, wayside flame                               |
| 4. The Bellkeeper’s Grounds | x 6,000–8,400                             | Resting flame, drop-through side crypt, Worn Mourner’s Armor, return ladder, locked ossuary gate                                       |
| 5. The Bellkeeper’s Tomb    | Above the grounds, x 7,360–8,250          | Tower platforms, ringing bell, tomb, Dungeon Key pedestal and inscription; taking the key lowers the return ladder                     |
| 6. The Sunken Ossuary       | x 8,400–12,600; descent from 665 to 1,420 | Stairs, burial niches, bone pits with escape ledges, three healing draughts, shortcut lever, climbing chain and overhead return bridge |
| 7. The Last Vigil           | x 12,600–13,800; floor 1,460              | Candlelit sanctuary, full heal and boss checkpoint; distant heavy footfalls when sound is enabled                                      |
| 8. The Gatekeeper’s Hall    | x 13,800–17,600; floor 1,460              | Broad uninterrupted arena, towering pillars, burial mural, reactive hanging lanterns, enormous sealed door                             |

## Progression

Awaken → rest → collect the first sword → cross the broken road → discover the locked gate → climb the tower → take the key → return by ladder → unlock the gate → descend → optionally open the shortcut → rest at the Last Vigil → explore the hall and inspect the seal.

All pickups and checkpoint interactions save to local storage. Reloading returns the traveler to the last resting flame, retaining relics, opened chests and unlocked routes. Falling beyond the map returns the traveler to that checkpoint. Hard landings can cause a small amount of damage; early gaps have a recovery floor. Chests do not refill. Resting flames fully restore health and do not create additional consumables.

The bell can be rung repeatedly. Lanterns sway more as the traveler approaches. The seal brightens with proximity and changes after inspection. Wind, embers, mist, cloth and startled crows give movement to the environment. Scenery and sound are generated locally; no paid assets or services are used.

The hall entrance remains open. The seal ends this region's exploration objective; it does not trigger or simulate a boss fight. Further regions, combat, zombie spawns, currency, upgrades and advertising are outside this stage.

## Verification

`npm test` drives the same movement simulation used by the browser: the complete spawn-to-seal route, optional upper sword, armor crypt, supplies alcove, both pit exits, lower recovery path and return shortcut. It also checks gate/key behavior, checkpoint reloads, loot duplication, healing and inventory saves. Browser checks cover drawing, keyboard interactions and menus. These checks establish traversal and interaction correctness; game feel and difficulty still benefit from human playtesting.
