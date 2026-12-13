# CORE SPEC v1.0 Combat System — Migration & Integration Design (Draft)

Status: **Design draft — B direction approved; numerical implementation and save migration are not yet approved.**

Decision recorded: adopt the five-unit / five-command / four-combat-terrain model in `docs/eldoria_core_spec_v1.md` as the target combat ruleset. This document plans the migration from the current web Core without silently changing source values or destroying existing saves.

## 1. Target ruleset

### 1.1 Unit roster

| Canonical ID | Korean name | ATK | DEF_INF | DEF_CAV | SPD | CARRY | FOOD |
|---|---|---:|---:|---:|---:|---:|---:|
| spearman | 창병 | 35 | 45 | 70 | 6 | 40 | 1 |
| archer | 궁수 | 60 | 35 | 20 | 6 | 25 | 1 |
| cavalry | 경기병 | 95 | 20 | 45 | 14 | 80 | 2 |
| ram | 공성추 | 30 | 20 | 20 | 4 | 0 | 2 |
| catapult | 투석기 | 55 | 10 | 10 | 3 | 0 | 3 |

The identifiers and values above are copied from CORE SPEC v1.0. No balancing changes are proposed here. The current `heavy_cavalry` and `siege_engine` identifiers must not be silently treated as equivalent to both new siege units.

### 1.2 Orders

| Order | Intended outcome | Combat cap / siege | Post-combat behavior |
|---|---|---|---|
| `raid` | Hit-and-run, prioritize loot | Loss formula in source; no siege | Calculate loot from surviving carry capacity, then return |
| `skirmish` | Limited engagement, no conquest | Stop at 40–50% cap (default 45%); partial siege | Apply loyalty reduction only under source condition; never capture |
| `assault` | Full conquest attempt | Continue to annihilation; full siege when attacker has advantage | Apply loyalty reduction; capture when resulting loyalty <= 0 |
| `reinforce` | Join friendly/subject territory defense | Not a standalone call to `resolveCombat`; aggregate eligible garrisons before battle | Food upkeep charged to dispatching faction |
| `vassal_strike` | Overlord calls eligible vassals into a coordinated offensive | Full-engagement calculation in supplied source | Vassal dispatch/refusal from policy and discontent; capture behavior needs an explicit source-rule decision (see §8) |

### 1.3 Combat terrain

CORE SPEC terrain enum is `plains | highland | forest | snow`. Terrain combat modifiers are to be applied at battle resolution, not conflated with the four climate zones.

| Terrain | Cavalry attack | Defender power | March speed | Other |
|---|---:|---:|---:|---|
| plains | 1.12 | 1.00 | 1.00 | — |
| highland | 0.88 | 1.12 | 1.00 | — |
| forest | 1.00 | 1.00 | 1.00 | Archer attack 1.10; siege speed 0.88 |
| snow | 1.00 | 1.10 | 0.90 | — |

The current generated world has eight visual/world terrain values and four climate zones. Keep these as separate concepts. Introduce a pure, deterministic world-terrain → combat-terrain adapter with an exhaustive mapping and tests. The mapping must be approved before implementation; no implicit fallback is allowed.

## 2. Combat engine architecture

Keep combat in pure TypeScript Core with no UI, browser, random, or network dependencies.

Recommended modules:
- `combatTypes.ts`: `MarchCommand`, canonical `UnitKind`, `UnitForce`, `TerrainType`, validated input/output contracts.
- `combatRules.ts`: immutable source tables (unit stats, counter matrix, terrain modifiers, constants).
- `combat.ts`: deterministic `resolveCombat(input)`; pure calculation only.
- `combatApplication.ts`: apply casualties, loot, wall/building damage, loyalty, territory ownership, and march state transitions.
- `reinforcement.ts`: gather eligible friendly/vassal garrisons, compute contribution and upkeep attribution before combat.
- `vassalStrike.ts`: check rank, vassal relations, policy dispatch rate, discontent refusal, and deterministic dispatch decisions.
- `combatTerrain.ts`: exhaustive world terrain adapter.

Separate calculation from state mutation. A combat result must be immutable and carry the exact input snapshot, per-unit losses/survivors, winner, wall reduction, building damage, loyalty delta, capture decision, loot, and contributing faction IDs. The application layer validates that the state still matches the battle snapshot before applying it (prevent double application or stale results).

## 3. Order lifecycle

