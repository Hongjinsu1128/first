# ELDORIA — Project Status

> Updated: 2026-12-13  
> Repository: `Hongjinsu1128/first`  
> Main baseline: `2565dc124ea50f12841279f2ae870db7d6e183c3`

## 1. Project overview

- Active product: ELDORIA web strategy simulation.
- Legacy Godot 4 project: preserved separately; not part of current web work.
- Stack: Vite, TypeScript, React, PixiJS.
- Architecture: pure TypeScript Core owns game rules and state; React/Pixi handle presentation and user commands.

## 2. Development status

- Phase 1–15 implementation roadmap: completed and merged.
- User has paused further runtime/gameplay development. Until instructed otherwise, do not modify runtime code, game rules, balance, schemas, or saves.
- Current work is documentation organization and design clarification only.
- Phase 12 implemented battle casualty reporting. The five CORE SPEC battle orders are not yet implemented.
- No production deployment or hands-on desktop/mobile QA is claimed.

## 3. Current implementation baseline

- World generation: 48×32; four climate zones.
- Neutral villages: 36; ancient ruins: 8.
- Factions: one player plus seven AI factions.
- House legacy definitions: 18.
- GameState schema: v3.
- Deterministic tile march and supply routes; persistent world chronicle.
- Existing saves and the legacy Godot project must be preserved.
- Current combat implementation is not yet the CORE SPEC combat system.

## 4. Approved combat direction

The user selected **CORE SPEC v1.0 (option B)** as the target combat ruleset.

- Target unit roster: spearman, archer, cavalry, ram, catapult.
- Target orders: raid, skirmish, assault, reinforce, vassal_strike.
- Target combat terrain: plains, highland, forest, snow.
- Combat foundations must be invariant and separated from tunable balance parameters.
- The detailed migration design is `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md`.
- This is a design direction only. No runtime implementation or schema migration is authorized by this decision alone.
- Formula coefficient conflicts, legacy siege-unit conversion, territory defaults, terrain mapping, vassal-strike capture semantics, reinforcement lifecycle, and movement/upkeep units remain open in the design document.

## 5. Canonical documents

Read `docs/README.md` for the current document index.

| Purpose | Canonical document |
|---|---|
| Current project status | `docs/PROJECT_STATUS.md` |
| World setting | `docs/eldoria_setting_v04.md` |
| Core game specification | `docs/eldoria_core_spec_v1.md` |
| Combat migration/design | `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md` |
| Remaining design decisions | `docs/POST_PHASE15_DISCUSSION.md` |
| Player instructions | `docs/PLAYER_GUIDE.md` |
| Release checklist | `docs/RELEASE_READINESS.md` |

Historical phase plans, implementation notes, early proposals, and old operating documents are retained under `docs/archive/`. They are historical references, not current instructions or sources of truth.
