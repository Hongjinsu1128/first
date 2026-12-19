## 2026-12-20 — Repair campaign validation regressions across AI, territory, and war

- AI campaign initialization now leaves starting troops in capital settlement garrisons only; the abstract nation force ledger starts empty. Later troops recruited as a mobile field army remain a separate force and pay their own hourly upkeep in addition to settlement garrisons.
- Closed-frontier AI development now protects an affordable settlement project from the generic economic-stability override. Settlement-region selection uses the realm-wide land threshold already enforced by the AI planner instead of incorrectly requiring the threshold to be met again inside one strategic region.
- A defeated AI with no mobile force may prioritize an affordable first recruitment company during an active war, allowing its existing campaign-army record to be reused for recovery.
- Corrected the capital-succession validation fixture so its connector geometry follows the same first attack-front direction, and isolated the autonomous realm-peace scenario from a previous treaty that consumed its only eligible border tile.
- Settlement production validation now derives facility output expectations from the active campaign balance rather than hard-coded yield multipliers.
- AI nation state no longer has implicit 8-spearman/4-archer defaults, preventing newly initialized realms from silently recreating a duplicate field army.
- A defeated AI now prioritizes its first affordable spear company before optional doctrine or static garrison spending during wartime.
- AI food accounting validation now checks production minus actual settlement-garrison upkeep, rather than assuming every starting army has a legacy field-force upkeep charge.
- Campaign army battle validation now allows the army to march from its capital over multiple campaign hours before requiring the first successful frontier engagement.
- Changes are committed to the feature branch. Static source review only; Unity compilation and the full Editor validation suite must still be run in Unity.

## 2026-12-19 — Preserve exact army route endpoints during repeated restoration

- Route reconstruction previously accepted a nearby navigation-grid waypoint as the saved destination when it fell within the endpoint tolerance. This subtly shifted X/Z on save and made repeated in-flight frontier-attack restoration fail despite a reachable route.
- The rebuilt route now always ends at the exact saved X/Z and recomputes only Y from the terrain surface plus the established ground clearance. Nearby grid endpoints are replaced; distant endpoints receive an exact final segment.
- The existing repeated save/load regression already checks exact destination X/Z, retained attack target, and stable Y. Static source checks only; Unity Campaign Army Checks remain pending.

## 2026-12-19 — Synchronize AI progress before campaign save snapshots

- AI hourly decisions can change settlement counts and prestige after the initial territory-to-hierarchy reconciliation. A settlement founded during that same hour therefore left the AI ledger newer than the canonical faction ruler profile, causing strict hierarchy restoration to reject the complete campaign save.
- The AI hour now commits its final settlement, region, prestige, and heirloom progress back through `SetFactionProgress` before returning results. This preserves the existing rank/profile invariants rather than weakening save validation.
- Campaign Flow Checks now report every hierarchy integrity issue and assert that the AI hour leaves the canonical political roster save-ready.
- `PrototypeGameSession.RefreshRuntimeReferences` now re-resolves the GameObject's single canonical screen router instead of retaining a stale cached reference.
- Static source checks only; Unity compilation and Campaign Flow / Screen Router / All Campaign Checks remain to be run in Unity 6000.6.12f1.

## 2026-12-18 — Move live player resource stocks into the shared session

- `PrototypePlayerEconomyState` now owns the five live whole-resource balances (wood, stone, iron, food, gold), alongside the previously migrated fractional production/upkeep carry.
- `WorldPrototypeBootstrap` keeps the established lowercase accessors for existing campaign code, but they now proxy the session-owned balances. The old serialized scene field names are preserved with `FormerlySerializedAs` on private serialized migration fields; initial values are copied into the session exactly once.
- Save payload field names, resource costs, production, upkeep, treasury transfer, recruitment, construction, and HUD call sites are unchanged. Added regression coverage for five-stock initialization, one-time initialization, and live mutation. Static checks only; Unity serialization migration, compilation, and All Campaign Check must be confirmed in Unity.

## 2026-12-18 — Move transient player-economy carry into the shared session

- Added session-owned `PrototypePlayerEconomyState` for five fractional production remainders, fractional food-upkeep carry, and the current hourly player food-upkeep rate.
- `WorldPrototypeBootstrap` now accesses those values through the session. Whole resource stocks remain in their existing public fields to preserve Unity serialization and current callers; save data keeps the same fields and restore/validation paths.
- New campaign and save-load reset the session economy carry as before. Hourly production, rounding, upkeep, resource balances, and save schema are unchanged. Added regression coverage for all carry values and reset behavior. Static checks only; Unity compilation and All Campaign Check remain pending.

## 2026-12-18 — Move fixed-hour campaign clock state into the shared session

- Moved the live elapsed-time accumulator from WorldPrototypeBootstrap into PrototypeGameSession. The session now owns the accumulator and exposes the single fixed-hour consumption/reset boundary used by the campaign loop.
- New campaign generation and save restoration both reset the session clock through that boundary. The bounded eight-hour-per-frame catch-up, invalid-time handling, campaign tick order, playback speed, and save format are unchanged; the accumulator remains transient and is not serialized.
- Extended screen/session validation to cover partial-hour retention, exact one-hour consumption, and reset behavior. Static source checks only; Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Introduce shared campaign session boundary

- Added `PrototypeGameSession` as the shared runtime entry point for campaign screens. It exposes the current world bootstrap, screen router, player army reference, campaign-running state, and current campaign turn.
- Moved selected-tile coordinates and summary into a session-owned `PrototypeCampaignSelectionState`. Existing bootstrap APIs continue to read/write through compatibility properties, preserving current callers and avoiding save-schema changes.
- Domestic HUD and world-map army controls now resolve screen navigation through the shared session. The session is created before campaign generation and save restoration.
- This is a staged ownership migration: existing world, hierarchy, AI, war, diplomacy, army simulation authorities remain in their current rule-owning components. No AI policy, combat, diplomacy, save format, or campaign tick rules changed.
- Extended screen routing validation for shared selection persistence and common router identity. Unity compilation and Editor validation have not yet been run; run All Campaign Check in Unity 6000.6.12f1.

## 2026-12-18 — Split domestic and world-map presentation

- Added a runtime screen router with Domestic as the default screen and an explicit World Map destination. The shared top bar keeps save/load, campaign speed, pause, diagnostics, chronicle, and new-campaign controls available while switching screens.
- Domestic presentation now owns the settlement management and campaign administration panels. World Map presentation shows selected-tile and field-army guidance; map click-to-select and army orders are routed only while World Map is active.
- Strategy camera keyboard/mouse navigation is active only on World Map. The bootstrap, campaign clock, AI simulation, army movement, territory data, colliders, and save data remain active and unchanged across screen switches. Existing selected territory remains in the bootstrap, so selection is preserved.
- This is the first UI-routing stage, not the completed visual hierarchy split: map renderers and physics objects remain in the existing generated-world hierarchy until they can be separated without breaking pathfinding, combat targeting, or generated-world cleanup.
- Added an Editor regression routine to All Campaign Check for default screen, navigation events, duplicate transitions, invalid values, listener unsubscribe, and unchanged `Time.timeScale`. Static source delimiter and integration-anchor checks passed; the Editor routine has not yet been run in Unity. Unity compilation, screen interaction, map input, campaign tick continuity, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Balance AI food production against military upkeep

- Peacetime AI now promotes economic stabilization when hourly food production cannot cover field-army and settlement-garrison upkeep plus a small safety margin while the food reserve is below 220. Existing adaptive facility selection then chooses the affordable production investment through the shared construction command.
- War recovery can still select the military goal, but optional recruitment is paused when food reserves are low and existing production cannot sustain current forces. Healthy, food-secure AI remains eligible for ordinary military growth.
- Added deterministic policy regressions for food-deficit investment, unsustainable recruitment deferral, healthy-economy military growth, and persistent shortage history. No player rules, recruitment prices, upkeep formulas, war rules, or save fields changed.
- Static source checks only; Unity compilation, AI Nation Administration Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Balance AI frontier expansion against defensive investment

- Added a shared territory query that detects settlements exposed to foreign borders, below the minimum frontier fortification threshold, and eligible for at least one defense tier at the current treasury. Costs are read from the canonical defense-upgrade rules; the query never reserves or spends resources.
- In peacetime, an AI realm with an adequate field force now switches from optional expansion/prestige investment to the existing shared defense command when an exposed under-fortified settlement can actually be upgraded. It fortifies first, then resumes its ordinary goal on later hours. Active-war and post-war recovery priorities are unchanged.
- Defense upgrades must also leave the AI's established economic reserve floors intact (wood 150, stone 120, iron 90, gold 150), so a technically affordable wall cannot consume materials needed for routine economic recovery. Safe realms, reserve-constrained realms, and realms without sufficient materials do not receive the defense override. Editor regressions cover exposed/affordable, safe, unaffordable, and reserve-protected scenarios. No save fields, war/diplomacy rules, or construction prices changed.
- Static source checks only; Unity compilation, AI Nation Administration Checks, Territory Expansion Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

ed AI Nation Administration regression coverage across both PLAYER and AI_001 for all six canonical facility types: farm, lumberyard, quarry, mine, market, and pasture.
- Each actor submits the same `EnqueueFacilityConstruction` command, pays the current centralized balance terms exactly once, completes the configured work duration, and receives the ownership-scoped completion event with the expected facility level increase.
- Existing AI priorities, player construction UI, balance settings, and save schema remain unchanged. Static source checks only; Unity compilation and editor validation remain pending.

## 2026-12-18 — Unify player and AI market completion rewards

- Corrected a campaign parity gap: AI markets granted 20 prestige when their shared construction order completed, while player markets granted no prestige through the territory-backed queue.
- Added one completion-event reward path for both player and AI. A completed market grants 20 prestige, updates the player's ruler rank/profile immediately, and records the same chronicle event; non-market orders and eliminated player factions receive no market reward.
- Added AI Nation Administration regression coverage for player/AI reward parity, non-market rejection, profile/rank synchronization, and eliminated-player rejection. Existing prices, work duration, queue order, save schema, and AI strategy remain unchanged.
- Static source checks only; Unity compilation, AI Nation Administration Checks, Territory World Checks, and All Campaign Check remain pending.

## 2026-12-18 — Verify defeated-vassal submission after independent victories

- Extended the former-vassal campaign scenario beyond its first territorial victory. A modest 25-point victory must not force submission; after the player's realm reaches the existing Grand Lord progression threshold, a later decisive 55-point victory can use the canonical defeated-vassal transition.
- The regression verifies acceptance score, generous vassal terms, the former overlord's new political root, retained border transfers, and zero active sovereign wars after integration.
- No production submission, war, diplomacy, territorial, balance, or save rules changed. Static source checks only; Unity War Checks and All Campaign Check remain pending.

## 2026-12-18 — Verify victory and territorial peace after vassal independence

- Extended the former-vassal war regression through a decisive sovereign victory: the newly independent player declares war after ending its non-aggression pact, gains war score through the existing battle-result API, and concludes peace through the existing realm border-transfer API.
- The validation checks the attacker-victory history and end turn, one connected non-capital holding transferred to the independent player (not its former overlord or another realm member), and the player's continued sovereign status.
- It also reconciles postwar diplomacy and verifies the battle-based relation penalty is applied once, the treaty is cleared, and repeated reconciliation does not duplicate the penalty.
- No production war, diplomacy, territorial-transfer, independence, balance, or save rules changed. Static source checks only; Unity Campaign War Checks and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Verify diplomacy and war after vassal independence

- Extended the former-vassal independence regression beyond the initial war-declaration check: after release, the faction rebuilds positive relations with its former overlord, negotiates a non-aggression pact as an independent sovereign, and is correctly blocked from declaring war while that pact is active.
- The scenario then breaks its own treaty, verifies the normal diplomatic relation penalty, and successfully declares war along the same valid shared frontier. This exercises the existing diplomacy and war APIs without adding a special former-vassal exception.
- No production diplomacy, war, independence, balance, or save rules changed. Static source checks only; Unity compilation, Campaign War Checks, Campaign Diplomacy Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Verify vassal succession after overlord elimination

- Extended the final-capital collapse regression with a direct vassal and a nested vassal, each retaining its own territorial holdings and campaign-army record before the overlord falls.
- The test now requires the direct vassal to become an independent sovereign, the nested vassal to remain subordinate to that successor, both successor realms to retain valid connected territory, and both surviving field armies to remain present and structurally valid. The eliminated overlord's army is still removed by the existing political transition.
- No production succession, war, diplomacy, territory, army, or save rules changed. Static source checks only; Unity compilation, Campaign Army Checks, Vassal Rule Golden Checks, Campaign Diplomacy Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Fortification costs now use shared balance settings

- Found a player-facing mismatch: the fortification HUD displayed costs from `PrototypeCampaignFacilityRules`, while `CanUpgradeSelectedDefense` and `TryUpgradeSelectedDefense` still charged hardcoded formulas. Balance edits could therefore show one price and charge another.
- Replaced both hardcoded calculations with the canonical `TryGetDefenseUpgradeTerms` result. Eligibility and execution now use the same configured wood, stone, iron, food, and gold values shown by the HUD; wall and defensive-works upgrades remain immediate as before.
- Expanded territory validation's tuned-balance fixture to verify every resource component for both wall and defensive-works terms at a nonzero level.
- Static brace/parenthesis and stale-formula scans passed. Unity compilation and the Territory World / All Campaign checks remain pending.

## 2026-12-18 — Confirmed new-campaign flow in the strategy HUD

- Added a visible NEW control beside the existing save/load and campaign controls. It requires a separate confirmation and cancellation choice before replacing the current in-memory campaign.
- Confirming generates a fresh campaign and immediately writes it through the existing validated, atomic save path; the previous primary save is retained as the normal backup by that path. The HUD reports whether the new campaign save succeeded.
- Shifted the top control group to keep the added control within the screen bounds. Static source structure checks only; Unity compilation, HUD interaction, new-campaign save, and reload verification remain pending.

## 2026-12-18 — Reconstitute a defeated player field army through settlement recruitment

- Player recruitment already accepted a zero-strength field army and charged the normal shared recruitment rules, but the new troops were left at the defeated army's old map position. If that position was hostile or remote, the recovery path could leave the rebuilt force stranded.
- Recruitment now detects a defeated field army and rallies it to the nearest friendly settlement after the new units are added. Existing non-defeated recruitment keeps its current behavior and does not interrupt movement orders.
- Added a recruitment validation fixture covering zero-strength recovery, restored unit strength, and relocation to the friendly rally position.
- Static source checks only; Unity compilation, Editor Recruitment Rule Checks, and a live post-defeat recruitment playtest remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Endgame requires hostile field-army defeat

- Fixed the continental-victory gate: a hostile sovereign with no remaining holdings no longer counts as defeated while its campaign field-army record still exists. This applies to every army order, including regroup, defend, occupy, support, and march; victory now waits for the army to be removed by the existing defeat/elimination flow.
- Added an endgame validation fixture where the player meets the King rank and all four climate-zone settlement requirements, all hostile holdings are gone, but one hostile army is regrouping. The campaign must remain in progress.
- Existing elimination, war, capture, vassal, victory requirements, and save schema are unchanged. Static source checks only; Unity compilation and the Endgame/All Campaign Check menus remain pending in Unity 6000.6.12f1.

# ELDORIA 3D Prototype — Implementation Progress

Updated: 2026-12-17  
Branch: `feat/fantasy-manhwa-3d-foundation`  
Tracking PR: #88 (draft)

## Implemented in the repository

