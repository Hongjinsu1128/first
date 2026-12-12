# ELDORIA AI Work State

Last updated: 2026-12-12

## Current project state
- Active repository: `Hongjinsu1128/first` (web version only).
- Legacy Godot repository remains preserved and untouched.
- Approved stack: Vite + TypeScript + React + PixiJS.
- Core remains pure TypeScript; React/Pixi consume Core state one-way.
- Work is branch-first. Do not commit directly to `main`, and do not merge without the user's explicit approval.

## Current implementation focus
- Phase 4.1 coronation and Phase 4.2 AI/vassal governance are being developed as a cumulative draft stack.
- Current integration branch: `feat/phase-4-task-4-2-simulation-integration`.
- Current cumulative review PR: https://github.com/Hongjinsu1128/first/pull/4 (Draft; targets main; not merged).
- Supporting draft PRs remain open: #2 (Phase 4.1) and #3 (AI/vassal core).

## Latest changes in the integration branch
- `initializeAIFactions(state, playerFactionId)` marks all non-player factions as AI-controlled.
- `tickSimulation(state, options)` sequences economy, queues, marches, arrival combat/capture, and AI decisions.
- Outbound marches pause at the arrival boundary so the simulation can resolve combat before the return leg.
- Neutral village/ruin arrivals reuse existing battle and legacy-claim logic.
- Enemy-owned territory attacks resolve combat and transfer ownership on attacker victory.
- AI expansion prefers neutral village/ruin targets, then hostile territories.
- Vassals do not attack their overlord or another vassal belonging to the same overlord.
- TypeScript GitHub Actions run for the current head passed: run 48964721643, commit 3d61595135ae25e31801d6f95c60aeed5cb88a54.

## Open work / limitations
- Phase 4.2 remains incomplete.
- The current repository snapshot contains only Core TypeScript files; a playable app/new-game runtime is not yet present to call `initializeAIFactions` and `tickSimulation`.
- Vassal-territory supply relay is not implemented. The map/march model currently has no adjacency graph or multi-waypoint route representation; do not invent a route model without a design decision.
- Ruin arrival processing requires matching `ImperialLegacyDefinition` data to be passed into `tickSimulation`; if absent, resolution is deferred safely.
- No unit-test or browser gameplay harness is configured. TypeScript CI passing does not prove runtime gameplay correctness.
- Coronation/AI numeric values remain provisional until playtesting.

## Next recommended implementation step
Design and implement the map adjacency / march waypoint / supply relay domain model as a separately reviewed decision, then add automated Core tests for AI initialization, tribute, joint attacks, neutral conquest, hostile conquest, and march arrival/return behavior. Only after that connect the Core tick to the actual runtime when the app layer exists.
