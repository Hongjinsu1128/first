# ELDORIA — Project Status

> Updated: 2026-12-13  
> Repository: `Hongjinsu1128/first`  
> Main baseline: `ea3a786de86b99532c67568a05f0de09696de8fc`

## 1. Project overview

- Active product: ELDORIA web strategy simulation.
- Legacy Godot 4 project: preserved separately; not part of current web work.
- Stack: Vite, TypeScript, React, PixiJS.
- Architecture: pure TypeScript Core owns game rules and state; React/Pixi handle presentation and user commands.

## 2. Development status

- Phase 1–15 implementation roadmap: completed and merged.
- Runtime/gameplay development remains paused. Do not modify runtime code, live balance values, GameState schema, or saves without separate implementation approval.
- Current work is combat design closure and documentation only.
- Phase 12 implemented legacy battle casualty reporting. The five CORE SPEC battle orders are not yet implemented.
- No production deployment or hands-on desktop/mobile QA is claimed.

## 3. Current implementation baseline

- World generation: 48×32; four climate zones.
- Neutral villages: 36; ancient ruins: 8.
- Factions: one player plus seven AI factions.
- House legacy definitions: 18.
- GameState/save schema: v3.
- Deterministic tile march and supply routes; persistent World Chronicle.
- Existing saves and the legacy Godot project must be preserved.
- Current runtime combat is not the unified CORE SPEC combat system.

## 4. Approved combat direction

The user selected **CORE SPEC v1.0 (option B)** and approved U1–U15 as the C0 combat baseline.

- Target unit roster: spearman, archer, cavalry, ram, catapult.
- Target orders: raid, skirmish, assault, reinforce, vassal_strike.
- Target combat terrain: plains, highland, forest, snow.
- Foundational combat laws are separated from versioned balance parameters.
- C0 canonical decisions: `docs/UNIFIED_COMBAT_RULEBOOK_DRAFT.md`.
- C1 formula/test, migration, and resolver integration candidate: `docs/COMBAT_C1_FORMULA_TEST_DRAFT.md`.
- Source audit and implementation gap analysis: `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md`.

## 5. Design gate

- C0: approved (U1–U15).
- C1: document-level design candidate complete through §28: formulas, Q fixed-point arithmetic, command-specific tie/zero-force branches, siege/loyalty/plunder/upkeep, initial territory candidates, march supply, concurrency, v3 migration, and single resolver integration.
- Independent arithmetic verification for G-01–G-10 and G-19–G-20, plus conversion/policy/boundary review for G-11–G-18, is recorded in C1 §26. Runtime TypeScript exact-match tests, property/integration/E2E checks, and user C1 approval remain pending.
- No runtime implementation, GameState schema change, or save migration is authorized yet. `docs/COMBAT_IMPLEMENTATION_PLAN_DRAFT.md` records the staged implementation and QA plan only.

## 6. Canonical documents

Read `docs/README.md` for the current document index.

| Purpose | Canonical document |
|---|---|
| Current project status | `docs/PROJECT_STATUS.md` |
| World setting | `docs/eldoria_setting_v04.md` |
| Core game specification | `docs/eldoria_core_spec_v1.md` |
| C0 combat rules baseline | `docs/UNIFIED_COMBAT_RULEBOOK_DRAFT.md` |
| C1 formula/test/migration/integration candidate | `docs/COMBAT_C1_FORMULA_TEST_DRAFT.md` |
| Combat implementation/QA/migration plan | `docs/COMBAT_IMPLEMENTATION_PLAN_DRAFT.md` |
| Combat source audit | `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md` |
| Remaining design decisions | `docs/POST_PHASE15_DISCUSSION.md` |
| Player instructions | `docs/PLAYER_GUIDE.md` |
| Release checklist | `docs/RELEASE_READINESS.md`

Historical phase plans, implementation notes, early proposals, and old operating documents are retained under `docs/archive/`. They are historical references, not current instructions or sources of truth.
