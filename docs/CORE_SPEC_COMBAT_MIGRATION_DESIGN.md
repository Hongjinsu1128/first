# CORE SPEC v1.0 Combat System — Migration & Integration Design (Draft)

Status: **Design draft — B direction approved. Combat foundations are defined independently from tunable balance parameters; implementation and save migration remain unapproved.**

Decision recorded: adopt the five-unit / five-command / four-combat-terrain model in `docs/eldoria_core_spec_v1.md` as the target combat ruleset. The unified rule semantics and canonical formula proposal are now centralized in [`UNIFIED_COMBAT_RULEBOOK_DRAFT.md`](UNIFIED_COMBAT_RULEBOOK_DRAFT.md). This document is supporting evidence for source audit and migration planning; where its older open-decision wording differs from the newer unified draft, treat the unified draft as the current proposal, not as an approved runtime rule. No source values or saves are silently changed.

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


### 1.0 Foundational laws vs. balance parameters

The design directive is to treat combat foundations like physical laws: balance patches may change coefficients, but must not arbitrarily change what the system fundamentally means. The project therefore separates **invariants (laws)** from **parameters (tunable values)**. A balance patch may change parameters only; changing an invariant requires a new ruleset version, design rationale, migration/replay review, and explicit approval.

#### Invariants — the laws of combat

1. **Determinism:** identical ruleset version, state snapshot, order, seed, and context produce identical results. Combat never reads wall-clock time, ambient randomness, UI state, or network state.
2. **One force, one owner:** every deployed unit belongs to exactly one faction throughout its lifecycle. Coalition forces retain contributor ownership; casualties, upkeep, returns, and Chronicle entries are charged to the actual owner.
3. **Conservation of units:** units move only through explicit states (garrison → march → battle survivors/losses → return/station). Units cannot be duplicated, silently deleted, or appear without recruitment, production, or migration provenance. Rounding remainders follow a documented deterministic rule.
4. **Command intent is binding:** each command has a distinct purpose and permitted outcome. Raid is loot-and-withdraw; skirmish is limited and never captures; assault is the direct conquest command; reinforce is defensive contribution and cannot itself conquer; vassal_strike is a coordinated subject-force operation. Balance patches cannot turn one command into another.
5. **Resolution stages are ordered:** validate → assemble attributable forces → derive environment → calculate combat → allocate casualties → apply siege/building effects → apply loyalty → determine capture/occupation → settle loot/upkeep → transition surviving units → append Chronicle. No stage is skipped or casually reordered.
6. **Environment is contextual, not identity:** climate zone, visual terrain, combat terrain, and political region are separate dimensions. World-to-combat terrain conversion is explicit and exhaustive; no implicit enum casts or climate/region conflation.
7. **Effects have explicit scope:** terrain, walls, garrison status, relics, and command effects enter through named modifiers with defined scope. No hidden hard-coded multipliers inside the resolver.
8. **State transitions are atomic and auditable:** one order/battle result is applied at most once. State mutation and Chronicle record describe the same before/after facts.
9. **Save compatibility is explicit:** ruleset/schema changes have versioned migrations. Missing information is never guessed into existence; unresolved legacy data is preserved or migration stops with a report.
10. **Balance-independent tests:** invariant tests (no duplication, ownership, command restrictions, deterministic replay, bounded losses, valid transitions) are separate from tests for current parameter values.

#### Tunable parameters — the coefficients of the laws

These may change in balance patches without redefining the combat system, provided their units, ranges, consumers, and version are explicit:
- Unit attributes: ATK, DEF_INF, DEF_CAV, SPD, CARRY, FOOD.
- Counter-effectiveness coefficients.
- Terrain and situational modifiers.
- Skirmish cap within the rule-defined 0.40–0.50 interval.
- Casualty coefficients, caps, rounding precision, and command-specific loss coefficients.
- Wall reduction, building damage, and loyalty-damage coefficients.
- Recruitment cost/time, upkeep rate, loot conversion, and movement-rate calibration.

