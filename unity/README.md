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

- All eight areas: 48 terrain platforms, 63 props, ladders, gates, relics, checkpoint and seal interactions, plus nine undead encounters exported from the original map.
- C# simulation at 120 Hz: acceleration/braking, sprint, variable jump, double jump, air dash, ground dodge, sloped terrain, ladders, drop-through ledges, sword combo, timed resting, enemy melee and arrows, ragdolls and cape constraints.
- A perfect dodge accepts contact 15–115 ms into a roll and protects against that one attack for 120 ms. Separate attacks can still hit.
- Unity sprite/mesh presentation using existing original artwork, terrain textures, articulated body parts, layered mist, flame frames, embers and smoke.
- Leather title and parchment menus. Combat captions and routine loading subtitles are absent.
- Separate local Unity save via PlayerPrefs. Object/checkpoint IDs are retained, but browser localStorage saves are **not automatically imported**.

Controls: A/D or arrows move; Shift sprints; Space jumps; S+Space drops through ledges; W/S climbs; K/L dodges or air-dashes; J swings; E interacts/rests; Q heals; I opens inventory; M opens the region list; G opens graphics; Esc pauses/closes; O toggles sound. Menus accept arrow keys, Tab, Enter and mouse clicks.

## Architecture and remaining work

`Assets/Scripts/Core` has no Unity dependency. World coordinates retain the original pixel scale with positive Y down. Presentation converts 100 pixels to one Unity unit and flips Y. Terrain meshes and custom collision sample the same exported surfaces. PolygonCollider2D components expose terrain shapes for Editor tools, but are triggers: the custom controller, rather than Rigidbody2D, owns movement.

`Assets/Scripts/Presentation` constructs the world at runtime; it is not yet a prefab-based level-authoring workflow. Resources load synchronously on startup. The visuals are a first Unity adaptation, not a claim of parity with the Canvas renderer: foot animation, fire, prop interactions, sound and UI still need in-motion review. Browser fall damage has not yet been ported. Low currently reduces fog, smoke, embers and anti-aliasing, not rendering resolution. Unity download size and sustained laptop frame rate are unmeasured.

Unity 6.3.26f1 imported the project and compiled the runtime and Editor C# assemblies. It produced a Windows player that launches and remains responsive. The visuals, menu and movement still need a hands-on playtest; frame rate is unmeasured. The Gatekeeper encounter and remaining bosses are still future work.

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

The art command needs Pillow and converts the existing runtime artwork into PNGs supported by Unity's native importer. Original generated source images remain in the repository. The export is one-way: edit `src/world.js` and re-export, or deliberately move level authoring into Unity before making independent edits to the generated JSON.

Verified on Windows:

- **9 C# core checks pass**, compiled with the installed .NET Framework compiler: data integrity; walk/sprint/brake/surface contact; jumps/air dash; one-attack perfect dodge; resting/checkpoint save round-trip; sword timing/combo; bounded cape; spawn-to-seal traversal; optional sword/recovery route. Traversal disables enemies to isolate map reachability.
- **55 original browser tests pass**, plus JavaScript syntax checks.
- These checks do not measure GPU performance or verify a Web build.

Unity generated the scene, project settings, package lock and importer metadata on first import; they are included with the project so its Editor configuration is reproducible. Desktop build output stays local under `AshenVigil/Builds/Windows`.
