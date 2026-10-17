# Traveler mechanics and manuscript interface

Implemented 2026-10-17. Refresh the static preview to load the new modules and stylesheet. Existing save format, inventory, checkpoint IDs and map geometry are preserved.

## Play

| Action | Input | Behavior |
| --- | --- | --- |
| Walk | A / D or arrows | Deliberate 165-unit pace, acceleration and braking |
| Sprint | Hold Shift while moving | 445-unit traversal speed for running jumps |
| Jump | Space | Release early for a short hop; hold for full height |
| Double jump | Space again in the air | Second impulse, distinct airborne pose |
| Dodge | K or L | Ground roll with committed direction, brief evasion and recovery |
| Air dash | K or L while airborne | One dash per airtime, refreshed on landing |
| Sword | J with an equipped sword | Wind-up, active cut and recovery; press again during the cut to queue one return stroke |
| Rest | E beside a flame, on the ground | Bow, kneel, recover health, then stand |

The watchman's chest provides the first sword; an existing equipped sword works immediately. The subsequent [combat upgrade](COMBAT-UPGRADE.md) adds enemy targets, damage, stagger and physical death responses to the shared world-space blade sector.

## Controller and body

The simulation advances at a fixed 120 Hz, retaining button edges between ticks on high-refresh displays and limiting catch-up after a stall. Walking and sprinting have different speeds and gait cadence. Turning brakes through zero. Ground friction exceeds air control. Coyote time, jump buffering, variable jump height, slope following, double jumping, ladder exits, drop-through ledges and gate collision remain supported.

Actions are transient simulation state, never serialized into saves. The sword has a 170 ms wind-up, 130 ms active phase and 230 ms recovery; one deliberate follow-up press queues a second cut. Dodge lasts 320 ms and cannot pass walls. The combat upgrade replaces its original general protection window: contact 15–115 ms into a roll now triggers 120 ms of evasion against only that attack. Air dash is limited to one per flight. The 2.45-second resting sequence heals after the 650 ms kneel transition, holds for 1.15 seconds, then rises over 650 ms. Taking damage interrupts an action.

Textured limb sections rotate around shoulders, elbows, hips and knees. A two-link solver reaches terrain-sampled feet; stance feet stay in world coordinates as the hips advance. Speed drives gait, acceleration drives body lean, impacts compress the legs, and the cloak follows movement. Jumping, ladder climbing, rolling, sword strokes and kneeling have separate poses. The sword is carried on the back while resting, climbing or rolling. This is an authored platformer controller with human body cues; double jumping and air dashing intentionally retain the game's fantasy traversal.

## Flame and interface

Resting fires combine photographic flame material with continuous frame blending, independently timed plumes and rising distortion. Charred logs, glowing coals, bounded smoke and ember layers, reflected ground light and irregular light flicker supply depth. Low quality reduces plume, smoke and spark counts. When sound is enabled, nearby fire crackles, footsteps, cloth and sword strokes have short synthesized noise envelopes.

The title is a leather book cover. Pause, inventory, map and graphics use parchment pages, binding shadows, a ribbon bookmark and ink colors. Inscriptions, loot, completion and reset dialogs use rolled parchment. Toasts and tutorials are small scrolls. Existing keyboard focus handling and scrolling are retained; narrow layouts stack columns, and reduced-motion mode disables the opening animation.

The two new materials add 545,056 bytes. All runtime artwork plus the menu backdrop and these textures totals 3,022,204 bytes (2.88 MiB), below the 15 MiB target. Original generated PNGs and final prompts are retained in [interface artwork notes](INTERFACE-ARTWORK.md).

## Verification

- `npm test`: 38 passing tests, including all prior route, terrain, loading and save checks.
- New checks exercise identical travel/jump results at 30, 60 and 144 Hz; retained short button taps; reversing and air control; dodge timing and gate collision; air-dash reset; sword equipment, phases, combo and recovery; timed resting; planted feet; and joint-limit stability.
- Traversal automation uses the controller's actual braking/air-control values and holds the running approach through long jumps. The complete spawn-to-seal route, upper sword route, armor crypt, supplies, shortcut and pit exits still pass without deaths.
- `npm run check`: all browser modules pass syntax checks.
- `node scripts/render-character.mjs`: actual production drawing code renders ten poses and the resting scene. `--motion` also produces 72 frames at 24 fps for reviewing the complete rest animation.
- Captures below are local offscreen Canvas renders, not browser screenshots. They do not include the DOM menus. Browser inspection remained unavailable because of the earlier URL-policy rejection; responsive menu layout and perceived motion/performance still need a foreground browser review. No sustained browser FPS claim is made.

![Articulated traveler pose study](previews/traveler-poses.png)

![Resting at the opening flame](previews/traveler-rest.jpg)
