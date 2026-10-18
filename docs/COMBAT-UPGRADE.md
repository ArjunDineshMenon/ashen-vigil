# Undead combat and physical cape

Implemented 2026-10-17. Refresh the running static preview to load the new modules and atlas. Existing controls, terrain, inventory, checkpoint IDs and save format are retained.

## Encounters

| Enemy | Moves | Health | Behavior |
| --- | --- | --- | --- |
| The Hollow | Jab, lunging strike | 80 | Asymmetric gait; pursues at 76 units/s |
| Grave Cleaver | Overhead cleave, broad sweep | 110 | Slower pursuit, long readable weapon wind-up |
| Burial Hunter | Bow shot, close-range shove | 65 | Keeps distance, locks aim before release, ballistic arrows |

Nine encounters are placed at x = 2530, 7090, 7750, 10010, 10880, 11720, 14500, 15430 and 16600. The first comes after the sword chest. The opening courtyard and areas close to resting flames are sanctuaries. There is no Gatekeeper boss AI in this update.

Enemies have gravity, terrain following, ledge avoidance, wall collision, line-of-sight checks and a limited pursuit distance. Attacks commit to their facing and go through wind-up, contact and recovery. A small amber hand/weapon cue marks the final 220 ms before contact. Arrows lock aim 240 ms before release, travel at 520 horizontal units/s under gravity and collide using swept segments, including thin walls. Projectile storage is capped at 24, with a three-second lifetime.

Sword strikes use the existing 130 ms active phase and hit each enemy once per stroke. The rusted sword deals 34 damage, the pilgrim sword 48, and a return cut adds 10. Hits interrupt an enemy attack and apply stagger and knockback. Seven-node constrained death bodies fall and settle for four seconds, then remain at rest until encounters reset. Reloading or dying resets enemies and arrows; enemy state is deliberately transient, so existing saved relics and checkpoints need no migration.

## Perfect dodge

K / L starts the existing committed ground roll. Incoming contact must occur between 15 and 115 ms after its start. A successful contact records the attack's unique ID, triggers a brief ducking/weaving pose and protects only that attack for 120 ms. The attack is consumed at contact; an arrow is removed. Each roll can earn this once. A different overlapping attack still deals damage, and early/late rolls receive no general evasion. Air dashes do not earn perfect dodges. Walls remain solid.

The existing 800 ms recovery protection after *taking damage* is separate and unchanged. Perfect dodging does not grant that timer. Cloth sound and the weave animation confirm success. Attack, dodge and weave captions have been removed at the player's request; routine loading text is also visually hidden while progress and error/retry feedback remain available.

## Body and cloth rendering

The three enemies use original textured heads, torsos, limb sections and weapons from a shared 1086 × 1448 WebP atlas. Jointed poses follow movement, wind-up and contact; limbs sample terrain for foot placement. Corpses use the same textures mapped onto their physical joints. This is a 2D articulated implementation with cinematic creature textures, not a full 3D character simulation.

The traveler's nine-point cape uses Verlet integration, gravity, velocity-driven drag, wind, length constraints and terrain contact. Its attachment point uses the same torso transform as the renderer during movement, sword strokes, rolls, weaving and resting. A final length constraint prevents trapped cloth from stretching across the screen. Teleports reinitialize the chain. Standard and Low retain the same cloth physics and material detail.

Runtime artwork, metadata and interface materials total **3,380,341 bytes (3.22 MiB)**. The new compressed atlas contributes 356,742 bytes. Original PNG and exact generation prompt are retained in [undead artwork notes](UNDEAD-ARTWORK.md).

## Verification

- `npm test`: **55 passing tests**. Added 17 combat/cloth checks for safe areas, melee timing, one-hit-per-stroke damage, stagger/death, simultaneous attacks, real input-driven perfect dodge, arrow evasion, thin-wall projectile collisions, archer behavior, ledge avoidance, ragdoll settling, reset state, cape reversal/attachment and bounded cloth during action transitions.
- Existing complete spawn-to-seal, optional sword, armor crypt, supplies, shortcut and pit-recovery traversal checks still pass with enemies enabled.
- `npm run check` and `git diff --check`: passed.
- `node scripts/render-combat.mjs --motion`: production renderer captures enemy idle/wind-up poses, sprint/reversal cloth, a world encounter and 144 frames at 24 fps. The six-second scripted-input encounter records one perfect dodge, player health 70, and a defeated zombie (health 0). No attack state is manually assigned in that moving encounter.
- Enlarged contact-sequence and final collapse renders were inspected. All scene images here are offscreen Canvas captures. The browser tool's URL-policy rejection prevented live browser inspection; DOM presentation, perceived input feel and integrated-GPU frame rate remain unverified in a live browser. No browser FPS result is claimed.

![Enemy materials and wind-up poses](previews/undead-study.png)

![Cape sprint and reversal poses](previews/cape-study.png)

![Undead encounter in the Bellkeeper's Grounds](previews/combat-encounter.jpg)

![Perfect weave followed by sword contact — sampled production frames](previews/combat-sequence.jpg)
