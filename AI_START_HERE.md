# ELDORIA — Unity Development Start Here

## Active project
- Repository: `Hongjinsu1128/first`
- Active game project: `unity/`
- Unity Editor: `6000.6.12f1`
- Render pipeline: URP `17.5.0`
- Active branch: `feat/fantasy-manhwa-3d-foundation`

The former browser game implementation has been removed. Do not recreate a web runtime or add React, Vite, PixiJS, browser storage, or web deployment workflows unless the user explicitly changes direction. The retained `public/assets/eldoria/` artwork is a source library for possible Unity imports, not a web app.

## Read first
1. `unity/README.md` — Unity setup and project boundary.
2. `docs/PROJECT_STATUS.md` — current Unity implementation status.
3. `docs/README.md` — game rules, setting, and design references.
4. Read only the canonical design document relevant to the task.

## Development rules
- Unity is the only active runtime. Keep gameplay rules and state in the Unity C# domain/simulation code; use MonoBehaviours for Unity integration and presentation where appropriate.
- Preserve deterministic seed behavior, save compatibility/migrations, faction hierarchy, diplomacy, war, territory, economy, and AI behavior.
- Player and AI actions must use the same validated command path. Never let AI mutate campaign state through privileged shortcuts.
- Do not add a supply/logistics network. Food is an economic resource and troop upkeep.
- Starting faction count is configurable (45–54 valid); do not hard-code the illustrative count.
- The 30×30 visual fixture is not the final campaign map size.
- Do not delete retained design documents or art assets simply because the old web runtime was removed.
- Fetch the latest file and SHA before editing GitHub; write against that SHA and fetch again to verify.
- Do not claim Unity compilation, play-mode tests, or visual acceptance unless actually run in the Unity Editor.

## Current focus
Continue Stage 2 player command integration: army movement, recruitment, construction, diplomacy, war, border engagement, and campaign-end restrictions. Existing UI methods are not proof of end-to-end correctness; add validation and verify behavior before calling the stage complete.
