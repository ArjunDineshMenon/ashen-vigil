# Opening artwork

Generated with the built-in imagegen tool. The castle-free concept is a visual reference; it is not used as a flattened gameplay background.

Runtime artwork is in `assets/graveyard`: a transparent object/texture atlas, cloud-only sky, transparent flame flipbook, and crop coordinates. `concept-no-castles.webp` is reference-only and is not downloaded by the game. `scripts/pack-art.py` records the reproducible WebP packaging and sprite extraction; Pillow is needed only to repackage source PNGs.

The runtime set totals 1,075,589 bytes (about 1.03 MiB). Both sprite sheets are 1254 × 1254, below the 2048 × 2048 atlas limit. Terrain patterns use seeded, rotated, feathered patches wrapped across texture boundaries, then clip to the same piecewise-linear surface used by collision. Static terrain is cached in at most 36 culled chunks. Standard caps device pixel ratio at 1.5; Low caps it at 1, uses three fog banks instead of seven, fewer floating motes, and 45 pooled effect particles instead of 120.

## Generation prompts

**Castle-free reference edit:** Remove both distant castle/cathedral complexes from the supplied side-on prototype. Replace them with fog-shrouded leafless woodland, indistinct craggy hills, and low broken cemetery walls. Preserve the foreground graves, small angel statue, irregular rocky platforming terrain, traveler, open coffin, resting flame, loot chest, local small mausoleum and dungeon arch. Preserve cinematic photographic materials, moonlit clouds, wet mossy rock and frost-white grass. No text, watermark or UI.

**Transparent atlas:** Create an exact 4 × 4 uniform sprite grid on a genuinely transparent square background. Photorealistic textured cinematic moonlit gothic graveyard, slate gray and dark moss, pale silver light, front-on side-scroller camera. Isolate every asset inside its cell. Row 1: two complete leafless gnarled trees, wet rock/moss swatch, earth/root swatch. Row 2: arched gravestone, stone cross, small bowed angel statue, ruined freestanding arch. Row 3: open stone coffin, closed iron-banded wooden chest, pale dead grass, hanging roots/moss. Row 4: side-profile traveler torso/cloak, hooded head, arm/hand, booted leg; all face right and form an articulated sprite. No labels, connecting ground, castles or other buildings.

**Separate sky:** Wide photographic stormy night cloud texture with desaturated slate-blue charcoal clouds and pale moonlight at upper left. Detailed billowing mist, silver cloud edges and blue-gray low fog along the bottom. No ground, trees, architecture, castles, hills, objects or text. Intended behind separately composited forest and graveyard layers.

**Flame flipbook:** A transparent two-by-two sheet of four subtle successive photographic VFX fire poses. Amber-orange tongues of fire, pale luminous cores, translucent wispy tips and small embers. Consistent size and aligned bases in four equally sized grid cells. No logs, ground, equipment, backgrounds, text, numbers or grid lines.
