# Post Phase 15 — Deferred Decisions for User Review

Phase 10–15 implementation work is complete. The following issues were deliberately not changed because they require a game-design or compatibility decision. They are collected here for the requested discussion after Phase 15.

## 1. Battle command model (Phase 12)

**User decision (2026-12-13): adopt option B — CORE SPEC v1.0 combat system as the target.** Detailed migration/integration draft: `docs/CORE_SPEC_COMBAT_MIGRATION_DESIGN.md`. This approves the target direction, not yet every ambiguous formula/default or legacy-save conversion listed in that design.

CORE SPEC lists five march orders:
- raid
- skirmish
- assault
- reinforce
- vassal_strike

The current web Core has a single march/arrival combat flow. Its unit roster is four types (spearman, archer, heavy_cavalry, siege_engine), while the specification's combat code uses five (spearman, archer, cavalry, ram, catapult). The current web world uses eight terrain types while the specification uses four. The web territory model also lacks the per-settlement loyalty, target-building durability, siege damage, and garrison/upkeep structures required by the specified modes.

**Decision needed:** whether to migrate the web model to the CORE SPEC combat types, adapt the specification to the current web model, or define a versioned hybrid. No combat balance values were changed in Phase 12.

## 2. World dimensions and regional concepts

- Setting/CORE documentation has referenced a 30×30 world; current web default is 48×32.
- CORE SPEC coronation/victory logic and current web victory code use four climate zones.
- Other design text references nine political regions. Climate zones and political regions may be distinct concepts, but their relationship is not fully reconciled.

**Decision needed:** define canonical map dimensions and explicitly distinguish political regions from climate zones.

## 3. Faction scale

- Setting materials describe roughly 45–54 factions.
- Current web default uses the player plus seven AI factions.

**Decision needed:** decide whether the smaller count is an intentional web MVP scope or whether the world generator must scale to the larger setting.

## 4. Legacy content counts

- Setting references 20 house legacies; current web definitions contain 18.
- Setting references 27–36 imperial legacies; current web definitions contain 8.

**Decision needed:** canonical content list, migration/renaming policy, and impact on coronation thresholds. Existing approved thresholds were preserved.

## 5. Unit roster and combat/economy values

- CORE SPEC battle engine uses five unit types; web Core uses four.
- Combat strength, movement, upkeep, building costs, production, and other economy values differ or remain provisional in code.

**Decision needed:** approve a single source of truth and a versioned balance/migration plan before changing gameplay values.

## 6. Manual release checks

Automated validation for PR #50 passed 12/12 checks, including production build, browser smoke, battle E2E, and the Phase 15 victory/save regression. The manual checklist in RELEASE_READINESS.md remains unchecked because no hands-on device testing or production deployment was performed.

**Decision needed:** decide whether to run manual desktop/mobile QA and where/how to deploy before calling the web build production-released.

## Preserved baseline

- GameState schema v3.
- Existing save migration/export/import path.
- Existing Godot source project unchanged.
- No changes to PR #1 or PR #22.
- Phase 12 command-mode work remains explicitly deferred, not silently treated as implemented.
