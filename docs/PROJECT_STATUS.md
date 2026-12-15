# ELDORIA — Unity Project Status

> Updated: 2026-12-16  
> Active repository: `Hongjinsu1128/first`  
> Active branch: `feat/fantasy-manhwa-3d-foundation`

## 1. Active project

- Unity is the only active game runtime.
- Unity Editor: `6000.6.12f1`; URP: `17.5.0`.
- The former browser runtime (React/TypeScript/PixiJS/Vite), its browser tests, npm build configuration, and web deployment workflows have been removed.
- Game design documents and source artwork remain available for reference and selective import into Unity.
- No claim is made that Unity currently compiles or passes play-mode tests; those checks require the Unity Editor.

## 2. Unity implementation

The Unity project currently contains campaign systems for:
- Procedural world and territory ownership.
- Factions, ruler hierarchy, vassals, diplomacy, and wars.
- AI nation simulation and campaign armies.
- Player army movement, recruitment, combat orders, and garrison encounters.
- Settlement facilities, defenses, economy, campaign chronicle, save/load, and endgame.
- Editor validation scripts for territory, diplomacy, recruitment, wars, hierarchy, AI, and campaign behavior.

Core gameplay is implemented in C# under `unity/Assets/Scripts/`; editor setup and validation entry points are under `unity/Assets/Editor/`.

## 3. Current development focus — Stage 2: player command integration

Work is in progress to connect army movement, recruitment, construction, diplomacy, and war to the live campaign flow.

Recent source changes:
- Friendly-tile army march command and Military UI.
- Recruitment joins the current field army without teleporting it or cancelling existing orders.
- Settlement HUD clicks are excluded from map command input, including the top resource bar.
- Direct garrison engagement now checks war status, enemy frontier adjacency, and army proximity.
- Army movement and settlement upgrades are blocked after campaign end.

These are source-level changes. They have not yet been confirmed by a Unity Editor compile or end-to-end play test. Do not mark Stage 2 complete until player/AI command parity, costs, territory restrictions, combat resolution, and save/load interactions are validated.

## 4. Non-negotiable game rules

- No supply/logistics network. Food is an economic resource and troop upkeep.
- Starting faction count is configurable; 45–54 is the valid target range, not a fixed number.
- The initial 30×30 map is not the final campaign map size.
- Starting kits are equivalent; starting positions and commander traits may differ.
- Player and AI must use the same validated command path.
- Same seed plus same command sequence must produce the same simulation result.
- Preserve territory integrity, vassal succession, war resolution, and save migrations.
- Retained art in `public/assets/eldoria/` is a source library; import only assets actually needed by Unity.

## 5. Canonical design references

See `docs/README.md` for the document authority map.

- `docs/eldoria_setting_v04.md`: world setting and lore.
- `docs/eldoria_core_spec_v1.md`: core game specification.
- `docs/UNIFIED_COMBAT_RULEBOOK_DRAFT.md`: combat laws and command semantics.
- `docs/COMBAT_C1_FORMULA_TEST_DRAFT.md`: combat formula and validation baseline.
- `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md`: combat source audit and migration design.
- `docs/ART_DIRECTION_KOREAN_FANTASY_MANHWA.md`: visual direction.
- `docs/ART_ASSET_GUIDE.md`: art asset guidance.

Documents under `docs/archive/` are historical references, not current implementation instructions.
