# ELDORIA Unity Project

This is the active and only game runtime project. The former browser-game implementation has been removed; game development continues in Unity.

## Editor baseline
- Unity Editor: 6000.6.12f1
- Render pipeline: Universal Render Pipeline 17.5.0
- Timeline: 1.8.12
- Test Framework: 1.4.5
- uGUI: 2.0.0

Open this `unity/` directory as the Unity project root.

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

## Validation
Unity compilation, package resolution, scene behavior, and play-mode tests must be checked in Unity Editor 6000.6.12f1. A GitHub source review or static syntax check is not a substitute for an Editor compile.
