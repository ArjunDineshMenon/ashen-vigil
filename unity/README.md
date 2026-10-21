# Ashen Vigil — Unity / C# migration

This is the first source port into Unity, alongside the working Canvas browser prototype. The project includes a Windows desktop build command. Each executable is generated on the user's machine from its installed Unity Editor.

## Open the project

1. In Unity Hub, install **Unity 6.3 LTS** with **Windows Build Support (Mono)** for the desktop app. Add **WebGL Build Support** only if you also want a browser build. Hub and the Editor are separate installations.
2. In Hub, select **Projects → Add → Add project from disk** and select `unity/AshenVigil`. Do not create a new template project over this directory.
3. Open it with the installed Editor and let the first asset import finish.
4. Select **Ashen Vigil → Open Graveyard** from the Editor's top menu. First import creates `Assets/Scenes/ForsakenGraveyard.unity` and adds it to build settings. Open this scene before playing; the runtime creates its camera and game objects.
5. Press **Play**, then **Enter** in the Game view to leave the title screen. Click the Game view if keyboard input is going to another Editor panel.

If Unity asks about input handling, this port uses the built-in **Input Manager (Old)**. It uses the built-in render pipeline and its own textured sprite shader, without URP or third-party packages.

## Included source

- All eight areas: 48 terrain platforms, 63 props, ladders, gates, relics, checkpoint and seal interactions, plus **22 undead encounters**. Unity encounter placement and move tuning live in `combat-tuning.json` and survive regeneration.
- C# simulation at 120 Hz: acceleration/braking, sprint, variable jump, double jump, air dash, ground dodge, sloped terrain, ladders, drop-through ledges, sword combo, timed resting, enemy melee and arrows, ragdolls and cape constraints.
- A perfect dodge accepts contact 15–115 ms into a roll and protects against that one attack for 120 ms of simulation time. It keeps the ground roll, adds a violet rim/aura and slows the remaining roll to 45% speed. Separate attacks can still hit; damage, respawning or the roll ending clears focus.
- The supplied rusty armor is now a textured, skinned 3D knight with a 16-bone rig, planted-foot IK and simulated cape. Running arms swing forward/backward relative to each shoulder, with bent elbows. Zombies use the earlier textured undead artwork with larger articulated bodies and eased attacks. See [armor and combat notes](../docs/RUSTY-KNIGHT-COMBAT.md).
- Dodge immediately cancels attacks, resting, recovery or damage stagger when available. Damage visibly recoils and staggers for 0.5 seconds. J, W+J and S+J each have a distinct three-hit chain for body-level, aerial and leg-height targets. Chained cuts inherit the previous blade angle. The regular chain braces both feet, turns the hips/shoulders through two two-handed cuts, then physically jumps into a downward cleave and landing.
- Stopping blends the feet into a balanced stance and settles body lean. Zombies stand taller (94 pixels; cleavers 102), pursue more slowly and use full-body attack preparation and follow-through. Hollows chain jab/backhand/lunge for 8 base damage each; cleavers chain two slow, telegraphed heavy cuts for 25 base damage each.
- Defeated undead fade into blue motes that converge on the knight. Will fills a blue mana bar below the red health bar (both without numbers), caps at 100 and persists in saves and through death. Current rewards are 12 for a hollow, 15 for an archer and 25 for a cleaver; V spends 50 Will to prime one blue-glowing attack for exactly 4× its normal damage. Taking damage or dying clears an unused charge.
- Death locks gameplay input, shows a fading red death title over the fallen knight for 1.8 seconds, then a one-second fully black screen before automatic checkpoint respawn. Enemies reset on respawn; collected Will is retained.
- Larger collision bodies (knight 32×74, enemies 38×94 or 38×102) and a closer camera make actors and scenery easier to see. The camera eases outward during fast traversal and jumps.
- Zombies run, remember the player's last position briefly, traverse reachable ledges and stop at dangerous drops. Attack tracking locks before contact; armored cleavers resist stagger late in their windup. Nearby attack limits and sanctuary boundaries keep encounters manageable.
- Inscriptions open a non-pausing parchment overlay; E or Esc folds it. Small terrain joins no longer catch grounded movement. Loot and pause screens still deliberately pause play.
- Existing original environment artwork, terrain textures, layered mist, flame frames, embers and smoke.
- Leather title and parchment menus. Combat captions and routine loading subtitles are absent.
- Separate local Unity save via PlayerPrefs. Object/checkpoint IDs are retained, but browser localStorage saves are **not automatically imported**.

Controls: A/D or arrows move; Shift sprints; Space jumps; S+Space drops through ledges; W/S climbs; K/L rolls or air-dashes; tap J repeatedly for ground combos; hold W while tapping J for sky combos; hold S while tapping J for low combos; airborne unmodified J performs an aerial cut; V primes a special attack (50 Will); E interacts/rests; Q heals; I opens inventory; M opens the region list; G opens graphics; Esc pauses/closes; O toggles sound. Enter skips story cutscenes after their initial half-second. Menus accept arrow keys, Tab, Enter and mouse clicks.

Choose **Continue your pilgrimage** for the connected campaign. Follow the graveyard through the ossuary and Last Vigil, then head east through the great hall. The outer gate opens on approach; rest at the threshold flame and cross the inner arch to begin the boss encounter. This preserves the same character, inventory, Will and campaign save throughout.

The separate **Practice encounters** menu offers **Challenge the Gatekeeper · practice, no save** and **Explore the Furnace · practice, no save**. These optional shortcuts start with equipment and supplies without modifying the pilgrimage save. See the [encounter guide and validation](../docs/GATEKEEPER-ENRAGED.md) for all five attacks and reset behavior.

## Architecture and remaining work

