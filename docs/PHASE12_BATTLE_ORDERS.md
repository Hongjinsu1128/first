# Phase 12 — Battle Orders & Tactical Combat

## Compatibility assessment

The project currently has a working single-order march and battle loop:
- Core DispatchMarch moves a selected force along a deterministic path.
- Arrival combat uses the existing provisional combat engine in src/core/combat.ts.
- The engine currently resolves a battle, applies losses, handles plunder, and allows conquest when the attacker wins.
- The chronicle already records total attacker and defender losses.

The CORE SPEC battle-order section describes five distinct orders (raid, skirmish, assault, reinforce, vassal_strike) and a different combat model. The specification's included engine uses five unit kinds (spearman, archer, cavalry, ram, catapult) and four terrain kinds (plains, highland, forest, snow).

Current web Core instead uses four unit kinds (spearman, archer, heavy_cavalry, siege_engine), eight terrain kinds, provisional attack/defense values, and no per-territory loyalty or target-building damage state. Reinforce additionally requires friendly garrison composition and food upkeep attribution that the current territory model does not represent.

These are structural and ruleset mismatches, not merely missing UI controls. Translating the five commands into current structures would silently invent mappings and could change existing battle/save semantics. Therefore the new command engine, loyalty, siege/building damage, and reinforcement mechanics are deferred for joint design review after Phase 15, as authorized.

## Safe Phase 12 implementation

- Expose total attacker/defender casualties in BattleResolvedEvent.
- Carry casualty totals from the actual BattleReport through simulation and Core command results.
- Display casualty totals in immediate battle alerts and the battle history panel.
- Keep chronicle casualty totals consistent with runtime notifications.
- Add deterministic regression coverage and a dedicated CI workflow.

## Explicitly deferred

- The five command modes and their separate resolution rules.
- Mapping legacy CORE SPEC unit/terrain types to the current web game.
- Loyalty, target-building durability, siege damage, and reinforcement garrisons.
- Any combat, movement, upkeep, or balance number changes.

## Completion criteria

Safe battle-report transparency and regression tests pass without altering the current combat formula or GameState schema. Deferred mechanics remain clearly identified as not implemented.
