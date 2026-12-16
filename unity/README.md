# ELDORIA Unity Project

This is the active and only game runtime project. The former browser-game implementation has been removed; game development continues in Unity.

## Editor baseline
- Unity Editor: 6000.6.12f1
- Render pipeline: Universal Render Pipeline 17.5.0
- Timeline: 1.8.12
- Test Framework: 1.4.5
- uGUI: 2.0.0

Open this `unity/` directory as the Unity project root. On the first editor launch, the editor setup script creates the prototype scene, URP assets, and enabled build-scene entry automatically. Wait for asset import and script compilation to finish before pressing Play.

## Project structure
- `Assets/Scripts/`: campaign world, territory, factions, AI, diplomacy, war, army control, recruitment, and settlement UI.
- `Assets/Editor/`: scene setup and editor validation entry points.
- `Assets/Shaders/`: terrain and political territory presentation.
- `Packages/manifest.json`: Unity package dependencies.
- `ProjectSettings/ProjectVersion.txt`: required Unity Editor version.

## Development boundary
- Keep game rules deterministic and independent of frame rate.
- Route player and AI actions through the same validated command path.
- Preserve save integrity, faction hierarchy, territory ownership, and campaign history.
- Do not add a supply/logistics network; food remains an economic resource and troop upkeep.
- Starting faction count is configurable; the illustrative range is 45–54, not a fixed roster.
- A 30×30 visual fixture is not the final campaign map size.
- Use the retained `../public/assets/eldoria/` artwork as a source library only when importing suitable assets into Unity. It is not a runtime dependency.

## First test play
1. Open the `unity/` folder in Unity Editor `6000.6.12f1` and allow package resolution and compilation to finish.
2. If the scene was not generated automatically, use `ELDORIA > Setup World Prototype Scene`.
3. Open `Assets/Scenes/EldoriaWorldPrototype.unity` and press Play.
4. Use WASD/arrow keys to pan, middle mouse drag to pan, right mouse drag to rotate, and the wheel to zoom. Select land/settlements to inspect and use the settlement panel. The left campaign panel contains Overview, Economy, Military, Diplomacy, and Chronicle tabs; its Military tab exposes field-army selection, march/raid/skirmish/assault/vassal-strike orders, recruitment, and frontier expansion. Select the field army by clicking near its banner or using Select Army in the Military tab; click friendly land to march, or declare war and click a bordering enemy tile to begin a siege on arrival. Battle orders are also available with keys 1–4 (raid, skirmish, assault, vassal strike). The right-side Realm Command panel provides quick access to war declarations, peace, vassalage, release/independence, non-aggression and trade treaties, recruitment, settlement founding, frontier claims, and reconstruction of eligible fallen realms. To reconstruct a realm, an eliminated faction must have a connected neutral four-tile enclave with a surviving settlement or family legacy. The top bar includes manual Save, Load, Pause/Resume, and CHECK controls. CHECK opens live campaign integrity diagnostics for hierarchy, AI nation state, territory, diplomacy, wars, and armies. Campaigns also autosave once per in-game day.

## Validation
Use `Eldoria > Validation > Run All Campaign Checks` to run the 12 editor-side campaign validation routines. Each routine is isolated so an exception in one check does not prevent the remaining routines from running. Individual assertions log `PASSED` or `FAILED` entries in the Console; inspect the full Console output, not only the suite completion line.

The suite covers faction hierarchy and succession, vassal golden rules and autonomous vassalage, recruitment, territory generation/ownership/capital integrity, war and diplomacy, AI nation administration, AI diplomacy, campaign army movement/combat/joint strikes/elimination, endgame victory/defeat, and cross-system integrity including HUD hit-testing. Cross-system checks also exercise Unity JSON round-trips for the current version-5 save schema and legacy version-2 migration shape.

Campaign saves now retain a previous known-good `.bak` file before replacing the primary save; loading validates the primary and falls back to the backup or legacy PlayerPrefs data when needed. Unity compilation, package resolution, scene behavior, actual disk backup recovery, camera input, and play-mode tests must still be checked in Unity Editor 6000.6.12f1. A GitHub source review or static syntax check is not a substitute for an Editor compile.
