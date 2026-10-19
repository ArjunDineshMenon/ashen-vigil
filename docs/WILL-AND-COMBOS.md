# Weight, combos and Will

Historical delivery notes. The later [milestone 1 combat upgrade](BOSS-STORY-MILESTONES.md) adds a physical jumping finisher and V-powered attacks; its validation supersedes the counts below.

19 October 2026, Unity/C# app. The supplied armor and original zombie textures are retained.

The knight now finishes the trailing step when stopping and plants both feet beneath the body. Running lean, braking compression, shoulder rotation and hip height blend toward a balanced idle stance. Locomotion arms retain the forward/backward motion from the previous correction. A new player body after respawn clears old stance and trail state.

![Balanced standing pose after sprinting](previews/knight-balanced-stop.png)

## Player moves

Repeated taps buffer one following strike. The family chosen when a chain starts is retained until it finishes; changing W/S mid-chain does not silently change the sequence. Dodge still interrupts immediately when available. The next cut begins from the preceding blade angle, shortening recovery when a follow-up is queued. Rendering and collision use the same angles, reach and attack height.

| Input | Sequence | Target |
| --- | --- | --- |
| J | Cross-cut → return-cut → driving cleave | Body-level ground enemies |
| W + J | Rising guard → sky return → sky piercer | Airborne/jumping enemies |
| S + J | Ankle cut → shin return → reaping sweep | Legs; low crouched stance |
| Airborne J | Aerial cut | One unmodified airborne attack |

## Undead

Hollows and archers are 94 pixels tall, cleavers 102 (previously 82); the knight stays 74. Pursuit speeds are 190, 135 and 140 pixels/second respectively, reduced from 235, 165 and 185. Gap traversal retains its established jump impulse.

Hollows execute jab → backhand → lunge, each dealing 8 base damage. Cleavers execute a downward cleave → heavy sweep, each dealing 25 base damage. Their windups are 1.18 and 0.96 seconds, with 0.95 and 1.10 seconds of recovery. Cleavers commit direction 0.38 seconds before contact. Existing armor mitigation still applies. Archers have a two-shot sequence and a close-range shove. Sequences stop if the player disengages, moves behind, enters a sanctuary, or staggers/kills the attacker. Hips drive forward, the rear leg braces, the front leg steps through and the torso follows the weapon. The hollow backhand changes its leading arm.

## Will and death

An enemy's ragdoll fades over about one second into rising blue motes, then those motes converge on the knight. At 1.25 seconds the kill grants Will once: hollow 12, archer 15, cleaver 25. Will caps at 100, persists in the existing save format and fills the blue bar directly under the red health bar. Both bars omit numeric labels. Will spending and spells are outside this update.

Fatal damage or falling begins a 1.8-second death reveal with a red serif title. Gameplay input is ignored, focus slow motion ends, and then the entire screen remains black for one second. The knight automatically respawns at the most recent resting checkpoint (or initial spawn if none). Health is restored, enemies reset and collected Will is retained. Death timing uses real elapsed time and counts each death once.

![Undead evaporating into Will](previews/undead-will.png)

![Native app death screen](previews/death-screen.png)

## Verification

25 simulation checks cover the existing full map route plus directional chains, continuous blade transitions, aerial/leg-height reach, enemy sequences and base damage, one-time Will rewards/capping/save compatibility, death input lock and checkpoint timing. Editor renders cover running, both stopped directions, sky/low attacks and the map. Stopping checks verify that the running lean returns to neutral in both directions. Native app captures cover the mana bar, perfect roll, death reveal, fully black pause and checkpoint return.

The Windows player built successfully with Unity 6000.3.26f1. Its 20-second no-save scripted review completed without logged exceptions at 1366×768 on the RTX 3050 Laptop GPU: 143.8 average fps after warmup, 21.5 ms worst frame, no frames over 33.3 ms. This short local run includes the death overlay and is not a sustained gameplay benchmark or an integrated-GPU guarantee. Animations remain procedurally authored on the supplied rig; no motion-capture clips or finger rig were added.
