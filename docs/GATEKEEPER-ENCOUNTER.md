# Milestone 2 — The Ossuary Gatekeeper

Historical milestone 2 record. The current fight has two phases, randomized attacks and revised artwork/effects; see [milestone 3](GATEKEEPER-ENRAGED.md). That revision supersedes the rotation, warning markers and first-pass appearance described here.

The first boss is playable in the Unity Windows app. This milestone implements a complete first-phase encounter. Half-health transformation, portal defeat sequence, wizard rewards and lava dungeon remain milestones 3–5.

## Entering the fight

Follow the existing route through the eight graveyard areas. At the far end of the hall, press E at the seal. It now opens into an additional chamber instead of ending the prototype. Rest at **The Sealed Threshold** flame beyond the door. Crossing the inner arch awakens the Gatekeeper and closes the portcullis behind the knight. The camera widens and a named, unnumbered boss health bar appears.

For immediate testing, the title screen offers **Challenge the Gatekeeper · practice, no save**. Practice starts at the new flame with a rusted sword, 100 Will and five healing draughts. The pause menu can restart practice or return to the pilgrimage. Practice neither loads its rewards into the campaign nor writes over the campaign save.

## Creature and spell patterns

The original procedural 3D creature uses an elongated hollow skull, exposed curved ribs, a moving jaw, spine spurs, six tapered limbs and a long sinew tail. It is inspired by the supplied reference's skeletal/tentacled silhouette; no RLCraft mesh or texture is included. The rig, curved meshes and spell effects are generated locally, with bounded reusable effect slots.

The boss has **1,600 health**. It approaches between spells and cycles through five patterns. Target tracking ends 0.45 seconds before release. Each spell has a separate anticipation, attack and recovery phase. Collision and the visible sweep use the same coordinates. Sword damage uses the existing active window and per-strike hit tracking; V still multiplies the next attack by exactly four.

| Pattern | Warning / attack | Base damage | Recovery / response |
| --- | --- | --- | --- |
| Cursed bolts | 1.15 s gathering cue and aiming line, then three committed projectiles | 18 per bolt | 1.5 s recovery. Change height or evade across the line; projectiles do not home after release. |
| Bone eruption | 1.25 s preparation; three staggered ground markers become bone spikes, with gaps between them | 22 per eruption | 1.5 s recovery. Leave marked ground or jump over the spikes. Markers do not deal damage. |
| Spectral tentacle sweep | 1.35 s preparation; a low trace shows the coming sweep, followed by a single damaging stroke | 26 | 1.8 s recovery. Jump above it or time a perfect ground roll. |
| Hunger ritual | 1.6 s preparation; pulls within 520 units, then bursts inside the marked 135-unit inner radius | 32 for the burst | 2 s recovery. Move outward during the channel; a timed perfect dodge can evade the burst. The pull itself causes no damage. |
| Falling embers | 1.4 s preparation; three committed floor markers beneath descending fire | 24 per ember | 2 s recovery. Move into an unmarked gap and punish the casting recovery. |

Armor mitigation still applies. A perfect dodge protects against one contact, not an entire multi-projectile spell. Each projectile or eruption is consumed on contact, including an evaded contact. The sweep and hunger burst can connect only once per cast. No routine attack subtitles are added.

## Completion, death and saves

Defeating the boss clears all spell hazards, opens the arena portcullis, collapses the creature and displays the victory title. It grants 60 Will (subject to the existing 100 cap) and two healing draughts once. The victory flag persists across reloads and respawns. The road beyond the far doorway is reserved for later story milestones.

Death clears the encounter and returns the knight to the last rested flame through the existing death screen and blackout. A retry starts with full boss health. An in-progress fight is not resumed on loading; the knight loads at the saved flame. Existing relic IDs, checkpoints and save version remain valid. The old prototype's `finished` field is now derived from the boss victory flag.

The exported browser world is unchanged. `BossWorld.Expand` creates a Unity runtime extension with its own chamber, gate, props and checkpoint. Existing browser gameplay remains independent.

## Verification

37 core checks pass. New coverage includes the full route through the seal to the boss, source-data isolation, entry locking, all five patterns, committed targeting, recovery windows, spell contact damage, safe ground gaps, jumping/perfect rolling the sweep, ritual pull/burst, sword/empowerment damage, one-time victory, persistence and death/reload reset.

Editor camera review captures warning, release and recovery for all five patterns. Native review uses normal sword collision to defeat the boss; player damage immunity is enabled only in that no-save visual review so every spell can be observed. Damage, avoidance and death are verified separately by the core tests. This is not an unattended balance or human playability assessment.

Build, native performance and screenshot results are recorded after final verification.