### Raid
1. Validate hostile/neutral target and force.
2. Resolve using the CORE SPEC raid formula with siege effectiveness zero.
3. Apply casualties.
4. Calculate loot from surviving units' CARRY and available target resources; do not exceed either.
5. Add loot to march cargo and force return.
6. Record one battle + raid result Chronicle event.

### Skirmish
1. Resolve cap as clamp(configured cap, 0.40, 0.50), default 0.45.
2. Resolve partial casualties and partial siege exactly per source formula.
3. Apply loyalty reduction only if the source condition is met.
4. Never change territory owner, even if loyalty reaches zero.
5. Return survivors and record all applied effects.

### Assault
1. Resolve full engagement and siege effects.
2. Apply casualties, wall reduction, and building damage.
3. Apply loyalty delta; capture only if post-battle loyalty <= 0.
4. If captured, transfer territory and its surviving garrison/building state according to the approved occupation rule.
5. Record battle and capture events atomically.

### Reinforce
1. Target must be owned by the dispatching faction or a valid subject relationship.
2. Dispatching faction selects units; units leave its available garrison and travel to the target.
3. On arrival, merge into a defense force only for the duration of the battle/defense window.
4. Track contributor by faction and unit type so casualties are charged to the correct owner.
5. All field food upkeep is charged to the dispatching faction, not the territory owner.
6. After the defense window, surviving units return to their origin unless a separately authorized garrison-transfer action is used.
7. Reinforcement cannot attack or capture by itself.

The current march model assumes every march has an origin capital and automatically returns. Reinforcement requires a selected origin territory, target territory, and a durable arrival/departure state. This is a data-model change, not just a new order enum.

### Vassal strike
1. Caller must be `grand_lord` or `king` (CORE SPEC says grand lord and above).
2. Resolve each vassal's eligibility from persisted relation, policy, and discontent.
3. Determine dispatch/refusal using a deterministic, seed-derived roll keyed by game seed + tick + order ID + vassal ID; never use ambient randomness.
4. Aggregate only forces actually dispatched; preserve owner attribution for casualties and upkeep.
5. Resolve as a full-engagement battle.
6. Apply resulting Chronicle and diplomatic consequences per vassal.
7. Do not silently treat a vassal's troops as the overlord's permanent units.

## 4. Required state-model additions

The current schema v3 has faction-level units/buildings and territory owner/kind only. CORE SPEC combat needs per-territory state.

Proposed schema v4 fields (final field names may change during implementation):
- Territory: `loyalty: number` (0–100), `buildings: Partial<Record<BuildingType, number>>`, `garrison: UnitForce`, optional `siegeState` / occupation status.
- March: `command: MarchCommand`, `originTerritoryId`, `targetTerritoryId`, `orderId`, `contributingFactionIds` or contribution records, `phase` (travel / engaged / returning / stationed), plus current path and supply fields.
- Battle/Chronicle: command, terrain, per-unit initial/lost/surviving forces, wall reduction, building damage, loyalty before/after, captured, loot, and contributor attribution.
- Vassal order: stable order ID and deterministic resolution metadata to make replay/save/load identical.

Keep climate zone and combat terrain distinct. Do not overload `ClimateZone` as a battle terrain.

## 5. Save compatibility and migration

A direct in-place change from schema v3 to v4 is unsafe because:
- Existing saves have `heavy_cavalry`, while target rules use `cavalry`.
- Existing saves have one `siege_engine` count, while target rules split into `ram` and `catapult`.
- Existing territory records have no loyalty, local buildings, or garrison.
- Existing marches do not carry an order command or selected origin territory ID.

Migration plan:
1. Keep a read-only v3 parser and snapshot fixture corpus.
2. Add explicit v3→v4 migration function and report every conversion.
3. `heavy_cavalry` → `cavalry` is a direct identifier migration, but the stat/movement change must be surfaced because it changes behavior.
4. Do not split `siege_engine` into `ram` and `catapult` until a user-approved deterministic conversion rule is selected. Until then, preserve it in a legacy compatibility field or require a migration choice; never duplicate its quantity.
5. Initialize missing territory loyalty/buildings/garrisons using documented defaults only after those defaults are approved.
6. Preserve resources, faction identities, ownership, legacy progress, relic effects, elapsed time, chronicle, and march routes.
7. Export a migration report and keep the original v3 file unchanged until the v4 save has passed validation.
8. Add round-trip, rollback, deterministic migration, and corrupted-save tests.

## 6. Integration sequence

