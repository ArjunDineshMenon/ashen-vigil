# Rusty armor and combat revision

19 October 2026. This supersedes the procedural knight presentation in the previous Unity milestone.

![Imported armor running with bent elbows](previews/rusty-knight-running.png)

![Supplied armor beside the restored textured undead](previews/rusty-knight-and-undead.png)

## Supplied model

The user supplied `old-rusty-spike-armor`, including a static FBX and its base-color JPEG. The original source remains untouched in Downloads. The runtime mesh reduces 1,917,772 triangles to 110,000 and retains the supplied texture. A 16-bone skeleton and automatic bone-heat skin weights make the static model articulate. `Resources/Characters/RustyKnight/preparation.json` records the source SHA256 and mesh counts. No license or attribution information was supplied; no authorship of the original artwork is claimed.

`scripts/prepare-knight.py` reproduces the optimization, rigging and export using Blender. Its three arguments after `--` are source FBX, texture JPEG and output directory. Animation is authored in `KnightView`; this is not motion capture or a fully simulated human musculoskeletal model. Fingers are not individually rigged.

## Movement and combat

Feet alternate planted contact and eased lift/landing. Walking is deliberately slower while sprint/jump reach preserves the existing routes. The latest arm correction constructs the elbow and hand from each shoulder, using actual limb lengths and the character's forward direction. Arms stay in a vertical forward/backward plane instead of reaching toward world-centred wrist targets. Opposite arm phases and approximately 80–96 degree running elbow flexion provide a bent-arm stride. The sword follows its hand during locomotion.

The previous textured zombie parts are restored at the larger body size. Cleaver motion shares its eased angular trajectory with collision; lunges accelerate and decelerate, and feet alternate contacts. Existing pursuit, committed attack preparation, reachable-gap jumps and sanctuary rules remain.

Ground dodge tucks and rolls for 0.44 simulation seconds. When the dodge cooldown permits, it interrupts a sword attack, rest, recovery or stagger immediately. A perfect dodge triggered 15–115 ms into the roll keeps the roll and adds purple glow. Time runs at 45% for its remaining duration. One attack is protected for 120 ms of simulation time; other attacks remain dangerous. The roll lowers the combat hurtbox, not the terrain collision body.

Damage causes 0.5 seconds of recoil/stagger, with a visible torso reaction. Dodge can cancel that reaction. The HUD is one red health bar without numeric labels or enemy health bars.

J chains diagonal, return and turning cuts. W+J starts an overhead, S+J a low sweep, and airborne J an aerial cut. Shared `SwordMotion` definitions govern preparation, active contact, follow-through, blade angle, reach, damage and forward drive.

## References

[Direlight's Grimvalor description](https://direlight.com/grimvalor/) and [developer update](https://direlight.com/grimvalor-update-newgameplus-localizations-closer-look/) informed responsive movement and readable encounters. [Apple's gameplay feature](https://apps.apple.com/au/iphone/story/id1441565024) describes dodge and counterattack chains. [Nekki's controls](https://nekki.helpshift.com/hc/en/13-shadow-fight-2-nintendo-switch-edition/faq/241-what-is-the-control-layout/) and [interview about its animation process](https://www.droidgamers.com/features/droidgamers-interviews-game-developer-nekki-creators-of-shadow-fight-2-vector-and-the-soon-to-be-released-vector-2/) informed directional combinations and deliberate full-body action. These are design references; no assets, animation clips, code or exact timing tables were copied.

## Verification

All 20 C# simulation checks pass, including the full route, cancellation, stagger and sword variants. Editor review checks a complete running arm cycle in four orientations for lateral drift, elbow flexion, opposing phases and hand travel ahead of and behind the shoulder. Camera captures cover both running directions, walking, rolling, stagger, overhead and three map locations.

Unity 6000.3.26f1 built the Windows app successfully. The 20-second native player review completed without logged exceptions at 1366×768 on the NVIDIA GeForce RTX 3050 Laptop GPU: 60.0 fps average after warmup, 33.3 ms worst frame, zero frames above the 1/30-second threshold. Captures confirmed GPU-skinned armor, the single red HUD bar, restored undead textures and the purple ground roll. The review uses its own framebuffer capture and a temporary no-save simulation. Short local measurements do not establish integrated-GPU performance or replace sustained hands-on animation review.
