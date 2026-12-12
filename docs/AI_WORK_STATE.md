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
- **PR #2 (Phase 4.1) was merged into `main` (`4216bf0`) with user approval (2026-12-12).** This branch has merged `main`. PR #3 is superseded by #4 (cumulative). #4 is still Draft and not merged.

## Latest changes in the integration branch
- `initializeAIFactions(state, playerFactionId)` marks all non-player factions as AI-controlled.
- `tickSimulation(state, options)` sequences economy, queues, marches, arrival combat/capture, and AI decisions.
- Outbound marches pause at the arrival boundary so the simulation can resolve combat before the return leg.
- Neutral village/ruin arrivals reuse existing battle and legacy-claim logic.
- Enemy-owned territory attacks resolve combat and transfer ownership on attacker victory.
- AI expansion prefers neutral village/ruin targets, then hostile territories.
- Vassals do not attack their overlord or another vassal belonging to the same overlord.
- TypeScript GitHub Actions run for the current head passed: run 48964721643, commit 3d61595135ae25e31801d6f95c60aeed5cb88a54.

## 2026-12-12 verification (Task 4.1 + 4.2)
- Ran an ad-hoc scenario (scratch script, bundled with a transient esbuild; no repo dependency added; not committed) over coronation, vassal gating, tribute, joint attack dispatch, save/load round-trip and AI determinism: 20/20 passed, `tsc --noEmit` clean.
- **Defect found and fixed:** AI factions only queued resource buildings, but basic unit training requires a `barracks`, so an AI starting without one never trained, marched or fought (reproduced: 76 building queues, 0 training, 0 marches in 600 ticks). `queueAutonomousDecision` now builds a `barracks` first when missing; after the fix the same run trains units and marches.
- Not verified: vassal joint attacks capturing territory (a dispatch and arrival ran, battle outcome was a defender win), any runtime/UI path.

## Open work / limitations
- Phase 4.2 remains incomplete.
- The current repository snapshot contains only Core TypeScript files; a playable app/new-game runtime is not yet present to call `initializeAIFactions` and `tickSimulation`.
- Vassal-territory supply relay is not implemented. The map/march model currently has no adjacency graph or multi-waypoint route representation; do not invent a route model without a design decision.
- Ruin arrival processing requires matching `ImperialLegacyDefinition` data to be passed into `tickSimulation`; if absent, resolution is deferred safely.
- No unit-test or browser gameplay harness is configured. TypeScript CI passing does not prove runtime gameplay correctness.
- Coronation/AI numeric values remain provisional until playtesting.
- Vassalage has no surrender/eligibility condition beyond "overlord is king" (setting doc leaves it OPEN; see `docs/kingdom-balance-proposal.md` §6).
- There is no new-game state factory in this Core lineage (`generateWorld` output is not converted to `GameState`). Note that `integration/T-014-first-vertical-slice` carries a different `src/core` (store/persistence API), so the two Core lineages must be reconciled before runtime wiring. This is a decision for the user/PM; nothing was changed there.
- No test runner is configured; adding one (e.g. a unit-test library) is a new dependency and needs approval.

## Next recommended implementation step
Design and implement the map adjacency / march waypoint / supply relay domain model as a separately reviewed decision, then add automated Core tests for AI initialization, tribute, joint attacks, neutral conquest, hostile conquest, and march arrival/return behavior. Only after that connect the Core tick to the actual runtime when the app layer exists.