| Step | Work | Exit criteria |
|---|---|---|
| C0 | Freeze source contract and resolve source inconsistencies | Every table/formula has one authoritative value; open issues signed off |
| C1 | Add canonical combat types/rules and pure unit tests | Exact formula fixtures for all orders, terrains, edge cases |
| C2 | Add schema v4 territory/garrison/order model and v3 migration | Existing saves migrate without data loss; unresolved siege mapping blocked |
| C3 | Add march order lifecycle and movement terrain adapter | All five orders travel, pause, return, and replay deterministically |
| C4 | Add assault/skirmish/raid application | Loyalty, siege/building, loot, capture and Chronicle atomicity verified |
| C5 | Add reinforcement and vassal strike | Contributor ownership, upkeep, refusal, and subject-rank constraints verified |
| C6 | UI, AI, balance telemetry and release migration | Player can issue/read orders; AI uses only permitted orders; regression and performance pass |

No implementation should begin past C0 until the decisions in §8 are resolved.

## 7. Required regression coverage

- Table-driven tests for every order × terrain combination.
- Counter matrix coverage for every unit matchup.
- Empty/one-sided forces, zero defense, zero loyalty, maximum wall, zero building level, cap bounds, and rounding boundaries.
- Raid loot never exceeds survivor carry capacity or available resources.
- Skirmish never captures.
- Assault captures only at loyalty <= 0 after damage.
- Reinforcement losses and food upkeep charged to the correct contributor.
- Vassal strike rank gate, tribute-policy dispatch, discontent refusal, deterministic replay.
- No duplicate application of battle result.
- Chronicle and UI report exact per-unit and total casualties/effects.
- v3→v4 migration fixtures for old saves with no marches, outbound marches, returning marches, legacy units, relics, vassals, and victory state.
- Deterministic save/load/replay at each order lifecycle boundary.

## 8. Open decisions required before coding

### D1 — CORE SPEC internal stat inconsistency (blocking)
The unit table defines `DEF_INF / DEF_CAV` values, but the supplied `resolveCombat` code computes defender power with hard-coded values `58 / 28 / 33 / 20 / 10`. The code also contains separate hard-coded attack values and a counter matrix. These are not numerically equivalent to the table. Which is authoritative: (A) execute the supplied function literally, treating the table as reference metadata, or (B) refactor the formula to use the table values? Recommendation: A for a faithful v1.0 port; record the discrepancy and only rebalance in a later version.

### D2 — Legacy siege migration (blocking)
How should one old `siege_engine` unit convert to the two new types? Options: all ram, all catapult, fixed split (requires a ratio), or preserve as a non-trainable legacy unit until retired. Recommendation: preserve as a legacy compatibility unit in migrated saves; new recruitment uses ram/catapult. This avoids inventing unit composition and avoids duplicating the old count.

### D3 — Territory defaults (blocking)
CORE SPEC provides loyalty behavior but does not define initial loyalty, building durability, or default garrison for every existing territory. These must be specified before schema v4 migration. Recommendation: define a single default loyalty value, derive wall/building levels from existing territory/building ownership only where evidence exists, and never synthesize a free garrison.

### D4 — World terrain mapping (blocking)
Approve an exhaustive mapping from eight current world terrain values to four combat terrain values. Proposed initial mapping for discussion:
- snowfield, tundra → snow
- highland → highland
- forest, jungle → forest
- coast, desert, volcanic → plains
This is a proposal only; do not code it without approval.

### D5 — Vassal strike capture semantics
The prose says vassal strike uses full engagement, but the supplied function sets `captured` only for `assault`. Recommendation: vassal strike can defeat/disable the target and reduce loyalty but cannot directly transfer territory; the overlord must issue an assault or a separate post-war claim. Confirm.

### D6 — Reinforcement garrison lifecycle
Confirm whether reinforcement is a temporary battle-only contribution that returns home after defense, or a permanent stationing action. Recommendation: temporary battle-only contribution, with separate garrison transfer later.

### D7 — Movement and food upkeep units
CORE SPEC SPD/FOOD are not fully defined as game-time units in the current web clock. Confirm the conversion baseline (e.g. SPD in tiles/hour and FOOD as food per unit per hour) before movement/upkeep integration. Recommendation: use tiles/hour and food/hour, then calibrate only after deterministic mechanics are correct.

## 9. Non-goals of this design

- No changes to world size, faction count, legacy counts, coronation thresholds, or the four climate zones.
- No combat balance tuning or reinterpretation of the source formula.
- No implementation in this documentation-only design change.
- No silent schema migration, unit duplication, or loss of existing save data.