`Assets/Scripts/Core` has no Unity dependency. World coordinates retain the original pixel scale with positive Y down. Presentation converts 100 pixels to one Unity unit and flips Y. Terrain meshes and custom collision sample the same exported surfaces. PolygonCollider2D components expose terrain shapes for Editor tools, but are triggers: the custom controller, rather than Rigidbody2D, owns movement.

`Assets/Scripts/Presentation` constructs the world at runtime; it is not yet a prefab-based level-authoring workflow. `KnightView` drives the imported armor's bones, foot/hand IK, cape and combat glow. `ActorView` articulates the original zombie textures. `SwordMotion` shares timing, blade angles and reach between presentation and collision. Resources load synchronously on startup. Browser fall damage has not yet been ported. Low currently reduces fog, smoke, embers and anti-aliasing, not rendering resolution. The Gatekeeper has two playable phases beyond the seal, a skippable mana-gathering transformation, randomized spells, jumps, proximity repulse and explosive dissolution. Its chamber is added by a Unity-only runtime map extension. Press Enter to skip the transformation after its first half-second. The first boss defeat now triggers the exile cinematic and wizard covenant. The Furnace Cloister adds ten stronger undead, lava crossings, three flames, better loot and a return shortcut. Both new regions are runtime world extensions. See [exile and the furnace](../docs/EXILE-AND-FURNACE.md).

Unity 6.3.26f1 compiled the runtime and Editor assemblies and built the Windows player. Native camera renders cover spawn, watchman, grounds, perfect dodge and sampled run/jump/swing/dodge poses. These checks complement hands-on playtesting; they do not establish final animation quality or performance across all hardware.

## Browser build

Once the scene runs successfully, select **Ashen Vigil → Build Browser Game**. If the project switches to the Web target, wait for importing/compiling to finish and select that command again. WebGL Build Support must be installed through Hub for this Editor version.

The initial build uses uncompressed output in `AshenVigil/Builds/Web`. From the repository root:

```sh
node scripts/serve-unity.mjs
```

Then open `http://127.0.0.1:4174/`. The original JavaScript prototype uses port 4173. The Unity server intentionally refuses to start until a Unity build exists. Builds, Library and other generated caches are ignored by Git.

## Windows app

Open the graveyard scene, then select **Ashen Vigil → Build Windows App**. If Unity first switches the active platform to Windows 64-bit, wait for it to finish and run the menu command again. The build appears at `AshenVigil/Builds/Windows/AshenVigil.exe`; keep the surrounding `AshenVigil_Data` folder beside the executable when moving or sharing the app. Double-click the executable to play. This creates a portable Windows app folder, not an installer. Install **Windows Build Support (Mono)** for the Editor in Hub if Unity reports that the module is missing.

## Regenerating inputs and checking code

From the repository root:

```sh
node scripts/export-unity.mjs
python scripts/package-unity-art.py
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/test-unity-core.ps1
npm test
npm run check
```

The art command needs Pillow and converts the existing runtime artwork into PNGs supported by Unity's native importer. Original generated source images remain in the repository. The export is one-way: edit `src/world.js` and `unity/combat-tuning.json`, then re-export. Do not hand-edit the generated JSON.

Verified on Windows:

- **51 C# core checks pass**, compiled with the installed .NET Framework compiler: data integrity; movement; jumps/air dash; one-attack perfect dodge; resting/save round-trip; sword combo; cape; full route; optional route; terrain joins; non-blocking inscriptions; real-time focus expiry; running/memory/sanctuaries; attack commitment; reachable and unreachable enemy gaps; dodge cancellation; half-second stagger; rolling hurtbox; directional attacks; all three combo chains and continuous blade transitions; aerial versus leg-height targeting; enemy sequence/damage tuning; one-time Will rewards and save loading; timed death, input lock and checkpoint respawn; physical finisher launch/landing and dodge cancellation; empowerment cost/lifetime; exact 4× damage and per-strike hit limits across every move; 15 Gatekeeper checks covering access/lock, spell phases/commitment, hazard damage, sweep dodges, ritual pull/burst, real blade contacts, victory, death/reload behavior, randomized decks, ballistic jumps, repulse displacement, large meteors and transformation lock/skip/reset/damage. Seven further checks cover exile/skip/reload, one-time wizard upgrades and mitigation, victory access, full furnace traversal and optional loot, lava recovery/death, stronger undead and region save/return behavior. Traversal disables enemies to isolate map reachability.
- The previous browser milestone passed **55 original browser tests** and JavaScript syntax checks. This Unity-only character change does not change browser gameplay.
- These checks do not measure GPU performance or verify a Web build.

Unity generated the scene, project settings, package lock and importer metadata on first import; they are included with the project so its Editor configuration is reproducible. Desktop build output stays local under `AshenVigil/Builds/Windows`.

For repeatable native rendering, use an isolated copy of the project with the Editor's `-executeMethod AshenVigil.Unity.Editor.CharacterReview.Capture -vigilCapture <absolute-output-folder>` arguments. Do not use a project already open in another Editor. Windows builds accept `-executeMethod AshenVigil.Unity.Editor.GraveyardProject.BuildWindows -vigilOutput <absolute-exe-path>`.

The built player accepts `-vigil-review -screen-fullscreen 0 -screen-width 1366 -screen-height 768 -logFile <absolute-log-path>`. This runs a 20-second scripted movement/combat check, reports frame timing after three seconds of warmup, and exits. It neither reads nor writes the player's save. This is a short smoke test, not a sustained GPU benchmark.

The native player also accepts "-vigil-boss-review" for an isolated five-spell and sword-victory review. This mode enables player immunity to capture all effects; it never reads/writes the campaign save. Add "-vigil-capture <folder>" for screenshots or "-vigil-layout-review" for a short layout check. Performance without screenshot capture should be measured separately.
