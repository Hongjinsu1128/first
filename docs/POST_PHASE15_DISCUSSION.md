# Post-Phase-15 — Remaining Design Decisions

Phase 1–15 implementation is complete. Runtime/gameplay development is currently paused by user instruction. This document tracks design questions only; it does not authorize implementation.

## 1. Combat system — target direction approved

**User decision (2026-12-13): adopt CORE SPEC v1.0 option B as the target combat system.**

The target system consists of:
- Five units: `spearman`, `archer`, `cavalry`, `ram`, `catapult`.
- Five orders: `raid`, `skirmish`, `assault`, `reinforce`, `vassal_strike`.
- Four combat terrains: `plains`, `highland`, `forest`, `snow`.

The user further directed that foundational combat laws must be defined independently of tunable balance values, like physical laws that apply universally. The design now distinguishes invariants from versioned balance parameters.

Primary unified rules draft: [Unified Combat Rulebook Draft](UNIFIED_COMBAT_RULEBOOK_DRAFT.md). Supporting source audit and migration plan: [CORE SPEC Combat Migration Design](CORE_SPEC_COMBAT_MIGRATION_DESIGN.md).\n\nThe unified draft v0.2 now includes a C0 self-audit and explicit recommended dispositions for U1–U15. It proposes one attack/defense formula based on the unit-stat table, explicit target-by-target counter weighting, a single ordered resolution pipeline, and fixed command permissions. Recommendations remain unapproved until reviewed; all proposed values remain balance parameters. The document is not runtime authorization.

**Next approval gate:** review the U1–U15 recommendation matrix in section 20 of the unified draft. The main policy choices still requiring explicit approval are tie/draw behavior, skirmish and assault loss formulas, loyalty and siege damage, initial loyalty/garrison generation, food-shortage behavior, captured garrison disposition, and legacy `siege_engine` handling. No runtime implementation or save migration is authorized.

## 2. World dimensions and regional concepts

- Setting/CORE materials have referenced a 30×30 world; current web default is 48×32.
- Four climate zones are used by current world generation and victory logic.
- Other setting text references nine political regions. Political regions and climate zones must be defined as separate concepts.
- Decide the canonical world dimensions and the role/identity of political regions before changing generation or victory logic.

## 3. Faction scale

- Setting materials describe roughly 45–54 factions.
- Current web default uses one player plus seven AI factions.
- Decide whether the smaller count is intentional web scope or whether world generation should scale to the setting.

## 4. Legacy content counts

- Setting references 20 house legacies; current web definitions contain 18.
- Setting references 27–36 imperial legacies; current web definitions contain 8.
- Establish canonical lists, IDs/renaming policy, and any impact on coronation thresholds before content migration.

## 5. Economy and balance

- Combat, movement, upkeep, building costs, production, and starting resources include provisional or implementation-specific values.
- Balance values may change through versioned balance patches, but must not redefine foundational game rules.
- Do not change values or save semantics while development is paused.

## 6. Manual release checks

Automated CI for Phase 15 passed on its merged commit. The manual checklist in `RELEASE_READINESS.md` remains unchecked. No hands-on device QA or production deployment has been performed.

## Preserved baseline

- GameState schema v3.
- Existing save export/import path and saved-game data.
- Existing Godot source project unchanged.
- Phase 1–15 roadmap work completed.
- No runtime implementation of the new CORE SPEC combat model has begun.
