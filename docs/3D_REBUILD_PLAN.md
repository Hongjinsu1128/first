# ELDORIA — 3D Strategy Rebuild Plan

Status: approved direction; implementation is staged behind a visual prototype gate  
Target product: Windows single-player fantasy grand-strategy game  
Initial engine target: Unity 6 + URP  
Visual target: Korean fantasy manhwa-inspired high fantasy in navigable 3D

## 1. Repository and legacy safeguards

The current repository `Hongjinsu1128/first` contains the web implementation (Vite, TypeScript, React, PixiJS). The original Godot 4 project is preserved separately.

Rules:
- Do not delete, overwrite, or abandon the current web project.
- Do not delete or overwrite the separately preserved Godot project.
- Do not replace the current release or GitHub Pages deployment during prototyping.
- Keep this rebuild on a feature branch until the engine and visual prototype are validated.
- Treat the Unity engine choice as the initial implementation target, not proof that a production Unity migration has already happened.

## 2. Product direction

ELDORIA becomes an original single-player fantasy grand-strategy game. It is not required to imitate one existing title. It may combine:
- long-horizon realm management and economy;
- diplomacy, vassalage, succession/rank progression, and territorial politics;
- strategic armies, campaigns, sieges, and battles;
- exploration and control of a large fantasy world;
- a persistent world simulation with local save files.

The first release is single-player. Multiplayer is explicitly out of scope until separately approved.

## 3. Technical architecture

### Presentation layer (Unity)
- World rendering, camera, terrain, buildings, units, animation, VFX, audio, HUD, menus, and input.
- Visual GameObjects are projections of simulation state; they are never the authoritative source of game rules.
- Use URP, ScriptableObjects for authored content/configuration, and addressable/asset-bundle strategy only when justified by content scale.

### Simulation/domain layer (engine-independent)
- World, tile/region, settlement, faction, ruler, vassal, resource, army, and battle state.
- Deterministic command processing and tick/update rules.
- Combat and economy calculations.
- Save DTOs, versioning, migrations, and deterministic test vectors.
- No UnityEngine references in the pure domain assembly.

### Integration boundary
- Unity sends typed player commands to the simulation layer.
- Simulation returns state changes/events/results.
- Rendering listens to those results and updates visual representations.
- Randomness must use explicit seeded streams; visual effects must never consume simulation random state.
- Balance values remain versioned data/configuration, not hidden constants scattered through MonoBehaviours.

## 4. Existing rules and data preservation

The following are preserved as design/runtime references and must not be silently redesigned during the visual migration:
- CORE SPEC and current canonical rule documents;
- five resource types and food upkeep/economic role;
- canonical unit roster and combat order semantics;
- combat formula baseline and its exact-match test vectors;
- ruler ranks, vassal policies, acceptance and discontent rules;
- deterministic world generation and tile/region identity;
- current save payloads and migration safeguards.

The current project status documents a 60×60 world for new web games and preservation of existing save dimensions. The simulation should support configurable dimensions rather than hardcoding a new map size during the renderer migration. Any change to canonical world dimensions requires a separate design decision.

Before porting a formula, create a language-neutral input/output contract and golden test vectors. Port TypeScript domain behavior to C# only after the contract is captured. Compare outputs exactly where integer/fixed-point behavior is required. Do not use floating-point Unity physics or frame delta as the source of deterministic strategic calculations.

## 5. Phased execution

### Phase 0 — preservation and technical baseline
- Record the web repository commit and current release baseline.
- Identify the separately preserved Godot project location and its contents before making any changes to it.
- Inventory canonical docs, domain modules, save schemas, tests, and art assets.
- Establish a clean Unity project outside the live web runtime.
- No save migration or production cutover.

### Phase 1 — visual vertical slice (first implementation milestone)
Build one self-contained scene:
- One configurable large-continent visual fixture (current Unity prototype default: 60×60);
- rolling terrain, connected hills/mountains, clustered forest, one river, and a coastline or biome transition;
- one village/castle landmark;
- one small army formation with banners;
- elevated camera with pan/zoom/rotation;
- Korean fantasy manhwa-inspired stylized materials, lighting, and atmosphere.

Acceptance criteria are in `ART_DIRECTION_KOREAN_FANTASY_MANHWA.md`. This slice must be reviewed before building the full campaign.

### Phase 2 — world presentation foundation
- Data-driven terrain renderer and biome blending.
- LOD/instancing for forests, structures, and army representations.
- Ownership/border overlays that do not create rigid tile seams.
- Settlement and army selection, hover, and detail panels.
- Performance profiling at target map density.

### Phase 3 — simulation/domain port
- Port pure domain modules behind language-neutral contracts.
- Preserve integer/fixed-point arithmetic and deterministic RNG behavior.
- Port and run combat golden tests, economy tests, diplomacy/vassal tests, and world-generation tests.
- No UI workarounds that bypass domain rules.

### Phase 4 — campaign integration
- Commands, turn/tick flow, AI factions, economy, diplomacy, vassals, military campaigns, sieges, and chronicle.
- Local save/load with versioned schema and non-destructive migration.
- Settings, accessibility, localization, and tutorial.

### Phase 5 — content and release
- Final environment, architecture, unit, animation, VFX, and audio assets.
- Performance, stability, save recovery, and UX QA.
- Windows packaging, installer/build pipeline, and release candidate.
- Retain the old web release and legacy project until the new build passes its release gates.

## 6. Engine validation gate

Unity 6 + URP is the selected first prototype target because the immediate risk is visual quality and the asset/tooling ecosystem is broad. However, the existing separately preserved Godot 4 project is a valuable fallback and must not be discarded.

If the Unity vertical slice fails the visual, iteration, or performance criteria, compare the same fixture in Godot 4 before committing to a full engine migration. Do not migrate the full simulation solely because a new engine was selected for a prototype.

## 7. Immediate next tasks

1. Inspect and inventory the separate Godot 4 project; record exact path, version, project structure, assets, and reusable code.
2. Establish Unity 6 + URP project baseline in a separate directory/repository area without touching the web app.
3. Continue the configurable large-continent world fixture and camera controls; do not impose a 30×30 limit.
4. Produce a playable Windows prototype and capture far/middle/close screenshots.
5. Evaluate against the art-direction checklist and record frame time/memory at representative density.
6. Only after approval, authorize world presentation foundation and domain port.

## 8. Explicitly not authorized by this plan

- Deleting the web project, Godot project, or current saves.
- Replacing the production deployment.
- Changing canonical combat, economy, diplomacy, or rank rules.
- Imposing a fixed campaign map dimension without a separate design decision.
- Claiming a Unity executable or tested build exists before it is actually built and verified.