- Unity 6000.6.12f1 editor target (the user's active editor version) and URP 17.0.3 package manifest.
- One-click editor command: **ELDORIA → Setup World Prototype Scene**.
- Editor setup creates/assigns a URP asset, generates a scene, and adds it to build scenes.
- Runtime-generated configurable large-continent visual fixture (current default 60×60):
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
- Visual iteration 5 (source committed, Unity validation pending): shifted the fixture toward a single continental landmass composition; introduced a long diagonal continental mountain spine with parallel foothill ridges; broadened low-frequency landforms and added moisture-driven grassland color variation. The early visual fixture was subsequently expanded; the world dimensions remain configurable.
- Visual iteration 6 (source committed, Unity validation pending): added smoothly blended cosmetic palette variation across the canonical 3×3 region layout; added high-altitude snow caps and three low-cost forest silhouettes (broadleaf, conifer, rounded canopy). These are presentation-only and do not modify the CORE SPEC combat terrain enum or simulation rules.
- Visual iteration 7 (source committed, Unity validation pending): added two irregular, terrain-conforming lake surfaces as supplementary inland water landmarks. They are visual fixtures only; hydrology simulation, navigability, and gameplay effects are not implied.
- Visual iteration 8 (source committed, Unity validation pending): added three curved, terrain-following dirt roads linking the hilltop keep with three hamlet landmarks, plus small clusters of timber-and-thatch cottages. These roads and settlements are decorative map readability elements; they do not alter movement, ownership, economy, or campaign simulation.
- Visual iteration 9 (source committed, Unity validation pending): added two curved tributaries connecting the inland lake landmarks toward the main river, creating a more coherent visible watershed. Water remains a visual fixture; no hydrology, navigation, or gameplay rules are introduced.
- Visual iteration 10 (source committed, Unity validation pending): added a stone-and-timber bridge across the main river, with parapets, posts, and piers. It is a visual crossing landmark only; no pathfinding, movement cost, or ownership logic is connected.
- Visual iteration 11 (source committed, Unity validation pending): expanded the early presentation fixture to the current 60×60 default; increased woodland density and corrected grove distribution; added a more irregular continental coastline, climate-driven southeast dryland tint, two regional borough landmarks, a southern market settlement, and additional trade roads. Strategy camera now supports a much wider far-zoom range. This is still a single visual fixture, not a claim that campaign world generation is complete.
- Visual iteration 12 (source committed, Unity validation pending): added nine jagged rock summits with selective snow crowns along the continental mountain spine, highland boulder fields, region-biased forest silhouettes (northern conifers and southeast drought-tolerant crowns), two terrain-conforming cultivated field plots, crop furrows, and a southern windmill landmark; corrected mountain mesh face winding; and quantized forest canopy colors to improve shared-material reuse and GPU-instancing opportunities. These are visual-only props and do not alter terrain simulation, economy, ownership, or movement.
- Visual iteration 13 (source committed, Unity validation pending): added a western coastal harbor district with quay, three timber piers, mooring posts, storehouse, beacon tower, and a merchant cog; connected the port visually to the western borough. Added a stone curtain wall and gatehouse to the western borough and a distinct timber palisade to the northern borough. These are visual-only landmarks, not navigable ports, trade simulation, siege rules, or ownership boundaries.
- Terrain generation foundation 14 (source committed, Unity validation pending): replaced angular coastline scalloping with low-frequency domain-warped continental shelf geometry; replaced the previous loosely layered height noise with a broad continental uplift, coherent orogenic mountain belt, foothill decay, rolling plateau relief, and gradual coastal plain; added a prevailing-wind orographic moisture approximation with windward rainfall and leeward rain shadow; terrain biome color now samples this moisture field. Disabled standalone mountain-peak and boulder overlays so mountain forms must emerge from the terrain heightfield itself. This is a deterministic stylized geomorphology approximation, not a plate-tectonics or erosion simulation. Rivers, lakes, roads, settlements, and harbor coordinates are still partly hand-authored and are explicitly the next systems to make terrain-dependent.
- Hydrology/landmark integration 16 (source committed, Unity validation pending): the bridge now selects its crossing point and orientation from the generated main-river path. This removes the prior independent guessed river curve from bridge placement, so the bridge follows the actual drainage trace. It remains a visual crossing only; road routing, bank clearance, and traversability are not yet gameplay-connected.
- Hydrology foundation 15 (source committed, Unity validation pending): replaced the hand-authored sinusoidal main river with a deterministic 8-neighbour downhill trace from the highest inland sampled point toward the coast; river ribbon geometry now follows that sampled path and terrain elevation. Disabled fixed-coordinate lake placement and hand-drawn Bézier tributaries rather than presenting them as physically grounded. This is an initial steepest-descent drainage approximation; it does not yet perform depression filling, flow accumulation, watershed partitioning, lake basin detection, or erosion. Existing roads, settlements, and harbor still require terrain-aware routing and siting.

- Combat encounter foundation 19 (source committed, Unity validation pending): added a visible hostile border garrison with a selectable hit area, three player commands (1 raid, 2 skirmish, 3 full assault), persistent attacker/defender force counts, wall/building damage state, loyalty, and assault capture checks. The C# prototype resolver ports the CORE SPEC v1.0 counter-weighted attack/defense and command casualty/siege/loyalty ratios for the default plains case. Repeated assaults can continue loyalty pressure after the garrison is eliminated, matching the separation between defeating defenders and reaching the capture threshold. This is a first encounter loop, not yet the complete combat engine: terrain-specific combat modifiers, reinforcement aggregation, vassal dispatch, raid loot/return, battle animation, and campaign persistence remain unimplemented.

- Field movement foundation 18 (source committed, Unity validation pending): replaced direct point-to-point army movement with a terrain-sampled A* route. The route grid samples the actual terrain collider, rejects water/steep cells, prevents diagonal corner-cutting through blocked cells, and weights elevation changes so units prefer gentler ground. The army follows the resulting waypoint chain and turns toward travel direction. This remains prototype-only movement; it does not yet include campaign movement points, unit formations, roads/bridges as traversal modifiers, enemy collision, or multiplayer synchronization.

- First playable interaction 17 (source committed, Unity validation pending): added a single-player field-command layer to the prototype army. The player can select the army with a left-click and issue a move order by left-clicking the terrain; the formation moves across the terrain heightfield and rejects clicks on water/other props. A compact in-game instruction/status panel is included. This is a first interaction test, not yet the campaign unit/order/combat/economy implementation, and movement now uses a coarse terrain-grid A* prototype; it still lacks campaign movement points, road/bridge traversal modifiers, dynamic unit collision, and combat integration.

## Latest iteration — capture state and terrain-aware combat 20 awaiting Unity confirmation

Foundations 15–20 require rerunning **ELDORIA → Setup World Prototype Scene** once to regenerate terrain, river, bridge, and army interaction, then pressing Play. Select the army by clicking ground near its formation, then left-click land to issue a move order. Use 1/2/3 to choose raid/skirmish/full assault and click the hostile red garrison to engage. Repeated full assaults can reduce loyalty to zero; a captured outpost changes to friendly colors and rejects further attacks. The panel displays player survivors and recent battle results. Use WASD/arrows, middle-drag, right-drag, and wheel for camera control. Confirm the bridge is centered on the generated river and oriented across its local direction. Inspect whether the river starts inland, descends continuously, reaches the coast, and stays visually close to the terrain surface. Fixed lakes and decorative tributaries are intentionally absent until a basin and drainage accumulation solver is implemented. Existing roads, harbor, and settlements are not yet routed/sited by terrain suitability. This remains a deterministic stylized approximation: no true plate simulation, hydraulic erosion, sediment transport, or full campaign continent generator has been implemented.

The terrain/prop changes above are source-committed but have not yet been re-imported and rendered in the user's Unity 6000.6.12f1 editor. Foundation 14 should be checked for a connected coast-bounded landmass, broad coastal plains, coherent mountain/foothill transition, and a visible windward/leeward moisture gradient. Iteration 5 should be checked for one connected coast-bounded landmass and a readable mountain chain at far zoom. Iteration 6 should be checked for subtle region-to-region palette differences, snow on the highest peaks only, and visibly varied forest silhouettes. Iteration 7 should be checked for the two inland lake surfaces sitting cleanly on the terrain without z-fighting or floating. Iteration 8 should be checked for road continuity, terrain conformity, and cottage visibility. Iteration 9 should be checked for clean tributary joins and water-surface visibility. Iteration 10 should be checked for bridge alignment, river clearance, and visible parapets. Iteration 11 should be checked for far-zoom framing, acceptable frame time with 720 trees, settlement separation, and legible biome transitions. Iteration 12 should be checked for mountain silhouette overlap, snow-cap visibility, boulder clipping, field conformity, and windmill readability. Iteration 13 should be checked for port placement relative to the coast, dock/ship waterline, borough wall openings, and performance impact from additional props. Existing fixed river/lake/road/settlement placements are not yet physically routed against Foundation 14 terrain. Confirm C# compilation, regenerate the scene if needed, then inspect far/middle/close zoom. The extra terrain vertices and additional forest meshes may affect performance; measure before increasing density.

- Defeat-state handling (source committed, Unity validation pending): when the player's field force reaches zero, movement orders and further combat commands are disabled; hostile field AI also stops treating the defeated army as a valid pursuit target. This prevents a zero-strength formation from continuing to issue orders or triggering repeated battles. Campaign defeat/recovery, prisoner handling, replacement recruitment, and reload persistence are not yet implemented.



- Hostile retreat and regroup foundation 23 (source committed, Unity validation pending): hostile garrisons now disengage once their remaining force falls to the configurable 35% threshold. They select a safe land point away from the player and follow a terrain-aware A* route to it; they stop attacking while retreating and remain regrouped at the destination. This is a tactical disengagement prototype, not reinforcement or automatic healing.
- Prototype territory control foundation 24 (source committed, Unity validation pending): the visual 3×3 region fixture now tracks runtime ownership labels. The player's starting region and hostile outpost region are initialized separately; capturing the outpost transfers its containing region to the player and updates the controlled-region counter. This state resets when the prototype world is regenerated and is not yet connected to CORE SPEC campaign ownership, economy, diplomacy, or save/load.

- Regional economy foundation 25 (source committed, Unity validation pending): each of the nine prototype regions receives deterministic resource yields sampled from its generated terrain. Fertile lowlands favor food, moist regions favor wood, elevated terrain favors stone and iron, and inhabited land produces a small gold baseline. Player-owned regions add hourly production to the five-resource treasury; capturing a region therefore expands income. The panel shows stockpiles and hourly rates. These are explicitly tunable prototype rates because CORE SPEC defines the five resource types and troop FOOD coefficients but does not prescribe regional extraction rates.
- Army food upkeep foundation 26 (source committed, Unity validation pending): the field army's hourly food demand now uses the CORE SPEC unit FOOD coefficients (spearman 1, archer 1, cavalry 2, ram 2, catapult 3). The prototype economy applies upkeep each simulated hour after food production and exposes the net food rate in the treasury readout. Zero-food attrition, recruitment costs, construction costs, storage caps, and persistence are not yet implemented.

- Regional development foundation 27 (source committed, Unity validation pending): added five resource-producing regional industries accessible from the field-command panel in the region currently occupied by the player's army: farms (+food), lumber camps (+wood), quarries (+stone), mines (+iron), and markets (+gold). Each upgrade spends wood, stone, and gold; only player-controlled regions can be developed. Costs and yields are prototype balance values and remain adjustable. Terrain-derived base yields now aggregate the region's sampled land sites rather than averaging them away.

- Prototype campaign save foundation 28 (source committed, Unity validation pending): added device-local save/load for the nine region owners, five resource stockpiles, and all five industry upgrade levels. The prototype loads a valid saved state after regenerating its deterministic terrain fixture; saved building levels are reapplied to terrain-derived regional yields. This is an isolated Unity prototype save using PlayerPrefs/JSON, not the web game's campaign save format and not yet a migration-safe production save system.
- Prototype campaign save foundation 29 (source committed, Unity validation pending): extended the local save to include player army position and all five surviving unit counts, plus hostile garrison position, surviving unit counts, wall/building levels, loyalty, defeated/captured state, and retreat state/destination. Loading restores those values after deterministic scene generation; captured outposts reapply their friendly visual palette. In-progress movement routes and camera state are intentionally not restored. Existing V1 saves remain readable because the added fields default to empty/false. Still a prototype PlayerPrefs/JSON format, not the web campaign save or a migration-safe production format.

## Not yet verified

The repository connector can commit source files but does not run the Unity Editor. Therefore:
- C# compilation is not yet verified in Unity.
- URP asset creation and scene generation are not yet editor-tested.
- Rendering, input behavior, frame time, and memory use are not yet measured.
- No Windows executable has been built.

## Required first machine-side validation

1. Open `unity/` with Unity 6000.6.12f1.
2. Wait for URP 17.0.3 package resolution and check Console for compile/package errors.
3. Run **ELDORIA → Setup World Prototype Scene** (recreates the scene; unsaved scene edits will be lost).
4. Press Play and inspect coastline, terrain shading, forest placement, keep, army, and camera controls.
5. Record screenshots at far, middle, and close zoom.
6. Profile frame time and memory; adjust tree density/instancing/LOD before expanding the fixture.

## Scope guard

This is presentation-only blockout work. It does not change campaign map size, deterministic simulation, CORE SPEC, combat/economy/diplomacy rules, existing saves, the web release, or the separately preserved Godot project.


- Capture persistence and battle readout (source committed, Unity validation pending): enemy outposts now store a captured state, reject repeat attacks after capture, and switch their standard/armor palette to friendly colors. The field-command panel shows remaining player unit counts, the latest encounter summary, and a five-entry battle log. Encounter terrain is classified from the generated height/moisture fields and feeds the CORE SPEC plains/highland/forest/snow combat modifiers (plains cavalry +12%, highland cavalry -12% and defense +12%, forest archer +10%, snow defense +10%). Terrain classification thresholds are prototype mapping values; combat multipliers remain CORE SPEC-owned. Territory economy, ownership persistence across reloads, and save/load are still not connected.


- Combat integration 20 (source committed, Unity validation pending): made capture an explicit outpost state with a friendly visual conversion and repeat-attack guard; added remaining player force counts and a rolling battle log; wired the generated terrain's height/moisture classification into CORE SPEC terrain combat modifiers. This still does not transfer campaign-region ownership, persist the capture across save/load, or trigger enemy diplomacy/economy updates.


- Hostile field AI foundation 21 (source committed, Unity validation pending): the border garrison detects the player army within a configurable radius, advances, and initiates recurring contact battles when close. Enemy casualties persist between contacts; defeated or captured garrisons stop pursuing. Enemy attacks use the CORE SPEC terrain combat modifier at the player army's current position.

- Hostile pursuit pathfinding foundation 22 (source committed, Unity validation pending): replaced local steering with a terrain-sampled 8-neighbour A* pursuit route. The enemy samples the generated land mask and elevation on a 48×48 grid, rejects water and steep transitions, prevents diagonal corner-cutting, and weights slope in route cost. It periodically replans when the player moves, then follows terrain-height waypoints until entering attack range. This is still prototype pursuit AI; tactical formations, patrol schedules, multiple coordinated armies, and campaign-level orders remain future work.

- Hydrology foundation 30 (source committed, Unity validation pending): replaced the single downhill-with-pit-escape trace with a deterministic 72×72 Priority-Flood drainage field. Coastal land cells seed the flood; enclosed depressions are raised to spill elevation, D8 receivers route each connected land cell toward an outlet, and reverse traversal computes contributing flow accumulation. The main river follows the strongest inland drainage path; up to five tributaries are selected from accumulated flow and must physically join the main channel. This is a stylized grid hydrology approximation: no sediment transport, channel erosion, seasonal discharge, or terrain mesh carving yet.
- Settlement road foundation 31 (source committed, Unity validation pending): replaced straight Bézier presentation roads with 64×64 terrain-sampled A* paths between settlement landmarks. Routes reject ocean and very steep transitions, weight elevation change and dense-moisture woodland, snap endpoints to nearby walkable land, and render as terrain-conforming road ribbons. Harbor access now uses the same router. Settlement locations remain authored prototype landmarks; route costs are visual placement heuristics, not campaign movement rules.
- Terrain-aware settlement siting 32 (source committed, Unity validation pending): keep, boroughs, hamlets, army and hostile camp now search deterministic local candidate sites and score local slope, elevation band, moisture and distance from the authored landmark. Candidate footprints must remain on land at four surrounding probes. Roads and settlement roots share the same deterministic site calculation, so their endpoints stay aligned. This is a local site-selection heuristic, not a full settlement suitability/economic simulation.
- Basin lake foundation 33 (source committed, Unity validation pending): derives up to three small lake surfaces from connected Priority-Flood depression cells. Candidate basins require sufficient filled-depth and area, use a median spill elevation, and render a shared-grid water mesh with deterministic low-amplitude shoreline warping. This replaces fixed-coordinate decorative lake placement; the underlying terrain is not yet hydraulically carved, so lake shore fit still needs visual tuning in Unity.
- Regional ownership visualization 34 (source committed, Unity validation pending): added subtle, deterministic, terrain-clipped administrative boundary ribbons along the canonical 3×3 region divisions. Internal borders disappear when adjacent regions share an owner; player and hostile frontiers use distinct restrained colors. Border visibility refreshes on capture and save-load restoration, making the existing region ownership state visible on the world map without changing simulation rules.
- Prototype world-time controls 35 (source committed, Unity validation pending): added pause/resume (Space) and explicit 1×, 2×, 3× simulation speed controls. Unity time scaling affects economy ticks, army movement, camera motion, and hostile AI together; no separate simulation clock is introduced.
- Road geometry refinement 36 (source committed, Unity validation pending): applies slope-checked line-of-sight string-pulling after A* so roads do not retain every raster-grid corner. Simplification samples the entire candidate segment for land continuity and grade limits before removing intermediate nodes; it cannot shortcut across water or steep terrain.
- Field-command usability 37 (source committed, Unity validation pending): added direct Raid/Skirmish/Assault buttons with active-order feedback and blocked world raycasts inside the command panel, preventing UI clicks from accidentally issuing movement orders. Keyboard shortcuts remain available.

- Prototype save/load hardening 38 (source committed, Unity validation pending): made repeated Load operations idempotent by rebuilding terrain-derived regional base yields before reapplying saved industry levels. This prevents farms, lumber camps, quarries, mines, and markets from multiplying their production bonuses each time the player presses Load. Malformed JSON is rejected safely, unknown ownership labels fall back to Unclaimed, and the prototype economy's partial-hour accumulators reset on restore. Existing V1 saves remain compatible.

- Field-command save continuity 39 (source committed, Unity validation pending): prototype saves now preserve the selected march command, latest encounter summary, and up to five recent battle-log entries alongside army composition and position. Loading validates the saved command against the three supported prototype orders and safely falls back to full assault for unknown/older values. Existing saves remain compatible because the new fields are optional.

- Combat parity foundation 40 (source committed, Unity validation pending): tightened the Unity resolver against the canonical CORE SPEC v1.0 TypeScript contract. Empty defender forces now use the spec's defined default composition shares; loss ratios are rounded to three decimals before unit casualties; skirmish cap is clamped to the specified 40–50% interval; and garrison archers receive the specified +15% defensive bonus only when defending an outpost. Player attacks now explicitly identify the hostile garrison as a garrison defense context. This narrows known parity gaps but still requires golden-vector tests against the TypeScript reference before the C# port can be considered authoritative.

- Vassal governance rules foundation 41: added a C# port of CORE SPEC v1.0 for ruler rank thresholds, rank-based vassal caps, acceptance scoring, tribute policies, hourly discontent/state transitions, tribute resource rounding, strike refusal chance, and independence-check chance. Added Unity Editor menu checks for rank thresholds, acceptance score, tribute rounding, restless-state behavior, and weak-overlord pressure. The rules engine is isolated and deterministic; it does not yet attach vassal identities to map regions or automatically transfer tribute into the player treasury. Random refusal/independence outcomes, prestige/heirloom acquisition, and rebellion consequences remain caller-owned / not yet implemented. Run via Eldoria > Validation > Run Vassal Rule Golden Checks after Unity compiles.

- Dynamic faction hierarchy foundation 42: introduced a configurable 45–54 faction roster (player plus AI), with every faction independent at world start. Promotion reads the canonical ruler-profile thresholds; successful vassal acceptance changes only the candidate's overlord ID, preserving the same faction identity and roster count. Added release-to-independence, hierarchy-cycle validation, and Unity save/load persistence. The starting count is exposed as a 45–54 world-generation setting (prototype default 50, matching the CORE SPEC faction range); loading an existing save restores its original roster. This is the political identity layer; visual territory assignment, map banners, AI diplomacy decisions, and automatic rank progression from live campaign events remain separate follow-up work. The current 3×3 Unity art fixture is not treated as the full campaign world.

- Faction progression foundation 43: enforced the CORE SPEC 45–54 starting-faction range in the roster itself and save validation (default world setup remains 50). Added campaign progression input for settlement/region/prestige/heirloom totals, rank refresh across all factions, independent/vassal/rank counters, and a hierarchy summary API for the gameplay UI. Editor checks now cover minimum/maximum faction count, player and AI independence at start, rank promotion, vassal acceptance without faction deletion, release, and count stability. Territory ownership assignment and AI diplomacy decisions are still not connected; this foundation does not pretend the current 3×3 visual fixture can spatially place 50 sovereign territories.

## Foundation 44 — deterministic AI vassal diplomacy

- Added `PrototypeFactionDiplomacy` as an AI-only political decision pass.
- Campaign callers submit current relationship inputs from the canonical acceptance model: relative power, war pressure, adjacency, shared enemy, and existing-overlord context.
- The evaluator refreshes ruler ranks, orders proposals by acceptance score (descending), then stable faction IDs, and submits them through the same `TryAcceptVassal` validation used by the hierarchy.
- Only independent AI rulers can negotiate in this pass; it cannot alter the player faction. Existing factions retain their IDs and roster entries when vassalized.
- No arbitrary AI diplomacy bonuses, random acceptance rolls, or invented relationship values were added. The campaign simulation must supply grounded world-state inputs.
- Added Unity Editor checks for qualifying/rejected proposals, player isolation, faction identity/count preservation, stable tie ordering, and persistence/release of vassal terms.
- Added a per-vassal hourly governance call that applies the canonical policy/discontent/tribute calculation and stores the next discontent value. It returns tribute and rebellion/refusal check data to the caller; resource transfer and random state transitions remain caller-owned.
- This is a deterministic AI diplomacy engine interface, not yet an autonomous campaign loop: the current 60×60 Unity art fixture still lacks 45–54 faction territory ownership, war/adjacency data, and an AI campaign scheduler. No claim of live autonomous diplomacy until those systems are connected.

## Foundation 45 — political UI and save integrity

- The field-command panel now displays total factions, independent factions, vassals, the player's rank/direct-vassal count, and AI grand-lord/king counts.
- Faction hierarchy restore now requires exactly one canonical `PLAYER` faction, valid parent links, acyclic ancestry, matching vassal relationship records, and parent-rank vassal capacity.
- Invalid saves with missing vassal terms or malformed player identity are rejected instead of silently restoring a broken political tree.
- Added Editor checks for malformed hierarchy saves and player identity validation.
- The political summary is observational only. It does not imply the 3×3 prototype region ownership has been mapped to the 45–54 campaign factions.

## Foundation 46 — withdrawn duplicate campaign-grid experiment

- The temporary fixed-size / 900-tile campaign-grid experiment has been withdrawn at the user's direction.
- Its data class, validation menu, save integration, HUD summary, and duplicate bootstrap path have been removed.
- No separate campaign grid, fixed nine-region division, or duplicate map layer remains in the active Unity implementation.
- The configurable 60×60 visual world fixture remains the current shared world foundation; it is not a final map-size lock.

## Foundation 47 — retire duplicate campaign grid

- The fixed-size / 900-tile campaign data layer has been retired by design decision.
- Removed the duplicate campaign grid, its validation menu, bootstrap generation/save/restore integration, and its HUD summary.
- The Unity world fixture remains 60x60 by default and is the single world presentation foundation; dimensions remain configurable rather than a new permanent hard limit.
- The 45–54 faction roster and political hierarchy are retained. This change does not yet implement faction territory simulation; that work proceeds in the campaign systems sequence.
- CORE SPEC dimension wording is superseded: map size and regional partitioning remain configurable.


## Foundation 48 — autonomous AI nation administration

- Added a persistent administration record for each AI sovereign; the player faction is excluded from autonomous decisions.
- Each campaign hour, all AI nations collect prototype resource income, pay food upkeep, reassess a long-term strategic goal, and execute one deterministic action.
- Strategic priorities include food security, territorial expansion preparation, prestige/economic development, and army strengthening.
- AI states include treasury, production buildings, army composition, prestige, food-shortage history, turn count, current goal, and last decision.
- AI nation states are included in local save/load; legacy saves without AI records initialize a fresh AI administration layer.
- Added Editor validation for all-AI turn coverage, deterministic resource/upkeep behavior, food-priority response, save/restore, and player-identity rejection. Run via **Eldoria > Validation > Run AI Nation Administration Checks**.
- Construction costs and initial AI stockpiles are explicitly prototype tuning values, not canonical balance values.
- Actual settlement completion, diplomatic/war inputs, and rendered AI armies remain separate campaign tasks. Adjacent territory claiming is connected in Foundation 49.


## Foundation 49 — contiguous faction territories and frontier expansion

- Added a configurable-resolution territory grid sampled directly from the generated Unity continent; it uses the current visual world dimensions rather than a second fixed-size map.
- The largest cardinally connected landmass is retained for playable territory; detached land fragments are excluded.
- Places one distinct capital for each of the 45–54 starting sovereign factions. The player capital is biased toward the main keep landmark; AI capitals use deterministic farthest-point spacing.
- AI nations with an expansion goal claim one unowned cardinally adjacent land cell per campaign hour. Expansion never jumps across ocean or creates disconnected claims.
- The player can claim an adjacent frontier using the new **Claim Frontier** field-command button.
- A terrain-conforming combined mesh renders current faction frontier edges on the 3D world. Borders refresh after AI or player claims.
- Territory dimensions, faction IDs, terrain classes, capital identity, ownership, and campaign turn are included in local save/load. Restore validates the contiguous landmass, unique capitals, faction identity, and connected ownership for every sovereign.
- Added Editor validation for deterministic capital placement, detached-island exclusion, adjacent AI expansion, disconnected player-claim rejection, save/restore, and malformed capital data. Run via **Eldoria > Validation > Run Territory Expansion Checks**.
- AI settlement counts advance after territory accumulation thresholds; these are prototype progression rules. Actual settlement buildings, siege conquest, diplomatic claims, and war settlement remain unimplemented.


## Foundation 50 — campaign wars and territorial peace

- Added persistent war records between sovereign factions. A declaration requires adjacent frontiers, distinct political roots, and no existing war between the pair.
- AI sovereigns evaluate neighboring independent factions each campaign hour. A deterministic military advantage threshold is used for declarations; each faction is limited to one active war at a time.
- Field battle outcomes against a faction-associated border garrison feed the campaign war score. The current prototype score increment is ±10 per resolved battle.
- The player can declare a border war, conclude a white peace, or demand one eligible connected non-capital border tile in a decisive peace settlement.
- Capturing a faction-associated garrison during an active war can transfer an eligible border holding to the player.
- War history, score, participants, battle count, and outcome are saved and validated.
- Added Editor checks for adjacent declarations, duplicate war rejection, war score, territorial peace transfer, save/restore, and autonomous AI declarations. Run via **Eldoria > Validation > Run Campaign War Checks**.
- At the time of this milestone, AI wars were diplomatic-only. This limitation was superseded by **Foundation 53**, which added AI army movement, frontier battles, territorial capture, and automatic AI peace settlements.

## Foundation 51 — vassal government, tribute, and rebellion

- AI rulers derive settlements, controlled macro-regions, prestige, family heirlooms, and imperial heirlooms from actual territory holdings. Neutral village sites carry 20 unique family heirlooms; six ancient ruin sites carry imperial heirlooms; capitals and neutral villages have persistent settlement identities.
- Resource production now combines the terrain and settlement yields of owned territory with the existing industry layer. Expansion therefore increases faction income, and vassal tribute is calculated from hourly production.
- AI Grand Lords and Kings evaluate adjacent independent AI candidates using the canonical acceptance-score inputs: military power ratio, ruler rank, war pressure, adjacency, and shared enemies.
- Player rulers can offer vassalage to adjacent AI sovereigns. The faction remains in the roster and keeps its identity; only its political overlord changes.
- Player overlords can cycle each direct vassal's tribute policy between Generous, Standard, and Harsh.
- Each hour, AI and player vassals calculate tribute from hourly production. Resources are removed from the vassal treasury and transferred to the direct overlord's treasury, including player↔AI transfers.
- Vassal discontent advances using the canonical policy rules. Restless vassals can refuse tribute; disloyal vassals can seek independence; rebellion releases the vassal and attempts to open a war against the former overlord.
- Vassal relationships, policy, discontent, ruler progression, and AI treasuries persist in local saves.
- Added Editor checks for autonomous vassal acceptance, identity preservation, tribute transfer, policy-driven discontent, and rebellion. Run via **Eldoria > Validation > Run Autonomous Vassal Checks**.
- King rank progression now has the required imperial heirloom sites and tracks all canonical thresholds; reaching the full threshold still depends on acquiring the holdings and prestige in an actual campaign. Player prestige currently comes from market upgrades and settlement captures. Detailed tribute ledgers remain unfinished; vassal dispatch was subsequently added in Foundations 55–56.


## Foundation 52 — sovereign diplomacy and treaties

- Added persistent bilateral relation scores and timed Non-Aggression, Trade Pact, and Alliance treaties.
- Adjacent AI sovereigns improve relations while at peace and can autonomously form non-aggression pacts, trade pacts, or shared-enemy alliances at deterministic thresholds.
- The player can negotiate all three treaty types with a neighboring sovereign, inspect the current relation score/treaty, and break an active treaty.
- Active treaties block player and AI war declarations. Breaking a treaty applies a relation penalty.
- Trade pacts add recurring gold income to both AI and player economies. Treaty state and relation scores persist in local saves.
- Added Editor checks for treaty rejection/acceptance, war blocking, treaty breaking, trade income, and save/restore. Run via **Eldoria > Validation > Run Campaign Diplomacy Checks**.
- Alliance military support, trade routes/caravans, resource-specific trade agreements, diplomatic envoys, and treaty negotiations with non-neighboring powers remain unimplemented.


## Foundation 53 — AI campaign armies and frontier battles

- Every AI sovereign receives a persistent campaign army positioned at its capital. Army positions, targets, orders, cooldowns, and last battle turn are saved.
- During active AI-versus-AI wars, both armies path through their own connected territory toward the nearest non-capital frontier pair. They meet at the border and resolve a deterministic battle using the shared combat rules and terrain class.
- Battle casualties update the participating AI nation forces. Direct vassals can dispatch policy-based troop shares to their overlord's AI war; dispatched troops take proportional casualties. A decisive victory can transfer one connected non-capital border tile, move the victorious army into the captured tile, and update settlement/region/relic progress and war score.
- AI wars reaching a decisive score can conclude automatically with a border settlement; army positions are reconciled after the transfer.
- AI armies are rendered as faction-colored banners on the 3D world and update when campaign turns advance.
- Added Editor checks for border movement, combat resolution, territorial capture, war-score changes, and army save/restore. Run via **Eldoria > Validation > Run Campaign Army Checks**.
- Player field combat uses the existing player army and frontier garrison integration. Loyal vassals can dispatch policy-based forces for the player's Vassal Strike order and reinforce defense during enemy contacts; dispatched casualties are applied to their own armies. AI-versus-player strategic army movement, full fortress sieges, multi-army formations, retreats/reinforcements, and tactical battle scenes remain unfinished.


## Foundation 54 — deeper AI realm administration

- AI strategic turns now choose among farm, lumberyard, quarry, iron mine, and market development according to food, material, and treasury reserves.
- AI recruitment now develops infantry, archers, light cavalry, battering rams, and catapults rather than repeatedly adding only spearmen.
- Siege-unit upkeep uses the CORE SPEC food coefficients, and AI siege-unit counts persist in save/restore.
- Settlement projects complete into persistent settlement identities on eligible land already owned by the faction; the project counter is consumed when a settlement is founded.
- Editor validation covers permanent settlement founding, stone/iron industry development, ranged recruitment, and siege inventory persistence. Run via **Eldoria > Validation > Run AI Nation Administration Checks**.
- Economic costs and production priorities remain prototype balancing values, not canonical combat rules.

## Foundation 55 — vassal joint-strike integrity

- Vassal support now respects the current political loyalty state: loyal vassals may dispatch, restless vassals can refuse with the CORE SPEC refusal probability using a deterministic campaign roll, and disloyal/rebellious vassals do not dispatch.
- Joint attacks include dispatched battering rams and catapults as well as infantry, archers, and cavalry.
- Casualties are applied to the dispatched share of every unit type; siege forces are no longer treated as free support.
- Editor validation covers siege-force participation and proportional support casualties. Run via **Eldoria > Validation > Run Campaign Army Checks**.


## Foundation 56 — player vassal strike orders

- Added a dedicated **Vassal Strike** field command, available to a Grand Lord or King with direct vassals.
- The strike assembles policy-scaled shares of each answering vassal's infantry, archers, cavalry, battering rams, and catapults.
- Restless vassals can refuse using the canonical refusal probability and a deterministic campaign roll; disloyal/rebellious vassals do not dispatch.
- Battle casualties are applied only to the dispatched share and are deducted from each vassal's own persistent army.
- Vassal strike command selection persists with the player army save. Editor checks cover dispatch composition, siege participation, casualty return, and disloyal refusal.

## Foundation 57 — campaign command screen

- Replaced the single long field-command panel with five navigable campaign tabs: Overview, Economy, Military, Diplomacy, and Chronicle.
- Added a dark, restrained fantasy strategy HUD with a persistent world-speed bar and scrollable tab content, keeping the 3D continent visible behind the interface.
- Economy, field orders, vassal strike, save/load, frontier claims, treaty negotiation, vassal policy, war declarations, and peace actions are grouped by their gameplay role.
- Expanded the UI click-blocking region to match the responsive campaign panel so diplomacy and lower-panel buttons cannot accidentally issue map movement orders.
- This is the integrated prototype campaign HUD; final visual QA and interaction verification still require the Unity Editor.


## Foundation 58 — player recruitment and territorial income

- Added player recruitment for spearmen, archers, light cavalry, battering rams, and catapults from the Military campaign tab.
- Recruitment consumes food, wood, iron, and gold; the new force is added to the persistent player army and its food upkeep is reflected in the next campaign hour.
- Player and AI territorial holdings contribute terrain/settlement-based hourly yields. Trade pacts add recurring gold income to both sides.
- The Overview tab now reports campaign army movement/support state alongside territory, ruler hierarchy, wars, vassals, and treaties.
- Recruitment costs and terrain yields are prototype tuning values; no supply system has been reintroduced.


## Foundation 59 — playable territorial map layer

- The authoritative territory grid now uses the same configurable dimensions and tile coordinates as the actual generated Unity continent; the default presentation/campaign map is 60×60.
- World clicks now select the corresponding campaign tile and show its coordinates, terrain class, current faction owner/rank, settlement or open-land status, relic presence, and claim turn in the Overview screen.
- Sovereign frontiers are rendered per actual faction-pair instead of collapsing every rival realm into one generic red border. Neutral frontiers and the selected-tile outline remain distinct.
- Territory data, terrain, faction ownership, army markers, and map interaction share the same world-space tile coordinates. The 3D terrain remains the visual source; campaign ownership is projected onto it.
- Unity Editor visual verification is still required for border readability, camera zoom levels, and click accuracy on steep terrain.

## Foundation 60 — developed sovereign starting realms

- Every one of the 45–54 starting sovereign factions now begins with a connected four-tile core rather than a lone capital tile.
- Each starting realm receives a capital and a second settlement on its owned land. Both settlements and all four owned terrain tiles contribute recurring resource income through the existing territory economy.
- Starting cores are seeded deterministically from the world seed, grow only through cardinally adjacent land, and favor productive terrain while avoiding overlap with other factions.
- Territory validation now checks four connected owned tiles, two settlements, deterministic capital placement, and starting food/gold/material income for every sovereign.
- The AI administration layer already operates on these holdings with treasury, industries, recruitment, expansion, diplomatic status, and war state; the next pass is to validate and deepen how those systems scale from the richer initial realm.


## Foundation 61 — sovereign settlement markers and AI campaign pacing

- Player field army now begins at the player's actual capital tile, rather than an unrelated authored point on the continent.
- Every owned non-capital settlement is represented by a small faction-colored 3D settlement marker. Markers rebuild when ownership or settlement identity changes, so captured towns change realm color with their owner.
- AI sovereigns make their first adjacent expansion on the opening campaign hour, then use a deterministic 4–7 hour expansion interval. The schedule is saved with each AI nation; intervening hours are used for economy, settlement works, and recruitment instead of claiming a tile every hour.
- Territory validation checks that every starting four-tile realm is cardinally connected and has exactly two settlements.
- AI validation checks the first expansion, the expansion cooldown, and persistence of the next scheduled expansion turn.


## Foundation 62 — territory-owned economy

- Player hourly production now comes from tiles actually owned by the player, plus industry bonuses in provinces where at least one player-owned tile remains.
- Removed the old free baseline income from a hard-coded Player/Hostile 3×3 ownership array. The legacy array is no longer authoritative for production or campaign conquest.
- Regional industry construction now checks real player tile ownership in the target province. Losing the last owned tile in a province suspends that province's industry output until it is retaken.
- Economy HUD rates now include territory yields, active industry bonuses, trade income, and field-army food upkeep from the same production calculation used by the hourly tick and vassal tribute.
- Capturing a campaign outpost transfers actual connected territory; it no longer grants an entire 3×3 region as a side effect.
- The 3×3 province layer remains a prototype economic grouping for industry placement; it is not a separate territory ownership map.


## Foundation 63 — persistent settlement garrisons and AI invasions

- Every starting capital, town, and core holding receives a persistent local garrison. Newly claimed land receives a small militia; founded settlements strengthen their local garrison.
- Garrison unit counts are part of the territory save data. Captured tiles lose the previous owner's garrison, and malformed negative garrison values are rejected on restore.
- An AI invasion now fights the player's field army only when it is physically close to the attacked frontier. Otherwise, the attacker must overcome that tile's local garrison and settlement defenses; the field army is never treated as teleporting to the border.
- Garrison casualties persist between attacks. A defeated garrison can result in a connected tile transfer or capital succession/elimination; a surviving garrison can force the attacking army to regroup.
- The selected tile panel displays local spearmen and archer garrison strength. Editor checks cover starting garrisons, save persistence, field-army engagement, and multi-step AI conquest of the player's realm.


## Foundation 64 — campaign save migration

- Campaign saves now carry an explicit schema version. Current saves write version 2 and preserve tile garrisons, developed starting realms, AI expansion schedules, wars, treaties, vassal state, and campaign endgame.
- Older 60×60 prototype saves migrate single-capital realms into connected holdings, add a second settlement where possible, and seed missing local garrisons without changing faction identities or existing ownership.
- Legacy industry levels are retained; the player's starting province receives the minimum agricultural base needed to sustain the rebalanced field army.
- Obsolete worlds below the supported minimum map resolution are rejected instead of silently recreating an undersized campaign map.


## Foundation 65 — player-led frontier warfare

- Clicking a hostile tile now selects its owner in the campaign map. A declared war is required before the field army can march to and attack that enemy frontier.
- The player army uses its terrain-aware route to reach the chosen tile. Only enemy tiles adjacent to current player territory can be assaulted; conquest therefore advances through a connected front instead of remote tile selection.
- Player attacks resolve against persistent tile garrisons and, when the enemy field army is within one tile, that army joins the defense. Enemy field-army casualties update the AI nation and a surviving army withdraws from captured land.
- Assaults damage walls/buildings and reduce settlement loyalty. A holding changes hands only when assault loyalty reaches zero; repeated attacks can complete a siege. Skirmishes reduce pressure without direct capture.
- Raids remove a bounded share of the enemy AI treasury and automatically withdraw the player army to friendly land; vassal strikes add direct-vassal forces to the assault.
- Campaign battle results, war score, garrison casualties, fortification damage, loyalty, plunder, and territory transfer feed the existing save, diplomacy, and endgame systems.
- Sovereign capitals now have visible castle landmarks, towns have settlement landmarks, and AI field armies have separate faction banners on the same clickable continent.


## Foundation 66 — persistent campaign chronicle

- The Chronicle tab now shows a rolling 24-event campaign history alongside current faction hierarchy, territory, AI nation, war, army, and recent player battle summaries.
- Events record AI settlement founding and expansion, vassal tribute and rebellion, autonomous vassal acceptance, war declarations, battles, peace, player settlement founding, frontier claims, diplomacy, raids, industry upgrades, and conquests.
- The event list is included in versioned campaign saves and restored with the campaign, so the world history remains visible after closing and reopening the prototype.


## Foundation 67 — economy-funded expansion

- Both player and AI frontier claims now consume the same prototype cost: 10 wood, 5 food, and 5 gold per adjacent tile.
- Player claims no longer advance the campaign turn merely by clicking the expansion control; campaign time remains governed by the hourly simulation.
- Expansion costs are deducted only after a connected unclaimed tile is successfully secured. AI nations postpone expansion when their treasury cannot cover the cost.
- The campaign UI displays the frontier claim cost and reports insufficient resources separately from the need for a reachable unclaimed tile.


## Foundation 68 — complete player vassal administration

- The Diplomacy tab now exposes a release action for each direct player vassal. Releasing a vassal clears its overlord link and tribute terms without deleting its faction or territory; the faction immediately returns to independent-sovereign diplomacy and AI decision eligibility.
- The vassal roster no longer truncates after the first three entries. It lists every direct vassal with current loyalty state, discontent, tribute policy, field-army strength, and owned tile count.
- The displayed vassal state is derived from the canonical discontent thresholds; it is not a separate presentation-only value.
- Release actions are blocked after campaign end and recorded in the persistent campaign chronicle.
- The existing hierarchy validation already covers release invariants (independent status, cleared terms, unchanged faction identity/count). The new UI path is statically checked; Unity Editor interaction and compilation remain to be verified.


## Foundation 69 — player independence and sovereign release

- A player who is currently a vassal can now declare independence from the Diplomacy tab.
- The political relationship and tribute terms are removed first; the player remains the same faction with the same holdings and army.
- If a shared border exists, independence starts a war against the former overlord. An already-active war is preserved rather than duplicated. If no legal border war is possible, the player still regains independence peacefully.
- A sovereign player can also release any direct vassal. Released factions retain their identity and holdings and return to autonomous AI diplomacy and war eligibility.
- The war validation suite now checks that same-root vassals cannot declare war before release and can declare a border war after independence.

## Foundation 70 — resolution-aware continental hydrology

- Replaced the fixed 72×72 drainage sampling grid with a deterministic resolution derived from the configured campaign map width: 60×60 retains the existing 72×72 sample grid, while larger worlds scale up proportionally to a bounded 240×240 maximum.
- The same computed grid resolution is used consistently by Priority-Flood depression filling, flow accumulation, main-river tracing, basin-lake extraction, tributary routing, and drainage-to-world coordinate conversion.
- This preserves the default world's existing hydrology layout while preventing large configurable maps from using an increasingly coarse river and watershed network.
- The cap bounds CPU and memory cost; terrain mesh density and overall map-size performance still require profiling in the Unity Editor.
- Validation pending in Unity: generate the default 60×60 world and a larger configured world, confirm drainage outlets remain coastal, river paths terminate without loops, tributaries join the main river, basin lakes remain inside the landmass, and generation time/memory remain acceptable.

## Foundation 71 — campaign-aware trade road links

- The road layer now reads the generated campaign territory data and locates the player's actual capital rather than assuming a fixed map coordinate.
- It selects up to five nearest real settlement tiles (sovereign towns, capitals, and neutral villages) and routes trade-road links from the player capital to those sites.
- Each link reuses the terrain-aware A* road planner, which rejects water and overly steep cells; deterministic distance/name sorting keeps route selection stable for a given campaign state.
- Existing regional landmark roads and hamlets remain as visual world dressing; the new routes add strategic links grounded in the live campaign settlement layout.
- Validation pending in Unity: inspect a newly generated campaign with different seeds/map sizes, confirm roads terminate at settlement markers, avoid coast/water, and do not create excessive overlapping routes.

## Foundation 72 — settlement tiers and campaign growth

- Added authoritative settlement tier, population, and prosperity fields to campaign territory tiles. Tiers are hamlet, town, city, and capital; initial sovereign capitals, secondary towns, and neutral relic villages receive distinct starting values.
- Added daily settlement growth, processed every 24 campaign hours. Population growth is influenced by settlement tier, adjacent owned territory, terrain class, and prosperity; prosperity responds to local territorial support.
- Growth thresholds promote hamlets to towns and towns to cities; only established capitals can advance to the highest tier. Unowned neutral sites do not accumulate population before being claimed.
- Campaign settlement markers now use tier-specific footprints, halls, storage buildings, watch towers, gates, and banner heights. Marker visuals rebuild only when a settlement changes tier, not every hour.
- Validation pending in Unity: verify serialized tile data, inspect all four tiers, allow enough campaign time for growth, and check that AI-owned settlements progress while unclaimed relic sites remain dormant.

## Foundation 73 — terrain-based settlement specialization and local economy

- Added persistent settlement specialization to campaign territory data: agriculture, forestry, mining, trade, and pastoral.
- Specialization is assigned deterministically from the settlement's surrounding 3×3 land/terrain mix, so local geography shapes the economic role of each town rather than giving every settlement identical output.
- Settlement hourly production now combines the existing tile yields with specialization bonuses scaled by settlement tier. Farms improve food, forestry improves wood, mines improve stone and iron, trade centers improve gold, and pastoral settlements add food with a smaller gold contribution.
- Initial capitals, starting towns, neutral villages, and newly founded settlements all receive a specialization. Older saves with no specialization value assign one lazily when production is calculated.
- Settlement tier, population, prosperity, and specialization are included in territory save copies and restore validation.
- Selected territory details now display settlement tier, population, specialization, and prosperity.
- Validation pending in Unity: inspect all five specializations across multiple seeds, compare faction hourly yields, verify specialization persists through save/load, and confirm newly founded settlements receive a valid specialization. Balance values remain prototype tuning.

## Foundation 74 — settlement districts and visible development

- Added a persistent settlement development level (1–5), separate from fortification/building level. It advances from settlement tier and prosperity during the existing daily growth pass.
- Settlement development contributes additional output to the settlement's existing geographic specialization, allowing a prosperous, mature settlement to become a stronger local production center.
- Settlement markers now render specialization-specific district props: farm plots, timber stacks, ore stockpiles, market stalls, or livestock pens. The number of district props follows the saved development level.
- Residential houses are added around the central hall as settlements mature, while the existing tier-specific hall, storehouse, towers, gate, and banner remain intact.
- Territory details display development level alongside population, specialization, tier, and prosperity.
- Development level is persisted in campaign save copies and validated during restore.
- Validation pending in Unity: inspect all five district types at development levels 1–5, verify marker rebuild after daily development changes, profile object counts with 45–54 factions, and test save/load migration for older campaigns. These district props are prototype representations; final modular building art and performance batching remain future work.

## Foundation 74 — persistent settlement facilities and construction

- Added six persistent facility tracks to each settlement: farms, lumberyards, quarries, mines, markets, and pasture facilities. Each track supports five levels.
- Starting capitals and towns receive a small initial facility appropriate to their geographic specialization. Newly founded settlements also receive a starter facility.
- Settlement production now includes facility output on top of the existing terrain and specialization yields.
- AI economic decisions now upgrade facilities on actual owned settlements instead of only incrementing abstract economy counters. Food security develops farms; timber, stone, iron, and gold shortages develop their corresponding facilities; prestige investment develops markets.
- When a campaign territory map is active, AI production uses the territory model as its authoritative source, avoiding duplicate output from both abstract counters and physical facilities. The abstract economy remains available for mapless simulation tests.
- Added a targeted player construction API for the currently selected owned settlement. It checks resource costs, spends food/wood/stone/iron/gold, upgrades the selected facility, refreshes settlement visuals, and updates the territory inspection text. The API is ready for the campaign settlement panel; visible UI button wiring remains pending. Facility IDs: 0 farm, 1 lumberyard, 2 quarry, 3 mine, 4 market, 5 pasture.
- Settlement markers now display dedicated facility structures whose scale reflects facility level. Territory inspection shows all six facility levels.
- Facility levels are included in both save-copy and restore-copy data and validated to remain within 0–5.
- Web-game code was not copied wholesale: the Unity campaign already has its own territory, AI, and resource contracts. The existing AI construction priorities were retained and connected to persistent Unity settlement facilities instead of introducing a parallel web-game economy.
- Validation pending in Unity: compile, start a new campaign, inspect a player settlement, invoke the selected-facility construction API from the campaign UI, advance AI hours, and verify save/load preserves all facility levels. Balance values remain prototype tuning.

## Foundation 75 — Settlement construction HUD

- Added a compact in-game campaign HUD with a top resource/economy strip and a settlement-management panel.
- Selecting a player-owned settlement exposes six facility actions: farm, lumberyard, quarry, mine, market, and pasture.
- Each action displays the current facility level and its calculated upgrade costs; unaffordable or max-level actions are disabled, and clicking invokes the existing authoritative upgrade API, which validates ownership, level cap, and available resources before charging the player.
- The HUD is attached automatically by the world bootstrap and uses Unity's built-in IMGUI, avoiding a new UI package dependency. It is an initial functional interface; final visual polish and responsive layout should be reviewed in the Unity editor.
- Added a read-only selected-facility-level accessor to keep UI presentation separate from territory data ownership.
- Added dedicated capital economic-district visuals: upgraded farms, lumberyards, quarries, mines, markets, and pastures now appear as distinct structures around the player's hilltop keep and refresh immediately after a successful capital upgrade.
- Unity editor compilation, interaction, save/load, and screen-resolution testing remain pending; source has not been executed in Unity in this environment.

## Foundation 76 — Settlement fortifications

- Added player settlement upgrades for defensive walls and military works, separate from economic specialist facilities.
- Wall and defensive-work upgrades have escalating wood, stone, iron, and gold costs, a level cap of 10, ownership validation, and affordability checks before resources are deducted.
- Added two defense controls to the settlement HUD. The interface displays levels and costs and disables actions that cannot currently be purchased.
- Fortification levels now affect settlement presentation: owned towns receive progressively taller palisades and watch posts, while defensive works add a barracks/training-yard silhouette.
- The player's capital receives its own reinforced wall towers and military buildings, refreshed after a successful defense upgrade.
- Existing combat already reads territory wall/building levels; the new upgrade actions modify those authoritative values rather than introducing a parallel defense stat.
- Unity editor compilation, combat-balance verification, visual inspection, and save/load regression tests remain pending.

## Foundation 77 — AI fortification investment

- AI sovereigns pursuing military strength now invest in defensive walls and military works at their own settlements before expanding their field army further.
- The territory layer selects an eligible settlement using capital status, settlement tier, prosperity, and current defense level; walls and defensive works share the existing level-10 limits.
- Construction costs use the same escalating resource formulas as player upgrades. AI treasury balances are checked before the territory is changed, and all four material costs are deducted from that nation's economy.
- Upgrades modify the authoritative tile wall/building levels already consumed by combat and settlement visuals; no parallel AI-only defense statistic was introduced.
- AI defense investment runs through the existing StrengthenArmy decision, preserving its recruitment logic when no affordable defense upgrade is available.
- Unity compilation, multi-faction campaign pacing, resource accounting, combat impact, and save/load checks remain pending in the Editor.

## Foundation 78 — settlement garrison recruitment

- AI nations now recruit local garrison companies at their least-defended eligible settlements when pursuing military strength. The same settlement-tier capacity and resource costs apply, and AI food upkeep includes both field forces and all local garrisons.

- Player-owned settlements now recruit local spearmen and archers directly from the selected settlement panel. A recruitment action adds a company of four spearmen or three archers.
- Recruitment consumes food, iron, and gold and is restricted by settlement tier capacity (hamlet 12, town 30, city 60, capital 100 total garrison units).
- Local garrisons remain stored on their territory tiles, so their composition and casualties persist through the existing campaign save/load data and participate in local defense.
- The player food upkeep calculation now includes every spearman and archer stationed across player-owned territory, in addition to the existing field-army upkeep. The HUD shows the selected settlement's garrison and local upkeep.
- AI garrison recruitment and starvation policy are not yet connected; this pass establishes the shared territory recruitment and player economy path first.
- Unity compilation, recruitment UI interaction, upkeep over multiple campaign hours, garrison combat, capacity limits, and save/load checks remain pending in the Editor.

## Foundation 79 — developed garrison capacity and realm military power

- Replaced fixed settlement-tier garrison limits with a shared capacity calculation. Population, prosperity, settlement development, and defensive works add capacity on top of the settlement tier baseline; each tier has a hard cap to prevent small settlements from scaling without limit.
- Player and AI recruitment now call the same territory capacity helper, so the displayed limit and the actual recruitment rule cannot drift apart.
- Added separate realm military summaries: field-army strength remains based on mobile troops, stationed garrison strength is calculated from local spearmen and archers, and fortification rating is reported separately from troop strength.
- The player Military tab now distinguishes the marching field army from settlement garrisons and defensive infrastructure. Garrison troops remain local defenders and are not added to the movable army.
- AI vassal power-ratio calculations now include stationed garrisons, while the existing AI field-army strength value remains available for decisions that specifically concern mobile forces.
- Recruiting a player garrison immediately refreshes hourly food upkeep using the current field-army composition plus all stationed garrisons.
- Existing territory save-copy/restore already carries garrison unit counts and settlement growth/defense fields; this pass adds no parallel persistence fields.
- Unity compilation and in-editor validation remain pending. Verify recruitment at each settlement tier, capacity changes after daily growth and defensive upgrades, garrison-only local defense, field-army movement without garrison transfer, food upkeep immediately after recruitment, AI vassal power comparisons, and save/load persistence.

## Foundation 80 — realm military ranking and frontline garrison casualties

- Added a ranked military comparison to the Military tab. It lists the 12 strongest active factions, with the full active-faction count, and separates field-army power, stationed garrison power, and fortification rating.
- Realm troop power is calculated as mobile field-army strength plus stationed garrison strength. Fortifications remain a separate defensive rating rather than being misleadingly added to troop counts.
- AI border-war declarations now compare total realm power, including garrisons, on both sides. The player's realm power passed into AI diplomacy/war evaluation also includes local garrisons.
- Audited the campaign battle paths: AI-vs-AI frontline battles already combine the defender's local settlement garrison with its field army, then apply battle casualties to the field force and the specific defending tile's garrison. Player frontier defense similarly applies local garrison losses, and applies field-army losses only when the field army is actually within support distance.
- Added exact garrison casualty and survivor counts to campaign battle results. AI-vs-AI battles, AI attacks on the player, and player-initiated assaults/raids/skirmishes now record the actual number of stationed troops lost and remaining at the attacked settlement, in addition to percentage losses.
- Player-initiated assaults, raids, and skirmishes resolve against the target tile's garrison and apply casualties to that tile only. Garrison units are not transferred into the marching army.
- Siege damage continues to reduce the attacked settlement's walls and defensive works; the comparison display reports those works separately.
- Unity compilation, runtime battle validation, and save/load regression checks remain pending. Verify the top-12 ranking against faction ownership, war declaration thresholds with and without garrisons, local-only garrison casualty application, field-army support-distance behavior, and persistence after battle.

## Foundation 81 — strategic AI war target selection

- Replaced the AI's previous "attack the weakest adjacent faction" rule with a deterministic frontier evaluation. Candidate targets are scored using shared border length, realm power ratio, diplomatic relation, target settlement value, and the attacking faction's stable aggression profile.
- AI aggression is derived from the faction ID, so nations retain distinct cautious/aggressive tendencies without rerolling personality every campaign hour or requiring a new save field.
- A candidate must remain an independent sovereign outside the attacker's political root, have no active war, and have no active treaty blocking hostilities. The existing one-active-war-per-faction rule prevents opportunistic AI from opening multiple simultaneous fronts.
- Declaration thresholds now vary by the faction's deterministic aggression profile. Better-developed capitals, cities, population, prosperity, and settlement development increase strategic target value; larger shared frontiers are considered but very wide fronts carry an exposure penalty.
- War decisions now report the selected frontier's border count, relative realm strength, and diplomatic relation in their reason text, including when the AI postpones a declaration. Successful AI declarations copy that strategic rationale into the persistent campaign chronicle.
- AI-vs-AI frontline battle positioning now favors a more valuable border settlement when candidate positions are similarly reachable, while retaining distance as the primary consideration. Existing capital-protection rules remain unchanged.
- No artificial army movement or unsupported war-goal behavior was added: this pass improves target selection and the existing frontline battle-position choice using the territory and campaign army systems already in place.
- Unity compilation and runtime verification remain pending. Test several world seeds and faction counts, confirm stable personality across saves/reloads, ensure vassals and same-root factions are never selected, verify treaty protection and single-front limits, and compare target choices around capitals, cities, and narrow/wide borders.

## Foundation 82 — campaign frontline objectives and conquest scoring

- AI campaign armies now compare candidate border positions using travel distance, settlement value, garrison size, wall level, defensive building level, and loyalty. Distance remains the dominant factor, but when routes are comparable the AI prefers valuable, less-defended weak points instead of repeatedly selecting the most fortified tile.
- The same target evaluation is used by AI-vs-AI campaigns and AI invasions against the player, so both campaign paths seek a practical frontline rather than choosing solely by proximity.
- Successful territorial captures now award additional war score scaled by settlement tier, settlement presence, and capital status. This gives meaningful progress to capturing developed holdings rather than treating every battle result as equal.
- Added a separate territorial war-score operation so conquest rewards do not incorrectly increment the war's battle count a second time. Battle count continues to represent resolved battles only.
- Existing connected-territory capture rules, capital protection, garrison combat, cooldowns, and army retreat/reconciliation remain authoritative.
- Unity compilation and runtime verification remain pending. Validate AI target choices against weak and heavily fortified border settlements, confirm score changes for ordinary tiles/towns/capitals, and ensure each resolved battle increments battle count exactly once.

## Foundation 83 — wartime field-army recovery

- AI strategic goal selection now detects active wars and compares the mobile field army against a settlement-scaled recovery target (36–120 weighted strength). When food reserves are adequate, a damaged army moves back to the military-strengthening priority even if its total realm power remains high from local garrisons.
- The StrengthenArmy decision now rebuilds the mobile field force before adding more static garrisons or fortifications when it is below that recovery target. It recruits an archer company when the infantry ratio needs support, otherwise a spear company, using the existing AI iron/gold recruitment costs.
- Once the field force reaches its recovery target, the existing AI priorities resume: settlement garrisons, defensive works, siege equipment, and broader economic/territorial development remain available.
- Food security remains higher priority: a nation with an active food shortage is not forced to spend scarce reserves on recruitment. Existing field-army and local-garrison upkeep continues to apply each campaign hour.
- This pass uses existing serialized nation force and war state; no new save fields or transient random decisions were introduced.
- Unity compilation and runtime verification remain pending. Test AI armies after severe and minor losses, confirm recovery is faster during active wars, ensure garrison troops do not mask mobile army losses, and verify food-shortage nations prioritize food before recruitment.

## Foundation 84 — deterministic AI economic doctrines

- AI factions now derive a stable economic doctrine from their faction ID using a deterministic hash: agrarian, mercantile, industrial, or martial. The doctrine does not reroll each hour and requires no additional serialized state.
- Goal selection now varies by doctrine. Mercantile factions reach the territorial-expansion milestone later while agrarian factions reach it earlier; military investment targets also vary, with martial factions maintaining the highest mobile-force target.
- When pursuing the existing economy goal, each doctrine gets a distinct first investment: farms for agrarian realms, markets for mercantile realms, and iron mines for industrial and martial realms. Existing balanced investment rules remain as fallbacks when the preferred investment is unavailable or its reserve threshold is not met.
- The doctrine layer does not bypass food security, territory ownership, facility upgrade costs, or active-war field-army recovery from Foundation 83. Doctrine is derived from the persistent faction ID, so save format and faction hierarchy remain unchanged.
- Unity compilation and runtime verification remain pending. Compare multiple AI factions over extended campaigns and confirm doctrine consistency across reloads, facility costs/resource deductions, food-shortage priority, and wartime recovery precedence.

## Foundation 85 — faction-specific field armies and siege investment

- Extended the stable faction doctrine into military recruitment without adding serialized personality fields: agrarian factions maintain dependable spear levies, mercantile factions invest in stronger archer support, industrial factions build battering rams and catapults, and martial factions raise larger cavalry patrols.
- Doctrine-specific mobile-force investment runs after the existing wartime field-army recovery check and before additional static garrison/fortification investment. Food and material affordability checks remain in place, and each branch uses the existing unit costs and upkeep rules.
- Industrial siege equipment uses the existing `PrototypeForce` ram/catapult fields, so it participates in campaign combat snapshots, casualties, weighted military strength, upkeep, and existing save-copy/restore data rather than introducing a disconnected siege inventory.
- Recruitment is bounded by settlement-scaled siege limits, cavalry limits, and doctrine-specific composition thresholds. Existing generic recruitment and defensive investment remain available when the preferred doctrine investment is unavailable.
- No new save fields or campaign data migration were introduced.
- Unity compilation and runtime verification remain pending. Compare the four doctrine compositions over several campaign years, confirm industrial siege units affect battle outcomes, verify cavalry and archers persist through save/load and casualties, and check that food shortages and wartime recovery still take precedence.

## Foundation 86 — siege equipment and fortification damage

- AI field armies now apply additional settlement damage from their existing siege inventory after the normal battle resolution: battering rams contribute wall damage, while catapults contribute wall and defensive-work damage.
- Siege damage is applied to the authoritative territory wall/building levels, so it affects later battles and the existing settlement visuals rather than creating a separate siege-health track.
- Battle results now report additional siege wall and defensive-work damage. Player frontier-defense battles use the same siege calculation for attacking AI armies.
- Damage is capped per battle to prevent large siege inventories from deleting fortifications in a single campaign tick. No new save fields were introduced.

## Foundation 87 — AI field-army withdrawal and regrouping

- In AI-vs-AI wars, an attacking field army withdraws when its weighted mobile strength is below the minimum readiness threshold and is severely outmatched by the opposing field army plus the local garrison.
- A withdrawing army relocates to a friendly holding selected by distance, settlement development, fortifications, and capital status, then enters Regroup with a three-turn cooldown.
- Withdrawal is recorded as a campaign event, not as a resolved battle: it does not add battle count or war score and causes no artificial casualties.
- This is a conservative first-pass retreat rule for AI-vs-AI fronts; player-directed field movement and player-vs-AI defense behavior remain unchanged.

## Foundation 88 — AI war exhaustion and stalemate peace

- AI-vs-AI wars that remain indecisive for 48 campaign hours can now conclude in white peace without transferring territory.
- Wars with a decisive score continue to seek a connected non-capital border transfer. If no safe transfer can be made after 72 campaign hours, the war can end without a forced territorial transfer.
- Peace decisions are deterministic and use the existing war score, declaration turn, and territory-transfer rules. No additional war-state fields or save migration are required.
- Wars involving the player are not automatically ended by this AI exhaustion rule.

## Foundation 89 — doctrine-aware AI diplomacy

- AI treaty preferences now reflect the same stable faction-ID doctrine used by the economic and military systems.
- A mercantile faction lowers the relationship threshold for a trade pact; a martial faction is more cautious about trade and non-aggression agreements but is more willing to form an alliance when both realms share an active enemy.
- Treaty durations, diplomatic relation limits, shared-enemy checks, sovereign eligibility, and existing treaty validation remain unchanged.
- Doctrine is derived deterministically and adds no serialized diplomacy or personality fields.

## Foundation 90 — campaign chronicle for siege and withdrawals

- Campaign battle events now include additional siege wall and defensive-work damage when siege equipment contributes to the assault.
- AI withdrawals are logged as strategic regrouping events rather than being mislabeled as battles.
- Existing peace-resolution events continue to be recorded in the chronicle, so siege progress, tactical withdrawals, conquests, and negotiated endings are visible in the same campaign history.
- Unity compilation, multi-faction runtime balance, siege damage pacing, retreat/recovery cycles, stalemate timing, treaty formation rates, and save/load regression checks remain pending.


## Foundation 91 — terrain-aware campaign army movement

- AI campaign armies now find shortest owned-territory routes while preferring easier terrain when multiple routes have the same number of steps.
- Plains/lowland routes are preferred over forest, highland, and snow routes without allowing armies to cross foreign territory or skip tiles.
- Route selection remains deterministic and uses the existing territory ownership model; no new save fields were added.

## Foundation 92 — practical frontline approach selection

- Border target scoring now includes a terrain approach modifier, so otherwise comparable targets favor more accessible lowland approaches.
- Travel distance remains the dominant factor, while settlement value, garrison strength, walls, defensive works, and loyalty continue to shape target selection.
- This is a local approach preference rather than a full terrain-cost simulation across the entire strategic map.

## Foundation 93 — siege readiness before fortified assaults

- AI attackers now assess whether a heavily fortified border settlement is a sensible assault target.
- Against wall level 4 or higher, an attacker without rams or catapults pauses and regroups when its field strength is below the defender's field strength plus local garrison by the configured readiness margin.
- The army returns to a friendly holding with a longer regroup cooldown, allowing the existing military investment system to build siege equipment before another attempt.
- Existing severe-outmatch withdrawal remains in place; withdrawals do not create battle casualties or war score.

## Foundation 94 — frontier-prioritized AI garrisons

- AI garrison recruitment now prioritizes settlements with more adjacent foreign-owned edges rather than always filling the least-populated garrison first.
- Within comparable exposure, lower garrison totals remain preferred, with modest capital and settlement-tier weighting.
- Recruitment capacity, company sizes, resource costs, and persistent tile-based garrison storage are unchanged.

## Foundation 95 — frontier-prioritized AI fortifications

- AI wall and defensive-work upgrades now account for exposed foreign borders, directing defensive investment toward settlements that are more likely to face an invasion.
- Capital importance, settlement tier, prosperity, and current fortification level remain part of the score.
- Player upgrade behavior and the shared combat-facing wall/building levels are unchanged.
- Unity compilation, campaign runtime balance, route behavior, siege preparation loops, exposed-front defense distribution, and save/load regression checks remain pending in the Editor.


## Foundation 96 — independent campaign army regroup movement

- An army that has completed its own regroup cooldown can resume marching even while its opponent is still recovering.
- Battle resolution still waits until both armies have reached their selected border positions and both cooldowns have expired.
- This avoids freezing an entire front because only one side is recovering, without allowing premature repeat battles.

## Foundation 97 — food reserves before AI war declarations

- Independent AI realms now require a settlement-scaled food reserve before initiating a new offensive war.
- Candidate selection also considers an AI opponent's low food reserves as a limited vulnerability factor, alongside military power, border width, strategic value, and diplomatic relations.
- Player realms are not assigned inferred food values; the AI does not use hidden player food data for target scoring.

## Foundation 98 — battle-exhaustion peace timing

- AI stalemate peace timing now responds to accumulated battle count.
- Wars with repeated battles can conclude earlier than quiet stalemates, while low-intensity wars retain the longer baseline duration.
- Decisive wars and wars involving the player retain their existing peace-resolution rules.

## Foundation 99 — siege-aware frontline selection

- Border target scoring now adds a readiness penalty to heavily fortified settlements when the attacking AI has no rams or catapults.
- The penalty is a preference, not a hard prohibition; actual assault readiness and withdrawal checks remain authoritative at the selected battle tile.
- Siege equipment, target defenses, terrain approach, distance, and settlement value now all contribute to frontier selection.

## Foundation 100 — casualty-scaled field army recovery

- Post-battle army cooldowns now scale with each side's casualty ratio.
- Attacking armies also receive a modest additional recovery delay when siege operations damage walls or defensive works.
- Recovery remains bounded, deterministic, and stored in the existing army cooldown field, so no new save data is required.
- Unity compilation, long-running campaign balance, AI food-reserve tuning, peace timing, and save/load regression checks remain pending in the Editor.

## Foundation 101 — defeated sovereign submission

- Added a postwar submission path for decisive AI-vs-AI victories. After a safe border holding is transferred in a negotiated AI peace, the victor may accept the defeated independent realm as a vassal when war score is at least 35 and normal rank capacity and acceptance rules permit it.
- The defeated realm remains a distinct faction with its own territory and administration; this changes political allegiance only. Player realms are not automatically subordinated by this rule.
- Submission starts with generous tribute and modest discontent to represent negotiated surrender rather than immediate harsh occupation.

## Foundation 102 — postwar vassalization and realm consolidation

- Connected decisive AI peace resolution to the faction hierarchy. A successful territorial settlement can now lead to vassal submission, while white peace and player-involved wars retain their prior behavior.
- The outcome is deterministic and respects independence, ruler rank, direct-vassal capacity, and the existing acceptance score. If the victor cannot legally accept another vassal, the defeated realm remains independent.

## Foundation 103 — adaptive AI tribute policy

- AI overlords now respond to a subordinate's discontent: at 40 or more they switch to Generous tribute, and once discontent recovers to 15 or less they return to Standard.
- This creates a feedback loop using the existing vassal discontent and policy fields. It does not add serialized state or override player-controlled tribute policies.

## Foundation 104 — sovereignty and hierarchy capacity reconciliation

- AI factions with no remaining territorial holdings are reconciled as eliminated after campaign simulation. Their wars and campaign armies are closed/removed, and their direct vassals are released by the existing elimination rules.
- When an overlord's ruler rank falls and its legal vassal capacity shrinks, excess direct vassals are released deterministically, prioritizing the most discontented subordinate. This prevents rank progression and hierarchy save validation from disagreeing about legal capacity.
- The player faction is excluded from automatic zero-territory elimination and retains its existing endgame handling.

## Foundation 105 — postwar and vassal-strike chronicle

- Campaign history now records AI vassal strike tribute refusals with the current discontent value.
- Decisive AI peace entries include whether the defeated realm submitted as a vassal and the resulting acceptance score. Final-territory losses are recorded as sovereign extinction events.
- Unity compilation, multi-year AI diplomacy balance, rank-capacity transitions, elimination timing, and save/load regression checks remain pending in the Unity Editor.

## Foundation 106 — sovereign treaty authority

- External non-aggression, trade, and alliance treaties now require both signatories to be independent rulers. Vassals remain part of their overlord's political realm and cannot independently bind that realm through a sovereign treaty.
- Existing same-root protection remains as a second validation layer.

## Foundation 107 — paced diplomatic relationship drift

- Passive border goodwill now changes at a controlled interval instead of every simulated hour: adjacent peaceful neighbors gain one relation point per six turns.
- Active enemies lose two points per six turns. Remote, treaty-free rivals gradually lose one point per 24 turns.
- Every drift updates the existing interaction timestamp, preventing rapid repeated drift and avoiding new save fields.

## Foundation 108 — political integration of treaty networks

- When two formerly independent signatories enter the same political realm through vassalization, their sovereign treaty is retired and its relation score receives a small integration bonus.
- The change is chronicle-visible and uses the existing political-root hierarchy.

## Foundation 109 — postwar diplomatic consequences

- Concluding peace now records a diplomatic relationship consequence. Costly wars cause stronger relation damage based on battle count; white peace causes a smaller diplomatic chill.
- Existing treaties between former belligerents end when peace is concluded. Both AI peace and player peace paths are connected.

## Foundation 110 — campaign diplomacy chronicle

- The campaign chronicle records political treaty integration and peace-related diplomatic outcomes.
- All changes reuse existing serialized relation fields; no new save schema fields were introduced.
- Unity Editor compilation, long-run diplomatic balance, save/load regression, and AI-vs-player treaty tests remain pending.


## Foundations 111–115 — AI realm cohesion and vassal autonomy

- 111. Refresh AI vassal power balance from current controlled-settlement counts instead of leaving accession-time strength ratios stale.
- 112. AI overlords respond to rising vassal discontent by switching to Generous tribute at 55 discontent, then return to Standard only after it falls to 20 or below.
- 113. A severely discontent AI vassal can regain independence peacefully when its AI overlord's current territorial strength falls below 0.8 of the vassal's strength and discontent is at least 85.
- 114. The autonomy check is restricted to AI-to-AI relationships; player vassal rules and player sovereignty remain under the existing player-facing flow. Existing sovereign submission and rank-capacity systems continue to handle later reunification.
- 115. Every policy change and peaceful release is written to the campaign chronicle. Eliminating an overlord continues to release its direct vassals through the existing hierarchy cleanup.
- No new serialized fields were added; all calculations derive from existing hierarchy, holdings, prestige, tribute policy, and discontent fields.
- Static source checks only. Unity compilation, save/load validation, and runtime campaign playtesting remain pending.


## Foundations 116–120 — internal realm influence and political balance

- 116. Added a deterministic political-influence score derived from settlements, regions, prestige, ruler rank, and direct vassal count.
- 117. Added realm-wide influence aggregation across the complete political-root hierarchy, including nested vassals.
- 118. AI vassal autonomy now considers relative political influence as well as settlement counts. A highly discontented vassal can secure independence when its influence exceeds its overlord by 15% or more, even if raw settlement counts alone would not trigger release.
- 119. When an overlord exceeds its vassal capacity, the existing highest-discontent release priority remains; ties now release the lower-influence vassal first.
- 120. Peaceful independence chronicle entries include the relative influence ratio and total realm influence at the time of release.
- All scores are derived from existing faction fields; no new serialized state was introduced. Player vassal behavior remains unchanged.
- Static source checks only. Unity compilation, save/load validation, and runtime campaign playtesting remain pending.


## Foundations 121–125 — sovereign war authority and realm membership

- 121. Added hierarchy queries for sovereign status, same-realm membership, and all living members of a political realm. These queries derive from the existing overlord chain and add no serialized state.
- 122. External war declarations now require both sides to be independent sovereign rulers. A vassal cannot be selected as a separate diplomatic/war target; its political realm is represented by its sovereign root.
- 123. War validation uses the hierarchy's shared same-realm query, preventing a declaration against another member of the same overlord chain, including nested vassals.
- 124. AI war target validation uses the same sovereign eligibility rule through the central declaration gate, while existing AI candidate filtering remains intact.
- 125. Existing faction identity, territory ownership, vassal autonomy, and war records are preserved. No additional serialized war participants or save migration were introduced.
- Static source checks only. Unity compilation, player UI messaging for invalid vassal targets, multi-level vassal war scenarios, and save/load regression tests remain pending.


## Foundations 126–130 — realm-scale AI war assessment

- 126. AI war assessment now resolves border contacts through political roots, so a sovereign realm can recognize an adjacent territory held by a nested vassal as an enemy frontier.
- 127. Attacking and defending military estimates aggregate mobile forces and garrisons across all living members of each political realm.
- 128. AI war-declaration food checks aggregate the food reserves of the realm's AI members and scale the reserve threshold to the combined settlement count.
- 129. Strategic target value and shared-border width now include all holdings within the target political realm, rather than only the sovereign's personally owned tiles.
- 130. AI war declarations and postponement reasons report combined realm power and realm frontier values. The existing war record remains one sovereign-versus-sovereign record; no duplicate vassal wars or new serialized fields were introduced.
- Static source checks only. Unity compilation, nested-vassal border scenarios, combined reserve tuning, campaign battle dispatch, and save/load regression tests remain pending.


## Foundations 131–135 — realm-level war access and reporting

- 131. Added a hierarchy-aware active-war lookup that resolves any living faction to its sovereign political root and finds that realm's single active war record.
- 132. Added opponent resolution for vassal members, so subordinate-state systems can identify the realm-level enemy without creating duplicate wars.
- 133. Added realm-aware battle and territorial war-score entry points. Events attributed to a vassal can be credited to the correct sovereign war record.
- 134. Added realm-aware peace negotiation routing. A request originating from a subordinate resolves to the two sovereign signatories before using the existing safe territorial settlement rules.
- 135. The player war-status summary now reports the political realm's active wars. Existing exact-faction methods remain available for compatibility; no new serialized fields were introduced.
- Static source checks only. Unity compilation, nested-vassal peace authorization, duplicate score prevention, player UI verification, and save/load regression remain pending.


## Foundations 136–140 — vassal levy dispatch and battle losses

- 136. Implemented the missing AI vassal dispatch and casualty-resolution routines used by the campaign battle loop.
- 137. Eligible AI vassals in the active sovereign war contribute a bounded share of their existing army to the realm battle. Nested vassals are included; independent factions, eliminated factions, and player-controlled factions are excluded from this AI dispatch path.
- 138. Contribution size responds to vassal discontent: content vassals commit a larger levy, while highly discontent vassals limit their contribution.
- 139. Dispatch losses are deducted from the contributing vassal's persistent military roster, while survivors remain with that vassal. No duplicate army inventory or new save fields are created.
- 140. Vassal siege equipment and troop strength are included in the assault readiness and fortified-target checks, preventing the sovereign army from withdrawing when its realm levy makes the assault viable.
- Static source checks only. Unity compilation, nested vassal support, repeated-battle depletion, and save/load verification remain pending.


## Foundations 141–145 — player and nested-vassal levy access

- 141. Exposed the shared vassal levy preparation and casualty routines as campaign-system APIs, matching the existing player battle integration points as well as AI-vs-AI combat.
- 142. Player-controlled sovereigns can now call eligible nested vassals, not only direct vassals, when the existing rank and campaign conditions are met.
- 143. Player and AI battles use the same contribution sizing and persistent casualty deductions, avoiding separate levy rules for the two combat paths.
- 144. The dispatch routine validates that each contributor belongs to the correct active sovereign war before adding troops.
- 145. Existing force snapshots and faction military rosters remain the source of truth; no duplicate campaign army inventory or save schema changes were added.
- Static source checks only. Unity compilation, player battle UI flow, nested vassal levy availability, and repeated dispatch/casualty testing remain pending.


## Foundations 146–150 — realm levy integration and campaign chronicle

- 146. Battles on the player frontier now dispatch levies from both the attacking AI realm and the defending player realm. Eligible player vassals reinforce the defense, while enemy vassals reinforce the assault; both sides suffer persistent losses from the same casualty ratios.
- 147. Levy eligibility now recognizes either side of the sovereign war record, allowing vassals to reinforce an attacking or defending realm.
- 148. Battle results carry the identities of participating vassal factions alongside the existing support count.
- 149. Campaign chronicle entries identify which vassals supplied levies in both AI wars and attacks against the player.
- 150. Player garrison casualties are calculated only from the actual tile garrison, preventing surviving vassal troops from being accidentally duplicated into the garrison roster. Vassal survivors remain in their own faction armies.
- Static source checks only. Unity compilation, player/AI battle tests, nested vassal support, casualty accounting, and save/load regression remain pending.


## Foundations 151–155 — vassal levy food reserves and campaign ration costs

- 151. Vassal levy dispatch now protects a settlement-scaled minimum food reserve. A vassal with insufficient food does not empty its stores merely to support a battle.
- 152. Requested levy size is reduced proportionally when the vassal cannot afford the full mobilized force while preserving its food reserve.
- 153. Each dispatched levy receives a deterministic ration cost based on the number of troops committed. The cost is charged when battle casualties are applied, so a force that only passes readiness checks or withdraws before combat is not charged.
- 154. Battle results now expose total vassal ration expenditure across both sides, including player-frontier battles. The existing per-vassal food inventory remains authoritative; no new persistent campaign resource ledger was added.
- 155. Campaign chronicle entries report levy ration expenditure alongside participating vassal identities, making the economic cost of realm-wide mobilization visible.
- Static source checks only. Unity compilation, food-reserve tuning, repeated battle accounting, and save/load regression tests remain pending.


## Foundations 156–160 — policy-aware vassal mobilization and war strain

- 156. Vassal levy size now follows the existing tribute-policy mobilization rates. Generous, standard, and harsh policies produce distinct commitment levels, capped to prevent a single vassal from surrendering an excessive share of its standing army.
- 157. Loyalty modifies the policy-based levy. Restless and disloyal vassals contribute less, while a vassal already in the rebellion state is not mobilized for its overlord.
- 158. Battle resolution records the actual number of vassal troops lost by each dispatch, separately from sovereign field-army and local-garrison losses.
- 159. Vassal battle casualties increase that vassal's discontent in proportion to losses. This feeds into the existing autonomy, tribute refusal, and rebellion rules on subsequent campaign hours.
- 160. AI wars and attacks on the player's frontier now report vassal casualties in the campaign chronicle alongside levy ration expenditure. Existing faction rosters and vassal records remain authoritative; no new persistent save schema was introduced.
- Static source checks only. Unity compilation, casualty rounding, player-vassal autonomy response, repeated-battle behavior, and save/load regression tests remain pending.


## Foundations 161–165 — sovereign treaty continuity

- 161. Diplomatic treaty reconciliation now validates both signatories against the current political hierarchy before preserving a treaty.
- 162. A treaty ends when either signatory becomes a vassal, because subordinate factions no longer hold independent authority to maintain external sovereign treaties.
- 163. Treaties between factions absorbed into the same political realm are also terminated, preserving the rule that a realm does not maintain external sovereign treaties with itself.
- 164. Relations involving eliminated or missing signatories are removed from the active diplomacy collection, preventing stale treaty records from surviving faction removal.
- 165. Treaty termination updates the relation interaction turn and applies the existing reconciliation adjustment. No new persistent treaty fields were introduced.
- Static source checks only. Unity compilation, treaty expiry ordering, vassalization during active treaties, and diplomacy save/load regression remain pending.


## Foundations 166–170 — sovereign war lifecycle reconciliation

- 166. Added a campaign-level reconciliation pass for active wars whose original signatories no longer exist or are no longer independent sovereigns.
- 167. A war is closed as a white peace if a signatory is eliminated, becomes a vassal, or otherwise loses sovereign status; a subordinate cannot remain an independent war party.
- 168. Active wars between factions that enter the same political realm are also closed, preventing a realm from remaining at war with itself.
- 169. The campaign hour loop runs this check after hierarchy capacity and realm-stability reconciliation, so political changes are applied before subsequent diplomacy and battle processing.
- 170. Reconciliation produces chronicle messages and uses existing war outcome fields; no new serialized war state was added.
- Static source checks only. Unity compilation, mid-war vassalization, elimination, and campaign save/load regression remain pending.


## Foundations 171–175 — nested realm overview

- 171. The player realm summary now enumerates every living member returned by the political-root hierarchy, not only direct vassals.
- 172. Nested vassals display indentation based on their overlord chain, preserving the visible political structure.
- 173. Each listed vassal reports its current loyalty state, discontent, tribute policy, military strength, and owned land.
- 174. Direct-vassal capacity remains separately displayed against the player's current ruler-rank limit; nested vassals do not incorrectly consume direct-vassal slots.
- 175. The summary reads existing hierarchy and faction rosters without introducing duplicate realm membership or save data.
- Static source checks only. Unity UI layout, long hierarchy readability, and nested realm display remain pending.


## Foundations 176–180 — realm war visibility

- 176. The player political overview now includes the realm's sovereign-level active war summary, rather than requiring the player to inspect a vassal's individual status.
- 177. Players ruling as a vassal see the same realm war summary for their overlord's sovereign wars.
- 178. The overview keeps direct-vassal capacity separate from the total nested realm membership count.
- 179. A realm with no vassals still displays its current war status, so military diplomacy is not hidden by an empty hierarchy.
- 180. War visibility is sourced from the existing hierarchy-aware war summary API and does not create a second war list or save state.
- Static source checks only. Unity UI layout, long war-summary clipping, and in-game readability remain pending.


## Foundations 181–185 — dynamic sovereign campaign armies

- 181. Campaign army records are reconciled against the live political hierarchy at the start of each campaign battle hour.
- 182. Armies belonging to eliminated factions, player-controlled factions, or factions that have become vassals are removed from the sovereign field-army roster; their national troop inventories remain intact.
- 183. A faction that regains independence receives a new campaign army anchored at its capital or first remaining owned tile, allowing it to participate in later sovereign wars.
- 184. Armies without an active realm war clear stale targets, return to a defensive order, and relocate to owned territory if their previous tile changed hands.
- 185. The roster is reconciled before active war movement, so new sovereigns and political changes are reflected in the same campaign-hour battle phase. No duplicate troop inventory or new save fields were introduced.
- Static source checks only. Unity compilation, independence restoration, captured-capital fallback, and army movement regression remain pending.


## Foundations 186–190 — postwar submission and autonomy terms

- 186. Defeated-vassal submission is no longer restricted to AI overlords; an independent player sovereign can also receive a defeated faction through the same rank, capacity, and acceptance rules.
- 187. A decisive player victory with at least 35 relative war score can trigger a postwar submission attempt when peace is concluded, including peace with a border transfer.
- 188. Victory score determines the defeated faction's starting discontent: overwhelming victories establish lower initial unrest, while narrow submissions begin with more autonomy pressure.
- 189. The new vassal retains its own faction and army roster; submission changes political hierarchy and vassal terms rather than transferring or duplicating troops.
- 190. Successful player submissions are recorded in the campaign chronicle and faction progress is synchronized immediately.
- Static source checks only. Unity compilation, player peace UI feedback, vassal-capacity rejection, and postwar hierarchy save/load remain pending.


## Foundations 191–195 — campaign political integrity diagnostics

- 191. Added a runtime hierarchy integrity scan for empty or duplicate faction IDs, broken overlord links, invalid vassal terms, eliminated factions retaining political links, and cyclic ancestry.
- 192. Added a campaign diagnostics summary that reports hierarchy integrity, territory-roster consistency, active and invalid sovereign wars, and campaign army roster size.
- 193. The diagnostics read current campaign objects directly and do not mutate political relationships or silently repair state.
- 194. Existing territory-to-hierarchy consistency checks are reused, avoiding a second implementation of faction roster validation.
- 195. Diagnostics are exposed through a public summary API for future debug UI and regression testing; no additional serialized state was introduced.
- Static source checks only. Unity compilation, intentionally corrupted hierarchy fixtures, territory mismatch reporting, and runtime diagnostics UI remain pending.


## Foundations 196–200 — realm warfare integration and regression safeguards

- 196. Integrated policy-aware levy commitments, food-reserve protection, persistent casualty deductions, and post-battle vassal discontent across AI wars and player-frontier battles.
- 197. Updated the player-triggered levy casualty API to use the same hierarchy-aware discontent consequences as automated campaign battles.
- 198. Player peace resolution now identifies the ended war regardless of whether the player was the attacker or defender, and applies decisive-victory submission checks using the player's relative war score.
- 199. Completed cross-system source checks for campaign army, hierarchy, diplomacy, war reconciliation, player bootstrap integration, and progress documentation. All inspected C# files have balanced braces and all vassal casualty call sites use the updated hierarchy-aware signature.
- 200. Exposed campaign diagnostics for political hierarchy integrity, territory roster consistency, invalid active wars, and campaign army count. The 151–200 realm warfare milestone is documented; Unity compilation and in-editor gameplay regression remain mandatory before treating the systems as verified.
- Static source checks only. Unity compilation, full campaign playthrough, player/AI peace edge cases, repeated vassal mobilization, and save/load regression remain pending.


## Foundations 201–205 — safer vassal levy composition and casualty accounting

- 201. Vassal mobilization now reserves a minimum weighted military strength for home defense based on the vassal's settlement count before calculating the deployable levy.
- 202. If the policy and loyalty levy exceeds the available field strength, each troop category is scaled down proportionally; the existing food-reserve affordability check is then applied to the reduced force.
- 203. Siege engines are not dispatched as a stand-alone levy when no spearmen, archers, or cavalry accompany them, preventing siege-only support from entering ordinary field engagements.
- 204. Battle casualties are rounded once against the total dispatched headcount, then distributed across troop categories by largest fractional remainder. This prevents per-category rounding from reporting more casualties than the levy actually contained.
- 205. The exact category losses are deducted from the vassal's persistent troop roster, and the resulting total continues to drive its post-battle discontent increase.
- Static source checks only. Unity compilation, edge cases with tiny troop categories, reserve balance tuning, and repeated battle/save-load tests remain pending.


## Foundations 206–210 — campaign army roster integrity

- 206. Campaign-hour reconciliation now removes duplicate army records for the same faction, keeping a single sovereign field-army entry.
- 207. Campaign armies are removed when their faction no longer owns any territory; a later return to independent sovereignty with owned land allows the normal roster reconciliation to recreate the army.
- 208. Added a read-only army integrity scan for null records, duplicate or empty faction IDs, non-sovereign owners, and armies positioned on tiles not owned by their faction.
- 209. The campaign diagnostics summary now includes army integrity findings alongside political hierarchy and territory consistency checks.
- 210. Army cleanup remains separate from national troop inventories: removing an invalid field-army record does not delete the faction's persistent soldiers or change its political status.
- Static source checks only. Unity compilation, duplicate-save fixtures, landless faction recovery, and campaign army save/load regression remain pending.


## Foundations 211–215 — AI war-front capacity

- 211. War declarations now check whether an AI sovereign already has an active campaign war before accepting another front.
- 212. The same restriction applies to an AI defender, preventing two unrelated sovereigns from assigning incompatible simultaneous fronts to its single campaign army.
- 213. Player sovereigns remain exempt from the AI single-front restriction because player defense is resolved through the player frontier and garrison flow rather than a single AI field-army record.
- 214. Campaign diagnostics now count legacy saves where an AI faction is already committed to multiple active wars and report the excess as AI front overload.
- 215. Existing wars are not silently deleted or rewritten by the diagnostic; only new unsupported AI war declarations are blocked. Static source checks only; Unity compilation and multi-front campaign regression remain pending.


## Foundations 216–220 — deterministic AI war-front scheduling

- 216. AI-vs-AI campaign resolution now verifies that each active war is the primary active war returned for both sovereign participants before moving or fighting their armies.
- 217. If an older save contains overlapping AI wars, only the first registered active war shared by both sovereigns receives the single field-army assignment.
- 218. Other legacy wars remain active and visible rather than being silently canceled; they wait until the sovereigns' primary front is concluded.
- 219. The scheduling check occurs before army lookup, movement, siege preparation, and battle resolution, preventing one army from being used in multiple simultaneous battles.
- 220. Player-frontier defense remains independently processed, so separate AI attackers can still pressure the player's borders without requiring multiple AI field-army records for one faction.
- Static source checks only. Unity compilation, legacy multi-war save fixtures, queue progression after peace, and player multi-attacker regression remain pending.


## Foundations 221–225 — war exhaustion follows the active front

- 221. AI peace evaluation now uses the same primary-front ownership check as AI campaign army movement and battle resolution.
- 222. A legacy queued war cannot independently trigger an AI peace decision while either sovereign is committed to an earlier active front.
- 223. War-score settlements, safe border-transfer attempts, and war-exhaustion peace remain unchanged for the primary active front.
- 224. This prevents a dormant legacy war from ending through battle-count or duration thresholds while its armies are engaged elsewhere.
- 225. The campaign now uses one consistent primary-war selection rule for AI war movement, battle resolution, and AI peace evaluation. Static source checks only; Unity compile and queued-war progression tests remain pending.


## Foundations 226–230 — immediate war cleanup after autonomous vassalage

- 226. The campaign hour now tracks whether an autonomous AI vassal offer was accepted and changed the political hierarchy.
- 227. If an AI sovereign becomes a vassal through that offer, active wars are reconciled again immediately in the same campaign hour.
- 228. This closes wars whose signatories just lost sovereign status before campaign army movement or player-frontier battle processing can use stale war records.
- 229. The second reconciliation is conditional on an accepted vassal offer, avoiding redundant scans on ordinary hours.
- 230. Diplomacy relation reconciliation still follows the hierarchy change, keeping treaty and war cleanup aligned in the same turn. Static source checks only; Unity compilation and autonomous vassal-offer war-transition tests remain pending.


## Foundations 231–235 — player-frontier primary-war scheduling

- 231. AI attacks against the player's frontier now verify that the attacking AI sovereign's war is its primary active campaign front.
- 232. If an AI faction is already committed to an earlier AI-vs-AI war, its later player-frontier war waits instead of reusing the same field army in parallel.
- 233. The player's own sovereign may still face multiple independent AI attackers in the same campaign period because each attacker has its own field army.
- 234. Once an earlier AI war concludes, the queued player-frontier war becomes eligible automatically through the existing ordered active-war lookup.
- 235. AI-vs-AI battles, AI peace decisions, and AI attacks on the player now share the same primary-front scheduling rule. Static source checks only; Unity compilation and multi-front transition playtests remain pending.


## Foundations 236–240 — queued-front diagnostics

- 236. Campaign diagnostics now count active wars that are waiting because one or both AI sovereigns are assigned to an earlier primary front.
- 237. Queued wars are reported separately from invalid sovereign wars and from the excess active-front count on AI factions.
- 238. Player participation is excluded from the AI queue test on the player side, preserving legitimate multiple independent AI attacks against the player.
- 239. The diagnostics summary now exposes active wars, invalid wars, AI front overload, and queued war count in one compact report.
- 240. Queue diagnostics are read-only and do not change war order, war score, or peace state. Static source checks only; Unity UI readability and multi-front diagnostics remain pending.


## Foundations 241–245 — player border-peace submission parity

- 241. Fixed a missing integration path: player peace without a territorial transfer already attempted defeated-vassal submission, but player peace with a border transfer did not.
- 242. Border-transfer peace now passes the concluded war record through the same relative-score submission check as ordinary peace.
- 243. The same acceptance, rank, direct-vassal capacity, adjacency, and autonomy terms are used for both player peace routes.
- 244. Successful submission continues to record the political change and synchronize AI faction progress; unsuccessful submission leaves the defeated faction independent.
- 245. This closes the behavior gap between the two player peace actions. Static source checks only; Unity compilation and both peace-route gameplay tests remain pending.


## Foundations 246–250 — player peace record consistency

- 246. Replaced duplicated ended-war lookup loops in ordinary and border-transfer player peace with one shared helper.
- 247. The helper requires the war to be inactive and its ended turn to match the current campaign turn, preventing an older peace record against the same target from being mistaken for the newly concluded war.
- 248. Both peace routes now use the exact same record selection before applying submission, diplomacy conclusion, and chronicle updates.
- 249. The lookup supports either war direction, so player victory and player defeat resolve the correct relative war score.
- 250. Foundations 201–250 are documented. Static source checks only; Unity compilation, player peace routes, queued AI wars, and full campaign save/load regression remain pending.



## Foundations 251–255 — decisive player submission validation

- 251. Postwar vassal submission now verifies that the concluded war contains the exact PLAYER/target pair in either attacker or defender position; unrelated same-turn war records cannot be applied to the target.
- 252. Submission processing requires an inactive war whose end turn matches the current campaign turn, preserving the shared peace-record lookup contract.
- 253. A positive relative score is no longer sufficient by itself: the stored war outcome must explicitly identify PLAYER as the victorious side.
- 254. Relative score is derived only after validating the signatory direction, preventing a reversed or malformed war record from granting submission eligibility.
- 255. Peace chronicle entries now explain when a defeated faction remains independent because victory score or vassal acceptance conditions were insufficient. Static source checks only; Unity compilation, both peace routes, submission rejection cases, and campaign save/load regression remain pending.


## Foundations 256–260 — accurate queued-front diagnostics

- 256. The campaign diagnostics now classify each active war's sovereign validity once before calculating queue and overload statistics.
- 257. Wars with eliminated, subordinate, missing, or same-realm signatories are counted as invalid and excluded from queued-front totals.
- 258. Invalid wars are also excluded from AI front-overload aggregation, preventing corrupt legacy records from inflating the number of supposedly competing AI armies.
- 259. Valid active wars retain the existing primary-front comparison, so legitimate legacy overlaps remain visible as queued wars without being mutated by diagnostics.
- 260. The active-war total still includes every active record, while invalid, queued, and overloaded counts now describe distinct conditions. Static source checks only; Unity compilation and corrupted-save diagnostic fixtures remain pending.


## Foundations 261–265 — queued war visibility in realm diplomacy

- 261. The hierarchy-aware realm war summary now marks wars waiting behind another active AI front with an explicit QUEUED label.
- 262. Queue status is determined from the same primary active-war lookup used by campaign movement and peace evaluation.
- 263. The summary checks both the displayed realm sovereign and its opponent, so an AI realm's own queued war is identified as well as a queued AI opponent facing the player.
- 264. Player sovereigns remain exempt from the AI single-front queue label, preserving visibility of multiple independent AI attacks against the player's realm.
- 265. War scores and opponent identities remain unchanged; this is a read-only presentation annotation and does not alter scheduling or war records. Static source checks only; Unity compilation and long multi-war UI readability remain pending.


## Foundations 266–270 — consistent AI postwar submission

- 266. Extracted AI defeated-vassal submission into one shared postwar helper that validates the concluded war and its victorious side.
- 267. AI victories resolved through a safe border transfer continue to use the same 35-point decisive-victory threshold and hierarchy acceptance rules.
- 268. AI victories that conclude after a prolonged war without a transferable border tile now also attempt submission when their score is decisive.
- 269. The helper derives winner and loser from the attacker's signed war score, then verifies the stored attacker/defender victory outcome before changing hierarchy.
- 270. Campaign chronicle summaries now include both successful AI submissions and explicit reasons a defeated faction remained independent. Static source checks only; Unity compilation and AI peace/submission gameplay tests remain pending.


## Foundations 271–275 — immediate war cleanup after AI peace vassalage

- 271. The campaign hour now performs a sovereign-war reconciliation pass after AI peace evaluation concludes one or more wars.
- 272. This catches additional active wars whose signatory became a vassal through the just-completed AI submission, rather than leaving those wars active until the next campaign hour.
- 273. The pass runs before war-conclusion diplomacy processing and before campaign army movement, preventing stale subordinate war parties from reaching later phases.
- 274. Ordinary AI peace without a hierarchy change remains safe: the reconciliation pass only closes wars whose signatories are no longer sovereign or whose sides now share a realm.
- 275. Cleanup events are added to the campaign chronicle and existing war records are reused. Static source checks only; Unity compilation and multi-war AI submission regression remain pending.


## Foundations 276–280 — queued war save/load continuity

- 276. Removed the restore-time rule that rejected every campaign save containing more than one active war per faction.
- 277. This aligns save validation with the campaign's existing deterministic queue scheduler, which intentionally supports legacy overlapping wars while assigning each AI sovereign only its primary front at a time.
- 278. Multiple independent AI wars against the player can now also survive restore; the player is not incorrectly treated as a single-front AI army.
- 279. Duplicate active war pairs, missing signatories, invalid score ranges, invalid outcomes, and impossible concluded-war end turns remain rejected.
- 280. War list order is preserved during restore, retaining the deterministic primary-front ordering used by campaign movement and peace evaluation. Static source checks only; Unity save/load round trips and legacy multi-front fixtures remain pending.


## Foundations 281–285 — resilient primary-front selection

- 281. Primary-war lookup now ignores active records whose attacker or defender is no longer an independent sovereign.
- 282. Wars between signatories that have entered the same political realm are also skipped during primary-front selection.
- 283. A stale invalid record can therefore no longer mask a later valid queued war before the normal campaign reconciliation pass runs.
- 284. The lookup still preserves saved war-list order among valid wars, keeping deterministic queue priority intact.
- 285. This hardens post-load and mid-turn scheduling without deleting or mutating invalid records; the existing reconciliation pass remains responsible for formally concluding them. Static source checks only; Unity compilation and stale-save queue transition tests remain pending.


## Foundations 286–290 — distinguish invalid and queued realm wars

- 286. Realm war summaries now classify stale active wars with invalid signatories separately from legitimate queued fronts.
- 287. Wars involving a non-sovereign signatory or two factions already in the same realm display INVALID / PENDING CLEANUP instead of QUEUED.
- 288. Only valid sovereign conflicts use the primary-front lookup to determine the QUEUED annotation.
- 289. The summary continues to display the recorded opponent and relative score, preserving useful context while reconciliation is pending.
- 290. This keeps the political overview consistent with campaign diagnostics and primary-front scheduling without changing war state. Static source checks only; Unity compilation and in-game summary readability remain pending.


## Foundations 291–295 — war record integrity diagnostics

- 291. Added a read-only campaign war-record integrity scan covering null records and invalid or self-referencing signatory IDs.
- 292. The scan checks declared turn, battle count, signed war-score bounds, and recognized outcome values.
- 293. Active records are checked for ongoing outcomes and duplicate active signatory pairs, while concluded records must end no earlier than their declaration.
- 294. Campaign diagnostics now include these war-record findings alongside hierarchy, army, territory, and sovereign-war counts.
- 295. The scan reports corruption without mutating or deleting records; restore-time validation remains in place as the load rejection boundary. Static source checks only; Unity compilation and deliberately corrupted runtime fixtures remain pending.


## Foundations 296–300 — realm warfare integration audit

- 296. Cross-checked player peace, border-transfer peace, and AI peace so decisive submission uses the concluded war's verified winner, relative score, and existing vassal acceptance rules.
- 297. Cross-checked sovereign war cleanup after autonomous vassal offers and AI postwar submissions; newly subordinate signatories are reconciled before later campaign army processing.
- 298. Cross-checked primary-front scheduling, queued-war visibility, invalid-war classification, and restore behavior; valid legacy overlaps remain ordered while invalid records cannot mask the next valid front.
- 299. Integrated war-record structural findings into the campaign diagnostics alongside hierarchy, territory, and campaign army integrity checks.
- 300. Completed static integration checks across bootstrap, war system, campaign army, faction hierarchy, and progress documentation. All inspected C# files have balanced braces and the expected integration points are present. Unity compilation, save/load round trips, and full in-editor campaign regression remain unverified and are still required.


## Foundations 251–255 — deterministic sovereign front priority

- 251. Reworked primary-war selection to choose the earliest declared valid active war for each sovereign realm.
- 252. Equal-turn wars now use a stable signatory key as a tie-breaker, avoiding dependence on incidental list ordering.
- 253. Added a sorted queued-war query that excludes the primary front and invalid/same-realm records.
- 254. Added direct access to the next queued war and a faction's one-based queue position.
- 255. Added a faction-level war queue summary showing the primary opponent, queued opponents, and next scheduled opponent. Static source checks only; Unity compilation and runtime ordering tests remain pending.

## Foundations 256–260 — queue observability

- 256. Added a sovereign queue-slot count so queued fronts can be distinguished from unique war records.
- 257. Added oldest queued-front age in campaign hours.
- 258. Campaign diagnostics now report queue slots and the oldest queued war age alongside active, invalid, overloaded, and queued war counts.
- 259. Added a queue-order integrity scan that verifies primary/queued ordering against the deterministic turn and signatory tie-break.
- 260. Integrated queue-order findings into campaign diagnostics without mutating active war records. Static source checks only; multi-front runtime scenarios remain pending.

## Foundations 261–265 — queued-front inspection APIs

- 261. Added a single-call API for retrieving the next queued front for a sovereign.
- 262. Added an opponent-specific queue-position lookup for campaign UI and future diplomacy screens.
- 263. Queue queries consistently resolve vassal faction IDs to their current political root.
- 264. Faction war summaries distinguish invalid records and queued fronts while preserving relative war-score signs.
- 265. The bootstrap queue summary now exposes the next queued opponent without requiring UI code to inspect raw war records. Static source checks only; UI hookup remains pending.

## Foundations 266–270 — diplomacy war-conclusion idempotency

- 266. Separated the last war-conclusion turn from the general last diplomatic interaction turn.
- 267. Peace penalties can now be recorded even if another diplomatic interaction occurred earlier in the same campaign hour.
- 268. Repeated processing of the same pair's war conclusion in the same turn is independently guarded.
- 269. The new conclusion timestamp is included in diplomacy save copies and restore copies.
- 270. Restore validation checks the new timestamp's valid lower bound while retaining compatibility with existing serialized relation data. Static source checks only; save migration and repeated-conclusion runtime tests remain pending.

## Foundations 271–275 — diplomacy record integrity

- 271. Added a read-only diplomacy integrity scan for null relations and invalid/duplicate signatory pairs.
- 272. The scan checks relation score bounds and recognized treaty enum values.
- 273. The scan checks treaty and interaction timeline fields, including the war-conclusion timestamp.
- 274. Campaign diagnostics now include diplomacy integrity findings alongside hierarchy, war, queue, and army checks.
- 275. The integrity scan reports malformed records without silently rewriting diplomatic state. Static source checks only; corrupted-save fixtures remain pending.

## Foundations 276–280 — sovereign queue consistency audit

- 276. Cross-checked primary-front selection against AI-versus-AI campaign battle scheduling.
- 277. Cross-checked primary-front selection against player-border defense scheduling.
- 278. Confirmed that queued records remain active and become eligible through the same deterministic selector after an earlier front concludes.
- 279. Confirmed that queue inspection filters non-sovereign and same-realm wars without deleting historical records.
- 280. Confirmed that campaign army reconciliation clears obsolete targets once a realm has no valid active front. Static source checks only; full turn-by-turn queue resumption remains pending.

## Foundations 281–285 — campaign-facing queue visibility

- 281. Added a compact per-realm summary with primary opponent and declaration turn.
- 282. The summary lists queued opponents in deterministic order with their declaration turns.
- 283. The next queued opponent is explicitly identified for future campaign UI use.
- 284. Queue diagnostics expose both queued record counts and oldest wait duration.
- 285. Kept the existing player war summary and broader campaign diagnostics APIs intact. Static source checks only; visual presentation and localization remain pending.

## Foundations 286–290 — diplomacy and queue regression checks

- 286. Audited diplomacy save-copy and restore-copy symmetry for the new war-conclusion timestamp.
- 287. Audited queue ordering for stable ties and consistent faction-root resolution.
- 288. Audited diagnostic integration to ensure scans remain read-only.
- 289. Rechecked all modified C# files for balanced braces and required method integration points.
- 290. No Unity editor compile, play-mode simulation, or save/load round trip was run; these remain explicit verification requirements.

## Foundations 291–295 — integration hardening

- 291. Verified the war queue summary resolves vassal IDs to their sovereign realm before listing fronts.
- 292. Verified the next-queued API and queue-position API share the same sorted queue source.
- 293. Verified queue integrity checks compare the same stable ordering used by primary selection.
- 294. Verified diplomacy integrity diagnostics are included only when the diplomacy system is available.
- 295. Verified campaign diagnostics continue to include existing hierarchy, war-record, army, and territory checks.

## Foundations 296–300 — campaign warfare and diplomacy audit

- 296. Completed a cross-file audit of war priority, queue inspection, queue aging, and campaign summary output.
- 297. Completed a cross-file audit of war-conclusion diplomacy timestamps and save/restore copying.
- 298. Confirmed no changes were made to the core map, territory ownership rules, or starting faction count in this batch.
- 299. Rechecked static brace balance and expected integration symbols in the modified war, diplomacy, and bootstrap scripts.
- 300. Completed Foundations 251–300 static integration pass. Unity compilation, save/load round trips, multi-front battle simulation, and in-editor UI validation remain unverified and required.


## Foundations 301–305 — faction hierarchy data validation

- 301. Expanded hierarchy diagnostics to validate ruler rank enums and non-negative prestige, settlement, and region progress.
- 302. Added player identity checks so the player faction must retain the reserved PLAYER identity and cannot be marked eliminated.
- 303. Added ruler-profile validation for settlement, region, prestige, and heirloom values.
- 304. Added vassal-term validation for tribute policy, discontent bounds, finite power ratio, and war-pressure bounds.
- 305. Restore now rejects invalid campaign progress, rank, player identity, and malformed vassal terms before replacing live hierarchy state. Static source checks only; save compatibility tests remain pending.

## Foundations 306–310 — war record lifecycle invariants

- 306. War diagnostics now detect active records that retain an ended-turn value.
- 307. War diagnostics detect concluded records that still claim an ongoing outcome.
- 308. Restore rejects active records with concluded outcomes or stale end timestamps.
- 309. Restore rejects concluded records with ongoing outcomes or end turns before declaration.
- 310. War lifecycle checks preserve the existing historical record list and do not rewrite malformed records during diagnostics. Static source checks only; save fixtures remain pending.

## Foundations 311–315 — hierarchy consistency diagnostics

- 311. Added an exact-one-living-player check to faction hierarchy diagnostics.
- 312. Added cross-checks between faction progress fields and ruler-profile progress.
- 313. Added a rank consistency check against the ruler profile's calculated rank.
- 314. Kept vassal capacity as an acceptance limit rather than treating existing vassals after a ruler's rank loss as corruption.
- 315. Hierarchy diagnostics now report player, progress, and rank inconsistencies without changing political relationships.

## Foundations 316–320 — campaign army save/restore roster parity

- 316. Fixed army restore's expected roster count to include only non-player, living sovereign factions.
- 317. Restore now expects an army only when that sovereign actually owns territory.
- 318. Restore rejects campaign army records assigned to vassals.
- 319. The final roster check now mirrors runtime reconciliation for sovereign factions that own at least one tile.
- 320. This resolves a save/load rejection case where a legitimate AI vassal had correctly lost its field army. Static source checks only; Unity save/load round trip remains pending.

## Foundations 321–325 — campaign army state validation

- 321. Army integrity diagnostics now validate order enum and campaign timing values.
- 322. Army target validation rejects missing, eliminated, non-sovereign, or self targets.
- 323. Restore applies the same sovereign-target restrictions to saved army orders.
- 324. Army integrity diagnostics continue to verify that each army is stationed on territory owned by its faction.
- 325. Validation remains read-only and does not move armies or rewrite orders during diagnostics.

## Foundations 326–330 — missing army detection

- 326. Army integrity checks now scan sovereign factions after validating existing army records.
- 327. A living non-player sovereign that owns territory but has no campaign army is reported.
- 328. Vassals and eliminated factions are excluded from the missing-army scan.
- 329. Sovereigns without owned territory are excluded because runtime reconciliation does not create an army for them.
- 330. Army diagnostics now cover duplicate, invalid, misplaced, malformed, and missing army records.

## Foundations 331–335 — war conclusion diplomacy input safety

- 331. War conclusion diplomacy now rejects empty or identical signatory IDs before creating a relation.
- 332. Current campaign turn is normalized before checking the duplicate-conclusion guard.
- 333. This prevents a negative turn value from colliding with the default -1 conclusion timestamp.
- 334. Battle count is normalized before calculating the relation penalty.
- 335. Peace outcome timestamps, relation interaction timestamps, and treaty end timestamps now use the same normalized turn value.

## Foundations 336–340 — overflow-safe war scoring

- 336. Added a shared signed war-score delta helper using 64-bit intermediate arithmetic.
- 337. Both battle score and territorial score updates now use the shared overflow-safe helper.
- 338. Score results remain clamped to the existing -100 to +100 range.
- 339. Battle count increment now saturates at the integer maximum instead of overflowing.
- 340. Extreme score inputs can no longer wrap an integer and reverse the intended war-score direction.

## Foundations 341–345 — war conclusion chronology

- 341. Sovereign reconciliation now ends wars no earlier than their declaration turn.
- 342. Negotiated peace now uses the same declaration-bounded end-turn rule.
- 343. This keeps lifecycle invariants valid even if a caller supplies a stale campaign turn.
- 344. Eliminated-faction conclusion already used the declaration-bounded rule and remains unchanged.
- 345. The war restore and integrity rules now align with all three conclusion paths.

## Foundations 346–350 — treaty visibility and integration

- 346. Added a detailed faction diplomacy summary listing active treaty partners.
- 347. Each active treaty entry includes treaty type, relation score, and remaining campaign hours.
- 348. Treaty entries are sorted by partner/treaty text for stable display ordering.
- 349. The player diplomacy summary now combines treaty counts with the detailed active treaty list.
- 350. Completed Foundations 301–350 static integration pass. Modified C# files have balanced braces and required integration symbols; Unity compilation, gameplay, and save/load verification remain unrun.


## Foundations 351–355 — treaty expiry boundary and duration safety

- 351. Treaty expiry now uses an exclusive end turn: a treaty is inactive as soon as the campaign reaches its recorded end turn.
- 352. Hourly expiry processing uses the same boundary as treaty queries, war blocking, and summary output.
- 353. AI treaty renewal checks now agree with the shared expiry boundary and cannot treat an end-turn treaty as still active.
- 354. Treaty end-turn calculation uses a 64-bit intermediate and saturates at the integer maximum instead of overflowing.
- 355. Integrity checks and restore reject active treaties with zero or negative duration; Unity runtime verification remains pending.

## Foundations 356–360 — ruler profile restore consistency

- 356. Faction restore now cross-checks a saved ruler profile against the faction's settlement progress.
- 357. Region progress and prestige must also match the faction-level values when a profile is present.
- 358. The restored rank must agree with the rank derived from the saved ruler profile.
- 359. Legacy records with a null profile remain accepted and continue through the existing profile normalization path.
- 360. This aligns restore-time acceptance with the hierarchy integrity diagnostics without rejecting valid legacy null-profile records.

## Foundations 361–365 — campaign army recovery chronology

- 361. Army integrity diagnostics now compare the last battle turn with the recovery cooldown end.
- 362. A recorded battle cannot occur after the army's saved recovery window has already ended.
- 363. Restore applies the same chronology check before replacing the live army roster.
- 364. The initial no-battle sentinel remains valid and is not treated as a real campaign turn.
- 365. Save validation and runtime diagnostics now share the same battle/recovery invariant.

## Foundations 366–370 — overflow-safe war duration and queue age

- 366. Added a shared elapsed-turn calculation using a 64-bit intermediate.
- 367. AI peace evaluation now uses the safe elapsed duration when considering how long a war has lasted.
- 368. Oldest queued-war age uses the same safe calculation.
- 369. Negative or reversed time differences resolve to zero, while extreme positive durations saturate safely.
- 370. War duration and queue-age summaries can no longer wrap around at integer boundaries.

## Foundations 371–375 — diplomacy clock arithmetic

- 371. Added safe elapsed-turn calculation for diplomatic interaction drift.
- 372. Relation drift intervals no longer rely on potentially overflowing integer subtraction.
- 373. Detailed treaty summaries now calculate remaining hours with a 64-bit intermediate.
- 374. Extremely distant treaty end turns saturate safely in display calculations.
- 375. Diplomacy timing queries and campaign summary output now share overflow-safe arithmetic.

## Foundations 376–380 — established vassal restore compatibility

- 376. Removed restore-time rejection based solely on an overlord's current vassal-capacity limit.
- 377. Existing direct vassals remain valid when an overlord loses rank and therefore has a lower capacity for new submissions.
- 378. New vassal acceptance limits remain enforced by the hierarchy's submission rules.
- 379. This aligns restore behavior with the existing integrity policy that does not classify inherited capacity overages as corruption.
- 380. Hierarchy restore no longer invalidates an otherwise valid save because of a legitimate rank decrease.

## Foundations 381–385 — campaign army recovery overflow protection

- 381. Added a shared safe campaign-turn addition helper for army recovery windows.
- 382. Retreat recovery after an unsuccessful siege now uses the helper.
- 383. Post-battle attacker and defender recovery windows use the same saturating calculation.
- 384. The short recovery window after player-border combat is also protected.
- 385. Recovery deadlines can no longer wrap to negative campaign turns at integer limits.

## Foundations 386–390 — diplomacy and warfare integration audit

- 386. Rechecked treaty end-turn semantics across treaty lookup, war blocking, treaty breaking, AI renewal, and detailed summaries.
- 387. Rechecked that campaign player war declaration consults the diplomacy treaty guard before creating a war.
- 388. Rechecked that war conclusion timestamps and diplomacy relation timestamps remain independent and idempotent.
- 389. Rechecked deterministic queued-war selection after the elapsed-turn calculation changes.
- 390. No changes were made to faction count, territory ownership, map generation, or the campaign's sovereign/vassal rules in this audit pass.

## Foundations 391–395 — save and restore regression audit

- 391. Rechecked diplomacy save-copy and restore-copy symmetry for all relation timeline fields.
- 392. Rechecked war save-copy and restore-copy symmetry for war lifecycle and outcome fields.
- 393. Rechecked campaign army save-copy and restore-copy symmetry for position, order, target, and recovery timing.
- 394. Rechecked faction hierarchy restore for player identity, political links, ruler progress, and established vassal compatibility.
- 395. Static review only; Unity editor compilation, runtime campaign simulation, and save/load round trips remain pending.

## Foundations 396–400 — cross-system static verification

- 396. Re-fetched the latest diplomacy, war, hierarchy, campaign army, bootstrap, and progress files from the development branch.
- 397. Verified balanced brace counts in all six inspected files.
- 398. Verified treaty summary integration, diplomacy expiry arithmetic, war duration/queue-age arithmetic, hierarchy profile checks, and army recovery chronology are present in their intended scripts.
- 399. Verified the campaign bootstrap still exposes the player diplomacy summary and includes diplomacy integrity findings in campaign diagnostics.
- 400. Completed Foundations 351–400 static integration review. No Unity editor compile, play-mode test, or save/load round trip was executed; those remain required before treating runtime behavior as verified.

## Foundations 401–410 — AI campaign clock safety

- 401. Added a shared campaign-turn addition routine using a 64-bit intermediate.
- 402. Negative durations are treated as zero so a deadline cannot move backwards through an invalid interval.
- 403. Positive overflow saturates at `int.MaxValue` instead of wrapping to a negative turn.
- 404. Signed starting-turn values remain stable when a non-negative duration is added.
- 405. AI expansion deadlines now use the safe addition routine.
- 406. AI operated-turn counters use the same saturating arithmetic.
- 407. Consecutive food-shortage hour counters also stop safely at the integer ceiling.
- 408. Added a boundary check for a deadline near `int.MaxValue`.
- 409. Added a negative-duration check.
- 410. Added ordinary-turn increment checks to the campaign army validation menu.

## Foundations 411–420 — AI treasury and production overflow protection

- 411. Added a shared non-negative resource addition routine with saturation.
- 412. Food production can no longer wrap the AI food stockpile.
- 413. Wood and stone production use the same protected addition path.
- 414. Iron and gold production use the same protected addition path.
- 415. Diplomatic trade income is added without overflowing the gold production bundle.
- 416. AI resource transfers now use protected addition for all five resource types.
- 417. The mapless fallback economy calculates land scale with a 64-bit intermediate.
- 418. Fallback farm, lumber, quarry, mine, and market yields use safe scaled multiplication.
- 419. AI farm, market, lumber, quarry, mine, prestige, and military growth counters now saturate rather than wrap.
- 420. Added a validation scenario that advances an AI nation with maximum treasury and development values.

## Foundations 421–430 — food upkeep and economy clock consistency

- 421. AI troop upkeep is accumulated as a 64-bit value.
- 422. The existing food coefficients remain unchanged: spearmen and archers use one, cavalry and rams two, catapults three.
- 423. Territory garrison upkeep is included in the same wide accumulator.
- 424. Food subtraction is performed with a 64-bit intermediate and cannot become negative through integer wrap.
- 425. Food-shortage duration increments through the safe campaign-turn routine.
- 426. Production still occurs before upkeep, preserving the existing hourly simulation order.
- 427. The maximum-value AI validation checks that food remains non-negative.
- 428. The same scenario checks that all five resource stockpiles remain at or below the integer ceiling.
- 429. The validation also checks that the operated-turn counter remains saturated at the ceiling.
- 430. These checks are editor validation code; they have not been executed in the user's Unity Editor.

## Foundations 431–440 — AI force strength and military summaries

- 431. Replaced the AI force-strength expression with a 64-bit accumulation.
- 432. Negative unit values are treated as zero when deriving a read-only strength snapshot.
- 433. Spearmen and archers retain their one-point contribution.
- 434. Cavalry and rams retain their two-point contribution.
- 435. Catapults retain their three-point contribution.
- 436. Extreme totals saturate at `int.MaxValue` instead of becoming negative.
- 437. Combined AI army summaries accumulate in a 64-bit value across nations.
- 438. The hierarchy-aware summary continues to exclude eliminated factions from active totals.
- 439. Added a maximum-roster force-state validation case.
- 440. Existing combat unit counts and combat resolution coefficients were not changed by this safety pass.

## Foundations 441–450 — territory garrison arithmetic

- 441. Added a shared long-to-int clamp for territory military summaries.
- 442. Faction garrison food upkeep now sums in a 64-bit accumulator.
- 443. Individual settlement garrison counts now saturate safely.
- 444. Faction garrison military strength now uses double precision for weighted archers.
- 445. Weighted garrison strength is rounded and capped before returning an integer result.
- 446. Fortification ratings now accumulate in a 64-bit value.
- 447. Settlement recruitment capacity checks use a 64-bit garrison total.
- 448. Faction-wide recruitment selection uses the same safe total calculation.
- 449. Recruitment costs, company sizes, and settlement capacity rules remain unchanged.
- 450. Added editor checks for extreme garrison, upkeep, strength, and fortification values.

## Foundations 451–460 — territory dimension validation

- 451. Territory generation now checks width-times-height overflow before comparing backing-array lengths.
- 452. Territory save restoration applies the same dimension multiplication guard.
- 453. Invalid dimensions are rejected before tile allocation or restore copying begins.
- 454. Existing minimum generation dimensions and 45–54 faction constraints remain in place.
- 455. Valid map dimensions continue to be configurable rather than tied to a fixed 30×30 world.
- 456. Land-mask and terrain-class arrays must still match the exact requested cell count.
- 457. Restore still validates tile coordinates against their row-major positions.
- 458. Added an editor check for generation dimensions that would overflow the cell count.
- 459. Added an editor check for restore dimensions that would overflow the cell count.
- 460. Invalid-dimension checks are source-level additions and await execution in Unity.

## Foundations 461–470 — deterministic capital placement performance

- 461. Added a nearest-capital squared-distance cache during sovereign capital placement.
- 462. The first capital retains its existing preferred continental-center bias.
- 463. Subsequent capitals continue to maximize distance from already placed capitals.
- 464. Each newly placed capital updates the cached distance for remaining unowned land.
- 465. Terrain suitability bias for lowland capital candidates remains intact.
- 466. Seeded tie-breaking remains in the same candidate scan order.
- 467. The algorithm still uses squared distances and does not introduce square-root calculations.
- 468. Repeated candidate-to-all-capitals distance loops were removed from the inner placement scan.
- 469. Existing same-seed capital determinism checks remain active in territory validation.
- 470. The optimization changes placement calculation cost, not faction count, ownership rules, or starting realm size.

## Foundations 471–480 — minimum and maximum campaign roster coverage

- 471. Extended territory validation to generate a 45-faction boundary world.
- 472. Extended territory validation to generate a 54-faction boundary world.
- 473. Both boundary fixtures use deterministic faction identifiers.
- 474. Each generated faction is checked for exactly four starting owned tiles.
- 475. Each starting realm is checked for connected ownership.
- 476. Each faction is checked for a capital in the generated world.
- 477. Both boundary fixtures are passed through territory save restoration.
- 478. The existing 50-faction fixture remains in place as the middle-range regression case.
- 479. The AI validation now initializes all 53 AI nations in a 54-faction hierarchy.
- 480. The maximum-roster AI state is also copied and restored against the same hierarchy.

## Foundations 481–490 — military and economy boundary regression coverage

- 481. Added an extreme AI force-state check covering all five unit categories.
- 482. Added an AI treasury transfer check close to the integer ceiling.
- 483. Added a maximum-value AI hourly simulation scenario.
- 484. Added checks for saturated food, wood, stone, iron, and gold.
- 485. Added a check for the AI operated-turn counter at its maximum value.
- 486. Added a territory garrison-upkeep ceiling check.
- 487. Added a settlement garrison-count ceiling check.
- 488. Added a weighted military-strength ceiling check.
- 489. Added a fortification-rating ceiling check.
- 490. Added a recruitment rejection check when the saved garrison already exceeds practical capacity.

## Foundations 491–500 — cross-system static review and handoff

- 491. Re-fetched the updated AI simulation source from the development branch after the edits.
- 492. Re-fetched the updated territory model source after the edits.
- 493. Re-fetched both editor validation scripts after the edits.
- 494. Confirmed balanced C# brace structure in the four inspected files.
- 495. Confirmed the AI clock helper is connected to expansion scheduling and operated-turn progression.
- 496. Confirmed resource saturation is connected to production and resource transfer paths.
- 497. Confirmed territory garrison arithmetic uses wide accumulators and capped integer results.
- 498. Confirmed territory generation and restore both guard dimension multiplication.
- 499. Confirmed the 45/54 roster boundary checks and extreme-value validation cases are present in the editor scripts.
- 500. Completed Foundations 401–500 as a source and validation expansion pass. Unity compilation, menu-driven validation execution, play-mode behavior, save/load round trips, and Windows builds remain unverified.


## Core extraction — shared combat and AI state models

- Extracted `PrototypeCombatResult` and `PrototypeCombatRules` from the Unity `PrototypeArmyController` into the Unity-independent `PrototypeCombatRules.cs` file.
- Replaced the extracted combat implementation's Unity math calls with the existing pure-C# `PrototypeMathf` helpers and `System.Math.Sqrt`; combat coefficients and decision branches were retained.
- Extracted `PrototypeAiStrategicGoal` and `PrototypeAiNationState` from the AI simulation into the shared `PrototypeAiNationState.cs` model file.
- `PrototypeCampaignArmySystem` now consumes the shared AI state model rather than requiring AI simulation behavior in its assembly.
- Corrected the earlier dependency assessment: `PrototypeCampaignArmySystem` did not directly reference `PrototypeArmyController`; the actual shared-boundary issue was the combat rules living inside the Unity controller and the AI nation state living inside the AI simulation file.
- Source-level checks confirmed balanced braces, no Unity API references in the extracted combat/state files, and retained references from the controller and campaign army system.
- Unity compilation, EditMode tests, play-mode behavior, and combat parity remain unverified in the Unity Editor.


## Core assembly — first Unity-independent boundary

- Created `Assets/Scripts/Core/Eldoria.Core.asmdef` with `noEngineReferences: true` and no assembly references.
- Moved `PrototypeForce`, `PrototypeMathf`, `PrototypeCombatRules`, and `PrototypeAiNationState` into the Core assembly folder without changing their namespaces or source contents.
- The four moved source files depend only on the .NET base libraries and one another; the Core boundary therefore has no dependency on the predefined Unity game assembly.
- The move and assembly-definition creation were committed atomically to preserve source availability during the transition.
- Unity Editor compilation, serialization compatibility, EditMode tests, and runtime behavior remain unverified.


## Foundations 501–505 — mutual sovereign war-front ownership

- 501. Reproduced the queued-war inconsistency in the shared rule path: a queued war could be considered the opposing AI sovereign's active war even while the player was committed to an earlier front.
- 502. Split earliest-valid-war selection into a deterministic helper keyed by sovereign root.
- 503. `GetActiveWarForFaction` now returns a war only when it is the earliest valid active war for both sovereign signatories.
- 504. Queued wars remain in the diplomatic war ledger and summary, but neither side may mobilize them until the opponent's earlier front concludes.
- 505. Expanded Campaign Army validation to assert that the queued opponent has no active front while the primary opponent retains the primary war. Static review only; Unity Editor compilation and execution remain pending.


## Foundations 506–510 — campaign validation and AI command-boundary audit

- 506. Recorded the user's Unity Editor result for **ELDORIA VALIDATION SUITE**: PASS; all 13 routines completed with zero failed assertions and zero logged errors.
- 507. The successful run confirms the current campaign validation suite executed in the user's Unity environment; it does not by itself certify every Play Mode scenario or a production build.
- 508. Re-audited the campaign-hour integration and confirmed the existing phase order remains economy, settlement growth, player vassal processing, AI administration, diplomacy, war decisions, campaign armies, player defense, peace, elimination, endgame, and persistence.
- 509. Identified the next architectural seam: `PrototypeAiNationSimulation.AdvanceHour` still performs strategic choice and state mutation in the same routine, while `WorldPrototypeBootstrap.CampaignLoop` consumes its results and applies cross-system effects. This is the next candidate for separating AI intent generation from shared command execution.
- 510. No campaign balance, war/vassal rules, phase ordering, or save format was changed in this audit. The next implementation should introduce a narrow command slice with deterministic validation before migrating additional AI actions.


## Foundations 511–515 — shared recruitment command vertical slice

- 511. Added a typed campaign command envelope for recruitment, carrying the acting faction ID and unit type.
- 512. Added one shared executor that validates the actor and command type before delegating to the existing canonical recruitment rules.
- 513. AI recruitment now emits the same recruitment command and uses the shared executor rather than calling recruitment rules directly.
- 514. Player recruitment now submits the same command type through the same executor; player-only settlement/rally eligibility and UI feedback remain in the bootstrap adapter.
- 515. Added editor validation for successful shared recruitment execution and rejection of an empty actor without force mutation. This is a narrow first command slice; Unity execution is pending, and other AI decisions remain on the legacy path until migrated individually.


## Foundations 516–518 — recruitment command rejection hardening

- 516. Tightened command actor validation to reject whitespace-only identities as well as null/empty IDs.
- 517. Extended AI administration validation to prove whitespace-only actors and unsupported command enum values are rejected without changing treasury/force state.
- 518. Confirmed the AI recruitment adapter synchronizes the executor's treasury and force snapshots back only after successful execution; player-side settlement eligibility and rally selection remain outside the shared rules boundary.


## Foundations 519–523 — shared recruitment command Unity verification

- 519. Updated the local Unity project from commit `1b6d3d6f` to `98b16e4d` using fast-forward-only synchronization; pre-existing local Unity changes were preserved in a Git stash.
- 520. Confirmed the updated project opened in Unity without red Console errors.
- 521. Ran **ELDORIA VALIDATION SUITE** in the user's Unity Editor after the update.
- 522. Recorded the user's result: PASS; all 13 routines completed with zero failed assertions and zero logged errors.
- 523. This verifies the current 13-routine campaign validation suite in the user's Unity environment, including the new recruitment command rejection checks. It does not certify Play Mode coverage, a production build, or all gameplay behavior.


## Foundations 524–530 — shared adjacent frontier claim command vertical slice

- 524. Extended the typed campaign command set with `ClaimAdjacent`, preserving the existing recruitment command.
- 525. Added one executor path for adjacent frontier claims: it validates actor identity, required treasury/world inputs, and the canonical 10 wood / 5 food / 5 gold cost before attempting the deterministic territory claim.
- 526. The executor deducts the frontier cost only after `PrototypeTerritoryWorld.TryClaimAdjacent` succeeds; insufficient resources and unavailable territory leave the treasury unchanged.
- 527. Migrated AI adjacent expansion to submit `ClaimAdjacent` through the shared executor, then synchronize the resulting treasury snapshot back to AI state.
- 528. Migrated the player frontier-claim adapter to submit the same command and executor; player campaign eligibility, prestige presentation, hierarchy synchronization, borders, and event logging remain adapter responsibilities.
- 529. Added editor validation for successful claim/cost application and insufficient-resource rejection without territory or treasury mutation.
- 530. This is a narrow shared-command slice only. Settlement-project funding/founding and specialist-facility upgrades remain legacy AI actions; Unity compilation and the full validation suite are pending user execution.


## Foundations 531–535 — shared specialist facility upgrade command

- 531. Extended the typed campaign command envelope with specialist facility type and explicit five-resource cost fields.
- 532. Added shared facility execution that validates world/treasury inputs, rejects negative or unaffordable costs, and charges resources only after the territory upgrade succeeds.
- 533. Migrated AI specialist-facility upgrade decisions to submit the shared command and synchronize the resulting treasury only after success.
- 534. Preserved the existing facility-specific costs, doctrine priorities, and mapless legacy economy fallback; removed the duplicate territory-mode deductions from the AI call sites.
- 535. Added editor validation for a successful farm upgrade with exact cost deduction and an insufficient-resource rejection that preserves treasury and tile state. Unity compilation and the user's full campaign validation run are still required.


## Foundations 536–540 — specialist facility rejection assertion correction

- 536. Investigated the user's Unity failure in the insufficient-resource specialist facility command validation.
- 537. Confirmed the command correctly rejects unaffordable costs before calling the territory upgrade or deducting treasury resources.
- 538. Found the validation fixture's territory-count expectation was off by one: its baseline was captured after the preceding successful frontier claim had already increased ownership.
- 539. Corrected the rejection assertion to compare against that post-claim baseline; the treasury and upgraded-tile preservation assertions remain intact.
- 540. The user subsequently reran Unity compilation and **All Campaign Check** and reported PASS; this confirms the corrected facility rejection validation in the user's Unity environment.


## Foundations 541–545 — shared settlement project and founding commands

- 541. Extended the typed campaign command set with settlement-project funding and settlement establishment commands, preserving the existing command numeric values.
- 542. Added canonical executor handling for the two-stage settlement project cost; insufficient resources and invalid project stages reject before treasury mutation.
- 543. Routed AI settlement project funding through the shared executor and synchronize its treasury/project-stage state only after successful execution.
- 544. Routed AI settlement founding through the shared executor; the command requires two funded stages and delegates site selection/mutation to the existing deterministic territory rule.
- 545. Added editor assertions for insufficient-resource rejection, exact two-stage funding costs, premature-founding rejection, and successful settlement establishment. Static source checks pass; Unity compilation and the user's full campaign validation run are still required.


## Foundations 546–550 — canonical settlement funding constraints

- 546. Moved settlement-project resource costs into the shared command executor as canonical constants: 30 wood, 15 stone, and 20 gold per stage.
- 547. Settlement funding now rejects caller-supplied cost overrides and charges only the canonical amounts, preventing command adapters from discounting or inflating the rule.
- 548. Settlement funding now requires the acting faction to own territory; rejected attempts preserve the treasury.
- 549. Settlement establishment now requires exactly two completed project stages, rejecting both premature and out-of-range stage values.
- 550. Updated the AI adapter to reference canonical costs and added editor assertions for discounted-cost rejection, no-territory rejection, and invalid completion stages. Static source checks remain distinct from Unity compilation and runtime validation, which still require the user's Unity Editor run.


## Foundations 551–555 — player settlement founding command parity

- 551. Replaced the player's direct PrototypeTerritoryWorld.TryEstablishSettlement call with the same FundSettlementProject and EstablishSettlement commands used by AI.
- 552. Player funding now executes against a local treasury snapshot; the live resource stocks are synchronized only after both funding stages and settlement establishment succeed.
- 553. Preserved the player's existing aggregate founding cost exactly: 60 wood, 30 stone, and 40 gold across the two canonical project stages.
- 554. Preserved player-only campaign eligibility, prestige reward, faction progress synchronization, territory borders, and chronicle presentation in the bootstrap adapter.
- 555. Static source checks confirm the player adapter no longer mutates settlement territory directly, uses the shared canonical costs, and commits resource stocks after successful founding. Unity compilation and full Campaign Check remain to be verified in the Editor.

## Foundations 556–560 — canonical player and AI starting resources

- 556. Added a Unity-independent `PrototypeStartingKit` as the single source of truth for new-campaign resource stocks.
- 557. Preserved the existing player baseline as the canonical kit: 100 wood, 80 stone, 50 iron, 1000 food, and 100 gold.
- 558. Replaced AI faction-index-based resource variation with the same canonical kit for every AI sovereign; AI force composition was not changed by this resource-only slice.
- 559. New player campaign generation now applies the same kit before world initialization; loading a saved campaign still restores its serialized treasury after generation.
- 560. Added editor validation that every initialized AI sovereign receives the exact canonical resource bundle. Static source review is separate from Unity compilation and execution; the user must run All Campaign Check to confirm it in the Editor.

## Foundations 561–565 — terrain shader pipeline fallback hardening

- 561. Inspected the terrain material path and confirmed the previous fallback could select URP/Lit or Standard even though neither path consumes the terrain mesh vertex colors used by the stylized terrain.
- 562. Added a Built-in Render Pipeline pass to `Eldoria/Manhwa Vertex Terrain`, retaining the existing URP pass for Universal Render Pipeline projects.
- 563. Disabled the generic shader fallback for the terrain shader so an incompatible material is not silently substituted.
- 564. Added explicit diagnostics when the terrain shader or general primitive material shaders cannot be found.
- 565. Added an Editor validation assertion that the custom terrain shader is discoverable after Unity imports/compiles it. This is source-level implementation only until the user runs Unity validation; no claim of a verified gray-floor fix is made.


## Foundations 566–570 — Unity 6 object lookup API migration

- 566. Replaced ten `FindObjectOfType` calls in `WorldPrototypeBootstrap.cs` with `FindFirstObjectByType`.
- 567. Replaced nine legacy object lookups in `PrototypeArmyController.cs` with the Unity 6 API while retaining null-guarded lazy lookup behavior.
- 568. Migrated the campaign-loop partial's player-army lookup.
- 569. Migrated the command partial's army lookup; repository source review found no remaining legacy lookup calls in the other inspected runtime/editor C# files.
- 570. Static review confirms all 21 previously identified call sites were migrated. Unity compilation and the full Campaign Check remain pending user verification; no runtime success is claimed.


## Foundations 571–575 — legacy 3x3 region save-schema clarification

- 571. Traced the remaining `owners.Length != 9` checks to the legacy 3x3 settlement/economy overlay, not the configurable campaign territory grid or the 45–54 faction roster.
- 572. Introduced `LegacyPrototypeRegionCount` as the explicit fixed-size schema constant and used it for the legacy owner/economy arrays and serialized economy-level allocations.
- 573. Centralized validation of the six legacy region arrays (owners plus five facility-level arrays) in `HasValidLegacyPrototypeRegionData`.
- 574. Reused the same schema validation during deserialization and pre-restore validation, and tied legacy region restoration loops to the named constant. The existing save version and exact nine-entry compatibility contract are unchanged.
- 575. Static source checks confirm no remaining magic `Length != 9` checks in the inspected save path and balanced braces. Unity compilation, legacy-save loading, and full Campaign Check remain pending Editor verification.

## Foundations 576–580 — assembly dependency audit and split readiness

- 576. Confirmed `Eldoria.Core.asmdef` is the only assembly definition currently present; no asmdef `.meta` files are tracked in the repository.
- 577. Audited all four files under `Scripts/Core`: they use only `System` and project-owned pure C# types, and the Core assembly has `noEngineReferences: true`.
- 578. Audited runtime script imports: Unity-facing presentation/bootstrap/controller files use `UnityEngine`, while campaign rules/data files predominantly use `System`, collections and project namespaces; no `UnityEditor` import was found in runtime scripts reviewed.
- 579. Identified the safe next assembly boundary: an `Eldoria.Game` asmdef at `Assets/Scripts` root referencing `Eldoria.Core`, with the nested Core asmdef preserving its separate compilation boundary and Editor scripts remaining outside the runtime folder.
- 580. Deferred creating additional asmdefs because the repository currently tracks zero asmdef `.meta` files and the project-wide `.meta` policy is unresolved; generating or guessing GUID metadata could destabilize Unity asset identity. No assembly files were moved and no project settings were changed. Unity compilation remains pending.


## Foundations 581–585 — pure-rule extraction boundary audit

- 581. Audited PrototypeCampaignClock: it imports only System and has no Unity, scene, or campaign-presentation dependency; it is a safe Core candidate once source-file identity can be preserved during relocation.
- 582. Audited PrototypeResourceBundle: it is a serializable data contract using only System. Its consumers span recruitment, starting-kit initialization, vassal tribute, saves, and UI adapters, so its assembly move must be coordinated with all dependent rules and serializers.
- 583. Audited PrototypeRecruitmentRules and PrototypeStartingKit: both are Unity-independent and depend on the resource/force data contracts. They form a coherent extraction cluster with the resource bundle rather than isolated one-file moves.
- 584. Kept PrototypeCampaignCommand and PrototypeCampaignEndgameRules outside the proposed pure Core cluster: their execution paths depend on territory, faction hierarchy, army systems, and other campaign-domain services that currently belong to the game layer.
- 585. Recorded the next safe migration order: first establish a repository-wide .meta GUID policy, then relocate the resource/recruitment/starting-kit cluster with their existing metadata, update assembly references, and run Unity compilation plus EditMode/Campaign validations. No source files were moved and no .meta files were fabricated in this audit slice.

## Foundations 586–590 — overflow-safe shared force data

- Audited the shared `PrototypeForce.Total` calculation used by campaign combat and strategic military-strength consumers.
- Replaced unchecked five-unit integer addition with a widened `long` sum and a non-negative per-unit contribution.
- Saturated totals at `int.MaxValue`, preventing corrupted or extreme unit values from wrapping into negative army strength.
- Added the core force-data validation routine to the existing campaign validation suite: ordinary totals, negative unit counts, and integer-overflow boundaries are checked.
- Updated the suite's completion count from 13 to 14 routines; all existing validation routines remain registered.
- Static source review only. Unity compilation and the 14-routine validation result still require confirmation in the Unity Editor.

## Foundations 591–595 — defensive combat input normalization

- Hardened the shared pure-C# combat resolver so negative saved unit counts contribute zero combat power and zero siege output.
- Combat now reads sanitized local counts; it does not mutate the supplied attacker or defender force objects.
- Kept the established terrain modifiers, matchup weights, casualty ratios, and siege balance constants unchanged for valid non-negative inputs.
- Widened loyalty transition arithmetic before evaluating capture, preventing signed integer wraparound from turning extreme loyalty values into false captures.
- Added campaign army assertions comparing malformed rosters against equivalent sanitized rosters, verifying caller data remains untouched, and checking loyalty arithmetic at the integer boundary.
- Static source review only. Unity compilation, campaign validation, and live battle behavior remain pending editor confirmation.

## Foundations 596–600 — overflow-safe campaign battle accounting

- Hardened campaign army power aggregation so weighted troop strength, combined allied forces, and combined garrison strength saturate instead of wrapping to negative values.
- Hardened vassal support food-cost and surviving-support strength aggregation.
- Replaced siege-readiness and outmatched-force integer multiplications with widened comparisons.
- Centralized AI battle casualty application through a safe remaining-unit calculation; invalid ratios are neutralized and negative rosters cannot become negative survivors.
- Added an extreme-input campaign validation using maximum unit rosters and maximum siege levels; casualty ratios must remain finite and within the valid 0–1 range.
- Existing valid combat balance weights and casualty rules are unchanged. Static source checks only; Unity compilation and the full campaign validation still require Editor confirmation.


## Foundations 601–605 — saturated campaign battle result accounting

- Prevented garrison unit counts from overflowing when they are merged into the defending campaign force; malformed negative garrison values contribute zero.
- Reused the normalized garrison-strength calculation when deciding whether a tile has active defenders, avoiding an unchecked two-unit sum.
- Saturated combined supporting-vassal counts, dispatched food totals, and casualty totals before storing them in the battle result.
- Exposed the deterministic saturated integer-add helper for direct boundary validation without changing combat balance values.
- Added campaign army assertions for ordinary sums, positive overflow saturation, and negative underflow saturation. Unity compilation and execution remain pending Editor confirmation.


## Visual foundation 606–610 — medieval fantasy fortress identity

- Expanded the capital keep presentation with a timber gate door, iron portcullis bars, crenellated curtain walls, arrow slits, front windows, and an additional faction banner. These additions are presentation-only and do not change siege, wall strength, ownership, or combat rules.
- Clarified the approved art direction: no individual general roster or commander progression is required. Army identity is communicated through unit formations, canonical unit roles, and faction standards; visual priorities are medieval settlements, fortifications, natural terrain, and political geography.
- Kept the existing Unity 6/URP stylized-PBR and selective-outline direction; this is not a switch to chibi, flat 2D, or generic low-poly art.
- Source checks can verify the new generated props and scope documentation. Unity import, shader compilation, and in-scene visual review are still pending user verification.

## Foundation 611 — save-compatible settlement construction queue model

- Added a serializable per-settlement construction order record with facility type, target level, and remaining campaign work hours.
- Added a per-tile construction queue. Older saves with a missing/null queue remain readable as an empty queue.
- Deep-copy the queue in both territory save-copy and restore-copy paths so queued work is not lost or shared by reference.
- Territory restore validates queue size, settlement ownership context, facility range, target level progression, and positive remaining work.
- This foundation adds the persistent data contract only. Enqueue commands, resource reservation, campaign-hour advancement, completion effects, AI use, and player UI are not yet implemented.
- Static source inspection only; Unity compilation, save migration round-trip, and gameplay validation remain pending.

## Foundation 612 — campaign-hour construction progression

- Added settlement facility construction enqueue validation for owned settlements, supported facility types, positive work duration, and queue capacity.
- Orders target the next facility level in sequence, including multiple queued levels of the same facility.
- Added deterministic hourly work progression. Only the first order at each settlement advances; completed work updates the facility level, settlement development, and prosperity.
- Integrated one work-hour per campaign-hour into the existing fixed campaign tick and records a completion event. The completed facility is available to the subsequent hourly production calculation.
- Resource reservation/cost payment and player/AI command adapters are not yet connected; orders currently enter through the domain API. Those are the next implementation tasks.
- Static source inspection only; Unity compilation and in-game clock/save/load verification remain pending.

## Foundation 613–615 — shared, resource-funded settlement construction

- Added a deterministic selector for an owned settlement site that can accept the next level of a requested facility, considering its current level, already queued levels, specialization affinity, prosperity, tier, and queue capacity.
- Added the shared `EnqueueFacilityConstruction` campaign command. It validates the treasury, non-negative costs, positive work duration, settlement ownership, facility range, queue capacity, and then charges resources only after a successful enqueue.
- Added a player campaign adapter that submits this same command and commits the resulting treasury balances only on success.
- Replaced the AI territory-mode immediate facility upgrade with the same shared construction command. AI resources are charged at enqueue time; the facility becomes productive only after campaign-hour construction completes. The isolated/mapless AI simulation fallback remains unchanged for compatibility.
- Added territory validation checks for insufficient-resource rejection without mutation, successful single charge and enqueue, no early completion, and facility/queue updates after the full work duration.
- The existing one-hour campaign tick advances construction. This work does not yet provide a dedicated player-facing construction panel or cancellation/refund flow.
- Static source checks only; Unity compilation and the All Campaign Check must still be run in the editor.

## Foundation 616–620 — strategic region occupation and governance

- Formalized the existing canonical 3×3 strategic map sectors as nine addressable region IDs while retaining the current map dimensions and tile ownership model.
- Added a region status aggregate derived from authoritative tile ownership: land-tile count, total occupied tiles, settlement count, average loyalty, contested status, and occupation percentage.
- A region receives a single governing faction only when that faction owns every land tile in the region. Multiple faction owners make it contested; any unowned land prevents full governance. This avoids granting regional control from a small border foothold.
- Added faction-specific regional occupation percentage, full-governance query, governed-region count, and contested-region count. Existing CountOwnedRegions behavior is preserved for campaign progression compatibility; it continues to mean sectors in which a faction has any territory.
- Region status is derived from saved tile ownership, so existing save files remain compatible and no duplicated region-owner state can drift out of sync with tile ownership.
- Added editor validation for region coordinate mapping, full occupation, divided/contested control, and incomplete occupation.
- This milestone establishes the regional control rules and query layer. Dedicated region UI, regional governors/administrators, region-level taxation, and siege/capture orchestration remain future work; this milestone does not invent new war rules.
- Static source checks only; Unity compilation and All Campaign Check remain pending.

## Foundation 621–625 — region identity and settlement intelligence

- Added stable neutral labels for the nine strategic sectors (Region 1–9). Lore-specific names remain intentionally undecided rather than introducing unapproved world canon.
- Added coordinate bounds lookup for each region, using the same proportional 3×3 partition as tile-to-region mapping, including maps whose dimensions are not divisible by three.
- Expanded region summaries with settlement population, average settlement prosperity, and occupied map bounds in addition to land, ownership, loyalty, and settlement totals.
- Added faction-scoped settlement counts and population totals per region, with non-negative population handling and saturation at the integer limit.
- Added editor validation for neutral labels, invalid region IDs, bounds, settlement counts, population totals, and prosperity aggregates.
- Region summaries remain derived from authoritative territory tiles, preserving existing save data and avoiding a second region-owner record. No region-specific tax or production rates were invented in this step.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 626–630 — regional economy and garrison summaries

- Refactored hourly territory production behind one shared calculation path, preserving the existing faction-wide production formula and rates.
- Added region-scoped hourly production for food, wood, stone, iron, and gold. Summing all nine regional results reproduces the faction-wide territory production totals; no regional tax multipliers or new resource rules were introduced.
- Added regional garrison aggregation for spearmen and archers, using non-negative tile values and saturating totals at the integer limit.
- Added editor validation comparing the sum of all regional production and garrison results against faction-wide values, plus invalid-region handling.
- These APIs provide the data foundation for a future region detail panel and regional administration UI; they do not yet alter treasury income or move troops.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 631–635 — regional ownership and loyalty intelligence

- Expanded each region summary with unowned land count, distinct owner count, and minimum/maximum tile loyalty alongside the existing average.
- Added a faction-specific count of owned land tiles in a region, separate from settlement count and occupation percentage.
- Kept all values derived from current tile ownership and loyalty, so border transfers and capital captures are reflected immediately without maintaining duplicated region state.
- Added validation for split ownership, owner counts, faction tile counts, loyalty ranges, and unowned land accounting.
- No loyalty thresholds, rebellion triggers, regional governors, or diplomatic outcomes were invented; these remain policy decisions for the later vassal/politics milestone.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 636–640 — explicit regional control states

- Added a derived region control-state enum: Unclaimed, Partial, Contested, and Governed.
- State resolution is based on land ownership distribution: no owner is Unclaimed; multiple owners are Contested; one owner with any unowned land is Partial; one owner holding every land tile is Governed.
- Kept the earlier `isContested`, `controllerFactionId`, and `occupationPercent` fields for compatibility with existing callers.
- Added editor validation for all four states, including the fully unclaimed region case.
- State remains computed from tiles and is not serialized separately, preventing stale regional governance after ownership transfers.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 641–645 — regional overview data access

- Added a single-call snapshot list for all nine strategic regions, allowing strategic-map and regional-detail consumers to retrieve a consistent set of derived summaries.
- Added faction-to-land-tile counts for each region and faction-owned settlement ID lookup with duplicate suppression and deterministic ordinal sorting.
- These are read-only query APIs over authoritative territory tiles; they do not change ownership, campaign time, resources, or save format.
- Added editor validation for the nine-region overview, settlement lookup availability, and faction tile distribution.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 646–650 — strategic map faction-control summaries

- Added a regional faction-control result containing faction ID, owned land-tile count, and percentage of the region's land.
- Results are sorted deterministically by descending controlled tile count, then ordinal faction ID for ties. Percentages use widened integer arithmetic and do not invent majority-control or annexation rules.
- Added editor validation for faction-control ordering, percentages, nine-region snapshots, and invalid region IDs returning empty results.
- The region system now exposes region identity/bounds, occupation state, population/prosperity, hourly production, garrison strength, ownership distribution, settlement IDs, and faction control summaries as query foundations for later UI and administration work.
- This completes the requested Foundation 650 milestone. Dedicated visual region panels, region governor appointments, regional tax policy, rebellion and vassal diplomacy integration remain subsequent gameplay work.
- Static source checks only; Unity compilation and All Campaign Check remain pending.

## Foundation 651–655 — faction diplomatic relationship records

- Added per-faction bilateral-target relationship records with opinion (-100 to 100), trust (0 to 100), and grievance (0 to 100).
- Added bounded relationship read/write APIs. Relationships are directional records: changing A's view of B does not silently overwrite B's view of A.
- Added deep-copy handling to faction save snapshots and restore clones; older saves with no relationship list are treated as empty.
- Added integrity and restore validation for invalid targets, self-relations, duplicate target IDs, and out-of-range values.
- These values are data foundations only. No automatic war, alliance, rebellion, or vassal acceptance modifiers have been introduced.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 656–660 — diplomacy and vassal loyalty queries

- Added individual read accessors for opinion, trust, and grievance, with neutral defaults when no relationship record exists.
- Added bounded relation changes with widened arithmetic to prevent integer overflow when applying large positive or negative deltas.
- Added vassal discontent and loyalty queries. Loyalty is exposed as the inverse of the existing discontent value; the existing hourly tribute/discontent rules are unchanged.
- Save restore now rejects relationship entries targeting faction IDs absent from the restored roster.
- No new rebellion thresholds, tribute rates, or AI diplomatic decisions were introduced.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 661–665 — diplomacy overview queries

- Added a defensive relation-list query that returns detached copies rather than exposing mutable internal relationship records.
- Relation results are sorted by faction ID for stable UI rendering and deterministic inspection.
- Added positive/negative opinion threshold counts for diplomacy overview summaries.
- Unknown or removed faction targets are excluded from returned summaries; restore validation already rejects such references in persisted data.
- These are read-only presentation/query foundations and do not create alliances, wars, or automatic opinion changes.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundation 666–670 — faction sentiment overview

- Added average opinion across recorded diplomatic relationships, using widened accumulation and a neutral zero result when no records exist.
- Added deterministic most-friendly and most-hostile faction queries. Ties resolve using trust/grievance and then ordinal faction ID.
- Queries return faction IDs only and do not infer alliances, war status, or diplomatic treaties from opinion values.
- Static source inspection only; Unity compilation and All Campaign Check remain pending.

## Foundations 671–700 — Realm political intelligence and vassal stability reporting

### 671–675 — Canonical realm summary contract
- Added the serializable `PrototypeRealmPoliticalSummary` read model.
- The snapshot identifies the requested faction and its resolved sovereign root.
- It reports realm membership, independent members, and direct vassals separately.
- The summary is derived from the existing faction hierarchy; no second ownership or allegiance store was introduced.

### 676–680 — Nested realm membership aggregation
- Added `GetRealmPoliticalSummary(factionId)`.
- A request made for a nested vassal resolves to the same sovereign realm as a request made for its sovereign.
- Eliminated and null faction records are excluded from aggregates.
- Unknown factions return an empty summary rather than throwing or fabricating a sovereign.

### 681–685 — Vassal loyalty-state reporting
- Aggregates loyal, restless, disloyal, and rebellion-state vassal counts.
- Uses the existing `PrototypeVassalRules.GetVassalState` thresholds; no new discontent threshold or rebellion behavior was invented.
- Average vassal loyalty and discontent are integer averages over living non-sovereign realm members.
- This is a read-only report and does not advance the hourly vassal tick.

### 686–690 — Realm holdings and prestige overview
- Aggregates controlled settlement count, controlled region count, and prestige across living realm members.
- Totals use 64-bit fields to avoid narrow integer accumulation.
- Direct vassal count remains distinct from total nested realm membership.
- Existing territory ownership, tribute calculation, ruler rank, and vassal policy rules remain authoritative and unchanged.

### 691–695 — Nested hierarchy validation
- Added a 45-faction fixture with one sovereign, two direct vassals, and two nested vassals.
- Covers all four existing vassal states in one deterministic summary fixture.
- Verifies average loyalty/discontent and aggregate holdings/prestige.
- Confirms querying from a nested vassal resolves the sovereign realm and unknown IDs return an empty result.

### 696–700 — Static integration review and milestone closeout
- Re-fetched the current development-branch source before each update and committed only to `feat/fantasy-manhwa-3d-foundation`.
- Reviewed the summary implementation for null/eliminated-member filtering, deterministic hierarchy traversal, and read-only behavior.
- Existing vassal acceptance, tribute tick, rebellion state, faction elimination, reconstruction, and diplomacy transition rules were preserved.
- Static source checks are not a substitute for Unity compilation or running the Editor validation menu. Those checks remain pending user-side verification.



## Foundation 701–705 — continuous settlement construction work

- Changed settlement construction advancement to consume elapsed campaign hours in queue order.
- Remaining hours after one completed order now carry into the next queued order at the same settlement during the same campaign tick.
- Construction still completes sequentially; later orders cannot bypass an invalid or incomplete head order.
- Completed facilities continue to become productive only after their own work duration finishes, and development/prosperity gains are applied once per completed order.
- Added an editor validation fixture that queues two consecutive farm upgrades and advances exactly 48 work hours, checking both levels complete and the queue empties.
- No construction costs, facility production rates, campaign tick duration, or player/AI command rules were changed.
- Static source review only; Unity compilation and All Campaign Check remain pending.


## Foundation 706–710 — deterministic settlement production queries

- Removed a hidden world-state mutation from hourly and regional production queries.
- Settlements with a legacy or unset specialization now infer the terrain-based specialization into a local calculation variable instead of writing it back into the saved tile.
- Production values remain based on the same terrain, settlement tier, development level, and facility-level formulas; this change does not rebalance yields.
- Added an editor validation that sets a capital's specialization to the legacy unset value, queries hourly production, and verifies the saved tile remains unchanged while production is still returned.
- Existing facility levels continue to contribute to their corresponding resource yields; no AI/player economy rules or starting resources were changed.
- Static source review only; Unity compilation and All Campaign Check remain pending.


## Foundation 711–750 — settlement and regional economy intelligence

### 711–720 — Settlement-level production queries
- Added a settlement production query that returns the hourly output for one owned settlement.
- Extracted the shared tile-production calculation so faction totals, regional totals, and settlement-level queries use the same production formula.
- Ownership, eliminated-faction, invalid-coordinate, and non-settlement checks return an empty resource bundle rather than exposing another faction's output.
- Added validation for local output, facility contributions, and unauthorized queries.

### 721–730 — Facility-only and settlement aggregation
- Added a facility-only hourly production query for farms/pastures, lumberyards, quarries, mines, and markets.
- Added faction-wide settlement-only production and region-scoped settlement-only production queries.
- Separated terrain-tile yields from settlement yields while retaining the same combined faction and regional production totals.
- Added validation that all nine regional settlement-only totals reconcile to the faction settlement-only total.

### 731–740 — Construction workload reporting
- Added per-settlement queued order count and remaining work-hour queries.
- Added faction-wide and region-scoped remaining construction work-hour summaries.
- Remaining work uses non-negative per-order values and widened accumulation before clamping to the existing integer result contract.
- Invalid region IDs, eliminated factions, unknown ownership, and missing queues return safe zero values.

### 741–745 — Construction queue overview
- Added faction-wide and region-scoped construction queue order counts.
- Queue counts include only non-null orders belonging to valid settlements owned by the requested faction.
- Added validation that settlement, faction, and region queue counts and work-hour totals agree for a multi-order fixture.
- Unauthorized faction queries and invalid region IDs are checked for zero results.

### 746–750 — Integration review and milestone closeout
- Re-fetched the exact development-branch file before every source, validation, and progress-document update.
- Shared production formulas are centralized in one tile/settlement calculation path; existing terrain, specialization, development, and facility yields are unchanged.
- No starting resources, player/AI command permissions, campaign tick duration, construction costs, vassal rules, or save schema were changed.
- Existing validation checks were retained and extended; no validation suite was removed.
- Source-level review only. Unity compilation, the Territory Expansion Checks menu, and the full All Campaign Check still require execution in Unity 6000.6.12f1.

## Foundation 751–800 — Settlement development intelligence

### 751–760 — Regional settlement composition
- Expanded derived regional snapshots with settlement tier counts (hamlet, town, city, capital).
- Added average settlement development level and total specialist facility levels to regional summaries.
- Tier counts intentionally include only recognized tier values; unknown legacy/future values do not fabricate a tier.
- Facility totals and population aggregates use widened accumulation and clamp to the existing integer result contract.
- Existing region ownership, occupation, loyalty, prosperity, and save data remain authoritative and unchanged.

### 761–770 — Faction and region settlement summaries
- Added PrototypeFactionSettlementSummary as a read-only aggregate for one faction, optionally scoped to one strategic region.
- Reports settlement count, population, average prosperity/development, tier distribution, and total specialist facility levels.
- Faction-wide results can be reconciled against the sum of all nine region-scoped results.
- Invalid region IDs, unknown factions, and eliminated factions return empty summaries; no hidden state is mutated.

### 771–780 — Aggregation integrity and defensive bounds
- Added editor checks that regional tier counts, population, development, and facility levels match the underlying owned settlement tiles.
- Added extreme-value coverage for negative development, out-of-range prosperity, unknown tier values, and large population/facility totals.
- Aggregation clamps prosperity to 0–100, ignores negative development/facility values, and saturates totals at int.MaxValue.
- No new growth rates, building costs, tax rules, or population growth behavior were introduced.

### 781–790 — Save/restore consistency
- Added a save-copy/restore validation for the new derived settlement summary.
- Confirms faction-wide settlement counts, population, prosperity, development, and facility totals are identical after restore.
- Confirms regional facility aggregation also remains consistent after restore.
- Summary values remain derived from existing territory tile data; no additional persisted fields or save migration are required.

### 791–800 — Integration review and milestone closeout
- Re-fetched the exact development-branch source before each update and committed only to feat/fantasy-manhwa-3d-foundation.
- Retained existing regional ownership and diplomatic/vassal rules; no player/AI rule divergence or starting-resource changes were made.
- Existing validation checks were retained and extended.
- Static source inspection only. Unity compilation, Territory Expansion Checks, and the full All Campaign Check must be run in Unity 6000.6.12f1 before treating this milestone as editor-validated.

## Foundation 801–810 — Settlement directory snapshots

- Added the read-only `PrototypeSettlementOverview` snapshot for owned settlements.
- Each snapshot exposes settlement identity and coordinates, tier, population, prosperity, specialization, development, facility levels, garrison, fortifications, loyalty, construction queue workload, and hourly resource production.
- Added `GetFactionSettlementOverviews(factionId, regionIndex)` for faction-wide or one-region settlement directories.
- Results are detached value snapshots and sorted deterministically by settlement ID, then coordinates; callers cannot mutate campaign tile state through the returned list.
- Unknown factions, eliminated factions, and invalid region scopes return an empty list. Production and queue values reuse the existing authoritative settlement query paths.
- Added validation for faction/region count reconciliation, regional filtering, deterministic ordering, detached snapshots, and invalid/unauthorized queries.
- No economy rates, construction costs, starting resources, ownership rules, or save fields were changed.
- Static source inspection only; Unity compilation and All Campaign Check must be run in Unity 6000.6.12f1.

## Foundation 811–850 — Direct settlement detail lookup

### 811–820 — Settlement identity lookup
- Added `GetFactionSettlementOverview(factionId, settlementId)` for retrieving one settlement's detached detail snapshot by stable settlement ID.
- The query verifies that the faction exists, is not eliminated, and currently owns a valid settlement with that ID.
- Missing IDs, blank inputs, unknown factions, and eliminated factions safely return null.

### 821–830 — Ambiguity and query efficiency
- Duplicate settlement IDs are treated as ambiguous and return null instead of silently selecting one tile.
- The lookup scans authoritative territory tiles directly rather than allocating a full faction directory for every detail request.
- Directory listing and individual lookup now share one snapshot-projection method, keeping displayed fields and defensive clamping consistent.
- The shared projection continues to use authoritative hourly production and construction workload queries.

### 831–840 — Editor validation
- Added validation that an ID lookup matches the corresponding faction directory snapshot, including identity, coordinates, and population.
- Added a duplicate-ID fixture to verify ambiguous identities are rejected, then restores the fixture tile's original ID.
- Added null-result checks for unknown factions and blank settlement IDs.
- Existing directory ordering, region filtering, detached-snapshot, ownership, and aggregate reconciliation checks remain in place.

### 841–850 — Integration review and closeout
- Re-fetched the exact development-branch files before each update; changes were committed only to `feat/fantasy-manhwa-3d-foundation`.
- The new API is read-only and does not change ownership, economy rates, construction costs, faction rules, save data, or player/AI behavior.
- Static source inspection reports balanced braces in both modified C# files and confirms the lookup, shared projection, and duplicate-ID validation are present.
- Unity compilation and the full All Campaign Check have not been run by this workflow; they remain required in Unity 6000.6.12f1.

## Foundation 851–900 — Strategic region management snapshots

### 851–860 — Consolidated region overview contract
- Added `PrototypeTerritoryRegionOverview` as a detached read model for one strategic region.
- The overview includes the region's derived territory status, faction control rows, and the settlements located in that region.
- Added `PrototypeRegionFactionOverview` to report each controlling faction's land share, settlements, population, hourly economy, garrison, and construction workload.

### 861–870 — Region-to-faction economic and military data
- Added `GetRegionOverview(regionIndex)`, composing existing authoritative region, settlement, production, garrison, and construction queries.
- Faction rows follow the existing deterministic region-control ordering.
- Settlement entries are ordered by faction ID, settlement ID, then coordinates.
- Invalid region indices return null; no new regional ownership or economy rules are introduced.

### 871–880 — Faction regional management directory
- Added `GetFactionRegionOverviews(factionId)`, returning one row for each of the nine strategic regions in stable region-index order.
- Each row exposes owned land count, regional occupation percentage, settlement count/population, hourly resource production, garrison strength, and construction workload.
- Unknown and eliminated factions return an empty list.
- All figures are derived from existing territory and economy query paths; no duplicated persistent regional state was added.

### 881–890 — Cross-query and partition validation
- Added region overview validation against the authoritative region-control list, faction settlement summaries, hourly production, garrison, and construction queries.
- Added checks that every listed settlement belongs to the requested region and resolves through its owning faction's settlement lookup.
- Added validation that faction regional rows cover all nine regions and reconcile settlement counts, population, production, garrisons, and construction workload to faction-wide totals.
- Added detached-snapshot verification so mutating a returned settlement row cannot mutate the territory tile.

### 891–900 — Integration review and milestone closeout
- Re-fetched the exact development-branch files before every update; all changes were committed only to `feat/fantasy-manhwa-3d-foundation`.
- The new region and faction directory APIs are read-only and preserve existing ownership, economy, construction, diplomacy, save, and player/AI rules.
- Static source inspection is required before editor verification; Unity compilation and the full All Campaign Check remain pending in Unity 6000.6.12f1.

## Foundation 901–950 — Regional expansion frontier intelligence

### 901–910 — Reachable unclaimed region query
- Added `GetFactionUnclaimedFrontierRegions(factionId)` to identify strategic regions containing unowned land directly adjacent to a faction's current territory.
- Adjacency uses the same four cardinal directions as territorial claiming; diagonal contact does not create a reachable frontier.
- Only valid land tiles with no owner are reported, and region IDs are returned once in ascending order.

### 911–920 — Ownership and scope safety
- Unknown, blank, and eliminated faction IDs return an empty list.
- Invalid map dimensions or unavailable tile data are handled without mutating campaign state.
- Results are derived from current tile ownership and are not persisted as duplicate frontier state.

### 921–930 — Editor validation
- Added an independent tile-neighbor scan to compare the query result against every immediately reachable unowned land region.
- Validates uniqueness, ascending region order, exact region membership, and safe empty results for unknown and blank faction IDs.
- Existing territorial claim rules remain authoritative; the query only exposes planning information.

### 931–940 — Integration review
- The query can support regional expansion planning and future AI/UI decision-making without changing player or AI command execution.
- It does not claim tiles, spend resources, alter diplomacy, or change regional governance rules.
- Existing four-direction adjacency and ownership semantics are reused.

### 941–950 — Milestone closeout
- Re-fetched exact development-branch files before each update; changes are committed only to `feat/fantasy-manhwa-3d-foundation`.
- Static source inspection only. Unity compilation and the full All Campaign Check remain pending in Unity 6000.6.12f1.

## Foundation 951–960 — Settlement aggregate and directory consistency

- Unified faction settlement summary eligibility with the same owned-settlement predicate used by settlement directory snapshots.
- Strengthened the editor validation with an independent scan of authoritative territory tiles, requiring both the directory and faction summary counts to reconcile to that count.
- Corrected the diagnostic payload to report faction-wide summary count separately from the region-scoped summary count; the prior message mislabeled the region count as the faction count.
- No settlement ownership, growth, production, construction, diplomacy, or save rules were changed.
- Static source inspection only. Unity compilation and the full All Campaign Check must be rerun in Unity 6000.6.12f1.

## 2026-12-17 — Campaign rule normalization

- Removed the player-only legacy 3x3 regional economy bonus from hourly production. The territory settlement facility model is now the production authority for both player and AI; legacy region-economy fields remain serialized for save compatibility.
- Corrected the field-army recruitment labels to match the shared recruitment rules: 5 spearmen and 5 archers per order.
- Added canonical facility construction terms shared by player and AI commands: facility costs are resolved by facility type in the command executor and construction duration is 24 campaign work hours.
- Routed the campaign economy panel and settlement HUD facility actions into the territory settlement construction queue. Facility levels and production now change through construction completion rather than instant player-only upgrades.
- The previous AI prestige award on market queueing remains scheduled for the next normalization pass; it must be moved to market construction completion for all factions.
- Static source review only. Unity compilation and All Campaign Check have not been run in this environment.

### Construction validation correction — 2026-12-17

- The three construction assertions shared one root cause: the farm command was rejected before enqueue because the newly introduced canonical farm price (40 wood / 10 stone / 25 gold) contradicted the established AI farm investment rule and the validation fixture (20 wood / 15 gold).
- Corrected the canonical facility price table to preserve established AI economy costs: farm 20W/15G; lumberyard 30W/25G; quarry 25W/25G; mine 35W/15S/30G; market 25W/25S/35G; pasture 30W/15S/25G.
- Updated AI mercantile market affordability and order terms to match the shared market rule.
- Kept the original validation assertions unchanged. Static source checks confirm the fixture now affords the farm order, enqueue occurs before resource charging, and the existing 24-hour completion logic is intact.
- Unity compilation and All Campaign Check still require confirmation in the Unity editor.


## 2026-12-17 — Market prestige completion timing

- Added detached completion-event records to the shared territory construction advancement path. Each completed order reports its current owning faction, settlement ID, facility type, and completed level; incomplete work emits no event.
- Preserved the original integer-returning construction API as a compatibility wrapper, so existing callers and save data remain compatible.
- Removed the AI campaign's immediate market-count and +20 prestige award when an order is merely queued. Campaign-world AI rewards now occur only when the shared construction system reports a completed market, once per completed market order.
- Preserved the isolated mapless AI simulation's legacy immediate behavior because it has no territory queue or construction-completion clock.
- Added editor validation for zero completion events before the final work hour and exactly one ownership-scoped event when a facility completes.
- Static source review only; Unity compilation and All Campaign Check must be run in the editor.
- Prevented AI market over-queueing while a market order is already pending; the AI waits for that order's completion reward before deciding whether another market is needed.


## 2026-12-17 — Shared frontier claim parity validation

- Confirmed AI frontier expansion already submits the same `ClaimAdjacent` campaign command through `PrototypeCampaignCommandExecutor`; territory selection, adjacency, and ownership mutation remain centralized in `PrototypeTerritoryWorld.TryClaimAdjacent`.
- Added editor regression coverage that executes the same player-style command against two identical restored worlds and verifies identical selected coordinates, exactly one ownership increment, and exactly-once canonical costs (10 wood, 5 food, 5 gold).
- Added insufficient-funds coverage proving that a rejected frontier command leaves both treasury and territory ownership unchanged.
- No territory, diplomacy, vassal, or deterministic selection rules were changed.
- Static source review only; Unity compilation and All Campaign Check must be run in the editor.


## 2026-12-17 — Mutable campaign balance settings

- Added one shared mutable PrototypeCampaignBalanceSettings.Current object for facility construction costs, construction duration, specialist facility upgrades, settlement project funding, wall/defense upgrades, field-army recruitment costs/company sizes, and settlement-garrison recruitment costs/company sizes.
- Player construction and recruitment rules now resolve costs from the shared settings at execution time. Recruitment cost summaries and company-size labels are generated from the same resolved terms rather than separate display-only numbers.
- AI facility investment, field recruitment affordability, fortification investment, and garrison affordability now read the same settings. Mapless AI facility investments also deduct the canonical facility terms rather than a second set of literal costs.
- Existing default values are preserved as provisional tuning values; no save schema or serialized campaign state was changed. WorldPrototypeBootstrap exposes the serializable settings fields in the Unity Inspector so designers can tune values on the scene component.
- Updated field-army and settlement-garrison recruitment buttons/feedback to display configured company sizes instead of fixed labels; field-army recruitment panels now show live resource costs for all five unit types. Added editor validation that temporarily changes farm cost, construction duration, fortification cost, settlement project cost, spearmen/garrison costs, and company sizes, then verifies rules and displayed recruitment terms respond before restoring defaults.
- Static source review only. Unity compilation and All Campaign Check must be run in Unity 6000.6.12f1.


## 2026-12-17 — AI facility investment queue discipline

- AI facility investment now checks the faction-wide construction queue before selecting a site or spending resources. This applies to farms, lumberyards, quarries, mines, markets, and pasture orders, preventing hourly planning from queuing duplicate investments of the same facility type while an order is already underway.
- The abstract AI facility counters (farms, lumberyards, quarries, mines, and markets) now advance only in the mapless legacy simulation. Territory-backed campaigns use the territory model as the facility and production authority, so queued orders no longer inflate a second abstract ledger before completion.
- Existing market prestige remains awarded on actual construction completion in territory-backed campaigns. No starting resources, army composition, diplomacy, vassalage, war, or save schema was changed.
- Static source inspection only. Unity compilation and All Campaign Check must be run in Unity 6000.6.12f1.


## 2026-12-17 — AI territory facility ledger reconciliation

- Found a follow-on issue after separating legacy AI facility counters from territory-backed campaigns: the economy fallback still used the legacy lumberyard, quarry, and mine counters to decide whether the faction had reached its minimum industrial base. Those counters intentionally remain unchanged in territory campaigns, so the planner could repeatedly invest in the same facility category after each order completed.
- Replaced those territory-campaign checks with totals derived from owned settlement overview snapshots, using completed facility levels as the authoritative count. Mapless legacy simulation continues to use its original counters.
- Cleaned the surrounding legacy-counter guards so their scope is explicit; no recruitment, combat, diplomacy, vassalage, starting-resource, or save-schema rules changed.
- Static source inspection only. Unity compilation and All Campaign Check must be run in Unity 6000.6.12f1.


## 2026-12-17 — Territory facility ledger validation

- Added an editor validation that independently totals all six specialist facility levels from owned settlement tiles and compares them with the faction's detached settlement overview snapshots. This covers the exact overview data now consumed by territory-backed AI facility planning and catches missing, duplicated, or stale facility levels.
- The validation checks farms, lumberyards, quarries, mines, markets, and pasture while excluding non-owned tiles and non-settlement land.
- Static source inspection only. Unity compilation and All Campaign Check must be run in Unity 6000.6.12f1.


## 2026-12-17 — AI food-security construction validation

- Extended AI nation editor validation with a separate deterministic territory-backed food-crisis scenario. The test starts one AI sovereign with an empty food reserve and sufficient construction resources, advances the shared hourly campaign simulation, and verifies that its food-security goal queues a farm through the normal territory construction path.
- Advances a second campaign hour and independently counts queued farm orders across the faction's owned settlements, asserting that the existing queue guard prevents a duplicate investment while the first farm is still under construction.
- This adds coverage for the territory-backed campaign path; the earlier mapless food-crisis check remains intact. No food upkeep coefficients, starting resources, recruitment costs, diplomacy, or save schema were changed.
- Static source inspection only. Unity compilation and All Campaign Check must be run in Unity 6000.6.12f1.


## 2026-12-17 — AI food-crisis military spending guard validation

- Extended the deterministic territory-backed food-crisis scenario to snapshot the AI field army before the crisis decision and verify that spearmen, archers, and cavalry are unchanged while the food-security goal is active.
- This confirms that the AI does not divert crisis reserves into ordinary field-army recruitment while its food-security response is being prioritized. The check exercises the existing strategic-goal decision path; no recruitment prices, upkeep coefficients, unit counts, or combat rules were modified.
- Static source inspection only. Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-17 — AI food shortage recovery validation

- Added a deterministic mapless campaign scenario that begins with no food and verifies the AI records one shortage hour, selects food security, and invests in its first recovery farm through the existing decision path.
- Advances the next hourly production/upkeep cycle with further construction spending disabled, then verifies that a positive post-upkeep food reserve clears the shortage-duration counter.
- The check deliberately uses the existing production and upkeep coefficients; it does not add starvation penalties, alter army upkeep, or change resource/cost balance.
- Static source inspection only. Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-17 — AI recruitment food reserve discipline

- AI recruitment affordability now includes the existing field army's next hourly food upkeep plus the upkeep of the proposed company, in addition to the unchanged shared one-time recruitment cost.
- Per-unit upkeep weights reuse the established campaign convention: infantry/archers 1, cavalry/ram 2, catapult 3. These are upkeep coefficients already used by the hourly payment calculation, not new balance values.
- The hourly upkeep calculation now calls the same helper, preventing the affordability estimate and actual field-army upkeep from drifting apart.
- Added an editor scenario intended to confirm that an AI with a positive but insufficient post-recruitment reserve does not expand its army.
- No player recruitment rules, recruitment prices, starting forces, or territory garrison upkeep values were changed. Static review only; Unity validation pending.


## 2026-12-17 — AI closed-frontier settlement planning

- Connected the existing reachable-unclaimed-frontier query to the AI expansion decision. The AI now issues a shared adjacent-claim command only when a claimable frontier actually exists.
- When the frontier is closed, the AI skips the failed-claim cooldown and immediately continues its existing settlement-development decision path instead of wasting 4–7 campaign hours waiting to retry an impossible claim.
- Added an editor scenario that assigns all remaining unowned land to another faction, confirms AI_001 has no reachable unclaimed frontier, and checks that its settlement-development decision proceeds without setting an expansion cooldown.
- The shared claim executor, claim costs, deterministic tile selection, settlement project costs, ownership, diplomacy, war, vassalage, and save data are unchanged.
- Static source inspection only. Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-17 — AI frontier expansion food reserve

- Added an AI-only affordability guard before the shared frontier-claim command. A claim now requires the canonical 10 wood / 5 food / 5 gold payment plus one full next-hour field-army and settlement-garrison food upkeep reserve.
- If the next upkeep reserve would be consumed, the AI skips the claim attempt and continues its existing settlement-development decision without starting an expansion retry cooldown.
- Added deterministic editor coverage for a reachable frontier with a large field army and a food reserve that is sufficient for the current hour but insufficient for the next upkeep plus claim payment.
- The player claim command, canonical claim price, field/garrison upkeep coefficients, territory ownership, war, diplomacy, vassalage, and save data are unchanged.
- Static source inspection only. Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — AI upkeep reserve validation corrections

- Fixed a real AI recovery-path gap: the emergency spear-company fallback previously bypassed the shared AI affordability check and could spend food reserved for the next hourly field-army upkeep. It now uses the same tunable recruitment terms and upkeep-reserve guard as every other AI recruitment path.
- Strengthened the recruitment regression fixture so it actually enters the army-recovery goal with enough food to avoid the food-crisis goal, but not enough to pay for recruitment and preserve the next upkeep cycle. The assertion now verifies the original 80 spearmen remain unchanged.
- Increased the frontier-reserve fixture's starting food while retaining a reserve deficit after current-hour upkeep, so it independently checks the next-hour reserve guard rather than failing because current upkeep exhausts the treasury.
- Made the closed-frontier scenario use AI_003, whose deterministic expansion doctrine keeps the test focused on the no-frontier settlement-development path; the result is located by faction ID rather than assuming result-list position.
- Static source checks only. Unity compilation and the full All Campaign Check must be rerun in Unity 6000.6.12f1.


## 2026-12-18 — Isolated AI frontier regression fixtures

- Reworked the empty-frontier test to run only AI_003 in its simulation instance. This prevents unrelated AI nations, their turns, or faction-result ordering from influencing the assertion. The test now verifies the actual settlement-project counter advances to stage one while the expansion cooldown remains untouched.
- Reworked the food-reserve test to run only AI_001 and calculate the fixture treasury from the territory's actual garrison upkeep and hourly food production. After the normal production/upkeep phase the nation has exactly 150 food: above the food-crisis threshold, but below the food required to pay a frontier claim and retain the next full upkeep reserve. The assertion resolves the result by faction ID and checks the exact remaining food.
- No campaign behavior, starting resources, costs, or war/diplomacy rules changed in this correction. Static source checks only; Unity All Campaign Check remains pending.


## 2026-12-18 — AI frontier fixture balance independence

- Replaced fixed settlement-project fixture resources with the active shared balance settings, so the closed-frontier settlement-development check remains valid when designers tune project prices.
- Sized the reserve-test field army from the territory's actual hourly food production before calculating the starting treasury. This prevents the previous fixed 400-spearman fixture from requiring a negative starting food balance on higher-production maps; the normal production/upkeep pass still leaves exactly 150 food.
- No AI decision rules, claim costs, upkeep coefficients, player behavior, or save data changed. Static source review only; Unity All Campaign Check remains pending.


## 2026-12-18 — Settlement HUD uses live balance settings

- Removed duplicated wall and defensive-works price formulas from the settlement HUD. Their displayed wood, stone, iron, and gold costs now come from the same `PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms` calculation used by the command rules, so balance edits are reflected in both eligibility and presentation.
- Facility construction feedback and the settlement panel's construction-time hint now read the configured `ConstructionWorkHours` instead of displaying a fixed 24-hour value.
- This is a presentation/feedback consistency fix only: no prices, construction durations, campaign state, save schema, or AI/player command behavior were changed. Static source review only; Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Correct AI expansion cooldown regression expectations

- Root cause of the two reported AI nation assertions: `PrototypeAiNationState.nextExpansionTurn` is initialized to `1`, but both validation scenarios incorrectly asserted it must remain `0`. The implementation correctly leaves the existing cooldown unchanged when no frontier is available or when the food reserve blocks a claim; it does not reset the state to zero.
- Updated both scenarios to capture each nation's cooldown immediately before `AdvanceHour` and assert that the value is unchanged afterward. This tests the intended behavior without coupling validation to a particular default cooldown value.
- No AI decision logic, economy, resource costs, save data, or campaign rules were changed. Static source checks only; Unity compilation and All Campaign Check must still be run in the editor.

## 2026-12-18 — In-game campaign chronicle

- Added a CHRONICLE toggle to the campaign HUD. When opened, it displays the six newest entries from the campaign's existing event history, including construction completions, AI expansion, diplomacy, vassal changes, wars, battles, and territorial captures.
- The panel reads the existing `GetCampaignChronicle()` snapshot source; it does not create a second event ledger, change event ordering, alter save data, or modify campaign simulation rules.
- Added the chronicle panel to HUD pointer blocking so map clicks behind the open panel cannot accidentally select or command territory.
- Static source inspection only. Unity compilation, visual layout review, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Player frontier battle intelligence

- When the selected field army targets a hostile border holding during an active war, the march order now includes a pre-battle intelligence summary: friendly field power, known enemy field-army power at the target tile, local garrison strength, wall and defensive-works levels, loyalty, available siege engines, and the selected battle order.
- The preview reads the current territory tile and existing campaign-army force snapshot; it does not reserve resources, change battle calculations, reveal unrelated faction data, or guarantee an outcome. The encounter still revalidates ownership, war status, and border eligibility on arrival before resolving combat.
- No combat coefficients, casualties, siege damage, war score, territory ownership, or save schema changed. Static source inspection only; Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Drawn battles count toward war exhaustion

- Corrected campaign battle accounting so a resolved draw still increments the active war's battle count while contributing zero war score. This is important to the existing AI stalemate/war-exhaustion peace thresholds, which use battle count as well as elapsed campaign hours.
- Applied the same zero-score recording path to player-initiated field battles, player-frontier encounters, AI-vs-AI battles, and AI attacks against the player realm. Retreats that occur before combat remain excluded.
- Extended war-system editor validation to verify that a zero-score battle increments the battle count without changing the accumulated war score. No peace thresholds, combat outcomes, territory rules, balance values, or save schema changed.
- Static source checks only. Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Unified siege results and army recovery

- Corrected campaign battle reporting so the displayed wall and defensive-works damage includes both the combat engine's base damage and the additional damage from surviving dispatched vassal siege engines. Applied consistently to AI-vs-AI, AI-vs-player, and player-led frontier battle summaries.
- Campaign army post-battle recovery now uses the total applied siege damage, not only the vassal-support portion. AI attacks against the player realm now use the same casualty-and-siege recovery calculation as AI-vs-AI campaigns instead of a fixed two-turn cooldown.
- Added deterministic checks for the recovery cooldown at zero, nonzero siege damage, and combined casualty/siege damage. No combat outcome, casualty ratio, siege damage formula/cap, territory capture rule, diplomacy rule, or save schema changed.
- Static source checks only. Unity compilation, in-game battle-log review, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Player-led vassal siege support

- Connected the player's direct vassal-strike encounter to the shared campaign siege-damage calculation. After combat casualties are applied, surviving player-owned siege engines and casualty-adjusted vassal dispatch engines both contribute to persistent wall and defensive-works damage.
- The existing assault result damage remains intact; vassal siege damage is additive and uses the same damage caps/formulas as AI campaign battles. The battle summary now reports the additional wall and works damage from vassal support.
- Added deterministic checks for combined player/vassal engines and fully destroyed vassal engines. No dispatch size, food cost, casualty ratio, combat outcome, capture rule, or save schema changed.
- Static source checks only. Unity compilation, in-game siege review, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Vassal siege-engine contribution

- Fixed a siege calculation gap in campaign battles: vassal support rams and catapults were included in the battle force and siege-readiness check, but only the sovereign army's surviving siege engines contributed persistent wall/building damage.
- Campaign battles now include dispatched vassal siege engines after applying the same battle casualty ratio. Destroyed siege engines add no damage; surviving rams/catapults contribute to wall damage, and surviving catapults contribute to defensive-works damage, using the existing damage caps and formulas.
- Applied to AI-vs-AI fronts and AI invasions of the player realm. No combat casualty coefficients, support dispatch sizes, siege damage caps, capture rules, war score, or save schema changed.
- Added deterministic editor checks for surviving and destroyed vassal siege engines. Static source checks only; Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — AI wartime field-army recovery parity

- Compared player and AI field-army recovery paths. Player recruitment uses the shared campaign recruitment executor and can reconstitute a defeated force at the nearest friendly settlement; AI recruitment uses the same canonical command/rules and configured company sizes, while its strategic planner preserves a food reserve before rebuilding during war.
- Confirmed AI campaign casualties are applied directly to the nation force ledger used by campaign battle resolution, and the campaign army map record remains the faction's strategic position rather than a second unit roster. This avoids maintaining duplicate AI troop counts.
- Added an editor regression fixture for an AI sovereign reduced to zero field strength during an active war. With sufficient food and configured recruitment resources, its next hourly decision must prioritize StrengthenArmy and recruit a spear company through the shared command path.
- No new recovery costs, troop targets, combat rules, food upkeep values, map positions, or save fields were introduced. Static source review only; Unity compilation, AI Nation Administration Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Campaign army editor-validation accessibility fix

- Fixed the Unity Editor compile errors in `PrototypeCampaignArmyValidation`: the shared siege wall-damage, siege building-damage, and post-battle recovery calculation methods are now public so the separate Editor assembly can call the same production rules.
- No formulas, balance values, combat behavior, validation expectations, or save data changed. Static source checks confirm all three signatures are present and the edited script has balanced braces and parentheses.
- Unity compilation and Campaign Army Checks / All Campaign Check still need to be run in Unity 6000.6.12f1.


## 2026-12-18 — AI field-army reconstitution and frontline participation review

- Traced the complete AI campaign battle path after wartime recruitment: the AI nation's unit ledger is the sole troop-strength source used to construct attacker/defender combat forces; the campaign-army record supplies strategic position, target, order, and recovery cooldown. No duplicate troop roster or second respawn record is needed.
- Confirmed the hourly campaign army system reconciles and retains a living AI faction's existing map record, moves it toward the nearest legal border pair after its recovery cooldown, and resolves combat using the current nation force ledger. A defeated/retreating force therefore returns to the existing front through normal movement rather than being teleported or duplicated.
- No production-code change was made because the inspected flow already preserves this behavior; adding a second AI respawn path would risk desynchronizing army positions and troop counts. The next targeted regression should exercise the full sequence (zero-strength retreat → shared AI recruitment → cooldown → frontier march → combat) in Unity Editor validation.
- Static source trace only. Unity compilation and AI Nation Administration / Campaign Army / All Campaign checks remain pending in Unity 6000.6.12f1.


## 2026-12-18 — End-to-end AI field-army recovery regression

- Added a deterministic Campaign Army Editor validation scenario with a living AI sovereign at zero field strength, an active war, and sufficient resources for recovery.
- The scenario runs the AI administration tick through the shared recruitment rules, verifies the existing campaign-army record is retained without duplication, advances the campaign battle system through the recovery/march cycle, and requires the rebuilt force to enter an actual sovereign-vs-sovereign battle.
- The final assertion also checks campaign-army integrity after re-engagement. No production combat, recruitment, cooldown, or save rules were changed.
- Static checks: modified validation source has balanced braces and parentheses and the expected end-to-end assertions are present. Unity compilation and the Campaign Army / AI Nation Administration / All Campaign validation menus remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Correct defeated-army recruitment validation fixture

- Fixed a false-negative in PrototypeRecruitmentValidation: the prior fixture created a new controller with its default starting force, so it never entered the defeated state despite its test label.
- The fixture now applies a 100% campaign battle loss, explicitly verifies zero total strength and IsDefeated, adds a five-spearman replacement company, rallies the army at the settlement test position, and verifies restored strength and position.
- Production recruitment and combat code were not changed. Static brace/parenthesis checks are balanced. Unity compile and the Recruitment Rule Checks / All Campaign Check must be rerun in the Editor.


## 2026-12-18 — AI stalemate peace and post-war diplomacy regression

- Added a deterministic campaign-war validation for the AI stalemate peace path: two adjacent AI sovereigns declare a zero-score war, reach the 48-hour stalemate threshold, and conclude in white peace without a territorial transfer.
- The regression verifies the war record is closed with WhitePeace and the expected end turn, post-war diplomacy records the cold-peace relation penalty once, and repeated reconciliation does not duplicate that penalty.
- No production war, diplomacy, vassal, or territorial rules were changed. Static source balance checks pass; Unity Campaign War Checks and All Campaign Check remain pending Editor execution.


## 2026-12-18 — Bounded AI post-war field-army recovery

- AI sovereigns with a recently concluded war now temporarily prioritize rebuilding a depleted mobile field army, even after the active-war flag is cleared. The recovery window is 24 campaign hours and uses the already persisted diplomacy `lastWarConclusionTurn`; no new save fields or migration are required.
- Recovery is only prioritized when the nation has at least 100 food and remains below the existing settlement-scaled field-force target. Recruitment still executes through the shared campaign command/recruitment rules and existing food-upkeep reserve safeguard.
- Added AI Nation validation for recovery after white peace and for expiry beyond the recovery window. No player rules, war settlement rules, vassal rules, or recruitment prices were changed.
- Static braces/parentheses checks pass. Unity AI Nation Checks and All Campaign Check remain pending Editor execution.

## 2026-12-18 — Staged AI post-war economic recovery

- Extended the existing 24-hour post-war recovery window into a staged recovery policy: food security takes priority below 100 food or during a shortage; once food is sustainable, a depleted mobile field army is rebuilt; after the army reaches its existing settlement-scaled target, depleted food/wood/stone/iron/gold reserves trigger the existing economy-development decision path.
- The policy reuses existing goals, facility rules, recruitment rules, food upkeep, and reserve thresholds. Active-war behavior is unchanged; no new balance values, save fields, or diplomacy/war rules were added.
- Added an AI Nation regression for a post-war sovereign whose field army is already sustainable but whose economic reserves are depleted.
- Static source inspection only. Unity AI Nation Checks and All Campaign Check remain pending Editor execution.

- Follow-up validation hardening: corrected the economy-recovery fixture to account for its field army's hourly food upkeep, and added a separate regression proving that post-war food shortage takes priority over army rebuilding. Unity Editor execution remains pending.

## 2026-12-18 — Settlement construction queue progress in HUD

- Added a live construction-queue summary to the selected player settlement panel. It shows the number of queued orders, total remaining campaign hours, the active order, and the next two orders with facility type, target level, and each order's remaining work hours. Additional orders are counted without flooding the HUD.
- The display reads the existing persisted tile queue and ownership-scoped workload getters; it does not create a duplicate queue, reveal foreign settlement queues, alter construction timing, change resource charges, or modify save data. The settlement panel and pointer-blocking bounds were expanded together to keep map input from passing through the new UI area.
- Extended Territory World validation to advance a two-order queue partially and verify the exact order sequence, target levels, per-order remaining work (12h and 29h), and reconciled 41h settlement/faction/region totals.
- Queue cancellation was not added because the project has no established refund rule for already-paid construction costs. Static brace/parenthesis checks pass; Unity compilation, HUD layout review, Territory World checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Make the player's realm readable on the campaign map

- The campaign map previously rendered all faction frontiers with similar visual weight, and it drew borders between the player's sovereign holdings and its own vassal holdings even though both belong to the player's political realm.
- Territory frontier rendering now treats the player and its vassals as one political realm for map readability: internal player-realm borders are hidden, while the external realm boundary receives a thicker gold highlight. Other faction borders retain their existing faction-color treatment.
- Added a compact map key to the settlement management HUD: gold border = player realm, city marker = settlement, click a tile to inspect.
- No ownership, diplomacy, vassal, war, economy, or save rules changed. Static source review only; Unity compilation, visual map inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Clarify player-realm map identity

- Completed the player-realm frontier implementation by adding the political-root resolver used by the map renderer. A faction is treated as part of the player's realm only when PrototypeFactionHierarchy.AreInSameRealm("PLAYER", factionId) confirms it; this preserves separate ownership while grouping vassal territory visually.
- Added a restrained gold ground marker to player-realm settlement models so friendly settlements remain identifiable without relying on small roof banners or extra decorative buildings.
- This is a visual-only change. Territory ownership, vassal hierarchy, diplomacy, campaign commands, and save data are unchanged. Static source checks are recorded below; Unity compile, visual review, and All Campaign Check remain required in the Editor.


## 2026-12-18 — Reduce settlement visual clutter at campaign-map zoom

- Tightened settlement-detail LOD thresholds from 0.88/1.12 to 0.45/0.60. District props (specialist facility miniatures, houses, storehouses, watch towers, defensive structures) now stay hidden at normal strategic map zoom and appear only when the camera is brought substantially closer to inspect a settlement.
- Core settlement silhouettes, faction banners, player-realm gold rings, territory borders, and all underlying settlement/facility/defense data remain unchanged. This is a presentation-only change; no economy, construction, ownership, diplomacy, or save rules changed.
- Static source checks only. Unity compilation, camera/LOD visual review, and All Campaign Check remain pending in Unity.


## 2026-12-18 — Make settlement facility levels understandable in the management panel

- Replaced compressed facility abbreviations (F/L/Q/M) in the selected-settlement summary with explicit names and level labels: Farm, Lumberyard, Quarry, Mine, Market, Pasture.
- Expanded the summary area and settlement panel height to fit the additional readable lines without moving the existing facility, defense, garrison, and construction queue controls out of the panel.
- Preserved facility values, resource costs, construction timing, queue behavior, and save data. Static source checks only; Unity compilation, visual layout review at supported resolutions, and All Campaign Check remain pending.


## 2026-12-18 — Open new campaigns on the player's capital

- New campaign generation now automatically selects the player's capital settlement after the territory, settlement, army, and economy systems are initialized. The settlement management panel therefore opens with the player's own site selected, its facility levels and garrison visible, and the gold tile outline already placed.
- If a migrated or reconstructed map has no tile named `CAPITAL_PLAYER`, selection falls back deterministically to the first valid player-owned settlement. If no player settlement exists, generation safely leaves the current selection unchanged.
- This is a presentation/usability improvement only: it does not change starting resources, ownership, economy, AI, army orders, or save schema. Static source review only; Unity compilation, new-campaign visual inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Campaign simulation speed controls

- Added visible 1x, 2x and 3x simulation speed controls to the campaign HUD's top bar.
- The selected speed is retained when pausing and resuming; selecting a speed also resumes the simulation at that rate.
- Campaign time remains driven by the existing fixed-hour accumulator and scaled frame time, so the controls change playback speed without changing campaign-hour phase ordering or deterministic hourly rules.
- Unity compilation, HUD layout inspection at target resolutions, and All Campaign Check remain pending in the Unity editor.

## 2026-12-18 — Campaign speed and pause hotkeys

- Added keyboard shortcuts to complement the campaign HUD controls: 1 / 2 / 3 (including numpad) select 1x / 2x / 3x simulation speed; Space toggles pause and resume.
- Selecting a speed while paused resumes at that speed. Space resumes at the last selected speed.
- Shortcuts are ignored when the campaign is concluded; campaign simulation still uses the existing fixed-hour clock.
- Unity compilation, in-game keyboard verification, and All Campaign Check remain pending in the Unity editor.
- Also ensured loading a saved campaign and confirming a new campaign restore simulation at the last selected speed, avoiding a campaign remaining frozen after a load/new-game action performed while paused.


## 2026-12-18 — Show realm war status in the command panel

- Added persistent player-realm war visibility to the command panel: active opponents with the player's relative war score, plus the sovereign realm's queued fronts and next opponent.
- The display uses the existing war-system summaries, so it reflects political-root membership, queued-front ordering, and the same war-score values used by peace/victory resolution. It does not alter declarations, AI mobilization, battle resolution, siege, diplomacy, or save data.
- Expanded the command panel to fit the additional status lines without overlapping the existing diplomacy, recruitment, expansion, and field-army controls. Static source checks only; Unity compilation, narrow-resolution HUD layout review, and All Campaign Check remain pending in Unity.


## 2026-12-18 — Selected-frontline military intelligence

- Added a selected-territory frontline readout to the realm command panel. It reports actual stationed spearmen/archers, wall level, defensive works level, and hostile sovereign campaign armies at Manhattan distance one, including strategic order and map coordinates.
- Hostile army detection uses existing active-war and political-root queries; proximity is not mislabeled as a siege and no movement/combat/war rules are modified.
- Expanded and repositioned the command panel to preserve existing controls. No save schema changes. Static source checks only; Unity compilation, UI fit at target resolutions, and All Campaign Check remain pending.


## 2026-12-18 — Surface siege damage in player defense reports

- Extended the selected-frontline defense readout to include the territory's current loyalty alongside garrison, wall, and defensive-works levels.
- Player field-army battle history now includes actual wall and defensive-works damage from AI border assaults, matching the detail already present in the campaign chronicle. This makes repeated assault attrition visible without inventing a persistent siege timer or changing the existing hourly battle model.
- Hardened the Campaign Army Editor regression fixture with a fortified player-realm frontier and an assertion that an invading siege force produces wall or defensive-works damage in its battle result.
- No capture thresholds, combat formulas, movement, diplomacy, or save schema changed. Static source checks only; Unity compilation and Campaign Army / All Campaign validation remain pending in Unity 6000.6.12f1.
\n\n## 2026-12-18 — Make frontier capture outcomes explicit\n\n- Tightened the pure combat capture flag: an assault must be won by the attacker, fully break the defending force, and reduce loyalty to zero before it can report a capture. A zero-loyalty tile whose defenders win can no longer be flagged as captured.\n- Campaign territory transfer now returns actionable rejection reasons for inactive campaigns, missing wars/data, disconnected frontiers, changed ownership, missing eligible recipients, and capital/border transfer-rule rejection.\n- Player field-army battle reports display a blocked-capture reason and still order a withdrawal when transfer is rejected; a failed transfer no longer accidentally strands the army on hostile land.\n- Added an Editor regression assertion for a zero-loyalty holding whose garrison defeats the attacker. No save schema or diplomacy/war rules changed. Unity compile and Editor validation remain pending.\n

## 2026-12-18 — Validate frontline continuity after territory capture

- Extended Campaign Army Editor validation beyond the first successful border transfer: the campaign advances one additional strategic hour and checks that the attacker remains stationed within its newly expanded realm, the defender is displaced to territory still controlled by its realm, and the full campaign-army roster remains structurally valid.
- This closes a gap between the existing single-capture check and the longer siege/elimination scenario by explicitly checking the immediate post-capture transition before save/restore validation.
- No movement, capture, war, diplomacy, elimination, or save rules changed. Static source inspection only; Unity Campaign Army Checks and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Validate elimination of an existing campaign army

- Corrected the final-capital collapse fixture so the campaign army system is initialized before the last capital is captured. The previous fixture initialized armies after territorial elimination, which could not prove that the political transition removed a field army that existed during the war.
- The regression now requires the defeated sovereign's army record to exist before capture, then verifies the political transition removes that record, releases subordination, preserves valid territorial ownership, and leaves no campaign-army integrity issues.
- No production capture, war, political transition, movement, or save rules changed. Static source checks only; Unity Campaign Army Checks and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Verify endgame consistency after sovereign elimination

- Strengthened the final-capital collapse regression to verify the defeated faction's active war is concluded as an attacker victory, its historical record retains the exact elimination turn, the surviving opponent no longer sees that front as active, and the sovereign war queue reports no active war.
- Cross-checked the endgame evaluator: eliminated factions are excluded from hostile-realm checks, while a non-eliminated landless faction with a surviving campaign army still blocks victory (covered by the existing Campaign Endgame validation). No victory conditions, war outcomes, political transitions, or save fields changed.
- Static source review only. Unity Campaign Army Checks, Campaign Endgame Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Verify postwar vassal tribute and rebellion progression

- Added an AI Nation regression that creates a defeated sovereign as a player vassal through the canonical postwar submission API, then advances the actual AI hourly simulation. It checks the generous 10% tribute against each resource's hourly production, confirms the vassal's discontent falls and loyalty rises, and verifies the campaign tick releases the vassal as sovereign when harsh terms push discontent to the rebellion threshold.
- The production path remains unchanged: AI tribute is deducted through the existing resource-removal path and returned in the hourly result; the campaign loop credits that result to the player overlord. Rebellion continues to use the existing shared vassal rules and release transition. No balance values, save fields, or diplomacy/war rules changed.
- Static source checks only. Unity compilation, AI Nation Administration Checks, Vassal Rule Golden Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Surface vassal loyalty and tribute policy in the campaign HUD

- Added a compact political status readout to the Realm Command panel. Sovereign players now see direct vassal count, realm-average loyalty, and Loyal/Restless/Disloyal/Rebellion counts; selecting a direct vassal adds its current loyalty, state, and tribute policy/rate. If the player is a vassal, the same area instead shows the overlord, player loyalty/state, and the player's tribute policy/rate.
- Values are read from the canonical faction hierarchy and vassal rules; this is display-only and does not advance simulation, change tribute, or alter diplomacy. The existing frontline intelligence and command controls retain their layout positions.
- Static source checks only. Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Record vassal tribute and loyalty in the campaign chronicle

- Campaign chronicle entries for actual AI-vassal and player-vassal tribute transfers now identify the vassal and overlord, list the five resource amounts transferred, and show loyalty before and after the hourly political tick.
- AI hourly results carry the pre-tick discontent value so the chronicle can report the real loyalty transition (loyalty is 100 minus discontent). Player-vassal entries use the same before/after calculation. Existing rebellion, strike, tribute transfer, simulation order, and balance rules are unchanged.
- The existing chronicle retention and HUD display are reused; no save schema or new UI panel was introduced. Static source checks only. Unity compilation, AI Nation Administration Checks, Vassal Rule Golden Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Add policy and unrest context to vassal chronicle entries

- Tribute chronicle records now include the applied policy and the vassal's resulting political state in addition to transferred resources and before/after loyalty.
- Vassal strike refusals and rebellions now record the loyalty transition and resulting unrest state instead of only a generic event. Player and AI vassal paths use their existing hourly tick results; no additional simulation tick or rule change was introduced.
- Existing chronicle UI, retention, tribute calculations, and save data remain unchanged. Static source checks only; Unity compilation and campaign validations remain pending.


## 2026-12-18 — Centralize campaign HUD layout and pointer hit-testing

- Added `PrototypeHudLayout` as the single source of scaled panel rectangles for the top bar, left campaign panel, centre settlement panel, diagnostics, realm command, and chronicle.
- Updated `PrototypeSettlementHud` to draw panels and test pointer hits against those same rectangles. The resource summary now stops before the top-bar controls.
- Updated `PrototypeArmyController` to use the shared left-panel rectangle and matching GUI scale for both rendering and pointer exclusion. The pause/quick-save hint is shown only when the left panel is wide enough.
- Fixed the Realm Command unit-row spacing and position the Historic Legacy block after the preceding controls, omitting it when it cannot fit.
- Static geometry check passed at 1190×670, 1280×720, 1366×768, 1600×900, 1920×1080, 2560×1440, 3440×1440, and 5120×1440, with Chronicle both hidden and visible. No panel intersections or off-screen panels were found. Very small windows remain unsupported by the three-column layout.
- Unity compilation, visual inspection, and `All Campaign Check` remain pending.

## 2026-12-18 — Focus the player's capital and make realm ownership readable

- The strategy camera now stores a home position from the player's actual capital settlement. New campaigns and restored saves set that position, and pressing H returns the camera target to the capital.
- The campaign overview's first status line now reports the player's capital map coordinates, player-owned land tile count, and surviving field-army unit count.
- Realm Roster no longer builds its rows from a second UI-side map-coordinate scan. Each row now reads land and settlement counts from the authoritative territory-world counters, counts capital sites from the same tile ownership data, and shows a total cross-check against all owned land.
- No ownership, economy, AI, combat, diplomacy, or save-schema rules changed. Static source checks only; Unity compilation, camera hotkey verification, Realm Roster comparison, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-18 — Keep map selection and settlement recovery usable after field-army defeat

- Root cause: the field-army controller returned from its entire Update loop as soon as the army was defeated. That also skipped the shared world-click raycast, so map tiles could no longer be selected and the gold selection outline could not move.
- Defeat now disables field-army selection, movement and attack orders while leaving map clicks and territory selection active. Clicking a tile continues to update the selected-territory highlight.
- The defeat status now tells the player to select a friendly settlement and recruit troops to reconstitute the field army.
- No battle, recruitment, ownership, AI, or save rules were changed. Static source checks only; Unity compile, post-defeat click test, and All Campaign Check remain pending.


## 2026-12-18 — Restore diplomacy after peaceful vassal independence

- Root cause: the independence regression bypassed the campaign's canonical political transition and called the hierarchy's low-level release method directly. That removed vassalage but created no diplomatic relation. Hourly border-based relation recovery only updates existing relation records, so the former vassal and overlord remained at an implicit score of zero; the overlord's prestige advantage then kept the non-aggression offer below its acceptance threshold.
- Canonical peaceful release now records an initial +10 diplomatic goodwill relation and stamps the interaction turn. The existing hourly adjacency drift can then rebuild relations normally; treaty acceptance, war blocking, treaty breaking penalties, and subsequent war declaration continue through their existing rules.
- Updated the War System regression to use PrototypePoliticalTransitionSystem.TryReleaseVassal and assert that the diplomatic relation is seeded before hourly recovery. No treaty duration, acceptance threshold, war rule, balance setting, or save schema changed.
- Static source checks only. Unity compilation, War System Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

- Follow-up production-path audit found that autonomous AI rebellion still called the hierarchy's low-level release method directly. It now uses the same political transition, so AI rebellions also seed former-overlord relations and reconcile sovereign wars/treaties rather than silently skipping diplomacy.


## 2026-12-18 — Correct treaty-break penalty regression assertion

- The remaining War System failure was a false-negative validation condition: treaty formation and the preceding positive relation recovery can leave the post-break absolute relation score above zero even when the standard -30 penalty is applied correctly.
- Updated the regression to capture relation score immediately before and after the break and assert an exact 30-point decrease, while still checking that the treaty no longer blocks war. Runtime diplomacy rules and penalty magnitude are unchanged.
- Static checks only; rerun War System Checks and All Campaign Check in Unity.


## 2026-12-18 — Make AI nation regression fixtures deterministic

- Isolated every PLAYER/AI facility construction parity case in its own freshly generated territory, so prior facility orders or ownership mutations cannot leak between facility types or factions.
- The production assertion now measures the selected settlement's facility-only hourly yield before, during, and after construction. This keeps the test focused on the exact facility output rather than unrelated settlement production.
- The frontier reserve regression now creates exactly one hostile-adjacent settlement and derives its treasury from the active canonical level-zero wall/works costs. It verifies that the AI will not cross the 150 wood / 120 stone / 90 iron / 150 gold reserve floors even when the raw treasury can cover the upgrade.
- No player economy, AI spending rule, construction cost, production formula, war rule, or save schema changed. Static source checks only; rerun AI Nation Administration Checks and All Campaign Check in Unity 6000.6.12f1.

## 2026-12-18 — Validate facility production activation for players and AI

- Extended the shared six-facility construction regression for both PLAYER and AI_001 to capture faction-wide hourly production before work, one hour before completion, and after the final work hour.
- The regression requires zero production change while construction is incomplete, then checks the exact canonical hourly yield on completion: farm +2 food, lumberyard +2 wood, quarry +1 stone, mine +1 iron, market +2 gold, pasture +1 food. These are asserted as deltas against the existing territory production authority rather than copied into gameplay code.
- Campaign-loop review confirms completed facilities are advanced before the player's hourly production is collected, while AI production reads the same PrototypeTerritoryWorld.GetHourlyProduction(factionId) path before upkeep. Player stockpiles are credited by TickPrototypeEconomy; AI nation stockpiles are credited by Produce. Completion itself only changes the facility level and market prestige reward; it does not separately grant production resources.
- No economy balance, upkeep, AI priorities, save schema, or production formulas changed. Static source checks only; Unity compilation, AI Nation Administration Checks, Territory Expansion Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Connect settlement growth to economic output

- Settlement daily growth now reports a world change when population or prosperity changes, not only when development level or tier changes. This keeps callers' change notifications accurate as population/prosperity evolve.
- Territory validation now runs the same deterministic growth scenario for PLAYER and AI_001: a developing capital crosses the hamlet-to-town population threshold, raises development, and increases its own hourly resource yield through the existing territory production formula.
- Both grown-world snapshots are restored and checked for matching population, tier, development, and all five hourly resource yields. No new growth formula, resource bonus, AI-only rule, or save field was introduced.
- Static source checks only; Unity compilation, Territory Expansion Checks, AI Nation Administration Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Connect regional economy to AI territorial expansion

- Added a deterministic economic frontier evaluator that considers only regions reachable from the faction's current cardinal border. It scores the unclaimed tiles in each candidate region by terrain-based food/wood/stone/iron potential, a baseline gold value, adjacency, neutral settlements, and heirloom sites.
- Resource weights respond to the faction's current hourly production: scarce resource categories receive higher weight, so expansion priorities can shift as the realm's economy develops instead of always selecting the globally highest terrain/settlement tile.
- Extended the shared claim command with an opt-in preferred-region target. Existing player commands retain their previous global deterministic claim behavior; AI claims select the best economic frontier region and still execute through the same canonical command, eligibility, and resource-cost path.
- Added Territory Expansion regression coverage for valid/invalid faction selection and for a shared claim command honoring the selected economic region while deducting the canonical 10 wood / 5 food / 5 gold cost. Static source checks only; Unity compilation, Territory Expansion Checks, AI Nation Administration Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Make AI facility investment respond to regional production

- Added a settlement-economy facility selector that combines faction-wide hourly production, army plus garrison food upkeep, and current treasury reserves. It scores farm/pasture, lumberyard, quarry, mine, and market investments by the resource shortfall each facility can address.
- Facility choices require canonical construction affordability, an available owned settlement site, and no already-queued order of the same type. The existing site selector continues to favor matching settlement specialization, prosperity, and tier.
- Territory-backed AI economy decisions now use this adaptive selector and submit the existing shared EnqueueFacilityConstruction command. The isolated mapless simulation retains its legacy doctrine fallback. Construction costs, work duration, production rates, player rules, and save schema are unchanged.
- Added Territory Expansion checks for valid affordable facility selection, invalid input rejection, and avoidance of duplicate queued investment. Static source checks only; Unity compilation, Territory Expansion Checks, AI Nation Administration Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Plan AI settlement founding around regional urban growth

- Added a deterministic regional settlement planner. It evaluates each region's owned land and available settlement sites alongside existing settlement count, total population, average prosperity, and average development level. Regions with no town yet receive a coverage incentive, while crowded regions are deprioritized.
- Added an opt-in preferred-region target to the shared settlement-establishment command. The existing player/default command path still selects globally as before; AI settlement projects reserve and found in the region chosen by the planner.
- AI expansion decisions now explain which strategic region is being funded and founded. Settlement project costs, the two-stage funding requirement, founding rewards, growth rules, and save fields are unchanged.
- Added AI administration regression coverage that checks invalid faction rejection and verifies the actual new settlement is founded inside the planner-selected region. Static source checks only; Unity compilation, AI Nation Administration Checks, Territory Expansion Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Prioritize mature specialist settlements for AI facility investment

- Facility construction-site scoring now strongly prioritizes the settlement's geographic specialization, then compares town tier, population, prosperity, and built-up development. Existing facility level and active queue load reduce repeated concentration on a single site.
- AI economic investment chronicle text now identifies the exact settlement receiving the facility, making its regional development choices observable during play.
- Added territory validation probes proving that a matching specialist settlement wins over a more mature non-specialist settlement, and that maturity decides the site when specialization is equal.
- Facility costs, production rates, construction duration, player command behavior, and save schema are unchanged. Static source checks only; Unity compile and validation menu checks remain pending.


## 2026-12-18 — Route AI frontier fortification through shared campaign commands

- AI defensive wall and military-works upgrades now execute through the same campaign command boundary used by player-facing campaign actions. Canonical mutable balance settings determine all four resource costs; the AI treasury is charged only after a successful upgrade.
- A shared strategic-defense score now guides both garrison placement and permanent fortification: capitals gain a protection-gap bonus, border settlements facing multiple hostile realms gain priority, and narrow approaches with multiple hostile edges but few friendly approaches receive a chokepoint bonus. Existing fortification and garrison strength reduce repeated investment priority, allowing the AI to spread protection over time rather than endlessly reinforcing one location. Defense-site selection still requires an actually hostile-adjacent settlement.
- Added Editor regression coverage for shared wall-upgrade execution, exact treasury deductions, rejection of unthreatened spending, exposed-capital prioritization, and narrow multi-edge chokepoint selection. No war/diplomacy rules or save fields changed.
- Static source checks only; Unity compilation, AI Nation Administration Checks, Territory Expansion Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Route player campaign commands through GameSession treasury transactions

- Added a GameSession command boundary that snapshots the five session-owned resource stocks, delegates eligibility and mutation to the existing canonical PrototypeCampaignCommandExecutor, and commits the resulting treasury only after successful execution.
- Routed player frontier claims, facility construction orders, and recruitment through this session boundary. Failed commands leave the live resource stocks untouched; successful commands preserve the existing canonical costs and force/territory mutations.
- AI execution remains on the same shared command executor and is not redirected through the player session. No command rules, balance values, campaign tick ordering, or save fields changed.
- Static source inspection only. Unity compilation, player command interaction checks, AI parity checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Centralize defensive upgrades and settlement garrison costs

- Added a guarded GameSession treasury-spend operation for multi-resource costs. It rejects uninitialized economies, negative costs, and insufficient balances before deducting anything.
- Routed player settlement wall/defensive-works upgrades and settlement garrison recruitment through the same session-owned resource ledger used by construction and field recruitment.
- Existing territory mutation, recruitment quantities, upkeep recalculation, canonical balance settings, and save fields remain unchanged.
- Added regression probes for successful multi-resource deductions, insufficient-funds atomic rejection, and negative-cost rejection. Static source checks only; Unity compilation and All Campaign Check remain pending.


## 2026-12-18 — Show player order costs in the domestic HUD

- GameSession now records the exact five-resource delta after a successful canonical player command and publishes a transient transaction receipt. Direct treasury spends also record a receipt with an operation label.
- Facility/frontier/field recruitment commands report their actual executor-calculated resource delta; wall upgrades, defensive works, and settlement garrison recruitment report the exact charged costs. The Domestic HUD displays the latest receipt beside the command result, without duplicating or hardcoding balance values.
- Receipts are runtime presentation feedback only: they are not added to campaign saves and do not change command eligibility, cost settings, simulation, or AI behavior.
- Added an Editor regression assertion for exact multi-resource receipt content. Static source checks only; Unity compilation, visual inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Travian-inspired Domestic HUD layout pass

- Replaced the single-line economy text with five separate top-bar resource cards showing current stock and hourly production; food also shows hourly upkeep.
- Reorganized the six settlement facilities into a compact 3-by-2 village grid, leaving more room for readable costs and construction time. Renamed the panel to Village Overview and expanded its layout bounds to fit defense, garrison, queue, and order feedback sections.
- Kept the 3D world view as the central visual backdrop and preserved the existing IMGUI implementation, command handlers, resource rules, save data, and World Map screen. This is a first layout pass, not a final art pass or a separate rendered village scene.
- Static source checks only; Unity compilation, resolution-specific visual inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Domestic facility selection linked to 3D village models

- Facility cards now select a facility rather than immediately queueing an upgrade. The selected facility is named in the village panel and can be upgraded through a separate Queue Upgrade action.
- Registered the six economic facility models for both compact settlements and the player's larger Hilltop Keep capital. Selection creates a gold ground highlight around the matching 3D facility; changing the selected territory moves the highlight to the same facility type in that settlement.
- Increased facility silhouette readability with level-scaled building bodies and roof pieces. Existing construction rules, resource costs, construction queue, territory state, and save schema remain unchanged.
- Static source checks confirmed balanced delimiters, selection-to-model lookup for both settlement model paths, and a separate upgrade action. Unity compilation, visual placement checks, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-18 — Capital district visual polish

- Improved the capital's economic building silhouettes: the granary now has a roof, the saw shed has a distinct roofline, the mine headframe has paired support posts, and the livestock barn has a roof.
- Added short stone-paved approaches from the keep-side district edge toward each active economic facility. Paths are generated only for facilities with a positive level and are rebuilt with the capital economic district.
- No campaign rules, facility levels, resource costs, save fields, or World Map interaction were changed.
- Static source inspection and delimiter checks only; Unity compilation, in-game visual inspection, and All Campaign Check remain pending.


## 2026-12-18 — Visible capital facility upgrade tiers

- Capital farm plots now expand from three to seven crop beds as the facility level rises.
- Market stalls now expand through five visible stalls, with a market sign appearing from level three.
- Pasture fence posts and the connecting rail expand with facility level.
- Existing lumber log stacks and quarry stockpiles already scale their piece counts with level; building dimensions continue to use the facility level scale.
- These are presentation-only changes driven by existing saved facility levels. No upgrade costs, construction timing, production, save schema, or AI command rules changed.
- Static source checks only; Unity compilation, in-game level-by-level visual inspection, and All Campaign Check remain pending.



## 2026-12-18 — Fix AI food recovery priorities and treasury validation

- AI food emergencies now retain the `SecureFood` goal instead of being overwritten by the broader economic-stability goal, allowing the normal shared facility path to invest in a recovery farm.
- The initial four-tile core retains its first `ExpandHoldings` opportunity. The existing frontier affordability rule still blocks a claim when it would consume the next full field-army and garrison food-upkeep reserve.
- Corrected the session treasury regression fixture: mutating the detached snapshot leaves live gold at 175, and the subsequent validation spend leaves 155 after its 20-gold cost. No production balance or live treasury rule was changed by the test correction.
- Static source checks only; Unity compilation and the full All Campaign Check must be rerun in Unity 6000.6.12f1.


## 2026-12-19 — Preserve initial frontier expansion and make food-recovery checks representative

- The initial four-tile AI core now retains its first expansion decision against both economic-stability and optional frontier-defense overrides. The existing food-reserve affordability check still prevents a claim that would consume the next hourly army/garrison upkeep.
- Tightened the isolated food-recovery fixtures: the initial farm-order test separates farm investment from recurring army upkeep, while the follow-up production check reduces upkeep before asserting that one farm creates a positive reserve. The territory-backed crisis fixture now guarantees a real deficit independent of terrain yield by configuring upkeep above regional food output.
- These are strategic-priority and regression-fixture corrections only. Shared command costs, food yields, unit upkeep, territory production, diplomacy, war, and save data are unchanged.
- Static source checks only; Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Scale capital fortifications and military district visuals

- The player's Hilltop Keep now reflects its existing saved wall level with stone coping on all four curtain walls, increasingly dense battlements, taller/thicker wall towers, and a reinforced gatehouse crown at higher tiers. The original perimeter walls remain the single base wall set; the upgrade visuals add details without duplicating the perimeter.
- Existing defensive-works levels now add training dummies at higher tiers and a roofed armory from level seven, alongside the existing barracks and drill yard.
- All visuals rebuild through the existing capital presentation refresh after a successful defense upgrade. No wall/works costs, level limits, defense strength, combat rules, save fields, or AI behavior changed.
- Static source inspection only; Unity compilation, level-by-level visual inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Add tiered walls and gatehouses to realm settlements

- Compact non-player-capital settlements now progress from timber palisades at low wall levels to stone perimeter walls from level five. The same saved wall level drives taller walls, corner watch posts/towers, roofed towers, stone wall walks, and increasingly dense crenellations.
- From wall level seven, settlements gain a distinct gatehouse and visible gate door. These details are kept inside the existing settlement detail root and are rebuilt with the normal campaign settlement marker refresh.
- The player's larger Hilltop Keep remains on its separate capital presentation path. No wall costs, defense values, combat rules, settlement tier, AI behavior, or save fields changed.
- Static source inspection only; Unity compilation, strategic-zoom/detail visibility inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Add faction standards to realm settlements

- Compact realm settlements now display a faction-colored heraldic standard beside the hall, with a restrained gold hem and a narrow mast. The standard uses the same faction color already applied to the settlement roof ridge, so ownership identity stays consistent.
- Standards are attached to the existing close-zoom detail root; they do not add clutter to the strategic far-zoom view or change settlement footprints, ownership, map borders, combat, or save data.
- Static source inspection only; Unity compilation, close/far zoom visibility, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Add selected-frontier battle intelligence to the Military panel

- The Military tab now reads the currently selected territory and, when it is a hostile realm at war and directly borders the player's realm, displays the existing battle briefing before the player commits to a march or attack.
- The briefing reuses the combat preview calculation already shown on map targeting: friendly field strength, enemy field-army and garrison strength, wall/defensive-works levels, loyalty, siege-engine readiness, and the selected battle order. Enemy holdings behind the active frontier are explicitly identified as not yet reachable for attack.
- Added a read-only selected-territory coordinate accessor to the existing world presentation API. No combat resolution, movement, war rules, resource costs, save data, or AI behavior changed.
- Static source inspection only; Unity compilation, Military panel visual inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Fix Unity compilation errors in settlement presentation

- Renamed the compact-settlement merlon loop index to `merlonIndex` to avoid colliding with the enclosing settlement iteration variable.
- Replaced the capital armory roof's out-of-scope `roof` local with the same explicit dark roof color used by the capital keep presentation.
- No gameplay rules, resource costs, save data, or visual progression thresholds changed. Static source checks confirm both reported references are corrected and delimiters are balanced; Unity compilation and All Campaign Check still need to be run locally.

## 2026-12-19 — Add terrain-aware battle outcome forecasts

- The Military panel's selected-frontier briefing now runs the existing pure `PrototypeCombatRules.Resolve` calculation against a read-only snapshot of the player's field army, the target's local field army, and its settlement garrison.
- The forecast shows the selected tile's generated combat terrain, estimated attacker/defender loss percentages, wall and building damage, loyalty change, and whether the current assault order meets the capture conditions. A vassal strike is forecast using its assault combat mode.
- Added a read-only tile-center terrain accessor so the forecast uses the same height/moisture classification as campaign combat. The briefing explicitly marks this as a local-force estimate because dispatched sovereign/vassal levies are not included; it does not dispatch troops or mutate campaign state.
- The readiness label is derived from the combat resolver's forecast winner, rather than comparing two differently weighted unit-count summaries.
- No combat balance, war rules, resource costs, save data, or AI behavior changed. Static source checks only; Unity compilation, forecast-vs-resolution play testing, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Align actual battle terrain with the selected frontier

- Player-initiated campaign encounters now resolve terrain from the target territory tile center through `GetCampaignTileCombatTerrain`, matching the Military panel's battle forecast. Previously, the live battle used the army's current world position, which could be a neighboring tile with a different terrain classification.
- The completed encounter report now includes the resolved terrain, making the combat modifier context visible after the battle.
- No combat coefficients, casualty rules, movement, war score, capture rules, resource costs, or save fields changed. Static source checks only; Unity compilation and an in-game forecast-versus-result comparison remain pending.


## 2026-12-19 — Keep the captured frontier selected after a successful assault

- After a successful player capture, the World Map now selects the exact tile that changed ownership instead of deriving the selection from the field army's current position. This keeps the newly captured holding's owner, settlement, garrison, walls, and loyalty visible immediately in the territory panel, including when an encounter began from a nearby garrison marker.
- Failed captures and non-capture battles retain the existing army-position selection behavior. The field army is not teleported or repositioned; ownership, retreat, war score, and capture-recipient rules are unchanged.
- Static source checks only; Unity compilation, post-capture map inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Show the next hostile frontier from a selected realm holding

- The Military panel now lists hostile tiles directly adjacent to the selected player-realm holding when those tiles are valid active-war frontiers. Selecting an entry moves the map's territory selection to that target so the existing battle intelligence and order workflow can be used immediately.
- The list uses the existing realm-membership, active-war, and connected-frontier checks. It does not declare war, bypass route restrictions, issue an attack automatically, or change ownership/combat rules.
- Static source checks only; Unity compilation, panel layout inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Show field-army deployment and active march destination

- The Military tab now reports the field army's current territory coordinates and owner, or its active march destination and destination owner.
- Pending hostile-frontier orders are explicitly labeled as an attack march; ordinary movement is labeled as a march. The display reads the existing transform, route, and pending-attack state and does not alter movement, targeting, capture, or save behavior.
- Static source checks only; Unity compilation, route-state UI inspection, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Validate player field-army save and restore

- Added a campaign-army regression check that captures the player field-army roster and deployment position into the existing PrototypeWorldSaveData, restores them into a fresh army controller, and compares all five unit types and the world position.
- This exercises the existing save DTO and controller methods without adding or renaming serialized fields. It does not claim to cover active route restoration, which still requires a generated terrain scene and a Unity play-mode check.
- Static source checks only; Unity compilation and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Integrate field-army orders and the new-game/save/load campaign loop

- Field-army movement now rechecks each active route waypoint against current realm ownership and legal frontier access. If war ends, a target is absorbed into the player's realm, or the frontier ceases to be connected, the stale march/attack order is cancelled instead of continuing through invalid territory.
- After a successful capture, the army is rallied to the captured tile center using the terrain collider's ground height. The new holding remains selected and the army stays selected for its next order; no instant long-distance redeployment, combat bonus, ownership shortcut, or save-field change is introduced.
- Added an Edit Mode route-restoration regression fixture that rebuilds a saved in-flight frontier attack over a deterministic flat terrain collider and verifies the destination and pending target survive a second save capture.
- First launch now writes an initial campaign checkpoint when no primary save, backup, or legacy PlayerPrefs save exists. Existing invalid save candidates are preserved for diagnosis rather than overwritten by an automatic fresh world. Loading a terminal Victory/Defeat save now correctly keeps simulation paused instead of the HUD restarting the clock.
- Added a campaign-flow integration routine covering 45-faction new-world setup, a canonical player frontier claim, field recruitment, one AI hour, JSON serialization, and restoration of the five resource stocks, field-army roster/deployment, territory, hierarchy, AI, wars, diplomacy, campaign armies, and endgame state. Disk-path behavior and generated-scene play testing still require Unity.
- Static source checks only; Unity compilation, the in-flight route fixture, the new Campaign Flow Checks, and All Campaign Check remain pending in Unity 6000.6.12f1.

## 2026-12-19 — Harden field-army route persistence and campaign-flow fixtures

- Route reconstruction now samples the actual destination ground height before applying the army's fixed ground clearance. A saved waypoint already contains that clearance, so loading it no longer adds another vertical offset on each save/load cycle.
- Replaced the zero-thickness plane in the Edit Mode route test with a solid box collider and a smaller deterministic path grid. The fixture now checks that a route is actually rebuilt, the pending attack target remains attached, and a second save/load round trip does not raise the destination.
- The campaign integration fixture now runs the same post-AI political-order and army-position reconciliation used by the campaign runtime before saving. Restore checks are split by subsystem so a future failure identifies whether hierarchy, territory, AI, war/diplomacy, armies, endgame, economy, or player roster is responsible.
- Unity execution remains required to confirm compilation and the updated Edit Mode fixtures; source-level review alone is not reported as a Unity pass.

## 2026-12-19 — AI economic stability, expansion pacing, and terminal campaign checks

- AI peacetime stability now protects timber, stone, iron, and gold reserves as well as food. When a material reserve is below its strategic floor and hourly output cannot recover it, the existing economy planner takes priority over optional growth; construction and recruitment prices remain sourced from the canonical rules.
- AI frontier cooldowns are now granted only after a successful shared-rules claim. A rejected or unsuccessful expansion attempt no longer consumes the next expansion window.
- Endgame validation now serializes and restores both victory and defeat outcomes, verifies their end-turn/evaluation metadata, and confirms later campaign ticks cannot overwrite an already terminal result.
- The realm command HUD now exposes both ordinary peace and the existing decisive-score border-transfer peace action while a player war is active; both paths still use the canonical war and diplomacy transitions.
- Existing war rules remain authoritative: AI-vs-AI decisive settlements, exhaustion white peace, player-negotiated peace, eliminated-signatory cleanup, and postwar AI recovery are covered by the existing war/diplomacy validations.
- Unity compilation and the full Editor validation suite still require execution in the Unity project; no Unity pass is claimed here.


## 2026-12-19 — Player campaign finishability and deferred army-route restoration

- Player field-army save restoration now queues an in-flight march or frontier attack until the generated world has completed setup. This avoids attempting A* route reconstruction against a missing or not-yet-final terrain collider during load.
- The pending destination, attack flag, and target tile coordinates remain part of the next save snapshot even while route reconstruction is waiting, so an immediate save cannot erase the player's order.
- The campaign-army Editor regression fixture now deliberately restores before assigning its terrain collider, verifies that the order survives an intervening save, then rebuilds the route after terrain becomes available and checks repeated save/load for destination and vertical-height drift.
- The player Overview now displays a live victory path: current ruler rank, all five exact King-rank requirements, settled climate-zone coverage, remaining rival realms/field armies, and the next unmet objective. King-rank thresholds are now shared constants used by both rank calculation and the UI, with golden checks proving each threshold is individually required. The displayed conditions mirror the existing endgame resolver; no victory, war, vassal, cost, or save rules were changed.
- Static source review and delimiter checks only. Unity compilation, the deferred-route Editor fixture, Campaign Flow Checks, and a complete in-game player campaign remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Korean player-facing HUD and onboarding guide

- Localized the player campaign HUD: domestic/world-map navigation, save/load, time controls, diagnostics, chronicle, settlement management, construction queues, garrison recruitment, diplomacy, war, vassalage, army commands, and campaign outcome text.
- Replaced facility names and resource-cost abbreviations with Korean terms; resource cards now explicitly show Korean resource names and hourly production. The food card retains both production and upkeep values.
- Added runtime OS-font fallback prioritizing Malgun Gothic / 맑은 고딕 so Korean glyphs can render in IMGUI on Windows.
- Added a Korean quick-start guide to the existing Overview tab, explaining the actual domestic, expansion, recruitment, army movement, diplomacy, war, and victory flow. Kept the existing left campaign panel geometry intact so the guide does not overlap the tabbed campaign UI.
- Localized the second IMGUI campaign panel as well as the settlement HUD: Overview, Economy, Military, Diplomacy, Chronicle, faction roster, war forecast, battle results, recruitment, save/load, and army status now use the shared Korean localization layer. Korean font fallback is applied to both panel style sets. Diplomacy target buttons render translated names while retaining the original faction IDs for commands.

- Added Korean faction ID presentation (AI_### becomes 세력 ###), ruler ranks, endgame outcomes, common action receipts, and command failure explanations.
- No campaign rules, costs, diplomacy outcomes, AI behavior, or save data were changed. Static source checks only; Unity compile, visual layout review at multiple resolutions, and a Korean glyph/rendering check remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Complete Korean labels and guidance in player campaign panels

- Extended the shared IMGUI localization table to cover the remaining English headings and help text in the Overview, Economy, and World Map panels, including realm status, troop composition, live faction roster, political status, settlement works, production, save/load, map controls, and keyboard guidance.
- Dynamic faction identities such as `AI_003`, vassal labels, and troop-count labels continue to preserve their live values while displaying Korean terminology.
- Added screen/UI regression assertions for translated section headings, dynamic vassal identity, troop counts, and World Map guidance.
- No simulation, economy, diplomatic, war, save-data, or endgame rules changed. Static source inspection only; Unity compilation, Korean glyph/layout inspection, and the Editor validation suite remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Correct Korean localization precedence and diagnose campaign restore failures

- Corrected the earlier `VASSAL OF` mapping so the longer political label is translated before any generic vassal replacement. Removed the duplicate late mapping that was shadowed by the first-entry-wins lookup.
- Consolidated the World Map campaign-clock help translation so its canonical first match is the same Korean sentence asserted by the screen validation. The dynamic vassal identity and troop-count examples now match the actual replacement order.
- Added a non-serialized `LastRestoreFailureReason` diagnostic to faction-hierarchy restoration. The campaign-flow fixture now reports the exact failed invariant and separately checks a direct hierarchy snapshot restore before JSON serialization, distinguishing a domain snapshot defect from a JSON round-trip defect.
- The army route fixture now synchronizes edited collider transforms before pathfinding and reports the second save/load round-trip state. Runtime route restoration waits for both the campaign world and its restored ownership state to be active; a pending order is consumed only after route reconstruction succeeds.
- No diplomacy, war, economy, territorial ownership, movement speed, or save DTO fields were changed. Static source/delimiter and localization-order checks only; Unity compilation and Editor validation remain pending.


## 2026-12-19 — Normalize Unity JSON null vassal records during campaign restore

- Traced the campaign-flow restore failure to Unity JSON deserialization of the nullable inline `PrototypeVassalRecord`: an independent faction with no overlord can be materialized with an empty default record instead of a null reference. The hierarchy validator then incorrectly treated that serialization placeholder as a real orphaned vassal contract.
- Restore now recognizes only the exact empty/default placeholder shape for factions without an overlord, rejects meaningful orphaned vassal terms, and normalizes independent factions back to `vassalTerms = null` in the restored hierarchy. Eliminated-faction validation applies the same narrow placeholder rule.
- Corrected the player-count diagnostic so it is emitted only when the saved roster truly does not contain exactly one player faction. Added a Campaign Flow regression assertion that every restored independent faction has no vassal terms.
- No vassalage rules, political transitions, campaign roster, or save DTO fields changed. Static source review only; Unity compilation and Campaign Flow Checks remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Korean player cost guidance uses canonical campaign rules

- Added a shared Korean cost formatter to the player HUD for recruitment, settlement founding, frontier claims, and facility construction. The military and economy panels now show resource names and exact quantities instead of English abbreviations or duplicated static cost prose.
- Facility construction help reads the live `PrototypeCampaignFacilityRules.ConstructionWorkHours` value. Recruitment cost lines use `PrototypeRecruitmentRules.TryGetTerms`; settlement founding displays both canonical settlement-project stages; frontier claim display reads the command executor's canonical claim costs.
- Promoted frontier claim resource quantities to named constants in `PrototypeCampaignCommandExecutor` and reused them for both affordability checks and treasury deductions, preventing UI/rule drift.
- Added Screen Router validation for default costs and a changed balance-settings fixture to confirm displayed facility cost/work time follows live settings. Unity compilation and validation are pending; static source checks only.


## 2026-12-19 — Show resource shortages before player commands

- Recruitment, settlement founding, and frontier-claim controls now disable themselves when the live session treasury cannot cover their canonical resource costs.
- Disabled controls display exact Korean shortages by resource and missing amount. Recruitment uses `PrototypeRecruitmentRules.TryGetTerms`; settlement founding uses the two canonical project stages; frontier expansion uses the shared command executor's named cost constants.
- The availability check reads the session-owned treasury and is presentation-only: successful commands still pass through the existing shared player/AI command executor, which remains authoritative. No costs, prerequisites, AI behavior, or save fields changed.
- Added Screen Router validation for exact shortage arithmetic and the fully-funded case. Unity compilation and Screen Router Checks remain pending in Unity 6000.6.12f1.

 
## 2026-12-19 — Context-sensitive player onboarding and next-action shortcuts

- Replaced the static first-start paragraph in the Overview panel with a live next-action recommendation based on campaign state: terminal campaign, defeated field army, active war, diplomatic contact, or domestic development.
- Added direct shortcuts from Overview to the relevant Military, Diplomacy, or Economy panel. A defeated field army now receives an explicit recovery instruction that points the player to recruitment rather than leaving the defeat state unexplained.
- Added Screen Router validation for the recommendation priority across terminal, defeat, war, and diplomacy states.
- Presentation and navigation only: no combat balance, recruitment cost, war rules, campaign state, or save schema changed. Unity compilation and Screen Router Checks remain pending in Unity 6000.6.12f1.

 
## 2026-12-19 — Player tactical risk guidance before frontier battles

- Extended the existing frontier battle forecast with Korean tactical guidance based on the same pure combat result used by the preview: defender-favored engagements, expected severe attacker losses, capture readiness, and the distinct purpose of raid versus skirmish orders.
- The guidance is advisory only. It does not block commands, change combat outcomes, alter starting forces, or change any war/capture rules. The preview continues to disclose that vassal levies are excluded from its local-force estimate; actual arrival-time defenses can also change.
- Added Screen Router validation for defender-favored, high-loss, raid, and skirmish guidance. Unity compilation and Screen Router Checks remain pending in Unity 6000.6.12f1.


## 2026-12-19 — Player settlement founding preview

- Extracted the existing deterministic settlement-site scoring into `PrototypeTerritoryWorld.GetSettlementEstablishmentCandidate`; the actual founding command now uses that same method, so preview and execution cannot select different tiles.
- Added a player-facing founding-site preview with tile coordinates and terrain-derived specialization predicted by the same classifier used when the settlement is created. The Economy screen disables the founding button when no eligible undeveloped owned tile exists and explains the unmet condition before the player spends resources.
- Existing settlement eligibility, candidate scoring, project costs, prestige award, and command execution remain unchanged. No save schema changes.
- Added Territory Expansion regression coverage that compares the previewed tile with the exact tile founded by the existing command.
- Static source review only; Unity compilation and Territory Expansion / Screen Router / Campaign Flow checks remain pending.


## 2026-12-19 — Player field-army repositioning guidance

- Added a Military-screen action that selects the field army's current land tile on the campaign map, allowing the player to inspect the exact deployment location before issuing another order.
- Repositioning now shares one eligibility predicate between command execution and UI guidance: only valid land owned by the player or a living vassal in the player's realm is a legal friendly destination.
- The march button is disabled until a legal realm tile is selected; the panel explains the required destination. Hostile, unclaimed, water, invalid, and eliminated-vassal tiles are rejected by regression checks.
- Existing route construction, campaign army movement, war rules, and save data remain unchanged.
- Static source review only; Unity compilation and Screen Router / Campaign Army / Campaign Flow checks remain pending.


## 2026-12-19 — Settlement garrison management from the Military screen

- Connected the existing selected-settlement garrison APIs to the player Military panel. Selecting one of the player's settlements now displays local spearmen/archers, current occupancy, and garrison capacity.
- Added separate reinforcement actions for settlement spearmen and archers. Buttons use the existing campaign balance settings and existing `CanRecruitSelectedGarrison` / `TryRecruitSelectedGarrison` path; they are disabled when the selected tile is not a player settlement, the campaign is not running, capacity is full, or required resources are unavailable.
- Displays the canonical food/iron/gold costs before recruitment and clarifies that settlement garrisons defend locally rather than marching with the field army.
- No new garrison rules, costs, upkeep formulas, or save fields introduced.
- Static source review only; Unity compilation and Campaign Army / Screen Router / Campaign Flow checks remain pending.


## 2026-12-19 — Player settlement fortification controls

- Extended the Military panel's selected-player-settlement section with current wall level, defensive-works level, and the local fortification contribution (wall × 3 + works × 4, matching the campaign fortification rating).
- Added separate wall and defensive-works upgrade actions. Each action shows the next-tier cost from `PrototypeCampaignFacilityRules.TryGetDefenseUpgradeTerms`, disables itself unless the existing `CanUpgradeSelectedDefense` check passes, and executes through `TryUpgradeSelectedDefense`.
- Existing upgrade execution spends through the shared player session treasury, updates the same tile levels used by combat, rebuilds settlement markers, and refreshes capital visuals. No new defense costs, combat modifiers, save fields, or AI behavior introduced.
- The earlier selected-garrison controls remain alongside the fortification controls.
- Static source review only; Unity compilation and Screen Router / Campaign Flow / Campaign Army checks remain pending.


## 2026-12-19 — Kingdom-wide settlement defense overview

- Added a live defense overview to the Military panel. It counts player settlements and identifies holdings adjacent to factions currently at war with the player.
- Lists the most exposed settlements first, then the weakest local defense rating, with settlement name, map tile, garrison occupancy/capacity, wall level, and defensive-works level.
- Distinguishes active front-line settlements, undefended settlements, and interior settlements. The selected-settlement reinforcement and upgrade actions remain the authoritative way to make changes.
- Uses existing tile ownership, war state, garrison capacity, and fortification values; no new defense rules, costs, combat modifiers, or save fields introduced.
- Added deterministic formatting regression checks for exposed and undefended settlement entries. Static source review only; Unity compilation and Screen Router / Campaign Flow / Campaign Army checks remain pending.


## 2026-12-20 validation follow-up

- Territory settlement production validation now ensures the selected owned settlement has a positive population/castle gold source after the region-governance fixture rewrites settlement populations.
- AI first-hour food accounting now includes the food cost of the successful frontier claim in addition to settlement-garrison upkeep.
- Vassal campaign battle validation advances the campaign clock while sovereign armies march from their capitals, and only evaluates the joint battle when vassal support is actually recorded.
