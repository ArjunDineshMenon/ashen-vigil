# Beyond the veil — milestones 4 and 5

## Difficulty revision

The Gatekeeper now has 2,400 health (down from 2,800), approximately 15% lower base damage, and a 25% enraged damage multiplier instead of 35%. Spell recovery is longer. Close-range repulse requires three seconds nearby in phase one or 2.2 seconds in phase two. Random spell decks, jumping, giant meteors, perfect dodges and the absence of ground warning markers remain.

## Milestone 4: exile and the wizard

The first defeat inside the active Gatekeeper encounter starts a 6.5-second sequence: tentacles capture and pierce the knight, lift him, open a dimensional rift, and draw him through before a blackout. He awakens at the Cinder Refuge. Enter skips after the first half-second, through the same destination logic. The refuge checkpoint and exile flag are saved at capture, so closing the app during the sequence resumes safely at the refuge.

Speak to **Maerun** with E. His one-time gift equips the **Riftforged Sword** (62 base damage versus 34 for the rusted sword and 48 for the pilgrim sword) and **Cinderward Armor** (30% weapon/spell mitigation). It restores health and Will and raises healing supplies to at least six. Repeated conversations do not duplicate supplies or equipment. The armor takes on silver-blue shading and the sword has a faint blue edge; V still empowers exactly one strike for four times its normal damage.

The return rift leads to the Sealed Threshold. After exile, a refuge rift also appears beside that flame, allowing travel in both directions. Defeating the Gatekeeper opens another route to the refuge, so victory never requires a deliberate death to progress. Subsequent boss deaths and deaths outside the encounter retain ordinary flame respawning.

The existing save version and original item/checkpoint IDs are retained. Practice and automated reviews never write campaign saves.

Core validation: 46 checks, including first defeat, input lock, skip, interrupted-save recovery, gifts exactly once, real upgraded damage/mitigation, two-way travel, ordinary repeat death and the victory route.

Unity 6000.3.26f1 built milestone 4 successfully. Its no-save native review triggered the first defeat, rendered capture/rift/awakening, walked to Maerun and received the covenant: `gifted=True`, one death, checkpoint `ember-refuge`. The final portal capture confirms a complete elliptical vortex. No runtime exceptions were logged.

## Milestone 5: the Furnace Cloister

Beyond the wizard's ward, the new region extends over 6,000 world units. Five sloping basalt walks cross four molten rivers, with gothic arches, massive pillars, statues, warm mist, flowing lava and floating ash. The camera keeps the lava and landing terrain visible while jumping. An optional two-step upper route leads to the Obsidian Oathblade.

- Ten furnace undead retain the established fist, cleaver and bow move sets and original textures, with warmer coloring and shedding embers. They have 45% more health, 8% more height/reach, 25% more attack damage and slightly stronger lunges. Their attack preparation remains readable. These changes do not modify the graveyard enemies.
- Three resting flames provide checkpoints and safe spaces: the Ashen Cloister, Crucible Vigil and Last Ember.
- Three healing caches each grant three draughts. Crystallized Will grants 35 Will once. The optional Obsidian Oathblade deals 78 base damage (312 for an empowered standard strike), and can be equipped from the relic menu.
- Touching lava costs 30 health and returns the knight to the last safe footing. Lava bypasses roll immunity; it is terrain, not a single attack. Fatal burns use normal death/checkpoint respawning. No input remains locked after recovery.
- Ringing the far bell completes the cloister and grants 40 Will and two draughts once. It opens the nearby return rift to Maerun. Exploration, opened loot, equipped upgrades, completion and flame checkpoints persist across saves.
- **Explore the Furnace · practice, no save** starts at the refuge with the wizard's upgrades and six draughts. Leaving practice restores the campaign snapshot.

Core validation: **50 checks pass**, including the full refuge-to-bell route and optional altar with no lava damage, burn recovery and fatal respawn, stronger enemy attacks without modifying shared move data, every new loot type, exact empowerment damage, one-time completion, save reload and the return route.

Unity 6000.3.26f1 built the final Windows app successfully. Native reviews completed all 16 traversal waypoints, defeated an ember undead, collected the upper relic, rested at the flames, rang the bell and returned to Maerun. Reviews passed at 1366×768 and, after the final camera adjustment, 900×700. The final narrow-window capture shows the molten river below readable landing edges; the bell capture shows the unlocked return rift and unobstructed HUD. No runtime exceptions were logged.

The final 900×700 review averaged 143.8 fps, with a worst recorded frame of 13.9 ms and no frames over 33 ms, on an NVIDIA GeForce RTX 3050 Laptop GPU. The earlier 1366×768 review averaged 143.9 fps (worst 34.8 ms). These measurements do not establish integrated-graphics performance. Native traversal reviews use damage immunity to inspect progression; the core checks separately exercise damage, fatal burns and respawning. Hands-on combat balance remains a playtesting question.

Saved native captures: [exile rift](previews/exile-rift.png), [lava crossing](previews/furnace-crossing.png), [furnace bell and return rift](previews/furnace-bell.png).
