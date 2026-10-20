# Milestone 3 — The Gatekeeper unbound

The subsequent [exile update](EXILE-AND-FURNACE.md) eases health, damage, recovery and close-range pressure. The numerical tuning below records milestone 3 before that revision.

This replaces milestone 2's fixed spell rotation, warning markers and first-pass creature model. It implements the half-health transformation and the revised first phase requested on 19 October 2026. The portal defeat story and lava dungeon remain milestones 4 and 5.

## Fight changes

- Health increases from 1,600 to 2,800. The five spell families are shuffled in decks, avoiding an immediate repeat across deck boundaries. A close-range counter is separate from that deck. Normal encounters seed the random generator afresh; automated checks use explicit seeds.
- The boss accelerates while walking and jumps to positions around the player. Jumps use velocity and gravity, stay inside the arena, and land with compression, a damaging low shockwave, camera impact and a bass-heavy sound. The model follows the physical body's height.
- Remaining within 250 world units accumulates pressure. After 2.2 seconds in phase one, or 1.5 seconds in phase two, the boss can interrupt its casting with a tentacle repulse. It deals 14 base damage and launches the knight outward at 980 units/sec and upward at 360 units/sec. A five-second cooldown prevents repeated immediate knockbacks. A perfectly timed roll evades the contact; an ordinary hit produces visible flight and stagger.
- Cursed bolts are a broader five-projectile fan (seven when enraged), with larger hit volumes and visible wakes. Bone eruptions cover a wider five-spike formation (seven when enraged). The tentacle sweep reaches farther. Hunger pulls from a larger radius and bursts within 210 units.
- Fourteen large meteors cover the full arena in staggered timing. Their radii are 72 units in phase one and 88 when enraged. They accelerate under gravity, have 3D charred cores and hot trails, then burst on contact with the ground. A meteor and its impact can damage the knight only once together.
- Floor markers, warning rings and aiming lines are removed. Normal body preparation and visible flying projectiles remain; there are no attack-caption overlays.

Base damage: cursed bolt 24, bone eruption 28, sweep 30, hunger burst 38, meteor 34, landing shockwave 28. Existing armor mitigation and perfect-dodge rules still apply. The difficulty values are initial tuning, not a claim of completed human balance testing.

## Half-health cutscene

The first hit that crosses half health stops at 1,400 health and starts a 4.5-second mana-gathering sequence. Existing spell hazards disappear; gameplay input and damage pause; the camera moves toward the boss and black cinematic bars appear. Souls spiral inward, the body grows, the bone/sinew veins brighten and a release pulse ends the sequence. Enter skips after the initial half-second through the same completion path.

Phase two has a larger physical hurt volume, 35% higher spell damage, faster walking and jumping, shorter casting/recovery, more aggressive target prediction and a quicker proximity counter. The arena stays locked. The player receives a brief protected handoff before combat resumes. The transformation triggers only once per attempt; death or loading an unfinished fight resets the boss to phase one.

## Model, materials and death

The skull is an original Blender-authored mesh with actual carved eye/temporal/nasal cavities, cheek structure, brow fractures, irregular fangs and a separately animated mandible. Cavity shading is baked to a 1,024-pixel texture. Procedural burial materials add surface pitting, sinew, staining and emissive veins to the articulated ribs and tapered limbs. The base creature is larger, and the enraged form grows again.

- Source: `scripts/sculpt-gatekeeper.py` and `art/characters/gatekeeper/GatekeeperSkull.blend`.
- Runtime: `Assets/Resources/Characters/Gatekeeper/GatekeeperSkull.fbx`, its cavity texture, and `VigilGatekeeper.shader`.
- Reference influence is the supplied skeletal/tentacled creature; no RLCraft game asset is copied into the project.

On death, the body flashes and dissolves through a noisy, glowing surface edge while 96 fragments explode outward and evaporate. The screen displays **ENEMY FELLED**. Hazards clear, the arena opens, and the existing one-time rewards/save flag remain intact.

## Verification

43 core checks pass. New tests cover shuffled decks, ballistic jumps and landing shockwaves, large repulse displacement, arena-wide accelerating meteors, exact half-health clamping, input/damage lock during transformation, skip handoff, one-time transformation, phase-two damage/tempo and reset on death. Prior traversal, knight combat, mana, save and victory checks remain included.

Unity 6000.3.26f1 compiled the final runtime and built the Windows app. The native review completed both phases through actual sword contacts, reached zero boss health and captured 40 views including all five spell families, the jump, mana gathering, enraged form, dissolution and ENEMY FELLED. No runtime exceptions or shader compilation errors were logged. A separate 900×700 native layout check kept both actors and the HUD visible.

At 1366×768, the final review measured **143.9 fps average**, **58.0 ms worst frame**, and **2 frames over 33 ms** after warmup on the NVIDIA GeForce RTX 3050 Laptop GPU. Screenshot capture was enabled. These measurements do not establish integrated-graphics performance or eliminate occasional frame spikes.

Automated visual fights use player immunity to expose both phases; damage and death behavior are tested separately. Visual review is not a substitute for hands-on difficulty and animation feedback. The creature uses an original sculpted skull and procedural body articulation; it remains suitable for further art and animation refinement.

The current Windows executable is `unity/AshenVigil/Builds/Windows/AshenVigil.exe`. Choose **Challenge the Gatekeeper · practice, no save** to test immediately. Enter skips the transformation after its first half-second. The normal campaign still reaches the encounter through the seal and threshold flame.

![Arena-wide molten meteor shower](previews/gatekeeper-meteors.png)

![Half-health mana gathering](previews/gatekeeper-transformation.png)

![Enemy felled after dissolution](previews/gatekeeper-felled.png)
