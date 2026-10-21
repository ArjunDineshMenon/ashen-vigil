# Beyond the sealed road — delivery milestones

Requested 19 October 2026. Milestones 1–5 are implemented in sequence. See [the exile story, difficulty revision and Furnace Cloister](EXILE-AND-FURNACE.md) for the current content and validation.

| Milestone | Deliverable | Acceptance |
| --- | --- | --- |
| 1 — Knight combat (complete) | Two full-body slashes followed by a physical jumping cleave. V reserves 50 Will for one blue, empowered attack at 4× its normal damage. Retain sky and low combo families. | Feet brace; hips/shoulders turn; both hands drive the sword. Finisher leaves and lands on collision terrain. Empowerment applies to exactly one strike, including directional attacks. Existing map and dodge behavior pass. |
| 2 — Gatekeeper encounter (complete) | Open the route beyond the seal. Build an original skeletal, tentacled boss informed by the supplied Amalgalich reference. Five readable base spell patterns: aimed cursed bolts, bone eruptions, a spectral tentacle sweep, a suction ritual and falling embers. Add encounter trigger, arena gate, boss health and victory state. | Each attack has an anticipation cue, committed attack phase, dodge opportunity and recovery. A complete first-phase encounter is playable. |
| 3 — Enraged transformation (complete) | Half-health mana-gathering cutscene and larger, faster, stronger second phase. Revised first phase: shuffled spells, ballistic jumps, proximity repulse, arena-wide meteors, carved 3D skull and explosive dissolution. Ground warnings removed at the user's request. | Transformation triggers once, resumes combat cleanly and supports Enter to skip. 43 core checks pass; native Windows review completes both phases and ENEMY FELLED. |
| 4 — Defeat and wizard (complete) | First boss defeat: tentacle capture, dimensional portal, transport and awakening. Maerun grants and equips a better sword and armor. Victory also offers the new region; a two-way rift supports revisits. | 46 core checks pass. Native Windows review reaches the refuge and obtains gifts. Skip and reload resume safely; rewards apply once; subsequent defeats use flame respawn. |
| 5 — Lava dungeon (complete) | Furnace Cloister: four lava crossings, ten stronger undead, optional altar sword, Will and healing caches, three flames, completion bell and return rift. | 50 core checks pass, including the full route, optional altar, burn/death recovery, loot, saves and return. Native Windows traversal completes combat, altar, checkpoints, bell and return. |

## Milestone 1 decisions

Press V with a sword equipped and at least 50 Will to reserve the charge. Pressing V again while charged costs nothing. The blade glows blue while ready, and the next attack consumes the charge whether it hits or misses. Charging during an existing swing prepares the following swing; it does not change an attack already in progress. Each target can take damage once from a strike. The multiplier is exactly four times the normal rounded damage for that move and equipped sword.

An armed charge survives walking and dodging. Taking damage or dying dissipates it. Will is paid at activation and is not refunded when an attack is missed or interrupted. The reserved charge is transient; it is not restored after loading a save. There are no routine attack captions.

The regular chain is cross-cut → return-cut → leaping cleave. The finisher compresses before launch, uses the existing gravity/terrain collision, then brings the blade down during descent and landing. Dodge cancellation remains available. Sky and low combos keep their targeting and now use the same body-driven hilt motion and two-hand grip.

## Validation record

28 core checks pass, including the existing full eight-area route, all combo families, a single real finisher jump and landing, dodge cancellation, charging cost/lifetime and exact 4× damage across every sword move. Unity 6000.3.26f1 compiled and built the Windows app successfully. Editor camera renders sampled all three strikes, preparation/recovery, blue charge, and upright stopping in both directions. The native 20-second no-save review exercised empowerment, the jumping combo, traversal, perfect dodge, undead evaporation, death and checkpoint return. At 1366×768 it measured 143.8 fps average, 15.7 ms worst frame and zero frames over 33 ms after warmup on an NVIDIA GeForce RTX 3050 Laptop GPU. This short smoke test does not establish integrated-graphics performance or final animation quality. No runtime exceptions were logged.


![Empowered slash in the Windows app](previews/empowered-slash.png)

![Jumping cleave in the Windows app](previews/jumping-cleave.png)
