# ELDORIA AI Work State

Last updated: 2026-12-12

## Project rules
- Repository: `Hongjinsu1128/first` (web version only); legacy Godot project remains preserved.
- Stack: Vite + TypeScript + React + PixiJS.
- Core is pure TypeScript. UI/Pixi/Runtime depend on `src/core/index.ts`; Core never imports UI/browser frameworks.
- Branch-first. Never commit directly to `main`; never merge without the user's explicit approval.
- Numeric economy/combat/coronation values marked provisional are not final balance decisions.

## Current branch and review stack
- T-015 canonical rules-Core integration: `integration/T-015-rules-core-store`, base commit `6fc3d7519e8d6679168fcb3448a03df86fce6019`, PR #5 Draft and not merged.
- T-016A Core time-step work: `feat/T-016A-time-step-core`, created from the exact T-015 head. This branch is for the 60-game-second maximum substep and per-command validation.
- PR #4 remains the cumulative Phase 4.1/4.2 review branch; PR #5 is based on PR #4's integration branch. Do not merge PR #4/#5/#T-016A without explicit user approval and a deliberate merge-order decision.
- PR #2 Phase 4.1 was previously merged to main with user approval.

## Canonical Core and T-015
- User selected option 2: Phase 1~4 rules Core is canonical; the thin T-014 `GameState={tick}` Core is superseded and retained only as reference.
- T-015 added Core API/Store, seeded `createInitialState`, Core-owned save/load envelope and ports, and ported the Runtime/React/Pixi/IndexedDB shell.
- Commands currently exposed: `AdvanceTick`, `Coronate`, `EstablishVassalage`, `RequestJointAttack`.
- New-game starting resources 500/300/200/300/100 are provisional. Faction names use IDs pending setting decisions.
- Store snapshots are shallow-frozen. Listener exceptions are rethrown after all listeners run; state has already committed when this happens.
- The app shell supports new game, manual time advance, save/load, and basic resource/territory HUD. It is not yet a full playable map/build/train/march interface.

## T-016A time-step implementation
- `src/core/timeStep.ts` defines 60 game seconds as the maximum single `tickSimulation` step and 86,400 game seconds as the maximum `AdvanceTick` command.
- `AdvanceTick` validates positive finite `dtSeconds`, speed 1/5/20, and the total game-time cap. It folds speed into game seconds, splits into <=60-second substeps, and invokes simulation at speed 1 for each substep.
- Store commits the final state and notifies subscribers once per command, not once per substep.
- 60 seconds is a maximum substep, not a fixed accumulator grid. Tiny differences can remain for non-multiple frame chunking; this is documented.
- Decision file: `docs/TIME_PROGRESSION_DECISION.md`. Architecture: `docs/CORE_ARCHITECTURE.md`.
- User decisions recorded in supplied material: T5 allows commands while paused; T8 requires high-speed battle-arrival pause/notification. T8's proposed `CommandResult.report` contract remains unapproved/unimplemented.
- T1/T2/T3/T4/T6/T7 recommendations were applied as the implementation baseline based on no objection in the supplied decision record. Do not present provisional numbers as immutable game-balance decisions.
- Runtime frame loop, 5-second clamp, pause/speed UI, and T8 report handling are not part of T-016A Core changes.

## Phase 4.1 / 4.2 status
- Phase 4.1 coronation implementation and Phase 4.2 AI/vassal governance remain cumulative work in the PR #4/#5 lineage; PR #4 and #5 are not merged.
- Phase 4.2 remains incomplete: supply relay/route model, eligibility/surrender rules for vassalage, full gameplay verification and automated tests remain.
- Existing AI behavior includes autonomous economy/queues/marches, tribute and joint-attack support; provisional rates/intervals/force shares require playtesting.
- Ruin arrival requires matching ImperialLegacyDefinition data derived from the world seed.

## Verification discipline
- T-015 report records TypeScript/build, ad-hoc scenario, and browser save/restore checks. Treat these as reported results, not independently rerun in every later branch.
- The uploaded T-016A report records `tsc`, `npm run build`, and ad-hoc substep/invalid-input checks as PASS. This PM session has not rerun them; confirm via the new branch's GitHub Actions.
- No committed automated unit-test runner exists. Browser Runtime timing/pause/speed behavior remains unverified.
- S1 = changed-code static checks; S2 = integration/interface review; S3 = broad verification. Mark checks NOT RUN unless actually executed.

## Next work
1. Verify T-016A on its PR/CI and inspect the exact diff.
2. Claude 2: implement Runtime frame loop, 5-second clamp, pause and 1x/5x/20x controls against the agreed Core contract.
3. Obtain approval for the T8 report shape before changing public `CommandResult`.
4. Separately design the adjacency/waypoint/supply-relay model before implementing vassal supply.
5. Prepare Phase 5 map read model and Commands for build/train/march.