Every parameter has one named source in a versioned ruleset table. The resolver consumes that table and does not duplicate numeric literals in formula branches. Parameters declare units (for example, tiles/hour, food/unit/hour, loyalty points) and valid ranges. A balance patch changes the parameter-set version, not the invariants.

#### Resolver contract

The engine calculates from a typed input snapshot and a versioned ruleset:
- Inputs: command, attacker/defender force by owner, combat terrain, wall/building state, loyalty, garrison context, and applicable modifiers.
- Outputs: per-owner/per-unit initial force, losses, survivors, winner/outcome, wall/building/loyalty deltas, capture eligibility/result, loot, upkeep liability, and next lifecycle state.
- The resolver is pure. It does not mutate GameState, consume resources, move units, or append Chronicle events.
- An application layer validates the snapshot, applies the output once, and records the exact result.

#### Rule vs. balance change policy

| Change | Classification | Required handling |
|---|---|---|
| Change cavalry ATK from 95 to 90 | Balance parameter | New parameter-set version + balance tests |
| Change forest cavalry modifier | Balance parameter | New parameter-set version + terrain tests |
| Change skirmish from non-capturing to capturing | Foundational law | New combat ruleset version + approval + migration/replay review |
| Allow raid to hold territory | Foundational law | New combat ruleset version + approval |
| Change coalition casualty attribution | Foundational law | New combat ruleset version + save/replay audit |
| Refactor formula while preserving declared semantics | Implementation refactor | Differential tests and deterministic replay |
| Change save representation only | Data schema | Versioned schema migration; preserve semantic state |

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
The unit table and supplied `resolveCombat` function disagree on some numeric values (for example, defense columns versus hard-coded defender coefficients). This is a **parameter-source conflict**, not a conflict about foundational laws. Extract every numeric coefficient into one versioned parameter set, then resolve duplicate/conflicting values as a baseline parameter decision. Do not treat current function literals as immutable laws, and do not silently blend the table and function. Record the selected baseline as the initial balance version; later balance patches may change it without changing the invariants in §1.0.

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


## 10. C0 source-contract audit — verified against current main

Audit scope: read-only inspection of `src/core/combat.ts`, `src/core/types.ts`, `src/core/storage.ts`, `src/core/march.ts`, `src/core/worldGen.ts`, and the CORE SPEC v1.0 text. This is a documentation audit only. No runtime source, rules, balance, schema, or save data was changed.

### 10.1 Current implementation facts

| Area | Verified current behavior | Consequence for migration |
|---|---|---|
| Unit model | `UnitType` is `spearman | archer | heavy_cavalry | siege_engine`; faction-level units are stored in a global pool. | New unit IDs and local garrisons require an explicit model transition. |
| Battle calculation | `resolveBattle` compares attack/defense points; losing side is wiped and winning side loses a power-ratio-derived share. It has no command, terrain, loyalty, building damage, or capture input/output. | It is not a partial implementation of the five CORE SPEC orders; preserve it as the legacy resolver during transition. |
| Battle application | `applyBattleReport` deducts defender losses from the defending faction's global units and deducts loot from its global resources. | Territory-local force ownership does not exist yet. |
| March origin | `dispatchMarch` always selects the faction's owned capital as origin. | Reinforcement from a selected friendly/subject territory requires a new origin-selection contract. |
| March lifecycle | A march has only `outbound` / `returning`; survivors automatically return. | Reinforcement's temporary defense window and stationed/return transitions cannot be represented by the current lifecycle. |
| Territory state | A territory stores ID, owner, coordinate, kind, and optional legacy IDs only. | Loyalty, local buildings, garrison, siege and occupation state are not currently persisted. |
| Faction buildings | Buildings are faction-level; wall level is derived from the faction's building pool for capital/city battles. | A territory-specific wall/building model needs an explicit allocation/migration rule. |
| Save format | GameState and save envelope are schema v3. Existing v1→v2→v3 migrations do not add combat-local state. | Keep v3 parsing intact; no implicit v4 migration/defaults. |
| World terrain | Eight visual terrain IDs are persisted/regenerated: snowfield, tundra, coast, jungle, forest, highland, desert, volcanic. Four climate zones are a separate field. | Combat terrain needs a total, tested adapter; climate cannot substitute for terrain. |
| Movement | Existing march speeds are centralized as 4/4/6/2 tiles per game-hour for legacy units; travel seconds are distance ÷ speed × 3600. | CORE SPEC SPD values cannot be copied into movement until their unit is explicitly confirmed. |
| Food/upkeep | Current march/supply logic is not the CORE SPEC per-unit FOOD-per-hour model. | Do not infer the new FOOD unit from current supply penalties. |

