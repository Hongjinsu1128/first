# ELDORIA 3D Prototype — Implementation Progress

Updated: 2026-12-14  
Branch: `feat/fantasy-manhwa-3d-foundation`  
Tracking PR: #88 (draft)

## Implemented in the repository

- Unity 6000.0.38f1 project baseline and URP 17.0.3 package manifest.
- One-click editor command: **ELDORIA → Setup World Prototype Scene**.
- Editor setup creates/assigns a URP asset, generates a scene, and adds it to build scenes.
- Runtime-generated 30×30 visual fixture:
  - height-varied continuous mesh with a stylized vertex-color lighting shader;
  - irregular coastal falloff and surrounding sea;
  - winding river overlay;
  - clustered forest props;
  - hilltop keep and small army formation.
- Strategy camera: keyboard pan, middle-mouse drag pan, right-mouse rotation, wheel zoom.
- Shared prop materials to avoid creating a separate material for every tree component.
- Visual iteration 2: 3× terrain mesh subdivision per fixture cell; stronger procedural ridge/mountain variation; larger sea framing; varied multi-layer forest canopies; fortified keep silhouette.
- Visual iteration 3 (source committed, Unity validation pending): 5× terrain subdivision; stronger broad landform and ridge relief; elevation/slope-aware vertex palette; corrected stylized diffuse lighting; deterministic grove-based forest placement.
- Visual iteration 4 (source committed, Unity validation pending): replaced square-edge coast falloff with an irregular elliptical island mask; added sandy shoreline vertex-color transition; strengthened warped ridge formation; replaced the flat LineRenderer river with a terrain-conforming ribbon mesh.
- Visual iteration 5 (source committed, Unity validation pending): shifted the fixture toward a single continental landmass composition; introduced a long diagonal continental mountain spine with parallel foothill ridges; broadened low-frequency landforms and added moisture-driven grassland color variation. The fixture remains 30×30 for visual testing; canonical CORE SPEC dimensions/regions are unchanged.
- Visual iteration 6 (source committed, Unity validation pending): added smoothly blended cosmetic palette variation across the canonical 3×3 region layout; added high-altitude snow caps and three low-cost forest silhouettes (broadleaf, conifer, rounded canopy). These are presentation-only and do not modify the CORE SPEC combat terrain enum or simulation rules.
- Visual iteration 7 (source committed, Unity validation pending): added two irregular, terrain-conforming lake surfaces as supplementary inland water landmarks. They are visual fixtures only; hydrology simulation, navigability, and gameplay effects are not implied.
- Visual iteration 8 (source committed, Unity validation pending): added three curved, terrain-following dirt roads linking the hilltop keep with three hamlet landmarks, plus small clusters of timber-and-thatch cottages. These roads and settlements are decorative map readability elements; they do not alter movement, ownership, economy, or campaign simulation.
- Visual iteration 9 (source committed, Unity validation pending): added two curved tributaries connecting the inland lake landmarks toward the main river, creating a more coherent visible watershed. Water remains a visual fixture; no hydrology, navigation, or gameplay rules are introduced.
- Visual iteration 10 (source committed, Unity validation pending): added a stone-and-timber bridge across the main river, with parapets, posts, and piers. It is a visual crossing landmark only; no pathfinding, movement cost, or ownership logic is connected.
- Visual iteration 11 (source committed, Unity validation pending): expanded the presentation fixture from 30×30 to 60×60 without changing canonical campaign dimensions; increased woodland density and corrected grove distribution; added a more irregular continental coastline, climate-driven southeast dryland tint, two regional borough landmarks, a southern market settlement, and additional trade roads. Strategy camera now supports a much wider far-zoom range. This is still a single visual fixture, not a claim that campaign world generation is complete.
- Visual iteration 12 (source committed, Unity validation pending): added nine jagged rock summits with selective snow crowns along the continental mountain spine, highland boulder fields, region-biased forest silhouettes (northern conifers and southeast drought-tolerant crowns), two terrain-conforming cultivated field plots, crop furrows, and a southern windmill landmark; corrected mountain mesh face winding; and quantized forest canopy colors to improve shared-material reuse and GPU-instancing opportunities. These are visual-only props and do not alter terrain simulation, economy, ownership, or movement.
- Visual iteration 13 (source committed, Unity validation pending): added a western coastal harbor district with quay, three timber piers, mooring posts, storehouse, beacon tower, and a merchant cog; connected the port visually to the western borough. Added a stone curtain wall and gatehouse to the western borough and a distinct timber palisade to the northern borough. These are visual-only landmarks, not navigable ports, trade simulation, siege rules, or ownership boundaries.
- Terrain generation foundation 14 (source committed, Unity validation pending): replaced angular coastline scalloping with low-frequency domain-warped continental shelf geometry; replaced the previous loosely layered height noise with a broad continental uplift, coherent orogenic mountain belt, foothill decay, rolling plateau relief, and gradual coastal plain; added a prevailing-wind orographic moisture approximation with windward rainfall and leeward rain shadow; terrain biome color now samples this moisture field. Disabled standalone mountain-peak and boulder overlays so mountain forms must emerge from the terrain heightfield itself. This is a deterministic stylized geomorphology approximation, not a plate-tectonics or erosion simulation. Rivers, lakes, roads, settlements, and harbor coordinates are still partly hand-authored and are explicitly the next systems to make terrain-dependent.
- Hydrology/landmark integration 16 (source committed, Unity validation pending): the bridge now selects its crossing point and orientation from the generated main-river path. This removes the prior independent guessed river curve from bridge placement, so the bridge follows the actual drainage trace. It remains a visual crossing only; road routing, bank clearance, and traversability are not yet gameplay-connected.
- Hydrology foundation 15 (source committed, Unity validation pending): replaced the hand-authored sinusoidal main river with a deterministic 8-neighbour downhill trace from the highest inland sampled point toward the coast; river ribbon geometry now follows that sampled path and terrain elevation. Disabled fixed-coordinate lake placement and hand-drawn Bézier tributaries rather than presenting them as physically grounded. This is an initial steepest-descent drainage approximation; it does not yet perform depression filling, flow accumulation, watershed partitioning, lake basin detection, or erosion. Existing roads, settlements, and harbor still require terrain-aware routing and siting.

