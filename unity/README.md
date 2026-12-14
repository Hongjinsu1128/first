# ELDORIA Unity Prototype Workspace

This is an isolated Unity 6 + URP visual prototype. It does not replace the active web game or the separately preserved Godot project.

## Editor baseline
- Unity Editor: 6000.0.38f1
- Render pipeline: Universal Render Pipeline 17.0.3
- Open this `unity/` directory as the Unity project root.

## Create and play the scene
1. Open the project in Unity Hub using Unity 6000.0.38f1.
2. Wait for Package Manager to resolve URP.
3. From the Unity menu choose **ELDORIA → Setup World Prototype Scene**.
4. Open `Assets/Scenes/EldoriaWorldPrototype.unity` if it is not already open.
5. Press Play.

Controls:
- WASD / arrow keys: pan.
- Middle mouse drag: pan.
- Right mouse drag: rotate.
- Mouse wheel: zoom.

The scene generates a 30×30 visual fixture at runtime: rolling terrain, a winding river, clustered forests, a hilltop keep, and a small army formation. The fixture size is only for visual validation; it does not change campaign map dimensions or CORE SPEC rules.

## Current blockout limitations
- Procedural primitive meshes are placeholders, not final art assets.
- The river is a presentation overlay; it does not carve terrain or define simulation hydrology.
- Unit figures are scale/readability stand-ins, not final character models.
- Terrain vertex colors, materials, and lighting are an initial visual baseline requiring in-Editor verification.
- No campaign, save system, combat runtime, or release build is included.
- Performance, compilation, and visual acceptance must be verified in Unity Editor on the target machine.

## Architecture boundary
All code here is presentation-only. Do not put combat, economy, diplomacy, vassal, territory, RNG, or save rules into MonoBehaviours. Those belong in the engine-independent simulation/domain layer after visual acceptance.