### 10.2 Verified CORE SPEC source inconsistencies

The source code embedded in CORE SPEC v1.0 is the reference for the currently supplied formula, but its values do not consistently consume the adjacent unit-stat table:

1. The unit table defines `DEF_INF` and `DEF_CAV`, but the resolver's defender-power formula instead hard-codes 58 (spearman), 28 (archer), 33 (cavalry), 20 (ram), and 10 (catapult). The table's defense columns are therefore not the values actually used by that function.
2. The cavalry attack expression applies `rangedOrSiegeShare` in both the archer-counter term and the ram-counter term. This may be an accidental double-count; it must be resolved as a formula decision, not silently corrected during extraction.
3. The archer formula applies the ram counter coefficient to the aggregate `rangedOrSiegeShare`, which includes archers and catapults as well as rams. The intended target grouping needs confirmation.
4. The ram counter matrix declares 0.60 against every unit, but the formula only uses the spearman coefficient (with a 0.60 fallback) and does not calculate a full target-distribution-weighted ram matchup.
5. The CORE SPEC prose says raid survivors loot and return, but the embedded `CombatOutput` and `resolveCombat` return no loot, cargo, or march transition. Those effects require a separately specified application contract.
6. `vassal_strike` uses full-engagement losses and may reduce loyalty in the supplied function, while capture is explicitly restricted to `assault`. This is internally consistent with the function but must be stated as the canonical order rule.
7. The supplied function has no explicit input validation contract for finite/non-negative forces, wall/building levels, loyalty bounds, or parameter ranges. Those are required resolver preconditions, not balance values.

### 10.3 C0 decision ledger

No decision below is inferred from implementation convenience. Proposed defaults remain proposals until approved.

| ID | Decision required | Evidence-based recommendation | Status |
|---|---|---|---|
| D1 | Initial combat parameter set and formula interpretation | Keep every literal from the supplied function in a draft v1 parameter table, flag duplicate/ambiguous expressions, and choose each conflict explicitly. Do not blend table DEF values with hard-coded resolver values. | Blocking |
| D2 | Legacy `siege_engine` conversion | Preserve the old count as a legacy compatibility unit in migrated saves; do not split or duplicate it. | Blocking |
| D3 | Initial territory loyalty/buildings/garrisons | Do not invent garrisons. Define loyalty and building defaults from a documented rule before migration. | Blocking |
| D4 | Eight world terrains → four combat terrains | Use an exhaustive mapping table and reject unmapped values; current suggested mapping is not approved. | Blocking |
| D5 | Vassal-strike capture | Full engagement and loyalty damage may occur, but only assault transfers ownership, matching the supplied function. | Needs confirmation |
| D6 | Reinforcement lifecycle | Temporary defensive contribution that returns to its origin after the defense window; permanent stationing is a separate order/action. | Needs confirmation |
| D7 | SPD and FOOD units | SPD is a candidate tiles/game-hour unit because that is how the current movement engine represents speed; FOOD needs a separately defined consumption period and owner attribution. | Blocking |

### 10.4 C0 exit gate

C0 is complete only when:
- D1–D7 have explicit accepted decisions (or a clearly scoped deferred decision that blocks dependent work).
- A versioned initial parameter table has one value and unit/range for every coefficient.
- The canonical order contract states preconditions, allowed effects, forbidden effects, and lifecycle transitions for all five orders.
- The world-terrain adapter is exhaustive.
- The v3 compatibility policy is explicit and preserves the original save payload.
- The resolver input/output contract and invariant test matrix are approved.

**No C1 runtime implementation, schema v4 work, or save migration starts before this gate is met.**