- Combat encounter foundation 19 (source committed, Unity validation pending): added a visible hostile border garrison with a selectable hit area, three player commands (1 raid, 2 skirmish, 3 full assault), persistent attacker/defender force counts, wall/building damage state, loyalty, and assault capture checks. The C# prototype resolver ports the CORE SPEC v1.0 counter-weighted attack/defense and command casualty/siege/loyalty ratios for the default plains case. Repeated assaults can continue loyalty pressure after the garrison is eliminated, matching the separation between defeating defenders and reaching the capture threshold. This is a first encounter loop, not yet the complete combat engine: terrain-specific combat modifiers, reinforcement aggregation, vassal dispatch, raid loot/return, battle animation, and campaign persistence remain unimplemented.

- Field movement foundation 18 (source committed, Unity validation pending): replaced direct point-to-point army movement with a terrain-sampled A* route. The route grid samples the actual terrain collider, rejects water/steep cells, prevents diagonal corner-cutting through blocked cells, and weights elevation changes so units prefer gentler ground. The army follows the resulting waypoint chain and turns toward travel direction. This remains prototype-only movement; it does not yet include campaign movement points, unit formations, roads/bridges as traversal modifiers, enemy collision, or multiplayer synchronization.

- First playable interaction 17 (source committed, Unity validation pending): added a single-player field-command layer to the prototype army. The player can select the army with a left-click and issue a move order by left-clicking the terrain; the formation moves across the terrain heightfield and rejects clicks on water/other props. A compact in-game instruction/status panel is included. This is a first interaction test, not yet the campaign unit/order/combat/economy implementation, and movement now uses a coarse terrain-grid A* prototype; it still lacks campaign movement points, road/bridge traversal modifiers, dynamic unit collision, and combat integration.

## Latest iteration — first combat encounter 19 awaiting Unity confirmation

Foundation 15–17 require rerunning **ELDORIA → Setup World Prototype Scene** once to regenerate terrain, river, bridge, and army interaction, then pressing Play. Select the army with a left-click, then left-click land to issue a move order; use WASD/arrows, middle-drag, right-drag, and wheel for camera control. Confirm the bridge is centered on the generated river and oriented across its local direction. Inspect whether the river starts inland, descends continuously, reaches the coast, and stays visually close to the terrain surface. Fixed lakes and decorative tributaries are intentionally absent until a basin and drainage accumulation solver is implemented. Existing roads, harbor, and settlements are not yet routed/sited by terrain suitability. This remains a deterministic stylized approximation: no true plate simulation, hydraulic erosion, sediment transport, or full campaign continent generator has been implemented.

The terrain/prop changes above are source-committed but have not yet been re-imported and rendered in the user's Unity 6000.6.12f1 editor. Foundation 14 should be checked for a connected coast-bounded landmass, broad coastal plains, coherent mountain/foothill transition, and a visible windward/leeward moisture gradient. Iteration 5 should be checked for one connected coast-bounded landmass and a readable mountain chain at far zoom. Iteration 6 should be checked for subtle region-to-region palette differences, snow on the highest peaks only, and visibly varied forest silhouettes. Iteration 7 should be checked for the two inland lake surfaces sitting cleanly on the terrain without z-fighting or floating. Iteration 8 should be checked for road continuity, terrain conformity, and cottage visibility. Iteration 9 should be checked for clean tributary joins and water-surface visibility. Iteration 10 should be checked for bridge alignment, river clearance, and visible parapets. Iteration 11 should be checked for far-zoom framing, acceptable frame time with 720 trees, settlement separation, and legible biome transitions. Iteration 12 should be checked for mountain silhouette overlap, snow-cap visibility, boulder clipping, field conformity, and windmill readability. Iteration 13 should be checked for port placement relative to the coast, dock/ship waterline, borough wall openings, and performance impact from additional props. Existing fixed river/lake/road/settlement placements are not yet physically routed against Foundation 14 terrain. Confirm C# compilation, regenerate the scene if needed, then inspect far/middle/close zoom. The extra terrain vertices and additional forest meshes may affect performance; measure before increasing density.

## Not yet verified

The repository connector can commit source files but does not run the Unity Editor. Therefore:
- C# compilation is not yet verified in Unity.
- URP asset creation and scene generation are not yet editor-tested.
- Rendering, input behavior, frame time, and memory use are not yet measured.
- No Windows executable has been built.

## Required first machine-side validation

1. Open `unity/` with Unity 6000.0.38f1.
2. Wait for URP 17.0.3 package resolution and check Console for compile/package errors.
3. Run **ELDORIA → Setup World Prototype Scene** (recreates the scene; unsaved scene edits will be lost).
4. Press Play and inspect coastline, terrain shading, forest placement, keep, army, and camera controls.
5. Record screenshots at far, middle, and close zoom.
6. Profile frame time and memory; adjust tree density/instancing/LOD before expanding the fixture.

## Scope guard

This is presentation-only blockout work. It does not change campaign map size, deterministic simulation, CORE SPEC, combat/economy/diplomacy rules, existing saves, the web release, or the separately preserved Godot project.
